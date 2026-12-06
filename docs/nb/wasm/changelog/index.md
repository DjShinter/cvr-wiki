---
title: Endringslogg for WASM CCK
description: Historikken til CVRs WASM CCK fra den første forhåndsbuilden for testing til 4.0.3-Preview.2-WASM, kontrollert mot de utgitte pakkene.
tags: [wasm, changelog, history]
sourceHash: "52a770a7f377"
---

Endringsloggen dekker alle builds av CVRs WASM CCK som kom ut på den lukkede testgrenen, fra `Preview.N-WASM.M` og `Release-WASM.M` via `4.0.2 Preview.N` til `4.0.3`. Den nyeste builden er `4.0.3-Preview.2-WASM`. Les oppføringen for 4.0.2 Preview.3 før du oppgraderer, siden omskrivingen av bindingskoden i den versjonen bryter kompatibiliteten med innhold som er bygd tidligere.

Oppføringene gjengir utviklernes endringslogger med build-ID-en fra Steam der den er oppgitt. Grennavn og build-ID-er er med, mens Steam-nøklene til grenene er utelatt. Oppføringer merket **[bekreftet]** eller **[upublisert]** bygger på en sammenligning av pakkeinnholdet og utviklernes innlegg.

## Versjoner [#versions]

| Side | Versjonsintervall |
| --- | --- |
| [Builds av CCK 4.0.3](./4-0-3.md) | 4.0.3-Preview.2-WASM (nyeste build) |
| [Builds av CCK 4.0.2](./4-0-2.md) | Fra Preview.1 til Preview.3-Wasm.44 |
| [Builds av CCK 4.0.1](./4-0-1.md) | Fra Release-WASM.35 til Release-WASM.38 |
| [Utgivelsesbuilds av CCK 4.0.0](./4-0-0-release.md) | Fra Release-WASM.28 til Release-WASM.34 |
| [Forhåndsbuilds av CCK 4.0.0](./4-0-0-preview.md) | Fra Preview.11.WASM.1 til Preview.27-WASM.27 |

## Viktigste endringer per versjon [#at-a-glance]

| Versjon | Build-ID | Viktigste endringer |
| --- | --- | --- |
| Preview.11.WASM.1 | Ingen | I den første utgivelsen laster CCK ned WASM-modulen automatisk. Attributtet `[ExternallyVisible]` gjør det mulig å kalle metoder i modulen utenfra. |
| Preview.11-WASM.2 | Ingen | Støtte for lokal testing, en rettelse for testing i Play Mode og et menyvalg for å opprette en WasmBehaviour-komponent. |
| Preview.11-WASM.3 | Ingen | Metodekall mellom interaktive objekter og WASM fungerer nå i begge retninger. |
| Preview.11-WASM.4 | 20022802 | Endringer fra develop er tatt inn, og initialiseringen av `WasmScriptingBridge` er rettet. |
| Preview.11-WASM.5 | 20023329 | Hendelsene `OnBecameVisible/Invisible` er koblet inn, og LocalPlayer får `GetPosition/GetRotation`. |
| Preview.11-WASM.6 | Ingen | Bygging av verdener ødelegger ikke lenger lyskartdataene. Builden får også en prosjektbeskrivelse og kan muligens fungere på Linux. |
| Preview.12-WASM.8 | Ingen | Komponenten `CCKWasmProjectDescriptor` følger nå med, og det er mulig å slå på mer detaljert logging under WASM-bygging. |
| Preview.12-WASM.9 | Ingen | Bindingsfilene er generert på nytt. |
| Preview.12-WASM.10 | (NAK 20249206) | LocalPlayer får `Get/Set`-egenskaper, og feil i kildekodegeneratoren er rettet. |
| Preview.12-WASM.12 | Ingen | Støtte for portalhendelser og bindinger for `CustomRenderTexture`, `Texture2DArray` og `Texture3D`. WasmBehaviour kan initialiseres uten refleksjon. |
| Preview.12-WASM.13 | 20599241 | Rettelse for serialisering av `List<Object>` og `List<WasmBehaviour>`. |
| Preview.12-WASM.14 | 20599241 | **Nytt tillatelsessystem.** Unntak fra bindingene sendes videre til den virtuelle maskinen, og strukturer kan serialiseres. |
| Preview.12-WASM.15 | Ingen | WASM-modulen tar bare med attributtene for Unity-editoren hvis det betingede kompileringssymbolet `UNITY_EDITOR_ATTRIBUTES` er definert. |
| Preview.13-WASM.16 | 20913710 | `WasmBehaviour` får metodene `Instantiate`, `AddComponent` og `GetComponent`. Builden innfører CVR Input-API-et og lar FileStorage opprette lagringsmappen. |
| Preview.13-WASM.17 | 20940079 | Rettelser for VR-inndata og en feil med nullptr ved filhåndtering i FileStorage. |
| Preview.13-WASM.18 | 21097861 | Bindinger for `GraphicsBuffer`, `GeometryUtility` og `CVRCamera`, samt betingede kompileringssymboler for skriptets innholdskontekst. |
| Preview.13-WASM.18.1 | Ingen | Rettelse for en konflikt med Newtonsoft.Json-assemblyet. |
| Preview.16-WASM.18.1 | Ingen | Rettelse for opplasting i Unity 2022-versjonene. |
| Preview.16-WASM.19 | Ingen | Builden inkluderer nå `Unity.Mathematics`, støtter serialiserbare typer med flere partial-deklarasjoner og lar skriptkomponenter fungere uten refleksjon. |
| Preview.16-WASM.20 | Ingen | Støtte for arvekjeder frem til WasmBehaviour og rettelser for bruk av `Object.Instantiate` uten refleksjon. |
| Preview.16-WASM.20.1 | Ingen | Rettelse for håndtering av spillhendelser. |
| Preview.16-WASM.20.2 | Ingen | Rettelse som omfatter alle hendelser på WasmBehaviour-komponenter. |
| Preview.16-WASM.21 | Ingen | Serialiseringen er lagt om og har fått et testrammeverk. Den omfatter nå også UnityEvent på WasmBehaviour-komponenter. |
| Preview.22-WASM.22 | 22346714 | **Nytt API for `WorldPermissions`.** Username og UserId krever tillatelsen User Identity. Håndtakene håndteres på en ny måte, og epokeavbrudd overtar for instruksjonsbudsjettet. |
| Preview.27-WASM.23 | 22724834 | Propper får API-er for å utelate lag fra kollisjoner. |
| Preview.27-WASM.24 | 22727107 | Skript kan slå opp konteksten via `WasmUtils`, og unntak fra bindingene logges på Unity-siden. |
| Preview.27-WASM.25 | 22791065 | LocalPlayer får metodene `IgnoreCollision`, `SetHeadHiddenCamera` og `Respawn`. WorldSettings får et API, og FileStorage mister ubrukte stubber for tillatelser. |
| Preview.27-WASM.26 | 22792582 | LocalPlayer får `SetPositionAndRotation` og `SignalDiscontinuity`, mens Networking får metoder for å hente tjenertid. |
| Preview.27-WASM.27 | 22810120 | **Kompatibilitetsbrudd.** `Get*()`-metoder overtar for egenskaper i CVR-API-ene. Bindingene for `CVR.Avatar` tas i bruk, og Username kan leses uten tillatelsen User Identity. |
| Release-WASM.28 | Ingen | **Første WASM CCK med Release i navnet.** Alle unntak pakkes inn i `ScriptException` med kildefil, linjenummer, et utdrag av linjen som utløste feilen, og kallstakken for hvert bilde. Kjøremodulen oppdateres fra 0.0.65 til 0.0.66. |
| Release-WASM.29 | Ingen | Unntakshåndteringen fungerer igjen i prosjekter med mye kode, og kjøremodulen oppdateres fra 0.0.66 til 0.0.67. |
| Release-WASM.30 | Ingen | Feilene i Unitys matematikktyper er rettet, og kjøremodulen oppdateres fra 0.0.67 til 0.0.68. |
| Release-WASM.31 | 23402374 | **Første endring i tilgjengelig API siden .28.** `JointSpring`, `WheelCollider`, `WheelFrictionCurve`, `WheelHit` og attributtet `RequireComponent` får bindinger. Omkoblingen av Unity-hendelser for egenskaper på målkomponenten er lagt om, og kjøremodulen oppdateres fra 0.0.68 til 0.0.71. |
| Release-WASM.32 | Ingen | **Grunnversjonen av CCK går fra 4.0.0 til 4.0.1.** Serialiseringskoden er lagt om, slik at den håndterer Unitys falske nullverdier riktig og pakker inn referanser med `.Value`. En ny generator bruker `PreviewNumber` til å lage filnavn for forhåndsbuilds. Etiketten for `CVRLineRendererHelper` i `[AddComponentMenu]` er rettet, og kjøremodulen oppdateres fra 0.0.71 til 0.0.72. |
| Release-WASM.33 | Ingen | **Hurtigretting.** En nullverdi førte til `return`, slik at resten av listen gikk tapt ved lagring uten varsel. Nå bruker serialiseringskoden `continue` og går videre til neste element. Byggeprosessoren serialiserer hver `WasmBehaviour` én gang og legger resultatet i en oppslagstabell som brukes for alle mål. Endringen gjelder bare CCK i Unity-editoren, og kjøremodulen blir værende på 0.0.72. |
| Release-WASM.34 | Ingen | Referanser til `AnimationCurve` og `Gradient` bevares nå ved serialisering av `WasmBehaviour`, og kjøremodulen oppdateres fra 0.0.72 til 0.0.73. |
| Release-WASM.35 | Ingen | Filnavnet inneholder nå `4.0.1`. Byggeprosessoren beholder originalkomponenten til referansene er koblet om, og feltindeksen for UnityEvent er rettet. |
| Release-WASM.36 | Ingen | **Kompatibilitetsbrudd i kildekoden.** Rundt 140 medlemmer som styrer bevegelse, flyttes fra `LocalPlayer` til det nye API-et `LocalPlayer.CharacterController`. Builden bruker kjøremodul 0.0.75. |
| Release-WASM.38 | Ingen | **Kompatibilitetsbrudd i kildekoden.** `BufferReaderWriter` deles i `BufferReader` og `BufferWriter`, og formatet på nettverksmeldingene endres. Nettverksbudsjettet firedobles, skript får callbacks ved kameragjengivelse, og `GetComponent(string)` fjernes. Builden bruker kjøremodul 0.0.81. |
| 4.0.2 Preview.1 | 24425111 | CCK 4.0.2 får `CCK_WASM_` i filnavnet og bindinger for rullegardinmenyer og inndatafelt i TMP samt `Selectable`, `Slider` og `Toggle` i UGUI. De gamle vertsfunksjonene for `LocalPlayer` er fjernet. `CVRContentPlacard` er ny, og FileStorage har fått strengere kontroller. |
| 4.0.2 Preview.2 | 25082814 | Endringene gjelder bare CCK. Verdener kan bygges uten serialisering med Force Text, og lysdata kan kopieres også for binære scener. |
| 4.0.2 Preview.3 | 25084587 | **Kompatibilitetsbrudd etter omskriving av bindingskoden.** Verdener og propper får egne lenkere, og alle vertsfunksjoner får nye navn. Builden innfører UTF-8-strenger, versjonerte håndtak, beregningsbudsjett, vaktklasser og en Wasmtime-binding som CVR har bygd. Tidligere opplastet innhold må bygges på nytt. |
| 4.0.2 Preview.3-Wasm.44 | 25090977 | **Kompatibilitetsbrudd for propper.** Bare verdener kan nå bruke `GameObject.AddComponent`, og de får tilbake `RenderParams`. `TriggerScriptEvent` fungerer igjen med objektargument. Builden bruker kjøremodul 0.0.86. |
| 4.0.3-Preview.2-WASM | Ikke registrert | CCK 4.0.3 beholder bindingene fra forrige build. Ansiktssporing får uttrykksoppføringer og validering, mens CCK kontrollerer Update Mode i Animator og Parameter Stream får nye typer. CCK håndterer byggefeil i WASM strengere og får en omskrevet utgave av FileStorage som bare brukes der. Kjøremodulen blir værende på 0.0.86. |

Alle `Preview.27-WASM.2x`-buildene kom ut på Steam-grenen `feature_wasm`. De tidligere buildene kom før testingen ble samlet på denne grenen. Med `Release-WASM.28` forsvant prefikset `Preview.N` for første gang fra filnavnet (`CCK_4.0.0_Release-WASM.28.unitypackage`), selv om API-ene fortsatt var under utvikling. Fra Release-WASM.35 står det `4.0.1` i filnavnet. I 4.0.2-serien kom forhåndsmerkingen tilbake, først med `CCK_WASM_4.0.2_Preview.N.unitypackage` og deretter med `CCK_4.0.2_Preview.3-Wasm.44.unitypackage`. Utviklerne publiserte ingen endringslogger fra og med Release-WASM.34, så oppføringene for disse buildene bygger utelukkende på pakkeinnholdet. Arkivet mangler pakken for `Release-WASM.37`.

## Klientbuilds uten ny CCK-pakke [#client-builds-without-a-cck]

Utviklerne kunngjorde disse klientbuildene på `feature_wasm` uten å gi ut en ny CCK-pakke. Kolonnen CCK viser hvilken pakke som skal brukes med hver klientbuild.

| Publisert | Build-ID | CCK | Endring |
| --- | --- | --- | --- |
| 2025-10-08 | 20308432 | Preview.12-WASM.12 | Tydeligere logging ved oppsett av WasmVM og eksperimentell innlasting fra mellomlageret for moduler under Wine og Proton. Hvis en WasmBehaviour-komponent ikke kan instansieres, deaktiverer klienten bare den komponenten, slik at resten av den virtuelle maskinen fortsetter å kjøre. |
| 2025-10-30 | 20596438 | Preview.12-WASM.13 | Serialiseringen omfatter tabeller, lister, enum-verdier og WasmBehaviour-komponenter på samme måte som i Unity. WasmBehaviour-klassene må nå være `partial` og må kompileres på nytt. |
| 2025-11-11 | 20735372 | Preview.12-WASM.13 | Rettelse for en feil i måten `GetAllPlayers` la til den lokale spilleren på. |
| 2025-11-16 | 20813500 | Preview.12-WASM.14 | Klienten filtrerer nå komponenter og UnityEvent-hendelser ved hvert kall til `Object.Instantiate`. |
| 2025-11-16 | 20814765 | Preview.12-WASM.15 | Rettelse for et betydelig ytelsesfall når skriptkontekstsystemet pakket inn tusenvis av komponenter. |
| 2025-11-18 | 20839005 | Preview.12-WASM.15 | Klienten kontrollerer nå at objekter som sendes som metodeparametere, ligger i riktig tilgangsområde. |
| 2025-11-19 | 20862983 | Preview.12-WASM.15 | Når innholdet fjernes, fjerner klienten også Unity-objekter som er opprettet under kjøring med en konstruktør eller `Object.Instantiate`. En annen build samme dag tok også med `.materials` og `.mesh` i denne oppryddingen. |
| 2026-04-10 | 22729983 | Preview.27-WASM.24 | Tillatelser for bindinger kan overstyres for hvert medlem, og `GetComponent`-bindingene fungerer nå i eierkonteksten Any. Skrivebeskyttede bindinger for `Transform` og `Camera` er åpnet for tilgangsområdet Any. |
| 2026-05-15 | 23246067 | Release-WASM.30 | Synkronisert med nyeste nattlige build. |
| 2026-05-25 | 23391138 | Release-WASM.30 | Synkronisert med nyeste nattlige build, med raskere oppslag av objektindekser i den virtuelle maskinen. |
| 2026-06-19 | 23814647 | Release-WASM.34 | Synkronisert med nyeste stabile build. |
| 2026-06-30 | 23975742 | Release-WASM.34 | Synkronisert med nyeste stabile build. |
| 2026-08-07 | 24597916 | 4.0.2 Preview.1 | Synkronisert med den offentlige skriptgrenen. |
| 2026-08-29 | 24982377 | 4.0.2 Preview.1 | Klienten er bygd med GS2, så spillere på denne grenen kan ikke spille sammen med spillere på andre grener. |
| 2026-11-02 | 26382578 | 4.0.2 Preview.3-Wasm.44 | Klienten er bygd på nytt med de siste endringene fra develop (GS2) og viser Unitys oppstartsskjerm. |
| 2026-11-24 | Ikke publisert | 4.0.2 Preview.3-Wasm.44 | Synkronisert med `public-scripting` for GS2. Innhold som ble bygd før bindingskoden ble skrevet om i 4.0.2, må bygges på nytt. |
| 2026-11-27 | Ikke publisert | 4.0.2 Preview.3-Wasm.44 | Synkronisert med nyeste nattlige build, med midlertidige WASM-bindinger for det som fantes i Unity 2022 og falt bort da klienten gikk over til Unity 6. |

## Merknader [#notes]

Avsnittene merket **Fra utviklerne** gjengir kunngjøringene fra ChilloutVRs lukkede testkanal slik de lød da buildene kom ut. Siden WASM CCK ikke har en egen offisiell endringsloggfil, er innleggene den eneste kronologiske kilden.

Merkene **[bekreftet]**, **[upublisert]** og **[rettelse]** viser at observasjonene bygger på en gjennomgang av de utgitte pakkene og den gjeldende spillbuilden. Hvis en pakke avviker fra det utviklerne beskriver, bygger oppføringen på pakken og opplyser om avviket. Oppføringene gjengir grennavnene (`WASM`, `NAK`, `feature_wasm`) og build-ID-ene. Steam-nøklene til grenene er utelatt med vilje.

## Relaterte sider [#related]

[API-konvensjoner](../api-conventions.md) beskriver API-et slik det ser ut etter omleggingene, og [Arkitektur](../architecture.md) forklarer hvordan kjøremiljøet fungerer i dag. Med [skriptvalidatoren](../validator.mdx) kan du kontrollere skript mot den gjeldende oversikten over tilgjengelige bindinger og se resultatet med en gang.
