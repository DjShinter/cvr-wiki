---
title: Mga release build ng 4.0.0
description: Mga build ng WASM CCK mula 4.0.0 Release-WASM.28 hanggang Release-WASM.34.
tags: [wasm, changelog, history]
sourceHash: "e03ccdc838fc"
---

Ito ang mga build ng CCK 4.0.0 na `Release-WASM.N`. Pinakamalaki ang pagbabago sa Release-WASM.32, kung saan binago ang pagkakagawa ng serializer.

## 4.0.0-Release-WASM.28

Ito ang unang build na inilabas bilang `CCK_4.0.0_Release-WASM.28.unitypackage` (wala nang prefix na `Preview.N`). Walang branch o Build ID sa anunsiyo.

**Post ng dev.** Mas madaling intindihin ang mga exception. Binabalot na ang lahat ng exception sa `ScriptException` na may mas malinaw na `ToString`. Kasama na sa output ang path ng source file, numero ng linya, mismong linya ng code na pumalya, at ang call stack para sa bawat frame.

```text
KeyNotFoundException: Given key was not present in the dictionary
  at Namespace.Script.DoUpdate (C:/Projects/Game/Assets/Script.cs:45)
    'int value = dict[key];'
  at Namespace.Script.Update (C:/Projects/Game/Assets/Script.cs:23)
    'DoUpdate();'
```

**[nakumpirma]** Sa paghahambing ng `CCK_4.0.0_Preview.27-WASM.27.unitypackage` at `CCK_4.0.0_Release-WASM.28.unitypackage`, ang tanging makabuluhang pagbabago sa source ng CCK ay nasa `WasmBuildUtility`.

```diff
- private const string CCKWasmModuleVersion = "0.0.65";
+ private const string CCKWasmModuleVersion = "0.0.66";
```

Itinatakda lang ng CCK ang bagong bersiyon ng runtime module. Nasa awtomatikong dina-download na WASM module (`%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`) ang code na bumabalot sa mga exception. Doon mo mahahanap ang `ScriptException`, na wala sa source ng CCK package.

Nag-iba ang hash ng laman ng iba pang file (mga 194 na `*Links` file at `RegisterLinks.TMPro`) dahil ginawa ulit ang mga ito ng binder. Pareho ang bawat linya sa WASM.27 at metadata lang ng file ang nagbago. Walang idinagdag o inalis na file sa pagitan ng WASM.27 at WASM.28. Pareho silang may 1135 entry.

**[wala sa anunsiyo]** Pinalitan ang pangalan ng package mula `CCK_4.0.0_Preview.27-WASM.27.unitypackage` ng `CCK_4.0.0_Release-WASM.28.unitypackage`. Hindi ito binanggit ng dev, pero ito ang unang build sa archive na walang prefix na `Preview.N`.

## 4.0.0-Release-WASM.29

Ipinost ni Exterrata noong 2026-05-12. Walang ibinigay na branch o Build ID.

**Post ng dev.** Inayos ang paghawak sa mga exception kapag napakaraming code sa project mo.

Karugtong ito ng pagbabago sa `ScriptException` na inilabas sa WASM.28. Pumapalya ang bagong exception wrapper kapag malaki ang guest module.

**[nakumpirma]** Sa paghahambing ng `CCK_4.0.0_Release-WASM.28.unitypackage` at `CCK_4.0.0_Release-WASM.29.unitypackage`, `WasmBuildUtility` lang ang nagbago.

```diff
- private const string CCKWasmModuleVersion = "0.0.66";
+ private const string CCKWasmModuleVersion = "0.0.67";
```

**Walang** `*Links` na ginawa ulit sa build na ito. Pareho ang bawat byte sa saklaw ng mga binding ng WASM.28 (halimbawa, pareho ang hash ng `AnimatorLinks`). Walang idinagdag o inalis na file at pareho silang may 1135 entry. Nasa runtime module na `0.0.67` ang buong pag-aayos, at iyon ang bersiyong itinakda ng CCK.

## 4.0.0-Release-WASM.30

Ipinost ni Exterrata noong 2026-05-12 (mga 3 oras pagkatapos ng WASM.29). Walang ibinigay na branch o Build ID.

**Post ng dev.** Inayos ang maraming problema sa mga math type ng Unity.

Para ito sa mga type ng `Unity.Mathematics` (`float3`, `quaternion`, at iba pa) na idinagdag sa module noong Preview.16-WASM.19. Nagkaproblema ulit ang marshalling ng mga type na ito sa pagitan ng guest at host.

**[nakumpirma]** Sa paghahambing ng `CCK_4.0.0_Release-WASM.29.unitypackage` at `CCK_4.0.0_Release-WASM.30.unitypackage`, kapareho ang nangyari noong lumipat mula .28 papuntang .29. `WasmBuildUtility` lang ang nagbago.

```diff
- private const string CCKWasmModuleVersion = "0.0.67";
+ private const string CCKWasmModuleVersion = "0.0.68";
```

Walang ginawang muli ang binder at walang idinagdag o inalis na file. May 1135 entry pa rin. Nasa runtime module na `0.0.68` ang pag-aayos.

**[naobserbahan]** Sa WASM.28, .29 at .30, bersiyon lang ng runtime module ang in-update (mula `0.0.66` hanggang `0.0.67` at saka `0.0.68`). Ang linyang nagtatakda ng bersiyon lang ang nagbago sa paggana ng source ng CCK package sa tatlong build. Ibig sabihin, tugma pa rin sa .29 at .30 ang snapshot ng [Saklaw ng mga Binding](/wasm/api/bindings-surface/) para sa WASM.28. WASM.31 ang unang build mula .28 na nagbago sa mismong saklaw ng mga binding.

## 4.0.0-Release-WASM.31

`feature_wasm` ang branch. **23402374** ang Build ID. Ipinost ni NotAKid.

**Post ng dev.** Nilagyan ng binding ang mga type na `UnityEngine.JointSpring`, `UnityEngine.WheelFrictionCurve` at `UnityEngine.WheelCollider`, pati ang attribute na `UnityEngine.RequireComponent`. Binago ang pag-redirect ng mga event ng Unity para gumana kapag nasa mismong target na `Behaviour` ang target na property. Ang mahalagang kaso rito ay kapag `enabled` ang target. Wala nang epekto ang ilang event na hindi suportado, kaya hindi na nasisira ang pagkakakonekta ng mga ito.

**[nakumpirma]** Sa paghahambing ng `CCK_4.0.0_Release-WASM.30.unitypackage` at `CCK_4.0.0_Release-WASM.31.unitypackage`, **3 file ang idinagdag**.

| File | Mga tala |
| --- | --- |
| `JointSpringLinks` | Awtomatikong ginawa. Nirerehistro gamit ang `JointSpringLink.BindFunctions` sa `RegisterLinks.UnityEngine`. |
| `WheelColliderLinksManual` | Mano-manong isinulat. Dito rin nilagyan ng binding ang `WheelFrictionCurve`, kaya wala itong hiwalay na file na `WheelFrictionCurve`. |
| `WheelHitLinksManual` | Mano-manong isinulat. Ito ang struct na ibinabalik ng `WheelCollider.GetGroundHit`. Kasama ito sa build kahit **wala** sa post ng dev. |

**Apat** na bagong type ang nadagdag sa saklaw ng mga binding (`JointSpring`, `WheelCollider`, `WheelFrictionCurve`, `WheelHit`). Mula 285, naging 289 na ang bilang sa [Saklaw ng mga Binding](/wasm/api/bindings-surface/).

**Mga pagbabago sa source bukod sa muling pagbuo ng mga file.** Nagbago ang `WasmBuildProcessor` para sa pag-redirect ng mga event. Nagbago rin ang `BindingManager`, `TypeMap` at `WasmAccessManager` para sa pagrehistro at pag-access sa mga bagong type at sa attribute na `RequireComponent`. Kasama sa mga binago ang `RegisterLinks.UnityEngine` at `RegisterLinks.CVR`. May bago ring CCK component na `ABI.CCK.Components.CVRWheelController` sa `Assembly-CSharp.dll` na gumagamit ng `WheelFrictionCurve`.

Ginawa ulit ng binder ang 126 na `*Links` file dahil nagbabago ang mga type ID kapag may isiningit na bagong type. Walang inalis na file at tumaas ang bilang ng entry mula 1135 hanggang 1138. Ang nakatakdang bersiyon ng runtime module ay mula `0.0.68` hanggang **`0.0.71`**. Nilaktawan ang `0.0.69` at `0.0.70`, na mga bersiyon para sa internal na paggamit.

**[naobserbahan]** May **mano-manong isinulat** na mga shim ang `WheelCollider` at `WheelHit` (`*LinksManual`), gaya ng `Debug`, `GameObject`, `GraphicsBuffer` at `Object`. Hindi sila awtomatikong malagyan ng binding ng source generator. Halimbawa, may mga overload at method ang WheelCollider na may parameter na `out`, gaya ng `GetGroundHit(out WheelHit)`. Attribute ang `RequireComponent` kaya wala ito sa listahan ng mga matatawag na type. Kinikilala na ito ng validation ng mga kinakailangang component sa build.

## 4.0.0-Release-WASM.32

Walang `Build ID` sa anunsiyo. Walang eksaktong kopya ng post ng dev, kaya binuo ang seksyong ito mula sa paghahambing ng package sa WASM.31.

**Mga napansing pagbabago** (kumpletong listahan mula sa paghahambing ng `CCK_4.0.0_Release-WASM.31.unitypackage` at `CCK_4.0.0_Release-WASM.32.unitypackage`).

**Itinaas ang base version ng CCK mula `4.0.0` hanggang `4.0.1`.** Makikita ito sa `CVRCommon`.

```diff
- public const string BaseVersion = "4.0.0";
- public const string ReleaseType = ReleaseTypes.Release /*+ ".26"*/;
+ public const string BaseVersion = "4.0.1";
+ public const string ReleaseType = ReleaseTypes.Release;
+ public const int PreviewNumber = 1;
```

Pinalitan ang lumang static property na `CCK_UNITYPACKAGE_NAME` ng method na `GetUnityPackageName(bool isWasm = false)`. Nagdaragdag ito ng suffix na `_WASM` kapag tinawag mula sa WASM tooling, at suffix na `.<PreviewNumber>` para sa release type na `Preview`. Kaya puwedeng lumabas ang **susunod na preview build** bilang `CCK_WASM_4.0.1_Preview.1.unitypackage` kapalit ng dating format na `CCK_4.0.0_Preview.N-WASM.M.unitypackage`. Gagamitin pa rin ng mga kasalukuyang `Release` build ang pangalang `CCK_4.0.0_Release-WASM.<n>.unitypackage` dahil dumadaan ang `ReleaseType == Release` sa branch na walang preview number.

**Isinulat ulit ang `WasmSerializer`** para sundin ang paraan ng Unity sa paghahambing sa null. Ito na ang dinadaanan ng mga field na object ang type.

```csharp
bool isNull = obj is UnityEngine.Object unityObj ? unityObj == null : obj == null;
data.AddRange(BitConverter.GetBytes(isNull));
if (isNull) return;
```

(Pansinin ang `return` dito. Pinalitan ito ng `continue` sa WASM.33 sa ibaba.) Dati, diretsong nagca-cast sa `UnityEngine.Object` at gumagamit ng `obj == null`. Nakakalusot sa serialization ang sentinel ng Unity para sa object na na-destroy na pero hindi pa talaga null, nang walang lumalabas na error.

**Binago ang structure ng `WasmSerializedObject`** (humigit-kumulang 40 linya ang naiba). Nasa wrapper na ang mga reference. Makikita ito sa pagbabago sa build processor sa ibaba.

**Paglipat ng mga reference sa `WasmBuildProcessor`.** Naka-wrap na ang mga entry na ibinibigay ng array na `serializedObject.references[i]`, at may property na `.Value` ang mga ito. Ganito ang pagbabago sa code.

```diff
- Object reference = serializedObject.references[i];
- if (reference is WasmBehaviour && replacementMap.TryGetValue(reference.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
-     serializedObject.references[i] = runtimeBehaviour.Item2;
+ object reference = serializedObject.references[i].Value;
+ if (reference is WasmBehaviour b && replacementMap.TryGetValue(b.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
+     serializedObject.references[i].Value = runtimeBehaviour.Item2;
```

Mas malawak na ang type sa pag-cast dahil `object` na ito, kinukuha ang instance ID mula sa nahanap na `WasmBehaviour b`, at sa `.Value` dumadaan ang pag-assign. Kailangan ding dumaan sa `.Value` kapag binabasa ang field ng susunod na gagamit nito, gaya ng runtime na naglo-load ng na-serialize na object.

**Inayos ang label sa menu para sa `CVRLineRendererHelper`.**

```diff
- [AddComponentMenu("ChilloutVR/CVR Leg")]
+ [AddComponentMenu("ChilloutVR/CVR Line Renderer Helper")]
```

Itinama nito ang maling label na nakopya mula sa `CVRLeg` sa naunang release.

In-update ang **`WasmSourceGenerator.dll`**. Binary ito kaya walang paghahambing kada linya. Malamang na inangkop ito sa bagong wrapper na `.Value` at sa mga pagbabago sa serializer.

Nagbago ang hash ng mga file na ito nang gawin ulit ang mga ito, pero pareho ang code sa bawat linya. Kasama rito ang `RegisterLinks.UnityEngine`, `RegisterLinks.CVR`, `TypeMap`, `WheelColliderLinksManual`, `WheelHitLinksManual`, `CVRParameterStream` at `CCK_CVRParameterStreamEditorEntries`.

Mula `0.0.71`, naging **`0.0.72`** ang nakatakdang bersiyon ng runtime module (isang hakbang lang ngayon). Ginawa ulit ang 127 na `*Links` file. Walang idinagdag o inalis na file at 1138 pa rin ang bilang ng entry.

**[naobserbahan]** Pareho ang saklaw ng mga binding sa WASM.31. Walang idinagdag o inalis na `*Links`. Tugma pa rin ang pahina ng [Saklaw ng mga Binding](/wasm/api/bindings-surface/) para sa WASM.31 (289 na type).

## 4.0.0-Release-WASM.33

Hotfix para sa WASM.32. Walang ipinost na `Build ID` at walang eksaktong kopya ng post ng dev.

**Mga napansing pagbabago** (dalawang file, paghahambing kada linya).

**Pag-aayos sa `WasmSerializer` mula `return` papuntang `continue`.** Sa WASM.32, gumagamit ng `return` ang null check sa loob ng mga loop na nagse-serialize ng bawat element ng array o list.

```diff
- if (isNull) return;
- if (element == null) return;
+ if (isNull) continue;
+ if (element == null) continue;
```

Dahil sa `return`, natitigil ang *buong* serialization sa unang null na element ng list. Hindi na naisusulat ang mga kasunod na element at walang lumalabas na error. Napuputol sa unang null na element ang anumang save data na may null sa loob ng array. Sa `continue`, iyon lang na element ang nilalaktawan. **Ito ang pagbabagong pinakamadaling mapansin ng mga user** sa .32 at .33. Kung may mga entry na nawala sa save data mo pagkatapos mong mag-update sa .32, ito ang bug na dahilan noon.

**Isang beses na lang sine-serialize nang maaga ng `WasmBuildProcessor` ang bawat behaviour at saka kinukuha ang resulta.** Ganito dati ang code.

```csharp
// Pass eventContext to serializer
dst.serializationData = WasmSerializer.SerializeBehaviour(src as IWasmSerialized, eventContext);
```

Nasa mismong code ito para sa bawat target. Ganito na ngayon.

```csharp
Dictionary<int, WasmSerializedObject> serializedData = new();
foreach (WasmBehaviour behaviour in GetAllComponents<WasmBehaviour>())
    serializedData[behaviour.GetInstanceID()] = WasmSerializer.SerializeBehaviour(behaviour as IWasmSerialized, eventContext);
...
dst.serializationData = serializedData[src.GetInstanceID()];
```

Isang beses lang sine-serialize ang bawat behaviour at ginagamit ulit ang resulta. Nababawasan ang paulit-ulit na trabaho at pareho ang resulta para sa bawat target kahit mag-iba ang state ng serializer sa bawat tawag.

**[nakumpirma]** **`0.0.72` pa rin** ang nakatakdang bersiyon ng runtime module. Walang pagbabago sa `WasmBuildUtility`. Patch lang sa CCK editor ang WASM.33, kaya gagana ang mga pag-aayos kahit walang bagong runtime build.

**[naobserbahan]** Pareho pa rin ang saklaw ng mga binding sa WASM.31 at .32. Tugma pa rin ang snapshot sa pahina ng Saklaw ng mga Binding.

## 4.0.0-Release-WASM.34

Ipinost ni Exterrata noong 2026-06-13. Walang ibinigay na Build ID.

**Post ng dev.** Gumagana na talaga ang pag-serialize ng `UnityEngine.AnimationCurve`. Breaking change ito, kaya kailangan mong i-build ulit ang lahat ng WASM content.

Dalawang file ang nagbago.

**[nakumpirma]** **Tama na ang pag-serialize ng mga reference na `AnimationCurve` at `Gradient`.** May sarili nang mga slot ang `WasmSerializedObject.ReferenceEntry` na `[SerializeField]` para sa `AnimationCurve` at `Gradient`, at may dalawang bagong value ang `ReferenceKind`. Dati, napupunta ang mga value na iyon sa slot na `[SerializeReference]` para sa managed object, na hindi sine-save ng Unity para sa mga type na ito (tinawag itong "yet more unity edge cases" sa comment ng source). Kung walang laman sa runtime ang mga field ng curve o gradient sa `WasmBehaviour` mo, inaayos ito ng build na ito.

Mula `0.0.72`, naging **`0.0.73`** ang nakatakdang bersiyon ng runtime module.
