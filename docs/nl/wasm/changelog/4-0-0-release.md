---
title: 4.0.0-releasebuilds
description: WASM-builds van de CCK, van 4.0.0 Release-WASM.28 tot en met Release-WASM.34.
tags: [wasm, changelog, history]
sourceHash: "e03ccdc838fc"
---

Dit zijn de `Release-WASM.N`-builds van CCK 4.0.0. De grootste wijziging in deze reeks zit in Release-WASM.32, waarin de serializer grondig is herwerkt.

## 4.0.0-Release-WASM.28

Dit is de eerste build die uitkwam als `CCK_4.0.0_Release-WASM.28.unitypackage`, zonder het voorvoegsel `Preview.N`. De aankondiging vermeldde geen branch of build-ID.

**Ontwikkelaarsbericht** Uitzonderingen zijn nu makkelijker te begrijpen. Elke uitzondering wordt verpakt in een `ScriptException` met een duidelijkere `ToString`. De uitvoer bevat nu het pad naar het bronbestand, het regelnummer, de bronregel waar de fout optrad en een stacktrace met details per stackframe.

```text
KeyNotFoundException: Given key was not present in the dictionary
  at Namespace.Script.DoUpdate (C:/Projects/Game/Assets/Script.cs:45)
    'int value = dict[key];'
  at Namespace.Script.Update (C:/Projects/Game/Assets/Script.cs:23)
    'DoUpdate();'
```

**[geverifieerd]** Bij vergelijking van `CCK_4.0.0_Preview.27-WASM.27.unitypackage` met `CCK_4.0.0_Release-WASM.28.unitypackage` blijkt `WasmBuildUtility` het enige bestand met een inhoudelijke wijziging in de CCK-broncode.

```diff
- private const string CCKWasmModuleVersion = "0.0.65";
+ private const string CCKWasmModuleVersion = "0.0.66";
```

De CCK legt alleen de nieuwe versie van de runtimemodule vast. De code die uitzonderingen verpakt, zit in de automatisch gedownloade WASM-module (`%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`). In de broncode van het CCK-pakket vind je daarom geen `ScriptException`.

De overige verschillen in bestandshashes (ongeveer 194 `*Links`-bestanden plus `RegisterLinks.TMPro`) komen door het opnieuw genereren van de bindings. De inhoud is regel voor regel gelijk aan die in WASM.27. Alleen de bestandsmetadata is gewijzigd. Beide versies tellen 1135 bestanden. Er zijn geen bestanden toegevoegd of verwijderd.

**[niet aangekondigd]** De pakketnaam veranderde van `CCK_4.0.0_Preview.27-WASM.27.unitypackage` in `CCK_4.0.0_Release-WASM.28.unitypackage`. Dit is de eerste build in het archief zonder het voorvoegsel `Preview.N`.

## 4.0.0-Release-WASM.29

Exterrata plaatste deze build op 2026-05-12 zonder branch of build-ID te vermelden.

**Ontwikkelaarsbericht** De afhandeling van uitzonderingen loopt niet meer stuk als je project veel code bevat.

Dit is een vervolg op de toevoeging van `ScriptException` in WASM.28. De nieuwe wrapper voor uitzonderingen werkte niet goed met grote gastmodules.

**[geverifieerd]** Bij vergelijking van `CCK_4.0.0_Release-WASM.28.unitypackage` met `CCK_4.0.0_Release-WASM.29.unitypackage` blijkt alleen `WasmBuildUtility` gewijzigd.

```diff
- private const string CCKWasmModuleVersion = "0.0.66";
+ private const string CCKWasmModuleVersion = "0.0.67";
```

Er is dit keer **geen enkel** `*Links`-bestand opnieuw gegenereerd. De beschikbare bindings zijn byte voor byte gelijk aan die in WASM.28. Zo is de hash van `AnimatorLinks` gelijk gebleven. Er zijn 0 bestanden toegevoegd en 0 verwijderd. Beide versies tellen 1135 bestanden. De oplossing zit volledig in runtimemodule `0.0.67`, de versie die de CCK vastlegt.

## 4.0.0-Release-WASM.30

Exterrata plaatste deze build op 2026-05-12, ongeveer 3 uur na WASM.29, zonder branch of build-ID te vermelden.

**Ontwikkelaarsbericht** Er zijn veel problemen met de wiskundige typen van Unity opgelost.

Het gaat om de typen uit `Unity.Mathematics` (`float3`, `quaternion` enzovoort) die in Preview.16-WASM.19 aan de module zijn toegevoegd. Het omzetten van gegevens van die typen tussen gastmodule en host werkte niet meer goed.

**[geverifieerd]** Bij vergelijking van `CCK_4.0.0_Release-WASM.29.unitypackage` met `CCK_4.0.0_Release-WASM.30.unitypackage` zie je hetzelfde patroon als bij de overgang van .28 naar .29. Alleen `WasmBuildUtility` wijzigt.

```diff
- private const string CCKWasmModuleVersion = "0.0.67";
+ private const string CCKWasmModuleVersion = "0.0.68";
```

Er zijn geen bindings opnieuw gegenereerd en er zijn 0 bestanden toegevoegd of verwijderd. Het aantal blijft 1135. De oplossing zit in runtimemodule `0.0.68`.

**[waargenomen]** In WASM.28, .29 en .30 verandert telkens alleen de vastgelegde versie van de runtimemodule, van `0.0.66` via `0.0.67` naar `0.0.68`. In de broncode van het CCK-pakket is dat één regel. Het overzicht van de [beschikbare bindings](/wasm/api/bindings-surface/) voor WASM.28 geldt dus ook voor .29 en .30. WASM.31 is de eerste build sinds .28 die andere bindings aanbiedt.

## 4.0.0-Release-WASM.31

NotAKid plaatste deze build op branch `feature_wasm`, met build-ID **23402374**.

**Ontwikkelaarsbericht** Er zijn bindings toegevoegd voor de typen `UnityEngine.JointSpring`, `UnityEngine.WheelFrictionCurve` en `UnityEngine.WheelCollider` en voor het attribuut `UnityEngine.RequireComponent`. Bij het omleiden van Unity-gebeurtenissen wordt nu ook rekening gehouden met eigenschappen op het doel-`Behaviour` zelf. In de praktijk was dat vooral van belang voor `enabled`. Een aantal niet-ondersteunde gebeurtenissen heeft nu geen effect, zodat verkeerd omgeleide gebeurtenissen geen fouten meer veroorzaken.

**[geverifieerd]** Uit vergelijking van `CCK_4.0.0_Release-WASM.30.unitypackage` met `CCK_4.0.0_Release-WASM.31.unitypackage` blijken **3 bestanden toegevoegd**.

| Bestand | Opmerkingen |
| --- | --- |
| `JointSpringLinks` | Automatisch gegenereerd. Wordt geregistreerd via `JointSpringLink.BindFunctions` in `RegisterLinks.UnityEngine`. |
| `WheelColliderLinksManual` | Met de hand geschreven. Bevat ook de binding voor `WheelFrictionCurve`, die dus geen apart `WheelFrictionCurve`-bestand heeft. |
| `WheelHitLinksManual` | Met de hand geschreven. Bevat de struct die `WheelCollider.GetGroundHit` teruggeeft. Deze binding is meegeleverd zonder vermelding in het ontwikkelaarsbericht. |

Er komen dus **4** typen bij (`JointSpring`, `WheelCollider`, `WheelFrictionCurve`, `WheelHit`). Het overzicht van de [beschikbare bindings](/wasm/api/bindings-surface/) gaat van 285 naar 289 typen.

Naast het opnieuw genereren van bindings zijn er **inhoudelijke wijzigingen in de broncode**. `WasmBuildProcessor` leidt gebeurtenissen op een andere manier om. `BindingManager`, `TypeMap` en `WasmAccessManager` regelen de registratie en toegang voor de nieuwe typen en het attribuut `RequireComponent`. Ook `RegisterLinks.UnityEngine` en `RegisterLinks.CVR` zijn gewijzigd. De nieuwe CCK-component `ABI.CCK.Components.CVRWheelController` in `Assembly-CSharp.dll` gebruikt `WheelFrictionCurve`.

Er zijn 126 `*Links`-bestanden opnieuw gegenereerd. Als er nieuwe typen bijkomen, schuiven de type-ID's op en worden de bindings opnieuw weggeschreven. Er zijn 0 bestanden verwijderd en het aantal is gestegen van 1135 naar 1138. De CCK stapte voor de runtimemodule over van `0.0.68` op **`0.0.71`**. De tussenversies `0.0.69` en `0.0.70` waren intern.

**[waargenomen]** De bindings voor `WheelCollider` en `WheelHit` gebruiken **handgeschreven** shims (`*LinksManual`), net als `Debug`, `GameObject`, `GraphicsBuffer` en `Object`. De brongenerator kan deze bindings niet automatisch maken. WheelCollider heeft bijvoorbeeld overloads en methoden met `out`-parameters, zoals `GetGroundHit(out WheelHit)`. `RequireComponent` is een attribuut en staat daarom buiten de typenlijst. Tijdens de build telt het nu mee bij de controle op vereiste componenten.

## 4.0.0-Release-WASM.32

De aankondiging vermeldde geen `Build ID`. De oorspronkelijke tekst van het ontwikkelaarsbericht is niet bewaard. Deze beschrijving komt uit een vergelijking van het pakket met WASM.31.

**Waargenomen wijzigingen** (volledige lijst op basis van een vergelijking van `CCK_4.0.0_Release-WASM.31.unitypackage` met `CCK_4.0.0_Release-WASM.32.unitypackage`).

**De basisversie van de CCK gaat van `4.0.0` naar `4.0.1`.** De wijziging staat in `CVRCommon`.

```diff
- public const string BaseVersion = "4.0.0";
- public const string ReleaseType = ReleaseTypes.Release /*+ ".26"*/;
+ public const string BaseVersion = "4.0.1";
+ public const string ReleaseType = ReleaseTypes.Release;
+ public const int PreviewNumber = 1;
```

De oude statische eigenschap `CCK_UNITYPACKAGE_NAME` is vervangen door de methode `GetUnityPackageName(bool isWasm = false)`. De methode voegt het achtervoegsel `_WASM` toe bij aanroepen vanuit de WASM-tools en het achtervoegsel `.<PreviewNumber>` bij releases van het type `Preview`. De **volgende previewbuild** kan dus uitkomen als `CCK_WASM_4.0.1_Preview.1.unitypackage`. Voorheen volgde de bestandsnaam het patroon `CCK_4.0.0_Preview.N-WASM.M.unitypackage`. De huidige `Release`-builds behouden de bestandsnaam `CCK_4.0.0_Release-WASM.<n>.unitypackage`, omdat `ReleaseType == Release` het previewnummer weglaat.

**`WasmSerializer` is herschreven** om de vergelijking met null te laten werken zoals in Unity. Velden met een objecttype worden nu als volgt verwerkt.

```csharp
bool isNull = obj is UnityEngine.Object unityObj ? unityObj == null : obj == null;
data.AddRange(BitConverter.GetBytes(isNull));
if (isNull) return;
```

(Let op de `return`. WASM.33 vervangt die door `continue`.) De vorige implementatie castte direct naar `UnityEngine.Object` en gebruikte `obj == null`. Daardoor kon de speciale waarde waarmee Unity een vernietigd object aanduidt ongemerkt door de serialisatie komen, hoewel de referentie nog bestond.

**De structuur van `WasmSerializedObject` is aangepast** (ongeveer 40 gewijzigde regels). Referenties zitten nu in een wrapper. Dat is te zien aan de aanpassing van de buildprocessor hieronder.

**`WasmBuildProcessor` leidt referenties anders om.** De array `serializedObject.references[i]` geeft nu elementen terug die in een wrapper zitten met een eigenschap `.Value`. De code die ze aanpast is gewijzigd.

```diff
- Object reference = serializedObject.references[i];
- if (reference is WasmBehaviour && replacementMap.TryGetValue(reference.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
-     serializedObject.references[i] = runtimeBehaviour.Item2;
+ object reference = serializedObject.references[i].Value;
+ if (reference is WasmBehaviour b && replacementMap.TryGetValue(b.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
+     serializedObject.references[i].Value = runtimeBehaviour.Item2;
```

De cast gebruikt nu het bredere type `object` en de instantie-ID komt van het gevonden object `WasmBehaviour b`. De toewijzing loopt via `.Value`. Ook code die dit veld later leest, zoals de runtime die het geserialiseerde object laadt, moet nu via `.Value` bij de waarde komen.

**Het menulabel van `CVRLineRendererHelper` is gecorrigeerd.**

```diff
- [AddComponentMenu("ChilloutVR/CVR Leg")]
+ [AddComponentMenu("ChilloutVR/CVR Line Renderer Helper")]
```

Het oude label was per ongeluk overgenomen uit `CVRLeg` in een eerdere release.

**`WasmSourceGenerator.dll`** is bijgewerkt. Omdat het een binair bestand is, kun je de regels niet vergelijken. De update sluit waarschijnlijk aan op de nieuwe wrapper met `.Value` en de wijzigingen in de serializer.

De volgende bestanden hebben een andere hash na het opnieuw genereren, maar zijn regel voor regel gelijk gebleven. Het gaat om `RegisterLinks.UnityEngine`, `RegisterLinks.CVR`, `TypeMap`, `WheelColliderLinksManual`, `WheelHitLinksManual`, `CVRParameterStream` en `CCK_CVRParameterStreamEditorEntries`.

De CCK stapte voor de runtimemodule over van `0.0.71` op **`0.0.72`**, één versienummer hoger. Er zijn 127 `*Links`-bestanden opnieuw gegenereerd. Er zijn 0 bestanden toegevoegd en 0 verwijderd. Het totaal blijft 1138.

**[waargenomen]** De beschikbare bindings zijn gelijk aan die in WASM.31. Er zijn geen `*Links`-bestanden toegevoegd of verwijderd. Het overzicht van de [beschikbare bindings](/wasm/api/bindings-surface/) voor WASM.31 (289 typen) is nog actueel.

## 4.0.0-Release-WASM.33

Dit is een hotfix voor WASM.32. Er is geen `Build ID` vermeld en de oorspronkelijke tekst van het ontwikkelaarsbericht is niet bewaard.

**Waargenomen wijzigingen** (2 bestanden bij vergelijking per regel).

**`WasmSerializer`: `return` vervangen door `continue`.** In WASM.32 gebruikte de afhandeling van null een `return` in de lus die de elementen van een array of lijst één voor één serialiseert.

```diff
- if (isNull) return;
- if (element == null) return;
+ if (isNull) continue;
+ if (element == null) continue;
```

Bij het eerste null-element in een lijst brak `return` de *hele* serialisatie af. Daardoor werden de volgende elementen stilzwijgend overgeslagen. Als er in een array met opslaggegevens een null-element zat, stopte de opslag op die plek. `continue` slaat alleen dat element over. **Dit is de meest merkbare wijziging** in .32 en .33. Als er na een upgrade naar .32 gegevens uit je opslag verdwenen, kwam dat door deze fout.

**`WasmBuildProcessor` serialiseert alle behaviours vooraf.** Voorheen voerde de processor bij elk doel de volgende regel uit.

```csharp
// Pass eventContext to serializer
dst.serializationData = WasmSerializer.SerializeBehaviour(src as IWasmSerialized, eventContext);
```

Nu haalt de processor de gegevens op die hij vooraf heeft geserialiseerd.

```csharp
Dictionary<int, WasmSerializedObject> serializedData = new();
foreach (WasmBehaviour behaviour in GetAllComponents<WasmBehaviour>())
    serializedData[behaviour.GetInstanceID()] = WasmSerializer.SerializeBehaviour(behaviour as IWasmSerialized, eventContext);
...
dst.serializationData = serializedData[src.GetInstanceID()];
```

De processor serialiseert elke behaviour precies één keer en hergebruikt het resultaat. Dat bespaart dubbel werk en voorkomt verschillen tussen doelen als de toestand van de serializer van aanroep tot aanroep varieert.

**[geverifieerd]** De versie van de runtimemodule **blijft `0.0.72`** en `WasmBuildUtility` is ongewijzigd. WASM.33 past alleen de CCK-editor aan. Voor deze oplossingen is geen nieuwe runtimebuild nodig.

**[waargenomen]** De beschikbare bindings zijn gelijk aan die in WASM.31 en .32. Het overzicht klopt nog.

## 4.0.0-Release-WASM.34

Exterrata plaatste deze build op 2026-06-13 zonder build-ID te vermelden.

**Ontwikkelaarsbericht** Het serialiseren van `UnityEngine.AnimationCurve` werkt nu goed. Dit is een niet-compatibele wijziging. Je moet alle WASM-content opnieuw bouwen.

Er zijn twee bestanden gewijzigd.

**[geverifieerd]** **Referenties naar `AnimationCurve` en `Gradient` worden correct geserialiseerd.** `WasmSerializedObject.ReferenceEntry` krijgt aparte `[SerializeField]`-velden voor `AnimationCurve` en `Gradient`, met twee nieuwe waarden voor `ReferenceKind`. Voorheen kwamen die waarden in het `[SerializeReference]`-veld voor managed objecten terecht. Unity slaat die typen daar niet op (het commentaar in de bron noemt het "yet more unity edge cases"). Hiermee is opgelost dat velden voor curves of kleurverlopen op je `WasmBehaviour` tijdens het uitvoeren leeg bleven.

De CCK stapte voor de runtimemodule over van `0.0.72` op **`0.0.73`**.
