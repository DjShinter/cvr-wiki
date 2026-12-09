---
title: WASM-scripts
description: Uitvoering van C#-scripts als WebAssembly in de Wasmtime-sandbox van ChilloutVR, met uitleg over de architectuur, scriptontwikkeling en rechten, plus API-naslag en voorbeelden.
tags: [wasm, scripting]
source: "WasmScripting (Assembly-CSharp.dll)"
sourceHash: "8b7df6cdf4ed"
---

ChilloutVR voert C#-scripts uit als WebAssembly-modules in een ingebouwde Wasmtime-runtime. De CCK compileert de scripts met de NativeAOT-toolchain uit de previewversie van .NET 10 en met WASI SDK 25, waarna de client één module laadt per hoofdobject van de content, dus één per wereld, prop of avatar. De volledige API is beschikbaar voor werelden. Voor props en avatars ontbreken de functies voor het aanmaken van objecten, het wijzigen van globale instellingen en het gebruik van werelddiensten.

De uitleg in deze sectie gaat uit van CCK 4.0.3-Preview.2-WASM (WASM-module 0.0.86) en de public-scripting-build van 8 december 2026 (build 27217775), de stabiele release 2026.4.0 met scripting.

> WASM-content draait al op public-scripting, de branch die de stabiele release volgt, en op public-nightly. De WASM-CCK waarmee makers die content bouwen, bevindt zich nog in een besloten testfase. De bedoeling is dat WASM Lua vervangt als scriptomgeving in CVR. De beschikbare API en de toolchain veranderen nog tussen opeenvolgende CCK-releases.

## Scripts voor werelden, props en avatars [#world-prop-and-avatar-scripts]

| | Wereld | Prop | Avatar |
| --- | --- | --- | --- |
| Linker aan de hostzijde | Wereldlinker | Proplinker | Proplinker |
| Rekenbudget per aanroep | 10 tot 200 ms | 2 tot 50 ms | 2 tot 50 ms |
| Objecten aanmaken met `Instantiate`, `AddComponent`, `new GameObject`, `new Material`, `new Mesh`, `new RenderTexture` of de meeste overloads van `new Texture2D` | Ja | Nee | Nee |
| Globale instellingen voor rendering, fysica, tijd en kwaliteit | Ja | Nee | Nee |
| `Input`, compute shaders, `Graphics` (op één overload van `DrawMeshInstanced` na) | Ja | Nee | Nee |
| `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | Ja | Nee | Nee |
| API’s van Player, Prop, Portal, Networking en LocalPlayer | Ja | Ja | Alleen API-elementen zonder toegangscontrole (de getters en `Networking`) |
| Unity-API-elementen met een toegangscontrole (bijna alle, waaronder `transform.position`) | Ja | Ja, als de controle toegang tot het doelobject verleent | Nee, de aanroep leidt tot een uitzondering |
| Eigenaarscontext | `Any` | `Self` bij de speler die de prop heeft gespawnd en `Other` bij alle andere spelers | `None` in deze build |

Een aanroep die alleen in werelden beschikbaar is, verhindert het compileren en laden van een prop- of avatarscript niet, maar doet tijdens het uitvoeren niets. Voor avatars gaan de beperkingen verder. In de huidige build leidt iedere aanroep met een toegangscontrole tot een uitzondering. Dat geldt voor alle Unity-API-elementen behalve `Debug.Log*`, `Object.ToString` en `Object.GetHashCode`. Ongeveer 137 API-elementen met een binding werken in een avatar, hoofdzakelijk CVR-getters. Zie [Architectuur](architecture.md) en [Rechten](permissions.md).

Begin voor een propscript bij de [Handleiding voor propscripts](/wasm/prop-scripting/). Die beschrijft welke aanroepen een prop kan doen, hoe een prop vanuit het perspectief van de speler richt en raycasts uitvoert, hoe het script muisklikken uitleest en welke aanroepen zonder melding niets doen.

## Voorbereiding op scriptontwikkeling [#before-you-write-code]

Een ontbrekende Unity-binding of een binding die alleen in werelden beschikbaar is, leidt op zichzelf niet tot een buildfout. Een aanroep die tijdens het uitvoeren niet beschikbaar is, geeft zonder foutmelding in het logbestand `0`, `false`, een nulvector of een handle terug. Die handle is geen `null`, maar werkt bij het eerste gebruik al niet. Controleer elk benodigd API-element op de bijbehorende pagina in het [typenoverzicht](/wasm/api/types/) of bij [Beschikbare bindings](/wasm/api/bindings-surface/). Raadpleeg ook de pagina voor het betreffende contenttype, want het gedrag kan afwijken van dat in Unity. De volgende vragen gaan over de fouten die makers en AI-assistenten het vaakst maken.

| Vraag | Antwoord in de huidige build van het spel |
| --- | --- |
| Kan een prop invoer van de muis of het toetsenbord uitlezen? | Omdat `UnityEngine.Input` alleen in werelden beschikbaar is, leest een prop die invoer uit via `CVR.CVRInput`. Op desktop komt de linkermuisknop overeen met `InteractRight` en de rechtermuisknop met `GripRight`. Zie [CVR-invoer](/wasm/api/cvr-input/). |
| Activeert het spel `OnMouseDown` en de andere `OnMouse*`-gebeurtenissen? | Het spel activeert deze gebeurtenissen bij geen enkel contenttype. Zie [Gebeurtenissen](/wasm/events/). |
| Zijn raycasts beschikbaar voor props? | Props hebben toegang tot alle query’s van `Physics`, ook tot de overloads met `Ray` en `QueryTriggerInteraction`. Alleen het instellen van `Physics.gravity` is voorbehouden aan werelden. |
| Vanuit welk punt kan een prop richten? | Gebruik `Camera.main` (alleen-lezen) of val zo nodig terug op `LocalPlayer.PlayerObject.GetViewPoint()`. |
| Welke client voert de invoercode uit? | Het script draait op alle clients, dus verwerk de invoer alleen als `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` waar is. Dat is alleen het geval op de client van de speler die de prop heeft gespawnd. |
| Kunnen props objecten aanmaken of componenten toevoegen? | In een prop zijn `Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()` en de textuurconstructors stubs. Neem alles vooraf in de prop op en zet het tijdens het uitvoeren aan of uit. Kleine objecten die een waarde voorstellen, zoals `new MaterialPropertyBlock()` en `new Keyframe(...)`, werken wel. Via de compatibiliteitsimports voor Unity 2022 ondersteunt het spel in props ook `new PhysicMaterial()` en de overload van `new Texture2D(...)` met acht argumenten. |
| Welke aanroepen zijn beschikbaar voor avatarscripts? | Alleen API-elementen zonder toegangscontrole zijn beschikbaar. Het gaat om de CVR-getters (`Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal` en de getters van `CharacterController`), `Networking`, `WasmUtils.GetOwnerContext` en `Debug.Log*`. Alle overige aanroepen, waaronder `transform.position` en `SetActive`, leiden in de huidige build tot een `WasmAccessDeniedException`. `GetOwnerContext()` geeft `None` terug en netwerkberichten vanuit de avatarkopie op de client van de speler die de avatar draagt, bereiken andere clients nooit. Plaats code voor zichtbare wijzigingen of netwerkcommunicatie daarom in een prop die aan de avatar is bevestigd. Zie [Schakelaar voor accessoires](/wasm/examples/avatar/accessory-toggle/). |
| Werkt `Rigidbody.velocity` in deze build? | Ja, in werelden en props. Het spel registreert de compatibiliteitsimports voor Unity 2022 in beide linkers, zodat de namen uit de CCK-module doorverwijzen naar hun tegenhangers in Unity 6. Met `velocity` kan een script `linearVelocity` uitlezen en wijzigen, terwijl `drag` en `angularDrag` overeenkomen met respectievelijk `linearDamping` en `angularDamping`. Dezelfde koppeling geldt voor `Object.GetInstanceID`, `TMP_Text.enableWordWrapping`, `PhysicMaterial` en ongeveer 60 andere API-elementen. Zoals bij elke setter moet het doelobject voor schrijfbewerkingen binnen de eigen content liggen. Die voorwaarde geldt ook voor `GetInstanceID`. Op avatars leiden deze aanroepen net als andere aanroepen met een toegangscontrole tot een uitzondering. Zie [Niet beschikbaar](/wasm/api/not-exposed/#unity-2022-names). |
| Kan een WASM-script een CVR Wheel Hub Controller aansturen? | De voertuigcomponenten van de CCK hebben geen WASM-binding. Geef hun invoer door via een Animator, lees de snelheid uit via een CVR Parameter Stream of stuur `WheelCollider` rechtstreeks aan. Zie [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller/#from-a-wasm-script). |
| Is bestandsopslag beschikbaar voor werelden? | Een wereld kan met `FileStorage` bestanden opslaan zodra de gebruiker `FileStorageApiAllowed` verleent. Om een bestand aan te maken vereist de huidige build ook `FileStorageReadRawFiles`. De testmodus in de editor gebruikt nieuwere opslagcode, waardoor het probleem daar uitblijft. Zie [Bestandsopslag](/wasm/file-storage/#differences-in-the-current-game-build). |
| Ontvangen spelers die later aansluiten ook eerdere netwerkberichten? | Nee. Vraag daarom in `Start` de actuele toestand op bij de eigenaar. Zie [Netwerkcommunicatie](/wasm/networking/). |

## Pagina’s als platte tekst [#reading-these-pages-as-plain-text]

De Markdown-versie van elke pagina staat op hetzelfde adres met `.md` erachter, bijvoorbeeld https://cvr.wiki/wasm/events.md of https://cvr.wiki/wasm/prop-scripting.md. Een aanvraag op het gewone adres met `Accept: text/markdown` levert dezelfde versie op. Het overzicht op https://cvr.wiki/llms.txt vermeldt alle pagina’s, terwijl https://cvr.wiki/wasm/llms-full.txt en https://cvr.wiki/wasm/api/llms-full.txt elk een volledige sectie in één bestand bevatten. Die tekstversies zijn handig als een tool alleen een samenvatting van de weergegeven pagina teruggeeft of de codeblokken weglaat.

## Opbouw van de WASM-documentatie [#how-this-section-is-organized]

### Eerste stappen [#start-here]

Volg [Eerste stappen](/wasm/quickstart/) om binnen vijf minuten een ‘Hello, world!’-script te laten draaien. Raadpleeg voor hulp van een AI-tool [Scriptontwikkeling met AI](/wasm/ai-assisted-authoring/) en gebruik de [Promptbouwer](/wasm/prompt-builder/).

### Begrippen [#concepts]

| Pagina | Onderwerpen |
| --- | --- |
| [API-conventies](/wasm/api-conventions/) | Opbouw van de API rond methoden, met naamruimten en naamgevingsconventies. |
| [Architectuur](/wasm/architecture/) | De integratie van Wasmtime, de wereld- en proplinker en de afzonderlijke Store per hoofdobject van de content. |
| [Levenscyclus tijdens het uitvoeren](/wasm/runtime-lifecycle/) | Laden, instanties maken, gebeurtenissen doorgeven en opruimen. |
| [Ontwikkeling van WASM-scripts](/wasm/authoring/) | Subklassen van `WasmBehaviour`, detectie van gebeurtenissen en het gebruik van `CCKWasmProjectDescriptor`. |
| [Gebeurtenissen](/wasm/events/) | Unity-gebeurtenissen, fysicagebeurtenissen en spelgebeurtenissen. |
| [Rechten](/wasm/permissions/) | Verdeling van bindings over de linkers en controles op eigenaarscontext en scope. |
| [Wereldrechten](/wasm/world-permissions/) | Functies waarvoor de gebruiker toestemming verleent (identiteit, opslag en HTTP-domeinen). |
| [Serialisatie](/wasm/serialization/) | Standaardwaarden bij serialisatie en de attributen `[WasmSerialized]` en `[NonWasmSerialized]`. |
| [Limieten](/wasm/limits/) | Rekenbudgetten, beveiligingscontroles en quota. |
| [Omleiding van UnityEvent-aanroepen](/wasm/unity-events-rewiring/) | De route van `Button.onClick` naar het script. |

Raadpleeg bij problemen [Problemen en oplossingen](/wasm/troubleshooting/), [Compileerfouten en foutopsporing](/wasm/errors-and-debugging/) en de [Scriptvalidator](/wasm/validator/). Voor makers met ervaring in VRChat is er [Van UdonSharp naar WASM](/wasm/udonsharp-mapping/).

### Buildproces [#build]

[Buildproces](/wasm/build-pipeline/) beschrijft het door de CCK gegenereerde bestand `WasmModule.csproj`, de stap `dotnet publish` en de installatie van de hulpmiddelen op het moment dat de CCK ze nodig heeft.

### Invoer en uitvoer [#io]

[Netwerkcommunicatie](/wasm/networking/) behandelt `SendType`, het bundelen van berichten, netwerkbudgetten en probes. [Bestandsopslag](/wasm/file-storage/) beschrijft hoe bestandsnamen per wereld als opslagsleutels dienen en welk opslagquotum daarbij geldt.

### Prestaties [#performance]

[Prestaties](/wasm/performance/) beschrijft wat communicatie tussen gastmodule en host kost, hoe caching en het bundelen van werk helpen en hoe het aantal geheugentoewijzingen beperkt kan blijven.

### API-naslag [#api-reference]

Raadpleeg eerst het overzicht in de [API-naslag](/wasm/api/).

| Pagina | Onderwerpen |
| --- | --- |
| [Beschikbare bindings](/wasm/api/bindings-surface/) | Alle Unity-typen met een binding, met vermelding van de typen die uitsluitend in werelden beschikbaar zijn. |
| [CVR-hostfuncties](/wasm/api/cvr-bindings/) | De functies uit de importmodule `CVR`, waaronder `Player_fn_GetUserId_1`. |
| [LocalPlayer.CharacterController](/wasm/api/character-controller/) | De beweging en fysica van de lokale speler. |
| [Beschikbare UnityEngine-API](/wasm/api/unity-surface/) | Generatie, verdeling en beveiligingscontroles van de Unity-bindings. |
| [Niet beschikbaar](/wasm/api/not-exposed/) | Functies die de sandbox niet biedt en de beschikbare alternatieven. |

### Voorbeelden [#examples]

[Voorbeelden](/wasm/examples/) bundelt scripts voor [avatars](/wasm/examples/avatar/), [props](/wasm/examples/prop/) en [werelden](/wasm/examples/world/) en bevat daarnaast [UdonSharp-ports](/wasm/examples/ports/). De verzameling [Voorbeelden uit de community](/wasm/community-examples/) bevat scripts van andere makers.

## Bronnen [#reference-sources]

De hostruntime van het spel is verdeeld over de naamruimten `WasmScripting` in `Assembly-CSharp.dll` (de VM, bindings en beveiligingsklassen) en `ABI_RC.Systems.WasmScripting` (de koppeling met het laadproces voor content en de rechtenpagina). De gegenereerde Unity-bindings staan onder `WasmScripting.Bindings.*`.

De CCK compileert de code voor de editor en het buildproces naar `Assembly-CSharp-Editor.dll` (`WasmBuildProcessor`, `WasmBuildUtility`, `CCKWasmProjectDescriptorEditor`). De kopie van de runtime, de attributen, enums, stubs en bindings gaan naar `Assembly-CSharp.dll`, hoofdzakelijk in de naamruimten `WasmScripting`, `WasmScripting.Bindings.*`, `WasmScripting.Enums` en `CVR`.

In de CCK staat Wasmtime in `Assets/CVR.CCK.Wasm/Wasmtime/`. Die map bevat `CVR.Wasmtime.dll` en de native runtimes voor `win-x64` en `android-aarch64`.
