---
title: Problemen en oplossingen
description: De meest voorkomende build- en uitvoeringsproblemen met CVR WASM-scripts, met symptomen, oorzaken en oplossingen.
tags: [wasm, troubleshooting]
sourceHash: "46b629471d2f"
---

Bij het schrijven van CVR WASM-scripts kunnen problemen ontstaan tijdens de build in Unity of bij het publiceren via de CCK, maar ook tijdens het uitvoeren in ChilloutVR. Per fase staan hier de meest voorkomende symptomen, oorzaken en oplossingen, ook voor fouten in de logica rond rechten, serialisatie, netwerkcommunicatie en opslag.

[Compileerfouten en foutopsporing](errors-and-debugging.md) bevat alle validator-ID's en de C#-compileerfouten met hun oorzaken in ChilloutVR. Daar staat ook waar het logbestand van het spel te vinden is en welke logregels bij het zoeken van belang zijn.

## Buildproblemen [#build-time]

### Waarom blijft de eerste CCK-build op "Installing..." staan? [#first-cck-build-hangs-at-installing]

Als de voortgangsbalk bij de eerste build langer dan een paar minuten op "Installing .NET SDK" of "Installing WASI SDK" blijft staan, hoeft dat geen probleem te zijn. De CCK downloadt bij die build de .NET SDK, de WASI SDK en de CCK WASM-module naar `ChilloutVR/CVRBuildTools/` in de lokale map voor toepassingsgegevens. Laat de download afronden, zodat volgende builds de bestanden uit de cache kunnen gebruiken. Loopt de download daadwerkelijk vast, verwijder dan de onvolledige mappen `local-dotnet/` en `wasi-sdk/` en bouw opnieuw. `WasmBuildUtility.EnsureDotnetInstalled` downloadt de bestanden dan opnieuw.

### Waarom verschijnt `error CS0103` in een subklasse van WasmBehaviour? [#error-cs0103-inside-a-wasmbehaviour-subclass]

In de Console van Unity verschijnt `The name 'Foo' does not exist in the current context`, terwijl het type wel is geïmporteerd. Bij het publiceren gebruikt de WASM-build `Microsoft.NET.Sdk` met de shimassemblies van de CCK WASM-module, terwijl de editor over de volledige `UnityEngine`-DLL beschikt. Daardoor kan dotnet publish een type afwijzen dat de editor wel accepteert, zoals `UnityEngine.Application`. Verwijder het gebruik van dat type of kies een alternatief waarvoor een binding bestaat. [Niet beschikbaar](api/not-exposed.md) vermeldt welke bindings ontbreken.

### Waarom meldt `error NETSDK1005` dat er geen passend doelframework is? [#error-netsdk1005-no-matching-frameworks]

Als dotnet publish een fout over het doelframework meldt, wijkt de geïnstalleerde .NET-versie af van de versie die `WasmBuildUtility.DotnetVersion` voorschrijft (`10.0.100-preview.5.25277.114` in de huidige CCK). Verwijder de map `local-dotnet` uit `CVRBuildTools`, zodat de build precies die versie opnieuw installeert.

### Waarom stopt de build met `WasmCompilationException: Failed To Compile Wasm`? [#wasmcompilationexception-failed-to-compile-wasm]

Direct boven deze uitzondering staan een of meer regels met `error`, meestal `error CS*`. De melding bevat ook de afsluitcode van `dotnet publish` en herhaalt alle uitvoerregels met uitzondering van de waarschuwingen. Zoek hoger in de Console van Unity naar de foutregels en los de compileerfouten van het WASM-script op. Veelvoorkomende oorzaken zijn een API zonder binding (zie hierboven), een generieke methode die vanwege `IlcDisableReflection=true` niet kan worden opgelost omdat ze reflectie vereist, of `async void`-methoden die een `Task` teruggeven buiten het bereik van `Update` of een afhandelingsfunctie.

### Waarom meldt ILC fouten over reflectie? [#ilc-complains-about-reflection]

Als ILC de waarschuwingen `IL2026`, `IL3050` of `IL3002` over "Using dynamic code" als fouten behandelt, gebruikt de code reflectie tijdens het uitvoeren terwijl het standaard csproj-bestand `<IlcDisableReflection>true</IlcDisableReflection>` bevat. Verwijder bij voorkeur de reflectie uit de code, omdat die voor de beschikbare Unity-bindings vrijwel nooit nodig is. Met `CCKWasmProjectDescriptor.enableReflection = true` is reflectie alsnog mogelijk, maar die instelling maakt de module aanzienlijk groter.

## Uitvoeringsfouten in het CVR-logbestand [#runtime-errors-visible-in-the-cvr-log]

Wanneer een binding een uitzondering aan het script doorgeeft, schrijft de host ook een regel naar het CVR-logbestand met de tekst `<import> threw <Type>, dispatching to the wasm module to handle.`. Die regel vermeldt de naam van de import, bijvoorbeeld `Transform_set_position_1`.

### Waarom verschijnt `WasmAccessDeniedException: X requires Self scope, the target object is ExternalContent.`? [#wasmaccessdeniedexception-x-requires-self-scope-the-target-object-is-externalcontent]

Het script probeert een waarde te schrijven naar een object buiten het hoofdobject van de eigen content, bijvoorbeeld naar de avatar van een andere speler of vanuit een prop naar een wereldobject. Een script kan externe objecten uitlezen, maar heeft voor schrijfbewerkingen een referentie nodig naar een object onder het eigen hoofdobject. Heeft het doelobject scope `None`, dan maakt het deel uit van een prefabasset en is een instantie in de scène vereist.

### Waarom verschijnt `WasmAccessDeniedException: X requires Self owner context, this script runs as Other.`? [#wasmaccessdeniedexception-x-requires-self-owner-context-this-script-runs-as-other]

Een aanroep zoals `Prop.Destroy` werkt alleen op de client die eigenaar is van de content. Bij een prop is dat de client van de speler die de prop heeft gespawnd. Controleer vóór de aanroep of `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` waar is, of stuur een netwerkbericht naar de eigenaar en laat diens client de aanroep uitvoeren.

### Waarom geeft elke Unity-aanroep in een avatarscript een uitzondering? [#every-unity-call-throws-in-an-avatar-script]

Een avatarscript geeft `WasmAccessDeniedException` met de tekst "this script runs as None", zelfs bij getters zoals `transform.position`, terwijl hetzelfde script in de CCK-testmodus en in props wel werkt. De client kent aan hoofdobjecten van avatars zowel de objectcontext als de eigenaarscontext `None` toe, terwijl geen enkel toegangsmasker `None` toestaat (zie [Rechten](permissions.md#layer-2-the-script-context)). In deze build is dat vanuit een script niet op te lossen. Beperk de avatarlogica tot aanroepen zonder toegangscontrole of verplaats die naar een prop of wereld.

### Waarom heeft een aanroep geen effect en verschijnt er geen melding? [#the-script-silently-does-nothing]

Als een aanroep geen effect heeft en het logbestand niets vermeldt, komen de volgende oorzaken het vaakst voor.

| Oorzaak | Controle |
| --- | --- |
| Het script draait in een prop of avatar, maar de functie is alleen beschikbaar in werelden. Omdat de proplinker die functie niet bevat, verwijst de import naar een lege stub. | Raadpleeg [Beschikbare bindings](api/bindings-surface.mdx) en [Architectuur](architecture.md#what-only-the-world-linker-has). |
| De client biedt voor deze functie helemaal geen binding. | Zoek in het spel naar de bindingklasse van het type, bijvoorbeeld `WasmScripting.Bindings.UnityEngine.TransformLinks`, de compatibiliteitsklasse `WasmScripting.Bindings.Legacy2022.Legacy2022Links` of de CVR-bindingklassen, waaronder `PlayerBindings`. |
| Slechts een deel van de overloads heeft een binding voor props en avatars, terwijl het script een andere overload aanroept. In de huidige build geldt dit voor `new Texture2D(...)` en `Graphics.DrawMeshInstanced`. Voor elk daarvan is in props alleen de overload beschikbaar die de compatibiliteitsimports voor Unity 2022 toevoegen. | De badge bij het API-element in het [typenoverzicht](api/types/) vermeldt welke overload werkt. |
| De CCK-module declareert de API, maar het spel biedt er geen binding voor (`CVR.CVRClone`). | Zie [Niet beschikbaar](api/not-exposed.md#in-the-module-but-not-callable). |
| Een aanroep via een stub heeft een object opgeleverd. Doordat de stub handle `0` teruggeeft en die niet null is, slaagt de nullcontrole. De volgende aanroep mislukt dan of werkt op een ander object. | Controleer vóór de aanroep of de functie beschikbaar is voor het contenttype. Een controle van de retourwaarde achteraf volstaat niet. |
| De naam van de gebeurtenisfunctie komt niet exact overeen met een waarde in `UnityEvents` of `GameEvents`. | Gebruik `OnWorldPermissionsChanged` in plaats van `OnPermissionsResult`. |
| Een opgeslagen UnityEvent-aanroep is niet omgeleid. | Controleer of het doel een subklasse van `WasmBehaviour` is en bouw opnieuw. |
| Een beveiligingscontrole heeft de waarde begrensd. Zo verwijdert `Light.cullingMask` de lagen 13 tot en met 15 uit het masker en geldt er een grens voor de schaduwafstand. | Zie [Limieten](limits.md#guards). |

Vergelijk de namen van de gebeurtenisfuncties met de enums `WasmScripting.Enums.UnityEvents` en `GameEvents` en controleer de aanroepen aan de hand van de lijsten met bindings. Scherm code die alleen in werelden werkt af met `#if CVR_SCRIPTING_CONTEXT_WORLD`.

### Waarom verschijnt `TrapException` in het logbestand? [#trapexception-in-the-log]

De aanroep heeft het rekenbudget overschreden of in de gastmodule is een WASM-trap opgetreden, bijvoorbeeld door geheugentoegang buiten het toegestane bereik, een unreachable-instructie of een niet-afgevangen uitzondering. Als de trap optreedt bij het laden of bij het aanmaken van een scriptinstantie, markeert de host de VM als gecrasht en worden er geen gebeurtenissen meer uitgevoerd. Treedt de trap op tijdens een latere gebeurtenis, dan verschijnt er een melding in het logbestand en draait de VM door. Een overschrijding in `Update` herhaalt zich daardoor elk frame.

Verdeel rekenintensief werk over meerdere frames, vermijd lange lussen die spelers of scèneobjecten doorlopen en vang verwachte uitzonderingen af in de afhandelingsfuncties. Voor props en avatars geldt een rekenbudget van maximaal 50 ms per aanroep en in totaal 50 ms per seconde. Voor werelden bedragen beide limieten 200 ms (zie [Limieten](limits.md#compute-budget)).

### Waarom geeft een aanroep voor texturen, shaders of fysica een `InvalidOperationException`? [#invalidoperationexception-from-a-texture-shader-or-physics-call]

Een beveiligingscontrole heeft de argumenten geweigerd. De controles blokkeren texturen groter dan 16384 pixels of 1 GiB, niet-geïnitialiseerde texturen, globale shadereigenschappen zonder het voorvoegsel `_CCK`, `_AudioTexture` of `_Udon`, zwaartekrachtwaarden boven 1000 en niet-eindige waarden. Houd de waarden binnen de grenzen in [Limieten](limits.md#guards).

### Waarom wordt `OnWorldPermissionsChanged` nooit aangeroepen? [#onworldpermissionschanged-never-fires]

Als het script niet reageert wanneer de gebruiker in de CVR-interface een recht aan- of uitzet, wijkt de methodenaam af van de naam in de enum, is de methode statisch of heeft die parameters. Een privémethode mag wel, omdat de scanner `BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic` gebruikt. Voor deze gebeurtenis mag de methode geen parameters hebben. Controleer of de signatuur exact `void OnWorldPermissionsChanged()` luidt.

## Onverwacht scriptgedrag na een nieuwe build [#runtime-silent-behaviour-changes-after-rebuild]

### Waarom krijgt een openbaar veld na een nieuwe build zijn standaardwaarde terug? [#public-field-reset-after-rebuild]

Als een waarde die in de Inspector van Unity is ingesteld na een CCK-build terugvalt op de standaardwaarde, heeft het `public`-veld een type dat de serialisatie niet ondersteunt of ontbreekt `[WasmSerialized]` op de klasse die het veld bevat. Kies een ondersteund type (zie [Serialisatie](serialization.md)) of voeg bij een eigen type `[WasmSerialized]` toe aan de klasse.

### Waarom wordt een privéveld bij elke laadbeurt opnieuw ingesteld? [#private-field-resets-on-every-load]

Een privételler of cache die bij het herladen van het script zijn waarde zou moeten behouden, begint weer op 0 doordat privévelden standaard buiten de serialisatie vallen. Voeg `[WasmSerialized]` toe aan het veld.

### Waarom behoudt een openbaar veld onverwacht zijn waarde? [#public-field-unexpectedly-persists]

Een teller voor de interface of voor foutopsporing kan zijn waarde behouden terwijl die juist naar de beginwaarde zou moeten terugkeren. Dat gebeurt doordat openbare velden standaard worden geserialiseerd. Voeg `[NonWasmSerialized]` toe aan het veld.

## Netwerkcommunicatie [#networking]

### Waarom mislukt `Networking.SendMessage` zonder melding? [#networkingsendmessage-silently-fails]

Als geen enkele andere client het bericht van `Networking.SendMessage(...)` ontvangt, kan de payload groter zijn dan 8113 bytes of de wachtrij groter dan 256 KB. In beide gevallen geeft `Networking.WillMessageBeDropped(size)` true terug. Controleer met `Networking.NetworkCloggedPercentage()` of het burstbudget is opgebruikt en verstuur tijdelijk minder berichten zolang het percentage hoog is. Het kan ook zijn dat alle ID's in `playerIds` bij vertrokken spelers horen of alleen naar de lokale speler verwijzen. Om de eigen broadcast te ontvangen is `loopback: true` vereist.

Verdeel de payload in kleinere stukken, verstuur minder vaak of werk de spelerslijst bij, afhankelijk van de oorzaak. [Netwerkcommunicatie](networking.md) beschrijft alle gevallen waarin het spel berichten verwerpt.

### Waarom draaien afhandelingsfuncties op de verkeerde client? [#handlers-fire-on-the-wrong-client]

Logica die voor één client is bedoeld, draait soms op alle clients of helemaal nergens. Elke client voert hetzelfde script uit, dus de code bepaalt welke speler de toestand beheert. Met `Networking.GetInstanceOwner() == LocalPlayer.PlayerObject` als voorwaarde draait de logica op geen enkele client, omdat `GetInstanceOwner()` in de huidige build van het spel alleen een tijdelijke implementatie is die geen echte speler teruggeeft. Op elke client geeft de vergelijking dus onwaar als resultaat.

Laat elke client met `Player.GetAllPlayers()` de speler met het laagste netwerk-ID kiezen. Zo komen alle clients bij dezelfde speler uit. Keer meteen terug uit de afhandelingsfunctie als die speler niet `LocalPlayer.PlayerObject` is en accepteer bij ontvangst alleen toestandsupdates van de gekozen speler. [Netwerkcommunicatie](networking.md#authority-patterns) bevat de hulpfunctie en beschrijft hoe die omgaat met spelers die aansluiten of vertrekken. Gebruik in een propscript `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` als voorwaarde, zodat de speler die de prop heeft gespawnd de toestand beheert.

## Bestandsopslag [#file-storage]

### Waarom geven aanroepen van `FileStorage` een uitzondering of hebben ze geen effect? [#filestorage-calls-throw-or-do-nothing]

Voor props en avatars zijn de functies alleen beschikbaar als lege stubs, zodat een aanroep geen effect heeft en geen uitzondering geeft. In een wereld geven de functies een uitzondering met de tekst "File Storage API is currently not permitted." zolang de gebruiker `FileStorageApiAllowed` niet heeft toegestaan.

Verplaats de bestandsopslag van een avatar- of propscript naar een wereldscript en laat dat bepalen welke client opslaat. Roep in het wereldscript `WorldPermissions.Request(...)` één keer aan in `Start` en gebruik `FileStorage` alleen als `CurrentPermissions.FileStorageApiAllowed` waar is.

### Waarom geeft de eerste schrijfactie een `ArgumentNullException`? [#the-first-save-throws-argumentnullexception]

Ook als de gebruiker bestandsopslag heeft toegestaan, leidt schrijven naar een bestand dat nog niet bestaat tot `ArgumentNullException`. Hetzelfde geldt voor `ReadFile`, `GetFileSize` en `DeleteFile` als de opgegeven bestandsnaam niet bestaat. In de huidige build van het spel levert een zoekactie op zo'n naam niets op, tenzij ook `FileStorageReadRawFiles` is toegestaan. Vraag `FileStorageReadRawFiles = true` samen met `FileStorageApiAllowed` aan en controleer met `FileExists` of het bestand bestaat voordat het script het leest. In de CCK-testmodus in de editor treedt dit probleem niet op, omdat CCK 4.0.3-Preview.2-WASM nieuwere opslagcode bevat dan de huidige build van het spel. [Bestandsopslag](file-storage.md#differences-in-the-current-game-build) beschrijft alle verschillen.

### Waarom mislukken schrijfacties als de wereld het opslagquotum nadert? [#quota-exceeded]

Een schrijfactie mislukt als het totale aantal bytes in de map `LocalStorage` van de wereld daardoor boven `FileStorageStorageLimit` uitkomt, of als de wereld al 1000 bestanden heeft. Verwijder bestanden voordat het script schrijft of vraag een hoger quotum aan door `WorldPermissions.Request` opnieuw aan te roepen met een hogere waarde voor `FileStorageStorageLimit`.

## Omleiding van UnityEvent-aanroepen [#unityevent-rewiring]

### Waarom bereikt een opgeslagen aanroep het script niet? [#persistent-call-doesnt-reach-the-script]

De knop in Unity activeert de gebeurtenis, maar de methode wordt in WASM niet uitgevoerd. Dit zijn de meest voorkomende oorzaken.

| Oorzaak | Oplossing |
| --- | --- |
| De opgeslagen aanroep verwijst nog naar het type `WasmBehaviour`. Controleer na de build in de Inspector of bij het doel `WasmRuntimeBehaviour` staat. | Bouw opnieuw via de CCK, zodat die de aanroep opnieuw omleidt. |
| De methode is in het script niet `public`, terwijl de omleiding uitgaat van openbare methoden. | Maak de methode openbaar. |
| De methode heeft meerdere parameters, terwijl de CCK alleen aanroepen met hoogstens één argument kan omleiden. | Bundel de argumenten in een struct en geef die mee via één argument in de vorm van een tekenreeks of bytebuffer. |

## Hulp bij een probleem [#asking-for-help]

Vermeld bij een probleemmelding de CCK- en Unity-versies, de gebruikte instellingen van `CCKWasmProjectDescriptor` en de exacte foutregel. Neem die regel bij een buildprobleem over uit de Console van Unity en bij een uitvoeringsprobleem uit `Player.log`. [Compileerfouten en foutopsporing](errors-and-debugging.md#where-the-log-is) vermeldt waar dat logbestand staat. Voeg een zo klein mogelijk script toe dat het probleem reproduceert en toon zo mogelijk het verschil met een van de [voorbeelden](/wasm/examples/).

## Verwante onderwerpen [#related]

[Rechten](permissions.md) beschrijft de taakverdeling tussen de twee linkers en de toegangscontroles. [Wereldrechten](world-permissions.md) legt uit hoe een script rechten aanvraagt en hoe de gebruiker die toestaat. [Omleiding van UnityEvent-aanroepen](unity-events-rewiring.md) beschrijft hoe de CCK opgeslagen aanroepen omleidt.
