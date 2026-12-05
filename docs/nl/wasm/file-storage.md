---
title: Bestandsopslag
description: Hoe CVR-wereldscripts bestanden tussen sessies bewaren, hoe die op schijf staan, hoe de gebruiker het opslagquotum bepaalt en waar het in de huidige build misgaat.
tags: [wasm, storage]
source: "WasmScripting.FileStorageManager (Assembly-CSharp.dll)"
sourceHash: "1c1571744847"
---

Met een wereldscript kun je gegevens tussen sessies bewaren. Props en avatars kunnen dat niet. Elke wereld heeft een eigen map, `ChilloutVR/WorldData/{worldId}/LocalStorage/` onder de map voor lokale toepassingsgegevens. CVR maskeert elk bestand met XOR en een willekeurige sleutel van 128 bytes. Je spreekt bestanden aan op naam, maar op schijf krijgen ze een hash als bestandsnaam. In de praktijk werkt dit als opslag voor sleutel-waardeparen. Het opslagquotum komt uit de wereldrechten en is 4 MB, tenzij je bij de aanvraag om meer vraagt.

## Vereisten

Je hebt een wereldscript nodig. De functies van `FileStorage` zitten alleen in de wereldlinker. In een prop of avatar is elke aanroep een lege stub die een standaardwaarde teruggeeft.

De gebruiker moet het wereldrecht `FileStorageApiAllowed` hebben verleend. Tot dan gooit elke aanroep een `WasmAccessDeniedException` met de melding "File Storage API is currently not permitted." (zie [Wereldrechten](world-permissions.md)). Alles wat je schrijft, moet binnen de goedgekeurde `FileStorageStorageLimit` passen.

In de huidige build van het spel heb je ook `FileStorageReadRawFiles` nodig om een bestand aan te maken. Zonder dat recht levert het opzoeken van een naam waarvoor nog geen bestand bestaat niets op. De eerste aanroep van `WriteFile` voor die naam gooit daardoor een `ArgumentNullException`. Zie [Verschillen in de huidige build van het spel](#differences-in-the-current-game-build).

## Rechten aanvragen

In de huidige CCK-stub is `WasmScripting.FileStorage` een eenvoudige wrapper die elke aanroep rechtstreeks doorgeeft aan `FileStorageManager`. Er zijn geen hulpfuncties `CanUseFileStorage` of `RequestUseFileStorage`, dus roep zelf `WorldPermissions.Request` aan. Vraag ook leesrechten voor ruwe bestanden aan, zodat je in de huidige build nieuwe bestanden kunt aanmaken.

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

Gebruik vervolgens `OnWorldPermissionsChanged` om verder te gaan zodra de gebruiker toestemming geeft. De gebruiker kan bestandsopslag toestaan en het lezen van ruwe bestanden weigeren, dus controleer beide vlaggen.

```csharp
void OnWorldPermissionsChanged()
{
    var granted = WorldPermissions.CurrentPermissions;
    if (granted.FileStorageApiAllowed && granted.FileStorageReadRawFiles) LoadFromDisk();
}
```

## Beschikbare API

`FileStorageBindings` (in de CCK heet de klasse `WasmScripting.FileStorageBindings`) definieert elf hostfuncties in de importmodule `CVR`. Die hebben alleen een binding in de wereldlinker. Elke functie controleert de toegang met `(Any, Any, Any)` en roept daarna `FileStorageManager.CheckAPIAccess` aan.

| API voor de gastmodule (`WasmScripting.FileStorage`) | Hostimport | Opmerkingen |
| --- | --- | --- |
| `CVRFile ReadFile(string name)` | `FileStorage_fn_ReadFile_1` | Leest het hele bestand. De host reserveert ruimte voor het resultaat in het gastgeheugen. |
| `CVRFile ReadFile(string name, int offset, int length)` | `FileStorage_fn_ReadFile_2` | Leest een bereik. Ligt het einde van het bereik voorbij het bestand, dan krijg je een leeg resultaat. |
| `void WriteFile(string name, Span<byte> bytes)` | `FileStorage_fn_WriteFile_1` | Vervangt het bestand en controleert het opslagquotum. |
| `void WriteFile(string name, Span<byte> bytes, int offset)` | `FileStorage_fn_WriteFile_2` | Bedoeld om op een offset te schrijven. In de huidige build voegt deze aanroep de gegevens achteraan toe (zie hieronder). |
| `void DeleteFile(string name)` | `FileStorage_fn_DeleteFile_1` | |
| `void RenameFile(string oldName, string newName)` | `FileStorage_fn_RenameFile_1` | Hernoemt binnen dezelfde wereld. Gooit een `IOException` als de nieuwe naam al bestaat. |
| `bool FileExists(string name)` | `FileStorage_fn_FileExists_1` | |
| `string[] GetFiles()` | `FileStorage_fn_GetFiles_1` | Geeft alle namen terug. |
| `int GetFileSize(string name)` | `FileStorage_fn_GetFileSize_1` | Aantal bytes op schijf in de huidige build, inclusief de header. |
| `long GetTotalSize()` | `FileStorage_fn_GetTotalSize_1` | Aantal bytes dat deze wereld gebruikt. |
| `long GetTotalCapacity()` | `FileStorage_fn_GetTotalCapacity_1` | Huidig opslagquotum. |

De gastmodule geeft namen in UTF-8 door aan de host (`WasmBindingUtils.ReadString`).

## Indeling op schijf

```text
<LocalApplicationData>/ChilloutVR/WorldData/{worldId}/
  WasmPermissions.json       permission decisions (see World Permissions)
  LocalStorage/
    index.wasmdata           hash to original-name map
    {hash}.wasmdata          one committed file per entry
```

`FileStorageManager` schrijft elk `.wasmdata`-bestand in deze indeling.

```text
[ 1 byte      ] filename length (N), limit 100 chars
[ N bytes     ] UTF-8 filename
[ 128 bytes   ] random XOR key (one per file)
[ remaining   ] data XOR-masked with the 128-byte key (repeating)
```

Het spel schrijft eerst naar `{hash}.part.wasmdata`. Na het schrijven verwijdert het de oude `{hash}.wasmdata` en zet het het tijdelijke bestand op die plek. Dat gebeurt ook als de schrijfbewerking halverwege een uitzondering gooit. Na een mislukte schrijfbewerking kan er dus een ingekort bestand achterblijven.

`index.wasmdata` telt net als elk ander `.wasmdata`-bestand mee voor het opslagquotum en de limiet van 1000 bestanden. In de huidige build levert zoeken in de index nooit een bestand op. Zodra het spel een passend record tegenkomt, stopt het met zoeken in de index zonder het bestand te vinden. Het doorzoekt dan alsnog de map. Vindt het daar het bestand, dan schrijft het een record van (32 + naamlengte) × 2 + 2 bytes in de index op de plek waar het lezen stopte. Bij een kleine index is dat het einde van het bestand, waardoor de index groeit. Is de index groter dan de leesbuffer, of stopte het zoeken bij een eerder record, dan kan het nieuwe record bestaande bytes overschrijven. Je kunt dus niet op de index vertrouwen als overzicht van je bestanden. Alle bytes die de index inneemt, tellen mee voor je opslagquotum.

## Bestanden op naam aanspreken

Geef namen door als `"player_stats.bin"` of `"session/last-run.json"`. Het spel hasht de naam, dus een schuine streep maakt geen submap aan en op schijf krijgt het bestand altijd één hash als naam. Alle namen zitten in dezelfde naamruimte. Wil je bestanden groeperen, neem de groep dan op in de naam zelf.

## Opslagquotum

De standaardwaarde bij een aanvraag is 4 MB (`FileStorageStorageLimit = 4194304` in `WorldPermissions` en de CCK-stub). Voor een wereld waarvoor nog nooit een aanvraag is toegepast, is de limiet 0. De gebruiker kan de limiet aanpassen bij de eerste aanvraag of later in de CVR-interface. Daar zijn 46 standen beschikbaar, van 1 KB tot 16 GB.

Als een schrijfbewerking `sum(file sizes) + bufferSize` boven `_maxSizeLimit` zou brengen, gooit de aanroep een uitzondering. `FileStorageManager.CheckCanWrite` loopt de inhoud van de map na en weigert de bewerking. Een nieuw `.wasmdata`-bestand aanmaken als er al 1000 zijn, levert ook een uitzondering op (de limiet `MaxFileLimit = 1000`). `GetTotalCapacity()` geeft de huidige limiet terug en `GetTotalSize()` geeft het huidige gebruik terug, met de headers en de index erbij.

## Ruwe bestanden

Met de tweede vlag, `FileStorageReadRawFiles`, kan de wereld buiten het opslagquotum om ruwe bestanden lezen die de gebruiker zelf in de map heeft gezet. Dit zijn bestanden die het script niet heeft geschreven. Het recht is bedoeld voor grote contentpakketten die de gebruiker bewust in de map zet en die je alleen hoeft te lezen. Bij schrijven geldt het opslagquotum nog steeds.

In de huidige build geeft `GetFiles` alle bestanden in `LocalStorage/` terug die niet eindigen op `.wasmdata`, ongeacht of de gebruiker het recht heeft verleend. Om zo'n bestand op naam te lezen, heb je het recht wel nodig. Deze bestanden gelden als `IsUserFile`. Ze worden niet met XOR gemaskeerd en tellen niet mee voor het opslagquotum. Met `DeleteFile` of `RenameFile` verwijder of verplaats je het bestand van de gebruiker.

## Verschillen in de huidige build van het spel

De `FileStorageManager` in het spel (public-scripting, build 27001621) is ouder dan die in CCK 4.0.3-Preview.2-WASM. De testmodus in de editor gebruikt de versie van de CCK. Opslaan kan daardoor in het spel mislukken terwijl het in Play Mode gewoon werkt. Houd bij het schrijven van je script de kolom voor het spel aan.

| Aanroep | Huidige build van het spel | CCK 4.0.3-Preview.2-WASM in de editor |
| --- | --- | --- |
| `WriteFile(name, bytes)` of `RenameFile` naar een naam waarvoor nog geen bestand bestaat | Gooit een `ArgumentNullException` tenzij `FileStorageReadRawFiles` is verleend | Maakt het bestand aan |
| `WriteFile(name, bytes, offset)` naar een naam waarvoor nog geen bestand bestaat | Gooit met of zonder leesrecht voor ruwe bestanden een uitzondering (`ArgumentNullException` of `FileNotFoundException`) | Maakt het bestand aan |
| `ReadFile(name)` of `GetFileSize(name)` voor een naam waarvoor geen bestand bestaat | Gooit een uitzondering (`ArgumentNullException` zonder leesrecht voor ruwe bestanden, `FileNotFoundException` met dat recht) | Geeft een leeg bestand of `0` terug |
| `DeleteFile(name)` voor een naam waarvoor geen bestand bestaat | Gooit een `ArgumentNullException` tenzij leesrecht voor ruwe bestanden is verleend | Doet niets |
| `WriteFile(name, bytes, offset)` met een `offset` groter dan 0 | Behoudt de volledige oude inhoud en voegt `bytes` achteraan toe, ongeacht de offset | Kopieert de eerste `offset` bytes (vult voorbij het einde aan met nullen), schrijft `bytes` en behoudt daarna de rest van de oude inhoud |
| `ReadFile(name, offset, 0)` met een `offset` groter dan 0 | Geeft een leeg bestand terug | Leest vanaf `offset` tot het einde |
| `GetFileSize(name)` | Grootte op schijf, inclusief de header van 129 bytes plus de naam | Alleen de lengte van de gegevens |
| `GetFiles()` | Geeft ook alle bestanden zonder de extensie `.wasmdata` terug, met of zonder leesrecht voor ruwe bestanden | Geeft gebruikersbestanden alleen terug als leesrecht voor ruwe bestanden is verleend |
| `GetTotalSize()` voordat een andere aanroep `LocalStorage/` heeft aangemaakt | Gooit een `DirectoryNotFoundException` | Geeft `0` terug |
| `DeleteFile` of `RenameFile` op een ruw bestand van de gebruiker | Verwijdert of verplaatst het bestand | Gooit een `UnauthorizedAccessException` |
| Negatieve `offset` of `length` | Geen controle | Gooit een `ArgumentOutOfRangeException` |
| Namen met tekens buiten ASCII | Het spel slaat ze op, maar vindt ze niet meer terug. De header bevat het aantal tekens, terwijl de zoekfunctie dat vergelijkt met het aantal UTF-8-bytes. | Werken |
| `index.wasmdata` | Het spel vindt er nooit een bestand mee. Aanroepen die een bestaand bestand vinden, schrijven er wel naar. De index kan daardoor groeien of records kunnen worden overschreven. | Ongebruikt |

Vraag zolang het spel de oudere code gebruikt zowel `FileStorageReadRawFiles` als `FileStorageApiAllowed` aan. Gebruik alleen ASCII in bestandsnamen en roep `FileExists` aan vóór `ReadFile`, `GetFileSize` of `DeleteFile`. Eén aanroep van `FileExists` maakt ook de map aan die `GetTotalSize` nodig heeft. Controleer beide vlaggen voordat je een bestand aanmaakt. Schrijf het hele bestand opnieuw met `WriteFile(name, bytes)` als je een gedeelte wilt wijzigen. Wil je gegevens achteraan toevoegen, maak het bestand dan aan met `WriteFile(name, bytes)` en gebruik pas daarna `WriteFile(name, bytes, GetFileSize(name))`. In de huidige build werkt dat doordat het spel bij elke offset groter dan 0 achteraan schrijft.

## Atomiciteit

Bij het schrijven van een heel bestand gebruikt het spel een tijdelijk bestand. In de huidige build verwijdert het eerst het oude bestand, en zet het ook na een mislukte schrijfbewerking het tijdelijke bestand op zijn plek. Bewaar een tweede kopie of neem een versiebyte op in de gegevens als je je opgeslagen voortgang niet kwijt wilt raken. Bij het schrijven van een deel van het bestand is de bewerking evenmin atomair.

## Beveiliging

De opslag is cryptografisch onveilig. XOR met een sleutel op een bekende plek in het bestand maakt de gegevens alleen minder herkenbaar. Iedereen met toegang tot het bestandssysteem kan ze lezen. Gebruik de opslag voor gewone opgeslagen voortgang en houd inloggegevens, tokens en andere geheimen erbuiten.

De inhoud hoort bij de map `{worldId}`. Elke wereld heeft daardoor een eigen opslagquotum en een eigen naamruimte.

## Werken met binaire gegevens

Bestanden bevatten bytes zonder type. Je kiest zelf hoe je de gegevens serialiseert.

| Gegevens | Indeling |
|------|--------|
| Kleine hoeveelheid gestructureerde toestand | JSON (beschikbaar via `System.Text.Json` in .NET). |
| Vaste binaire indeling | `BinaryWriter` / `BinaryReader` of `MemoryMarshal.AsBytes`. |
| Arrays van primitieve typen | Alleen `MemoryMarshal.AsBytes`, voor snel hergebruik. |

## Bron

| Type | Rol |
|------|------|
| `FileStorageManager` | XOR-indeling op schijf, bewaking van het opslagquotum, maximaal 1000 bestanden en maximaal 100 tekens per bestandsnaam. |
| `FileStorageBindings` | Hostbindings (11 functies). |
| `CVRFile` | Wrapper voor de retourwaarde aan de gastmodule (`byte[] Bytes`, `int Length`). |
| `WasmScripting.FileStorage` | Shim voor de gastmodule. |

## Zie ook

Bij [Wereldrechten](world-permissions.md) lees je hoe de rechtenvlag en de schuifregelaar voor het opslagquotum werken. [Rechten](permissions.md) legt uit waarom de API alleen in werelden beschikbaar is. Het voorbeeld [Kladblok met bestandsopslag](examples/05-file-storage-notepad.md) laat zien hoe je dit samen gebruikt.
