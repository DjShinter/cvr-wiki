---
title: Felsökning
description: Så känner du igen och åtgärdar de vanligaste byggfelen och körfelen i WASM-skript för CVR.
tags: [wasm, troubleshooting]
sourceHash: "9e8248ab9852"
---

Här hittar du vanliga fel i WASM-skript för CVR, hur de märks, varför de uppstår och vad du kan ändra. Felen är grupperade efter var de märks, från bygge i Unity och publicering med CCK till körning i CVR och logikproblem med behörigheter, serialisering, nätverk och fillagring.

I [Kompileringsfel och felsökning](errors-and-debugging.md) hittar du validerarens diagnoskoder, vanliga orsaker till kompileringsfel i ChilloutVR och vilka rader du ska leta efter i spelloggen.

## Vid bygget

### Första CCK-bygget fastnar på "Installing..."

Förloppsindikatorn står kvar på "Installing .NET SDK" eller "Installing WASI SDK" i flera minuter vid första bygget. Då hämtar CCK .NET SDK, WASI SDK och CCK:s WASM-modul till `ChilloutVR/CVRBuildTools/` i den lokala mappen för programdata. Låt hämtningen bli klar första gången, så återanvänds filerna vid nästa bygge. Om hämtningen verkligen har fastnat, ta bort de ofullständiga mapparna `local-dotnet/` och `wasi-sdk/` och försök igen. Då hämtar `WasmBuildUtility.EnsureDotnetInstalled` dem på nytt.

### `error CS0103` i en underklass till WasmBehaviour

Unitys Console visar `The name 'Foo' does not exist in the current context` för en typ som du har importerat. När WASM-modulen publiceras använder `Microsoft.NET.Sdk` CCK-modulens adapterassemblyn och får därmed bara tillgång till en del av typerna i Unitys `UnityEngine`-DLL. En typ som `UnityEngine.Application` kan därför fungera när Unity kompilerar i redigeraren men ge fel vid publiceringen med dotnet. Ta bort referensen eller byt till ett alternativ som har en bindning. [API:er som saknas](api/not-exposed.md) listar vad som saknas.

### `error NETSDK1005` när inget målramverk matchar

Om dotnet klagar på målramverket vid publicering har du en annan version än den som låsts i `WasmBuildUtility.DotnetVersion` (`10.0.100-preview.5.25277.114` i aktuell CCK). Ta bort mappen `local-dotnet` i `CVRBuildTools` och bygg igen. Bygget installerar då den version som behövs.

### `WasmCompilationException: Failed To Compile Wasm`

CCK-bygget avbryts med det här undantaget och en eller flera rader med `error` strax ovanför, oftast `error CS*`. Undantagstexten innehåller också returkoden från `dotnet publish` och upprepar alla utdatarader utom varningarna. Skriptet har kompileringsfel på WASM-sidan. Bläddra upp till felraderna i Unitys Console och rätta dem. Vanliga orsaker är anrop till ett API som saknar bindning (se ovan), en generisk metod som kräver reflektion och därför inte kan lösas med `IlcDisableReflection=true`, eller `async void`-metoder som returnerar en `Task` utanför räckvidden för `Update` eller en händelsehanterare.

### ILC klagar på reflektion

Varningarna `IL2026`, `IL3050` eller `IL3002` om "Using dynamic code" behandlas som fel. Något i koden behöver reflektion vid körtid. Projektfilen innehåller som standard `<IlcDisableReflection>true</IlcDisableReflection>`. Försök ta bort reflektionen, eftersom Unity-bindningarna nästan aldrig behöver den. Du kan också sätta `CCKWasmProjectDescriptor.enableReflection = true`, men då blir modulen betydligt större.

## Fel vid körtid som syns i CVR-loggen

Varje gång en bindning skickar ett undantag vidare till ditt skript skriver värden också `<import> threw <Type>, dispatching to the wasm module to handle.` i CVR-loggen. Där ser du importens namn, till exempel `Transform_set_position_1`.

### `WasmAccessDeniedException: X requires Self scope, the target object is ExternalContent.`

Du har försökt skriva till ett objekt utanför din innehållsrot, till exempel en annan spelares avatar eller ett objekt i världen från ett propskript. Du kan läsa från externa objekt. För att skriva behöver du en referens till ett barnobjekt under din egen rot. Om målets åtkomstomfång är `None` hör objektet till en prefabresurs. Använd då en instans i scenen.

### `WasmAccessDeniedException: X requires Self owner context, this script runs as Other.`

Anropet fungerar bara på klienten som äger innehållet. För en prop är det spelaren som spawnade den. Ett exempel är `Prop.Destroy`. Kontrollera `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` före anropet eller skicka ett nätverksmeddelande och låt ägaren göra anropet.

### Alla Unity-anrop kastar undantag i ett avatarskript

Ett avatarskript kastar `WasmAccessDeniedException` med texten "this script runs as None", även vid läsning av till exempel `transform.position`. Samma skript fungerar i CCK:s testläge och i props. Klienten ger avatarers rotobjekt objektkontext och ägarkontext `None`. Ingen åtkomstmask accepterar `None` (se [Behörigheter](permissions.md#layer-2-the-script-context)). Det går inte att rätta till det här från skriptet i det aktuella bygget. Begränsa avatarlogiken till anrop som saknar åtkomstkontroll eller flytta den till en prop eller värld.

### Skriptet gör ingenting och loggen är tom

Anropet har ingen effekt och loggen visar ingenting. Här är de vanligaste orsakerna.

| Orsak | Kontroll |
| --- | --- |
| Funktionen fungerar bara i världar och skriptet körs i en prop eller avatar. Funktionen saknas i prop-länkaren, så importen fick en tom stubb. | Se [Bindningsöversikten](api/bindings-surface.mdx) och [Arkitektur](architecture.md#what-only-the-world-linker-has). |
| Funktionen saknar helt bindning i den här klienten. | Leta efter typens bindningsklass i spelet, till exempel `WasmScripting.Bindings.UnityEngine.TransformLinks`, eller bland CVR:s bindningsklasser, som `PlayerBindings`. |
| Bara vissa överlagringar är bundna för props och avatarer och du anropade en annan. I det aktuella spelbygget finns ingen medlem med den uppdelningen, så det här blir bara aktuellt om ett framtida bygge inför den. | Etiketten på medlemmens sida i [typreferensen](api/types/) anger vilken överlagring som fungerar. |
| CCK-modulen deklarerar API:t men spelet har ingen bindning för det (`CVR.CVRClone`). | Se [API:er som saknas](api/not-exposed.md#in-the-module-but-not-callable). |
| Ett anrop till en stubb gav tillbaka ett objekt. Stubben returnerar handtaget `0`, som inte är null. Nullkontrollen släpper därför igenom det, och nästa anrop misslyckas eller påverkar ett annat objekt. | Kontrollera innehållstypen före anropet. En kontroll av returvärdet räcker inte. |
| Händelsemetodens namn stämmer inte exakt med `UnityEvents` eller `GameEvents`. | Använd `OnWorldPermissionsChanged` i stället för `OnPermissionsResult`. |
| Ett beständigt anrop via UnityEvent kopplades aldrig om. | Kontrollera att målet är en underklass till `WasmBehaviour` och bygg om. |
| En skyddskontroll begränsade värdet. Till exempel utelämnar `Light.cullingMask` lager 13 till 15, och skuggavståndet har en gräns. | Se [Begränsningar](limits.md#guards). |

Jämför dina händelsenamn med uppräkningstyperna `WasmScripting.Enums.UnityEvents` och `GameEvents` och dina anrop med bindningslistorna. Lägg kod som bara fungerar i världar inom `#if CVR_SCRIPTING_CONTEXT_WORLD`.

### `TrapException` i loggen

Anropet överskred beräkningsbudgeten eller så avbröts körningen i modulen av en WASM-trap, till exempel vid minnesåtkomst utanför tillåtet intervall, en instruktion som markerar kod som onåbar eller ett ohanterat undantag i modulen. Om det sker under inläsningen eller när en skriptkomponent skapas markeras den virtuella maskinen som kraschad. Då körs inga fler händelser. Om det sker i en senare händelse loggas felet och den virtuella maskinen fortsätter köra. En budgetöverskridning i `Update` kan därför upprepas varje bildruta.

Fördela tungt arbete över flera bildrutor, undvik långa loopar över spelare eller scenobjekt och fånga förväntade undantag i dina hanterare. Props och avatarer får högst 50 ms beräkningstid per anrop och 50 ms per sekund. För världar gäller 200 ms per anrop och 200 ms per sekund (se [Begränsningar](limits.md#compute-budget)).

### `InvalidOperationException` från ett anrop för texturer, shaders eller fysik

En skyddskontroll avvisade argumenten. Kontrollerna stoppar texturer som överskrider 16384 pixlar eller 1 GiB, oinitierade texturer, globala shaderegenskaper utan prefixet `_CCK`, `_AudioTexture` eller `_Udon`, gravitation över 1000 och värden som inte är ändliga. Håll dig inom värdena i [Begränsningar](limits.md#guards).

### `OnWorldPermissionsChanged` körs aldrig

Användaren ändrar en behörighet i CVR:s gränssnitt och skriptet reagerar inte. Antingen stämmer metodnamnet inte exakt med uppräkningsvärdet, eller så är metoden statisk eller har parametrar. Privata metoder fungerar eftersom sökningen använder `BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic`. Händelsen kräver en metod utan parametrar. Kontrollera att signaturen är exakt `void OnWorldPermissionsChanged()`.

## Beteendet ändras utan felmeddelande efter ombygge

### Ett publikt fält återställs efter ombygge

Ett värde som du ställt in i Unitys Inspector återgår till standardvärdet efter ett CCK-bygge. Fältet är `public` men har en typ som saknar stöd, eller så saknar klassen `[WasmSerialized]`. Byt till en typ som stöds (se [Serialisering](serialization.md)) eller lägg till `[WasmSerialized]` på klassen om du har skrivit typen själv.

### Ett privat fält återställs vid varje inläsning

En privat räknare eller cache som ska behålla sitt värde när skriptet laddas om börjar på 0 igen. Privata fält serialiseras bara om du anger det. Lägg till `[WasmSerialized]` på fältet.

### Ett publikt fält behåller sitt värde oväntat

Gränssnittets tillstånd eller en felsökningsräknare återställs aldrig, eftersom publika fält serialiseras som standard. Lägg till `[NonWasmSerialized]` på fältet.

## Nätverk

### `Networking.SendMessage` misslyckas utan felmeddelande

Du anropar `Networking.SendMessage(...)` men ingen annan klient får meddelandet. Meddelandedata kan vara större än 8113 byte eller kön kan överstiga 256 KB. I båda fallen returnerar `Networking.WillMessageBeDropped(size)` true. Du kan också ha förbrukat budgeten för sändningstoppar. Kontrollera `Networking.NetworkCloggedPercentage()` och skicka mer sällan så länge värdet är högt. Alla ID:n i `playerIds` kan tillhöra spelare som lämnat eller bara peka på dig själv. Om du väntar dig att få ditt eget utskick måste du ange `loopback: true`.

Dela upp meddelandedata, skicka mer sällan eller uppdatera spelarlistan, beroende på orsaken. [Nätverk](networking.md) beskriver alla regler för när meddelanden kasseras.

### Händelsehanterare körs på fel klient

Logik som ska köras på en klient körs på alla eller ingen. Varje klient kör samma skript och din kod avgör vem som har skrivrätt. Om du använder villkoret `Networking.GetInstanceOwner() == LocalPlayer.PlayerObject` körs logiken aldrig. I det aktuella spelbygget är `GetInstanceOwner()` en platshållare som inte returnerar någon verklig spelare, så jämförelsen blir falsk på alla klienter.

Låt varje klient hämta spelaren med lägst nätverks-ID från `Player.GetAllPlayers()`. Alla får samma svar. Avbryt anropet direkt om spelaren skiljer sig från `LocalPlayer.PlayerObject`. När du tar emot tillstånd godtar du det bara från den spelaren. [Nätverk](networking.md#authority-patterns) visar hjälpfunktionen och hur du hanterar spelare som ansluter eller lämnar. Använd villkoret `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` i en prop så att spelaren som spawnade den får skrivrätt.

## Fillagring

### Anrop till `FileStorage` kastar undantag eller gör ingenting

I props och avatarer finns bara tomma stubbar som inte kastar undantag. I världar kastar funktionerna undantag med texten "File Storage API is currently not permitted." tills användaren godkänner `FileStorageApiAllowed`.

Flytta fillagringen från avatar- eller propskriptet till ett världsskript och låt det avgöra vilken klient som ska spara. I världsskriptet anropar du `WorldPermissions.Request(...)` en gång i `Start` och anropar sedan `FileStorage` bara om `CurrentPermissions.FileStorageApiAllowed` tillåter det.

### Första sparningen kastar `ArgumentNullException`

Användaren har godkänt fillagring, men skrivning till en fil som ännu inte finns kastar `ArgumentNullException`. Detsamma händer med `ReadFile`, `GetFileSize` och `DeleteFile` om filnamnet saknas. I det aktuella spelbygget ger en sökning på ett filnamn som saknas inget resultat förrän användaren också godkänner `FileStorageReadRawFiles`. Begär `FileStorageReadRawFiles = true` tillsammans med `FileStorageApiAllowed` och kontrollera `FileExists` före läsning. Problemet syns inte i CCK:s testläge i redigeraren, eftersom CCK 4.0.3-Preview.2-WASM har nyare kod för fillagring än spelbygget. [Fillagring](file-storage.md#differences-in-the-current-game-build) listar skillnaderna.

### Lagringskvoten har nåtts

Skrivningar börjar misslyckas när världen närmar sig sin lagringskvot. Skrivningen skulle öka det totala antalet byte i världens mapp `LocalStorage` över `FileStorageStorageLimit`, eller så finns redan 1000 filer. Ta bort filer före skrivning eller begär en högre kvot genom att anropa `WorldPermissions.Request` igen med ett högre värde för `FileStorageStorageLimit`.

## Omkoppling av Unity-händelser

### Ett beständigt anrop når inte skriptet

Knappen i Unity utlöser händelsen men metoden körs inte i WASM. Här är de vanligaste orsakerna.

| Orsak | Åtgärd |
| --- | --- |
| Målet för det beständiga anropet har fortfarande typen `WasmBehaviour`. Efter bygget ska målet i Inspector ha typen `WasmRuntimeBehaviour`. | Bygg om med CCK för att köra omkopplingen igen. |
| Metoden i skriptet saknar `public`. Omkopplingen förutsätter publika metoder. | Gör metoden publik. |
| Du använder en metod med flera parametrar. Omkopplingen stöder bara metoder med ett argument eller utan argument. | Packa flera argument i en struktur och skicka den i ett enda argument som en sträng eller som byte. |

## Be om hjälp

När du rapporterar ett fel, ange versionerna av CCK och Unity, vilka inställningar du valt i `CCKWasmProjectDescriptor` och den exakta felraden. För byggfel hittar du den i Unitys Console och för körfel i `Player.log`. [Kompileringsfel och felsökning](errors-and-debugging.md#where-the-log-is) visar var loggen finns. Bifoga gärna ett så litet skript som möjligt som återskapar felet, helst med en diff mot ett av [exemplen](/wasm/examples/).

## Relaterat

[Behörigheter](permissions.md) beskriver de olika länkarna och åtkomstkontrollerna. I [Världsbehörigheter](world-permissions.md) ser du hur du begär en behörighet och hur användaren godkänner den. [Omkoppling av Unity-händelser](unity-events-rewiring.md) visar hur beständiga anrop kopplas om.
