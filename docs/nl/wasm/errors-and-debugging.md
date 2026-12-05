---
title: Compileerfouten en debuggen
description: Zo spoor je fouten in ChilloutVR WASM-scripts op met de scriptvalidator, de Unity Console en het logbestand van het spel.
tags: [wasm, troubleshooting, validator, debugging, ai]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "bd832f3ae8cf"
---

Met de scriptvalidator, de Unity Console en het logbestand van het spel spoor je fouten in een WASM-script op. De validator op cvr.wiki meldt foutcodes van de C#-compiler (`CS` en `WASM`) en ChilloutVR (`CVR`). In de Unity Console zie je wat er misging toen de CCK de module bouwde, en in `Player.log` staat wat er tijdens het uitvoeren gebeurt. Los eerst alle fouten uit de validator op en kijk daarna in de Unity Console naar buildfouten. Compileert een script wel, maar werkt het niet? Pak dan `Player.log` erbij voordat je het spel opnieuw start.

## Waar fouten ontstaan

Een script doorloopt drie controles voordat het in het spel draait. Elke controle meldt problemen op een andere plek.

| Fase | Waar je het ziet | Codes of herkenbare tekst | Wat je er vindt |
| --- | --- | --- | --- |
| 1. Validator | [Scriptvalidator](validator.mdx), `POST https://cvr.wiki/api/validate` of de MCP-tool `validate_script` | `CS####`, `WASM####` (bron `roslyn`) en `CVR####` (bron `cvr`) | C#-fouten uit een compilatie met versie 0.0.86 van de CCK WASM-module en de bijbehorende brongenerator. Ook controleert de validator de regels van ChilloutVR, bijvoorbeeld op API's zonder binding, aanroepen in props en avatars die alleen in werelden werken, verwijderde componenten en ontbrekende `partial` of `[ExternallyVisible]`. |
| 2. CCK-build in Unity | Unity Console, gevolgd door het venster "Script Compilation Failed" | `error CS`, `error NETSDK`, `error WASM`, `WasmCompilationException` | Dezelfde compileerfouten, nu voor alle scripts die de CCK voor de build verzamelt. Hier zie je ook problemen met het downloaden en installeren van de toolchain. |
| 3. Tijdens het uitvoeren in het spel | `Player.log` in de gegevensmap van het spel | Onder andere `WasmAccessDeniedException`, `TrapException` en `No WasmModuleAsset found` | Meldingen over toegangscontroles, overschrijdingen van het rekenbudget, beveiligingscontroles, ontbrekende modules, wereldrechten en netwerkproblemen, plus je eigen uitvoer van `Debug.Log`. |

Doorloop de controles in deze volgorde. Een script met fouten in de validator komt ook niet door de CCK-build. Als de eerste twee controles slagen en het script toch niets doet in het spel, kijk dan in het logbestand van het spel.

## ChilloutVR-controles (CVR-codes)

De validator geeft deze codes terug met `source: "cvr"`. Elke code heeft een vaste betekenis. In de automatische modus geldt per controle het eerste ernstniveau in de tabel. Kies je een contenttype (`world`, `prop` of `avatar`), dan geldt voor de controles op het contenttype (`CVR0101` tot en met `CVR0104`) het tweede niveau.

| Code | Ernst | Betekenis | Oplossing |
| --- | --- | --- | --- |
| `CVR0001` | Error | Bij `{` `(` `[` ontbreekt een bijbehorend haakje, of een tekenreeks, geïnterpoleerde tekenreeks, tekenliteral of blokcommentaar is niet afgesloten. | Sluit het haakje, de literal of het commentaar af op de plek die de melding aanwijst. Vaak verdwijnen daarmee ook de fouten die erop volgen. |
| `CVR0002` | Error | Een `using` voor een naamruimte die in de sandbox ontbreekt, zoals `System.IO`, `System.Net` of `System.Runtime.InteropServices`. | Verwijder de `using` en de code die deze nodig heeft. Zie [Niet beschikbaar](api/not-exposed.md) voor alternatieven. |
| `CVR0003` | Error | Een type dat in de sandbox ontbreekt, zoals `UnityEngine.Application` of `System.IO.File`. | Gebruik een alternatief met een binding, bijvoorbeeld `FileStorage` in een wereld in plaats van `File`. |
| `CVR0004` | Error | `[DllImport]`. De module kan geen native bibliotheken laden. | Verwijder het attribuut. De module biedt geen ondersteuning voor native interop. |
| `CVR0005` | Warning | Reflectie via `Activator.CreateInstance`, `Type.GetType`, `.GetMethod(`, `Reflection.Emit` of `dynamic`. De standaardbuild stelt `IlcDisableReflection` in. | Gebruik een `switch` of een tabel met delegates. Je kunt ook `enableReflection` aanzetten op de `CCKWasmProjectDescriptor`, waardoor de module groter wordt. |
| `CVR0006` | Error | Een klasse erft van `MonoBehaviour`. | Laat de klasse erven van `WasmScripting.WasmBehaviour`. |
| `CVR0007` | Warning | Geen enkele klasse in het bestand erft van `WasmBehaviour`. Daardoor vindt de CCK tijdens de build niets om uit te voeren. | Voor een hulpbestand is dat prima. Laat de scriptklasse anders erven van `WasmBehaviour`. |
| `CVR0008` | Warning | Een `WasmBehaviour`-klasse of een type met `[WasmSerialized]` mist `partial`. | Declareer de klasse met `public partial class`. Bij een `WasmBehaviour` mislukt de compilatie ook met `CS0260`. |
| `CVR0009` | Warning | Een Unity-gebeurtenis die WASM nooit doorgeeft, zoals `OnGUI` of `OnApplicationQuit`. Op `WasmBehaviour` staat daarvoor een lege stub. | Verplaats de logica naar een gebeurtenis die WASM wel doorgeeft. Zie [Gebeurtenissen](events.md). |
| `CVR0010` | Info | Somt de Unity-gebeurtenissen op die het script implementeert. | Controleer of alle verwachte gebeurtenissen in de lijst staan. Een verkeerd gespelde naam ontbreekt. |
| `CVR0011` | Info | Somt de spelgebeurtenissen op die het script implementeert. | Zie `CVR0010`. |
| `CVR0012` | Error | Een aanroep naar een lid van een CVR API-type dat ontbreekt in de CCK-stubs. De melding toont de beschikbare methoden en de beste overeenkomst. | Gebruik een van de genoemde methoden. |
| `CVR0013` | Warning | Een lid van een Unity-type met een binding dat de bindingklasse van het spel niet beschikbaar stelt. De melding toont de beste overeenkomst. | Corrigeer de typefout of kies een lid met een binding uit [Beschikbare bindings](api/bindings-surface.mdx). |
| `CVR0014` | Warning | Een lokale variabele heeft een type zonder binding dat ook niet in de CCK staat of in het script is gedeclareerd. | Voeg de ontbrekende `using` toe of controleer het type door al je scripts samen te versturen (zie `CS0246` hieronder). |
| `CVR0015` | Warning | Hetzelfde probleem, maar dan bij een veld. | Zie `CVR0014`. |
| `CVR0016` | Info | Een privéveld zonder `[WasmSerialized]`. De waarde blijft niet bewaard bij serialisatie. | Voeg `[WasmSerialized]` toe als de waarde bewaard moet blijven. Anders kun je de melding negeren. Zie [Serialisatie](serialization.md). |
| `CVR0017` | Warning | Een UI-type zonder eigen bindingklasse, zoals `UnityEngine.UI.Button` of `TMP_InputField`. | Koppel de UI via permanente UnityEvents in de Inspector aan het script. Roep de methoden van het UI-type nergens in het script aan. |
| `CVR0018` | Info | Een openbare, niet-statische methode met retourtype `void` en hooguit één argument die geen gebeurtenis afhandelt. Als een UnityEvent de methode aanroept, heeft die `[ExternallyVisible]` nodig. | Voeg `[ExternallyVisible]` toe aan elke methode die een knop, schakelaar of `CVRInteractable` aanroept. |
| `CVR0019` | Warning | `[ExternallyVisible]` staat op een methode die niet openbaar is. | Maak de methode `public`. |
| `CVR0020` | Warning | `[ExternallyVisible]` staat op een methode met meer dan één argument. Permanente aanroepen geven nul of één argument door. | Gebruik één argument van het type `int`, `float`, `string`, `bool` of `Object`. |
| `CVR0021` | Warning | Een methode die je noemt in `TriggerScriptEvent("Name")` of `SendCustomEvent("Name")` mist `[ExternallyVisible]`. Daardoor is de methode niet op naam te vinden. | Voeg `[ExternallyVisible]` toe. |
| `CVR0101` | Warning, Error | Een prop of avatar gebruikt een API die alleen in werelden werkt. De API laadt, doet niets en geeft standaardwaarden terug. | Zet de code binnen `#if CVR_SCRIPTING_CONTEXT_WORLD` of verplaats de logica naar een wereld. |
| `CVR0102` | Warning, Error | Dit componenttype wordt uit dit contenttype verwijderd. Daardoor vindt `GetComponent` geen component van dat type. | Kies een component die op de toelatingslijst voor het contenttype staat. |
| `CVR0103` | Info, Error | Een API werpt in dit contenttype een uitzondering op. In de huidige build gebeurt dat bij elk lid met een toegangscontrole in een avatarscript. | Vermijd de aanroep in dit contenttype. Zie [Rechten](permissions.md). |
| `CVR0104` | Info, Warning | Een component blijft alleen op je eigen avatar aanwezig. | Houd er rekening mee dat de component ontbreekt op de kopieën die andere spelers zien. |
| `CVR0105` | Info, Warning | Slechts enkele overloads van een lid zijn gebonden voor props en avatars. In de huidige build is er geen lid waarbij dit voorkomt. | Gebruik de overload die op de typepagina staat of verplaats de aanroep naar een wereldscript. |

Het antwoord geeft `success` de waarde false zodra een van beide bronnen een fout meldt. De CVR-controles lezen één bestand tegelijk. Een type dat je in een ander script declareert, levert dus `CVR0014` of `CVR0015` op, tenzij je alle bestanden samen meestuurt in `files`.

## C#-compileerfouten

De meldingen van `roslyn` komen uit een compilatie met de CCK WASM-module. Daardoor krijg je dezelfde fouten als in Unity tijdens de CCK-build. In de tabel staan meldingen die makers vaak tegenkomen, met de tekst uit de validator en de oorzaak in ChilloutVR.

| Code | Melding (ingekort) | Oorzaak in ChilloutVR | Oplossing |
| --- | --- | --- | --- |
| `CS0260` | Missing partial modifier on declaration of type 'Hello'; another partial declaration of this type exists | De brongenerator van de CCK genereert een tweede `partial`-declaratie voor elke `WasmBehaviour`. Die dient voor serialisatie en het doorgeven van gebeurtenissen. | Schrijf `public partial class Hello : WasmBehaviour`. |
| `CS1061` | 'Transform' does not contain a definition for 'positon' | Een typefout of een lid dat in de shim-assemblies ontbreekt. Je krijgt ook `CVR0013` met een suggestie. | Gebruik het voorgestelde lid of kijk bij [Beschikbare bindings](api/bindings-surface.mdx). |
| `CS0117` | 'Networking' does not contain a definition for 'SendMesage' | Een statisch lid dat ontbreekt op het CVR API-type. Je krijgt ook `CVR0012`, met de beschikbare methoden. | Kies een methode uit die lijst. |
| `CS0246` | The type or namespace name 'DoorController' could not be found | Een ontbrekende `using` of een type uit een ander script dat de compiler niet heeft meegenomen. | Voeg de `using` toe. Stuur in de validator elk script mee in `files`. Zorg in Unity dat het andere script op een `WasmBehaviour` in de hiërarchie staat of is opgenomen in `includedScripts` op de `CCKWasmProjectDescriptor`. Hulpklassen die geen behaviours zijn, moet je daar opnemen. |
| `CS0103` | The name 'Application' does not exist in the current context | Een niet-gedeclareerde variabele of een Unity-type dat in de shim ontbreekt. De Unity-editor kan het script zelf compileren, maar de WASM-compilatie loopt vast. Bij typen die buiten de sandbox vallen, krijg je ook `CVR0003`. | Declareer de variabele of gebruik een type met een binding. |
| `CS0029` | Cannot implicitly convert type 'string' to 'int' | Een typefout, vaak doordat het werkelijke retourtype van een CVR-methode afwijkt van wat je verwachtte. | Controleer de signatuur bij [CVR-hostfuncties](api/cvr-bindings.md) en zet de waarde expliciet om. |
| `CS0115` | 'Hello.Update()': no suitable method found to override | De runtime vindt Unity-gebeurtenissen op `WasmBehaviour` op naam. Je hoeft geen methode te overschrijven. | Verwijder `override` en schrijf `void Update()`. |
| `CS7036` | There is no argument given that corresponds to the required parameter 'id' of 'MonoBehaviour.MonoBehaviour(long)' | De klasse erft van `MonoBehaviour`, dat in de shim geen constructor zonder parameters heeft. Je krijgt ook `CVR0006`. De fout treedt ook op bij een type met `[WasmSerialized]` dat alleen een constructor met parameters heeft. De gegenereerde code roept namelijk `new T()` aan. | Laat de klasse erven van `WasmBehaviour` of voeg een openbare constructor zonder parameters toe aan het geserialiseerde type. |
| `CS0122` | 'Data.Data()' is inaccessible due to its protection level | Een privéconstructor zonder parameters op een type met `[WasmSerialized]`. Je krijgt ook `WASM0001`. | Maak de constructor openbaar. |
| `WASM0001` | Class 'Hello' must have an accessible parameterless constructor | De brongenerator van de CCK meldt dat de constructor zonder parameters van een `WasmBehaviour` of een type met `[WasmSerialized]` niet toegankelijk is. Het spel maakt behaviours aan met `new T()`. | Verwijder de constructor of maak hem openbaar. Zet de initialisatiecode in `Awake` of `Start` en houd de constructor vrij van die logica. |

Waarschuwingen zoals `CS0169` (een veld wordt nergens gebruikt) houden de build niet tegen. `WASM0001` is de enige meldingscode die de brongenerator in versie 0.0.86 van de CCK WASM-module definieert.

## Buildfouten in Unity [#build-errors-in-unity]

Wanneer je content bouwt of uploadt, verzamelt de CCK de scripts, installeert zo nodig de toolchain en voert `dotnet publish` uit. In [Buildproces](build-pipeline.md) lees je welke stappen de CCK doorloopt en welk project daarbij wordt gegenereerd.

De voortgangsbalk toont de huidige stap. Bij "Installing .NET SDK", "Installing WASI SDK" en "Installing CCK Wasm Module" downloadt de CCK eenmalig bestanden naar `ChilloutVR/CVRBuildTools/` in je map voor lokale toepassingsgegevens. "Compiling Wasm" met "Compiling Scripts" betekent dat de compilatie bezig is. Bij "Importing Compiled Wasm Module" is de compilatie klaar.

`WasmBuildUtility` in `Assembly-CSharp-Editor.dll` leest de standaarduitvoer en de standaardfoutuitvoer van de compiler regel voor regel. Een regel met `: warning ` wordt gelogd als waarschuwing. Elke regel met `: error ` telt als fout, ongeacht de code. Dat geldt dus ook voor `error CS`, `error NETSDK` en `error WASM0001` van de brongenerator. De build mislukt zodra de CCK een foutregel leest of als `dotnet publish` stopt met een afsluitcode anders dan 0. De CCK werpt dan een `WasmCompilationException` op met de afsluitcode en alle uitvoerregels behalve de waarschuwingen. Daarna verschijnt het venster "Script Compilation Failed" met de tekst "Check logs for more info." De oorzaak staat in de rode regels en de tekst van de uitzondering.

```text
<project>/Assets/Scripts/Door.cs(12,19): error CS1061: 'Transform' does not contain a definition for 'positon' and no accessible extension method 'positon' accepting a first argument of type 'Transform' could be found [<project>/Library/CCKWasmBuilds/<id>/WasmModule.csproj]
WasmCompilationException: Failed To Compile Wasm. dotnet publish exited with code <code>.
<every output line that is not a warning>
```

Zoek de code op in de tabellen hierboven of plak het script in de validator. Die meldt dezelfde fout met het bijbehorende regel- en kolomnummer.

Gewone uitvoerregels verschijnen alleen in de Console als je "Verbose Wasm Build" aanzet op het tabblad Settings van het CCK-bouwpaneel. Als de build mislukt, staan die regels ook in de tekst van de uitzondering. Slaagt de compilatie, maar ontbreekt `Assets/WasmModule.wasm` nog steeds of mislukt het importeren? Dan stopt de build met een `FileNotFoundException` waarin de bestandsnaam staat.

Vóór CCK 4.0.3-Preview.2-WASM telden alleen regels met `error CS` en `error NETSDK` als fout en negeerde de CCK de afsluitcode. Bij `WASM0001` ging de build daardoor door met het bestand `Assets/WasmModule.wasm` dat er al stond. Content uit een oudere CCK-build kan dus een verouderde module bevatten of helemaal geen module hebben. Bouw opnieuw met de huidige CCK als je scriptwijziging in het spel geen effect heeft of als je `No WasmModuleAsset found` in het logbestand ziet.

Bij downloadproblemen zie je `Failed to install .NET SDK 10.0.100-preview.5.25277.114`, `Failed to install WASI SDK 25.0` of `Failed to install latest CCK Wasm Module`. Daarna volgen de uitzondering (meestal een netwerkfout tijdens het downloaden) en hetzelfde venster. Controleer of de editor `dot.net`, `github.com` en `files.chilloutvr.net` kan bereiken en bouw opnieuw. De CCK controleert de afsluitcode van het .NET-installatiescript en van de aanroep van `tar` die de WASI SDK uitpakt. Bij een mislukte opdracht krijg je een uitzondering met de opdracht, de afsluitcode en de uitvoer. Laat een mislukte installatie een onbruikbare map achter? Verwijder dan `local-dotnet` in `CVRBuildTools` en bouw opnieuw. Doe hetzelfde voor `wasi-sdk` of `CCKWasmModule` als het probleem in die map zit. De CCK installeert de toolchain alleen in Unity-editors op Windows en Linux. Loopt de eerste build vast of krijg je `NETSDK1005`? Zie [de sectie over buildproblemen bij Problemen oplossen](troubleshooting.md#build-time).

Tijdens de build schrijft de CCK ook één regel met `[RewireUnityEvents]` per permanente UnityEvent-aanroep die op een script is gericht, bijvoorbeeld `Door.Open() -> TriggerScriptEvent`. Doet een knop niets? Zoek dan de methode die de knop aanroept. Een regel die eindigt op `-> no-op (disabled)` of een waarschuwing met `Unhandled argument mode` geeft de oorzaak aan. Bij [Unity-gebeurtenissen omleiden](unity-events-rewiring.md) lees je hoe die omleiding werkt.

In de testmodus van de CCK draait de module in de editor en verschijnt de uitvoer van `Debug.Log` in de Unity Console. Zo kun je snel iets controleren. Test het ook in het spel, want daar werken eigenaarschap en toegangscontroles anders, vooral bij avatarscripts. Bij [Rechten](permissions.md) lees je waarom.

## Debuggen in het spel

Zodra de content in het spel geladen is, komt alles wat de host en je script melden in het logbestand van Unity terecht. [Logbestanden van het spel](/logs/) beschrijft het logbestand in het algemeen. Hieronder lees je wat WASM-scripts erin achterlaten.

### Waar het logbestand staat [#where-the-log-is]

De huidige build schrijft `Player.log` naar de map waar Unity permanente gegevens bewaart. Voor ChilloutVR is dat de map `ChilloutVR\ChilloutVR` onder `AppData\LocalLow`. Het spel verwijst er in zijn eigen foutmeldingen naar als `AppData\LocalLow\ChilloutVR\ChilloutVR\player.log`.

| Systeem | Map |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux met Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` in de Steam-bibliotheek waarin het spel staat |

Elke keer dat je het spel start, maakt Unity een nieuw `Player.log` aan en hernoemt het vorige bestand naar `Player-prev.log`. Pak het logbestand er dus bij voordat je het spel opnieuw start. Heb je het al één keer opnieuw gestart? Dan staat de sessie met het probleem in `Player-prev.log`. Na een tweede herstart is die sessie weg.

### De map met logbestanden openen

Open Settings in het hoofdmenu, kies Support en druk op "Open Logs Folder". In Windows opent de Verkenner met `Player.log` geselecteerd. Onder Proton opent de knop de Verkenner van Wine, waardoor je eigen bestandsbeheerder mogelijk niet opengaat. Je kunt dan makkelijker rechtstreeks naar de map hierboven gaan.

### Hoe het logbestand eruitziet

Als het spel zelf een melding schrijft, staan de tijd en de meldende methode in de regel. Een voorbeeld is `2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.` Regels van de Unity-klasse `Debug` hebben geen tijdstempel en worden vaak gevolgd door een paar regels van een stacktrace.

`Debug.Log`, `Debug.LogWarning` en `Debug.LogError` hebben in elk contenttype een binding en geven je tekst ongewijzigd door aan `Debug.Log`, `LogWarning` en `LogError` van Unity. De regel vermeldt niet welk script hem schreef. Begin elke melding daarom met een herkenbaar label waarop je kunt zoeken, zoals `[Door]`. Log ook de waarden waar je script van afhankelijk is, zoals de eigenaarscontext, speler-ID's en het resultaat van `WorldPermissions.CurrentPermissions`. Zo zie je met welke waarden het script werkte toen je melding verscheen. Een melding als "got here" laat alleen zien welke regel het script bereikt heeft.

Als een binding een uitzondering opwerpt, logt de host `<import> threw <ExceptionType>, dispatching to the wasm module to handle.` met de volledige uitzondering. Daarna geeft de host de uitzondering door aan je script, waar je die kunt opvangen. Aan de importnaam (bijvoorbeeld `FileStorage_fn_FileExists_1`) zie je welke API de fout gaf. Vangt het script de uitzondering niet op, dan verschijnt de melding meestal meteen nog een keer, met een hexadecimaal adres ervoor.

### Logregels om op te zoeken [#log-lines-to-search-for]

| Zoek op | Betekenis | Wat je kunt doen |
| --- | --- | --- |
| `Scene loaded, setting up Wasm scripting for all objects.` | Het spel initialiseert de module van de wereld. | Ontbreekt de melding in een wereld met scripts, dan heeft de wereld geen `WasmVMAnchor`. Bouw de wereld opnieuw. |
| `Registering wasm for` | Het spel initialiseert een prop of avatar met een module. | Ontbreekt de melding, dan is de prop of avatar zonder module geüpload. |
| `No WasmModuleAsset found on` | De content heeft een `WasmVMAnchor` zonder module. Er draait geen enkel script op. | Bouw opnieuw met de huidige CCK en los elke fout op die deze meldt (zie hierboven). |
| `World processing was done late, WASM will not be available for this world.` | De host heeft de WASM-initialisatie voor de hele wereld overgeslagen. | Ga de wereld opnieuw in. De oorzaak ligt bij het laden van de wereld. |
| `requires Self scope, the target object is ExternalContent` | `WasmAccessDeniedException`. Het script probeerde te schrijven naar een object buiten het eigen hoofdobject. | Wijzig alleen objecten onder je eigen hoofdobject. Zie [Rechten](permissions.md). |
| `requires Self owner context, this script runs as Other` | De aanroep werkt alleen op de client van de eigenaar, bijvoorbeeld die van de speler die de prop heeft gespawnd. | Controleer eerst `WasmUtils.GetOwnerContext()` of stuur een netwerkbericht naar de eigenaar. |
| `this script runs as None` | Een avatarscript deed een aanroep met een toegangscontrole. In de huidige build mislukken al die aanroepen. | Gebruik in avatarscripts alleen aanroepen zonder toegangscontrole of verplaats de logica naar een prop of wereld. |
| `File Storage API is currently not permitted.` | Een wereld riep `FileStorage` aan voordat de gebruiker toestemming gaf. | Vraag het toegangsrecht aan met `WorldPermissions.Request` en wacht op `OnWorldPermissionsChanged`. Zie [Wereldrechten](world-permissions.md). |
| `only https protocol is allowed in http api` | Een aanvraag voor wereldrechten bevatte een adres zonder HTTPS. | Gebruik alleen adressen die beginnen met `https://`. |
| `WasmVM threw a trap exception:` | Een WASM-trap bij het aanmaken of laden van een behaviour. Het spel markeert de VM als gecrasht, waardoor die geen gebeurtenissen meer ontvangt. | Lees de melding. Houd `Awake`, `Start` en de initialisatie van velden kort en vang daar uitzonderingen op. |
| `TrapException` | Een WASM-trap tijdens een gebeurtenis. De aanroep overschreed het [rekenbudget](limits.md#compute-budget), of de gastmodule liep tegen een niet-opgevangen uitzondering of ongeldige geheugentoegang aan. De VM blijft draaien, dus de fout kan zich herhalen. | Verdeel zwaar werk over meerdere frames en vang verwachte uitzonderingen op. |
| `WasmInvalidHandleException` met `is stale` | Het script gebruikte een object dat al was vernietigd. | Controleer `obj.IsDestroyed()` voordat je een opgeslagen referentie gebruikt. |
| `InvalidOperationException` met `capped at 1000`, `must be a finite number`, `Uninitialized texture creation is not allowed`, `Texture dimensions are out of range` of `Global shader properties must use an id` | Een beveiligingscontrole heeft de argumenten afgekeurd. | Gebruik waarden die aan de [beveiligingscontroles](limits.md#guards) voldoen. |
| `NotImplementedException` | De binding bestaat, maar is in deze build nog niet geïmplementeerd. | Kies een andere aanpak. Zie [CVR-hostfuncties](api/cvr-bindings.md). |
| `Purposely crashing the WasmVM.` | Het script riep `WasmUtils.CrashVM()` aan. | Deze melding hoort bij een opzettelijke crash. |
| `No WasmBehaviour Exists With Id:` | De content vraagt om een behaviour die de module niet bevat. Meestal is de module ouder dan de scène. | Bouw opnieuw zodat de module en de content bij elkaar passen. |
| `Destroying the wrapper.` | Het aanmaken van een instantie van een object met scripts mislukte. De host heeft het object verwijderd. | Lees de uitzondering die volgt. |
| `Failed to stub unresolved import` | De module importeert een functie waarvoor de host geen stub kon aanmaken. | Bouw opnieuw met de huidige CCK. |
| `Failed to load cached Wasm module` of `Failed to cache Wasm module for asset` | Er ging iets mis met de modulecache. De host compileert de module alsnog vanuit de bundel. | Deze melding op zichzelf kun je negeren. |
| `[Outbound] Dropped` | Bij het versturen van een groep netwerkberichten trad een uitzondering op. De berichten zijn verloren gegaan. | Verstuur minder berichten en kijk bij [Netwerkcommunicatie](networking.md). |

Sommige problemen laten geen spoor achter in het logbestand. Een aanroep die alleen in werelden werkt, doet niets in een prop of avatar. Een netwerkbericht van meer dan 8113 bytes of een bericht dat niet meer in de wachtrij van 256 KB past, wordt zonder logregel weggegooid. En een UnityEvent roept een methode zonder `[ExternallyVisible]` nooit aan. Gebruik in die gevallen de validator en je eigen herkenbare `Debug.Log`-regels om de oorzaak te vinden.

## Voor AI-assistenten [#for-ai-assistants]

Schrijf je als AI-assistent een ChilloutVR-script voor iemand, volg dan steeds deze stappen.

1. Vraag of bepaal voor welk contenttype het script bedoeld is (wereld, prop of avatar). Daar hangt van af welke API's werken.
2. Gebruik alleen gedocumenteerde API's. Controleer elk lid van CVR en Unity in de verkenner bij [Beschikbare bindings](api/bindings-surface.mdx), bij [CVR-hostfuncties](api/cvr-bindings.md) of in de validator. Verzin geen API's, overloads of hulpfuncties.
3. Kun je cvr.wiki bereiken? Valideer dan het script met de tool `validate_script` op de MCP-server op `https://cvr.wiki/api/mcp` of doe een verzoek met `POST https://cvr.wiki/api/validate`. Geef in `User-Agent` de naam van je client op en stel `target` in op het contenttype. Stuur scripts die naar elkaar verwijzen samen in `files`. Los alle meldingen met het niveau Error op en controleer opnieuw tot `success` true is. Als `compiler` de waarde `unavailable` heeft, zeg dan dat je de C#-compilatie niet kon controleren.
4. Kun je cvr.wiki niet bereiken, blijf het dan niet proberen. Veel AI-sandboxes laten alleen sites op een vaste toelatingslijst toe. Een verzoek aan een andere site komt dan niet buiten je omgeving. Geef de gebruiker het script en vraag of die het in de [Scriptvalidator](validator.mdx) wil plakken en eventuele fouten wil doorsturen. Op claude.ai kan de gebruiker ook `cvr.wiki` aan de toegestane domeinen toevoegen in de instellingen, of `https://cvr.wiki/api/mcp` als eigen connector toevoegen.
5. Lees ook de waarschuwingen. Bij `CVR0101`, `CVR0102` en `CVR0103` compileert het script, maar doet het niets of loopt het vast in een bepaald contenttype. `CVR0018` en `CVR0021` wijzen op ontbrekende `[ExternallyVisible]`.
6. Vertel de gebruiker op basis van de `summary` in welke contenttypen het script werkt en wat er nodig is in de Inspector (UnityEvent-koppelingen, `includedScripts`, wereldrechten).

Meldt de gebruiker dat het script compileert maar in het spel niet werkt, vraag dan om het logbestand.

1. Vraag om welk contenttype het gaat (wereld, prop of avatar), of de gebruiker eigenaar is (de prop heeft gespawnd of de wereld heeft geüpload), wat de gebruiker verwachtte en wat er werkelijk gebeurde.
2. Leg uit hoe de gebruiker het logbestand kan vinden met het bericht hieronder.
3. Zoek in het logbestand op de regels in de [tabel hierboven](#log-lines-to-search-for), de labels van je eigen `Debug.Log`-meldingen en de namen van je klassen en methoden.
4. Vind je niets in het logbestand, voeg dan herkenbare `Debug.Log`-regels toe rond het deel dat misgaat. Valideer het script opnieuw en vraag om een nieuw logbestand.

```text
Could you send me the game log so I can see what the script is doing?

1. In ChilloutVR, open the main menu, go to Settings, choose Support, and press "Open Logs Folder".
   On Linux with Proton, open this folder in your Steam library instead:
   steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/
   (On Windows it is %USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\)
2. Send me Player.log. If you restarted the game after the problem happened, send Player-prev.log instead.
   Please do this before restarting the game again, because each launch replaces the old log.

Also tell me:
- Is the script on a world, a prop or an avatar, and did you upload or spawn it yourself?
- What did you expect to happen, and what happened instead?
```

De validator kan de scène, de koppelingen in de Inspector en andere spelers niet zien. Zeg pas dat een script werkt als je meer hebt gecontroleerd dan of het compileert. Raad alleen API's aan die je in de verkenner bij Beschikbare bindings of in de validator hebt gevonden. Citeer uit het logbestand alleen de regels die bij het probleem horen.

## Zie ook

Bij de [Scriptvalidator](validator.mdx) vind je de editor en de API-naslag. [Problemen oplossen](troubleshooting.md) groepeert veelvoorkomende fouten op symptoom. [Buildproces](build-pipeline.md) legt uit hoe de build verloopt. De regels achter de logmeldingen vind je bij [Limieten](limits.md), [Rechten](permissions.md), [Levenscyclus tijdens het uitvoeren](runtime-lifecycle.md) en [Netwerkcommunicatie](networking.md). [Scripts schrijven met AI](ai-assisted-authoring.md) bevat instructies voor AI-tools.
