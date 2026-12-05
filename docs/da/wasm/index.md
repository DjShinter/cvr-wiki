---
title: WASM-scripting
description: Sådan kører ChilloutVR dine C#-scripts som WebAssembly i en sandbox med Wasmtime. Her finder du arkitekturen, vejledninger til at skrive scripts, tilladelser, API-reference og eksempler.
tags: [wasm, scripting]
source: "WasmScripting (Assembly-CSharp.dll)"
sourceHash: "8315589578f0"
---

CVR kører dine C#-scripts som WebAssembly-moduler i det indbyggede Wasmtime-kørselsmiljø. CCK kompilerer dem med NativeAOT-værktøjskæden fra prøveversionen af .NET 10 og WASI SDK 25. Klienten indlæser ét modul pr. rodobjekt, altså ét pr. verden, prop eller avatar. Verdener har adgang til hele API-grænsefladen. Props og avatarer har kun adgang til den del, der ikke omfatter objektoprettelse, globale indstillinger og verdenstjenester.

Siderne i dette afsnit tager udgangspunkt i CCK 4.0.3-Preview.2-WASM (WASM-modul 0.0.86) og klientbuildet public-scripting 2026-11-28 (build 27001621).

> WASM-indhold kører allerede på grenen public-scripting, som følger den stabile udgivelse, og på public-nightly. CCK med WASM, som du bygger indholdet med, er stadig i lukket test. Planen er, at WASM skal erstatte Lua-scripting i CVR, og både API-grænsefladen og værktøjskæden ændrer sig stadig fra version til version af CCK.

## Scripts til verdener, props og avatarer

| | Verden | Prop | Avatar |
| --- | --- | --- | --- |
| Værtens linker | Verdenslinker | Proplinker | Proplinker |
| Beregningsbudget pr. kald | 10 til 200 ms | 2 til 50 ms | 2 til 50 ms |
| Oprettelse af objekter (`Instantiate`, `AddComponent`, `new GameObject`, `new Material`, `new Mesh`, `new Texture2D`, `new RenderTexture`) | Ja | Nej | Nej |
| Globale indstillinger for rendering, fysik, tid og kvalitet | Ja | Nej | Nej |
| `Input`, compute-shadere, `Graphics` | Ja | Nej | Nej |
| `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | Ja | Nej | Nej |
| API'er for Player, Prop, Portal, Networking og LocalPlayer | Ja | Ja | Kun medlemmer uden adgangskontrol (læsemetoderne og `Networking`) |
| Unity-medlemmer med adgangskontrol (næsten alle, herunder `transform.position`) | Ja | Ja, på mål adgangskontrollen tillader | Nej, de kaster en undtagelse |
| Ejerkontekst | `Any` | `Self` hos spilleren, der spawnede proppen, `Other` hos de andre | `None` i dette build |

Et kald, der er forbeholdt verdener, kan godt kompileres og indlæses fra en prop eller avatar, men selve kaldet gør ingenting. For avatarer gælder strengere regler. I det nuværende klientbuild kaster kald fra et avatarscript en undtagelse for hvert medlem med adgangskontrol. Det gælder alle Unity-medlemmer bortset fra `Debug.Log*`, `Object.ToString` og `Object.GetHashCode`. Omkring 137 bundne medlemmer virker fra en avatar, primært CVR-læsemetoder. Se [Arkitektur](architecture.md) og [Tilladelser](permissions.md).

Hvis du skriver et prop-script, så begynd med [Vejledning til prop-scripting](/wasm/prop-scripting/). Her kan du se, hvad en prop kan kalde, hvordan du sigter og laver raycasts fra spillerens synspunkt, hvordan du registrerer klik, og hvilke kald der gør ingenting uden at melde fejl.

## Før du skriver kode

Et build kan godt lykkes, selv om du bruger et Unity-medlem, der mangler en binding eller kun findes til verdener. I stedet kan et kald returnere `0`, `false`, en nulvektor eller en reference, som ikke er `null`, men som fejler, første gang du bruger den. Ingen af delene giver en fejl i loggen. Tjek hvert medlem i [typereferencen](/wasm/api/types/) eller [bindingskataloget](/wasm/api/bindings-surface/), før du bruger det. Læs også siden for din indholdstype, for Unity fungerer ikke altid som normalt. Tabellen viser de faldgruber, mennesker og AI-assistenter oftest overser.

| Spørgsmål | Svar i det nuværende klientbuild |
| --- | --- |
| Kan en prop læse input fra mus eller tastatur? | `UnityEngine.Input` er forbeholdt verdener. Læs `CVR.CVRInput` i stedet. I skrivebordstilstand svarer venstre museknap til `InteractRight` og højre museknap til `GripRight`. Se [CVR-input](/wasm/api/cvr-input/). |
| Udløses `OnMouseDown` og de andre `OnMouse*`-hændelser? | Nej, de udløses ikke for nogen indholdstype. Se [Hændelser](/wasm/events/). |
| Kan en prop lave et raycast? | Ja. Alle `Physics`-forespørgsler er bundet for props, også overbelastningerne med `Ray` og `QueryTriggerInteraction`. Kun ændring af `Physics.gravity` er forbeholdt verdener. |
| Hvorfra skal en prop sigte? | Brug `Camera.main`, som du kan læse, men ikke skrive til. Brug `LocalPlayer.PlayerObject.GetViewPoint()`, hvis kameraet ikke er tilgængeligt. |
| Hvem kører inputkoden? | Alle klienter kører scriptet. Behandl kun input, når `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` er sandt. Det er det kun hos spilleren, der spawnede proppen. |
| Kan en prop oprette objekter eller tilføje komponenter? | Nej. `Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()` og alle teksturkonstruktører er stubs på en prop. Læg det hele ind i proppen på forhånd, så du kan slå det til og fra. Små værdiobjekter som `new MaterialPropertyBlock()` og `new Keyframe(...)` virker. |
| Hvad kan et avatarscript kalde? | Kun medlemmer uden adgangskontrol. Det er CVR-læsemetoderne (`Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal` og læsemetoderne i `CharacterController`), `Networking`, `WasmUtils.GetOwnerContext` og `Debug.Log*`. Alt andet, herunder `transform.position` og `SetActive`, kaster `WasmAccessDeniedException` i det nuværende klientbuild. `GetOwnerContext()` er `None`, og beskeder fra kopien hos den spiller, der bærer avataren, når aldrig andre klienter. Læg derfor kode til synlige ændringer eller netværk i en fastgjort prop. Se [Skift tilbehør](/wasm/examples/avatar/accessory-toggle/). |
| Virker `Rigidbody.velocity`? | Nej. Det nuværende klientbuild har fjernet de Unity 2022-navne, som CCK-modulet stadig tilbyder (`velocity`, `drag`, `angularDrag`, `Object.GetInstanceID`, `TMP_Text.enableWordWrapping` og omkring 110 andre). Unity 6-navne som `linearVelocity` er heller ikke bundet. Kaldene kompilerer, men gør ingenting og returnerer standardværdier, også i verdener. Læs hastigheden med `rb.GetPointVelocity(rb.worldCenterOfMass)`, og ændr den med `AddForce(..., ForceMode.VelocityChange)`. Se [API'er uden bindinger](/wasm/api/not-exposed/#unity-2022-names-the-game-no-longer-binds). |
| Kan et script styre en CVR Wheel Hub Controller? | CCK's køretøjskomponenter har ingen direkte WASM-binding. Styr deres input gennem en Animator, læs hastigheden via en CVR Parameter Stream, eller styr selv `WheelCollider`. Se [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller/#from-a-wasm-script). |
| Kan en verden gemme filer? | Ja, med `FileStorage`, når brugeren har godkendt `FileStorageApiAllowed`. I det nuværende klientbuild kræver filoprettelse også `FileStorageReadRawFiles`. Testtilstanden i Unity bruger nyere lagerkode, så problemet viser sig ikke dér. Se [Fillager](/wasm/file-storage/#differences-in-the-current-game-build). |
| Får spillere, der kommer ind senere, de tidligere netværksbeskeder? | Nej. Bed ejeren om den aktuelle tilstand i `Start`. Se [Netværk](/wasm/networking/). |

## Læs siderne som almindelig tekst

Hver side har en Markdown-kopi på samme adresse med `.md` til sidst, f.eks. https://cvr.wiki/wasm/events.md eller https://cvr.wiki/wasm/prop-scripting.md. Bruger du den normale adresse med `Accept: text/markdown`, får du den samme kopi. https://cvr.wiki/llms.txt viser en liste over alle sider, mens https://cvr.wiki/wasm/llms-full.txt og https://cvr.wiki/wasm/api/llms-full.txt samler hele afsnit i hver sin fil. Brug dem, hvis dit værktøj kun giver et resumé af den viste side eller udelader kodeblokkene.

## Find rundt i afsnittet

### Start her

Med [Kom hurtigt i gang](/wasm/quickstart/) får du et "Hello, world!"-script til at køre på fem minutter. Hvis du vil have hjælp fra et AI-værktøj, så læs [Skriv scripts med AI](/wasm/ai-assisted-authoring/), og brug [Promptgeneratoren](/wasm/prompt-builder/).

### Begreber

| Side | Dækker |
| --- | --- |
| [API-konventioner](/wasm/api-conventions/) | Metodebaseret API, navnerum og navngivning. |
| [Arkitektur](/wasm/architecture/) | Integration af Wasmtime, linkerne til verdener og props og én Store pr. rodobjekt. |
| [Kørselsforløb](/wasm/runtime-lifecycle/) | Indlæsning, instansiering, videresendelse af hændelser og oprydning. |
| [Skriv et WASM-script](/wasm/authoring/) | Underklasser af `WasmBehaviour`, registrering af hændelser og `CCKWasmProjectDescriptor`. |
| [Hændelser](/wasm/events/) | Unity-hændelser, fysikhændelser og spilhændelser. |
| [Tilladelser](/wasm/permissions/) | Opdelingen mellem linkere samt kontrol af ejer og adgangsområde. |
| [Verdenstilladelser](/wasm/world-permissions/) | Funktioner, brugeren skal godkende (identitet, fillager og HTTP-domæner). |
| [Serialisering](/wasm/serialization/) | `[WasmSerialized]`, `[NonWasmSerialized]` og standardværdier. |
| [Grænser](/wasm/limits/) | Beregningsbudget, kontrolklasser og kvoter. |
| [Omlægning af Unity-hændelser](/wasm/unity-events-rewiring/) | Hvordan `Button.onClick` når frem til dit script. |

Hvis noget går galt, så læs [Fejlfinding](/wasm/troubleshooting/) og [Kompileringsfejl og fejlfinding](/wasm/errors-and-debugging/), eller brug [Validatoren](/wasm/validator/). Hvis du kommer fra VRChat, så læs [Fra UdonSharp til WASM](/wasm/udonsharp-mapping/).

### Build

[Buildforløb](/wasm/build-pipeline/) forklarer den genererede `WasmModule.csproj`, trinnet `dotnet publish` og hvordan værktøjerne installeres efter behov.

### Input og output

[Netværk](/wasm/networking/) forklarer `SendType`, hvordan beskeder samles, samt budgetter og testbeskeder. [Fillager](/wasm/file-storage/) gennemgår nøgle-værdi-filerne og kvoterne for hver verden.

### Ydeevne

[Ydeevne](/wasm/performance/) handler om, hvad det koster at overføre data og kalde funktioner mellem gæst og vært, hvordan du bruger cachen og samler arbejdet, og hvordan du holder antallet af allokeringer nede.

### API-reference

Start med [API-oversigten](/wasm/api/).

| Side | Dækker |
| --- | --- |
| [Bindingskatalog](/wasm/api/bindings-surface/) | Alle bundne Unity-typer med markering af dem, der kun findes til verdener. |
| [CVR-værtsfunktioner](/wasm/api/cvr-bindings/) | Importmodulet `CVR` (`Player_fn_GetUserId_1` og lignende). |
| [LocalPlayer.CharacterController](/wasm/api/character-controller/) | Den lokale spillers bevægelse og fysik. |
| [UnityEngine-grænsefladen](/wasm/api/unity-surface/) | Hvordan Unity-bindingerne genereres, fordeles og kontrolleres. |
| [API'er uden bindinger](/wasm/api/not-exposed/) | Hvad sandboxen ikke stiller til rådighed, og hvad du kan bruge i stedet. |

### Eksempler

I [eksempeloversigten](/wasm/examples/) finder du samlinger til [avatarer](/wasm/examples/avatar/), [props](/wasm/examples/prop/) og [verdener](/wasm/examples/world/) samt [UdonSharp-porteringer](/wasm/examples/ports/). Scripts fra andre indholdsskabere er samlet under [Eksempler fra fællesskabet](/wasm/community-examples/).

## Kilder

I spillet ligger værtens kørselsmiljø i navnerummet `WasmScripting` i `Assembly-CSharp.dll` (VM, bindinger og kontrolklasser) og i `ABI_RC.Systems.WasmScripting` (koblingen til indholdsindlæsning og siden med tilladelser). De genererede Unity-bindinger ligger under `WasmScripting.Bindings.*`.

I CCK kompileres editor- og buildkoden til `Assembly-CSharp-Editor.dll` (`WasmBuildProcessor`, `WasmBuildUtility`, `CCKWasmProjectDescriptorEditor`). CCK's udgave af kørselsmiljøet, attributterne, enumtyperne, stubbene og bindingerne kompileres til `Assembly-CSharp.dll`, primært i navnerummene `WasmScripting`, `WasmScripting.Bindings.*`, `WasmScripting.Enums` og `CVR`.

Wasmtime følger med CCK i `Assets/CVR.CCK.Wasm/Wasmtime/` som `CVR.Wasmtime.dll` sammen med platformspecifikke kørselsmiljøer til `win-x64` og `android-aarch64`.
