---
title: WASM CCK Changelog
description: Full history of the CVR WASM CCK from the first test preview to 4.0.3-Preview.2-WASM, cross-checked against the shipped packages.
tags: [wasm, changelog, history]
---

Every CVR WASM CCK build released on the closed-testing branch is recorded here, from the `Preview.N-WASM.M` and `Release-WASM.M` builds through the `4.0.2 Preview.N` and `4.0.3` builds (newest: `4.0.3-Preview.2-WASM`). 4.0.2 Preview.3 rewrote the binder and breaks previously built content, so read that entry before you upgrade.

Each entry shows the changelog the developers posted and the Steam build ID when there was one. Steam branch keys are redacted, while branch names and build IDs are kept. Entries tagged **[verified]** or **[unposted]** are observations from cross-checking the package contents against the developers' chat posts.

## Versions

| Page | Covers |
| --- | --- |
| [4.0.3 builds](./4-0-3.md) | 4.0.3-Preview.2-WASM (newest) |
| [4.0.2 builds](./4-0-2.md) | Preview.1 to Preview.3-Wasm.44 |
| [4.0.1 builds](./4-0-1.md) | Release-WASM.35 to Release-WASM.38 |
| [4.0.0 Release builds](./4-0-0-release.md) | Release-WASM.28 to Release-WASM.34 |
| [4.0.0 Preview builds](./4-0-0-preview.md) | Preview.11.WASM.1 to Preview.27-WASM.27 |

## At a glance

| Version | Build ID | Headline |
| --- | --- | --- |
| Preview.11.WASM.1 | none | First drop. Wasm module auto-downloaded + method-call into WASM via `[ExternallyVisible]`. |
| Preview.11-WASM.2 | none | Local testing + Play Mode testing fix, menu item to create WasmBehaviour. |
| Preview.11-WASM.3 | none | Interactable ↔ WASM method calls actually work. |
| Preview.11-WASM.4 | 20022802 | Brought in develop changes, fixed `WasmScriptingBridge` initialization. |
| Preview.11-WASM.5 | 20023329 | `OnBecameVisible/Invisible` events hooked, LocalPlayer `GetPosition/GetRotation`. |
| Preview.11-WASM.6 | none | Fixed world builds corrupting lightmap data. Added project descriptor, possible Linux support. |
| Preview.12-WASM.8 | none | `CCKWasmProjectDescriptor` component ships. Verbose Wasm build toggle. |
| Preview.12-WASM.9 | none | Regenerated binder links. |
| Preview.12-WASM.10 | (NAK 20249206) | LocalPlayer `Get/Set` properties; source generator fixes. |
| Preview.12-WASM.12 | none | Portal events, bound `CustomRenderTexture` / `Texture2DArray` / `Texture3D`. Reflection-free WasmBehaviour init. |
| Preview.12-WASM.13 | 20599241 | Fixed serialization of `List<Object>` and `List<WasmBehaviour>`. |
| Preview.12-WASM.14 | 20599241 | **Permissions system introduced.** Binding exceptions forwarded into VM. Struct serialization. |
| Preview.12-WASM.15 | none | Editor attributes omitted from WASM module unless `UNITY_EDITOR_ATTRIBUTES` define is set. |
| Preview.13-WASM.16 | 20913710 | `WasmBehaviour` with `Instantiate`/`AddComponent`/`GetComponent`. CVR Input API. FileStorage dir creation. |
| Preview.13-WASM.17 | 20940079 | Fix VR inputs + FileStorage nullptr file. |
| Preview.13-WASM.18 | 21097861 | `GraphicsBuffer`, `GeometryUtility`, `CVRCamera` bindings. Content-context scripting defines. |
| Preview.13-WASM.18.1 | none | Newtonsoft.Json assembly conflict fix. |
| Preview.16-WASM.18.1 | none | Fix uploading in Unity 2022 versions. |
| Preview.16-WASM.19 | none | `Unity.Mathematics` added. Multi-partial serializable types. Reflection-free behaviour. |
| Preview.16-WASM.20 | none | Inheritance chains to WasmBehaviour + `Object.Instantiate` reflection-free fixes. |
| Preview.16-WASM.20.1 | none | Game events fix. |
| Preview.16-WASM.20.2 | none | All WasmBehaviour events fix. |
| Preview.16-WASM.21 | none | Serialization rework + test framework. UnityEvent serialization on WasmBehaviours. |
| Preview.22-WASM.22 | 22346714 | **`WorldPermissions` API.** User-Identity gate on Username/UserId. Handle manager rework. Fuel → epoch interruption. |
| Preview.27-WASM.23 | 22724834 | Prop collision exclude-layer APIs. |
| Preview.27-WASM.24 | 22727107 | `WasmUtils` API (context queries). Unity-side binding exception logging. |
| Preview.27-WASM.25 | 22791065 | LocalPlayer `IgnoreCollision`, `SetHeadHiddenCamera`, `Respawn`. WorldSettings API. Removed dead FileStorage permission stubs. |
| Preview.27-WASM.26 | 22792582 | LocalPlayer `SetPositionAndRotation`, `SignalDiscontinuity`. Networking server-time methods. |
| Preview.27-WASM.27 | 22810120 | **Breaking:** CVR APIs properties → `Get*()` methods. `CVR.Avatar` bindings live. Username freed from User-Identity gate. |
| Release-WASM.28 | none | **First Release-tagged WASM CCK.** All exceptions wrapped in `ScriptException` with source file/line, offending line preview, and per-frame call stack. Runtime module bumped 0.0.65 → 0.0.66. |
| Release-WASM.29 | none | Fix: exception handling broke on projects with a lot of code. Runtime module 0.0.66 → 0.0.67. |
| Release-WASM.30 | none | Fix: Unity math types were broken. Runtime module 0.0.67 → 0.0.68. |
| Release-WASM.31 | 23402374 | **First surface change since .28.** Bound `JointSpring`, `WheelCollider`, `WheelFrictionCurve`, `WheelHit`, and the `RequireComponent` attribute. Reworked Unity event rewiring for properties on the target Behaviour. Runtime module 0.0.68 → 0.0.71. |
| Release-WASM.32 | none | **CCK base version 4.0.0 → 4.0.1.** Serializer overhaul: proper Unity fake-null handling, references now carry a `.Value` wrapper. New preview-filename generator (`PreviewNumber`). `CVRLineRendererHelper` `[AddComponentMenu]` label fix. Runtime module 0.0.71 → 0.0.72. |
| Release-WASM.33 | none | **Hotfix.** Serializer's `return` on null became `continue`: lists with a null element were truncating at the null (silent save-data corruption). Build processor pre-serializes every `WasmBehaviour` once into a dict instead of inline per target. CCK-editor only; runtime module stays at 0.0.72. |
| Release-WASM.34 | none | `AnimationCurve` and `Gradient` references survive `WasmBehaviour` serialization. Runtime module 0.0.72 → 0.0.73. |
| Release-WASM.35 | none | Filename moves to `4.0.1`. Build processor keeps the original component until references are remapped. UnityEvent field-index fix. |
| Release-WASM.36 | none | **Breaking (source):** `LocalPlayer` movement members move to the new `LocalPlayer.CharacterController` API (about 140 members). Runtime module 0.0.75. |
| Release-WASM.38 | none | **Breaking (source):** `BufferReaderWriter` split into `BufferReader` / `BufferWriter` with a new wire format. Network budget x4. Camera render callbacks. `GetComponent(string)` removed. Runtime module 0.0.81. |
| 4.0.2 Preview.1 | 24425111 | CCK 4.0.2, `CCK_WASM_` filename. TMP dropdown/input field and UGUI `Selectable`/`Slider`/`Toggle` bindings. Old `LocalPlayer` host functions removed. `CVRContentPlacard`. FileStorage hardening. |
| 4.0.2 Preview.2 | 25082814 | CCK-only. World builds no longer need Force Text serialization; binary-scene lighting data cloning. |
| 4.0.2 Preview.3 | 25084587 | **Breaking: binder rewrite.** Separate World and Prop linkers, every host function renamed, UTF-8 strings, versioned handles, compute-time budget, guards, CVR-built Wasmtime binding. Old uploads must be rebuilt. |
| 4.0.2 Preview.3-Wasm.44 | 25090977 | **Breaking for props:** `GameObject.AddComponent` becomes world-only. `RenderParams` back (world-only). Object-argument `TriggerScriptEvent` fixed. Runtime module 0.0.86. |
| 4.0.3-Preview.2-WASM | not recorded | CCK 4.0.3, no binding changes. Face tracking expression entries and validation, Animator Update Mode check, new Parameter Stream types, stricter WASM build error handling, FileStorage rewrite in the CCK copy only. Runtime module stays 0.0.86. |

All `Preview.27-WASM.2x` builds shipped on the `feature_wasm` Steam branch. Earlier builds preceded the consolidation to this branch. `Release-WASM.28` is the first build to drop the `Preview.N` prefix in its filename (`CCK_4.0.0_Release-WASM.28.unitypackage`), dropping the preview branding even though the underlying APIs were still being designed. From Release-WASM.35 the filename carries `4.0.1`. The 4.0.2 line went back to preview branding as `CCK_WASM_4.0.2_Preview.N.unitypackage` and then `CCK_4.0.2_Preview.3-Wasm.44.unitypackage`. No developer changelogs were posted for Release-WASM.34 onward, so those entries come entirely from the package contents. No `Release-WASM.37` package is in the archive.

## Client builds without a CCK

These `feature_wasm` client builds were announced without a new CCK package. The CCK column is the package they were meant to be used with.

| Posted | Build ID | CCK | Change |
| --- | --- | --- | --- |
| 2025-10-08 | 20308432 | Preview.12-WASM.12 | Cleaner WasmVM setup logging. Experimental module loading from cache under Wine and Proton. A WasmBehaviour that fails to instantiate now disables only that behaviour instead of the whole VM. |
| 2025-10-30 | 20596438 | Preview.12-WASM.13 | Serialization of arrays, lists, enums and WasmBehaviours, on par with Unity. WasmBehaviours must now be `partial` and recompiled. |
| 2025-11-11 | 20735372 | Preview.12-WASM.13 | Fixed `GetAllPlayers` appending the local player incorrectly. |
| 2025-11-16 | 20813500 | Preview.12-WASM.14 | Every `Object.Instantiate` call now runs the component and UnityEvent filtering. |
| 2025-11-16 | 20814765 | Preview.12-WASM.15 | Fixed a severe slowdown when wrapping thousands of components under the script context system. |
| 2025-11-18 | 20839005 | Preview.12-WASM.15 | Objects passed as method parameters are now checked for the right scope. |
| 2025-11-19 | 20862983 | Preview.12-WASM.15 | Unity objects created at runtime (constructor or `Object.Instantiate`) are destroyed with the content. A second build that day hooked `.materials` and `.mesh` into this. |
| 2026-04-10 | 22729983 | Preview.27-WASM.24 | Per-member binding permission overrides. `GetComponent` bindings fixed in the Any owner context. Read-only `Transform` and `Camera` bindings opened to Any scope. |
| 2026-05-15 | 23246067 | Release-WASM.30 | Up to date with the latest nightly. |
| 2026-05-25 | 23391138 | Release-WASM.30 | Up to date with the latest nightly, plus a faster object to index map in the VM. |
| 2026-06-19 | 23814647 | Release-WASM.34 | Up to date with the latest stable. |
| 2026-06-30 | 23975742 | Release-WASM.34 | Up to date with the latest stable. |
| 2026-08-07 | 24597916 | 4.0.2 Preview.1 | Synced with public scripting. |
| 2026-08-29 | 24982377 | 4.0.2 Preview.1 | Built with GS2, so it cannot join players on any other branch. |
| 2026-11-02 | 26382578 | 4.0.2 Preview.3-Wasm.44 | Rebuilt with the latest develop changes (GS2). Shows the Unity splash screen. |
| 2026-11-24 | not posted | 4.0.2 Preview.3-Wasm.44 | Synced with `public-scripting` for GS2. Content built before the 4.0.2 binder change must be rebuilt. |
| 2026-11-27 | not posted | 4.0.2 Preview.3-Wasm.44 | Synced with the latest nightly. Temporary Unity 2022 WASM bindings for anything removed in the Unity 6 client upgrade. |

## Public-scripting client builds

These `public-scripting` client builds shipped without a new CCK package and without a developer post, so each entry describes what the game build itself does differently.

### 2027-01-01

Build 27823568 keeps the same WASM API and CCK 4.0.3-Preview.2-WASM. See the [2026.6.1 audio fixes](/releases/2026-6-0#hotfix-202661).

### 2026-12-31

Build 27800895, used with CCK 4.0.3-Preview.2-WASM. No binding changes. The Scripts content filter now removes WASM scripts from avatars and props on clients that filter them, and the avatar point getters follow a remote player's Lookalike. See [4.0.3 builds](./4-0-3.md#game-build-27800895).

### 2026-12-20

Build 27542724, used with CCK 4.0.3-Preview.2-WASM. `AudioSource.SetSpatializerFloat` is no longer bound, and the `priority` and `spatialize` setters become world-only. See [4.0.3 builds](./4-0-3.md#game-build-27542724).

## Notes

**Dev post** sections quote the developer announcements from CVR's closed-testing channel, preserved as the builds shipped. There is no upstream official changelog file for the WASM CCK; these posts are the only linear record.

**[verified]**, **[unposted]**, and **[correction]** tags mark observations that don't come from the dev posts but from inspecting the shipped builds and the current game build. Where the post and the shipped bits disagree, the bits win and the disagreement is called out. Steam branch keys are intentionally omitted. Branch names (`WASM`, `NAK`, `feature_wasm`) and Build IDs are preserved.

## Related

[API Conventions](../api-conventions.md) describes the current state the refactors converged on, [Architecture](../architecture.md) shows what the runtime looks like today, and the [Validator](../validator.mdx) is an interactive check against the current surface snapshot.
