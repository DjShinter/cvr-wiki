---
title: Bestandsopslag
description: "Gegevens van ChilloutVR-wereldscripts bewaren tussen bezoeken: API, opslagquotum, gedrag bij vol quotum, bestandsnaamregels en locatie van testbestanden."
tags: [wasm, storage]
source: "WasmScripting.FileStorageManager (Assembly-CSharp.dll)"
sourceHash: "1fc588844907"
---

Met `FileStorage` kan een wereldscript bestanden op de computer van de speler opslaan en bij een volgend bezoek weer uitlezen, bijvoorbeeld voor opgeslagen spelvoortgang, instellingen of recordscores. De API werkt alleen in wereldscripts, nadat de speler toestemming heeft gegeven en binnen het gekozen opslagquotum. Elke speler heeft een eigen lokale kopie van de bestanden. De gegevens worden niet gedeeld of gesynchroniseerd. Verstuur gegevens die andere spelers nodig hebben daarom via [Netwerkcommunicatie](networking.md).

## Voorwaarden [#before-you-can-use-it]

Het script moet een wereldscript zijn. In een prop of avatar compileert elke aanroep van `FileStorage` wel, maar heeft die zonder melding geen effect. `FileExists` geeft `false` terug, `ReadFile` een leeg bestand, `GetFiles` een lege array en de aanroepen voor de bestandsgrootte geven 0 terug. Schrijfbewerkingen worden genegeerd. Geen van deze aanroepen leidt tot een uitzondering.

De speler moet ook toestemming hebben gegeven voor File Storage. Zolang die toestemming ontbreekt, leidt elke aanroep behalve `GetTotalCapacity()` tot een uitzondering met een bericht dat begint met `File Storage API is currently not permitted.` Vraag het recht aan met `WorldPermissions.Request` en gebruik de opslag zodra `OnWorldPermissionsChanged` meldt dat `FileStorageApiAllowed` is verleend. [Wereldrechten](world-permissions.md) behandelt de toestemmingsvraag, gedeeltelijke toestemming en de testprocedure.

Vraag in de huidige build ook `FileStorageReadRawFiles` aan. Zonder dit recht kan het script nog niet bestaande bestanden niet aanmaken. De eerste aanroep van `WriteFile` met een nieuwe naam leidt tot een `ArgumentNullException`. Voor het lezen en overschrijven van bestaande bestanden volstaat `FileStorageApiAllowed`. Zie [Verschillen in de huidige build van het spel](#differences-in-the-current-game-build) voor de details.

## API [#api]

Alle API-elementen van `WasmScripting.FileStorage` zijn statisch. Bestandsnamen zijn tekenreeksen en de inhoud bestaat uit bytes. Het script bepaalt zelf de indeling.

| API-element | Gedrag in de huidige build van het spel |
| --- | --- |
| `CVRFile ReadFile(string fileName)` | Leest het volledige bestand. Leidt tot een uitzondering als er geen bestand met die naam bestaat. Roep daarom eerst `FileExists` aan. |
| `CVRFile ReadFile(string fileName, int offset, int length)` | Leest `length` bytes vanaf `offset`. Geeft een leeg bestand terug als het bereik voorbij het bestandseinde ligt, of als `length` 0 is en `offset` groter is dan 0. |
| `void WriteFile(string fileName, Span<byte> bytes)` | Vervangt het bestand door `bytes` of maakt het aan. |
| `void WriteFile(string fileName, Span<byte> bytes, int offset)` | Bedoeld om vanaf een offset te schrijven. Met `offset` 0 overschrijft de methode het begin van het bestand en behoudt de rest. Bij elke `offset` groter dan 0 voegt de methode `bytes` toe aan het einde. Leidt tot een uitzondering als er nog geen bestand met die naam bestaat. |
| `void DeleteFile(string fileName)` | Bedoeld om het bestand te verwijderen. Bij een bestand dat het script heeft opgeslagen, treedt in de huidige build een `IOException` op ("The process cannot access the file ... because it is being used by another process", omdat het spel het bestand na het opzoeken van de naam nog open heeft). Het bestand blijft bestaan. Met het recht Read User Files kan de methode wel een bestand verwijderen dat de speler in de map heeft gezet. |
| `void RenameFile(string oldFileName, string newFileName)` | Doet niets als er geen bestand met de oude naam bestaat. Leidt tot een `IOException` met "Target file already exists." als de nieuwe naam al in gebruik is. Bij een opgeslagen bestand schrijft de methode een kopie onder de nieuwe naam (waarvoor in deze build Read User Files nodig is) en treedt vervolgens bij het verwijderen van het oude bestand een `IOException` op. Beide namen blijven dan bestaan. |
| `bool FileExists(string fileName)` | Geeft `false` terug als er geen bestand met die naam bestaat. Roep deze methode daarom aan vóór `ReadFile`, `GetFileSize` of `DeleteFile`. Namen die volgens de [regels voor bestandsnamen](#file-names) ongeldig zijn (met de extensie `.wasmdata` of zonder resterende tekens na het verwijderen van tekens) leiden wel tot een uitzondering. |
| `string[] GetFiles()` | De namen van alle opgeslagen bestanden en alle bestanden die de speler in de map heeft gezet. |
| `int GetFileSize(string fileName)` | De grootte op schijf, inclusief de gegevens, een bestandsheader van 129 bytes en de naam. |
| `long GetTotalSize()` | Het aantal bytes dat de wereld gebruikt, berekend op dezelfde manier als voor het opslagquotum. Leidt tot een `DirectoryNotFoundException` totdat een andere aanroep de map van de wereld heeft aangemaakt. Elke aanroep van `FileExists` maakt die map aan. |
| `long GetTotalCapacity()` | Het opslagquotum in bytes. Werkt zonder toestemming en geeft 0 terug voor een wereld waarvoor de speler de toestemmingsvraag nog nooit heeft beantwoord. |

`CVRFile` heeft twee API-elementen, `Bytes` en `int Length`. In het spel is `Bytes` een `Span<byte>` die verwijst naar geheugen van het object `CVRFile`. Dat geheugen wordt vrijgegeven zodra de garbagecollector het object opruimt. Kopieer de gegevens daarom met `file.Bytes.ToArray()` als ze langer nodig zijn dan voor een korte leesbewerking. De CCK-versie waartegen Unity de scripts compileert, declareert `Bytes` als een `byte[]`. Voeg daarom `using System.Linq;` toe om die regel in beide omgevingen te kunnen compileren.

De typen uitzonderingen op deze pagina zijn de typen die het spel in het logbestand vermeldt. Het script vangt ze op als `Exception` en `e.GetBaseException().Message` geeft het bericht van het spel terug ([Compileerfouten en foutopsporing](errors-and-debugging.md#exceptions-in-your-script) legt uit waarom). Plaats opslagbewerkingen daarom binnen `try`/`catch`.

## Opslagquotum [#the-quota]

Het opslagquotum is de waarde van `FileStorageStorageLimit` die de speler voor de wereld heeft opgeslagen. Dit is de waarde van de schuifregelaar bij het beantwoorden van de toestemmingsvraag, 4 MB als de speler de standaardwaarde van het verzoek heeft behouden en 0 als de vraag nog nooit is beantwoord. `GetTotalCapacity()` geeft het quotum terug en `GetTotalSize()` het gebruikte aantal bytes.

Elk opgeslagen bestand telt mee met zijn grootte op schijf, dus de gegevens plus 129 bytes plus de lengte van de naam. De map bevat ook `index.wasmdata`. Het spel schrijft zelf naar dat bestand telkens wanneer een aanroep een bestaand bestand vindt. Het gebruikt de index niet om opgeslagen bestanden op te zoeken, maar de index telt wel mee voor het opslagquotum. Bestanden die de speler zelf in de map heeft gezet, tellen niet mee.

| Limiet | Gevolg |
| --- | --- |
| Opslagquotum | Een schrijfbewerking die het totale gebruik boven het quotum zou brengen, leidt tot een uitzondering voordat er iets wordt geschreven. Het oude bestand blijft intact. Het bericht luidt "The directory size limit was reach. Writing of files that crosses this limit is not allowed. Delete or overwrite files to write more". Bij het overschrijven van een bestand telt alleen het verschil in grootte mee. De controle telt de te schrijven bytes, maar laat de header van een nieuw bestand buiten beschouwing. Daardoor kan het totale gebruik het quotum met de grootte van die header overschrijden. |
| 1000 bestanden | Als de map al 1000 opgeslagen bestanden bevat, leidt het aanmaken van een nieuw bestand tot de uitzondering "The max file limit was reached. Creating more files are not allowed. Delete other files to create more". Het indexbestand van het spel is een van de 1000. In de huidige build kan `DeleteFile` geen opgeslagen bestanden verwijderen. Hergebruik daarom bestaande namen. |
| Verlaagd opslagquotum | Als de speler het quotum verlaagt tot onder het huidige gebruik, blijven de bestanden bestaan en kunnen ze nog worden gelezen. Schrijven lukt alleen als het totale gebruik na de bewerking binnen het quotum valt. In de huidige build kan `DeleteFile` geen opgeslagen bestanden verwijderen. Het script kan het gebruik daarom alleen verlagen door een bestand met minder gegevens te overschrijven. Die ene schrijfbewerking moet het totale gebruik binnen het quotum brengen (bij overschrijven telt alleen het verschil in grootte mee). |

Vraag extra ruimte aan met een grotere `FileStorageStorageLimit` (een van de stappen van de schuifregelaar) of verwijs de speler naar de pagina Permissions van de wereld in het hoofdmenu, waar die het quotum zelf kan verhogen.

## Bestandsnamen [#file-names]

Het script spreekt bestanden aan bij naam. Het spel maakt voor elke naam een bestand aan met een hash van die naam als bestandsnaam. De opslag heeft daardoor één verzameling namen zonder submappen. Verwerk eventuele groepering in de naam zelf, bijvoorbeeld `slot1-progress.bin`.

| Regel | Gevolg |
| --- | --- |
| Tekens die Windows niet toestaat in bestandsnamen (`\ / : * ? " < > \|` en besturingstekens) worden verwijderd, evenals spaties aan het begin en einde | `saves/slot1.bin` en `savesslot1.bin` verwijzen naar hetzelfde bestand. Als er geen naam overblijft, treedt een `ArgumentException` op met het bericht "Given file name is not valid". |
| Namen die eindigen op `.wasmdata` worden geweigerd | Ze leiden tot een `UnauthorizedAccessException` met het bericht "Accessing raw contents of internal files is not allowed." |
| Gebruik alleen ASCII | In de huidige build wordt een naam met andere tekens wel opgeslagen, maar nooit teruggevonden. `FileExists` geeft `false` terug, het bestand telt nog steeds mee voor het opslagquotum en `GetFiles` geeft een verminkte naam terug. |
| Beperk namen tot maximaal 100 tekens | Langere namen worden afgekapt tot 101 tekens. Zodra er een bestand met een naam van 101 tekens bestaat, leidt `GetFiles` tot een uitzondering. |
| Namen zijn hoofdlettergevoelig | `Save.bin` en `save.bin` zijn twee verschillende bestanden. |

## Bestanden van de speler uitlezen [#reading-the-players-own-files]

Met `FileStorageReadRawFiles` (Read User Files in de toestemmingsvraag) vindt `ReadFile` ook bestanden die de speler naar de map `LocalStorage` van de wereld heeft gekopieerd. De methode zoekt op bestandsnaam en geeft de inhoud terug zoals die op schijf staat. Deze bestanden tellen niet mee voor het opslagquotum. Een wereld kan zo door de speler aangeleverde content laden, zoals ROM-bestanden voor een emulator. Een opgeslagen bestand met dezelfde naam heeft voorrang op het bestand van de speler.

`GetFiles` vermeldt de bestanden van de speler ongeacht de toestemming voor Read User Files. Het recht is alleen nodig om ze te lezen. De toestemmingsvraag vermeldt dat werelden deze bestanden niet kunnen wijzigen, maar met Read User Files kan `DeleteFile` in de huidige build wel een bestand van de speler verwijderen. Laat deze bestanden daarom ongemoeid. `RenameFile` slaat een kopie op onder de nieuwe naam en leidt vervolgens tot een uitzondering, waarbij het bestand van de speler blijft staan. Een aanroep van `WriteFile` met dezelfde naam maakt een opgeslagen bestand aan dat het bestand van de speler voortaan afschermt.

## Verschillen in de huidige build van het spel [#differences-in-the-current-game-build]

De opslagcode in public-scripting-build 27800895 van het spel is ouder dan de versie in CCK 4.0.3-Preview.2-WASM. De testmodus in de Unity-editor gebruikt de CCK-versie. Een script dat in de editor zonder problemen opslaat, kan daardoor in het spel mislukken. Ga bij het schrijven uit van de kolom voor het spel.

| Aanroep | Huidige build van het spel | CCK 4.0.3-Preview.2-WASM in de editor |
| --- | --- | --- |
| `WriteFile(name, bytes)` of `RenameFile` met een nog ongebruikte doelnaam | Leidt tot een `ArgumentNullException` als `FileStorageReadRawFiles` ontbreekt | Maakt het bestand aan |
| `WriteFile(name, bytes, offset)` met een nog ongebruikte doelnaam | Leidt zowel met als zonder leesrecht voor ruwe bestanden tot een uitzondering (`ArgumentNullException` of `FileNotFoundException`) | Maakt het bestand aan |
| `ReadFile(name)` of `GetFileSize(name)` voor een ontbrekend bestand | Leidt tot een uitzondering (`ArgumentNullException` zonder leesrecht voor ruwe bestanden, `FileNotFoundException` met dat recht) | Geeft een leeg bestand of `0` terug |
| `DeleteFile(name)` voor een ontbrekend bestand | Leidt tot een `ArgumentNullException` als het leesrecht voor ruwe bestanden ontbreekt | Doet niets |
| `DeleteFile` voor een opgeslagen bestand | Leidt tot een `IOException`. Het bestand blijft bestaan | Verwijdert het bestand |
| `RenameFile` voor een opgeslagen bestand | Schrijft het bestand onder de nieuwe naam en leidt vervolgens tot een `IOException`. Beide namen blijven bestaan | Hernoemt het bestand |
| `WriteFile(name, bytes, offset)` met een `offset` groter dan 0 | Behoudt de volledige oude inhoud en voegt `bytes` achteraan toe, ongeacht de offset | Kopieert de eerste `offset` bytes (met nullen aangevuld voorbij het bestandseinde), schrijft `bytes` en behoudt de rest van de oude inhoud |
| `ReadFile(name, offset, 0)` met een `offset` groter dan 0 | Geeft een leeg bestand terug | Leest vanaf `offset` tot het einde |
| `GetFileSize(name)` | Grootte op schijf, inclusief de header van 129 bytes en de naam | Alleen de lengte van de gegevens |
| `GetFiles()` | Vermeldt ook alle bestanden die de speler in de map heeft gezet, ongeacht het leesrecht voor ruwe bestanden | Vermeldt de bestanden van de speler alleen als het leesrecht voor ruwe bestanden is verleend |
| `GetTotalSize()` voordat een andere aanroep de map heeft aangemaakt | Leidt tot een `DirectoryNotFoundException` | Geeft `0` terug |
| `DeleteFile` voor een bestand van de speler | Verwijdert het bestand | Leidt tot een `UnauthorizedAccessException` |
| `RenameFile` voor een bestand van de speler | Slaat een kopie op onder de nieuwe naam en leidt vervolgens tot een `IOException`. Het bestand van de speler blijft bestaan | Leidt tot een `UnauthorizedAccessException` |
| Negatieve `offset` of `length` | Wordt niet gecontroleerd | Leidt tot een `ArgumentOutOfRangeException` |
| Namen met tekens buiten ASCII | Worden opgeslagen, maar nooit teruggevonden | Werken |
| `index.wasmdata` | Wordt niet gebruikt om bestanden te zoeken. Aanroepen die een bestaand bestand vinden, schrijven wel naar de index, die meetelt voor het opslagquotum | Blijft ongebruikt |

Vraag zolang het spel de oudere code gebruikt `FileStorageReadRawFiles` samen met `FileStorageApiAllowed` aan. Gebruik korte bestandsnamen met alleen ASCII-tekens en roep `FileExists` aan vóór `ReadFile`, `GetFileSize` of `DeleteFile` (één aanroep van `FileExists` maakt ook de map aan die `GetTotalSize` nodig heeft). Controleer vóór het aanmaken van een bestand of beide rechten zijn verleend. Herschrijf bij een gedeeltelijke wijziging het volledige bestand met `WriteFile(name, bytes)`. Maak voor het toevoegen van gegevens eerst het bestand aan met `WriteFile(name, bytes)` en gebruik `WriteFile(name, bytes, GetFileSize(name))` pas als het bestand bestaat. In de huidige build werkt dit doordat elke offset groter dan 0 de gegevens achteraan toevoegt.

## Veilig opslaan [#saving-safely]

Bij een volledige schrijfbewerking schrijft het spel eerst naar een tijdelijk bestand dat daarna het oude bestand vervangt. In de huidige build verwijdert het spel eerst het oude bestand en voert het de vervanging ook uit als het schrijven tussentijds is mislukt (bijvoorbeeld bij een volle schijf). Er kan daardoor een onvolledig bestand achterblijven. Een mislukte quotumcontrole levert geen probleem op, omdat die tot een uitzondering leidt voordat er iets wordt gewijzigd. Bewaar twee kopieën en schrijf ze om beurten als het verlies van opgeslagen gegevens een probleem zou zijn, zoals in het voorbeeld hieronder. Neem ook een versienummer op in de gegevens om beschadigde of verouderde bestanden te herkennen.

Het spel maskeert elk bestand met een willekeurige sleutel die in hetzelfde bestand staat. De toestemmingsvraag noemt dit versleuteling, maar de gegevens zijn alleen bij oppervlakkige inspectie onleesbaar. Iedereen kan de eigen opgeslagen gegevens lezen en bewerken. Bewaar geen geheimen in deze opslag en controleer elke ingelezen waarde, omdat de speler die kan wijzigen.

## Voorbeeld [#example]

Dit wereldscript bewaart twee opslagslots, schrijft ze om beurten en laadt het nieuwste slot dat zonder problemen kan worden ingelezen. Roep `Save` aan via een knop of vanuit het script na een wijziging.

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

[BufferWriter en BufferReader](api/buffer-reader-writer.md) zijn handig om gegevens in bytes te verpakken, zoals in dit voorbeeld. Het voorbeeld [Kladblok met bestandsopslag](examples/05-file-storage-notepad.md) slaat tekst op en [Wereldrechten](world-permissions.md#complete-example) bevat een voorbeeld voor het opslaan van instellingen dat ook blijft werken als de speler bestandsopslag weigert.

## Bestandslocaties [#where-the-files-are]

Elke wereld heeft een eigen map en daarmee een eigen opslagquotum en naamruimte voor bestanden.

| Systeem | Map |
| --- | --- |
| Windows | `%LOCALAPPDATA%\ChilloutVR\WorldData\<world ID>\LocalStorage\` |
| Linux met Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/Local/ChilloutVR/WorldData/<world ID>/LocalStorage/` in de Steam-bibliotheek waarin het spel is geïnstalleerd |

De knop Open Storage Folder op de pagina met wereldrechten opent deze map. Opgeslagen bestanden hebben de naam `<hash>.wasmdata` en zijn daardoor niet aan hun naam te herkennen. Een bestand dat de speler in de map zet, behoudt zijn eigen naam. Een Build & Test-sessie gebruikt een eigen wereld-ID, los van de gepubliceerde wereld. Verlaat voor een test met lege opslag de wereld, verwijder de map `LocalStorage` en laad de wereld opnieuw. Verwijder ook het bestand `WasmPermissions.json` naast de map om de toestemmingsvraag opnieuw te laten verschijnen.

## Verwante onderwerpen [#related]

[Wereldrechten](world-permissions.md) beschrijft hoe het script opslagruimte aanvraagt en hoe het opslagquotum werkt. [Limieten](limits.md) bevat een overzicht van alle limieten en [Rechten](permissions.md) legt uit tot welke onderdelen buiten de opslag een script toegang heeft.
