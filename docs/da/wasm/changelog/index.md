---
title: Ændringslog for CCK med WASM
description: Historikken for CVR's CCK med WASM fra første testversion til 4.0.3-Preview.2-WASM, kontrolleret mod de udgivne pakker.
tags: [wasm, changelog, history]
sourceHash: "52a770a7f377"
---

Her finder du alle builds af CVR's CCK med WASM, der er udgivet på grenen til lukket test. Oversigten dækker `Preview.N-WASM.M` og `Release-WASM.M` samt `4.0.2 Preview.N` og `4.0.3` frem til det nyeste build, `4.0.3-Preview.2-WASM`. Omskrivningen af bindingskoden i 4.0.2 Preview.3 bryder kompatibiliteten med tidligere bygget indhold. Læs derfor afsnittet om det build, før du opdaterer.

Hvert build har den ændringslog, udviklerne lagde ud, og Steam-build-id'et, hvis det blev oplyst. Grennøgler til Steam er udeladt, mens grennavne og build-id'er er bevaret. Mærkerne **[verificeret]** og **[ikke offentliggjort]** angiver oplysninger fra en sammenligning af pakkernes indhold med udviklernes chatopslag.

## Versioner

| Side | Dækker |
| --- | --- |
| [Builds af 4.0.3](./4-0-3.md) | 4.0.3-Preview.2-WASM (nyeste) |
| [Builds af 4.0.2](./4-0-2.md) | Preview.1 til Preview.3-Wasm.44 |
| [Builds af 4.0.1](./4-0-1.md) | Release-WASM.35 til Release-WASM.38 |
| [Release-builds af 4.0.0](./4-0-0-release.md) | Release-WASM.28 til Release-WASM.34 |
| [Preview-builds af 4.0.0](./4-0-0-preview.md) | Preview.11.WASM.1 til Preview.27-WASM.27 |

## Overblik

| Version | Build-id | Ændring |
| --- | --- | --- |
| Preview.11.WASM.1 | intet | Første udgivelse. WASM-modulet hentes automatisk, og metoder kan kaldes i WASM via `[ExternallyVisible]`. |
| Preview.11-WASM.2 | intet | Lokal test, rettelse til test i Play Mode og menupunkt til at oprette WasmBehaviour. |
| Preview.11-WASM.3 | intet | Metodekald mellem Interactable og WASM virker nu i begge retninger. |
| Preview.11-WASM.4 | 20022802 | Ændringer fra develop-grenen er indarbejdet, og initialiseringen af `WasmScriptingBridge` er rettet. |
| Preview.11-WASM.5 | 20023329 | Hændelserne `OnBecameVisible/Invisible` er koblet til. LocalPlayer får `GetPosition/GetRotation`. |
| Preview.11-WASM.6 | intet | Verdensbuilds ødelægger ikke længere lyskortdata. Projektbeskrivelse tilføjet, mulig understøttelse af Linux. |
| Preview.12-WASM.8 | intet | Komponenten `CCKWasmProjectDescriptor` følger med. WASM-builds kan nu vise mere detaljeret output. |
| Preview.12-WASM.9 | intet | Bindingerne er genereret igen. |
| Preview.12-WASM.10 | (NAK 20249206) | LocalPlayer får `Get/Set`-egenskaber. Rettelser til kildegeneratoren. |
| Preview.12-WASM.12 | intet | Portalhændelser og bindinger til `CustomRenderTexture`, `Texture2DArray` og `Texture3D`. WasmBehaviour initialiseres uden refleksion. |
| Preview.12-WASM.13 | 20599241 | Rettet serialisering af `List<Object>` og `List<WasmBehaviour>`. |
| Preview.12-WASM.14 | 20599241 | **Tilladelsessystemet indføres.** Undtagelser fra bindinger sendes videre til den virtuelle maskine. Understøttelse af serialisering af structs. |
| Preview.12-WASM.15 | intet | Editorattributter udelades fra WASM-modulet, medmindre præprocessorsymbolet `UNITY_EDITOR_ATTRIBUTES` er defineret. |
| Preview.13-WASM.16 | 20913710 | `WasmBehaviour` med `Instantiate`, `AddComponent` og `GetComponent`. CVR Input-API. FileStorage opretter lagermappen. |
| Preview.13-WASM.17 | 20940079 | Rettelser til VR-input og en nullptr-fejl ved filhåndtering i FileStorage. |
| Preview.13-WASM.18 | 21097861 | Bindinger til `GraphicsBuffer`, `GeometryUtility` og `CVRCamera`. Præprocessorsymboler til scripting efter indholdskontekst. |
| Preview.13-WASM.18.1 | intet | Rettelse af assemblykonflikt i Newtonsoft.Json. |
| Preview.16-WASM.18.1 | intet | Rettelse af upload i Unity 2022-versioner. |
| Preview.16-WASM.19 | intet | `Unity.Mathematics` er tilføjet. Typer fordelt på flere partial-deklarationer kan serialiseres. Scriptkomponenter uden refleksion. |
| Preview.16-WASM.20 | intet | Rettelser til arvekæder til WasmBehaviour og til kald af `Object.Instantiate` uden refleksion. |
| Preview.16-WASM.20.1 | intet | Rettelse af spilhændelser. |
| Preview.16-WASM.20.2 | intet | Rettelse af alle WasmBehaviour-hændelser. |
| Preview.16-WASM.21 | intet | Omlagt serialisering og testrammeværk. Serialisering af UnityEvents på WasmBehaviour-komponenter. |
| Preview.22-WASM.22 | 22346714 | **API'et `WorldPermissions`.** Username og UserId kræver adgang til brugeridentitet. Omlagt håndtering af referencer. Afbrydelse via epoker erstatter Wasmtimes brændstofbudget. |
| Preview.27-WASM.23 | 22724834 | API'er til udelukkelse af kollisionslag for props. |
| Preview.27-WASM.24 | 22727107 | API'et `WasmUtils` til opslag af kontekst. Unity logger undtagelser fra bindinger. |
| Preview.27-WASM.25 | 22791065 | LocalPlayer får `IgnoreCollision`, `SetHeadHiddenCamera` og `Respawn`. WorldSettings-API. Ubrugte stubbe til FileStorage-tilladelser er fjernet. |
| Preview.27-WASM.26 | 22792582 | LocalPlayer får `SetPositionAndRotation` og `SignalDiscontinuity`. Metoder til servertid i Networking. |
| Preview.27-WASM.27 | 22810120 | **Ændring, der bryder kompatibiliteten.** Egenskaber i CVR-API'erne bliver til `Get*()`-metoder. Bindinger til `CVR.Avatar` er aktive. Username kræver ikke længere adgang til brugeridentitet. |
| Release-WASM.28 | intet | **Første CCK med WASM mærket Release.** Alle undtagelser pakkes ind i `ScriptException` med kildefil, linjenummer, et uddrag af den berørte linje og en kaldstak pr. billede. Kørselsmodulet går fra 0.0.65 til 0.0.66. |
| Release-WASM.29 | intet | Rettelse af undtagelseshåndtering i projekter med meget kode. Kørselsmodulet går fra 0.0.66 til 0.0.67. |
| Release-WASM.30 | intet | Rettelse af Unitys matematiktyper. Kørselsmodulet går fra 0.0.67 til 0.0.68. |
| Release-WASM.31 | 23402374 | **Første ændring af API-grænsefladen siden .28.** Bindinger til `JointSpring`, `WheelCollider`, `WheelFrictionCurve`, `WheelHit` og attributten `RequireComponent`. Omlægningen af Unity-hændelser er ændret for egenskaber på målkomponenten Behaviour. Kørselsmodulet går fra 0.0.68 til 0.0.71. |
| Release-WASM.32 | intet | **CCK's basisversion går fra 4.0.0 til 4.0.1.** Serialiseringen håndterer nu Unitys særlige nullværdier korrekt, og referencer får en `.Value`-wrapper. Ny generator til Preview-filnavne (`PreviewNumber`). Rettet etiket for `CVRLineRendererHelper` i `[AddComponentMenu]`. Kørselsmodulet går fra 0.0.71 til 0.0.72. |
| Release-WASM.33 | intet | **Hasterettelse.** Serialiseringen har erstattet `return` med `continue` ved null. Før blev lister afkortet ved første nullværdi, så gemte data gik tabt uden fejlmelding. Buildprocessoren serialiserer nu hver `WasmBehaviour` én gang på forhånd i en opslagstabel, hvor den før gjorde det for hvert mål. Ændringen gælder kun CCK i editoren. Kørselsmodulet bliver på 0.0.72. |
| Release-WASM.34 | intet | Referencer til `AnimationCurve` og `Gradient` bevares ved serialisering af `WasmBehaviour`. Kørselsmodulet går fra 0.0.72 til 0.0.73. |
| Release-WASM.35 | intet | Filnavnet skifter til `4.0.1`. Buildprocessoren bevarer den oprindelige komponent, indtil referencerne er omlagt. Rettelse af feltindeks i UnityEvents. |
| Release-WASM.36 | intet | **Ændring, der bryder kompatibiliteten med kildekoden.** Medlemmer til bevægelse på `LocalPlayer` flyttes til det nye API `LocalPlayer.CharacterController` (omkring 140 medlemmer). Kørselsmodul 0.0.75. |
| Release-WASM.38 | intet | **Ændring, der bryder kompatibiliteten med kildekoden.** `BufferReaderWriter` deles op i `BufferReader` og `BufferWriter` med et nyt netværksformat. Netværksbudgettet firedobles. Tilbagekald ved kamerarendering. `GetComponent(string)` er fjernet. Kørselsmodul 0.0.81. |
| 4.0.2 Preview.1 | 24425111 | CCK 4.0.2 med `CCK_WASM_` i filnavnet. Bindinger til TMP Dropdown og TMP Input Field samt UGUI-typerne `Selectable`, `Slider` og `Toggle`. Gamle værtsfunktioner til `LocalPlayer` er fjernet. `CVRContentPlacard`. Strammere kontrol i FileStorage. |
| 4.0.2 Preview.2 | 25082814 | Kun ændringer i CCK. Verdensbuilds kræver ikke længere Force Text til serialisering. Lysdata kan kopieres i binære scener. |
| 4.0.2 Preview.3 | 25084587 | **Omskrivning af bindingskoden, der bryder kompatibiliteten.** Separate World- og Prop-linkere, nye navne til alle værtsfunktioner, strenge i UTF-8, referencer med versionsnummer, beregningsbudget, kontrolklasser og en Wasmtime-binding bygget af CVR. Tidligere uploadet indhold skal bygges igen. |
| 4.0.2 Preview.3-Wasm.44 | 25090977 | **Ændring, der bryder kompatibiliteten for props.** `GameObject.AddComponent` er nu forbeholdt verdener. `RenderParams` er tilbage, kun for verdener. `TriggerScriptEvent` med objektargument er rettet. Kørselsmodul 0.0.86. |
| 4.0.3-Preview.2-WASM | ikke registreret | CCK 4.0.3 med uændrede bindinger. Udtryksposter og validering af ansigtssporing, kontrol af Animator Update Mode, nye Parameter Stream-typer og strengere fejlhåndtering under WASM-builds. FileStorage er kun omskrevet i CCK. Kørselsmodulet bliver på 0.0.86. |

Alle builds med navnet `Preview.27-WASM.2x` kom på Steam-grenen `feature_wasm`. Tidligere builds udkom, før testene blev samlet på den gren. `Release-WASM.28` var det første build uden præfikset `Preview.N` i filnavnet (`CCK_4.0.0_Release-WASM.28.unitypackage`). Dermed forsvandt Preview-mærkningen, selv om API'erne stadig var under udvikling. Fra Release-WASM.35 står der `4.0.1` i filnavnet. Med 4.0.2 kom Preview-mærkningen tilbage, først som `CCK_WASM_4.0.2_Preview.N.unitypackage` og derefter som `CCK_4.0.2_Preview.3-Wasm.44.unitypackage`. Fra Release-WASM.34 lagde udviklerne ikke flere ændringslogge ud, så oplysningerne om de builds kommer udelukkende fra pakkernes indhold. Arkivet har ingen `Release-WASM.37`-pakke.

## Klientbuilds uden en ny CCK

Disse klientbuilds på `feature_wasm` blev annonceret uden en ny CCK-pakke. Kolonnen CCK viser den pakke, hvert build var beregnet til.

| Opslået | Build-id | CCK | Ændring |
| --- | --- | --- | --- |
| 2025-10-08 | 20308432 | Preview.12-WASM.12 | Tydeligere logning under opsætning af WasmVM. Forsøg med at indlæse moduler fra cachen under Wine og Proton. Hvis en WasmBehaviour ikke kan instansieres, deaktiveres kun den komponent. Resten af den virtuelle maskine kan fortsætte. |
| 2025-10-30 | 20596438 | Preview.12-WASM.13 | Arrays, lister, enumtyper og WasmBehaviour-komponenter serialiseres som i Unity. WasmBehaviour-klasser skal nu være `partial` og kompileres igen. |
| 2025-11-11 | 20735372 | Preview.12-WASM.13 | Rettet en fejl, hvor `GetAllPlayers` fejlagtigt tilføjede den lokale spiller. |
| 2025-11-16 | 20813500 | Preview.12-WASM.14 | Hvert kald til `Object.Instantiate` filtrerer nu komponenter og UnityEvents. |
| 2025-11-16 | 20814765 | Preview.12-WASM.15 | Rettet en alvorlig forsinkelse, når scriptkontekstsystemet oprettede wrappere til tusindvis af komponenter. |
| 2025-11-18 | 20839005 | Preview.12-WASM.15 | Objekter, der sendes som parametre til metoder, kontrolleres nu for korrekt adgangsområde. |
| 2025-11-19 | 20862983 | Preview.12-WASM.15 | Unity-objekter oprettet under kørsel med en konstruktør eller `Object.Instantiate` fjernes sammen med indholdet. Et andet build samme dag tilføjede `.materials` og `.mesh` til oprydningen. |
| 2026-04-10 | 22729983 | Preview.27-WASM.24 | Tilladelser til bindinger kan tilsidesættes pr. medlem. Rettet `GetComponent`-bindinger i ejerkonteksten Any. Skrivebeskyttede bindinger til `Transform` og `Camera` åbnet for adgangsområdet Any. |
| 2026-05-15 | 23246067 | Release-WASM.30 | Synkroniseret med det nyeste nightly-build. |
| 2026-05-25 | 23391138 | Release-WASM.30 | Synkroniseret med det nyeste nightly-build. Hurtigere opslag af et objekts indeks i den virtuelle maskine. |
| 2026-06-19 | 23814647 | Release-WASM.34 | Synkroniseret med det nyeste stabile build. |
| 2026-06-30 | 23975742 | Release-WASM.34 | Synkroniseret med det nyeste stabile build. |
| 2026-08-07 | 24597916 | 4.0.2 Preview.1 | Synkroniseret med den offentlige scriptinggren. |
| 2026-08-29 | 24982377 | 4.0.2 Preview.1 | Bygget med GS2, så du ikke kan slutte dig til spillere på andre grene. |
| 2026-11-02 | 26382578 | 4.0.2 Preview.3-Wasm.44 | Bygget igen med de seneste ændringer fra develop (GS2). Viser Unitys startskærm. |
| 2026-11-24 | ikke oplyst | 4.0.2 Preview.3-Wasm.44 | Synkroniseret med `public-scripting` til GS2. Indhold fra før ændringen af bindingskoden i 4.0.2 skal bygges igen. |
| 2026-11-27 | ikke oplyst | 4.0.2 Preview.3-Wasm.44 | Synkroniseret med det nyeste nightly-build. Midlertidige Unity 2022-bindinger til WASM dækker det, der blev fjernet, da klienten skiftede til Unity 6. |

## Bemærkninger

Afsnit mærket **Udvikleropslag** gengiver udviklernes meddelelser fra CVR's kanal til lukket test, sådan som de lød ved udgivelsen. Der findes ingen officiel ændringslogfil til CCK med WASM, så opslagene er den eneste kronologiske kilde.

Mærkerne **[verificeret]**, **[ikke offentliggjort]** og **[rettelse]** angiver oplysninger fra en gennemgang af de udgivne builds og det aktuelle spilbuild. Hvis et opslag afviger fra pakkens indhold, følger beskrivelsen pakken og gør opmærksom på forskellen. Grennøgler til Steam er udeladt. Grennavne (`WASM`, `NAK`, `feature_wasm`) og build-id'er er bevaret.

## Relateret

[API-konventioner](../api-conventions.md) beskriver de nuværende konventioner efter omlægningerne. [Arkitektur](../architecture.md) viser, hvordan kørselsmiljøet er indrettet i dag. Med [validatoren](../validator.mdx) kan du tjekke et script mod det aktuelle øjebliksbillede af bindingerne.
