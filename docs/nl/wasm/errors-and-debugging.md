---
title: Compileerfouten en foutopsporing
description: Foutopsporing bij WASM-scripts voor ChilloutVR aan de hand van validatorcodes, buildfouten in Unity en logregels uit het spel.
tags: [wasm, troubleshooting, validator, debugging, ai]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "bd832f3ae8cf"
---

Bij een WASM-script kunnen problemen op drie momenten aan het licht komen. De scriptvalidator op cvr.wiki rapporteert codes van de C#-compiler (`CS` en `WASM`) en van ChilloutVR (`CVR`). De Unity Console toont fouten die optreden wanneer de CCK de module bouwt, terwijl `Player.log` vastlegt wat er tijdens het uitvoeren in het spel gebeurt. Los eerst alle fouten uit de validator op en raadpleeg daarna de Unity Console voor eventuele buildfouten. Compileert het script maar werkt het niet in het spel, bewaar dan `Player.log` voordat het spel opnieuw wordt gestart.

## Foutmeldingen per fase [#where-errors-come-from]

Op weg naar het spel doorloopt een script drie controles, die hun meldingen elk op een andere plek tonen.

| Fase | Locatie van de melding | Codes en herkenbare tekst | Gemelde problemen |
| --- | --- | --- | --- |
| 1. Validator | De [Scriptvalidator](validator.mdx), `POST https://cvr.wiki/api/validate` of de MCP-tool `validate_script` | `CS####`, `WASM####` (bron `roslyn`) en `CVR####` (bron `cvr`) | De validator compileert het script met versie 0.0.86 van de WASM-module van de CCK en de bijbehorende brongenerator. Daarnaast toetst hij de ChilloutVR-regels, waaronder API’s zonder binding, aanroepen in props en avatars die alleen in werelden werken, componenten die het spel verwijdert en ontbrekende `partial` of `[ExternallyVisible]`. |
| 2. CCK-build in Unity | De Unity Console en vervolgens het dialoogvenster “Script Compilation Failed” | `error CS`, `error NETSDK`, `error WASM`, `WasmCompilationException` | Dezelfde compileerfouten, nu voor alle scripts die de CCK bij de build verzamelt, plus problemen bij het downloaden en installeren van de toolchain. |
| 3. Uitvoering in het spel | `Player.log` in de gegevensmap van het spel | Onder meer `WasmAccessDeniedException`, `TrapException` en `No WasmModuleAsset found` | Meldingen over toegangscontroles, overschrijding van het rekenbudget, beveiligingscontroles, ontbrekende modules, wereldrechten en netwerkproblemen, plus de uitvoer van `Debug.Log` uit het script. |

Doorloop de controles in deze volgorde. Een script met fouten in de validator komt evenmin door de CCK-build. Als beide controles slagen en het script in het spel toch geen effect heeft, biedt alleen het logbestand van het spel nog aanknopingspunten.

## ChilloutVR-controles (CVR-codes) [#chilloutvr-checks-cvr-ids]

Elke code die de validator teruggeeft met `source: "cvr"`, heeft een vaste betekenis. In de automatische modus geldt het eerste ernstniveau in de tabel. Zodra een contenttype is geselecteerd (`world`, `prop` of `avatar`), geldt voor de bijbehorende controles (`CVR0101` tot en met `CVR0104`) het tweede ernstniveau.

| Code | Ernstniveau | Betekenis | Oplossing |
| --- | --- | --- | --- |
| `CVR0001` | Error | De haakjes `{` `(` `[` zijn niet in balans, of een tekenreeks, geïnterpoleerde tekenreeks, tekenliteral of blokcommentaar is niet afgesloten. | Sluit het haakje, de literal of het commentaar af waar de melding naar verwijst. Vaak verdwijnen dan ook de volgende fouten. |
| `CVR0002` | Error | Een `using` verwijst naar een naamruimte die de sandbox niet biedt, bijvoorbeeld `System.IO`, `System.Net` of `System.Runtime.InteropServices`. | Verwijder de `using` en de code die de naamruimte nodig heeft. Zie [Niet beschikbaar](api/not-exposed.md) voor vervangers. |
| `CVR0003` | Error | Het script gebruikt een type dat de sandbox niet biedt, zoals `UnityEngine.Application` of `System.IO.File`. | Gebruik een alternatief met een binding. Gebruik in een wereld bijvoorbeeld `FileStorage` ter vervanging van `File`. |
| `CVR0004` | Error | Het script gebruikt `[DllImport]`, terwijl de module geen native bibliotheken kan laden. | Verwijder het attribuut, omdat de module geen native interop ondersteunt. |
| `CVR0005` | Warning | Het script gebruikt reflectie via `Activator.CreateInstance`, `Type.GetType`, `.GetMethod(`, `Reflection.Emit` of `dynamic`. De standaardbuild stelt `IlcDisableReflection` in. | Vervang de reflectie door een `switch` of een tabel met delegates, of zet `enableReflection` aan op de `CCKWasmProjectDescriptor` als een grotere module aanvaardbaar is. |
| `CVR0006` | Error | Een klasse heeft `MonoBehaviour` als basisklasse. | Gebruik `WasmScripting.WasmBehaviour` als basisklasse. |
| `CVR0007` | Warning | Doordat geen enkele klasse in het bestand van `WasmBehaviour` erft, vindt de CCK tijdens de build geen scriptklasse om uit te voeren. | Bij een hulpbestand is geen aanpassing nodig. Laat anders de scriptklasse erven van `WasmBehaviour`. |
| `CVR0008` | Warning | Bij een klasse van het type `WasmBehaviour` of een type met `[WasmSerialized]` ontbreekt `partial`. | Declareer de klasse met `public partial class`. Bij een `WasmBehaviour` leidt dit probleem ook tot compileerfout `CS0260`. |
| `CVR0009` | Warning | WASM geeft de Unity-gebeurtenis nooit door, zoals bij `OnGUI` of `OnApplicationQuit`. Daarvoor heeft `WasmBehaviour` een lege stub. | Verplaats de logica naar een gebeurtenis die WASM wel doorgeeft. Zie [Gebeurtenissen](events.md). |
| `CVR0010` | Info | De melding vermeldt welke Unity-gebeurtenissen het script implementeert. | Er is geen correctie nodig. Controleer of alle verwachte gebeurtenissen in de lijst staan, want bij een spelfout in de naam ontbreekt de gebeurtenis. |
| `CVR0011` | Info | De melding vermeldt welke spelgebeurtenissen het script implementeert. | Dezelfde controle geldt als bij `CVR0010`. |
| `CVR0012` | Error | Het aangeroepen API-element ontbreekt in de CCK-stubs voor het CVR-type. De melding toont de beschikbare methoden en de naam die het best overeenkomt. | Gebruik een methode uit de lijst en verzin geen hulpfuncties. |
| `CVR0013` | Warning | De bindingklasse van het spel biedt het gebruikte API-element van een Unity-type met bindings niet aan. De melding geeft de naam die het best overeenkomt. | Corrigeer de typefout of kies een API-element met een binding uit [Beschikbare bindings](api/bindings-surface.mdx). |
| `CVR0014` | Warning | Het type van een lokale variabele heeft geen binding, komt niet voor in de CCK en is ook niet in het script gedeclareerd. | Voeg de ontbrekende `using` toe of controleer het type door alle scripts samen te versturen (zie `CS0246` hieronder). |
| `CVR0015` | Warning | Dezelfde melding over het type geldt hier voor een veld. | Volg dezelfde aanpak als bij `CVR0014`. |
| `CVR0016` | Info | De waarde van een privéveld zonder `[WasmSerialized]` blijft bij serialisatie niet behouden. | Voeg `[WasmSerialized]` toe als de waarde bewaard moet blijven. In andere gevallen kan de melding worden genegeerd. Zie [Serialisatie](serialization.md). |
| `CVR0017` | Warning | Een UI-type als `UnityEngine.UI.Button` of `TMP_InputField` heeft geen eigen bindingklasse. | Koppel de UI in de Inspector aan het script via opgeslagen UnityEvent-aanroepen en roep de methoden van het UI-type niet aan vanuit het script. |
| `CVR0018` | Info | Een openbare, niet-statische methode met retourtype `void` en hoogstens één argument handelt geen gebeurtenis af. Als een UnityEvent de methode aanroept, is `[ExternallyVisible]` vereist. | Voeg `[ExternallyVisible]` toe aan iedere methode die een knop, schakelaar of `CVRInteractable` aanroept. |
| `CVR0019` | Warning | Het attribuut `[ExternallyVisible]` staat op een methode die niet openbaar is. | Maak de methode `public`. |
| `CVR0020` | Warning | De methode met `[ExternallyVisible]` heeft meer dan één argument, terwijl opgeslagen aanroepen nul of één argument doorgeven. | Gebruik één argument van het type `int`, `float`, `string`, `bool` of `Object`. |
| `CVR0021` | Warning | Bij een methode waarvan de naam in `TriggerScriptEvent("Name")` of `SendCustomEvent("Name")` staat, ontbreekt `[ExternallyVisible]`. Daardoor kan de runtime de methode niet op naam vinden. | Voeg `[ExternallyVisible]` toe. |
| `CVR0101` | Warning, Error | Een prop- of avatarscript gebruikt een API die alleen in werelden beschikbaar is. Het script laadt, maar de aanroep heeft geen effect en geeft standaardwaarden terug. | Plaats de code binnen `#if CVR_SCRIPTING_CONTEXT_WORLD` of verplaats de logica naar een wereld. |
| `CVR0102` | Warning, Error | Het spel verwijdert dit type component uit het gekozen contenttype, waardoor `GetComponent` die component nooit vindt. | Gebruik een component op de toelatingslijst voor het contenttype. |
| `CVR0103` | Info, Error | De API-aanroep leidt in dit contenttype tot een uitzondering. In de huidige build geldt dat voor elk API-element met een toegangscontrole in een avatarscript. | Vermijd de aanroep in dit contenttype. Zie [Rechten](permissions.md). |
| `CVR0104` | Info, Warning | Het spel behoudt de component alleen op de lokale avatar. | Houd er rekening mee dat de component op de kopieën van andere spelers ontbreekt. |
| `CVR0105` | Info, Warning | Slechts een deel van de overloads van een API-element heeft een binding voor props en avatars. In de huidige build komt dat bij geen enkel API-element voor, dus deze melding is nu niet te verwachten. | Gebruik de overload die de typepagina vermeldt of verplaats de aanroep naar een wereldscript. |

Zodra een van beide bronnen een melding met ernstniveau Error afgeeft, krijgt `success` in het antwoord de waarde false. De CVR-controles lezen één bestand tegelijk, waardoor een type uit een ander script tot `CVR0014` of `CVR0015` leidt als dat bestand niet samen met de rest in `files` is opgenomen.

## C#-compileerfouten [#c-compiler-errors]

Voor de meldingen van `roslyn` compileert de validator het script met de WASM-module van de CCK. Unity meldt daardoor tijdens de CCK-build dezelfde fouten. De tabel bevat de meldingen die makers het vaakst tegenkomen, met de letterlijke tekst uit de validator en de oorzaak in ChilloutVR.

| Code | Melding (ingekort) | Oorzaak in ChilloutVR | Oplossing |
| --- | --- | --- | --- |
| `CS0260` | Missing partial modifier on declaration of type 'Hello'; another partial declaration of this type exists | De brongenerator van de CCK voegt een tweede `partial`-declaratie toe voor elke `WasmBehaviour`, voor serialisatie en het doorgeven van gebeurtenissen. | Schrijf `public partial class Hello : WasmBehaviour`. |
| `CS1061` | 'Transform' does not contain a definition for 'positon' | Er staat een typefout in de naam of het API-element ontbreekt in de shim-assemblies. De validator meldt ook `CVR0013`, met een suggestie. | Gebruik het voorgestelde API-element of raadpleeg [Beschikbare bindings](api/bindings-surface.mdx). |
| `CS0117` | 'Networking' does not contain a definition for 'SendMesage' | Het statische API-element ontbreekt bij het CVR-type. De validator geeft ook `CVR0012` met een lijst van beschikbare methoden. | Kies een methode uit de lijst. |
| `CS0246` | The type or namespace name 'DoorController' could not be found | Er ontbreekt een `using`, of een ander script waarin het type staat is niet meegecompileerd. | Voeg de `using` toe en stuur bij validatie alle scripts mee in `files`. Zorg in Unity dat het andere script gekoppeld is aan een `WasmBehaviour` in de hiërarchie of is opgenomen in `includedScripts` op de `CCKWasmProjectDescriptor`. Neem hulpklassen die niet als scriptinstantie dienen op in die lijst. |
| `CS0103` | The name 'Application' does not exist in the current context | Een variabele is niet gedeclareerd of er ontbreekt een Unity-type in de shim. De compiler van de Unity-editor accepteert die code, terwijl de WASM-compilatie erop vastloopt. Bij typen die de sandbox niet biedt, verschijnt ook `CVR0003`. | Declareer de variabele of vervang het type door een type met een binding. |
| `CS0029` | Cannot implicitly convert type 'string' to 'int' | De typen komen niet overeen, vaak doordat het retourtype van een CVR-methode verkeerd is ingeschat. | Controleer de signatuur in [CVR-hostfuncties](api/cvr-bindings.md) en zet de waarde expliciet om. |
| `CS0115` | 'Hello.Update()': no suitable method found to override | De runtime zoekt Unity-gebeurtenissen op `WasmBehaviour` op naam. Er is geen methode om te overschrijven. | Verwijder `override` en schrijf `void Update()`. |
| `CS7036` | There is no argument given that corresponds to the required parameter 'id' of 'MonoBehaviour.MonoBehaviour(long)' | De klasse erft van `MonoBehaviour`, waarvoor de shim geen constructor zonder parameters biedt. De validator meldt ook `CVR0006`. Deze fout treedt ook op bij een type met `[WasmSerialized]` dat alleen een constructor met parameters heeft, omdat de gegenereerde code `new T()` aanroept. | Laat de klasse erven van `WasmBehaviour` of voeg een openbare constructor zonder parameters toe aan het geserialiseerde type. |
| `CS0122` | 'Data.Data()' is inaccessible due to its protection level | Een type met `[WasmSerialized]` heeft een privéconstructor zonder parameters. De validator meldt ook `WASM0001`. | Maak de constructor openbaar. |
| `WASM0001` | Class 'Hello' must have an accessible parameterless constructor | De brongenerator van de CCK meldt dat de constructor zonder parameters van een `WasmBehaviour` of een type met `[WasmSerialized]` niet toegankelijk is. Het spel maakt scriptinstanties aan met `new T()`. | Verwijder de constructor of maak deze openbaar. Verplaats de initialisatiecode uit de constructor naar `Awake` of `Start`. |

Een waarschuwing zoals `CS0169` voor een ongebruikt veld houdt de build niet tegen. In versie 0.0.86 van de WASM-module van de CCK heeft de brongenerator maar één eigen code, `WASM0001`.

## Buildfouten in Unity [#build-errors-in-unity]

Bij het bouwen of uploaden van content verzamelt de CCK de scripts, installeert zo nodig de toolchain en voert vervolgens `dotnet publish` uit. Het [buildproces](build-pipeline.md) beschrijft de stappen en het gegenereerde project. Hieronder staat hoe fouten tijdens die stappen worden gemeld.

De voortgangsbalk geeft aan welke stap bezig is. De meldingen “Installing .NET SDK”, “Installing WASI SDK” en “Installing CCK Wasm Module” horen bij eenmalige downloads naar `ChilloutVR/CVRBuildTools/` onder de map voor lokale toepassingsgegevens. Bij “Compiling Wasm” met “Compiling Scripts” draait de compilatie. “Importing Compiled Wasm Module” betekent dat die al klaar is.

`WasmBuildUtility` in `Assembly-CSharp-Editor.dll` leest de standaarduitvoer en de standaardfoutuitvoer van de compiler regel voor regel. De CCK registreert regels met `: warning ` als waarschuwing en regels met `: error ` als fout, ongeacht de foutcode. Zo tellen `error CS`, `error NETSDK` en `error WASM0001` van de brongenerator allemaal als fout. De build mislukt zodra de CCK een foutregel heeft gelezen of `dotnet publish` eindigt met een afsluitcode anders dan 0. In dat geval geeft de CCK een `WasmCompilationException` met de afsluitcode en alle uitvoerregels behalve de waarschuwingen. Daarna verschijnt het dialoogvenster “Script Compilation Failed” met alleen de verwijzing “Check logs for more info.” De oorzaak staat in de rode regels en in de tekst van de uitzondering.

```text
<project>/Assets/Scripts/Door.cs(12,19): error CS1061: 'Transform' does not contain a definition for 'positon' and no accessible extension method 'positon' accepting a first argument of type 'Transform' could be found [<project>/Library/CCKWasmBuilds/<id>/WasmModule.csproj]
WasmCompilationException: Failed To Compile Wasm. dotnet publish exited with code <code>.
<every output line that is not a warning>
```

Zoek de foutcode op in de tabellen hierboven of plak het script in de validator, die dezelfde fout met regel- en kolomnummer meldt.

Uitvoerregels die geen waarschuwing of fout zijn, verschijnen pas in de Console als “Verbose Wasm Build” op het tabblad Settings van het CCK-configuratiescherm aanstaat. Bij een mislukte build neemt de CCK zulke regels wel op in de tekst van de uitzondering. Als de compilatie slaagt maar `Assets/WasmModule.wasm` ontbreekt of niet kan worden geïmporteerd, stopt de build met een `FileNotFoundException` waarin het bestand wordt genoemd.

Vóór CCK 4.0.3-Preview.2-WASM beschouwde de CCK alleen regels met `error CS` of `error NETSDK` als fout en negeerde hij de afsluitcode. Bij `WASM0001` ging de build dus door met wat er al aan `Assets/WasmModule.wasm` aanwezig was. Content uit een build met een oudere CCK kan daardoor een verouderde module bevatten of helemaal geen module hebben. Bouw opnieuw met de huidige CCK als een scriptwijziging in het spel geen effect heeft of als het spel `No WasmModuleAsset found` meldt.

Bij downloadproblemen verschijnt `Failed to install .NET SDK 10.0.100-preview.5.25277.114`, `Failed to install WASI SDK 25.0` of `Failed to install latest CCK Wasm Module`, gevolgd door de uitzondering (meestal een netwerkfout tijdens het downloaden) en hetzelfde dialoogvenster. Controleer of de editor `dot.net`, `github.com` en `files.chilloutvr.net` kan bereiken en bouw vervolgens opnieuw. De CCK controleert de afsluitcode van het .NET-installatiescript en die van de opdracht `tar` waarmee de WASI SDK wordt uitgepakt. Mislukt een van die opdrachten, dan bevat de uitzondering de opdracht, de afsluitcode en de uitvoer. Als de installatie een onbruikbare map achterlaat, verwijder dan `local-dotnet` in `CVRBuildTools` en bouw opnieuw. Doe hetzelfde met `wasi-sdk` of `CCKWasmModule` als de betreffende map onbruikbaar is. De CCK installeert de toolchain alleen in Unity-editors op Windows en Linux. Zie bij een vastgelopen eerste build of bij `NETSDK1005` [Problemen en oplossingen tijdens de build](troubleshooting.md#build-time).

De CCK schrijft tijdens de build ook één regel met `[RewireUnityEvents]` voor elke opgeslagen UnityEvent-aanroep die op een script is gericht, bijvoorbeeld `Door.Open() -> TriggerScriptEvent`. Zoek als een knop geen effect heeft naar het doel van de aanroep. Een regel die eindigt op `-> no-op (disabled)` of een waarschuwing met `Unhandled argument mode` verklaart het probleem. De werkwijze staat beschreven bij [Omleiding van UnityEvent-aanroepen](unity-events-rewiring.md).

In de testmodus van de CCK draait de module in de editor en verschijnt de uitvoer van `Debug.Log` in de Unity Console. Die modus volstaat voor een snelle controle. Controleer het resultaat ook in het spel, omdat het eigenaarschap en de toegangscontroles daar anders werken, vooral bij avatarscripts. De reden staat onder [Rechten](permissions.md).

## Foutopsporing in het spel [#runtime-debugging-in-the-game]

Zodra de content in het spel staat, schrijft Unity alle meldingen van de host en het script naar het logbestand van het spel. [Logbestanden van het spel](/logs/) beschrijft het bestand in het algemeen. De volgende onderdelen behandelen de meldingen van WASM-scripts.

### Locatie van het logbestand [#where-the-log-is]

De huidige build schrijft `Player.log` naar de map voor permanente Unity-gegevens. Voor ChilloutVR is dat de map `ChilloutVR\ChilloutVR` onder `AppData\LocalLow`. In eigen foutmeldingen noemt het spel het pad `AppData\LocalLow\ChilloutVR\ChilloutVR\player.log`.

| Systeem | Map |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux met Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` in de Steam-bibliotheek waar het spel is geïnstalleerd |

Bij elke start maakt Unity een nieuw `Player.log` aan en hernoemt het vorige bestand tot `Player-prev.log`. Bewaar het logbestand dus voordat het spel opnieuw wordt gestart. Na één herstart staat de sessie met het probleem nog in `Player-prev.log`. Na een tweede herstart is die sessie uit het logbestand verdwenen.

### Toegang tot de map met logbestanden [#opening-the-logs-folder]

Open Settings in het hoofdmenu, kies Support en klik op “Open Logs Folder”. Onder Windows opent de Verkenner met `Player.log` geselecteerd. Onder Proton start de knop de Verkenner van Wine. Omdat de bestandsbeheerder van de desktop daardoor mogelijk niet opent, is het eenvoudiger de hierboven genoemde map rechtstreeks te openen.

### Opbouw van logregels [#what-the-log-looks-like]

Regels uit het logmechanisme van het spel bevatten een tijdstempel en de naam van de methode die de melding schrijft, zoals `2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.` Regels uit de Unity-klasse `Debug` hebben geen tijdstempel en krijgen vaak enkele regels van een stacktrace mee.

`Debug.Log`, `Debug.LogWarning` en `Debug.LogError` hebben voor elk contenttype een binding en geven de tekst van het script ongewijzigd door aan `Debug.Log`, `LogWarning` en `LogError` van Unity. Omdat de regel het script niet vermeldt, is een herkenbare tag als `[Door]` aan het begin van elke melding handig om op te zoeken. Log ook waarden waarvan het script afhankelijk is, zoals de eigenaarscontext, speler-ID’s en het resultaat van `WorldPermissions.CurrentPermissions`, zodat de melding meer zegt dan alleen “got here”.

Ontstaat er bij een binding een uitzondering, dan schrijft de host `<import> threw <ExceptionType>, dispatching to the wasm module to handle.` samen met de volledige uitzondering in het logbestand. Vervolgens geeft de host de uitzondering door aan het script, dat die kan opvangen. Uit de importnaam (bijvoorbeeld `FileStorage_fn_FileExists_1`) blijkt welke API-aanroep is mislukt. Als het script de uitzondering niet opvangt, verschijnt de melding meestal direct nog eens, voorafgegaan door een hexadecimaal adres.

### Zoektermen voor logregels [#log-lines-to-search-for]

| Zoekterm | Betekenis | Vervolgstap |
| --- | --- | --- |
| `Scene loaded, setting up Wasm scripting for all objects.` | Het spel is bezig de module van de wereld te initialiseren. | Als de melding ontbreekt in een wereld met scripts, heeft de wereld geen `WasmVMAnchor`. Bouw de wereld opnieuw. |
| `Registering wasm for` | Het spel is bezig een prop of avatar met een module te initialiseren. | Het ontbreken van deze melding betekent dat de prop of avatar zonder module is geüpload. |
| `No WasmModuleAsset found on` | De content heeft wel een `WasmVMAnchor`, maar bevat geen module, waardoor er geen scripts op draaien. | Bouw opnieuw met de huidige CCK en los alle gemelde fouten op (zie hierboven). |
| `World processing was done late, WASM will not be available for this world.` | De host heeft de initialisatie van WASM voor de hele wereld overgeslagen. | Ga de wereld opnieuw in. Het script veroorzaakt dit probleem niet. |
| `requires Self scope, the target object is ExternalContent` | Een `WasmAccessDeniedException` doordat het script probeerde te schrijven naar een object buiten het hoofdobject van de eigen content. | Beperk wijzigingen tot objecten onder het hoofdobject van de eigen content. Zie [Rechten](permissions.md). |
| `requires Self owner context, this script runs as Other` | Alleen de client van de eigenaar kan de aanroep uitvoeren, bijvoorbeeld die van de speler die de prop heeft gespawnd. | Controleer eerst de eigenaarscontext met `WasmUtils.GetOwnerContext()` of stuur een netwerkbericht naar de eigenaar. |
| `this script runs as None` | Een avatarscript heeft een aanroep met een toegangscontrole gedaan. In de huidige build mislukken al die aanroepen. | Beperk avatarscripts tot aanroepen zonder toegangscontrole of verplaats de logica naar een prop of wereld. |
| `File Storage API is currently not permitted.` | Een wereld heeft `FileStorage` aangeroepen voordat de speler toestemming gaf. | Vraag het recht aan met `WorldPermissions.Request` en wacht op `OnWorldPermissionsChanged`. Zie [Wereldrechten](world-permissions.md). |
| `only https protocol is allowed in http api` | In de aanvraag voor wereldrechten stond een adres dat geen HTTPS gebruikt. | Gebruik uitsluitend adressen met `https://`. |
| `WasmVM threw a trap exception:` | Tijdens het aanmaken of laden van een scriptinstantie is een WASM-trap opgetreden. Het spel markeert de VM als gecrasht, zodat die geen gebeurtenissen meer ontvangt. | Lees de melding, houd `Awake`, `Start` en de initialisatie van velden kort en vang daar uitzonderingen op. |
| `TrapException` | Een WASM-trap tijdens een gebeurtenis. De aanroep heeft het [rekenbudget](limits.md#compute-budget) overschreden, of er was een niet-opgevangen uitzondering of ongeldige geheugentoegang in de gastmodule. Omdat de VM blijft draaien, kan de fout zich herhalen. | Spreid zwaar werk over meerdere frames en vang verwachte uitzonderingen op. |
| `WasmInvalidHandleException` met `is stale` | Het script heeft een object gebruikt dat inmiddels was vernietigd. | Controleer met `obj.IsDestroyed()` of het object nog bestaat voordat het script een opgeslagen referentie gebruikt. |
| `InvalidOperationException` met `capped at 1000`, `must be a finite number`, `Uninitialized texture creation is not allowed`, `Texture dimensions are out of range` of `Global shader properties must use an id` | Een beveiligingscontrole heeft de opgegeven argumenten geweigerd. | Gebruik waarden die binnen de grenzen van de [beveiligingscontroles](limits.md#guards) vallen. |
| `NotImplementedException` | Er is een binding, maar in deze build ontbreekt de implementatie. | Gebruik een andere aanpak. Zie [CVR-hostfuncties](api/cvr-bindings.md). |
| `Purposely crashing the WasmVM.` | Het script heeft `WasmUtils.CrashVM()` aangeroepen. | Bij een opzettelijke crash is deze melding te verwachten. |
| `No WasmBehaviour Exists With Id:` | De content vraagt om een scriptinstantie die de module niet bevat, meestal doordat de module ouder is dan de scène. | Bouw opnieuw om de module bij de content te laten aansluiten. |
| `Destroying the wrapper.` | De host heeft het object verwijderd nadat het aanmaken van een instantie van het object met scripts is mislukt. | Lees de daaropvolgende uitzondering. |
| `Failed to stub unresolved import` | De host kon geen stub invullen voor een functie die de module importeert. | Bouw opnieuw met de huidige CCK. |
| `Failed to load cached Wasm module` of `Failed to cache Wasm module for asset` | Alleen de modulecache heeft gefaald. De host compileert de module alsnog uit de bundel. | Op zichzelf heeft deze melding geen gevolgen. |
| `[Outbound] Dropped` | Bij het versturen van een bundel netwerkberichten is een uitzondering opgetreden, waardoor de berichten verloren zijn gegaan. | Verstuur minder berichten en raadpleeg [Netwerkcommunicatie](networking.md). |

Sommige problemen leveren geen logregel op. Een aanroep die alleen in werelden beschikbaar is, heeft in een prop of avatar geen effect. Het spel verwerpt zonder melding een netwerkbericht van meer dan 8113 bytes of een bericht dat niet meer in de wachtrij van 256 KB past. Een UnityEvent-aanroep bereikt bovendien nooit een methode zonder `[ExternallyVisible]`. In die gevallen zijn de validator en `Debug.Log`-regels met herkenbare tags de enige aanknopingspunten.

## Werkwijze voor AI-assistenten [#for-ai-assistants]

Volg als AI-assistent bij elk ChilloutVR-script voor een gebruiker de volgende stappen.

1. Vraag of bepaal voor welk contenttype het script bedoeld is (wereld, prop of avatar), omdat daarvan afhangt welke API’s werken.
2. Schrijf het script met uitsluitend gedocumenteerde API’s. Controleer elk API-element van CVR en Unity in de verkenner bij [Beschikbare bindings](api/bindings-surface.mdx), bij [CVR-hostfuncties](api/cvr-bindings.md) of in de validator. Verzin geen API’s, overloads of hulpfuncties.
3. Valideer het script als cvr.wiki bereikbaar is. Roep de tool `validate_script` aan via de MCP-server op `https://cvr.wiki/api/mcp` of doe een verzoek met `POST https://cvr.wiki/api/validate`. Vermeld de naam van de client in `User-Agent` en geef het contenttype op in `target`. Stuur scripts die naar elkaar verwijzen samen in `files`. Los alle meldingen met ernstniveau Error op en herhaal de controle totdat `success` de waarde true heeft. Meld als `compiler` de waarde `unavailable` heeft dat de C#-compilatie niet kon worden gecontroleerd.
4. Stop met proberen als cvr.wiki onbereikbaar is. Veel AI-sandboxes staan alleen sites op een vaste toelatingslijst toe, waardoor het verzoek de sandbox niet verlaat. Geef het script aan de gebruiker en vraag om het in de [Scriptvalidator](validator.mdx) te plakken en eventuele foutmeldingen door te sturen. Op claude.ai kan de gebruiker ook `cvr.wiki` aan de toegestane domeinen in de instellingen toevoegen, of `https://cvr.wiki/api/mcp` als aangepaste connector instellen.
5. Lees ook de waarschuwingen. `CVR0101`, `CVR0102` en `CVR0103` betekenen dat het script compileert, maar in een bepaald contenttype geen effect heeft of faalt. `CVR0018` en `CVR0021` wijzen op ontbrekende `[ExternallyVisible]`.
6. Meld op basis van de `summary` in welke contenttypen het script werkt en wat in de Inspector nodig is, zoals UnityEvent-koppelingen, `includedScripts` en wereldrechten.

Vraag om het logbestand als de gebruiker meldt dat het script compileert maar in het spel niet werkt. Baseer de diagnose op het logbestand.

1. Vraag naar het contenttype (wereld, prop of avatar), of de gebruiker de eigenaar is (de prop heeft gespawnd of de wereld heeft geüpload), wat de gebruiker verwachtte en wat er gebeurde.
2. Geef de stappen om het logbestand te verzamelen aan de hand van het onderstaande bericht.
3. Zoek in het logbestand naar de regels in de [tabel hierboven](#log-lines-to-search-for), de tags van de toegevoegde `Debug.Log`-meldingen en de namen van de klassen en methoden in het script.
4. Voeg als het logbestand geen aanknopingspunten geeft `Debug.Log`-regels met herkenbare tags toe rond het deel dat misgaat. Valideer het script opnieuw en vraag om een nieuw logbestand.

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

Baseer een uitspraak over de werking in het spel op meer dan een geslaagde compilatie. De validator heeft namelijk geen zicht op de scène, de koppelingen in de Inspector of de andere spelers. Raad alleen API’s aan die in de verkenner bij Beschikbare bindings of in de validator staan. Citeer uit het logbestand uitsluitend de regels die voor het probleem van belang zijn.

## Verwante onderwerpen [#related]

Bij de [Scriptvalidator](validator.mdx) staan de editor en de API-naslag. [Problemen en oplossingen](troubleshooting.md) groepeert veelvoorkomende problemen op symptoom. Het [buildproces](build-pipeline.md) beschrijft hoe de CCK de module bouwt. De regels achter de logmeldingen staan onder [Limieten](limits.md), [Rechten](permissions.md), [Levenscyclus tijdens het uitvoeren](runtime-lifecycle.md) en [Netwerkcommunicatie](networking.md). [Scriptontwikkeling met AI](ai-assisted-authoring.md) bevat instructies voor AI-tools.
