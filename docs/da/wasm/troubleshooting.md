---
title: Fejlfinding
description: Sådan genkender og retter du de mest almindelige fejl under build og kørsel af CVR WASM-scripts.
tags: [wasm, troubleshooting]
sourceHash: "9e8248ab9852"
---

Her kan du se, hvordan du genkender og retter de fejl, der oftest opstår, når du skriver CVR WASM-scripts. Slå op efter, hvor fejlen viser sig (under build i Unity og CCK, under kørsel i CVR eller i logikken for tilladelser, serialisering, netværk og lagring).

I [Kompileringsfejl og fejlfinding](errors-and-debugging.md) finder du alle validatorens id'er, årsagerne til C#-kompileringsfejl i ChilloutVR, og hvor du finder spillets log og hvilke linjer du skal søge efter.

## Under build

### Det første CCK-build bliver hængende ved "Installing..."

Statuslinjen bliver stående ved "Installing .NET SDK" eller "Installing WASI SDK" i mere end et par minutter ved dit første build. Første gang henter CCK .NET SDK, WASI SDK og CCK's WASM-modul til `ChilloutVR/CVRBuildTools/` i din lokale mappe til programdata, så det er normalt, at det tager lidt tid. Lad det køre færdigt første gang. Senere builds genbruger filerne fra cachen. Hvis downloadet er gået i stå, kan du slette de ufuldstændige mapper `local-dotnet/` og `wasi-sdk/` og prøve igen. Så henter `WasmBuildUtility.EnsureDotnetInstalled` dem igen.

### `error CS0103` i en underklasse af WasmBehaviour

Unitys Console viser `The name 'Foo' does not exist in the current context` for en type, du tydeligvis har importeret. WASM-publiceringen bruger `Microsoft.NET.Sdk` med CCK WASM-modulets adapterbiblioteker. Typer, der kun findes i Unitys fulde `UnityEngine`-DLL, som `UnityEngine.Application`, giver derfor fejl under dotnet publish, selv om de kan kompileres i Unity. Fjern koden, der bruger typen, eller brug en type med en binding. [API'er uden bindinger](api/not-exposed.md) viser, hvad der mangler.

### `error NETSDK1005` ved målframeworket

Når dotnet publish melder fejl om målframeworket, stemmer den installerede dotnet-version ikke overens med den version, der er fastlagt i `WasmBuildUtility.DotnetVersion` (`10.0.100-preview.5.25277.114` i den nuværende CCK). Slet mappen `local-dotnet` i `CVRBuildTools`, og lad buildet installere den præcise version igen.

### `WasmCompilationException: Failed To Compile Wasm`

CCK-buildet stopper med denne undtagelse og en eller flere `error`-linjer lige ovenover, typisk med `error CS*`. Undtagelsesteksten viser også afslutningskoden fra `dotnet publish` og gentager alle linjer fra outputtet undtagen advarsler. Dit script har kompileringsfejl på WASM-siden. Rul op til fejllinjerne i Unitys Console, og ret dem. Typiske årsager er et API uden en binding (se ovenfor), en generisk metode, der ikke kan opløses uden refleksion med `IlcDisableReflection=true`, eller `async void`-metoder, hvor en `Task` lever videre efter `Update` eller en hændelsesmetode.

### ILC melder fejl om refleksion

Advarslerne `IL2026`, `IL3050` eller `IL3002` om "Using dynamic code" bliver behandlet som fejl. Noget i din kode kræver refleksion under kørsel, og standardprojektfilen csproj har `<IlcDisableReflection>true</IlcDisableReflection>`. Fjern helst refleksionen, da Unity-bindingerne næsten aldrig kræver den. Du kan også sætte `CCKWasmProjectDescriptor.enableReflection = true`, men det gør modulet betydeligt større.

## Under kørsel: fejl i CVR-loggen

Når en binding sender en undtagelse videre til dit script, skriver værten også `<import> threw <Type>, dispatching to the wasm module to handle.` i loggen. Der kan du se importens navn, f.eks. `Transform_set_position_1`.

### `WasmAccessDeniedException: X requires Self scope, the target object is ExternalContent.`

Du har forsøgt at skrive til et objekt uden for dit indholds rodobjekt, f.eks. en anden spillers avatar eller et objekt i verdenen fra et prop-script. Du kan læse fra eksterne objekter, men for at skrive skal du have en reference til et underobjekt af dit eget rodobjekt. Hvis målets adgangsområde er `None`, er objektet en del af et prefab-asset. Brug en instans i scenen.

### `WasmAccessDeniedException: X requires Self owner context, this script runs as Other.`

Kaldet virker kun på den klient, der ejer indholdet. For en prop er det den spiller, der spawnede den. Det gælder f.eks. `Prop.Destroy`. Kontrollér `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` før kaldet, eller send en netværksbesked til ejeren, og lad ejerens klient foretage kaldet.

### Alle Unity-kald i et avatarscript kaster en undtagelse

Et avatarscript kaster `WasmAccessDeniedException` med teksten "this script runs as None", selv ved læsemetoder som `transform.position`. Det samme script virker i CCK's testtilstand og i props. Klienten giver avatarers rodobjekter både objektkonteksten og ejerkonteksten `None`. Ingen adgangsmaske accepterer `None` (se [Tilladelser og adgangskontrol](permissions.md#layer-2-the-script-context)). Det kan du ikke afhjælpe i scriptet med det nuværende klientbuild. Begræns avatarens logik til kald uden adgangskontrol, eller flyt den til en prop eller en verden.

### Scriptet gør ingenting og skriver intet i loggen

Et kald har ingen synlig effekt, og loggen er tom. Tabellen viser de typiske årsager.

| Årsag | Hvad du kan kontrollere |
| --- | --- |
| Funktionen virker kun i verdener, og scriptet kører i en prop eller avatar. Proplinkeren mangler funktionen, så en tom stub udfylder importen. | Se [Bindingskataloget](api/bindings-surface.mdx) og [Arkitektur](architecture.md#what-only-the-world-linker-has). |
| Funktionen har ingen binding i denne klient. | Find typens bindingsklasse i spillet, f.eks. `WasmScripting.Bindings.UnityEngine.TransformLinks`, eller se i CVR's bindingsklasser som `PlayerBindings`. |
| Kun nogle af metodens overbelastninger har bindinger til props og avatarer, og du har kaldt en anden. Ingen medlemmer har den opdeling i det nuværende klientbuild, så det er kun relevant, hvis den kommer i et senere build. | Statusmærket for medlemmet i [typereferencen](api/types/) viser, hvilken overbelastning der virker. |
| CCK-modulet erklærer API'et, mens spillet mangler en binding til det (`CVR.CVRClone`). | Se [API'er uden bindinger](api/not-exposed.md#in-the-module-but-not-callable). |
| Et kald til en stub returnerede et objekt. Stubben returnerer referencen `0`, som ikke er null. Din nullkontrol slipper den derfor igennem, og næste kald giver fejl eller rammer et andet objekt. | Kontrollér indholdstypen inden kaldet. En kontrol af returværdien fanger ikke fejlen. |
| Navnet på en hændelsesmetode stemmer ikke helt overens med `UnityEvents` eller `GameEvents`. | Brug `OnWorldPermissionsChanged` frem for `OnPermissionsResult`. |
| Et kald til en fast UnityEvent-lytter er ikke lagt om. | Kontrollér, at målet er en underklasse af `WasmBehaviour`, og byg igen. |
| En ekstra kontrol har begrænset værdien. For eksempel udelader `Light.cullingMask` lag 13 til 15, og der er en grænse for skyggeafstanden. | Se [Grænser](limits.md#guards). |

Sammenlign dine hændelsesnavne med enumtyperne `WasmScripting.Enums.UnityEvents` og `GameEvents` og dine kald med bindingslisterne. Brug `#if CVR_SCRIPTING_CONTEXT_WORLD` omkring kode, der kun skal køre i verdener.

### `TrapException` i loggen

Enten overskred kaldet sit beregningsbudget, eller gæsten udløste en WASM-trap ved at tilgå hukommelse uden for dens grænser, nå en unreachable-instruktion eller kaste en ubehandlet undtagelse. Tidspunktet afgør, hvad der sker bagefter. En WASM-trap under indlæsning eller oprettelse af en scriptkomponent markerer VM'en som gået ned, så den ikke kører flere hændelser. Sker det i en senere hændelse, skriver værten fejlen i loggen, og VM'en fortsætter. En budgetoverskridelse i `Update` kan derfor gentage sig for hvert billede.

Fordel tungt arbejde over flere billeder, undgå lange løkker over spillere eller objekter i scenen, og fang forventede undtagelser i dine hændelsesmetoder. Props og avatarer har højst 50 ms pr. kald og 50 ms beregningstid pr. sekund. Verdener har 200 ms pr. kald og 200 ms pr. sekund (se [Grænser](limits.md#compute-budget)).

### `InvalidOperationException` fra et tekstur-, shader- eller fysikkald

En ekstra kontrol afviste argumenterne. Kontrollerne afviser teksturer over 16384 pixels eller 1 GiB, teksturer uden initialisering, globale shaderegenskaber uden præfikset `_CCK`, `_AudioTexture` eller `_Udon`, tyngdekraft over 1000 og værdier, der ikke er endelige. Hold dig inden for værdierne på siden [Grænser](limits.md#guards).

### `OnWorldPermissionsChanged` bliver aldrig kaldt

Brugeren slår en tilladelse til eller fra i CVR's brugerflade, uden at dit script reagerer. Enten stemmer metodenavnet ikke helt overens med enumtypen, eller også er metoden statisk eller har parametre. Metoden må gerne være privat, fordi scanningen bruger `BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic`, men hændelsen kræver en metode uden parametre. Kontrollér, at signaturen er præcis `void OnWorldPermissionsChanged()`.

## Under kørsel: adfærdsændringer uden fejl efter et nyt build

### Et offentligt felt nulstilles efter et nyt build

En værdi, du har angivet i Unitys Inspector, går tilbage til standardværdien efter et CCK-build. Feltet er `public`, men har en type uden understøttelse, eller også mangler klassen, der indeholder feltet, `[WasmSerialized]`. Skift til en understøttet type (se [Serialisering](serialization.md)), eller tilføj `[WasmSerialized]` til klassen, hvis typen er din egen.

### Et privat felt nulstilles ved hver indlæsning

En privat tæller eller cache, som skal bevare sin værdi, når scriptet indlæses igen, starter forfra ved 0. Private felter bliver som standard ikke serialiseret. Tilføj `[WasmSerialized]` til feltet.

### Et offentligt felt beholder uventet sin værdi

En værdi for brugerfladens tilstand eller en tæller til fejlfinding bliver ved med at have samme værdi, fordi offentlige felter serialiseres som standard. Tilføj `[NonWasmSerialized]` til feltet.

## Netværk

### `Networking.SendMessage` fejler uden en fejlmelding

Du kalder `Networking.SendMessage(...)`, men ingen af de andre klienter modtager beskeden. Datapakken kan være over 8113 byte, eller køen over 256 KB. I begge tilfælde returnerer `Networking.WillMessageBeDropped(size)` true. Budgettet for kortvarig spidsbelastning kan være opbrugt. Det kan du se med `Networking.NetworkCloggedPercentage()`. Send mindre, så længe procenten er høj. Alle id'er i `playerIds` kan tilhøre spillere, der har forladt instansen, eller kun dig selv. Hvis du regner med selv at modtage en besked, du sender til alle, skal du angive `loopback: true`.

Afhængigt af årsagen kan du dele datapakken op, sende sjældnere eller opdatere spillerlisten. Se alle regler for, hvornår beskeder kasseres, under [Netværk](networking.md).

### Hændelsesmetoder kører på den forkerte klient

Logik, som du kun ville køre på én klient, kører på alle klienter eller slet ingen. Alle klienter kører samme script, så din kode afgør, hvilken spiller der styrer tilstanden. Med betingelsen `Networking.GetInstanceOwner() == LocalPlayer.PlayerObject` kører logikken slet ikke. I det nuværende klientbuild er `GetInstanceOwner()` en pladsholder uden en rigtig spiller som returværdi, så sammenligningen er falsk på alle klienter.

Vælg selv den styrende spiller. Hver klient vælger spilleren med det laveste netværks-id fra `Player.GetAllPlayers()`, så alle når frem til den samme spiller. Afslut metoden med det samme, medmindre den valgte spiller er `LocalPlayer.PlayerObject`. Ved modtagelse skal du kun acceptere tilstand fra den spiller. [Netværk](networking.md#authority-patterns) viser hjælpemetoden og håndteringen af spillere, der kommer og går. I en prop kan du bruge betingelsen `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`, så den spiller, der spawnede proppen, har styringen.

## Fillager

### Kald til `FileStorage` kaster en undtagelse eller gør ingenting

I en prop eller avatar er funktionerne tomme stubbe, så de har ingen effekt og kaster ingen undtagelse. I en verden kaster de en undtagelse med teksten "File Storage API is currently not permitted.", indtil brugeren giver tilladelsen `FileStorageApiAllowed`.

Flyt arbejdet med fillageret fra avatar- eller prop-scriptet til et verdensscript, og lad det afgøre, hvilken klient der skal gemme. I verdensscriptet skal du kalde `WorldPermissions.Request(...)` én gang i `Start` og kun kalde `FileStorage`, når `CurrentPermissions.FileStorageApiAllowed` er sand.

### Første gang du gemmer, får du `ArgumentNullException`

Brugeren har givet tilladelse til fillageret, men et forsøg på at skrive til en fil, der endnu ikke findes, kaster `ArgumentNullException`. Det samme sker med `ReadFile`, `GetFileSize` og `DeleteFile`, når filnavnet ikke findes. I det nuværende klientbuild giver et opslag på et navn uden en tilhørende fil et tomt resultat, medmindre brugeren også har givet tilladelsen `FileStorageReadRawFiles`. Anmod om `FileStorageReadRawFiles = true` sammen med `FileStorageApiAllowed`, og kontrollér `FileExists`, før du læser. Fejlen viser sig ikke i CCK's testtilstand i editoren, fordi CCK 4.0.3-Preview.2-WASM har nyere kode til fillageret end klientbuildet. Se alle forskellene under [Fillager](file-storage.md#differences-in-the-current-game-build).

### Kvoten er overskredet

Skrivekald begynder at fejle, når verdenen nærmer sig sin kvote. Enten ville skrivningen bringe det samlede antal byte i verdensmappen `LocalStorage` over `FileStorageStorageLimit`, eller også har verdenen allerede 1000 filer. Slet filer, før du skriver, eller anmod om en højere kvote ved at kalde `WorldPermissions.Request` igen med en større værdi for `FileStorageStorageLimit`.

## Omlægning af Unity-hændelser

### Et kald til en fast hændelseslytter når ikke scriptet

Knappen i Unity udløser hændelsen, men metoden kører ikke i WASM. Tabellen viser de typiske årsager og deres løsninger.

| Årsag | Løsning |
| --- | --- |
| Kaldet til den faste hændelseslytter peger stadig på typen `WasmBehaviour`. Kontrollér Inspector efter build. Målet skal være `WasmRuntimeBehaviour`. | Byg igen gennem CCK for at gentage omlægningen. |
| Metoden i scriptet er ikke `public`. Koden, der lægger kaldet om, regner med offentlige metoder. | Gør metoden offentlig. |
| Metoden har flere parametre. Omlægningen virker kun for metoder med én parameter eller uden parametre. | Pak argumenterne i en struct, og send den som ét argument i form af en streng eller en række byte. |

## Sådan beder du om hjælp

Når du rapporterer en fejl, skal du angive versionerne af CCK og Unity, hvilke indstillinger du brugte i `CCKWasmProjectDescriptor`, og den nøjagtige fejllinje fra Unitys Console ved buildfejl eller `Player.log` ved kørselsfejl. [Kompileringsfejl og fejlfinding](errors-and-debugging.md#where-the-log-is) viser, hvor du finder loggen. Vedlæg gerne et lille script, der viser fejlen, helst som en diff mod et af [eksemplerne](/wasm/examples/).

## Se også

[Tilladelser og adgangskontrol](permissions.md) gennemgår de to linkere og deres adgangskontrol. [Verdenstilladelser](world-permissions.md) forklarer, hvordan et script anmoder om tilladelser, og hvordan brugeren giver dem. [Omlægning af Unity-hændelser](unity-events-rewiring.md) viser, hvordan CCK lægger kald til faste hændelseslyttere om.
