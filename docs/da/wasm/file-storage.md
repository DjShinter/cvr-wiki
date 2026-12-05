---
title: Fillager
description: Sådan gemmer verdensscripts filer på tværs af sessioner, sådan fungerer filformatet og den kvote, brugeren godkender, og her opstår der fejl i det nuværende klientbuild.
tags: [wasm, storage]
source: "WasmScripting.FileStorageManager (Assembly-CSharp.dll)"
sourceHash: "1c1571744847"
---

Med et verdensscript kan du gemme data på tværs af sessioner. Det kan du ikke med scripts på props eller avatarer. Hver verden har sin egen mappe, `ChilloutVR/WorldData/{worldId}/LocalStorage/`, under mappen med lokale programdata. Hver fil maskeres med XOR med en tilfældig nøgle på 128 byte. Du bruger filnavnet til opslag, mens filen på disken får en hashværdi som navn. I praksis fungerer det som et nøgle-værdi-lager. Kvoten fastsættes via verdenstilladelserne og er normalt 4 MB, medmindre du beder om mere.

## Forudsætninger

Brug et verdensscript. Funktionerne i `FileStorage` findes kun i verdenslinkeren. På en prop eller avatar går alle kald til en tom stub, der returnerer en standardværdi.

Brugeren skal også godkende verdenstilladelsen `FileStorageApiAllowed`. Indtil da kaster alle kald `WasmAccessDeniedException` med beskeden "File Storage API is currently not permitted." (se [Verdenstilladelser](world-permissions.md)). Alt, hvad du skriver, skal holde sig inden for den godkendte `FileStorageStorageLimit`.

I det nuværende klientbuild skal du også have `FileStorageReadRawFiles` for at oprette en fil. Uden tilladelsen giver opslag på et filnavn, der endnu ikke findes, intet resultat. Første kald til `WriteFile` med det navn kaster derfor `ArgumentNullException`. Se [Forskelle i det nuværende klientbuild](#differences-in-the-current-game-build).

## Bed om tilladelse

I den nuværende CCK-stub er `WasmScripting.FileStorage` en enkel wrapper, der sender hvert kald direkte videre til `FileStorageManager`. Der er ingen hjælpefunktioner som `CanUseFileStorage` eller `RequestUseFileStorage`, så kald selv `WorldPermissions.Request`. Bed også om lov til at læse rå filer, så du kan oprette nye filer i det nuværende klientbuild.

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

Håndter derefter `OnWorldPermissionsChanged`, så scriptet fortsætter, når brugeren har godkendt tilladelserne. Brugeren kan godkende lagring og samtidig afvise læsning af rå filer, så tjek begge flag.

```csharp
void OnWorldPermissionsChanged()
{
    var granted = WorldPermissions.CurrentPermissions;
    if (granted.FileStorageApiAllowed && granted.FileStorageReadRawFiles) LoadFromDisk();
}
```

## API-grænseflade

`FileStorageBindings` (i CCK hedder typen `WasmScripting.FileStorageBindings`) definerer elleve værtsfunktioner i importmodulet `CVR`. De bindes kun i verdenslinkeren. Hver funktion kontrollerer adgangen med `(Any, Any, Any)` og kalder derefter `FileStorageManager.CheckAPIAccess`.

| Gæstens API (`WasmScripting.FileStorage`) | Værtsimport | Bemærkninger |
| --- | --- | --- |
| `CVRFile ReadFile(string name)` | `FileStorage_fn_ReadFile_1` | Læser hele filen. Værten allokerer plads til resultatet i gæstens hukommelse. |
| `CVRFile ReadFile(string name, int offset, int length)` | `FileStorage_fn_ReadFile_2` | Læser et udsnit. Giver et tomt resultat, hvis udsnittet går ud over filens slutning. |
| `void WriteFile(string name, Span<byte> bytes)` | `FileStorage_fn_WriteFile_1` | Erstatter filen og håndhæver kvoten. |
| `void WriteFile(string name, Span<byte> bytes, int offset)` | `FileStorage_fn_WriteFile_2` | Beregnet til at skrive ved en forskydning. I det nuværende klientbuild føjes data til slutningen (se nedenfor). |
| `void DeleteFile(string name)` | `FileStorage_fn_DeleteFile_1` | |
| `void RenameFile(string oldName, string newName)` | `FileStorage_fn_RenameFile_1` | Omdøber inden for samme verden. Kaster `IOException`, hvis det nye navn allerede er i brug. |
| `bool FileExists(string name)` | `FileStorage_fn_FileExists_1` | |
| `string[] GetFiles()` | `FileStorage_fn_GetFiles_1` | Returnerer alle navne. |
| `int GetFileSize(string name)` | `FileStorage_fn_GetFileSize_1` | Størrelsen i byte på disken, inklusive filhovedet i det nuværende klientbuild. |
| `long GetTotalSize()` | `FileStorage_fn_GetTotalSize_1` | Antal byte, verdenen bruger. |
| `long GetTotalCapacity()` | `FileStorage_fn_GetTotalCapacity_1` | Gældende kvote. |

Navne overføres mellem gæst og vært som UTF-8 (`WasmBindingUtils.ReadString`).

## Filstruktur på disken

```text
<LocalApplicationData>/ChilloutVR/WorldData/{worldId}/
  WasmPermissions.json       permission decisions (see World Permissions)
  LocalStorage/
    index.wasmdata           hash to original-name map
    {hash}.wasmdata          one committed file per entry
```

`FileStorageManager` skriver hver `.wasmdata`-fil i dette format.

```text
[ 1 byte      ] filename length (N), limit 100 chars
[ N bytes     ] UTF-8 filename
[ 128 bytes   ] random XOR key (one per file)
[ remaining   ] data XOR-masked with the 128-byte key (repeating)
```

Spillet skriver først til `{hash}.part.wasmdata`. Når skrivningen er færdig, sletter spillet den gamle `{hash}.wasmdata` og flytter den midlertidige fil på plads. Det sker også, hvis skrivningen kaster en undtagelse undervejs. En mislykket skrivning kan derfor efterlade en afkortet fil.

`index.wasmdata` tæller med i kvoten og i grænsen på 1000 filer på samme måde som andre `.wasmdata`-filer. I det nuværende klientbuild lykkes indeksopslaget aldrig. Når en post matcher, stopper søgningen uden at finde filen, og spillet gennemgår i stedet mappen. Når spillet finder filen dér, skriver det endnu en post på (32 + navnets længde) × 2 + 2 byte i indekset dér, hvor læsningen stoppede. I et lille indeks er det sidst i filen, så indekset vokser. Hvis indekset er større end læsebufferen, eller hvis søgningen stoppede ved et tidligt match, kan posten overskrive eksisterende byte. Indekset giver derfor ingen pålidelig oversigt over dine filer, og hele dets størrelse tæller med i kvoten.

## Filnavne

Brug logiske navne som `"player_stats.bin"` eller `"session/last-run.json"`. Filen på disken får en enkelt hashværdi som navn, så en skråstreg i det logiske navn opretter ingen undermappe. Betragt det som ét fladt navnerum, og brug selve navnet til at gruppere filerne.

## Kvote

En anmodning bruger som standard 4 MB (`FileStorageStorageLimit = 4194304` i `WorldPermissions` og i CCK-stubben). Hvis der aldrig er trådt en anmodning i kraft for en verden, er grænsen 0. Brugeren kan ændre grænsen første gang, spillet beder om tilladelse, eller senere i CVR's brugerflade, hvor der er 46 trin fra 1 KB til 16 GB.

Hvis en skrivning vil bringe `sum(file sizes) + bufferSize` over `_maxSizeLimit`, kaster kaldet en undtagelse. `FileStorageManager.CheckCanWrite` gennemgår nemlig mappens indhold og afviser skrivningen. Forsøg på at oprette en ny `.wasmdata`-fil kaster også en undtagelse, hvis der allerede er 1000 filer (grænsen `MaxFileLimit = 1000`). `GetTotalCapacity()` returnerer den gældende kvote, og `GetTotalSize()` returnerer det aktuelle forbrug inklusive filhoveder og indeks.

## Rå filer

Med det andet flag, `FileStorageReadRawFiles`, kan verdenen læse rå filer, som brugeren selv har lagt i mappen (filer, scriptet ikke har skrevet). De tæller ikke med i kvoten. Det er beregnet til store, skrivebeskyttede indholdspakker, som brugeren selv vælger at lægge i mappen. Når scriptet skriver filer, gælder kvoten stadig.

I det nuværende klientbuild viser `GetFiles` alle filer i `LocalStorage/`, der ikke ender på `.wasmdata`, uanset om brugeren har givet tilladelsen. Du kan kun læse dem ved navn, hvis flaget er slået til. Filerne regnes som `IsUserFile` og er hverken XOR-maskerede eller omfattet af kvoten. Kalder du `DeleteFile` eller `RenameFile` på en af dem, sletter eller flytter du brugerens fil.

## Forskelle i det nuværende klientbuild

`FileStorageManager` i klientbuildet (public-scripting, build 27001621) er ældre end udgaven i CCK 4.0.3-Preview.2-WASM. Testtilstanden i Unity bruger CCK's udgave, så et script, der gemmer fint i Play Mode, kan stadig fejle i spillet. Gå efter kolonnen for klientbuildet, når du skriver dit script.

| Kald | Nuværende klientbuild | CCK 4.0.3-Preview.2-WASM i Unity-editoren |
| --- | --- | --- |
| `WriteFile(name, bytes)` eller `RenameFile` med et nyt filnavn | Kaster `ArgumentNullException`, medmindre brugeren har godkendt `FileStorageReadRawFiles` | Opretter filen |
| `WriteFile(name, bytes, offset)` med et nyt filnavn | Kaster en undtagelse med eller uden tilladelse til rå filer (`ArgumentNullException` eller `FileNotFoundException`) | Opretter filen |
| `ReadFile(name)` eller `GetFileSize(name)` med et filnavn, der ikke findes | Kaster en undtagelse (`ArgumentNullException` uden tilladelse til rå filer, `FileNotFoundException` med tilladelsen) | Returnerer en tom fil eller `0` |
| `DeleteFile(name)` med et filnavn, der ikke findes | Kaster `ArgumentNullException`, medmindre brugeren har givet tilladelse til rå filer | Gør ingenting |
| `WriteFile(name, bytes, offset)` med `offset` over 0 | Beholder hele det gamle indhold og føjer `bytes` til sidst, uanset forskydningen | Kopierer de første `offset` byte (udfyldt med nuller, hvis forskydningen går ud over filens slutning), skriver `bytes` og beholder derefter resten af det gamle indhold |
| `ReadFile(name, offset, 0)` med `offset` over 0 | Returnerer en tom fil | Læser fra `offset` til slutningen |
| `GetFileSize(name)` | Størrelsen på disken, inklusive filhovedets 129 byte plus navnet | Kun datalængden |
| `GetFiles()` | Viser også alle filer, der ikke ender på `.wasmdata`, uanset tilladelsen til rå filer | Viser kun brugerens filer, hvis brugeren har givet tilladelse til rå filer |
| `GetTotalSize()` før et andet kald har oprettet `LocalStorage/` | Kaster `DirectoryNotFoundException` | Returnerer `0` |
| `DeleteFile` eller `RenameFile` på en af brugerens rå filer | Sletter eller flytter filen | Kaster `UnauthorizedAccessException` |
| Negativ `offset` eller `length` | Kontrollerer ikke værdien | Kaster `ArgumentOutOfRangeException` |
| Navne med tegn uden for ASCII | Filen gemmes, men opslag finder den aldrig igen, fordi filhovedet gemmer antal tegn, og opslaget sammenligner det med antal byte i UTF-8 | Virker |
| `index.wasmdata` | Bruges aldrig til at finde en fil, men kald, der finder en eksisterende fil, skriver til indekset, så det kan vokse, eller poster kan blive overskrevet | Bruges ikke |

Indtil et klientbuild bruger den nyere kode, skal du anmode om `FileStorageReadRawFiles` sammen med `FileStorageApiAllowed`. Brug kun ASCII i filnavne. Kald `FileExists` før `ReadFile`, `GetFileSize` eller `DeleteFile`. Ét kald til `FileExists` opretter også den mappe, som `GetTotalSize` skal bruge. Tjek begge flag, før du opretter en fil, og skriv hele filen på ny med `WriteFile(name, bytes)` frem for at ændre en del af den ved en forskydning. Vil du føje data til slutningen, så opret filen med `WriteFile(name, bytes)`, og brug først `WriteFile(name, bytes, GetFileSize(name))`, når filen findes. Det virker i klientbuildet, fordi enhver forskydning over 0 føjer data til slutningen.

## Atomicitet

Når du skriver en hel fil, går data først til en midlertidig fil. I det nuværende klientbuild sletter spillet dog den gamle fil, før det flytter den midlertidige fil på plads, og flytningen sker også efter en mislykket skrivning. Behold en ekstra kopi, eller læg en versionsbyte i dataene, hvis det er vigtigt at undgå at miste en gemmefil. Delvise skrivninger er heller ikke atomare.

## Sikkerhed

Fillageret er ikke kryptografisk sikkert. XOR med en nøgle på et kendt sted i filen skjuler kun dataene, og enhver med adgang til filsystemet kan læse dem. Brug lageret til almindelig gemt tilstand, og hold loginoplysninger, tokens og andre hemmeligheder ude af det.

Indholdet hører til mappen `{worldId}`. Hver verden har derfor sin egen kvote og sit eget navnerum.

## Arbejd med binære data

Filerne består af byte uden typeoplysninger, så du vælger selv serialiseringsformatet.

| Data | Format |
|------|--------|
| Små mængder struktureret tilstand | JSON (tilgængelig via .NET `System.Text.Json`). |
| Fast binært format | `BinaryWriter` / `BinaryReader` eller `MemoryMarshal.AsBytes`. |
| Arrays af primitive typer | Brug `MemoryMarshal.AsBytes` alene, så du hurtigt kan genbruge dataene. |

## Kilde

| Type | Rolle |
|------|------|
| `FileStorageManager` | XOR-format på disken, håndhævelse af kvoten, højst 1000 filer og højst 100 tegn pr. filnavn. |
| `FileStorageBindings` | Værtsbindinger (11 funktioner). |
| `CVRFile` | Wrapper til returværdien i gæsten (`byte[] Bytes`, `int Length`). |
| `WasmScripting.FileStorage` | Adapter til gæsten. |

## Se også

[Verdenstilladelser](world-permissions.md) gennemgår tilladelsesflaget og skyderen til kvoten, og [Tilladelser](permissions.md) forklarer, hvorfor API'et kun findes i verdener. Eksemplet [Notesblok med fillager](examples/05-file-storage-notepad.md) viser, hvordan det hele hænger sammen.
