---
title: Performance
description: "Keep CVR WASM scripts fast by making fewer calls across the VM boundary, caching what you read and avoiding per-frame allocations."
tags: [wasm, performance]
---

Most of what makes a CVR WASM script slow is crossing the boundary between guest and host, because every Unity or CVR call is marshalled through the binder layer. Guest-side math (`Mathf`, `Vector3`, LINQ over in-guest collections) is cheap by comparison. So the advice on this page mostly comes down to three habits: cache what you fetched, use batched APIs where they exist, and keep allocations out of per-frame code.

## The interop cost model

Each Unity or CVR API your script touches goes through roughly these steps:

```text
1. Guest C# calls a method on a shimmed type (e.g. Transform.position)
2. The shim marshals args into guest linear memory and invokes an imported host function
3. Host delegate runs, reads args from guest memory
4. Host calls WasmAccessManager.CheckAccess (owner and scope check)
5. Host calls the real UnityEngine/CVR method
6. Host writes result back into guest memory
7. Guest reads the result

   VM -> CVR Links -> Unity -> CVR Links -> VM
```

Every round trip pays this cost, and all of it counts against the VM's compute budget, which is at most 50 ms per call and 50 ms per second for props and avatars and 200 ms per call and 200 ms per second for worlds. A script that spends faster than its refill rate drains its bucket and is then held to the per-call floor (2 ms or 10 ms). The details are in [Limits](limits.md#compute-budget).

## Cache what you fetched

Reading a property from the host every time you use it pays the round trip every time. Read it once into a local and reuse that.

### Bad

```csharp
void Update()
{
    // Four host calls for what is the same transform.
    target.position = Camera.current.transform.position;
    target.rotation = Camera.current.transform.rotation;
}
```

### Good

```csharp
void Update()
{
    Transform cam = Camera.current.transform;        // 1 host call to resolve Camera.current
    target.SetPositionAndRotation(cam.position, cam.rotation);  // 1 batched write (see below)
}
```

Cache at the longest scope that still makes sense:

| Scope | What to cache |
|-------|---------------|
| Once per Start | Component references the script owns (`Rigidbody`, `Animator`, `TextMeshProUGUI`), `transform` of its own root, the initial position. |
| Once per event | Transient collaborators for that single event handler (the collider's `gameObject`, a player's avatar handle). |
| Never in Update | Resolving `GameObject.Find` style lookups every frame. |

## Use batched APIs

One call that carries all the data is cheaper than several scalar calls that each cross the boundary.

| Instead of | Use |
| --- | --- |
| `transform.position = p; transform.rotation = r;` | `transform.SetPositionAndRotation(p, r);` |
| repeated `Material.SetFloat` / `SetColor` / `SetVector` | build a `MaterialPropertyBlock` once, apply once with `Renderer.SetPropertyBlock` |
| per-element reads/writes on a large array | single `ReadBlock` / `WriteBlock` call with a `Span<T>` |
| `a.position.x`, `a.position.y`, `a.position.z` | read `a.position` once into a local `Vector3` |

Before reaching for scalar properties, check the [API Reference](/wasm/api/) for a batched variant.

## Push computation into the guest

Pure C# work such as math, string manipulation, sorting, parsing and LINQ over in-guest collections runs entirely inside the WASM module without a single host call, and it is as fast as AOT-compiled .NET. Read the values you need once, do the work in the guest, and write the result back once:

```csharp
// Fast: one host read, one host write per frame.
Vector3 p = transform.localPosition;            // host read
Vector3 p2 = new Vector3(                       // guest math, no host call
    p.x + Mathf.Sin(Time.time) * 0.1f,
    p.y,
    p.z);
transform.localPosition = p2;                    // host write
```

Compare that with the version that goes back to the host for every component:

```csharp
// Slow: three host reads and three host writes via separate property accesses.
transform.localPosition = new Vector3(
    transform.localPosition.x + Mathf.Sin(Time.time) * 0.1f,
    transform.localPosition.y,
    transform.localPosition.z);
```

## Watch per-frame allocations

Every `new T[]`, `string` interpolation or LINQ `.ToArray()` allocates. The garbage collector runs on the single guest thread, and a big collection pass can push a call into the epoch deadline.

### Allocation offenders to avoid in `Update` / `FixedUpdate`

| Code | Cost |
|------|------|
| `$"{a} / {b}"` | String interpolation allocates. Throttle HUD updates to ~10 Hz (see [04: Racing System](examples/04-racing-system.md)). |
| `list.ToArray()` / `list.ToList()` | Allocates. |
| `new` of a reference type | Allocates. Prefer value-type structs. |
| Closures over locals (`() => localVar`) | Allocates a closure instance. |

For scratch space you need every frame, allocate the buffer once and keep it on the behaviour:

```csharp
[WasmSerialized] private readonly Vector3[] buffer = new Vector3[128];

void Update()
{
    int n = ReadIntoBuffer(buffer);
    ProcessBuffer(buffer, n);
}
```

## Don't subscribe what you don't need

The build scanner sets a bitflag for every event method name it finds, and every enabled bit means the host dispatches that event to your VM. If you define `OnPlayerTriggerEnter(Player)` on a behaviour that has nothing to do with triggers, you still pay the dispatch cost for every player crossing every trigger in your content root. Empty or leftover event methods cost nothing to write but are not free at runtime, so delete the ones you do not use.

## Sample at the right phase

| Phase | Use for |
|-------|---------|
| `PostLateUpdate` | Sampling a player's final pose (after Avatar IK and Network IK). Don't do this in `Update` or `LateUpdate`. |
| `FixedUpdate` | Physics-driven work. In CVR, `Time.fixedDeltaTime` scales with display refresh rate (30 Hz to 144 Hz), so don't assume 50 Hz. |
| `Update` | Visual / input / non-physics reactive work. |

For a sense of scale, 20 simple `Update` behaviours at 60 Hz with two host calls each make 2400 host calls per second, which is easily fine. Two hundred `Update` behaviours with 20 host calls each make 240 000 host calls per second, and that is measurable.

## Profiling

There is no guest-side profiler yet, so you measure with proxies. Reading `Time.realtimeSinceStartup` at both ends of a block costs one host call per read, which is essentially free next to what it measures. `System.Diagnostics.Stopwatch` also works inside the guest for relative timing within one call, because it reads the WASI clock (`clock_time_get`, defined in `WasmStubs`). Go easy on `Debug.Log` while profiling, since logging is a host call too.

## Worked example: official pattern

This one comes from the CVR team's own guidance:

```csharp
private void OnWillRenderObject()
{
    // 1 host call to resolve once
    Transform camTransform = Camera.current.transform;

    // 2 host calls to read
    Vector3 pos = camTransform.position;
    Quaternion rot = camTransform.rotation;

    // 1 host call to write both
    transform.SetPositionAndRotation(pos, rot);
}
```

That is four host calls where naive code would make six or more, and the logic is easier to read as well.

## Related

[Limits](limits.md) has the compute budget and what trips it, [Runtime Lifecycle](runtime-lifecycle.md) shows where dispatch happens, and [Events](events.md) covers post-phase events and execution order.
