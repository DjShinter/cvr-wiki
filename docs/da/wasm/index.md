---
title: WASM-scriptudvikling
description: ChilloutVR afvikler C#-scripts som WebAssembly i en sandbox med Wasmtime. Afsnittet dækker arkitektur, scriptudvikling og tilladelser og indeholder API-reference og eksempler.
tags: [wasm, scripting]
source: "WasmScripting (Assembly-CSharp.dll)"
sourceHash: "8b7df6cdf4ed"
---

CVR bruger det indbyggede Wasmtime-kørselsmiljø til at afvikle dine C#-scripts som WebAssembly-moduler. CCK kompilerer scripts med NativeAOT-værktøjskæden fra prøveversionen af .NET 10 og med WASI SDK 25, hvorefter klienten indlæser ét modul pr. rodobjekt, altså ét for hver verden, prop eller avatar. Verdensscripts har adgang til hele API'et, mens scripts på props og avatarer kun har adgang til den del, der hverken omfatter oprettelse af objekter, globale indstillinger eller verdenstjenester.

Afsnittet beskriver CCK 4.0.3-Preview.2-WASM (WASM-modul 0.0.86) og klientbuildet public-scripting 2026-12-08 (build 27217775), den stabile udgave 2026.4.0 med scripting.

> WASM-indhold kører allerede på public-scripting, som følger den stabile udgivelse, og på public-nightly. Den udgave af CCK, der kan bygge indholdet, er dog stadig i lukket test. Efter planen skal WASM erstatte Lua som grundlag for scriptudvikling i CVR, og både API'et og værktøjskæden ændrer sig stadig fra én CCK-udgivelse til den næste.

## Scripts til verdener, props og avatarer [#world-prop-and-avatar-scripts]

| | Verden | Prop | Avatar |
| --- | --- | --- | --- |
| Værtens linker | Verdenslinker | Proplinker | Proplinker |
| Beregningsbudget pr. kald | 10 til 200 ms | 2 til 50 ms | 2 til 50 ms |
| Oprettelse af objekter (`Instantiate`, `AddComponent`, `new GameObject`, `new Material`, `new Mesh`, `new RenderTexture` og de fleste overbelastninger af `new Texture2D`) | Ja | Nej | Nej |
| Globale indstillinger for rendering, fysik, tid og kvalitet | Ja | Nej | Nej |
| `Input`, compute-shadere, `Graphics` (bortset fra én overbelastning af `DrawMeshInstanced`) | Ja | Nej | Nej |
| `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | Ja | Nej | Nej |
| API'er til Player, Prop, Portal, Networking og LocalPlayer | Ja | Ja | Kun medlemmer uden adgangskontrol (læsemetoderne og `Networking`) |
| Unity-medlemmer med adgangskontrol (næsten alle, herunder `transform.position`) | Ja | Ja, når adgangskontrollen tillader det valgte mål | Nej, kaldet kaster en undtagelse |
| Ejerkontekst | `Any` | `Self` hos spilleren, der spawnede proppen, og `Other` hos de øvrige spillere | `None` i dette build |

Et script på en prop eller avatar kan kompileres og indlæses med et kald, der er forbeholdt verdener, men kaldet har ingen virkning. I det nuværende klientbuild gælder der en strengere regel for avatarscripts, hvor ethvert kald til et medlem med adgangskontrol kaster en undtagelse. Det omfatter alle Unity-medlemmer undtagen `Debug.Log*`, `Object.ToString` og `Object.GetHashCode`. Et avatarscript har adgang til omkring 137 bundne medlemmer, som hovedsagelig er CVR-læsemetoder. Reglerne er beskrevet under [Arkitektur](architecture.md) og [Tilladelser](permissions.md).

Hvis du skriver et propscript, så læs først [Vejledning til propscripts](/wasm/prop-scripting/). Den gennemgår, hvordan scriptet kan sigte og foretage raycasts fra spillerens synspunkt og registrere klik. Den viser også, hvilke kald et propscript kan bruge, og hvilke kald der hverken har nogen virkning eller melder fejl.

## Kontrol af API-kald [#before-you-write-code]

Selv om et Unity-medlem mangler en binding eller kun er tilgængeligt for verdener, kan buildet gennemføres. Kaldet kan under kørsel returnere `0`, `false`, en nulvektor eller en reference, der ser gyldig ud, fordi den ikke er `null`, men som fejler ved første brug. Ingen af disse tilfælde udløser en fejlmeddelelse i loggen. Slå derfor hvert medlem op i [typereferencen](/wasm/api/types/) eller [bindingskataloget](/wasm/api/bindings-surface/), før du bruger det, og læs siden for den indholdstype, du arbejder med, da Unitys API kan opføre sig anderledes her. Tabellen gennemgår de forhold, som brugere og AI-assistenter oftest misforstår.

| Spørgsmål | Svar i det nuværende klientbuild |
| --- | --- |
| Kan en prop læse input fra mus og tastatur? | Verdener er den eneste indholdstype med adgang til `UnityEngine.Input`, så brug `CVR.CVRInput` på en prop. I skrivebordstilstand svarer venstre museknap til `InteractRight`, mens højre museknap svarer til `GripRight`. Se [CVR-input](/wasm/api/cvr-input/). |
| Udløser spillet `OnMouseDown` og de øvrige `OnMouse*`-hændelser? | Spillet udløser ingen af dem, uanset indholdstypen. Se [Hændelser](/wasm/events/). |
| Kan en prop foretage raycasts? | Props kan bruge alle `Physics`-forespørgsler, herunder overbelastningerne med `Ray` og `QueryTriggerInteraction`. Det er kun ændring af `Physics.gravity`, der er forbeholdt verdener. |
| Hvilket punkt kan en prop sigte fra? | Brug den skrivebeskyttede `Camera.main`, eller fald tilbage på `LocalPlayer.PlayerObject.GetViewPoint()`, hvis kameraet ikke er tilgængeligt. |
| Hvilke klienter kører inputkoden? | Scriptet kører på alle klienter, så behandl kun input, hvis `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`. Betingelsen gælder kun på klienten hos den spiller, der spawnede proppen. |
| Kan en prop oprette objekter og tilføje komponenter? | På props er `Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()` og teksturkonstruktørerne stubbe. Byg derfor objekterne og komponenterne ind i proppen på forhånd, så scriptet kan slå dem til og fra. Propscripts kan dog oprette små værdiobjekter med f.eks. `new MaterialPropertyBlock()` og `new Keyframe(...)`. Spillets kompatibilitetsimporter til Unity 2022 binder også `new PhysicMaterial()` og overbelastningen af `new Texture2D(...)` med otte argumenter for props. |
| Hvilke medlemmer kan et avatarscript kalde? | Avatarscripts har kun adgang til medlemmer uden adgangskontrol, dvs. CVR-læsemetoderne (`Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal` og læsemetoderne i `CharacterController`), `Networking`, `WasmUtils.GetOwnerContext` og `Debug.Log*`. Alle øvrige kald, også til `transform.position` og `SetActive`, kaster `WasmAccessDeniedException` i det nuværende klientbuild. `GetOwnerContext()` returnerer `None`, og beskeder fra scriptkopien hos spilleren, der bruger avataren, når aldrig frem til andre klienter. Læg derfor kode til synlige ændringer eller netværkskommunikation i en prop, der er fastgjort til avataren. Se [Skift tilbehør](/wasm/examples/avatar/accessory-toggle/). |
| Virker `Rigidbody.velocity` i spillet? | Ja, i verdener og på props. Spillet registrerer kompatibilitetsimporter til Unity 2022 i begge linkere, så kald med navnene fra CCK-modulet går videre til medlemmerne i Unity 6. Med `velocity` kan scripts læse og skrive `linearVelocity`, mens `drag` og `angularDrag` svarer til `linearDamping` og `angularDamping`. `Object.GetInstanceID`, `TMP_Text.enableWordWrapping`, `PhysicMaterial` og ca. 60 andre medlemmer virker på samme måde. Både skrivemetoderne og `GetInstanceID` kræver, at målobjektet hører til scriptets eget indhold. På avatarer kaster kaldene en undtagelse ligesom alle andre kald med adgangskontrol. Se [API'er uden bindinger](/wasm/api/not-exposed/#unity-2022-names). |
| Kan et script styre komponenten CVR Wheel Hub Controller? | Et WASM-script kan ikke styre CCK's køretøjskomponenter direkte, da de ikke har nogen WASM-bindinger. Brug en Animator til at styre deres input, aflæs hastigheden via komponenten CVR Parameter Stream, eller styr selv `WheelCollider`. Se [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller/#from-a-wasm-script). |
| Kan et verdensscript gemme filer? | Verdensscripts kan bruge `FileStorage`, når brugeren har givet `FileStorageApiAllowed`. I det nuværende klientbuild kræver oprettelse af filer også `FileStorageReadRawFiles`. Problemet viser sig ikke i editorens testtilstand, fordi den bruger en nyere udgave af lagerkoden. Se [Fillager](/wasm/file-storage/#differences-in-the-current-game-build). |
| Modtager spillere, der kommer ind senere, tidligere netværksbeskeder? | Spillet sender ingen tidligere netværksbeskeder til nye spillere. Bed derfor ejeren om den aktuelle tilstand i `Start`. Se [Netværk](/wasm/networking/). |

## Markdown-udgaver af siderne [#reading-these-pages-as-plain-text]

Hent en sides Markdown-udgave ved at føje `.md` til adressen, som i https://cvr.wiki/wasm/events.md eller https://cvr.wiki/wasm/prop-scripting.md. Den almindelige adresse leverer samme udgave, hvis anmodningen indeholder `Accept: text/markdown`. På https://cvr.wiki/llms.txt står alle siderne, og https://cvr.wiki/wasm/llms-full.txt og https://cvr.wiki/wasm/api/llms-full.txt samler hvert sit afsnit i én fil. Filerne kan bruges, hvis dit værktøj kun viser et resumé af den formaterede side eller udelader kodeblokkene.

## Oversigt over afsnittet [#how-this-section-is-organized]

### Introduktion [#start-here]

Følg [Introduktionsvejledningen](/wasm/quickstart/) for at få et »Hello, world!«-script til at køre på fem minutter. Vil du bruge et AI-værktøj som hjælp, så læs [Scriptudvikling med AI](/wasm/ai-assisted-authoring/) og brug [Promptgeneratoren](/wasm/prompt-builder/).

### Begreber [#concepts]

| Side | Indhold |
| --- | --- |
| [API-konventioner](/wasm/api-conventions/) | Metodebaserede API-kald, navnerum og regler for navngivning. |
| [Arkitektur](/wasm/architecture/) | Integrationen af Wasmtime, verdenslinkeren, proplinkeren og en separat Store for hvert rodobjekt. |
| [Kørselsforløb](/wasm/runtime-lifecycle/) | Forløbet fra indlæsning og instansiering til fordeling af hændelser og oprydning. |
| [WASM-scriptudvikling](/wasm/authoring/) | Underklasser af `WasmBehaviour`, registrering af hændelser og brug af `CCKWasmProjectDescriptor`. |
| [Hændelser](/wasm/events/) | Hændelser fra Unity, fysiksystemet og spillet. |
| [Tilladelser](/wasm/permissions/) | Fordelingen mellem linkerne og kontrollen af ejer og adgangsområde. |
| [Verdenstilladelser](/wasm/world-permissions/) | Adgang til identitet, fillager og HTTP-domæner, som brugeren skal godkende. |
| [Serialisering](/wasm/serialization/) | Brug af `[WasmSerialized]` og `[NonWasmSerialized]` samt standardværdier. |
| [Grænser](/wasm/limits/) | Beregningsbudgetter, kontrolklasser og kvoter for WASM-scripts. |
| [Omlægning af Unity-hændelser](/wasm/unity-events-rewiring/) | Overførsel af `Button.onClick` til scriptet. |

Ved fejl kan du slå op i [Fejlfinding](/wasm/troubleshooting/) og [Kompileringsfejl og fejlfinding](/wasm/errors-and-debugging/) eller bruge [Validatoren](/wasm/validator/). Hvis du er vant til at udvikle til VRChat, kan du læse [Fra UdonSharp til WASM](/wasm/udonsharp-mapping/).

### Build [#build]

[Buildforløb](/wasm/build-pipeline/) beskriver, hvordan CCK genererer `WasmModule.csproj`, kører `dotnet publish` og installerer værktøjerne, når der er brug for dem.

### Input og output [#io]

[Netværk](/wasm/networking/) gennemgår `SendType`, samling af beskeder, netværksbudgetter og testbeskeder, mens [Fillager](/wasm/file-storage/) beskriver, hvordan hver verden gemmer filer efter nøgle og har sin egen kvote.

### Ydeevne [#performance]

I [Ydeevne](/wasm/performance/) kan du læse, hvad kald og dataoverførsel mellem gæst og vært koster, og hvordan du genbruger værdier fra cachen, samler arbejdet i færre kald og begrænser antallet af allokeringer.

### API-reference [#api-reference]

Det samlede overblik findes i [API-oversigten](/wasm/api/).

| Side | Indhold |
| --- | --- |
| [Bindingskatalog](/wasm/api/bindings-surface/) | Samtlige bundne Unity-typer, herunder en markering af de typer, som er forbeholdt verdener. |
| [CVR-værtsfunktioner](/wasm/api/cvr-bindings/) | Importmodulet `CVR` med funktioner som `Player_fn_GetUserId_1`. |
| [LocalPlayer.CharacterController](/wasm/api/character-controller/) | Bevægelse og fysik for den lokale spiller. |
| [UnityEngine-grænsefladen](/wasm/api/unity-surface/) | Generering, fordeling og kontrol af Unity-bindingerne. |
| [API'er uden bindinger](/wasm/api/not-exposed/) | Funktioner, der ikke er tilgængelige i sandboxen, og mulige alternativer. |

### Eksempler [#examples]

[Eksempeloversigten](/wasm/examples/) samler eksempler efter indholdstype, med særskilte samlinger til [avatarer](/wasm/examples/avatar/), [props](/wasm/examples/prop/) og [verdener](/wasm/examples/world/) samt [UdonSharp-porteringer](/wasm/examples/ports/). Under [Eksempler fra fællesskabet](/wasm/community-examples/) ligger scripts, som andre indholdsskabere har skrevet.

## Kilder [#reference-sources]

Klientens navnerum `WasmScripting` i `Assembly-CSharp.dll` rummer værtens kørselsmiljø, herunder VM, bindinger og kontrolklasser. I `ABI_RC.Systems.WasmScripting` ligger koblingen til indholdsindlæsningen og siden med tilladelser, mens de genererede Unity-bindinger ligger under `WasmScripting.Bindings.*`.

CCK's kode til editor og build kompileres til `Assembly-CSharp-Editor.dll` (`WasmBuildProcessor`, `WasmBuildUtility`, `CCKWasmProjectDescriptorEditor`). `Assembly-CSharp.dll` indeholder CCK's udgave af kørselsmiljøet samt attributter, enumtyper, stubbe og bindinger, hovedsagelig i navnerummene `WasmScripting`, `WasmScripting.Bindings.*`, `WasmScripting.Enums` og `CVR`.

CCK leverer Wasmtime i mappen `Assets/CVR.CCK.Wasm/Wasmtime/`, hvor `CVR.Wasmtime.dll` ligger sammen med kørselsmiljøerne i maskinkode til `win-x64` og `android-aarch64`.
