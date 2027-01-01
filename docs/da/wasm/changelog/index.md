---
title: Ændringslog for CCK med WASM
description: Hele historikken for CVR's CCK med WASM fra den første testversion til 4.0.3-Preview.2-WASM, kontrolleret mod de udgivne pakker.
tags: [wasm, changelog, history]
sourceHash: "a7d52193b82d"
---

Her er alle builds af CVR's CCK med WASM, som er udgivet på grenen til lukket test, fra `Preview.N-WASM.M` og `Release-WASM.M` til `4.0.2 Preview.N` og `4.0.3` (senest `4.0.3-Preview.2-WASM`). I 4.0.2 Preview.3 blev bindingskoden skrevet om, hvilket bryder kompatibiliteten med tidligere bygget indhold. Læs derfor afsnittet om den version, inden du opgraderer.

Hver post indeholder udviklernes ændringslog og, hvor det findes, build-id'et fra Steam. Nøglerne til Steam-grenene er udeladt, mens grennavne og build-id'er er bevaret. Mærkerne **[verificeret]** og **[ikke offentliggjort]** angiver oplysninger, der er fundet ved at sammenholde pakkernes indhold med udviklernes chatopslag.

## Versioner [#versions]

| Side | Omfatter |
| --- | --- |
| [4.0.3-builds](./4-0-3.md) | 4.0.3-Preview.2-WASM (seneste) |
| [4.0.2-builds](./4-0-2.md) | Preview.1 til Preview.3-Wasm.44 |
| [4.0.1-builds](./4-0-1.md) | Release-WASM.35 til Release-WASM.38 |
| [4.0.0 Release-builds](./4-0-0-release.md) | Release-WASM.28 til Release-WASM.34 |
| [4.0.0 Preview-builds](./4-0-0-preview.md) | Preview.11.WASM.1 til Preview.27-WASM.27 |

## Oversigt [#at-a-glance]

| Version | Build-id | Vigtigste ændringer |
| --- | --- | --- |
| Preview.11.WASM.1 | intet | Første udgivelse. WASM-modulet hentes automatisk, og metoder i WASM kan kaldes via `[ExternallyVisible]`. |
| Preview.11-WASM.2 | intet | Rettelse til lokal test og test i Play Mode samt et menupunkt til oprettelse af WasmBehaviour. |
| Preview.11-WASM.3 | intet | Metodekald mellem Interactable og WASM fungerer nu. |
| Preview.11-WASM.4 | 20022802 | Ændringer fra develop-grenen er indarbejdet, og initialiseringen af `WasmScriptingBridge` er rettet. |
| Preview.11-WASM.5 | 20023329 | Understøttelse af hændelserne `OnBecameVisible/Invisible` samt `GetPosition/GetRotation` på LocalPlayer. |
| Preview.11-WASM.6 | intet | Verdensbuilds beskadiger ikke længere lyskortdata. Projektbeskrivelse tilføjet og mulighed for Linux-understøttelse. |
| Preview.12-WASM.8 | intet | Komponenten `CCKWasmProjectDescriptor` følger med pakken. Detaljeret logning under WASM-build kan slås til eller fra. |
| Preview.12-WASM.9 | intet | Forbindelserne i bindingskoden er genereret på ny. |
| Preview.12-WASM.10 | (NAK 20249206) | `Get/Set`-egenskaber på LocalPlayer og rettelser til kildegeneratoren. |
| Preview.12-WASM.12 | intet | Portalhændelser og bindinger til `CustomRenderTexture` / `Texture2DArray` / `Texture3D`. Initialisering af WasmBehaviour uden refleksion. |
| Preview.12-WASM.13 | 20599241 | Rettet serialisering af `List<Object>` og `List<WasmBehaviour>`. |
| Preview.12-WASM.14 | 20599241 | **Tilladelsessystem indført.** Undtagelser fra bindinger sendes videre til den virtuelle maskine. Serialisering af structs. |
| Preview.12-WASM.15 | intet | Editorattributter udelades fra WASM-modulet, medmindre symbolet `UNITY_EDITOR_ATTRIBUTES` er defineret. |
| Preview.13-WASM.16 | 20913710 | `WasmBehaviour` med `Instantiate`/`AddComponent`/`GetComponent`. CVR Input API. Oprettelse af mapper i fillageret. |
| Preview.13-WASM.17 | 20940079 | Rettelse til VR-input og nullpointer ved filer i fillageret. |
| Preview.13-WASM.18 | 21097861 | Bindinger til `GraphicsBuffer`, `GeometryUtility` og `CVRCamera`. Scriptsymboler for indholdskonteksten. |
| Preview.13-WASM.18.1 | intet | Rettelse af konflikt med Newtonsoft.Json-assemblyen. |
| Preview.16-WASM.18.1 | intet | Rettelse af upload i Unity 2022-versioner. |
| Preview.16-WASM.19 | intet | `Unity.Mathematics` tilføjet. Serialiserbare typer fordelt på flere partial-deklarationer. Behaviour uden refleksion. |
| Preview.16-WASM.20 | intet | Rettelser til nedarvningskæder frem til WasmBehaviour og til `Object.Instantiate` uden refleksion. |
| Preview.16-WASM.20.1 | intet | Rettelse af spilhændelser. |
| Preview.16-WASM.20.2 | intet | Rettelse af alle WasmBehaviour-hændelser. |
| Preview.16-WASM.21 | intet | Omlægning af serialiseringen og nyt testframework. Serialisering af UnityEvent på WasmBehaviour-komponenter. |
| Preview.22-WASM.22 | 22346714 | **API'et `WorldPermissions`.** Username og UserId kræver tilladelse til brugeridentitet. Omlægning af referencehåndteringen. Afbrydelse via epoker afløser fuel-budgettet. |
| Preview.27-WASM.23 | 22724834 | API'er til at udelukke kollisionslag for props. |
| Preview.27-WASM.24 | 22727107 | API'et `WasmUtils` (opslag i kontekst). Logning af undtagelser fra bindinger på Unity-siden. |
| Preview.27-WASM.25 | 22791065 | `IgnoreCollision`, `SetHeadHiddenCamera` og `Respawn` på LocalPlayer. WorldSettings-API'et. Ubrugte stubbe til fillagertilladelser er fjernet. |
| Preview.27-WASM.26 | 22792582 | `SetPositionAndRotation` og `SignalDiscontinuity` på LocalPlayer. Netværksmetoder til servertid. |
| Preview.27-WASM.27 | 22810120 | **Ændring, der bryder kompatibiliteten:** Egenskaber i CVR's API'er bliver til `Get*()`-metoder. Bindingerne til `CVR.Avatar` virker. Username kræver ikke længere tilladelse til brugeridentitet. |
| Release-WASM.28 | intet | **Første CCK med WASM mærket Release.** Alle undtagelser indkapsles i `ScriptException` med kildefil og linjenummer, visning af den berørte kodelinje og kaldestak pr. billede. Kørselsmodulet opgraderes fra 0.0.65 til 0.0.66. |
| Release-WASM.29 | intet | Rettelse af undtagelseshåndtering i projekter med meget kode. Kørselsmodulet opgraderes fra 0.0.66 til 0.0.67. |
| Release-WASM.30 | intet | Rettelse af Unitys matematiske typer. Kørselsmodulet opgraderes fra 0.0.67 til 0.0.68. |
| Release-WASM.31 | 23402374 | **Første ændring af API-grænsefladen siden .28.** Bindinger til `JointSpring`, `WheelCollider`, `WheelFrictionCurve`, `WheelHit` og attributten `RequireComponent`. Omlægning af Unity-hændelser til egenskaber på den Behaviour, de er rettet mod. Kørselsmodulet opgraderes fra 0.0.68 til 0.0.71. |
| Release-WASM.32 | intet | **CCK's grundversion skifter fra 4.0.0 til 4.0.1.** Serialiseringen er lagt om med korrekt håndtering af Unitys fake-null, og referencer har nu en `.Value`-wrapper. Ny generering af filnavne til Preview-versioner (`PreviewNumber`). Rettelse af teksten i `CVRLineRendererHelper`s `[AddComponentMenu]`. Kørselsmodulet opgraderes fra 0.0.71 til 0.0.72. |
| Release-WASM.33 | intet | **Hasteopdatering.** Serialiseringens `return` ved null er ændret til `continue`. Før rettelsen blev lister afkortet ved det første null-element, så gemte data gik tabt uden fejlmelding. Buildprocessoren serialiserer nu hver `WasmBehaviour` én gang i en opslagstabel frem for ved hvert mål. Gælder kun CCK-editoren. Kørselsmodulet forbliver på 0.0.72. |
| Release-WASM.34 | intet | Referencer til `AnimationCurve` og `Gradient` bevares ved serialisering af `WasmBehaviour`. Kørselsmodulet opgraderes fra 0.0.72 til 0.0.73. |
| Release-WASM.35 | intet | Filnavnet skifter til `4.0.1`. Buildprocessoren bevarer den oprindelige komponent, indtil referencerne er tilknyttet på ny. Rettelse af feltindekser for UnityEvent. |
| Release-WASM.36 | intet | **Ændring, der bryder kompatibiliteten i kildekoden:** Bevægelsesmedlemmerne på `LocalPlayer` flytter til det nye API `LocalPlayer.CharacterController` (ca. 140 medlemmer). Kørselsmodul 0.0.75. |
| Release-WASM.38 | intet | **Ændring, der bryder kompatibiliteten i kildekoden:** `BufferReaderWriter` opdeles i `BufferReader` / `BufferWriter` med nyt netværksformat. Netværksbudgettet firedobles. Callbacks til kamerarendering. `GetComponent(string)` fjernes. Kørselsmodul 0.0.81. |
| 4.0.2 Preview.1 | 24425111 | CCK 4.0.2 med filnavn, der begynder med `CCK_WASM_`. Bindinger til TMP Dropdown, TMP Input Field og UGUI-typerne `Selectable`/`Slider`/`Toggle`. Gamle værtsfunktioner til `LocalPlayer` fjernet. `CVRContentPlacard`. Skærpet kontrol af fillageret. |
| 4.0.2 Preview.2 | 25082814 | Kun ændringer i CCK. Verdensbuilds kræver ikke længere serialisering med Force Text. Kopiering af lysdata i binære scener. |
| 4.0.2 Preview.3 | 25084587 | **Ændring, der bryder kompatibiliteten: Bindingskoden er skrevet om.** Verdener og props får hver deres sæt bindinger, og alle værtsfunktioner får nye navne. Strenge i UTF-8, referencer med versionsnummer, beregningsbudget, ekstra kontroller og CVR's eget build af Wasmtime-bindingen. Tidligere uploadet indhold skal bygges igen. |
| 4.0.2 Preview.3-Wasm.44 | 25090977 | **Ændring, der bryder kompatibiliteten for props:** `GameObject.AddComponent` bliver forbeholdt verdener. `RenderParams` vender tilbage (kun i verdener). Rettelse af `TriggerScriptEvent` med et objektargument. Kørselsmodul 0.0.86. |
| 4.0.3-Preview.2-WASM | ikke registreret | CCK 4.0.3 uden ændringer i bindingerne. Udtryksposter til ansigtssporing og validering af dem, kontrol af Animator Update Mode, nye Parameter Stream-typer, skærpet fejlhåndtering under WASM-build og omskrivning af fillageret i CCK's egen kopi. Kørselsmodulet forbliver på 0.0.86. |

Alle `Preview.27-WASM.2x`-builds blev udgivet på Steam-grenen `feature_wasm`. De tidligere builds udkom, før testene blev samlet på denne gren. Med `Release-WASM.28` forsvandt præfikset `Preview.N` for første gang fra filnavnet (`CCK_4.0.0_Release-WASM.28.unitypackage`). Navnet markerede dermed ikke længere pakken som en Preview-version, selv om API'erne stadig var under udvikling. Fra Release-WASM.35 indeholder filnavnet `4.0.1`. I 4.0.2-serien vendte Preview-mærkningen tilbage med `CCK_WASM_4.0.2_Preview.N.unitypackage` og derefter `CCK_4.0.2_Preview.3-Wasm.44.unitypackage`. Fra og med Release-WASM.34 udgav udviklerne ingen ændringslogge, så oplysningerne om disse builds kommer udelukkende fra pakkeindholdet. Arkivet indeholder ingen pakke til `Release-WASM.37`.

## Klientbuilds uden ny CCK [#client-builds-without-a-cck]

Disse klientbuilds på `feature_wasm` blev annonceret uden en ny CCK-pakke. Kolonnen CCK angiver den pakke, som det enkelte build skulle bruges sammen med.

| Opslagsdato | Build-id | CCK | Ændring |
| --- | --- | --- | --- |
| 2025-10-08 | 20308432 | Preview.12-WASM.12 | Mere overskuelig log ved opsætning af WasmVM. Eksperimentel indlæsning af moduler fra cachen under Wine og Proton. Hvis en WasmBehaviour ikke kan instansieres, deaktiveres kun den pågældende komponent frem for hele den virtuelle maskine. |
| 2025-10-30 | 20596438 | Preview.12-WASM.13 | Serialisering af arrays, lister, enumtyper og WasmBehaviour-komponenter på samme måde som i Unity. WasmBehaviour-klasser skal nu deklareres som `partial` og kompileres igen. |
| 2025-11-11 | 20735372 | Preview.12-WASM.13 | Rettet fejl, hvor `GetAllPlayers` føjede den lokale spiller til listen. |
| 2025-11-16 | 20813500 | Preview.12-WASM.14 | Hvert kald til `Object.Instantiate` filtrerer nu komponenter og UnityEvent. |
| 2025-11-16 | 20814765 | Preview.12-WASM.15 | Rettet et alvorligt fald i ydeevnen, når scriptkontekstsystemet oprettede wrappere til tusindvis af komponenter. |
| 2025-11-18 | 20839005 | Preview.12-WASM.15 | Objekter, der sendes som metodeparametre, kontrolleres nu for korrekt adgangsområde. |
| 2025-11-19 | 20862983 | Preview.12-WASM.15 | Unity-objekter, der er oprettet under kørsel (med en konstruktør eller `Object.Instantiate`), fjernes sammen med indholdet. Endnu et build samme dag udvidede oprydningen til `.materials` og `.mesh`. |
| 2026-04-10 | 22729983 | Preview.27-WASM.24 | Tilladelser kan tilsidesættes for hvert medlem i bindingerne. Rettede bindinger til `GetComponent` i ejerkonteksten Any. Skrivebeskyttede bindinger til `Transform` og `Camera` er nu tilgængelige i adgangsområdet Any. |
| 2026-05-15 | 23246067 | Release-WASM.30 | Ajour med det seneste nightly-build. |
| 2026-05-25 | 23391138 | Release-WASM.30 | Ajour med det seneste nightly-build samt hurtigere opslag fra objekt til indeks i den virtuelle maskine. |
| 2026-06-19 | 23814647 | Release-WASM.34 | Ajour med den seneste stabile version. |
| 2026-06-30 | 23975742 | Release-WASM.34 | Ajour med den seneste stabile version. |
| 2026-08-07 | 24597916 | 4.0.2 Preview.1 | Synkroniseret med public scripting. |
| 2026-08-29 | 24982377 | 4.0.2 Preview.1 | Bygget med GS2, så spillere på grenen ikke kan slutte sig til spillere på andre grene. |
| 2026-11-02 | 26382578 | 4.0.2 Preview.3-Wasm.44 | Bygget igen med de seneste ændringer fra develop-grenen (GS2). Viser Unitys startskærm. |
| 2026-11-24 | ikke oplyst | 4.0.2 Preview.3-Wasm.44 | Synkroniseret med `public-scripting` til GS2. Indhold bygget før ændringen af bindingskoden i 4.0.2 skal bygges igen. |
| 2026-11-27 | ikke oplyst | 4.0.2 Preview.3-Wasm.44 | Synkroniseret med det seneste nightly-build. Midlertidige WASM-bindinger til Unity 2022 for alt det, der forsvandt ved klientens overgang til Unity 6. |

## Klientbuilds på public-scripting [#public-scripting-client-builds]

Disse klientbuilds på `public-scripting` udkom uden en ny CCK-pakke og uden et udvikleropslag. Hver post beskriver derfor, hvad der konkret er ændret i klientbuildet.

### 2027-01-01 [#2027-01-01]

Build 27823568 bruger samme WASM-API og CCK 4.0.3-Preview.2-WASM. Se [lydrettelserne i 2026.6.1](/releases/2026-6-0#hotfix-202661).

### 2026-12-31 [#2026-12-31]

Build 27800895, som bruges med CCK 4.0.3-Preview.2-WASM. Ingen ændringer i bindingerne. Indholdsfilteret Scripts fjerner nu WASM-scripts fra avatarer og props på de klienter, hvor de filtreres fra. Læsemetoderne til avatarpunkter følger nu en anden spillers Lookalike. Se [4.0.3-builds](./4-0-3.md#game-build-27800895).

### 2026-12-20 [#2026-12-20]

Build 27542724, som bruges med CCK 4.0.3-Preview.2-WASM. Der er ikke længere en binding til `AudioSource.SetSpatializerFloat`, og skrivning til `priority` og `spatialize` er nu forbeholdt verdener. Se [4.0.3-builds](./4-0-3.md#game-build-27542724).

## Kildebemærkninger [#notes]

Afsnit mærket **Udvikleropslag** citerer udviklernes meddelelser fra CVR's kanal til lukket test, sådan som de lød ved udgivelsen af de enkelte builds. Der findes ingen officiel ændringslogfil til CCK med WASM, så opslagene er den eneste kronologiske kilde.

Mærkerne **[verificeret]**, **[ikke offentliggjort]** og **[rettelse]** angiver oplysninger fra gennemgang af de udgivne builds og det aktuelle klientbuild. Hvis der er uoverensstemmelse mellem et opslag og det udgivne build, følger beskrivelsen buildet og gør opmærksom på forskellen. Nøglerne til Steam-grenene er udeladt med vilje. Grennavnene (`WASM`, `NAK`, `feature_wasm`) og build-id'erne er bevaret.

## Relaterede sider [#related]

Siden om [API-konventioner](../api-conventions.md) beskriver API'et efter omlægningerne, [arkitekturen](../architecture.md) gennemgår det nuværende kørselsmiljø, og [scriptvalidatoren](../validator.mdx) giver mulighed for at kontrollere scripts mod den aktuelle API-grænseflade.
