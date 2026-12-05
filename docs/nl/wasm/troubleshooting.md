---
title: Problemen oplossen
description: Zo herken en verhelp je de meest voorkomende problemen bij het bouwen en uitvoeren van CVR WASM-scripts.
tags: [wasm, troubleshooting]
sourceHash: "9e8248ab9852"
---

Loop je vast met een CVR WASM-script? Hier lees je hoe je veelvoorkomende problemen herkent, wat de oorzaak is en wat je kunt aanpassen. Sommige problemen zie je al tijdens de build in Unity of bij het publiceren via de CCK. Andere duiken pas op in ChilloutVR of zitten in je logica voor rechten, serialisatie, netwerkcommunicatie of opslag.

In [Compileerfouten en debuggen](errors-and-debugging.md) vind je alle validator-ID's, de oorzaken van C#-compileerfouten in ChilloutVR. Je leest er ook waar het logbestand van het spel staat en op welke logregels je kunt zoeken.

## Tijdens de build

### De eerste CCK-build blijft hangen op "Installing..."

Bij je eerste build blijft de voortgangsbalk langer dan een paar minuten op "Installing .NET SDK" of "Installing WASI SDK" staan. De CCK downloadt dan de .NET SDK, de WASI SDK en de CCK WASM-module naar `ChilloutVR/CVRBuildTools/` in je lokale map voor toepassingsgegevens. Even wachten is dus normaal. Laat de download één keer afronden. Volgende builds gebruiken de bestanden uit de cache. Zit de download echt vast, verwijder dan de onvolledige mappen `local-dotnet/` / `wasi-sdk/` en probeer het opnieuw. `WasmBuildUtility.EnsureDotnetInstalled` downloadt ze dan opnieuw.

### `error CS0103` in een subklasse van WasmBehaviour

De Console in Unity toont `The name 'Foo' does not exist in the current context` voor een type dat je wel hebt geïmporteerd. Bij het publiceren gebruikt de WASM-build `Microsoft.NET.Sdk` met alleen de shim-assemblies van de CCK WASM-module. Unity heeft de volledige `UnityEngine`-DLL. Typen buiten de shim, zoals `UnityEngine.Application`, zijn daardoor niet beschikbaar bij dotnet publish, ook als de code in de Unity-editor wel compileert. Haal het type uit je script of gebruik een alternatief met een binding. In [Niet beschikbaar](api/not-exposed.md) zie je wat er ontbreekt.

### `error NETSDK1005` bij een ontbrekend doelframework

Als dotnet publish klaagt over het doelframework, komt de geïnstalleerde dotnet-versie niet overeen met de versie die in `WasmBuildUtility.DotnetVersion` is vastgelegd (`10.0.100-preview.5.25277.114` in de huidige CCK). Verwijder de map `local-dotnet` in `CVRBuildTools` en laat de build de juiste versie opnieuw installeren.

### `WasmCompilationException: Failed To Compile Wasm`

De CCK-build stopt met deze uitzondering. Vlak erboven staan een of meer regels met `error`, meestal `error CS*`. De uitzonderingsmelding bevat ook de afsluitcode van `dotnet publish` en herhaalt alle uitvoerregels behalve waarschuwingen. Je script geeft een compileerfout aan de WASM-kant. Scrol daarom omhoog in de Console van Unity en los de gemelde fouten op. Vaak gaat het om een API zonder binding (zie hierboven), een generieke methode die onder `IlcDisableReflection=true` niet kan worden gevonden omdat ze reflectie nodig heeft, of `async void`-methoden die een `Task` buiten het bereik van `Update` of een gebeurtenisfunctie laten terugkeren.

### ILC meldt problemen met reflectie

Je krijgt `IL2026` / `IL3050` / `IL3002` als fouten over "Using dynamic code", omdat de compiler deze waarschuwingen als fouten behandelt. Een deel van je code heeft tijdens het uitvoeren reflectie nodig, terwijl in het standaard csproj-bestand `<IlcDisableReflection>true</IlcDisableReflection>` staat. Haal de reflectie bij voorkeur uit je code. De beschikbare Unity-bindings hebben die vrijwel nooit nodig. Je kunt ook `CCKWasmProjectDescriptor.enableReflection = true` instellen, maar de module wordt dan aanzienlijk groter.

## Fouten in het CVR-logbestand tijdens het uitvoeren

De host logt elke uitzondering die een binding aan je script doorgeeft als `<import> threw <Type>, dispatching to the wasm module to handle.`. In het CVR-logbestand zie je dus de naam van de import, bijvoorbeeld `Transform_set_position_1`.

### `WasmAccessDeniedException: X requires Self scope, the target object is ExternalContent.`

Je hebt naar een object buiten het hoofdobject van je eigen content geschreven, bijvoorbeeld naar de avatar van een andere speler of vanuit een prop naar een wereldobject. Je kunt externe objecten lezen. Om te schrijven heb je een referentie nodig naar een onderliggend object van je eigen hoofdobject. Als het doelobject scope `None` heeft, is het onderdeel van een prefabasset en heb je een instantie in de scène nodig.

### `WasmAccessDeniedException: X requires Self owner context, this script runs as Other.`

De aanroep werkt alleen op de client die eigenaar van de content is. Bij een prop is dat de speler die de prop heeft gespawnd. Een voorbeeld is `Prop.Destroy`. Controleer `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` voordat je de aanroep doet, of stuur een netwerkbericht naar de eigenaar en laat die de aanroep doen.

### Elke Unity-aanroep in een avatarscript geeft een uitzondering

Een avatarscript geeft `WasmAccessDeniedException` met "this script runs as None", zelfs bij getters zoals `transform.position`. Datzelfde script werkt wel in de testmodus van de CCK en in props. De client kent aan hoofdobjecten van avatars de objectcontext en eigenaarscontext `None` toe. Geen enkel toegangsmasker accepteert `None` (zie [Rechten](permissions.md#layer-2-the-script-context)). In deze build kun je dat vanuit je script niet oplossen. Beperk je avatarlogica tot aanroepen zonder toegangscontrole of verplaats die naar een prop of wereld.

### Het script doet niets en geeft geen melding

Een aanroep heeft geen effect en er verschijnt niets in het logbestand. Dit zijn de gebruikelijke oorzaken.

| Oorzaak | Wat je controleert |
| --- | --- |
| De functie werkt alleen in werelden en je script draait in een prop of avatar. De proplinker heeft de functie niet, dus de import verwijst naar een lege stub. | Zie [Beschikbare bindings](api/bindings-surface.mdx) en [Architectuur](architecture.md#what-only-the-world-linker-has). |
| De functie heeft helemaal geen binding in deze client. | Zoek de bindingklasse van het type in het spel, bijvoorbeeld `WasmScripting.Bindings.UnityEngine.TransformLinks`, of kijk bij de CVR-bindingklassen, waaronder `PlayerBindings`. |
| Alleen bepaalde overloads hebben een binding voor props en avatars en je hebt een andere overload aangeroepen. In de huidige build van het spel is er geen lid met zo'n verschil. Dit kan spelen als een latere build er een introduceert. | Op de pagina van het lid in het [typenoverzicht](api/types/) staat op het label welke overload werkt. |
| De CCK-module declareert de API, maar het spel levert er geen binding voor (`CVR.CVRClone`). | Zie [Niet beschikbaar](api/not-exposed.md#in-the-module-but-not-callable). |
| Een aanroep via een stub gaf een object terug. De stub geeft handle `0` terug. Die is niet null, dus je nullcontrole slaagt en de volgende aanroep mislukt of werkt op een ander object. | Controleer vóór de aanroep of het contenttype de functie ondersteunt. |
| De naam van een gebeurtenisfunctie komt niet exact overeen met een waarde uit `UnityEvents` of `GameEvents`. | Gebruik `OnWorldPermissionsChanged` in plaats van `OnPermissionsResult`. |
| Een opgeslagen aanroep van een UnityEvent is niet omgeleid. | Controleer of het doel een subklasse van `WasmBehaviour` is en bouw opnieuw. |
| Een beveiligingscontrole heeft de waarde begrensd. Zo laat `Light.cullingMask` de lagen 13 tot en met 15 weg en wordt de schaduwafstand begrensd. | Zie [Limieten](limits.md#guards). |

Vergelijk de namen van je gebeurtenisfuncties met de enums `WasmScripting.Enums.UnityEvents` en `GameEvents`. Controleer in de bindingsoverzichten of je aanroepen beschikbaar zijn en zet code die alleen in werelden werkt achter `#if CVR_SCRIPTING_CONTEXT_WORLD`.

### `TrapException` in het logbestand

De aanroep heeft het rekenbudget overschreden of er is een WASM-trap opgetreden in de gastmodule. Dat kan komen door een geheugentoegang buiten het toegestane bereik, een unreachable-instructie of een niet-afgevangen uitzondering in de gastmodule. Bij een trap tijdens het laden of aanmaken van een behaviour wordt de VM als gecrasht gemarkeerd en worden er geen gebeurtenissen meer uitgevoerd. Bij een trap tijdens een latere gebeurtenis komt er een melding in het logbestand en draait de VM door. Een overschrijding in `Update` kan zich dus elk frame herhalen.

Verdeel zwaar werk over meerdere frames, vermijd lange lussen over spelers of scèneobjecten en vang verwachte uitzonderingen af in je afhandelingsfuncties. Props en avatars krijgen maximaal 50 ms rekentijd per aanroep en 50 ms per seconde. Voor werelden is dat 200 ms per aanroep en 200 ms per seconde (zie [Limieten](limits.md#compute-budget)).

### `InvalidOperationException` bij een aanroep voor texturen, shaders of fysica

Een beveiligingscontrole heeft de argumenten geweigerd. De controles weigeren texturen groter dan 16384 pixels of 1 GiB, niet-geïnitialiseerde texturen, globale shadereigenschappen zonder het voorvoegsel `_CCK`, `_AudioTexture` of `_Udon`, zwaartekracht boven 1000 en waarden die niet eindig zijn. Houd je aan de waarden in [Limieten](limits.md#guards).

### `OnWorldPermissionsChanged` wordt nooit aangeroepen

De gebruiker zet een recht aan of uit in de CVR-interface en je script reageert niet. De methodenaam komt niet exact overeen met de enum, de methode is statisch of de methode heeft parameters. Een privémethode is prima, omdat de scanner `BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic` gebruikt. Deze gebeurtenis verwacht geen parameters. Controleer of de signatuur exact `void OnWorldPermissionsChanged()` is.

## Gedrag verandert zonder melding na een nieuwe build

### Een openbaar veld krijgt na een nieuwe build zijn standaardwaarde terug

Een waarde die je in de Inspector van Unity hebt ingesteld, springt na een CCK-build terug naar de standaardwaarde. Het veld is `public`, maar heeft een niet-ondersteund type, of de klasse waarin het staat mist `[WasmSerialized]`. Kies een ondersteund type (zie [Serialisatie](serialization.md)) of voeg bij een eigen type `[WasmSerialized]` toe aan de klasse.

### Een privéveld krijgt bij elke laadbeurt zijn standaardwaarde terug

Een privételler of cache die tussen herlaadbeurten van het script bewaard zou moeten blijven, begint weer op 0. Privévelden worden standaard niet geserialiseerd. Voeg `[WasmSerialized]` toe aan het veld.

### Een openbaar veld behoudt onverwacht zijn waarde

Een teller voor de interface of voor het debuggen springt niet terug naar de beginwaarde. Openbare velden worden standaard geserialiseerd. Voeg `[NonWasmSerialized]` toe aan het veld.

## Netwerkcommunicatie

### `Networking.SendMessage` mislukt zonder melding

Je roept `Networking.SendMessage(...)` aan, maar geen enkele andere client ontvangt het bericht. De payload kan groter zijn dan 8113 bytes of de wachtrij groter dan 256 KB. In beide gevallen geeft `Networking.WillMessageBeDropped(size)` true terug. Het burstbudget kan ook op zijn. Dat zie je met `Networking.NetworkCloggedPercentage()`. Verstuur tijdelijk minder als het percentage hoog is. Het kan ook zijn dat alle ID's in `playerIds` bij vertrokken spelers horen of alleen naar jezelf verwijzen. Wil je je eigen broadcast ontvangen, dan heb je `loopback: true` nodig.

Verdeel de payload in kleinere stukken, verstuur minder vaak of werk de spelerslijst bij, afhankelijk van de oorzaak. In [Netwerkcommunicatie](networking.md) lees je precies wanneer berichten wegvallen.

### Afhandelingsfuncties draaien op de verkeerde client

Logica die op één client moet draaien, draait op elke client of op geen enkele. Elke client draait hetzelfde script. Je code bepaalt welke speler de toestand beheert. Als je dat controleert met `Networking.GetInstanceOwner() == LocalPlayer.PlayerObject`, draait de logica nergens. In de huidige build van het spel is `GetInstanceOwner()` een tijdelijke implementatie die geen echte speler teruggeeft. De vergelijking is op elke client dus onwaar.

Kies zelf een beheerder. Laat elke client uit `Player.GetAllPlayers()` de speler met het laagste netwerk-ID kiezen. Dat levert op elke client dezelfde speler op. Laat de functie meteen terugkeren als die speler niet `LocalPlayer.PlayerObject` is. Accepteer alleen toestandsupdates van die speler. In [Netwerkcommunicatie](networking.md#authority-patterns) vind je de hulpfunctie en zie je hoe je omgaat met spelers die aansluiten of vertrekken. Gebruik in een prop `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` als voorwaarde, zodat de speler die de prop heeft gespawnd de toestand beheert.

## Bestandsopslag

### Aanroepen van `FileStorage` geven een uitzondering of doen niets

In een prop of avatar zijn de functies alleen beschikbaar als lege stubs. De aanroepen hebben daar geen effect en geven geen uitzondering. In een wereld geven ze de melding "File Storage API is currently not permitted." totdat de gebruiker `FileStorageApiAllowed` toestaat.

Verplaats bestandsopslag vanuit een avatar- of propscript naar een wereldscript en laat dat script bepalen welke client opslaat. Roep in een wereldscript `WorldPermissions.Request(...)` één keer aan in `Start` en roep `FileStorage` alleen aan als `CurrentPermissions.FileStorageApiAllowed` is toegestaan.

### De eerste opslagpoging geeft `ArgumentNullException`

De gebruiker heeft bestandsopslag toegestaan, maar schrijven naar een bestand dat nog niet bestaat geeft `ArgumentNullException`. Die uitzondering krijg je ook als je `ReadFile`, `GetFileSize` of `DeleteFile` aanroept met de naam van een ontbrekend bestand. In de huidige build van het spel levert het zoeken op zo'n naam niets op, tenzij `FileStorageReadRawFiles` ook is toegestaan. Vraag `FileStorageReadRawFiles = true` samen met `FileStorageApiAllowed` aan en controleer met `FileExists` of het bestand bestaat voordat je het leest. In de CCK-testmodus in de editor zie je dit probleem niet. CCK 4.0.3-Preview.2-WASM bevat nieuwere opslagcode dan de huidige build van het spel. In [Bestandsopslag](file-storage.md#differences-in-the-current-game-build) staan alle verschillen.

### Opslagquotum overschreden

Schrijfacties mislukken zodra de wereld tegen het opslagquotum aanloopt. De schrijfactie zou het totale aantal bytes in de map `LocalStorage` van de wereld boven `FileStorageStorageLimit` brengen, of de wereld heeft al 1000 bestanden. Verwijder bestanden voordat je schrijft of vraag meer opslagruimte aan door `WorldPermissions.Request` opnieuw aan te roepen met een hogere `FileStorageStorageLimit`.

## UnityEvent-aanroepen omleiden

### Een opgeslagen aanroep bereikt het script niet

De knop in Unity activeert de gebeurtenis, maar de methode draait niet in WASM. Meestal komt dat door een van deze oorzaken.

| Oorzaak | Oplossing |
| --- | --- |
| Het doel van de opgeslagen aanroep is nog van het type `WasmBehaviour`. Controleer na de build in de Inspector of bij het doel `WasmRuntimeBehaviour` staat. | Bouw opnieuw via de CCK, zodat de aanroep opnieuw wordt omgeleid. |
| De methode in het script is niet `public`. De code die de aanroep omleidt, gaat uit van openbare methoden. | Maak de methode openbaar. |
| De methode heeft meerdere parameters. Alleen methoden met één argument (of zonder argumenten) kunnen worden omgeleid. | Bundel de argumenten in een struct en geef die mee als één tekenreeks of bytebuffer. |

## Hulp vragen

Vermeld bij een probleem de versies van de CCK en Unity, de schakelaars die je hebt ingesteld in `CCKWasmProjectDescriptor` en de exacte foutregel. Haal die bij buildproblemen uit de Console van Unity en bij problemen tijdens het uitvoeren uit `Player.log`. In [Compileerfouten en debuggen](errors-and-debugging.md#where-the-log-is) staat waar je dat bestand vindt. Een zo klein mogelijk script dat het probleem reproduceert helpt. Laat als het kan zien wat je hebt gewijzigd ten opzichte van een van de [voorbeelden](/wasm/examples/).

## Zie ook

[Rechten](permissions.md) beschrijft de twee linkers en de toegangscontroles. In [Wereldrechten](world-permissions.md) lees je hoe je rechten aanvraagt en hoe de gebruiker ze toestaat. [Unity-gebeurtenissen omleiden](unity-events-rewiring.md) legt uit hoe opgeslagen aanroepen worden omgeleid.
