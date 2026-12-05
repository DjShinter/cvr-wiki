---
title: Kompileringsfel och felsökning
description: Så hittar du orsaken till fel i ChilloutVR:s WASM-skript med hjälp av validerarens felkoder, byggfel i Unity och rader i spelloggen.
tags: [wasm, troubleshooting, validator, debugging, ai]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "bd832f3ae8cf"
---

Ett WASM-skript kan fallera i tre skeden. Valideraren på cvr.wiki visar C#-kompilatorns diagnoskoder (`CS` och `WASM`) och ChilloutVR:s egna koder (`CVR`). Unity Console visar vad som gick fel när CCK byggde modulen, och spelets `Player.log` visar vad som händer vid körtid. Åtgärda alla fel i valideraren först och leta sedan efter byggfel i Unity Console. Om skriptet kompileras men ändå inte fungerar, spara `Player.log` innan du startar om spelet.

## Var felen uppstår

Skriptet kontrolleras i tre skeden på vägen in i spelet. Varje skede rapporterar problem på sitt eget ställe.

| Skede | Var du ser det | Koder eller markörer | Vad som fångas upp |
| --- | --- | --- | --- |
| 1. Validering | [Skriptvalideraren](validator.mdx), `POST https://cvr.wiki/api/validate` eller MCP-verktyget `validate_script` | `CS####`, `WASM####` (källa `roslyn`) och `CVR####` (källa `cvr`) | C#-fel från en faktisk kompilering mot CCK:s WASM-modul 0.0.86 och dess kodgenerator, samt brott mot ChilloutVR:s regler. Exempel är API:er utan bindning, anrop i props och avatarer som bara fungerar i världar, komponenter som tas bort och deklarationer som saknar `partial` eller `[ExternallyVisible]`. |
| 2. CCK-bygge i Unity | Unity Console, följd av dialogrutan ”Script Compilation Failed” | `error CS`, `error NETSDK`, `error WASM`, `WasmCompilationException` | Samma kompileringsfel för alla skript som bygget samlar in, plus problem med att hämta eller installera verktygskedjan. |
| 3. Körtid i spelet | `Player.log` i spelets datamapp | `WasmAccessDeniedException`, `TrapException`, `No WasmModuleAsset found` med flera | Åtkomstkontroller, överskriden beräkningsbudget, skyddskontroller, saknade moduler, världsbehörigheter, nätverksfel och dina egna loggmeddelanden från `Debug.Log`. |

Gå igenom skedena i ordning. Skript som får fel i valideraren ger också fel i CCK-bygget. Ett skript som går att bygga kan ändå vara verkningslöst i spelet. När de två första skedena går igenom är spelloggen det enda stället att leta på.

## ChilloutVR:s kontroller (CVR-koder)

Valideraren rapporterar de här koderna med `source: "cvr"`. Varje kod har en fast betydelse. I automatiskt läge gäller den första allvarlighetsgraden i tabellen. Om du väljer en innehållstyp (`world`, `prop` eller `avatar`) gäller den andra graden för kontrollerna av innehållstyp (`CVR0101` till `CVR0104`).

| Kod | Allvarlighetsgrad | Betydelse | Åtgärd |
| --- | --- | --- | --- |
| `CVR0001` | Fel | En matchande klammer eller parentes saknas för `{` `(` `[`, eller så har en sträng, interpolerad sträng, teckenliteral eller blockkommentar inte avslutats. | Sätt dit det avslutande tecken som meddelandet pekar ut. Ofta försvinner senare fel på köpet. |
| `CVR0002` | Fel | Ett `using`-direktiv för en namnrymd som saknas i sandlådan, till exempel `System.IO`, `System.Net` eller `System.Runtime.InteropServices`. | Ta bort `using` och koden som behöver direktivet. Se [API:er som saknas](api/not-exposed.md) för alternativ. |
| `CVR0003` | Fel | En typ som saknas i sandlådan, till exempel `UnityEngine.Application` eller `System.IO.File`. | Välj ett alternativ som har en bindning, till exempel `FileStorage` i en värld i stället för `File`. |
| `CVR0004` | Fel | `[DllImport]`. Modulen kan inte ladda inbyggda bibliotek. | Ta bort attributet. Modulen kan inte anropa inbyggd kod direkt. |
| `CVR0005` | Varning | Reflektion via `Activator.CreateInstance`, `Type.GetType`, `.GetMethod(`, `Reflection.Emit` eller `dynamic`. Standardbygget sätter `IlcDisableReflection`. | Använd `switch` eller en tabell med delegater. Du kan också slå på `enableReflection` på `CCKWasmProjectDescriptor`, vilket ger en större modul. |
| `CVR0006` | Fel | En klass ärver från `MonoBehaviour`. | Ärv från `WasmScripting.WasmBehaviour` i stället. |
| `CVR0007` | Varning | Ingen klass i filen ärver från `WasmBehaviour`, så bygget hittar inget skript att köra där. | Om filen bara innehåller hjälpkod är det som det ska. Låt annars skriptklassen ärva från `WasmBehaviour`. |
| `CVR0008` | Varning | En `WasmBehaviour`-klass eller en typ med `[WasmSerialized]` saknar `partial`. | Deklarera den med `public partial class`. För `WasmBehaviour` avbryts kompileringen också med `CS0260`. |
| `CVR0009` | Varning | WASM utlöser aldrig den här Unity-händelsen, till exempel `OnGUI` eller `OnApplicationQuit`. Den finns som en tom stubb på `WasmBehaviour`. | Flytta logiken till en händelse som faktiskt utlöses. Se [Händelser](events.md). |
| `CVR0010` | Info | Listar de Unity-händelser som skriptet implementerar. | Kontrollera att alla händelser du räknar med finns med. Felstavade namn dyker inte upp i listan. |
| `CVR0011` | Info | Listar de spelhändelser som skriptet implementerar. | Samma som för `CVR0010`. |
| `CVR0012` | Fel | Ett anrop till en medlem i en CVR-API-typ som CCK:s stubbar saknar. Meddelandet visar vilka metoder som finns och vilken som ligger närmast. | Använd en av metoderna i listan. Hitta inte på egna hjälpfunktioner. |
| `CVR0013` | Varning | Spelets bindningskod gör inte den här medlemmen i en bunden Unity-typ tillgänglig. Meddelandet visar närmaste träff. | Rätta stavningen eller välj en medlem med bindning i [Bindningsöversikten](api/bindings-surface.mdx). |
| `CVR0014` | Varning | En lokal variabel har en typ som saknar bindning och varken finns i CCK eller deklareras i skriptet. | Lägg till det `using`-direktiv som saknas eller kontrollera typen med alla dina skript tillsammans (se `CS0246` nedan). |
| `CVR0015` | Varning | Samma problem för ett fält. | Samma som för `CVR0014`. |
| `CVR0016` | Info | Ett privat fält utan `[WasmSerialized]`. Fältet bevaras inte vid serialisering. | Lägg till `[WasmSerialized]` om värdet ska bevaras. Annars kan du bortse från meddelandet. Se [Serialisering](serialization.md). |
| `CVR0017` | Varning | En gränssnittstyp utan egen bindningskod, till exempel `UnityEngine.UI.Button` eller `TMP_InputField`. | Koppla gränssnittet till skriptet med beständiga UnityEvent-anrop i Inspector. Undvik att anropa gränssnittets metoder från skriptet. |
| `CVR0018` | Info | En publik, icke-statisk `void`-metod med högst ett argument. Metoden är ingen händelsemetod. Om ett UnityEvent anropar metoden behöver den `[ExternallyVisible]`. | Lägg till `[ExternallyVisible]` på varje metod som anropas av en knapp, ett växlingsreglage eller en `CVRInteractable`. |
| `CVR0019` | Varning | `[ExternallyVisible]` sitter på en metod som inte är publik. | Gör metoden `public`. |
| `CVR0020` | Varning | `[ExternallyVisible]` sitter på en metod med fler än ett argument. Beständiga anrop skickar noll eller ett argument. | Låt metoden ta ett argument av typen `int`, `float`, `string`, `bool` eller `Object`. |
| `CVR0021` | Varning | En metod som anges i `TriggerScriptEvent("Name")` eller `SendCustomEvent("Name")` saknar `[ExternallyVisible]`, så anropet hittar den inte via namnet. | Lägg till `[ExternallyVisible]`. |
| `CVR0101` | Varning, fel | En prop eller avatar använder ett API som bara fungerar i världar. Skriptet läses in, men anropet gör ingenting och ger standardvärden. | Omslut anropet med `#if CVR_SCRIPTING_CONTEXT_WORLD` eller flytta logiken till en värld. |
| `CVR0102` | Varning, fel | Komponenten tas bort från den här innehållstypen, så `GetComponent` hittar den aldrig. | Välj en komponent från listan över tillåtna komponenter för innehållstypen. |
| `CVR0103` | Info, fel | Ett API kastar ett undantag i den här innehållstypen. I det aktuella spelbygget gäller det alla medlemmar med åtkomstkontroll i avatarskript. | Undvik anropet i den innehållstypen. Se [Behörigheter](permissions.md). |
| `CVR0104` | Info, varning | Komponenten finns bara kvar på din egen avatar. | Räkna med att den saknas på andra spelares kopior. |
| `CVR0105` | Info, varning | Bara vissa överlagringar av medlemmen har bindningar för props och avatarer. Det finns inga sådana medlemmar i det aktuella spelbygget, så du bör inte få det här meddelandet. | Använd den överlagring som typreferensen anger eller flytta anropet till ett världsskript. |

Svaret får värdet false i `success` så fort någon av källorna rapporterar en diagnos med allvarlighetsgraden fel. CVR-kontrollerna läser en fil i taget. En typ som deklareras i ett annat av dina skript kan därför ge `CVR0014` eller `CVR0015` om du inte skickar alla filer tillsammans i `files`.

## Kompileringsfel i C#

Diagnoserna från `roslyn` kommer från en kompilering med CCK:s WASM-modul. Det är alltså samma fel som Unity visar när CCK bygger skripten. Här är de fel som skapare oftast stöter på, med faktiska meddelanden från valideraren och orsaken till varje fel i ChilloutVR.

| Kod | Meddelande (förkortat) | Orsak i ChilloutVR | Åtgärd |
| --- | --- | --- | --- |
| `CS0260` | Missing partial modifier on declaration of type 'Hello'; another partial declaration of this type exists | CCK:s kodgenerator lägger till en andra `partial`-deklaration för varje `WasmBehaviour` som sköter serialisering och förmedlar händelser. | Skriv `public partial class Hello : WasmBehaviour`. |
| `CS1061` | 'Transform' does not contain a definition for 'positon' | Ett stavfel eller en medlem som saknas i adapterassemblyna. Visas tillsammans med `CVR0013` och ett förslag. | Använd den föreslagna medlemmen eller slå upp typen i [Bindningsöversikten](api/bindings-surface.mdx). |
| `CS0117` | 'Networking' does not contain a definition for 'SendMesage' | En statisk medlem som CVR:s API-typ saknar. Visas tillsammans med `CVR0012`, som listar vilka metoder som finns. | Välj en av metoderna i listan. |
| `CS0246` | The type or namespace name 'DoorController' could not be found | Ett `using`-direktiv saknas, eller så deklareras typen i ett annat skript som inte ingick i kompileringen. | Lägg till `using`-direktivet. Skicka alla skript i `files` när du använder valideraren. I Unity ska det andra skriptet ligga på en `WasmBehaviour` i hierarkin eller finnas med i `includedScripts` på `CCKWasmProjectDescriptor`. Hjälpklasser som inte är skriptkomponenter måste finnas med där. |
| `CS0103` | The name 'Application' does not exist in the current context | En variabel har inte deklarerats eller så saknas en Unity-typ i adaptern. Unity-redigerarens egen kompilering godtar typen, men WASM-kompileringen gör det inte. För typer som saknas i sandlådan visas också `CVR0003`. | Deklarera variabeln eller byt till en typ med bindning. |
| `CS0029` | Cannot implicitly convert type 'string' to 'int' | Ett typfel, ofta för att du har gissat vilken typ en CVR-metod returnerar. | Kontrollera signaturen i [CVR:s värdfunktioner](api/cvr-bindings.md) och konvertera värdet uttryckligen. |
| `CS0115` | 'Hello.Update()': no suitable method found to override | Unity-händelser på `WasmBehaviour` hittas via namnet. De åsidosätts inte. | Ta bort `override` och skriv `void Update()`. |
| `CS7036` | There is no argument given that corresponds to the required parameter 'id' of 'MonoBehaviour.MonoBehaviour(long)' | Klassen ärver från `MonoBehaviour`, vars adapter saknar en parameterlös konstruktor. Visas tillsammans med `CVR0006`. Felet uppstår också om den enda konstruktorn på en typ med `[WasmSerialized]` tar parametrar, eftersom den genererade koden anropar `new T()`. | Ärv från `WasmBehaviour` eller lägg till en publik, parameterlös konstruktor i typen som ska serialiseras. |
| `CS0122` | 'Data.Data()' is inaccessible due to its protection level | En typ med `[WasmSerialized]` har en privat, parameterlös konstruktor. Visas tillsammans med `WASM0001`. | Gör konstruktorn publik. |
| `WASM0001` | Class 'Hello' must have an accessible parameterless constructor | CCK:s kodgenerator rapporterar felet för en `WasmBehaviour` eller en typ med `[WasmSerialized]` vars parameterlösa konstruktor inte är tillgänglig. Spelet skapar skriptinstanser med `new T()`. | Ta bort konstruktorn eller gör den publik. Lägg initieringen i `Awake` eller `Start` i stället för i konstruktorn. |

Varningar som `CS0169` (ett fält används aldrig) stoppar inte bygget. `WASM0001` är den enda diagnoskod som kodgeneratorn i CCK:s WASM-modul 0.0.86 definierar.

## Byggfel i Unity [#build-errors-in-unity]

När du bygger eller laddar upp innehåll samlar CCK in skripten, installerar verktygskedjan vid behov och kör `dotnet publish`. [Byggprocessen](build-pipeline.md) beskriver stegen och det genererade projektet. Här ser du vad som visas när något går fel.

Förloppsindikatorn visar vilket steg som pågår. ”Installing .NET SDK”, ”Installing WASI SDK” och ”Installing CCK Wasm Module” innebär att CCK hämtar verktygen en gång och lägger dem i `ChilloutVR/CVRBuildTools/` under mappen för lokala programdata. ”Compiling Wasm” med ”Compiling Scripts” visas under själva kompileringen. ”Importing Compiled Wasm Module” betyder att kompileringen är klar.

`WasmBuildUtility` i `Assembly-CSharp-Editor.dll` läser kompilatorns utdata rad för rad, från både standardutdata och standardfel. En rad som innehåller `: warning ` loggas som en varning. En rad som innehåller `: error ` loggas som ett fel oavsett kod. Det gäller både `error CS`, `error NETSDK` och kodgeneratorns `error WASM0001`. Bygget avbryts om någon rad innehåller ett fel eller om `dotnet publish` ger en annan avslutskod än 0. Då kastas `WasmCompilationException` med avslutskoden och alla rader som inte är varningar. Därefter visas dialogrutan ”Script Compilation Failed” med texten ”Check logs for more info.” Läs de röda raderna och undantagstexten för att hitta orsaken.

```text
<project>/Assets/Scripts/Door.cs(12,19): error CS1061: 'Transform' does not contain a definition for 'positon' and no accessible extension method 'positon' accepting a first argument of type 'Transform' could be found [<project>/Library/CCKWasmBuilds/<id>/WasmModule.csproj]
WasmCompilationException: Failed To Compile Wasm. dotnet publish exited with code <code>.
<every output line that is not a warning>
```

Slå upp koden i tabellerna ovan eller klistra in skriptet i valideraren. Där ser du samma fel med rad- och kolumnnummer.

Utdata som varken är varningar eller fel visas i konsolen först när du slår på ”Verbose Wasm Build” på fliken Settings i CCK:s kontrollpanel. Om bygget misslyckas finns de raderna med i undantagstexten. Om kompileringen lyckas men `Assets/WasmModule.wasm` ändå saknas eller inte går att importera, avbryts bygget med ett `FileNotFoundException` som anger filens namn.

Före CCK 4.0.3-Preview.2-WASM räknade CCK bara rader med `error CS` och `error NETSDK` som fel och ignorerade avslutskoden. Vid `WASM0001` fortsatte bygget med den `Assets/WasmModule.wasm` som redan fanns. Innehåll byggt med en äldre CCK-version kan därför ha en föråldrad modul eller sakna modul helt. Bygg om med aktuell CCK om en skriptändring saknar effekt i spelet eller om spelet loggar `No WasmModuleAsset found`.

Nedladdningsproblem visas som `Failed to install .NET SDK 10.0.100-preview.5.25277.114`, `Failed to install WASI SDK 25.0` eller `Failed to install latest CCK Wasm Module`, följt av undantaget (oftast ett nätverksfel från nedladdningen) och samma dialogruta. Kontrollera att redigeraren når `dot.net`, `github.com` och `files.chilloutvr.net` och bygg sedan igen. CCK kontrollerar avslutskoden från både .NET-installationsskriptet och `tar`-anropet som packar upp WASI SDK. Om något av dem misslyckas kastas ett undantag med kommandot, avslutskoden och dess utdata. Om installationen lämnar kvar en trasig mapp, ta bort `local-dotnet` i `CVRBuildTools` och bygg igen. Gör likadant med `wasi-sdk` eller `CCKWasmModule` om det är någon av dem som är trasig. CCK installerar verktygskedjan bara i Unity-redigeraren på Windows och Linux. Om det första bygget hänger sig eller du får `NETSDK1005`, se [avsnittet om byggfel i Felsökning](troubleshooting.md#build-time).

Under bygget loggar CCK också en rad med `[RewireUnityEvents]` för varje beständigt UnityEvent-anrop som riktar sig till ett skript, till exempel `Door.Open() -> TriggerScriptEvent`. Om en knapp inte gör något, leta upp målet för anropet här. En rad som slutar med `-> no-op (disabled)` eller en varning med `Unhandled argument mode` förklarar vad som hände. [Omkoppling av Unity-händelser](unity-events-rewiring.md) beskriver hur kopplingen ändras.

I CCK:s testläge körs modulen i redigeraren och meddelanden från `Debug.Log` visas i Unity Console. Det räcker för en snabb kontroll. Prova också i spelet, där ägarskap och åtkomstkontroller fungerar annorlunda, särskilt för avatarskript. Se [Behörigheter](permissions.md) för detaljer.

## Felsökning vid körtid i spelet

När innehållet väl finns i spelet hamnar allt som värden och ditt skript rapporterar i Unitys spellogg. [Spelloggar](/logs/) beskriver loggen i stort. Här ser du vad WASM-skript lämnar efter sig i den.

### Var loggen finns [#where-the-log-is]

Det aktuella spelbygget skriver `Player.log` i Unitys mapp för beständiga data. För ChilloutVR är det mappen `ChilloutVR\ChilloutVR` under `AppData\LocalLow`. Spelets egna felmeddelanden anger sökvägen som `AppData\LocalLow\ChilloutVR\ChilloutVR\player.log`.

| System | Mapp |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux med Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` i Steam-biblioteket där spelet är installerat |

Unity börjar skriva en ny `Player.log` varje gång du startar spelet och döper om den förra till `Player-prev.log`. Spara därför loggen innan du startar om. Om du redan har startat om en gång finns spelsessionen där felet uppstod i `Player-prev.log`. Efter den andra omstarten är den borta.

### Så öppnar du loggmappen

Öppna Settings från huvudmenyn, välj kategorin Support och tryck på ”Open Logs Folder”. På Windows öppnas Utforskaren med `Player.log` markerad. Under Proton startar knappen Wines egen Utforskare, som kanske inte öppnar skrivbordets filhanterare. Gå i så fall direkt till mappen ovan.

### Så ser loggen ut

Rader från spelets egen loggning har en tidsstämpel och namnet på metoden som skrev raden, till exempel `2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.` Rader från Unitys `Debug`-klass saknar tidsstämpel och följs ofta av några rader med stackspår.

`Debug.Log`, `Debug.LogWarning` och `Debug.LogError` har bindningar i alla innehållstyper och skickar vidare din text oförändrad till Unitys `Debug.Log`, `LogWarning` och `LogError`. Börja varje meddelande med en tagg som du kan söka på, till exempel `[Door]`, så att du ser vilket skript som skrev raden. Logga också de värden som skriptet använder (ägarkontext, spelar-ID:n och resultatet från `WorldPermissions.CurrentPermissions`). Då ser du vilka värden skriptet arbetade med när det kom dit.

Om en bindning kastar ett undantag loggar värden `<import> threw <ExceptionType>, dispatching to the wasm module to handle.` med hela undantaget. Sedan skickar värden undantaget till ditt skript, där du kan fånga det. Importnamnet, till exempel `FileStorage_fn_FileExists_1`, visar vilket API som gav fel. Om skriptet inte fångar undantaget skrivs meddelandet oftast ut igen direkt efteråt, med en hexadecimal adress först.

### Loggrader att söka efter [#log-lines-to-search-for]

| Sök efter | Betydelse | Åtgärd |
| --- | --- | --- |
| `Scene loaded, setting up Wasm scripting for all objects.` | Världens modul håller på att initieras. | Om raden saknas i en värld med skript har världen ingen `WasmVMAnchor`. Bygg om världen. |
| `Registering wasm for` | En prop eller avatar med modul håller på att initieras. | Om raden saknas laddades propen eller avataren upp utan modul. |
| `No WasmModuleAsset found on` | Innehållet har en `WasmVMAnchor` men ingen modul. Inget av dess skript körs. | Bygg om med aktuell CCK och åtgärda alla fel som rapporteras (se ovan). |
| `World processing was done late, WASM will not be available for this world.` | Värden hoppade över WASM-initieringen för hela världen. | Anslut till världen igen. Felet ligger utanför skriptet. |
| `requires Self scope, the target object is ExternalContent` | `WasmAccessDeniedException` betyder här att skriptet skrev till ett objekt utanför den egna innehållsroten. | Ändra bara objekt under den egna roten. Se [Behörigheter](permissions.md). |
| `requires Self owner context, this script runs as Other` | Anropet fungerar bara på ägarens klient, till exempel hos spelaren som spawnade propen. | Kontrollera först `WasmUtils.GetOwnerContext()` eller skicka ett nätverksmeddelande till ägaren. |
| `this script runs as None` | Ett avatarskript kom till en åtkomstkontroll. Alla sådana kontroller misslyckas i det aktuella spelbygget. | Använd bara anrop utan åtkomstkontroll i avatarskriptet eller flytta logiken till en prop eller värld. |
| `File Storage API is currently not permitted.` | En värld anropade `FileStorage` innan användaren godkände det. | Begär behörighet med `WorldPermissions.Request` och vänta på `OnWorldPermissionsChanged`. Se [Världsbehörigheter](world-permissions.md). |
| `only https protocol is allowed in http api` | En begäran om världsbehörighet innehöll en adress som inte använder HTTPS. | Använd bara adresser som börjar med `https://`. |
| `WasmVM threw a trap exception:` | En WASM-trap utlöstes när värden skapade eller läste in en skriptkomponent. Den virtuella maskinen markeras som kraschad och tar inte emot fler händelser. | Läs meddelandet. Håll `Awake`, `Start` och fältinitieringen korta och fånga undantag där. |
| `TrapException` | En WASM-trap utlöstes under en händelse. Anropet överskred sin [beräkningsbudget](limits.md#compute-budget) eller så råkade modulen ut för ett ohanterat undantag eller en ogiltig minnesåtkomst. Den virtuella maskinen kör vidare, så felet kan återkomma. | Fördela tungt arbete över flera bildrutor och fånga de undantag du räknar med. |
| `WasmInvalidHandleException` med `is stale` | Skriptet använde ett objekt som har förstörts. | Kontrollera `obj.IsDestroyed()` innan du använder en sparad referens. |
| `InvalidOperationException` med `capped at 1000`, `must be a finite number`, `Uninitialized texture creation is not allowed`, `Texture dimensions are out of range` eller `Global shader properties must use an id` | En skyddskontroll underkände argumenten. | Håll dig inom [skyddskontrollernas gränser](limits.md#guards). |
| `NotImplementedException` | Bindningen finns men är inte implementerad i det här bygget. | Lös uppgiften på ett annat sätt. Se [CVR:s värdfunktioner](api/cvr-bindings.md). |
| `Purposely crashing the WasmVM.` | Skriptet anropade `WasmUtils.CrashVM()`. | Det är väntat om du avsiktligt ville krascha den virtuella maskinen. |
| `No WasmBehaviour Exists With Id:` | Innehållet frågade efter en skriptkomponent som saknas i modulen, oftast för att modulen är äldre än scenen. | Bygg om så att modulen och innehållet stämmer överens. |
| `Destroying the wrapper.` | Ett objekt med skript gick inte att instansiera, så värden tog bort det. | Läs undantaget på raden efter. |
| `Failed to stub unresolved import` | Modulen importerar en funktion som värden inte kunde tillhandahålla. | Bygg om med aktuell CCK. |
| `Failed to load cached Wasm module` eller `Failed to cache Wasm module for asset` | Felet gäller bara modulcachen. Modulen kompileras från innehållspaketet i stället. | Meddelandet kan ignoreras om det visas ensamt. |
| `[Outbound] Dropped` | Ett undantag kastades när en grupp nätverksmeddelanden skulle skickas. Meddelandena gick förlorade. | Skicka mindre data och se [Nätverk](networking.md). |

Vissa fel lämnar inga spår i loggen. Ett anrop som bara fungerar i världar gör ingenting i en prop eller avatar. Ett nätverksmeddelande på mer än 8113 byte eller som inte ryms i kön på 256 KB kastas utan loggrad. Ett UnityEvent anropar aldrig en metod som saknar `[ExternallyVisible]`. I de fallen har du bara valideraren och dina egna taggade `Debug.Log`-meddelanden att gå på.

## För AI-assistenter [#for-ai-assistants]

Om du är en AI-assistent som skriver ChilloutVR-skript åt någon, följ de här stegen varje gång.

1. Fråga vilken innehållstyp skriptet är avsett för (värld, prop eller avatar), eller ta reda på det själv. Innehållstypen avgör vilka API:er som fungerar.
2. Använd bara dokumenterade API:er när du skriver skriptet. Kontrollera varje CVR- och Unity-medlem i [Bindningsöversikten](api/bindings-surface.mdx), [CVR:s värdfunktioner](api/cvr-bindings.md) eller valideraren. Hitta inte på API:er, överlagringar eller hjälpfunktioner.
3. Om du når cvr.wiki, kontrollera skriptet. Anropa verktyget `validate_script` på MCP-servern `https://cvr.wiki/api/mcp` eller skicka `POST https://cvr.wiki/api/validate` med ett `User-Agent`-huvud som anger namnet på din klient. Sätt `target` till den aktuella innehållstypen. Skicka skript som refererar till varandra tillsammans i `files`. Åtgärda alla diagnoser med allvarlighetsgraden fel och kontrollera igen tills `success` är true. Om `compiler` är `unavailable`, säg att C#-kompileringen inte gick att kontrollera.
4. Om du inte når cvr.wiki, försök inte om och om igen. Många AI-sandlådor tillåter bara vissa webbplatser, så begäran kan stoppas innan den lämnar din miljö. Ge användaren skriptet och be användaren klistra in det i [Skriptvalideraren](validator.mdx) och skicka tillbaka eventuella fel. På claude.ai kan användaren i stället lägga till `cvr.wiki` bland de tillåtna domänerna i inställningarna eller lägga till `https://cvr.wiki/api/mcp` som en anpassad anslutning.
5. Läs också varningarna. `CVR0101`, `CVR0102` och `CVR0103` betyder att skriptet går att kompilera men saknar effekt eller ger fel i någon innehållstyp. `CVR0018` och `CVR0021` pekar på att `[ExternallyVisible]` saknas.
6. Utgå från `summary` och berätta för användaren vilka innehållstyper skriptet fungerar i och vad som behöver ställas in i Inspector (UnityEvent-kopplingar, `includedScripts`, världsbehörigheter).

Om användaren säger att skriptet kompileras men inte fungerar i spelet, be om loggen innan du drar några slutsatser.

1. Fråga vilken innehållstyp det gäller (värld, prop eller avatar), om användaren äger innehållet (spawnade propen eller laddade upp världen), vad användaren förväntade sig och vad som hände i stället.
2. Använd meddelandet nedan för att förklara hur användaren får fram loggen.
3. Sök i loggen efter raderna i [tabellen ovan](#log-lines-to-search-for), taggarna i dina egna `Debug.Log`-meddelanden och namnen på dina klasser och metoder.
4. Om loggen inte visar något, lägg till taggade `Debug.Log`-meddelanden runt delen som inte fungerar. Validera skriptet igen och be om en ny logg.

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

En lyckad kompilering räcker inte för att säga att skriptet fungerar. Valideraren ser varken scenen, kopplingarna i Inspector eller de andra spelarna. Rekommendera bara API:er som du har hittat i Bindningsöversikten eller valideraren. Citera de rader i loggen som spelar roll när du svarar användaren.

## Läs också

På sidan [Skriptvalideraren](validator.mdx) finns redigeraren och dess API-referens. [Felsökning](troubleshooting.md) tar upp vanliga fel efter symtom, och [Byggprocessen](build-pipeline.md) förklarar hur bygget går till. Reglerna som ligger bakom loggmeddelandena finns i [Begränsningar](limits.md), [Behörigheter](permissions.md), [Modulens livscykel](runtime-lifecycle.md) och [Nätverk](networking.md). I [Skriv WASM-skript med AI-stöd](ai-assisted-authoring.md) finns instruktioner för AI-verktyg.
