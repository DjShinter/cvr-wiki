---
title: 4.0.0 Release builds
description: WASM CCK builds from 4.0.0 Release-WASM.28 to Release-WASM.34.
tags: [wasm, changelog, history]
---

These are the `Release-WASM.N` builds of CCK 4.0.0. The biggest change in this range is Release-WASM.32, which overhauled the serializer.

## 4.0.0-Release-WASM.28

First build released as `CCK_4.0.0_Release-WASM.28.unitypackage` (no `Preview.N` prefix). Branch and Build ID were not posted in the announcement.

**Dev post:** Exceptions now possibly make sense. All exceptions are now wrapped in a `ScriptException` which provides a better `ToString`. Output now includes the source file path, line number, the offending source line, and a per-frame call stack:

```text
KeyNotFoundException: Given key was not present in the dictionary
  at Namespace.Script.DoUpdate (C:/Projects/Game/Assets/Script.cs:45)
    'int value = dict[key];'
  at Namespace.Script.Update (C:/Projects/Game/Assets/Script.cs:23)
    'DoUpdate();'
```

**[verified]** Diffing `CCK_4.0.0_Preview.27-WASM.27.unitypackage` against `CCK_4.0.0_Release-WASM.28.unitypackage`, the only meaningful CCK source change is in `WasmBuildUtility`:

```diff
- private const string CCKWasmModuleVersion = "0.0.65";
+ private const string CCKWasmModuleVersion = "0.0.66";
```

The CCK is just pinning the new runtime module version. The exception-wrapping logic itself lives in the auto-downloaded WASM module (`%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`), not in the CCK package, so there is no `ScriptException` in the package source to look at.

All other content-hash differences (~194 `*Links` files plus `RegisterLinks.TMPro`) are binder regeneration artifacts. Line-by-line they're identical to WASM.27; only file metadata moved. No files were added or removed between WASM.27 and WASM.28: the file count holds at 1135 entries on both sides.

**[unposted]** The package nomenclature changed from `CCK_4.0.0_Preview.27-WASM.27.unitypackage` to `CCK_4.0.0_Release-WASM.28.unitypackage`. The dev announcement did not call this out, but it's the first build in the archive without a `Preview.N` prefix.

## 4.0.0-Release-WASM.29

Posted 2026-05-12 by Exterrata. No branch or Build ID given.

**Dev post:** Fixed the exceptions stuff breaking when your project has too much code.

This follows up on the `ScriptException` work shipped in WASM.28, where large guest modules tripped up the new exception wrapper.

**[verified]** Diffing `CCK_4.0.0_Release-WASM.28.unitypackage` against `CCK_4.0.0_Release-WASM.29.unitypackage`, the only changed file is `WasmBuildUtility`:

```diff
- private const string CCKWasmModuleVersion = "0.0.66";
+ private const string CCKWasmModuleVersion = "0.0.67";
```

There is **zero** `*Links` regeneration this time. The binder surface is byte-for-byte identical to WASM.28 (for example, the `AnimatorLinks` hash is unchanged). 0 files added, 0 removed; 1135 entries on both sides. The fix lives entirely in the runtime module `0.0.67`, which the CCK pins.

## 4.0.0-Release-WASM.30

Posted 2026-05-12 by Exterrata (≈3 hours after WASM.29). No branch or Build ID given.

**Dev post:** Fixed a lot of issues with Unity math types being broken.

This targets the `Unity.Mathematics` types (`float3`, `quaternion`, etc.) added to the module back in Preview.16-WASM.19, whose marshalling between guest and host had regressed.

**[verified]** Diffing `CCK_4.0.0_Release-WASM.29.unitypackage` against `CCK_4.0.0_Release-WASM.30.unitypackage` shows the same shape as the .28 → .29 step. Only `WasmBuildUtility` changes:

```diff
- private const string CCKWasmModuleVersion = "0.0.67";
+ private const string CCKWasmModuleVersion = "0.0.68";
```

Zero binder regen, 0 files added/removed, 1135 entries. The fix is in runtime module `0.0.68`.

**[observed]** WASM.28, .29, and .30 are all pure runtime-module bumps (`0.0.66` → `0.0.67` → `0.0.68`). The CCK package source is functionally inert across the three except for the one-line version pin, which means the [Bindings Surface](/wasm/api/bindings-surface/) snapshot tagged for WASM.28 remains accurate for .29 and .30. WASM.31 (below) is the first build since .28 to actually change the bound surface.

## 4.0.0-Release-WASM.31

Branch: `feature_wasm`, Build ID: **23402374**. Posted by NotAKid.

**Dev post:** Bound the types `UnityEngine.JointSpring`, `UnityEngine.WheelFrictionCurve` and `UnityEngine.WheelCollider`, and the `UnityEngine.RequireComponent` attribute. Reworked Unity event rewiring to correctly handle cases where the target property exists on the target `Behaviour` itself. This really only mattered for targeting `enabled`; several unsupported events will now no-op instead of rewiring into a broken state.

**[verified]** Diffing `CCK_4.0.0_Release-WASM.30.unitypackage` against `CCK_4.0.0_Release-WASM.31.unitypackage` shows **3 files added**:

| File | Notes |
| --- | --- |
| `JointSpringLinks` | Auto-generated; registered via `JointSpringLink.BindFunctions` in `RegisterLinks.UnityEngine`. |
| `WheelColliderLinksManual` | Hand-written. Also where `WheelFrictionCurve` is bound, which is why there's no separate `WheelFrictionCurve` file. |
| `WheelHitLinksManual` | Hand-written. The struct `WheelCollider.GetGroundHit` returns; **not** named in the dev post but shipped alongside. |

So the bound surface gains **4** types (`JointSpring`, `WheelCollider`, `WheelFrictionCurve`, `WheelHit`), not 3; see [Bindings Surface](/wasm/api/bindings-surface/), now 285 → 289.

**Meaningful source changes** beyond the regen: `WasmBuildProcessor` (the event-rewiring rework), `BindingManager` + `TypeMap` + `WasmAccessManager` (registration/access for the new types and the `RequireComponent` attribute), `RegisterLinks.UnityEngine` / `RegisterLinks.CVR`, and a new CCK component `ABI.CCK.Components.CVRWheelController` in `Assembly-CSharp.dll` that consumes `WheelFrictionCurve`.

126 `*Links` files were regenerated: type IDs shift when new types are inserted, so the binder re-emits. 0 files removed; entries 1135 → 1138. The runtime module pin moved `0.0.68` → **`0.0.71`** (skipping `0.0.69`/`0.0.70`, internal iterations).

**[observed]** `WheelCollider` and `WheelHit` are bound as **manual** shims (`*LinksManual`), like `Debug` / `GameObject` / `GraphicsBuffer` / `Object`. The source generator can't auto-bind them (WheelCollider has overloaded/`out`-param methods such as `GetGroundHit(out WheelHit)`). `RequireComponent` is an attribute, not a callable type, so it doesn't appear in the type list but is now recognised by the build's component-requirement validation.

## 4.0.0-Release-WASM.32

No `Build ID` posted in the announcement. The dev post was not retained verbatim; this section is reconstructed from the package diff against WASM.31.

**Observed changes** (full list from diffing `CCK_4.0.0_Release-WASM.31.unitypackage` against `CCK_4.0.0_Release-WASM.32.unitypackage`):

**CCK base version `4.0.0` → `4.0.1`.** In `CVRCommon`:

```diff
- public const string BaseVersion = "4.0.0";
- public const string ReleaseType = ReleaseTypes.Release /*+ ".26"*/;
+ public const string BaseVersion = "4.0.1";
+ public const string ReleaseType = ReleaseTypes.Release;
+ public const int PreviewNumber = 1;
```

The old static property `CCK_UNITYPACKAGE_NAME` was replaced with a `GetUnityPackageName(bool isWasm = false)` method that adds a `_WASM` suffix when called from the WASM tooling and a `.<PreviewNumber>` suffix for `Preview` release types. So the **next preview-tagged build** could ship as `CCK_WASM_4.0.1_Preview.1.unitypackage` instead of the historical `CCK_4.0.0_Preview.N-WASM.M.unitypackage` shape. The current `Release` builds keep the `CCK_4.0.0_Release-WASM.<n>.unitypackage` filename because `ReleaseType == Release` takes the no-preview-number branch.

**`WasmSerializer` rewritten** for Unity null-equality semantics. Object-typed fields now go through:

```csharp
bool isNull = obj is UnityEngine.Object unityObj ? unityObj == null : obj == null;
data.AddRange(BitConverter.GetBytes(isNull));
if (isNull) return;
```

(Note the `return` here; WASM.33 below changes it to `continue`.) The previous implementation cast directly to `UnityEngine.Object` and used `obj == null`, which silently passed Unity's destroyed-but-not-null sentinel through serialization.

**`WasmSerializedObject` restructured** (~40 line diffs). References are now wrapped; see the build processor change below for evidence.

**`WasmBuildProcessor` reference rewiring.** The `serializedObject.references[i]` array now exposes wrapped entries with a `.Value` property; the rewrite code goes:

```diff
- Object reference = serializedObject.references[i];
- if (reference is WasmBehaviour && replacementMap.TryGetValue(reference.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
-     serializedObject.references[i] = runtimeBehaviour.Item2;
+ object reference = serializedObject.references[i].Value;
+ if (reference is WasmBehaviour b && replacementMap.TryGetValue(b.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
+     serializedObject.references[i].Value = runtimeBehaviour.Item2;
```

The cast widens to `object`, the instance ID is read off the resolved `WasmBehaviour b`, and the assignment goes through `.Value`. Reads of the field by a downstream consumer (the runtime that loads the serialized object) need the same `.Value` indirection.

**`CVRLineRendererHelper` menu-label fix:**

```diff
- [AddComponentMenu("ChilloutVR/CVR Leg")]
+ [AddComponentMenu("ChilloutVR/CVR Line Renderer Helper")]
```

This fixes a copy-paste-from-`CVRLeg` typo from an earlier release.

**`WasmSourceGenerator.dll`** was updated (binary; can't textual-diff). It likely tracks the new `.Value` wrapper and the serializer changes.

These files differ by hash but are line-identical (regen noise, no code change): `RegisterLinks.UnityEngine`, `RegisterLinks.CVR`, `TypeMap`, `WheelColliderLinksManual`, `WheelHitLinksManual`, `CVRParameterStream`, `CCK_CVRParameterStreamEditorEntries`.

The runtime module pin moved `0.0.71` → **`0.0.72`** (single increment this time). 127 `*Links` files were regenerated. 0 files added, 0 removed; entries hold at 1138.

**[observed]** The binding surface is unchanged from WASM.31: no `*Links` added or removed. The [Bindings Surface](/wasm/api/bindings-surface/) page tagged for WASM.31 (289 types) is still accurate.

## 4.0.0-Release-WASM.33

Hotfix on top of WASM.32. No `Build ID` posted; dev post not retained verbatim.

**Observed changes** (2 files, line-identical diff):

**`WasmSerializer`: `return` → `continue` bug fix.** WASM.32's null-handling used `return` inside the per-element loop bodies of array/list serialization paths:

```diff
- if (isNull) return;
- if (element == null) return;
+ if (isNull) continue;
+ if (element == null) continue;
```

With `return`, the first null element in a list aborted the *entire* serialization, so every subsequent element silently never got written. Any save data with a null inside an array would be truncated at the null. `continue` skips just that element. **This is the single most user-visible change** of .32/.33: anyone whose save data appeared to be losing entries after upgrading to .32 had this bug.

**`WasmBuildProcessor`: pre-serialize all behaviours once, then look up.** Was:

```csharp
// Pass eventContext to serializer
dst.serializationData = WasmSerializer.SerializeBehaviour(src as IWasmSerialized, eventContext);
```

inline at each target. Now:

```csharp
Dictionary<int, WasmSerializedObject> serializedData = new();
foreach (WasmBehaviour behaviour in GetAllComponents<WasmBehaviour>())
    serializedData[behaviour.GetInstanceID()] = WasmSerializer.SerializeBehaviour(behaviour as IWasmSerialized, eventContext);
...
dst.serializationData = serializedData[src.GetInstanceID()];
```

Each behaviour is serialized exactly once and reused. This removes redundant work and any chance of inconsistency between targets if serializer state was non-deterministic.

**[verified]** The runtime module pin **stays at `0.0.72`**: `WasmBuildUtility` is untouched. WASM.33 is purely a CCK-editor patch; no new runtime build is needed to consume the fixes.

**[observed]** Binding surface unchanged from WASM.31/.32. Bindings Surface page snapshot remains accurate.

## 4.0.0-Release-WASM.34

Posted by Exterrata on 2026-06-13, no Build ID.

**Dev post:** Actually fixes serializing `UnityEngine.AnimationCurve` this time. This is a breaking change: all WASM content needs to be rebuilt.

Two files changed.

**[verified]** **`AnimationCurve` and `Gradient` references serialize properly.** `WasmSerializedObject.ReferenceEntry` gains dedicated `[SerializeField]` slots for `AnimationCurve` and `Gradient`, and two new `ReferenceKind` values. Before this, those values fell into the `[SerializeReference]` managed-object slot, which Unity does not store for these types (the source comment calls it "yet more unity edge cases"). If curve or gradient fields on your `WasmBehaviour` came back empty at runtime, this is the fix.

The runtime module pin moved `0.0.72` → **`0.0.73`**.
