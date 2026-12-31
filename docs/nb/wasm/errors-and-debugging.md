---
title: Kompileringsfeil og feilsøking
description: "Feil i WASM-skript i ChilloutVR, fra validatorens feilkoder til byggefeil i Unity og logglinjer i spillet, og hvordan årsaken til hver feil finnes."
tags: [wasm, troubleshooting, validator, debugging, ai]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "a4d470851bbd"
---

Feil i et WASM-skript kan vise seg på tre steder. Validatoren på cvr.wiki rapporterer koder fra C#-kompilatoren (`CS` og `WASM`) og ChilloutVR (`CVR`), Console i Unity viser hva som gikk galt da CCK bygde modulen, og spillets `Player.log` viser hva som skjer under kjøring. Rett først alle feilene i validatoren, og se deretter i Console etter byggefeil. Hvis skriptet kompilerer, men ikke virker, ta vare på `Player.log` før du starter spillet på nytt.

## Feilkilder [#where-errors-come-from]

Et skript går gjennom tre kontroller på vei inn i spillet. Hver av dem rapporterer problemer på sitt sted.

| Trinn | Hvor meldingene vises | Koder eller kjennetegn | Hva som fanges opp |
| --- | --- | --- | --- |
| 1. Validator | [Skriptvalidatoren](validator.mdx), `POST https://cvr.wiki/api/validate` eller MCP-verktøyet `validate_script` | `CS####`, `WASM####` (kilde `roslyn`) og `CVR####` (kilde `cvr`) | C#-feil fra kompilering mot versjon 0.0.86 av CCKs WASM-modul og tilhørende kildekodegenerator, samt brudd på reglene i ChilloutVR: API-er uten binding, kall i propper og avatarer til API-er for verdener, komponenter som fjernes, og manglende `partial` eller `[ExternallyVisible]`. |
| 2. CCK-bygging i Unity | Console i Unity, deretter dialogboksen «Script Compilation Failed» | `error CS`, `error NETSDK`, `error WASM`, `WasmCompilationException` | De samme kompileringsfeilene, men for alle skriptene CCK samler inn til byggingen, i tillegg til problemer med nedlasting og installasjon av verktøykjeden. |
| 3. Kjøring i spillet | `Player.log` i spillets datamappe | `WasmAccessDeniedException`, `TrapException`, `No WasmModuleAsset found` og andre | Kall som spillet avviser, overskridelser av beregningsbudsjettet, grensekontroller, manglende moduler, verdenstillatelser, nettverksfeil og dine egne meldinger fra `Debug.Log`. |

Gå gjennom kontrollene i denne rekkefølgen. En `CS`- eller `WASM`-feil fra validatoren stopper også CCK-byggingen fordi begge bruker samme kompilering (med mindre du utelot et skript som de andre bruker, se `CS0246` nedenfor). Kontrollene for `CVR` er strengere enn byggekontrollen. Et kall som bare virker i verdener, lar seg bygge også i et skript som validatoren kontrollerer som propskript, men har da ingen virkning. Tilsvarende gir `System.IO.Path` meldingen `CVR0003` selv om byggingen lykkes. Et skript som lar seg bygge, kan fortsatt være uten virkning i spillet. Når de to første kontrollene er i orden, gjenstår spilloggen.

## ChilloutVR-kontroller (CVR-koder) [#chilloutvr-checks-cvr-ids]

Validatoren rapporterer disse kodene med `source: "cvr"`. En kode har alltid samme betydning. I automatisk modus har hver kontroll den første alvorlighetsgraden som står i tabellen. Når du velger en innholdstype (`world`, `prop` eller `avatar`), får kontrollene av innholdstype (`CVR0101` til `CVR0104`) den andre alvorlighetsgraden.

| Kode | Alvorlighetsgrad | Betydning | Tiltak |
| --- | --- | --- | --- |
| `CVR0001` | Feil | En ubalanse i `{` `(` `[`, eller en tekststreng, interpolert tekststreng, tegnliteral eller blokkkommentar som ikke er avsluttet. | Lukk parentesen eller avslutt literalen som meldingen peker på. Ofte forsvinner flere av de etterfølgende feilene samtidig. |
| `CVR0002` | Feil | En `using`-deklarasjon for et navnerom som ikke finnes i sandkassen, for eksempel `System.IO`, `System.Net` eller `System.Runtime.InteropServices`. | Fjern `using`-deklarasjonen og koden som trenger den. Se [Utilgjengelige API-er](api/not-exposed.md) for alternativer. |
| `CVR0003` | Feil | En type som ikke finnes i sandkassen, for eksempel `UnityEngine.Application` eller `System.IO.File`. | Bruk et alternativ med binding, for eksempel `FileStorage` i en verden i stedet for `File`. |
| `CVR0004` | Feil | `[DllImport]`. Modulen kan ikke laste inn biblioteker med nativ kode. | Fjern attributtet. Samhandling med nativ kode støttes ikke. |
| `CVR0005` | Advarsel | Refleksjon: `Activator.CreateInstance`, `Type.GetType`, `.GetMethod(`, `Reflection.Emit` eller `dynamic`. Standard byggeoppsett setter `IlcDisableReflection`. | Bruk en `switch` eller en tabell med delegater, eller slå på `enableReflection` i `CCKWasmProjectDescriptor` og regn med en større modul. |
| `CVR0006` | Feil | En klasse arver fra `MonoBehaviour`. | Bruk `WasmScripting.WasmBehaviour` som basisklasse. |
| `CVR0007` | Advarsel | Ingen klasse i filen arver fra `WasmBehaviour`, så CCK finner ikke noe å kjøre når den samler inn skriptene. | Dette er i orden for en fil med hjelpekode. Ellers må skriptklassen være en `WasmBehaviour`. |
| `CVR0008` | Advarsel | En `WasmBehaviour`-klasse eller en type med `[WasmSerialized]` mangler `partial`. | Deklarer klassen med `public partial class`. For en `WasmBehaviour` stopper kompileringen også med `CS0260`. |
| `CVR0009` | Advarsel | En Unity-hendelse som WASM aldri sender ut, for eksempel `OnGUI` eller `OnApplicationQuit`. Metoden er en tom stub i `WasmBehaviour`. | Flytt logikken til en hendelse som faktisk inntreffer. Se [Hendelser](events.md). |
| `CVR0010` | Informasjon | Viser hvilke Unity-hendelser skriptet implementerer. | Ingen feil å rette. Kontroller at alle hendelsene du forventer, står i listen. Feilstavede navn kommer ikke med. |
| `CVR0011` | Informasjon | Viser hvilke spillhendelser skriptet implementerer. | Samme som for `CVR0010`. |
| `CVR0012` | Feil | Kall til et medlem av en CVR API-type som mangler i CCKs stubber. Meldingen viser hvilke metoder som finnes, og hvilken som ligner mest. | Bruk en av metodene i listen. Ikke dikt opp hjelpefunksjoner. |
| `CVR0013` | Advarsel | Et medlem av en Unity-type som skript kan bruke, men som spillet ikke gjør tilgjengelig. Meldingen viser nærmeste treff. | Rett skrivefeilen eller velg et medlem med binding i [bindingsoversikten](api/bindings-surface.mdx). |
| `CVR0014` | Advarsel | En lokal variabel med en type som verken har binding, finnes i CCK eller er deklarert i skriptet. | Legg til den manglende `using`-deklarasjonen, eller kontroller typen med alle skriptene samlet (se `CS0246` nedenfor). |
| `CVR0015` | Advarsel | Det samme problemet med et felt. | Samme som for `CVR0014`. |
| `CVR0016` | Informasjon | Et privat felt uten `[SerializeField]` eller `[WasmSerialized]` mottar ingen verdi fra editoren. Feltet starter med verdien fra feltinitialisatoren i spillet. | Legg til `[SerializeField]` hvis du vil sette verdien i Inspector. Felt som bare holder tilstand under kjøring, trenger ingen endring. Se [Serialisering](serialization.md). |
| `CVR0017` | Advarsel | Skriptet bruker navnet `UnityEngine.UI.Button`. CCKs WASM-modul mangler typen `Button`, så et felt eller en variabel av typen `Button` stopper også CCK-byggingen med `CS0246`. | Koble knappens On Click til en metode med `[ExternallyVisible]` i Inspector. Hvis skriptet skal endre `interactable`, deklarer feltet som `Selectable` og dra knappen til feltet. |
| `CVR0018` | Informasjon | En offentlig, ikke-statisk `void`-metode med høyst ett argument som ikke er en hendelsesmetode. Hvis en UnityEvent kaller den, trenger den `[ExternallyVisible]`. | Legg til `[ExternallyVisible]` på alle metoder som kalles av en knapp, av/på-bryter eller `CVRInteractable`. |
| `CVR0019` | Advarsel | `[ExternallyVisible]` på en metode som ikke er offentlig. | Deklarer metoden som `public`. |
| `CVR0020` | Advarsel | `[ExternallyVisible]` på en metode med mer enn ett argument. Vedvarende kall sender null eller ett argument. | Bruk ett argument av typen `int`, `float`, `string`, `bool` eller `Object`. |
| `CVR0021` | Advarsel | En metode som er angitt med navn i `TriggerScriptEvent("Name")` eller `SendCustomEvent("Name")`, mangler `[ExternallyVisible]`, så oppslag på metodenavnet gir ingen treff. | Legg til `[ExternallyVisible]`. |
| `CVR0101` | Advarsel, Feil | Et API som bare virker i verdener, brukes i en prop eller avatar. Kallet lastes inn, men har ingen virkning og returnerer standardverdier. | Omgi kallet med `#if CVR_SCRIPTING_CONTEXT_WORLD` eller flytt logikken til en verden. |
| `CVR0102` | Advarsel, Feil | En komponenttype som fjernes fra denne innholdstypen, slik at `GetComponent` aldri finner komponenten. | Bruk en komponent som står på tillatelseslisten for innholdstypen. |
| `CVR0103` | Informasjon, Feil | Et API som kaster et unntak i denne innholdstypen. I gjeldende spillbuild gjelder det alle medlemmer med tilgangskontroll i avatarskript. | Unngå kallet i denne innholdstypen. Se [Tillatelser og tilgangskontroll](permissions.md). |
| `CVR0104` | Informasjon, Advarsel | Bare deler av et API virker i denne innholdstypen. Enten beholdes en komponent bare på din egen avatar, eller så virker bare enkelte overlastede varianter av et medlem i propper og avatarer (på en prop virker bare konstruktøren `new Texture2D(...)` med åtte argumenter). | Bruk varianten meldingen oppgir, eller ta høyde for at komponenten mangler på andre spilleres kopier. |

Verdien av `success` i svaret blir false så snart en kontrollmelding fra en av kildene har alvorlighetsgraden feil. CVR-kontrollene leser én fil om gangen. En type som er deklarert i et annet av skriptene dine, gir derfor `CVR0014` eller `CVR0015` med mindre du sender alle filene samlet i `files`.

## Kompileringsfeil i C# [#c-compiler-errors]

Kontrollmeldingene fra `roslyn` kommer fra kompilering av skriptet med CCKs WASM-modul, og er dermed de samme som Unity viser under CCK-byggingen. Tabellen viser de vanligste feilene innholdsskapere møter, med faktiske meldinger fra validatoren og forklaring på hvorfor de oppstår i ChilloutVR.

| Kode | Melding (forkortet) | Årsak i ChilloutVR | Tiltak |
| --- | --- | --- | --- |
| `CS0260` | Missing partial modifier on declaration of type 'Hello'; another partial declaration of this type exists | CCKs kildekodegenerator legger til en ekstra `partial`-del i hver `WasmBehaviour` for serialisering og utsending av hendelser. | Skriv `public partial class Hello : WasmBehaviour`. |
| `CS1061` | 'Transform' does not contain a definition for 'positon' | En skrivefeil eller et medlem som CCKs WASM-modul mangler. Meldingen vises sammen med `CVR0013` og et forslag. | Bruk det foreslåtte medlemmet eller slå opp i [bindingsoversikten](api/bindings-surface.mdx). |
| `CS0117` | 'Networking' does not contain a definition for 'SendMesage' | Et statisk medlem som CVR API-typen mangler. Meldingen vises sammen med `CVR0012`, som lister metodene som finnes. | Velg en metode fra listen. |
| `CS0246` | The type or namespace name 'DoorController' could not be found | En manglende `using`-deklarasjon eller en type deklarert i et annet av skriptene dine som ikke inngikk i kompileringen. | Legg til `using`-deklarasjonen. Send alle skriptene i `files` når du bruker validatoren. Kontroller i Unity at det andre skriptet er knyttet til en `WasmBehaviour` i hierarkiet, eller står i `includedScripts` på `CCKWasmProjectDescriptor`. Hjelpeklasser som ikke er skriptkomponenter, må stå i listen. |
| `CS0103` | The name 'Application' does not exist in the current context | En variabel som ikke er deklarert, eller en Unity-type som mangler i mellomlaget. Unitys egen kompilering i editoren godtar typen, men WASM-kompileringen gjør det ikke. For typer sandkassen mangler, vises også `CVR0003`. | Deklarer variabelen eller erstatt typen med en som har binding. |
| `CS0029` | Cannot implicitly convert type 'string' to 'int' | Typene stemmer ikke overens, ofte fordi koden regner med feil returtype fra en CVR-metode. | Kontroller signaturen under [CVR-API-et](api/cvr-bindings.md) og konverter verdien eksplisitt. |
| `CS0115` | 'Hello.Update()': no suitable method found to override | Oppslag av Unity-hendelser i `WasmBehaviour` skjer etter metodenavn, uten overstyring. | Fjern `override` og skriv `void Update()`. |
| `CS7036` | There is no argument given that corresponds to the required parameter 'id' of 'MonoBehaviour.MonoBehaviour(long)' | Klassen arver fra `MonoBehaviour`, som mangler en parameterløs konstruktør i mellomlaget. Da vises også `CVR0006`. Feilen oppstår også hvis en type med `[WasmSerialized]` bare har en konstruktør med parametere, fordi den genererte koden kaller `new T()`. | Arv fra `WasmBehaviour` eller legg til en offentlig parameterløs konstruktør i typen som skal serialiseres. |
| `CS0122` | 'Data.Data()' is inaccessible due to its protection level | En type med `[WasmSerialized]` har en privat parameterløs konstruktør. Meldingen vises sammen med `WASM0001`. | Gjør konstruktøren offentlig. |
| `WASM0001` | Class 'Hello' must have an accessible parameterless constructor | CCKs kildekodegenerator rapporterer at den parameterløse konstruktøren til en `WasmBehaviour` eller en type med `[WasmSerialized]` ikke er tilgjengelig. Spillet oppretter skriptkomponenter med `new T()`. | Fjern konstruktøren eller gjør den offentlig. Legg oppsettskoden i `Awake` eller `Start` i stedet for i en konstruktør. |

Advarsler som `CS0169` (et felt brukes aldri) stopper ikke byggingen. `WASM0001` er den eneste koden kildekodegeneratoren i versjon 0.0.86 av CCKs WASM-modul definerer.

## Byggefeil i Unity [#build-errors-in-unity]

Når du bygger eller laster opp innhold, samler CCK inn skriptene, installerer verktøykjeden ved behov og kjører `dotnet publish`. [Byggeprosessen for WASM](build-pipeline.md) beskriver trinnene og prosjektet som genereres. Her ser du hvilke meldinger som vises hvis noe går galt.

Fremdriftslinjen viser hvilket trinn som pågår. «Installing .NET SDK», «Installing WASI SDK» og «Installing CCK Wasm Module» gjelder engangsnedlastinger til `ChilloutVR/CVRBuildTools/` i mappen for lokale programdata. «Compiling Wasm» sammen med «Compiling Scripts» betyr at kompileringen pågår. Når «Importing Compiled Wasm Module» vises, er kompileringen ferdig.

CCK leser kompilatorens utdata, både standardutdata og standardfeil, linje for linje. En linje som inneholder `: warning ` logges som en advarsel. En linje som inneholder `: error ` logges som en feil uavhengig av koden, så både `error CS`, `error NETSDK` og `error WASM0001` fra kildekodegeneratoren regnes som feil. Byggingen stopper hvis CCK har lest en feillinje eller hvis `dotnet publish` avsluttes med en annen kode enn 0. Da kaster CCK `WasmCompilationException` med avslutningskoden og alle utdatalinjene unntatt advarslene. Deretter vises dialogboksen «Script Compilation Failed» med teksten «Check logs for more info.» Selve årsaken finner du i de røde linjene og i unntaksteksten.

```text
<project>/Assets/Scripts/Door.cs(12,19): error CS1061: 'Transform' does not contain a definition for 'positon' and no accessible extension method 'positon' accepting a first argument of type 'Transform' could be found [<project>/Library/CCKWasmBuilds/<id>/WasmModule.csproj]
WasmCompilationException: Failed To Compile Wasm. dotnet publish exited with code <code>.
<every output line that is not a warning>
```

Slå opp koden i tabellene ovenfor, eller lim inn skriptet i validatoren, som rapporterer den samme feilen med linje- og kolonnenummer.

Andre utdatalinjer enn advarsler og feil vises bare i Console hvis du slår på «Verbose Wasm Build» på fanen Settings i kontrollpanelet til CCK. Ved byggefeil inngår de uansett i unntaksteksten. Hvis kompileringen lykkes, men `Assets/WasmModule.wasm` fortsatt mangler eller ikke lar seg importere, stopper byggingen med `FileNotFoundException` som oppgir filnavnet.

Før CCK 4.0.3-Preview.2-WASM regnet CCK bare linjer med `error CS` og `error NETSDK` som feil og ignorerte avslutningskoden. En feil med koden `WASM0001` lot dermed byggingen fortsette med den utgaven av `Assets/WasmModule.wasm` som eventuelt lå der fra før. Innhold som er bygget med en eldre CCK-versjon, kan derfor inneholde en utdatert modul eller mangle modulen helt. Bygg på nytt med gjeldende CCK hvis en skriptendring ikke har noen virkning i spillet, eller hvis spilloggen viser `No WasmModuleAsset found`.

Problemer under nedlasting gir meldingene `Failed to install .NET SDK 10.0.100-preview.5.25277.114`, `Failed to install WASI SDK 25.0` eller `Failed to install latest CCK Wasm Module`. Deretter vises unntaket (som regel en nettverksfeil under nedlastingen) og den samme dialogboksen. Kontroller at editoren har tilgang til `dot.net`, `github.com` og `files.chilloutvr.net`, og bygg på nytt. CCK kontrollerer avslutningskoden fra installasjonsskriptet for .NET og fra `tar`-kallet som pakker ut WASI SDK. Hvis et av dem feiler, kaster CCK et unntak som gjengir kommandoen, avslutningskoden og utdataene. Hvis en installasjon likevel etterlater en defekt mappe, slett `local-dotnet` under `CVRBuildTools` og bygg på nytt. Gjør det samme med `wasi-sdk` eller `CCKWasmModule` hvis en av disse mappene er defekt. CCK installerer bare verktøykjeden i Unity-editoren på Windows og Linux. Se [avsnittet om byggefeil under feilsøking](troubleshooting.md#build-time) hvis den første byggingen blir stående fast eller du får `NETSDK1005`.

Under byggingen logger CCK også én linje med `[RewireUnityEvents]` for hvert vedvarende UnityEvent-kall som peker til et skript, for eksempel `Door.Open() -> TriggerScriptEvent`. Hvis en knapp ikke reagerer, se etter metoden den skal kalle. En linje som slutter med `-> no-op (disabled)` eller en advarsel med `Unhandled argument mode` forklarer problemet. [Omkobling av Unity-hendelser](unity-events-rewiring.md) beskriver selve omkoblingen.

I CCKs testmodus kjører modulen i editoren og meldingene fra `Debug.Log` vises i Console i Unity. Det egner seg til raske kontroller, men bekreft resultatet i spillet. Eierskap og tilgangskontroller virker annerledes der, særlig for avatarskript ([Tillatelser og tilgangskontroll](permissions.md) forklarer hvorfor). Koden for fillagring i testmodus er også nyere enn den i spillet ([Fillagring](file-storage.md#differences-in-the-current-game-build)).

## Feilsøking i spillet [#runtime-debugging-in-the-game]

Når innholdet er i spillet, går alle meldingene fra spillet og skriptet til Unitys spillerlogg. [Spillogger](/logs/) beskriver loggen generelt. Her dreier det seg om sporene WASM-skript etterlater i loggen.

### Loggplassering [#where-the-log-is]

Gjeldende spillbuild skriver `Player.log` til Unitys mappe for varige data, som i ChilloutVR er mappen `ChilloutVR\ChilloutVR` under `AppData\LocalLow`. Spillets egne feilmeldinger oppgir filstien som `AppData\LocalLow\ChilloutVR\ChilloutVR\player.log`.

| System | Mappe |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux med Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` i Steam-biblioteket der spillet er installert |

Hver gang spillet starter, oppretter Unity en ny `Player.log` og gir den forrige loggen navnet `Player-prev.log`. Ta derfor vare på loggen før du starter spillet på nytt. Hvis du allerede har startet spillet på nytt én gang, ligger loggen for økten med feilen i `Player-prev.log`. Etter neste omstart er den borte.

### Åpning av loggmappen [#opening-the-logs-folder]

Åpne Settings i hovedmenyen, velg kategorien Support og trykk på «Open Logs Folder». På Windows åpner dette Filutforsker med `Player.log` markert. Med Proton starter knappen Wines egen Explorer, som ikke nødvendigvis åpner skrivebordsmiljøets filbehandler. Da er det enklere å åpne mappen ovenfor direkte.

### Loggformat [#what-the-log-looks-like]

Linjene fra spillets egen loggfunksjon har et tidsstempel og navnet på metoden som rapporterte meldingen, for eksempel `2026-12-08 21:44:10 (WasmScriptingBridge.Initialize:36 | Info) Scene loaded, setting up Wasm scripting for all objects.` Linjene fra Unitys `Debug`-klasse har ikke tidsstempel og etterfølges ofte av noen linjer med stakkspor.

`Debug.Log`, `Debug.LogWarning` og `Debug.LogError` har bindinger for alle innholdstyper og sender teksten uendret til Unitys `Debug.Log`, `LogWarning` og `LogError`. Linjen viser ikke hvilket skript som skrev den, så start hver melding med et søkbart merke, for eksempel `[Door]`. Logg gjerne også verdiene koden er avhengig av (eierkontekst, spiller-ID-er og resultatet fra `WorldPermissions.CurrentPermissions`), slik at loggen forteller mer enn hvor langt skriptet kom.

Når spillet avviser et kall eller kallet feiler, logger spillet en linje med `threw ... dispatching to the wasm module to handle.` og sender unntaket videre til skriptet. [Unntak i skriptet](#exceptions-in-your-script) viser hvordan dette ser ut, og hvordan du fanger opp unntaket.

### Unntak i skriptet [#exceptions-in-your-script]

Når spillet avviser et Unity- eller CVR-kall eller kallet feiler, får loggen en linje med navnet på kallet og unntakstypen, etterfulgt av selve unntaket. Navnet er spillets interne navn på kallet du gjorde. `FileStorage_fn_FileExists_1` tilsvarer `FileStorage.FileExists`, og `Transform_set_position_1` tilsvarer setteren til `transform.position`.

```text
FileStorage_fn_FileExists_1 threw WasmAccessDeniedException, dispatching to the wasm module to handle.
WasmScripting.WasmAccessDeniedException: File Storage API is currently not permitted.
You must request permissions from the user and the user must accept.
```

Deretter kaster kallet et unntak i skriptet. Hva en `catch` mottar, avhenger av hvordan CCK bygde modulen.

| Build | Hva en `catch` mottar |
| --- | --- |
| Release: Build & Test og opplastinger, med mindre Enable Debugging er slått på | For alle unntak spillet kastet, mottas en `WasmScripting.WasmRemoteException` med spillets melding, uansett hvilken type loggen oppgir. Unntak som kastes av din egen kode, beholder typen sin. |
| Debug: CCKs testmodus i Unity eller Enable Debugging på `CCKWasmProjectDescriptor` | Alle unntak som kastes i koden din, pakkes inn med det faktiske unntaket i `InnerException`. Innpakningens egen `Message` gir ingen nyttig informasjon, og en `catch` for en bestemt unntakstype treffer aldri. |

Fang derfor opp `Exception` og les `e.GetBaseException()`, som gir det faktiske unntaket i begge typer build.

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

Unngå å angi `WasmRemoteException` eller `WasmAccessDeniedException` i en `catch`. Unity kompilerer også skriptene mot CCKs egen kopi av API-et, som mangler `WasmRemoteException`. Dermed mislykkes kompileringen i Unity. I WASM-builden ligger ikke `WasmAccessDeniedException` i navnerommet `WasmScripting`, så der stopper i stedet CCK-byggingen med `CS0246`.

En Debug-build er også nyttig når et unntak ikke fanges opp. Feilmeldingen i loggen oppgir det opprinnelige unntaket og lister kodeinstruksjonene kjøringen gikk gjennom, med fil og linjenummer for hver instruksjon. Slå på Enable Debugging mens du leter etter feilen, og slå av innstillingen før opplasting. En Debug-build er uoptimalisert og gjør ekstra arbeid rundt hver instruksjon.

Hvis ingen del av koden din fanger opp et unntak, fanger kjøremiljøet det opp på slutten av hendelsen og logger det som en feil. Innholdet kjører videre. For hendelser som inntreffer for hvert bilde, rammer dette også andre skriptkomponenter. Alle aktiverte skriptkomponenter mottar `Update` (og på samme måte `LateUpdate`, `FixedUpdate` og hendelsene etter hver fase) i én gjennomgang, etter hverandre i en rekkefølge du ikke kan styre (se [Kjørerekkefølge](events.md#execution-order)). Et unntak i én komponent avslutter dermed gjennomgangen, og komponentene som ennå ikke har fått sin tur, går glipp av hendelsen for dette bildet. Fang opp unntak i kode som kaller spillet for hvert bilde. Det finnes to unntak fra denne håndteringen. Kjøremiljøet fanger ikke opp unntak fra `OnWorldPermissionsChanged`, så hendelsen stopper ved skriptet som kastet unntaket, og loggen viser `TrapException` i stedet for unntaket ditt (se [Verdenstillatelser](world-permissions.md#when-your-script-learns-the-answer)). Et unntak fra `OnAfterDeserialize`, en konstruktør eller en feltinitialisator stopper hele modulen (se [Kjøring av skript](architecture.md#when-your-script-throws)).

### Logglinjer for feilsøking [#log-lines-to-search-for]

| Søketekst | Betydning | Tiltak |
| --- | --- | --- |
| `Scene loaded, setting up Wasm scripting for all objects.` | Logges for hver verden ved innlasting, før skriptene starter. | Hvis `World processing was done late` vises i stedet, se raden for den meldingen. |
| `Registering wasm for` | Spillet klargjør en prop eller avatar med skript. | Hvis linjen mangler, ble proppen eller avataren lastet opp uten skript. |
| `No WasmModuleAsset found on` | Innholdet ble bygget med skript, men uten en kompilert modul, så ingen av skriptene kjører. | Bygg på nytt med gjeldende CCK og rett alle feil den rapporterer (se ovenfor). |
| `World processing was done late, WASM will not be available for this world.` | Spillet hoppet over klargjøringen av skriptene for hele verdenen. | Feilen skyldes ikke skriptet. Gå inn i verdenen på nytt. |
| `requires Self scope, the target object is ExternalContent` | `WasmAccessDeniedException`: Skriptet skrev til et objekt utenfor sin egen verden, prop eller avatar. | Endre bare objekter innenfor ditt eget innhold. Se [Tillatelser og tilgangskontroll](permissions.md). |
| `requires Self owner context, this script runs as Other` | Kallet virker bare på klienten som eier innholdet, for eksempel klienten til spilleren som satte ut proppen. | Kontroller `WasmUtils.GetOwnerContext()` først, eller send en nettverksmelding til eieren. |
| `this script runs as None` | Et avatarskript utløste en tilgangskontroll. I gjeldende spillbuild feiler alle slike kall. | Begrens avatarlogikken til kall uten tilgangskontroller, eller flytt den til en prop eller verden. |
| `File Storage API is currently not permitted.` | En verden kalte `FileStorage` før brukeren ga tillatelse. | Be om tillatelse med `WorldPermissions.Request` og vent på `OnWorldPermissionsChanged`. Se [Verdenstillatelser](world-permissions.md). |
| `only https protocol is allowed in http api` | Forespørselen om en verdenstillatelse inneholdt en adresse uten HTTPS. | Bruk bare adresser med `https://`. |
| `WasmVM threw a trap exception:` | Et kall ble avbrutt mens innholdets skriptkomponenter ble opprettet og feltverdiene gjenopprettet. Innholdets skript merkes som krasjet og mottar ingen flere hendelser. | Les meldingen. Hold konstruktører og feltinitialisatorer korte. |
| `TrapException` | Et kall ble avbrutt fordi det overskred [beregningsbudsjettet](limits.md#compute-budget), skriptet støtte på en fatal feil eller et unntak kom ut av `OnWorldPermissionsChanged`. Hvis budsjettet overskrides midt i koden, gjenopptas ikke kjøringen. Hvert senere kall til innholdet logger et nytt avbrudd til innholdet lastes inn på nytt. | Fordel krevende arbeid over flere bilder, og fang opp unntak i `OnWorldPermissionsChanged`. |
| `threw NullReferenceException` | Skriptet kalte et medlem på et objekt som var destruert. | Sjekk `obj == null` (eller `obj.IsDestroyed()`) før du bruker en lagret referanse. |
| `InvalidOperationException` med `capped at 1000`, `must be a finite number`, `Uninitialized texture creation is not allowed`, `Texture dimensions are out of range` eller `Global shader properties must use an id` | En grensekontroll avviste argumentene. | Hold deg innenfor [grenseverdiene](limits.md#guards). |
| `NotImplementedException` | Kallet finnes, men denne spillbuilden mangler implementasjonen, for eksempel for `World.Name` eller `Player.SetOriginPosition`. | Velg en annen fremgangsmåte. Se [CVR-API-et](api/cvr-bindings.md). |
| `Purposely crashing the WasmVM.` | Skriptet kalte `CVRUtils.CrashVM()`, som stopper innholdets skript. | Meldingen er forventet hvis dette var tilsiktet. |
| `No WasmBehaviour Exists With Id:` | Innholdet etterspurte en skriptkomponent som modulen ikke inneholder, som regel fordi modulen er eldre enn scenen. | Bygg på nytt slik at modulen og innholdet samsvarer. |
| `Destroying the wrapper.` | Instansiering av et objekt med skript mislyktes, og spillet fjernet objektet. | Les unntaket som følger. |
| `Failed to stub unresolved import` | Spillet klarte ikke å klargjøre et av kallene modulen bruker. | Bygg på nytt med gjeldende CCK. |
| `Failed to load cached Wasm module` eller `Failed to cache Wasm module for asset` | Feilen gjelder bare mellomlageret for moduler. Modulen kompileres i stedet fra ressurspakken. | Meldingen er i seg selv ufarlig. |
| `[Outbound] Dropped` | Et unntak under sending av en pulje med nettverksmeldinger førte til at meldingene gikk tapt. | Send mindre data og se [Nettverk](networking.md). |

Noen feil etterlater ingen spor i loggen. Et kall til et API for verdener har ingen virkning i en prop eller avatar. En nettverksmelding på mer enn 8113 byte, eller som får køen til å overstige 256 KB, forkastes uten en logglinje. En metode uten `[ExternallyVisible]` blir aldri kalt fra en UnityEvent, og hvis spilleren ignorerer en forespørsel om tillatelse, rapporteres det ingen steder. I disse tilfellene må du basere feilsøkingen på validatoren og dine egne merkede meldinger fra `Debug.Log`.

## Veiledning for AI-assistenter [#for-ai-assistants]

Følg denne fremgangsmåten hver gang du som AI-assistent skriver ChilloutVR-skript for en bruker.

1. Avklar om skriptet er til en verden, prop eller avatar. Spør brukeren hvis det ikke fremgår av oppgaven. Innholdstypen avgjør hvilke API-er som virker.
2. Skriv skriptet med bare det dokumenterte API-et. Slå opp hvert medlem fra CVR og Unity i [bindingsoversikten](api/bindings-surface.mdx), under [CVR-API-et](api/cvr-bindings.md) eller i validatoren. Ikke dikt opp API-er, overlastede varianter eller hjelpefunksjoner.
3. Kontroller skriptet hvis du har tilgang til cvr.wiki. Kall verktøyet `validate_script` på MCP-serveren på `https://cvr.wiki/api/mcp`, eller bruk `POST https://cvr.wiki/api/validate` med en `User-Agent` som oppgir klientens navn, og angi innholdstypen i `target`. Send skript som viser til hverandre, samlet i `files`. Rett alle kontrollmeldinger med alvorlighetsgraden feil, og kontroller på nytt til `success` er true. Hvis `compiler` er `unavailable`, opplys at C#-kompileringen ikke kunne kontrolleres.
4. Avslutt forsøket hvis du ikke har tilgang til cvr.wiki. Mange AI-sandkasser tillater bare tilgang til en fast liste med nettsteder, slik at forespørselen feiler før den forlater miljøet. Gi brukeren skriptet og be vedkommende lime det inn i [skriptvalidatoren](validator.mdx) og sende deg eventuelle feilmeldinger. På claude.ai kan brukeren i stedet legge til `cvr.wiki` som et tillatt domene i innstillingene, eller legge til `https://cvr.wiki/api/mcp` som en egendefinert kobling.
5. Les også advarslene. `CVR0101`, `CVR0102` og `CVR0103` betyr at skriptet kompilerer, men at kallene er uten virkning eller feiler i enkelte innholdstyper. `CVR0018` og `CVR0021` peker på manglende `[ExternallyVisible]`.
6. Bruk `summary` til å fortelle brukeren hvilke innholdstyper skriptet virker i, og hva som kreves i Inspector (UnityEvent-koblinger, `includedScripts`, verdenstillatelser).

Be om spilloggen hvis brukeren melder at skriptet kompilerer, men ikke virker i spillet. Unngå å gjette på årsaken.

1. Spør hvilken innholdstype skriptet er knyttet til (verden, prop eller avatar), om brukeren eier innholdet (har satt ut proppen eller lastet opp verdenen), hva brukeren forventet, og hva som faktisk skjedde.
2. Forklar hvordan brukeren finner loggen ved hjelp av meldingen nedenfor.
3. Søk i loggen etter linjene i [tabellen ovenfor](#log-lines-to-search-for), merkene i dine egne `Debug.Log`-meldinger og navnene på klassene og metodene.
4. Legg til merkede `Debug.Log`-linjer rundt den delen av koden som feiler, hvis loggen ikke gir svar. Valider skriptet på nytt og be om en ny logg.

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

En vellykket kompilering bekrefter bare at skriptet lar seg bygge. Validatoren har ingen tilgang til scenen, koblingene i Inspector eller de andre spillerne. Påstå derfor ikke at skriptet virker bare fordi det kompilerer. Anbefal bare API-er du har funnet i bindingsoversikten eller validatoren. Siter de relevante logglinjene for brukeren i stedet for å gjengi hele loggen.

## Relaterte sider [#related]

[Skriptvalidatoren](validator.mdx) har en editor og tilhørende API-referanse. [Feilsøking](troubleshooting.md) grupperer vanlige feil etter symptom. [Byggeprosessen for WASM](build-pipeline.md) beskriver hvordan byggingen foregår. Reglene under kjøring som ligger bak loggmeldingene, er beskrevet under [Grenser](limits.md), [Tillatelser og tilgangskontroll](permissions.md), [Livssyklusen til skript](runtime-lifecycle.md) og [Nettverk](networking.md). [AI-assistert skriptskriving](ai-assisted-authoring.md) gir veiledning til AI-verktøy.
