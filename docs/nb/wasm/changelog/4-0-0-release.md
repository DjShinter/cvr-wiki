---
title: Utgivelsesbygg av 4.0.0
description: WASM-bygg av CCK 4.0.0 fra Release-WASM.28 til Release-WASM.34.
tags: [wasm, changelog, history]
sourceHash: "e03ccdc838fc"
---

Dette er `Release-WASM.N`-byggene av CCK 4.0.0. Den største endringen kom i Release-WASM.32, der serialiseringskoden ble skrevet om.

## 4.0.0-Release-WASM.28

Det første bygget som ble utgitt som `CCK_4.0.0_Release-WASM.28.unitypackage` (uten prefikset `Preview.N`). Kunngjøringen oppga verken gren eller bygg-ID.

**Fra utviklerne.** Unntak skal nå være lettere å forstå. Alle unntak pakkes inn i en `ScriptException` med en mer informativ `ToString`. Utskriften viser filstien, linjenummeret, kodelinjen som utløste unntaket, og stakksporet med detaljer for hvert kall.

```text
KeyNotFoundException: Given key was not present in the dictionary
  at Namespace.Script.DoUpdate (C:/Projects/Game/Assets/Script.cs:45)
    'int value = dict[key];'
  at Namespace.Script.Update (C:/Projects/Game/Assets/Script.cs:23)
    'DoUpdate();'
```

**[bekreftet]** En sammenligning av `CCK_4.0.0_Preview.27-WASM.27.unitypackage` og `CCK_4.0.0_Release-WASM.28.unitypackage` viser at den eneste vesentlige endringen i CCK-koden ligger i `WasmBuildUtility`.

```diff
- private const string CCKWasmModuleVersion = "0.0.65";
+ private const string CCKWasmModuleVersion = "0.0.66";
```

Endringen i CCK angir hvilken versjon av kjøremodulen som skal brukes. Koden som pakker inn unntakene, ligger i WASM-modulen som lastes ned automatisk (`%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`). Derfor finner du ikke `ScriptException` i kildekoden til CCK-pakken.

Alle andre forskjeller i innholdets hashverdier (omtrent 194 `*Links`-filer samt `RegisterLinks.TMPro`) skyldes at bindingene ble generert på nytt. Kodelinjene er identiske med WASM.27. Bare filmetadataene endret seg. Begge byggene har 1135 oppføringer, uten filer lagt til eller fjernet.

**[ikke kunngjort]** Pakkenavnet endret seg fra `CCK_4.0.0_Preview.27-WASM.27.unitypackage` til `CCK_4.0.0_Release-WASM.28.unitypackage`. Kunngjøringen nevnte ikke navnebyttet. Dette er det første bygget i arkivet uten prefikset `Preview.N`.

## 4.0.0-Release-WASM.29

Publisert av Exterrata 12. mai 2026. Gren og bygg-ID er ikke oppgitt.

**Fra utviklerne.** Unntakshåndteringen fungerer nå også når prosjektet ditt har mye kode.

Dette følger opp endringen med `ScriptException` fra WASM.28. Store gjestemoduler førte til at den nye innpakningen for unntak feilet.

**[bekreftet]** En sammenligning av `CCK_4.0.0_Release-WASM.28.unitypackage` og `CCK_4.0.0_Release-WASM.29.unitypackage` viser at bare `WasmBuildUtility` er endret.

```diff
- private const string CCKWasmModuleVersion = "0.0.66";
+ private const string CCKWasmModuleVersion = "0.0.67";
```

**Ingen** `*Links`-filer ble generert på nytt denne gangen. Bindingene er byte for byte identiske med WASM.28. For eksempel har `AnimatorLinks` samme hashverdi. Begge byggene har 1135 oppføringer, uten filer lagt til eller fjernet. Hele rettelsen ligger i kjøremodulen `0.0.67`, som er versjonen CCK krever.

## 4.0.0-Release-WASM.30

Publisert av Exterrata 12. mai 2026, om lag tre timer etter WASM.29. Gren og bygg-ID er ikke oppgitt.

**Fra utviklerne.** Flere feil med Unitys matematiske typer ble rettet.

Dette gjelder typene i `Unity.Mathematics` (`float3`, `quaternion` med flere), som ble lagt til i modulen i Preview.16-WASM.19. Overføringen av verdier av disse typene mellom gjest og vert hadde sluttet å fungere riktig.

**[bekreftet]** Forskjellen mellom `CCK_4.0.0_Release-WASM.29.unitypackage` og `CCK_4.0.0_Release-WASM.30.unitypackage` følger samme mønster som fra .28 til .29. Bare `WasmBuildUtility` endres.

```diff
- private const string CCKWasmModuleVersion = "0.0.67";
+ private const string CCKWasmModuleVersion = "0.0.68";
```

Ingen bindinger ble generert på nytt, og ingen filer ble lagt til eller fjernet. Antallet oppføringer er fortsatt 1135. Rettelsen ligger i kjøremodulen `0.0.68`.

**[observert]** WASM.28, .29 og .30 oppdaterer bare versjonen av kjøremodulen (`0.0.66` → `0.0.67` → `0.0.68`). Koden i CCK-pakken endres kun på linjen med versjonsnummeret. Derfor gjelder [bindingsoversikten](/wasm/api/bindings-surface/) for WASM.28 også for .29 og .30. WASM.31, som beskrives nedenfor, er det første bygget siden .28 som endrer utvalget av bindinger.

## 4.0.0-Release-WASM.31

Gren `feature_wasm`, bygg-ID **23402374**. Publisert av NotAKid.

**Fra utviklerne.** Typene `UnityEngine.JointSpring`, `UnityEngine.WheelFrictionCurve` og `UnityEngine.WheelCollider` samt attributtet `UnityEngine.RequireComponent` fikk bindinger. Omkoblingen av Unity-hendelser ble endret slik at den også fungerer når målegenskapen ligger på selve `Behaviour`-instansen som hendelsen peker på. I praksis gjaldt det først og fremst `enabled`. Flere hendelser som mangler støtte, ignoreres nå for å unngå at de kobles feil.

**[bekreftet]** En sammenligning av `CCK_4.0.0_Release-WASM.30.unitypackage` og `CCK_4.0.0_Release-WASM.31.unitypackage` viser at **tre filer ble lagt til**.

| Fil | Merknader |
| --- | --- |
| `JointSpringLinks` | Generert automatisk og registrert med `JointSpringLink.BindFunctions` i `RegisterLinks.UnityEngine`. |
| `WheelColliderLinksManual` | Skrevet for hånd. Bindingene for `WheelFrictionCurve` ligger også her, så typen har ingen egen `WheelFrictionCurve`-fil. |
| `WheelHitLinksManual` | Skrevet for hånd. Bindinger for strukturen som `WheelCollider.GetGroundHit` returnerer. Filen fulgte med bygget, selv om utviklerne **ikke** nevnte den. |

Det kom dermed **fire** nye typer (`JointSpring`, `WheelCollider`, `WheelFrictionCurve`, `WheelHit`). [Bindingsoversikten](/wasm/api/bindings-surface/) gikk fra 285 til 289 typer.

**Vesentlige kodeendringer** utover de genererte filene omfatter `WasmBuildProcessor` (omkobling av hendelser), `BindingManager`, `TypeMap` og `WasmAccessManager` (registrering og tilgang for de nye typene og attributtet `RequireComponent`), samt `RegisterLinks.UnityEngine` og `RegisterLinks.CVR`. Den nye CCK-komponenten `ABI.CCK.Components.CVRWheelController` i `Assembly-CSharp.dll` bruker `WheelFrictionCurve`.

126 `*Links`-filer ble generert på nytt fordi type-ID-ene forskyves når nye typer settes inn. Ingen filer ble fjernet, og antallet oppføringer gikk fra 1135 til 1138. Den fastlåste versjonen av kjøremodulen gikk fra `0.0.68` til **`0.0.71`**. `0.0.69` og `0.0.70` var interne versjoner.

**[observert]** `WheelCollider` og `WheelHit` har **håndskrevne** mellomlag (`*LinksManual`), i likhet med `Debug`, `GameObject`, `GraphicsBuffer` og `Object`. Kildegeneratoren kan ikke lage bindingene automatisk. WheelCollider har for eksempel overlastede metoder og metoder med `out`-parametere, som `GetGroundHit(out WheelHit)`. `RequireComponent` er et attributt og står derfor utenfor typelisten. Byggeprosessen tar nå hensyn til det når den sjekker hvilke komponenter som kreves.

## 4.0.0-Release-WASM.32

Kunngjøringen oppga ingen `Build ID`. Utviklerinnlegget er ikke bevart ordrett. Denne delen bygger på en sammenligning av pakken med WASM.31.

**Observerte endringer** fra sammenligningen av `CCK_4.0.0_Release-WASM.31.unitypackage` og `CCK_4.0.0_Release-WASM.32.unitypackage`.

**CCKs grunnversjon gikk fra `4.0.0` til `4.0.1`.** Endringen ligger i `CVRCommon`.

```diff
- public const string BaseVersion = "4.0.0";
- public const string ReleaseType = ReleaseTypes.Release /*+ ".26"*/;
+ public const string BaseVersion = "4.0.1";
+ public const string ReleaseType = ReleaseTypes.Release;
+ public const int PreviewNumber = 1;
```

Den statiske egenskapen `CCK_UNITYPACKAGE_NAME` ble erstattet av metoden `GetUnityPackageName(bool isWasm = false)`. Metoden legger til endelsen `_WASM` når WASM-verktøyene kaller den, og `.<PreviewNumber>` for utgivelsestypen `Preview`. Det **neste forhåndsbygget** kunne dermed få navnet `CCK_WASM_4.0.1_Preview.1.unitypackage`, der tidligere bygg fulgte mønsteret `CCK_4.0.0_Preview.N-WASM.M.unitypackage`. Gjeldende `Release`-bygg beholder filnavnet `CCK_4.0.0_Release-WASM.<n>.unitypackage` fordi `ReleaseType == Release` velger kodegrenen uten forhåndsnummer.

**`WasmSerializer` ble skrevet om** for å følge Unitys regler for sammenligning med null. Felt av objekttype behandles nå slik.

```csharp
bool isNull = obj is UnityEngine.Object unityObj ? unityObj == null : obj == null;
data.AddRange(BitConverter.GetBytes(isNull));
if (isNull) return;
```

(Legg merke til `return`. WASM.33 nedenfor endrer den til `continue`.) Den forrige implementasjonen typekonverterte direkte til `UnityEngine.Object` og brukte `obj == null`. Det gjorde at Unitys markør for et ødelagt objekt som fortsatt har en referanse, passerte gjennom serialiseringen uten varsel.

**`WasmSerializedObject` ble omstrukturert** (omtrent 40 endrede linjer). Referansene pakkes nå inn, slik du ser i endringen i byggeprosessoren nedenfor.

**Omkobling av referanser i `WasmBuildProcessor`.** Oppføringen `serializedObject.references[i]` er nå pakket inn og gir tilgang til referansen via egenskapen `.Value`. Koden som skriver om referansene, ble endret slik.

```diff
- Object reference = serializedObject.references[i];
- if (reference is WasmBehaviour && replacementMap.TryGetValue(reference.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
-     serializedObject.references[i] = runtimeBehaviour.Item2;
+ object reference = serializedObject.references[i].Value;
+ if (reference is WasmBehaviour b && replacementMap.TryGetValue(b.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
+     serializedObject.references[i].Value = runtimeBehaviour.Item2;
```

Referansen får den mer generelle typen `object`. Instans-ID-en leses fra `WasmBehaviour b` etter typesjekken, og tildelingen går via `.Value`. Kjøremiljøet som laster inn det serialiserte objektet, må også gå via `.Value` når det leser feltet.

**Menynavnet for `CVRLineRendererHelper` ble rettet.**

```diff
- [AddComponentMenu("ChilloutVR/CVR Leg")]
+ [AddComponentMenu("ChilloutVR/CVR Line Renderer Helper")]
```

Dette retter en feil fra en tidligere utgivelse, da menynavnet ble kopiert fra `CVRLeg`.

**`WasmSourceGenerator.dll`** ble oppdatert. Filen er binær og kan derfor ikke sammenlignes linje for linje. Oppdateringen henger trolig sammen med den nye `.Value`-innpakningen og endringene i serialiseringen.

Disse filene har nye hashverdier, men er identiske linje for linje etter ny generering. Det gjelder `RegisterLinks.UnityEngine`, `RegisterLinks.CVR`, `TypeMap`, `WheelColliderLinksManual`, `WheelHitLinksManual`, `CVRParameterStream` og `CCK_CVRParameterStreamEditorEntries`.

Den fastlåste versjonen av kjøremodulen ble oppdatert ett trinn fra `0.0.71` til **`0.0.72`**. 127 `*Links`-filer ble generert på nytt. Ingen filer ble lagt til eller fjernet, og antallet oppføringer er fortsatt 1138.

**[observert]** Utvalget av bindinger er det samme som i WASM.31. Ingen `*Links`-filer ble lagt til eller fjernet. [Bindingsoversikten](/wasm/api/bindings-surface/) for WASM.31 med 289 typer gjelder fortsatt.

## 4.0.0-Release-WASM.33

Hasterettelse for WASM.32. Ingen `Build ID` ble oppgitt, og utviklerinnlegget er ikke bevart ordrett.

**Observerte endringer** i en sammenligning av de to filene linje for linje.

**Feilretting i `WasmSerializer`: fra `return` til `continue`.** Ved serialisering av tabeller og lister brukte WASM.32 `return` inne i løkka som behandler hvert element med nullkontroll.

```diff
- if (isNull) return;
- if (element == null) return;
+ if (isNull) continue;
+ if (element == null) continue;
```

Med `return` avbrøt det første null-elementet i en liste *hele* serialiseringen. Alle etterfølgende elementer ble utelatt uten varsel, og lagrede data ble kappet ved den første nullverdien i tabellen. `continue` hopper bare over det aktuelle elementet. **Dette er den mest synlige endringen** i .32 og .33. Hvis det så ut som om lagrede data mistet oppføringer etter oppgraderingen til .32, var dette årsaken.

**`WasmBuildProcessor` serialiserer først alle skriptkomponentene én gang og slår deretter opp resultatet.** Før skjedde dette direkte ved hvert mål.

```csharp
// Pass eventContext to serializer
dst.serializationData = WasmSerializer.SerializeBehaviour(src as IWasmSerialized, eventContext);
```

Nå gjenbrukes de serialiserte dataene.

```csharp
Dictionary<int, WasmSerializedObject> serializedData = new();
foreach (WasmBehaviour behaviour in GetAllComponents<WasmBehaviour>())
    serializedData[behaviour.GetInstanceID()] = WasmSerializer.SerializeBehaviour(behaviour as IWasmSerialized, eventContext);
...
dst.serializationData = serializedData[src.GetInstanceID()];
```

Hver skriptkomponent serialiseres én gang. Det fjerner ekstraarbeidet og sikrer at alle mål får samme resultat selv om serialiseringen kan gi ulike resultater ved gjentatte kall.

**[bekreftet]** Kjøremodulen **forblir på `0.0.72`**. `WasmBuildUtility` er uendret. WASM.33 retter bare koden i CCK-editoren. Du trenger ingen ny kjøremodul for å få rettelsene.

**[observert]** WASM.33 har samme utvalg av bindinger som WASM.31 og .32. Bindingsoversikten gjelder fortsatt.

## 4.0.0-Release-WASM.34

Publisert av Exterrata 13. juni 2026, uten bygg-ID.

**Fra utviklerne.** Denne gangen er serialisering av `UnityEngine.AnimationCurve` rettet. Endringen bryter kompatibiliteten, så du må bygge alt WASM-innhold på nytt.

To filer ble endret.

**[bekreftet]** **Referanser til `AnimationCurve` og `Gradient` serialiseres riktig.** `WasmSerializedObject.ReferenceEntry` får egne `[SerializeField]`-felt for `AnimationCurve` og `Gradient` samt to nye `ReferenceKind`-verdier. Før havnet disse verdiene i `[SerializeReference]`-feltet for administrerte objekter. Unity lagrer ikke verdier av disse typene i det feltet (kommentaren i kildekoden kaller det «enda flere spesialtilfeller i Unity»). Hvis kurve- eller gradientfelt på din `WasmBehaviour` var tomme under kjøring, retter dette feilen.

Den fastlåste versjonen av kjøremodulen gikk fra `0.0.72` til **`0.0.73`**.
