---
title: Release-builds af CCK 4.0.0
description: CCK 4.0.0 med WASM fra Release-WASM.28 til Release-WASM.34.
tags: [wasm, changelog, history]
sourceHash: "e03ccdc838fc"
---

Blandt `Release-WASM.N`-buildene af CCK 4.0.0 står Release-WASM.32 for den største ændring, da det lagde serialiseringen om.

## 4.0.0-Release-WASM.28 [#400-release-wasm28]

Det var det første build, der blev udgivet som `CCK_4.0.0_Release-WASM.28.unitypackage`, altså uden præfikset `Preview.N`. Opslaget oplyste hverken gren eller build-id.

Ifølge **udvikleropslaget** skulle undtagelser nu være lettere at forstå, fordi alle undtagelser pakkes ind i en `ScriptException` med et mere informativt resultat fra `ToString`. Som i eksemplet nedenfor viser staksporet nu stien til kildefilen, linjenummeret og den konkrete kodelinje for hvert kald.

```text
KeyNotFoundException: Given key was not present in the dictionary
  at Namespace.Script.DoUpdate (C:/Projects/Game/Assets/Script.cs:45)
    'int value = dict[key];'
  at Namespace.Script.Update (C:/Projects/Game/Assets/Script.cs:23)
    'DoUpdate();'
```

**[verificeret]** Sammenligner man `CCK_4.0.0_Preview.27-WASM.27.unitypackage` med `CCK_4.0.0_Release-WASM.28.unitypackage`, er versionsændringen i `WasmBuildUtility` nedenfor den eneste ændring af betydning i CCK's kildekode.

```diff
- private const string CCKWasmModuleVersion = "0.0.65";
+ private const string CCKWasmModuleVersion = "0.0.66";
```

I selve CCK angives kun den nye faste version af kørselsmodulet. Indpakningen af undtagelser sker i WASM-modulet, som hentes automatisk til `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`, og derfor indeholder pakkens kildekode ingen `ScriptException`.

De øvrige forskelle i filernes hashværdier (omkring 194 `*Links`-filer og `RegisterLinks.TMPro`) opstod, da bindingskoden blev genereret på ny. Hver linje er identisk med den tilsvarende linje i WASM.27, så ændringerne ligger udelukkende i filernes metadata. Pakkerne indeholder hver 1135 poster, og ingen filer er tilføjet eller fjernet.

**[ikke nævnt i opslaget]** Pakken skiftede navn fra `CCK_4.0.0_Preview.27-WASM.27.unitypackage` til `CCK_4.0.0_Release-WASM.28.unitypackage`. Selv om udvikleropslaget ikke omtaler ændringen, er det det første build i arkivet uden præfikset `Preview.N`.

## 4.0.0-Release-WASM.29 [#400-release-wasm29]

Exterrata offentliggjorde buildet den 12. maj 2026 uden at angive gren eller build-id.

Ifølge **udvikleropslaget** retter buildet en fejl, der fik håndteringen af undtagelser til at svigte i projekter med for meget kode.

Rettelsen følger op på `ScriptException` fra WASM.28, fordi den nye wrapper til undtagelser gav problemer med store gæstemoduler.

**[verificeret]** Sammenligningen af `CCK_4.0.0_Release-WASM.28.unitypackage` med `CCK_4.0.0_Release-WASM.29.unitypackage` viser, at ændringen nedenfor i `WasmBuildUtility` er den eneste filændring.

```diff
- private const string CCKWasmModuleVersion = "0.0.66";
+ private const string CCKWasmModuleVersion = "0.0.67";
```

Bindingsgeneratoren skrev **ingen** `*Links`-filer på ny. Bindingernes API-grænseflade er identisk med WASM.28 byte for byte, og for eksempel har `AnimatorLinks` samme hashværdi. Der er hverken tilføjet eller fjernet filer, så begge pakker har 1135 poster. Hele rettelsen ligger i kørselsmodulet, som CCK nu bruger i den faste version `0.0.67`.

## 4.0.0-Release-WASM.30 [#400-release-wasm30]

Exterrata offentliggjorde buildet den 12. maj 2026, omkring tre timer efter WASM.29, uden at oplyse gren eller build-id.

**Udvikleropslaget** omtaler en række rettelser til Unitys matematiktyper.

Rettelserne gælder typerne fra `Unity.Mathematics`, herunder `float3` og `quaternion`, som kom med i modulet i Preview.16-WASM.19. Efterfølgende var der opstået fejl i konverteringen og overførslen af disse typer mellem gæst og vært.

**[verificeret]** En sammenligning af `CCK_4.0.0_Release-WASM.29.unitypackage` med `CCK_4.0.0_Release-WASM.30.unitypackage` viser samme mønster som skiftet fra .28 til .29. Den eneste ændring ligger i `WasmBuildUtility` og er vist nedenfor.

```diff
- private const string CCKWasmModuleVersion = "0.0.67";
+ private const string CCKWasmModuleVersion = "0.0.68";
```

Bindingskoden blev ikke genereret på ny, og der er hverken tilføjet eller fjernet filer, så begge pakker indeholder fortsat 1135 poster. Rettelsen ligger i version `0.0.68` af kørselsmodulet.

**[observeret]** WASM.28, .29 og .30 ændrer kun kørselsmodulets version fra `0.0.66` over `0.0.67` til `0.0.68`. Da linjen med den faste version er den eneste funktionelle ændring i CCK-pakkens kildekode, gælder udgaven af [bindingskataloget](/wasm/api/bindings-surface/) for WASM.28 også for .29 og .30. Først i WASM.31 nedenfor ændres bindingernes API-grænseflade.

## 4.0.0-Release-WASM.31 [#400-release-wasm31]

NotAKid offentliggjorde buildet på grenen `feature_wasm` med build-id **23402374**.

**Udvikleropslaget** beskriver nye bindinger til typerne `UnityEngine.JointSpring`, `UnityEngine.WheelFrictionCurve` og `UnityEngine.WheelCollider` samt attributten `UnityEngine.RequireComponent`. Ved omlægning af Unity-hændelser håndterer CCK nu også den situation, hvor den egenskab, hændelsen peger på, sidder direkte på den pågældende `Behaviour`. I praksis havde det kun betydning, når hændelsen pegede på `enabled`. Flere hændelser, som CCK ikke understøtter, får nu ingen virkning, hvor CCK før lagde dem om på en måde, der gav en defekt forbindelse.

**[verificeret]** Sammenligningen af `CCK_4.0.0_Release-WASM.30.unitypackage` med `CCK_4.0.0_Release-WASM.31.unitypackage` viser, at de **tre filer** i tabellen er nye.

| Fil | Bemærkninger |
| --- | --- |
| `JointSpringLinks` | CCK genererer filen automatisk og registrerer bindingerne via `JointSpringLink.BindFunctions` i `RegisterLinks.UnityEngine`. |
| `WheelColliderLinksManual` | Håndskrevet bindingskode. Filen indeholder også bindingen til `WheelFrictionCurve`, så der er ingen særskilt fil til `WheelFrictionCurve`. |
| `WheelHitLinksManual` | Håndskrevet binding til den struct, som `WheelCollider.GetGroundHit` returnerer. Bindingen fulgte med i buildet, selv om udvikleropslaget **ikke** nævnte den. |

De tre filer føjer dermed **fire** typer (`JointSpring`, `WheelCollider`, `WheelFrictionCurve` og `WheelHit`) til [bindingskataloget](/wasm/api/bindings-surface/), som voksede fra 285 til 289 typer.

**Øvrige ændringer i kildekoden.** Ud over den kode, der blev genereret på ny, ændredes `WasmBuildProcessor`, der lægger Unity-hændelser om, og `BindingManager`, `TypeMap` og `WasmAccessManager`, der registrerer og giver adgang til de nye typer og attributten `RequireComponent`. Der er også ændringer i `RegisterLinks.UnityEngine` og `RegisterLinks.CVR`, og CCK fik den nye komponent `ABI.CCK.Components.CVRWheelController` i `Assembly-CSharp.dll`, som bruger `WheelFrictionCurve`.

Bindingsgeneratoren skrev 126 `*Links`-filer på ny, fordi type-id'erne forskydes, når der indsættes nye typer. Ingen filer blev fjernet, og antallet af poster steg fra 1135 til 1138. CCK ændrede den faste version af kørselsmodulet fra `0.0.68` til **`0.0.71`** og sprang de to interne versioner `0.0.69` og `0.0.70` over.

**[observeret]** Bindingerne til `WheelCollider` og `WheelHit` bruger **håndskrevne** adaptere (`*LinksManual`), ligesom bindingerne til `Debug`, `GameObject`, `GraphicsBuffer` og `Object`. Kildegeneratoren kan ikke oprette bindingerne automatisk. WheelCollider har blandt andet overbelastede metoder og metoder med `out`-parametre som `GetGroundHit(out WheelHit)`. Fordi `RequireComponent` er en attribut, optræder den ikke på listen over typer, som scripts kan kalde fra WASM, men buildet genkender den nu, når det kontrollerer komponentkrav.

## 4.0.0-Release-WASM.32 [#400-release-wasm32]

Opslaget oplyste intet `Build ID`. Da den nøjagtige ordlyd af udvikleropslaget ikke er bevaret, bygger afsnittet på forskellene mellem pakken og WASM.31.

Når man sammenligner `CCK_4.0.0_Release-WASM.31.unitypackage` med `CCK_4.0.0_Release-WASM.32.unitypackage`, får man den fulde liste over de **observerede ændringer** nedenfor.

**Ny grundversion i CCK.** Grundversionen steg fra `4.0.0` til `4.0.1` som vist i ændringen af `CVRCommon` nedenfor.

```diff
- public const string BaseVersion = "4.0.0";
- public const string ReleaseType = ReleaseTypes.Release /*+ ".26"*/;
+ public const string BaseVersion = "4.0.1";
+ public const string ReleaseType = ReleaseTypes.Release;
+ public const int PreviewNumber = 1;
```

Den statiske egenskab `CCK_UNITYPACKAGE_NAME` blev afløst af metoden `GetUnityPackageName(bool isWasm = false)`, som tilføjer endelsen `_WASM` ved kald fra WASM-værktøjerne og endelsen `.<PreviewNumber>` ved udgivelser af typen `Preview`. Derfor kunne det **næste preview-build** udkomme som `CCK_WASM_4.0.1_Preview.1.unitypackage`, hvor de tidligere builds brugte mønsteret `CCK_4.0.0_Preview.N-WASM.M.unitypackage`. De aktuelle `Release`-builds beholder filnavnet `CCK_4.0.0_Release-WASM.<n>.unitypackage`, fordi `ReleaseType == Release` vælger den gren i koden, der udelader preview-nummeret.

**`WasmSerializer` følger nu Unitys regler for sammenligning med null.** Den omskrevne serialisering behandler felter af objekttype som vist i kodeeksemplet.

```csharp
bool isNull = obj is UnityEngine.Object unityObj ? unityObj == null : obj == null;
data.AddRange(BitConverter.GetBytes(isNull));
if (isNull) return;
```

Bemærk, at WASM.33 nedenfor ændrer `return` til `continue`. Tidligere konverterede serialiseringskoden objektet direkte til `UnityEngine.Object` og brugte `obj == null`. Det lod Unitys markør for et destrueret objekt med en reference, der ikke var null, passere ubemærket gennem serialiseringen.

**Ny struktur i `WasmSerializedObject`.** Ændringen omfatter omkring 40 linjer. Referencerne har nu hver en wrapper, som det fremgår af ændringen i buildprocessoren nedenfor.

**Omlægning af referencer i `WasmBuildProcessor`.** Koden nedenfor viser, hvordan `serializedObject.references[i]` nu giver en post, hvis wrapper gør referencen tilgængelig via egenskaben `.Value`.

```diff
- Object reference = serializedObject.references[i];
- if (reference is WasmBehaviour && replacementMap.TryGetValue(reference.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
-     serializedObject.references[i] = runtimeBehaviour.Item2;
+ object reference = serializedObject.references[i].Value;
+ if (reference is WasmBehaviour b && replacementMap.TryGetValue(b.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
+     serializedObject.references[i].Value = runtimeBehaviour.Item2;
```

Koden bruger nu den bredere type `object`, læser instans-id'et fra den fundne `WasmBehaviour b` og tildeler den nye reference gennem `.Value`. Den samme adgang gennem `.Value` gælder senere, for eksempel når kørselsmiljøet læser feltet for at indlæse det serialiserede objekt.

**Korrekt menunavn for `CVRLineRendererHelper`**

```diff
- [AddComponentMenu("ChilloutVR/CVR Leg")]
+ [AddComponentMenu("ChilloutVR/CVR Line Renderer Helper")]
```

Det tidligere menunavn fulgte ved en fejl med, da koden blev kopieret fra `CVRLeg` i en tidligere udgivelse.

**Ny version af `WasmSourceGenerator.dll`.** Da biblioteket er binært, kan ændringerne ikke opgøres med en tekstsammenligning. Opdateringen passer sandsynligvis til den nye wrapper med `.Value` og den ændrede serialisering.

Efter at bindingskoden blev genereret på ny, har `RegisterLinks.UnityEngine`, `RegisterLinks.CVR`, `TypeMap`, `WheelColliderLinksManual`, `WheelHitLinksManual`, `CVRParameterStream` og `CCK_CVRParameterStreamEditorEntries` nye hashværdier, selv om hver linje i filerne er uændret.

CCK hævede den faste version af kørselsmodulet med ét trin, fra `0.0.71` til **`0.0.72`**. Bindingsgeneratoren skrev 127 `*Links`-filer på ny. Der er hverken tilføjet eller fjernet filer, så pakken har stadig 1138 poster.

**[observeret]** Da ingen `*Links`-filer blev tilføjet eller fjernet, er bindingernes API-grænseflade den samme som i WASM.31. De 289 typer i [bindingskataloget](/wasm/api/bindings-surface/) for WASM.31 gælder derfor stadig.

## 4.0.0-Release-WASM.33 [#400-release-wasm33]

Buildet er en hasterettelse til WASM.32. Opslaget oplyste intet `Build ID`, og den nøjagtige ordlyd er ikke bevaret.

De **observerede ændringer** nedenfor er ens i de to filer.

**Rettelse i `WasmSerializer` med skift fra `return` til `continue`.** I WASM.32 brugte løkkerne, der serialiserede arrays og lister, `return`, når et element var null. Den nye kode fortsætter løkken som vist nedenfor.

```diff
- if (isNull) return;
- if (element == null) return;
+ if (isNull) continue;
+ if (element == null) continue;
```

Med `return` afbrød det første null-element i en liste *hele* serialiseringen, så de følgende elementer udeblev uden fejlmelding. Gemte data fra et array blev derfor afkortet ved det første null-element. `continue` springer kun det pågældende element over. **For brugerne er det den mest mærkbare ændring i .32 og .33**, og hvis poster så ud til at forsvinde fra dine gemte data efter opgraderingen til .32, skyldtes det denne fejl.

**Samlet serialisering og efterfølgende opslag i `WasmBuildProcessor`.** Før ændringen stod kaldet nedenfor direkte i koden for hvert mål.

```csharp
// Pass eventContext to serializer
dst.serializationData = WasmSerializer.SerializeBehaviour(src as IWasmSerialized, eventContext);
```

Den nye kode samler serialiseringen og henter resultatet fra en opslagstabel.

```csharp
Dictionary<int, WasmSerializedObject> serializedData = new();
foreach (WasmBehaviour behaviour in GetAllComponents<WasmBehaviour>())
    serializedData[behaviour.GetInstanceID()] = WasmSerializer.SerializeBehaviour(behaviour as IWasmSerialized, eventContext);
...
dst.serializationData = serializedData[src.GetInstanceID()];
```

Buildprocessoren serialiserer hver scriptkomponent præcis én gang og genbruger resultatet. Det sparer gentaget arbejde og sikrer, at målene får de samme data, selv hvis serialiseringens tilstand varierer fra kald til kald.

**[verificeret]** Den faste version af kørselsmodulet **forbliver `0.0.72`**, da `WasmBuildUtility` er uændret. WASM.33 retter kun CCK's editorkode, så rettelserne kræver intet nyt build af kørselsmodulet.

**[observeret]** Bindingernes API-grænseflade svarer fortsat til WASM.31 og .32, så den tilhørende udgave af bindingskataloget gælder stadig.

## 4.0.0-Release-WASM.34 [#400-release-wasm34]

Exterrata offentliggjorde buildet den 13. juni 2026 uden at oplyse et build-id.

Ifølge **udvikleropslaget** fungerer serialiseringen af `UnityEngine.AnimationCurve` nu korrekt. Ændringen bryder kompatibiliteten med allerede bygget WASM-indhold, så alt WASM-indhold skal bygges på ny.

Rettelsen berører to filer.

**[verificeret]** **Korrekt serialisering af referencer til `AnimationCurve` og `Gradient`.** `WasmSerializedObject.ReferenceEntry` får særskilte felter med `[SerializeField]` til `AnimationCurve` og `Gradient` samt to nye værdier i `ReferenceKind`. Før endte værdierne i feltet med `[SerializeReference]` til administrerede objekter, som Unity ikke gemmer for disse typer. Koden omtaler det i en kommentar som »endnu flere særtilfælde i Unity«. Hvis kurve- eller gradientfelter på din `WasmBehaviour` var tomme under kørsel, er det den fejl, ændringen løser.

CCK hævede den faste version af kørselsmodulet fra `0.0.72` til **`0.0.73`**.
