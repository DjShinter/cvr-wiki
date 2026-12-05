---
title: Fillagring
description: Så sparar världsskript i CVR filer mellan sessioner, så fungerar lagringen på disk och lagringskvoten som användaren godkänner, och de här felen finns i det aktuella spelbygget.
tags: [wasm, storage]
source: "WasmScripting.FileStorageManager (Assembly-CSharp.dll)"
sourceHash: "1c1571744847"
---

Världsskript kan spara data mellan sessioner. Den möjligheten finns bara i världar. Varje värld har en egen mapp, `ChilloutVR/WorldData/{worldId}/LocalStorage/`, under mappen för lokala programdata. Varje fil maskeras med XOR och en slumpmässig nyckel på 128 byte. Du anger filens namn, och filen lagras under namnets hashvärde. Det fungerar alltså som ett nyckel-värdelager. Lagringskvoten styrs av världsbehörigheterna och är 4 MB om begäran inte anger ett högre värde.

## Förutsättningar

Använd ett världsskript. Funktionerna i `FileStorage` finns bara i världslänkaren. I props och avatarer är varje anrop en tom stubb som returnerar ett standardvärde.

Användaren måste också ha godkänt världsbehörigheten `FileStorageApiAllowed`. Fram till dess kastar varje anrop `WasmAccessDeniedException` med meddelandet "File Storage API is currently not permitted." (se [Världsbehörigheter](world-permissions.md)). Allt du skriver måste rymmas inom det godkända värdet för `FileStorageStorageLimit`.

I det aktuella spelbygget behöver du även `FileStorageReadRawFiles` för att skapa en fil. Utan den behörigheten ger en sökning efter ett namn som saknar fil inget resultat, och det första anropet till `WriteFile` med det namnet kastar `ArgumentNullException`. Se [Skillnader i det aktuella spelbygget](#differences-in-the-current-game-build).

## Begär behörighet

I den aktuella CCK-stubben är `WasmScripting.FileStorage` ett tunt omslag som skickar varje anrop direkt till `FileStorageManager`. Det saknar hjälpfunktionerna `CanUseFileStorage` och `RequestUseFileStorage`, så anropa `WorldPermissions.Request` själv. Begär också läsning av råfiler så att skriptet kan skapa nya filer i det aktuella spelbygget.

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

Hantera sedan `OnWorldPermissionsChanged` för att fortsätta när användaren har godkänt begäran. Användaren kan tillåta lagring men neka läsning av råfiler, så kontrollera båda flaggorna.

```csharp
void OnWorldPermissionsChanged()
{
    var granted = WorldPermissions.CurrentPermissions;
    if (granted.FileStorageApiAllowed && granted.FileStorageReadRawFiles) LoadFromDisk();
}
```

## Tillgängliga API-anrop

`FileStorageBindings` (CCK:s kopia heter `WasmScripting.FileStorageBindings`) definierar elva värdfunktioner i importmodulen `CVR`. De är bara bundna i världslänkaren. Varje funktion gör en åtkomstkontroll med `(Any, Any, Any)` och anropar sedan `FileStorageManager.CheckAPIAccess`.

| Modulens API (`WasmScripting.FileStorage`) | Värdimport | Anmärkningar |
| --- | --- | --- |
| `CVRFile ReadFile(string name)` | `FileStorage_fn_ReadFile_1` | Läser hela filen. Värden allokerar resultatet i modulens minne. |
| `CVRFile ReadFile(string name, int offset, int length)` | `FileStorage_fn_ReadFile_2` | Läser ett intervall. Resultatet är tomt om intervallet går förbi filens slut. |
| `void WriteFile(string name, Span<byte> bytes)` | `FileStorage_fn_WriteFile_1` | Ersätter filen. Lagringskvoten gäller. |
| `void WriteFile(string name, Span<byte> bytes, int offset)` | `FileStorage_fn_WriteFile_2` | Avsedd att skriva från en viss position. I det aktuella spelbygget läggs data till sist i filen (se nedan). |
| `void DeleteFile(string name)` | `FileStorage_fn_DeleteFile_1` | |
| `void RenameFile(string oldName, string newName)` | `FileStorage_fn_RenameFile_1` | Byter namn inom samma värld. Kastar `IOException` om målet redan finns. |
| `bool FileExists(string name)` | `FileStorage_fn_FileExists_1` | |
| `string[] GetFiles()` | `FileStorage_fn_GetFiles_1` | Alla namn. |
| `int GetFileSize(string name)` | `FileStorage_fn_GetFileSize_1` | Antal byte på disk i det aktuella spelbygget, inklusive filhuvudet. |
| `long GetTotalSize()` | `FileStorage_fn_GetTotalSize_1` | Antal byte som världen använder. |
| `long GetTotalCapacity()` | `FileStorage_fn_GetTotalCapacity_1` | Aktuell lagringskvot. |

Namnen överförs mellan modulen och värden som UTF-8 (`WasmBindingUtils.ReadString`).

## Struktur på disk

```text
<LocalApplicationData>/ChilloutVR/WorldData/{worldId}/
  WasmPermissions.json       permission decisions (see World Permissions)
  LocalStorage/
    index.wasmdata           hash to original-name map
    {hash}.wasmdata          one committed file per entry
```

`FileStorageManager` skriver varje `.wasmdata`-fil enligt det här formatet.

```text
[ 1 byte      ] filename length (N), limit 100 chars
[ N bytes     ] UTF-8 filename
[ 128 bytes   ] random XOR key (one per file)
[ remaining   ] data XOR-masked with the 128-byte key (repeating)
```

Spelet skriver först till `{hash}.part.wasmdata`. När skrivningen är klar tar spelet bort den gamla filen `{hash}.wasmdata` och flyttar den tillfälliga filen till dess plats. Spelet gör det även om ett undantag avbryter skrivningen, så en misslyckad skrivning kan lämna kvar en avkortad fil.

`index.wasmdata` tar plats i lagringskvoten och räknas in i gränsen på 1 000 filer, precis som andra `.wasmdata`-filer. I det aktuella spelbygget hittar spelet aldrig någon fil via indexet. En matchande post avbryter sökningen utan att hitta filen, så spelet går igenom mappen i stället. När spelet hittar filen skriver det en ny post på (32 + namnlängden) × 2 + 2 byte i indexet där läsningen slutade. I ett litet index är det i slutet av filen, så indexet växer. Om indexet har blivit större än läsbufferten eller sökningen stannade vid en tidig träff kan posten i stället skriva över befintliga byte. Indexet är därför opålitligt som förteckning över dina filer, och hela indexfilen räknas in i lagringskvoten.

## Filnamn

Du anger logiska namn som `"player_stats.bin"` eller `"session/last-run.json"`. Eftersom filnamnet på disk är ett enda hashvärde skapar ett snedstreck i det logiska namnet ingen undermapp. Alla filer delar en platt namnrymd. Vill du gruppera filer får du göra det i namnen.

## Lagringskvot

Standardvärdet för en begäran är 4 MB (`FileStorageStorageLimit = 4194304` i `WorldPermissions` och CCK-stubben). Gränsen är 0 för en värld där ingen begäran har börjat gälla. Användaren kan ändra gränsen första gången behörighetsfrågan visas eller senare i CVR:s gränssnitt, som har 46 steg från 1 KB till 16 GB.

Om en skrivning skulle få `sum(file sizes) + bufferSize` att överskrida `_maxSizeLimit` kastas ett undantag. `FileStorageManager.CheckCanWrite` går igenom innehållet i mappen och stoppar skrivningen. Ett försök att skapa en ny `.wasmdata`-fil när det redan finns 1 000 kastar också ett undantag (gränsen är `MaxFileLimit = 1000`). `GetTotalCapacity()` returnerar den aktuella kvoten och `GetTotalSize()` returnerar hur mycket som används, inklusive filhuvuden och indexet.

## Råfiler

Flaggan `FileStorageReadRawFiles` låter världen läsa råfiler som användaren själv har lagt dit (filer som skriptet inte har skrivit). De räknas utanför lagringskvoten. Flaggan är till för stora skrivskyddade innehållspaket som användaren själv lägger i mappen. Lagringskvoten gäller fortfarande vid skrivning.

I det aktuella spelbygget listar `GetFiles` alla filer i `LocalStorage/` som saknar ändelsen `.wasmdata`, oavsett om användaren har godkänt flaggan. För att läsa en sådan fil via dess namn krävs flaggan. Filerna räknas som `IsUserFile` och omfattas varken av XOR-maskering eller lagringskvoten. Om du anropar `DeleteFile` eller `RenameFile` på en sådan fil tas användarens fil bort eller flyttas.

## Skillnader i det aktuella spelbygget

Spelbygget (public-scripting, bygge 27001621) har en äldre version av `FileStorageManager` än CCK 4.0.3-Preview.2-WASM. Testläget i redigeraren kör CCK:s kopia, så ett skript som sparar utan problem i Play Mode kan ändå misslyckas i spelet. Utgå från kolumnen för spelbygget.

| Anrop | Aktuellt spelbygge | CCK 4.0.3-Preview.2-WASM i redigeraren |
| --- | --- | --- |
| `WriteFile(name, bytes)` eller `RenameFile` till ett namn som saknar fil | Kastar `ArgumentNullException` om användaren inte har godkänt `FileStorageReadRawFiles` | Skapar filen |
| `WriteFile(name, bytes, offset)` till ett namn som saknar fil | Kastar ett undantag oavsett behörighet till råfiler (`ArgumentNullException` eller `FileNotFoundException`) | Skapar filen |
| `ReadFile(name)` eller `GetFileSize(name)` för ett namn som saknar fil | Kastar ett undantag (`ArgumentNullException` utan behörighet till råfiler, `FileNotFoundException` med den) | Returnerar en tom fil eller `0` |
| `DeleteFile(name)` för ett namn som saknar fil | Kastar `ArgumentNullException` om användaren inte har godkänt läsning av råfiler | Gör ingenting |
| `WriteFile(name, bytes, offset)` med `offset` över 0 | Behåller hela det gamla innehållet och lägger till `bytes` sist, oavsett position | Kopierar de första `offset` byten (fyller ut med nollor efter filens slut vid behov), skriver `bytes` och behåller sedan resten av det gamla innehållet |
| `ReadFile(name, offset, 0)` med `offset` över 0 | Returnerar en tom fil | Läser från `offset` till filens slut |
| `GetFileSize(name)` | Storleken på disk, inklusive filhuvudets 129 byte plus namnet | Bara längden på innehållet |
| `GetFiles()` | Listar även alla filer utan ändelsen `.wasmdata`, oavsett behörighet till råfiler | Listar användarens filer bara om läsning av råfiler har godkänts |
| `GetTotalSize()` innan något annat anrop har skapat `LocalStorage/` | Kastar `DirectoryNotFoundException` | Returnerar `0` |
| `DeleteFile` eller `RenameFile` på användarens råfil | Tar bort eller flyttar filen | Kastar `UnauthorizedAccessException` |
| Negativt `offset` eller `length` | Kontrolleras inte | Kastar `ArgumentOutOfRangeException` |
| Namn med tecken utanför ASCII | Filerna sparas, men sökningen hittar dem aldrig igen. Filhuvudet lagrar antalet tecken och sökningen jämför det med antalet byte i UTF-8. | Fungerar |
| `index.wasmdata` | Används aldrig för att hitta en fil. Anrop som hittar en befintlig fil skriver till indexet, så filen kan växa eller få poster överskrivna. | Används inte |

Begär `FileStorageReadRawFiles` tillsammans med `FileStorageApiAllowed` tills ett spelbygge får den nyare koden. Använd bara ASCII i filnamnen och anropa `FileExists` före `ReadFile`, `GetFileSize` eller `DeleteFile` (ett enda anrop till `FileExists` skapar också mappen som `GetTotalSize` behöver). Kontrollera båda flaggorna innan du skapar en fil. Skriv om hela filen med `WriteFile(name, bytes)` när du behöver ändra innehåll på en viss position. För att lägga till data sist skapar du först filen med `WriteFile(name, bytes)` och använder `WriteFile(name, bytes, GetFileSize(name))` först när filen finns. Det fungerar i spelbygget eftersom alla positioner över 0 innebär att data läggs till sist.

## Atomära skrivningar

När du skriver hela filen använder spelet en tillfällig fil. I det aktuella spelbygget tar spelet bort den gamla filen innan det flyttar den tillfälliga filen på plats, och flytten sker även om skrivningen misslyckas. Behåll en extra kopia eller lägg in en byte som anger versionen om en förlorad sparfil skulle ställa till problem. Skrivningar av delar av en fil är inte heller atomära.

## Säkerhet

Lagringen saknar kryptografiskt skydd. XOR med en nyckel på en känd plats i filen döljer bara innehållet. Den som har åtkomst till filsystemet kan läsa det. Använd lagringen för vanligt sparat tillstånd. Förvara inloggningsuppgifter, token och andra hemligheter på annan plats.

Innehållet hör till mappen för `{worldId}`, så varje värld får en egen lagringskvot och en egen namnrymd.

## Arbeta med binärdata

Filerna innehåller bara byte utan typinformation, så du väljer serialiseringsformat själv.

| Data | Format |
|------|--------|
| Små mängder strukturerat tillstånd | JSON (tillgängligt via `System.Text.Json` i .NET). |
| Fast binärformat | `BinaryWriter` / `BinaryReader` eller `MemoryMarshal.AsBytes`. |
| Arrayer av primitiva typer | Enbart `MemoryMarshal.AsBytes` för snabb återanvändning. |

## Källa

| Typ | Roll |
|------|------|
| `FileStorageManager` | XOR-format på disk, kontroll av lagringskvoten, högst 1 000 filer och högst 100 tecken per filnamn. |
| `FileStorageBindings` | Värdbindningar (11 funktioner). |
| `CVRFile` | Omslag för värdet som modulen får tillbaka (`byte[] Bytes`, `int Length`). |
| `WasmScripting.FileStorage` | Adapter för modulen. |

## Relaterat

[Världsbehörigheter](world-permissions.md) går igenom behörighetsflaggan och reglaget för lagringskvoten. [Behörigheter](permissions.md) förklarar varför API:et bara finns i världar. Exemplet [Anteckningsblock med fillagring](examples/05-file-storage-notepad.md) visar hur allt fungerar tillsammans.
