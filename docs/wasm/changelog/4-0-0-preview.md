---
title: 4.0.0 Preview builds
description: WASM CCK builds from 4.0.0 Preview.11.WASM.1 to Preview.27-WASM.27.
tags: [wasm, changelog, history]
---

These are the closed-testing preview builds, from the first WASM drop to the last `Preview.27` build. The newest entries are at the bottom.

## 4.0.0-Preview.11.WASM.1

First build handed to the WASM closed testing group.

**Dev post:**

Added the `CVRDataStore` component (not bound to anything; modder-only). `TimeSinceAFK` was added to `CVRParameterStream` and `DisplayGroupDetailPage` to `CVRInteractable`. The build panel gained a pano preview, and portal capture was reworked for the new depth portal panoramics. VRAM usage validation is skipped for Worlds.

Fixed the `CVRInteractable` conflicting network-id autofix. The upload procedure got tweaks (per-file server-side status, a new upload endpoint supporting variable updates and partial uploads). Test mode was refactored so content is processed before lifetime events. Fixed an LTCGI adapter error with the latest LTCGI.

**WASM:**

Fixed testing in Play Mode. `CVRInteractable` can method-call into WASM: invoke `TriggerScriptEvent` on your `WasmBehaviour` with the method name; methods must carry `[ExternallyVisible]`. The WASM module is now auto-downloaded and extracted into `%APPDATA%` (`%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/` in later versions).

**[verified]** Ships with Wasmtime 22.0.0 (`Packages/Wasmtime.22.0.0/`). Native libs for Windows, Linux, macOS-x64, macOS-arm64.

## 4.0.0-Preview.11-WASM.2

**Dev post:**

Fixed not being able to local-test or Play-Mode-test Worlds due to original scenes being unloaded. **WASM:** a `MenuItem` creates a `WasmBehaviour` from a basic template.

## 4.0.0-Preview.11-WASM.3

**Dev post:**

**WASM:** updated the module so using Interactable actually works.

## 4.0.0-Preview.11-WASM.4

Branch: WASM · Build ID: **20022802**.

**Dev post:**

Delay `EnvConfig` to prevent a crash when switching build target during editor startup. **WASM:** potentially fixed world builds not initializing WASM correctly (local testing and normal uploads).

**[verified]** Brought `WasmScriptingBridge` initialization back online (referenced by later events code).

## 4.0.0-Preview.11-WASM.5

Branch: WASM · Build ID: **20023329**.

**Dev post:**

`OnBecameVisible` and `OnBecameInvisible` are hooked up. `LocalPlayer.GetPosition()` and `GetRotation()` were added.

## 4.0.0-Preview.11-WASM.6

**Dev post:**

Fixed world builds corrupting lightmapping data of the target scene. **WASM:** added the project descriptor component. Possible Linux support (untested).

## 4.0.0-Preview.12-WASM.8

Skipping 7 (never shipped publicly per the archive).

**Dev post:**

**WASM:** fixed `CCKWasmProjectDescriptor`. Add it to the content root for the debugging toggle, forced script inclusion, project-defines and the external project directory override. More Linux support fixes. A "Verbose Wasm Build" option was added.

## 4.0.0-Preview.12-WASM.9

**Dev post:**

**WASM:** regenerated links with the fixed `WasmBinder`. Updated the module version.

## 4.0.0-Preview.12-WASM.10

Branch: NAK (temporary) · Build ID: **20249206**.

**Dev post:**

Added `LocalPlayer.Get/SetVelocity` and `LocalPlayer.Get/Set` properties (position, rotation, velocity).

Serializer source-generator fixes: namespaced `WasmBehaviour`s now work, instance auto-properties no longer confuse the serializer, and the AssetBundle build failure caused by "unserializable types" in the generated shadow class is fixed.

**[context]** This temporarily shipped on a `NAK` branch because the WASM branch build config had regressed.

## 4.0.0-Preview.12-WASM.12

Skipping 11.

**Dev post:**

Added the `OnPortalCreated(Portal portal)` and `OnPortalDestroyed(Portal portal)` events. Bound `CustomRenderTexture`, `Texture2DArray` and `Texture3D`.

Reworked WasmBehaviour initialization, deserialization and method calling, which **no longer requires reflection** on the module side. Added an `Enable Reflection` toggle on the project descriptor as an escape hatch.

## 4.0.0-Preview.12-WASM.13

Branch: WASM · Build ID: **20599241**.

**Dev post:**

Fixed serialization of `List<Object>` and `List<WasmBehaviour>`.

## 4.0.0-Preview.12-WASM.14

Branch: WASM · Build ID: **20599241** (reused).

**Dev post:**

**Permissions system introduced.** Some existing behaviour broke intentionally (for example `Instantiate` on props and avatars); most was unintentional because default permissions weren't appropriate for every binding yet.

Exceptions thrown from bindings no longer kill the VM: they're forwarded into the guest and thrown there. Struct serialization was added (it had been overlooked). Fixed the `[SerializeField]` attribute not working properly.

## 4.0.0-Preview.12-WASM.15

**Dev post:**

Fixed serialization of `sbyte` failing. Unity Editor-only attributes (`ColorUsage`, `HideInInspector`, `Property`, `Space`, `Tooltip`, `Header`) are no longer included in the built WASM module; they are gated behind the `UNITY_EDITOR_ATTRIBUTES` define for opt-in.

## 4.0.0-Preview.13-WASM.16

Branch: WASM · Build ID: **20913710**.

**Dev post:**

`WasmBehaviour` handling with `Instantiate`, `AddComponent` and `GetComponent`. Fixed `GetComponent` not returning an object whose actual type matched the retrieved component.

**`CVRInput` API added.** WASM has its own input module; world and self-avatar scripts can set inputs. Fixed `FileStorage` not creating its working directories.

## 4.0.0-Preview.13-WASM.17

Branch: WASM · Build ID: **20940079**.

**Dev post:**

Fixed VR inputs not working with the WASM input module. Fixed `FileStorage` returning a file with a null pointer.

## 4.0.0-Preview.13-WASM.18

Branch: WASM · Build ID: **21097861**.

**Dev post:**

Fixed `GraphicsBuffer` bindings (needed for compute shaders). Added `GeometryUtility` and `CVRCamera` bindings. Added defines for running Avatar, Prop and World contexts (`CVR_SCRIPTING_CONTEXT_{AVATAR,PROP,WORLD}`).

## 4.0.0-Preview.13-WASM.18.1

**Dev post:**

Fixed the `Newtonsoft.Json` assembly bundled in the CCK conflicting with other `Newtonsoft.Json` assemblies.

## 4.0.0-Preview.16-WASM.18.1

**Dev post:**

Fixed uploading in Unity 2022 versions.

## 4.0.0-Preview.16-WASM.19

**Dev post:**

`Unity.Mathematics` was added to the WASM module. Fixed serializable types with multiple partial definitions breaking the module. Fixed the "reflection must be enabled" requirement for several runtime paths.

## 4.0.0-Preview.16-WASM.20

**Dev post:**

Fixed behaviours that don't directly inherit `WasmBehaviour` not working. Fixed `Object.Instantiate` not having the no-reflection fixes.

## 4.0.0-Preview.16-WASM.20.1

**Dev post:**

Fixed game events not working.

## 4.0.0-Preview.16-WASM.20.2

**Dev post:**

Fixed all `WasmBehaviour` events not working.

## 4.0.0-Preview.16-WASM.21

**Dev post:**

Reworked serialization, with a test framework in place to catch regressions. Added `UnityEvent` serialization on `WasmBehaviour`s, usable **only inside your own code** and intended for drag-and-drop prefabs that non-WASM users can hook up. Fixed `GetComponent` methods without the no-reflection fix.

## 4.0.0-Preview.22-WASM.22

Branch: WASM · Build ID: **22346714**.

**Dev post:**

Added `ISerializableCallbackReceiver` (OnBeforeSerialize / OnAfterDeserialize) events.

**`WorldPermissions` API added.** Query current permissions and request changes once per session. The `OnWorldPermissionsChanged` WasmBehaviour event was added. **`UserId` and `Username` are gated behind the User Identity permission.** File Storage is gated behind the File Storage, Read Raw Files and File Storage Limit permissions. The world file-storage path moved to `AppData\Local\ChilloutVR\WorldData\[guid]\LocalStorage`. A World Permissions UI was added (World Details menu, then Permissions). Worlds can prompt once per session via `WorldPermissions.RequestPermissions(...)`.

Network players are now handled by DarkRift client ID instead of player GUID hash. Handle management for the WASM access manager was rebuilt. **VM limiting switched from Wasmtime fuel to epoch interruption** (better performance). A serialization refactor simplifies the implementation and removes magic numbers.

## 4.0.0-Preview.27-WASM.23

Branch: `feature_wasm` · Build ID: **22724834**.

**Dev post:**

Three new **Prop** APIs are exposed for World use: `SetCollisionExcludeLayers(LayerMask mask)`, `GetCollisionExcludeLayers()` and `ResetCollisionExcludeLayers()`. They were also built for Avatars, but not yet bound properly.

## 4.0.0-Preview.27-WASM.24

Branch: `feature_wasm` · Build ID: **22727107**.

**Dev post:**

**`WasmUtils` API** added:

| Signature |
| --- |
| `CVRScriptObjectContext GetObjectContext()` |
| `CVRScriptScopeContext GetScopeContext(UnityEngine.Object unityObject)` |
| `CVRScriptOwnerContext GetOwnerContext()` |

Unity-side logging when an exception is thrown in a bound binding reports the binding class, so you don't need to wrap every guest call in try/catch.

## 4.0.0-Preview.27-WASM.25

Branch: `feature_wasm` · Build ID: **22791065**.

**Dev post:**

Added to **LocalPlayer** (World-only):

| Member | Notes |
| --- | --- |
| `IgnoreCollision(Collider collider, bool ignore)` | Wraps `Physics.IgnoreCollision` against all player colliders. |
| `SetHeadHiddenCamera(Camera camera, bool hideHead)` | The head-hiding system hides the local player's head when the passed camera's `OnPreCull` fires. |
| `Respawn()` | none |

A new **WorldSettings** API (World-only) adds `SetPropVisibility(bool)` and `SetPlayerVisibility(bool)` (same effect as `CVRWorld.SetPlayerPropVisibility` and `SetPlayerRemotePlayerVisibility`). Removed the dead `CanUseFileStorage` and `RequestUseFileStorage` stubs from `FileStorage`.

**[verified]** The current CCK `FileStorage` shim carries no `CanUseFileStorage` / `RequestUseFileStorage` helpers. Call `WorldPermissions.Request(new WorldPermissions { FileStorageApiAllowed = true, ... })` and gate on `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` in `OnWorldPermissionsChanged`.

## 4.0.0-Preview.27-WASM.26

Branch: `feature_wasm` · Build ID: **22792582**.

**Dev post:**

| API | Member | Notes |
| --- | --- | --- |
| **LocalPlayer** (World-only) | `SetPositionAndRotation(Vector3 position, Quaternion rotation, bool updateGround = false)` | More efficient and predictable than back-to-back `SetPosition`/`SetRotation`. Set `updateGround = true` to recalculate ground/platform attachment. |
| **LocalPlayer** (World-only) | `SignalDiscontinuity()` | Call after moving the player. Dynamics on the avatar and remote-player interpolation skip the in-between movement, producing a clean "snap" for local and remote viewers. |
| **Networking** | `long GetServerStartTime()` | Unix timestamp (ms) when the server started. |
| **Networking** | `long GetServerUptime()` | Server uptime (ms). |

## 4.0.0-Preview.27-WASM.27

Branch: `feature_wasm` · Build ID: **22810120**.

> *"This build contains a bunch of breaking changes to existing APIs. As mentioned before, because we are still in the initial design & development phase, these sort of changes will occur quite often and usually require a recompile and touchup when APIs change."*

**Breaking: properties became `Get*()` methods.** Reason stated by the team: make marshalling cost obvious; the convention applies to CVR-provided APIs only, not UnityEngine or library ones. A further refactor is under discussion: postfixing all CVR APIs with `Api` (for example `PlayerApi`, `AvatarApi`, `PropApi`, `PortalApi`, `CloneApi`) to avoid naming conflicts with `UnityEngine.Avatar` and the `CVRAvatar` component.

**Prop refactor:**

| Old | New |
| --- | --- |
| `Spawner` property | `GetSpawner()` |
| `RootObject` property | `GetRootObject()` |
| `RootTransform` property | `GetRootTransform()` |
| `Name` property | `GetName()` |
| `ContentId` property | `GetContentId()` |

**Player refactor:**

| Old | New |
| --- | --- |
| `UserId` | `GetUserId()` |
| `Username` | `GetUsername()` |
| `NetworkId` | `GetNetworkId()` |
| `GameObject` | `GetGameObject()` |
| `VoicePoint` | `GetVoicePoint()` |
| `ViewPoint` | `GetViewPoint()` |

**Avatar refactor:**

| Old | New |
| --- | --- |
| `Wearer` | `GetWearer()` |
| `RootObject` | `GetRootObject()` |
| `RootTransform` | `GetRootTransform()` |
| `Name` | `GetName()` |
| `ContentId` | `GetContentId()` |

Also added on **Avatar**: `SetCollisionExcludeLayers(LayerMask)`, `GetCollisionExcludeLayers()`, `ResetCollisionExcludeLayers()`.

Other changes: the `CVR.Avatar` API and bindings are now hooked up (example: `Avatar localAvatar = LocalPlayer.PlayerObject.GetWornAvatar();`). Fixed lifetime checks not functioning properly since the access-manager handle rework. **Removed `Username` from the User Identity world-permission gate**: `GetUsername()` no longer requires `AccessUserIdentity`, while `GetUserId()` still does. Fixed Avatar, Prop and Player bindings not being wrapped in exception interop. Tweaked error logging on binding exceptions to report the binding class.
