---
title: Release-builds af 4.0.0
description: Builds af CCK med WASM fra 4.0.0 Release-WASM.28 til Release-WASM.34.
tags: [wasm, changelog, history]
sourceHash: "e03ccdc838fc"
---

Her finder du `Release-WASM.N`-buildene af CCK 4.0.0. Den største ændring kom i Release-WASM.32, hvor serialiseringen blev lagt om.

## 4.0.0-Release-WASM.28

Det første build, der udkom som `CCK_4.0.0_Release-WASM.28.unitypackage` (uden `Preview.N`-præfiks). Opslaget angav hverken gren eller build-id.

**Udvikleropslag:** Undtagelserne skulle nu være lettere at forstå. Alle undtagelser pakkes nu ind i en `ScriptException`, som giver en bedre `ToString`. Outputtet viser nu stien til kildefilen, linjenummeret, selve linjen, hvor fejlen opstod, og en kaldestak pr. billede:

```text
KeyNotFoundException: Given key was not present in the dictionary
  at Namespace.Script.DoUpdate (C:/Projects/Game/Assets/Script.cs:45)
    'int value = dict[key];'
  at Namespace.Script.Update (C:/Projects/Game/Assets/Script.cs:23)
    'DoUpdate();'
```

**[verificeret]** En sammenligning af `CCK_4.0.0_Preview.27-WASM.27.unitypackage` og `CCK_4.0.0_Release-WASM.28.unitypackage` viser kun én ændring i CCK-koden med praktisk betydning. Den ligger i `WasmBuildUtility`:

```diff
- private const string CCKWasmModuleVersion = "0.0.65";
+ private const string CCKWasmModuleVersion = "0.0.66";
```

CCK fastlåser blot den nye version af kørselsmodulet. Koden, der pakker undtagelser ind, ligger i WASM-modulet, som hentes automatisk (`%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`). Derfor finder du ingen `ScriptException` i pakkens kildekode.

Alle andre forskelle i indholdets hashværdier (cirka 194 `*Links`-filer samt `RegisterLinks.TMPro`) skyldes, at bindingerne blev genereret på ny. Indholdet er identisk linje for linje med WASM.27. Kun filernes metadata ændrede sig. Ingen filer blev tilføjet eller fjernet mellem WASM.27 og WASM.28. Begge pakker indeholder 1135 poster.

**[ikke nævnt i opslaget]** Pakkens navn blev ændret fra `CCK_4.0.0_Preview.27-WASM.27.unitypackage` til `CCK_4.0.0_Release-WASM.28.unitypackage`. Udviklernes opslag nævnte det ikke, men det er det første build i arkivet uden `Preview.N`-præfiks.

## 4.0.0-Release-WASM.29

Opslået af Exterrata den 12. maj 2026. Opslaget angav hverken gren eller build-id.

**Udvikleropslag:** Rettede en fejl, hvor håndteringen af undtagelser gik i stykker, hvis dit projekt indeholdt for meget kode.

Det er en opfølgning på arbejdet med `ScriptException` i WASM.28, hvor store gæstemoduler gav problemer med den nye wrapper til undtagelser.

**[verificeret]** En sammenligning af `CCK_4.0.0_Release-WASM.28.unitypackage` og `CCK_4.0.0_Release-WASM.29.unitypackage` viser, at kun `WasmBuildUtility` er ændret:

```diff
- private const string CCKWasmModuleVersion = "0.0.66";
+ private const string CCKWasmModuleVersion = "0.0.67";
```

**Ingen** `*Links`-filer blev genereret på ny denne gang. API-grænsefladen for bindingerne er identisk byte for byte med WASM.28 (f.eks. har `AnimatorLinks` samme hashværdi). Ingen filer blev tilføjet eller fjernet, og begge pakker indeholder 1135 poster. Hele rettelsen ligger i kørselsmodul `0.0.67`, som CCK fastlåser.

## 4.0.0-Release-WASM.30

Opslået af Exterrata den 12. maj 2026 (cirka 3 timer efter WASM.29). Opslaget angav hverken gren eller build-id.

**Udvikleropslag:** Rettede en række fejl i Unitys matematiktyper.

Det gælder de `Unity.Mathematics`-typer (`float3`, `quaternion` osv.), der blev tilføjet til modulet i Preview.16-WASM.19. Konverteringen og overførslen af disse typer mellem gæst og vært var holdt op med at virke korrekt.

**[verificeret]** En sammenligning af `CCK_4.0.0_Release-WASM.29.unitypackage` og `CCK_4.0.0_Release-WASM.30.unitypackage` viser det samme mønster som skiftet fra .28 til .29. Kun `WasmBuildUtility` er ændret:

```diff
- private const string CCKWasmModuleVersion = "0.0.67";
+ private const string CCKWasmModuleVersion = "0.0.68";
```

Ingen bindinger blev genereret på ny. Ingen filer blev tilføjet eller fjernet, og begge pakker indeholder 1135 poster. Rettelsen ligger i kørselsmodul `0.0.68`.

**[observeret]** WASM.28, .29 og .30 opdaterer kun versionen af kørselsmodulet (fra `0.0.66` via `0.0.67` til `0.0.68`). Den eneste ændring i CCK-pakkens kode med praktisk betydning er linjen, der fastlåser versionen. Derfor gælder [Bindingskataloget](/wasm/api/bindings-surface/) for WASM.28 også for .29 og .30. WASM.31 nedenfor er det første build efter .28, der ændrer, hvad bindingerne giver adgang til.

## 4.0.0-Release-WASM.31

Gren `feature_wasm`, build-id **23402374**. Opslået af NotAKid.

**Udvikleropslag:** Tilføjede bindinger til typerne `UnityEngine.JointSpring`, `UnityEngine.WheelFrictionCurve` og `UnityEngine.WheelCollider` samt attributten `UnityEngine.RequireComponent`. Omlægningen af Unity-hændelser håndterer nu tilfælde, hvor målegenskaben findes på selve den `Behaviour`, der er mål for hændelsen. I praksis havde det kun betydning, når målet var `enabled`. Flere hændelser uden understøttelse har nu ingen virkning, så de ikke længere bliver koblet forkert om.

**[verificeret]** En sammenligning af `CCK_4.0.0_Release-WASM.30.unitypackage` og `CCK_4.0.0_Release-WASM.31.unitypackage` viser, at **3 filer blev tilføjet**:

| Fil | Bemærkninger |
| --- | --- |
| `JointSpringLinks` | Genereres automatisk og registreres via `JointSpringLink.BindFunctions` i `RegisterLinks.UnityEngine`. |
| `WheelColliderLinksManual` | Skrevet i hånden. Bindingen til `WheelFrictionCurve` ligger også her, så der er ingen særskilt fil til `WheelFrictionCurve`. |
| `WheelHitLinksManual` | Skrevet i hånden. Indeholder bindingen til den struct, som `WheelCollider.GetGroundHit` returnerer. Den fulgte med buildet, selv om den **ikke** var nævnt i udvikleropslaget. |

Bindingerne giver altså adgang til **4** nye typer (`JointSpring`, `WheelCollider`, `WheelFrictionCurve`, `WheelHit`). Antallet i [Bindingskataloget](/wasm/api/bindings-surface/) steg fra 285 til 289.

**Andre ændringer i kildekoden** omfatter `WasmBuildProcessor` (omlægning af hændelser), `BindingManager`, `TypeMap` og `WasmAccessManager` (registrering og adgang for de nye typer og attributten `RequireComponent`) samt `RegisterLinks.UnityEngine` og `RegisterLinks.CVR`. CCK fik også den nye komponent `ABI.CCK.Components.CVRWheelController` i `Assembly-CSharp.dll`, som bruger `WheelFrictionCurve`.

126 `*Links`-filer blev genereret på ny. Når der indsættes nye typer, forskydes type-id'erne, og bindingsgeneratoren skriver filerne igen. Ingen filer blev fjernet, og antallet steg fra 1135 til 1138 poster. Den fastlåste version af kørselsmodulet gik fra `0.0.68` til **`0.0.71`** (de interne versioner `0.0.69` og `0.0.70` blev sprunget over).

**[observeret]** `WheelCollider` og `WheelHit` har **håndskrevne** adaptere (`*LinksManual`), ligesom `Debug`, `GameObject`, `GraphicsBuffer` og `Object`. Kildegeneratoren kan ikke generere bindingerne automatisk. WheelCollider har f.eks. overbelastede metoder og metoder med `out`-parametre som `GetGroundHit(out WheelHit)`. `RequireComponent` er en attribut og optræder derfor ikke på listen over typer, du kan kalde fra WASM. Attributten genkendes nu, når buildet kontrollerer komponentkrav.

## 4.0.0-Release-WASM.32

Opslaget angav intet `Build ID`. Udvikleropslaget blev ikke gemt ordret. Afsnittet er rekonstrueret ud fra forskellene mellem pakken og WASM.31.

**Observerede ændringer** (hele listen fra en sammenligning af `CCK_4.0.0_Release-WASM.31.unitypackage` og `CCK_4.0.0_Release-WASM.32.unitypackage`):

**CCK's grundversion steg fra `4.0.0` til `4.0.1`.** I `CVRCommon`:

```diff
- public const string BaseVersion = "4.0.0";
- public const string ReleaseType = ReleaseTypes.Release /*+ ".26"*/;
+ public const string BaseVersion = "4.0.1";
+ public const string ReleaseType = ReleaseTypes.Release;
+ public const int PreviewNumber = 1;
```

Den tidligere statiske egenskab `CCK_UNITYPACKAGE_NAME` blev erstattet af metoden `GetUnityPackageName(bool isWasm = false)`. Metoden tilføjer endelsen `_WASM`, når den kaldes fra WASM-værktøjerne, og endelsen `.<PreviewNumber>` for udgivelser af typen `Preview`. Det **næste preview-build** kunne derfor udkomme som `CCK_WASM_4.0.1_Preview.1.unitypackage`, hvor tidligere builds fulgte mønsteret `CCK_4.0.0_Preview.N-WASM.M.unitypackage`. De aktuelle `Release`-builds beholder filnavnet `CCK_4.0.0_Release-WASM.<n>.unitypackage`, fordi `ReleaseType == Release` vælger grenen uden preview-nummer.

**`WasmSerializer` er omskrevet**, så den følger Unitys regler for sammenligning med null. Felter med objekttype går nu gennem denne kode:

```csharp
bool isNull = obj is UnityEngine.Object unityObj ? unityObj == null : obj == null;
data.AddRange(BitConverter.GetBytes(isNull));
if (isNull) return;
```

(Bemærk `return` her. I WASM.33 nedenfor ændres den til `continue`.) Den tidligere kode castede direkte til `UnityEngine.Object` og brugte `obj == null`. Det lod Unitys markør for et destrueret objekt, hvis reference stadig fandtes, passere ubemærket gennem serialiseringen.

**`WasmSerializedObject` er omstruktureret** (cirka 40 ændrede linjer). Referencer ligger nu i wrappere, som du kan se i ændringen af buildprocessen nedenfor.

**Omlægning af referencer i `WasmBuildProcessor`.** Arrayet `serializedObject.references[i]` giver nu adgang til poster pakket ind i wrappere med egenskaben `.Value`. Koden til omlægning ser sådan ud:

```diff
- Object reference = serializedObject.references[i];
- if (reference is WasmBehaviour && replacementMap.TryGetValue(reference.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
-     serializedObject.references[i] = runtimeBehaviour.Item2;
+ object reference = serializedObject.references[i].Value;
+ if (reference is WasmBehaviour b && replacementMap.TryGetValue(b.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
+     serializedObject.references[i].Value = runtimeBehaviour.Item2;
```

Castet bruger nu den bredere type `object`, instans-id'et læses fra den fundne `WasmBehaviour b`, og tildelingen sker via `.Value`. Kode, der læser feltet senere, f.eks. kørselsmiljøet, når det indlæser det serialiserede objekt, skal også gå gennem `.Value`.

**Rettelse af menunavnet for `CVRLineRendererHelper`:**

```diff
- [AddComponentMenu("ChilloutVR/CVR Leg")]
+ [AddComponentMenu("ChilloutVR/CVR Line Renderer Helper")]
```

Det retter en kopieringsfejl fra `CVRLeg` i en tidligere udgivelse.

**`WasmSourceGenerator.dll`** blev opdateret. Filen er binær, så ændringerne kan ikke sammenlignes som tekst. Opdateringen hænger sandsynligvis sammen med den nye wrapper med `.Value` og ændringerne i serialiseringen.

De følgende filer har nye hashværdier efter regenerering, men indholdet er stadig identisk linje for linje: `RegisterLinks.UnityEngine`, `RegisterLinks.CVR`, `TypeMap`, `WheelColliderLinksManual`, `WheelHitLinksManual`, `CVRParameterStream`, `CCK_CVRParameterStreamEditorEntries`.

Den fastlåste version af kørselsmodulet gik ét trin op, fra `0.0.71` til **`0.0.72`**. 127 `*Links`-filer blev genereret på ny. Ingen filer blev tilføjet eller fjernet, og antallet ligger stadig på 1138 poster.

**[observeret]** API-grænsefladen for bindingerne er den samme som i WASM.31. Ingen `*Links`-filer blev tilføjet eller fjernet. [Bindingskataloget](/wasm/api/bindings-surface/) for WASM.31 med 289 typer gælder stadig.

## 4.0.0-Release-WASM.33

Hasterettelse til WASM.32. Intet `Build ID` blev angivet, og udvikleropslaget blev ikke gemt ordret.

**Observerede ændringer** (2 filer med de samme linjeændringer):

**Fejlrettelse i `WasmSerializer` fra `return` til `continue`.** I WASM.32 håndterede `return` null-værdier i de løkker, der serialiserer hvert element i arrays og lister:

```diff
- if (isNull) return;
- if (element == null) return;
+ if (isNull) continue;
+ if (element == null) continue;
```

Med `return` afbrød det første null-element i en liste *hele* serialiseringen, så ingen af de efterfølgende elementer blev skrevet. Gemte data med et null-element i et array blev derfor afkortet ved det element. `continue` springer kun det ene element over. **Det er den mest mærkbare ændring for brugerne** i .32 og .33. Hvis dine gemte data så ud til at miste poster efter opgraderingen til .32, var det denne fejl, du stødte på.

**`WasmBuildProcessor` serialiserer alle scriptkomponenter én gang og slår derefter dataene op.** Tidligere stod følgende kald:

```csharp
// Pass eventContext to serializer
dst.serializationData = WasmSerializer.SerializeBehaviour(src as IWasmSerialized, eventContext);
```

direkte i koden for hvert mål. Nu bruges følgende:

```csharp
Dictionary<int, WasmSerializedObject> serializedData = new();
foreach (WasmBehaviour behaviour in GetAllComponents<WasmBehaviour>())
    serializedData[behaviour.GetInstanceID()] = WasmSerializer.SerializeBehaviour(behaviour as IWasmSerialized, eventContext);
...
dst.serializationData = serializedData[src.GetInstanceID()];
```

Hver scriptkomponent serialiseres præcis én gang, og resultatet genbruges. Det sparer gentaget arbejde og forhindrer forskelle mellem målene, hvis serialiseringens tilstand kunne variere fra kald til kald.

**[verificeret]** Kørselsmodulet **bliver på `0.0.72`**. `WasmBuildUtility` blev ikke ændret. WASM.33 retter kun CCK-editoren, så rettelserne virker med det eksisterende kørselsmodul.

**[observeret]** API-grænsefladen for bindingerne er den samme som i WASM.31 og .32. Bindingskataloget gælder stadig.

## 4.0.0-Release-WASM.34

Opslået af Exterrata den 13. juni 2026 uden build-id.

**Udvikleropslag:** Denne gang er serialiseringen af `UnityEngine.AnimationCurve` rettet. Ændringen bryder kompatibiliteten, så alt WASM-indhold skal bygges igen.

To filer blev ændret.

**[verificeret]** **Referencer til `AnimationCurve` og `Gradient` serialiseres korrekt.** `WasmSerializedObject.ReferenceEntry` får særskilte felter med `[SerializeField]` til `AnimationCurve` og `Gradient` samt to nye `ReferenceKind`-værdier. Tidligere endte værdierne i feltet med `[SerializeReference]` til administrerede objekter, som Unity ikke gemmer for disse typer (kommentaren i koden kalder det "yet more unity edge cases"). Hvis dine kurve- eller gradientfelter på en `WasmBehaviour` kom tilbage tomme under kørsel, retter denne ændring det.

Den fastlåste version af kørselsmodulet gik fra `0.0.72` til **`0.0.73`**.
