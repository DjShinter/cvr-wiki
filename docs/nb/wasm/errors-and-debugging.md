---
title: Kompileringsfeil og feilsøking
description: Feilsøking av WASM-skript for ChilloutVR ved hjelp av kodene i skriptvalidatoren, byggefeilene i Unity og meldingene i spilloggen.
tags: [wasm, troubleshooting, validator, debugging, ai]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "bd832f3ae8cf"
---

Feil i et WASM-skript kan vise seg i validatoren, under bygging eller først når skriptet kjører i spillet. Validatoren på cvr.wiki rapporterer koder fra C#-kompileringen (`CS` og `WASM`) og fra ChilloutVR-kontrollene (`CVR`), mens Console i Unity viser hva som gikk galt da CCK bygde modulen. Det som skjer under kjøring, finner du i spillets `Player.log`.

Rett først alle feilene validatoren finner, og se deretter etter byggefeil i Console. Hvis skriptet kompileres uten å fungere i spillet, ta vare på `Player.log` før du starter spillet på nytt.

## Feilkilder [#where-errors-come-from]

Fra validering til kjøring i spillet har hvert trinn sitt eget sted for feilmeldinger.

| Trinn | Sted | Koder eller kjennetegn | Problemer som avdekkes |
| --- | --- | --- | --- |
| 1. Validering | [Skriptvalidatoren](validator.mdx), `POST https://cvr.wiki/api/validate` eller MCP-verktøyet `validate_script` | `CS####`, `WASM####` (kilde `roslyn`) og `CVR####` (kilde `cvr`) | Validatoren finner C#-feil ved å kompilere skriptet mot versjon 0.0.86 av CCKs WASM-modul med den tilhørende kildekodegeneratoren. ChilloutVR-kontrollene avdekker API-er uten binding, kall fra propper og avatarer til API-er som bare er tilgjengelige i verdener, komponenter som spillet fjerner, og manglende `partial` eller `[ExternallyVisible]`. |
| 2. Bygging med CCK i Unity | Først i Console i Unity, deretter i dialogboksen «Script Compilation Failed» | `error CS`, `error NETSDK`, `error WASM`, `WasmCompilationException` | CCK rapporterer de samme kompileringsfeilene for alle skriptene som inngår i byggingen, samt feil ved nedlasting og installasjon av verktøykjeden. |
| 3. Kjøring i spillet | `Player.log` i datamappen til spillet | `WasmAccessDeniedException`, `TrapException`, `No WasmModuleAsset found` og lignende | Meldinger om tilgangskontroller, overskridelser av beregningsbudsjettet, grensekontroller, manglende moduler, verdenstillatelser og nettverksfeil, samt skriptets egne meldinger fra `Debug.Log`. |

Følg rekkefølgen i tabellen. Hvis skriptet får feil i validatoren, stopper også byggingen i CCK. Selv om skriptet lar seg bygge, kan det hende at det ikke gjør noe i spillet. Når de to første trinnene går gjennom uten feil, er spilloggen det eneste stedet å lete.

## ChilloutVR-kontroller (CVR-koder) [#chilloutvr-checks-cvr-ids]

Hver kode har en fast betydning, og validatoren oppgir `source: "cvr"` i kontrollmeldingen. I automatisk modus gjelder den første alvorlighetsgraden i tabellen. Når du velger en innholdstype (`world`, `prop` eller `avatar`), øker alvorlighetsgraden til den andre verdien for kontrollene som gjelder innholdstype (`CVR0101` til `CVR0104`).

| Kode | Alvorlighetsgrad | Betydning | Tiltak |
| --- | --- | --- | --- |
| `CVR0001` | Feil | En parentes eller klamme uten motstykke (`{` `(` `[`), eller en streng, interpolert streng, tegnliteral eller blokkkommentar som ikke er avsluttet. | Lukk parentesen eller klammen, eller avslutt literalen eller kommentaren som meldingen peker på. Da forsvinner ofte følgefeilene. |
| `CVR0002` | Feil | En `using` viser til et navnerom som sandkassen ikke har, for eksempel `System.IO`, `System.Net` eller `System.Runtime.InteropServices`. | Fjern både `using` og koden som trenger direktivet. Se [Utilgjengelige API-er](api/not-exposed.md) for alternativer. |
| `CVR0003` | Feil | Sandkassen mangler typen, for eksempel `UnityEngine.Application` eller `System.IO.File`. | Velg et alternativ med binding. I et verdensskript kan du for eksempel bruke `FileStorage` som erstatning for `File`. |
| `CVR0004` | Feil | Attributtet `[DllImport]` er i bruk, selv om modulen ikke kan laste inn biblioteker med maskinkode. | Fjern attributtet, siden modulen ikke støtter kall til maskinkode. |
| `CVR0005` | Advarsel | Skriptet bruker refleksjon gjennom `Activator.CreateInstance`, `Type.GetType`, `.GetMethod(`, `Reflection.Emit` eller `dynamic`. Med standardinnstillingene setter CCK `IlcDisableReflection` under bygging. | Erstatt refleksjonen med en `switch` eller en tabell med delegater. Hvis du aksepterer at modulen blir større, kan du også slå på `enableReflection` på `CCKWasmProjectDescriptor`. |
| `CVR0006` | Feil | En klasse har `MonoBehaviour` som basisklasse. | Bruk `WasmScripting.WasmBehaviour` som basisklasse. |
| `CVR0007` | Advarsel | CCK finner ingen klasse å kjøre når den går gjennom skriptene under bygging, fordi ingen av klassene i filen arver fra `WasmBehaviour`. | Se bort fra advarselen hvis filen bare inneholder hjelpekode. La ellers skriptklassen arve fra `WasmBehaviour`. |
| `CVR0008` | Advarsel | En `WasmBehaviour`-klasse eller en type med `[WasmSerialized]` mangler modifikatoren `partial`. | Bruk deklarasjonen `public partial class`. Er det en `WasmBehaviour`-klasse, stopper også kompileringen med `CS0260`. |
| `CVR0009` | Advarsel | WASM sender aldri ut denne Unity-hendelsen, for eksempel `OnGUI` eller `OnApplicationQuit`. Hendelsen har bare en tom stub på `WasmBehaviour`. | Flytt logikken til en hendelse som WASM sender ut. Se [Hendelser](events.md). |
| `CVR0010` | Info | Oversikt over Unity-hendelsene skriptet implementerer. | Meldingen krever ingen retting. Kontroller at listen inneholder alle hendelsene du forventer, siden feilstavede hendelsesnavn uteblir. |
| `CVR0011` | Info | Oversikt over spillhendelsene skriptet implementerer. | Gjør samme kontroll som for `CVR0010`. |
| `CVR0012` | Feil | Kallet viser til et medlem på en type i CVR-API-et som CCKs stubber mangler. Kontrollmeldingen viser metodene som finnes, og foreslår den som ligner mest. | Bruk en av metodene i listen, og hold deg til eksisterende hjelpefunksjoner. |
| `CVR0013` | Advarsel | Unity-typen har binding, men spillets bindingskode gjør ikke dette medlemmet tilgjengelig. Kontrollmeldingen foreslår medlemmet som ligner mest. | Rett en eventuell skrivefeil, eller velg et medlem med binding fra [bindingsoversikten](api/bindings-surface.mdx). |
| `CVR0014` | Advarsel | En lokal variabel har en type som mangler binding og ikke finnes i CCK eller i skriptets egne deklarasjoner. | Legg til `using`-direktivet som mangler, eller kontroller typen med alle skriptene samlet (se `CS0246` nedenfor). |
| `CVR0015` | Advarsel | Samme typeproblem, men for et felt. | Følg rådet for `CVR0014`. |
| `CVR0016` | Info | Et privat felt mangler `[WasmSerialized]`, så serialiseringen tar ikke med feltverdien. | Legg til `[WasmSerialized]` hvis feltverdien skal bevares. Ellers kan du se bort fra meldingen. Se [Serialisering](serialization.md). |
| `CVR0017` | Advarsel | Typen hører til brukergrensesnittet og mangler egen bindingskode. Det gjelder for eksempel `UnityEngine.UI.Button` og `TMP_InputField`. | Bruk vedvarende UnityEvent-kall i Inspector til å koble grensesnittet til skriptet. Unngå å kalle metodene på typen fra skriptet. |
| `CVR0018` | Info | Metoden er offentlig, ikke-statisk og har returtypen `void`. Den tar høyst ett argument og er ingen hendelse, så den trenger `[ExternallyVisible]` hvis en UnityEvent kaller den. | Legg til `[ExternallyVisible]` på hver metode som en knapp, en av/på-bryter eller en `CVRInteractable` kaller. |
| `CVR0019` | Advarsel | Attributtet `[ExternallyVisible]` står på en metode uten offentlig tilgang. | Deklarer metoden som `public`. |
| `CVR0020` | Advarsel | Metoden med `[ExternallyVisible]` tar mer enn ett argument, mens et vedvarende kall kan sende høyst ett. | Endre metoden slik at den tar ett argument av typen `int`, `float`, `string`, `bool` eller `Object`. |
| `CVR0021` | Advarsel | Metoden som `TriggerScriptEvent("Name")` eller `SendCustomEvent("Name")` viser til, mangler `[ExternallyVisible]`, så oppslag etter metodenavn finner den ikke. | Merk metoden med `[ExternallyVisible]`. |
| `CVR0101` | Advarsel, feil | Skriptet på en prop eller avatar bruker et API som bare er tilgjengelig i verdener. Spillet laster inn skriptet, men kallet har ingen virkning og returnerer standardverdier. | Avgrens kallet med `#if CVR_SCRIPTING_CONTEXT_WORLD`, eller flytt logikken til en verden. |
| `CVR0102` | Advarsel, feil | Spillet fjerner slike komponenter fra den aktuelle innholdstypen, så `GetComponent` finner dem aldri. | Velg en komponent på tillatelseslisten for innholdstypen. |
| `CVR0103` | Info, feil | API-et kaster et unntak for denne innholdstypen. I gjeldende spillbuild gjelder det alle medlemmer med tilgangskontroll som et avatarskript kaller. | Unngå å bruke kallet for den innholdstypen. Se [Tillatelser og tilgangskontroll](permissions.md). |
| `CVR0104` | Info, advarsel | Spillet beholder komponenten bare på den lokale spillerens egen avatar. | Regn med at andre spilleres kopier av avataren mangler komponenten. |
| `CVR0105` | Info, advarsel | For propper og avatarer har bare enkelte overlastede varianter av medlemmet binding. Slike forskjeller finnes ikke i gjeldende spillbuild, så denne koden skal foreløpig ikke vises. | Velg varianten som typesiden oppgir, eller flytt kallet til et verdensskript. |

Validatoren setter `success` til «false» i svaret så snart en av kildene rapporterer en kontrollmelding som er klassifisert som feil. CVR-kontrollene leser én fil om gangen, så en type som er deklarert i et annet skript, utløser `CVR0014` eller `CVR0015` med mindre du sender inn alle filene samlet i `files`.

## Kompileringsfeil i C# [#c-compiler-errors]

Kontrollmeldingene fra `roslyn` kommer fra kompilering mot CCKs WASM-modul, så Unity viser de samme feilene når CCK bygger. Tabellen gjengir de vanligste feilmeldingene fra validatoren og forklarer hva som utløser dem i ChilloutVR.

| Kode | Feilmelding (forkortet) | Årsak i ChilloutVR | Tiltak |
| --- | --- | --- | --- |
| `CS0260` | Missing partial modifier on declaration of type 'Hello'; another partial declaration of this type exists | CCKs kildekodegenerator legger til en ekstra `partial`-deklarasjon for hver `WasmBehaviour` for å håndtere serialisering og utsending av hendelser. | Bruk deklarasjonen `public partial class Hello : WasmBehaviour`. |
| `CS1061` | 'Transform' does not contain a definition for 'positon' | Et navn er feilstavet, eller medlemmet mangler i bibliotekene i mellomlaget. Feilen vises sammen med `CVR0013` og et forslag til riktig medlem. | Bruk medlemmet validatoren foreslår, eller slå opp i [bindingsoversikten](api/bindings-surface.mdx). |
| `CS0117` | 'Networking' does not contain a definition for 'SendMesage' | Typen i CVR-API-et mangler det statiske medlemmet. Samtidig viser `CVR0012` hvilke metoder typen har. | Velg en av metodene i kontrollmeldingen. |
| `CS0246` | The type or namespace name 'DoorController' could not be found | Koden mangler et `using`-direktiv, eller typen er deklarert i et annet skript som ikke inngikk i kompileringen. | Legg til `using`-direktivet. Send alle skriptene i `files` når du bruker validatoren. Kontroller i Unity at det andre skriptet er knyttet til en `WasmBehaviour` i hierarkiet, eller at det står i `includedScripts` på `CCKWasmProjectDescriptor`. Hjelpeklasser som ikke er skriptkomponenter, må stå i den listen. |
| `CS0103` | The name 'Application' does not exist in the current context | Variabelen mangler en deklarasjon, eller mellomlaget mangler Unity-typen. En slik type kan passere kompileringen i Unity-editoren selv om den stopper WASM-kompileringen. For typer sandkassen mangler, vises også `CVR0003`. | Deklarer variabelen, eller erstatt typen med en som har binding. |
| `CS0029` | Cannot implicitly convert type 'string' to 'int' | Typene stemmer ikke overens, ofte fordi koden forventer feil returtype fra en CVR-metode. | Slå opp signaturen under [Vertsfunksjoner i CVR](api/cvr-bindings.md) og konverter verdien eksplisitt. |
| `CS0115` | 'Hello.Update()': no suitable method found to override | Kjøremiljøet finner Unity-hendelsene på `WasmBehaviour` ved å slå opp metodenavnene. Hendelsesmetodene overstyres ikke. | Fjern `override` og bruk deklarasjonen `void Update()`. |
| `CS7036` | There is no argument given that corresponds to the required parameter 'id' of 'MonoBehaviour.MonoBehaviour(long)' | Klassen arver fra `MonoBehaviour`, som mangler en parameterløs konstruktør i mellomlaget. Da vises også `CVR0006`. Feilen oppstår dessuten hvis en type med `[WasmSerialized]` bare har en konstruktør med parametere, fordi den genererte koden kaller `new T()`. | Bruk `WasmBehaviour` som basisklasse, eller legg til en offentlig parameterløs konstruktør i typen som skal serialiseres. |
| `CS0122` | 'Data.Data()' is inaccessible due to its protection level | Typen med `[WasmSerialized]` har en privat parameterløs konstruktør, så feilen vises sammen med `WASM0001`. | Gi konstruktøren offentlig tilgang. |
| `WASM0001` | Class 'Hello' must have an accessible parameterless constructor | CCKs kildekodegenerator rapporterer at den parameterløse konstruktøren til en `WasmBehaviour` eller en type med `[WasmSerialized]` er utilgjengelig. Spillet bruker `new T()` for å opprette instanser av skriptkomponenter. | Fjern konstruktøren eller gi den offentlig tilgang. Bruk `Awake` eller `Start` til oppsettet som ellers ville ligget i konstruktøren. |

CCK fortsetter byggingen ved advarsler som `CS0169`, som betyr at et felt aldri brukes. Kildekodegeneratoren i versjon 0.0.86 av CCKs WASM-modul definerer bare én kode, `WASM0001`.

## Byggefeil i Unity [#build-errors-in-unity]

Når du bygger eller laster opp innhold, samler CCK inn skriptene og kjører `dotnet publish` etter å ha installert verktøykjeden ved behov. [Byggeprosessen for WASM](build-pipeline.md) beskriver trinnene og prosjektet som CCK genererer. Meldingene nedenfor viser hvor byggingen stopper når det oppstår en feil.

Fremdriftslinjen viser hvilket trinn som pågår. Meldingene «Installing .NET SDK», «Installing WASI SDK» og «Installing CCK Wasm Module» gjelder engangsnedlastinger til `ChilloutVR/CVRBuildTools/` i mappen for lokale programdata. Mens kompileringen pågår, viser CCK «Compiling Wasm» sammen med «Compiling Scripts». Når «Importing Compiled Wasm Module» vises, er kompileringen ferdig.

`WasmBuildUtility` i `Assembly-CSharp-Editor.dll` leser både standardutdata og standardfeil fra kompilatoren linje for linje. Den logger linjer med `: warning ` som advarsler og linjer med `: error ` som feil, uansett hvilken kode de har. Det omfatter `error CS`, `error NETSDK` og `error WASM0001` fra kildekodegeneratoren. CCK stopper byggingen hvis utdataene inneholder en feillinje, eller hvis `dotnet publish` avsluttes med en annen kode enn 0. Da kaster CCK `WasmCompilationException` med avslutningskoden og alle utdatalinjene unntatt advarslene, før dialogboksen «Script Compilation Failed» viser «Check logs for more info.» Årsaken står i de røde linjene i Console og i unntaksteksten, mens dialogboksen bare henviser til loggen.

```text
<project>/Assets/Scripts/Door.cs(12,19): error CS1061: 'Transform' does not contain a definition for 'positon' and no accessible extension method 'positon' accepting a first argument of type 'Transform' could be found [<project>/Library/CCKWasmBuilds/<id>/WasmModule.csproj]
WasmCompilationException: Failed To Compile Wasm. dotnet publish exited with code <code>.
<every output line that is not a warning>
```

Slå opp koden i tabellene ovenfor, eller lim inn skriptet i validatoren for å få den samme feilmeldingen med linje- og kolonnenummer.

Hvis du vil se andre utdatalinjer enn feil og advarsler i Console, må du slå på «Verbose Wasm Build» på fanen Settings i kontrollpanelet til CCK. CCK tar uansett med disse linjene i unntaksteksten ved byggefeil. Hvis kompileringen lykkes, men `Assets/WasmModule.wasm` mangler eller ikke lar seg importere, stopper byggingen med `FileNotFoundException`, som oppgir filnavnet.

Før versjon 4.0.3-Preview.2-WASM regnet CCK bare linjer med `error CS` eller `error NETSDK` som feil og så bort fra avslutningskoden. Ved en `WASM0001`-feil fortsatte dermed byggingen med den utgaven av `Assets/WasmModule.wasm` som eventuelt lå der fra før. Innhold som er bygget med en eldre CCK-versjon, kan derfor ha en utdatert modul eller mangle modulen helt. Bygg på nytt med gjeldende CCK hvis en endring i skriptet ikke får virkning i spillet, eller hvis spilloggen viser `No WasmModuleAsset found`.

Ved nedlastingsproblemer viser CCK `Failed to install .NET SDK 10.0.100-preview.5.25277.114`, `Failed to install WASI SDK 25.0` eller `Failed to install latest CCK Wasm Module`. Deretter kommer unntaket, som oftest skyldes en nettverksfeil under nedlastingen, og den samme dialogboksen. Kontroller at Unity-editoren når `dot.net`, `github.com` og `files.chilloutvr.net` før du bygger på nytt.

CCK kontrollerer avslutningskoden fra både .NET-installasjonsskriptet og `tar`-kallet som pakker ut WASI SDK. Hvis en av kommandoene feiler, kaster CCK et unntak som gjengir kommandoen, avslutningskoden og utdataene. Hvis installasjonen likevel etterlater en defekt mappe, slett `local-dotnet` under `CVRBuildTools` og bygg på nytt. Gjør det samme med `wasi-sdk` eller `CCKWasmModule` hvis det er en av dem som er defekt. CCK installerer verktøykjeden bare i Unity-editoren på Windows og Linux. Se [avsnittet om byggefeil](troubleshooting.md#build-time) hvis den første byggingen blir stående, eller hvis du får `NETSDK1005`.

Under bygging skriver CCK også én linje merket `[RewireUnityEvents]` for hvert vedvarende UnityEvent-kall som peker til et skript, for eksempel `Door.Open() -> TriggerScriptEvent`. Hvis en knapp ikke reagerer, se etter metoden som knappen skal kalle. En linje som slutter med `-> no-op (disabled)`, eller en advarsel med `Unhandled argument mode`, forklarer hva som skjedde. Selve omkoblingen er beskrevet under [Omkobling av Unity-hendelser](unity-events-rewiring.md).

I CCKs testmodus kjører modulen i Unity-editoren, der meldingene fra `Debug.Log` vises i Console. Testmodusen egner seg til raske kontroller, men bekreft resultatet i spillet, der eierskap og tilgangskontroller fungerer annerledes, særlig for avatarskript. Se [Tillatelser og tilgangskontroll](permissions.md) for en forklaring.

## Feilsøking i spillet [#runtime-debugging-in-the-game]

I spillet går alle meldingene fra verten og skriptet til Unitys spillerlogg. [Spillogger](/logs/) beskriver loggen generelt, mens avsnittene nedenfor tar for seg meldingene som gjelder WASM.

### Loggplassering [#where-the-log-is]

I gjeldende spillbuild ligger `Player.log` i Unitys mappe for varige data, som for ChilloutVR er `ChilloutVR\ChilloutVR` under `AppData\LocalLow`. I spillets egne feilmeldinger står filstien som `AppData\LocalLow\ChilloutVR\ChilloutVR\player.log`.

| System | Loggmappe |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux med Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` i Steam-biblioteket der spillet er installert |

Ta vare på loggen før du starter spillet på nytt. Ved hver oppstart oppretter Unity en ny `Player.log` og gir den forrige loggen navnet `Player-prev.log`. Hvis du allerede har startet spillet på nytt én gang, ligger loggen for økten med feilen i `Player-prev.log`. Ved neste omstart forsvinner loggen for den økten.

### Åpning av loggmappen [#opening-the-logs-folder]

Gå til Settings i hovedmenyen, velg kategorien Support og trykk på «Open Logs Folder». På Windows åpner knappen Filutforsker og markerer `Player.log`. Med Proton starter knappen Wines egen Explorer, som ikke nødvendigvis åpner skrivebordsmiljøets filbehandler. Da er det enklere å åpne mappen i tabellen direkte.

### Loggformat [#what-the-log-looks-like]

Spillets egne logglinjer begynner med et tidsstempel og navnet på metoden som skrev meldingen, som i `2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.` Meldingene fra Unitys `Debug`-klasse mangler tidsstempel og har ofte noen linjer med stakkspor etter seg.

`Debug.Log`, `Debug.LogWarning` og `Debug.LogError` har bindinger for alle innholdstyper og videresender meldingsteksten uendret til Unitys `Debug.Log`, `LogWarning` og `LogError`. Logglinjen oppgir ikke hvilket skript meldingen kom fra, så innled hver melding med et søkbart merke, for eksempel `[Door]`. Logg også verdiene koden avhenger av, som eierkontekst, spiller-ID-er og resultatet fra `WorldPermissions.CurrentPermissions`, så du får vite mer enn hvor langt skriptet kom.

Når en binding kaster et unntak, logger verten `<import> threw <ExceptionType>, dispatching to the wasm module to handle.` sammen med hele unntaket. Verten sender så unntaket videre til skriptet, der du kan fange det opp. Navnet på importen, for eksempel `FileStorage_fn_FileExists_1`, viser hvilket API som utløste unntaket. Hvis skriptet lar unntaket gå videre, kommer meldingen som regel på nytt rett etterpå, denne gangen med en heksadesimal adresse først.

### Logglinjer for feilsøking [#log-lines-to-search-for]

| Søketekst | Betydning | Tiltak |
| --- | --- | --- |
| `Scene loaded, setting up Wasm scripting for all objects.` | Verten klargjør WASM-modulen til verdenen. | Bygg verdenen på nytt hvis den har skript, men logglinjen mangler. Det betyr at verdenen mangler en `WasmVMAnchor`. |
| `Registering wasm for` | Verten klargjør en prop eller avatar som har en WASM-modul. | Hvis logglinjen mangler, ble proppen eller avataren lastet opp uten modul. |
| `No WasmModuleAsset found on` | Innholdet har en `WasmVMAnchor`, men mangler modulen, så ingen av skriptene på innholdet kjører. | Bygg på nytt med gjeldende CCK og rett alle feil den rapporterer (se ovenfor). |
| `World processing was done late, WASM will not be available for this world.` | Verten hoppet over WASM-oppsettet for hele verdenen. | Gå inn i verdenen på nytt, siden feilen oppstår utenfor skriptet. |
| `requires Self scope, the target object is ExternalContent` | Skriptets forsøk på å skrive til et objekt utenfor innholdets eget rotobjekt utløste `WasmAccessDeniedException`. | Endre bare objekter under rotobjektet til innholdet som skriptet er knyttet til. Se [Tillatelser og tilgangskontroll](permissions.md). |
| `requires Self owner context, this script runs as Other` | Kallet kan bare kjøres på klienten som eier innholdet, for eksempel klienten til spilleren som satte ut proppen. | Bruk `WasmUtils.GetOwnerContext()` til å sjekke eierkonteksten først, eller send en nettverksmelding til eieren. |
| `this script runs as None` | Et kall fra et avatarskript utløste en tilgangskontroll. I gjeldende spillbuild avviser spillet alle slike kall. | Begrens avatarlogikken til kall uten tilgangskontroll, eller flytt den til en prop eller verden. |
| `File Storage API is currently not permitted.` | Et verdensskript kalte `FileStorage` før brukeren ga tillatelse. | Be om tillatelse med `WorldPermissions.Request` og vent til `OnWorldPermissionsChanged` inntreffer. Se [Verdenstillatelser](world-permissions.md). |
| `only https protocol is allowed in http api` | Forespørselen om en verdenstillatelse inneholdt en adresse uten HTTPS. | Oppgi bare adresser som begynner med `https://`. |
| `WasmVM threw a trap exception:` | Det oppsto et WASM-avbrudd da en skriptinstans skulle opprettes eller lastes inn. Den virtuelle maskinen merkes som krasjet og mottar ingen flere hendelser. | Les feilmeldingen. Hold `Awake`, `Start` og feltinitialiseringene korte, og fang opp unntak der. |
| `TrapException` | Et WASM-avbrudd oppsto under en hendelse fordi kallet overskred [beregningsbudsjettet](limits.md#compute-budget), eller fordi gjesten støtte på et uhåndtert unntak eller en ugyldig minnetilgang. Den virtuelle maskinen kjører videre, så samme feil kan oppstå igjen. | Fordel krevende arbeid over flere bilder, og fang opp unntak du forventer. |
| `WasmInvalidHandleException` med `is stale` | Skriptet brukte et objekt som var destruert. | Kontroller `obj.IsDestroyed()` før du bruker en lagret referanse. |
| `InvalidOperationException` med `capped at 1000`, `must be a finite number`, `Uninitialized texture creation is not allowed`, `Texture dimensions are out of range` eller `Global shader properties must use an id` | En grensekontroll avviste argumentene. | Bruk argumenter innenfor de [tillatte grensene](limits.md#guards). |
| `NotImplementedException` | Denne spillbuilden har bindingen, men mangler implementasjonen. | Velg en annen fremgangsmåte. Se [Vertsfunksjoner i CVR](api/cvr-bindings.md). |
| `Purposely crashing the WasmVM.` | Skriptet utførte et kall til `WasmUtils.CrashVM()`. | Meldingen er forventet hvis kallet var tilsiktet. |
| `No WasmBehaviour Exists With Id:` | Innholdet viser til en skriptklasse som modulen mangler, vanligvis fordi modulen er eldre enn scenen. | Bygg på nytt for å få en modul som samsvarer med innholdet. |
| `Destroying the wrapper.` | Verten fjernet objektet med skript etter at opprettingen av objektet mislyktes. | Les unntaket som står etter meldingen. |
| `Failed to stub unresolved import` | Verten klarte ikke å sette inn en stub for funksjonen som modulen importerer. | Bruk gjeldende CCK til å bygge på nytt. |
| `Failed to load cached Wasm module` eller `Failed to cache Wasm module for asset` | Feilen gjelder bare mellomlageret for moduler, så verten kompilerer modulen fra ressurspakken. | Meldingen er i seg selv ufarlig. |
| `[Outbound] Dropped` | Et unntak under sending av en pulje med nettverksmeldinger førte til at meldingene gikk tapt. | Reduser mengden data du sender. Se [Nettverk](networking.md). |

Noen feil setter ingen spor i spilloggen. Kall til API-er som bare er tilgjengelige i verdener, har ingen virkning i propper og avatarer, og metoder uten `[ExternallyVisible]` blir aldri kalt fra en UnityEvent. Spillet forkaster også nettverksmeldinger uten å logge det hvis de er større enn 8113 byte eller får køen til å overstige 256 KB. I disse tilfellene må du lete etter feilen ved hjelp av validatoren og dine egne merkede meldinger fra `Debug.Log`.

## Veiledning for AI-assistenter [#for-ai-assistants]

Følg denne fremgangsmåten hver gang du som AI-assistent skriver et ChilloutVR-skript for en bruker.

1. Avklar om skriptet skal brukes i en verden, på en prop eller på en avatar. Spør brukeren hvis det ikke fremgår av oppgaven, siden innholdstypen avgjør hvilke API-er som virker.
2. Bruk bare det dokumenterte API-et når du skriver skriptet. Slå opp hvert medlem fra CVR og Unity i [bindingsoversikten](api/bindings-surface.mdx), under [Vertsfunksjoner i CVR](api/cvr-bindings.md) eller i validatoren. Begrens deg til API-er, overlastede varianter og hjelpefunksjoner som finnes.
3. Valider skriptet hvis du har tilgang til cvr.wiki. Kall MCP-serverens verktøy `validate_script` via `https://cvr.wiki/api/mcp`, eller bruk `POST https://cvr.wiki/api/validate` med en `User-Agent` som identifiserer klienten. Angi innholdstypen i `target`. Hvis skriptene viser til hverandre, send dem samlet i `files`. Rett alle feilene validatoren rapporterer, og gjenta valideringen til `success` er «true». Hvis `compiler` er `unavailable`, opplys at du ikke fikk kontrollert at C#-koden kompilerer.
4. Avslutt valideringsforsøket hvis du ikke har tilgang til cvr.wiki. Mange AI-sandkasser tillater bare tilgang til en fast liste med nettsteder, så forespørselen kan stoppe før den forlater miljøet. Gi skriptet til brukeren og be vedkommende lime det inn i [skriptvalidatoren](validator.mdx) og sende deg eventuelle feilmeldinger. På claude.ai kan brukeren i stedet legge til `cvr.wiki` som et tillatt domene i innstillingene eller legge til `https://cvr.wiki/api/mcp` som en egendefinert kobling.
5. Gå også gjennom advarslene. `CVR0101`, `CVR0102` og `CVR0103` betyr at skriptet lar seg kompilere, men har kall som er uten virkning eller feiler for en bestemt innholdstype. `CVR0018` og `CVR0021` peker på metoder som mangler `[ExternallyVisible]`.
6. Bruk `summary` til å forklare hvilke innholdstyper skriptet fungerer i, og hva brukeren må sette opp i Inspector, som UnityEvent-koblinger, `includedScripts` og verdenstillatelser.

Be om spilloggen før du vurderer årsaken hvis brukeren melder at skriptet kompilerer, men ikke fungerer i spillet.

1. Spør hvilken innholdstype skriptet er knyttet til (verden, prop eller avatar), om brukeren eier innholdet (har satt ut proppen eller lastet opp verdenen), hva brukeren forventet, og hva som faktisk skjedde.
2. Forklar hvordan brukeren finner og sender loggen, ved hjelp av meldingen nedenfor.
3. Søk i loggen etter meldingene i [tabellen ovenfor](#log-lines-to-search-for), merkene du satte i `Debug.Log`-meldingene, og navnene på klassene og metodene i skriptet.
4. Legg til merkede `Debug.Log`-meldinger rundt koden som feiler hvis loggen ikke gir svar. Valider deretter skriptet på nytt og be om en ny logg.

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

En vellykket kompilering bekrefter bare at skriptet lar seg bygge. Siden validatoren ikke har tilgang til scenen, koblingene i Inspector eller de andre spillerne, må skriptet prøves i spillet før du kan si at det virker. Anbefal bare API-er du har funnet i bindingsoversikten eller validatoren, og siter bare de relevante logglinjene i svaret til brukeren.

## Relaterte sider [#related]

[Skriptvalidatoren](validator.mdx) har både en editor og en API-referanse, mens [Feilsøking](troubleshooting.md) grupperer vanlige feil etter symptom. [Byggeprosessen for WASM](build-pipeline.md) beskriver hvordan CCK bygger skriptene. Reglene som ligger bak meldingene i spilloggen, er beskrevet under [Grenser](limits.md), [Tillatelser og tilgangskontroll](permissions.md), [Livssyklusen til skript](runtime-lifecycle.md) og [Nettverk](networking.md). [AI-assistert skriptskriving](ai-assisted-authoring.md) gir veiledning til AI-verktøy.
