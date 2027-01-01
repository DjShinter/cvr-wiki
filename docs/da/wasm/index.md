---
title: WASM-scriptudvikling
description: "WASM-scriptudvikling i ChilloutVR: muligheder for scripts i verdener og på props og avatarer, typiske misforståelser, vejledninger, API og eksempler."
tags: [wasm, scripting]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
sourceHash: "fee85c1e1a73"
---

Med WASM kan du føje C#-scripts til verdener, props og avatarer. Du skriver en `WasmBehaviour` på stort set samme måde som en `MonoBehaviour` i Unity. Under build kompilerer CCK alle indholdets scripts til ét WebAssembly-modul, og spillet afvikler modulet i en sandbox på hver klient, der indlæser indholdet.

Hele dette afsnit tager udgangspunkt i CCK 4.0.3-Preview.2-WASM (WASM-modul 0.0.86) og klientbuildet public-scripting 2027-01-01 (build 27823568).

> Status: WASM-indhold kører allerede på grenen public-scripting, som følger den stabile version, og på public-nightly. Den udgave af CCK med WASM-understøttelse, der kan bygge indholdet, er dog stadig i lukket test. Efter planen skal WASM erstatte Lua til scriptudvikling i CVR, og både API'et og værktøjskæden ændrer sig stadig mellem CCK-udgivelser.

## Verdensscripts, propscripts og avatarscripts [#world-prop-and-avatar-scripts]

| | Verden | Prop | Avatar |
| --- | --- | --- | --- |
| Maksimal varighed af et enkelt kald | 200 ms | 50 ms | 50 ms |
| Ændring af objekter i eget indhold | Ja | Ja | Nej, kaster en undtagelse i det nuværende klientbuild |
| Læsning af andre objekter, spillere og props | Ja | Ja | Kun via CVR-læsemetoder uden adgangskontrol |
| Oprettelse af objekter (`Instantiate`, `new GameObject`, `new Material`, Unitys `AddComponent`) | Ja | Nej | Nej |
| Tilføjelse af egne scriptklasser med `AddComponent<T>()` | Nej, kaster en undtagelse i det nuværende klientbuild | Nej, kaster en undtagelse | Nej |
| Globale indstillinger (rendering, fysik, tid, kvalitet), `Input`, compute-shadere | Ja | Nej | Nej |
| `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | Ja | Nej | Nej |
| `Player`, `Prop`, `Portal`, `Networking`, `LocalPlayer` | Ja | Ja | Kun de fleste læsemetoder og `Networking` |
| `WasmUtils.GetOwnerContext()` | `Any` på alle klienter | `Self` hos spilleren, der spawnede proppen, og `Other` hos de øvrige | `None` |

Et kald, der er forbeholdt verdener, kan kompileres og indlæses på en prop eller avatar, men har ingen virkning og returnerer en standardværdi. Avatarscripts har endnu mindre adgang. I det nuværende klientbuild kaster hvert medlem med adgangskontrol en undtagelse for disse scripts. Det gælder næsten alle Unity-medlemmer, selv `transform.position` og `Time.deltaTime`. [Afvikling af scripts](architecture.md) og [Scripters adgang](permissions.md) forklarer reglerne.

Hvis du skriver et propscript, så begynd med [Vejledning til propscripts](/wasm/prop-scripting/). Siden gennemgår, hvilke kald en prop kan bruge, hvordan scriptet kan sigte og foretage raycasts fra spillerens synspunkt, hvordan det registrerer klik, og hvilke kald der ignoreres uden fejlmeddelelser.

## Kontrol af API-kald [#before-you-write-code]

Ikke alle Unity-medlemmer er tilgængelige, og begrænsningerne viser sig på to måder. Hvis et medlem mangler i CCK-modulet, mislykkes buildet, typisk med `CS1061`, `CS0117`, `CS0103` eller `CS0246`. Hvis et medlem kan kompileres, men ikke virker for den pågældende indholdstype, f.eks. et kald på en prop, der er forbeholdt verdener, fejler kaldet uden en fejlmeddelelse. Det returnerer `0`, `false`, en nulvektor, `null` eller en objektreference, der ikke er `null`, men som fejler ved første brug. Ingen af disse tilfælde giver en fejlmeddelelse i loggen. Slå hvert medlem op på dets side i [typereferencen](/wasm/api/types/) eller [bindingskataloget](/wasm/api/bindings-surface/), før du baserer din kode på det. Tabellen viser de forhold, som brugere og AI-assistenter oftest misforstår.

| Spørgsmål | Svar i det nuværende klientbuild |
| --- | --- |
| Kan en prop læse input fra mus eller tastatur? | Ikke via `UnityEngine.Input`, som er forbeholdt verdener. Læs input via `CVR.CVRInput`. I skrivebordstilstand svarer venstre museknap til `InteractRight` og højre museknap til `GripRight`. Se [CVR-input](/wasm/api/cvr-input/). |
| Udløses `OnMouseDown` og de øvrige `OnMouse*`-hændelser? | Nej, de udløses ikke for nogen indholdstype. Se [Hændelser](/wasm/events/#mouse-events). |
| Kan en prop foretage raycasts? | Ja. Alle `Physics`-forespørgsler er bundet for props, herunder overbelastningerne med `Ray` og `QueryTriggerInteraction`. Kun ændring af `Physics.gravity` er forbeholdt verdener. |
| Hvorfra kan en prop sigte? | Brug `Camera.main` (skrivebeskyttet) eller `LocalPlayer.PlayerObject.GetViewPoint()`, hvis kameraet ikke er tilgængeligt. |
| Hvilke klienter afvikler inputkoden? | Alle klienter, der afvikler scriptet. I en verden gælder det alle klienter, og på props gælder det de klienter, hvor indholdsfilteret Scripts tillader det. På en prop skal input kun behandles, hvis `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`, hvilket kun er sandt hos spilleren, der spawnede proppen. I en verden er `GetOwnerContext()` lig med `Any` på alle klienter, så lad hver klient læse sin egen spillers input og sende de nødvendige data til de øvrige klienter. |
| Kan en prop oprette objekter eller tilføje komponenter? | Ingen Unity-objekter. `Instantiate`, `AddComponent` for Unity-komponenter, `new GameObject()`, `new Material(...)`, `new Mesh()` og teksturkonstruktørerne har ingen virkning på en prop. Byg alt ind i proppen og slå det til og fra efter behov. Små værdiobjekter som `new MaterialPropertyBlock()` og `new Keyframe(...)` virker, ligesom `new PhysicMaterial()` og `new Texture2D(...)` med otte argumenter. Tilføjelse af en af dine egne scriptklasser med `AddComponent<T>()` kaster også en undtagelse i det nuværende klientbuild (det virker kun i CCK's testtilstand i editoren). Tilføj derfor scriptet til objektet i Unity, slå det eventuelt fra på forhånd, og slå det til med `enabled`. |
| Hvilke medlemmer kan et avatarscript kalde? | Kun medlemmer uden adgangskontrol, nemlig CVR-læsemetoderne (`Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal` og læsemetoderne i `CharacterController`), `Networking`, `WasmUtils.GetOwnerContext` og `Debug.Log*`. Alle andre kald kaster en undtagelse, også `transform.position`, `SetActive`, `Time.deltaTime` og `Player.GetUsername()`. Læg kode til synlige ændringer eller netværkskommunikation i en fastgjort prop. Se [Avatarscripts](/wasm/permissions/#avatar-scripts) og [Skift tilbehør](/wasm/examples/avatar/accessory-toggle/). |
| Kan jeg opfange `WasmAccessDeniedException`? | Nej. Enhver fejl fra spillet når dit script som en `WasmScripting.WasmRemoteException` med spillets meddelelse. Opfang `Exception` og læs meddelelsen. Se [Undtagelser i scriptet](/wasm/architecture/#when-your-script-throws). |
| Bevarer `[WasmSerialized]` en værdi mellem sessioner? | Nej. Attributten overfører kun en værdi fra editoren til buildet. Ændringer, som et script foretager under kørsel, gemmes ikke. En verden kan gemme data med `FileStorage`. Se [Serialisering](/wasm/serialization/). |
| Virker `Rigidbody.velocity`? | Ja, i verdener og på props, under sit navn fra Unity 2022. Brug `velocity`, `drag` og `angularDrag`. CCK-modulet har ikke navnene `linearVelocity`, `linearDamping` og `angularDamping` fra Unity 6, så de giver `CS1061`. Spillet videresender kald med de gamle navne til medlemmerne i Unity 6. `Object.GetInstanceID`, `TMP_Text.enableWordWrapping`, `PhysicMaterial` og omkring 60 andre medlemmer virker på samme måde. Som ved enhver skrivemetode skal målobjektet være en del af dit eget indhold, når du ændrer værdierne. Se [API'er uden bindinger](/wasm/api/not-exposed/#unity-2022-names). |
| Kan et script styre en CVR Wheel Hub Controller? | Ikke direkte, da CCK's køretøjskomponenter mangler WASM-bindinger. Styr deres input via en Animator, aflæs hastigheden via CVR Parameter Stream, eller styr selv `WheelCollider`. Se [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller/#from-a-wasm-script). |
| Kan en prop ændre `AudioSource`-egenskaberne `priority` eller `spatialize`? | Nej. Begge skrivemetoder er forbeholdt verdener og har ingen virkning på en prop, men læsning af værdierne virker. `SetSpatializerFloat` har ingen virkning for nogen indholdstype og returnerer `false`. Tilpas proppens lyd med `spatialBlend`, `spread`, `minDistance` og `maxDistance`. Se [API'er uden bindinger](/wasm/api/not-exposed/#in-the-module-but-not-callable). |
| Kan en verden gemme filer? | Ja, med `FileStorage`, når spilleren har givet `FileStorageApiAllowed`. I det nuværende klientbuild kræver filoprettelse også `FileStorageReadRawFiles`. Problemet viser sig ikke i editorens testtilstand, da den bruger nyere lagerkode. Se [Fillager](/wasm/file-storage/#differences-in-the-current-game-build). |
| Modtager spillere, der kommer senere, tidligere netværksbeskeder? | Nej. Bed den klient, der styrer tilstanden, om den aktuelle tilstand i `Start`. Se [Netværk](/wasm/networking/). |

## Siderne som almindelig tekst [#reading-these-pages-as-plain-text]

Hver side findes også i en Markdown-udgave på sidens adresse med `.md` til sidst, f.eks. https://cvr.wiki/wasm/events.md eller https://cvr.wiki/wasm/prop-scripting.md. En anmodning til den almindelige adresse med `Accept: text/markdown` returnerer samme udgave. https://cvr.wiki/llms.txt viser alle sider, mens https://cvr.wiki/wasm/llms-full.txt og https://cvr.wiki/wasm/api/llms-full.txt samler hele afsnit i hver sin fil. De kan bruges, hvis et værktøj kun returnerer et resumé af den formaterede side eller udelader kodeblokkene.

## Oversigt over afsnittet [#how-this-section-is-organized]

### Introduktion [#start-here]

Med [Introduktionsvejledningen](/wasm/quickstart/) får du et "Hello, world!"-script til at køre på få minutter. Vil du have hjælp fra et AI-værktøj, så læs [Scriptudvikling med AI](/wasm/ai-assisted-authoring/) og brug [Promptgeneratoren](/wasm/prompt-builder/).

### Begreber [#concepts]

| Side | Indhold |
| --- | --- |
| [API-konventioner](/wasm/api-conventions/) | Get- og Set-metoder, navnerum, der skal importeres, lister, der er kopier, og omdøbte medlemmer. |
| [Afvikling af scripts](/wasm/architecture/) | Ét modul pr. indhold, objektreferencer, tidsbudget og undtagelser. |
| [Kørselsforløb](/wasm/runtime-lifecycle/) | Indlæsningsrækkefølge, hændelser pr. billede, hvilke klienter der afvikler din kode, fjernelse og genindlæsning. |
| [Scriptudvikling](/wasm/authoring/) | Regler for scriptklasser, samarbejde mellem scripts og præprocessorsymboler til kompilering. |
| [Hændelser](/wasm/events/) | Alle hændelser med signatur, tidspunkt og de klienter, hvor de udløses. |
| [Scripters adgang](/wasm/permissions/) | Eget indhold, kaldet, der er forbeholdt ejeren, afviste kald og avatarbegrænsninger. |
| [Verdenstilladelser](/wasm/world-permissions/) | Dialogboksen, hvor spillere giver tilladelse til bruger-id'er, fillager og webanmodninger. |
| [Serialisering](/wasm/serialization/) | Hvilke værdier i Inspector der overføres til dine felter, understøttede typer og UnityEvent-felter. |
| [Grænser](/wasm/limits/) | Tidsbudget, ekstra kontroller og kvoter. |
| [Kald til scripts fra Unity-hændelser](/wasm/unity-events-rewiring/) | Kald til dine metoder fra Button, Toggle, Slider og CVR Interactables. |

Ved fejl kan du slå op i [Fejlfinding](/wasm/troubleshooting/) og [Kompileringsfejl og fejlfinding](/wasm/errors-and-debugging/) eller bruge [Validatoren](/wasm/validator/). Hvis du er vant til at udvikle til VRChat, så læs [Fra UdonSharp til WASM](/wasm/udonsharp-mapping/).

### Build [#build]

[Buildforløb](/wasm/build-pipeline/) forklarer, hvad der sker, når du trykker på Build & Test eller Build & Upload, hvad det første build installerer, hvordan du læser buildfejl, og hvilke indstillinger projektbeskrivelsen har.

### Input og output [#io]

[Netværk](/wasm/networking/) gennemgår `SendType`, samling af beskeder, budgetter og testbeskeder, og [Fillager](/wasm/file-storage/) beskriver de filer og kvoter, der hører til hver verden.

### Ydeevne [#performance]

[Ydeevne](/wasm/performance/) handler om omkostningen ved kald til spillet, brug af cache, samling af arbejdet i færre kald og begrænsning af antallet af allokeringer.

### API-reference [#api-reference]

Start med [API-oversigten](/wasm/api/).

| Side | Indhold |
| --- | --- |
| [Bindingskatalog](/wasm/api/bindings-surface/) | Alle bundne Unity-typer med markering af dem, der er forbeholdt verdener. |
| [CVR-API](/wasm/api/cvr-bindings/) | Alle kald til CVR-API'et med de indholdstyper, de virker i, og deres adgangsregler. |
| [LocalPlayer.CharacterController](/wasm/api/character-controller/) | Den lokale spillers bevægelse og fysik. |
| [UnityEngine-grænsefladen](/wasm/api/unity-surface/) | Hvilke Unity-medlemmer der er bundet, og hvilke der er forbeholdt verdener. |
| [API'er uden bindinger](/wasm/api/not-exposed/) | Funktioner, som ikke er tilgængelige i sandboxen, og mulige alternativer. |

### Eksempler [#examples]

[Eksempeloversigten](/wasm/examples/) indeholder kontekstpakker til [avatarer](/wasm/examples/avatar/), [props](/wasm/examples/prop/) og [verdener](/wasm/examples/world/) samt [UdonSharp-porteringer](/wasm/examples/ports/). Scripts fra andre indholdsskabere er samlet under [Eksempler fra fællesskabet](/wasm/community-examples/).
