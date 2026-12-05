---
title: Fillagring
description: Slik lagrer verdensskript i CVR filer på tvers av økter, slik ligger filene på disken, og slik fungerer lagringskvoten brukeren godkjenner. Siden beskriver også feil i det gjeldende spillbygget.
tags: [wasm, storage]
source: "WasmScripting.FileStorageManager (Assembly-CSharp.dll)"
sourceHash: "1c1571744847"
---

Verdensskript kan lagre data fra én økt til den neste. Rekvisitter og avatarer har ingen slik lagring. Hver verden har sin egen mappe, `ChilloutVR/WorldData/{worldId}/LocalStorage/`, under mappen for lokale programdata. Hver fil maskeres med XOR og en tilfeldig nøkkel på 128 byte. Du slår opp filer etter navn, mens de lagres under en hashverdi. I praksis fungerer det som et nøkkelverdilager. Lagringskvoten styres av verdenstillatelsene og er 4 MB med mindre du ber om mer.

## Forutsetninger

Skriptet må være et verdensskript. Funksjonene i `FileStorage` finnes bare i verdenslenkeren. I en rekvisitt eller avatar går hvert kall til en tom stub som returnerer en standardverdi.

Brukeren må også ha godkjent verdenstillatelsen `FileStorageApiAllowed`. Fram til da kaster hvert kall `WasmAccessDeniedException` med meldingen "File Storage API is currently not permitted." (se [Verdenstillatelser](world-permissions.md)). Alt du skriver, må få plass innenfor den godkjente grensen `FileStorageStorageLimit`.

I det gjeldende spillbygget trenger du også `FileStorageReadRawFiles` for å opprette en fil. Uten den tillatelsen gir oppslag på et filnavn som ennå ikke finnes, et tomt resultat, og det første kallet til `WriteFile` med navnet kaster `ArgumentNullException`. Se [Forskjeller i det gjeldende spillbygget](#differences-in-the-current-game-build).

## Be om tillatelse

I den gjeldende CCK-stubben er `WasmScripting.FileStorage` en enkel innpakning som sender alle kall rett til `FileStorageManager`. Hjelpefunksjonene `CanUseFileStorage` og `RequestUseFileStorage` mangler, så du må selv kalle `WorldPermissions.Request`. Be også om lesetilgang til råfiler, slik at skriptet kan opprette filer i det gjeldende spillbygget.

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

Håndter deretter `OnWorldPermissionsChanged` for å fortsette der du slapp når brukeren godkjenner forespørselen. Brukeren kan godkjenne lagring og samtidig avslå lesetilgang til råfiler, så sjekk begge flaggene.

```csharp
void OnWorldPermissionsChanged()
{
    var granted = WorldPermissions.CurrentPermissions;
    if (granted.FileStorageApiAllowed && granted.FileStorageReadRawFiles) LoadFromDisk();
}
```

## API-oversikt

`FileStorageBindings` (CCK-kopien heter `WasmScripting.FileStorageBindings`) definerer elleve vertsfunksjoner i importmodulen `CVR`. De er bare bundet i verdenslenkeren. Hver funksjon sjekker tilgangen med `(Any, Any, Any)` og kaller deretter `FileStorageManager.CheckAPIAccess`.

| Gjeste-API (`WasmScripting.FileStorage`) | Vertsimport | Merknader |
| --- | --- | --- |
| `CVRFile ReadFile(string name)` | `FileStorage_fn_ReadFile_1` | Leser hele filen. Verten setter av plass til resultatet i gjesteminnet. |
| `CVRFile ReadFile(string name, int offset, int length)` | `FileStorage_fn_ReadFile_2` | Leser et intervall. Resultatet er tomt hvis intervallet går forbi slutten av filen. |
| `void WriteFile(string name, Span<byte> bytes)` | `FileStorage_fn_WriteFile_1` | Erstatter filen og sjekker lagringskvoten. |
| `void WriteFile(string name, Span<byte> bytes, int offset)` | `FileStorage_fn_WriteFile_2` | Skal skrive fra en forskyvning, men legger dataene til på slutten i det gjeldende spillbygget. Se nedenfor. |
| `void DeleteFile(string name)` | `FileStorage_fn_DeleteFile_1` | |
| `void RenameFile(string oldName, string newName)` | `FileStorage_fn_RenameFile_1` | Endrer navnet innenfor samme verden. Kaster `IOException` hvis det nye navnet allerede er i bruk. |
| `bool FileExists(string name)` | `FileStorage_fn_FileExists_1` | |
| `string[] GetFiles()` | `FileStorage_fn_GetFiles_1` | Alle filnavnene. |
| `int GetFileSize(string name)` | `FileStorage_fn_GetFileSize_1` | Antall byte på disk i det gjeldende spillbygget, medregnet filhodet. |
| `long GetTotalSize()` | `FileStorage_fn_GetTotalSize_1` | Antall byte denne verdenen bruker. |
| `long GetTotalCapacity()` | `FileStorage_fn_GetTotalCapacity_1` | Gjeldende lagringskvote. |

Filnavn overføres mellom gjest og vert som UTF-8 (`WasmBindingUtils.ReadString`).

## Lagring på disk

```text
<LocalApplicationData>/ChilloutVR/WorldData/{worldId}/
  WasmPermissions.json       permission decisions (see World Permissions)
  LocalStorage/
    index.wasmdata           hash to original-name map
    {hash}.wasmdata          one committed file per entry
```

`FileStorageManager` skriver hver `.wasmdata`-fil i dette formatet.

```text
[ 1 byte      ] filename length (N), limit 100 chars
[ N bytes     ] UTF-8 filename
[ 128 bytes   ] random XOR key (one per file)
[ remaining   ] data XOR-masked with the 128-byte key (repeating)
```

Spillet skriver først til `{hash}.part.wasmdata`. Når skrivingen er ferdig, sletter spillet den gamle `{hash}.wasmdata`-filen og flytter den midlertidige filen på plass. Det skjer også hvis skrivingen kaster et unntak underveis, så en mislykket skriving kan etterlate en avkortet fil.

`index.wasmdata` teller med i lagringskvoten og grensen på 1000 filer, som alle andre `.wasmdata`-filer. I det gjeldende spillbygget lykkes aldri indeksoppslaget. Når en oppføring samsvarer med søket, avsluttes søket uten at filen blir funnet, og spillet leter i mappen i stedet. Når det finner filen der, skriver det en ny oppføring på (32 + navnelengden) × 2 + 2 byte i indeksen der lesingen stoppet. I en liten indeks er dette på slutten av filen, så indeksen vokser. Hvis indeksen er større enn lesebufferen eller søket stoppet ved et tidlig treff, kan oppføringen i stedet overskrive eksisterende byte. Indeksen gir dermed ingen pålitelig oversikt over filene dine, og hele indeksen teller med i lagringskvoten uansett hvor stor den blir.

## Filnavn og oppslag

Du oppgir logiske navn som `"player_stats.bin"` eller `"session/last-run.json"`. Spillet beregner en hashverdi fra navnet, så en skråstrek oppretter ingen undermappe. På disken består filnavnet alltid av én hashverdi. Tenk på det som et flatt navnerom, og legg eventuell gruppering i selve navnet.

## Lagringskvote

Standardverdien i en forespørsel er 4 MB (`FileStorageStorageLimit = 4194304` i `WorldPermissions` og CCK-stubben). En verden der ingen forespørsel har trådt i kraft, har en grense på 0. Brukeren kan endre grensen første gang spillet ber om tillatelse, eller senere i CVR-grensesnittet, som har 46 trinn fra 1 KB til 16 GB.

Hvis en skriving ville ført til at `sum(file sizes) + bufferSize` overstiger `_maxSizeLimit`, går `FileStorageManager.CheckCanWrite` gjennom innholdet i mappen og avviser skrivingen med et unntak. Du får også et unntak hvis du prøver å opprette en ny `.wasmdata`-fil når det allerede finnes 1000 (grensen er `MaxFileLimit = 1000`). `GetTotalCapacity()` returnerer gjeldende grense, og `GetTotalSize()` returnerer hvor mye plass som er brukt, medregnet filhodene og indeksen.

## Råfiler

Flagget `FileStorageReadRawFiles` lar verdenen lese råfiler som brukeren har lagt i mappen, altså filer som skriptet ikke har skrevet. De teller ikke med i lagringskvoten. Flagget er ment for store, skrivebeskyttede innholdspakker som brukeren selv legger i mappen. Lagringskvoten gjelder fremdeles når du skriver.

I det gjeldende spillbygget viser `GetFiles` alle filer i `LocalStorage/` som ikke ender på `.wasmdata`, uansett om brukeren har gitt tillatelsen. Du trenger likevel tillatelsen for å lese en av dem etter navn. Slike filer regnes som `IsUserFile`. De er uten XOR-maskering og teller ikke mot kvoten. Kall til `DeleteFile` eller `RenameFile` sletter eller flytter brukerens fil.

## Forskjeller i det gjeldende spillbygget

`FileStorageManager` i spillbygget (public-scripting, bygg 27001621) er eldre enn versjonen i CCK 4.0.3-Preview.2-WASM. Testmodus i editoren bruker CCK-kopien. Et skript som lagrer fint i Play Mode, kan derfor feile i spillet. Skriv koden etter kolonnen for spillbygget.

| Kall | Gjeldende spillbygg | CCK 4.0.3-Preview.2-WASM i editoren |
| --- | --- | --- |
| `WriteFile(name, bytes)` eller `RenameFile` med et navn som ingen fil har | Kaster `ArgumentNullException` hvis `FileStorageReadRawFiles` mangler | Oppretter filen |
| `WriteFile(name, bytes, offset)` med et navn som ingen fil har | Kaster et unntak med eller uten råfiltilgang (`ArgumentNullException` eller `FileNotFoundException`) | Oppretter filen |
| `ReadFile(name)` eller `GetFileSize(name)` med et navn som ingen fil har | Kaster et unntak (`ArgumentNullException` uten råfiltilgang, `FileNotFoundException` med råfiltilgang) | Returnerer en tom fil eller `0` |
| `DeleteFile(name)` med et navn som ingen fil har | Kaster `ArgumentNullException` hvis råfiltilgang mangler | Gjør ingenting |
| `WriteFile(name, bytes, offset)` med `offset` over 0 | Beholder hele det gamle innholdet og legger til `bytes` på slutten, uansett forskyvning | Kopierer de første `offset` bytene (fyller på med nuller forbi slutten av filen), skriver `bytes` og beholder så resten av det gamle innholdet |
| `ReadFile(name, offset, 0)` med `offset` over 0 | Returnerer en tom fil | Leser fra `offset` til slutten |
| `GetFileSize(name)` | Størrelsen på disk, medregnet filhodet på 129 byte pluss filnavnet | Bare datalengden |
| `GetFiles()` | Viser også alle filer som ikke ender på `.wasmdata`, med eller uten råfiltilgang | Viser bare brukerfiler når råfiltilgang er gitt |
| `GetTotalSize()` før et annet kall har opprettet `LocalStorage/` | Kaster `DirectoryNotFoundException` | Returnerer `0` |
| `DeleteFile` eller `RenameFile` på en av brukerens råfiler | Sletter eller flytter filen | Kaster `UnauthorizedAccessException` |
| Negativ `offset` eller `length` | Ingen kontroll | Kaster `ArgumentOutOfRangeException` |
| Navn med tegn utenfor ASCII | Lagres, men blir aldri funnet igjen, fordi filhodet lagrer antall tegn og oppslaget sammenligner det med antall byte i UTF-8 | Fungerer |
| `index.wasmdata` | Finner aldri en fil via indeksen. Kall som finner en eksisterende fil, skriver til indeksen, så den kan vokse eller få oppføringer overskrevet | Brukes ikke |

Fram til et spillbygg tar i bruk den nyere koden, ber du om både `FileStorageReadRawFiles` og `FileStorageApiAllowed`. Bruk bare ASCII i filnavn, og kall `FileExists` før `ReadFile`, `GetFileSize` eller `DeleteFile`. Ett kall til `FileExists` oppretter også mappen som `GetTotalSize` trenger. Sjekk begge flaggene før du oppretter en fil, og skriv hele filen på nytt med `WriteFile(name, bytes)` hvis du vil endre data ved en bestemt forskyvning. Hvis du vil legge til data på slutten, oppretter du først filen med `WriteFile(name, bytes)`. Når den finnes, kan du bruke `WriteFile(name, bytes, GetFileSize(name))`. Det fungerer i spillbygget fordi alle forskyvninger over 0 legger dataene til på slutten.

## Atomisitet

Når du skriver hele filen, går dataene via en midlertidig fil. I det gjeldende spillbygget slettes den gamle filen før den midlertidige flyttes på plass, og spillet flytter filen selv om skrivingen mislyktes. Behold en ekstra kopi eller legg en versjonsbyte i dataene hvis det er viktig å bevare lagringsfilen. Delvise skrivinger er heller ikke atomiske.

## Sikkerhet

Lagringen gir ingen kryptografisk beskyttelse. XOR med en nøkkel på et kjent sted i filen gjør bare dataene mindre lesbare. Alle med tilgang til filsystemet kan lese dem. Bruk fillagringen til vanlig lagret tilstand, og hold innloggingsopplysninger, tilgangstokener og andre hemmeligheter utenfor.

Innholdet tilhører mappen `{worldId}`, så hver verden får sin egen lagringskvote og sitt eget navnerom.

## Arbeid med binærdata

Filene består av byte uten typeinformasjon, så du velger serialiseringsformatet selv.

| Data | Format |
|------|--------|
| Små mengder strukturerte tilstandsdata | JSON (tilgjengelig via `System.Text.Json` i .NET). |
| Fast binærformat | `BinaryWriter` / `BinaryReader` eller `MemoryMarshal.AsBytes`. |
| Tabeller med primitive typer | Bare `MemoryMarshal.AsBytes`, for rask gjenbruk. |

## Kilde

| Type | Rolle |
|------|------|
| `FileStorageManager` | XOR-format på disk, håndheving av lagringskvoten og grenser på 1000 filer og 100 tegn per filnavn. |
| `FileStorageBindings` | Vertsbindinger (11 funksjoner). |
| `CVRFile` | Innpakning for verdien som returneres til gjesten (`byte[] Bytes`, `int Length`). |
| `WasmScripting.FileStorage` | Mellomlag for gjesten. |

## Se også

[Verdenstillatelser](world-permissions.md) beskriver tillatelsesflagget og glidebryteren for lagringskvoten, og [Tillatelser](permissions.md) forklarer hvorfor API-et bare finnes i verdener. [Eksemplet med en notisblokk som lagrer filer](examples/05-file-storage-notepad.md) viser hvordan det hele fungerer i praksis.
