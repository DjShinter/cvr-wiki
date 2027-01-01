---
title: Fillagring
description: "Spara data från världsskript i ChilloutVR mellan besök: API, lagringskvot och vad som händer när den är full, filnamnsregler och testfilernas plats."
tags: [wasm, storage]
source: "WasmScripting.FileStorageManager (Assembly-CSharp.dll)"
sourceHash: "3670f716b4bc"
---

Med `FileStorage` kan ett världsskript spara filer på spelarens dator och läsa tillbaka dem vid ett senare besök, exempelvis för sparade spel, inställningar eller rekord. Funktionen finns bara i världsskript, kräver spelarens godkännande och får endast användas inom den lagringskvot spelaren har valt. Filerna finns kvar på respektive spelares dator. Varje spelare har en egen kopia och inga data delas eller synkroniseras, så uppgifter som andra spelare behöver skickas med [Nätverk](networking.md).

## Förutsättningar [#before-you-can-use-it]

Skriptet måste vara ett världsskript. På props och avatarer kompileras alla anrop till `FileStorage` men får ingen effekt: `FileExists` returnerar `false`, `ReadFile` en tom fil, `GetFiles` en tom array, anropen som hämtar storlek returnerar 0 och skrivningar ignoreras. Inget undantag kastas.

Spelaren måste också ha godkänt File Storage. Fram till dess kastar alla anrop utom `GetTotalCapacity()` ett undantag med ett meddelande som börjar med `File Storage API is currently not permitted.` Begär behörighet med `WorldPermissions.Request` och börja använda lagringen när `OnWorldPermissionsChanged` rapporterar `FileStorageApiAllowed`. [Världsbehörigheter](world-permissions.md) beskriver behörighetsförfrågan, hur delvisa godkännanden hanteras och hur begäran testas.

I den aktuella spelbuilden behöver även `FileStorageReadRawFiles` begäras. Utan den behörigheten går det inte att skapa en ny fil, eftersom det första anropet till `WriteFile` med ett oanvänt filnamn kastar `ArgumentNullException`. Befintliga filer kan läsas och skrivas över med enbart `FileStorageApiAllowed`. Se [Skillnader i den aktuella spelbuilden](#differences-in-the-current-game-build).

## API [#api]

Alla medlemmar i `WasmScripting.FileStorage` är statiska. Filnamnen är strängar och innehållet består av byte i valfritt format.

| Medlem | Beteende i den aktuella spelbuilden |
| --- | --- |
| `CVRFile ReadFile(string fileName)` | Läser hela filen. Kastar ett undantag om filnamnet saknas, så anropa `FileExists` först. |
| `CVRFile ReadFile(string fileName, int offset, int length)` | Läser `length` byte med början vid `offset`. Returnerar en tom fil om intervallet sträcker sig förbi filens slut, och även när `length` är 0 och `offset` är större än 0. |
| `void WriteFile(string fileName, Span<byte> bytes)` | Ersätter filen med `bytes` eller skapar den. |
| `void WriteFile(string fileName, Span<byte> bytes, int offset)` | Avsedd för skrivning från en angiven position. När `offset` är 0 skrivs början av filen över och resten bevaras. Med ett `offset` större än 0 läggs `bytes` till i slutet. Kastar ett undantag om filen ännu inte finns. |
| `void DeleteFile(string fileName)` | Avsedd att ta bort filen. För en fil som skriptet har sparat kastar den aktuella spelbuilden `IOException` ("The process cannot access the file ... because it is being used by another process", eftersom spelet fortfarande har filen öppen efter sökningen på namnet), och filen finns kvar. Om Read User Files har godkänts tas däremot en fil som spelaren lagt i mappen bort. |
| `void RenameFile(string oldFileName, string newFileName)` | Gör ingenting om det gamla namnet saknar en fil. Kastar `IOException` med "Target file already exists." om det nya namnet redan används. För en sparad fil skrivs en kopia under det nya namnet (vilket kräver Read User Files i den här builden), varefter `IOException` kastas när den gamla filen tas bort. Båda namnen finns då kvar. |
| `bool FileExists(string fileName)` | Returnerar `false` utan att kasta ett undantag om filen saknas, så anropa metoden före `ReadFile`, `GetFileSize` eller `DeleteFile`. Namn som är otillåtna enligt [reglerna för filnamn](#file-names) (namn som slutar på `.wasmdata` eller där inga tecken återstår efter rensningen) orsakar ändå ett undantag. |
| `string[] GetFiles()` | Namnen på alla sparade filer och alla filer som spelaren lagt i mappen. |
| `int GetFileSize(string fileName)` | Storleken på disk, inklusive sparade data, filhuvudet på 129 byte och filnamnet. |
| `long GetTotalSize()` | Antal byte som världen använder, beräknat på samma sätt som lagringskvoten. Kastar `DirectoryNotFoundException` tills ett annat anrop har skapat världens mapp, vilket sker vid varje anrop till `FileExists`. |
| `long GetTotalCapacity()` | Lagringskvoten i byte. Fungerar utan behörigheten och returnerar 0 för en värld där spelaren aldrig har besvarat begäran. |

`CVRFile` har två medlemmar, `Bytes` och `int Length`. I spelet är `Bytes` en `Span<byte>` som pekar på minne som tillhör `CVRFile` och frigörs när objektet samlas in av skräpsamlaren. Kopiera därför innehållet med `file.Bytes.ToArray()` om data ska användas längre än under en snabb avläsning. I den CCK-version som Unity kompilerar skripten mot deklareras `Bytes` som en `byte[]`, så lägg till `using System.Linq;` för att raden ska kunna kompileras i båda fallen.

Undantagstyperna på sidan är de som spelet anger i loggen. I skriptet fångas de som `Exception`, och spelets meddelande hämtas med `e.GetBaseException().Message` (se förklaringen i [Kompileringsfel och felsökning](errors-and-debugging.md#exceptions-in-your-script)). Lägg därför lagringskoden i `try`/`catch`.

## Lagringskvot [#the-quota]

Lagringskvoten är det värde för `FileStorageStorageLimit` som spelaren har sparat för världen. Det motsvarar värdet på reglaget när begäran besvarades, 4 MB om spelaren behöll begärans standardvärde och 0 om begäran aldrig besvarades. `GetTotalCapacity()` returnerar kvoten och `GetTotalSize()` returnerar den använda mängden.

Varje sparad fil räknas med sin storlek på disk, alltså datamängden plus 129 byte och filnamnets längd. Mappen innehåller också `index.wasmdata`, som spelet självt skriver till varje gång ett anrop hittar en befintlig fil. Indexfilen används aldrig för att hitta de sparade filerna, men räknas ändå in i kvoten. Filer som spelaren själv lagt i mappen räknas inte.

| Gräns | Beteende |
| --- | --- |
| Lagringskvot | En skrivning som skulle överskrida kvoten kastar ett undantag innan något skrivs, så den gamla filen bevaras. Meddelandet är "The directory size limit was reach. Writing of files that crosses this limit is not allowed. Delete or overwrite files to write more". När en fil skrivs över räknas bara storleksskillnaden, och kontrollen räknar de byte som skrivs men utelämnar den nya filens filhuvud. Mappens storlek kan därför överskrida kvoten med filhuvudets storlek. |
| 1 000 filer | Om mappen redan innehåller 1 000 sparade filer kastas ett undantag när en ny fil skapas, med meddelandet "The max file limit was reached. Creating more files are not allowed. Delete other files to create more". Spelets indexfil är en av de 1 000. Eftersom `DeleteFile` inte kan ta bort sparade filer i den aktuella spelbuilden behöver befintliga filnamn återanvändas. |
| Sänkt lagringskvot | Om spelaren sänker kvoten under den mängd som redan används finns filerna kvar och går fortfarande att läsa. En skrivning lyckas däremot bara om den totala storleken efter skrivningen ryms inom kvoten. Eftersom `DeleteFile` inte kan ta bort en sparad fil i den aktuella spelbuilden kan skriptet bara komma under gränsen genom att skriva över en fil med mindre data. Den enskilda skrivningen måste då räcka för att komma inom kvoten (vid överskrivning räknas bara storleksskillnaden). |

Om mer utrymme behövs kan skriptet begära en större `FileStorageStorageLimit` (ett av reglagets steg). Spelaren kan också hänvisas till världens sida Permissions i huvudmenyn, där kvoten går att höja.

## Filnamn [#file-names]

Skriptet hänvisar till filerna med namn, medan spelet använder filnamnets hashvärde som namn på disk. Alla filer ligger på samma nivå utan undermappar, så grupperingar behöver framgå av själva namnet, exempelvis `slot1-progress.bin`.

| Regel | Effekt |
| --- | --- |
| Tecken som Windows inte tillåter i filnamn (`\ / : * ? " < > \|` och styrtecken) tas bort, liksom blanksteg i början och slutet | `saves/slot1.bin` och `savesslot1.bin` är samma fil. Om inga tecken återstår kastas `ArgumentException` med "Given file name is not valid". |
| Namn som slutar på `.wasmdata` är otillåtna | De orsakar `UnauthorizedAccessException` med "Accessing raw contents of internal files is not allowed." |
| Enbart ASCII-tecken | Ett namn med andra tecken sparas men går sedan inte att hitta i den aktuella spelbuilden. `FileExists` returnerar `false`, filen räknas fortfarande in i kvoten och `GetFiles` returnerar ett förvanskat namn. |
| Högst 100 tecken per namn | Längre namn kapas till 101 tecken. När det finns en fil med ett namn på 101 tecken kastar `GetFiles` ett undantag. |
| Namnen är skiftlägeskänsliga | `Save.bin` och `save.bin` är två olika filer. |

## Läsning av spelarens egna filer [#reading-the-players-own-files]

Med `FileStorageReadRawFiles` (Read User Files i behörighetsdialogen) hittar `ReadFile` även filer som spelaren har kopierat till världens mapp `LocalStorage`, med hjälp av filnamnet, och returnerar dem i befintligt skick. De räknas inte in i kvoten. Det gör att en värld kan läsa in innehåll som spelaren tillhandahåller, till exempel ROM-filer för en emulator. En sparad fil med samma namn har företräde framför spelarens fil.

`GetFiles` listar spelarens filer oavsett om Read User Files har godkänts. Behörigheten behövs bara för att läsa dem. I dialogen står det att världar inte kan ändra dessa filer, men i den aktuella spelbuilden tar `DeleteFile` bort spelarens fil om Read User Files har godkänts. Låt därför dessa filer vara. Ett anrop till `RenameFile` sparar en kopia under det nya namnet och kastar sedan ett undantag medan spelarens fil blir kvar. Ett anrop till `WriteFile` med samma namn skapar en sparad fil som därefter döljer spelarens fil.

## Skillnader i den aktuella spelbuilden [#differences-in-the-current-game-build]

Spelets lagringskod i public-scripting, build 27823568, är äldre än motsvarigheten i CCK 4.0.3-Preview.2-WASM. Testläget i Unity-redigeraren använder CCK:s version, så ett skript som sparar utan problem i redigeraren kan ändå misslyckas i spelet. Utgå från beteendet i kolumnen för spelbuilden.

| Anrop | Aktuell spelbuild | CCK 4.0.3-Preview.2-WASM i Unity-redigeraren |
| --- | --- | --- |
| `WriteFile(name, bytes)` eller `RenameFile` med ett ännu oanvänt målnamn | Kastar `ArgumentNullException` om `FileStorageReadRawFiles` inte har godkänts | Skapar filen |
| `WriteFile(name, bytes, offset)` med ett ännu oanvänt filnamn | Kastar ett undantag oavsett behörighet att läsa råfiler (`ArgumentNullException` eller `FileNotFoundException`) | Skapar filen |
| `ReadFile(name)` eller `GetFileSize(name)` för en fil som saknas | Kastar ett undantag (`ArgumentNullException` utan behörighet att läsa råfiler, `FileNotFoundException` med den) | Returnerar en tom fil eller `0` |
| `DeleteFile(name)` för en fil som saknas | Kastar `ArgumentNullException` om läsning av råfiler inte har godkänts | Gör ingenting |
| `DeleteFile` för en sparad fil | Kastar `IOException` och filen finns kvar | Tar bort filen |
| `RenameFile` för en sparad fil | Skriver filen under det nya namnet och kastar sedan `IOException`. Båda namnen finns kvar | Byter namn på filen |
| `WriteFile(name, bytes, offset)` med `offset` större än 0 | Behåller hela det gamla innehållet och lägger till `bytes` i slutet oavsett angiven position | Kopierar de första `offset` byte (med nollor som utfyllnad om positionen ligger efter filens slut), skriver `bytes` och behåller sedan återstoden av det gamla innehållet |
| `ReadFile(name, offset, 0)` med `offset` större än 0 | Returnerar en tom fil | Läser från `offset` till filens slut |
| `GetFileSize(name)` | Storleken på disk, inklusive filhuvudet på 129 byte och filnamnet | Bara storleken på fildata |
| `GetFiles()` | Listar även alla filer som spelaren lagt i mappen, oavsett behörighet att läsa råfiler | Listar spelarens filer bara när läsning av råfiler har godkänts |
| `GetTotalSize()` innan ett annat anrop har skapat mappen | Kastar `DirectoryNotFoundException` | Returnerar `0` |
| `DeleteFile` för en av spelarens filer | Tar bort filen | Kastar `UnauthorizedAccessException` |
| `RenameFile` för en av spelarens filer | Sparar en kopia under det nya namnet och kastar sedan `IOException`. Spelarens fil finns kvar | Kastar `UnauthorizedAccessException` |
| Negativa värden för `offset` eller `length` | Kontrolleras inte | Kastar `ArgumentOutOfRangeException` |
| Namn med tecken utanför ASCII | Sparas men går sedan inte att hitta | Fungerar |
| `index.wasmdata` | Används aldrig för att hitta filer men skrivs till vid anrop som hittar en befintlig fil, och räknas in i kvoten | Används inte |

Tills den nyare koden kommer med i en spelbuild behöver skriptet begära `FileStorageReadRawFiles` tillsammans med `FileStorageApiAllowed`, använda korta filnamn med enbart ASCII-tecken och anropa `FileExists` före `ReadFile`, `GetFileSize` eller `DeleteFile` (ett anrop till `FileExists` skapar också mappen som `GetTotalSize` behöver). Kontrollera båda flaggorna innan en fil skapas och skriv om hela filen med `WriteFile(name, bytes)` om data på en viss position ska ändras. För att lägga till data i slutet skapas filen först med `WriteFile(name, bytes)`. Använd `WriteFile(name, bytes, GetFileSize(name))` först när filen finns, vilket fungerar i spelbuilden eftersom en skrivning vid en position större än 0 lägger till data i slutet.

## Säker lagring [#saving-safely]

När en hel fil skrivs sparas innehållet i en tillfällig fil som sedan ersätter den gamla. I den aktuella spelbuilden tas den gamla filen bort först och ersätts även om skrivningen avbröts (till exempel när disken blev full), så en misslyckad skrivning kan lämna kvar en ofullständig fil. Om lagringskvoten överskrids kastas däremot ett undantag innan något ändras. Om en förlorad sparfil skulle få konsekvenser kan två kopior användas som skriptet växelvis skriver till, som i exemplet nedan. Lägg också in ett versionsnummer i data så att skadade eller inaktuella filer kan upptäckas.

Spelet maskerar varje fil med en slumpmässig nyckel som lagras i samma fil. I dialogen beskrivs det som kryptering, men maskeringen döljer bara innehållet vid en ytlig granskning. Spelare kan läsa och ändra sina egna sparfiler. Förvara hemliga uppgifter på annan plats och kontrollera alla värden som läses in, eftersom spelaren kan ha ändrat dem.

## Exempel [#example]

Världsskriptet använder två sparplatser, skriver växelvis till dem och läser in den nyaste som går att läsa utan fel. Anropa `Save` från en knapp eller från annan skriptkod efter en ändring.

```csharp
using System;
using System.Linq;
using UnityEngine;
using WasmScripting;

// World script. Keeps two save slots and writes them in turn, so a write that fails
// partway can only damage the older copy. Loads the newest slot that reads back cleanly.
public partial class TwoSlotSave : WasmBehaviour
{
    const uint Magic = 0x31564153; // "SAV1"
    static readonly string[] Slots = { "save-a.bin", "save-b.bin" };

    public int coins;
    public int level = 1;

    uint sequence;  // goes up by one with every save
    bool canRead;   // FileStorageApiAllowed
    bool canCreate; // FileStorageReadRawFiles as well, needed to create files in this game build
    bool loaded;

    void Start()
    {
        WorldPermissions.Request(new WorldPermissions
        {
            FileStorageApiAllowed = true,
            FileStorageReadRawFiles = true,
        });
    }

    void OnWorldPermissionsChanged(WorldPermissions p)
    {
        try
        {
            canRead = p.FileStorageApiAllowed;
            canCreate = canRead && p.FileStorageReadRawFiles;
            if (canRead && !loaded)
            {
                loaded = true;
                LoadNewest();
            }
        }
        catch (Exception e)
        {
            Debug.LogError("[Save] " + e.GetBaseException().Message);
        }
    }

    [ExternallyVisible]
    public void Save()
    {
        if (!canRead) return;
        string slot = Slots[(int)((sequence + 1) % 2)];
        try
        {
            if (!canCreate && !FileStorage.FileExists(slot)) return;
            using var w = new BufferWriter(16);
            w.Write(Magic);
            w.Write(sequence + 1);
            w.Write(coins);
            w.Write(level);
            FileStorage.WriteFile(slot, w.Span);
            sequence++;
        }
        catch (Exception e)
        {
            // The quota or the file limit was reached, or storage was just turned off.
            Debug.LogWarning("[Save] could not save " + slot + ": " + e.GetBaseException().Message);
        }
    }

    void LoadNewest()
    {
        bool found = false;
        foreach (string slot in Slots)
        {
            if (!TryRead(slot, out uint seq, out int savedCoins, out int savedLevel)) continue;
            if (found && seq <= sequence) continue;
            found = true;
            sequence = seq;
            coins = savedCoins;
            level = savedLevel;
        }
    }

    static bool TryRead(string slot, out uint seq, out int coins, out int level)
    {
        seq = 0;
        coins = 0;
        level = 1;
        try
        {
            if (!FileStorage.FileExists(slot)) return false;
            // Copy the bytes out: in the game, CVRFile.Bytes points at memory the
            // CVRFile frees later. (System.Linq makes this line compile in Unity too.)
            byte[] data = FileStorage.ReadFile(slot).Bytes.ToArray();
            var r = new BufferReader(data);
            if (r.Remaining != 16) return false;
            r.Read(out uint magic);
            r.Read(out seq);
            r.Read(out coins);
            r.Read(out level);
            // Players can edit or damage their files, so check every value.
            return magic == Magic && coins >= 0 && level >= 1 && level <= 100;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Save] could not read " + slot + ": " + e.GetBaseException().Message);
            return false;
        }
    }
}
```

[BufferWriter och BufferReader](api/buffer-reader-writer.md) är praktiska för att packa data som i exemplet. Exemplet [Anteckningsblock med fillagring](examples/05-file-storage-notepad.md) sparar text, och [Världsbehörigheter](world-permissions.md#complete-example) visar hur inställningar sparas på ett sätt som fungerar även när spelaren nekar fillagring.

## Filernas plats [#where-the-files-are]

Varje värld har en egen mapp, så varje värld har också en egen lagringskvot och en egen uppsättning filnamn.

| System | Mapp |
| --- | --- |
| Windows | `%LOCALAPPDATA%\ChilloutVR\WorldData\<world ID>\LocalStorage\` |
| Linux med Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/Local/ChilloutVR/WorldData/<world ID>/LocalStorage/` i Steam-biblioteket där spelet är installerat |

Mappen öppnas med knappen Open Storage Folder på världens behörighetssida. Sparade filer får namn enligt `<hash>.wasmdata` och går därför inte att skilja åt med hjälp av namnen på disk. Filer som spelaren själv lägger i mappen behåller sina namn. En Build & Test-session använder ett eget världs-ID, skilt från den publicerade världens. För att börja om från tom lagring vid testning, lämna världen, ta bort mappen `LocalStorage` och läs in världen igen. Ta även bort `WasmPermissions.json` som ligger intill mappen för att visa behörighetsdialogen på nytt.

## Vidare läsning [#related]

[Världsbehörigheter](world-permissions.md) beskriver hur lagring och lagringskvot begärs, [Begränsningar](limits.md) samlar alla gränsvärden och [Behörigheter](permissions.md) förklarar vad ett skript har åtkomst till utanför lagringen.
