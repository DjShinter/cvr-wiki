---
title: Fillager
description: Filformat og brugergodkendt kvote for data, som verdensscripts gemmer på tværs af sessioner, samt kendte fejl i det nuværende klientbuild.
tags: [wasm, storage]
source: "WasmScripting.FileStorageManager (Assembly-CSharp.dll)"
sourceHash: "e0f2cca18d79"
---

Kun verdensscripts kan gemme data på tværs af sessioner. Spillet gemmer filerne i en særskilt mappe for hver verden, `ChilloutVR/WorldData/{worldId}/LocalStorage/`, under lokale programdata og maskerer hver fil med XOR ved hjælp af en tilfældig nøgle på 128 byte. Scriptet slår en fil op ved navn, mens spillet bruger navnets hashværdi som filnavn på disken, så fillageret i praksis fungerer som et nøgle-værdi-lager. Verdenstilladelserne fastsætter kvoten, som er 4 MB, medmindre anmodningen angiver en højere værdi.

## Forudsætninger [#prerequisites]

Fillageret kræver et verdensscript, fordi funktionerne i `FileStorage` kun findes i verdenslinkeren. På props og avatarer ender hvert kald i en tom stub, der blot returnerer en standardværdi.

Indtil brugeren har givet verdenstilladelsen `FileStorageApiAllowed`, kaster hvert kald `WasmAccessDeniedException` med fejlmeddelelsen »File Storage API is currently not permitted.« (se [Verdenstilladelser](world-permissions.md)). Scriptet kan kun skrive data inden for den godkendte lagerkvote, `FileStorageStorageLimit`.

I det nuværende klientbuild kræver filoprettelse desuden `FileStorageReadRawFiles`. Uden tilladelsen finder et opslag på et nyt filnavn ingen fil, så det første kald til `WriteFile` med navnet kaster `ArgumentNullException`. Afsnittet [Forskelle i det nuværende klientbuild](#differences-in-the-current-game-build) beskriver, hvornår det sker.

## Anmodning om tilladelse [#permission-request]

I den nuværende CCK-stub videresender `WasmScripting.FileStorage` alle kald direkte til `FileStorageManager`. Stubben har hverken hjælpefunktionen `CanUseFileStorage` eller `RequestUseFileStorage`, så kald selv `WorldPermissions.Request`. Medtag tilladelsen til at læse rå filer i anmodningen, så scriptet også kan oprette filer i det nuværende klientbuild.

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

Håndtér derefter `OnWorldPermissionsChanged`, så scriptet kan fortsætte, hvor det slap, når brugeren har givet tilladelse. Kontrollér begge flag, da brugeren kan give adgang til fillageret og samtidig afslå læsning af rå filer.

```csharp
void OnWorldPermissionsChanged()
{
    var granted = WorldPermissions.CurrentPermissions;
    if (granted.FileStorageApiAllowed && granted.FileStorageReadRawFiles) LoadFromDisk();
}
```

## API-grænseflade [#api-surface]

`FileStorageBindings` (i CCK `WasmScripting.FileStorageBindings`) definerer elleve værtsfunktioner i importmodulet `CVR`. Kun verdenslinkeren binder funktionerne, og hver funktion kontrollerer først adgangen med `(Any, Any, Any)` og kalder derefter `FileStorageManager.CheckAPIAccess`.

| Gæstens API (`WasmScripting.FileStorage`) | Værtsimport | Bemærkninger |
| --- | --- | --- |
| `CVRFile ReadFile(string name)` | `FileStorage_fn_ReadFile_1` | Læser hele filen, og værten allokerer plads til resultatet i gæstens hukommelse. |
| `CVRFile ReadFile(string name, int offset, int length)` | `FileStorage_fn_ReadFile_2` | Læser et udsnit af filen. Resultatet er tomt, hvis udsnittet rækker ud over slutningen. |
| `void WriteFile(string name, Span<byte> bytes)` | `FileStorage_fn_WriteFile_1` | Erstatter filen, hvis skrivningen holder sig inden for kvoten. |
| `void WriteFile(string name, Span<byte> bytes, int offset)` | `FileStorage_fn_WriteFile_2` | Skal skrive data ved den angivne forskydning, men føjer dem i det nuværende klientbuild til slutningen af filen (se nedenfor). |
| `void DeleteFile(string name)` | `FileStorage_fn_DeleteFile_1` | |
| `void RenameFile(string oldName, string newName)` | `FileStorage_fn_RenameFile_1` | Omdøber filen inden for samme verden og kaster `IOException`, hvis det nye navn allerede er i brug. |
| `bool FileExists(string name)` | `FileStorage_fn_FileExists_1` | |
| `string[] GetFiles()` | `FileStorage_fn_GetFiles_1` | Returnerer alle filnavne. |
| `int GetFileSize(string name)` | `FileStorage_fn_GetFileSize_1` | Returnerer filens størrelse i byte på disken. I det nuværende klientbuild tæller filhovedet med. |
| `long GetTotalSize()` | `FileStorage_fn_GetTotalSize_1` | Returnerer, hvor mange byte verdenen bruger. |
| `long GetTotalCapacity()` | `FileStorage_fn_GetTotalCapacity_1` | Returnerer den aktuelle kvote. |

Filnavnene er kodet som UTF-8 ved overførslen mellem gæst og vært (`WasmBindingUtils.ReadString`).

## Filstruktur på disken [#on-disk-layout]

```text
<LocalApplicationData>/ChilloutVR/WorldData/{worldId}/
  WasmPermissions.json       permission decisions (see World Permissions)
  LocalStorage/
    index.wasmdata           hash to original-name map
    {hash}.wasmdata          one committed file per entry
```

`FileStorageManager` bruger følgende format til alle `.wasmdata`-filer.

```text
[ 1 byte      ] filename length (N), limit 100 chars
[ N bytes     ] UTF-8 filename
[ 128 bytes   ] random XOR key (one per file)
[ remaining   ] data XOR-masked with the 128-byte key (repeating)
```

Spillet skriver først til `{hash}.part.wasmdata`, hvorefter det sletter den gamle `{hash}.wasmdata` og flytter den midlertidige fil på plads. Fordi spillet også gør det, hvis skrivningen kaster en undtagelse undervejs, kan en mislykket skrivning efterlade en afkortet fil.

`index.wasmdata` tæller med i kvoten og i grænsen på 1000 filer ligesom andre `.wasmdata`-filer. I det nuværende klientbuild finder spillet aldrig en fil via indekset. Når en post matcher, stopper opslaget uden resultat, og spillet gennemgår mappen i stedet. Finder spillet filen i mappen, skriver det en ny post på (32 + navnets længde) × 2 + 2 byte på det sted i indekset, hvor læsningen stoppede. Ved et lille indeks ligger det sted sidst i filen, så indekset vokser. Hvis indekset er større end læsebufferen, eller opslaget stoppede ved et match tidligere i filen, kan den nye post i stedet overskrive eksisterende byte. Indekset giver derfor ingen pålidelig oversigt over filerne, og hele dets størrelse tæller med i kvoten.

## Filnavne [#addressing]

Angiv et logisk filnavn som `"player_stats.bin"` eller `"session/last-run.json"`. Spillet gemmer hver fil under én hashværdi, så en skråstreg i det logiske navn opretter ingen undermappe. Alle filer ligger dermed i samme flade navnerum. Brug selve navnene til at gruppere dem.

## Kvote [#quota]

Standardkvoten i en anmodning er 4 MB (`FileStorageStorageLimit = 4194304` i `WorldPermissions` og CCK-stubben). For en verden, hvor ingen anmodning endnu er trådt i kraft, er kvoten 0. Brugeren kan justere kvoten i 46 trin fra 1 KB til 16 GB, enten første gang spillet beder om tilladelse eller senere i CVR's brugerflade.

Hvis en skrivning vil bringe `sum(file sizes) + bufferSize` over `_maxSizeLimit`, afviser `FileStorageManager.CheckCanWrite` den med en undtagelse efter at have gennemgået mappens indhold. Forsøg på at oprette en ny `.wasmdata`-fil udløser også en undtagelse, hvis der allerede er 1000 filer (grænsen `MaxFileLimit = 1000`). `GetTotalCapacity()` angiver den gældende kvote, mens `GetTotalSize()` angiver forbruget inklusive filhoveder og indeks.

## Rå filer [#raw-files]

Det andet flag, `FileStorageReadRawFiles`, giver verdenen lov til at læse rå filer uden for kvoten. Det er filer, som brugeren selv har lagt i mappen, og som scriptet ikke har skrevet. Tilladelsen er beregnet til store, skrivebeskyttede indholdspakker, som brugeren bevidst lægger i mappen. Kvoten gælder stadig, når scriptet skriver filer.

I det nuværende klientbuild viser `GetFiles` alle filer i `LocalStorage/`, hvis navn ikke ender på `.wasmdata`, uanset om brugeren har givet tilladelsen. Scriptet kan dog kun læse en sådan fil ved navn, hvis flaget er sat. Spillet behandler filerne som `IsUserFile`, så de hverken maskeres med XOR eller tæller med i kvoten. Et kald til `DeleteFile` eller `RenameFile` sletter eller flytter selve brugerens fil.

## Forskelle i det nuværende klientbuild [#differences-in-the-current-game-build]

Klientbuildet (public-scripting fra 2026-12-08, build 27217775, den stabile udgave 2026.4.0 med scripting) bruger stadig en ældre udgave af `FileStorageManager` end CCK 4.0.3-Preview.2-WASM. Testtilstanden i Unity-editoren bruger CCK's udgave, så et script kan gemme filer i Play Mode og alligevel fejle i spillet. Skriv derfor dit script efter kolonnen for klientbuildet.

| Kald | Nuværende klientbuild | CCK 4.0.3-Preview.2-WASM i Unity-editoren |
| --- | --- | --- |
| `WriteFile(name, bytes)` eller `RenameFile` med et navn uden en tilhørende fil | Kaster `ArgumentNullException`, hvis brugeren ikke har givet `FileStorageReadRawFiles` | Opretter filen |
| `WriteFile(name, bytes, offset)` med et navn uden en tilhørende fil | Kaster `ArgumentNullException` eller `FileNotFoundException`, uanset om brugeren har givet tilladelse til rå filer | Opretter filen |
| `ReadFile(name)` eller `GetFileSize(name)` med et navn uden en tilhørende fil | Kaster `ArgumentNullException` uden tilladelse til rå filer og `FileNotFoundException` med tilladelsen | Returnerer henholdsvis en tom fil og `0` |
| `DeleteFile(name)` med et navn uden en tilhørende fil | Kaster `ArgumentNullException`, hvis tilladelsen til rå filer mangler | Har ingen virkning |
| `WriteFile(name, bytes, offset)`, når `offset` er større end 0 | Bevarer hele det eksisterende indhold og føjer `bytes` til slutningen uanset forskydningen | Kopierer de første `offset` byte og udfylder med nuller, hvis forskydningen går ud over filens slutning. Derefter skriver kaldet `bytes` og bevarer resten af det eksisterende indhold |
| `ReadFile(name, offset, 0)`, når `offset` er større end 0 | Returnerer en tom fil | Læser fra `offset` til filens slutning |
| `GetFileSize(name)` | Returnerer filens størrelse på disken inklusive filhovedets 129 byte og filnavnet | Returnerer kun datalængden |
| `GetFiles()` | Medtager alle filer, hvis navn ikke ender på `.wasmdata`, uanset tilladelsen til rå filer | Medtager kun brugerens filer, hvis der er givet tilladelse til rå filer |
| `GetTotalSize()`, før et andet kald har oprettet `LocalStorage/` | Kaster `DirectoryNotFoundException` | Returnerer `0` |
| `DeleteFile` eller `RenameFile` på en rå fil, som brugeren har lagt i mappen | Sletter eller flytter brugerens fil | Kaster `UnauthorizedAccessException` |
| Negativ værdi for `offset` eller `length` | Værdien kontrolleres ikke | Kaster `ArgumentOutOfRangeException` |
| Filnavne med tegn uden for ASCII | Spillet gemmer filen, men finder den aldrig igen, fordi filhovedet angiver antallet af tegn, mens opslaget sammenligner med antallet af byte i UTF-8 | Understøttes |
| `index.wasmdata` | Spillet finder aldrig en fil via indekset, men skriver til det, når et kald finder en eksisterende fil. Indekset kan derfor vokse, og gamle poster kan blive overskrevet | CCK bruger ikke indekset |

Indtil klienten bruger den nyere kode, skal scriptet anmode om `FileStorageReadRawFiles` sammen med `FileStorageApiAllowed`. Brug kun ASCII-tegn i filnavne, og kald `FileExists` før `ReadFile`, `GetFileSize` eller `DeleteFile`. Ét kald til `FileExists` opretter også den mappe, som `GetTotalSize` kræver. Kontrollér begge flag, før scriptet opretter en fil. Skal scriptet ændre data ved en bestemt forskydning, så skriv hele filen igen med `WriteFile(name, bytes)`. Hvis scriptet skal føje data til slutningen, så opret først filen med `WriteFile(name, bytes)`, og brug først `WriteFile(name, bytes, GetFileSize(name))`, når filen findes. Det virker i klientbuildet, fordi en forskydning over 0 altid får kaldet til at skrive sidst i filen.

## Atomicitet [#atomicity]

Når scriptet skriver en hel fil, går dataene først til en midlertidig fil. Det nuværende klientbuild sletter den gamle fil, før det flytter den midlertidige fil på plads, og flytter den også, hvis skrivningen mislykkes. Hvis det er vigtigt at undgå tab af en gemmefil, så behold en ekstra kopi, eller gem en versionsbyte sammen med dataene. Delvise skrivninger er heller ikke atomare.

## Sikkerhed [#security]

Fillageret giver ingen kryptografisk beskyttelse, for en XOR-nøgle på et kendt sted i filen slører blot dataene. Alle med adgang til filsystemet kan derfor læse dem. Brug fillageret til almindelige tilstandsdata, og hold loginoplysninger, tokens og andre hemmeligheder uden for lageret.

Dataene er knyttet til mappen `{worldId}`, så hver verden har sin egen kvote og sit eget navnerum.

## Binære data [#working-with-binary-data]

Da fillageret kun gemmer en række byte uden typeoplysninger, vælger du selv formatet til serialisering.

| Data | Format |
|------|--------|
| Små mængder strukturerede tilstandsdata | JSON via .NET-biblioteket `System.Text.Json`. |
| Data i et fast binært format | `BinaryWriter` og `BinaryReader` eller `MemoryMarshal.AsBytes`. |
| Arrays med værdier af primitive typer | `MemoryMarshal.AsBytes` alene, så dataene hurtigt kan genbruges. |

## Kilde [#source]

| Type | Rolle |
|------|------|
| `FileStorageManager` | XOR-formatet på disken og håndhævelse af kvoten og grænserne på 1000 filer og 100 tegn pr. filnavn. |
| `FileStorageBindings` | Bindinger til de 11 værtsfunktioner. |
| `CVRFile` | Type, der samler returdataene til gæsten (`byte[] Bytes`, `int Length`). |
| `WasmScripting.FileStorage` | Adapter, som gæsten kalder. |

## Relaterede sider [#related]

[Verdenstilladelser](world-permissions.md) beskriver tilladelsesflaget og skyderen, som brugeren indstiller kvoten med, mens [Tilladelser](permissions.md) forklarer, hvorfor fillagerets API kun er tilgængeligt i verdener. Eksemplet [Notesblok med fillager](examples/05-file-storage-notepad.md) viser funktionerne i brug.
