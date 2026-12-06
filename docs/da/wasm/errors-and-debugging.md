---
title: Fejlfinding i WASM-scripts
description: Find årsagen til fejl i ChilloutVRs WASM-scripts ved hjælp af validatorens id'er, buildfejl i Unity og meddelelser i spillets log.
tags: [wasm, troubleshooting, validator, debugging, ai]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "bd832f3ae8cf"
---

Ved fejlfinding i WASM-scripts viser validatoren på cvr.wiki id'er fra C#-kompileringen (`CS` og `WASM`) og fra ChilloutVR (`CVR`). Console i Unity viser fejl fra CCK's build af modulet, mens spillet skriver til `Player.log` under kørsel. Ret først alle fejl, validatoren melder, og se derefter efter buildfejl i Console. Hvis scriptet kan kompileres, men ikke virker i spillet, så hent `Player.log` før næste genstart.

## Kontroltrin og fejlkilder [#where-errors-come-from]

Undervejs fra kildekode til kørsel i spillet gennemgår scriptet tre kontroller, som melder fejl hvert sit sted.

| Trin | Hvor fejlene vises | Id'er eller markører | Hvad kontrollen finder |
| --- | --- | --- | --- |
| 1. Validator | [Scriptvalidatoren](validator.mdx), `POST https://cvr.wiki/api/validate` eller MCP-værktøjet `validate_script` | `CS####`, `WASM####` (kilde `roslyn`) og `CVR####` (kilde `cvr`) | Validatoren kompilerer koden med CCK's WASM-modul 0.0.86 og dets kildegenerator for at finde C#-fejl. Den kontrollerer også ChilloutVRs regler og melder om API'er uden bindinger, kald fra props og avatarer til API'er forbeholdt verdener, komponenter, som spillet fjerner, og manglende `partial` eller `[ExternallyVisible]`. |
| 2. CCK-build i Unity | Først i Console i Unity, derefter i dialogboksen »Script Compilation Failed« | `error CS`, `error NETSDK`, `error WASM`, `WasmCompilationException` | CCK finder de samme kompileringsfejl, nu i alle de scripts, der indgår i buildet, og melder også om problemer med at hente eller installere værktøjskæden. |
| 3. Kørsel i spillet | `Player.log` i spillets datamappe | Blandt andet `WasmAccessDeniedException`, `TrapException` og `No WasmModuleAsset found` | Loggen viser meddelelser om adgangskontrol, overskridelser af beregningsbudgettet, ekstra kontroller, manglende moduler, verdenstilladelser og netværksfejl samt de meddelelser, scriptet selv skriver med `Debug.Log`. |

Gennemgå trinnene i rækkefølge, for når et script fejler i validatoren, fejler det også i CCK-buildet. Selv efter et vellykket build kan scriptet være uden virkning i spillet. Når de første to trin er gennemført uden fejl, er spillets log det eneste sted at lede efter årsagen.

## ChilloutVRs kontroller (CVR-id'er) [#chilloutvr-checks-cvr-ids]

Hvert af disse id'er har en fast betydning, og validatoren angiver kilden som `source: "cvr"`. I automatisk tilstand gælder den første alvorlighedsgrad i tabellen, men hvis du vælger en bestemt indholdstype (`world`, `prop` eller `avatar`), gælder den anden, højere alvorlighedsgrad for indholdskontrollerne (`CVR0101` til `CVR0104`).

| Id | Alvorlighedsgrad | Betydning | Løsning |
| --- | --- | --- | --- |
| `CVR0001` | Fejl | Der er en parentes af typen `{` `(` `[` uden en tilsvarende åbnings- eller slutparentes, eller der mangler en afslutning på en streng, en interpoleret streng, en tegnkonstant eller en blokkommentar. | Ret parentesen, eller tilføj den afslutning, meddelelsen peger på, så forsvinder de efterfølgende fejl ofte også. |
| `CVR0002` | Fejl | Sandboxen har ikke det navnerum, som `using` henviser til, f.eks. `System.IO`, `System.Net` eller `System.Runtime.InteropServices`. | Fjern `using`-direktivet sammen med den kode, der afhænger af det. Se [API'er uden bindinger](api/not-exposed.md) for alternativer. |
| `CVR0003` | Fejl | Sandboxen har ikke den pågældende type, f.eks. `UnityEngine.Application` eller `System.IO.File`. | Vælg et alternativ med en binding. I en verden kan `FileStorage` f.eks. erstatte `File`. |
| `CVR0004` | Fejl | Attributten `[DllImport]` bruges til at indlæse maskinkodebiblioteker, hvilket modulet ikke kan. | Fjern attributten, da modulet ikke understøtter kald til maskinkode. |
| `CVR0005` | Advarsel | Scriptet bruger refleksion via `Activator.CreateInstance`, `Type.GetType`, `.GetMethod(`, `Reflection.Emit` eller `dynamic`, selv om standardbuildet sætter `IlcDisableReflection`. | Erstat refleksionen med en `switch` eller en opslagstabel med delegater. Hvis modulet gerne må fylde mere, kan du i stedet slå `enableReflection` til på `CCKWasmProjectDescriptor`. |
| `CVR0006` | Fejl | En klasse bruger `MonoBehaviour` som basisklasse. | Skift basisklassen til `WasmScripting.WasmBehaviour`. |
| `CVR0007` | Advarsel | CCK finder ingen klasse at køre, når den gennemgår filen under build, fordi ingen af klasserne arver fra `WasmBehaviour`. | Lad scriptklassen arve fra `WasmBehaviour`, medmindre filen blot indeholder hjælpekode. |
| `CVR0008` | Advarsel | En klasse, der arver fra `WasmBehaviour`, eller en type med `[WasmSerialized]` mangler `partial` i sin deklaration. | Brug `public partial class` i deklarationen. Hvis det er en `WasmBehaviour`, melder kompilatoren også `CS0260`. |
| `CVR0009` | Advarsel | WASM videresender aldrig den pågældende Unity-hændelse, f.eks. `OnGUI` eller `OnApplicationQuit`. På `WasmBehaviour` findes der kun en tom stub for hændelsen. | Flyt koden til en hændelse, som WASM videresender. Se [Hændelser](events.md). |
| `CVR0010` | Info | Validatoren oplister de Unity-hændelser, scriptet implementerer. | Meddelelsen kræver ingen rettelse, men kontrollér, at listen indeholder alle de forventede hændelser, da fejlstavede navne udebliver. |
| `CVR0011` | Info | Validatoren oplister de spilhændelser, scriptet implementerer. | Gennemgå listen som ved `CVR0010`. |
| `CVR0012` | Fejl | Scriptet kalder et medlem af en CVR-API-type, som CCK's stubbe ikke indeholder. Validatoren viser, hvilke metoder der findes, og foreslår den, der ligner den efterspurgte mest. | Brug en af de viste metoder, og undlad at opfinde hjælpefunktioner. |
| `CVR0013` | Advarsel | Unity-typen har en binding, men spillets bindingskode giver ikke adgang til det pågældende medlem. Validatoren foreslår det medlem, der ligner det efterspurgte mest. | Ret en eventuel stavefejl, eller vælg et medlem med en binding i [bindingskataloget](api/bindings-surface.mdx). |
| `CVR0014` | Advarsel | Typen for en lokal variabel har ingen binding, findes ikke i CCK og er heller ikke deklareret i scriptet. | Tilføj det manglende `using`-direktiv, eller indsend alle scripts samlet for at kontrollere typen (se `CS0246` nedenfor). |
| `CVR0015` | Advarsel | Kontrollen gælder her typen for et felt. | Brug samme løsning som ved `CVR0014`. |
| `CVR0016` | Info | Da det private felt mangler `[WasmSerialized]`, går feltets værdi tabt ved serialisering. | Tilføj `[WasmSerialized]`, hvis værdien skal bevares. Ellers kan meddelelsen ignoreres. Se [Serialisering](serialization.md). |
| `CVR0017` | Advarsel | Typen bruges i brugerfladen, men har ingen egen bindingsklasse. Det gælder f.eks. `UnityEngine.UI.Button` og `TMP_InputField`. | Knyt brugerfladen til scriptet ved at angive faste hændelseslyttere for UnityEvent i Inspector, og undlad at kalde komponentens metoder fra scriptet. |
| `CVR0018` | Info | Metoden er offentlig og ikke-statisk, har returtypen `void` og tager højst ét argument. Den er ingen hændelsesmetode og skal have `[ExternallyVisible]`, hvis en UnityEvent skal kunne kalde den. | Tilføj `[ExternallyVisible]` til alle metoder, der kaldes fra en Button, en Toggle eller en `CVRInteractable`. |
| `CVR0019` | Advarsel | Attributten `[ExternallyVisible]` sidder på en metode, der ikke er offentlig. | Deklarér metoden som `public`. |
| `CVR0020` | Advarsel | Metoden har `[ExternallyVisible]` og tager mere end ét argument, selv om et kald til en fast hændelseslytter kun sender nul eller ét argument. | Begræns metoden til ét argument af typen `int`, `float`, `string`, `bool` eller `Object`. |
| `CVR0021` | Advarsel | Den metode, som `TriggerScriptEvent("Name")` eller `SendCustomEvent("Name")` angiver, mangler `[ExternallyVisible]`, så spillet kan ikke slå den op efter navn. | Sæt `[ExternallyVisible]` på metoden. |
| `CVR0101` | Advarsel, fejl | Et script på en prop eller avatar bruger et API, der er forbeholdt verdener. Spillet indlæser scriptet, men kaldet returnerer kun standardværdier og har ingen anden virkning. | Brug `#if CVR_SCRIPTING_CONTEXT_WORLD` til at afgrænse kaldet, eller flyt koden til en verden. |
| `CVR0102` | Advarsel, fejl | Spillet fjerner komponenter af denne type fra indholdet, så `GetComponent` aldrig finder dem. | Vælg en komponenttype, der står på indholdstypens tilladelsesliste. |
| `CVR0103` | Info, fejl | API'et kaster en undtagelse for den valgte indholdstype. I det aktuelle klientbuild sker det, hver gang et avatarscript kalder et medlem med adgangskontrol. | Undlad kaldet for den pågældende indholdstype. Se [Tilladelser](permissions.md). |
| `CVR0104` | Info, advarsel | Spillet beholder kun komponenten på din egen avatar. | Tag højde for, at komponenten mangler i de kopier af avataren, som andre spillere ser. |
| `CVR0105` | Info, advarsel | Medlemmet har overbelastninger, hvoraf kun nogle er bundet for props og avatarer. Det aktuelle klientbuild indeholder ingen medlemmer med den begrænsning, så meddelelsen bør ikke forekomme. | Vælg den overbelastning, der står på typens referenceside, eller flyt kaldet til et verdensscript. |

Validatoren sætter `success` til falsk, så snart en diagnostikmeddelelse fra en af kilderne har alvorlighedsgraden fejl. CVR-kontrollerne læser filerne enkeltvis, så en type, der er deklareret i et andet script, udløser `CVR0014` eller `CVR0015`, medmindre alle filerne sendes samlet i `files`.

## Kompileringsfejl i C# [#c-compiler-errors]

Validatoren kompilerer scriptet med CCK's WASM-modul, så diagnostikmeddelelserne fra `roslyn` viser de samme fejl som CCK-buildet i Unity. Tabellen samler de fejl, der oftest opstår under scriptudvikling, med eksempler på validatorens meddelelser og forklaringer på, hvad der udløser dem i ChilloutVR.

| Id | Forkortet fejlmeddelelse | Årsag i ChilloutVR | Løsning |
| --- | --- | --- | --- |
| `CS0260` | Missing partial modifier on declaration of type 'Hello'; another partial declaration of this type exists | CCK's kildegenerator føjer en ekstra `partial`-deklaration til hver klasse, der arver fra `WasmBehaviour`, for at håndtere serialisering og videresendelse af hændelser. | Deklarér klassen som `public partial class Hello : WasmBehaviour`. |
| `CS1061` | 'Transform' does not contain a definition for 'positon' | Medlemsnavnet er stavet forkert, eller medlemmet findes ikke i adapterbibliotekerne. Samtidig viser validatoren `CVR0013` med et forslag til et medlem. | Prøv det foreslåede medlem, eller find et egnet medlem i [bindingskataloget](api/bindings-surface.mdx). |
| `CS0117` | 'Networking' does not contain a definition for 'SendMesage' | CVR-API-typen har ikke det statiske medlem, scriptet bruger, så validatoren viser også `CVR0012` med de metoder, der faktisk findes. | Brug en af de angivne metoder. |
| `CS0246` | The type or namespace name 'DoorController' could not be found | Der mangler et `using`-direktiv, eller typen er deklareret i et andet script, som ikke indgår i kompileringen. | Tilføj `using`-direktivet, og send alle scripts samlet i `files`, når du bruger validatoren. Kontrollér i Unity, at det andet script enten er knyttet til en `WasmBehaviour` i hierarkiet eller står på listen `includedScripts` på `CCKWasmProjectDescriptor`. Listen skal omfatte de hjælpeklasser, der ikke er scriptkomponenter. |
| `CS0103` | The name 'Application' does not exist in the current context | Enten mangler variablens deklaration, eller også bruger scriptet en Unity-type, som editorens kompilator accepterer, men som ikke findes i WASM-adapteren. Hvis typen mangler i sandboxen, viser validatoren også `CVR0003`. | Deklarér variablen, eller vælg en type med en binding. |
| `CS0029` | Cannot implicitly convert type 'string' to 'int' | Typerne passer ikke sammen, ofte fordi en CVR-metode returnerer en anden type end forventet. | Find den præcise signatur under [CVR-værtsfunktioner](api/cvr-bindings.md), og angiv konverteringen eksplicit. |
| `CS0115` | 'Hello.Update()': no suitable method found to override | For en `WasmBehaviour` finder spillet Unitys hændelsesmetoder efter navn, så scriptet skal deklarere dem uden at tilsidesætte en metode i basisklassen. | Slet `override`, så deklarationen lyder `void Update()`. |
| `CS7036` | There is no argument given that corresponds to the required parameter 'id' of 'MonoBehaviour.MonoBehaviour(long)' | Klassen arver fra `MonoBehaviour`, men adapteren til typen har ingen parameterløs konstruktør. Validatoren viser også `CVR0006`. Fejlen opstår desuden, hvis en type med `[WasmSerialized]` kun har en konstruktør med parametre, da den genererede kode kalder `new T()`. | Skift basisklassen til `WasmBehaviour`, eller giv den serialiserede type en offentlig parameterløs konstruktør. |
| `CS0122` | 'Data.Data()' is inaccessible due to its protection level | Typen har `[WasmSerialized]`, men dens parameterløse konstruktør er privat, så validatoren viser også `WASM0001`. | Skift konstruktørens adgang til offentlig. |
| `WASM0001` | Class 'Hello' must have an accessible parameterless constructor | CCK's kildegenerator melder fejlen, når den parameterløse konstruktør på en `WasmBehaviour` eller en type med `[WasmSerialized]` ikke er tilgængelig. Spillet bruger `new T()` til at oprette scriptkomponenter. | Fjern konstruktøren, eller gør den offentlig. Læg initialiseringen i `Awake` eller `Start`, så den ligger uden for konstruktøren. |

Buildet fortsætter ved advarsler som `CS0169` om et felt, der aldrig bruges. `WASM0001` er det eneste id, som kildegeneratoren i CCK's WASM-modul 0.0.86 definerer.

## Fejl under build i Unity [#build-errors-in-unity]

Når du bygger eller uploader indhold, indsamler CCK de scripts, der hører til indholdet, installerer om nødvendigt værktøjskæden og kører `dotnet publish`. Siden om [buildforløbet](build-pipeline.md) beskriver trinnene og det genererede projekt. Nedenfor finder du de meddelelser, CCK viser, når et build mislykkes.

Statuslinjen viser, hvilket trin CCK er nået til. Første gang værktøjerne skal hentes, viser den »Installing .NET SDK«, »Installing WASI SDK« og »Installing CCK Wasm Module«, mens CCK lægger dem i `ChilloutVR/CVRBuildTools/` i den lokale mappe til programdata. Under kompileringen står der »Compiling Wasm« med teksten »Compiling Scripts«, og når CCK er færdig med at kompilere, skifter teksten til »Importing Compiled Wasm Module«.

`WasmBuildUtility` i `Assembly-CSharp-Editor.dll` læser kompilatorens standardoutput og standardfejl linje for linje og skriver linjer med `: warning ` til loggen som advarsler. CCK registrerer alle linjer med `: error ` som fejl, uanset id. Det gælder både `error CS`, `error NETSDK` og kildegeneratorens `error WASM0001`. CCK afbryder buildet ved en fejllinje, eller hvis `dotnet publish` returnerer en anden afslutningskode end 0, og kaster derefter `WasmCompilationException` med afslutningskoden og alle linjer fra kompilatoren bortset fra advarsler. Dialogboksen »Script Compilation Failed« viser kun teksten »Check logs for more info.« Find årsagen i de røde linjer i Console og i undtagelsens tekst.

```text
<project>/Assets/Scripts/Door.cs(12,19): error CS1061: 'Transform' does not contain a definition for 'positon' and no accessible extension method 'positon' accepting a first argument of type 'Transform' could be found [<project>/Library/CCKWasmBuilds/<id>/WasmModule.csproj]
WasmCompilationException: Failed To Compile Wasm. dotnet publish exited with code <code>.
<every output line that is not a warning>
```

Find fejlens id i tabellerne ovenfor, eller indsæt scriptet i validatoren for at få den samme fejlmeddelelse med linje- og kolonnenummer.

Console viser kun kompilatorens øvrige outputlinjer, hvis »Verbose Wasm Build« er slået til på fanen Settings i CCK's kontrolpanel. Hvis buildet mislykkes, kommer de dog med i undtagelsens tekst. Hvis kompileringen lykkes, men `Assets/WasmModule.wasm` stadig mangler eller ikke kan importeres, afbryder CCK buildet med en `FileNotFoundException`, som angiver filen.

Før CCK 4.0.3-Preview.2-WASM talte kun linjer med `error CS` og `error NETSDK` som fejl, og CCK ignorerede afslutningskoden. En `WASM0001`-fejl standsede derfor ikke buildet, som fortsatte med den `Assets/WasmModule.wasm`, der eventuelt allerede fandtes. Indhold bygget med en ældre CCK-version kan derfor være udgivet med et forældet modul eller helt uden. Byg med den aktuelle CCK-version, hvis en scriptændring ikke slår igennem i spillet, eller hvis spillet skriver `No WasmModuleAsset found` til loggen.

Hvis et værktøj ikke kan hentes, viser CCK `Failed to install .NET SDK 10.0.100-preview.5.25277.114`, `Failed to install WASI SDK 25.0` eller `Failed to install latest CCK Wasm Module`. Derefter følger undtagelsen, som regel en netværksfejl under hentningen, og den samme dialogboks. Kontrollér, at Unity-editoren kan nå `dot.net`, `github.com` og `files.chilloutvr.net`, og prøv at bygge igen. CCK kontrollerer afslutningskoden fra både .NET-installationsscriptet og det `tar`-kald, der pakker WASI SDK ud. Hvis en af kommandoerne mislykkes, kaster CCK en undtagelse med selve kommandoen, dens afslutningskode og dens output. Hvis der ligger en mappe tilbage med en ubrugelig installation, så slet `local-dotnet` under `CVRBuildTools`, og byg igen. Gør det samme med `wasi-sdk` eller `CCKWasmModule`, hvis problemet ligger i en af de mapper. CCK installerer kun værktøjskæden i Unity-editoren på Windows og Linux. Hvis det første build går i stå, eller hvis du får `NETSDK1005`, så se [afsnittet om fejl under build](troubleshooting.md#build-time).

Under build skriver CCK også en linje med `[RewireUnityEvents]` for hvert kald fra en fast UnityEvent-hændelseslytter til et script, f.eks. `Door.Open() -> TriggerScriptEvent`. Hvis der ikke sker noget, når du trykker på en knap, så find den metode, knappen skal kalde, i loggen. Ender linjen med `-> no-op (disabled)`, eller står der `Unhandled argument mode` i en advarsel, forklarer det den manglende reaktion. Siden om [omlægning af Unity-hændelser](unity-events-rewiring.md) beskriver, hvordan CCK ændrer kaldene.

I CCK's testtilstand kører modulet i editoren, hvor meddelelser fra `Debug.Log` vises i Console. Det er en hurtig måde at kontrollere scriptet på, men afprøv det også i spillet, hvor ejerskab og adgangskontrol fungerer anderledes, især for avatarscripts. Siden om [tilladelser](permissions.md) forklarer hvorfor.

## Fejlfinding i spillet [#runtime-debugging-in-the-game]

Når indholdet er indlæst i spillet, samler Unity meddelelserne fra værten og scriptet i spillets log. Siden om [spillets log](/logs/) beskriver loggen generelt, mens afsnittene her gennemgår de meddelelser, der knytter sig til WASM-scripts.

### Loggens placering [#where-the-log-is]

I det aktuelle klientbuild ligger `Player.log` i Unitys mappe til vedvarende data, som for ChilloutVR er `ChilloutVR\ChilloutVR` under `AppData\LocalLow`. I sine egne fejlmeddelelser angiver spillet stien som `AppData\LocalLow\ChilloutVR\ChilloutVR\player.log`.

| System | Mappe |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux med Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` i spillets Steam-bibliotek |

Ved hver opstart opretter Unity en ny `Player.log` og omdøber den forrige log til `Player-prev.log`, så gem loggen før næste genstart. Hvis du allerede har genstartet spillet én gang, ligger loggen fra sessionen med problemet i `Player-prev.log`, som overskrives ved næste genstart.

### Åbning af logmappen [#opening-the-logs-folder]

Åbn Settings i hovedmenuen, vælg kategorien Support, og tryk på »Open Logs Folder«. På Windows åbner det Stifinder med `Player.log` markeret. Under Proton starter knappen Wines egen Stifinder, så mappen åbner muligvis ikke i skrivebordets filhåndtering. Det er derfor lettere at gå direkte til mappen i tabellen ovenfor.

### Loggens indhold [#what-the-log-looks-like]

Spillet føjer et tidsstempel og navnet på den metode, der skrev meddelelsen, til sine egne loglinjer, f.eks. `2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.` Unitys `Debug`-klasse skriver linjer uden tidsstempel og tilføjer ofte et stakspor på et par linjer.

Alle indholdstyper har bindinger til `Debug.Log`, `Debug.LogWarning` og `Debug.LogError`, som sender meddelelsen uændret videre til Unitys `Debug.Log`, `LogWarning` og `LogError`. Loglinjen viser ikke, hvor meddelelsen kommer fra, så indled hver meddelelse med en søgbar markør som `[Door]`. Skriv de værdier, scriptet afhænger af, til loggen, f.eks. ejerkontekst, spiller-id'er og resultatet af `WorldPermissions.CurrentPermissions`. Så viser loggen både, hvor scriptet nåede til, og hvilke værdier det arbejdede med.

Hvis en binding kaster en undtagelse, skriver værten `<import> threw <ExceptionType>, dispatching to the wasm module to handle.` og hele undtagelsen i loggen, inden den videresender undtagelsen til scriptet, hvor den kan fanges. Navnet på den importerede funktion, f.eks. `FileStorage_fn_FileExists_1`, viser, hvilket API-kald der mislykkedes. Hvis scriptet ikke fanger undtagelsen, står meddelelsen som regel igen på næste linje, denne gang med en hexadecimal adresse først.

### Loglinjer til fejlfinding [#log-lines-to-search-for]

| Søgetekst | Betydning | Handling |
| --- | --- | --- |
| `Scene loaded, setting up Wasm scripting for all objects.` | Spillet gør modulet til verdenen klar til kørsel. | Byg verdenen igen, hvis den indeholder scripts, men linjen mangler. I så fald har verdenen ingen `WasmVMAnchor`. |
| `Registering wasm for` | Spillet gør en prop eller avatar med et WASM-modul klar til kørsel. | Hvis linjen udebliver, blev proppen eller avataren uploadet uden et modul. |
| `No WasmModuleAsset found on` | Indholdet har en `WasmVMAnchor`, men mangler selve modulet, så ingen af dets scripts kan køre. | Byg med den aktuelle CCK-version, og ret alle fejl, den melder. Se afsnittet om fejl under build ovenfor. |
| `World processing was done late, WASM will not be available for this world.` | Værten sprang WASM-opsætningen over for hele verdenen. | Gå ind i verdenen igen. Fejlen skyldes værtens opsætning af WASM. |
| `requires Self scope, the target object is ExternalContent` | Scriptet udløste `WasmAccessDeniedException` ved at forsøge at ændre et objekt uden for det indhold, det selv tilhører. | Ændr kun objekter under det rodobjekt, som scriptets eget indhold hører til. Se [Tilladelser](permissions.md). |
| `requires Self owner context, this script runs as Other` | Kaldet kræver, at scriptet kører på ejerens klient, f.eks. hos spilleren, der spawnede proppen. | Kontrollér først ejerkonteksten med `WasmUtils.GetOwnerContext()`, eller send en netværksbesked til ejeren. |
| `this script runs as None` | Et avatarscript blev afvist ved en adgangskontrol. I det aktuelle klientbuild afviser samtlige adgangskontroller kald fra avatarscripts. | Begræns avatarscriptet til kald uden adgangskontrol, eller flyt koden til en prop eller en verden. |
| `File Storage API is currently not permitted.` | Et script i en verden kaldte `FileStorage`, inden spilleren havde givet tilladelse. | Anmod om tilladelsen med `WorldPermissions.Request`, og vent på `OnWorldPermissionsChanged`. Se [Verdenstilladelser](world-permissions.md). |
| `only https protocol is allowed in http api` | En anmodning om en verdenstilladelse angav en adresse, der ikke bruger HTTPS. | Angiv kun adresser, der begynder med `https://`. |
| `WasmVM threw a trap exception:` | Der opstod en WASM-trap, da spillet forsøgte at oprette eller indlæse en scriptkomponent. Spillet markerer derfor den virtuelle maskine som gået ned, og den modtager ikke flere hændelser. | Læs fejlmeddelelsen, hold `Awake`, `Start` og feltinitialiseringerne korte, og fang undtagelser i den kode. |
| `TrapException` | Der opstod en WASM-trap under en hændelse, enten fordi kaldet overskred sit [beregningsbudget](limits.md#compute-budget), eller fordi gæsten ramte en uhåndteret undtagelse eller forsøgte at tilgå en ugyldig hukommelsesadresse. Den virtuelle maskine fortsætter med at køre, så fejlen kan opstå igen. | Fordel beregningstungt arbejde over flere billeder, og fang forventede undtagelser. |
| `WasmInvalidHandleException` med `is stale` | Scriptet forsøgte at bruge et objekt, efter at det var blevet destrueret. | Kontrollér med `obj.IsDestroyed()`, inden du bruger en gemt reference. |
| `InvalidOperationException` med `capped at 1000`, `must be a finite number`, `Uninitialized texture creation is not allowed`, `Texture dimensions are out of range` eller `Global shader properties must use an id` | Kaldets argumenter blev afvist af en ekstra kontrol. | Tilpas argumenterne, så de overholder de [ekstra kontrollers](limits.md#guards) grænser. |
| `NotImplementedException` | Dette build har bindingen, men mangler selve implementeringen. | Vælg en anden fremgangsmåde. Se [CVR-værtsfunktioner](api/cvr-bindings.md). |
| `Purposely crashing the WasmVM.` | Kaldet til `WasmUtils.CrashVM()` kom fra scriptet. | Forvent denne meddelelse, hvis scriptet kaldte metoden med vilje. |
| `No WasmBehaviour Exists With Id:` | Indholdet bad om en scriptkomponent, som modulet ikke indeholder. Det sker som regel, når modulet er ældre end scenen. | Byg indholdet igen, så det passer sammen med modulet. |
| `Destroying the wrapper.` | Værten fjernede et objekt med scripts, fordi det ikke kunne instansieres. | Læs undtagelsen, der står bagefter. |
| `Failed to stub unresolved import` | Værten kunne ikke levere en stub til en funktion, modulet importerer. | Byg indholdet igen med den aktuelle CCK-version. |
| `Failed to load cached Wasm module` eller `Failed to cache Wasm module for asset` | Fejlen gælder kun modulcachen, så spillet kompilerer modulet direkte fra indholdspakken. | Se bort fra meddelelsen, hvis den står alene. |
| `[Outbound] Dropped` | Afsendelsen af en gruppe netværksbeskeder udløste en undtagelse, så beskederne gik tabt. | Begræns, hvor meget scriptet sender, og se [Netværk](networking.md). |

Visse fejl sætter ingen spor i loggen. Det gælder kald fra props og avatarer til API'er, der er forbeholdt verdener, fordi kaldene ikke har nogen virkning. Spillet kasserer også netværksbeskeder uden at skrive til loggen, hvis de er større end 8113 byte eller får køen til at overskride 256 KB. En UnityEvent kalder aldrig en metode, der mangler `[ExternallyVisible]`. Her er validatoren og scriptets egne `Debug.Log`-meddelelser med søgbare markører de eneste spor.

## Til AI-assistenter [#for-ai-assistants]

Følg denne fremgangsmåde, hver gang du skriver et ChilloutVR-script for en bruger.

1. Spørg, hvilken indholdstype scriptet skal bruges på, eller udled det af opgaven. Om scriptet er til en verden, en prop eller en avatar, afgør, hvilke API'er der virker.
2. Hold dig til den dokumenterede API-grænseflade. Slå alle de medlemmer af CVR- og Unity-API'erne, scriptet bruger, op i det søgbare [bindingskatalog](api/bindings-surface.mdx), på siden om [CVR-værtsfunktioner](api/cvr-bindings.md) eller i validatoren. Undlad at opfinde API'er, overbelastninger eller hjælpefunktioner.
3. Kontrollér scriptet, hvis cvr.wiki kan nås. Kald `validate_script` på MCP-serveren på `https://cvr.wiki/api/mcp`, eller brug `POST https://cvr.wiki/api/validate` med en `User-Agent`, der angiver klientens navn. Angiv indholdstypen i `target`, og send scripts, der henviser til hinanden, samlet i `files`. Ret alt det, validatoren markerer med alvorlighedsgraden fejl, og gentag kontrollen, indtil `success` er sand. Hvis `compiler` er `unavailable`, så oplys brugeren om, at C#-kompileringen ikke kunne kontrolleres.
4. Undlad at gentage forsøget, hvis cvr.wiki ikke kan nås. Mange AI-sandboxe giver kun adgang til bestemte websteder, så anmodningen afvises, inden den når ud af miljøet. Giv brugeren scriptet, og bed vedkommende om at indsætte det i [scriptvalidatoren](validator.mdx) og sende de fejl, validatoren viser. På claude.ai kan brugeren i stedet føje `cvr.wiki` til de tilladte domæner i indstillingerne eller tilføje `https://cvr.wiki/api/mcp` som en brugerdefineret connector.
5. Gennemgå også advarslerne. `CVR0101`, `CVR0102` og `CVR0103` betyder, at scriptet kan kompileres, men fejler eller er uden virkning for en bestemt indholdstype. `CVR0018` og `CVR0021` peger på, at `[ExternallyVisible]` mangler.
6. Forklar ud fra `summary`, hvilke indholdstyper scriptet virker i, og hvad brugeren skal sætte op i Inspector, herunder tilknytning af UnityEvent, `includedScripts` og verdenstilladelser.

Bed om loggen, hvis brugeren fortæller, at scriptet kan kompileres, men ikke virker i spillet. Undlad at gætte på årsagen.

1. Spørg, om scriptet sidder i en verden, på en prop eller på en avatar, og om brugeren ejer indholdet, f.eks. ved selv at have spawnet proppen eller uploadet verdenen. Få også afklaret, hvad brugeren forventede, og hvad der skete i stedet.
2. Send beskeden nedenfor, så brugeren ved, hvordan loggen hentes.
3. Søg i loggen efter linjerne i [tabellen ovenfor](#log-lines-to-search-for), markørerne i dine `Debug.Log`-meddelelser og navnene på de klasser og metoder, du har skrevet.
4. Tilføj `Debug.Log`-meddelelser med søgbare markører omkring den del af koden, der fejler, hvis loggen ikke giver noget at gå efter. Kør derefter scriptet gennem validatoren igen, og bed om en ny log.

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

Validatoren kan hverken se scenen, tilknytningerne i Inspector eller de andre spillere. En vellykket kompilering giver derfor ikke grundlag for at sige, at scriptet virker i spillet. Anbefal kun API'er, du har fundet i det søgbare bindingskatalog eller i validatoren, og citér kun de relevante linjer fra loggen i svaret til brugeren.

## Relaterede sider [#related]

På siden med [scriptvalidatoren](validator.mdx) findes editoren og dens API-reference, mens [Fejlfinding](troubleshooting.md) samler almindelige fejl efter symptom. Siden om [buildforløbet](build-pipeline.md) beskriver, hvordan CCK bygger modulet. Reglerne bag logmeddelelserne er beskrevet under [Grænser](limits.md), [Tilladelser](permissions.md), [Kørselsforløb](runtime-lifecycle.md) og [Netværk](networking.md). Siden [Skriv scripts med AI](ai-assisted-authoring.md) indeholder anvisninger til AI-værktøjer.
