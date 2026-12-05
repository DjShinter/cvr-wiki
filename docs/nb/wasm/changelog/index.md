---
title: Endringslogg for WASM CCK
description: Alle bygg av CVR WASM CCK fra det første testbygget til 4.0.3-Preview.2-WASM, sjekket mot de utgitte pakkene.
tags: [wasm, changelog, history]
sourceHash: "52a770a7f377"
---

Her finner du alle bygg av CVR WASM CCK som ble utgitt på den lukkede testgrenen, fra `Preview.N-WASM.M` og `Release-WASM.M` til `4.0.2 Preview.N` og `4.0.3`. Det nyeste bygget er `4.0.3-Preview.2-WASM`. I 4.0.2 Preview.3 ble bindingskoden skrevet om, slik at tidligere bygd innhold slutter å virke. Les oppføringen for det bygget før du oppgraderer.

Hver oppføring gjengir endringsloggen utviklerne publiserte og bygg-ID-en i Steam der den er kjent. Grennavn og bygg-ID-er er beholdt, mens grennøklene til Steam er utelatt. Oppføringer merket **[bekreftet]** eller **[upublisert]** bygger på en gjennomgang av pakkeinnholdet opp mot utviklernes innlegg.

## Versjoner

| Side | Dekker |
| --- | --- |
| [Bygg av 4.0.3](./4-0-3.md) | 4.0.3-Preview.2-WASM (nyeste) |
| [Bygg av 4.0.2](./4-0-2.md) | Preview.1 til Preview.3-Wasm.44 |
| [Bygg av 4.0.1](./4-0-1.md) | Release-WASM.35 til Release-WASM.38 |
| [Utgivelsesbygg av 4.0.0](./4-0-0-release.md) | Release-WASM.28 til Release-WASM.34 |
| [Forhåndsbygg av 4.0.0](./4-0-0-preview.md) | Preview.11.WASM.1 til Preview.27-WASM.27 |

## Kort oversikt

| Versjon | Bygg-ID | Viktigste endring |
| --- | --- | --- |
| Preview.11.WASM.1 | ingen | Første utgivelse. WASM-modulen lastes ned automatisk, og du kan kalle metoder i WASM via `[ExternallyVisible]`. |
| Preview.11-WASM.2 | ingen | Lokal testing, feilretting for testing i Play Mode og et menyvalg for å opprette WasmBehaviour. |
| Preview.11-WASM.3 | ingen | Metodekall mellom interaktive objekter og WASM fungerer i begge retninger. |
| Preview.11-WASM.4 | 20022802 | Tok inn endringer fra develop og rettet oppstarten av `WasmScriptingBridge`. |
| Preview.11-WASM.5 | 20023329 | `OnBecameVisible/Invisible` er koblet inn. LocalPlayer får `GetPosition/GetRotation`. |
| Preview.11-WASM.6 | ingen | Verdensbygg ødelegger ikke lenger lyskartdata. Ny prosjektbeskrivelse og mulig Linux-støtte. |
| Preview.12-WASM.8 | ingen | Komponenten `CCKWasmProjectDescriptor` følger med. Du kan slå på detaljert byggelogging for WASM. |
| Preview.12-WASM.9 | ingen | Bindingsfilene ble generert på nytt. |
| Preview.12-WASM.10 | (NAK 20249206) | LocalPlayer får `Get/Set`-egenskaper. Feilrettinger i kildekodegeneratoren. |
| Preview.12-WASM.12 | ingen | Portalhendelser og bindinger for `CustomRenderTexture`, `Texture2DArray` og `Texture3D`. WasmBehaviour initialiseres uten refleksjon. |
| Preview.12-WASM.13 | 20599241 | Rettet serialiseringen av `List<Object>` og `List<WasmBehaviour>`. |
| Preview.12-WASM.14 | 20599241 | **Tillatelsessystemet innført.** Unntak fra bindinger sendes videre til den virtuelle maskinen. Støtte for serialisering av strukturer. |
| Preview.12-WASM.15 | ingen | Editorattributter utelates fra WASM-modulen med mindre det betingede kompileringssymbolet `UNITY_EDITOR_ATTRIBUTES` er satt. |
| Preview.13-WASM.16 | 20913710 | `WasmBehaviour` med `Instantiate`, `AddComponent` og `GetComponent`. CVR Input-API-et. FileStorage oppretter lagringsmappen. |
| Preview.13-WASM.17 | 20940079 | Feilrettinger for VR-inndata og nullptr-filen i FileStorage. |
| Preview.13-WASM.18 | 21097861 | Bindinger for `GraphicsBuffer`, `GeometryUtility` og `CVRCamera`. Betingede kompileringssymboler for skriptets innholdskontekst. |
| Preview.13-WASM.18.1 | ingen | Løste en konflikt med Newtonsoft.Json-assemblyet. |
| Preview.16-WASM.18.1 | ingen | Rettet opplasting i Unity 2022-versjoner. |
| Preview.16-WASM.19 | ingen | La til `Unity.Mathematics`. Serialiserbare typer kan deles over flere partial-deklarasjoner. Skriptkomponenter uten refleksjon. |
| Preview.16-WASM.20 | ingen | Arvekjeder frem til WasmBehaviour og feilrettinger for `Object.Instantiate` uten refleksjon. |
| Preview.16-WASM.20.1 | ingen | Feilretting for spillhendelser. |
| Preview.16-WASM.20.2 | ingen | Feilretting for alle WasmBehaviour-hendelser. |
| Preview.16-WASM.21 | ingen | Omlagt serialisering med testrammeverk. Serialisering av UnityEvent på WasmBehaviour-komponenter. |
| Preview.22-WASM.22 | 22346714 | **API-et `WorldPermissions`.** Username og UserId krever tillatelsen User Identity. Ny håndtakshåndtering. Epokeavbrudd erstatter instruksjonsbudsjettet. |
| Preview.27-WASM.23 | 22724834 | API-er for å utelate lag fra kollisjoner med rekvisitter. |
| Preview.27-WASM.24 | 22727107 | API-et `WasmUtils` (oppslag av kontekst). Bindingenes unntak logges i Unity. |
| Preview.27-WASM.25 | 22791065 | LocalPlayer får `IgnoreCollision`, `SetHeadHiddenCamera` og `Respawn`. WorldSettings-API-et. Fjernet ubrukte tillatelsesstubber i FileStorage. |
| Preview.27-WASM.26 | 22792582 | LocalPlayer får `SetPositionAndRotation` og `SignalDiscontinuity`. Metoder for tjenertid i Networking. |
| Preview.27-WASM.27 | 22810120 | **Kompatibilitetsbrudd.** Egenskaper i CVR-API-ene blir til `Get*()`-metoder. Bindingene for `CVR.Avatar` er tilgjengelige. Username krever ikke lenger tillatelsen User Identity. |
| Release-WASM.28 | ingen | **Første WASM CCK med Release-merke.** Alle unntak pakkes inn i `ScriptException` med kildefil, linjenummer, et utdrag av feillinjen og kallstakken per bilde. Kjøremodulen går fra 0.0.65 til 0.0.66. |
| Release-WASM.29 | ingen | Rettet unntakshåndteringen for prosjekter med mye kode. Kjøremodulen går fra 0.0.66 til 0.0.67. |
| Release-WASM.30 | ingen | Rettet matematikktypene i Unity. Kjøremodulen går fra 0.0.67 til 0.0.68. |
| Release-WASM.31 | 23402374 | **Første endring i bindingene siden .28.** Bindinger for `JointSpring`, `WheelCollider`, `WheelFrictionCurve`, `WheelHit` og attributtet `RequireComponent`. Omkobling av Unity-hendelser for egenskaper på målkomponenten ble lagt om. Kjøremodulen går fra 0.0.68 til 0.0.71. |
| Release-WASM.32 | ingen | **Grunnversjonen av CCK går fra 4.0.0 til 4.0.1.** Serialiseringskoden håndterer nå Unitys falske nullverdier riktig, og referanser får en `.Value`-innpakning. Ny generator for filnavn på forhåndsbygg (`PreviewNumber`). Rettet `CVRLineRendererHelper`-etiketten i `[AddComponentMenu]`. Kjøremodulen går fra 0.0.71 til 0.0.72. |
| Release-WASM.33 | ingen | **Hurtigretting.** `return` ved null ble til `continue` i serialiseringskoden. Lister ble før avkortet ved første nullverdi, slik at lagrede data gikk tapt uten varsel. Byggeprosessoren serialiserer hver `WasmBehaviour` én gang til et oppslagsverk fremfor på nytt for hvert mål. Endringen gjelder bare CCK i editoren. Kjøremodulen forblir på 0.0.72. |
| Release-WASM.34 | ingen | Referanser til `AnimationCurve` og `Gradient` bevares når `WasmBehaviour` serialiseres. Kjøremodulen går fra 0.0.72 til 0.0.73. |
| Release-WASM.35 | ingen | Filnavnet går over til `4.0.1`. Byggeprosessoren beholder den opprinnelige komponenten til referansene er koblet om. Rettet feltindeksen for UnityEvent. |
| Release-WASM.36 | ingen | **Kompatibilitetsbrudd i kildekoden.** Bevegelsesmedlemmene i `LocalPlayer` flyttes til det nye API-et `LocalPlayer.CharacterController` (rundt 140 medlemmer). Kjøremodulen er på 0.0.75. |
| Release-WASM.38 | ingen | **Kompatibilitetsbrudd i kildekoden.** `BufferReaderWriter` deles i `BufferReader` og `BufferWriter` med et nytt nettverksformat. Fire ganger så stort nettverksbudsjett. Tilbakekall ved kameragjengivelse. `GetComponent(string)` fjernes. Kjøremodulen er på 0.0.81. |
| 4.0.2 Preview.1 | 24425111 | CCK 4.0.2 med `CCK_WASM_` i filnavnet. Bindinger for rullegardinmeny og inndatafelt i TMP og for `Selectable`, `Slider` og `Toggle` i UGUI. Gamle vertsfunksjoner for `LocalPlayer` er fjernet. Ny `CVRContentPlacard`. Strengere kontroller i FileStorage. |
| 4.0.2 Preview.2 | 25082814 | Endringer bare i CCK. Verdensbygg trenger ikke lenger serialisering med Force Text. Lysdata kan kopieres for binære scener. |
| 4.0.2 Preview.3 | 25084587 | **Kompatibilitetsbrudd. Bindingskoden er skrevet om.** Egne lenkere for verdener og rekvisitter, nye navn på alle vertsfunksjoner, UTF-8-strenger, versjonerte håndtak, beregningsbudsjett, vaktklasser og en Wasmtime-binding bygd av CVR. Innhold du lastet opp tidligere, må bygges på nytt. |
| 4.0.2 Preview.3-Wasm.44 | 25090977 | **Kompatibilitetsbrudd for rekvisitter.** `GameObject.AddComponent` er nå forbeholdt verdener. Verdener får tilbake `RenderParams`. Rettet `TriggerScriptEvent` med objektargument. Kjøremodulen er på 0.0.86. |
| 4.0.3-Preview.2-WASM | ikke registrert | CCK 4.0.3 med uendrede bindinger. Uttrykksoppføringer og validering for ansiktssporing, kontroll av Animator Update Mode, nye typer i Parameter Stream, strengere håndtering av byggefeil i WASM og omskrevet FileStorage bare i CCK. Kjøremodulen forblir på 0.0.86. |

Alle `Preview.27-WASM.2x`-byggene ble utgitt på Steam-grenen `feature_wasm`. Eldre bygg kom før testingen ble samlet på denne grenen. `Release-WASM.28` er det første bygget uten prefikset `Preview.N` i filnavnet (`CCK_4.0.0_Release-WASM.28.unitypackage`). Forhåndsmerkingen forsvant selv om API-ene fortsatt var under utvikling. Fra Release-WASM.35 står `4.0.1` i filnavnet. 4.0.2 gikk tilbake til forhåndsmerking, først som `CCK_WASM_4.0.2_Preview.N.unitypackage` og deretter som `CCK_4.0.2_Preview.3-Wasm.44.unitypackage`. Fra og med Release-WASM.34 publiserte utviklerne ingen endringslogger, så disse oppføringene bygger på pakkeinnholdet. Arkivet har ingen pakke for `Release-WASM.37`.

## Klientbygg uten ny CCK-pakke

Disse klientbyggene på `feature_wasm` ble kunngjort uten en ny CCK-pakke. Kolonnen CCK viser hvilken pakke som hører til hvert bygg.

| Publisert | Bygg-ID | CCK | Endring |
| --- | --- | --- | --- |
| 2025-10-08 | 20308432 | Preview.12-WASM.12 | Ryddigere logging under oppsett av WasmVM. Eksperimentell lasting fra modulbufferen under Wine og Proton. Hvis en WasmBehaviour ikke kan instansieres, deaktiveres bare den komponenten. Resten av den virtuelle maskinen fortsetter å kjøre. |
| 2025-10-30 | 20596438 | Preview.12-WASM.13 | Serialisering av tabeller, lister, enum-verdier og WasmBehaviour-komponenter, på linje med Unity. WasmBehaviour-klasser må nå være `partial` og kompileres på nytt. |
| 2025-11-11 | 20735372 | Preview.12-WASM.13 | Rettet en feil der `GetAllPlayers` la til den lokale spilleren på feil måte. |
| 2025-11-16 | 20813500 | Preview.12-WASM.14 | Hvert kall til `Object.Instantiate` filtrerer nå komponenter og UnityEvent-hendelser. |
| 2025-11-16 | 20814765 | Preview.12-WASM.15 | Rettet et kraftig fall i ytelsen når skriptkontekstsystemet pakket inn tusenvis av komponenter. |
| 2025-11-18 | 20839005 | Preview.12-WASM.15 | Objekter som sendes som metodeparametere, sjekkes nå for riktig tilgangsområde. |
| 2025-11-19 | 20862983 | Preview.12-WASM.15 | Unity-objekter som opprettes under kjøring (med en konstruktør eller `Object.Instantiate`), fjernes sammen med innholdet. Et annet bygg samme dag koblet også inn `.materials` og `.mesh`. |
| 2026-04-10 | 22729983 | Preview.27-WASM.24 | Bindingstillatelser kan overstyres per medlem. Rettet `GetComponent`-bindinger i eierkonteksten Any. Skrivebeskyttede bindinger for `Transform` og `Camera` er tilgjengelige i tilgangsområdet Any. |
| 2026-05-15 | 23246067 | Release-WASM.30 | Synkronisert med det nyeste nattlige bygget. |
| 2026-05-25 | 23391138 | Release-WASM.30 | Synkronisert med det nyeste nattlige bygget. Raskere oppslag fra objekt til indeks i den virtuelle maskinen. |
| 2026-06-19 | 23814647 | Release-WASM.34 | Synkronisert med det nyeste stabile bygget. |
| 2026-06-30 | 23975742 | Release-WASM.34 | Synkronisert med det nyeste stabile bygget. |
| 2026-08-07 | 24597916 | 4.0.2 Preview.1 | Synkronisert med den offentlige skriptgrenen. |
| 2026-08-29 | 24982377 | 4.0.2 Preview.1 | Bygd med GS2, så du kan ikke bli med spillere på andre grener. |
| 2026-11-02 | 26382578 | 4.0.2 Preview.3-Wasm.44 | Bygd på nytt med de siste endringene fra develop (GS2). Viser oppstartsskjermen til Unity. |
| 2026-11-24 | ikke publisert | 4.0.2 Preview.3-Wasm.44 | Synkronisert med `public-scripting` for GS2. Innhold bygd før omskrivingen av bindingskoden i 4.0.2 må bygges på nytt. |
| 2026-11-27 | ikke publisert | 4.0.2 Preview.3-Wasm.44 | Synkronisert med det nyeste nattlige bygget. Midlertidige WASM-bindinger for Unity 2022 dekker det som ble fjernet da klienten gikk over til Unity 6. |

## Merknader

Avsnittene merket **Fra utviklerne** gjengir kunngjøringene fra CVRs lukkede testkanal slik de lød da byggene kom ut. WASM CCK har ingen offisiell endringsloggfil, så innleggene er den eneste kronologiske kilden.

Merkene **[bekreftet]**, **[upublisert]** og **[rettelse]** viser til observasjoner fra gjennomgang av de utgitte pakkene og gjeldende spillbygg. Der et utviklerinnlegg og pakken spriker, er det pakken som gjelder, og forskjellen er merket. Grennøkler til Steam er utelatt. Grennavn (`WASM`, `NAK`, `feature_wasm`) og bygg-ID-er er beholdt.

## Se også

[API-konvensjoner](../api-conventions.md) beskriver hvordan API-et ser ut etter omleggingene. [Arkitektur](../architecture.md) viser hvordan kjøremiljøet fungerer i dag, og [validatoren](../validator.mdx) sjekker skript mot det gjeldende øyeblikksbildet av bindingene.
