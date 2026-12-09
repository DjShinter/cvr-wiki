---
title: Fillagring
description: Fillagring mellan sessioner för världsskript i CVR, med filformatet på disk, kvoten som användaren godkänner och kända fel i den aktuella spelbuilden.
tags: [wasm, storage]
source: "WasmScripting.FileStorageManager (Assembly-CSharp.dll)"
sourceHash: "e0f2cca18d79"
---

Världsskript kan spara data som finns kvar mellan sessionerna, en möjlighet som saknas för props och avatarer. Spelet lägger filerna i världens egen mapp, `ChilloutVR/WorldData/{worldId}/LocalStorage/`, under mappen för lokala programdata. Varje fil XOR-maskeras med en slumpmässig nyckel på 128 byte. Skriptet använder filens namn medan spelet lagrar filen under namnets hashvärde, så lagringen fungerar i praktiken som ett nyckel-värdelager. Världsbehörigheterna styr lagringskvoten, som är 4 MB om inget högre värde begärs.

## Förutsättningar [#prerequisites]

Fillagring kräver ett världsskript eftersom funktionerna i `FileStorage` bara finns i världslänkaren. I props och avatarer går anropen till tomma stubbar som returnerar standardvärden.

Till dess att användaren har godkänt världsbehörigheten `FileStorageApiAllowed` kastar varje anrop `WasmAccessDeniedException` med meddelandet "File Storage API is currently not permitted." (se [Världsbehörigheter](world-permissions.md)). Alla data som skriptet skriver måste rymmas inom den godkända gränsen i `FileStorageStorageLimit`.

I den aktuella spelbuilden krävs även `FileStorageReadRawFiles` för att skapa en fil. Utan den behörigheten ger en sökning efter ett ännu oanvänt filnamn inget resultat, vilket gör att det första anropet till `WriteFile` med det namnet kastar `ArgumentNullException`. Se [Skillnader i den aktuella spelbuilden](#differences-in-the-current-game-build).

## Behörighetsbegäran [#permission-request]

I den aktuella CCK-stubben vidarebefordrar `WasmScripting.FileStorage` varje anrop direkt till `FileStorageManager`. Hjälpfunktionerna `CanUseFileStorage` och `RequestUseFileStorage` saknas, så skriptet behöver anropa `WorldPermissions.Request` direkt och även begära behörighet att läsa råfiler för att kunna skapa nya filer i den aktuella spelbuilden.

```csharp
var granted = WorldPermissions.CurrentPermissions;
if (!granted.FileStorageApiAllowed || !granted.FileStorageReadRawFiles)
{
    WorldPermissions.Request(new WorldPermissions
    {
        FileStorageApiAllowed = true,
        FileStorageReadRawFiles = true,
        FileStorageStorageLimit = 4_194_304,
    });
    return;
}

byte[] save = FileStorage.FileExists("save.dat")
    ? FileStorage.ReadFile("save.dat").Bytes
    : null; // no save yet, start from the initial state
```

Skriptet behöver hantera `OnWorldPermissionsChanged` för att kunna fortsätta när användaren har godkänt begäran. Båda flaggorna behöver kontrolleras, eftersom användaren kan godkänna lagring och samtidigt neka läsning av råfiler.

```csharp
void OnWorldPermissionsChanged()
{
    var granted = WorldPermissions.CurrentPermissions;
    if (granted.FileStorageApiAllowed && granted.FileStorageReadRawFiles) LoadFromDisk();
}
```

## Tillgängliga API-anrop [#api-surface]

`FileStorageBindings`, som heter `WasmScripting.FileStorageBindings` i CCK, definierar elva värdfunktioner i importmodulen `CVR`. Bara världslänkaren binder funktionerna, som först kontrollerar åtkomsten med `(Any, Any, Any)` och sedan anropar `FileStorageManager.CheckAPIAccess`.

| Modulens API (`WasmScripting.FileStorage`) | Värdimport | Anmärkningar |
| --- | --- | --- |
| `CVRFile ReadFile(string name)` | `FileStorage_fn_ReadFile_1` | Läser hela filen, och värden reserverar plats för resultatet i modulens minne. |
| `CVRFile ReadFile(string name, int offset, int length)` | `FileStorage_fn_ReadFile_2` | Läser det angivna intervallet och ger ett tomt resultat om intervallet sträcker sig förbi filens slut. |
| `void WriteFile(string name, Span<byte> bytes)` | `FileStorage_fn_WriteFile_1` | Ersätter filen inom lagringskvotens gränser. |
| `void WriteFile(string name, Span<byte> bytes, int offset)` | `FileStorage_fn_WriteFile_2` | Avsedd för skrivning från en angiven position. I den aktuella spelbuilden läggs data till i slutet av filen (se nedan). |
| `void DeleteFile(string name)` | `FileStorage_fn_DeleteFile_1` | |
| `void RenameFile(string oldName, string newName)` | `FileStorage_fn_RenameFile_1` | Byter namn på en fil inom samma värld och kastar `IOException` om det nya namnet redan används. |
| `bool FileExists(string name)` | `FileStorage_fn_FileExists_1` | |
| `string[] GetFiles()` | `FileStorage_fn_GetFiles_1` | Returnerar alla filnamn. |
| `int GetFileSize(string name)` | `FileStorage_fn_GetFileSize_1` | Returnerar i den aktuella spelbuilden filens storlek på disk i byte, inklusive filhuvudet. |
| `long GetTotalSize()` | `FileStorage_fn_GetTotalSize_1` | Returnerar världens totala lagringsanvändning i byte. |
| `long GetTotalCapacity()` | `FileStorage_fn_GetTotalCapacity_1` | Returnerar den lagringskvot som gäller. |

Filnamnen överförs i UTF-8 mellan modulen och värden (`WasmBindingUtils.ReadString`).

## Lagringsstruktur på disk [#on-disk-layout]

```text
<LocalApplicationData>/ChilloutVR/WorldData/{worldId}/
  WasmPermissions.json       permission decisions (see World Permissions)
  LocalStorage/
    index.wasmdata           hash to original-name map
    {hash}.wasmdata          one committed file per entry
```

Filformatet som `FileStorageManager` använder för varje `.wasmdata`-fil visas nedan.

```text
[ 1 byte      ] filename length (N), limit 100 chars
[ N bytes     ] UTF-8 filename
[ 128 bytes   ] random XOR key (one per file)
[ remaining   ] data XOR-masked with the 128-byte key (repeating)
```

Spelet skriver först till `{hash}.part.wasmdata` och ersätter sedan den gamla filen `{hash}.wasmdata` genom att ta bort den och flytta den tillfälliga filen på plats. Bytet sker även om skrivningen avbryts av ett undantag, så en misslyckad skrivning kan lämna kvar en ofullständig fil.

`index.wasmdata` räknas in både i lagringskvoten och i gränsen på 1 000 filer, precis som andra `.wasmdata`-filer. I den aktuella spelbuilden kan spelet aldrig slå upp en fil via indexet. Även om en post matchar avbryts sökningen utan att filen hittas, så spelet söker igenom mappen i stället. Om filen hittas där skriver spelet ytterligare en post på (32 + namnlängden) × 2 + 2 byte på den plats i indexet där läsningen stannade. I ett litet index ligger den platsen i slutet av filen, som därför växer. Om indexet är större än läsbufferten eller sökningen avbröts vid en tidig träff kan den nya posten i stället skriva över befintliga byte. Indexet går därför inte att lita på som filförteckning, men hela dess storlek belastar lagringskvoten.

## Filnamn [#addressing]

Skriptet använder logiska filnamn som `"player_stats.bin"` eller `"session/last-run.json"`. Varje logiskt namn motsvarar ett enda hashvärde på disk, så ett snedstreck skapar ingen undermapp. Alla filer ligger därmed i samma platta namnrymd, där eventuell gruppering behöver framgå av själva namnen.

## Lagringskvot [#quota]

När ett skript begär lagringsutrymme är standardvärdet 4 MB (`FileStorageStorageLimit = 4194304` i `WorldPermissions` och CCK-stubben). För en värld där ingen begäran ännu har trätt i kraft är gränsen 0. Användaren kan ändra kvoten när behörighetsfrågan visas första gången eller senare i CVR:s gränssnitt, där det finns 46 steg från 1 KB till 16 GB.

Om en skrivning skulle få `sum(file sizes) + bufferSize` att överstiga `_maxSizeLimit` stoppas skrivningen med ett undantag när `FileStorageManager.CheckCanWrite` går igenom mappen. Ett försök att skapa en ny `.wasmdata`-fil ger också ett undantag om det redan finns 1 000 sådana filer (`MaxFileLimit = 1000`). `GetTotalCapacity()` returnerar den kvot som gäller, medan `GetTotalSize()` returnerar hur mycket utrymme som används, inklusive filhuvuden och indexet.

## Råfiler [#raw-files]

Med den separata flaggan `FileStorageReadRawFiles` kan världen läsa råfiler som användaren har lagt i mappen, alltså filer som skriptet inte har skrivit. Flaggan är avsedd för stora, skrivskyddade innehållspaket som användaren medvetet lägger där. Råfilerna räknas inte in i lagringskvoten, som fortfarande gäller vid skrivning.

I den aktuella spelbuilden listar `GetFiles` alla filer i `LocalStorage/` vars namn inte slutar på `.wasmdata`, oavsett om användaren har godkänt läsning av råfiler. För att läsa en sådan fil via dess namn krävs däremot flaggan. Spelet behandlar filerna som `IsUserFile`, utan XOR-maskering och utanför kvoten. Ett anrop till `DeleteFile` eller `RenameFile` tar bort respektive flyttar användarens fil.

## Skillnader i den aktuella spelbuilden [#differences-in-the-current-game-build]

Den aktuella spelbuilden (public-scripting 2026-12-08, build-ID 27217775, den stabila versionen 2026.4.0 med skriptstöd) använder fortfarande en äldre version av `FileStorageManager` än CCK 4.0.3-Preview.2-WASM. Eftersom Unity-redigerarens testläge kör CCK:s kopia kan ett skript som sparar filer utan problem i Play Mode ändå misslyckas i spelet. Skriptet behöver därför följa beteendet i kolumnen för spelbuilden.

| Anrop | Aktuell spelbuild | CCK 4.0.3-Preview.2-WASM i Unity-redigeraren |
| --- | --- | --- |
| `WriteFile(name, bytes)` eller `RenameFile` med ett ännu oanvänt målnamn | Kastar `ArgumentNullException` om `FileStorageReadRawFiles` inte har godkänts | Skapar filen |
| `WriteFile(name, bytes, offset)` med ett ännu oanvänt filnamn | Kastar ett undantag oavsett behörighet att läsa råfiler (`ArgumentNullException` eller `FileNotFoundException`) | Skapar filen |
| `ReadFile(name)` eller `GetFileSize(name)` för en fil som saknas | Kastar `ArgumentNullException` om läsning av råfiler inte har godkänts, annars `FileNotFoundException` | Returnerar en tom fil eller `0` |
| `DeleteFile(name)` för en fil som saknas | Kastar `ArgumentNullException` om läsning av råfiler inte har godkänts | Anropet har ingen effekt |
| `WriteFile(name, bytes, offset)` med `offset` större än 0 | Behåller hela det gamla innehållet och skriver `bytes` sist i filen oavsett vilken position som angavs | Kopierar `offset` byte från filens början (med nollor som utfyllnad om positionen ligger efter filens slut), skriver `bytes` och behåller sedan det gamla innehåll som återstår |
| `ReadFile(name, offset, 0)` med `offset` större än 0 | Returnerar en tom fil | Läser från `offset` till filens slut |
| `GetFileSize(name)` | Storleken på disk, inklusive filhuvudets 129 byte och filnamnet | Bara storleken på fildata |
| `GetFiles()` | Listar också alla filer vars namn inte slutar på `.wasmdata`, oavsett behörighet att läsa råfiler | Listar användarens filer bara när läsning av råfiler har godkänts |
| `GetTotalSize()` innan ett annat anrop har skapat `LocalStorage/` | Kastar `DirectoryNotFoundException` | Returnerar `0` |
| `DeleteFile` eller `RenameFile` för en av användarens råfiler | Tar bort respektive flyttar filen | Kastar `UnauthorizedAccessException` |
| Negativt värde för `offset` eller `length` | Värdet kontrolleras inte | Kastar `ArgumentOutOfRangeException` |
| Filnamn med tecken utanför ASCII | Filerna sparas men går inte att hitta igen, eftersom filhuvudet lagrar antalet tecken och sökningen jämför det med antalet byte i UTF-8 | Namnen fungerar |
| `index.wasmdata` | Uppslag i indexet hittar aldrig någon fil, men anrop som hittar en befintlig fil skriver till indexet, som då kan växa eller få poster överskrivna | Används inte |

Till dess att den nyare koden finns i en spelbuild behöver skriptet begära `FileStorageReadRawFiles` tillsammans med `FileStorageApiAllowed` och kontrollera båda flaggorna innan en fil skapas. Filnamnen behöver bestå enbart av ASCII-tecken, och skriptet behöver anropa `FileExists` före `ReadFile`, `GetFileSize` eller `DeleteFile`. Ett enda anrop till `FileExists` skapar också mappen som `GetTotalSize` behöver. För att ändra data på en viss position skriver skriptet om hela filen med `WriteFile(name, bytes)`. För att lägga till data i slutet skapar skriptet först filen med `WriteFile(name, bytes)` och väntar med `WriteFile(name, bytes, GetFileSize(name))` tills filen finns. Det fungerar i spelbuilden eftersom en skrivning vid valfri position större än 0 lägger till data i slutet.

## Atomära skrivningar [#atomicity]

När hela filen skrivs använder spelet en tillfällig fil. I den aktuella spelbuilden tar spelet bort den gamla filen innan den tillfälliga filen flyttas på plats, även om skrivningen misslyckades. Om det skulle få konsekvenser att förlora en sparfil kan skriptet behålla en extra kopia eller lägga in en byte som anger versionen. Skrivningar till en del av filen är inte heller atomära.

## Säkerhet [#security]

Lagringen ger inget kryptografiskt skydd. Eftersom XOR-nyckeln ligger på en känd plats i filen döljer maskeringen bara innehållet, som går att läsa för den som har åtkomst till filsystemet. Lagringen lämpar sig för vanligt sparat tillstånd, medan inloggningsuppgifter, token och andra hemligheter behöver förvaras på annan plats.

Eftersom innehållet hör till mappen för `{worldId}` har varje värld en egen lagringskvot och en egen namnrymd.

## Serialisering av binärdata [#working-with-binary-data]

Filerna innehåller byte utan typinformation, vilket gör att skriptet kan välja serialiseringsformat.

| Data | Format |
|------|--------|
| Mindre mängder strukturerade tillståndsdata | JSON via `System.Text.Json` i .NET. |
| Fast binärformat | `BinaryWriter` / `BinaryReader` eller `MemoryMarshal.AsBytes`. |
| Arrayer med värden av primitiva typer | `MemoryMarshal.AsBytes` räcker för snabb återanvändning. |

## Källor [#source]

| Typ | Roll |
|------|------|
| `FileStorageManager` | Filformat med XOR-maskering samt kontroll av lagringskvoten, gränsen på 1 000 filer och gränsen på 100 tecken per filnamn. |
| `FileStorageBindings` | Värdbindningar (11 funktioner). |
| `CVRFile` | Omslag för de data som returneras till modulen (`byte[] Bytes`, `int Length`). |
| `WasmScripting.FileStorage` | Adapter som modulen anropar. |

## Vidare läsning [#related]

[Världsbehörigheter](world-permissions.md) beskriver behörighetsflaggan och reglaget för lagringskvoten, medan [Behörigheter](permissions.md) förklarar varför API:et bara finns i världar. [Anteckningsblock med fillagring](examples/05-file-storage-notepad.md) visar hur delarna används tillsammans.
