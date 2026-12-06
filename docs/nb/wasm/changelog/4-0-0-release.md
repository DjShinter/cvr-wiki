---
title: Utgivelsesbuilds av CCK 4.0.0
description: Endringer i WASM-buildene av CCK 4.0.0 fra Release-WASM.28 til Release-WASM.34.
tags: [wasm, changelog, history]
sourceHash: "e03ccdc838fc"
---

Blant `Release-WASM.N`-buildene av CCK 4.0.0 kom den største endringen i Release-WASM.32, da serialiseringskoden ble skrevet om.

## 4.0.0-Release-WASM.28 [#400-release-wasm28]

Dette var den første builden som kom som `CCK_4.0.0_Release-WASM.28.unitypackage`, uten prefikset `Preview.N`. Kunngjøringen oppga verken gren eller build-ID.

**Fra utviklerne.** Unntak skal nå være lettere å forstå fordi alle pakkes inn i en `ScriptException` med en mer informativ `ToString`. For hvert kall i stakken viser utskriften stien til kildefilen, linjenummeret og kodelinjen det gjelder.

```text
KeyNotFoundException: Given key was not present in the dictionary
  at Namespace.Script.DoUpdate (C:/Projects/Game/Assets/Script.cs:45)
    'int value = dict[key];'
  at Namespace.Script.Update (C:/Projects/Game/Assets/Script.cs:23)
    'DoUpdate();'
```

**[bekreftet]** Sammenligningen av `CCK_4.0.0_Preview.27-WASM.27.unitypackage` med `CCK_4.0.0_Release-WASM.28.unitypackage` viser én vesentlig endring i CCK-koden, i `WasmBuildUtility`.

```diff
- private const string CCKWasmModuleVersion = "0.0.65";
+ private const string CCKWasmModuleVersion = "0.0.66";
```

Endringen i CCK fastsetter bare hvilken versjon av kjøremodulen som skal brukes. Koden som pakker inn unntakene, følger med WASM-modulen som CCK laster ned automatisk (`%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`), så `ScriptException` finnes ikke i kildekoden til CCK-pakken.

De øvrige forskjellene i hashverdier gjelder omtrent 194 `*Links`-filer og `RegisterLinks.TMPro` og skyldes at bindingskoden ble generert på nytt. Koden er identisk med WASM.27 linje for linje, med endringer bare i filmetadataene. Begge pakkene har de samme 1 135 filoppføringene.

**[ikke kunngjort]** Pakken fikk nytt navn fra `CCK_4.0.0_Preview.27-WASM.27.unitypackage` til `CCK_4.0.0_Release-WASM.28.unitypackage` uten at utviklerne nevnte endringen i kunngjøringen. Dette er den første builden i arkivet uten prefikset `Preview.N`.

## 4.0.0-Release-WASM.29 [#400-release-wasm29]

Exterrata publiserte builden 12. mai 2026 uten å oppgi gren eller build-ID.

**Fra utviklerne.** Feilen som slo ut unntakshåndteringen i prosjekter med store mengder kode, er rettet.

Dette følger opp arbeidet med `ScriptException` fra WASM.28, der den nye innpakningen av unntak feilet for store gjestemoduler.

**[bekreftet]** Sammenligner du `CCK_4.0.0_Release-WASM.28.unitypackage` med `CCK_4.0.0_Release-WASM.29.unitypackage`, er `WasmBuildUtility` den eneste filen som er endret.

```diff
- private const string CCKWasmModuleVersion = "0.0.66";
+ private const string CCKWasmModuleVersion = "0.0.67";
```

**Ingen** `*Links`-filer ble generert på nytt denne gangen. Bindingskoden er identisk med WASM.28 byte for byte, noe du blant annet ser ved at `AnimatorLinks` har samme hashverdi. Ingen filer ble lagt til eller fjernet, så begge pakkene har 1 135 oppføringer. Hele rettelsen ligger i kjøremodulen `0.0.67`, som CCK nå krever.

## 4.0.0-Release-WASM.30 [#400-release-wasm30]

Exterrata publiserte builden 12. mai 2026, om lag tre timer etter WASM.29, uten å oppgi gren eller build-ID.

**Fra utviklerne.** En rekke feil i Unitys matematiske typer er rettet.

Rettelsene gjelder typene fra `Unity.Mathematics` (`float3`, `quaternion` med flere), som kom inn i WASM-modulen i Preview.16-WASM.19. Koden som klargjør verdier av disse typene for overføring mellom gjest og vert, hadde sluttet å fungere som den skulle.

**[bekreftet]** Sammenligningen av `CCK_4.0.0_Release-WASM.29.unitypackage` og `CCK_4.0.0_Release-WASM.30.unitypackage` viser samme mønster som overgangen fra .28 til .29. Hele endringen ligger i `WasmBuildUtility`.

```diff
- private const string CCKWasmModuleVersion = "0.0.67";
+ private const string CCKWasmModuleVersion = "0.0.68";
```

Pakken har fortsatt 1 135 oppføringer. Ingen bindinger ble generert på nytt, og ingen filer ble lagt til eller fjernet. Selve rettelsen ligger i kjøremodulen `0.0.68`.

**[observert]** WASM.28, .29 og .30 skiller seg bare i versjonen av kjøremodulen (fra `0.0.66` via `0.0.67` til `0.0.68`). I CCK-pakken endres bare linjen som angir modulversjonen, så [bindingsoversikten](/wasm/api/bindings-surface/) for WASM.28 gjelder også for .29 og .30. WASM.31, som er omtalt nedenfor, er den første builden siden .28 som endrer hvilke API-er som har bindinger.

## 4.0.0-Release-WASM.31 [#400-release-wasm31]

NotAKid publiserte builden på grenen `feature_wasm` med build-ID **23402374**.

**Fra utviklerne.** CCK fikk bindinger for typene `UnityEngine.JointSpring`, `UnityEngine.WheelFrictionCurve` og `UnityEngine.WheelCollider` og for attributtet `UnityEngine.RequireComponent`. Omkoblingen av Unity-hendelser håndterer nå egenskaper som ligger på selve `Behaviour`-instansen hendelsen peker på. I praksis hadde dette først og fremst betydning for `enabled`. Flere hendelser som mangler støtte, har nå ingen virkning, slik at CCK unngår omkoblinger som etterlater hendelsene i en ugyldig tilstand.

**[bekreftet]** Sammenligningen av `CCK_4.0.0_Release-WASM.30.unitypackage` og `CCK_4.0.0_Release-WASM.31.unitypackage` viser at pakken fikk **tre nye filer**.

| Fil | Innhold |
| --- | --- |
| `JointSpringLinks` | Bindingen genereres automatisk og registreres via `JointSpringLink.BindFunctions` i `RegisterLinks.UnityEngine`. |
| `WheelColliderLinksManual` | Håndskrevet bindingskode. Filen inneholder også bindingen for `WheelFrictionCurve`, så typen trenger ingen egen `WheelFrictionCurve`-fil. |
| `WheelHitLinksManual` | Håndskrevet binding for strukturen som `WheelCollider.GetGroundHit` returnerer. Filen fulgte med builden uten å bli nevnt i kunngjøringen. |

I de tre filene ligger det bindinger for **fire** nye typer (`JointSpring`, `WheelCollider`, `WheelFrictionCurve` og `WheelHit`), slik at [bindingsoversikten](/wasm/api/bindings-surface/) øker fra 285 til 289 typer.

**Vesentlige endringer i kildekoden.** I tillegg til de genererte filene ble omkoblingen av hendelser i `WasmBuildProcessor` endret. `BindingManager`, `TypeMap` og `WasmAccessManager` ble oppdatert for å registrere og kontrollere tilgangen til de nye typene og attributtet `RequireComponent`. Det kom også endringer i `RegisterLinks.UnityEngine` og `RegisterLinks.CVR` og en ny CCK-komponent, `ABI.CCK.Components.CVRWheelController` i `Assembly-CSharp.dll`, som bruker `WheelFrictionCurve`.

Når nye typer kommer inn, forskyves type-ID-ene. Derfor genererte kildekodegeneratoren 126 `*Links`-filer på nytt. Ingen filer ble fjernet, og antallet oppføringer økte fra 1 135 til 1 138. CCK gikk fra kjøremodul `0.0.68` til **`0.0.71`** og hoppet over `0.0.69` og `0.0.70`, som var interne versjoner.

**[observert]** `WheelCollider` og `WheelHit` bruker **håndskrevne** mellomlag (`*LinksManual`), på samme måte som `Debug`, `GameObject`, `GraphicsBuffer` og `Object`. Kildekodegeneratoren kan ikke lage bindingene automatisk. WheelCollider har for eksempel overlastede metoder og metoder med `out`-parametere, som `GetGroundHit(out WheelHit)`. `RequireComponent` er et attributt og kan ikke kalles, så det står utenfor typelisten. Byggeprosessen tar nå hensyn til attributtet når den sjekker hvilke komponenter som kreves.

## 4.0.0-Release-WASM.32 [#400-release-wasm32]

Kunngjøringen oppga ingen `Build ID`. Utviklerinnlegget er ikke bevart ordrett, så gjennomgangen nedenfor bygger på en sammenligning med pakken for WASM.31.

**Observerte endringer** fra den fullstendige sammenligningen av `CCK_4.0.0_Release-WASM.31.unitypackage` og `CCK_4.0.0_Release-WASM.32.unitypackage`.

**Grunnversjonen for CCK gikk fra `4.0.0` til `4.0.1`.** Endringen ble gjort i `CVRCommon`.

```diff
- public const string BaseVersion = "4.0.0";
- public const string ReleaseType = ReleaseTypes.Release /*+ ".26"*/;
+ public const string BaseVersion = "4.0.1";
+ public const string ReleaseType = ReleaseTypes.Release;
+ public const int PreviewNumber = 1;
```

Metoden som erstatter den statiske egenskapen `CCK_UNITYPACKAGE_NAME`, heter `GetUnityPackageName(bool isWasm = false)`. Den legger til endelsen `_WASM` når WASM-verktøyene kaller den, og endelsen `.<PreviewNumber>` når utgivelsestypen er `Preview`. Dermed kunne den **neste forhåndsbuilden** få navnet `CCK_WASM_4.0.1_Preview.1.unitypackage` der tidligere builds fulgte mønsteret `CCK_4.0.0_Preview.N-WASM.M.unitypackage`. De gjeldende `Release`-buildene beholder filnavnet `CCK_4.0.0_Release-WASM.<n>.unitypackage` fordi `ReleaseType == Release` velger kodegrenen uten forhåndsnummer.

**Omlegging av `WasmSerializer`.** Serialiseringen følger nå Unitys regler for sammenligning med null og behandler felt av objekttype som vist nedenfor.

```csharp
bool isNull = obj is UnityEngine.Object unityObj ? unityObj == null : obj == null;
data.AddRange(BitConverter.GetBytes(isNull));
if (isNull) return;
```

Legg merke til `return` i eksemplet. I WASM.33 blir den erstattet med `continue`. Tidligere konverterte serialiseringskoden typen direkte til `UnityEngine.Object` og sammenlignet med `obj == null`, slik at Unitys markør for et ødelagt objekt kunne passere gjennom serialiseringen uten varsel selv om referansen fortsatt fantes.

**Ny struktur i `WasmSerializedObject`.** Omtrent 40 linjer ble endret. Referansene ligger nå i en innpakning, slik endringen i byggeprosessoren nedenfor viser.

**Omkobling av referanser i `WasmBuildProcessor`.** Oppføringene i tabellen, som nås via `serializedObject.references[i]`, ligger nå i en innpakning med egenskapen `.Value`. Det endrer koden som kobler om referansene som vist nedenfor.

```diff
- Object reference = serializedObject.references[i];
- if (reference is WasmBehaviour && replacementMap.TryGetValue(reference.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
-     serializedObject.references[i] = runtimeBehaviour.Item2;
+ object reference = serializedObject.references[i].Value;
+ if (reference is WasmBehaviour b && replacementMap.TryGetValue(b.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
+     serializedObject.references[i].Value = runtimeBehaviour.Item2;
```

Referansen konverteres nå til den mer generelle typen `object`. Koden leser instans-ID-en fra `WasmBehaviour b` etter typesjekken og tilordner den nye referansen via `.Value`. Kjøremiljøet som laster inn det serialiserte objektet, må også gå via `.Value` når det leser feltet.

**Rettet menynavn for `CVRLineRendererHelper`**

```diff
- [AddComponentMenu("ChilloutVR/CVR Leg")]
+ [AddComponentMenu("ChilloutVR/CVR Line Renderer Helper")]
```

Feil menynavn fulgte med fra en tidligere utgivelse da teksten ble kopiert fra `CVRLeg`.

Den oppdaterte `WasmSourceGenerator.dll` er en binærfil, så den kan ikke sammenlignes linje for linje. Endringen henger trolig sammen med den nye innpakningen med `.Value` og omleggingen av serialiseringen.

Etter ny generering fikk følgende filer andre hashverdier, men innholdet er identisk linje for linje. Det gjelder `RegisterLinks.UnityEngine`, `RegisterLinks.CVR`, `TypeMap`, `WheelColliderLinksManual`, `WheelHitLinksManual`, `CVRParameterStream` og `CCK_CVRParameterStreamEditorEntries`.

CCK gikk fra kjøremodul `0.0.71` til **`0.0.72`**, ett versjonstrinn denne gangen, og 127 `*Links`-filer ble generert på nytt. Pakken har fortsatt 1 138 oppføringer, uten at filer er lagt til eller fjernet.

**[observert]** Hvilke API-er som har bindinger, er uendret siden WASM.31, siden ingen `*Links`-filer er lagt til eller fjernet. [Bindingsoversikten](/wasm/api/bindings-surface/) for WASM.31 dekker fortsatt alle 289 typene.

## 4.0.0-Release-WASM.33 [#400-release-wasm33]

Denne builden kom som en hasterettelse til WASM.32. Kunngjøringen oppga ingen `Build ID`, og utviklerinnlegget er ikke bevart ordrett.

**Observerte endringer** fra en gjennomgang av de to endrede filene linje for linje.

**Endring i `WasmSerializer` fra `return` til `continue`.** Når serialiseringskoden i WASM.32 gikk gjennom tabeller og lister, brukte den `return` inne i løkken der hvert element sjekkes mot null.

```diff
- if (isNull) return;
- if (element == null) return;
+ if (isNull) continue;
+ if (element == null) continue;
```

Med `return` avbrøt det første elementet med nullverdi i en liste *hele* serialiseringen, slik at alle elementene etterpå ble utelatt uten varsel. Lagringsdata med en nullverdi i en tabell ble derfor avkortet ved den første nullverdien. Med `continue` hopper serialiseringen bare over det ene elementet. **Dette er den mest merkbare endringen for brukerne** i .32 og .33. Hvis oppføringer tilsynelatende forsvant fra lagringsdataene etter oppgraderingen til .32, skyldtes det denne feilen.

**`WasmBuildProcessor` serialiserer alle skriptkomponentene på forhånd og slår så opp resultatene.** Før serialiserte byggeprosessoren direkte for hvert mål.

```csharp
// Pass eventContext to serializer
dst.serializationData = WasmSerializer.SerializeBehaviour(src as IWasmSerialized, eventContext);
```

Nå slår byggeprosessoren opp resultatet fra serialiseringen.

```csharp
Dictionary<int, WasmSerializedObject> serializedData = new();
foreach (WasmBehaviour behaviour in GetAllComponents<WasmBehaviour>())
    serializedData[behaviour.GetInstanceID()] = WasmSerializer.SerializeBehaviour(behaviour as IWasmSerialized, eventContext);
...
dst.serializationData = serializedData[src.GetInstanceID()];
```

Byggeprosessoren serialiserer hver skriptkomponent nøyaktig én gang og gjenbruker dataene. Det sparer arbeid og sikrer at målene får samme resultat selv når serialiseringen ellers kunne ha gitt ulike resultater.

**[bekreftet]** Kjøremodulen **forblir på `0.0.72`**, siden `WasmBuildUtility` er uendret. Rettelsen i WASM.33 gjelder bare CCK i Unity-editoren og krever derfor ingen ny build av kjøremodulen.

**[observert]** De samme API-ene har bindinger som i WASM.31 og .32, så den eksisterende bindingsoversikten gjelder fortsatt.

## 4.0.0-Release-WASM.34 [#400-release-wasm34]

Exterrata publiserte builden 13. juni 2026 uten å oppgi build-ID.

**Fra utviklerne.** Denne gangen er feilen ved serialisering av `UnityEngine.AnimationCurve` rettet. Endringen bryter kompatibiliteten, så alt WASM-innhold må bygges på nytt.

Endringen omfatter to filer.

**[bekreftet]** **Rettet serialisering av referanser til `AnimationCurve` og `Gradient`.** `WasmSerializedObject.ReferenceEntry` får egne `[SerializeField]`-felt for `AnimationCurve` og `Gradient`, i tillegg til to nye `ReferenceKind`-verdier. Før havnet slike verdier i `[SerializeReference]`-feltet for administrerte objekter, der Unity ikke lagrer verdier av disse typene. Kodekommentaren omtaler dette som «enda flere spesialtilfeller i Unity». Rettelsen gjør at kurve- og gradientfelt i `WasmBehaviour` beholder verdiene sine under kjøring hvis de tidligere var tomme.

CCK gikk fra kjøremodul `0.0.72` til **`0.0.73`**.
