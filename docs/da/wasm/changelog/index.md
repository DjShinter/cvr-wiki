---
title: Ændringslog for CCK med WASM
description: Den fulde historik for CVR's CCK med WASM fra den første testversion til 4.0.3-Preview.2-WASM, sammenholdt med de udgivne pakker.
tags: [wasm, changelog, history]
sourceHash: "52a770a7f377"
---

Ændringsloggen dækker alle builds af CVR's CCK med WASM, der er udgivet på grenen til lukket test, fra `Preview.N-WASM.M` og `Release-WASM.M` over `4.0.2 Preview.N` og `4.0.3` til det seneste build, `4.0.3-Preview.2-WASM`. Da den nye bindingskode i 4.0.2 Preview.3 bryder kompatibiliteten med indhold bygget med tidligere versioner, bør du læse beskrivelsen af det build, inden du opdaterer.

Hvert opslag gengiver udviklernes ændringslog og angiver build-id'et fra Steam, hvis det foreligger. Grennavne og build-id'er er medtaget, mens Steam-grenenes nøgler er udeladt. Mærkerne **[verificeret]** og **[ikke offentliggjort]** bruges om oplysninger, der stammer fra en sammenligning af pakkernes indhold med udviklernes opslag i chatten.

## Versionsoversigt [#versions]

| Side | Builds |
| --- | --- |
| [CCK-builds i 4.0.3-serien](./4-0-3.md) | 4.0.3-Preview.2-WASM (seneste build) |
| [CCK-builds i 4.0.2-serien](./4-0-2.md) | Preview.1 til Preview.3-Wasm.44 |
| [CCK-builds i 4.0.1-serien](./4-0-1.md) | Release-WASM.35 til Release-WASM.38 |
| [Release-builds i 4.0.0-serien](./4-0-0-release.md) | Release-WASM.28 til Release-WASM.34 |
| [Preview-builds i 4.0.0-serien](./4-0-0-preview.md) | Preview.11.WASM.1 til Preview.27-WASM.27 |

## Hovedændringer pr. build [#at-a-glance]

| Version | Build-id | Hovedændringer |
| --- | --- | --- |
| Preview.11.WASM.1 | intet | I den første udgivelse hentes WASM-modulet automatisk, og attributten `[ExternallyVisible]` gør det muligt at kalde metoder i WASM. |
| Preview.11-WASM.2 | intet | Buildet understøtter lokal test, retter test i Play Mode og tilføjer et menupunkt til oprettelse af en WasmBehaviour. |
| Preview.11-WASM.3 | intet | Rettelsen får metodekald mellem Interactable og WASM til at fungere i begge retninger. |
| Preview.11-WASM.4 | 20022802 | Buildet indarbejder ændringerne fra develop-grenen og retter initialiseringen af `WasmScriptingBridge`. |
| Preview.11-WASM.5 | 20023329 | Buildet kobler hændelserne `OnBecameVisible/Invisible` til og tilføjer `GetPosition/GetRotation` på LocalPlayer. |
| Preview.11-WASM.6 | intet | En rettelse forhindrer verdensbuilds i at beskadige lyskortdata. Buildet tilføjer en projektbeskrivelse og understøtter muligvis Linux. |
| Preview.12-WASM.8 | intet | Buildet leverer komponenten `CCKWasmProjectDescriptor` og en indstilling, der slår mere detaljeret output til for WASM-builds. |
| Preview.12-WASM.9 | intet | Buildet indeholder nygenererede bindinger. |
| Preview.12-WASM.10 | (NAK 20249206) | LocalPlayer får egenskaber med `Get/Set`, og fejl i kildegeneratoren er rettet. |
| Preview.12-WASM.12 | intet | Buildet tilføjer portalhændelser og bindinger til `CustomRenderTexture`, `Texture2DArray` og `Texture3D`. WasmBehaviour kan nu initialiseres uden refleksion. |
| Preview.12-WASM.13 | 20599241 | Serialiseringen af `List<Object>` og `List<WasmBehaviour>` fungerer nu korrekt. |
| Preview.12-WASM.14 | 20599241 | **Nyt tilladelsessystem.** Undtagelser fra bindinger når nu frem til den virtuelle maskine, og serialiseringen understøtter structs. |
| Preview.12-WASM.15 | intet | WASM-modulet indeholder kun editorattributter, hvis præprocessorsymbolet `UNITY_EDITOR_ATTRIBUTES` er defineret. |
| Preview.13-WASM.16 | 20913710 | `WasmBehaviour` får metoderne `Instantiate`, `AddComponent` og `GetComponent`. Buildet tilføjer API'et CVR Input, og fillageret opretter nu selv sin mappe. |
| Preview.13-WASM.17 | 20940079 | Buildet retter fejl i VR-input og en nullptr-fejl ved filhåndtering i fillageret. |
| Preview.13-WASM.18 | 21097861 | Nye bindinger dækker `GraphicsBuffer`, `GeometryUtility` og `CVRCamera`, og scripts får præprocessorsymboler for indholdskonteksten. |
| Preview.13-WASM.18.1 | intet | Buildet retter en konflikt mellem assemblies i Newtonsoft.Json. |
| Preview.16-WASM.18.1 | intet | En fejl ved upload fra Unity 2022 er rettet. |
| Preview.16-WASM.19 | intet | Buildet tilføjer `Unity.Mathematics` og kan serialisere typer, der er fordelt på flere partial-deklarationer. Scriptkomponenter kan køre uden refleksion. |
| Preview.16-WASM.20 | intet | Buildet retter fejl i arvekæder til WasmBehaviour og ved kald af `Object.Instantiate` uden refleksion. |
| Preview.16-WASM.20.1 | intet | Buildet retter fejl i spilhændelser. |
| Preview.16-WASM.20.2 | intet | Rettelsen omfatter alle WasmBehaviour-hændelser. |
| Preview.16-WASM.21 | intet | Buildet lægger serialiseringen om, tilføjer et testrammeværk og kan serialisere Unity-hændelser på WasmBehaviour-komponenter. |
| Preview.22-WASM.22 | 22346714 | **Nyt API til verdenstilladelser, `WorldPermissions`.** Username og UserId kræver nu adgang til brugeridentitet. Håndteringen af referencer er lagt om, og afbrydelse via epoker afløser Wasmtimes brændstofbudget. |
| Preview.27-WASM.23 | 22724834 | Props får API'er til at udelukke kollisionslag. |
| Preview.27-WASM.24 | 22727107 | Med `WasmUtils` kan scripts slå kontekst op, og Unity skriver nu undtagelser fra bindinger til loggen. |
| Preview.27-WASM.25 | 22791065 | LocalPlayer får `IgnoreCollision`, `SetHeadHiddenCamera` og `Respawn`. Buildet tilføjer WorldSettings-API'et og fjerner ubrugte stubbe til fillagerets tilladelser. |
| Preview.27-WASM.26 | 22792582 | LocalPlayer får `SetPositionAndRotation` og `SignalDiscontinuity`, mens Networking får metoder til at hente servertiden. |
| Preview.27-WASM.27 | 22810120 | **Ændringen bryder kompatibiliteten.** CVR-API'ernes egenskaber afløses af `Get*()`-metoder, bindingerne til `CVR.Avatar` kan nu bruges, og Username kræver ikke længere tilladelse til at læse brugerens identitet. |
| Release-WASM.28 | intet | **Første udgivelse af CCK med WASM mærket Release.** Kørselsmiljøet pakker alle undtagelser ind i `ScriptException` med kildefil, linjenummer, et uddrag af den berørte linje og en kaldstak pr. billede. Kørselsmodulet opdateres fra 0.0.65 til 0.0.66. |
| Release-WASM.29 | intet | Buildet retter en fejl i håndteringen af undtagelser i projekter med meget kode. Kørselsmodulet opdateres fra 0.0.66 til 0.0.67. |
| Release-WASM.30 | intet | Buildet retter fejl i Unitys matematiktyper og opdaterer kørselsmodulet fra 0.0.67 til 0.0.68. |
| Release-WASM.31 | 23402374 | **Første ændring i det tilgængelige API siden Release-WASM.28.** Buildet tilføjer bindinger til `JointSpring`, `WheelCollider`, `WheelFrictionCurve`, `WheelHit` og attributten `RequireComponent`. Det ændrer også, hvordan Unity-hændelser til egenskaber på målkomponenten Behaviour lægges om. Kørselsmodulet opdateres fra 0.0.68 til 0.0.71. |
| Release-WASM.32 | intet | **CCK går fra basisversion 4.0.0 til 4.0.1.** Den nye serialiseringskode håndterer Unitys særlige nullværdier korrekt og indkapsler referencer i en `.Value`-wrapper. En ny funktion danner Preview-filnavne ud fra `PreviewNumber`, og etiketten for `CVRLineRendererHelper` i `[AddComponentMenu]` er rettet. Kørselsmodulet opdateres fra 0.0.71 til 0.0.72. |
| Release-WASM.33 | intet | **Hasterettelse.** I serialiseringskoden er `return` ved nullværdier erstattet af `continue`. Når en liste indeholdt en nullværdi, blev listen afkortet på det sted, så gemte data gik tabt uden fejlmelding. Buildprocessoren serialiserer nu hver `WasmBehaviour` én gang på forhånd i en opslagstabel, hvor den før serialiserede den for hvert mål. Rettelsen gælder kun CCK i editoren, og kørselsmodulet beholder version 0.0.72. |
| Release-WASM.34 | intet | Referencer til `AnimationCurve` og `Gradient` går ikke længere tabt ved serialisering af `WasmBehaviour`. Kørselsmodulet opdateres fra 0.0.72 til 0.0.73. |
| Release-WASM.35 | intet | Pakken får `4.0.1` i filnavnet, og buildprocessoren beholder den oprindelige komponent, indtil referencerne er lagt om. Unity-hændelser bruger nu det korrekte feltindeks. |
| Release-WASM.36 | intet | **Ændringen kræver tilpasning af kildekoden.** Omkring 140 medlemmer til bevægelse flytter fra `LocalPlayer` til det nye API `LocalPlayer.CharacterController`. Buildet leveres med kørselsmodul 0.0.75. |
| Release-WASM.38 | intet | **Ændringen kræver tilpasning af kildekoden.** `BufferReaderWriter` deles op i `BufferReader` og `BufferWriter`, som bruger et nyt netværksformat. Netværksbudgettet firedobles, kameraer får callbacks til rendering, og `GetComponent(string)` fjernes. Buildet leveres med kørselsmodul 0.0.81. |
| 4.0.2 Preview.1 | 24425111 | Filnavnet til CCK 4.0.2 begynder med `CCK_WASM_`. Buildet binder TMP Dropdown, TMP Input Field og UGUI-typerne `Selectable`, `Slider` og `Toggle`, fjerner gamle værtsfunktioner til `LocalPlayer`, tilføjer `CVRContentPlacard` og skærper kontrollen af fillageret. |
| 4.0.2 Preview.2 | 25082814 | Ændringerne i pakken gælder kun CCK. Verdensbuilds kræver ikke længere Force Text til serialisering og kan nu også kopiere lysdata i binære scener. |
| 4.0.2 Preview.3 | 25084587 | **Den nye bindingskode bryder kompatibiliteten.** Verdener og props får hver deres linker, alle værtsfunktioner får nye navne, og strenge overføres i UTF-8. Buildet indfører referencer med versionsnummer, et nyt beregningsbudget, kontrolklasser og CVR's eget build af Wasmtime-bindingen. Tidligere uploadet indhold skal bygges igen. |
| 4.0.2 Preview.3-Wasm.44 | 25090977 | **Ændringen bryder kompatibiliteten for props.** `GameObject.AddComponent` er nu forbeholdt verdener, som også får bindingen til `RenderParams` tilbage. Kald til `TriggerScriptEvent` med et objektargument fungerer nu. Buildet leveres med kørselsmodul 0.0.86. |
| 4.0.3-Preview.2-WASM | ikke registreret | Bindingerne er uændrede i CCK 4.0.3. Ansigtssporing får udtryksposter og ny validering, CCK kontrollerer Animator Update Mode, Parameter Stream får nye typer, og WASM-buildtrinnet håndterer fejl mere konsekvent. Omskrivningen af fillageret gælder kun kopien i CCK, og kørselsmodulet beholder version 0.0.86. |

Samtlige `Preview.27-WASM.2x`-builds udkom på Steam-grenen `feature_wasm`, mens tidligere builds udkom, før testene blev samlet på den gren. Med `Release-WASM.28` forsvandt præfikset `Preview.N` for første gang fra filnavnet (`CCK_4.0.0_Release-WASM.28.unitypackage`), selv om udviklerne stadig arbejdede på udformningen af API'erne. Fra Release-WASM.35 indeholder filnavnet `4.0.1`. Preview-mærkningen vendte tilbage i 4.0.2, først med `CCK_WASM_4.0.2_Preview.N.unitypackage` og senere med `CCK_4.0.2_Preview.3-Wasm.44.unitypackage`. Da udviklerne ikke udgav ændringslogge fra og med Release-WASM.34, bygger beskrivelserne af de efterfølgende versioner udelukkende på de udgivne pakker. Der ligger ingen pakke til `Release-WASM.37` i arkivet.

## Klientbuilds uden en ny CCK-pakke [#client-builds-without-a-cck]

Udviklerne annoncerede disse klientbuilds på `feature_wasm` uden at udgive en ny CCK-pakke. Kolonnen CCK angiver, hvilken pakke der hører til det enkelte klientbuild.

| Dato for opslag | Build-id | CCK | Ændringer |
| --- | --- | --- | --- |
| 2025-10-08 | 20308432 | Preview.12-WASM.12 | WasmVM skriver mere overskuelige beskeder til loggen under opsætning og kan som forsøg indlæse moduler fra cachen under Wine og Proton. Hvis en WasmBehaviour ikke kan instansieres, deaktiverer klienten kun den berørte komponent, så resten af den virtuelle maskine kan fortsætte. |
| 2025-10-30 | 20596438 | Preview.12-WASM.13 | Klienten serialiserer arrays, lister, enumtyper og WasmBehaviour-komponenter på samme måde som Unity. WasmBehaviour-klasser skal nu deklareres som `partial` og kompileres igen. |
| 2025-11-11 | 20735372 | Preview.12-WASM.13 | En rettelse forhindrer `GetAllPlayers` i fejlagtigt at føje den lokale spiller til listen. |
| 2025-11-16 | 20813500 | Preview.12-WASM.14 | Klienten filtrerer nu komponenter og Unity-hændelser ved hvert kald til `Object.Instantiate`. |
| 2025-11-16 | 20814765 | Preview.12-WASM.15 | Buildet retter en væsentlig forringelse af ydeevnen, når scriptkontekstsystemet lagde wrappere om tusindvis af komponenter. |
| 2025-11-18 | 20839005 | Preview.12-WASM.15 | Klienten kontrollerer nu adgangsområdet for objekter, der sendes som argumenter til metoder. |
| 2025-11-19 | 20862983 | Preview.12-WASM.15 | Når klienten fjerner indholdet, fjerner den også Unity-objekter oprettet under kørsel med en konstruktør eller `Object.Instantiate`. Et senere build samme dag lod oprydningen omfatte `.materials` og `.mesh`. |
| 2026-04-10 | 22729983 | Preview.27-WASM.24 | Tilladelser kan tilsidesættes for de enkelte medlemmer i en binding. Buildet retter bindingerne til `GetComponent` i ejerkonteksten Any og åbner for skrivebeskyttede bindinger til `Transform` og `Camera` i adgangsområdet Any. |
| 2026-05-15 | 23246067 | Release-WASM.30 | Buildet følger det seneste nightly-build. |
| 2026-05-25 | 23391138 | Release-WASM.30 | Buildet følger det seneste nightly-build og slår hurtigere objekters indeks op i den virtuelle maskine. |
| 2026-06-19 | 23814647 | Release-WASM.34 | Buildet følger den seneste stabile udgave. |
| 2026-06-30 | 23975742 | Release-WASM.34 | Buildet er ajour med den seneste stabile udgave. |
| 2026-08-07 | 24597916 | 4.0.2 Preview.1 | Buildet er synkroniseret med public-scripting. |
| 2026-08-29 | 24982377 | 4.0.2 Preview.1 | Da klienten er bygget med GS2, kan den ikke slutte sig til spillere på andre grene. |
| 2026-11-02 | 26382578 | 4.0.2 Preview.3-Wasm.44 | Klienten er bygget igen med de seneste ændringer fra develop-grenen (GS2) og viser Unitys startskærm. |
| 2026-11-24 | ikke oplyst | 4.0.2 Preview.3-Wasm.44 | Buildet er synkroniseret med `public-scripting` til GS2. Indhold bygget før omskrivningen af bindingskoden i 4.0.2 skal bygges igen. |
| 2026-11-27 | ikke oplyst | 4.0.2 Preview.3-Wasm.44 | Buildet følger det seneste nightly-build og har midlertidige Unity 2022-bindinger til de WASM-kald, der forsvandt, da klienten gik over til Unity 6. |

## Kildebemærkninger [#notes]

Afsnit med mærket **Udvikleropslag** gengiver meddelelserne fra CVR's kanal til lukket test, sådan som de lød ved udgivelsen af hvert build. Opslagene er den eneste kronologiske kilde, da der ikke findes en officiel ændringslogfil til CCK med WASM.

Mærkerne **[verificeret]**, **[ikke offentliggjort]** og **[rettelse]** bruges om oplysninger fra en gennemgang af de udgivne pakker og det aktuelle klientbuild. Hvis et udvikleropslag ikke stemmer overens med den udgivne pakke, følger beskrivelsen pakkens indhold og gør opmærksom på afvigelsen. Steam-grenenes nøgler er udeladt med vilje, mens grennavnene (`WASM`, `NAK`, `feature_wasm`) og build-id'erne er bevaret.

## Relaterede sider [#related]

Siden om [API-konventioner](../api-conventions.md) beskriver API'et, som det ser ud efter omlægningerne, og siden om [arkitektur](../architecture.md) gennemgår det nuværende kørselsmiljø. I [scriptvalidatoren](../validator.mdx) kan du kontrollere et script mod det aktuelle sæt registrerede bindinger.
