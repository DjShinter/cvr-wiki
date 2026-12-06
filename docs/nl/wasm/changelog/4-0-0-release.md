---
title: 4.0.0-releasebuilds
description: Wijzigingen in de WASM-releasebuilds van CCK 4.0.0, van Release-WASM.28 tot en met Release-WASM.34.
tags: [wasm, changelog, history]
sourceHash: "e03ccdc838fc"
---

In de reeks `Release-WASM.N` van CCK 4.0.0 verandert het meest in Release-WASM.32, waarin de serializer grondig is aangepast.

## 4.0.0-Release-WASM.28 [#400-release-wasm28]

Deze build verscheen als eerste onder de naam `CCK_4.0.0_Release-WASM.28.unitypackage`, zonder het voorvoegsel `Preview.N`. In de aankondiging ontbreken de branch en het build-ID.

**Ontwikkelaarsbericht** Alle uitzonderingen komen voortaan in een `ScriptException` terecht, waarvan `ToString` duidelijkere foutinformatie geeft. De uitvoer vermeldt nu het pad naar het bronbestand, het regelnummer en de bronregel waarop de fout optrad, met een stacktrace die de aanroepen per stackframe weergeeft.

```text
KeyNotFoundException: Given key was not present in the dictionary
  at Namespace.Script.DoUpdate (C:/Projects/Game/Assets/Script.cs:45)
    'int value = dict[key];'
  at Namespace.Script.Update (C:/Projects/Game/Assets/Script.cs:23)
    'DoUpdate();'
```

**[geverifieerd]** Uit de vergelijking van `CCK_4.0.0_Preview.27-WASM.27.unitypackage` met `CCK_4.0.0_Release-WASM.28.unitypackage` volgt dat de enige inhoudelijke wijziging in de CCK-broncode in `WasmBuildUtility` staat.

```diff
- private const string CCKWasmModuleVersion = "0.0.65";
+ private const string CCKWasmModuleVersion = "0.0.66";
```

De wijziging in de CCK beperkt zich tot het vastleggen van de nieuwe versie van de runtimemodule. De code die uitzonderingen verpakt, zit in de WASM-module die automatisch naar `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/` wordt gedownload. Daardoor ontbreekt `ScriptException` in de broncode van het CCK-pakket.

De overige afwijkende hashes, van ongeveer 194 `*Links`-bestanden en `RegisterLinks.TMPro`, zijn het gevolg van opnieuw gegenereerde bindings. Daarbij is alleen de bestandsmetadata veranderd, want de inhoud komt regel voor regel overeen met WASM.27. Beide pakketten tellen 1135 bestanden, zonder toevoegingen of verwijderingen.

**[niet aangekondigd]** Bij de overgang van `CCK_4.0.0_Preview.27-WASM.27.unitypackage` naar `CCK_4.0.0_Release-WASM.28.unitypackage` veranderde de naamgeving. De aankondiging vermeldde dit niet. In het archief is dit de eerste build zonder het voorvoegsel `Preview.N`.

## 4.0.0-Release-WASM.29 [#400-release-wasm29]

Exterrata publiceerde deze build op 2026-05-12. Bij de publicatie zijn de branch en het build-ID niet vermeld.

**Ontwikkelaarsbericht** De afhandeling van uitzonderingen werkt nu ook bij projecten met veel code.

Deze correctie volgt op de introductie van `ScriptException` in WASM.28, omdat grote gastmodules problemen opleverden voor de nieuwe wrapper rond uitzonderingen.

**[geverifieerd]** De vergelijking van `CCK_4.0.0_Release-WASM.28.unitypackage` met `CCK_4.0.0_Release-WASM.29.unitypackage` wijst één gewijzigd bestand aan, `WasmBuildUtility`.

```diff
- private const string CCKWasmModuleVersion = "0.0.66";
+ private const string CCKWasmModuleVersion = "0.0.67";
```

Ditmaal zijn **geen** `*Links`-bestanden opnieuw gegenereerd. De bindings komen byte voor byte overeen met die van WASM.28, zoals ook blijkt uit de identieke hash van `AnimatorLinks`. Beide pakketten tellen 1135 bestanden, zonder toevoegingen of verwijderingen. De oplossing zit volledig in de runtimemodule die de CCK op `0.0.67` vastlegt.

## 4.0.0-Release-WASM.30 [#400-release-wasm30]

Exterrata publiceerde deze build op 2026-05-12, ongeveer drie uur na WASM.29. De branch en het build-ID ontbreken bij de publicatie.

**Ontwikkelaarsbericht** Deze build verhelpt een groot aantal fouten bij het gebruik van wiskundige typen van Unity.

De correcties betreffen typen uit `Unity.Mathematics`, zoals `float3` en `quaternion`, die sinds Preview.16-WASM.19 deel uitmaken van de module. Bij die typen was een regressie ontstaan in de omzetting van gegevens tussen gastmodule en host.

**[geverifieerd]** De vergelijking van `CCK_4.0.0_Release-WASM.29.unitypackage` met `CCK_4.0.0_Release-WASM.30.unitypackage` levert hetzelfde patroon op als de overgang van .28 naar .29, met `WasmBuildUtility` als enig gewijzigd bestand.

```diff
- private const string CCKWasmModuleVersion = "0.0.67";
+ private const string CCKWasmModuleVersion = "0.0.68";
```

De bindings hoefden niet opnieuw te worden gegenereerd. Zonder toevoegingen of verwijderingen blijft het pakket op 1135 bestanden. De correctie zit in runtimemodule `0.0.68`.

**[waargenomen]** WASM.28, .29 en .30 verschillen uitsluitend in de vastgelegde versie van de runtimemodule, die van `0.0.66` via `0.0.67` naar `0.0.68` gaat. Omdat in de broncode van het CCK-pakket telkens alleen die ene versieregel verandert, geldt het overzicht van de [beschikbare bindings](/wasm/api/bindings-surface/) voor WASM.28 ook voor .29 en .30. Pas in WASM.31 verandert het aanbod aan bindings weer.

## 4.0.0-Release-WASM.31 [#400-release-wasm31]

NotAKid publiceerde build **23402374** op de branch `feature_wasm`.

**Ontwikkelaarsbericht** Nieuw zijn de bindings voor de typen `UnityEngine.JointSpring`, `UnityEngine.WheelFrictionCurve` en `UnityEngine.WheelCollider` en voor het attribuut `UnityEngine.RequireComponent`. De omleiding van UnityEvent-aanroepen houdt nu ook rekening met eigenschappen op de aangesproken `Behaviour` zelf. In de praktijk is dat alleen van belang voor `enabled`. Enkele niet-ondersteunde gebeurtenissen worden voortaan genegeerd, zodat er geen ongeldige omleiding ontstaat.

**[geverifieerd]** De vergelijking van `CCK_4.0.0_Release-WASM.30.unitypackage` met `CCK_4.0.0_Release-WASM.31.unitypackage` levert **drie nieuwe bestanden** op.

| Bestand | Toelichting |
| --- | --- |
| `JointSpringLinks` | Gegenereerd bestand dat via `JointSpringLink.BindFunctions` in `RegisterLinks.UnityEngine` wordt geregistreerd. |
| `WheelColliderLinksManual` | Handgeschreven bestand dat ook de binding voor `WheelFrictionCurve` bevat, zodat een apart bestand voor `WheelFrictionCurve` ontbreekt. |
| `WheelHitLinksManual` | Handgeschreven bestand voor de struct die `WheelCollider.GetGroundHit` teruggeeft. Het pakket bevat deze binding ook, hoewel het ontwikkelaarsbericht die niet vermeldt. |

Met die drie bestanden komen er **vier** typen bij (`JointSpring`, `WheelCollider`, `WheelFrictionCurve`, `WheelHit`). Daarmee groeit het overzicht van de [beschikbare bindings](/wasm/api/bindings-surface/) van 285 naar 289 typen.

De **inhoudelijke wijzigingen in de broncode** omvatten de nieuwe omleiding van UnityEvent-aanroepen in `WasmBuildProcessor`. Daarnaast regelen `BindingManager`, `TypeMap` en `WasmAccessManager` voortaan de registratie en toegangscontrole voor de nieuwe typen en het attribuut `RequireComponent`. Ook `RegisterLinks.UnityEngine` en `RegisterLinks.CVR` zijn aangepast. De nieuwe CCK-component `ABI.CCK.Components.CVRWheelController` in `Assembly-CSharp.dll` gebruikt `WheelFrictionCurve`.

Doordat de nieuwe typen de bestaande type-ID's doen opschuiven, heeft de generator 126 `*Links`-bestanden opnieuw geschreven. Zonder verwijderingen stijgt het totale aantal bestanden van 1135 naar 1138. De CCK stapt voor de runtimemodule over van `0.0.68` op **`0.0.71`** en slaat de interne versies `0.0.69` en `0.0.70` over.

**[waargenomen]** Voor `WheelCollider` en `WheelHit` zijn **handgeschreven** shims gebruikt (`*LinksManual`), net als voor `Debug`, `GameObject`, `GraphicsBuffer` en `Object`. De brongenerator kan die bindings niet zelf maken. Zo heeft WheelCollider overloads en methoden met `out`-parameters, waaronder `GetGroundHit(out WheelHit)`. `RequireComponent` is een attribuut en staat daarom buiten het overzicht van aanroepbare typen. Het telt nu wel mee bij de controle op vereiste componenten tijdens de build.

## 4.0.0-Release-WASM.32 [#400-release-wasm32]

In de aankondiging ontbreekt een `Build ID`. Omdat de oorspronkelijke bewoording van het ontwikkelaarsbericht niet is bewaard, is deze beschrijving gebaseerd op een vergelijking met het pakket van WASM.31.

**Waargenomen wijzigingen** (alle verschillen uit de vergelijking van `CCK_4.0.0_Release-WASM.31.unitypackage` met `CCK_4.0.0_Release-WASM.32.unitypackage`).

**Basisversie van de CCK van `4.0.0` naar `4.0.1`.** De wijziging staat in `CVRCommon`.

```diff
- public const string BaseVersion = "4.0.0";
- public const string ReleaseType = ReleaseTypes.Release /*+ ".26"*/;
+ public const string BaseVersion = "4.0.1";
+ public const string ReleaseType = ReleaseTypes.Release;
+ public const int PreviewNumber = 1;
```

De statische eigenschap `CCK_UNITYPACKAGE_NAME` maakt plaats voor de methode `GetUnityPackageName(bool isWasm = false)`. Bij een aanroep vanuit de WASM-tools voegt die methode het achtervoegsel `_WASM` toe, en het achtervoegsel `.<PreviewNumber>` hoort bij releases van het type `Preview`. Daardoor kan de **volgende previewbuild** verschijnen als `CCK_WASM_4.0.1_Preview.1.unitypackage`, terwijl de pakketnaam voorheen het patroon `CCK_4.0.0_Preview.N-WASM.M.unitypackage` volgde. De huidige `Release`-builds behouden de naam `CCK_4.0.0_Release-WASM.<n>.unitypackage`, omdat de methode bij `ReleaseType == Release` het previewnummer weglaat.

**Herschrijving van `WasmSerializer`.** Bij een vergelijking met null volgt de serializer voortaan de regels van Unity. Voor velden met een objecttype ziet die controle er als volgt uit.

```csharp
bool isNull = obj is UnityEngine.Object unityObj ? unityObj == null : obj == null;
data.AddRange(BitConverter.GetBytes(isNull));
if (isNull) return;
```

(WASM.33 vervangt de `return` in dit fragment door `continue`.) De vorige implementatie castte rechtstreeks naar `UnityEngine.Object` en toetste met `obj == null`. Daardoor kon de speciale waarde voor een vernietigd Unity-object waarvan de referentie nog bestaat ongemerkt door de serialisatie komen.

**Nieuwe structuur van `WasmSerializedObject`** (ongeveer 40 gewijzigde regels). De buildprocessor hieronder laat zien dat referenties nu in wrappers worden bewaard.

**Omleiding van referenties door `WasmBuildProcessor`.** Via `serializedObject.references[i]` levert de array nu een wrapper met een eigenschap `.Value`. De buildprocessor past de referentie via die eigenschap aan.

```diff
- Object reference = serializedObject.references[i];
- if (reference is WasmBehaviour && replacementMap.TryGetValue(reference.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
-     serializedObject.references[i] = runtimeBehaviour.Item2;
+ object reference = serializedObject.references[i].Value;
+ if (reference is WasmBehaviour b && replacementMap.TryGetValue(b.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
+     serializedObject.references[i].Value = runtimeBehaviour.Item2;
```

De cast gebruikt voortaan het algemenere type `object`. De buildprocessor leest de instantie-ID uit de gevonden `WasmBehaviour b` en wijst de vervangende waarde toe via `.Value`. Ook code die het veld later uitleest, bijvoorbeeld wanneer de runtime het geserialiseerde object laadt, moet de waarde via `.Value` ophalen.

**Correctie van het menulabel van `CVRLineRendererHelper`.**

```diff
- [AddComponentMenu("ChilloutVR/CVR Leg")]
+ [AddComponentMenu("ChilloutVR/CVR Line Renderer Helper")]
```

Bij een eerdere release was het label abusievelijk uit `CVRLeg` overgenomen.

Het binaire bestand **`WasmSourceGenerator.dll`** is bijgewerkt en laat zich niet regel voor regel vergelijken. De update houdt vermoedelijk verband met de nieuwe wrapper met `.Value` en de aanpassingen aan de serializer.

Door het opnieuw genereren is de hash van `RegisterLinks.UnityEngine`, `RegisterLinks.CVR`, `TypeMap`, `WheelColliderLinksManual`, `WheelHitLinksManual`, `CVRParameterStream` en `CCK_CVRParameterStreamEditorEntries` veranderd, terwijl de broncode regel voor regel gelijk is gebleven.

De vastgelegde versie van de runtimemodule gaat één stap omhoog, van `0.0.71` naar **`0.0.72`**. De generator heeft 127 `*Links`-bestanden opnieuw geschreven. Zonder toevoegingen of verwijderingen blijft het totaal op 1138 bestanden.

**[waargenomen]** Omdat er geen `*Links`-bestanden zijn bijgekomen of verdwenen, zijn dezelfde bindings beschikbaar als in WASM.31. Het overzicht van de [beschikbare bindings](/wasm/api/bindings-surface/) voor WASM.31 geldt dus nog steeds voor alle 289 typen.

## 4.0.0-Release-WASM.33 [#400-release-wasm33]

Deze hotfix bouwt voort op WASM.32. Bij de aankondiging ontbreekt een `Build ID` en de oorspronkelijke bewoording van het ontwikkelaarsbericht is niet bewaard.

**Waargenomen wijzigingen** (twee bestanden bij vergelijking per regel).

**Correctie in `WasmSerializer` met vervanging van `return` door `continue`.** In WASM.32 gebruikte de serializer bij een null-waarde `return` in de lus die de elementen van een array of lijst verwerkt.

```diff
- if (isNull) return;
- if (element == null) return;
+ if (isNull) continue;
+ if (element == null) continue;
```

Bij het eerste null-element in een lijst brak `return` de *hele* serialisatie af, waardoor de serializer geen van de volgende elementen wegschreef en daar ook geen melding van gaf. Een array met opslaggegevens werd zo afgekapt bij het eerste null-element. Met `continue` slaat de serializer alleen dat element over. **Dit is voor gebruikers de meest merkbare wijziging** in .32 en .33, aangezien deze fout verklaart waarom er na een upgrade naar .32 gegevens in de opslag ontbraken.

**Voorafgaande serialisatie door `WasmBuildProcessor`.** Voorheen serialiseerde de processor de gegevens rechtstreeks voor elk doel.

```csharp
// Pass eventContext to serializer
dst.serializationData = WasmSerializer.SerializeBehaviour(src as IWasmSerialized, eventContext);
```

De processor serialiseert de gegevens nu vooraf en zoekt het resultaat per doel op.

```csharp
Dictionary<int, WasmSerializedObject> serializedData = new();
foreach (WasmBehaviour behaviour in GetAllComponents<WasmBehaviour>())
    serializedData[behaviour.GetInstanceID()] = WasmSerializer.SerializeBehaviour(behaviour as IWasmSerialized, eventContext);
...
dst.serializationData = serializedData[src.GetInstanceID()];
```

Doordat de processor elke component precies één keer serialiseert en het resultaat hergebruikt, vervalt dubbel werk en blijven de gegevens voor alle doelen gelijk, ook als de toestand van de serializer tussen aanroepen varieert.

**[geverifieerd]** De CCK legt de runtimemodule **nog steeds vast op `0.0.72`**. In `WasmBuildUtility` verandert niets. Omdat WASM.33 uitsluitend de CCK-editor aanpast, is voor deze correcties geen nieuwe runtimebuild nodig.

**[waargenomen]** Het overzicht van de beschikbare bindings blijft geldig, aangezien deze build dezelfde bindings biedt als WASM.31 en .32.

## 4.0.0-Release-WASM.34 [#400-release-wasm34]

Exterrata publiceerde deze build op 2026-06-13. Bij de publicatie ontbreekt een build-ID.

**Ontwikkelaarsbericht** Deze build corrigeert de serialisatie van `UnityEngine.AnimationCurve` alsnog. Omdat de wijziging niet compatibel is met eerdere builds, moet alle WASM-content opnieuw worden gebouwd.

De wijziging betreft twee bestanden.

**[geverifieerd]** **Correcte serialisatie van referenties naar `AnimationCurve` en `Gradient`.** `WasmSerializedObject.ReferenceEntry` krijgt afzonderlijke velden met `[SerializeField]` voor `AnimationCurve` en `Gradient`, plus twee nieuwe waarden voor `ReferenceKind`. Voorheen kwamen beide typen in het `[SerializeReference]`-veld voor managed objecten terecht, waarin Unity deze waarden niet opslaat. Het broncommentaar noemt dit ‘weer van die randgevallen in Unity’. Daarmee is verholpen dat velden voor animatiecurves of kleurverlopen op een `WasmBehaviour` tijdens het uitvoeren leeg bleven.

Voor de runtimemodule stapt de CCK over van `0.0.72` op **`0.0.73`**.
