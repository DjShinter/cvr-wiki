---
title: Kompileringsfejl og fejlfinding
description: Sådan finder du fejl i ChilloutVR WASM-scripts ud fra validatorens id'er, buildfejl i Unity og linjer i spillets log.
tags: [wasm, troubleshooting, validator, debugging, ai]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "bd832f3ae8cf"
---

Et WASM-script kan fejle tre steder. Validatoren på cvr.wiki viser fejl-id'er fra C#-kompileringen (`CS` og `WASM`) og fra ChilloutVR (`CVR`). Unitys Console viser, hvad der går galt, når CCK bygger modulet, og spillets `Player.log` viser, hvad der sker under kørsel. Ret først alle fejl i validatoren, og se derefter efter buildfejl i Unitys Console. Hvis et script kompilerer, men ikke virker, så hent `Player.log`, før du genstarter spillet.

## Hvor fejlene opstår

Et script gennemgår tre kontroller på vej ind i spillet. Hver af dem viser fejlene et andet sted.

| Trin | Hvor du ser det | Id'er eller markører | Hvad kontrollen fanger |
| --- | --- | --- | --- |
| 1. Validator | [Scriptvalidator](validator.mdx), `POST https://cvr.wiki/api/validate` eller MCP-værktøjet `validate_script` | `CS####`, `WASM####` (kilde `roslyn`) og `CVR####` (kilde `cvr`) | C#-fejl fra en kompilering mod CCK's WASM-modul 0.0.86 med dets kildegenerator. Validatoren tjekker også ChilloutVRs regler for API'er uden bindinger, kald i props og avatarer til API'er forbeholdt verdener, komponenter som fjernes, og manglende `partial` eller `[ExternallyVisible]`. |
| 2. CCK-build i Unity | Unitys Console og derefter dialogboksen "Script Compilation Failed" | `error CS`, `error NETSDK`, `error WASM`, `WasmCompilationException` | De samme kompileringsfejl for alle scripts, som buildet samler, samt problemer med download og installation af værktøjskæden. |
| 3. Under kørsel i spillet | `Player.log` i spillets datamappe | `WasmAccessDeniedException`, `TrapException`, `No WasmModuleAsset found` med flere | Adgangskontrol, overskridelser af beregningsbudgettet, ekstra kontroller, manglende moduler, verdenstilladelser, netværksfejl og dit eget output fra `Debug.Log`. |

Arbejd dig igennem trinnene i rækkefølge. Et script med fejl i validatoren fejler også i CCK-buildet. Selv hvis scriptet kan bygges, kan det stadig ske, at det intet gør under kørsel. Når de to første trin er gennemført uden fejl, har du kun spillets log at gå efter.

## ChilloutVRs kontroller (CVR-id'er)

Validatoren bruger `source: "cvr"` til disse id'er, og hvert id har en fast betydning. I automatisk tilstand bruger hver kontrol den først angivne alvorlighedsgrad. Når du vælger en indholdstype (`world`, `prop` eller `avatar`), bruger kontrollerne for indholdstyper (`CVR0101` til `CVR0104`) den anden, højere alvorlighedsgrad.

| Id | Alvorlighedsgrad | Betydning | Løsning |
| --- | --- | --- | --- |
| `CVR0001` | Fejl | En manglende eller ekstra parentes af typen `{` `(` `[`, eller en streng, interpoleret streng, tegnliteral eller blokkommentar uden afslutning. | Luk den parentes eller literal, som meddelelsen peger på. De efterfølgende fejl forsvinder ofte af sig selv. |
| `CVR0002` | Fejl | Et `using`-direktiv for et navnerum, der mangler i sandboxen, f.eks. `System.IO`, `System.Net` eller `System.Runtime.InteropServices`. | Fjern `using`-direktivet og den kode, der bruger det. Se [API'er uden bindinger](api/not-exposed.md) for alternativer. |
| `CVR0003` | Fejl | En type, der mangler i sandboxen, f.eks. `UnityEngine.Application` eller `System.IO.File`. | Brug en type med en binding, f.eks. `FileStorage` i en verden i stedet for `File`. |
| `CVR0004` | Fejl | `[DllImport]`. Modulet kan ikke indlæse maskinkodebiblioteker. | Fjern attributten. Modulet understøtter ingen kald til maskinkode. |
| `CVR0005` | Advarsel | Koden bruger refleksion med `Activator.CreateInstance`, `Type.GetType`, `.GetMethod(`, `Reflection.Emit` eller `dynamic`. Standardbuildet sætter `IlcDisableReflection`. | Brug en `switch` eller en opslagstabel med delegater. Du kan også slå `enableReflection` til på `CCKWasmProjectDescriptor`, hvis du kan bruge et større modul. |
| `CVR0006` | Fejl | En klasse arver fra `MonoBehaviour`. | Lad den arve fra `WasmScripting.WasmBehaviour` i stedet. |
| `CVR0007` | Advarsel | Ingen klasse i filen arver fra `WasmBehaviour`, så CCK finder intet at køre, når den gennemgår filerne til buildet. | Det er i orden i en hjælpefil. Lad ellers scriptklassen arve fra `WasmBehaviour`. |
| `CVR0008` | Advarsel | En `WasmBehaviour`-klasse eller en type med `[WasmSerialized]` er ikke deklareret med `partial`. | Deklarer den med `public partial class`. For en `WasmBehaviour` fejler kompileringen også med `CS0260`. |
| `CVR0009` | Advarsel | WASM udløser aldrig denne Unity-hændelse, f.eks. `OnGUI` eller `OnApplicationQuit`. På `WasmBehaviour` er det en tom stub. | Flyt logikken til en hændelse, der bliver udløst. Se [Hændelser](events.md). |
| `CVR0010` | Info | Viser de Unity-hændelser, som scriptet implementerer. | Se efter, om alle de forventede hændelser står på listen. Et forkert stavet navn vises ikke her. |
| `CVR0011` | Info | Viser de spilhændelser, som scriptet implementerer. | Samme som ved `CVR0010`. |
| `CVR0012` | Fejl | Koden kalder et medlem af en CVR API-type, som mangler i CCK's stubs. Meddelelsen viser de tilgængelige metoder og det nærmeste match. | Brug en af metoderne på listen. Undlad at opfinde hjælpefunktioner. |
| `CVR0013` | Advarsel | Et medlem af en bundet Unity-type, som spillets bindingskode ikke giver adgang til. Meddelelsen viser det nærmeste match. | Ret stavefejlen, eller vælg et bundet medlem fra [Bindingskataloget](api/bindings-surface.mdx). |
| `CVR0014` | Advarsel | En lokal variabel har en type uden binding, som hverken findes i CCK eller er deklareret i scriptet. | Tilføj det manglende `using`-direktiv, eller tjek typen med alle dine scripts samlet (se `CS0246` nedenfor). |
| `CVR0015` | Advarsel | Det samme gælder for et felt. | Samme som ved `CVR0014`. |
| `CVR0016` | Info | Et privat felt uden `[WasmSerialized]`. Feltets værdi bevares ikke ved serialisering. | Tilføj `[WasmSerialized]`, hvis værdien skal bevares. Ellers kan du se bort fra meddelelsen. Se [Serialisering](serialization.md). |
| `CVR0017` | Advarsel | En UI-type uden egen bindingsklasse, f.eks. `UnityEngine.UI.Button` eller `TMP_InputField`. | Forbind brugerfladen med scriptet via faste hændelseslyttere til UnityEvent i Inspector. Undlad at kalde brugerfladens metoder fra scriptet. |
| `CVR0018` | Info | En offentlig, ikke-statisk `void`-metode med højst ét argument. Metoden er ikke en hændelse. Hvis en UnityEvent kalder den, skal den have `[ExternallyVisible]`. | Tilføj `[ExternallyVisible]` til hver metode, som en Button, Toggle eller `CVRInteractable` kalder. |
| `CVR0019` | Advarsel | En metode med `[ExternallyVisible]` er ikke offentlig. | Gør metoden `public`. |
| `CVR0020` | Advarsel | En metode med `[ExternallyVisible]` tager mere end ét argument. Kald til en fast hændelseslytter sender højst ét argument. | Lad metoden tage ét argument af typen `int`, `float`, `string`, `bool` eller `Object`. |
| `CVR0021` | Advarsel | En metode, der er angivet i `TriggerScriptEvent("Name")` eller `SendCustomEvent("Name")`, mangler `[ExternallyVisible]`. Derfor kan kaldet ikke finde metoden ud fra navnet. | Tilføj `[ExternallyVisible]`. |
| `CVR0101` | Advarsel, fejl | En prop eller avatar bruger et API, der kun virker i verdener. Scriptet indlæses, men kaldet har ingen virkning og returnerer standardværdier. | Afgræns kaldet med `#if CVR_SCRIPTING_CONTEXT_WORLD`, eller flyt logikken til en verden. |
| `CVR0102` | Advarsel, fejl | Komponenttypen fjernes fra denne indholdstype, så `GetComponent` finder aldrig komponenten. | Brug en komponent på indholdstypens tilladelsesliste. |
| `CVR0103` | Info, fejl | Et API kaster en undtagelse for denne indholdstype. I det aktuelle spilbuild gælder det alle medlemmer med adgangskontrol, som kaldes fra et avatarscript. | Undgå kaldet i den indholdstype. Se [Tilladelser](permissions.md). |
| `CVR0104` | Info, advarsel | En komponent bevares kun på din egen avatar. | Regn med, at den mangler i de andre spilleres kopier af avataren. |
| `CVR0105` | Info, advarsel | Kun nogle af medlemmets overbelastninger er bundet for props og avatarer. I det aktuelle spilbuild er ingen medlemmer opdelt på den måde, så du bør ikke se denne meddelelse endnu. | Brug den overbelastning, som typens side angiver, eller flyt kaldet til et verdensscript. |

I svaret er `success` falsk, så snart mindst én af de to kilder har en diagnose med alvorlighedsgraden fejl. CVR-kontrollerne læser én fil ad gangen. Derfor giver en type, du har deklareret i et andet script, `CVR0014` eller `CVR0015`, medmindre du sender alle filerne samlet i `files`.

## Kompileringsfejl i C#

Diagnoserne fra `roslyn` kommer fra kompileringen mod CCK's WASM-modul. Du ser derfor de samme fejl i Unity under CCK-buildet. Tabellen viser de fejl, du oftest støder på, med meddelelser fra validatoren og deres årsag i ChilloutVR.

| Id | Meddelelse (forkortet) | Årsag i ChilloutVR | Løsning |
| --- | --- | --- | --- |
| `CS0260` | Missing partial modifier on declaration of type 'Hello'; another partial declaration of this type exists | CCK's kildegenerator tilføjer en ekstra `partial`-deklaration til hver `WasmBehaviour` for at håndtere serialisering og hændelser. | Skriv `public partial class Hello : WasmBehaviour`. |
| `CS1061` | 'Transform' does not contain a definition for 'positon' | En stavefejl, eller et medlem, der mangler i adapterens assemblies. Optræder sammen med `CVR0013` og et forslag til et medlem. | Brug det foreslåede medlem, eller slå op i [Bindingskataloget](api/bindings-surface.mdx). |
| `CS0117` | 'Networking' does not contain a definition for 'SendMesage' | Et statisk medlem, der mangler på CVR API-typen. Optræder sammen med `CVR0012`, som viser de tilgængelige metoder. | Vælg en metode fra listen. |
| `CS0246` | The type or namespace name 'DoorController' could not be found | Et manglende `using`-direktiv eller en type deklareret i et andet af dine scripts, som ikke kom med i kompileringen. | Tilføj `using`-direktivet. Send alle scripts i `files` til validatoren. I Unity skal du sikre dig, at det andet script sidder på en `WasmBehaviour` i hierarkiet eller står i `includedScripts` på `CCKWasmProjectDescriptor`. Hjælpeklasser, som ikke er scriptkomponenter, skal stå på den liste. |
| `CS0103` | The name 'Application' does not exist in the current context | En variabel er ikke deklareret, eller en Unity-type mangler i adapteren. Unitys egen kompilering i editoren accepterer typen, men WASM-kompileringen gør ikke. For typer, der mangler i sandboxen, optræder fejlen sammen med `CVR0003`. | Deklarer variablen, eller erstat typen med en bundet type. |
| `CS0029` | Cannot implicitly convert type 'string' to 'int' | En typefejl, ofte fordi returtypen for en CVR-metode er forkert antaget. | Slå signaturen op under [CVR-værtsfunktioner](api/cvr-bindings.md), og konverter eksplicit. |
| `CS0115` | 'Hello.Update()': no suitable method found to override | Unity-hændelser på `WasmBehaviour` slås op efter navn. | Fjern `override`, og skriv `void Update()`. |
| `CS7036` | There is no argument given that corresponds to the required parameter 'id' of 'MonoBehaviour.MonoBehaviour(long)' | Klassen arver fra `MonoBehaviour`, som i adapteren mangler en parameterløs konstruktør. Optræder sammen med `CVR0006`. Fejlen opstår også for en type med `[WasmSerialized]`, hvis dens eneste konstruktør tager parametre, fordi den genererede kode kalder `new T()`. | Lad klassen arve fra `WasmBehaviour`, eller tilføj en offentlig parameterløs konstruktør til den serialiserede type. |
| `CS0122` | 'Data.Data()' is inaccessible due to its protection level | En type med `[WasmSerialized]` har en privat parameterløs konstruktør. Optræder sammen med `WASM0001`. | Gør konstruktøren offentlig. |
| `WASM0001` | Class 'Hello' must have an accessible parameterless constructor | CCK's kildegenerator melder fejlen for en `WasmBehaviour` eller en type med `[WasmSerialized]`, hvis den parameterløse konstruktør ikke er tilgængelig. Spillet opretter scriptkomponenter med `new T()`. | Fjern konstruktøren, eller gør den offentlig. Læg initialiseringen i `Awake` eller `Start` i stedet for i en konstruktør. |

Advarsler som `CS0169` (et felt bruges aldrig) stopper ikke buildet. `WASM0001` er det eneste id fra kildegeneratoren i CCK's WASM-modul 0.0.86.

## Buildfejl i Unity

Når du bygger eller uploader indhold, samler CCK dine scripts, installerer værktøjskæden efter behov og kører `dotnet publish`. [Buildforløb](build-pipeline.md) gennemgår trinnene og det genererede projekt. Her kan du se, hvad der vises, når noget går galt.

Statuslinjen viser navnet på det aktuelle trin. "Installing .NET SDK", "Installing WASI SDK" og "Installing CCK Wasm Module" henter værktøjerne én gang til `ChilloutVR/CVRBuildTools/` i din lokale mappe til programdata. Når der står "Compiling Wasm" med "Compiling Scripts", kompilerer CCK dine scripts. "Importing Compiled Wasm Module" vises, når kompileringen er færdig.

`WasmBuildUtility` i `Assembly-CSharp-Editor.dll` læser både standardoutput og standardfejl fra compileren linje for linje. En linje med `: warning ` logges som en advarsel. En linje med `: error ` logges som en fejl uanset id, så både `error CS`, `error NETSDK` og kildegeneratorens `error WASM0001` tæller som fejl. Buildet fejler, hvis outputtet indeholder en fejllinje, eller hvis `dotnet publish` afslutter med en afslutningskode forskellig fra 0. CCK kaster derefter `WasmCompilationException` med afslutningskoden og alle outputlinjer, der ikke er advarsler. Til sidst åbner dialogboksen "Script Compilation Failed" med teksten "Check logs for more info." Du finder årsagen i de røde linjer i Console og i undtagelsens tekst.

```text
<project>/Assets/Scripts/Door.cs(12,19): error CS1061: 'Transform' does not contain a definition for 'positon' and no accessible extension method 'positon' accepting a first argument of type 'Transform' could be found [<project>/Library/CCKWasmBuilds/<id>/WasmModule.csproj]
WasmCompilationException: Failed To Compile Wasm. dotnet publish exited with code <code>.
<every output line that is not a warning>
```

Slå id'et op i tabellerne ovenfor, eller indsæt scriptet i validatoren, som viser den samme fejl med linje og kolonne.

Outputlinjer uden fejl eller advarsler vises kun i Console, hvis du slår "Verbose Wasm Build" til under fanen Settings i CCK's kontrolpanel. Hvis buildet fejler, kommer linjerne dog med i undtagelsens tekst. Hvis kompileringen lykkes, men `Assets/WasmModule.wasm` stadig mangler eller ikke kan importeres, stopper buildet med en `FileNotFoundException`, der angiver filen.

Før CCK 4.0.3-Preview.2-WASM regnede CCK kun linjer med `error CS` og `error NETSDK` for fejl og så bort fra afslutningskoden. Ved en `WASM0001`-fejl fortsatte buildet derfor med den `Assets/WasmModule.wasm`, der eventuelt allerede lå der. Indhold bygget med en ældre CCK kan derfor være udgivet med et forældet modul eller helt uden modul. Byg igen med den aktuelle CCK, hvis en ændring i scriptet ikke slår igennem i spillet, eller hvis spillet logger `No WasmModuleAsset found`.

Downloadproblemer vises som `Failed to install .NET SDK 10.0.100-preview.5.25277.114`, `Failed to install WASI SDK 25.0` eller `Failed to install latest CCK Wasm Module`, efterfulgt af undtagelsen (normalt en netværksfejl fra downloadet) og den samme dialogboks. Tjek, at Unity-editoren kan nå `dot.net`, `github.com` og `files.chilloutvr.net`, og byg igen. CCK tjekker afslutningskoden fra .NET-installationsscriptet og fra det `tar`-kald, der pakker WASI SDK ud. Hvis en af dem fejler, kaster CCK en undtagelse med kommandoen, dens afslutningskode og dens output. Hvis installationen efterlader en mappe med en defekt installation, så slet mappen `local-dotnet` under `CVRBuildTools`, og byg igen. Gør det samme med `wasi-sdk` eller `CCKWasmModule`, hvis en af dem er problemet. CCK installerer kun værktøjskæden i Unity-editoren på Windows og Linux. Hvis dit første build hænger, eller du får `NETSDK1005`, så se [afsnittet om buildfejl under Fejlfinding](troubleshooting.md#build-time).

Under buildet logger CCK også én linje med `[RewireUnityEvents]` for hvert kald fra en fast UnityEvent-hændelseslytter, der peger på et script, f.eks. `Door.Open() -> TriggerScriptEvent`. Hvis en knap intet gør, så find dens mål i loggen. En linje, der slutter med `-> no-op (disabled)`, eller en advarsel med `Unhandled argument mode` forklarer problemet. [Omlægning af Unity-hændelser](unity-events-rewiring.md) gennemgår, hvordan CCK omlægger kaldene.

I CCK's testtilstand kører modulet i editoren, og output fra `Debug.Log` vises i Unitys Console. Brug det til et hurtigt tjek, og afprøv derefter scriptet i spillet. Ejerskab og adgangskontrol fungerer anderledes i spillet, især for avatarscripts ([Tilladelser](permissions.md) forklarer hvorfor).

## Fejlfinding under kørsel i spillet

Når indholdet er i spillet, skriver både værten og dit script til Unitys spillog. [Spillets logfiler](/logs/) beskriver loggen generelt. Her kan du se, hvad WASM-scripts skriver til den.

### Hvor loggen ligger

Det aktuelle spilbuild skriver `Player.log` til Unitys mappe til vedvarende data. For ChilloutVR er det mappen `ChilloutVR\ChilloutVR` under `AppData\LocalLow`. Spillets egne fejlmeddelelser angiver stien som `AppData\LocalLow\ChilloutVR\ChilloutVR\player.log`.

| System | Mappe |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux med Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` i det Steam-bibliotek, hvor spillet er installeret |

Unity opretter en ny `Player.log`, hver gang spillet starter, og omdøber den forrige log til `Player-prev.log`. Hent derfor loggen, før du genstarter spillet. Hvis du allerede har genstartet én gang, ligger loggen fra sessionen med problemet i `Player-prev.log`. Efter endnu en genstart er den væk.

### Sådan åbner du logmappen

Der er en knap i hovedmenuen. Åbn Settings, vælg kategorien Support, og tryk på "Open Logs Folder". På Windows åbner Stifinder med `Player.log` markeret. Under Proton åbner knappen Wines egen Stifinder, så du får muligvis ikke vist mappen i dit skrivebords filhåndtering. Gå derfor direkte til mappen ovenfor.

### Sådan ser loggen ud

Linjer fra spillets egen logfunktion indeholder et tidsstempel og navnet på den metode, der skrev linjen, f.eks. `2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.` Linjer fra Unitys `Debug`-klasse har intet tidsstempel og efterfølges ofte af et par linjer med stakspor.

`Debug.Log`, `Debug.LogWarning` og `Debug.LogError` er bundet i alle indholdstyper og sender din tekst uændret videre til Unitys `Debug.Log`, `LogWarning` og `LogError`. Linjen angiver ikke, hvilket script der skrev den, så begynd hver meddelelse med en markør, du kan søge efter, f.eks. `[Door]`. Log også de værdier, scriptet afhænger af, f.eks. ejerkontekst, spiller-id'er og resultatet af `WorldPermissions.CurrentPermissions`. Så kan du se mere end blot, om koden blev nået.

Når en binding kaster en undtagelse, logger værten `<import> threw <ExceptionType>, dispatching to the wasm module to handle.` sammen med hele undtagelsen. Værten sender derefter undtagelsen videre til dit script, hvor du kan fange den. Importnavnet (`FileStorage_fn_FileExists_1` for eksempel) viser, hvilket API der fejlede. Hvis scriptet ikke fanger undtagelsen, vises meddelelsen som regel igen lige efter med en hexadecimal adresse først.

### Loglinjer, du kan søge efter

| Søg efter | Betydning | Hvad du kan gøre |
| --- | --- | --- |
| `Scene loaded, setting up Wasm scripting for all objects.` | Spillet gør verdensmodulet klar. | Hvis linjen mangler i en verden med scripts, har verdenen ingen `WasmVMAnchor`. Byg verdenen igen. |
| `Registering wasm for` | Spillet gør en prop eller avatar med et modul klar. | Hvis linjen mangler, blev proppen eller avataren uploadet uden et modul. |
| `No WasmModuleAsset found on` | Indholdet har en `WasmVMAnchor`, men intet modul. Ingen af dets scripts kører. | Byg igen med den aktuelle CCK, og ret alle de fejl, den melder (se ovenfor). |
| `World processing was done late, WASM will not be available for this world.` | Værten sprang opsætningen af WASM over for hele verdenen. | Gå ind i verdenen igen. Fejlen skyldes ikke scriptet. |
| `requires Self scope, the target object is ExternalContent` | `WasmAccessDeniedException` opstår, fordi scriptet forsøgte at ændre et objekt uden for roden af sit eget indhold. | Ændr kun objekter under din egen rod. Se [Tilladelser](permissions.md). |
| `requires Self owner context, this script runs as Other` | Kaldet virker kun på ejerens klient, f.eks. hos spilleren, der spawnede proppen. | Tjek først `WasmUtils.GetOwnerContext()`, eller send ejeren en netværksbesked. |
| `this script runs as None` | Et avatarscript ramte en adgangskontrol. I det aktuelle spilbuild afviser alle disse kontroller kald fra avatarscripts. | Brug kun kald uden adgangskontrol i avatarscriptet, eller flyt logikken til en prop eller verden. |
| `File Storage API is currently not permitted.` | En verden kaldte `FileStorage`, før spilleren gav tilladelse. | Bed om tilladelse med `WorldPermissions.Request`, og vent på `OnWorldPermissionsChanged`. Se [Verdenstilladelser](world-permissions.md). |
| `only https protocol is allowed in http api` | En anmodning om en verdenstilladelse indeholdt en adresse uden HTTPS. | Brug kun adresser med `https://`. |
| `WasmVM threw a trap exception:` | En WASM-trap under oprettelse eller indlæsning af en scriptkomponent. Den virtuelle maskine markeres som gået ned og modtager ikke flere hændelser. | Læs meddelelsen. Hold `Awake`, `Start` og feltinitialiseringerne korte, og fang undtagelserne der. |
| `TrapException` | En WASM-trap under en hændelse. Kaldet overskred sit [beregningsbudget](limits.md#compute-budget), eller gæsten ramte en uhåndteret undtagelse eller ugyldig hukommelsesadgang. Den virtuelle maskine kører videre, så fejlen kan gentage sig. | Fordel krævende arbejde over flere billeder, og fang de undtagelser, du forventer. |
| `WasmInvalidHandleException` med `is stale` | Scriptet brugte et objekt, som var blevet destrueret. | Tjek `obj.IsDestroyed()`, før du bruger en gemt reference. |
| `InvalidOperationException` med `capped at 1000`, `must be a finite number`, `Uninitialized texture creation is not allowed`, `Texture dimensions are out of range` eller `Global shader properties must use an id` | En ekstra kontrol afviste argumenterne. | Hold argumenterne inden for de grænser, de [ekstra kontroller](limits.md#guards) håndhæver. |
| `NotImplementedException` | Bindingen findes, men er ikke implementeret i dette build. | Brug en anden fremgangsmåde. Se [CVR-værtsfunktioner](api/cvr-bindings.md). |
| `Purposely crashing the WasmVM.` | Scriptet kaldte `WasmUtils.CrashVM()`. | Det er forventet, hvis kaldet var tilsigtet. |
| `No WasmBehaviour Exists With Id:` | Indholdet bad om en scriptkomponent, som modulet ikke indeholder. Modulet er som regel ældre end scenen. | Byg igen, så modulet og indholdet passer sammen. |
| `Destroying the wrapper.` | Instansieringen af et objekt med scripts mislykkedes, og værten fjernede objektet. | Læs den efterfølgende undtagelse. |
| `Failed to stub unresolved import` | Modulet importerer en funktion, som værten ikke kunne udfylde med en stub. | Byg igen med den aktuelle CCK. |
| `Failed to load cached Wasm module` eller `Failed to cache Wasm module for asset` | Kun modulcachen fejlede. Modulet kompileres fra pakken i stedet. | Meddelelsen er ufarlig i sig selv. |
| `[Outbound] Dropped` | Der opstod en undtagelse, da en gruppe netværksbeskeder skulle sendes, og beskederne gik tabt. | Send mindre, og se [Netværk](networking.md). |

Nogle fejl efterlader ingen spor i loggen. Et kald fra en prop eller avatar til et API, der kun virker i verdener, har ingen virkning. En netværksbesked på over 8113 byte, eller en besked der får køen til at overskride 256 KB, kasseres uden en loglinje. En UnityEvent kalder aldrig en metode uden `[ExternallyVisible]`. I de tilfælde må du bruge validatoren og dine egne `Debug.Log`-linjer med søgbare markører.

## Til AI-assistenter

Hvis du som AI-assistent skriver ChilloutVR-scripts for nogen, skal du følge disse trin hver gang.

1. Spørg, eller find ud af, hvilken indholdstype scriptet er til (verden, prop eller avatar). Det afgør, hvilke API'er der virker.
2. Brug kun den dokumenterede API-grænseflade. Slå hvert CVR- og Unity-medlem op i det søgbare [Bindingskatalog](api/bindings-surface.mdx), under [CVR-værtsfunktioner](api/cvr-bindings.md) eller i validatoren. Undlad at opfinde API'er, overbelastninger eller hjælpefunktioner.
3. Hvis du kan nå cvr.wiki, så tjek scriptet. Kald værktøjet `validate_script` på MCP-serveren på `https://cvr.wiki/api/mcp`, eller brug `POST https://cvr.wiki/api/validate` med en `User-Agent`, der angiver klientens navn. Angiv indholdstypen i `target`. Send scripts, der henviser til hinanden, samlet i `files`. Ret hver diagnose med alvorlighedsgraden fejl, og tjek igen, indtil `success` er sand. Hvis `compiler` er `unavailable`, så fortæl brugeren, at C#-kompileringen ikke kunne kontrolleres.
4. Hvis du ikke kan nå cvr.wiki, så stop med at prøve igen. Mange sandboxe til AI giver kun adgang til en fast liste over websteder, så anmodningen fejler, før den forlader dit miljø. Giv brugeren scriptet, og bed dem indsætte det i [Scriptvalidatoren](validator.mdx) og sende dig de fejl, den viser. På claude.ai kan brugeren i stedet føje `cvr.wiki` til de tilladte domæner i indstillingerne eller tilføje `https://cvr.wiki/api/mcp` som en brugerdefineret connector.
5. Læs også advarslerne. `CVR0101`, `CVR0102` og `CVR0103` betyder, at scriptet kompilerer, men ikke virker som forventet i en bestemt indholdstype. `CVR0018` og `CVR0021` peger på en manglende `[ExternallyVisible]`.
6. Brug `summary` til at fortælle brugeren, hvilke indholdstyper scriptet virker i, og hvad der skal sættes op i Inspector (tilknytning af UnityEvent, `includedScripts` og verdenstilladelser).

Hvis brugeren siger, at scriptet kompilerer, men ikke virker i spillet, så bed om loggen.

1. Spørg, hvilken indholdstype scriptet sidder på (verden, prop eller avatar), om brugeren ejer indholdet (spawnede proppen eller uploadede verdenen), hvad brugeren forventede, og hvad der skete.
2. Brug meddelelsen nedenfor til at forklare, hvordan brugeren henter loggen.
3. Søg i loggen efter linjerne i [tabellen ovenfor](#log-lines-to-search-for), markørerne i dine egne `Debug.Log`-meddelelser og navnene på dine klasser og metoder.
4. Hvis loggen ikke viser noget, så tilføj `Debug.Log`-linjer med søgbare markører omkring den del, der fejler, kør scriptet gennem validatoren igen, og bed om en ny log.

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

Validatoren kan hverken se scenen, tilknytningerne i Inspector eller de andre spillere. En vellykket kompilering er derfor ikke nok til at fastslå, om scriptet virker. Anbefal kun API'er, du har fundet i det søgbare bindingskatalog eller i validatoren. Citér de relevante linjer fra loggen, når du svarer brugeren.

## Se også

[Scriptvalidatoren](validator.mdx) har editoren og dens API-reference, og [Fejlfinding](troubleshooting.md) grupperer almindelige fejl efter symptom. [Buildforløb](build-pipeline.md) gennemgår, hvordan CCK bygger modulet. Du finder reglerne bag loglinjerne i [Grænser](limits.md), [Tilladelser](permissions.md), [Livscyklus under kørsel](runtime-lifecycle.md) og [Netværk](networking.md). [Skriv scripts med AI](ai-assisted-authoring.md) indeholder anvisninger til AI-værktøjer.
