---
title: Problemen en oplossingen
description: "Als een script niet werkt: de meest voorkomende build- en uitvoeringsproblemen met CVR WASM-scripts, met herkenbare symptomen en oplossingen."
tags: [wasm, troubleshooting]
sourceHash: "f00f3ab34b0b"
---

Deze pagina beschrijft problemen die in de praktijk optreden bij het schrijven van CVR WASM-scripts, hoe ze te herkennen zijn, wat de oorzaak is en wat er moet veranderen. De indeling volgt het moment waarop de problemen optreden: tijdens de build in Unity, tijdens het uitvoeren met of zonder foutmelding in het logbestand, en bij het gebruik van rechten, opslag, netwerkcommunicatie en UnityEvents.

[Compileerfouten en foutopsporing](errors-and-debugging.md) bevat alle validator-ID's, de C#-compileerfouten met hun oorzaken in ChilloutVR en uitleg over de locatie van het logbestand van het spel en de relevante logregels.

## Buildproblemen [#build-time]

### Waarom blijft de eerste CCK-build op "Installing..." staan? [#first-cck-build-hangs-at-installing]

Bij de eerste build blijft de voortgangsbalk langer dan een paar minuten op "Installing .NET SDK" of "Installing WASI SDK" staan. De CCK downloadt bij die build de .NET SDK, de WASI SDK en de CCK WASM-module naar `ChilloutVR/CVRBuildTools/` in de lokale map voor toepassingsgegevens. Enige wachttijd is dus normaal. Laat de download afronden, zodat volgende builds de gedownloade bestanden kunnen hergebruiken. Loopt de download daadwerkelijk vast, verwijder dan de onvolledige map `local-dotnet` of `wasi-sdk` en bouw opnieuw. De volgende build downloadt de bestanden opnieuw.

### Waarom verschijnt `error CS0103` voor een geïmporteerd type? [#error-cs0103-for-a-type-that-is-clearly-imported]

In de Console van Unity verschijnt `The name 'Foo' does not exist in the current context`, terwijl Unity het script zelf wel kon compileren. De CCK compileert de scripts een tweede keer met de CCK WASM-module, die alleen de onderdelen van Unity bevat die scripts mogen gebruiken. Andere typen (zoals `UnityEngine.Application`) veroorzaken daar een compileerfout. Verwijder het gebruik van dat type of kies een beschikbaar alternatief. [Niet beschikbaar](api/not-exposed.md) vermeldt welke onderdelen ontbreken.

### Waarom verschijnt `error CS0104`: 'Object' is an ambiguous reference? [#error-cs0104-object-is-an-ambiguous-reference]

Bij het compileren voegt de CCK `using System;` en enkele andere naamruimten toe aan elk script. De naam `Object` zonder naamruimte kan daardoor zowel `System.Object` als `UnityEngine.Object` betekenen. Schrijf `UnityEngine.Object` voluit.

### Waarom meldt `error NETSDK1005` dat er geen passend doelframework is? [#error-netsdk1005-no-matching-frameworks]

De geïnstalleerde .NET SDK komt niet overeen met de versie die de CCK voorschrijft (`10.0.100-preview.5.25277.114` in de huidige CCK). Verwijder de map `local-dotnet` uit `CVRBuildTools` en laat de build precies die versie opnieuw installeren.

### Waarom stopt de build met `WasmCompilationException: Failed To Compile Wasm`? [#wasmcompilationexception-failed-to-compile-wasm]

De CCK-build mislukt met deze uitzondering, direct voorafgegaan door een of meer regels met `error`, meestal `error CS`. De melding bevat ook de afsluitcode van `dotnet publish` en herhaalt alle uitvoerregels behalve waarschuwingen. Blader omhoog in de Console van Unity naar de foutregels en los de gemelde fouten op. Veelvoorkomende oorzaken zijn een API-element dat scripts niet kunnen gebruiken, code die reflectie nodig heeft terwijl die standaard uitstaat, of een ontbrekende `partial` bij een `WasmBehaviour` (`CS0260`).

### Waarom verschijnen er waarschuwingen of fouten over reflectie? [#reflection-warnings-or-errors]

Er verschijnt een melding met `IL2026`, `IL3050` of `IL3002` over reflectie of "Using dynamic code". Een deel van de code heeft reflectie tijdens het uitvoeren nodig, terwijl de standaardbuild die uitschakelt. Verwijder bij voorkeur de reflectie uit de code, omdat scripts die vrijwel nooit nodig hebben. Met `enableReflection` op de `CCKWasmProjectDescriptor` kan reflectie alsnog worden ingeschakeld, maar daardoor wordt de module aanzienlijk groter.

## Uitvoeringsproblemen met een foutmelding in het logbestand [#runtime-an-error-in-the-log]

Als het spel een aanroep weigert, vermeldt het logbestand de aanroep en het type uitzondering. Het script ontvangt de uitzondering met dezelfde melding (zie [Uitzonderingen in het script](errors-and-debugging.md#exceptions-in-your-script)).

### Waarom wordt een `catch` voor een specifiek uitzonderingstype nooit uitgevoerd of compileert die niet? [#a-catch-for-a-specific-exception-type-never-runs-or-does-not-compile]

In een Release-build (standaard bij Build & Test en uploads) komt elke uitzondering die het spel in het script veroorzaakt binnen als `WasmScripting.WasmRemoteException`, ongeacht het type in het logbestand. In een Debug-build (CCK-testmodus of Enable Debugging op de `CCKWasmProjectDescriptor`) wordt elke uitzondering verpakt voordat de `catch` die ontvangt. Een specifiek uitzonderingstype opgeven werkt evenmin. `WasmRemoteException` ontbreekt in de CCK-versie waartegen Unity de scripts compileert, en met `catch (WasmAccessDeniedException)` mislukt de CCK-build met `CS0246`. Vang `Exception` af en lees `e.GetBaseException().Message` uit (zie [Uitzonderingen in het script](errors-and-debugging.md#exceptions-in-your-script)).

### Waarom verschijnt `requires Self scope, the target object is ExternalContent.`? [#requires-self-scope-the-target-object-is-externalcontent]

Het script schrijft naar een object buiten de eigen content, bijvoorbeeld naar de avatar van een andere speler of vanuit een prop naar een wereldobject. Objecten in andere content zijn uitleesbaar, maar voor schrijfbewerkingen is een object binnen de eigen wereld, prop of avatar vereist. Als het spel voor het doelobject `None` meldt, gaat het om een prefabasset en is een instantie in de scène nodig.

### Waarom verschijnt `requires Self owner context, this script runs as Other.`? [#requires-self-owner-context-this-script-runs-as-other]

De aanroep werkt alleen op de client die eigenaar is van de content, bij een prop dus de client van de speler die de prop heeft gespawnd. Een voorbeeld is `Prop.Destroy`. Controleer vóór de aanroep of `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` waar is, of stuur een netwerkbericht naar de speler die de prop heeft gespawnd en laat diens client de aanroep uitvoeren.

### Waarom geeft elke Unity-aanroep in een avatarscript een uitzondering? [#every-unity-call-throws-in-an-avatar-script]

Een avatarscript geeft een uitzondering met de tekst "this script runs as None", zelfs bij getters zoals `transform.position`, terwijl hetzelfde script in de CCK-testmodus en in props wel werkt. In de huidige build van het spel hebben avatarscripts geen eigenaar. Daardoor worden alle aanroepen met een toegangscontrole geweigerd en is het probleem vanuit een script niet op te lossen (zie [Rechten](permissions.md#avatar-scripts)). Beperk de logica in het avatarscript tot aanroepen die daar werken (de CVR-getters, `Networking`, `Debug.Log`) of verplaats die naar een prop of wereld.

### Waarom verschijnt `TrapException` in het logbestand? [#trapexception-in-the-log]

Het spel heeft een aanroep afgebroken omdat het rekenbudget is overschreden of omdat in het script een fatale fout is opgetreden. Gebeurt dit tijdens het aanmaken van de scriptinstanties van de content, dan markeert het spel de scripts als gecrasht en wordt er daarna niets meer uitgevoerd. Als tijdens een latere gebeurtenis de uitvoering halverwege de code wordt afgebroken wegens overschrijding van het rekenbudget, heeft dat hetzelfde gevolg. Het spel blijft de scripts aanroepen, maar alle volgende aanroepen naar die content mislukken onmiddellijk. Daardoor verschijnt elk frame een `TrapException` in het logbestand en draait geen enkel script in die content meer totdat de content opnieuw wordt geladen. Een uitzondering die vanuit `OnWorldPermissionsChanged` wordt doorgegeven, levert ook een `TrapException` in het logbestand op, maar in dat geval blijven de scripts draaien.

Verdeel rekenintensief werk over meerdere frames en vermijd lange lussen over spelers of scèneobjecten. Voor props en avatars geldt een rekenbudget van maximaal 50 ms per aanroep en ongeveer 50 ms per seconde. Voor werelden is dat maximaal 200 ms per aanroep en ongeveer 200 ms per seconde (zie [Limieten](limits.md#compute-budget)).

### Waarom geeft een aanroep voor texturen, shaders of fysica een uitzondering? [#an-exception-from-a-texture-shader-or-physics-call]

Een beveiligingscontrole heeft de argumenten geweigerd. De controles blokkeren texturen groter dan 16384 pixels per zijde of 1 GiB, niet-geïnitialiseerde texturen, globale shadereigenschappen zonder het voorvoegsel `_CCK`, `_AudioTexture` of `_Udon`, zwaartekrachtwaarden boven 1000 en niet-eindige getallen. Houd de waarden binnen de grenzen in [Limieten](limits.md#guards).

### Waarom onderbreekt een fout in één script ook de `Update` van andere scripts? [#one-scripts-error-stops-other-scripts-update]

Elke ingeschakelde scriptinstantie binnen dezelfde content ontvangt `Update` (en de overige gebeurtenissen per frame) in één uitvoeringsronde. De instanties komen achtereenvolgens aan de beurt in een volgorde die niet vanuit een script is te bepalen (`[DefaultExecutionOrder]` heeft geen effect, zie [Uitvoeringsvolgorde](events.md#execution-order)). Een uitzondering die vanuit de `Update` van één scriptinstantie wordt doorgegeven, breekt de ronde voor dat frame af. Hierdoor missen ook alle scriptinstanties die nog niet aan de beurt waren hun `Update` en verschijnt de uitzondering elk frame in het logbestand. Los de uitzondering op of vang die af binnen de `Update` waarin de fout optreedt.

## Uitvoeringsproblemen zonder foutmelding in het logbestand [#runtime-nothing-in-the-log]

### Waarom heeft het script geen effect zonder dat er een melding verschijnt? [#the-script-silently-does-nothing]

Een aanroep heeft geen effect en het logbestand vermeldt niets. De volgende oorzaken komen het vaakst voor.

| Oorzaak | Controle |
| --- | --- |
| De aanroep werkt alleen in werelden en het script draait in een prop of avatar. Daar compileert de aanroep wel, maar heeft die geen effect. | Raadpleeg de badge bij het API-element op de pagina in het [typenoverzicht](api/types/) of [Beschikbare bindings](api/bindings-surface.mdx). |
| De CCK-module bevat de API, maar het spel doet er niets mee (`CVR.CVRClone`). | Zie [Niet beschikbaar](api/not-exposed.md#in-the-module-but-not-callable). |
| Een aanroep die alleen in werelden werkt, heeft een object teruggegeven. Het object is niet `null`, dus de nullcontrole slaagt en de volgende aanroep op dat object mislukt of werkt op een ander object dat er niets mee te maken heeft. | Controleer vóór de aanroep of deze beschikbaar is voor het contenttype. Een controle van de retourwaarde achteraf volstaat niet. |
| De naam van een gebeurtenismethode is verkeerd gespeld, waardoor het spel de methode nooit aanroept. | Vergelijk de naam met [Gebeurtenissen](events.md). De gebeurtenis voor rechten heet `OnWorldPermissionsChanged`. In het commentaar van de CCK zelf staat nog de oude naam `OnPermissionsResult`, die nooit wordt aangeroepen. |
| De doelmethode van een UnityEvent mist `[ExternallyVisible]`. | Zie [Waarom bereiken UnityEvent-aanroepen het script niet?](#unityevent-calls-do-not-reach-the-script). |
| Een beveiligingscontrole heeft de waarde begrensd. Zo verwijdert `Light.cullingMask` de lagen 13 tot en met 15 uit het masker en wordt de schaduwafstand begrensd. | Zie [Limieten](limits.md#guards). |
| De code draait in een kopie waarin de controle op eigenaarschap ertoe leidt dat de functie voortijdig terugkeert. | Schrijf op elke client `WasmUtils.GetOwnerContext()` naar het logbestand. |

Scherm code die alleen zinvol is in een wereld af met `#if CVR_SCRIPTING_CONTEXT_WORLD`. Zo laat een build voor een prop of avatar die code weg en bevat het script daar geen aanroepen zonder effect.

### Waarom reageert een prop niet meer nadat de speler die de prop heeft gespawnd vertrekt? [#a-prop-stops-responding-after-its-spawner-leaves]

Bij het laden van elke kopie staat vast wie de eigenaar van de prop is. Als de prop achterblijft nadat die speler is vertrokken, draait elke resterende kopie als `Other`. Code met `Self` als uitvoeringsvoorwaarde draait dan nergens meer en `Prop.GetCurrentProp().GetSpawner()` is bij vergelijking gelijk aan `null`. Handel `OnPlayerLeft` af voor de speler die de prop heeft gespawnd en zet de prop stil, zoals beschreven in de [handleiding voor propscripts](prop-scripting.md#when-the-spawner-leaves).

## Serialisatie na een nieuwe build [#serialization-after-a-rebuild]

### Waarom krijgt een openbaar veld na een nieuwe build zijn standaardwaarde terug? [#public-field-reset-after-rebuild]

Een waarde die in de Inspector van Unity is ingesteld, valt na een CCK-build terug op de standaardwaarde. Het veld is `public` maar heeft een niet-ondersteund type, of het heeft als type een zelfgeschreven klasse of struct met een niet-ondersteund veld. Eén privéveld zonder `[SerializeField]`, één automatische eigenschap of één veld met een niet-ondersteund type is al genoeg om het hele type over te slaan. Gebruik een ondersteund type, voorzie het eigen type van `[Serializable]` en `partial` en pas de velden aan (zie [Serialisatie](serialization.md#your-own-classes-and-structs)).

### Waarom verliest een privéveld de waarde uit de Inspector? [#private-field-loses-its-inspector-value]

Een privéveld begint in het spel met de standaardwaarde in plaats van de ingestelde waarde uit de Inspector. Voeg net als in Unity `[SerializeField]` toe. Daardoor verschijnt het veld in de Inspector en komt de waarde mee in de build. Met alleen `[WasmSerialized]` verschijnt het veld niet in de Inspector en neemt de build slechts de waarde over die het veld op dat moment in de editor heeft. Geen van beide attributen bewaart waarden die het script tijdens het uitvoeren wijzigt. Elke keer dat de content wordt geladen, krijgt het veld de waarde uit de build terug. Bewaar gegevens die na een bezoek behouden moeten blijven daarom via [Bestandsopslag](file-storage.md).

### Waarom behoudt een openbaar veld onverwacht zijn waarde? [#public-field-unexpectedly-keeps-a-value]

Een openbaar veld dat bedoeld is voor de toestand tijdens het uitvoeren, behoudt juist de waarde uit de editor. Dit komt doordat openbare velden standaard worden geserialiseerd. Voeg `[NonWasmSerialized]` toe aan het veld.

## Wereldrechten [#world-permissions]

### Waarom verschijnt de vraag om rechten nooit? [#the-permission-prompt-never-appears]

Het spel toont hoogstens één keer per laadbeurt van de wereld een vraag om rechten en slaat die over als het verzoek overeenkomt met de eerder opgeslagen keuze van de speler voor die wereld. Controleer achtereenvolgens het volgende.

1. Het script is een wereldscript. In een prop of avatar heeft `WorldPermissions.Request` geen effect.
2. Het verzoek wordt uitgevoerd in `Start` of later. Een verzoek vanuit `Awake` of vanuit de aanroep van `OnWorldPermissionsChanged` tijdens het laden van de wereld kan verloren gaan.
3. Er is tijdens hetzelfde bezoek nog geen ander verzoek gedaan. Alleen het eerste verzoek dat het venster opent, telt.
4. De speler heeft nog geen keuze opgeslagen die precies overeenkomt met het verzoek. Verwijder `WasmPermissions.json` uit de gegevensmap van de wereld om het venster opnieuw te testen (zie [Wereldrechten](world-permissions.md#testing) voor de locatie).
5. `Request` heeft geen uitzondering gegeven. Een domein in `HttpAllowedDomains` dat niet begint met `https://` leidt tot de melding `only https protocol is allowed in http api`.

### Waarom verschijnt de vraag om rechten bij elk bezoek? [#the-prompt-appears-on-every-visit]

De opgeslagen keuze van de speler wijkt af van het verzoek, zodat het spel bij elk bezoek opnieuw om rechten vraagt. De speler heeft een recht uitgezet of de opgegeven waarde voor `FileStorageStorageLimit` komt niet overeen met een van de standen van de schuifregelaar, waardoor de opgeslagen waarde nooit gelijk kan zijn aan het verzoek. Vraag een van de beschikbare waarden aan, zoals 64 KB, 1 MB of 4 MB. Zie [Wereldrechten](world-permissions.md#asking) voor een aanpak waarbij het spel slechts eenmaal om rechten vraagt.

### Waarom wordt `OnWorldPermissionsChanged` nooit aangeroepen? [#onworldpermissionschanged-never-fires]

De methodenaam is verkeerd gespeld (de juiste naam is `OnWorldPermissionsChanged`), of het script zit in een prop of in de kopie van een avatar bij een andere speler. Daar wordt de methode niet aangeroepen. De kopie bij de speler die de avatar draagt ontvangt de gebeurtenis van de wereld wel (zie [Wereldrechten](world-permissions.md#props-and-avatars)). De gebeurtenis blijft ook uit als de speler in het venster op Ignore drukt. Zowel `void OnWorldPermissionsChanged()` als `void OnWorldPermissionsChanged(WorldPermissions granted)` werken, met een privé- of openbare methode. Zelfs zonder verzoek wordt de methode eenmaal tijdens het laden van de wereld aangeroepen. Gebruik geen parameter of precies één `WorldPermissions`. Met elk ander parametertype slaagt de build wel, maar mislukt de aanroep bij elke gebeurtenis door een ongeldige typeconversie.

### Waarom geeft `Player.GetUserId()` de waarde `00000000-0000-0000-0000-000000000000` terug? [#playergetuserid-returns-00000000-0000-0000-0000-000000000000]

De speler heeft User Identity voor deze wereld niet toegestaan, of het script leest de waarde uit binnen de aanroep van `OnWorldPermissionsChanged` die volgt nadat de speler op Apply heeft gedrukt. Op dat moment geldt nog de vorige keuze. Lees de waarde een frame later uit.

## Bestandsopslag [#file-storage]

### Waarom geven aanroepen van `FileStorage` een uitzondering of hebben ze geen effect? [#filestorage-calls-throw-or-do-nothing]

In een prop of avatar hebben de aanroepen geen effect en geven ze lege waarden terug zonder foutmelding. In een wereld geven ze de uitzondering "File Storage API is currently not permitted." totdat de speler File Storage toestaat.

Verplaats de opslag naar een wereldscript en laat dat script bepalen welke client opslaat. Roep in het wereldscript `WorldPermissions.Request(...)` aan in `Start` en gebruik `FileStorage` pas zodra `OnWorldPermissionsChanged` meldt dat `FileStorageApiAllowed` is toegestaan.

### Waarom geeft de eerste schrijfactie een `ArgumentNullException`? [#the-first-save-throws-argumentnullexception]

De speler heeft File Storage toegestaan, maar bij het schrijven naar een bestand dat nog niet bestaat, ontstaat een `ArgumentNullException`. Hetzelfde geldt voor `ReadFile`, `GetFileSize` en `DeleteFile` bij een niet-bestaande bestandsnaam. In de huidige build van het spel gebeurt dit tenzij de speler ook Read User Files (`FileStorageReadRawFiles`) heeft toegestaan. Vraag beide rechten aan en roep vóór het lezen `FileExists` aan. In de CCK-testmodus in de editor treedt dit probleem niet op, omdat CCK 4.0.3-Preview.2-WASM nieuwere opslagcode bevat dan het spel. [Bestandsopslag](file-storage.md#differences-in-the-current-game-build) vermeldt alle verschillen.

### Waarom mislukken schrijfacties na verloop van tijd? [#saves-stop-working-after-a-while]

Een schrijfactie geeft de uitzondering "The directory size limit was reach..." of "The max file limit was reached...". De opgeslagen bestanden van de wereld, hun headers en het indexbestand van het spel zouden samen het door de speler ingestelde opslagquotum overschrijden, of de wereld heeft al 1000 bestanden. Overschrijf overbodige bestanden met minder gegevens en hergebruik bestandsnamen (bij overschrijven telt alleen het verschil en `DeleteFile` kan in de huidige build van het spel geen opgeslagen bestand verwijderen). Houd de gegevens compact of vraag een hoger quotum aan met `WorldPermissions.Request`. Mogelijk heeft de speler het quotum verlaagd op de pagina Permissions van de wereld.

### Waarom is een opgeslagen bestand niet meer terug te vinden? [#a-saved-file-cannot-be-found-again]

De bestandsnaam bevat tekens buiten ASCII, die de huidige build van het spel wel opslaat maar bij het opzoeken niet terugvindt. Of twee bestandsnamen verschillen alleen in tekens die Windows niet toestaat in bestandsnamen (zoals `/`). Die tekens worden verwijderd, waardoor beide namen naar hetzelfde bestand verwijzen. Houd bestandsnamen kort en gebruik alleen ASCII-tekens.

## Netwerkcommunicatie [#networking]

### Waarom mislukt `Networking.SendMessage` zonder melding? [#networkingsendmessage-silently-fails]

Geen enkele andere client ontvangt het verzonden bericht. De payload kan groter zijn dan 8113 bytes of de wachtrij groter dan 256 KB. In beide gevallen geeft `Networking.WillMessageBeDropped(size)` true terug (meet de grootte met `BufferWriter.Position` in plaats van `Length`). Mogelijk staan berichten in de wachtrij doordat het burstbudget is opgebruikt, wat `Networking.NetworkCloggedPercentage()` aangeeft. Het kan ook zijn dat alle ID's in `playerIds` bij vertrokken spelers horen of alleen naar de lokale speler verwijzen. Om een zelf verzonden bericht ook te ontvangen, is `loopback: true` vereist. Of de kopie van de content op de ontvangende client was nog niet geladen toen het bericht aankwam.

Verdeel afhankelijk van de oorzaak de payload in kleinere stukken, verstuur minder vaak berichten, werk de spelerslijst bij of laat kopieën die later laden de toestand opvragen. [Netwerkcommunicatie](networking.md) beschrijft alle regels.

### Waarom komen berichten vanuit een avatar nooit aan? [#messages-from-an-avatar-never-arrive]

In de huidige build van het spel kan de kopie van de avatar bij de speler die deze draagt geen berichten uitwisselen met de overige kopieën, omdat die kopie een ander netwerkadres krijgt. Plaats de netwerklogica in een prop die de avatar spawnt. [Netwerkcommunicatie](networking.md#avatar-scripts) beschrijft de oorzaak.

### Waarom draaien afhandelingsfuncties op de verkeerde client? [#handlers-run-on-the-wrong-client]

Logica die voor één client bedoeld is, draait op elke client of helemaal nergens. Elke client voert hetzelfde script uit. De code bepaalt welke client de toestand beheert. Met `Networking.GetInstanceOwner() == LocalPlayer.PlayerObject` als voorwaarde draait de logica nergens. In de huidige build van het spel geeft `GetInstanceOwner()` een object terug dat geen echte speler is, zodat de vergelijking op elke client onwaar is.

Bepaal in het script welke speler verantwoordelijk is voor de toestand. Laat elke client uit `Player.GetAllPlayers()` de speler met het laagste netwerk-ID kiezen, zodat alle clients bij dezelfde speler uitkomen. Keer meteen terug uit de functie tenzij die speler gelijk is aan `LocalPlayer.PlayerObject`. Accepteer bij ontvangst alleen toestandsupdates van die speler. [Netwerkcommunicatie](networking.md#authority-patterns) bevat de hulpfunctie en de afhandeling voor spelers die aansluiten of vertrekken. Gebruik in een propscript `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` als voorwaarde, zodat de speler die de prop heeft gespawnd de toestand bepaalt.

## UnityEvents [#unityevents]

### Waarom bereiken UnityEvent-aanroepen het script niet? [#unityevent-calls-do-not-reach-the-script]

Een knop activeert de gebeurtenis, maar de methode in het script wordt niet uitgevoerd. Meestal heeft dit een van de volgende oorzaken.

| Oorzaak | Oplossing |
| --- | --- |
| De methode mist `[ExternallyVisible]`. | Voeg het attribuut toe. Zonder dit attribuut leidt de build de aanroep wel om, maar vindt het script de methode nooit. |
| De methode is niet `public`. | Maak de methode openbaar. |
| De methode heeft meer dan één parameter. Opgeslagen aanroepen geven nul of één argument door. | Gebruik één argument van het type `int`, `float`, `string`, `bool` of `Object`, of geen argument. |
| De aanroep is tijdens de build niet omgeleid. | Bouw opnieuw via de CCK en zoek het doel van de aanroep in de regels met `[RewireUnityEvents]` in de Console. |

[Omleiding van UnityEvent-aanroepen](unity-events-rewiring.md) legt uit hoe de omleiding werkt en wat de regels in de Console betekenen.

## Hulp bij een probleem [#asking-for-help]

Vermeld bij een probleemmelding de CCK- en Unity-versies, de instellingen van `CCKWasmProjectDescriptor` die zijn gewijzigd en de exacte foutregel. Neem die regel bij een buildprobleem over uit de Console van Unity en bij een uitvoeringsprobleem uit `Player.log` (zie [Compileerfouten en foutopsporing](errors-and-debugging.md#where-the-log-is) voor de locatie). Voeg een zo klein mogelijk script toe dat het probleem reproduceert, bij voorkeur met een vergelijking met een van de [voorbeelden](/wasm/examples/).

## Verwante onderwerpen [#related]

[Rechten](permissions.md) beschrijft tot welke objecten scripts toegang hebben, [Wereldrechten](world-permissions.md) behandelt de vraag om rechten en de mogelijke antwoorden, [Bestandsopslag](file-storage.md) beschrijft de bijzonderheden van de opslag en [Omleiding van UnityEvent-aanroepen](unity-events-rewiring.md) legt uit hoe opgeslagen aanroepen het script bereiken.
