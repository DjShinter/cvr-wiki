---
title: Fillagring
description: "Lagre data fra verdensskript i ChilloutVR mellom besøk: API-et, lagringskvoten, hva som skjer når den er full, filnavnregler og plassering av testfiler."
tags: [wasm, storage]
source: "WasmScripting.FileStorageManager (Assembly-CSharp.dll)"
sourceHash: "3670f716b4bc"
---

Med `FileStorage` kan et verdensskript lagre filer på spillerens datamaskin og lese dem inn igjen ved et senere besøk, for eksempel lagrede spill, innstillinger eller rekordresultater. Fillagringen fungerer bare i verdensskript, når spilleren har gitt tillatelse, og innenfor lagringskvoten spilleren har valgt. Filene blir liggende på den enkelte spillerens maskin. Hver spiller har sin egen kopi, og ingen data deles eller synkroniseres, så send det andre spillere trenger, via [nettverket](networking.md).

## Forutsetninger [#before-you-can-use-it]

Skriptet må være et verdensskript. I propper og avatarer kan alle kall til `FileStorage` kompileres, men er uten virkning. `FileExists` returnerer `false`, `ReadFile` returnerer en tom fil, `GetFiles` en tom tabell, kall som henter størrelser returnerer 0, og spillet forkaster alle skriveoperasjoner. Ingen av kallene kaster unntak.

Spilleren må også ha godkjent File Storage. Frem til da kaster alle kall unntak, bortsett fra `GetTotalCapacity()`, med en melding som begynner med `File Storage API is currently not permitted.` Be om tillatelsen med `WorldPermissions.Request`, og ta fillagringen i bruk når `OnWorldPermissionsChanged` melder om `FileStorageApiAllowed`. [Verdenstillatelser](world-permissions.md) forklarer dialogboksen, delvise godkjenninger og testing.

I gjeldende spillbuild må du også be om `FileStorageReadRawFiles`. Uten den tillatelsen kan skriptet ikke opprette nye filer, og det første kallet til `WriteFile` med et ubrukt navn kaster `ArgumentNullException`. For å lese og overskrive eksisterende filer holder det med `FileStorageApiAllowed`. Se [Forskjeller i gjeldende spillbuild](#differences-in-the-current-game-build) for detaljene.

## API [#api]

Alle medlemmene i `WasmScripting.FileStorage` er statiske. Filnavn er strenger, og innholdet består av byte. Du velger selv formatet.

| Medlem | Virkemåte i gjeldende spillbuild |
| --- | --- |
| `CVRFile ReadFile(string fileName)` | Leser hele filen. Kaster et unntak hvis det ikke finnes en fil med navnet, så kall `FileExists` først. |
| `CVRFile ReadFile(string fileName, int offset, int length)` | Leser `length` byte fra `offset`. Returnerer en tom fil hvis området går forbi filslutten, og også når `length` er 0 og `offset` er større enn 0. |
| `void WriteFile(string fileName, Span<byte> bytes)` | Erstatter filinnholdet med `bytes` eller oppretter filen. |
| `void WriteFile(string fileName, Span<byte> bytes, int offset)` | Skal skrive ved en angitt forskyvning. Med `offset` lik 0 overskriver kallet begynnelsen av filen og beholder resten. Med en hvilken som helst `offset` over 0 legger kallet `bytes` til på slutten. Kaster et unntak hvis det ikke finnes en fil med navnet fra før. |
| `void DeleteFile(string fileName)` | Skal slette filen. For en fil skriptet har lagret, kaster gjeldende spillbuild `IOException` ("The process cannot access the file ... because it is being used by another process", fordi spillet fortsatt holder filen åpen etter oppslaget), og filen blir liggende. Hvis spilleren har godkjent Read User Files, sletter kallet en fil spilleren har lagt i mappen selv. |
| `void RenameFile(string oldFileName, string newFileName)` | Har ingen virkning hvis det ikke finnes en fil med det gamle navnet. Kaster `IOException` med meldingen "Target file already exists." hvis det nye navnet er i bruk. For en lagret fil skriver kallet en kopi med det nye navnet (som krever Read User Files i denne builden) og kaster deretter `IOException` ved sletting av den gamle, slik at begge navnene finnes etterpå. |
| `bool FileExists(string fileName)` | Returnerer `false` hvis det ikke finnes en fil med navnet, så kall metoden før `ReadFile`, `GetFileSize` eller `DeleteFile`. Navn som [reglene for filnavn](#file-names) avviser (navn som ender på `.wasmdata`, eller som er tomme etter at tegn er fjernet), fører fortsatt til unntak. |
| `string[] GetFiles()` | Navnene på alle lagrede filer og alle filer spilleren har lagt i mappen selv. |
| `int GetFileSize(string fileName)` | Filstørrelsen på disk, inkludert dataene, et filhode på 129 byte og filnavnet. |
| `long GetTotalSize()` | Antallet byte verdenen bruker, beregnet på samme måte som for lagringskvoten. Kaster `DirectoryNotFoundException` frem til et annet kall har opprettet verdensmappen. Et hvilket som helst kall til `FileExists` gjør det. |
| `long GetTotalCapacity()` | Lagringskvoten i byte. Fungerer uten tillatelse og returnerer 0 for en verden der spilleren aldri har svart på forespørselen. |

`CVRFile` har to medlemmer, `Bytes` og `int Length`. I spillet er `Bytes` en `Span<byte>` som peker på minne som tilhører `CVRFile`. Minnet frigjøres når søppelinnsamleren fjerner objektet, så kopier dataene med `file.Bytes.ToArray()` hvis du trenger dem til mer enn en rask avlesning. CCK-versjonen som Unity kompilerer skriptene mot, deklarerer `Bytes` som en `byte[]`. Legg derfor til `using System.Linq;` slik at linjen kan kompileres i begge tilfeller.

Unntakstypene på denne siden er de spillet oppgir i loggen. Skriptet fanger dem som `Exception`, og `e.GetBaseException().Message` gir deg feilmeldingen fra spillet ([Kompileringsfeil og feilsøking](errors-and-debugging.md#exceptions-in-your-script) forklarer hvorfor). Legg derfor lagringskoden i `try`/`catch`.

## Lagringskvoten [#the-quota]

Lagringskvoten er verdien spilleren har lagret for `FileStorageStorageLimit` i verdenen. Den følger glidebryteren i svaret, er på 4 MB hvis spilleren beholdt standardverdien fra forespørselen, og er 0 hvis spilleren aldri har svart. `GetTotalCapacity()` returnerer kvoten, og `GetTotalSize()` returnerer hvor mye som er brukt.

Hver lagret fil teller med sin størrelse på disk, altså dataene pluss 129 byte og lengden på filnavnet. Mappen inneholder også `index.wasmdata`, en fil spillet selv skriver til hver gang et kall finner en eksisterende fil. Spillet bruker den aldri til å finne filene dine, men den teller også med i kvoten. Filer spilleren selv har lagt i mappen, teller ikke med.

| Grense | Virkemåte |
| --- | --- |
| Lagringskvote | En skriveoperasjon som ville ha ført til at kvoten overskrides, kaster et unntak før noe skrives, slik at den gamle filen blir liggende som før. Meldingen er "The directory size limit was reach. Writing of files that crosses this limit is not allowed. Delete or overwrite files to write more". Ved overskriving teller bare endringen i størrelse. Kontrollen teller antallet byte du skriver, men utelater den nye filens filhode, så mappens størrelse kan ende opp over kvoten med filhodets størrelse. |
| 1000 filer | Forsøk på å opprette en ny fil når mappen allerede inneholder 1000 lagrede filer, kaster et unntak med meldingen "The max file limit was reached. Creating more files are not allowed. Delete other files to create more". Spillets indeksfil er en av de 1000. `DeleteFile` kan ikke fjerne en lagret fil i gjeldende spillbuild, så gjenbruk filnavn. |
| Redusert lagringskvote | Hvis spilleren senker kvoten til mindre enn det som allerede er i bruk, blir filene liggende og kan fortsatt leses. Skriving lykkes bare hvis totalstørrelsen etterpå ligger innenfor kvoten. `DeleteFile` kan ikke slette en lagret fil i gjeldende spillbuild. Skriptets eneste mulighet til å komme under kvoten igjen er å overskrive en fil med færre data, og den ene skriveoperasjonen må være nok til å få totalstørrelsen innenfor kvoten (bare størrelsesforskjellen teller ved overskriving). |

Trenger du mer plass, kan du spørre på nytt med en høyere `FileStorageStorageLimit` (ett av trinnene på glidebryteren), eller vise spilleren til verdenens Permissions-side i hovedmenyen, der spilleren selv kan øke kvoten.

## Filnavn [#file-names]

Du angir filene ved navn, og spillet lagrer hver fil under et navn som er basert på en hashverdi av navnet. Alle filnavn ligger dermed på samme nivå uten undermapper. Legg eventuell gruppering inn i selve navnet, for eksempel `slot1-progress.bin`.

| Regel | Virkning |
| --- | --- |
| Tegn Windows ikke tillater i filnavn (`\ / : * ? " < > \|` og kontrolltegn) fjernes, sammen med mellomrom først og sist i navnet | `saves/slot1.bin` og `savesslot1.bin` er samme fil. Et navn som blir tomt, fører til `ArgumentException` med meldingen "Given file name is not valid". |
| Navn som ender på `.wasmdata`, avvises | De fører til `UnauthorizedAccessException` med meldingen "Accessing raw contents of internal files is not allowed." |
| Bruk bare ASCII-tegn | Spillet lagrer filer med andre tegn i navnet, men finner dem aldri igjen i gjeldende spillbuild. `FileExists` returnerer `false`, filen teller fortsatt med i kvoten, og `GetFiles` returnerer et forvansket navn. |
| Bruk navn på høyst 100 tegn | Spillet forkorter lengre navn til 101 tegn. Når det finnes en fil med et navn på 101 tegn, kaster `GetFiles` et unntak. |
| Det skilles mellom store og små bokstaver | `Save.bin` og `save.bin` er to forskjellige filer. |

## Lesing av spillerens egne filer [#reading-the-players-own-files]

Med `FileStorageReadRawFiles` (Read User Files i dialogboksen) finner `ReadFile` også filer som spilleren har kopiert inn i verdenens `LocalStorage`-mappe. Kallet slår dem opp etter filnavnet og returnerer dem slik de ligger på disk. De teller ikke med i lagringskvoten. Slik kan en verden laste innhold som spilleren selv stiller til rådighet, for eksempel ROM-filer til en emulator. En lagret fil med samme navn har forrang fremfor spillerens fil.

`GetFiles` lister opp spillerens filer uansett om spilleren har godkjent Read User Files. Bare lesing krever tillatelsen. Dialogboksen forteller spillerne at verdener ikke kan endre disse filene, men i gjeldende spillbuild sletter `DeleteFile` spillerens fil hvis Read User Files er godkjent og kallet bruker filens navn. La derfor filene være i fred. `RenameFile` på en slik fil lagrer en kopi med det nye navnet, kaster deretter et unntak og lar spillerens fil ligge. Et kall til `WriteFile` med samme navn oppretter en lagret fil som deretter skjuler spillerens fil.

## Forskjeller i gjeldende spillbuild [#differences-in-the-current-game-build]

Lagringskoden i spillet på public-scripting, build 27823568, er eldre enn versjonen i CCK 4.0.3-Preview.2-WASM. Testmodus i Unity-editoren bruker CCKs versjon. Et skript som lagrer data som forventet i Unity-editoren, kan dermed feile i spillet. Ta utgangspunkt i kolonnen for spillbuilden når du skriver skriptet.

| Kall | Gjeldende spillbuild | CCK 4.0.3-Preview.2-WASM i Unity-editoren |
| --- | --- | --- |
| `WriteFile(name, bytes)` eller `RenameFile` med et ubrukt filnavn | Kaster `ArgumentNullException` uten tillatelsen `FileStorageReadRawFiles` | Oppretter filen |
| `WriteFile(name, bytes, offset)` med et ubrukt filnavn | Kaster et unntak uavhengig av lesetilgang til råfiler (`ArgumentNullException` eller `FileNotFoundException`) | Oppretter filen |
| `ReadFile(name)` eller `GetFileSize(name)` for en fil som ikke finnes | Kaster et unntak (`ArgumentNullException` uten lesetilgang til råfiler, `FileNotFoundException` med slik tilgang) | Returnerer en tom fil eller `0` |
| `DeleteFile(name)` for en fil som ikke finnes | Kaster `ArgumentNullException` uten lesetilgang til råfiler | Har ingen virkning |
| `DeleteFile` for en lagret fil | Kaster `IOException`, og filen blir liggende | Sletter filen |
| `RenameFile` for en lagret fil | Skriver filen med det nye navnet og kaster deretter `IOException`, slik at begge navnene finnes | Gir filen nytt navn |
| `WriteFile(name, bytes, offset)` med `offset` over 0 | Beholder hele det gamle innholdet og legger til `bytes` til slutt, uansett forskyvning | Kopierer de første `offset` bytene (fyller med nuller forbi filslutten), skriver `bytes` og beholder deretter resten av det gamle innholdet |
| `ReadFile(name, offset, 0)` med `offset` over 0 | Returnerer en tom fil | Leser fra `offset` til filslutten |
| `GetFileSize(name)` | Filstørrelsen på disk, inkludert filhodet på 129 byte og filnavnet | Bare lengden på fildataene |
| `GetFiles()` | Lister også opp alle filer spilleren har lagt i mappen, med eller uten lesetilgang til råfiler | Lister bare opp spillerens filer hvis lesetilgang til råfiler er gitt |
| `GetTotalSize()` før et annet kall har opprettet mappen | Kaster `DirectoryNotFoundException` | Returnerer `0` |
| `DeleteFile` for en av spillerens egne filer | Sletter filen | Kaster `UnauthorizedAccessException` |
| `RenameFile` for en av spillerens egne filer | Lagrer en kopi med det nye navnet og kaster deretter `IOException`, slik at spillerens fil blir liggende | Kaster `UnauthorizedAccessException` |
| Negativ `offset` eller `length` | Ingen kontroll av verdiene | Kaster `ArgumentOutOfRangeException` |
| Filnavn med tegn utenfor ASCII | Spillet lagrer filene, men finner dem aldri igjen | Fungerer |
| `index.wasmdata` | Brukes aldri til å finne en fil, men kall som finner en eksisterende fil, skriver til indeksen, og den teller med i lagringskvoten | Brukes ikke |

Frem til en spillbuild tar i bruk den nyere koden, be om `FileStorageReadRawFiles` sammen med `FileStorageApiAllowed`. Bruk korte filnavn med bare ASCII-tegn, og kall `FileExists` før `ReadFile`, `GetFileSize` eller `DeleteFile` (ett kall til `FileExists` oppretter også mappen som `GetTotalSize` trenger). Kontroller begge flaggene før du oppretter en fil. Skriv hele filen på nytt med `WriteFile(name, bytes)` når du vil endre data ved en bestemt forskyvning. Skal du legge til data på slutten, opprett filen med `WriteFile(name, bytes)` og bruk `WriteFile(name, bytes, GetFileSize(name))` først når filen finnes. Dette fungerer i spillbuilden fordi enhver forskyvning over 0 fører til at skrivingen fortsetter fra filslutten.

## Sikker lagring [#saving-safely]

Ved skriving av hele filen bruker spillet en midlertidig fil som deretter erstatter den gamle. I gjeldende spillbuild sletter spillet den gamle filen først og erstatter den selv om skrivingen mislyktes underveis (for eksempel hvis disken er full). En mislykket skriveoperasjon kan derfor etterlate en avkortet fil. En mislykket kvotekontroll er uproblematisk, fordi den kaster et unntak før noe endres. Hvis det får konsekvenser å miste en lagringsfil, behold to kopier og skriv til dem etter tur, som i eksemplet nedenfor. Legg også inn et versjonsnummer i dataene, slik at skriptet kan gjenkjenne en skadet eller utdatert fil.

Spillet maskerer hver fil med en tilfeldig nøkkel som ligger i samme fil. Dialogboksen omtaler dette som kryptering, men det gjør bare at dataene ikke er umiddelbart lesbare. Alle kan lese eller redigere sine egne lagringsfiler. Hold hemmeligheter utenfor fillagringen, og kontroller alle verdiene du laster inn, siden spilleren kan endre dem.

## Eksempel [#example]

Dette verdensskriptet bruker to lagringsplasser, skriver til dem etter tur og laster inn den nyeste som kan leses uten feil. Kall `Save` fra en knapp eller fra egen kode etter en endring.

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

[BufferWriter og BufferReader](api/buffer-reader-writer.md) gjør det enkelt å pakke dataene som byte, slik eksemplet viser. Eksemplet [Notisblokk med fillagring](examples/05-file-storage-notepad.md) lagrer tekst, og [Verdenstillatelser](world-permissions.md#complete-example) viser hvordan et skript med lagring av innstillinger kan fortsette å fungere når spilleren avslår fillagring.

## Filplassering [#where-the-files-are]

Hver verden har sin egen mappe, slik at hver verden har sin egen lagringskvote og sine egne filnavn.

| System | Mappe |
| --- | --- |
| Windows | `%LOCALAPPDATA%\ChilloutVR\WorldData\<world ID>\LocalStorage\` |
| Linux med Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/Local/ChilloutVR/WorldData/<world ID>/LocalStorage/` i Steam-biblioteket der spillet ligger |

Knappen Open Storage Folder på verdenens tillatelsesside åpner mappen. Lagrede filer heter `<hash>.wasmdata`, så filnavnene sier deg ikke hvilke filer det er. En fil spilleren selv legger i mappen, beholder sitt eget navn. En Build & Test-økt bruker en annen verden-ID enn den publiserte verdenen. Hvis du vil begynne med tom lagring under testing, forlat verdenen, slett mappen `LocalStorage` og last inn verdenen igjen. Slett også `WasmPermissions.json` ved siden av mappen hvis du vil vise dialogboksen for tillatelser på nytt.

## Se også [#related]

[Verdenstillatelser](world-permissions.md) dekker forespørsler om fillagring og lagringskvoten. [Grenser](limits.md) samler alle grensene på ett sted, og [Tillatelser](permissions.md) forklarer hva et skript har tilgang til utenfor fillagringen.
