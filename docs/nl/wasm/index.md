---
title: WASM-scripts
description: "WASM-scripts in ChilloutVR: wat wereld-, prop- en avatarscripts kunnen, veelvoorkomende misverstanden en waar handleidingen, API en voorbeelden staan."
tags: [wasm, scripting]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
sourceHash: "1eb8878be023"
---

Met WASM kunnen werelden, props en avatars C#-scripts bevatten. Een `WasmBehaviour` wordt op vrijwel dezelfde manier geschreven als een `MonoBehaviour` in Unity. Tijdens de build compileert de CCK alle scripts van de content tot één WebAssembly-module. Het spel voert die module uit in een sandbox op elke client die de content laadt.

Deze sectie gaat uit van CCK 4.0.3-Preview.2-WASM (WASM-module 0.0.86) en public-scripting van 31 december 2026 (build 27800895).

> Status: WASM-content werkt al op public-scripting, de branch die de stabiele release volgt, en op public-nightly. De WASM-CCK waarmee deze content wordt gebouwd, bevindt zich nog in een besloten testfase. De bedoeling is dat WASM Lua als scriptomgeving van CVR vervangt. Zowel de API als de toolchain veranderen nog tussen CCK-releases.

## Scripts voor werelden, props en avatars [#world-prop-and-avatar-scripts]

| | Wereld | Prop | Avatar |
| --- | --- | --- | --- |
| Maximale duur per aanroep | 200 ms | 50 ms | 50 ms |
| Objecten binnen de eigen content wijzigen | Ja | Ja | Nee, leidt in de huidige build tot een uitzondering |
| Andere objecten, spelers en props uitlezen | Ja | Ja | Alleen via CVR-getters zonder toegangscontrole |
| Objecten aanmaken (`Instantiate`, `new GameObject`, `new Material`, Unity `AddComponent`) | Ja | Nee | Nee |
| Eigen scriptklassen toevoegen met `AddComponent<T>()` | Nee, leidt in de huidige build tot een uitzondering | Nee, leidt tot een uitzondering | Nee |
| Globale instellingen (rendering, fysica, tijd, kwaliteit), `Input`, compute shaders | Ja | Nee | Nee |
| `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | Ja | Nee | Nee |
| `Player`, `Prop`, `Portal`, `Networking`, `LocalPlayer` | Ja | Ja | Alleen de meeste getters en `Networking` |
| `WasmUtils.GetOwnerContext()` | `Any` op elke client | `Self` op de client van de speler die de prop heeft gespawnd, `Other` op andere clients | `None` |

Een prop- of avatarscript met een aanroep die alleen voor werelden beschikbaar is, compileert en laadt wel, maar de aanroep doet vervolgens niets en geeft een standaardwaarde terug. Voor avatarscripts gelden strengere beperkingen. In de huidige build leidt elk API-element met een toegangscontrole bij gebruik tot een uitzondering. Dat geldt voor bijna de hele Unity-API, inclusief `transform.position` en `Time.deltaTime`. [Uitvoering van scripts](architecture.md) en [Toegang tot objecten vanuit scripts](permissions.md) leggen de regels uit.

Begin bij de [Handleiding voor propscripts](/wasm/prop-scripting/) voor het schrijven van een propscript. Deze handleiding behandelt de beschikbare aanroepen, het richten en uitvoeren van raycasts vanuit het perspectief van de speler, het uitlezen van muisklikken en aanroepen die zonder melding niets doen.

## Voorbereiding op scriptontwikkeling [#before-you-write-code]

Een API-element van Unity kan op twee manieren onbeschikbaar zijn. Als het in de CCK-module ontbreekt, mislukt de build, meestal met `CS1061`, `CS0117`, `CS0103` of `CS0246`. Als een API-element wel compileert maar niet werkt voor het betreffende contenttype, bijvoorbeeld een aanroep voor werelden vanuit een prop, mislukt de aanroep zonder melding. De retourwaarde is dan `0`, `false`, een nulvector, `null` of een objectreferentie die geen `null` is maar al bij het eerste gebruik niet werkt. In geen van die gevallen verschijnt een foutmelding in het logbestand. Controleer vóór gebruik elk API-element op de bijbehorende pagina in het [typenoverzicht](/wasm/api/types/) of bij [Beschikbare bindings](/wasm/api/bindings-surface/). De tabel behandelt de vragen waarbij makers en AI-assistenten het vaakst de fout ingaan.

| Vraag | Antwoord in de huidige build van het spel |
| --- | --- |
| Kan een prop invoer van de muis of het toetsenbord uitlezen? | `UnityEngine.Input` is alleen beschikbaar in werelden. Lees de invoer uit via `CVR.CVRInput`. In desktopmodus komt de linkermuisknop overeen met `InteractRight` en de rechtermuisknop met `GripRight`. Zie [CVR-invoer](/wasm/api/cvr-input/). |
| Activeert het spel `OnMouseDown` en de andere `OnMouse*`-gebeurtenissen? | Nee, bij geen enkel contenttype. Zie [Gebeurtenissen](/wasm/events/#mouse-events). |
| Kan een prop raycasts uitvoeren? | Ja. Alle query's van `Physics` hebben een binding voor props, inclusief de overloads met `Ray` en `QueryTriggerInteraction`. Alleen het instellen van `Physics.gravity` is voorbehouden aan werelden. |
| Vanuit welk punt richt een prop? | Gebruik `Camera.main` (alleen-lezen) of val zo nodig terug op `LocalPlayer.PlayerObject.GetViewPoint()`. |
| Welke client voert de invoercode uit? | Elke client die het script uitvoert, dus alle clients bij een wereld en bij een prop de clients waarvan het contentfilter Scripts het script toestaat. Verwerk in een propscript alleen invoer als `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` waar is. Dat geldt alleen voor de speler die de prop heeft gespawnd. In een wereld geeft `GetOwnerContext()` op elke client `Any` terug. Laat elke client daarom de invoer van de eigen speler verwerken en de benodigde gegevens naar de andere clients sturen. |
| Kan een prop objecten aanmaken of componenten toevoegen? | Geen Unity-objecten. `Instantiate`, `AddComponent` voor Unity-componenten, `new GameObject()`, `new Material(...)`, `new Mesh()` en de textuurconstructors hebben in een prop geen effect. Neem alles vooraf op in de prop en zet het aan of uit. Kleine objecten die een waarde voorstellen, zoals `new MaterialPropertyBlock()` en `new Keyframe(...)`, werken wel, evenals `new PhysicMaterial()` en de overload van `new Texture2D(...)` met acht argumenten. Ook het toevoegen van een eigen scriptklasse met `AddComponent<T>()` leidt in de huidige build tot een uitzondering (het werkt alleen in de testmodus van de CCK in de editor). Voeg het script daarom in Unity toe aan het object, schakel het zo nodig uit en zet het aan met `enabled`. |
| Welke aanroepen zijn beschikbaar voor een avatarscript? | Alleen API-elementen zonder toegangscontrole zijn beschikbaar, namelijk de CVR-getters (`Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal`, de getters van `CharacterController`), `Networking`, `WasmUtils.GetOwnerContext` en `Debug.Log*`. Alle overige aanroepen leiden tot een uitzondering, waaronder `transform.position`, `SetActive`, `Time.deltaTime` en `Player.GetUsername()`. Plaats code voor zichtbare wijzigingen of netwerkcommunicatie in een prop die aan de avatar is bevestigd. Zie [Avatarscripts](/wasm/permissions/#avatar-scripts) en [Schakelaar voor accessoires](/wasm/examples/avatar/accessory-toggle/). |
| Kan een script `WasmAccessDeniedException` opvangen? | Nee. Elke fout uit het spel bereikt het script als een `WasmScripting.WasmRemoteException` met het bericht van het spel. Vang `Exception` op en lees het bericht uit. Zie [Uitzonderingen in scripts](/wasm/architecture/#when-your-script-throws). |
| Bewaart `[WasmSerialized]` een waarde tussen sessies? | Nee. Het attribuut zorgt alleen dat een waarde uit de editor in de build terechtkomt. Wijzigingen tijdens het uitvoeren van het script worden niet opgeslagen. Een wereld kan wel gegevens bewaren met `FileStorage`. Zie [Serialisatie](/wasm/serialization/). |
| Werkt `Rigidbody.velocity`? | Ja, in werelden en props onder de naam uit Unity 2022. Gebruik `velocity`, `drag` en `angularDrag`. De Unity 6-namen `linearVelocity`, `linearDamping` en `angularDamping` ontbreken in de CCK-module en leiden daardoor tot `CS1061`. Het spel leidt de oude namen door naar de API-elementen in Unity 6. Hetzelfde geldt voor `Object.GetInstanceID`, `TMP_Text.enableWordWrapping`, `PhysicMaterial` en ongeveer 60 andere API-elementen. Zoals bij elke setter moet het doelobject voor schrijfbewerkingen binnen de eigen content liggen. Zie [Niet beschikbaar](/wasm/api/not-exposed/#unity-2022-names). |
| Kan een script een CVR Wheel Hub Controller aansturen? | Alleen indirect, omdat de voertuigcomponenten van de CCK geen WASM-binding hebben. Stuur de invoer aan via een Animator, lees de snelheid uit via een CVR Parameter Stream of stuur `WheelCollider` rechtstreeks aan. Zie [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller/#from-a-wasm-script). |
| Kan een prop bij een `AudioSource` de eigenschappen `priority` of `spatialize` instellen? | Nee. Beide setters zijn alleen beschikbaar in werelden en hebben in een prop geen effect. Uitlezen werkt wel. `SetSpatializerFloat` heeft bij geen enkel contenttype effect en geeft `false` terug. Pas het geluid van een prop aan met `spatialBlend`, `spread`, `minDistance` en `maxDistance`. Zie [Niet beschikbaar](/wasm/api/not-exposed/#in-the-module-but-not-callable). |
| Kan een wereld bestanden opslaan? | Ja, via `FileStorage` zodra de speler `FileStorageApiAllowed` verleent. In de huidige build is voor het aanmaken van bestanden ook `FileStorageReadRawFiles` nodig. De testmodus in de editor gebruikt nieuwere opslagcode, waardoor het probleem daar uitblijft. Zie [Bestandsopslag](/wasm/file-storage/#differences-in-the-current-game-build). |
| Ontvangen spelers die later aansluiten ook eerdere netwerkberichten? | Nee. Vraag in `Start` de actuele toestand op bij de client die de toestand bepaalt. Zie [Netwerkcommunicatie](/wasm/networking/). |

## Pagina's als platte tekst [#reading-these-pages-as-plain-text]

De Markdown-versie van elke pagina staat op hetzelfde adres met `.md` erachter, bijvoorbeeld https://cvr.wiki/wasm/events.md of https://cvr.wiki/wasm/prop-scripting.md. Een aanvraag op het gewone adres met `Accept: text/markdown` levert dezelfde versie op. https://cvr.wiki/llms.txt bevat een overzicht van alle pagina's. Op https://cvr.wiki/wasm/llms-full.txt en https://cvr.wiki/wasm/api/llms-full.txt staat telkens een volledige sectie in één bestand. Deze versies zijn handig als een tool alleen een samenvatting van de weergegeven pagina teruggeeft of de codeblokken weglaat.

## Opbouw van de WASM-documentatie [#how-this-section-is-organized]

### Eerste stappen [#start-here]

Met [Eerste stappen](/wasm/quickstart/) draait binnen enkele minuten een "Hello, world!"-script. Raadpleeg voor hulp van een AI-tool [Scriptontwikkeling met AI](/wasm/ai-assisted-authoring/) en gebruik de [Promptbouwer](/wasm/prompt-builder/).

### Begrippen [#concepts]

| Pagina | Onderwerpen |
| --- | --- |
| [API-conventies](/wasm/api-conventions/) | Get- en Set-methoden, te importeren naamruimten, lijsten die kopieën zijn en hernoemde API-elementen. |
| [Uitvoering van scripts](/wasm/architecture/) | Eén module per content, objectreferenties, het tijdsbudget en uitzonderingen. |
| [Levenscyclus tijdens het uitvoeren](/wasm/runtime-lifecycle/) | Laadvolgorde, framegebeurtenissen, welke clients het script uitvoeren, verwijderen en opnieuw laden. |
| [Ontwikkeling van WASM-scripts](/wasm/authoring/) | Regels voor scriptklassen, samenwerking tussen scripts en preprocessorsymbolen. |
| [Gebeurtenissen](/wasm/events/) | Elke gebeurtenis met de signatuur, het moment waarop die wordt geactiveerd en op welke clients dat gebeurt. |
| [Toegang tot objecten vanuit scripts](/wasm/permissions/) | Eigen content, de aanroep die alleen voor de eigenaar beschikbaar is, geweigerde aanroepen en beperkingen voor avatars. |
| [Wereldrechten](/wasm/world-permissions/) | De toestemmingsvraag waarbij spelers toegang verlenen tot gebruikers-ID's, bestandsopslag en webverzoeken. |
| [Serialisatie](/wasm/serialization/) | Welke waarden uit de Inspector in scriptvelden terechtkomen, ondersteunde typen en UnityEvent-velden. |
| [Limieten](/wasm/limits/) | Tijdsbudgetten, beveiligingscontroles en quota. |
| [Omleiding van UnityEvent-aanroepen](/wasm/unity-events-rewiring/) | Methoden aanroepen vanuit knoppen, schakelaars, schuifregelaars en CVR Interactables. |

Raadpleeg bij problemen [Problemen en oplossingen](/wasm/troubleshooting/), [Compileerfouten en foutopsporing](/wasm/errors-and-debugging/) en de [Scriptvalidator](/wasm/validator/). Voor makers met ervaring in VRChat is er [Van UdonSharp naar WASM](/wasm/udonsharp-mapping/).

### Buildproces [#build]

[Buildproces](/wasm/build-pipeline/) beschrijft wat er gebeurt bij Build & Test en Build & Upload, wat de eerste build installeert, hoe buildfouten te lezen zijn en welke instellingen de projectdescriptor bevat.

### Invoer en uitvoer [#io]

[Netwerkcommunicatie](/wasm/networking/) behandelt `SendType`, het bundelen van berichten, budgetten en probes. [Bestandsopslag](/wasm/file-storage/) beschrijft de bestanden per wereld en de bijbehorende opslagquota.

### Prestaties [#performance]

[Prestaties](/wasm/performance/) beschrijft wat aanroepen naar het spel kosten, hoe caching en bundeling helpen en hoe het aantal geheugentoewijzingen beperkt kan blijven.

### API-naslag [#api-reference]

Begin bij het [API-overzicht](/wasm/api/).

| Pagina | Onderwerpen |
| --- | --- |
| [Beschikbare bindings](/wasm/api/bindings-surface/) | Alle Unity-typen met een binding, met vermelding van de typen die alleen in werelden beschikbaar zijn. |
| [CVR-API](/wasm/api/cvr-bindings/) | Elke aanroep van de CVR-API met de contenttypen waarin die werkt en de geldende toegangsregel. |
| [LocalPlayer.CharacterController](/wasm/api/character-controller/) | Beweging en fysica van de lokale speler. |
| [Beschikbare UnityEngine-API](/wasm/api/unity-surface/) | Welke API-elementen van Unity een binding hebben en welke alleen in werelden beschikbaar zijn. |
| [Niet beschikbaar](/wasm/api/not-exposed/) | Functies die de sandbox niet biedt en de beschikbare alternatieven. |

### Voorbeelden [#examples]

[Voorbeelden](/wasm/examples/) bevat voorbeelden per contenttype voor [avatars](/wasm/examples/avatar/), [props](/wasm/examples/prop/) en [werelden](/wasm/examples/world/), plus [UdonSharp-ports](/wasm/examples/ports/). Scripts van andere makers staan bij [Voorbeelden uit de community](/wasm/community-examples/).
