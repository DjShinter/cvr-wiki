---
title: Kompileringsfel och felsökning
description: Fel som kan uppstå i WASM-skript för ChilloutVR och hur orsaken spåras med validerarens diagnoskoder, byggfel i Unity och meddelanden i spelloggen.
tags: [wasm, troubleshooting, validator, debugging, ai]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "a4d470851bbd"
---

Ett WASM-skript kan fallera i tre skeden. Valideraren på cvr.wiki rapporterar diagnoskoder från C#-kompilatorn (`CS` och `WASM`) och från ChilloutVR (`CVR`). Unitys Console visar vilka fel som uppstår när CCK bygger modulen, och spelets `Player.log` visar vad som händer vid körning. Åtgärda först alla fel som valideraren rapporterar och leta sedan efter byggfel i Unitys Console. Om skriptet går att kompilera men inte fungerar, spara `Player.log` innan spelet startas om.

## Felskällor och loggar [#where-errors-come-from]

På vägen in i spelet genomgår skriptet tre kontroller som rapporterar fel på olika ställen.

| Skede | Var felen visas | Diagnoskoder eller markörer | Vad som kontrolleras |
| --- | --- | --- | --- |
| 1. Validering | [Skriptvalideraren](validator.mdx), `POST https://cvr.wiki/api/validate` eller MCP-verktyget `validate_script` | `CS####`, `WASM####` (källa `roslyn`) och `CVR####` (källa `cvr`) | C#-fel från en faktisk kompilering mot CCK:s WASM-modul 0.0.86 och dess kodgenerator samt ChilloutVR:s regler för API:er utan bindning, anrop som bara fungerar i världar men används i props eller avatarer, komponenter som tas bort och avsaknad av `partial` eller `[ExternallyVisible]`. |
| 2. CCK-bygge i Unity | Unitys Console, följt av dialogrutan "Script Compilation Failed" | `error CS`, `error NETSDK`, `error WASM`, `WasmCompilationException` | Samma kompileringsfel, nu för alla skript som ingår i bygget, samt problem med nedladdning och installation av verktygskedjan. |
| 3. Körning i spelet | `Player.log` i spelets datamapp | `WasmAccessDeniedException`, `TrapException`, `No WasmModuleAsset found` med flera | Anrop som spelet nekar, överskriden beräkningsbudget, skyddskontroller, saknade moduler, världsbehörigheter, nätverksfel och skriptets egna meddelanden från `Debug.Log`. |

Gå igenom kontrollerna i ordning. Ett fel med koden `CS` eller `WASM` i valideraren gör också att CCK-bygget misslyckas, eftersom båda använder samma kompilering (såvida inte ett skript som de övriga behöver saknas, se `CS0246` nedan). Kontrollerna med koden `CVR` är striktare än kontrollerna vid bygget. Ett anrop som bara fungerar i världar kan kompileras för en prop men får då ingen effekt, och `System.IO.Path` ger `CVR0003` trots att bygget lyckas. Även ett skript som går att bygga kan sakna effekt i spelet. När de första två kontrollerna är avklarade återstår därför spelloggen för fortsatt felsökning.

## ChilloutVR:s kontroller och diagnoskoder [#chilloutvr-checks-cvr-ids]

Valideraren rapporterar dessa diagnoskoder med `source: "cvr"`, och varje kod har en fast betydelse. I det automatiska läget används den första angivna allvarlighetsgraden för varje kontroll. När en innehållstyp väljs (`world`, `prop` eller `avatar`) höjs allvarlighetsgraden till den andra för de kontroller som gäller innehållstypen (`CVR0101` till `CVR0104`).

| Diagnoskod | Allvarlighetsgrad | Betydelse | Åtgärd |
| --- | --- | --- | --- |
| `CVR0001` | Fel | En obalanserad `{` `(` `[`, eller en oavslutad sträng, interpolerad sträng, teckenliteral eller blockkommentar. | Avsluta parentesen eller literalen som meddelandet pekar ut. Ofta försvinner också efterföljande fel. |
| `CVR0002` | Fel | En `using` för en namnrymd som saknas i sandlådan, exempelvis `System.IO`, `System.Net` eller `System.Runtime.InteropServices`. | Ta bort `using` och koden som behöver den. Se [API:er som saknas](api/not-exposed.md) för alternativ. |
| `CVR0003` | Fel | En typ som saknas i sandlådan, exempelvis `UnityEngine.Application` eller `System.IO.File`. | Använd ett alternativ som har en bindning, exempelvis `FileStorage` i en värld i stället för `File`. |
| `CVR0004` | Fel | `[DllImport]`. Modulen kan inte läsa in plattformsspecifika bibliotek. | Ta bort attributet. Anrop till nativ kod stöds inte. |
| `CVR0005` | Varning | Reflektion med `Activator.CreateInstance`, `Type.GetType`, `.GetMethod(`, `Reflection.Emit` eller `dynamic`. Vid standardbygget anges `IlcDisableReflection`. | Ersätt med en `switch` eller en tabell med delegater, eller aktivera `enableReflection` på `CCKWasmProjectDescriptor` om en större modul är acceptabel. |
| `CVR0006` | Fel | En klass ärver från `MonoBehaviour`. | Ärv i stället från `WasmScripting.WasmBehaviour`. |
| `CVR0007` | Varning | Ingen klass i filen ärver från `WasmBehaviour`, så CCK hittar inget att köra när skripten samlas in inför bygget. | Inget behöver ändras om filen bara innehåller hjälpkod. Låt annars skriptklassen vara en `WasmBehaviour`. |
| `CVR0008` | Varning | En `WasmBehaviour`-klass eller en typ med `[WasmSerialized]` saknar `partial`. | Deklarera klassen med `public partial class`. För en `WasmBehaviour` misslyckas även kompileringen med `CS0260`. |
| `CVR0009` | Varning | En Unity-händelse som WASM aldrig utlöser, exempelvis `OnGUI` eller `OnApplicationQuit`. Den finns som en tom stubb på `WasmBehaviour`. | Flytta logiken till en händelse som faktiskt utlöses. Se [Händelser](events.md). |
| `CVR0010` | Information | Visar vilka Unity-händelser skriptet implementerar. | Ingen åtgärd behövs. Kontrollera att alla avsedda händelser finns med. Felstavade namn saknas här. |
| `CVR0011` | Information | Visar vilka spelhändelser skriptet implementerar. | Samma som för `CVR0010`. |
| `CVR0012` | Fel | Ett anrop till en medlem av en CVR-API-typ som saknas i CCK:s stubbar. Meddelandet visar befintliga metoder och den närmaste motsvarigheten. | Använd en av de angivna metoderna. Hitta inte på hjälpmetoder. |
| `CVR0013` | Varning | Skriptet använder en tillgänglig Unity-typ men försöker använda en medlem som spelet saknar stöd för. Meddelandet visar den närmaste motsvarigheten. | Rätta stavfelet eller välj en medlem som har en bindning i [Bindningsöversikten](api/bindings-surface.mdx). |
| `CVR0014` | Varning | En lokal variabel av en typ som saknar bindning, inte finns i CCK och inte är deklarerad i skriptet. | Lägg till den `using` som saknas eller kontrollera typen med alla berörda skript tillsammans (se `CS0246` nedan). |
| `CVR0015` | Varning | Samma problem, fast för ett fält. | Samma som för `CVR0014`. |
| `CVR0016` | Information | Ett privat fält utan `[SerializeField]` eller `[WasmSerialized]`. Inget värde från redigeraren överförs till fältet, så i spelet används värdet från fältinitieraren vid start. | Lägg till `[SerializeField]` om värdet ska kunna ställas in i Inspector. För tillstånd som bara används vid körning behövs inget attribut. Se [Serialisering](serialization.md). |
| `CVR0017` | Varning | Skriptet använder namnet `UnityEngine.UI.Button`. CCK:s WASM-modul saknar typen `Button`, så ett fält eller en variabel av typen `Button` gör även att CCK-bygget misslyckas med `CS0246`. | Koppla knappens On Click till en metod med `[ExternallyVisible]` i Inspector. För att ändra `interactable` från skriptet, deklarera fältet som `Selectable` och dra knappen till fältet. |
| `CVR0018` | Information | En publik, icke-statisk `void`-metod med högst ett argument som inte är en händelse. Om metoden anropas av en UnityEvent krävs `[ExternallyVisible]`. | Lägg till `[ExternallyVisible]` på varje metod som anropas av en knapp, kryssruta eller `CVRInteractable`. |
| `CVR0019` | Varning | `[ExternallyVisible]` på en metod som inte är publik. | Gör metoden `public`. |
| `CVR0020` | Varning | `[ExternallyVisible]` på en metod med fler än ett argument. Beständiga anrop skickar noll eller ett argument. | Låt metoden ta emot ett argument av typen `int`, `float`, `string`, `bool` eller `Object`. |
| `CVR0021` | Varning | En metod som anges i `TriggerScriptEvent("Name")` eller `SendCustomEvent("Name")` saknar `[ExternallyVisible]`, så den kan inte hittas vid anrop via namn. | Lägg till `[ExternallyVisible]`. |
| `CVR0101` | Varning, fel | Ett API som bara fungerar i världar används i en prop eller avatar. Det går att läsa in men får ingen effekt och returnerar standardvärden. | Omge anropet med `#if CVR_SCRIPTING_CONTEXT_WORLD` eller flytta logiken till en värld. |
| `CVR0102` | Varning, fel | En komponenttyp som tas bort från den aktuella innehållstypen, så `GetComponent` hittar aldrig någon sådan komponent. | Använd en komponent som är tillåten för innehållstypen. |
| `CVR0103` | Information, fel | Ett API som kastar undantag i den aktuella innehållstypen. I den aktuella spelbuilden gäller det alla medlemmar som utför en åtkomstkontroll när de anropas från avatarskript. | Undvik anropet i den innehållstypen. Se [Behörigheter](permissions.md). |
| `CVR0104` | Information, varning | En del av ett API fungerar i den aktuella innehållstypen. Antingen behålls komponenten bara på spelarens egen avatar eller också fungerar bara vissa överlagringar av en medlem i props och avatarer (i en prop fungerar bara konstruktorn `new Texture2D(...)` med åtta argument). | Använd den överlagring som meddelandet anger eller räkna med att komponenten saknas i andra spelares kopior. |

Värdet på `success` i svaret blir false så fort någon av de två källorna rapporterar en diagnos med allvarlighetsgraden fel. CVR-kontrollerna läser en fil i taget. En typ som deklareras i ett annat skript ger därför `CVR0014` eller `CVR0015` om inte alla filer skickas tillsammans i `files`.

## Kompileringsfel i C# [#c-compiler-errors]

Diagnoserna från `roslyn` kommer från kompileringen av skriptet med CCK:s WASM-modul och motsvarar därför felen som Unity rapporterar vid CCK-bygget. Tabellen visar de vanligaste felen för skapare, med autentiska meddelanden från valideraren och orsakerna i ChilloutVR.

| Diagnoskod | Meddelande (förkortat) | Orsak i ChilloutVR | Åtgärd |
| --- | --- | --- | --- |
| `CS0260` | Missing partial modifier on declaration of type 'Hello'; another partial declaration of this type exists | CCK:s kodgenerator lägger till en andra `partial`-del i varje `WasmBehaviour` för serialisering och förmedling av händelser. | Skriv `public partial class Hello : WasmBehaviour`. |
| `CS1061` | 'Transform' does not contain a definition for 'positon' | Ett stavfel eller en medlem som saknas i CCK:s WASM-modul. Visas tillsammans med `CVR0013` och ett förslag. | Använd den föreslagna medlemmen eller kontrollera [Bindningsöversikten](api/bindings-surface.mdx). |
| `CS0117` | 'Networking' does not contain a definition for 'SendMesage' | En statisk medlem som saknas i CVR-API-typen. Visas tillsammans med `CVR0012`, som anger befintliga metoder. | Välj en av metoderna i meddelandet. |
| `CS0246` | The type or namespace name 'DoorController' could not be found | En `using` saknas eller typen deklareras i ett annat skript som inte ingick i kompileringen. | Lägg till `using`. Skicka alla skript i `files` till valideraren. Se i Unity till att det andra skriptet finns som en `WasmBehaviour` i hierarkin eller anges i `includedScripts` på `CCKWasmProjectDescriptor`. Hjälpklasser som inte är skriptkomponenter måste anges där. |
| `CS0103` | The name 'Application' does not exist in the current context | En variabel har inte deklarerats eller en Unity-typ saknas i adaptern. Unity-redigerarens egen kompilering godtar typen, men WASM-kompileringen gör det inte. För typer som saknas i sandlådan visas även `CVR0003`. | Deklarera variabeln eller byt till en typ som har en bindning. |
| `CS0029` | Cannot implicitly convert type 'string' to 'int' | Ett typfel som ofta beror på ett felaktigt antagande om en CVR-metods returtyp. | Kontrollera signaturen på sidan [CVR-API](api/cvr-bindings.md) och konvertera värdet explicit. |
| `CS0115` | 'Hello.Update()': no suitable method found to override | På en `WasmBehaviour` hittas Unity-händelsernas metoder via sina namn utan att behöva åsidosätta någon metod. | Ta bort `override` och skriv `void Update()`. |
| `CS7036` | There is no argument given that corresponds to the required parameter 'id' of 'MonoBehaviour.MonoBehaviour(long)' | Klassen ärver från `MonoBehaviour`, vars adapter saknar en parameterlös konstruktor. Visas tillsammans med `CVR0006`. Felet uppstår också för en typ med `[WasmSerialized]` vars enda konstruktor tar parametrar, eftersom den genererade koden anropar `new T()`. | Ärv från `WasmBehaviour` eller lägg till en publik parameterlös konstruktor i typen som serialiseras. |
| `CS0122` | 'Data.Data()' is inaccessible due to its protection level | En privat parameterlös konstruktor i en typ med `[WasmSerialized]`. Visas tillsammans med `WASM0001`. | Gör konstruktorn publik. |
| `WASM0001` | Class 'Hello' must have an accessible parameterless constructor | CCK:s kodgenerator rapporterar att den parameterlösa konstruktorn i en `WasmBehaviour` eller en typ med `[WasmSerialized]` inte är åtkomlig. Spelet skapar skriptkomponenter med `new T()`. | Ta bort konstruktorn eller gör den publik. Placera initieringskoden i `Awake` eller `Start` i stället för i konstruktorn. |

Varningar som `CS0169` (ett fält används aldrig) hindrar inte bygget. `WASM0001` är den enda diagnoskoden från kodgeneratorn i CCK:s WASM-modul 0.0.86.

## Byggfel i Unity [#build-errors-in-unity]

När innehåll byggs eller laddas upp samlar CCK in skripten, installerar vid behov verktygskedjan och kör `dotnet publish`. [Byggprocessen](build-pipeline.md) beskriver arbetsstegen och projektet som genereras. Här beskrivs vad som visas vid fel.

Förloppsindikatorn anger vilket steg som pågår. "Installing .NET SDK", "Installing WASI SDK" och "Installing CCK Wasm Module" visas vid nedladdningar som görs en gång till `ChilloutVR/CVRBuildTools/` under mappen för lokala programdata. "Compiling Wasm" tillsammans med "Compiling Scripts" innebär att kompileringen pågår, och "Importing Compiled Wasm Module" visas när den är klar.

CCK läser kompilatorns standardutdata och standardfel rad för rad. Rader som innehåller `: warning ` loggas som varningar. Rader som innehåller `: error ` loggas som fel oavsett diagnoskod, vilket omfattar `error CS`, `error NETSDK` och kodgeneratorns `error WASM0001`. Bygget avbryts om en felrad har påträffats eller om `dotnet publish` avslutas med en annan kod än 0. CCK kastar då `WasmCompilationException` med avslutskoden och alla utdatarader utom varningarna. Därefter visas dialogrutan "Script Compilation Failed" med texten "Check logs for more info." Orsaken framgår av de röda loggraderna och undantagstexten. Dialogrutan hänvisar bara till loggarna.

```text
<project>/Assets/Scripts/Door.cs(12,19): error CS1061: 'Transform' does not contain a definition for 'positon' and no accessible extension method 'positon' accepting a first argument of type 'Transform' could be found [<project>/Library/CCKWasmBuilds/<id>/WasmModule.csproj]
WasmCompilationException: Failed To Compile Wasm. dotnet publish exited with code <code>.
<every output line that is not a warning>
```

Slå upp diagnoskoden i tabellerna ovan eller klistra in skriptet i valideraren, som rapporterar samma fel med rad- och kolumnnummer.

Utdatarader som varken är varningar eller fel visas bara i Console om "Verbose Wasm Build" är aktiverat på fliken Settings i CCK:s kontrollpanel. Vid byggfel ingår de ändå i undantagstexten. Om kompileringen lyckas men `Assets/WasmModule.wasm` fortfarande saknas eller inte går att importera, avbryts bygget med ett `FileNotFoundException` som anger filnamnet.

Före CCK 4.0.3-Preview.2-WASM räknades bara rader med `error CS` och `error NETSDK` som fel, och CCK bortsåg från avslutskoden. Vid ett `WASM0001`-fel fortsatte bygget därför med den version av `Assets/WasmModule.wasm` som eventuellt redan fanns. Innehåll som byggts med en äldre CCK-version kan därmed ha en inaktuell modul eller sakna modul helt. Bygg om med aktuell CCK om en skriptändring inte får effekt i spelet eller om spelet loggar `No WasmModuleAsset found`.

Nedladdningsproblem visas som `Failed to install .NET SDK 10.0.100-preview.5.25277.114`, `Failed to install WASI SDK 25.0` eller `Failed to install latest CCK Wasm Module`, följt av undantaget (vanligen ett nätverksfel under nedladdningen) och samma dialogruta. Kontrollera att redigeraren kan nå `dot.net`, `github.com` och `files.chilloutvr.net` och bygg sedan igen. CCK kontrollerar avslutskoden från .NET-installationsskriptet och från anropet till `tar` som packar upp WASI SDK. Om något av kommandona misslyckas kastas ett undantag som återger kommandot, avslutskoden och utdatan. Om installationen fortfarande lämnar kvar en skadad mapp, ta bort `local-dotnet` under `CVRBuildTools` och bygg igen. Gör samma sak med `wasi-sdk` eller `CCKWasmModule` om någon av de mapparna är skadad. CCK installerar bara verktygskedjan i Unity-redigeraren på Windows och Linux. Om det första bygget fastnar eller ger `NETSDK1005`, se [avsnittet om byggfel i Felsökning](troubleshooting.md#build-time).

Vid bygget loggar CCK dessutom en rad med `[RewireUnityEvents]` för varje beständigt UnityEvent-anrop med ett skript som mål, exempelvis `Door.Open() -> TriggerScriptEvent`. Om en knapp inte får någon effekt, sök efter dess anropsmål i loggen. En rad som slutar med `-> no-op (disabled)` eller en varning med `Unhandled argument mode` förklarar varför. [Omkoppling av Unity-händelser](unity-events-rewiring.md) beskriver själva omkopplingen.

I CCK:s testläge körs modulen i redigeraren och dess meddelanden från `Debug.Log` visas i Unitys Console. Det fungerar för snabba kontroller, men bekräfta resultatet även i spelet eftersom ägarskap och åtkomstkontroller fungerar annorlunda där, särskilt för avatarskript (se [Behörigheter](permissions.md)). Dessutom använder fillagringen nyare kod än spelet ([Fillagring](file-storage.md#differences-in-the-current-game-build)).

## Felsökning i spelet [#runtime-debugging-in-the-game]

När innehållet finns i spelet hamnar allt som spelet och skriptet rapporterar i Unitys spellogg. [Spelloggar](/logs/) beskriver loggen i stort. Här behandlas de spår som WASM-skript lämnar i den.

### Sökväg till spelloggen [#where-the-log-is]

Den aktuella spelbuilden skriver `Player.log` till Unitys mapp för beständiga data, som för ChilloutVR är `ChilloutVR\ChilloutVR` under `AppData\LocalLow`. Spelets egna felmeddelanden anger sökvägen som `AppData\LocalLow\ChilloutVR\ChilloutVR\player.log`.

| System | Mapp |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux med Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` i Steam-biblioteket där spelet är installerat |

Varje gång spelet startas skapar Unity en ny `Player.log` och döper om den förra till `Player-prev.log`. Spara därför loggen före omstart. Efter en omstart finns sessionen där problemet uppstod i `Player-prev.log`. Efter ytterligare en omstart har den försvunnit.

### Åtkomst till loggmappen [#opening-the-logs-folder]

I huvudmenyn finns en knapp för att öppna loggmappen. Öppna Settings, välj kategorin Support och tryck på "Open Logs Folder". På Windows öppnas Utforskaren med `Player.log` markerad. Under Proton startar knappen Wines egen Utforskare, så det är inte säkert att skrivbordets filhanterare öppnas. Det är därför enklare att gå direkt till mappen ovan.

### Spelloggens format [#what-the-log-looks-like]

De rader som spelet självt loggar innehåller en tidsstämpel och namnet på metoden som skrev raden, exempelvis `2026-12-08 21:44:10 (WasmScriptingBridge.Initialize:36 | Info) Scene loaded, setting up Wasm scripting for all objects.` Rader från Unitys `Debug`-klass saknar tidsstämpel och följs ofta av några rader med stackspårning.

`Debug.Log`, `Debug.LogWarning` och `Debug.LogError` har bindningar för alla innehållstyper och skickar texten oförändrad till Unitys `Debug.Log`, `LogWarning` respektive `LogError`. Raden anger inte vilket skript som skrev den, så inled varje meddelande med en sökbar tagg, exempelvis `[Door]`. Logga gärna värdena som skriptets logik är beroende av (ägarkontext, spelar-ID:n och resultatet från `WorldPermissions.CurrentPermissions`) i stället för att bara ange att en viss rad nåtts.

När spelet nekar ett anrop eller anropet misslyckas loggas en rad med `threw ... dispatching to the wasm module to handle.` och undantaget överförs till skriptet. [Undantag i skriptet](#exceptions-in-your-script) visar hur det ser ut och hur undantaget kan fångas.

### Undantag i skriptet [#exceptions-in-your-script]

När spelet nekar ett Unity- eller CVR-anrop eller anropet misslyckas får loggen en rad som anger anropet och undantagstypen, följt av själva undantaget. Namnet är spelets interna beteckning för anropet. `FileStorage_fn_FileExists_1` motsvarar `FileStorage.FileExists` och `Transform_set_position_1` motsvarar skrivmetoden för `transform.position`.

```text
FileStorage_fn_FileExists_1 threw WasmAccessDeniedException, dispatching to the wasm module to handle.
WasmScripting.WasmAccessDeniedException: File Storage API is currently not permitted.
You must request permissions from the user and the user must accept.
```

Anropet kastar sedan ett undantag i skriptet. Vad `catch` tar emot beror på hur CCK byggde modulen.

| Build | Vad `catch` tar emot |
| --- | --- |
| Release: Build & Test och uppladdningar, om Enable Debugging inte är aktiverat | För varje undantag som spelet kastar tas ett `WasmScripting.WasmRemoteException` emot med spelets meddelande, oavsett vilken undantagstyp som står i loggen. Undantag som skriptets egen kod kastar behåller sina typer. |
| Debug: CCK:s testläge i Unity eller Enable Debugging på `CCKWasmProjectDescriptor` | Ett omslag kring varje undantag som kastas i skriptets kod, med det egentliga undantaget i `InnerException`. Omslagets eget `Message` ger ingen användbar information, och ett `catch` för en specifik typ matchar aldrig. |

Fånga därför `Exception` och läs `e.GetBaseException()`, som ger det egentliga undantaget i båda typerna av build.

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

Ange varken `WasmRemoteException` eller `WasmAccessDeniedException` i ett `catch`. Unity kompilerar också skripten mot CCK:s egen kopia av API:t, som saknar `WasmRemoteException`. Unitys kompilering misslyckas därför. Vid WASM-bygget ligger `WasmAccessDeniedException` inte i namnrymden `WasmScripting`, så i det fallet misslyckas CCK-bygget med `CS0246`.

En felsökningsbuild underlättar också felsökning av undantag som inte fångas. Det loggade felet anger det ursprungliga undantaget och vilka satser i skriptkoden som kördes på vägen dit, med filnamn och radnummer för varje sats. Aktivera Enable Debugging under felsökningen och stäng av det före uppladdning, eftersom en felsökningsbuild är ooptimerad och utför extra arbete kring varje sats.

Om inget i skriptkoden fångar ett undantag fångar skriptens körmiljö det i slutet av händelsen, loggar det som ett fel och låter innehållet fortsätta köras. För händelser som utlöses varje bildruta kan anrop till flera skriptkomponenter utebli. Varje aktiverad skriptkomponent får `Update` (och på samma sätt `LateUpdate`, `FixedUpdate` och händelserna efter respektive uppdateringsfas) under ett och samma pass, en i taget i en ordning som inte går att styra (se [Körordning](events.md#execution-order)). Ett undantag i en av dem avbryter passet, så de skriptkomponenter som ännu inte hunnit köras missar den bildrutan. Fånga undantag i kod som körs varje bildruta och gör anrop till spelet. Två fall avviker från detta. Undantag från `OnWorldPermissionsChanged` fångas inte automatiskt, så händelsen avbryts vid skriptet som kastade undantaget och loggen visar ett `TrapException` i stället för skriptets undantag (se [Världsbehörigheter](world-permissions.md#when-your-script-learns-the-answer)). Ett undantag i `OnAfterDeserialize`, en konstruktor eller en fältinitierare stoppar hela modulen (se [Skriptens körning](architecture.md#when-your-script-throws)).

### Sökbara loggmeddelanden [#log-lines-to-search-for]

| Sök efter | Betydelse | Åtgärd |
| --- | --- | --- |
| `Scene loaded, setting up Wasm scripting for all objects.` | Loggas för varje värld när den läses in, innan världens skript startar. | Om `World processing was done late` visas i stället, se den raden. |
| `Registering wasm for` | Spelet förbereder en prop eller avatar med skript. | Om raden saknas laddades propen eller avataren upp utan skript. |
| `No WasmModuleAsset found on` | Innehållet byggdes med skript men utan någon kompilerad modul, så inget av skripten körs. | Bygg om med aktuell CCK och åtgärda alla fel som rapporteras (se ovan). |
| `World processing was done late, WASM will not be available for this world.` | Spelet hoppade över skriptinitieringen för hela världen. | Orsaken ligger utanför skriptet. Anslut till världen igen. |
| `requires Self scope, the target object is ExternalContent` | `WasmAccessDeniedException`: skriptet skrev till ett objekt utanför den egna världen, propen eller avataren. | Ändra bara objekt inom skriptets eget innehåll. Se [Behörigheter](permissions.md). |
| `requires Self owner context, this script runs as Other` | Anropet fungerar bara på ägarens klient, exempelvis hos spelaren som spawnade propen. | Kontrollera först `WasmUtils.GetOwnerContext()` eller skicka ett nätverksmeddelande till ägaren. |
| `this script runs as None` | Ett avatarskript nådde en åtkomstkontroll. I den aktuella spelbuilden misslyckas alla sådana kontroller. | Begränsa avatarskriptets logik till anrop utan åtkomstkontroller eller flytta den till en prop eller värld. |
| `File Storage API is currently not permitted.` | En värld anropade `FileStorage` innan spelaren gav sitt godkännande. | Begär behörigheten med `WorldPermissions.Request` och invänta `OnWorldPermissionsChanged`. Se [Världsbehörigheter](world-permissions.md). |
| `only https protocol is allowed in http api` | En begäran om världsbehörighet angav en adress utan HTTPS. | Använd enbart adresser med `https://`. |
| `WasmVM threw a trap exception:` | Ett anrop avbröts medan innehållets skriptkomponenter skapades och deras fält återställdes. Innehållets skript markeras som kraschade och får inga fler händelser. | Läs meddelandet. Håll konstruktorer och fältinitierare korta. |
| `TrapException` | Ett anrop avbröts för att det överskred sin [beräkningsbudget](limits.md#compute-budget), för att skriptet stötte på ett allvarligt fel eller för att ett undantag lämnade `OnWorldPermissionsChanged` utan att fångas. Om beräkningsbudgeten tar slut mitt i skriptkoden återhämtar sig inte körningen. Varje efterföljande anrop till innehållet loggar samma typ av avbrott tills innehållet läses in på nytt. | Fördela krävande arbete över flera bildrutor och fånga undantag i `OnWorldPermissionsChanged`. |
| `threw NullReferenceException` | Skriptet anropade en medlem på ett objekt som redan har förstörts. | Kontrollera `obj == null` (eller `obj.IsDestroyed()`) innan en sparad referens används. |
| `InvalidOperationException` med `capped at 1000`, `must be a finite number`, `Uninitialized texture creation is not allowed`, `Texture dimensions are out of range` eller `Global shader properties must use an id` | En skyddskontroll underkände argumenten. | Använd argument som uppfyller [skyddskontrollernas krav](limits.md#guards). |
| `NotImplementedException` | Anropet finns men saknar implementation i den här builden, exempelvis `World.Name` eller `Player.SetOriginPosition`. | Välj en annan lösning. Se [CVR-API](api/cvr-bindings.md). |
| `Purposely crashing the WasmVM.` | Skriptet anropade `CVRUtils.CrashVM()`, som stoppar innehållets skript. | Förväntat om avbrottet var avsiktligt. |
| `No WasmBehaviour Exists With Id:` | Innehållet efterfrågade en skriptkomponent som inte finns i modulen, oftast för att modulen är äldre än scenen. | Bygg om så att modulen motsvarar innehållet. |
| `Destroying the wrapper.` | Det gick inte att skapa en instans av ett objekt med skript, så spelet tog bort objektet. | Läs undantaget på följande rad. |
| `Failed to stub unresolved import` | Spelet kunde inte förbereda ett av anropen som modulen använder. | Bygg om med aktuell CCK. |
| `Failed to load cached Wasm module` eller `Failed to cache Wasm module for asset` | Felet gäller enbart modulcachen. Modulen kompileras i stället från innehållspaketet. | Ofarligt i sig. |
| `[Outbound] Dropped` | Ett undantag kastades när ett meddelandepaket skulle skickas, och nätverksmeddelandena gick förlorade. | Skicka mindre mängder. Se [Nätverk](networking.md). |

Vissa fel lämnar inga spår i loggen. Anrop som bara fungerar i världar får ingen effekt i props eller avatarer. Nätverksmeddelanden som överskrider 8113 byte eller inte ryms i kön på 256 KB kasseras utan att loggas. En metod som är mål för en UnityEvent men saknar `[ExternallyVisible]` anropas aldrig, och det rapporteras inte heller någonstans om spelaren ignorerar en behörighetsbegäran. I dessa fall återstår valideraren och skriptets egna taggade meddelanden från `Debug.Log`.

## För AI-assistenter [#for-ai-assistants]

Följ dessa steg varje gång en AI-assistent skriver ChilloutVR-skript åt en användare.

1. Fråga vilken innehållstyp skriptet ska användas i eller utgå från uppgiften om det framgår där. Innehållstypen (värld, prop eller avatar) avgör vilka API:er som fungerar.
2. Skriv skriptet med enbart dokumenterade API:er. Kontrollera varje CVR- och Unity-medlem i [Bindningsöversikten](api/bindings-surface.mdx), [CVR-API](api/cvr-bindings.md) eller valideraren. Hitta inte på API:er, överlagringar eller hjälpmetoder.
3. Kontrollera skriptet om cvr.wiki är tillgängligt. Anropa verktyget `validate_script` på MCP-servern `https://cvr.wiki/api/mcp` eller skicka `POST https://cvr.wiki/api/validate` med ett `User-Agent` som identifierar klienten. Ange innehållstypen i `target`. Skicka skript som refererar till varandra tillsammans i `files`. Åtgärda varje diagnos med allvarlighetsgraden fel och upprepa kontrollen tills `success` är true. Om `compiler` är `unavailable`, ange att C#-kompileringen inte kunde kontrolleras.
4. Avstå från upprepade försök om cvr.wiki inte är tillgängligt. Många AI-sandlådor tillåter endast vissa webbplatser, så begäran kan misslyckas innan den lämnar körmiljön. Ge användaren skriptet och be användaren klistra in det i [Skriptvalideraren](validator.mdx) och skicka de fel som visas. På claude.ai kan användaren i stället lägga till `cvr.wiki` i listan över tillåtna domäner i inställningarna eller lägga till `https://cvr.wiki/api/mcp` som en anpassad anslutning.
5. Läs även varningarna. `CVR0101`, `CVR0102` och `CVR0103` innebär att skriptet går att kompilera men inte får någon effekt eller ger fel i en viss innehållstyp. `CVR0018` och `CVR0021` pekar på saknade `[ExternallyVisible]`.
6. Utgå från `summary` och informera användaren om vilka innehållstyper skriptet fungerar i och vad det kräver i Inspector (kopplingar för UnityEvent, `includedScripts` och världsbehörigheter).

När användaren rapporterar att skriptet går att kompilera men inte fungerar i spelet, begär loggen för att fastställa orsaken.

1. Fråga vilken innehållstyp skriptet finns i (värld, prop eller avatar), om användaren äger innehållet (har spawnat propen eller laddat upp världen), vad användaren förväntade sig och vad som faktiskt hände.
2. Ge användaren instruktioner för att hämta loggen med hjälp av meddelandet nedan.
3. Sök i loggen efter raderna i [tabellen ovan](#log-lines-to-search-for), taggarna för skriptets egna `Debug.Log`-meddelanden och skriptets klass- och metodnamn.
4. Lägg till taggade `Debug.Log`-rader kring koden som inte fungerar om loggen inte ger några ledtrådar. Validera skriptet igen och be om en ny logg.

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

En lyckad kompilering räcker inte som bekräftelse på att skriptet fungerar, eftersom valideraren saknar tillgång till scenen, kopplingarna i Inspector och de andra spelarna. Rekommendera bara API:er som har hittats i Bindningsöversikten eller valideraren och citera enbart de relevanta loggraderna i svaret till användaren.

## Vidare läsning [#related]

På sidan [Skriptvalideraren](validator.mdx) finns redigeraren och dess API-referens. [Felsökning](troubleshooting.md) ordnar vanliga fel efter symtom, medan [Byggprocessen](build-pipeline.md) beskriver hur bygget går till. Reglerna vid körning som förklarar loggraderna finns i [Begränsningar](limits.md), [Behörigheter](permissions.md), [Modulens livscykel](runtime-lifecycle.md) och [Nätverk](networking.md). På sidan [AI-stöd för WASM-skript](ai-assisted-authoring.md) finns instruktioner för AI-verktyg.
