---
title: Felsökning
description: Vanliga byggfel och körfel i WASM-skript för CVR, med symtom och åtgärder.
tags: [wasm, troubleshooting]
sourceHash: "46b629471d2f"
---

De vanligaste felen i WASM-skript för CVR beskrivs här utifrån hur de märks, varför de uppstår och vad som behöver ändras. Avsnitten omfattar fel vid bygge i Unity och publicering med CCK, körfel i CVR samt logikfel som rör behörigheter, serialisering, nätverk och fillagring.

I [Kompileringsfel och felsökning](errors-and-debugging.md) finns validerarens samtliga diagnoskoder, C#-kompilatorns felmeddelanden och deras orsaker i ChilloutVR samt uppgifter om var spelloggen finns och vilka rader som är relevanta.

## Byggfel [#build-time]

### Varför verkar det första CCK-bygget fastna vid "Installing..."? [#first-cck-build-hangs-at-installing]

Vid det första bygget kan förloppsindikatorn stå kvar på "Installing .NET SDK" eller "Installing WASI SDK" i flera minuter. CCK hämtar då .NET SDK, WASI SDK och CCK:s WASM-modul till `ChilloutVR/CVRBuildTools/` i den lokala mappen för programdata, så det är normalt att det tar en stund. När hämtningen har slutförts återanvänds filerna vid senare byggen. Om hämtningen har fastnat kan de ofullständiga mapparna `local-dotnet/` och `wasi-sdk/` tas bort. Vid nästa försök hämtar `WasmBuildUtility.EnsureDotnetInstalled` filerna på nytt.

### Varför visas `error CS0103` i en underklass till WasmBehaviour? [#error-cs0103-inside-a-wasmbehaviour-subclass]

I Unitys Console visas `The name 'Foo' does not exist in the current context` trots att typen är importerad. När WASM-modulen publiceras använder `Microsoft.NET.Sdk` CCK-modulens adapterassemblyn, som bara täcker en del av Unitys fullständiga `UnityEngine`-DLL. Kod som använder exempelvis `UnityEngine.Application` kan därför gå igenom kompileringen i Unity-redigeraren och ändå ge fel när dotnet publicerar modulen. Referensen behöver tas bort eller ersättas med ett alternativ som har en bindning. Tillgängligheten för olika API:er beskrivs i [API:er som saknas](api/not-exposed.md).

### Varför visas `error NETSDK1005` om att inget målramverk matchar? [#error-netsdk1005-no-matching-frameworks]

Om dotnet rapporterar att målramverket saknas vid publicering avviker den installerade versionen från den som anges i `WasmBuildUtility.DotnetVersion` (`10.0.100-preview.5.25277.114` i den aktuella CCK-versionen). Om mappen `local-dotnet` i `CVRBuildTools` tas bort installerar byggprocessen rätt version nästa gång den körs.

### Varför uppstår `WasmCompilationException: Failed To Compile Wasm`? [#wasmcompilationexception-failed-to-compile-wasm]

När CCK avbryter bygget med det här undantaget står en eller flera rader med `error` strax ovanför i Console, oftast `error CS*`. Undantagstexten anger också avslutskoden från `dotnet publish` och återger alla utdatarader förutom varningarna. Skriptet gick inte att kompilera till WASM, och de föregående felraderna i Unitys Console visar vad som behöver rättas. Vanliga orsaker är anrop till API:er som saknar bindning (se ovan), generiska metoder som kräver reflektion och därför inte kan lösas med `IlcDisableReflection=true`, eller att `async void`-metoder returnerar en `Task` utanför ramen för anropet till `Update` eller en händelsehanterare.

### Varför rapporterar ILC fel om reflektion? [#ilc-complains-about-reflection]

Varningar om "Using dynamic code" med koderna `IL2026`, `IL3050` eller `IL3002` behandlas som fel. Koden behöver reflektion vid körning, men projektfilens standardinställning `<IlcDisableReflection>true</IlcDisableReflection>` stänger av den. Reflektionen bör i första hand tas bort, eftersom Unity-bindningarna nästan aldrig behöver den. Det går även att aktivera reflektion med `CCKWasmProjectDescriptor.enableReflection = true`, vilket gör modulen betydligt större.

## Körfel i CVR-loggen [#runtime-errors-visible-in-the-cvr-log]

När en bindning skickar vidare ett undantag till skriptet skriver värden också `<import> threw <Type>, dispatching to the wasm module to handle.` i CVR-loggen. På den raden står importens namn, exempelvis `Transform_set_position_1`.

### Varför visas `WasmAccessDeniedException: X requires Self scope, the target object is ExternalContent.`? [#wasmaccessdeniedexception-x-requires-self-scope-the-target-object-is-externalcontent]

Skriptet har försökt skriva till ett objekt utanför det egna innehållet, exempelvis till en annan spelares avatar eller från ett propskript till ett objekt i världen. Skriptet kan läsa från externa objekt, medan skrivning kräver en referens till ett barnobjekt under det egna rotobjektet. Om målets åtkomstomfång är `None` tillhör objektet en prefabresurs, och anropet behöver i stället en referens till en instans i scenen.

### Varför visas `WasmAccessDeniedException: X requires Self owner context, this script runs as Other.`? [#wasmaccessdeniedexception-x-requires-self-owner-context-this-script-runs-as-other]

Anrop som `Prop.Destroy` fungerar bara på klienten som äger innehållet. För en prop är det klienten för spelaren som spawnade den. Skriptet kan antingen kontrollera `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` före anropet eller skicka ett nätverksmeddelande så att ägarens klient gör anropet.

### Varför kastar alla Unity-anrop undantag i ett avatarskript? [#every-unity-call-throws-in-an-avatar-script]

Ett avatarskript kan kasta `WasmAccessDeniedException` med texten "this script runs as None" även när det bara läser en egenskap som `transform.position`. Samma skript fungerar i CCK:s testläge och på props. Orsaken är att klienten tilldelar avatarens rotobjekt `None` som både objektkontext och ägarkontext och att `None` inte godtas av någon åtkomstmask. [Behörigheter](permissions.md#layer-2-the-script-context) beskriver hur kontrollen fungerar. I den aktuella spelbuilden går det inte att lösa problemet från skriptet, så avatarlogiken behöver begränsas till anrop utan åtkomstkontroll eller flyttas till en prop eller värld.

### Varför får anropet ingen effekt och varför loggas inget? [#the-script-silently-does-nothing]

När anropet varken får någon effekt eller ger en loggrad beror det oftast på någon av följande orsaker.

| Orsak | Kontroll |
| --- | --- |
| Skriptet körs på en prop eller avatar, men funktionen är bara tillgänglig i världar. Eftersom proplänkaren saknar funktionen har importen ersatts med en tom stubb. | Tillgängliga bindningar beskrivs i [Bindningsöversikten](api/bindings-surface.mdx) och [Arkitektur](architecture.md#what-only-the-world-linker-has). |
| Funktionen saknar helt bindning i den aktuella klienten. | Sök efter bindningen i spelets bindningsklass för typen, till exempel `WasmScripting.Bindings.UnityEngine.TransformLinks`, i kompatibilitetsklassen `WasmScripting.Bindings.Legacy2022.Legacy2022Links` eller bland CVR:s egna bindningsklasser, däribland `PlayerBindings`. |
| Anropet använder en överlagring som saknar bindning för props och avatarer, medan andra överlagringar har stöd. I den aktuella spelbuilden gäller det `new Texture2D(...)` och `Graphics.DrawMeshInstanced`. För respektive medlem får props bara den överlagring som kompatibilitetsimporterna för Unity 2022 lägger till. | Etiketten på medlemmens sida i [typreferensen](api/types/) anger vilken överlagring som fungerar. |
| API:t deklareras i CCK-modulen men saknar bindning i spelet (`CVR.CVRClone`). | Sådana API:er listas under [API:er som saknas](api/not-exposed.md#in-the-module-but-not-callable). |
| Ett anrop till en stubb returnerade ett objekt. Handtaget `0` från stubben passerar nullkontrollen eftersom det inte är null. Nästa anrop med handtaget misslyckas eller påverkar ett annat objekt. | Det är innehållstypen som behöver kontrolleras före anropet. Returvärdet räcker inte som kontroll. |
| Händelsemetodens namn avviker från namnet i `UnityEvents` eller `GameEvents`. | Rätt namn är `OnWorldPermissionsChanged` i stället för `OnPermissionsResult`. |
| Ett beständigt anrop via Unity-händelsen har inte kopplats om. | Målet ska vara en underklass till `WasmBehaviour`. Omkopplingen körs på nytt när skriptet byggs om. |
| En skyddskontroll har begränsat värdet. Exempelvis rensar `Light.cullingMask` bort lager 13 till 15, och skuggavståndet begränsas till det tillåtna intervallet. | Skyddskontrollerna beskrivs i [Begränsningar](limits.md#guards). |

Händelsemetodernas namn ska stämma överens med uppräkningstyperna `WasmScripting.Enums.UnityEvents` och `GameEvents`, och anropen ska motsvara posterna i bindningslistorna. Kod som bara fungerar i världar omges av `#if CVR_SCRIPTING_CONTEXT_WORLD`.

### Varför visas `TrapException` i loggen? [#trapexception-in-the-log]

Antingen har anropet överskridit beräkningsbudgeten eller så har en WASM-trap avbrutit körningen i modulen, exempelvis vid minnesåtkomst utanför det tillåtna intervallet, vid en instruktion som markerar kod som onåbar eller vid ett ohanterat undantag i modulen. Sker avbrottet under inläsningen eller när en skriptkomponent skapas markeras den virtuella maskinen som kraschad, vilket innebär att inga fler händelser körs. Vid en senare händelse loggas felet medan den virtuella maskinen fortsätter att köra. En budgetöverskridning i `Update` upprepas därför varje bildruta.

Fördela tunga beräkningar över flera bildrutor, undvik långa loopar över spelare eller scenobjekt och fånga förväntade undantag i händelsehanterarna. Props och avatarer får högst 50 ms beräkningstid per anrop och 50 ms per sekund, medan världar får 200 ms per anrop och 200 ms per sekund. Budgeten beskrivs i [Begränsningar](limits.md#compute-budget).

### Varför kastar ett textur-, shader- eller fysikanrop `InvalidOperationException`? [#invalidoperationexception-from-a-texture-shader-or-physics-call]

En skyddskontroll har avvisat argumenten. Kontrollerna stoppar oinitierade texturer och texturer som överskrider 16 384 pixlar eller 1 GiB. De avvisar också globala shaderegenskaper som saknar något av prefixen `_CCK`, `_AudioTexture` eller `_Udon`, samt gravitationsvärden över 1 000 och värden som inte är ändliga. Tillåtna värden anges i [Begränsningar](limits.md#guards).

### Varför utlöses aldrig `OnWorldPermissionsChanged`? [#onworldpermissionschanged-never-fires]

Om skriptet inte reagerar när användaren ändrar en behörighet i CVR:s gränssnitt kan metodnamnet avvika från uppräkningsvärdet, eller så är metoden statisk eller har parametrar. En privat metod fungerar eftersom sökningen använder `BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic`. För att händelsen ska nå skriptet måste metoden vara parameterlös och ha exakt signaturen `void OnWorldPermissionsChanged()`.

## Ändrat beteende utan felmeddelande efter ombygge [#runtime-silent-behaviour-changes-after-rebuild]

### Varför återställs ett publikt fält efter ombygge? [#public-field-reset-after-rebuild]

Ett värde som angetts i Unitys Inspector återgår till standardvärdet efter ett bygge med CCK. Antingen är fältet `public` men har en typ som saknar stöd, eller så saknar klassen som innehåller fältet attributet `[WasmSerialized]`. Fältet kan bytas till en typ som stöds enligt [Serialisering](serialization.md). För en egendefinierad typ kan `[WasmSerialized]` i stället läggas till på klassen.

### Varför återställs ett privat fält varje gång skriptet läses in? [#private-field-resets-on-every-load]

En privat räknare eller cache som ska behålla sitt värde börjar om på 0 när skriptet läses in på nytt. Privata fält undantas som standard från serialisering, så fältet behöver märkas med `[WasmSerialized]` för att värdet ska bevaras.

### Varför behåller ett publikt fält sitt värde trots att det ska återställas? [#public-field-unexpectedly-persists]

Gränssnittets tillstånd eller en felsökningsräknare kan finnas kvar eftersom publika fält serialiseras som standard. Med `[NonWasmSerialized]` undantas fältet från serialisering.

## Nätverk [#networking]

### Varför misslyckas `Networking.SendMessage` utan felmeddelande? [#networkingsendmessage-silently-fails]

Om ingen annan klient tar emot meddelandet från `Networking.SendMessage(...)` kan det bero på att meddelandedata överstiger 8 113 byte eller att utskicket skulle få kön att överstiga 256 KB. I båda fallen returnerar `Networking.WillMessageBeDropped(size)` true. En annan möjlig orsak är att budgeten för sändningstoppar är förbrukad. Det framgår av `Networking.NetworkCloggedPercentage()`, och så länge värdet är högt behöver skriptet sänka sändningstakten. Samtliga ID:n i `playerIds` kan också tillhöra spelare som har lämnat instansen, eller enbart den lokala spelaren. För att den sändande klienten ska ta emot sitt eget utskick krävs `loopback: true`.

Beroende på orsaken kan meddelandedata delas upp i mindre delar, utskicken glesas ut eller spelarlistan uppdateras. [Nätverk](networking.md) beskriver samtliga regler för när meddelanden kasseras.

### Varför körs händelsehanterare på fel klient? [#handlers-fire-on-the-wrong-client]

Logik som är avsedd för en enda klient kan köras på samtliga klienter eller utebli helt. Eftersom alla klienter kör samma skript är det skriptet som avgör vilken spelare som har skrivrätt. Med villkoret `Networking.GetInstanceOwner() == LocalPlayer.PlayerObject` körs logiken aldrig. I den aktuella spelbuilden är `GetInstanceOwner()` en platshållare som inte returnerar någon verklig spelare, så villkoret är falskt på alla klienter.

Varje klient kan i stället välja spelaren med lägst nätverks-ID från `Player.GetAllPlayers()`, vilket ger samma resultat på alla klienter. Hanteraren avbryts direkt om den valda spelaren inte är `LocalPlayer.PlayerObject`, och den mottagande klienten godtar bara tillstånd från spelaren med skrivrätt. Hjälpfunktionen och hanteringen av spelare som ansluter eller lämnar beskrivs i [Nätverk](networking.md#authority-patterns). I ett propskript ger villkoret `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` skrivrätten till spelaren som spawnade propen.

## Fillagring [#file-storage]

### Varför kastar anrop till `FileStorage` undantag eller saknar effekt? [#filestorage-calls-throw-or-do-nothing]

På props och avatarer ersätts funktionerna av tomma stubbar som inte kastar undantag. I världar kastar funktionerna undantag med texten "File Storage API is currently not permitted." tills användaren godkänner `FileStorageApiAllowed`.

Fillagring från avatar- eller propskript behöver flyttas till ett världsskript, som då avgör vilken klient som ska spara. Världsskriptet anropar `WorldPermissions.Request(...)` en gång i `Start` och gör sedan anrop till `FileStorage` bara om `CurrentPermissions.FileStorageApiAllowed` tillåter det.

### Varför uppstår `ArgumentNullException` första gången en fil sparas? [#the-first-save-throws-argumentnullexception]

Även om användaren har godkänt fillagring kastas `ArgumentNullException` vid skrivning till en fil som ännu inte finns. Samma undantag uppstår vid anrop till `ReadFile`, `GetFileSize` och `DeleteFile` med ett filnamn som inte finns. I den aktuella spelbuilden ger uppslagningen av ett sådant namn inget resultat om `FileStorageReadRawFiles` inte också har beviljats. Skriptet behöver därför begära `FileStorageReadRawFiles = true` tillsammans med `FileStorageApiAllowed` och kontrollera `FileExists` före läsning. Felet uppstår inte i CCK:s testläge i redigeraren, eftersom CCK 4.0.3-Preview.2-WASM innehåller nyare kod för fillagring än spelbuilden. [Fillagring](file-storage.md#differences-in-the-current-game-build) beskriver alla skillnader.

### Varför börjar skrivningar misslyckas när världen närmar sig lagringskvoten? [#quota-exceeded]

En skrivning misslyckas om den skulle få det sammanlagda antalet byte i världens mapp `LocalStorage` att överstiga `FileStorageStorageLimit`, eller om världen redan har 1 000 filer. Ta bort filer före skrivningen eller begär en högre kvot genom att anropa `WorldPermissions.Request` på nytt med ett högre värde för `FileStorageStorageLimit`.

## Omkoppling av Unity-händelser [#unityevent-rewiring]

### Varför når ett beständigt anrop inte skriptet? [#persistent-call-doesnt-reach-the-script]

Om Unity-knappen utlöser händelsen men metoden inte körs i WASM är någon av följande orsaker vanlig.

| Orsak | Åtgärd |
| --- | --- |
| Målet för det beständiga anropet har fortfarande typen `WasmBehaviour`. I Inspector ska målet efter bygget visa ersättningstypen `WasmRuntimeBehaviour`. | Ett nytt bygge med CCK kör omkopplingen igen. |
| Metoden i skriptet är inte `public`, vilket omkopplingen förutsätter. | Metoden behöver vara publik. |
| Metoden har flera parametrar, men omkopplingen stöder bara metoder med en parameter eller utan parametrar. | Argumenten kan packas i en struktur som skickas som en sträng eller en följd av byte i ett enda argument. |

## Felrapportering [#asking-for-help]

En felrapport bör ange CCK- och Unity-versionerna, vilka alternativ som valts i `CCKWasmProjectDescriptor` och den exakta felraden. Vid byggfel finns raden i Unitys Console och vid körfel i `Player.log`. Loggens plats anges i [Kompileringsfel och felsökning](errors-and-debugging.md#where-the-log-is). Ett så litet skript som möjligt som återskapar felet underlättar felsökningen, helst i form av en diff mot ett av [exemplen](/wasm/examples/).

## Vidare läsning [#related]

Skillnaden mellan proplänkaren och världslänkaren samt åtkomstkontrollerna beskrivs i [Behörigheter](permissions.md). Hur skript begär behörigheter och användaren godkänner dem framgår av [Världsbehörigheter](world-permissions.md). Omkopplingen av beständiga anrop beskrivs i [Omkoppling av Unity-händelser](unity-events-rewiring.md).
