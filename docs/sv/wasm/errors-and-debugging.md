---
title: Kompileringsfel och felsökning
description: Felsökning av WASM-skript i ChilloutVR med hjälp av validerarens diagnoskoder, byggfel i Unity och meddelanden i spelloggen.
tags: [wasm, troubleshooting, validator, debugging, ai]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "bd832f3ae8cf"
---

Fel i WASM-skript kan uppstå vid validering, bygge eller körning. Valideraren på cvr.wiki visar diagnoskoder från C#-kompileringen (`CS` och `WASM`) och från ChilloutVR (`CVR`), medan Unitys Console visar vad som går fel när CCK bygger modulen. Det som händer när skriptet körs hamnar i spelets `Player.log`. Åtgärda först alla fel i valideraren och leta sedan efter byggfel i Unitys Console. Om skriptet kompileras men ändå inte fungerar behöver `Player.log` sparas före nästa omstart.

## Felskällor och loggar [#where-errors-come-from]

På vägen in i spelet går skriptet igenom tre kontroller, och fel från varje skede rapporteras på olika ställen.

| Skede | Rapporteras i | Koder eller markörer | Fel och andra uppgifter |
| --- | --- | --- | --- |
| 1. Validering | [Skriptvalideraren](validator.mdx), `POST https://cvr.wiki/api/validate` eller MCP-verktyget `validate_script` | `CS####` och `WASM####` (källa `roslyn`) samt `CVR####` (källa `cvr`) | C#-fel från kompilering mot CCK:s WASM-modul 0.0.86 och dess kodgenerator. Valideringen fångar också brott mot ChilloutVR:s regler, exempelvis API:er utan bindning, anrop från props och avatarer till API:er som bara fungerar i världar, komponenter som tas bort och deklarationer som saknar `partial` eller `[ExternallyVisible]`. |
| 2. CCK-bygge i Unity | Unitys Console, följd av dialogrutan ”Script Compilation Failed” | `error CS`, `error NETSDK`, `error WASM`, `WasmCompilationException` | Samma kompileringsfel, men för samtliga skript som CCK samlar in vid bygget, samt problem med att hämta och installera verktygskedjan. |
| 3. Körning i spelet | `Player.log` i spelets datamapp | `WasmAccessDeniedException`, `TrapException`, `No WasmModuleAsset found` med flera | Åtkomstkontroller, överskridna beräkningsbudgetar, skyddskontroller, moduler som saknas, världsbehörigheter, nätverksfel och skriptets egna meddelanden från `Debug.Log`. |

Felsökningen följer samma ordning, eftersom ett skript som underkänns i valideraren inte heller går att bygga med CCK. Ett skript som går att bygga kan ändå sakna effekt i spelet. Om valideringen och bygget båda går igenom är spelloggen det enda stället där felet kan spåras.

## ChilloutVR:s kontroller och diagnoskoder [#chilloutvr-checks-cvr-ids]

Valideraren rapporterar koderna med `source: "cvr"`, och varje kod har en fast betydelse. I automatiskt läge gäller den första allvarlighetsgraden i tabellen. När en innehållstyp väljs (`world`, `prop` eller `avatar`) höjs allvarlighetsgraden för kontrollerna av innehållstyp (`CVR0101` till `CVR0104`) till den andra angivna graden.

| Kod | Allvarlighetsgrad | Betydelse | Åtgärd |
| --- | --- | --- | --- |
| `CVR0001` | Fel | Bland `{` `(` `[` finns ett tecken som saknar motsvarighet, eller så är en sträng, interpolerad sträng, teckenliteral eller blockkommentar oavslutad. | Avsluta parentesen, klammern, literalen eller kommentaren som meddelandet pekar ut. Följdfelen försvinner ofta när det första felet rättas. |
| `CVR0002` | Fel | Ett `using`-direktiv pekar på en namnrymd som saknas i sandlådan, exempelvis `System.IO`, `System.Net` eller `System.Runtime.InteropServices`. | Ta bort `using` och den kod som förutsätter direktivet. Alternativ finns under [API:er som saknas](api/not-exposed.md). |
| `CVR0003` | Fel | Sandlådan saknar typen, till exempel `UnityEngine.Application` eller `System.IO.File`. | Byt till en typ med bindning, exempelvis `FileStorage` i en värld i stället för `File`. |
| `CVR0004` | Fel | Modulen kan inte läsa in nativa bibliotek med `[DllImport]`. | Ta bort attributet, eftersom det inte går att anropa nativ kod från modulen. |
| `CVR0005` | Varning | Skriptet använder reflektion via `Activator.CreateInstance`, `Type.GetType`, `.GetMethod(`, `Reflection.Emit` eller `dynamic`. Som standard sätter bygget `IlcDisableReflection`. | Ersätt reflektionen med `switch` eller en tabell med delegater, eller aktivera `enableReflection` på komponenten `CCKWasmProjectDescriptor` om den större modulen är acceptabel. |
| `CVR0006` | Fel | En klass har `MonoBehaviour` som basklass. | Byt basklass till `WasmScripting.WasmBehaviour`. |
| `CVR0007` | Varning | Bygget hittar inget att köra i filen eftersom ingen klass ärver från `WasmBehaviour`. | För en fil med enbart hjälpkod behövs ingen åtgärd. I annat fall ska skriptklassen ärva från `WasmBehaviour`. |
| `CVR0008` | Varning | En klass som ärver från `WasmBehaviour` eller en typ märkt med `[WasmSerialized]` saknar `partial`. | Använd deklarationen `public partial class`. För `WasmBehaviour` leder felet också till att kompileringen avbryts med `CS0260`. |
| `CVR0009` | Varning | En Unity-händelse som `OnGUI` eller `OnApplicationQuit` har en tom stubb i `WasmBehaviour` och skickas aldrig till WASM-skriptet. | Flytta logiken till en händelse som skickas. Se [Händelser](events.md). |
| `CVR0010` | Information | Visar vilka Unity-händelser skriptet implementerar. | Ingen ändring krävs. Kontrollera att de avsedda händelserna finns med, eftersom en felstavad metod saknas i listan. |
| `CVR0011` | Information | Visar vilka spelhändelser skriptet implementerar. | Samma kontroll som för `CVR0010`. |
| `CVR0012` | Fel | Skriptet anropar en medlem i en CVR-API-typ som saknas i CCK:s stubbar. Meddelandet listar tillgängliga metoder och anger den närmaste träffen. | Välj en av de angivna metoderna och använd bara hjälpfunktioner som finns. |
| `CVR0013` | Varning | Unity-typen har en bindning, men spelets bindningskod gör inte medlemmen tillgänglig. Meddelandet anger den närmaste träffen. | Rätta stavningen eller välj en medlem som har en bindning enligt [Bindningsöversikten](api/bindings-surface.mdx). |
| `CVR0014` | Varning | En lokal variabel har en typ som saknar bindning, saknas i CCK och inte heller deklareras i skriptet. | Lägg till det `using`-direktiv som saknas eller kontrollera typen genom att validera samtliga skript tillsammans (se `CS0246` nedan). |
| `CVR0015` | Varning | Samma typfel gäller ett fält. | Åtgärda på samma sätt som för `CVR0014`. |
| `CVR0016` | Information | Värdet i ett privat fält utan `[WasmSerialized]` bevaras inte vid serialisering. | Lägg till `[WasmSerialized]` om värdet behöver bevaras. I övriga fall kan meddelandet ignoreras. Se [Serialisering](serialization.md). |
| `CVR0017` | Varning | Typen tillhör gränssnittet men saknar egen bindningskod, som `UnityEngine.UI.Button` eller `TMP_InputField`. | Koppla gränssnittet till skriptet med beständiga anrop från Unity-händelser i Inspector och låt skriptet avstå från att anropa gränssnittets metoder. |
| `CVR0018` | Information | En publik, icke-statisk `void`-metod tar högst ett argument och hanterar ingen händelse. Om en Unity-händelse anropar metoden måste den ha `[ExternallyVisible]`. | Lägg till `[ExternallyVisible]` på varje metod som anropas från en knapp, ett av/på-reglage eller en `CVRInteractable`. |
| `CVR0019` | Varning | En metod med `[ExternallyVisible]` saknar publik åtkomst. | Deklarera metoden som `public`. |
| `CVR0020` | Varning | En metod med `[ExternallyVisible]` tar fler än ett argument, men ett beständigt anrop skickar högst ett. | Begränsa metoden till ett argument av typen `int`, `float`, `string`, `bool` eller `Object`. |
| `CVR0021` | Varning | Metoden som anges i `TriggerScriptEvent("Name")` eller `SendCustomEvent("Name")` saknar `[ExternallyVisible]` och kan därför inte hittas vid anrop med namn. | Märk metoden med `[ExternallyVisible]`. |
| `CVR0101` | Varning, fel | Skriptet i en prop eller avatar använder ett API som bara fungerar i världar. Skriptet läses in, men anropet får ingen effekt och returnerar standardvärden. | Villkora anropet med `#if CVR_SCRIPTING_CONTEXT_WORLD` eller flytta logiken till en värld. |
| `CVR0102` | Varning, fel | Spelet tar bort komponenter av den här typen från innehållet, så `GetComponent` kan aldrig hitta dem. | Välj en komponent som är tillåten för innehållstypen. |
| `CVR0103` | Information, fel | Anropet kastar ett undantag i den här innehållstypen. I den aktuella spelbuilden gäller det alla medlemmar med åtkomstkontroll i avatarskript. | Undvik anropet i den aktuella innehållstypen. Se [Behörigheter](permissions.md). |
| `CVR0104` | Information, varning | Komponenten bevaras endast på den lokala spelarens egen avatar. | Utgå från att komponenten saknas på de kopior av avataren som andra spelares klienter läser in. |
| `CVR0105` | Information, varning | Bara vissa överlagringar av medlemmen har bindningar för props och avatarer. Eftersom ingen medlem har den uppdelningen i den aktuella spelbuilden bör meddelandet inte visas. | Välj den överlagring som anges i typreferensen eller flytta anropet till ett världsskript. |

Fältet `success` i svaret får värdet false så snart någon av källorna rapporterar en diagnos med allvarlighetsgraden fel. CVR-kontrollerna läser en fil i taget, så en typ som deklareras i ett annat skript ger `CVR0014` eller `CVR0015` om filerna inte skickas tillsammans i `files`.

## Kompileringsfel i C# [#c-compiler-errors]

Diagnoser från `roslyn` kommer från kompilering mot CCK:s WASM-modul och motsvarar därför felen som visas i Unity när CCK bygger skripten. Tabellen visar de vanligaste felen bland skapare, med faktiska meddelanden från valideraren och orsaken till varje fel i ChilloutVR.

| Kod | Meddelande (förkortat) | Orsak i ChilloutVR | Åtgärd |
| --- | --- | --- | --- |
| `CS0260` | Missing partial modifier on declaration of type 'Hello'; another partial declaration of this type exists | CCK:s kodgenerator lägger till en andra `partial`-deklaration för varje `WasmBehaviour` för att sköta serialisering och vidarebefordra händelser. | Skriv `public partial class Hello : WasmBehaviour`. |
| `CS1061` | 'Transform' does not contain a definition for 'positon' | Namnet är felstavat eller så saknas medlemmen i de assemblyn som tillhandahåller adaptern. Felet visas tillsammans med `CVR0013` och ett förslag. | Använd den föreslagna medlemmen eller slå upp typen i [Bindningsöversikten](api/bindings-surface.mdx). |
| `CS0117` | 'Networking' does not contain a definition for 'SendMesage' | Den statiska medlemmen saknas i CVR-API-typen. Samtidigt visas `CVR0012` med de metoder som finns. | Välj en metod från listan. |
| `CS0246` | The type or namespace name 'DoorController' could not be found | Ett `using`-direktiv saknas eller så finns typens deklaration i ett annat skript som inte ingick i kompileringen. | Lägg till `using`-direktivet och skicka alla skript i `files` till valideraren. I Unity behöver det andra skriptet sitta som en `WasmBehaviour` i hierarkin eller finnas med i `includedScripts` på `CCKWasmProjectDescriptor`. Hjälpklasser som inte är skriptkomponenter måste anges där. |
| `CS0103` | The name 'Application' does not exist in the current context | Antingen är variabeln odeklarerad eller så saknas Unity-typen i adaptern. Typen godtas när Unity-redigeraren kompilerar men underkänns vid WASM-kompileringen. För typer som saknas i sandlådan visas även `CVR0003`. | Deklarera variabeln eller ersätt typen med en som har en bindning. |
| `CS0029` | Cannot implicitly convert type 'string' to 'int' | Ett typfel, ofta för att koden förutsätter att en CVR-metod har en annan returtyp än den faktiskt har. | Kontrollera signaturen i [CVR:s värdfunktioner](api/cvr-bindings.md) och konvertera värdet explicit. |
| `CS0115` | 'Hello.Update()': no suitable method found to override | När en `WasmBehaviour` hanterar Unity-händelser hittas metoderna via sina namn, så ingen metod behöver åsidosättas. | Ta bort `override` och skriv `void Update()`. |
| `CS7036` | There is no argument given that corresponds to the required parameter 'id' of 'MonoBehaviour.MonoBehaviour(long)' | Klassen ärver från `MonoBehaviour`, vars adapter saknar en parameterlös konstruktor. Därför visas också `CVR0006`. Samma fel uppstår om en typ med `[WasmSerialized]` bara har en konstruktor som kräver parametrar, eftersom den genererade koden anropar `new T()`. | Byt basklass till `WasmBehaviour` eller lägg till en publik parameterlös konstruktor i typen som ska serialiseras. |
| `CS0122` | 'Data.Data()' is inaccessible due to its protection level | Typen har `[WasmSerialized]` men dess parameterlösa konstruktor är privat. Samtidigt visas `WASM0001`. | Gör konstruktorn publik. |
| `WASM0001` | Class 'Hello' must have an accessible parameterless constructor | CCK:s kodgenerator rapporterar felet när den parameterlösa konstruktorn i en `WasmBehaviour` eller en typ märkt med `[WasmSerialized]` inte går att anropa. Spelet instansierar skriptkomponenter med `new T()`. | Ta bort konstruktorn eller gör den publik och flytta initieringen till `Awake` eller `Start`. |

Bygget fortsätter vid varningar som `CS0169`, som anger att ett fält aldrig används. `WASM0001` är den enda diagnoskod som kodgeneratorn i CCK:s WASM-modul 0.0.86 definierar.

## Byggfel i Unity [#build-errors-in-unity]

När innehåll byggs eller laddas upp samlar CCK in skripten, installerar verktygskedjan vid behov och kör `dotnet publish`. [Byggprocessen](build-pipeline.md) beskriver stegen och projektet som genereras. Här beskrivs meddelandena som visas när något går fel.

Förloppsindikatorn visar vilket steg CCK arbetar med. ”Installing .NET SDK”, ”Installing WASI SDK” och ”Installing CCK Wasm Module” visas när CCK gör engångsnedladdningar till `ChilloutVR/CVRBuildTools/` i mappen för lokala programdata. När ”Compiling Wasm” visas tillsammans med ”Compiling Scripts” pågår själva kompileringen, som är klar när ”Importing Compiled Wasm Module” visas.

`WasmBuildUtility` i `Assembly-CSharp-Editor.dll` läser kompilatorns standardutdata och standardfel rad för rad. Rader som innehåller `: warning ` loggas som varningar och rader med `: error ` som fel, oavsett diagnoskod. Det gäller exempelvis `error CS`, `error NETSDK` och kodgeneratorns `error WASM0001`. Bygget avbryts om en felrad har loggats eller om `dotnet publish` avslutas med en annan kod än 0. Då kastas `WasmCompilationException` med avslutskoden och alla utdatarader utom varningarna, varefter dialogrutan ”Script Compilation Failed” visas med texten ”Check logs for more info.” Orsaken framgår av de röda raderna och undantagstexten, medan dialogrutan bara hänvisar till loggarna.

```text
<project>/Assets/Scripts/Door.cs(12,19): error CS1061: 'Transform' does not contain a definition for 'positon' and no accessible extension method 'positon' accepting a first argument of type 'Transform' could be found [<project>/Library/CCKWasmBuilds/<id>/WasmModule.csproj]
WasmCompilationException: Failed To Compile Wasm. dotnet publish exited with code <code>.
<every output line that is not a warning>
```

Diagnoskoden kan slås upp i tabellerna ovan. Samma fel visas med rad- och kolumnnummer när skriptet klistras in i valideraren.

Utdatarader som varken är varningar eller fel visas i Console bara om ”Verbose Wasm Build” är aktiverat på fliken Settings i CCK:s kontrollpanel. Vid byggfel ingår raderna ändå i undantagstexten. Om kompileringen går igenom men `Assets/WasmModule.wasm` saknas eller inte går att importera avbryts bygget med ett `FileNotFoundException` som anger filens namn.

Före CCK 4.0.3-Preview.2-WASM behandlade CCK bara rader med `error CS` och `error NETSDK` som fel och bortsåg från avslutskoden. Med `WASM0001` fortsatte bygget alltså med den version av `Assets/WasmModule.wasm` som eventuellt redan fanns. Innehåll som byggts med en äldre CCK-version kan därför innehålla en föråldrad modul eller sakna modul helt. Om en skriptändring inte får effekt i spelet, eller om spelet loggar `No WasmModuleAsset found`, behöver innehållet byggas om med aktuell CCK.

Om en nedladdning misslyckas visas `Failed to install .NET SDK 10.0.100-preview.5.25277.114`, `Failed to install WASI SDK 25.0` eller `Failed to install latest CCK Wasm Module`. Därefter visas undantaget, oftast ett nätverksfel från nedladdningen, och samma dialogruta som vid byggfel. Kontrollera att redigeraren kan nå `dot.net`, `github.com` och `files.chilloutvr.net` och gör sedan ett nytt bygge. CCK kontrollerar avslutskoderna från .NET-installationsskriptet och från `tar`, som packar upp WASI SDK. Om något av kommandona misslyckas kastas ett undantag med kommandot, avslutskoden och utdatan. Om installationen fortfarande lämnar en skadad verktygsmapp efter sig ta bort mappen `local-dotnet` under `CVRBuildTools` och bygg om. Detsamma gäller `wasi-sdk` och `CCKWasmModule` om någon av de mapparna är skadad. CCK installerar verktygskedjan bara i Unity-redigeraren på Windows och Linux. Om det första bygget inte går vidare eller ger `NETSDK1005` finns mer information i [avsnittet om byggfel i Felsökning](troubleshooting.md#build-time).

CCK loggar också en rad med `[RewireUnityEvents]` vid bygget för varje beständigt anrop från en Unity-händelse som har en skriptmetod som mål, exempelvis `Door.Open() -> TriggerScriptEvent`. Om en knapp saknar effekt går det att söka efter knappens anropsmål bland de raderna. En rad som slutar med `-> no-op (disabled)` eller en varning med `Unhandled argument mode` förklarar varför anropet uteblir. Hur kopplingen ändras beskrivs i [Omkoppling av Unity-händelser](unity-events-rewiring.md).

CCK:s testläge kör modulen direkt i redigeraren och visar meddelanden från `Debug.Log` i Unitys Console. Det lämpar sig för en snabb kontroll, men skriptet behöver också köras i spelet eftersom ägarskap och åtkomstkontroller fungerar annorlunda där, särskilt för avatarskript. Skillnaden förklaras under [Behörigheter](permissions.md).

## Felsökning i spelet [#runtime-debugging-in-the-game]

När innehållet finns i spelet hamnar allt som värden och skriptet rapporterar i Unitys spellogg. Här beskrivs de rader som kommer från WASM-skript, medan [Spelloggar](/logs/) går igenom loggen i stort.

### Sökväg till spelloggen [#where-the-log-is]

I den aktuella spelbuilden skrivs `Player.log` till Unitys mapp för beständiga data, som för ChilloutVR är `ChilloutVR\ChilloutVR` under `AppData\LocalLow`. I spelets egna felmeddelanden anges sökvägen som `AppData\LocalLow\ChilloutVR\ChilloutVR\player.log`.

| System | Mapp |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux med Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` under Steam-biblioteket där spelet är installerat |

Varje gång spelet startar skapar Unity en ny `Player.log` och döper om den förra till `Player-prev.log`. Därför behöver loggen sparas före omstart. Efter en omstart finns loggen från sessionen där felet uppstod i `Player-prev.log`, men efter ytterligare en omstart är den borta.

### Åtkomst till loggmappen [#opening-the-logs-folder]

Knappen ”Open Logs Folder” finns i kategorin Support under Settings i huvudmenyn. På Windows öppnar knappen Utforskaren med `Player.log` markerad. Under Proton startar knappen i stället Wines egen Utforskare, så skrivbordets vanliga filhanterare kanske inte öppnas. Då är det enklare att gå direkt till mappen i tabellen.

### Spelloggens format [#what-the-log-looks-like]

Spelets egna loggrader innehåller en tidsstämpel och namnet på metoden som skrev raden, som i `2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.` Rader från Unitys `Debug`-klass saknar tidsstämpel och följs ofta av några rader med stackspårning.

`Debug.Log`, `Debug.LogWarning` och `Debug.LogError` har bindningar för alla innehållstyper och skickar meddelandet oförändrat till Unitys `Debug.Log`, `LogWarning` respektive `LogError`. Eftersom loggraden inte anger vilket skript som skrev den behöver varje meddelande börja med en sökbar tagg, exempelvis `[Door]`. Loggen blir mer användbar om skriptet anger värdena som styr logiken, exempelvis ägarkontext, spelar-ID:n och resultatet från `WorldPermissions.CurrentPermissions`, i stället för att bara ange att en viss kodrad har nåtts.

När en bindning kastar ett undantag loggar värden `<import> threw <ExceptionType>, dispatching to the wasm module to handle.` tillsammans med hela undantaget och skickar sedan undantaget vidare så att skriptet kan fånga det. Importnamnet, exempelvis `FileStorage_fn_FileExists_1`, visar vilket API som gav upphov till felet. Om skriptet inte fångar undantaget skrivs meddelandet oftast ut en gång till direkt efter det första, nu med en hexadecimal adress i början av raden.

### Sökbara loggmeddelanden [#log-lines-to-search-for]

| Text i loggen | Betydelse | Åtgärd |
| --- | --- | --- |
| `Scene loaded, setting up Wasm scripting for all objects.` | Initieringen av världens WASM-modul pågår. | Bygg om världen om den har skript men raden saknas, eftersom världen då saknar en `WasmVMAnchor`. |
| `Registering wasm for` | Spelet initierar en prop eller avatar som har en modul. | Saknas raden laddades propen eller avataren upp utan modul. |
| `No WasmModuleAsset found on` | Innehållet har en `WasmVMAnchor` men saknar modul, så inga skript på det körs. | Bygg om med den aktuella versionen av CCK och åtgärda alla fel som visas enligt avsnittet ovan. |
| `World processing was done late, WASM will not be available for this world.` | Värden hoppade över initieringen av WASM i hela världen. | Anslut till världen igen, eftersom orsaken ligger utanför skriptet. |
| `requires Self scope, the target object is ExternalContent` | `WasmAccessDeniedException` visar att skriptet försökte skriva till ett objekt utanför rotobjektet för det egna innehållet. | Begränsa ändringarna till objekt under det egna rotobjektet. Se [Behörigheter](permissions.md). |
| `requires Self owner context, this script runs as Other` | Anropet fungerar bara på ägarens klient, exempelvis hos spelaren som spawnade propen. | Kontrollera ägarkontexten med `WasmUtils.GetOwnerContext()` före anropet eller skicka ett nätverksmeddelande till ägaren. |
| `this script runs as None` | Ett avatarskript nådde en åtkomstkontroll, och i den aktuella spelbuilden misslyckas alla sådana kontroller. | Begränsa avatarskriptet till anrop utan åtkomstkontroll eller flytta logiken till en prop eller värld. |
| `File Storage API is currently not permitted.` | Ett världsskript anropade `FileStorage` innan spelaren godkände behörigheten. | Begär behörigheten med `WorldPermissions.Request` och invänta `OnWorldPermissionsChanged`. Se [Världsbehörigheter](world-permissions.md). |
| `only https protocol is allowed in http api` | En begäran om världsbehörighet angav en adress utan HTTPS. | Begränsa begäran till adresser som börjar med `https://`. |
| `WasmVM threw a trap exception:` | En WASM-trap utlöstes när en skriptkomponent skapades eller lästes in. Den virtuella maskinen markeras som kraschad och får inga fler händelser. | Kontrollera vad meddelandet anger. Begränsa arbetet i `Awake`, `Start` och fältinitieringen och fånga undantag där. |
| `TrapException` | En WASM-trap utlöstes under en händelse, antingen för att anropet överskred sin [beräkningsbudget](limits.md#compute-budget) eller för att modulen nådde ett ohanterat undantag eller en ogiltig minnesåtkomst. Eftersom den virtuella maskinen fortsätter köra kan felet upprepas. | Dela upp krävande arbete över flera bildrutor och fånga förväntade undantag. |
| `WasmInvalidHandleException` med `is stale` | Skriptet försökte använda ett objekt som redan hade förstörts. | Kontrollera objektet med `obj.IsDestroyed()` innan en sparad referens används. |
| `InvalidOperationException` med `capped at 1000`, `must be a finite number`, `Uninitialized texture creation is not allowed`, `Texture dimensions are out of range` eller `Global shader properties must use an id` | Argumenten klarade inte en skyddskontroll. | Använd argument som uppfyller [skyddskontrollernas krav](limits.md#guards). |
| `NotImplementedException` | Bindningen finns men saknar implementation i den här builden. | Använd en annan metod. Se [CVR:s värdfunktioner](api/cvr-bindings.md). |
| `Purposely crashing the WasmVM.` | Skriptet gjorde ett anrop till `WasmUtils.CrashVM()`. | Meddelandet är väntat om den virtuella maskinen kraschades avsiktligt. |
| `No WasmBehaviour Exists With Id:` | Innehållet efterfrågade en skriptkomponent som modulen saknar, vanligen för att modulen är äldre än scenen. | Bygg om innehållet så att modulen motsvarar det. |
| `Destroying the wrapper.` | Värden tog bort ett objekt med skript eftersom instansieringen misslyckades. | Orsaken framgår av undantaget som följer. |
| `Failed to stub unresolved import` | Modulen importerar en funktion som värden inte kunde tillhandahålla. | Bygg om med den aktuella versionen av CCK. |
| `Failed to load cached Wasm module` eller `Failed to cache Wasm module for asset` | Endast modulcachen påverkades. Modulen kompileras i stället från innehållspaketet. | Meddelandet är i sig ofarligt. |
| `[Outbound] Dropped` | Ett undantag kastades när ett meddelandepaket skulle skickas, så nätverksmeddelandena gick förlorade. | Minska mängden som skickas. Se [Nätverk](networking.md). |

Vissa fel syns aldrig i loggen. Anrop som bara fungerar i världar får ingen effekt i props eller avatarer och nätverksmeddelanden som är större än 8113 byte eller inte ryms i kön på 256 KB kasseras utan att loggas. En Unity-händelse anropar inte heller en metod som saknar `[ExternallyVisible]`. I de fallen finns bara valideraren och skriptets egna taggade `Debug.Log`-meddelanden att utgå från.

## För AI-assistenter [#for-ai-assistants]

Följ arbetsstegen varje gång en AI-assistent skriver ChilloutVR-skript åt en användare.

1. Fråga vilken innehållstyp skriptet är avsett för eller fastställ det utifrån uppgiften. Innehållstypen, alltså värld, prop eller avatar, avgör vilka API:er som fungerar.
2. Skriv skriptet med enbart dokumenterade API:er och kontrollera varje medlem från CVR eller Unity i [Bindningsöversikten](api/bindings-surface.mdx), [CVR:s värdfunktioner](api/cvr-bindings.md) eller valideraren. Använd bara API:er, överlagringar och hjälpfunktioner som finns.
3. Kontrollera skriptet om cvr.wiki går att nå. Anropa verktyget `validate_script` på MCP-servern `https://cvr.wiki/api/mcp` eller skicka `POST https://cvr.wiki/api/validate` med ett `User-Agent`-huvud som identifierar klienten. Ange innehållstypen i `target` och skicka skript som refererar till varandra tillsammans i `files`. Åtgärda alla diagnoser med allvarlighetsgraden fel och kör kontrollen igen tills `success` har värdet true. Om `compiler` har värdet `unavailable`, ange att C#-kompileringen inte gick att kontrollera.
4. Avstå från upprepade försök om cvr.wiki inte går att nå. Många AI-sandlådor ger bara åtkomst till vissa webbplatser, så begäran kan stoppas innan den lämnar körmiljön. Ge användaren skriptet och be om de felmeddelanden som visas när skriptet klistras in i [Skriptvalideraren](validator.mdx). På claude.ai kan användaren i stället lägga till `cvr.wiki` bland de tillåtna domänerna i inställningarna eller lägga till `https://cvr.wiki/api/mcp` som en anpassad anslutning.
5. Ta även hänsyn till varningarna. `CVR0101`, `CVR0102` och `CVR0103` betyder att skriptet saknar effekt eller ger fel i en viss innehållstyp trots att det går att kompilera. `CVR0018` och `CVR0021` visar var `[ExternallyVisible]` saknas.
6. Beskriv med stöd av `summary` vilka innehållstyper skriptet fungerar i och vilka inställningar som krävs i Inspector, till exempel kopplingar från Unity-händelser, `includedScripts` och världsbehörigheter.

När användaren rapporterar att skriptet går att kompilera men inte fungerar i spelet behövs loggen för att fastställa orsaken.

1. Be användaren ange om det gäller en värld, en prop eller en avatar och om användaren äger innehållet, exempelvis genom att ha spawnat propen eller laddat upp världen. Fråga vad som skulle hända och vad som faktiskt hände.
2. Förklara hur spelloggen hämtas med hjälp av meddelandet nedan.
3. Sök i loggen efter meddelandena i [tabellen ovan](#log-lines-to-search-for), taggarna i skriptets egna `Debug.Log`-meddelanden och namnen på skriptets klasser och metoder.
4. Lägg till taggade `Debug.Log`-meddelanden runt den del som inte fungerar om loggen saknar ledtrådar. Validera skriptet på nytt och be om en ny logg.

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

En godkänd kompilering räcker inte som underlag för att säga att skriptet fungerar, eftersom valideraren inte har tillgång till scenen, kopplingarna i Inspector eller de andra spelarna. Begränsa rekommendationerna till API:er som går att verifiera i Bindningsöversikten eller valideraren, och citera bara relevanta rader ur loggen i svaret till användaren.

## Vidare läsning [#related]

Sidan [Skriptvalideraren](validator.mdx) innehåller redigeraren och dess API-referens. [Felsökning](troubleshooting.md) grupperar vanliga fel efter symtom, medan [Byggprocessen](build-pipeline.md) beskriver hur bygget går till. Reglerna som styr vad som loggas vid körning beskrivs under [Begränsningar](limits.md), [Behörigheter](permissions.md), [Modulens livscykel](runtime-lifecycle.md) och [Nätverk](networking.md). På sidan [AI-stöd för WASM-skript](ai-assisted-authoring.md) finns instruktioner för AI-verktyg.
