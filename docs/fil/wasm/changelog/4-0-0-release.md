---
title: Mga release build ng CCK 4.0.0
description: Hanay ng mga release build ng WASM CCK 4.0.0 mula Release-WASM.28 hanggang Release-WASM.34.
tags: [wasm, changelog, history]
sourceHash: "e03ccdc838fc"
---

Nakatala rito ang mga build ng CCK 4.0.0 na may pangalang `Release-WASM.N`. Pinakamalaki ang pagbabago sa Release-WASM.32, nang muling buuin ang serializer.

## 4.0.0-Release-WASM.28 [#400-release-wasm28]

Sa `CCK_4.0.0_Release-WASM.28.unitypackage` unang inilabas ang build na walang prefix na `Preview.N`. Walang binanggit na branch o Build ID sa anunsiyo.

**Tala ng developer.** Inaasahang mas madaling maunawaan ang mga exception dahil binabalot na ang bawat isa sa `ScriptException`, na nagbibigay ng mas malinaw na `ToString`. Kasama na sa output ang path ng source file, numero ng linya, mismong linya ng code na nagdulot ng exception, at call stack sa bawat frame.

```text
KeyNotFoundException: Given key was not present in the dictionary
  at Namespace.Script.DoUpdate (C:/Projects/Game/Assets/Script.cs:45)
    'int value = dict[key];'
  at Namespace.Script.Update (C:/Projects/Game/Assets/Script.cs:23)
    'DoUpdate();'
```

**[nakumpirma]** Sa paghahambing ng `CCK_4.0.0_Preview.27-WASM.27.unitypackage` at `CCK_4.0.0_Release-WASM.28.unitypackage`, sa `WasmBuildUtility` lamang nakita ang makabuluhang pagbabago sa source ng CCK.

```diff
- private const string CCKWasmModuleVersion = "0.0.65";
+ private const string CCKWasmModuleVersion = "0.0.66";
```

Nagtatakda lamang ang CCK ng bagong bersiyon ng runtime module. Nasa awtomatikong dina-download na WASM module (`%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`) ang code na bumabalot sa mga exception, kaya walang makikitang `ScriptException` sa source ng CCK package.

Ang iba pang pagbabago sa hash ng nilalaman, sa humigit-kumulang 194 na `*Links` file at sa `RegisterLinks.TMPro`, ay bunga ng muling pagbuo ng mga file ng binder. Bawat linya ay katulad pa rin sa WASM.27 at metadata ng file lamang ang nagbago. Sa pagitan ng WASM.27 at WASM.28, walang idinagdag o inalis na file, kaya parehong may 1135 entry ang dalawang build.

**[wala sa anunsiyo]** Nagbago ang pangalan ng package mula `CCK_4.0.0_Preview.27-WASM.27.unitypackage` tungo sa `CCK_4.0.0_Release-WASM.28.unitypackage`. Ito ang unang build sa archive na walang prefix na `Preview.N`, bagaman hindi nabanggit ang pagbabago sa anunsiyo ng developer.

## 4.0.0-Release-WASM.29 [#400-release-wasm29]

Inilathala ni Exterrata noong 2026-05-12 nang walang tinukoy na branch o Build ID.

**Tala ng developer.** Naayos ang problema sa paghawak ng mga exception sa mga project na napakaraming code.

Karugtong ito ng pagdaragdag ng `ScriptException` sa WASM.28, kung saan pumapalya ang bagong exception wrapper kapag malaki ang guest module.

**[nakumpirma]** Makikita sa paghahambing ng `CCK_4.0.0_Release-WASM.28.unitypackage` at `CCK_4.0.0_Release-WASM.29.unitypackage` na `WasmBuildUtility` lamang ang file na nagbago.

```diff
- private const string CCKWasmModuleVersion = "0.0.66";
+ private const string CCKWasmModuleVersion = "0.0.67";
```

**Walang** `*Links` file na muling binuo sa release na ito. Sa saklaw ng binder, kapareho ng WASM.28 ang bawat byte, gaya ng makikita sa hash ng `AnimatorLinks` na hindi nagbago. Parehong may 1135 entry ang dalawang build dahil walang idinagdag o inalis na file. Nasa runtime module na `0.0.67` ang buong pag-aayos, at iyon ang bersiyong itinakda ng CCK.

## 4.0.0-Release-WASM.30 [#400-release-wasm30]

Inilathala ni Exterrata noong 2026-05-12, humigit-kumulang tatlong oras pagkatapos ng WASM.29, nang walang tinukoy na branch o Build ID.

**Tala ng developer.** Maraming problema sa mga type ng Unity para sa mga operasyong matematiko ang naayos.

Saklaw ng pag-aayos ang mga type ng `Unity.Mathematics` (`float3`, `quaternion` at iba pa) na idinagdag sa module noong Preview.16-WASM.19, dahil nagkaproblema muli sa marshalling ng mga type na ito sa pagitan ng guest at host.

**[nakumpirma]** Makikita sa paghahambing ng `CCK_4.0.0_Release-WASM.29.unitypackage` at `CCK_4.0.0_Release-WASM.30.unitypackage` ang parehong padron sa paglipat mula WASM.28 tungo sa WASM.29. `WasmBuildUtility` lamang ang nagbago.

```diff
- private const string CCKWasmModuleVersion = "0.0.67";
+ private const string CCKWasmModuleVersion = "0.0.68";
```

Walang muling binuo ang binder at walang idinagdag o inalis na file, kaya 1135 pa rin ang mga entry. Nasa runtime module na `0.0.68` ang pag-aayos.

**[naobserbahan]** Sa WASM.28, .29 at .30, bersiyon lamang ng runtime module ang itinaas, mula `0.0.66` tungo sa `0.0.67` at pagkatapos ay `0.0.68`. Sa tatlong build, ang linyang nagtatakda ng bersiyon lamang ang nagbago sa source ng CCK package na may epekto sa paggana nito. Kaya tugma rin sa .29 at .30 ang snapshot ng [Saklaw ng mga Binding](/wasm/api/bindings-surface/) na nakatalaga sa WASM.28. Sa WASM.31 sa ibaba unang nagbago ang mismong saklaw ng mga binding mula noong .28.

## 4.0.0-Release-WASM.31 [#400-release-wasm31]

Inilathala ni NotAKid sa branch na `feature_wasm`, na may Build ID na **23402374**.

**Tala ng developer.** Idinagdag ang mga binding para sa mga type na `UnityEngine.JointSpring`, `UnityEngine.WheelFrictionCurve` at `UnityEngine.WheelCollider`, pati sa attribute na `UnityEngine.RequireComponent`. Inayos ang pag-redirect ng mga UnityEvent upang gumana rin kapag nasa mismong target na `Behaviour` ang target na property. Pangunahing mahalaga ito kapag `enabled` ang target. Wala nang epekto ang ilang event na hindi suportado, kaya hindi na nauuwi sa sirang configuration ang pag-redirect sa mga ito.

**[nakumpirma]** Makikita sa paghahambing ng `CCK_4.0.0_Release-WASM.30.unitypackage` at `CCK_4.0.0_Release-WASM.31.unitypackage` ang **3 idinagdag na file**.

| File | Paglalarawan |
| --- | --- |
| `JointSpringLinks` | Awtomatikong binuo at nirerehistro gamit ang `JointSpringLink.BindFunctions` sa `RegisterLinks.UnityEngine`. |
| `WheelColliderLinksManual` | Mano-manong isinulat. Dito rin nakalagay ang mga binding ng `WheelFrictionCurve`, kaya walang hiwalay na file para sa `WheelFrictionCurve`. |
| `WheelHitLinksManual` | Mano-manong isinulat para sa struct na ibinabalik ng `WheelCollider.GetGroundHit`. Kasama ito sa build kahit **hindi binanggit** sa tala ng developer. |

Bagaman tatlong file ang idinagdag, **apat** ang nadagdag na type sa saklaw ng mga binding (`JointSpring`, `WheelCollider`, `WheelFrictionCurve` at `WheelHit`). Sa [Saklaw ng mga Binding](/wasm/api/bindings-surface/), mula 285 ay naging 289 ang kabuuang bilang.

**Mga pagbabago sa source bukod sa muling pagbuo ng mga file.** Binago ang `WasmBuildProcessor` para sa pag-redirect ng mga UnityEvent, pati ang `BindingManager`, `TypeMap` at `WasmAccessManager` para sa pagrehistro at pag-access sa mga bagong type at sa attribute na `RequireComponent`. Binago rin ang `RegisterLinks.UnityEngine` at `RegisterLinks.CVR`, at idinagdag ang CCK component na `ABI.CCK.Components.CVRWheelController` sa `Assembly-CSharp.dll`, na gumagamit ng `WheelFrictionCurve`.

Kapag may isiningit na bagong type, nag-iiba ang mga type ID, kaya muling binuo ng binder ang 126 na `*Links` file. Walang inalis na file at tumaas mula 1135 tungo sa 1138 ang bilang ng mga entry. Mula `0.0.68`, naging **`0.0.71`** ang nakatakdang bersiyon ng runtime module, matapos laktawan ang `0.0.69` at `0.0.70` na ginamit sa loob ng development.

**[naobserbahan]** May **mano-manong isinulat** na mga shim ang `WheelCollider` at `WheelHit` (`*LinksManual`), gaya ng `Debug`, `GameObject`, `GraphicsBuffer` at `Object`. Hindi kayang awtomatikong buuin ng source generator ang mga binding para sa mga ito. Halimbawa, may mga overload at mga method na may parameter na `out` ang WheelCollider, gaya ng `GetGroundHit(out WheelHit)`. Dahil attribute ang `RequireComponent`, wala ito sa listahan ng mga type na maaaring tawagin. Kinikilala na ito ng build sa pagsusuri kung naroon ang mga kinakailangang component.

## 4.0.0-Release-WASM.32 [#400-release-wasm32]

Walang inilathalang `Build ID` sa anunsiyo. Dahil walang naingatang eksaktong kopya ng tala ng developer, ibinatay ang seksiyong ito sa paghahambing ng package sa WASM.31.

**Mga pagbabagong natukoy** sa kumpletong paghahambing ng `CCK_4.0.0_Release-WASM.31.unitypackage` at `CCK_4.0.0_Release-WASM.32.unitypackage`.

**Paglipat ng base version ng CCK mula `4.0.0` tungo sa `4.0.1`.** Nasa `CVRCommon` ang pagbabago.

```diff
- public const string BaseVersion = "4.0.0";
- public const string ReleaseType = ReleaseTypes.Release /*+ ".26"*/;
+ public const string BaseVersion = "4.0.1";
+ public const string ReleaseType = ReleaseTypes.Release;
+ public const int PreviewNumber = 1;
```

Pinalitan ang dating static na property na `CCK_UNITYPACKAGE_NAME` ng method na `GetUnityPackageName(bool isWasm = false)`, na nagdaragdag ng suffix na `_WASM` kapag tinawag ng mga tool ng WASM at suffix na `.<PreviewNumber>` para sa release type na `Preview`. Dahil dito, maaaring lumabas ang **susunod na build na may tag na preview** bilang `CCK_WASM_4.0.1_Preview.1.unitypackage`, kapalit ng dating format na `CCK_4.0.0_Preview.N-WASM.M.unitypackage`. Gagamitin pa rin ng mga kasalukuyang build na `Release` ang pangalang `CCK_4.0.0_Release-WASM.<n>.unitypackage`, dahil sa kondisyong `ReleaseType == Release` ay sinusunod ang branch ng code na walang numero ng preview.

**Muling isinulat ang `WasmSerializer`** upang sundin ang paraan ng Unity sa paghahambing sa null. Ganito na pinoproseso ang mga field na object ang type.

```csharp
bool isNull = obj is UnityEngine.Object unityObj ? unityObj == null : obj == null;
data.AddRange(BitConverter.GetBytes(isNull));
if (isNull) return;
```

(Pansinin ang `return` dito, na pinalitan sa WASM.33 sa ibaba ng `continue`.) Sa dating implementation, direktang nagka-cast sa `UnityEngine.Object` at saka naghahambing gamit ang `obj == null`, kaya nakalulusot sa serialization nang walang abiso ang sentinel ng Unity para sa object na na-destroy na ngunit hindi talaga null.

**Bagong estruktura ng `WasmSerializedObject`** (humigit-kumulang 40 linya ang nagbago). Makikitang inilagay na sa wrapper ang mga reference sa pagbabago sa build processor sa ibaba.

**Pag-redirect ng mga reference sa `WasmBuildProcessor`.** Nasa wrapper na ang mga entry ng array na `serializedObject.references[i]` at may property na `.Value` ang bawat isa, kaya ganito na ang code para sa pag-redirect.

```diff
- Object reference = serializedObject.references[i];
- if (reference is WasmBehaviour && replacementMap.TryGetValue(reference.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
-     serializedObject.references[i] = runtimeBehaviour.Item2;
+ object reference = serializedObject.references[i].Value;
+ if (reference is WasmBehaviour b && replacementMap.TryGetValue(b.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
+     serializedObject.references[i].Value = runtimeBehaviour.Item2;
```

Pinalawak ang type sa `object`, kinukuha na ang instance ID sa natukoy na `WasmBehaviour b`, at sa `.Value` na itinatalaga ang value. Kailangan ding dumaan sa `.Value` kapag binabasa ng susunod na gagamit nito ang field, gaya ng runtime na naglo-load ng na-serialize na object.

**Pagwawasto sa label ng `CVRLineRendererHelper` sa menu.**

```diff
- [AddComponentMenu("ChilloutVR/CVR Leg")]
+ [AddComponentMenu("ChilloutVR/CVR Line Renderer Helper")]
```

Itinama ang label na nakopya mula sa `CVRLeg` sa isang naunang release.

In-update ang **`WasmSourceGenerator.dll`**, na binary kaya hindi maihahambing ang mga bersiyon nito bilang text. Malamang na inangkop ito sa bagong wrapper na `.Value` at sa mga pagbabago sa serializer.

Nagbago ang hash ng `RegisterLinks.UnityEngine`, `RegisterLinks.CVR`, `TypeMap`, `WheelColliderLinksManual`, `WheelHitLinksManual`, `CVRParameterStream` at `CCK_CVRParameterStreamEditorEntries` nang muling buuin ang mga file, kahit pareho pa rin ang bawat linya ng code.

Isang hakbang ang itinaas ng nakatakdang bersiyon ng runtime module, mula `0.0.71` tungo sa **`0.0.72`**. Muling binuo ang 127 na `*Links` file, at 1138 pa rin ang bilang ng mga entry dahil walang idinagdag o inalis na file.

**[naobserbahan]** Gaya sa WASM.31, pareho pa rin ang saklaw ng mga binding dahil walang idinagdag o inalis na `*Links` file. Tugma pa rin ang pahina ng [Saklaw ng mga Binding](/wasm/api/bindings-surface/) para sa WASM.31, na may 289 na type.

## 4.0.0-Release-WASM.33 [#400-release-wasm33]

Ito ang hotfix para sa WASM.32. Walang inilathalang `Build ID`, at walang naingatang eksaktong kopya ng tala ng developer.

**Mga pagbabagong natukoy** sa paghahambing ng bawat linya ng dalawang file.

**Pag-aayos sa `WasmSerializer` sa pamamagitan ng pagpapalit ng `return` sa `continue`.** Sa WASM.32, nasa loob ng mga loop na nagse-serialize ng bawat element ng array o list ang `return` na ginagamit kapag null ang element.

```diff
- if (isNull) return;
- if (element == null) return;
+ if (isNull) continue;
+ if (element == null) continue;
```

Dahil sa `return`, natitigil ang *buong* serialization sa unang null na element ng list, kaya hindi na naisusulat ang mga kasunod na element at walang ibinibigay na abiso. Kung may null sa isang array, hanggang doon lang ang naisusulat na save data. Sa `continue`, ang null na element lang ang nilalaktawan. **Ito ang pagbabagong pinakamapapansin ng mga user** sa .32 at .33. Ito ang bug na dahilan kung may mga entry na tila nawawala sa save data matapos mag-update sa .32.

**Paunang pag-serialize ng bawat behaviour sa `WasmBuildProcessor` at muling paggamit ng resulta.** Ganito ang dating code.

```csharp
// Pass eventContext to serializer
dst.serializationData = WasmSerializer.SerializeBehaviour(src as IWasmSerialized, eventContext);
```

Nasa mismong code ng bawat target ang tawag na iyon. Ganito na ang ginagawa sa kasalukuyang build.

```csharp
Dictionary<int, WasmSerializedObject> serializedData = new();
foreach (WasmBehaviour behaviour in GetAllComponents<WasmBehaviour>())
    serializedData[behaviour.GetInstanceID()] = WasmSerializer.SerializeBehaviour(behaviour as IWasmSerialized, eventContext);
...
dst.serializationData = serializedData[src.GetInstanceID()];
```

Isang beses lamang sine-serialize ang bawat behaviour, at iyon ding resulta ang ginagamit sa bawat target. Nababawasan ang paulit-ulit na pagproseso at naiiwasan ang anumang pagkakaiba sa mga output ng mga target kung hindi pare-pareho ang state ng serializer sa bawat tawag.

**[nakumpirma]** **`0.0.72` pa rin** ang nakatakdang bersiyon ng runtime module dahil walang binago sa `WasmBuildUtility`. Patch lamang sa CCK editor ang WASM.33, kaya magagamit ang mga pag-aayos kahit walang bagong build ng runtime.

**[naobserbahan]** Tugma pa rin ang snapshot sa pahina ng Saklaw ng mga Binding dahil kapareho ng WASM.31 at .32 ang saklaw ng mga binding.

## 4.0.0-Release-WASM.34 [#400-release-wasm34]

Inilathala ni Exterrata noong 2026-06-13 nang walang tinukoy na Build ID.

**Tala ng developer.** Naayos na sa build na ito ang pag-serialize ng `UnityEngine.AnimationCurve`. Isa itong breaking change, kaya kailangang i-build muli ang lahat ng WASM content.

May pagbabago sa dalawang file.

**[nakumpirma]** **Tama na ang pag-serialize ng mga reference na `AnimationCurve` at `Gradient`.** Sa `WasmSerializedObject.ReferenceEntry`, may mga nakalaang slot na `[SerializeField]` para sa `AnimationCurve` at `Gradient`, at may dalawang bagong value sa `ReferenceKind`. Dati, sa slot na `[SerializeReference]` para sa managed object napupunta ang mga value na iyon, ngunit hindi ito ginagamit ng Unity sa pag-iimbak ng mga type na ito (tinawag itong “yet more unity edge cases” sa comment sa source). Nilulutas nito ang problemang walang laman sa runtime ang mga field ng curve o gradient sa `WasmBehaviour`.

Mula `0.0.72`, itinaas sa **`0.0.73`** ang nakatakdang bersiyon ng runtime module.
