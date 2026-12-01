---
title: Performance
description: "Interop overhead, caching and batching: how to keep WASM scripts fast by minimizing calls across the VM boundary."
tags: [wasm, performance]
---

TL;DR: Performance inside CVR's WASM scripting is dominated by the cost of crossing the host-guest boundary. Every Unity or CVR call marshals through the binder layer. Cache what you fetched, call batched APIs where available, and avoid per-frame allocations. Guest-side math (`Mathf`, `Vector3`, LINQ over in-guest collections) is cheap; host calls are not.

## The interop cost model

For every Unity or CVR API your script touches, there are roughly these steps:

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

Every round-trip pays this cost, and it all counts against the VM's compute budget: at most 50 ms per call and 50 ms per second for props and avatars, 200 ms per call and 200 ms per second for worlds. A script that spends more than its refill rate drains its bucket and is then limited to the per-call floor (2 ms or 10 ms). See [Limits](limits.md#compute-budget).

## Cache what you fetched

Don't re-read a property from the host every time you use it. Store it once and reuse.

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

Cache at the longest reasonable scope.

| Scope | What to cache |
|-------|---------------|
| Once per Start | Component references the script owns (`Rigidbody`, `Animator`, `TextMeshProUGUI`), `transform` of its own root, the initial position. |
| Once per event | Transient collaborators for that single event handler (the collider's `gameObject`, a player's avatar handle). |
| Never in Update | Resolving `GameObject.Find` style lookups every frame. |

## Use batched APIs

Prefer one call carrying all the data over many scalar calls.

| Instead of | Use |
| --- | --- |
| `transform.position = p; transform.rotation = r;` | `transform.SetPositionAndRotation(p, r);` |
| repeated `Material.SetFloat` / `SetColor` / `SetVector` | build a `MaterialPropertyBlock` once, apply once with `Renderer.SetPropertyBlock` |
| per-element reads/writes on a large array | single `ReadBlock` / `WriteBlock` call with a `Span<T>` |
| `a.position.x`, `a.position.y`, `a.position.z` | read `a.position` once into a local `Vector3` |

Check [API Reference](/wasm/api/) for batched variants before reaching for scalar properties.

## Push computation into the guest

Pure C# work (math, string manipulation, LINQ over in-guest collections, sorting, parsing) runs entirely in the WASM module without any host call. It's as fast as AOT-compiled .NET.

Keep that work guest-side:

```csharp
// Fast: one host read, one host write per frame.
Vector3 p = transform.localPosition;            // host read
Vector3 p2 = new Vector3(                       // guest math, no host call
    p.x + Mathf.Sin(Time.time) * 0.1f,
    p.y,
    p.z);
transform.localPosition = p2;                    // host write
```

vs.

```csharp
// Slow: three host reads and three host writes via separate property accesses.
transform.localPosition = new Vector3(
    transform.localPosition.x + Mathf.Sin(Time.time) * 0.1f,
    transform.localPosition.y,
    transform.localPosition.z);
```

## Watch per-frame allocations

Every `new T[]`, `string` interpolation, or LINQ `.ToArray()` allocates. WASM's GC runs on the single guest thread; a big collection pass can spike the epoch deadline.

### Allocation offenders to avoid in `Update` / `FixedUpdate`

| Code | Cost |
|------|------|
| `$"{a} / {b}"` | String interpolation allocates. Throttle HUD updates to ~10 Hz (see [04: Racing System](examples/04-racing-system.md)). |
| `list.ToArray()` / `list.ToList()` | Allocates. |
| `new` of a reference type | Allocates. Prefer value-type structs. |
| Closures over locals (`() => localVar`) | Allocates a closure instance. |

Cache heap-allocated workspaces:

```csharp
[WasmSerialized] private readonly Vector3[] buffer = new Vector3[128];

void Update()
{
    int n = ReadIntoBuffer(buffer);
    ProcessBuffer(buffer, n);
}
```

## Don't subscribe what you don't need

The build scanner sets a bitflag for every matching method name. Each enabled bit means the host dispatches the event to your VM. If you define `OnPlayerTriggerEnter(Player)` on a behaviour that has nothing to do with triggers, you still pay the dispatch cost for every player crossing every trigger in your content root.

Remove unused event methods; they're cheap to write but not free at runtime.

## Sample at the right phase

| Phase | Use for |
|-------|---------|
| `PostLateUpdate` | Sampling a player's final pose (after Avatar IK and Network IK). Don't do this in `Update` or `LateUpdate`. |
| `FixedUpdate` | Physics-driven work. In CVR, `Time.fixedDeltaTime` scales with display refresh rate (30 Hz to 144 Hz), so don't assume 50 Hz. |
| `Update` | Visual / input / non-physics reactive work. |

Running 20 simple `Update` behaviours at 60 Hz with two host calls each = 2400 host calls/sec. Easily fine. Running 200 `Update` behaviours with 20 host calls each = 240 000 host calls/sec. Measurable.

## Profiling

There is no guest-side profiler yet, so use proxies. Read `Time.realtimeSinceStartup` at both ends of a block to measure a chunk. That is one host call per read, and the read itself is essentially free compared to what it measures. Use `Debug.Log` sparingly, since logging is also a host call. `System.Diagnostics.Stopwatch` inside the guest works for relative timing within one call, since it reads the WASI clock (`clock_time_get`, defined in `WasmStubs`).

## Worked example: official pattern

From the CVR team's own guidance:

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

Four host calls instead of six-or-more from naive code, and the logic reads more clearly.

## Related

[Limits](limits.md) covers the compute budget and what trips it, [Runtime Lifecycle](runtime-lifecycle.md) covers where the dispatch happens, and [Events](events.md) covers post-phase events and execution order.
