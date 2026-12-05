---
title: WASM-scripts
description: Hoe ChilloutVR C#-scripts als WebAssembly uitvoert in de sandbox van Wasmtime en waar je uitleg vindt over de architectuur, scripts schrijven, rechten, de API en voorbeelden.
tags: [wasm, scripting]
source: "WasmScripting (Assembly-CSharp.dll)"
sourceHash: "8315589578f0"
---

CVR voert je C#-scripts uit als WebAssembly-modules in een ingebouwde Wasmtime-runtime. De CCK compileert ze met de NativeAOT-toolchain van de .NET 10-preview en WASI SDK 25. De client laadt één module per hoofdobject van de content, dus één per wereld, prop of avatar. Werelden hebben toegang tot de volledige API. Props en avatars krijgen een kleinere API, zonder functies om objecten aan te maken, globale instellingen te wijzigen of diensten voor werelden te gebruiken.

Deze sectie gaat uit van CCK 4.0.3-Preview.2-WASM (WASM-module 0.0.86) en build 27001621 van het spel, op de branch public-scripting van 2026-11-28.

> Content met WASM draait al op de branch public-scripting, die de stabiele release volgt, en op public-nightly. De WASM-CCK waarmee je die content bouwt, wordt nog in besloten kring getest. Het plan is om de Lua-scripts van CVR te vervangen door WASM-scripts. De beschikbare API en de toolchain veranderen nog tussen CCK-releases.

## Scripts voor werelden, props en avatars

| | Wereld | Prop | Avatar |
| --- | --- | --- | --- |
| Linker van de host | Wereldlinker | Proplinker | Proplinker |
| Rekenbudget per aanroep | 10 tot 200 ms | 2 tot 50 ms | 2 tot 50 ms |
| Objecten aanmaken met `Instantiate`, `AddComponent`, `new GameObject`, `new Material`, `new Mesh`, `new Texture2D`, `new RenderTexture` | Ja | Nee | Nee |
| Globale instellingen voor rendering, fysica, tijd en kwaliteit | Ja | Nee | Nee |
| `Input`, compute shaders, `Graphics` | Ja | Nee | Nee |
| `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | Ja | Nee | Nee |
| API's van Player, Prop, Portal, Networking en LocalPlayer | Ja | Ja | Alleen leden zonder toegangscontrole (de getters en `Networking`) |
| Unity-leden met een toegangscontrole (bijna allemaal, ook `transform.position`) | Ja | Ja, voor doelobjecten die de controle toestaat | Nee, ze gooien een uitzondering |
| Eigenaarscontext | `Any` | `Self` bij de speler die de prop heeft gespawnd, `Other` bij de rest | `None` in deze build |

Als je vanuit een prop of avatar iets aanroept dat alleen voor werelden beschikbaar is, compileert en laadt het script gewoon. De aanroep zelf doet niets. Voor avatars gelden nog strengere regels. In de huidige build gooit een avatarscript bij elk lid met een toegangscontrole een uitzondering. Dat zijn alle Unity-leden behalve `Debug.Log*`, `Object.ToString` en `Object.GetHashCode`. Ongeveer 137 gebonden leden werken in een avatar, voornamelijk CVR-getters. Zie [Architectuur](architecture.md) en [Rechten](permissions.md).

Schrijf je een propscript, begin dan met de [Handleiding voor propscripts](/wasm/prop-scripting/). Daar lees je welke aanroepen in een prop werken, hoe je richt en raycasts uitvoert vanuit het perspectief van de speler, hoe je muisklikken uitleest en welke aanroepen stilzwijgend niets doen.

## Voordat je code schrijft

Een Unity-lid zonder binding of met alleen een binding voor werelden kan gewoon door de build komen. Als de aanroep niet beschikbaar is, krijg je `0`, `false`, een nulvector of een handle die geen `null` is, maar bij het eerste gebruik faalt. Geen van deze aanroepen schrijft zelf een fout naar het logbestand. Controleer elk lid waarop je wilt bouwen in het [typenoverzicht](/wasm/api/types/) of bij [Beschikbare bindings](/wasm/api/bindings-surface/). Lees ook de pagina voor je contenttype. De tabel hieronder laat zien waar makers en AI-assistenten zich het vaakst in vergissen.

| Vraag | Antwoord in de huidige build van het spel |
| --- | --- |
| Kan een prop muis- of toetsenbordinvoer uitlezen? | `UnityEngine.Input` werkt alleen in werelden. Lees `CVR.CVRInput` uit. Op desktop is de linkermuisknop `InteractRight` en de rechtermuisknop `GripRight`. Zie [CVR-invoer](/wasm/api/cvr-input/). |
| Gaan `OnMouseDown` en de andere `OnMouse*`-gebeurtenissen af? | Nee, bij geen enkel contenttype. Zie [Gebeurtenissen](/wasm/events/). |
| Kan een prop een raycast uitvoeren? | Ja. Alle query's van `Physics` hebben een binding voor props, ook de overloads met `Ray` en `QueryTriggerInteraction`. Alleen het instellen van `Physics.gravity` is voorbehouden aan werelden. |
| Vanaf welk punt richt een prop? | Gebruik `Camera.main`, die je alleen kunt uitlezen, of val terug op `LocalPlayer.PlayerObject.GetViewPoint()`. |
| Wie voert de invoercode uit? | Elke client voert het script uit. Verwerk invoer alleen als `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` waar is. Dat geldt alleen voor de speler die de prop heeft gespawnd. |
| Kan een prop objecten aanmaken of componenten toevoegen? | Nee. `Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()` en alle textuurconstructors zijn stubs in een prop. Bouw alles vooraf in de prop en zet het aan of uit. Kleine objecten die een waarde voorstellen, zoals `new MaterialPropertyBlock()` en `new Keyframe(...)`, werken wel. |
| Wat kan een avatarscript aanroepen? | Alleen leden zonder toegangscontrole, zoals de CVR-getters (`Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal` en de getters van `CharacterController`), `Networking`, `WasmUtils.GetOwnerContext` en `Debug.Log*`. De rest, waaronder `transform.position` en `SetActive`, gooit in de huidige build een `WasmAccessDeniedException`. `GetOwnerContext()` geeft `None` terug en berichten uit de kopie van de speler die de avatar draagt, bereiken andere clients nooit. Zet code voor zichtbare wijzigingen of netwerkcommunicatie daarom in een bevestigde prop. Zie [Accessoires aan- en uitzetten](/wasm/examples/avatar/accessory-toggle/). |
| Werkt `Rigidbody.velocity`? | Nee. In de huidige build heeft het spel de namen uit Unity 2022 laten vallen die de CCK-module nog aanbiedt (`velocity`, `drag`, `angularDrag`, `Object.GetInstanceID`, `TMP_Text.enableWordWrapping` en ongeveer 110 andere). De namen uit Unity 6, zoals `linearVelocity`, hebben evenmin een binding. De aanroepen compileren, maar doen niets en geven standaardwaarden terug, ook in werelden. Lees de snelheid uit met `rb.GetPointVelocity(rb.worldCenterOfMass)` en wijzig die met `AddForce(..., ForceMode.VelocityChange)`. Zie [Niet beschikbaar](/wasm/api/not-exposed/#unity-2022-names-the-game-no-longer-binds). |
| Kan een script een CVR Wheel Hub Controller aansturen? | De voertuigcomponenten van de CCK hebben geen WASM-binding. Stuur hun invoer aan via een Animator, lees de snelheid uit via een CVR Parameter Stream of stuur zelf `WheelCollider` aan. Zie [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller/#from-a-wasm-script). |
| Kan een wereld bestanden opslaan? | Ja, met `FileStorage` zodra de gebruiker `FileStorageApiAllowed` verleent. In de huidige build heb je ook `FileStorageReadRawFiles` nodig om een bestand aan te maken. De testmodus in de editor gebruikt nieuwere opslagcode, waardoor je het probleem daar niet merkt. Zie [Bestandsopslag](/wasm/file-storage/#differences-in-the-current-game-build). |
| Krijgen spelers die later aansluiten eerdere netwerkberichten? | Nee. Vraag in `Start` de huidige toestand op bij de eigenaar. Zie [Netwerkcommunicatie](/wasm/networking/). |

## Deze pagina's lezen als platte tekst

Elke pagina heeft een Markdown-versie op hetzelfde adres met `.md` erachter, bijvoorbeeld https://cvr.wiki/wasm/events.md of https://cvr.wiki/wasm/prop-scripting.md. Vraag je het gewone adres op met `Accept: text/markdown`, dan krijg je dezelfde versie. Op https://cvr.wiki/llms.txt staan alle pagina's. Op https://cvr.wiki/wasm/llms-full.txt en https://cvr.wiki/wasm/api/llms-full.txt vind je hele secties in één bestand. Dat komt van pas als een tool alleen een samenvatting van de weergegeven pagina teruggeeft of de codeblokken weglaat.

## Inhoud van deze sectie

### Aan de slag

Met [Snel aan de slag](/wasm/quickstart/) heb je binnen vijf minuten een "Hello, world!"-script draaien. Wil je hulp van een AI-tool, lees dan [Scripts schrijven met AI](/wasm/ai-assisted-authoring/) en gebruik de [Promptbouwer](/wasm/prompt-builder/).

### Begrippen

| Pagina | Onderwerpen |
| --- | --- |
| [API-conventies](/wasm/api-conventions/) | API met methoden, naamruimten en naamgeving. |
| [Architectuur](/wasm/architecture/) | Hoe Wasmtime is aangesloten, de wereld- en proplinker, één Store per hoofdobject van de content. |
| [Levenscyclus tijdens het uitvoeren](/wasm/runtime-lifecycle/) | Laden, instantiëren, gebeurtenissen doorgeven en opruimen. |
| [Een WASM-script schrijven](/wasm/authoring/) | Overerven van `WasmBehaviour`, gebeurtenissen herkennen en `CCKWasmProjectDescriptor`. |
| [Gebeurtenissen](/wasm/events/) | Gebeurtenissen van Unity, de fysicasimulatie en het spel. |
| [Rechten](/wasm/permissions/) | De verdeling over linkers en controles op eigenaar en scope. |
| [Wereldrechten](/wasm/world-permissions/) | Waar de gebruiker toestemming voor geeft (identiteit, opslag en HTTP-domeinen). |
| [Serialisatie](/wasm/serialization/) | `[WasmSerialized]`, `[NonWasmSerialized]` en standaardwaarden. |
| [Limieten](/wasm/limits/) | Rekenbudget, beveiligingscontroles en quota. |
| [Unity-gebeurtenissen omleiden](/wasm/unity-events-rewiring/) | Hoe `Button.onClick` je script bereikt. |

Loop je ergens vast, kijk dan bij [Problemen oplossen](/wasm/troubleshooting/), [Compileerfouten en debuggen](/wasm/errors-and-debugging/) of de [Scriptvalidator](/wasm/validator/). Kom je van VRChat, lees dan [Van UdonSharp naar WASM](/wasm/udonsharp-mapping/).

### Bouwen

[Buildproces](/wasm/build-pipeline/) legt uit hoe de CCK `WasmModule.csproj` genereert, waar de stap `dotnet publish` voor dient en hoe de CCK de hulpmiddelen installeert zodra ze nodig zijn.

### Invoer en uitvoer

Bij [Netwerkcommunicatie](/wasm/networking/) lees je over `SendType`, het bundelen van berichten, budgetten en probes. [Bestandsopslag](/wasm/file-storage/) legt uit hoe je per wereld bestanden op naam opslaat en welk opslagquotum daarbij geldt.

### Prestaties

[Prestaties](/wasm/performance/) behandelt de kosten van communicatie tussen gastmodule en host, het gebruik van caches, het bundelen van werk en het beperken van geheugentoewijzingen.

### API-naslag

Begin bij de [API-naslag](/wasm/api/).

| Pagina | Onderwerpen |
| --- | --- |
| [Beschikbare bindings](/wasm/api/bindings-surface/) | Alle gebonden Unity-typen, met een aanduiding bij typen die alleen in werelden werken. |
| [CVR-hostfuncties](/wasm/api/cvr-bindings/) | De importmodule `CVR` (`Player_fn_GetUserId_1` en andere functies). |
| [LocalPlayer.CharacterController](/wasm/api/character-controller/) | Beweging en fysica van de lokale speler. |
| [Beschikbare UnityEngine-API](/wasm/api/unity-surface/) | Hoe de Unity-bindings worden gegenereerd, verdeeld en gecontroleerd. |
| [Niet beschikbaar](/wasm/api/not-exposed/) | Wat er in de sandbox ontbreekt en wat je in plaats daarvan kunt gebruiken. |

### Voorbeelden

Bij [Voorbeelden](/wasm/examples/) vind je bundels voor [avatars](/wasm/examples/avatar/), [props](/wasm/examples/prop/) en [werelden](/wasm/examples/world/), plus [UdonSharp-ports](/wasm/examples/ports/). Scripts van andere makers staan bij [Voorbeelden uit de community](/wasm/community-examples/).

## Bronnen

In het spel staat de hostruntime in de naamruimte `WasmScripting` van `Assembly-CSharp.dll` (de VM, bindings en beveiligingsklassen) en in `ABI_RC.Systems.WasmScripting` (de koppeling met het laden van content en de rechtenpagina). De gegenereerde Unity-bindings staan onder `WasmScripting.Bindings.*`.

In de CCK komt de editor- en buildcode terecht in `Assembly-CSharp-Editor.dll` (`WasmBuildProcessor`, `WasmBuildUtility`, `CCKWasmProjectDescriptorEditor`). De kopie van de runtime, de attributen, enums, stubs en bindings komen terecht in `Assembly-CSharp.dll`, voornamelijk in de naamruimten `WasmScripting`, `WasmScripting.Bindings.*`, `WasmScripting.Enums` en `CVR`.

De CCK levert Wasmtime mee in `Assets/CVR.CCK.Wasm/Wasmtime/`, als `CVR.Wasmtime.dll` met native runtimes voor `win-x64` en `android-aarch64`.
