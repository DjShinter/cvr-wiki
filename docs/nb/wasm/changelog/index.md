---
title: Endringslogg for WASM CCK
description: Hele historikken til CVR WASM CCK fra første forhåndsbuild til 4.0.3-Preview.2-WASM, kontrollert mot de utgitte pakkene.
tags: [wasm, changelog, history]
sourceHash: "a7d52193b82d"
---

Endringsloggen dekker alle CVR WASM CCK-buildene som har kommet ut på den lukkede testgrenen, fra `Preview.N-WASM.M` og `Release-WASM.M` til `4.0.2 Preview.N` og `4.0.3` (nyeste versjon er `4.0.3-Preview.2-WASM`). Bindingskoden ble skrevet om i 4.0.2 Preview.3, slik at tidligere bygd innhold ikke lenger fungerer. Les oppføringen for denne versjonen før du oppgraderer.

Hver oppføring inneholder endringsloggen fra utviklerne og Steam-build-ID-en der den er kjent. Steam-grennøklene er skjult, mens grennavnene og build-ID-ene er beholdt. Oppføringer merket **[bekreftet]** eller **[upublisert]** bygger på observasjoner fra en sammenligning av pakkeinnholdet med innleggene fra utviklerne.

## Versjoner [#versions]

| Side | Versjoner som dekkes |
| --- | --- |
| [4.0.3-builds](./4-0-3.md) | 4.0.3-Preview.2-WASM (nyeste) |
| [4.0.2-builds](./4-0-2.md) | Preview.1 til Preview.3-Wasm.44 |
| [4.0.1-builds](./4-0-1.md) | Release-WASM.35 til Release-WASM.38 |
| [4.0.0 Release-builds](./4-0-0-release.md) | Release-WASM.28 til Release-WASM.34 |
| [4.0.0 Preview-builds](./4-0-0-preview.md) | Preview.11.WASM.1 til Preview.27-WASM.27 |

## Versjonsoversikt [#at-a-glance]

| Versjon | Build-ID | Viktigste endringer |
| --- | --- | --- |
| Preview.11.WASM.1 | Ingen | Første utgivelse med automatisk nedlasting av WASM-modulen og metodekall inn i WASM via `[ExternallyVisible]`. |
| Preview.11-WASM.2 | Ingen | Lokal testing og rettelse av testing i Play Mode. Nytt menyvalg for å opprette WasmBehaviour. |
| Preview.11-WASM.3 | Ingen | Metodekall mellom interaktive komponenter (Interactable) og WASM fungerer begge veier. |
| Preview.11-WASM.4 | 20022802 | Endringer fra develop er tatt inn, og initialiseringen av `WasmScriptingBridge` er rettet. |
| Preview.11-WASM.5 | 20023329 | Hendelsene `OnBecameVisible/Invisible` er koblet til. LocalPlayer får `GetPosition/GetRotation`. |
| Preview.11-WASM.6 | Ingen | Rettelse av feil som ødela lyskartdata under bygging av verdener. Prosjektbeskrivelse og mulig støtte for Linux. |
| Preview.12-WASM.8 | Ingen | Komponenten `CCKWasmProjectDescriptor` følger med pakken. Innstilling for detaljert logging av WASM-bygging. |
| Preview.12-WASM.9 | Ingen | Koblingene i bindingskoden er generert på nytt. |
| Preview.12-WASM.10 | (NAK 20249206) | `Get/Set`-egenskaper i LocalPlayer og rettelser i kildekodegeneratoren. |
| Preview.12-WASM.12 | Ingen | Portalhendelser og bindinger for `CustomRenderTexture` / `Texture2DArray` / `Texture3D`. WasmBehaviour initialiseres uten refleksjon. |
| Preview.12-WASM.13 | 20599241 | Rettet serialiseringen av `List<Object>` og `List<WasmBehaviour>`. |
| Preview.12-WASM.14 | 20599241 | **Tillatelsessystemet er innført.** Unntak fra bindingene videresendes til den virtuelle maskinen. Støtte for serialisering av struct-verdier. |
| Preview.12-WASM.15 | Ingen | WASM-modulen utelater editorattributter med mindre kompileringssymbolet `UNITY_EDITOR_ATTRIBUTES` er definert. |
| Preview.13-WASM.16 | 20913710 | `WasmBehaviour` med `Instantiate`/`AddComponent`/`GetComponent`. CVR Input API. FileStorage kan opprette mapper. |
| Preview.13-WASM.17 | 20940079 | Rettelser for VR-inndata og nullpeker for filer i FileStorage. |
| Preview.13-WASM.18 | 21097861 | Bindinger for `GraphicsBuffer`, `GeometryUtility` og `CVRCamera`. Kompileringssymboler for skriptets innholdskontekst. |
| Preview.13-WASM.18.1 | Ingen | Rettet konflikt med Newtonsoft.Json-assemblyen. |
| Preview.16-WASM.18.1 | Ingen | Rettet opplasting i Unity 2022-versjonene. |
| Preview.16-WASM.19 | Ingen | Lagt til `Unity.Mathematics`. Serialiserbare typer fordelt på flere partial-deklarasjoner. Skriptkomponenter uten refleksjon. |
| Preview.16-WASM.20 | Ingen | Arvekjeder frem til WasmBehaviour og rettelser for refleksjonsfri bruk av `Object.Instantiate`. |
| Preview.16-WASM.20.1 | Ingen | Rettet spillhendelser. |
| Preview.16-WASM.20.2 | Ingen | Rettet alle hendelser i WasmBehaviour. |
| Preview.16-WASM.21 | Ingen | Omlegging av serialiseringen og nytt testrammeverk. Serialisering av UnityEvent på WasmBehaviour-komponenter. |
| Preview.22-WASM.22 | 22346714 | **`WorldPermissions`-API-et.** Username og UserId krever tilgang til brukeridentitet. Omlegging av håndtering av objekthåndtak. Bytte fra instruksjonsbudsjett (fuel) til epokeavbrudd. |
| Preview.27-WASM.23 | 22724834 | API-er for å utelate kollisjonslag for propper. |
| Preview.27-WASM.24 | 22727107 | `WasmUtils`-API-et for kontekstoppslag. Logging av bindingsunntak på Unity-siden. |
| Preview.27-WASM.25 | 22791065 | LocalPlayer får `IgnoreCollision`, `SetHeadHiddenCamera` og `Respawn`. WorldSettings-API. Ubrukte tillatelsesstubber for FileStorage er fjernet. |
| Preview.27-WASM.26 | 22792582 | LocalPlayer får `SetPositionAndRotation` og `SignalDiscontinuity`. Nettverksmetoder for tjenertid. |
| Preview.27-WASM.27 | 22810120 | **Kompatibilitetsbrudd.** Egenskapene i CVR-API-ene blir til `Get*()`-metoder. Bindingene for `CVR.Avatar` er tilgjengelige. Username krever ikke lenger tilgang til brukeridentitet. |
| Release-WASM.28 | Ingen | **Første WASM CCK merket Release.** Alle unntak pakkes inn i `ScriptException` med kildefil, linjenummer, utdrag av feillinjen og kallstakk for hvert bilde. Kjøremodulen oppdateres fra 0.0.65 til 0.0.66. |
| Release-WASM.29 | Ingen | Rettet en feil som satte unntakshåndteringen ut av funksjon i prosjekter med mye kode. Kjøremodulen oppdateres fra 0.0.66 til 0.0.67. |
| Release-WASM.30 | Ingen | Rettet feil i de matematiske typene fra Unity. Kjøremodulen oppdateres fra 0.0.67 til 0.0.68. |
| Release-WASM.31 | 23402374 | **Første endring i tilgjengelig API siden .28.** Bindinger for `JointSpring`, `WheelCollider`, `WheelFrictionCurve`, `WheelHit` og attributtet `RequireComponent`. Omlegging av hvordan Unity-hendelser kobles om for egenskaper på målkomponenten av typen Behaviour. Kjøremodulen oppdateres fra 0.0.68 til 0.0.71. |
| Release-WASM.32 | Ingen | **Grunnversjonen av CCK går fra 4.0.0 til 4.0.1.** Omlegging av serialiseringen med riktig håndtering av Unitys spesielle nullverdier og innpakning av referanser med `.Value`. Ny generator for filnavn på forhåndsbuilds (`PreviewNumber`). Rettet menyetiketten for `CVRLineRendererHelper` i `[AddComponentMenu]`. Kjøremodulen oppdateres fra 0.0.71 til 0.0.72. |
| Release-WASM.33 | Ingen | **Hurtigrettelse.** Serialiseringen har erstattet `return` med `continue` ved nullverdier, ettersom lister tidligere ble avkortet ved første nullelement og lagrede data gikk tapt uten feilmelding. Byggeprosessoren serialiserer nå hver `WasmBehaviour` én gang på forhånd i en oppslagstabell, i stedet for å gjøre det for hvert mål. Endringen gjelder bare CCK i Unity-editoren, og kjøremodulen er fortsatt 0.0.72. |
| Release-WASM.34 | Ingen | Referanser til `AnimationCurve` og `Gradient` bevares ved serialisering av `WasmBehaviour`. Kjøremodulen oppdateres fra 0.0.72 til 0.0.73. |
| Release-WASM.35 | Ingen | Filnavnet går over til `4.0.1`. Byggeprosessoren beholder den opprinnelige komponenten til referansene er koblet om. Rettet feltindekser for UnityEvent. |
| Release-WASM.36 | Ingen | **Kompatibilitetsbrudd i kildekoden.** Medlemmene i `LocalPlayer` som styrer bevegelse, flyttes til det nye `LocalPlayer.CharacterController`-API-et (ca. 140 medlemmer). Kjøremodul 0.0.75. |
| Release-WASM.38 | Ingen | **Kompatibilitetsbrudd i kildekoden.** `BufferReaderWriter` deles i `BufferReader` / `BufferWriter` med nytt nettverksformat. Nettverksbudsjettet firedobles. Callbacks ved kameragjengivelse. `GetComponent(string)` er fjernet. Kjøremodul 0.0.81. |
| 4.0.2 Preview.1 | 24425111 | CCK 4.0.2 med `CCK_WASM_` i filnavnet. Bindinger for rullegardinmeny og inndatafelt i TMP og `Selectable`/`Slider`/`Toggle` i UGUI. Gamle vertsfunksjoner for `LocalPlayer` er fjernet. `CVRContentPlacard`. Strengere kontroller i FileStorage. |
| 4.0.2 Preview.2 | 25082814 | Endringene gjelder bare CCK. Bygging av verdener krever ikke lenger serialisering med Force Text. Lysdata kan kopieres for binære scener. |
| 4.0.2 Preview.3 | 25084587 | **Kompatibilitetsbrudd etter omskriving av bindingskoden.** Separate bindinger for verdener og propper, nye navn på alle vertsfunksjoner, UTF-8-strenger, versjonerte håndtak, beregningsbudsjett, grensekontroller og en Wasmtime-binding bygd av CVR. Tidligere opplastet innhold må bygges på nytt. |
| 4.0.2 Preview.3-Wasm.44 | 25090977 | **Kompatibilitetsbrudd for propper.** `GameObject.AddComponent` kan bare brukes i verdener. `RenderParams` er tilbake, også bare for verdener. Rettet `TriggerScriptEvent` med objektargument. Kjøremodul 0.0.86. |
| 4.0.3-Preview.2-WASM | Ikke registrert | CCK 4.0.3 uten bindingsendringer. Uttrykksoppføringer og validering for ansiktssporing, kontroll av Update Mode i Animator, nye typer i Parameter Stream, strengere håndtering av WASM-byggefeil og omskriving av FileStorage bare i CCK-utgaven. Kjøremodulen forblir 0.0.86. |

Alle buildene i serien `Preview.27-WASM.2x` kom ut på Steam-grenen `feature_wasm`. De tidligere buildene kom før testingen ble samlet på denne grenen. `Release-WASM.28` er den første builden med et filnavn uten prefikset `Preview.N` (`CCK_4.0.0_Release-WASM.28.unitypackage`). Forhåndsmerkingen forsvant selv om arbeidet med utformingen av API-ene fortsatte. Fra Release-WASM.35 står det `4.0.1` i filnavnet. 4.0.2-serien gikk tilbake til forhåndsmerkingen, først med `CCK_WASM_4.0.2_Preview.N.unitypackage` og deretter med `CCK_4.0.2_Preview.3-Wasm.44.unitypackage`. Utviklerne publiserte ingen endringslogger fra og med Release-WASM.34, så disse oppføringene bygger bare på innholdet i pakkene. Arkivet inneholder ingen pakke for `Release-WASM.37`.

## Klientbuilds uten ny CCK-pakke [#client-builds-without-a-cck]

Disse klientbuildene ble kunngjort på `feature_wasm` uten en ny CCK-pakke. Kolonnen CCK angir hvilken pakke som var beregnet for bruk med den enkelte builden.

| Publisert | Build-ID | CCK | Endring |
| --- | --- | --- | --- |
| 2025-10-08 | 20308432 | Preview.12-WASM.12 | Ryddigere logging under oppsett av WasmVM. Eksperimentell støtte for innlasting av moduler fra mellomlager under Wine og Proton. Hvis klienten ikke kan instansiere en WasmBehaviour-komponent, deaktiverer den bare denne komponenten og lar resten av den virtuelle maskinen kjøre videre. |
| 2025-10-30 | 20596438 | Preview.12-WASM.13 | Serialisering av tabeller, lister, enum-verdier og WasmBehaviour-komponenter på lik linje med Unity. WasmBehaviour-klasser må nå være `partial` og må kompileres på nytt. |
| 2025-11-11 | 20735372 | Preview.12-WASM.13 | Rettet feil da `GetAllPlayers` la til den lokale spilleren i listen. |
| 2025-11-16 | 20813500 | Preview.12-WASM.14 | Hvert kall til `Object.Instantiate` utløser nå filtrering av komponenter og UnityEvent-hendelser. |
| 2025-11-16 | 20814765 | Preview.12-WASM.15 | Rettet et kraftig ytelsesfall ved innpakning av tusenvis av komponenter i skriptkontekstsystemet. |
| 2025-11-18 | 20839005 | Preview.12-WASM.15 | Klienten kontrollerer nå tilgangsområdet til objekter som sendes som metodeparametere. |
| 2025-11-19 | 20862983 | Preview.12-WASM.15 | Unity-objekter som opprettes under kjøring med en konstruktør eller `Object.Instantiate`, fjernes sammen med innholdet. En ny build samme dag inkluderte også `.materials` og `.mesh` i oppryddingen. |
| 2026-04-10 | 22729983 | Preview.27-WASM.24 | Bindingstillatelser kan overstyres per medlem. Rettet `GetComponent`-bindingene i eierkonteksten Any. Skrivebeskyttede bindinger for `Transform` og `Camera` er åpnet for tilgangsområdet Any. |
| 2026-05-15 | 23246067 | Release-WASM.30 | Oppdatert med siste nattlige build. |
| 2026-05-25 | 23391138 | Release-WASM.30 | Oppdatert med siste nattlige build og raskere oppslag av objektindekser i den virtuelle maskinen. |
| 2026-06-19 | 23814647 | Release-WASM.34 | Oppdatert med siste stabile build. |
| 2026-06-30 | 23975742 | Release-WASM.34 | Oppdatert med siste stabile build. |
| 2026-08-07 | 24597916 | 4.0.2 Preview.1 | Synkronisert med den offentlige skriptgrenen. |
| 2026-08-29 | 24982377 | 4.0.2 Preview.1 | Bygd med GS2, slik at klienten ikke kan bli med spillere på andre grener. |
| 2026-11-02 | 26382578 | 4.0.2 Preview.3-Wasm.44 | Bygd på nytt med de nyeste endringene fra develop (GS2). Viser oppstartsskjermen fra Unity. |
| 2026-11-24 | Ikke publisert | 4.0.2 Preview.3-Wasm.44 | Synkronisert med `public-scripting` for GS2. Innhold som ble bygd før endringen i bindingskoden i 4.0.2, må bygges på nytt. |
| 2026-11-27 | Ikke publisert | 4.0.2 Preview.3-Wasm.44 | Synkronisert med siste nattlige build. Midlertidige WASM-bindinger for funksjonalitet fra Unity 2022 som forsvant da klienten ble oppgradert til Unity 6. |

## Klientbuilds på public-scripting [#public-scripting-client-builds]

Disse klientbuildene på `public-scripting` kom ut uten ny CCK-pakke eller kunngjøring fra utviklerne. Hver oppføring beskriver derfor endringene i selve spillbuilden.

### 2027-01-01 [#2027-01-01]

Build 27823568 bruker samme WASM-API og CCK 4.0.3-Preview.2-WASM. Se [lydrettelsene i 2026.6.1](/releases/2026-6-0#hotfix-202661).

### 2026-12-31 [#2026-12-31]

Build 27800895, brukes med CCK 4.0.3-Preview.2-WASM. Ingen endringer i bindingene. Innholdsfilteret Scripts fjerner nå WASM-skript fra avatarer og propper på klienter som filtrerer dem bort. Lesemetodene for avatarpunkter følger Lookalike-kopien til en spiller på en annen klient. Se [4.0.3-builds](./4-0-3.md#game-build-27800895).

### 2026-12-20 [#2026-12-20]

Build 27542724, brukes med CCK 4.0.3-Preview.2-WASM. `AudioSource.SetSpatializerFloat` har ikke lenger binding, og setter-metodene for `priority` og `spatialize` kan bare brukes i verdener. Se [4.0.3-builds](./4-0-3.md#game-build-27542724).

## Merknader [#notes]

Avsnittene merket **Fra utviklerne** gjengir kunngjøringene fra CVRs lukkede testkanal slik de lød da buildene ble utgitt. WASM CCK har ingen egen offisiell endringsloggfil, så innleggene er den eneste sammenhengende kronologiske kilden.

Merkene **[bekreftet]**, **[upublisert]** og **[rettelse]** angir observasjoner fra en gjennomgang av de utgitte buildene og den gjeldende spillbuilden. Ved avvik mellom kunngjøringen og pakkeinnholdet har pakkeinnholdet forrang, og avviket er beskrevet. Steam-grennøklene er utelatt med vilje. Grennavnene (`WASM`, `NAK`, `feature_wasm`) og build-ID-ene er beholdt.

## Relaterte sider [#related]

[API-konvensjoner](../api-conventions.md) beskriver API-et slik det fungerer etter omleggingene, [Arkitektur](../architecture.md) beskriver dagens kjøremiljø, og [skriptvalidatoren](../validator.mdx) gir interaktiv kontroll mot den gjeldende bindingsoversikten.
