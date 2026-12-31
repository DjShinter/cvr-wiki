---
title: Performance
description: "Keep CVR WASM scripts fast: what a call into the game costs, caching and batching, keeping allocations out of per-frame code, which events cost something every frame, and how to measure."
tags: [wasm, performance]
---

Plain C# inside your script is fast. What costs time is every call that leaves your script for Unity or CVR, so most of the advice on this page comes down to three habits: cache what you fetched, use the calls that do more at once, and keep allocations out of per-frame code. All of it counts against the time allowance described on [Limits](limits.md#compute-budget).

## What a call into the game costs

Your script runs in its own sandbox. Every Unity or CVR member you touch, a property read like `transform.position` included, leaves it: the arguments are copied out, the game checks that your script may touch that object, runs the real Unity call and copies the result back. Math on `Vector3`, `Quaternion` and `Mathf`, strings, collections and LINQ over your own data run inside your script and make no such trip.

A prop or avatar script gets at most 50 ms per call and about 50 ms per second, a world 200 ms per call and about 200 ms per second. A script that spends faster than that drains its allowance and is held to 2 ms (or 10 ms in a world) per call until it refills.

## Cache what you fetched

Reading a property from the game every time you use it pays the trip every time. Read it once into a local and reuse that.

### Bad

```csharp
void Update()
{
    // Four calls just to find the same camera transform twice.
    target.position = Camera.current.transform.position;
    target.rotation = Camera.current.transform.rotation;
}
```

### Good

```csharp
void Update()
{
    Transform cam = Camera.current.transform;        // 2 calls: Camera.current and its transform
    target.SetPositionAndRotation(cam.position, cam.rotation);  // 2 reads and 1 write
}
```

Cache at the longest scope that still makes sense:

| Scope | What to cache |
|-------|---------------|
| Once in `Start` | Components your script uses (`Rigidbody`, `Animator`, `TextMeshProUGUI`), the `transform` of its own object, values that do not change. |
| Once per event | What that one handler needs several times, such as a collider's `gameObject` or a player's avatar. |
| Never per frame | `GameObject.Find` and `GetComponent` lookups; do them once and keep the result. |

Cached Unity objects can be destroyed under you. Check them with `== null` (or `IsDestroyed()`) before use, and refresh things that can change, such as `Camera.main` when a player switches between desktop and VR.

## Use calls that do more at once

One call that carries all the data is cheaper than several that each make the trip.

| Instead of | Use |
| --- | --- |
| `transform.position = p; transform.rotation = r;` | `transform.SetPositionAndRotation(p, r);` |
| `a.position.x`, `a.position.y`, `a.position.z` | Read `a.position` once into a local `Vector3`. |
| Changing `mesh.vertices[i]` in a loop (every `mesh.vertices` read copies the whole array) | Keep your own `Vector3[]` or `List<Vector3>`, change it in your script and pass it to `mesh.SetVertices(...)` once. |
| `renderer.material.SetFloat(...)` on many renderers (each `.material` makes a copy of the material) | Keep a `MaterialPropertyBlock`, set its values and apply it with `renderer.SetPropertyBlock(block)`. |

## Push the work into your script

Math, string work, sorting, parsing and LINQ over your own collections never leave your script. Read the values you need once, do the work, and write the result back once:

```csharp
// Fast: one read and one write per frame.
Vector3 p = transform.localPosition;            // call into the game
Vector3 p2 = new Vector3(                       // plain C#, no call
    p.x + Mathf.Sin(Time.time) * 0.1f,
    p.y,
    p.z);
transform.localPosition = p2;                    // call into the game
```

Compare that with the version that goes back to the game for every component:

```csharp
// Slow: three reads and one write through separate property accesses.
transform.localPosition = new Vector3(
    transform.localPosition.x + Mathf.Sin(Time.time) * 0.1f,
    transform.localPosition.y,
    transform.localPosition.z);
```

## Keep allocations out of per-frame code

Every `new T[]`, string concatenation or interpolation and LINQ `.ToArray()` allocates. The garbage collector runs inside your script, on the same single thread, and a large collection can push a call past its time limit. Memory your script grew to is not handed back while the content stays loaded.

| Code in `Update` or `FixedUpdate` | Cost |
|------|------|
| `$"{a} / {b}"` | Allocates a string. Update text a few times a second instead of every frame (see [04: Racing System](examples/04-racing-system.md)). |
| `list.ToArray()`, `list.ToList()` | Allocates a new collection. |
| `new` of a class | Allocates. Prefer structs for short-lived values. |
| Lambdas that capture locals (`() => localVar`) | Allocate a closure each time. |

For scratch space you need every frame, allocate the buffer once and keep it on the behaviour. It is runtime state, so it needs no `[WasmSerialized]`:

```csharp
private readonly Vector3[] buffer = new Vector3[128];

void Update()
{
    int n = ReadIntoBuffer(buffer);
    ProcessBuffer(buffer, n);
}
```

## What runs every frame anyway

While a content has at least one enabled behaviour, the game calls into it every frame for `Update`, `PostUpdate`, `LateUpdate` and `PostLateUpdate`, and on every physics step for `FixedUpdate` and `PostFixedUpdate`. Each of those calls goes through every enabled behaviour in the content, whether or not it defines that method. That is cheap per behaviour, but it adds up with hundreds of them, so disable behaviours (or their objects) that have nothing to do, and keep per-frame logic in a few behaviours rather than spread over many.

Other events only run for behaviours that define them: collisions and triggers (the Stay variants on every physics step while something touches), `OnWillRenderObject` and `OnRenderObject` for every camera that renders the object, and player and prop events. An empty leftover `OnTriggerStay` or `OnCollisionStay` is still called every physics step, so delete event methods you do not use.

## Sample at the right phase

| Phase | Use for |
|-------|---------|
| `PostLateUpdate` | Sampling a player's final pose, after avatar IK and network IK. `Update` and `LateUpdate` see it before those run. |
| `FixedUpdate` | Physics work. The physics rate follows each player's refresh rate (30 to 144 steps per second), so use `Time.fixedDeltaTime` rather than assuming 50 Hz. |
| `Update` | Visuals, input and other work that is not physics. |

For a sense of scale, 20 simple `Update` behaviours at 60 Hz with two calls into the game each make 2400 calls per second, which is easily fine. Two hundred `Update` behaviours with 20 calls each make 240 000 calls per second, and that is measurable.

## Measuring

There is no profiler for scripts, so you measure with timers. `Time.realtimeSinceStartup` read at both ends of a block costs one call per read, which is nothing next to what it measures. `System.Diagnostics.Stopwatch` also works inside your script and costs no call into Unity. Go easy on `Debug.Log` while you measure, since every log line is a call too, and the game has to write it to `Player.log`.

Measure in the game, in a Build & Test with Enable Debugging off on the `CCKWasmProjectDescriptor`. CCK test mode in Unity always builds a Debug module, and so does Enable Debugging: a Debug module is not optimized and does extra bookkeeping around every statement for its error reports, so it runs slower than what you upload.

## Worked example

This pattern comes from the CVR team's own guidance:

```csharp
private void OnWillRenderObject()
{
    // 2 calls to find the camera's transform, once
    Transform camTransform = Camera.current.transform;

    // 2 calls to read
    Vector3 pos = camTransform.position;
    Quaternion rot = camTransform.rotation;

    // 2 calls: this object's transform and one write for both values
    transform.SetPositionAndRotation(pos, rot);
}
```

That is six calls where the naive version, `transform.position = Camera.current.transform.position;` followed by the same line for `rotation`, makes ten, and the logic is easier to read as well.

## Related

[Limits](limits.md) has the compute budget and what happens when a call runs over, [Runtime Lifecycle](runtime-lifecycle.md) shows when each event runs, and [Events](events.md) covers the post-phase events and execution order.
