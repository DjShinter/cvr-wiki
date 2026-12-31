---
title: Fillager
description: "Gem data fra ChilloutVR-verdensscripts mellem besøg: API, lagerkvote og følgerne af fuldt lager, filnavneregler og placering af testfiler."
tags: [wasm, storage]
source: "WasmScripting.FileStorageManager (Assembly-CSharp.dll)"
sourceHash: "1fc588844907"
---

Med `FileStorage` kan et verdensscript gemme filer på spillerens computer og læse dem igen ved et senere besøg, f.eks. til gemte spil, indstillinger eller pointrekorder. Funktionen er kun tilgængelig i verdensscripts, når spilleren har givet tilladelse, og inden for den valgte kvote. Hver spiller har sin egen kopi af filerne på sin egen computer. Lageret deles eller synkroniseres ikke, så send de data, andre spillere skal bruge, via [Netværk](networking.md).

## Forudsætninger [#before-you-can-use-it]

Scriptet skal være et verdensscript. På props og avatarer kan alle kald til `FileStorage` kompileres, men de har ingen virkning. `FileExists` returnerer `false`, `ReadFile` returnerer en tom fil, `GetFiles` returnerer et tomt array, og kald til aflæsning af størrelser returnerer 0. Skrivekald ignoreres, og ingen af kaldene kaster en undtagelse.

Spilleren skal desuden have givet tilladelsen File Storage. Indtil da kaster alle kald undtagen `GetTotalCapacity()` en undtagelse med en meddelelse, der begynder med `File Storage API is currently not permitted.` Anmod om tilladelse med `WorldPermissions.Request`, og brug først lageret, når `OnWorldPermissionsChanged` melder, at `FileStorageApiAllowed` er givet. [Verdenstilladelser](world-permissions.md) beskriver dialogboksen, delvise godkendelser og test af tilladelser.

Anmod også om `FileStorageReadRawFiles` i det nuværende klientbuild. Uden den kan scriptet ikke oprette en fil. Det første kald til `WriteFile` med et nyt navn kaster `ArgumentNullException`. Læsning og overskrivning af eksisterende filer kræver kun `FileStorageApiAllowed`. Se [Forskelle i det nuværende klientbuild](#differences-in-the-current-game-build).

## API [#api]

Alle medlemmer af `WasmScripting.FileStorage` er statiske. Filnavne er strenge, og indholdet er byte. Du vælger selv dataformatet.

| Medlem | Virkning i det nuværende klientbuild |
| --- | --- |
| `CVRFile ReadFile(string fileName)` | Læser hele filen. Kaster en undtagelse, hvis filnavnet ikke findes, så kald først `FileExists`. |
| `CVRFile ReadFile(string fileName, int offset, int length)` | Læser `length` byte fra `offset`. Returnerer en tom fil, hvis intervallet går ud over filens slutning, eller hvis `length` er 0 og `offset` er større end 0. |
| `void WriteFile(string fileName, Span<byte> bytes)` | Erstatter filens indhold med `bytes` eller opretter filen. |
| `void WriteFile(string fileName, Span<byte> bytes, int offset)` | Beregnet til at skrive ved en forskydning. Når `offset` er 0, overskriver kaldet starten af filen og bevarer resten. Ved enhver værdi af `offset` over 0 føjer kaldet `bytes` til slutningen. Kaster en undtagelse, hvis filnavnet endnu ikke findes. |
| `void DeleteFile(string fileName)` | Beregnet til at slette filen. Hvis scriptet har gemt filen, kaster det nuværende klientbuild `IOException` ("The process cannot access the file ... because it is being used by another process", fordi spillet stadig har filen åben efter opslaget på filnavnet), og filen bliver liggende. Med tilladelsen Read User Files sletter kaldet dog en fil, som spilleren selv har lagt i mappen. |
| `void RenameFile(string oldFileName, string newFileName)` | Har ingen virkning, hvis det gamle filnavn ikke findes. Kaster `IOException` med meddelelsen "Target file already exists.", hvis det nye navn er optaget. For en gemt fil skriver kaldet en kopi under det nye navn (hvilket kræver Read User Files i dette build) og kaster derefter `IOException` under sletningen af den gamle fil, så begge navne findes bagefter. |
| `bool FileExists(string fileName)` | Returnerer `false` uden at kaste en undtagelse, hvis filnavnet ikke findes. Kald derfor metoden før `ReadFile`, `GetFileSize` eller `DeleteFile`. Navne, der afvises efter [reglerne for filnavne](#file-names) (navne, der ender på `.wasmdata`, eller som er tomme, når de ugyldige tegn er fjernet), udløser stadig en undtagelse. |
| `string[] GetFiles()` | Navnene på alle gemte filer samt alle filer, som spilleren har lagt i mappen. |
| `int GetFileSize(string fileName)` | Størrelsen på disken, inklusive dine data, et filhoved på 129 byte og filnavnet. |
| `long GetTotalSize()` | Antal byte, verdenen bruger, opgjort på samme måde som ved beregningen af kvoten. Kaster `DirectoryNotFoundException`, indtil et andet kald har oprettet verdensmappen. Ethvert kald til `FileExists` opretter mappen. |
| `long GetTotalCapacity()` | Kvoten i byte. Virker uden tilladelse og returnerer 0 for en verden, hvor spilleren endnu ikke har svaret. |

`CVRFile` har to medlemmer, `Bytes` og `int Length`. I spillet er `Bytes` en `Span<byte>`, der peger på hukommelse, som tilhører `CVRFile`. Hukommelsen frigives, når objektet fjernes af garbage collectoren. Kopiér derfor dataene med `file.Bytes.ToArray()`, hvis scriptet skal bruge dem efter den umiddelbare læsning. Den udgave af CCK, som Unity kompilerer dine scripts mod, deklarerer `Bytes` som et `byte[]`, så tilføj `using System.Linq;`, så linjen kan kompileres begge steder.

Undtagelsestyperne på denne side er dem, spillet angiver i loggen. Scriptet opfanger dem som `Exception`, og `e.GetBaseException().Message` giver dig spillets meddelelse ([Kompileringsfejl og fejlfinding](errors-and-debugging.md#exceptions-in-your-script) forklarer hvorfor). Brug derfor `try`/`catch` omkring kode, der tilgår lageret.

## Kvote [#the-quota]

Kvoten er værdien af `FileStorageStorageLimit`, som spilleren har gemt for verdenen. Den svarer til skyderens værdi i spillerens svar, 4 MB hvis spilleren beholdt standardværdien i din anmodning, og 0 hvis der endnu ikke er svaret. `GetTotalCapacity()` returnerer kvoten, og `GetTotalSize()` returnerer den brugte plads.

Hver gemt fil tæller med sin størrelse på disken, dvs. dine data plus 129 byte og filnavnets længde. Mappen indeholder også `index.wasmdata`, som spillet selv skriver til, hver gang et kald finder en eksisterende fil. Spillet bruger aldrig indekset til at finde dine filer, men det tæller også med i kvoten. Filer, som spilleren selv har lagt i mappen, tæller ikke med.

| Grænse | Virkning |
| --- | --- |
| Kvote | En skrivning, der ville overskride kvoten, kaster en undtagelse, før noget skrives, så den gamle fil bevares. Meddelelsen er "The directory size limit was reach. Writing of files that crosses this limit is not allowed. Delete or overwrite files to write more". Ved overskrivning tæller kun forskellen i størrelse. Kontrollen medregner de byte, du skriver, men ikke den nye fils filhoved, så mappen kan overskride kvoten med filhovedets størrelse. |
| 1000 filer | Forsøg på at oprette en ny fil, når mappen allerede indeholder 1000 gemte filer, kaster en undtagelse med meddelelsen "The max file limit was reached. Creating more files are not allowed. Delete other files to create more". Spillets indeksfil tæller med blandt de 1000. `DeleteFile` kan ikke fjerne en gemt fil i det nuværende klientbuild, så genbrug eksisterende navne. |
| Nedsat kvote | Hvis spilleren sætter kvoten ned til mindre end den brugte plads, bliver filerne liggende og kan stadig læses. En skrivning lykkes kun, hvis den samlede størrelse bagefter holder sig inden for kvoten. `DeleteFile` kan ikke fjerne en gemt fil i det nuværende klientbuild, så scriptet kan kun frigøre plads ved at overskrive en fil med færre data. Denne ene skrivning skal i sig selv bringe den samlede størrelse inden for kvoten (ved overskrivning tæller kun forskellen i størrelse). |

Hvis der er brug for mere plads, så anmod igen med en større værdi af `FileStorageStorageLimit` (et af skyderens trin), eller henvis spilleren til verdens Permissions-side i hovedmenuen, hvor kvoten kan sættes op.

## Filnavne [#file-names]

Scriptet tilgår filer ved navn, og spillet bruger navnets hashværdi som filnavn på disken. Lageret har derfor ingen undermapper. Indarbejd eventuel gruppering i selve navnet, f.eks. `slot1-progress.bin`.

| Regel | Virkning |
| --- | --- |
| Tegn, som Windows ikke tillader i filnavne (`\ / : * ? " < > \|` samt kontroltegn), fjernes, og mellemrum først og sidst fjernes | `saves/slot1.bin` og `savesslot1.bin` er samme fil. Hvis der ikke er noget tilbage af navnet, kaster kaldet `ArgumentException` med meddelelsen "Given file name is not valid". |
| Navne, der ender på `.wasmdata`, afvises | De udløser `UnauthorizedAccessException` med meddelelsen "Accessing raw contents of internal files is not allowed." |
| Brug kun ASCII-tegn | I det nuværende klientbuild gemmes en fil med andre tegn i navnet, men findes aldrig igen. `FileExists` returnerer `false`, filen tæller stadig med i kvoten, og `GetFiles` returnerer et forvansket navn for filen. |
| Brug højst 100 tegn i navnet | Længere navne afkortes til 101 tegn. Så snart der findes en fil med et navn på 101 tegn, kaster `GetFiles` en undtagelse. |
| Der skelnes mellem store og små bogstaver | `Save.bin` og `save.bin` er to forskellige filer. |

## Læsning af spillerens egne filer [#reading-the-players-own-files]

Med `FileStorageReadRawFiles` (Read User Files i tilladelsesdialogen) finder `ReadFile` også filer, som spilleren har kopieret til verdensmappen `LocalStorage`, ved deres filnavn og returnerer deres indhold, som det ligger på disken. De tæller ikke med i kvoten. På den måde kan en verden indlæse indhold fra spilleren, f.eks. ROM-filer til en emulator. En gemt fil med samme navn har forrang for spillerens fil.

`GetFiles` viser spillerens filer uanset tilladelsen Read User Files. Kun læsning kræver tilladelsen. Dialogboksen fortæller spillerne, at verdener ikke kan ændre disse filer, men i det nuværende klientbuild sletter `DeleteFile` spillerens fil, hvis Read User Files er givet. Undlad derfor at ændre dem. `RenameFile` gemmer en kopi under det nye navn, kaster derefter en undtagelse og lader spillerens fil ligge. Et kald til `WriteFile` med samme navn opretter en gemt fil, som derefter skjuler spillerens fil.

## Forskelle i det nuværende klientbuild [#differences-in-the-current-game-build]

Fillagerets kode i public-scripting build 27800895 er ældre end den i CCK 4.0.3-Preview.2-WASM. Testtilstanden i Unity-editoren bruger CCK's udgave. Et script kan derfor godt gemme filer i editoren og alligevel fejle i spillet. Skriv efter kolonnen for klientbuildet.

| Kald | Nuværende klientbuild | CCK 4.0.3-Preview.2-WASM i editoren |
| --- | --- | --- |
| `WriteFile(name, bytes)` eller `RenameFile` med et nyt filnavn | Kaster `ArgumentNullException`, medmindre `FileStorageReadRawFiles` er givet | Opretter filen |
| `WriteFile(name, bytes, offset)` med et nyt filnavn | Kaster en undtagelse med eller uden tilladelse til rå filer (`ArgumentNullException` eller `FileNotFoundException`) | Opretter filen |
| `ReadFile(name)` eller `GetFileSize(name)` med et navn, der ikke findes | Kaster en undtagelse (`ArgumentNullException` uden tilladelse til rå filer, `FileNotFoundException` med tilladelsen) | Returnerer en tom fil eller `0` |
| `DeleteFile(name)` med et navn, der ikke findes | Kaster `ArgumentNullException`, medmindre tilladelsen til rå filer er givet | Har ingen virkning |
| `DeleteFile` på en gemt fil | Kaster `IOException`, og filen bevares | Sletter filen |
| `RenameFile` på en gemt fil | Skriver filen under det nye navn og kaster derefter `IOException`, så begge navne bevares | Omdøber filen |
| `WriteFile(name, bytes, offset)` med `offset` større end 0 | Bevarer hele det gamle indhold og føjer `bytes` til slutningen uanset forskydningen | Kopierer de første `offset` byte (udfyldt med nuller ud over filens slutning), skriver `bytes` og bevarer derefter resten af det gamle indhold |
| `ReadFile(name, offset, 0)` med `offset` større end 0 | Returnerer en tom fil | Læser fra `offset` til slutningen |
| `GetFileSize(name)` | Størrelsen på disken, inklusive filhovedet på 129 byte og filnavnet | Kun datalængden |
| `GetFiles()` | Viser også alle de filer, spilleren har lagt i mappen, med eller uden tilladelse til rå filer | Viser kun spillerens filer, hvis tilladelsen til rå filer er givet |
| `GetTotalSize()`, før et andet kald har oprettet mappen | Kaster `DirectoryNotFoundException` | Returnerer `0` |
| `DeleteFile` på en af spillerens filer | Sletter filen | Kaster `UnauthorizedAccessException` |
| `RenameFile` på en af spillerens filer | Gemmer en kopi under det nye navn, kaster derefter `IOException` og bevarer spillerens fil | Kaster `UnauthorizedAccessException` |
| Negativ `offset` eller `length` | Værdien kontrolleres ikke | Kaster `ArgumentOutOfRangeException` |
| Navne med tegn uden for ASCII | Gemmes, men findes aldrig igen | Virker |
| `index.wasmdata` | Bruges aldrig til at finde filer, men kald, som finder en eksisterende fil, skriver til indekset, og det tæller med i kvoten | Bruges ikke |

Indtil et klientbuild overtager den nyere kode, skal scriptet anmode om `FileStorageReadRawFiles` sammen med `FileStorageApiAllowed`. Hold filnavnene korte og brug kun ASCII-tegn. Kald `FileExists` før `ReadFile`, `GetFileSize` eller `DeleteFile` (ét kald til `FileExists` opretter også den mappe, som `GetTotalSize` kræver). Kontrollér begge flag, før scriptet opretter en fil, og skriv hele filen igen med `WriteFile(name, bytes)`, hvis indholdet skal ændres ved en bestemt forskydning. Hvis scriptet skal føje data til slutningen, så opret først filen med `WriteFile(name, bytes)`, og brug først `WriteFile(name, bytes, GetFileSize(name))`, når filen findes. Det virker i klientbuildet, fordi enhver forskydning over 0 får kaldet til at skrive sidst i filen.

## Sikker lagring [#saving-safely]

Ved skrivning af en hel fil gemmes dataene i en midlertidig fil, som derefter erstatter den gamle. I det nuværende klientbuild slettes den gamle fil først, og erstatningen udføres også, hvis skrivningen mislykkes undervejs (f.eks. hvis disken er fuld). En mislykket skrivning kan derfor efterlade en afkortet fil. Hvis kvotekontrollen fejler, er der ingen risiko for filen, da kaldet kaster en undtagelse, før noget ændres. Er det vigtigt at bevare gemte data, så behold to kopier og skift mellem dem ved hver skrivning, som i eksemplet nedenfor. Gem også et versionsnummer i dataene, så scriptet kan genkende en beskadiget eller forældet fil.

Spillet maskerer hver fil med en tilfældig nøgle, som ligger i samme fil. Dialogboksen kalder det kryptering, men det skjuler kun dataene ved et hurtigt eftersyn. Alle kan læse eller redigere deres egne gemmefiler. Hold hemmelige oplysninger uden for lageret, og kontrollér alle indlæste værdier, da spilleren kan have ændret dem.

## Eksempel [#example]

Dette verdensscript bruger to gemmepladser, skriver skiftevis til dem og indlæser den nyeste, der kan læses uden fejl. Kald `Save` fra en knap eller fra din egen kode efter en ændring.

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

[BufferWriter og BufferReader](api/buffer-reader-writer.md) gør det nemt at pakke byte som i eksemplet. Eksemplet [Notesblok med fillager](examples/05-file-storage-notepad.md) gemmer tekst, og [Verdenstilladelser](world-permissions.md#complete-example) viser, hvordan indstillinger kan håndteres, selv når spilleren afslår adgang til lageret.

## Filernes placering [#where-the-files-are]

Hver verden får sin egen mappe og har derfor sin egen kvote og sine egne filnavne.

| System | Mappe |
| --- | --- |
| Windows | `%LOCALAPPDATA%\ChilloutVR\WorldData\<world ID>\LocalStorage\` |
| Linux med Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/Local/ChilloutVR/WorldData/<world ID>/LocalStorage/` i det Steam-bibliotek, hvor spillet er installeret |

Knappen Open Storage Folder på verdens tilladelsesside åbner mappen. Gemte filer hedder `<hash>.wasmdata`, så de kan ikke skelnes fra hinanden ud fra navnene. En fil, som spilleren selv lægger i mappen, beholder sit eget navn. En Build & Test-session bruger sit eget verdens-id, som er forskelligt fra den udgivne verdens id. Hvis du vil starte med et tomt lager under test, så forlad verdenen, slet mappen `LocalStorage`, og indlæs verdenen igen. Slet også `WasmPermissions.json` ved siden af mappen, hvis tilladelsesdialogen skal vises igen.

## Relaterede sider [#related]

[Verdenstilladelser](world-permissions.md) beskriver anmodningen om adgang til lageret og kvoten, [Grænser](limits.md) samler alle grænser ét sted, og [Tilladelser](permissions.md) forklarer, hvad et script har adgang til uden for lageret.
