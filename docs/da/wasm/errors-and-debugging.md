---
title: Kompileringsfejl og fejlfinding
description: Fejl i ChilloutVRs WASM-scripts, fra validatorens fejl-id'er til buildfejl i Unity og meddelelser i spillets log, og hvordan du finder årsagen til dem.
tags: [wasm, troubleshooting, validator, debugging, ai]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "a4d470851bbd"
---

Et WASM-script kan fejle tre steder. Validatoren på cvr.wiki viser id'er fra C#-kompilatoren (`CS` og `WASM`) og ChilloutVR (`CVR`), mens Unitys Console viser fejl, der opstår, når CCK bygger modulet. Spillets `Player.log` indeholder meddelelser fra kørslen. Ret først alle validatorens fejl, og find derefter eventuelle buildfejl i Unitys Console. Hvis et script kan kompileres, men ikke virker, så gem `Player.log`, før du genstarter spillet.

## Fejlkilder [#where-errors-come-from]

På vej ind i spillet gennemgår scriptet tre kontroller, som hver især viser problemer forskellige steder.

| Trin | Hvor vises fejlen? | Id'er eller markører | Hvad kontrolleres? |
| --- | --- | --- | --- |
| 1. Validator | [Scriptvalidator](validator.mdx), `POST https://cvr.wiki/api/validate` eller MCP-værktøjet `validate_script` | `CS####`, `WASM####` (kilde `roslyn`) og `CVR####` (kilde `cvr`) | C#-fejl fra en faktisk kompilering med CCK's WASM-modul 0.0.86 og dets kildegenerator samt ChilloutVRs egne regler om API'er uden binding, kald forbeholdt verdener på props og avatarer, fjernede komponenter samt manglende `partial` eller `[ExternallyVisible]`. |
| 2. CCK-build i Unity | Unitys Console, efterfulgt af dialogboksen »Script Compilation Failed« | `error CS`, `error NETSDK`, `error WASM`, `WasmCompilationException` | De samme kompileringsfejl, men for alle de scripts, CCK indsamler under buildet, samt problemer med at hente og installere værktøjskæden. |
| 3. Kørsel i spillet | `Player.log` i spillets datamappe | `WasmAccessDeniedException`, `TrapException`, `No WasmModuleAsset found` og andre | Kald, som spillet afviser, overskridelser af beregningsbudgettet, ekstra kontroller, manglende moduler, verdenstilladelser, netværksfejl og scriptets egne meddelelser fra `Debug.Log`. |

Gennemgå kontrollerne i den rækkefølge. En `CS`- eller `WASM`-fejl fra validatoren får også CCK-buildet til at mislykkes, fordi begge kommer fra samme kompilering (medmindre du har udeladt et script, som de andre bruger, se `CS0246` nedenfor). `CVR`-kontrollerne er strengere end buildets kontroller. Et kald forbeholdt verdener kan kompileres til en prop, men har ingen virkning, og `System.IO.Path` udløser `CVR0003`, selvom koden kan kompileres. Et script, der kan bygges, kan stadig være uden virkning i spillet. Når de første to kontroller er uden fejl, er spillets log det eneste sted at lede videre.

## ChilloutVRs kontroller (CVR-id'er) [#chilloutvr-checks-cvr-ids]

Validatoren angiver disse id'er med `source: "cvr"`, og hvert id har altid samme betydning. I automatisk tilstand har hver kontrol den først angivne alvorlighedsgrad. Når du vælger en indholdstype (`world`, `prop` eller `avatar`), får kontrollerne af indholdstypen (`CVR0101` til `CVR0104`) den anden, højere alvorlighedsgrad.

| Id | Alvorlighedsgrad | Betydning | Løsning |
| --- | --- | --- | --- |
| `CVR0001` | Fejl | En ubalanceret parentes eller klamme af typen `{` `(` `[`, eller en streng, interpoleret streng, tegnliteral eller blokkommentar er ikke afsluttet. | Afslut den parentes, klamme eller literal, som meddelelsen peger på. Ofte forsvinder efterfølgende fejl også. |
| `CVR0002` | Fejl | En `using` for et navnerum, som sandboxen ikke har, f.eks. `System.IO`, `System.Net` eller `System.Runtime.InteropServices`. | Fjern `using` og koden, der afhænger af den. Se [API'er uden bindinger](api/not-exposed.md) for alternativer. |
| `CVR0003` | Fejl | En type, som sandboxen ikke har, f.eks. `UnityEngine.Application` eller `System.IO.File`. | Brug et alternativ med en binding, f.eks. `FileStorage` i en verden i stedet for `File`. |
| `CVR0004` | Fejl | `[DllImport]`. Modulet kan ikke indlæse native biblioteker. | Fjern attributten. Modulet understøtter ikke kald til native kode. |
| `CVR0005` | Advarsel | Refleksion via `Activator.CreateInstance`, `Type.GetType`, `.GetMethod(`, `Reflection.Emit` eller `dynamic`. Standardbuildet angiver `IlcDisableReflection`. | Erstat med en `switch` eller en opslagstabel med delegater, eller slå `enableReflection` til på `CCKWasmProjectDescriptor`, hvis modulet gerne må fylde mere. |
| `CVR0006` | Fejl | En klasse arver fra `MonoBehaviour`. | Lad i stedet klassen arve fra `WasmScripting.WasmBehaviour`. |
| `CVR0007` | Advarsel | Ingen klasse i filen arver fra `WasmBehaviour`, så CCK finder ingen scriptkomponenter at køre. | Det er i orden for en fil med hjælpekode. Ellers skal scriptklassen være en `WasmBehaviour`. |
| `CVR0008` | Advarsel | En `WasmBehaviour`-klasse eller en type med `[WasmSerialized]` er ikke `partial`. | Deklarér den som `public partial class`. For en `WasmBehaviour` mislykkes kompileringen desuden med `CS0260`. |
| `CVR0009` | Advarsel | En Unity-hændelse, som WASM aldrig udløser, f.eks. `OnGUI` eller `OnApplicationQuit`. Den findes som en tom stub på `WasmBehaviour`. | Flyt logikken til en hændelse, der faktisk udløses. Se [Hændelser](events.md). |
| `CVR0010` | Info | Viser de Unity-hændelser, scriptet implementerer. | Ingen rettelse nødvendig. Kontrollér, at alle forventede hændelser er med. Et fejlstavet navn vises ikke her. |
| `CVR0011` | Info | Viser de spilhændelser, scriptet implementerer. | Samme som `CVR0010`. |
| `CVR0012` | Fejl | Et kald til et medlem af en CVR-API-type, som CCK's stubbe ikke indeholder. Meddelelsen viser de tilgængelige metoder og det nærmeste match. | Brug en af de viste metoder. Undlad at opfinde hjælpemetoder. |
| `CVR0013` | Advarsel | En Unity-type, som scripts kan bruge, men hvor det pågældende medlem mangler i spillet. Meddelelsen angiver det nærmeste match. | Ret stavefejlen, eller vælg et medlem med en binding i [bindingskataloget](api/bindings-surface.mdx). |
| `CVR0014` | Advarsel | En lokal variabel, hvis type hverken har en binding, findes i CCK eller er deklareret i scriptet. | Tilføj den manglende `using`, eller kontrollér typen med alle dine scripts samlet (se `CS0246` nedenfor). |
| `CVR0015` | Advarsel | Det samme for et felt. | Samme som `CVR0014`. |
| `CVR0016` | Info | Et privat felt uden `[SerializeField]` eller `[WasmSerialized]` modtager ingen værdi fra editoren. I spillet begynder det med den værdi, som feltinitialiseringen angiver. | Tilføj `[SerializeField]`, hvis feltet skal kunne indstilles i Inspector. Tilstand under kørsel kræver ingen attribut. Se [Serialisering](serialization.md). |
| `CVR0017` | Advarsel | Scriptet nævner `UnityEngine.UI.Button`. CCK's WASM-modul indeholder ingen `Button`-type, så et felt eller en variabel af typen `Button` får også CCK-buildet til at mislykkes med `CS0246`. | Knyt knappens On Click til en metode med `[ExternallyVisible]` i Inspector. Hvis scriptet skal ændre `interactable`, så deklarér feltet som `Selectable`, og træk knappen ind i feltet. |
| `CVR0018` | Info | En offentlig, ikke-statisk `void`-metode med højst ét argument, som ikke er en hændelsesmetode. Hvis en UnityEvent kalder den, kræver det `[ExternallyVisible]`. | Tilføj `[ExternallyVisible]` til alle metoder, som en Button, Toggle eller `CVRInteractable` kalder. |
| `CVR0019` | Advarsel | `[ExternallyVisible]` på en metode, som ikke er offentlig. | Gør metoden `public`. |
| `CVR0020` | Advarsel | `[ExternallyVisible]` på en metode med mere end ét argument. Kald til faste hændelseslyttere overfører nul eller ét argument. | Lad metoden tage ét argument af typen `int`, `float`, `string`, `bool` eller `Object`. |
| `CVR0021` | Advarsel | En metode angivet i `TriggerScriptEvent("Name")` eller `SendCustomEvent("Name")` mangler `[ExternallyVisible]`, så kald via navnet ikke kan finde metoden. | Tilføj `[ExternallyVisible]`. |
| `CVR0101` | Advarsel, fejl | Et API forbeholdt verdener bruges på en prop eller avatar. Det indlæses, men har ingen virkning og returnerer standardværdier. | Omslut koden med `#if CVR_SCRIPTING_CONTEXT_WORLD`, eller flyt logikken til en verden. |
| `CVR0102` | Advarsel, fejl | En komponenttype fjernes fra denne indholdstype, og derfor finder `GetComponent` ingen komponent. | Brug en komponent på indholdstypens tilladelsesliste. |
| `CVR0103` | Info, fejl | Et API, der kaster en undtagelse i denne indholdstype. I det aktuelle klientbuild gælder det alle medlemmer med adgangskontrol i avatarscripts. | Undgå kaldet for den indholdstype. Se [Tilladelser](permissions.md). |
| `CVR0104` | Info, advarsel | Et API virker delvist for denne indholdstype. Enten bevares komponenten kun på din egen avatar, eller kun visse overbelastninger af et medlem virker på props og avatarer (på en prop virker kun konstruktøren `new Texture2D(...)` med otte argumenter). | Brug den overbelastning, meddelelsen angiver, eller tag højde for, at komponenten mangler på andre spilleres kopier. |

Værdien af `success` i svaret er falsk, så snart en diagnostikmeddelelse fra en af kilderne har alvorlighedsgraden fejl. CVR-kontrollerne læser én fil ad gangen. En type, der er deklareret i et andet af dine scripts, udløser derfor `CVR0014` eller `CVR0015`, medmindre du sender alle filerne samlet i `files`.

## C#-kompileringsfejl [#c-compiler-errors]

Diagnostikmeddelelserne fra `roslyn` kommer fra en kompilering af scriptet med CCK's WASM-modul og svarer derfor til dem, Unity viser under CCK-buildet. Tabellen viser de fejl, indholdsskabere oftest møder, med faktiske meddelelser fra validatoren og deres årsager i ChilloutVR.

| Id | Meddelelse (forkortet) | Årsag i ChilloutVR | Løsning |
| --- | --- | --- | --- |
| `CS0260` | Missing partial modifier on declaration of type 'Hello'; another partial declaration of this type exists | CCK's kildegenerator føjer endnu en `partial`-deklaration til hver `WasmBehaviour` til brug for serialisering og hændelseskald. | Skriv `public partial class Hello : WasmBehaviour`. |
| `CS1061` | 'Transform' does not contain a definition for 'positon' | En stavefejl eller et medlem, som CCK's WASM-modul ikke indeholder. Vises sammen med `CVR0013` og et forslag. | Brug det foreslåede medlem, eller slå det op i [bindingskataloget](api/bindings-surface.mdx). |
| `CS0117` | 'Networking' does not contain a definition for 'SendMesage' | Et statisk medlem, som CVR-API-typen ikke har. Vises sammen med `CVR0012`, som angiver de faktiske metoder. | Vælg en af de angivne metoder. |
| `CS0246` | The type or namespace name 'DoorController' could not be found | En manglende `using` eller en type, der er deklareret i et andet af dine scripts, som ikke indgik i kompileringen. | Tilføj `using`. Send alle scripts i `files` til validatoren. Kontrollér i Unity, at det andet script sidder på en `WasmBehaviour` i Hierarchy eller står i `includedScripts` på `CCKWasmProjectDescriptor`. Hjælpeklasser, der ikke er scriptkomponenter, skal stå på den liste. |
| `CS0103` | The name 'Application' does not exist in the current context | En variabel, der ikke er deklareret, eller en Unity-type, som adapteren ikke har. Unitys egen kompilering i editoren accepterer typen, men WASM-kompileringen gør ikke. Vises sammen med `CVR0003`, hvis typen mangler i sandboxen. | Deklarér variablen, eller erstat typen med en type, der har en binding. |
| `CS0029` | Cannot implicitly convert type 'string' to 'int' | En almindelig typefejl, ofte fordi returtypen for en CVR-metode er angivet på grundlag af et gæt. | Kontrollér signaturen på siden om [CVR-API'et](api/cvr-bindings.md), og foretag konverteringen eksplicit. |
| `CS0115` | 'Hello.Update()': no suitable method found to override | Unity-hændelsesmetoder på en `WasmBehaviour` findes efter navn og tilsidesætter ingen metode i basisklassen. | Fjern `override`, og skriv `void Update()`. |
| `CS7036` | There is no argument given that corresponds to the required parameter 'id' of 'MonoBehaviour.MonoBehaviour(long)' | Klassen arver fra `MonoBehaviour`, hvis adapter ikke har en parameterløs konstruktør. Vises sammen med `CVR0006`. Fejlen opstår også for en type med `[WasmSerialized]`, hvis dens eneste konstruktør tager parametre, fordi den genererede kode kalder `new T()`. | Lad klassen arve fra `WasmBehaviour`, eller tilføj en offentlig parameterløs konstruktør til den serialiserede type. |
| `CS0122` | 'Data.Data()' is inaccessible due to its protection level | En privat parameterløs konstruktør på en type med `[WasmSerialized]`. Vises sammen med `WASM0001`. | Gør konstruktøren offentlig. |
| `WASM0001` | Class 'Hello' must have an accessible parameterless constructor | CCK's kildegenerator melder fejlen for en `WasmBehaviour` eller en type med `[WasmSerialized]`, hvis parameterløse konstruktør ikke er tilgængelig. Spillet opretter scriptkomponenter med `new T()`. | Fjern konstruktøren, eller gør den offentlig. Læg initialiseringskoden i `Awake` eller `Start` frem for i en konstruktør. |

Advarsler som `CS0169` (et felt bruges aldrig) stopper ikke buildet. `WASM0001` er det eneste id, som kildegeneratoren i CCK's WASM-modul 0.0.86 definerer.

## Fejl under build i Unity [#build-errors-in-unity]

Når du bygger eller uploader indhold, indsamler CCK de tilhørende scripts, installerer værktøjskæden efter behov og kører `dotnet publish`. Siden om [buildforløbet](build-pipeline.md) beskriver trinnene og det genererede projekt. Dette afsnit gennemgår de meddelelser, der vises ved fejl.

Statuslinjen viser, hvilket trin CCK er nået til. »Installing .NET SDK«, »Installing WASI SDK« og »Installing CCK Wasm Module« vises, når CCK første gang henter værktøjerne til `ChilloutVR/CVRBuildTools/` i den lokale mappe til programdata. »Compiling Wasm« med teksten »Compiling Scripts« viser selve kompileringen, og »Importing Compiled Wasm Module« betyder, at kompileringen er færdig.

CCK læser kompilatorens standardoutput og standardfejl linje for linje. En linje med `: warning ` skrives til loggen som en advarsel. En linje med `: error ` skrives til loggen som en fejl uanset id, så både `error CS`, `error NETSDK` og kildegeneratorens `error WASM0001` tæller som fejl. Buildet mislykkes, hvis CCK har læst en fejllinje, eller hvis `dotnet publish` afsluttes med en anden kode end 0. CCK kaster derefter `WasmCompilationException` med afslutningskoden og alle outputlinjer, der ikke er advarsler, efterfulgt af dialogboksen »Script Compilation Failed« med meddelelsen »Check logs for more info.« Dialogboksen angiver aldrig selve årsagen. Den fremgår af de røde linjer og undtagelsens tekst.

```text
<project>/Assets/Scripts/Door.cs(12,19): error CS1061: 'Transform' does not contain a definition for 'positon' and no accessible extension method 'positon' accepting a first argument of type 'Transform' could be found [<project>/Library/CCKWasmBuilds/<id>/WasmModule.csproj]
WasmCompilationException: Failed To Compile Wasm. dotnet publish exited with code <code>.
<every output line that is not a warning>
```

Slå fejlens id op i tabellerne ovenfor, eller indsæt scriptet i validatoren, som viser samme fejl med linje- og kolonnenummer.

Outputlinjer, der hverken er advarsler eller fejl, vises kun i Console, hvis du slår »Verbose Wasm Build« til på fanen Settings i CCK's kontrolpanel. De indgår dog i undtagelsens tekst, hvis buildet mislykkes. Hvis kompileringen lykkes, men `Assets/WasmModule.wasm` stadig mangler eller ikke kan importeres, stopper buildet med en `FileNotFoundException`, der angiver filen.

Før CCK 4.0.3-Preview.2-WASM talte kun linjer med `error CS` og `error NETSDK` som fejl, og CCK ignorerede afslutningskoden. En `WASM0001`-fejl lod derfor buildet fortsætte med den `Assets/WasmModule.wasm`, der eventuelt allerede fandtes. Indhold bygget med en ældre CCK-version kan således være udgivet med et forældet modul eller helt uden modul. Byg igen med den aktuelle CCK-version, hvis en scriptændring ingen virkning har i spillet, eller hvis spillet skriver `No WasmModuleAsset found` til loggen.

Problemer med at hente værktøjerne vises som `Failed to install .NET SDK 10.0.100-preview.5.25277.114`, `Failed to install WASI SDK 25.0` eller `Failed to install latest CCK Wasm Module`, efterfulgt af undtagelsen (typisk en netværksfejl under hentningen) og den samme dialogboks. Kontrollér, at editoren kan nå `dot.net`, `github.com` og `files.chilloutvr.net`, og byg derefter igen. CCK kontrollerer afslutningskoden fra .NET-installationsscriptet og fra det `tar`-kald, der pakker WASI SDK ud. Hvis et af dem mislykkes, kaster CCK en undtagelse med kommandoen, dens afslutningskode og dens output. Hvis installationen efterlader en mappe med en ubrugelig installation, så slet `local-dotnet` under `CVRBuildTools`, og byg igen. Gør det samme med `wasi-sdk` eller `CCKWasmModule`, hvis problemet ligger i en af dem. CCK installerer kun værktøjskæden i Unity-editoren på Windows og Linux. Hvis det første build går i stå, eller du får `NETSDK1005`, så se [afsnittet om fejl under build under Fejlfinding](troubleshooting.md#build-time).

Under build skriver CCK også en linje med `[RewireUnityEvents]` til loggen for hvert kald fra en fast UnityEvent-hændelseslytter til et script, f.eks. `Door.Open() -> TriggerScriptEvent`. Hvis en knap ikke reagerer, så find metoden, som knappen skal kalde, i loggen. En linje, der slutter med `-> no-op (disabled)`, eller en advarsel med `Unhandled argument mode` forklarer den manglende reaktion. Siden om [omlægning af Unity-hændelser](unity-events-rewiring.md) beskriver selve omlægningen.

I CCK's testtilstand kører modulet i editoren, og meddelelser fra `Debug.Log` vises i Unitys Console. Det er en god måde at foretage hurtige kontroller på, men afprøv også scriptet i spillet. Der fungerer ejerskab og adgangskontrol anderledes, især for avatarscripts ([Tilladelser](permissions.md) forklarer hvorfor), og fillageret i editoren bruger nyere kode end spillet ([Fillager](file-storage.md#differences-in-the-current-game-build)).

## Fejlfinding i spillet [#runtime-debugging-in-the-game]

Når indholdet er indlæst i spillet, samler Unity meddelelser fra spillet og scriptet i spillets log. Siden om [spillets log](/logs/) beskriver loggen generelt. Dette afsnit handler om de meddelelser, WASM-scripts efterlader.

### Loggens placering [#where-the-log-is]

Det aktuelle klientbuild skriver `Player.log` i Unitys mappe til vedvarende data, som for ChilloutVR er mappen `ChilloutVR\ChilloutVR` under `AppData\LocalLow`. Spillets egne fejlmeddelelser angiver stien som `AppData\LocalLow\ChilloutVR\ChilloutVR\player.log`.

| System | Mappe |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux med Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` i spillets Steam-bibliotek |

Unity opretter en ny `Player.log`, hver gang spillet starter, og omdøber den forrige log til `Player-prev.log`. Gem derfor loggen før næste genstart. Hvis du allerede har genstartet én gang, ligger loggen fra sessionen med problemet i `Player-prev.log`. Efter endnu en genstart er den væk.

### Åbning af logmappen [#opening-the-logs-folder]

Hovedmenuen har en knap til at åbne logmappen. Åbn Settings, vælg kategorien Support, og tryk på »Open Logs Folder«. På Windows åbner Stifinder med `Player.log` markeret. Under Proton starter knappen Wines egen Stifinder, som muligvis ikke åbner skrivebordets filhåndtering. Det er derfor lettere at gå direkte til mappen ovenfor.

### Loggens indhold [#what-the-log-looks-like]

Spillets egne loglinjer indeholder et tidsstempel og navnet på den metode, der skrev meddelelsen, f.eks. `2026-12-08 21:44:10 (WasmScriptingBridge.Initialize:36 | Info) Scene loaded, setting up Wasm scripting for all objects.` Linjer fra Unitys `Debug`-klasse har intet tidsstempel og efterfølges ofte af et stakspor på et par linjer.

`Debug.Log`, `Debug.LogWarning` og `Debug.LogError` har bindinger for alle indholdstyper og videresender teksten uændret til Unitys `Debug.Log`, `LogWarning` og `LogError`. Linjen viser ikke, hvilket script der skrev meddelelsen. Indled derfor hver meddelelse med en markør, der er nem at søge efter, f.eks. `[Door]`. Skriv gerne de værdier, scriptet afhænger af, til loggen (ejerkontekst, spiller-id'er og resultatet af `WorldPermissions.CurrentPermissions`), så loggen viser mere end blot, at scriptet nåede til et bestemt sted.

Når spillet afviser et kald, eller kaldet mislykkes, skriver spillet en linje med `threw ... dispatching to the wasm module to handle.` til loggen og videresender undtagelsen til scriptet. [Undtagelser i scriptet](#exceptions-in-your-script) viser, hvordan det ser ud, og hvordan du fanger undtagelsen.

### Undtagelser i scriptet [#exceptions-in-your-script]

Når spillet afviser et Unity- eller CVR-kald, eller kaldet mislykkes, kommer der en linje i loggen med navnet på kaldet og undtagelsestypen efterfulgt af selve undtagelsen. Navnet er spillets interne navn på det kald, du foretog. `FileStorage_fn_FileExists_1` svarer til `FileStorage.FileExists`, og `Transform_set_position_1` er skrivemetoden til `transform.position`.

```text
FileStorage_fn_FileExists_1 threw WasmAccessDeniedException, dispatching to the wasm module to handle.
WasmScripting.WasmAccessDeniedException: File Storage API is currently not permitted.
You must request permissions from the user and the user must accept.
```

Kaldet kaster derefter en undtagelse i scriptet. Hvad din `catch` modtager, afhænger af, hvordan CCK byggede modulet.

| Build | Hvad modtager en `catch`? |
| --- | --- |
| Release: Build & Test og uploads, medmindre Enable Debugging er slået til | For enhver undtagelse, spillet kaster, en `WasmScripting.WasmRemoteException` med spillets meddelelse, uanset hvilken type loggen angiver. Undtagelser, som din egen kode kaster, bevarer deres typer. |
| Debug: CCK's testtilstand i Unity, eller Enable Debugging på `CCKWasmProjectDescriptor` | En wrapper omkring hver undtagelse, der kastes i koden, med den faktiske undtagelse i `InnerException`. Wrapperens egen `Message` giver ingen brugbare oplysninger, og en `catch` for en bestemt type matcher aldrig. |

Fang derfor `Exception`, og læs `e.GetBaseException()`, som giver den faktiske undtagelse for begge typer build.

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

Undlad at angive `WasmRemoteException` eller `WasmAccessDeniedException` i en `catch`. Unity kompilerer også dine scripts mod CCK's egen kopi af API'et. Den kopi har ingen `WasmRemoteException`, så Unitys kompilering mislykkes. I WASM-buildet ligger `WasmAccessDeniedException` ikke i navnerummet `WasmScripting`, så CCK-buildet mislykkes i det tilfælde med `CS0246`.

Et debugbuild hjælper også, når en undtagelse ikke fanges. Fejlmeddelelsen i loggen angiver den oprindelige undtagelse og viser de instruktioner i din kode, som undtagelsen er passeret igennem, med fil og linjenummer for hver. Slå Enable Debugging til, mens du leder efter en fejl, og slå indstillingen fra igen før upload. Et debugbuild er uoptimeret og udfører ekstra arbejde omkring hver instruktion.

Hvis intet i din kode fanger en undtagelse, fanger kørselsmiljøet den ved afslutningen af hændelsen, skriver den til loggen som en fejl og fortsætter med at køre indholdet. Ved hændelser, der kører pr. billede, påvirker det flere scriptkomponenter end den, der kaster undtagelsen. Alle aktiverede scriptkomponenter modtager `Update` (og tilsvarende `LateUpdate`, `FixedUpdate` og hændelser efter opdateringsfaserne) i én samlet gennemgang, én efter én, i en rækkefølge, du ikke kan styre (se [Kørselsrækkefølge](events.md#execution-order)). En undtagelse i én komponent afbryder derfor gennemgangen, og de komponenter, som endnu ikke har fået deres tur, springer det pågældende billede over. Fang undtagelser i kode, der kalder spillet pr. billede. Der er to særtilfælde. Kørselsmiljøet fanger ikke en undtagelse fra `OnWorldPermissionsChanged` for dig, så hændelsen stopper ved det script, der kastede den, og loggen viser en `TrapException` i stedet for scriptets undtagelse (se [Verdenstilladelser](world-permissions.md#when-your-script-learns-the-answer)). En undtagelse i `OnAfterDeserialize`, en konstruktør eller en feltinitialisering stopper hele modulet (se [Sådan kører scripts](architecture.md#when-your-script-throws)).

### Loglinjer til fejlfinding [#log-lines-to-search-for]

| Søgetekst | Betydning | Handling |
| --- | --- | --- |
| `Scene loaded, setting up Wasm scripting for all objects.` | Spillet skriver linjen til loggen for hver verden, når den indlæses, før dens scripts starter. | Hvis `World processing was done late` vises i stedet, så se den tilsvarende række. |
| `Registering wasm for` | Spillet gør en prop eller avatar med scripts klar til kørsel. | Hvis linjen mangler, blev proppen eller avataren uploadet uden scripts. |
| `No WasmModuleAsset found on` | Indholdet blev bygget med scripts, men uden et kompileret modul, så ingen af dets scripts kører. | Byg igen med den aktuelle CCK-version, og ret alle de fejl, CCK melder (se ovenfor). |
| `World processing was done late, WASM will not be available for this world.` | Spillet sprang scriptopsætningen over for hele verdenen. | Gå ind i verdenen igen. Fejlen skyldes ikke scriptet. |
| `requires Self scope, the target object is ExternalContent` | `WasmAccessDeniedException` betyder, at scriptet forsøgte at ændre et objekt uden for den verden, prop eller avatar, som det selv tilhører. | Ændr kun objekter inden for dit eget indhold. Se [Tilladelser](permissions.md). |
| `requires Self owner context, this script runs as Other` | Kaldet virker kun på ejerens klient, f.eks. hos spilleren, der spawnede proppen. | Kontrollér først `WasmUtils.GetOwnerContext()`, eller send en netværksbesked til ejeren. |
| `this script runs as None` | Et avatarscript ramte en adgangskontrol. I det aktuelle klientbuild afvises alle sådanne kald. | Begræns avatarscriptet til kald uden adgangskontrol, eller flyt logikken til en prop eller verden. |
| `File Storage API is currently not permitted.` | En verden kaldte `FileStorage`, før spilleren havde givet tilladelse. | Anmod om tilladelsen med `WorldPermissions.Request`, og vent på `OnWorldPermissionsChanged`. Se [Verdenstilladelser](world-permissions.md). |
| `only https protocol is allowed in http api` | En anmodning om en verdenstilladelse angav en adresse, som ikke bruger HTTPS. | Brug kun adresser med `https://`. |
| `WasmVM threw a trap exception:` | Et kald blev afbrudt, mens spillet oprettede indholdets scriptkomponenter og gendannede deres feltværdier. Spillet markerer indholdets scripts som gået ned, og de modtager ikke flere hændelser. | Læs meddelelsen. Hold konstruktører og feltinitialiseringer korte. |
| `TrapException` | Et kald blev afbrudt, fordi det overskred sit [beregningsbudget](limits.md#compute-budget), scriptet ramte en fatal fejl, eller en undtagelse slap ud af `OnWorldPermissionsChanged`. Kørselsmiljøet kan ikke komme sig efter en afbrydelse midt i koden på grund af budgetoverskridelse. Hvert efterfølgende kald til indholdet skriver endnu en sådan fejl til loggen, indtil indholdet indlæses igen. | Fordel beregningstungt arbejde over flere billeder, og fang undtagelser i `OnWorldPermissionsChanged`. |
| `threw NullReferenceException` | Scriptet kaldte et medlem på et objekt, der er blevet destrueret. | Kontrollér `obj == null` (eller `obj.IsDestroyed()`), inden du bruger en gemt reference. |
| `InvalidOperationException` med `capped at 1000`, `must be a finite number`, `Uninitialized texture creation is not allowed`, `Texture dimensions are out of range` eller `Global shader properties must use an id` | En ekstra kontrol afviste kaldets argumenter. | Overhold grænserne for de [ekstra kontroller](limits.md#guards). |
| `NotImplementedException` | Kaldet findes, men er ikke implementeret i dette build, f.eks. `World.Name` eller `Player.SetOriginPosition`. | Vælg en anden fremgangsmåde. Se [CVR-API'et](api/cvr-bindings.md). |
| `Purposely crashing the WasmVM.` | Scriptet kaldte `CVRUtils.CrashVM()`, som stopper indholdets scripts. | Meddelelsen er forventet, hvis kaldet var tilsigtet. |
| `No WasmBehaviour Exists With Id:` | Indholdet bad om en scriptkomponent, som modulet ikke indeholder, typisk fordi modulet er ældre end scenen. | Byg indholdet igen, så modulet og indholdet passer sammen. |
| `Destroying the wrapper.` | Spillet kunne ikke instansiere et objekt med scripts og fjernede det. | Læs undtagelsen, der følger efter. |
| `Failed to stub unresolved import` | Spillet kunne ikke klargøre et af de kald, modulet bruger. | Byg igen med den aktuelle CCK-version. |
| `Failed to load cached Wasm module` eller `Failed to cache Wasm module for asset` | Fejlen gælder kun modulcachen. Spillet kompilerer i stedet modulet fra indholdspakken. | Meddelelsen er uden betydning, hvis den står alene. |
| `[Outbound] Dropped` | Afsendelsen af en gruppe netværksbeskeder kastede en undtagelse, så beskederne gik tabt. | Send mindre, og se [Netværk](networking.md). |

Visse fejl sætter ingen spor i loggen. Et kald forbeholdt verdener har ingen virkning på en prop eller avatar. Spillet kasserer netværksbeskeder på over 8113 byte, eller beskeder, der får køen til at overskride 256 KB, uden en linje i loggen. En UnityEvent kalder aldrig en metode uden `[ExternallyVisible]`, og en tilladelsesanmodning, som spilleren har ignoreret, rapporteres ingen steder. I disse tilfælde er validatoren og dine egne `Debug.Log`-linjer med søgbare markører de eneste spor.

## Til AI-assistenter [#for-ai-assistants]

Følg altid disse trin, når du som AI-assistent skriver ChilloutVR-scripts for en bruger.

1. Spørg, eller udled af opgaven, hvilken indholdstype scriptet er til, altså en verden, en prop eller en avatar. Det afgør, hvilke API'er der virker.
2. Skriv kun scripts med den dokumenterede API-grænseflade. Slå alle de CVR- og Unity-medlemmer, du bruger, op i det søgbare [bindingskatalog](api/bindings-surface.mdx), på siden om [CVR-API'et](api/cvr-bindings.md) eller i validatoren. Undlad at opfinde API'er, overbelastninger eller hjælpemetoder.
3. Kontrollér scriptet, hvis du kan nå cvr.wiki. Kald værktøjet `validate_script` på MCP-serveren på `https://cvr.wiki/api/mcp`, eller brug `POST https://cvr.wiki/api/validate` med en `User-Agent`, der angiver navnet på din klient. Angiv indholdstypen i `target`. Send scripts, der henviser til hinanden, samlet i `files`. Ret hver diagnostikmeddelelse med alvorlighedsgraden fejl, og gentag kontrollen, indtil `success` er sand. Hvis `compiler` er `unavailable`, så oplys, at C#-kompileringen ikke kunne kontrolleres.
4. Undlad at gentage forsøget, hvis du ikke kan nå cvr.wiki. Mange AI-sandboxe tillader kun adgang til bestemte websteder, så anmodningen mislykkes, inden den forlader dit miljø. Giv brugeren scriptet, og bed vedkommende indsætte det i [scriptvalidatoren](validator.mdx) og sende dig de fejl, den viser. På claude.ai kan brugeren i stedet tilføje `cvr.wiki` til de tilladte domæner i indstillingerne eller tilføje `https://cvr.wiki/api/mcp` som en brugerdefineret connector.
5. Læs også advarslerne. `CVR0101`, `CVR0102` og `CVR0103` betyder, at scriptet kan kompileres, men er uden virkning eller fejler for en bestemt indholdstype, mens `CVR0018` og `CVR0021` peger på manglende `[ExternallyVisible]`.
6. Fortæl brugeren ud fra `summary`, hvilke indholdstyper scriptet virker i, og hvad der kræves i Inspector (tilknytning af UnityEvent, `includedScripts`, verdenstilladelser).

Når brugeren fortæller, at scriptet kan kompileres, men ikke virker i spillet, så bed om loggen frem for at gætte på årsagen.

1. Spørg, hvilken indholdstype scriptet bruges i (en verden, en prop eller en avatar), om brugeren ejer indholdet (har spawnet proppen eller uploadet verdenen), hvad brugeren forventede, og hvad der skete i stedet.
2. Giv brugeren trinnene til at hente loggen med beskeden nedenfor.
3. Søg i loggen efter linjerne i [tabellen ovenfor](#log-lines-to-search-for), markørerne i dine egne `Debug.Log`-meddelelser og navnene på dine klasser og metoder.
4. Tilføj `Debug.Log`-linjer med søgbare markører omkring den del af koden, der fejler, hvis loggen ikke viser noget. Kontrollér scriptet i validatoren igen, og bed om en ny log.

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

Validatoren kan ikke se scenen, tilknytningerne i Inspector eller de andre spillere. En vellykket kompilering er derfor ikke tilstrækkeligt grundlag for at hævde, at scriptet virker i spillet. Anbefal kun API'er, som du har fundet i det søgbare bindingskatalog eller validatoren, og citér kun de relevante loglinjer i svaret til brugeren.

## Relaterede sider [#related]

Siden med [scriptvalidatoren](validator.mdx) indeholder editoren og dens API-reference, mens [Fejlfinding](troubleshooting.md) samler almindelige fejl efter symptom. Siden om [buildforløbet](build-pipeline.md) beskriver, hvordan CCK bygger modulet. Reglerne for kørsel, som ligger til grund for logmeddelelserne, er beskrevet under [Grænser](limits.md), [Tilladelser](permissions.md), [Kørselsforløb](runtime-lifecycle.md) og [Netværk](networking.md). Siden om [AI-assisteret scriptudvikling](ai-assisted-authoring.md) indeholder anvisninger til AI-værktøjer.
