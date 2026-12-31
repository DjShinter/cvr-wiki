---
title: Compileerfouten en foutopsporing
description: "Fouten in ChilloutVR WASM-scripts, van validator-ID's tot Unity-buildfouten en logregels uit het spel, en het opsporen van elke fout."
tags: [wasm, troubleshooting, validator, debugging, ai]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "a4d470851bbd"
---

Bij een WASM-script kunnen op drie momenten fouten optreden. De validator op cvr.wiki meldt codes van de C#-compiler (`CS` en `WASM`) en van ChilloutVR (`CVR`). De Unity Console toont wat er misgaat wanneer de CCK de module bouwt, terwijl `Player.log` vastlegt wat er tijdens het uitvoeren in het spel gebeurt. Los eerst alle fouten uit de validator op en raadpleeg daarna de Unity Console voor eventuele buildfouten. Compileert een script wel maar werkt het niet, bewaar dan `Player.log` voordat het spel opnieuw wordt gestart.

## Foutmeldingen per fase [#where-errors-come-from]

Voordat een script in het spel werkt, doorloopt het drie controles. Elke controle meldt problemen op een andere plek.

| Fase | Locatie van de melding | Codes en herkenbare tekst | Gemelde problemen |
| --- | --- | --- | --- |
| 1. Validator | De [Scriptvalidator](validator.mdx), `POST https://cvr.wiki/api/validate` of de MCP-tool `validate_script` | `CS####`, `WASM####` (bron `roslyn`) en `CVR####` (bron `cvr`) | C#-fouten uit een daadwerkelijke compilatie met versie 0.0.86 van de WASM-module van de CCK en de bijbehorende brongenerator. Daarnaast controleert de validator de ChilloutVR-regels, waaronder API’s zonder binding, aanroepen in props en avatars die alleen in werelden werken, verwijderde componenten en ontbrekende `partial` of `[ExternallyVisible]`. |
| 2. CCK-build in Unity | De Unity Console, gevolgd door het dialoogvenster "Script Compilation Failed" | `error CS`, `error NETSDK`, `error WASM`, `WasmCompilationException` | Dezelfde compileerfouten voor alle scripts die de CCK bij de build verzamelt, plus problemen bij het downloaden en installeren van de toolchain. |
| 3. Uitvoering in het spel | `Player.log` in de gegevensmap van het spel | Onder meer `WasmAccessDeniedException`, `TrapException` en `No WasmModuleAsset found` | Aanroepen die het spel weigert, overschrijdingen van het rekenbudget, beveiligingscontroles, ontbrekende modules, wereldrechten, netwerkproblemen en eigen uitvoer van `Debug.Log`. |

Doorloop de controles in deze volgorde. Een `CS`- of `WASM`-fout in de validator laat ook de CCK-build mislukken, omdat beide dezelfde compilatie uitvoeren (tenzij een script ontbreekt waarvan andere scripts afhankelijk zijn, zie `CS0246` hieronder). De `CVR`-controles zijn strenger dan de build. Een aanroep die alleen in werelden werkt, levert bij controle voor een prop wel een geslaagde build op, maar doet niets in het spel. Ook `System.IO.Path` leidt tot `CVR0003`, hoewel het compileert. Als de eerste twee controles slagen maar een script in het spel toch geen effect heeft, biedt alleen het logbestand van het spel nog aanknopingspunten.

## ChilloutVR-controles (CVR-codes) [#chilloutvr-checks-cvr-ids]

De validator geeft deze codes terug met `source: "cvr"`. Elke code heeft een vaste betekenis. In de automatische modus geldt het eerste ernstniveau in de tabel. Bij selectie van een contenttype (`world`, `prop` of `avatar`) geldt voor de contenttypecontroles (`CVR0101` tot en met `CVR0104`) het tweede ernstniveau.

| Code | Ernstniveau | Betekenis | Oplossing |
| --- | --- | --- | --- |
| `CVR0001` | Error | De haakjes `{` `(` `[` zijn niet in balans, of een tekenreeks, geïnterpoleerde tekenreeks, tekenliteral of blokcommentaar is niet afgesloten. | Sluit het haakje, de literal of het commentaar af waar de melding naar verwijst. Vaak verdwijnen daarmee ook de volgende fouten. |
| `CVR0002` | Error | Een `using` verwijst naar een naamruimte die de sandbox niet biedt, bijvoorbeeld `System.IO`, `System.Net` of `System.Runtime.InteropServices`. | Verwijder de `using` en de code die ervan afhankelijk is. Zie [Niet beschikbaar](api/not-exposed.md) voor alternatieven. |
| `CVR0003` | Error | Het script gebruikt een type dat de sandbox niet biedt, zoals `UnityEngine.Application` of `System.IO.File`. | Gebruik een alternatief met een binding, bijvoorbeeld `FileStorage` in een wereld ter vervanging van `File`. |
| `CVR0004` | Error | Het script gebruikt `[DllImport]`. De module kan geen native bibliotheken laden. | Verwijder het attribuut. Native interop is niet beschikbaar. |
| `CVR0005` | Warning | Reflectie via `Activator.CreateInstance`, `Type.GetType`, `.GetMethod(`, `Reflection.Emit` of `dynamic`. De standaardbuild stelt `IlcDisableReflection` in. | Vervang reflectie door een `switch` of een tabel met delegates, of schakel `enableReflection` in op de `CCKWasmProjectDescriptor` als een grotere module aanvaardbaar is. |
| `CVR0006` | Error | Een klasse erft van `MonoBehaviour`. | Laat de klasse erven van `WasmScripting.WasmBehaviour`. |
| `CVR0007` | Warning | Geen enkele klasse in het bestand erft van `WasmBehaviour`, waardoor de CCK tijdens de build geen scriptklasse vindt om uit te voeren. | Bij een hulpbestand is geen aanpassing nodig. Maak anders van de scriptklasse een `WasmBehaviour`. |
| `CVR0008` | Warning | Bij een klasse van het type `WasmBehaviour` of een type met `[WasmSerialized]` ontbreekt `partial`. | Declareer de klasse met `public partial class`. Bij een `WasmBehaviour` mislukt de compilatie ook met `CS0260`. |
| `CVR0009` | Warning | WASM geeft deze Unity-gebeurtenis nooit door, zoals bij `OnGUI` of `OnApplicationQuit`. Op `WasmBehaviour` staat daarvoor een lege stub. | Verplaats de logica naar een gebeurtenis die wel wordt doorgegeven. Zie [Gebeurtenissen](events.md). |
| `CVR0010` | Info | De melding vermeldt welke Unity-gebeurtenissen het script implementeert. | Er is geen correctie nodig. Controleer of alle verwachte gebeurtenissen in de lijst staan. Bij een spelfout in de naam ontbreekt de gebeurtenis hier. |
| `CVR0011` | Info | De melding vermeldt welke spelgebeurtenissen het script implementeert. | Dezelfde controle geldt als bij `CVR0010`. |
| `CVR0012` | Error | Een aanroep naar een API-element van een CVR-type dat ontbreekt in de CCK-stubs. De melding toont de beschikbare methoden en de naam die het best overeenkomt. | Gebruik een van de vermelde methoden. Verzin geen hulpfuncties. |
| `CVR0013` | Warning | Het spel biedt het gebruikte API-element van een Unity-type niet aan, hoewel het type zelf beschikbaar is voor scripts. De melding geeft de naam die het best overeenkomt. | Corrigeer de typefout of kies een API-element met een binding uit [Beschikbare bindings](api/bindings-surface.mdx). |
| `CVR0014` | Warning | Het type van een lokale variabele heeft geen binding, ontbreekt in de CCK en is niet in het script gedeclareerd. | Voeg de ontbrekende `using` toe of controleer het type door alle scripts samen te versturen (zie `CS0246` hieronder). |
| `CVR0015` | Warning | Dezelfde melding geldt voor het type van een veld. | Volg dezelfde aanpak als bij `CVR0014`. |
| `CVR0016` | Info | Een privéveld zonder `[SerializeField]` of `[WasmSerialized]` ontvangt geen waarde uit de editor. In het spel krijgt het veld de beginwaarde uit de declaratie. | Voeg `[SerializeField]` toe om het veld in de Inspector te kunnen instellen. Voor waarden die alleen tijdens het uitvoeren worden bijgehouden, is geen aanpassing nodig. Zie [Serialisatie](serialization.md). |
| `CVR0017` | Warning | Het script noemt `UnityEngine.UI.Button`. De WASM-module van de CCK bevat geen type `Button`, waardoor een veld of variabele van het type `Button` ook tot buildfout `CS0246` leidt. | Koppel On Click van de knop in de Inspector aan een methode met `[ExternallyVisible]`. Declareer voor het wijzigen van `interactable` vanuit het script het veld als `Selectable` en sleep de knop erop. |
| `CVR0018` | Info | Een openbare, niet-statische methode met retourtype `void` en hoogstens één argument die geen gebeurtenis afhandelt. Als een UnityEvent de methode aanroept, is `[ExternallyVisible]` vereist. | Voeg `[ExternallyVisible]` toe aan elke methode die een knop, schakelaar of `CVRInteractable` aanroept. |
| `CVR0019` | Warning | Het attribuut `[ExternallyVisible]` staat op een methode die niet openbaar is. | Maak de methode `public`. |
| `CVR0020` | Warning | Een methode met `[ExternallyVisible]` heeft meer dan één argument. Opgeslagen aanroepen geven nul of één argument door. | Gebruik één argument van het type `int`, `float`, `string`, `bool` of `Object`. |
| `CVR0021` | Warning | Bij een methode waarvan de naam in `TriggerScriptEvent("Name")` of `SendCustomEvent("Name")` staat, ontbreekt `[ExternallyVisible]`. Daardoor kan het spel de methode niet op naam vinden. | Voeg `[ExternallyVisible]` toe. |
| `CVR0101` | Warning, Error | Een prop- of avatarscript gebruikt een API die alleen in werelden werkt. Het script laadt, maar de aanroep heeft geen effect en geeft standaardwaarden terug. | Plaats de code binnen `#if CVR_SCRIPTING_CONTEXT_WORLD` of verplaats de logica naar een wereld. |
| `CVR0102` | Warning, Error | Het spel verwijdert dit type component uit het gekozen contenttype, waardoor `GetComponent` die component nooit vindt. | Gebruik een component op de toelatingslijst voor het contenttype. |
| `CVR0103` | Info, Error | De API-aanroep leidt in dit contenttype tot een uitzondering. In de huidige build van het spel geldt dat voor elk API-element met een toegangscontrole in een avatarscript. | Vermijd de aanroep in dat contenttype. Zie [Rechten](permissions.md). |
| `CVR0104` | Info, Warning | Slechts een deel van een API werkt in dit contenttype. Het spel behoudt een component alleen op de lokale avatar, of slechts enkele overloads van een API-element werken in props en avatars (in een prop werkt alleen de constructor `new Texture2D(...)` met acht argumenten). | Gebruik de overload die de melding noemt of houd er rekening mee dat de component op de kopieën bij andere spelers ontbreekt. |

Zodra een van beide bronnen een melding met ernstniveau Error afgeeft, krijgt `success` in het antwoord de waarde false. De CVR-controles lezen één bestand tegelijk. Een type dat in een ander script is gedeclareerd, leidt daarom tot `CVR0014` of `CVR0015` als niet alle bestanden samen in `files` worden meegestuurd.

## C#-compileerfouten [#c-compiler-errors]

De meldingen van `roslyn` komen uit de compilatie van het script met de WASM-module van de CCK. Unity toont daardoor tijdens de CCK-build dezelfde fouten. Hieronder staan de fouten die makers het vaakst tegenkomen, met letterlijke meldingen uit de validator en de bijbehorende oorzaak in ChilloutVR.

| Code | Melding (ingekort) | Oorzaak in ChilloutVR | Oplossing |
| --- | --- | --- | --- |
| `CS0260` | Missing partial modifier on declaration of type 'Hello'; another partial declaration of this type exists | De brongenerator van de CCK voegt een tweede `partial`-declaratie toe voor elke `WasmBehaviour`, voor serialisatie en het doorgeven van gebeurtenissen. | Schrijf `public partial class Hello : WasmBehaviour`. |
| `CS1061` | 'Transform' does not contain a definition for 'positon' | Een typefout in de naam, of een API-element dat ontbreekt in de WASM-module van de CCK. Ook verschijnt `CVR0013` met een suggestie. | Gebruik het voorgestelde API-element of raadpleeg [Beschikbare bindings](api/bindings-surface.mdx). |
| `CS0117` | 'Networking' does not contain a definition for 'SendMesage' | Het statische API-element ontbreekt bij het CVR-type. Ook verschijnt `CVR0012` met de beschikbare methoden. | Kies een methode uit de lijst. |
| `CS0246` | The type or namespace name 'DoorController' could not be found | Een ontbrekende `using` of een type dat in een ander script staat dat niet is meegecompileerd. | Voeg de `using` toe. Stuur in de validator alle scripts mee in `files`. Zorg in Unity dat het andere script is gekoppeld aan een `WasmBehaviour` in de hiërarchie of is opgenomen in `includedScripts` op de `CCKWasmProjectDescriptor`. Hulpklassen die geen scriptinstanties zijn, moeten in die lijst staan. |
| `CS0103` | The name 'Application' does not exist in the current context | Een niet-gedeclareerde variabele of een Unity-type dat ontbreekt in de shim. De compiler van Unity zelf accepteert de code, maar de WASM-compilatie loopt erop vast. Bij typen die de sandbox niet biedt, verschijnt ook `CVR0003`. | Declareer de variabele of vervang het type door een type met een binding. |
| `CS0029` | Cannot implicitly convert type 'string' to 'int' | De typen komen niet overeen, vaak doordat het retourtype van een CVR-methode verkeerd is ingeschat. | Controleer de signatuur bij [CVR-API](api/cvr-bindings.md) en zet de waarde expliciet om. |
| `CS0115` | 'Hello.Update()': no suitable method found to override | Het spel zoekt Unity-gebeurtenissen op `WasmBehaviour` op naam. Er is geen methode om te overschrijven. | Verwijder `override` en schrijf `void Update()`. |
| `CS7036` | There is no argument given that corresponds to the required parameter 'id' of 'MonoBehaviour.MonoBehaviour(long)' | De klasse erft van `MonoBehaviour`, waarvoor de shim geen constructor zonder parameters biedt. Ook verschijnt `CVR0006`. Deze fout treedt eveneens op bij een type met `[WasmSerialized]` dat alleen een constructor met parameters heeft, omdat de gegenereerde code `new T()` aanroept. | Laat de klasse erven van `WasmBehaviour` of voeg een openbare constructor zonder parameters toe aan het geserialiseerde type. |
| `CS0122` | 'Data.Data()' is inaccessible due to its protection level | Een type met `[WasmSerialized]` heeft een privéconstructor zonder parameters. Ook verschijnt `WASM0001`. | Maak de constructor openbaar. |
| `WASM0001` | Class 'Hello' must have an accessible parameterless constructor | De brongenerator van de CCK meldt dat de constructor zonder parameters van een `WasmBehaviour` of een type met `[WasmSerialized]` niet toegankelijk is. Het spel maakt scriptinstanties aan met `new T()`. | Verwijder de constructor of maak deze openbaar. Plaats initialisatiecode in `Awake` of `Start` in plaats van in een constructor. |

Waarschuwingen zoals `CS0169` (een veld wordt nooit gebruikt) houden de build niet tegen. `WASM0001` is de enige code van de brongenerator in versie 0.0.86 van de WASM-module van de CCK.

## Buildfouten in Unity [#build-errors-in-unity]

Bij het bouwen of uploaden van content verzamelt de CCK de scripts, installeert zo nodig de toolchain en voert `dotnet publish` uit. Het [buildproces](build-pipeline.md) beschrijft de stappen en het gegenereerde project. Hieronder staat hoe problemen tijdens de build aan het licht komen.

De voortgangsbalk vermeldt de huidige stap. "Installing .NET SDK", "Installing WASI SDK" en "Installing CCK Wasm Module" zijn eenmalige downloads naar `ChilloutVR/CVRBuildTools/` in de map voor lokale toepassingsgegevens. Bij "Compiling Wasm" met "Compiling Scripts" is de compilatie bezig. "Importing Compiled Wasm Module" betekent dat de compilatie klaar is.

De CCK leest de standaarduitvoer en de standaardfoutuitvoer van de compiler regel voor regel. Een regel met `: warning ` wordt als waarschuwing vastgelegd. Een regel met `: error ` geldt als fout, ongeacht de code. Zo tellen `error CS`, `error NETSDK` en `error WASM0001` van de brongenerator allemaal als fout. De build mislukt zodra de CCK een foutregel heeft gelezen of `dotnet publish` eindigt met een afsluitcode anders dan 0. De CCK genereert dan een `WasmCompilationException` met de afsluitcode en alle uitvoerregels behalve waarschuwingen. Daarna verschijnt het dialoogvenster "Script Compilation Failed" met de tekst "Check logs for more info." De oorzaak staat in de rode regels en in de tekst van de uitzondering.

```text
<project>/Assets/Scripts/Door.cs(12,19): error CS1061: 'Transform' does not contain a definition for 'positon' and no accessible extension method 'positon' accepting a first argument of type 'Transform' could be found [<project>/Library/CCKWasmBuilds/<id>/WasmModule.csproj]
WasmCompilationException: Failed To Compile Wasm. dotnet publish exited with code <code>.
<every output line that is not a warning>
```

Zoek de code op in de tabellen hierboven of plak het script in de validator, die dezelfde fout met regel- en kolomnummer meldt.

Uitvoerregels die geen waarschuwing of fout zijn, verschijnen pas in de Console als "Verbose Wasm Build" op het tabblad Settings van het CCK-configuratiescherm is ingeschakeld. Bij een mislukte build neemt de CCK die regels wel op in de tekst van de uitzondering. Als de compilatie slaagt maar `Assets/WasmModule.wasm` ontbreekt of niet kan worden geïmporteerd, stopt de build met een `FileNotFoundException` waarin het bestand wordt genoemd.

Vóór CCK 4.0.3-Preview.2-WASM behandelde de CCK alleen regels met `error CS` en `error NETSDK` als fouten en negeerde de afsluitcode. Bij `WASM0001` ging de build dus verder met het al aanwezige bestand `Assets/WasmModule.wasm`. Content die met een oudere CCK is gebouwd, kan daardoor een verouderde module bevatten of helemaal geen module hebben. Bouw opnieuw met de huidige CCK als een scriptwijziging in het spel geen effect heeft of als het spel `No WasmModuleAsset found` meldt.

Downloadproblemen leiden tot `Failed to install .NET SDK 10.0.100-preview.5.25277.114`, `Failed to install WASI SDK 25.0` of `Failed to install latest CCK Wasm Module`, gevolgd door de uitzondering (meestal een netwerkfout bij het downloaden) en hetzelfde dialoogvenster. Controleer of de editor `dot.net`, `github.com` en `files.chilloutvr.net` kan bereiken en bouw daarna opnieuw. De CCK controleert de afsluitcode van het .NET-installatiescript en van de opdracht `tar` waarmee de WASI SDK wordt uitgepakt. Mislukt een van beide, dan bevat de uitzondering de opdracht, de afsluitcode en de uitvoer. Blijft er na een installatie een onbruikbare map achter, verwijder dan de map `local-dotnet` in `CVRBuildTools` en bouw opnieuw. Doe hetzelfde met `wasi-sdk` of `CCKWasmModule` als de betreffende map onbruikbaar is. De CCK installeert de toolchain alleen in Unity-editors op Windows en Linux. Zie bij een vastgelopen eerste build of bij `NETSDK1005` [Problemen en oplossingen tijdens de build](troubleshooting.md#build-time).

Tijdens de build schrijft de CCK ook één regel met `[RewireUnityEvents]` voor elke opgeslagen UnityEvent-aanroep die op een script is gericht, bijvoorbeeld `Door.Open() -> TriggerScriptEvent`. Zoek als een knop geen effect heeft naar het doel van de aanroep. Een regel die eindigt op `-> no-op (disabled)` of een waarschuwing met `Unhandled argument mode` verklaart het probleem. De pagina [Omleiding van UnityEvent-aanroepen](unity-events-rewiring.md) beschrijft hoe die omleiding werkt.

In de testmodus van de CCK draait de module in de editor en verschijnt de uitvoer van `Debug.Log` in de Unity Console. Dat is handig voor een snelle controle. Controleer het resultaat ook in het spel, omdat eigenaarschap en toegangscontroles daar anders werken, vooral bij avatarscripts (zie de uitleg bij [Rechten](permissions.md)). Ook gebruikt de testmodus nieuwere code voor bestandsopslag dan het spel ([Bestandsopslag](file-storage.md#differences-in-the-current-game-build)).

## Foutopsporing in het spel [#runtime-debugging-in-the-game]

Zodra de content in het spel staat, komen alle meldingen van het spel en het script terecht in het logbestand van Unity. [Logbestanden van het spel](/logs/) beschrijft het logbestand in het algemeen. Hieronder staan de meldingen die WASM-scripts daarin achterlaten.

### Locatie van het logbestand [#where-the-log-is]

De huidige build van het spel schrijft `Player.log` naar de map voor permanente Unity-gegevens. Voor ChilloutVR is dat de map `ChilloutVR\ChilloutVR` onder `AppData\LocalLow`. In eigen foutmeldingen verwijst het spel naar `AppData\LocalLow\ChilloutVR\ChilloutVR\player.log`.

| Systeem | Map |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux met Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` in de Steam-bibliotheek waarin het spel is geïnstalleerd |

Bij elke start maakt Unity een nieuw `Player.log` aan en hernoemt het vorige bestand tot `Player-prev.log`. Bewaar het logbestand daarom voordat het spel opnieuw wordt gestart. Na één herstart staat de sessie met het probleem nog in `Player-prev.log`. Na een tweede herstart is dat bestand overschreven.

### Toegang tot de map met logbestanden [#opening-the-logs-folder]

Het hoofdmenu bevat een knop om de map te openen. Open Settings, kies de categorie Support en klik op "Open Logs Folder". Onder Windows opent de Verkenner met `Player.log` geselecteerd. Onder Proton start de knop de Verkenner van Wine. Aangezien de eigen bestandsbeheerder van de desktop daardoor mogelijk niet opent, is het eenvoudiger om de bovenstaande map rechtstreeks te openen.

### Opbouw van logregels [#what-the-log-looks-like]

Regels uit het logmechanisme van het spel bevatten een tijdstempel en de naam van de methode die de melding schrijft, bijvoorbeeld `2026-12-08 21:44:10 (WasmScriptingBridge.Initialize:36 | Info) Scene loaded, setting up Wasm scripting for all objects.` Regels uit de Unity-klasse `Debug` hebben geen tijdstempel en worden vaak gevolgd door enkele regels van een stacktrace.

`Debug.Log`, `Debug.LogWarning` en `Debug.LogError` hebben in elk contenttype een binding en geven de tekst ongewijzigd door aan `Debug.Log`, `LogWarning` en `LogError` van Unity. Omdat de logregel niet vermeldt welk script de melding schreef, is een herkenbare tag als `[Door]` aan het begin van elke melding handig bij het zoeken. Log ook de waarden waarvan het script afhankelijk is (de eigenaarscontext, speler-ID’s en het resultaat van `WorldPermissions.CurrentPermissions`), zodat de melding meer zegt dan alleen "got here".

Als het spel een aanroep weigert of als die mislukt, schrijft het een regel met `threw ... dispatching to the wasm module to handle.` in het logbestand en geeft het de uitzondering door aan het script. [Uitzonderingen in het script](#exceptions-in-your-script) laat zien hoe dat eruitziet en hoe de uitzondering kan worden opgevangen.

### Uitzonderingen in het script [#exceptions-in-your-script]

Als het spel een Unity- of CVR-aanroep weigert of als die mislukt, verschijnt in het logbestand een regel met de naam van de aanroep en het type uitzondering, gevolgd door de uitzondering zelf. De naam is de interne benaming van het spel voor de betreffende aanroep. `FileStorage_fn_FileExists_1` staat voor `FileStorage.FileExists` en `Transform_set_position_1` voor de setter van `transform.position`.

```text
FileStorage_fn_FileExists_1 threw WasmAccessDeniedException, dispatching to the wasm module to handle.
WasmScripting.WasmAccessDeniedException: File Storage API is currently not permitted.
You must request permissions from the user and the user must accept.
```

Vervolgens leidt de aanroep in het script tot een uitzondering. Wat een `catch` ontvangt, hangt af van hoe de CCK de module heeft gebouwd.

| Build | Wat een `catch` ontvangt |
| --- | --- |
| Release: Build & Test en uploads, tenzij Enable Debugging aanstaat | Bij elke uitzondering afkomstig van het spel een `WasmScripting.WasmRemoteException` met de melding van het spel, ongeacht het type dat in het logbestand staat. Uitzonderingen uit de eigen code behouden hun type. |
| Debug: CCK-testmodus in Unity, of Enable Debugging op de `CCKWasmProjectDescriptor` | Alle uitzonderingen uit de scriptcode worden verpakt in een andere uitzondering, met de oorspronkelijke uitzondering in `InnerException`. De eigen `Message` van de omhullende uitzondering bevat geen bruikbare informatie en een `catch` voor een specifiek type komt nooit overeen. |

Vang daarom `Exception` op en lees `e.GetBaseException()`. Die methode geeft bij beide soorten builds de oorspronkelijke uitzondering terug.

```csharp
using System;
using UnityEngine;
using WasmScripting;

public partial class SafeMove : WasmBehaviour
{
    public Transform target;

    public void MoveTarget(Vector3 position)
    {
        try
        {
            target.position = position;
        }
        catch (Exception e)
        {
            // GetBaseException() is the real exception in Debug and Release builds.
            // For a call the game refused, its message is the game's own text.
            Debug.LogWarning("[SafeMove] " + e.GetBaseException().Message);
        }
    }
}
```

Gebruik `WasmRemoteException` of `WasmAccessDeniedException` niet in een `catch`. Unity compileert de scripts ook met de eigen kopie van de API in de CCK. Die kopie bevat geen `WasmRemoteException`, waardoor de compilatie van Unity mislukt. Bij de WASM-build bevindt `WasmAccessDeniedException` zich niet in de naamruimte `WasmScripting`, waardoor de CCK-build met `CS0246` mislukt.

Een Debug-build helpt ook bij uitzonderingen die niet worden opgevangen. De foutmelding vermeldt de oorspronkelijke uitzondering en alle instructies in de scriptcode waarlangs deze is doorgegeven, met bij elke instructie het bestand en regelnummer. Schakel Enable Debugging in tijdens het opsporen van een fout en weer uit vóór het uploaden. Een Debug-build is namelijk niet geoptimaliseerd en voert bij elke instructie extra werk uit.

Als de scriptcode een uitzondering niet opvangt, vangt de runtime deze aan het einde van de gebeurtenis op, legt die als fout vast en blijft de content draaien. Bij gebeurtenissen per frame heeft dat gevolgen voor meer dan één scriptinstantie. Elke ingeschakelde scriptinstantie krijgt `Update` (en eveneens `LateUpdate`, `FixedUpdate` en de gebeurtenissen na de updatefasen) binnen één ronde, achter elkaar in een volgorde die niet instelbaar is (zie [Uitvoeringsvolgorde](events.md#execution-order)). Een uitzondering in één instantie beëindigt de ronde, waardoor instanties die nog niet aan de beurt waren dat frame overslaan. Vang uitzonderingen op in code die elk frame aanroepen naar het spel doet. Er zijn twee afwijkende gevallen. Een uitzondering uit `OnWorldPermissionsChanged` wordt niet automatisch opgevangen, waardoor die gebeurtenis stopt bij het script waarin de uitzondering optrad en het logbestand een `TrapException` toont in plaats van de oorspronkelijke uitzondering (zie [Wereldrechten](world-permissions.md#when-your-script-learns-the-answer)). Een uitzondering in `OnAfterDeserialize`, een constructor of een veldinitialisatie stopt de hele module (zie [Uitvoering van scripts](architecture.md#when-your-script-throws)).

### Zoektermen voor logregels [#log-lines-to-search-for]

| Zoekterm | Betekenis | Vervolgstap |
| --- | --- | --- |
| `Scene loaded, setting up Wasm scripting for all objects.` | Verschijnt bij het laden van elke wereld voordat de scripts starten. | Verschijnt in plaats daarvan `World processing was done late`, raadpleeg dan die rij. |
| `Registering wasm for` | Het spel initialiseert een prop of avatar met scripts. | Ontbreekt de melding, dan is de prop of avatar zonder scripts geüpload. |
| `No WasmModuleAsset found on` | De content is gebouwd met scripts maar zonder gecompileerde module, waardoor geen enkel script erop draait. | Bouw opnieuw met de huidige CCK en los alle gemelde fouten op (zie hierboven). |
| `World processing was done late, WASM will not be available for this world.` | Het spel heeft de initialisatie van scripts voor de hele wereld overgeslagen. | Het script veroorzaakt dit probleem niet. Ga de wereld opnieuw in. |
| `requires Self scope, the target object is ExternalContent` | `WasmAccessDeniedException`: het script probeerde te schrijven naar een object buiten de eigen wereld, prop of avatar. | Wijzig alleen objecten binnen de eigen content. Zie [Rechten](permissions.md). |
| `requires Self owner context, this script runs as Other` | De aanroep werkt alleen op de client van de eigenaar, bijvoorbeeld de speler die de prop heeft gespawnd. | Controleer eerst `WasmUtils.GetOwnerContext()` of stuur een netwerkbericht naar de eigenaar. |
| `this script runs as None` | Een avatarscript heeft een toegangscontrole bereikt. In de huidige build van het spel mislukken al deze aanroepen. | Beperk avatarlogica tot aanroepen zonder toegangscontrole of verplaats de logica naar een prop of wereld. |
| `File Storage API is currently not permitted.` | Een wereld heeft `FileStorage` aangeroepen voordat de speler toestemming gaf. | Vraag het recht aan met `WorldPermissions.Request` en wacht op `OnWorldPermissionsChanged`. Zie [Wereldrechten](world-permissions.md). |
| `only https protocol is allowed in http api` | In een aanvraag voor wereldrechten stond een adres dat geen HTTPS gebruikt. | Gebruik uitsluitend adressen met `https://`. |
| `WasmVM threw a trap exception:` | Een aanroep is afgebroken tijdens het aanmaken van de scriptinstanties van de content en het herstellen van hun velden. Het spel markeert de scripts van de content als gecrasht, zodat ze geen gebeurtenissen meer ontvangen. | Lees de melding. Houd constructors en veldinitialisaties kort. |
| `TrapException` | Een aanroep is afgebroken doordat het [rekenbudget](limits.md#compute-budget) is overschreden, het script op een fatale fout stuitte of een uitzondering uit `OnWorldPermissionsChanged` niet is opgevangen. Bij overschrijding van het rekenbudget midden in de code is herstel niet mogelijk. Elke volgende aanroep naar die content leidt tot dezelfde melding totdat de content opnieuw wordt geladen. | Spreid zwaar werk over meerdere frames en vang uitzonderingen op in `OnWorldPermissionsChanged`. |
| `threw NullReferenceException` | Het script heeft een API-element aangeroepen op een object dat inmiddels was vernietigd. | Controleer met `obj == null` (of `obj.IsDestroyed()`) of het object nog bestaat voordat een opgeslagen referentie wordt gebruikt. |
| `InvalidOperationException` met `capped at 1000`, `must be a finite number`, `Uninitialized texture creation is not allowed`, `Texture dimensions are out of range` of `Global shader properties must use an id` | Een beveiligingscontrole heeft de argumenten geweigerd. | Blijf binnen de grenzen van de [beveiligingscontroles](limits.md#guards). |
| `NotImplementedException` | De aanroep bestaat, maar is in deze build niet geïmplementeerd, bijvoorbeeld `World.Name` of `Player.SetOriginPosition`. | Gebruik een andere aanpak. Zie [CVR-API](api/cvr-bindings.md). |
| `Purposely crashing the WasmVM.` | Het script heeft `CVRUtils.CrashVM()` aangeroepen, waardoor de scripts van de content stoppen. | Bij een opzettelijke crash is deze melding te verwachten. |
| `No WasmBehaviour Exists With Id:` | De content vraagt om een scriptinstantie die de module niet bevat, meestal doordat de module ouder is dan de scène. | Bouw opnieuw zodat de module en de content bij elkaar passen. |
| `Destroying the wrapper.` | Het aanmaken van een instantie van een object met scripts is mislukt en het spel heeft het object verwijderd. | Lees de daaropvolgende uitzondering. |
| `Failed to stub unresolved import` | Het spel kon een van de aanroepen die de module gebruikt niet voorbereiden. | Bouw opnieuw met de huidige CCK. |
| `Failed to load cached Wasm module` of `Failed to cache Wasm module for asset` | Alleen de modulecache heeft gefaald. Het spel compileert de module alsnog uit de bundel. | Op zichzelf heeft deze melding geen gevolgen. |
| `[Outbound] Dropped` | Bij het verzenden van een bundel netwerkberichten is een uitzondering opgetreden, waardoor de berichten verloren zijn gegaan. | Verstuur minder berichten en raadpleeg [Netwerkcommunicatie](networking.md). |

Sommige problemen laten geen sporen na in het logbestand. Een aanroep die alleen in werelden werkt, heeft in een prop of avatar geen effect. Het spel verwerpt zonder logregel een netwerkbericht van meer dan 8113 bytes of een bericht dat niet meer in de wachtrij van 256 KB past. Een UnityEvent-doel zonder `[ExternallyVisible]` wordt nooit aangeroepen en het spel meldt nergens wanneer een speler een toestemmingsverzoek negeert. In die gevallen zijn de validator en eigen `Debug.Log`-regels met herkenbare tags de enige aanknopingspunten.

## Werkwijze voor AI-assistenten [#for-ai-assistants]

Volg als AI-assistent bij elk ChilloutVR-script voor een gebruiker de volgende stappen.

1. Vraag of bepaal voor welk contenttype het script bedoeld is (wereld, prop of avatar). Daarvan hangt af welke API’s werken.
2. Schrijf het script uitsluitend met gedocumenteerde API’s. Controleer elk API-element van CVR en Unity in de verkenner bij [Beschikbare bindings](api/bindings-surface.mdx), bij [CVR-API](api/cvr-bindings.md) of in de validator. Verzin geen API’s, overloads of hulpfuncties.
3. Controleer het script als cvr.wiki bereikbaar is. Roep de tool `validate_script` aan op de MCP-server op `https://cvr.wiki/api/mcp` of doe een verzoek met `POST https://cvr.wiki/api/validate`. Vermeld de naam van de client in `User-Agent` en stel `target` in op het betreffende contenttype. Stuur scripts die naar elkaar verwijzen samen in `files`. Los alle meldingen met ernstniveau Error op en herhaal de controle totdat `success` de waarde true heeft. Meld als `compiler` de waarde `unavailable` heeft dat de C#-compilatie niet kon worden gecontroleerd.
4. Stop met proberen als cvr.wiki onbereikbaar is. Veel AI-sandboxes staan alleen sites op een vaste toelatingslijst toe, waardoor het verzoek de sandbox niet verlaat. Geef het script aan de gebruiker en vraag om het in de [Scriptvalidator](validator.mdx) te plakken en eventuele foutmeldingen door te sturen. Op claude.ai kan de gebruiker ook `cvr.wiki` aan de toegestane domeinen in de instellingen toevoegen of `https://cvr.wiki/api/mcp` als aangepaste connector instellen.
5. Lees ook de waarschuwingen. `CVR0101`, `CVR0102` en `CVR0103` betekenen dat het script compileert maar in een bepaald contenttype geen effect heeft of faalt. `CVR0018` en `CVR0021` wijzen op ontbrekende `[ExternallyVisible]`.
6. Meld de gebruiker op basis van de `summary` in welke contenttypen het script werkt en wat er in de Inspector nodig is (UnityEvent-koppelingen, `includedScripts`, wereldrechten).

Vraag om het logbestand als de gebruiker meldt dat het script compileert maar in het spel niet werkt. Baseer de diagnose op dat logbestand.

1. Vraag naar het contenttype (wereld, prop of avatar), of de gebruiker de eigenaar is (de prop heeft gespawnd of de wereld heeft geüpload), wat de gebruiker verwachtte en wat er daadwerkelijk gebeurde.
2. Geef de stappen om het logbestand te verzamelen aan de hand van het onderstaande bericht.
3. Zoek in het logbestand naar de regels in de [tabel hierboven](#log-lines-to-search-for), de tags van de eigen `Debug.Log`-meldingen en de namen van de klassen en methoden in het script.
4. Voeg als het logbestand geen aanknopingspunten biedt `Debug.Log`-regels met herkenbare tags toe rond het deel dat misgaat. Valideer het script opnieuw en vraag om een nieuw logbestand.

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

Een geslaagde compilatie bewijst niet dat een script ook werkt. De validator heeft namelijk geen zicht op de scène, de koppelingen in de Inspector of de andere spelers. Raad uitsluitend API’s aan die in de verkenner bij Beschikbare bindings of in de validator zijn gevonden. Citeer uit het logbestand alleen de regels die voor het probleem van belang zijn.

## Verwante onderwerpen [#related]

Bij de [Scriptvalidator](validator.mdx) staan de editor en de API-naslag. [Problemen en oplossingen](troubleshooting.md) groepeert veelvoorkomende problemen op symptoom. Het [buildproces](build-pipeline.md) legt uit hoe de build verloopt. De regels die tijdens het uitvoeren tot de logmeldingen leiden, staan onder [Limieten](limits.md), [Rechten](permissions.md), [Levenscyclus tijdens het uitvoeren](runtime-lifecycle.md) en [Netwerkcommunicatie](networking.md). [Scriptontwikkeling met AI](ai-assisted-authoring.md) bevat instructies voor AI-tools.
