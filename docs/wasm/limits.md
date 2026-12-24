---
title: Limits
description: How much time, memory, storage and bandwidth a CVR WASM script gets, which Unity calls are clamped, and which WASM features are switched off.
tags: [wasm, limits]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
---

Every call into a script runs on a millisecond budget drawn from a compute bucket that belongs to its VM. A world gets 10 to 200 ms per call from a 10 s bucket, while props and avatars get 2 to 50 ms from a 0.5 s bucket, and a call that runs over is trapped. On top of that, guard classes clamp the riskier Unity calls, file storage defaults to 4 MB per world, and networking is capped at 8 KB/s per VM.

## Compute budget

Source: `WasmScripting.WasmVM` (`StartEpochTimer`, `StopEpochTimer`); the CCK copy of the class uses the named locals below.

Each `WasmVM` keeps a compute bucket measured in milliseconds. Before a call, the bucket refills for the wall-clock time that has passed since the last call (up to its capacity), and the call's budget is the bucket level clamped between a minimum and a maximum. Once the call returns, the time it actually spent is subtracted.

| Setting | World VM | Prop or avatar VM |
| --- | --- | --- |
| `maxBucketCapacity` | 10000 ms | 500 ms |
| `bucketFillRate` | 200 ms per second | 50 ms per second |
| `minEpochTime` (per-call floor) | 10 ms | 2 ms |
| `maxEpochTime` (per-call ceiling) | 200 ms | 50 ms |

In practice a world script can average 200 ms of compute per second of wall time (20 %), and a prop or avatar script 50 ms per second (5 %). If you spend more than that the bucket drains and later calls only get the floor. Once the first frame has run, a single call never gets more than the ceiling and never less than the floor, even when the bucket is empty.

The first frame is the exception. Until the first `PostFixedUpdate` dispatch completes, the budget is the whole bucket with no clamping, and since a fresh VM starts full, setup (`scripting_initialize`, `scripting_create_instance`, `scripting_deserialize_instance`) and the first frame of events can use up to 10 s on a world or 0.5 s on a prop or avatar. Keep in mind that the budget is wall-clock time from entering the guest to returning, so time spent inside host bindings counts against it too.

Enforcement is done by the `WasmEpochTimer` thread in `WasmManager`, which waits for the budget and then calls `Engine.IncrementEpoch()`. The store's deadline is 1 epoch, so the guest traps at its next epoch check.

### What a trap does

It depends on when the trap happens. During setup (`CreateInstance` or `DeserializeInstance`) the VM catches the `TrapException`, logs it and sets `IsCrashed = true`, and a crashed VM receives no further events.

During event dispatch (`Update`, physics, game events, script events) this game build does not catch the trap in `WasmVM`. The exception goes to Unity's log and the VM keeps receiving later events, which means a script that overruns every frame will also trap every frame.

If you want to stop a VM on purpose, `WasmUtils.CrashVM()` (`WasmUtils_fn_CrashVM_1`) marks it crashed.

### Variable FixedUpdate rate

In CVR `Time.fixedDeltaTime` follows the user's display refresh rate, so it is not the same on every client. Read `Time.fixedDeltaTime` rather than assuming Unity's default of `0.02`.

## WASM feature flags

These are set in `WasmManager.Awake()`:

| Feature | Setting |
| --- | --- |
| Epoch interruption | Enabled |
| Reference types | Enabled |
| Multi-value | Enabled |
| Bulk memory | Enabled |
| Debug info | Enabled |
| SIMD | Enabled |
| WASM exceptions | Enabled (`WithWasmExceptions(true)` on the `CVR.Wasmtime` config) |
| Threads | Not enabled |

## Memory

There is no memory limit or store limiter configured, so Wasmtime's defaults apply and a runaway `memory.grow` is bounded only by Wasmtime's own limits and the host process.

## Guards

The generated bindings send several Unity members through guard classes in the `WasmScripting` namespace (the CCK ships copies of them). A violation throws `InvalidOperationException`, which your script sees as an ordinary exception.

| Guard | What it enforces |
| --- | --- |
| `WasmTextureGuards` | Texture dimensions up to 16384 per axis and at most 1 GiB per texture or render texture. Uninitialized texture creation (`createUninitialized: true`) is refused. `RenderTexture.GetTemporary` results are tracked and released on world unload. |
| `WasmShaderGuards` | `Shader.SetGlobal*` only accepts property IDs from `Shader.PropertyToID` for names starting with `_CCK`, `_AudioTexture` or `_Udon`. Written globals are reset on world unload. |
| `WasmGlobalStateGuards` | `Physics.gravity` and `Physics2D.gravity` magnitude capped at 1000; shadow distance clamped to 0 to 10000 and cascade splits to 0 to 1; values must be finite; NavMesh data, links and agent settings created by scripts are tracked. |
| `WasmEngineGuards` | `Light.cullingMask` always clears layers 13 to 15 (mask `57344`). `AudioClip.Create` needs 1 to 8 channels, 1000 to 192000 Hz, and at most 48,000,000 samples times channels. `AddComponent<AudioSource>` routes the source to the world SFX mixer group. `Destroy` removes the object from the content's cleanup list. |
| `WasmInputGate` | `Input.GetKey`, `GetAxis`, `GetMouseButton` and friends return default values while `WasmInputGate.BlockInput` is set. |

:::note[Coming in public-nightly]
Since build 27458709 (2026-12-17), `AudioSource.PlayClipAtPoint` registers its temporary source with the game's audio system. A world script's clip gets world priority, and a prop script's clip gets prop priority, is always spatialized and is flagged for the 80 m prop range limit. An avatar script's call still fails the access check and plays nothing.
:::

When a world unloads, `WorldManager` calls `WasmGlobalStateGuards.RestoreAll()`. That resets `Time.timeScale` to 1 and gravity to `(0, -9.81, 0)`, restores the 2D layer collision masks and the shadow settings, and removes any NavMesh data, links and agent settings the script created.

Most of the guarded members are world-only anyway, as listed in [Architecture](architecture.md#what-only-the-world-linker-has).

## File storage

The full API is on [File Storage](file-storage.md). The limits are:

| Limit | Value |
| --- | --- |
| Default quota | `4194304` bytes (4 MB) per world (`WorldPermissions.FileStorageStorageLimit`). The user can change the quota on the world permissions page. |
| Permission | Requires the world permission `FileStorageApiAllowed`, and the API exists only in the world linker. Creating a file in the current game build also needs `FileStorageReadRawFiles`. |
| File names and count | `MaxFileNameCharacterLimit` is 100 and `MaxFileLimit` is 1000 files (`FileStorageManager`). Characters from `Path.GetInvalidFileNameChars()` are removed before the length check. |

## Networking

These constants come from `WasmNetworkManager`; [Networking](networking.md) explains how the queue and batching use them.

| Constant | Value | Meaning |
| --- | --- | --- |
| `MaxBytesPerSecond` | 8192 | Sustained send rate per VM. The sent-bytes counter drains at this rate. |
| `MaxBytesSendSpike` | 32768 | A batch is held back while it would push the counter above this. |
| `MaxBytesQueued` | 262144 | Messages are dropped when the per-VM queue would exceed this. |
| `MaxBatchBytes` | 8128 | Largest batch. A single message plus 15 bytes of headers must fit, so payloads above 8113 bytes are dropped. |

## Startup cost

The first CCK build on a machine downloads the .NET SDK, the WASI SDK and the CCK WASM module into the CVR build tools folder, and later builds reuse them. The client side works the same way: on first load it compiles the module and writes a serialized copy to the cache, and later loads deserialize that copy, which is much faster.

## Things to avoid

| Avoid | Why, and what to do instead |
| --- | --- |
| Long loops in a single event | On props and avatars 50 ms is the hard ceiling per call, and a drained bucket gives you 2 ms. |
| Allocating large arrays every frame | Guest memory grows and never shrinks. |
| Many host calls per frame per behaviour | Each one is a host transition. Cache values and batch the work. |
| Polling every player every frame | Keep your own list from `OnPlayerJoined` and `OnPlayerLeft`. |

## Source

| Type | Covers |
| --- | --- |
| `WasmVM` | Compute bucket and trap handling. |
| `WasmManager` | Feature flags and the epoch timer thread. |
| `WasmTextureGuards`, `WasmScripting.WasmShaderGuards`, `WasmScripting.WasmGlobalStateGuards`, `WasmScripting.WasmEngineGuards`, `WasmScripting.WasmInputGate` | Guards. |
| `WasmNetworkManager` | Networking constants. |
| `FileStorageManager` | File count and name limits. |

## Related

[Architecture](architecture.md) shows where the timer and the linkers live, [Runtime Lifecycle](runtime-lifecycle.md) lists which calls draw from the bucket, and [Performance](performance.md) covers how to stay inside the budget.
