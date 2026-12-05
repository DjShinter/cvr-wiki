---
title: Dateispeicher
description: Wie Weltskripte Dateien über mehrere Sitzungen hinweg speichern, wie die Dateien abgelegt werden, wie das freigegebene Speicherkontingent funktioniert und wo der aktuelle Spielbuild Fehler hat.
tags: [wasm, storage]
source: "WasmScripting.FileStorageManager (Assembly-CSharp.dll)"
sourceHash: "1c1571744847"
---

Weltskripte können Daten über mehrere Sitzungen hinweg speichern. Props und Avatare haben keinen Dateispeicher. Jede Welt hat ihren eigenen Ordner `ChilloutVR/WorldData/{worldId}/LocalStorage/` unter den lokalen Anwendungsdaten. Das Spiel maskiert jede Datei per XOR mit einem zufälligen Schlüssel von 128 Byte. Du sprichst Dateien über ihren Namen an, das Spiel legt sie unter einem Hashwert ab. Damit funktioniert der Dateispeicher wie ein Schlüssel-Wert-Speicher. Das Speicherkontingent ergibt sich aus den Weltberechtigungen und beträgt 4 MB, sofern die Anfrage keinen höheren Wert angibt.

## Voraussetzungen

Du brauchst ein Weltskript. Die Funktionen von `FileStorage` sind nur im Welt-Linker gebunden. In einem Prop oder Avatar landet jeder Aufruf deshalb bei einem Stub, der lediglich einen Standardwert zurückgibt.

Außerdem muss der Benutzer der Weltberechtigung `FileStorageApiAllowed` zugestimmt haben. Bis dahin löst jeder Aufruf eine `WasmAccessDeniedException` mit der Meldung "File Storage API is currently not permitted." aus (siehe [Weltberechtigungen](world-permissions.md)). Alles, was du schreibst, muss in das mit `FileStorageStorageLimit` freigegebene Speicherkontingent passen.

Im aktuellen Spielbuild brauchst du zum Anlegen einer Datei außerdem `FileStorageReadRawFiles`. Ohne diese Berechtigung bleibt die Suche nach einem noch nicht vorhandenen Dateinamen ergebnislos, und der erste Aufruf von `WriteFile` mit diesem Namen löst eine `ArgumentNullException` aus. Unter [Unterschiede im aktuellen Spielbuild](#differences-in-the-current-game-build) findest du die Details.

## Berechtigungen anfragen

Im aktuellen CCK-Stub leitet `WasmScripting.FileStorage` jeden Aufruf direkt an `FileStorageManager` weiter. Die Hilfsfunktionen `CanUseFileStorage` und `RequestUseFileStorage` fehlen, also rufst du `WorldPermissions.Request` selbst auf. Frage auch den Lesezugriff auf Rohdateien an, damit du im aktuellen Spielbuild neue Dateien anlegen kannst.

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

Setze die Arbeit in `OnWorldPermissionsChanged` fort, sobald der Benutzer zugestimmt hat. Er kann den Dateispeicher freigeben und den Lesezugriff auf Rohdateien ablehnen. Prüfe deshalb beide Flags.

```csharp
void OnWorldPermissionsChanged()
{
    var granted = WorldPermissions.CurrentPermissions;
    if (granted.FileStorageApiAllowed && granted.FileStorageReadRawFiles) LoadFromDisk();
}
```

## Umfang der API

`FileStorageBindings` (im CCK heißt die Kopie `WasmScripting.FileStorageBindings`) definiert elf Hostfunktionen im Importmodul `CVR`, die nur im Welt-Linker gebunden sind. Jede Funktion prüft den Zugriff mit `(Any, Any, Any)` und ruft anschließend `FileStorageManager.CheckAPIAccess` auf.

| Gast-API (`WasmScripting.FileStorage`) | Hostimport | Hinweise |
| --- | --- | --- |
| `CVRFile ReadFile(string name)` | `FileStorage_fn_ReadFile_1` | Liest die ganze Datei. Der Host reserviert Platz für das Ergebnis im Gastspeicher. |
| `CVRFile ReadFile(string name, int offset, int length)` | `FileStorage_fn_ReadFile_2` | Liest einen Bereich. Reicht der Bereich über das Dateiende hinaus, ist das Ergebnis leer. |
| `void WriteFile(string name, Span<byte> bytes)` | `FileStorage_fn_WriteFile_1` | Ersetzt die Datei. Dabei gilt das Speicherkontingent. |
| `void WriteFile(string name, Span<byte> bytes, int offset)` | `FileStorage_fn_WriteFile_2` | Soll ab einem Offset schreiben. Im aktuellen Spielbuild hängt der Aufruf die Daten an (siehe unten). |
| `void DeleteFile(string name)` | `FileStorage_fn_DeleteFile_1` | |
| `void RenameFile(string oldName, string newName)` | `FileStorage_fn_RenameFile_1` | Benennt die Datei innerhalb derselben Welt um. Löst eine `IOException` aus, wenn der Zielname schon vergeben ist. |
| `bool FileExists(string name)` | `FileStorage_fn_FileExists_1` | |
| `string[] GetFiles()` | `FileStorage_fn_GetFiles_1` | Gibt alle Namen zurück. |
| `int GetFileSize(string name)` | `FileStorage_fn_GetFileSize_1` | Gibt im aktuellen Spielbuild die Dateigröße auf dem Datenträger in Byte einschließlich Header zurück. |
| `long GetTotalSize()` | `FileStorage_fn_GetTotalSize_1` | Gibt den belegten Speicherplatz dieser Welt in Byte zurück. |
| `long GetTotalCapacity()` | `FileStorage_fn_GetTotalCapacity_1` | Gibt das aktuelle Speicherkontingent zurück. |

Namen werden als UTF-8 vom Gast an den Host übergeben (`WasmBindingUtils.ReadString`).

## Ablage auf dem Datenträger

```text
<LocalApplicationData>/ChilloutVR/WorldData/{worldId}/
  WasmPermissions.json       permission decisions (see World Permissions)
  LocalStorage/
    index.wasmdata           hash to original-name map
    {hash}.wasmdata          one committed file per entry
```

`FileStorageManager` legt jede `.wasmdata`-Datei im folgenden Format ab.

```text
[ 1 byte      ] filename length (N), limit 100 chars
[ N bytes     ] UTF-8 filename
[ 128 bytes   ] random XOR key (one per file)
[ remaining   ] data XOR-masked with the 128-byte key (repeating)
```

Das Spiel schreibt zuerst in `{hash}.part.wasmdata`. Danach löscht es die alte `{hash}.wasmdata` und verschiebt die temporäre Datei an ihre Stelle. Das passiert auch, wenn der Schreibvorgang mit einer Ausnahme abbricht. Nach einem Schreibfehler kann deshalb eine gekürzte Datei übrig bleiben.

`index.wasmdata` zählt wie jede andere `.wasmdata`-Datei zum Speicherkontingent und zur Grenze von 1000 Dateien. Im aktuellen Spielbuild findet die Indexsuche nie eine Datei. Ein passender Indexeintrag beendet die Suche, ohne die Datei zu liefern. Das Spiel durchsucht daraufhin den Ordner. Findet es die Datei dort, schreibt es an der Stelle, an der es zu lesen aufgehört hat, einen weiteren Eintrag von (32 + Namenslänge) × 2 + 2 Byte in den Index. Bei einem kleinen Index ist das das Dateiende, der Index wächst also. Sobald der Index größer als der Lesepuffer ist oder die Suche früh auf einen passenden Eintrag stößt, kann der neue Eintrag vorhandene Bytes überschreiben. Der Index bildet deine Dateien daher in beiden Fällen unzuverlässig ab. Seine Größe wird vollständig auf dein Speicherkontingent angerechnet.

## Dateinamen

Du übergibst logische Namen wie `"player_stats.bin"` oder `"session/last-run.json"`. Das Spiel bildet aus dem Namen einen Hashwert. Ein Schrägstrich erzeugt deshalb keinen Unterordner, und als Dateiname auf dem Datenträger dient immer ein einzelner Hashwert. Alle Namen liegen im selben flachen Namensraum. Wenn du Dateien gruppieren willst, bring die Gruppierung im Namen selbst unter.

## Speicherkontingent

Der Standardwert für eine Anfrage beträgt 4 MB (`FileStorageStorageLimit = 4194304` in `WorldPermissions` und im CCK-Stub). Solange für eine Welt noch keine Anfrage übernommen wurde, liegt das Limit bei 0. Der Benutzer kann das Limit bei der ersten Berechtigungsabfrage oder später in der CVR-Oberfläche ändern. Dort stehen 46 Stufen von 1 KB bis 16 GB zur Wahl.

Würde `sum(file sizes) + bufferSize` beim Schreiben über `_maxSizeLimit` steigen, löst der Schreibaufruf eine Ausnahme aus. `FileStorageManager.CheckCanWrite` prüft dazu den Ordnerinhalt und weist den Aufruf ab. Das gilt auch beim Anlegen einer neuen `.wasmdata`-Datei, wenn bereits 1000 vorhanden sind (die Obergrenze `MaxFileLimit = 1000`). `GetTotalCapacity()` gibt das aktuelle Speicherkontingent zurück und `GetTotalSize()` den belegten Speicherplatz einschließlich Headern und Index.

## Rohdateien

Mit dem zweiten Flag `FileStorageReadRawFiles` kann die Welt Rohdateien außerhalb des Speicherkontingents lesen. Das sind Dateien, die der Benutzer selbst im Ordner abgelegt hat und die dieses Skript nicht geschrieben hat. Gedacht ist das für große Inhaltspakete, die der Benutzer gezielt dort ablegt und auf die du nur lesend zugreifst. Beim Schreiben gilt weiterhin das Speicherkontingent.

Im aktuellen Spielbuild listet `GetFiles` alle Dateien in `LocalStorage/` auf, die nicht auf `.wasmdata` enden, auch ohne diese Berechtigung. Zum Lesen einer solchen Datei über ihren Namen brauchst du das Flag. Solche Dateien gelten als `IsUserFile`. Für sie gelten weder XOR-Maskierung noch Speicherkontingent. `DeleteFile` löscht die Datei des Benutzers und `RenameFile` verschiebt sie.

## Unterschiede im aktuellen Spielbuild

Der `FileStorageManager` im Spiel (public-scripting, Build 27001621) ist älter als der in CCK 4.0.3-Preview.2-WASM. Der Testmodus im Editor verwendet die Kopie aus dem CCK. Ein Skript, das im Play Mode problemlos speichert, kann also im Spiel scheitern. Richte dein Skript nach der Spalte für den Spielbuild aus.

| Aufruf | Aktueller Spielbuild | CCK 4.0.3-Preview.2-WASM im Editor |
| --- | --- | --- |
| `WriteFile(name, bytes)` oder `RenameFile` mit einem noch nicht vergebenen Zielnamen | Löst eine `ArgumentNullException` aus, wenn `FileStorageReadRawFiles` fehlt | Legt die Datei an |
| `WriteFile(name, bytes, offset)` mit einem noch nicht vergebenen Dateinamen | Löst unabhängig vom Zugriff auf Rohdateien eine Ausnahme aus (`ArgumentNullException` oder `FileNotFoundException`) | Legt die Datei an |
| `ReadFile(name)` oder `GetFileSize(name)` für eine nicht vorhandene Datei | Löst eine Ausnahme aus (`ArgumentNullException` ohne Zugriff auf Rohdateien, `FileNotFoundException` mit Zugriff) | Gibt eine leere Datei oder `0` zurück |
| `DeleteFile(name)` für eine nicht vorhandene Datei | Löst ohne Berechtigung für Rohdateien eine `ArgumentNullException` aus | Tut nichts |
| `WriteFile(name, bytes, offset)` mit `offset` größer als 0 | Behält den gesamten bisherigen Inhalt und hängt `bytes` unabhängig vom Offset an | Kopiert die ersten `offset` Byte (füllt über das Dateiende hinaus mit Nullen auf), schreibt `bytes` und behält danach den Rest des bisherigen Inhalts |
| `ReadFile(name, offset, 0)` mit `offset` größer als 0 | Gibt eine leere Datei zurück | Liest ab `offset` bis zum Dateiende |
| `GetFileSize(name)` | Größe auf dem Datenträger einschließlich Header (129 Byte plus Dateiname) | Nur die Länge der Nutzdaten |
| `GetFiles()` | Listet auch jede Datei ohne die Endung `.wasmdata` auf, unabhängig vom Zugriff auf Rohdateien | Listet Benutzerdateien nur mit Zugriff auf Rohdateien auf |
| `GetTotalSize()`, bevor ein anderer Aufruf `LocalStorage/` angelegt hat | Löst eine `DirectoryNotFoundException` aus | Gibt `0` zurück |
| `DeleteFile` oder `RenameFile` für eine Rohdatei des Benutzers | Löscht oder verschiebt die Datei | Löst eine `UnauthorizedAccessException` aus |
| Negative Werte für `offset` oder `length` | Keine Prüfung | Löst eine `ArgumentOutOfRangeException` aus |
| Namen mit Zeichen außerhalb von ASCII | Das Spiel speichert die Dateien, findet sie aber nie wieder. Der Header enthält die Anzahl der Zeichen und die Suche vergleicht sie mit der Anzahl der UTF-8-Bytes. | Funktionieren |
| `index.wasmdata` | Die Suche findet darüber keine Datei. Aufrufe, die eine vorhandene Datei finden, schreiben aber in den Index. Dadurch kann er wachsen oder vorhandene Einträge können überschrieben werden. | Bleibt ungenutzt |

Bis ein Spielbuild den neueren Code übernimmt, frage `FileStorageReadRawFiles` zusammen mit `FileStorageApiAllowed` an und verwende nur ASCII-Zeichen in Dateinamen. Rufe zuerst `FileExists` auf und dann erst `ReadFile`, `GetFileSize` oder `DeleteFile`. Ein Aufruf von `FileExists` legt auch den Ordner an, den `GetTotalSize` braucht. Prüfe beide Flags, bevor du eine Datei anlegst. Zum Ändern der Datei schreibst du sie mit `WriteFile(name, bytes)` komplett neu. Um Daten anzuhängen, legst du die Datei erst mit `WriteFile(name, bytes)` an. Verwende `WriteFile(name, bytes, GetFileSize(name))` erst, wenn sie bereits existiert. Das funktioniert im Spielbuild, weil er bei jedem Offset größer als 0 die Daten anhängt.

## Atomarität

Beim vollständigen Schreiben verwendet das Spiel eine temporäre Datei. Im aktuellen Spielbuild löscht es jedoch die alte Datei, bevor es die temporäre an ihre Stelle verschiebt. Das Verschieben passiert auch nach einem Schreibfehler. Wenn der Verlust eines Spielstands problematisch wäre, behalte eine zweite Kopie oder speichere ein Versionsbyte in den Daten. Auch partielle Schreibvorgänge sind nicht atomar.

## Sicherheit

Der Dateispeicher bietet keinen kryptografischen Schutz. Die XOR-Maskierung verschleiert die Daten nur, weil der Schlüssel an einer bekannten Stelle in der Datei steht. Jeder mit Zugriff auf das Dateisystem kann die Daten lesen. Nutze den Speicher für gewöhnliche Spielstände und halte Zugangsdaten, Tokens und andere Geheimnisse daraus fern.

Die Inhalte gehören zum Verzeichnis `{worldId}`. Jede andere Welt bekommt damit ihr eigenes Speicherkontingent und ihren eigenen Namensraum.

## Mit Binärdaten arbeiten

Dateien enthalten Bytes ohne Typinformationen. Du legst das Serialisierungsformat selbst fest.

| Daten | Format |
|------|--------|
| Kleine, strukturierte Zustandsdaten | JSON (in .NET über `System.Text.Json` verfügbar). |
| Binärdaten mit festem Format | `BinaryWriter` / `BinaryReader` oder `MemoryMarshal.AsBytes`. |
| Arrays primitiver Typen | Für die schnelle Wiederverwendung reicht `MemoryMarshal.AsBytes` allein. |

## Quelle

| Typ | Aufgabe |
|------|------|
| `FileStorageManager` | XOR-Dateiformat, Prüfung des Speicherkontingents, höchstens 1000 Dateien und 100 Zeichen pro Dateiname. |
| `FileStorageBindings` | Hostbindungen (11 Funktionen). |
| `CVRFile` | Wrapper für den Rückgabewert im Gast (`byte[] Bytes`, `int Length`). |
| `WasmScripting.FileStorage` | Shim für den Gast. |

## Siehe auch

Unter [Weltberechtigungen](world-permissions.md) findest du das Berechtigungsflag und den Schieberegler für das Speicherkontingent. [Berechtigungen](permissions.md) erklärt, warum die API nur in Welten verfügbar ist. Das [Notizblock-Beispiel zum Dateispeicher](examples/05-file-storage-notepad.md) zeigt das Zusammenspiel.
