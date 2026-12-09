---
title: Bestandsopslag
description: Bestandsopslag tussen sessies voor CVR-wereldscripts, met de indeling op schijf, het door de gebruiker goedgekeurde opslagquotum en de afwijkingen in de huidige build.
tags: [wasm, storage]
source: "WasmScripting.FileStorageManager (Assembly-CSharp.dll)"
sourceHash: "e0f2cca18d79"
---

Alleen wereldscripts kunnen gegevens tussen sessies bewaren. Onder de map voor lokale toepassingsgegevens heeft elke wereld een map `ChilloutVR/WorldData/{worldId}/LocalStorage/`, waarin CVR elk bestand maskeert met XOR en een willekeurige sleutel van 128 bytes. Scripts gebruiken de oorspronkelijke naam, terwijl CVR op schijf de hash van die naam gebruikt. Zo dient de bestandsnaam als sleutel voor de opgeslagen gegevens. Het opslagquotum valt onder de wereldrechten en bedraagt 4 MB, tenzij de aanvraag een groter quotum vermeldt.

## Vereisten [#prerequisites]

Voor bestandsopslag is een wereldscript nodig, omdat de functies van `FileStorage` alleen in de wereldlinker beschikbaar zijn. Vanuit een prop of avatar komt elke aanroep uit bij een lege stub die een standaardwaarde teruggeeft.

Zolang de gebruiker het wereldrecht `FileStorageApiAllowed` niet heeft verleend, leidt elke aanroep tot een `WasmAccessDeniedException` met de melding ‘File Storage API is currently not permitted.’ (zie [Wereldrechten](world-permissions.md)). Bij het schrijven geldt de goedgekeurde limiet in `FileStorageStorageLimit`.

Voor het aanmaken van een bestand vereist de huidige build ook `FileStorageReadRawFiles`. Zonder dat recht levert een zoekopdracht naar een nog ongebruikte naam een leeg resultaat op, waardoor de eerste aanroep van `WriteFile` met die naam tot een `ArgumentNullException` leidt. Zie [Verschillen in de huidige build van het spel](#differences-in-the-current-game-build).

## Aanvraag van wereldrechten [#permission-request]

In de huidige CCK-stub geeft `WasmScripting.FileStorage` als wrapper alle aanroepen rechtstreeks door aan `FileStorageManager`. Omdat de wrapper geen hulpfuncties `CanUseFileStorage` of `RequestUseFileStorage` biedt, moet het script `WorldPermissions.Request` rechtstreeks aanroepen. Vraag ook het recht aan om ruwe bestanden te lezen, zodat het script in de huidige build nieuwe bestanden kan aanmaken.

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

Handel vervolgens `OnWorldPermissionsChanged` af, zodat het script verdergaat zodra de gebruiker toestemming geeft. Controleer beide rechten afzonderlijk, want de gebruiker kan bestandsopslag toestaan en tegelijk het lezen van ruwe bestanden weigeren.

```csharp
void OnWorldPermissionsChanged()
{
    var granted = WorldPermissions.CurrentPermissions;
    if (granted.FileStorageApiAllowed && granted.FileStorageReadRawFiles) LoadFromDisk();
}
```

## Beschikbare API [#api-surface]

`FileStorageBindings` (in de CCK `WasmScripting.FileStorageBindings`) definieert elf hostfuncties in de importmodule `CVR`, met bindings uitsluitend in de wereldlinker. Elke functie voert eerst een toegangscontrole uit met `(Any, Any, Any)` en roept vervolgens `FileStorageManager.CheckAPIAccess` aan.

| API voor de gastmodule (`WasmScripting.FileStorage`) | Hostimport | Opmerkingen |
| --- | --- | --- |
| `CVRFile ReadFile(string name)` | `FileStorage_fn_ReadFile_1` | Leest het volledige bestand, waarbij de host ruimte voor het resultaat reserveert in het gastgeheugen. |
| `CVRFile ReadFile(string name, int offset, int length)` | `FileStorage_fn_ReadFile_2` | Leest het opgegeven bereik en geeft een leeg resultaat terug als dat bereik voorbij het einde van het bestand loopt. |
| `void WriteFile(string name, Span<byte> bytes)` | `FileStorage_fn_WriteFile_1` | Vervangt het bestand binnen de grenzen van het opslagquotum. |
| `void WriteFile(string name, Span<byte> bytes, int offset)` | `FileStorage_fn_WriteFile_2` | Deze variant is bedoeld om vanaf een opgegeven offset te schrijven. In de huidige build komen de gegevens achteraan terecht (zie hieronder). |
| `void DeleteFile(string name)` | `FileStorage_fn_DeleteFile_1` | |
| `void RenameFile(string oldName, string newName)` | `FileStorage_fn_RenameFile_1` | Hernoemt het bestand binnen dezelfde wereld en leidt tot een `IOException` als de nieuwe naam al in gebruik is. |
| `bool FileExists(string name)` | `FileStorage_fn_FileExists_1` | |
| `string[] GetFiles()` | `FileStorage_fn_GetFiles_1` | Geeft alle bestandsnamen terug. |
| `int GetFileSize(string name)` | `FileStorage_fn_GetFileSize_1` | Geeft in de huidige build de bestandsgrootte op schijf terug, inclusief de bestandsheader. |
| `long GetTotalSize()` | `FileStorage_fn_GetTotalSize_1` | Geeft terug hoeveel bytes de wereld in gebruik heeft. |
| `long GetTotalCapacity()` | `FileStorage_fn_GetTotalCapacity_1` | Geeft het geldende opslagquotum terug. |

Bestandsnamen gaan van de gastmodule naar de host in UTF-8 (`WasmBindingUtils.ReadString`).

## Indeling op schijf [#on-disk-layout]

```text
<LocalApplicationData>/ChilloutVR/WorldData/{worldId}/
  WasmPermissions.json       permission decisions (see World Permissions)
  LocalStorage/
    index.wasmdata           hash to original-name map
    {hash}.wasmdata          one committed file per entry
```

Voor elk bestand dat `FileStorageManager` opslaat als `.wasmdata` geldt de volgende indeling.

```text
[ 1 byte      ] filename length (N), limit 100 chars
[ N bytes     ] UTF-8 filename
[ 128 bytes   ] random XOR key (one per file)
[ remaining   ] data XOR-masked with the 128-byte key (repeating)
```

Het spel schrijft de gegevens eerst naar `{hash}.part.wasmdata`. Na afloop verwijdert het de oude `{hash}.wasmdata` en verplaatst het het tijdelijke bestand naar die plek. Omdat het spel het bestand ook vervangt als tijdens het schrijven een uitzondering optreedt, kan na een mislukte schrijfbewerking een korter bestand achterblijven.

`index.wasmdata` telt, net als elk ander `.wasmdata`-bestand, mee voor het opslagquotum en de limiet van 1000 bestanden. In de huidige build stopt het spel bij een passend record met zoeken in de index zonder het bestand te vinden, waarna het alsnog de map doorzoekt. Als het bestand daar wel wordt gevonden, schrijft het spel op de plek waar het lezen van de index stopte een nieuw record van (32 + naamlengte) × 2 + 2 bytes. Bij een kleine index is dat het einde van het bestand en groeit de index. Als de index groter is dan de leesbuffer of de zoekbewerking al bij een eerder record stopte, kan het nieuwe record bestaande bytes overschrijven. De index biedt daardoor geen betrouwbaar bestandsoverzicht, terwijl de volledige omvang ervan wel meetelt voor het opslagquotum.

## Bestandsnamen [#addressing]

Geef een logische bestandsnaam door, zoals `"player_stats.bin"` of `"session/last-run.json"`. Omdat het spel op schijf alleen de hash van de naam gebruikt, leidt een schuine streep niet tot een submap. Alle bestanden delen dezelfde naamruimte, dus neem een eventuele groepsaanduiding op in de bestandsnaam zelf.

## Opslagquotum [#quota]

Bij een aanvraag bedraagt het standaardquotum 4 MB (`FileStorageStorageLimit = 4194304` in `WorldPermissions` en de CCK-stub). De limiet blijft op 0 staan zolang er voor de wereld geen aanvraag is toegepast. De gebruiker kan het quotum bij de eerste aanvraag of later in de CVR-interface instellen, met keuze uit 46 standen van 1 KB tot 16 GB.

Als een schrijfbewerking `sum(file sizes) + bufferSize` boven `_maxSizeLimit` zou brengen, weigert `FileStorageManager.CheckCanWrite` de bewerking met een uitzondering na controle van de mapinhoud. Ook het aanmaken van een nieuw `.wasmdata`-bestand leidt tot een uitzondering als de map al 1000 van die bestanden bevat (de limiet is `MaxFileLimit = 1000`). `GetTotalCapacity()` geeft het geldende opslagquotum terug en `GetTotalSize()` het verbruik, inclusief de bestandsheaders en de index.

## Ruwe bestanden [#raw-files]

Met het aanvullende recht `FileStorageReadRawFiles` kan een wereldscript ruwe bestanden lezen die de gebruiker zelf in de map heeft geplaatst en die dus niet door het script zijn geschreven. Zulke bestanden vallen buiten het opslagquotum. Het recht is bedoeld voor grote contentpakketten die de gebruiker bewust in de map plaatst en die alleen-lezen zijn. Bij schrijven blijft het opslagquotum gelden.

In de huidige build geeft `GetFiles` alle bestanden in `LocalStorage/` terug waarvan de naam niet op `.wasmdata` eindigt, ook zonder het leesrecht. Voor het lezen van zo’n bestand op naam is het recht wel vereist. Het spel merkt deze bestanden aan als `IsUserFile`, past er geen XOR-bewerking op toe en rekent ze niet mee voor het opslagquotum. Een aanroep van `DeleteFile` of `RenameFile` verwijdert of verplaatst het bestand van de gebruiker.

## Verschillen in de huidige build van het spel [#differences-in-the-current-game-build]

Het spel (public-scripting, 8 december 2026, build 27217775, de stabiele release 2026.4.0 met scripting) gebruikt nog steeds een oudere versie van `FileStorageManager` dan CCK 4.0.3-Preview.2-WASM. Omdat de testmodus in de editor de CCK-versie gebruikt, kan opslaan in het spel mislukken terwijl het in Play Mode wel lukt. Ga bij het schrijven van scripts uit van de kolom voor het spel.

| Aanroep | Huidige build van het spel | CCK 4.0.3-Preview.2-WASM in de editor |
| --- | --- | --- |
| `WriteFile(name, bytes)` of `RenameFile` met een nog ongebruikte doelnaam | Leidt tot een `ArgumentNullException` als `FileStorageReadRawFiles` ontbreekt | Maakt het bestand aan |
| `WriteFile(name, bytes, offset)` met een nog ongebruikte doelnaam | Leidt zowel met als zonder leesrecht voor ruwe bestanden tot een uitzondering (`ArgumentNullException` of `FileNotFoundException`) | Maakt het bestand aan |
| `ReadFile(name)` of `GetFileSize(name)` voor een ontbrekend bestand | Leidt zonder leesrecht voor ruwe bestanden tot een `ArgumentNullException` en met dat recht tot een `FileNotFoundException` | Geeft een leeg bestand of `0` terug |
| `DeleteFile(name)` voor een ontbrekend bestand | Leidt tot een `ArgumentNullException` als het leesrecht voor ruwe bestanden ontbreekt | Laat de opslag ongemoeid |
| `WriteFile(name, bytes, offset)` met een `offset` groter dan 0 | Laat de gehele bestaande inhoud staan en voegt `bytes` achteraan toe, ongeacht de opgegeven offset | Kopieert de eerste `offset` bytes, zo nodig aangevuld met nullen voorbij het bestandseinde, schrijft vervolgens `bytes` en behoudt de rest van de oorspronkelijke inhoud |
| `ReadFile(name, offset, 0)` met een `offset` groter dan 0 | Geeft een leeg bestand terug | Leest vanaf `offset` tot het einde van het bestand |
| `GetFileSize(name)` | Bestandsgrootte op schijf, met de 129 bytes van de bestandsheader en de bestandsnaam erbij | Alleen de lengte van de gegevens |
| `GetFiles()` | Vermeldt ook alle bestanden waarvan de naam niet op `.wasmdata` eindigt, ongeacht het leesrecht voor ruwe bestanden | Vermeldt gebruikersbestanden alleen als het leesrecht voor ruwe bestanden is verleend |
| `GetTotalSize()` voordat een andere aanroep `LocalStorage/` heeft aangemaakt | Leidt tot een `DirectoryNotFoundException` | Geeft `0` terug |
| `DeleteFile` of `RenameFile` voor een ruw bestand van de gebruiker | Verwijdert of verplaatst het bestand | Leidt tot een `UnauthorizedAccessException` |
| Negatieve `offset` of `length` | Wordt niet gecontroleerd | Leidt tot een `ArgumentOutOfRangeException` |
| Bestandsnamen met tekens buiten ASCII | Het spel slaat de bestanden op, maar vindt ze nooit terug, omdat de bestandsheader het aantal tekens bevat en de zoekfunctie dat vergelijkt met het aantal UTF-8-bytes | Worden correct verwerkt |
| `index.wasmdata` | Levert bij het zoeken nooit een bestand op. Als een aanroep een bestaand bestand vindt, schrijft het spel wel naar de index. Daardoor kan de index groeien of kunnen records worden overschreven | Blijft ongebruikt |

Vraag zolang het spel de oudere code gebruikt `FileStorageReadRawFiles` samen met `FileStorageApiAllowed` aan. Beperk bestandsnamen tot ASCII en roep `FileExists` aan voordat het script `ReadFile`, `GetFileSize` of `DeleteFile` aanroept. Eén aanroep van `FileExists` maakt ook de map aan die `GetTotalSize` nodig heeft. Controleer vóór het aanmaken van een bestand of beide rechten zijn verleend. Herschrijf bij een gedeeltelijke wijziging het volledige bestand met `WriteFile(name, bytes)`. Maak voor het toevoegen van gegevens eerst het bestand aan met `WriteFile(name, bytes)` en gebruik `WriteFile(name, bytes, GetFileSize(name))` pas als het bestand bestaat. In de huidige build werkt dit doordat het spel bij elke offset groter dan 0 achteraan schrijft.

## Atomiciteit [#atomicity]

Bij het schrijven van een volledig bestand gebruikt het spel een tijdelijk bestand. In de huidige build verwijdert het spel het oude bestand voordat het het tijdelijke bestand op zijn plek zet, ook als het schrijven mislukt. Bewaar een tweede kopie of neem een versiebyte op in de gegevens als verlies van de opgeslagen toestand een probleem is. Gedeeltelijke schrijfbewerkingen zijn evenmin atomair.

## Beveiliging [#security]

De opslag biedt geen cryptografische beveiliging. De XOR-bewerking verhult de gegevens alleen, want de sleutel staat op een bekende plek in het bestand. Iedereen met toegang tot het bestandssysteem kan de gegevens dus lezen. Bewaar hier alleen gewone toestandsgegevens en laat inloggegevens, tokens en andere geheimen buiten deze opslag.

Omdat de opgeslagen gegevens bij de map `{worldId}` horen, heeft elke wereld een eigen opslagquotum en een eigen naamruimte.

## Indeling van binaire gegevens [#working-with-binary-data]

De opslag behandelt bestanden als reeksen bytes zonder type-informatie, waardoor het script zelf de serialisatie-indeling kan kiezen.

| Gegevens | Indeling |
|------|--------|
| Kleine hoeveelheid gestructureerde toestandsgegevens | JSON (in .NET beschikbaar via `System.Text.Json`). |
| Vaste binaire indeling | `BinaryWriter` / `BinaryReader` of `MemoryMarshal.AsBytes`. |
| Arrays met waarden van primitieve typen | Alleen `MemoryMarshal.AsBytes`, zodat de gegevens snel opnieuw bruikbaar zijn. |

## Bron [#source]

| Type | Rol |
|------|------|
| `FileStorageManager` | XOR-indeling op schijf en handhaving van het opslagquotum en de limieten van 1000 bestanden en 100 tekens per bestandsnaam. |
| `FileStorageBindings` | Hostbindings (11 functies). |
| `CVRFile` | Wrapper die de gastmodule als retourwaarde ontvangt (`byte[] Bytes`, `int Length`). |
| `WasmScripting.FileStorage` | Shim waarlangs de gastmodule de API aanroept. |

## Verwante onderwerpen [#related]

[Wereldrechten](world-permissions.md) beschrijft het recht voor bestandsopslag en de schuifregelaar voor het opslagquotum, terwijl [Rechten](permissions.md) uitlegt waarom de API alleen in werelden beschikbaar is. Het voorbeeld [Kladblok met bestandsopslag](examples/05-file-storage-notepad.md) laat zien hoe die onderdelen samenwerken.
