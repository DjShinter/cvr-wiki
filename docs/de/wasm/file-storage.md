---
title: Dateispeicher
description: "Daten per ChilloutVR-Weltskript zwischen Besuchen speichern: API, Speicherkontingent und Folgen bei Erschöpfung, Dateinamensregeln, Pfade für Testdateien."
tags: [wasm, storage]
source: "WasmScripting.FileStorageManager (Assembly-CSharp.dll)"
sourceHash: "3670f716b4bc"
---

Mit `FileStorage` kann ein Weltskript Dateien auf dem Computer des Spielers speichern und sie bei einem späteren Besuch wieder einlesen, etwa für Spielstände, Einstellungen oder Bestleistungen. Der Dateispeicher lässt sich ausschließlich in Weltskripten nutzen, nachdem der Spieler die Berechtigung erteilt hat, und nur im Rahmen des gewählten Speicherkontingents. Jeder Spieler hat eine eigene Kopie der Dateien auf seinem Computer. Da die Dateien weder gemeinsam genutzt noch synchronisiert werden, müssen Daten, die andere Spieler benötigen, über das [Netzwerk](networking.md) übertragen werden.

## Voraussetzungen [#before-you-can-use-it]

Das Skript muss ein Weltskript sein. In Props und Avataren lässt sich jeder `FileStorage`-Aufruf kompilieren, bleibt jedoch ohne Wirkung. `FileExists` liefert `false`, `ReadFile` eine leere Datei, `GetFiles` ein leeres Array und die Größenabfragen liefern 0. Schreibvorgänge werden verworfen. In keinem dieser Fälle wird eine Ausnahme ausgelöst.

Der Spieler muss zudem den Dateispeicher freigegeben haben. Bis dahin löst jeder Aufruf außer `GetTotalCapacity()` eine Ausnahme mit einer Meldung aus, die mit `File Storage API is currently not permitted.` beginnt. Die Berechtigung wird über `WorldPermissions.Request` angefordert. Sobald `OnWorldPermissionsChanged` die Freigabe von `FileStorageApiAllowed` meldet, lässt sich der Dateispeicher nutzen. Die Seite [Weltberechtigungen](world-permissions.md) beschreibt die Berechtigungsabfrage, teilweise erteilte Berechtigungen und deren Prüfung im Test.

Im aktuellen Spiel-Build sollte zusätzlich `FileStorageReadRawFiles` angefordert werden. Ohne diese Berechtigung lässt sich keine neue Datei anlegen, da der erste Aufruf von `WriteFile` mit einem noch nicht vergebenen Namen eine `ArgumentNullException` auslöst. Zum Lesen und Überschreiben vorhandener Dateien genügt `FileStorageApiAllowed`. Einzelheiten stehen unter [Unterschiede im aktuellen Spiel-Build](#differences-in-the-current-game-build).

## API [#api]

Alle API-Elemente von `WasmScripting.FileStorage` sind statisch. Dateinamen werden als Zeichenketten und Dateiinhalte als Bytes übergeben. Das Skript legt das Datenformat fest.

| API-Element | Verhalten im aktuellen Spiel-Build |
| --- | --- |
| `CVRFile ReadFile(string fileName)` | Liest die gesamte Datei. Bei einem nicht vergebenen Dateinamen wird eine Ausnahme ausgelöst, weshalb zuvor `FileExists` aufgerufen werden sollte. |
| `CVRFile ReadFile(string fileName, int offset, int length)` | Liest `length` Bytes ab `offset`. Reicht der Bereich über das Dateiende hinaus oder beträgt `length` 0 bei einem `offset` größer als 0, wird eine leere Datei zurückgegeben. |
| `void WriteFile(string fileName, Span<byte> bytes)` | Ersetzt den Dateiinhalt durch `bytes` oder legt die Datei neu an. |
| `void WriteFile(string fileName, Span<byte> bytes, int offset)` | Soll Daten an einem bestimmten Offset schreiben. Bei `offset` 0 wird der Dateianfang überschrieben, während der übrige Inhalt erhalten bleibt. Bei jedem `offset` größer als 0 wird `bytes` an das Dateiende angehängt. Ist der Dateiname noch nicht vergeben, wird eine Ausnahme ausgelöst. |
| `void DeleteFile(string fileName)` | Soll die Datei löschen. Bei einer vom Skript gespeicherten Datei löst der aktuelle Spiel-Build eine `IOException` mit der Meldung "The process cannot access the file ... because it is being used by another process" aus, da das Spiel die Datei von der Namenssuche noch geöffnet hat. Die Datei bleibt erhalten. Ist Read User Files freigegeben, lässt sich damit eine vom Spieler in den Ordner kopierte Datei löschen. |
| `void RenameFile(string oldFileName, string newFileName)` | Bleibt wirkungslos, wenn unter dem alten Namen keine Datei vorhanden ist. Ist der neue Name bereits vergeben, wird eine `IOException` mit der Meldung "Target file already exists." ausgelöst. Bei einer gespeicherten Datei wird eine Kopie unter dem neuen Namen angelegt (in diesem Build ist dafür Read User Files erforderlich). Beim Entfernen der alten Datei tritt anschließend eine `IOException` auf, sodass beide Namen erhalten bleiben. |
| `bool FileExists(string fileName)` | Gibt bei einem nicht vergebenen Dateinamen `false` zurück, ohne eine Ausnahme auszulösen. Deshalb sollte die Methode vor `ReadFile`, `GetFileSize` oder `DeleteFile` aufgerufen werden. Namen, die nach den [Regeln für Dateinamen](#file-names) unzulässig sind (Endung `.wasmdata` oder leerer Name nach Entfernung von Zeichen), lösen weiterhin eine Ausnahme aus. |
| `string[] GetFiles()` | Gibt die Namen aller gespeicherten Dateien sowie aller vom Spieler in den Ordner kopierten Dateien zurück. |
| `int GetFileSize(string fileName)` | Größe auf dem Datenträger einschließlich Nutzdaten, eines Headers von 129 Byte und des Dateinamens. |
| `long GetTotalSize()` | Anzahl der von der Welt belegten Bytes gemäß der Berechnung des Speicherkontingents. Löst eine `DirectoryNotFoundException` aus, bis ein anderer Aufruf den Ordner der Welt angelegt hat. Dazu genügt ein beliebiger Aufruf von `FileExists`. |
| `long GetTotalCapacity()` | Speicherkontingent in Byte. Funktioniert ohne Berechtigung und liefert 0 für eine Welt, deren Berechtigungsabfrage der Spieler noch nie beantwortet hat. |

`CVRFile` hat zwei API-Elemente, `Bytes` und `int Length`. Im Spiel ist `Bytes` ein `Span<byte>`, der auf Speicher des `CVRFile` verweist. Dieser Speicher wird freigegeben, sobald der Garbage Collector das Objekt verwirft. Werden die Daten über das unmittelbare Einlesen hinaus benötigt, sollten sie mit `file.Bytes.ToArray()` kopiert werden. In der CCK-Fassung, gegen die Unity die Skripte kompiliert, ist `Bytes` als `byte[]` deklariert. Mit `using System.Linq;` lässt sich die Zeile in beiden Umgebungen kompilieren.

Die auf dieser Seite genannten Ausnahmetypen entsprechen den Angaben im Spiellog. Das Skript fängt sie als `Exception` ab und erhält über `e.GetBaseException().Message` die Fehlermeldung des Spiels. Die Gründe dafür erläutert die Seite [Compilerfehler und Debugging](errors-and-debugging.md#exceptions-in-your-script). Zugriffe auf den Dateispeicher sollten daher in `try`/`catch` eingebettet werden.

## Speicherkontingent [#the-quota]

Das Speicherkontingent entspricht dem für die Welt gespeicherten Wert von `FileStorageStorageLimit`, den der Spieler in der Berechtigungsabfrage über den Schieberegler gewählt hat. Es beträgt 4 MB, wenn der Standardwert der Anfrage übernommen wurde, und 0, wenn der Spieler noch nie geantwortet hat. `GetTotalCapacity()` liefert das Kontingent und `GetTotalSize()` die bereits belegte Größe.

Jede gespeicherte Datei wird mit ihrer Größe auf dem Datenträger angerechnet, also mit der Größe der Nutzdaten zuzüglich 129 Byte und der Länge des Dateinamens. Im Ordner liegt außerdem `index.wasmdata`, eine Datei, in die das Spiel bei jedem Aufruf schreibt, der eine vorhandene Datei findet. Obwohl das Spiel sie nicht zur Suche nach gespeicherten Dateien verwendet, wird ihre Größe auf das Kontingent angerechnet. Dateien, die der Spieler selbst in den Ordner kopiert hat, zählen nicht dazu.

| Grenzwert | Verhalten |
| --- | --- |
| Speicherkontingent | Ein Schreibvorgang, der das Kontingent überschreiten würde, löst vor dem Schreiben eine Ausnahme aus. Die vorhandene Datei bleibt erhalten. Die Meldung lautet "The directory size limit was reach. Writing of files that crosses this limit is not allowed. Delete or overwrite files to write more". Beim Überschreiben einer Datei zählt nur die Größendifferenz. Da bei der Prüfung die zu schreibenden Bytes ohne den Header der neuen Datei berücksichtigt werden, kann der Ordner das Kontingent um die Größe eines Headers überschreiten. |
| 1000 Dateien | Wenn der Ordner bereits 1000 gespeicherte Dateien enthält, löst das Anlegen einer weiteren Datei eine Ausnahme mit der Meldung "The max file limit was reached. Creating more files are not allowed. Delete other files to create more" aus. Die Indexdatei des Spiels zählt zu den 1000 Dateien. Da `DeleteFile` im aktuellen Spiel-Build keine gespeicherte Datei entfernen kann, sollten vorhandene Namen wiederverwendet werden. |
| Herabgesetztes Speicherkontingent | Senkt der Spieler das Kontingent unter die bereits belegte Größe, bleiben die Dateien erhalten und lesbar. Ein Schreibvorgang gelingt jedoch nur, wenn die Gesamtgröße danach innerhalb des Kontingents liegt. Da sich gespeicherte Dateien im aktuellen Spiel-Build nicht mit `DeleteFile` entfernen lassen, kann das Skript die Größe nur durch Überschreiben einer Datei mit weniger Daten reduzieren. Dieser einzelne Schreibvorgang muss ausreichen, um das Kontingent einzuhalten, da beim Überschreiben nur die Größendifferenz zählt. |

Für mehr Speicherplatz lässt sich die Berechtigung mit einem höheren Wert von `FileStorageStorageLimit` (einer der Stufen des Schiebereglers) erneut anfordern. Alternativ kann der Spieler das Kontingent selbst auf der Seite Permissions der Welt im Main Menu erhöhen.

## Dateinamen [#file-names]

Das Skript spricht Dateien über ihren Namen an. Auf dem Datenträger benennt das Spiel jede Datei nach dem Hashwert ihres Namens. Da der Dateispeicher keine Unterordner unterstützt, lassen sich zusammengehörige Dateien über ihre Namen gruppieren, etwa mit `slot1-progress.bin`.

| Regel | Auswirkung |
| --- | --- |
| In Windows unzulässige Dateinamenzeichen (`\ / : * ? " < > \|` und Steuerzeichen) werden entfernt, ebenso Leerzeichen am Anfang und Ende | `saves/slot1.bin` und `savesslot1.bin` bezeichnen dieselbe Datei. Bleibt nach der Bereinigung kein Zeichen übrig, wird eine `ArgumentException` mit der Meldung "Given file name is not valid" ausgelöst. |
| Namen mit der Endung `.wasmdata` sind unzulässig | Sie lösen eine `UnauthorizedAccessException` mit der Meldung "Accessing raw contents of internal files is not allowed." aus. |
| Ausschließlich ASCII-Zeichen verwenden | Namen mit anderen Zeichen werden gespeichert, lassen sich im aktuellen Spiel-Build aber nicht wiederfinden. `FileExists` liefert `false`, die Datei zählt weiterhin zum Speicherkontingent und `GetFiles` liefert einen verfälschten Namen. |
| Dateinamen auf höchstens 100 Zeichen beschränken | Längere Namen werden auf 101 Zeichen gekürzt. Sobald eine Datei mit einem 101 Zeichen langen Namen vorhanden ist, löst `GetFiles` eine Ausnahme aus. |
| Groß- und Kleinschreibung werden unterschieden | `Save.bin` und `save.bin` sind zwei verschiedene Dateien. |

## Lesen spielereigener Dateien [#reading-the-players-own-files]

Mit `FileStorageReadRawFiles` (Read User Files in der Berechtigungsabfrage) findet `ReadFile` auch Dateien, die der Spieler selbst in den Ordner `LocalStorage` der Welt kopiert hat, und liest deren unveränderten Inhalt anhand des Dateinamens ein. Solche Dateien werden nicht auf das Speicherkontingent angerechnet. Auf diese Weise kann eine Welt vom Spieler bereitgestellte Inhalte laden, etwa ROMs für einen Emulator. Eine gespeicherte Datei gleichen Namens hat Vorrang vor der Datei des Spielers.

`GetFiles` listet die Dateien des Spielers unabhängig von der Freigabe von Read User Files auf. Die Berechtigung ist nur für das Lesen erforderlich. Laut Berechtigungsabfrage können Welten diese Dateien nicht verändern, im aktuellen Spiel-Build löscht `DeleteFile` bei erteilter Berechtigung Read User Files jedoch auch die Datei des Spielers. Solche Dateien sollten daher unangetastet bleiben. `RenameFile` speichert bei einer solchen Datei eine Kopie unter dem neuen Namen, löst dann eine Ausnahme aus und lässt die Datei des Spielers bestehen. Ein Aufruf von `WriteFile` mit demselben Namen legt eine gespeicherte Datei an, die fortan Vorrang vor der Datei des Spielers hat.

## Unterschiede im aktuellen Spiel-Build [#differences-in-the-current-game-build]

Der Dateispeicher im public-scripting-Build 27823568 ist älter als die Fassung in CCK 4.0.3-Preview.2-WASM. Der Testmodus im Unity-Editor verwendet die CCK-Fassung. Auch wenn ein Skript im Editor erfolgreich speichert, kann es im Spiel zu Fehlern kommen. Bei der Skripterstellung ist daher die Spalte für das Spiel maßgeblich.

| Aufruf | Aktueller Spiel-Build | CCK 4.0.3-Preview.2-WASM im Editor |
| --- | --- | --- |
| `WriteFile(name, bytes)` oder `RenameFile` mit einem noch nicht vergebenen Zielnamen | Löst eine `ArgumentNullException` aus, sofern `FileStorageReadRawFiles` nicht freigegeben ist | Legt die Datei an |
| `WriteFile(name, bytes, offset)` mit einem noch nicht vergebenen Namen | Löst mit und ohne Berechtigung für Rohdateien eine Ausnahme aus (`ArgumentNullException` oder `FileNotFoundException`) | Legt die Datei an |
| `ReadFile(name)` oder `GetFileSize(name)` bei einem nicht vergebenen Namen | Löst eine Ausnahme aus (`ArgumentNullException` ohne Berechtigung für Rohdateien, `FileNotFoundException` mit dieser Berechtigung) | Liefert eine leere Datei oder `0` |
| `DeleteFile(name)` bei einem nicht vergebenen Namen | Löst eine `ArgumentNullException` aus, sofern die Berechtigung für Rohdateien fehlt | Bleibt wirkungslos |
| `DeleteFile` bei einer gespeicherten Datei | Löst eine `IOException` aus, die Datei bleibt erhalten | Löscht die Datei |
| `RenameFile` bei einer gespeicherten Datei | Schreibt die Datei unter dem neuen Namen und löst dann eine `IOException` aus. Beide Namen bleiben erhalten | Benennt die Datei um |
| `WriteFile(name, bytes, offset)` mit `offset` größer als 0 | Behält den gesamten bisherigen Inhalt bei und hängt unabhängig vom Offset `bytes` an | Kopiert die ersten `offset` Bytes (füllt bei Bedarf über das Dateiende hinaus mit Nullen auf), schreibt `bytes` und übernimmt anschließend den übrigen bisherigen Inhalt |
| `ReadFile(name, offset, 0)` mit `offset` größer als 0 | Liefert eine leere Datei | Liest ab `offset` bis zum Dateiende |
| `GetFileSize(name)` | Größe auf dem Datenträger einschließlich des Headers von 129 Byte und des Dateinamens | Nur Länge der Nutzdaten |
| `GetFiles()` | Listet auch jede vom Spieler in den Ordner kopierte Datei auf, unabhängig von der Berechtigung für Rohdateien | Listet die Dateien des Spielers nur bei erteilter Berechtigung für Rohdateien auf |
| `GetTotalSize()` vor dem Anlegen des Ordners durch einen anderen Aufruf | Löst eine `DirectoryNotFoundException` aus | Liefert `0` |
| `DeleteFile` bei einer Datei des Spielers | Löscht die Datei | Löst eine `UnauthorizedAccessException` aus |
| `RenameFile` bei einer Datei des Spielers | Speichert eine Kopie unter dem neuen Namen und löst dann eine `IOException` aus. Die Datei des Spielers bleibt erhalten | Löst eine `UnauthorizedAccessException` aus |
| Negative Werte für `offset` oder `length` | Werden nicht geprüft | Löst eine `ArgumentOutOfRangeException` aus |
| Namen mit Zeichen außerhalb von ASCII | Werden gespeichert, lassen sich aber nicht wiederfinden | Funktionieren |
| `index.wasmdata` | Wird nie zur Dateisuche verwendet, aber bei Aufrufen beschrieben, die eine vorhandene Datei finden. Zählt zum Speicherkontingent | Wird nicht verwendet |

Bis das Spiel die neuere Implementierung übernimmt, sollte `FileStorageReadRawFiles` zusammen mit `FileStorageApiAllowed` angefordert werden. Dateinamen sollten kurz sein und nur ASCII-Zeichen enthalten. `FileExists` sollte vor `ReadFile`, `GetFileSize` oder `DeleteFile` aufgerufen werden. Ein Aufruf von `FileExists` legt zugleich den von `GetTotalSize` benötigten Ordner an. Vor dem Anlegen einer Datei sind beide Berechtigungen zu prüfen. Änderungen am Dateiinhalt sollten mit `WriteFile(name, bytes)` die gesamte Datei ersetzen. Zum Anhängen von Daten wird die Datei zunächst mit `WriteFile(name, bytes)` angelegt. Erst danach lässt sich `WriteFile(name, bytes, GetFileSize(name))` verwenden, da der Spiel-Build bei jedem Offset größer als 0 am Dateiende weiterschreibt.

## Sicheres Speichern [#saving-safely]

Bei einem vollständigen Schreibvorgang wird zunächst eine temporäre Datei angelegt, die anschließend die alte Datei ersetzt. Im aktuellen Spiel-Build wird die alte Datei zuerst gelöscht und auch dann ersetzt, wenn der Schreibvorgang vorzeitig fehlgeschlagen ist, etwa bei einem vollen Datenträger. Dadurch kann eine unvollständige Datei zurückbleiben. Wird das Speicherkontingent überschritten, löst bereits die Prüfung vor dem Schreiben eine Ausnahme aus, sodass die Datei erhalten bleibt. Wenn der Verlust eines Spielstands problematisch wäre, sollten wie im folgenden Beispiel zwei Kopien abwechselnd beschrieben werden. Eine Versionsnummer in den Daten hilft, beschädigte oder veraltete Dateien zu erkennen.

Das Spiel maskiert jede Datei mit einem zufälligen Schlüssel, der in derselben Datei gespeichert ist. Die Berechtigungsabfrage bezeichnet dies als Verschlüsselung, doch die Daten werden lediglich oberflächlich verschleiert. Jeder Spieler kann seine eigenen Spielstände lesen oder bearbeiten. Vertrauliche Daten gehören daher nicht in den Dateispeicher. Da Spieler die gespeicherten Werte verändern können, sollte jeder geladene Wert geprüft werden.

## Beispiel [#example]

Dieses Weltskript verwaltet zwei Speicherplätze, beschreibt sie abwechselnd und lädt den neuesten fehlerfrei lesbaren Spielstand. Nach einer Änderung lässt sich `Save` über eine Schaltfläche oder aus einem Skript aufrufen.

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

Mit [BufferWriter und BufferReader](api/buffer-reader-writer.md) lassen sich die Daten wie in diesem Beispiel kompakt als Bytefolge speichern. Das Beispiel [Notizblock mit Dateispeicher](examples/05-file-storage-notepad.md) speichert Text, während die Seite [Weltberechtigungen](world-permissions.md#complete-example) ein Beispiel für Einstellungen enthält, das auch bei verweigertem Dateispeicher funktioniert.

## Speicherorte der Dateien [#where-the-files-are]

Jede Welt hat einen eigenen Ordner und damit ein eigenes Speicherkontingent und einen eigenen Namensraum.

| System | Ordner |
| --- | --- |
| Windows | `%LOCALAPPDATA%\ChilloutVR\WorldData\<world ID>\LocalStorage\` |
| Linux mit Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/Local/ChilloutVR/WorldData/<world ID>/LocalStorage/` innerhalb der Steam-Bibliothek, in der das Spiel installiert ist |

Die Schaltfläche Open Storage Folder auf der Berechtigungsseite der Welt öffnet den Ordner. Gespeicherte Dateien heißen `<hash>.wasmdata`, sodass sie sich anhand ihres Namens nicht zuordnen lassen. Eine vom Spieler in den Ordner kopierte Datei behält ihren ursprünglichen Namen. Eine Sitzung mit Build & Test verwendet eine eigene Welt-ID, unabhängig von der veröffentlichten Welt. Um einen Test ohne vorhandene Daten zu beginnen, wird die Welt verlassen, der Ordner `LocalStorage` gelöscht und die Welt erneut geladen. Wird zusätzlich die daneben liegende Datei `WasmPermissions.json` gelöscht, erscheint die Berechtigungsabfrage erneut.

## Verwandte Themen [#related]

Die Seite [Weltberechtigungen](world-permissions.md) behandelt die Anforderung des Dateispeichers und das Speicherkontingent. [Grenzwerte](limits.md) fasst sämtliche Grenzwerte zusammen und die Seite [Zugriffsrechte von Skripten](permissions.md) beschreibt, worauf ein Skript außerhalb des Dateispeichers zugreifen darf.
