---
title: Fillagring
description: Fillagring mellom økter for verdensskript i CVR, med filformatet på disk, lagringskvoten brukeren godkjenner og feilene i gjeldende spillbuild.
tags: [wasm, storage]
source: "WasmScripting.FileStorageManager (Assembly-CSharp.dll)"
sourceHash: "e0f2cca18d79"
---

Verdensskript kan lagre data som beholdes mellom økter, mens skript i propper og avatarer ikke har denne muligheten. Under mappen for lokale programdata har hver verden sin egen lagringsmappe, `ChilloutVR/WorldData/{worldId}/LocalStorage/`, der spillet XOR-maskerer hver fil med en tilfeldig nøkkel på 128 byte. Du oppgir filnavnet, mens spillet lagrer filen under en hashverdi, slik at fillagringen i praksis fungerer som et nøkkelverdilager. Lagringskvoten følger verdenstillatelsene og er på 4 MB med mindre forespørselen angir en høyere verdi.

## Forutsetninger [#prerequisites]

Fillagring krever et verdensskript, siden funksjonene i `FileStorage` bare finnes i verdenslenkeren. I propper og avatarer går hvert kall til en tom stub som returnerer en standardverdi.

Så lenge brukeren ikke har godkjent verdenstillatelsen `FileStorageApiAllowed`, kaster hvert kall `WasmAccessDeniedException` med meldingen «File Storage API is currently not permitted.» (se [Verdenstillatelser](world-permissions.md)). Alt skriptet skriver, må få plass innenfor den godkjente lagringskvoten `FileStorageStorageLimit`.

Gjeldende spillbuild krever også `FileStorageReadRawFiles` for å opprette filer. Uten den tillatelsen får skriptet et tomt resultat når det slår opp et ubrukt filnavn, slik at det første kallet til `WriteFile` med det navnet kaster `ArgumentNullException`. Se [forskjellene mellom spillet og CCKs testmodus](#differences-in-the-current-game-build).

## Forespørsel om tillatelse [#permission-request]

I den gjeldende CCK-stubben videresender `WasmScripting.FileStorage` alle kall direkte til `FileStorageManager`. Innpakningen har ingen hjelpefunksjoner som `CanUseFileStorage` eller `RequestUseFileStorage`, så du må kalle `WorldPermissions.Request` direkte. Ta med lesetilgang til råfiler i forespørselen, slik at skriptet kan opprette filer i gjeldende spillbuild.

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

Bruk deretter `OnWorldPermissionsChanged` til å fortsette operasjonen når brukeren godkjenner forespørselen. Kontroller begge flaggene, siden brukeren kan godkjenne fillagring og samtidig avslå lesetilgang til råfiler.

```csharp
void OnWorldPermissionsChanged()
{
    var granted = WorldPermissions.CurrentPermissions;
    if (granted.FileStorageApiAllowed && granted.FileStorageReadRawFiles) LoadFromDisk();
}
```

## API-oversikt [#api-surface]

`FileStorageBindings`, som heter `WasmScripting.FileStorageBindings` i CCK, definerer elleve vertsfunksjoner i importmodulen `CVR`, alle med binding bare i verdenslenkeren. Hver funksjon kontrollerer først tilgangen med `(Any, Any, Any)` og kaller deretter `FileStorageManager.CheckAPIAccess`.

| Gjeste-API (`WasmScripting.FileStorage`) | Vertsimport | Virkemåte |
| --- | --- | --- |
| `CVRFile ReadFile(string name)` | `FileStorage_fn_ReadFile_1` | Leser hele filen. Verten tildeler plass til resultatet i gjesteminnet. |
| `CVRFile ReadFile(string name, int offset, int length)` | `FileStorage_fn_ReadFile_2` | Leser et intervall og gir tomt resultat hvis intervallet går forbi filslutten. |
| `void WriteFile(string name, Span<byte> bytes)` | `FileStorage_fn_WriteFile_1` | Erstatter filen innenfor lagringskvoten. |
| `void WriteFile(string name, Span<byte> bytes, int offset)` | `FileStorage_fn_WriteFile_2` | Forskyvningen skal angi hvor skrivingen starter. Gjeldende spillbuild legger dataene til på slutten av filen, som beskrevet nedenfor. |
| `void DeleteFile(string name)` | `FileStorage_fn_DeleteFile_1` | |
| `void RenameFile(string oldName, string newName)` | `FileStorage_fn_RenameFile_1` | Gir filen nytt navn i samme verden og kaster `IOException` hvis det nye navnet allerede er i bruk. |
| `bool FileExists(string name)` | `FileStorage_fn_FileExists_1` | |
| `string[] GetFiles()` | `FileStorage_fn_GetFiles_1` | Liste over alle filnavnene. |
| `int GetFileSize(string name)` | `FileStorage_fn_GetFileSize_1` | Filstørrelsen på disk i gjeldende spillbuild, i byte og med filhodet medregnet. |
| `long GetTotalSize()` | `FileStorage_fn_GetTotalSize_1` | Lagringsplass brukt av verdenen, i byte. |
| `long GetTotalCapacity()` | `FileStorage_fn_GetTotalCapacity_1` | Gjeldende lagringskvote. |

Gjest og vert utveksler filnavn i UTF-8 (`WasmBindingUtils.ReadString`).

## Lagring på disk [#on-disk-layout]

```text
<LocalApplicationData>/ChilloutVR/WorldData/{worldId}/
  WasmPermissions.json       permission decisions (see World Permissions)
  LocalStorage/
    index.wasmdata           hash to original-name map
    {hash}.wasmdata          one committed file per entry
```

Dette er formatet `FileStorageManager` bruker for hver `.wasmdata`-fil.

```text
[ 1 byte      ] filename length (N), limit 100 chars
[ N bytes     ] UTF-8 filename
[ 128 bytes   ] random XOR key (one per file)
[ remaining   ] data XOR-masked with the 128-byte key (repeating)
```

Spillet skriver først til `{hash}.part.wasmdata` og erstatter deretter den gamle `{hash}.wasmdata`-filen ved å slette den og flytte den midlertidige filen på plass. Spillet gjør dette også hvis skrivingen kaster et unntak underveis, slik at en mislykket skriving kan etterlate en avkortet fil.

`index.wasmdata` teller med i både lagringskvoten og grensen på 1000 filer, på lik linje med andre `.wasmdata`-filer. I gjeldende spillbuild finner spillet aldri en fil ved indeksoppslag. Selv om spillet finner en oppføring som passer, avbryter det oppslaget uten å finne selve filen og går i stedet gjennom mappen. Finner spillet filen der, skriver det en ny oppføring på (32 + navnelengden) × 2 + 2 byte der lesingen av indeksen stoppet. I en liten indeks skjer dette ved filslutten, slik at indeksen vokser. Hvis indeksen er større enn lesebufferen eller søket stoppet ved et tidlig treff, kan den nye oppføringen overskrive byte som allerede ligger der. Indeksen gir dermed ingen pålitelig filoversikt, men opptar plass av lagringskvoten uansett hvor stor den blir.

## Filnavn og oppslag [#addressing]

Du viser til filene med logiske navn som `"player_stats.bin"` eller `"session/last-run.json"`. Siden spillet bruker én hashverdi av navnet som filnavn på disk, oppretter en skråstrek ingen undermappe. Navnerommet er flatt, så legg eventuell gruppering i selve navnet.

## Lagringskvote [#quota]

En forespørsel angir som standard 4 MB (`FileStorageStorageLimit = 4194304` i `WorldPermissions` og CCK-stubben), mens en verden der ingen forespørsel har trådt i kraft, har en kvote på 0. Brukeren kan endre kvoten når spillet ber om tillatelse første gang, eller senere i CVR-grensesnittet, der skalaen har 46 trinn fra 1 KB til 16 GB.

`sum(file sizes) + bufferSize` må holde seg innenfor `_maxSizeLimit`. Metoden `FileStorageManager.CheckCanWrite` går gjennom filene i mappen og kaster et unntak hvis skrivingen ville overskride lagringskvoten. Forsøk på å opprette en ny `.wasmdata`-fil når det allerede ligger 1000 slike filer i mappen, gir også et unntak (`MaxFileLimit = 1000`). `GetTotalCapacity()` returnerer gjeldende lagringskvote, mens `GetTotalSize()` returnerer plassen som er brukt, inkludert filhodene og indeksen.

## Råfiler [#raw-files]

Med `FileStorageReadRawFiles` kan verdenen lese råfiler som brukeren har lagt i mappen uten at filene belaster lagringskvoten. Dette er filer som skriptet selv ikke har skrevet. Tillatelsen er beregnet på store, skrivebeskyttede innholdspakker som brukeren legger der med vilje. Lagringskvoten gjelder fortsatt for all skriving.

I gjeldende spillbuild lister `GetFiles` opp alle filer i `LocalStorage/` som ikke ender på `.wasmdata`, uavhengig av om brukeren har gitt lesetilgang til råfiler. Selve oppslaget som leser en slik fil ved navn, krever tillatelsen. Spillet behandler filene som `IsUserFile`, uten XOR-maskering og uten å regne dem med i lagringskvoten. Brukerens fil blir slettet ved kall til `DeleteFile` eller flyttet ved kall til `RenameFile`.

## Forskjeller mellom spillet og CCKs testmodus [#differences-in-the-current-game-build]

Versjonen av `FileStorageManager` i spillet (public-scripting fra 2026-12-08, build 27217775, den stabile utgaven 2026.4.0 med skriptstøtte) er fortsatt eldre enn den CCK 4.0.3-Preview.2-WASM bruker i Unity-editoren. Et skript som lagrer data som forventet i Play Mode, kan derfor feile i spillet. Ta utgangspunkt i kolonnen for spillbuilden når du skriver skriptet.

| Kall | Gjeldende spillbuild | CCK 4.0.3-Preview.2-WASM i Unity-editoren |
| --- | --- | --- |
| `WriteFile(name, bytes)` eller `RenameFile` til et ubrukt filnavn | Kaster `ArgumentNullException` uten tillatelsen `FileStorageReadRawFiles` | Oppretter filen |
| `WriteFile(name, bytes, offset)` med et ubrukt filnavn | Kaster `ArgumentNullException` eller `FileNotFoundException` uavhengig av lesetilgang til råfiler | Oppretter filen |
| `ReadFile(name)` eller `GetFileSize(name)` for en fil som ikke finnes | Kaster `ArgumentNullException` uten lesetilgang til råfiler og `FileNotFoundException` med slik tilgang | Gir en tom fil eller `0` |
| `DeleteFile(name)` for en fil som ikke finnes | Kaster `ArgumentNullException` uten lesetilgang til råfiler | Har ingen virkning |
| `WriteFile(name, bytes, offset)` med `offset` større enn 0 | Legger `bytes` etter hele det gamle innholdet, uansett hvor stor forskyvningen er | Kopierer så mange byte som `offset` angir, med nuller hvis forskyvningen går forbi filslutten, skriver `bytes` og beholder resten av det gamle innholdet |
| `ReadFile(name, offset, 0)` med `offset` større enn 0 | Gir en tom fil | Leser fra `offset` til filslutten |
| `GetFileSize(name)` | Filstørrelsen på disk, inkludert filhodets 129 byte og filnavnet | Lengden på selve fildataene |
| `GetFiles()` | Tar også med alle filer som ikke ender på `.wasmdata`, uavhengig av lesetilgang til råfiler | Tar bare med brukerens filer hvis lesetilgang til råfiler er gitt |
| `GetTotalSize()` før noe annet kall har opprettet `LocalStorage/` | Kaster `DirectoryNotFoundException` | Gir `0` |
| `DeleteFile` eller `RenameFile` for en råfil brukeren har lagt inn | Sletter eller flytter brukerens fil | Kaster `UnauthorizedAccessException` |
| Negativ verdi for `offset` eller `length` | Kontrollerer ikke verdien | Kaster `ArgumentOutOfRangeException` |
| Filnavn med tegn utenfor ASCII | Spillet lagrer filen, men finner den aldri ved oppslag, fordi oppslaget sammenligner antallet tegn i filhodet med antallet byte i UTF-8 | Navnet fungerer ved lagring og oppslag |
| `index.wasmdata` | Spillet finner aldri en fil ved hjelp av indeksen. Kall som finner en eksisterende fil, skriver likevel til indeksen, slik at den kan vokse eller eksisterende oppføringer kan bli overskrevet | CCK bruker ikke indeksen |

Be om både `FileStorageReadRawFiles` og `FileStorageApiAllowed` fram til en spillbuild tar i bruk den nyere koden. Bruk bare ASCII-tegn i filnavn, og kall `FileExists` før `ReadFile`, `GetFileSize` eller `DeleteFile`. Det holder også med ett kall til `FileExists` for å opprette mappen som `GetTotalSize` trenger. Kontroller begge flaggene før du oppretter en fil. Hvis du vil endre data ved en bestemt forskyvning, skriver du hele filen på nytt med `WriteFile(name, bytes)`. Skal du legge til data på slutten av filen, oppretter du først filen med `WriteFile(name, bytes)` og bruker `WriteFile(name, bytes, GetFileSize(name))` først når filen finnes. I denne spillbuilden fører enhver forskyvning over 0 til at skrivingen fortsetter fra filslutten.

## Atomisitet [#atomicity]

Når skriptet skriver hele filen, bruker spillet en midlertidig fil. I gjeldende spillbuild sletter spillet den gamle filen før det flytter den midlertidige filen på plass, selv hvis skrivingen mislyktes. Hvis det får følger å miste en lagringsfil, bør du beholde en ekstra kopi eller legge inn en byte som angir dataversjonen. Skriving til deler av en fil er heller ikke atomisk.

## Sikkerhet [#security]

Lagringen gir ingen kryptografisk beskyttelse, fordi XOR med en nøkkel som ligger på et kjent sted i filen, bare maskerer dataene. Alle med tilgang til filsystemet kan lese dem. Bruk fillagringen til vanlige tilstandsdata, og hold innloggingsopplysninger, tilgangstokener og andre hemmeligheter utenfor.

Innholdet ligger i mappen `{worldId}`, slik at hver verden har sin egen lagringskvote og sitt eget navnerom.

## Binærdata og serialisering [#working-with-binary-data]

En fil er en samling byte uten typeinformasjon, og du velger selv hvilket serialiseringsformat skriptet skal bruke.

| Data | Format |
|------|--------|
| Små mengder strukturerte tilstandsdata | JSON via `System.Text.Json` i .NET. |
| Data i fast binærformat | `BinaryWriter` / `BinaryReader` eller `MemoryMarshal.AsBytes`. |
| Tabeller med primitive typer | `MemoryMarshal.AsBytes` alene for rask gjenbruk. |

## Kilde [#source]

| Type | Rolle |
|------|------|
| `FileStorageManager` | XOR-formatet på disk og kontroll av lagringskvoten og grensene på 1000 filer og 100 tegn per filnavn. |
| `FileStorageBindings` | Vertsbindinger (11 funksjoner). |
| `CVRFile` | Innpakning for returverdien til gjesten (`byte[] Bytes`, `int Length`). |
| `WasmScripting.FileStorage` | Mellomlag som gjesten kaller. |

## Se også [#related]

[Verdenstillatelser](world-permissions.md) beskriver tillatelsesflagget og glidebryteren for lagringskvoten, mens [Tillatelser](permissions.md) forklarer hvorfor bare verdener har tilgang til API-et. [Notisblokkeksemplet](examples/05-file-storage-notepad.md) viser hvordan tillatelsene og fillagringen fungerer sammen.
