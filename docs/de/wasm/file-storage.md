---
title: Dateispeicher
description: Dauerhafte Dateispeicherung für Weltskripte, Dateiformat auf dem Datenträger, Freigabe des Speicherkontingents und Fehler im aktuellen Spiel-Build.
tags: [wasm, storage]
source: "WasmScripting.FileStorageManager (Assembly-CSharp.dll)"
sourceHash: "e0f2cca18d79"
---

Mit dem Dateispeicher können ausschließlich Weltskripte Daten so speichern, dass sie über das Ende einer Sitzung hinaus erhalten bleiben. Pro Welt legt das Spiel die Dateien unterhalb der lokalen Anwendungsdaten in `ChilloutVR/WorldData/{worldId}/LocalStorage/` ab und maskiert jede Datei per XOR mit einem zufälligen Schlüssel von 128 Byte. Da die API Dateien über ihren Namen anspricht und das Spiel sie unter dem daraus berechneten Hashwert ablegt, verhält sich der Dateispeicher wie ein Schlüssel-Wert-Speicher. Das Speicherkontingent richtet sich nach den Weltberechtigungen und beträgt 4 MB, sofern bei der Anfrage kein höherer Wert angegeben wird.

## Voraussetzungen [#prerequisites]

Da die Funktionen von `FileStorage` nur im Welt-Linker gebunden sind, lassen sie sich ausschließlich in Weltskripten nutzen. In Props und Avataren führt jeder Aufruf zu einem wirkungslosen Stub, der einen Standardwert zurückgibt.

Solange der Benutzer die Weltberechtigung `FileStorageApiAllowed` nicht erteilt hat, löst jeder Aufruf eine `WasmAccessDeniedException` mit der Meldung "File Storage API is currently not permitted." aus (siehe [Weltberechtigungen](world-permissions.md)). Beim Schreiben darf das mit `FileStorageStorageLimit` freigegebene Speicherkontingent nicht überschritten werden.

Zum Anlegen einer Datei ist im aktuellen Spiel-Build zusätzlich `FileStorageReadRawFiles` erforderlich. Fehlt diese Berechtigung, liefert die Suche nach einem noch nicht vergebenen Dateinamen kein Ergebnis, sodass der erste Aufruf von `WriteFile` mit diesem Namen eine `ArgumentNullException` auslöst. Der [Vergleich zwischen Spiel und Editor](#differences-in-the-current-game-build) zeigt, welche Aufrufe davon betroffen sind.

## Berechtigungsanfrage [#permission-request]

Der Stub `WasmScripting.FileStorage` leitet in der aktuellen CCK-Fassung sämtliche Aufrufe direkt an `FileStorageManager` weiter. Da die Hilfsfunktionen `CanUseFileStorage` und `RequestUseFileStorage` fehlen, muss das Skript `WorldPermissions.Request` selbst aufrufen. Die Anfrage sollte auch den Lesezugriff auf Rohdateien umfassen, damit sich im aktuellen Spiel-Build neue Dateien anlegen lassen.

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

Sobald der Benutzer zugestimmt hat, lässt sich der unterbrochene Vorgang in `OnWorldPermissionsChanged` fortsetzen. Da der Benutzer den Dateispeicher freigeben und zugleich den Lesezugriff auf Rohdateien verweigern kann, prüft der Ereignishandler beide Berechtigungen.

```csharp
void OnWorldPermissionsChanged()
{
    var granted = WorldPermissions.CurrentPermissions;
    if (granted.FileStorageApiAllowed && granted.FileStorageReadRawFiles) LoadFromDisk();
}
```

## API-Umfang [#api-surface]

`FileStorageBindings`, im CCK als `WasmScripting.FileStorageBindings` enthalten, definiert im Importmodul `CVR` elf Hostfunktionen, die ausschließlich im Welt-Linker gebunden sind. Bei jedem Aufruf prüft die Funktion zunächst den Zugriff mit `(Any, Any, Any)` und ruft dann `FileStorageManager.CheckAPIAccess` auf.

| Gast-API (`WasmScripting.FileStorage`) | Hostimport | Hinweise |
| --- | --- | --- |
| `CVRFile ReadFile(string name)` | `FileStorage_fn_ReadFile_1` | Liest die gesamte Datei, wobei der Host Gastspeicher für das Ergebnis reserviert. |
| `CVRFile ReadFile(string name, int offset, int length)` | `FileStorage_fn_ReadFile_2` | Liest den angegebenen Bereich und liefert ein leeres Ergebnis, falls der Bereich über das Dateiende hinausreicht. |
| `void WriteFile(string name, Span<byte> bytes)` | `FileStorage_fn_WriteFile_1` | Ersetzt die Datei, sofern das Speicherkontingent eingehalten wird. |
| `void WriteFile(string name, Span<byte> bytes, int offset)` | `FileStorage_fn_WriteFile_2` | Ist für Schreibvorgänge an einem Offset vorgesehen, hängt die Daten im aktuellen Spiel-Build aber an das Dateiende an (siehe unten). |
| `void DeleteFile(string name)` | `FileStorage_fn_DeleteFile_1` | |
| `void RenameFile(string oldName, string newName)` | `FileStorage_fn_RenameFile_1` | Benennt die Datei innerhalb derselben Welt um und löst eine `IOException` aus, wenn der Zielname bereits vergeben ist. |
| `bool FileExists(string name)` | `FileStorage_fn_FileExists_1` | |
| `string[] GetFiles()` | `FileStorage_fn_GetFiles_1` | Liefert sämtliche Dateinamen. |
| `int GetFileSize(string name)` | `FileStorage_fn_GetFileSize_1` | Liefert im aktuellen Spiel-Build die Größe der Datei auf dem Datenträger in Byte, einschließlich des Headers. |
| `long GetTotalSize()` | `FileStorage_fn_GetTotalSize_1` | Liefert die Anzahl der von dieser Welt belegten Bytes. |
| `long GetTotalCapacity()` | `FileStorage_fn_GetTotalCapacity_1` | Liefert das derzeitige Speicherkontingent. |

Die Übergabe der Dateinamen vom Gast an den Host erfolgt UTF-8-kodiert (`WasmBindingUtils.ReadString`).

## Ablage auf dem Datenträger [#on-disk-layout]

```text
<LocalApplicationData>/ChilloutVR/WorldData/{worldId}/
  WasmPermissions.json       permission decisions (see World Permissions)
  LocalStorage/
    index.wasmdata           hash to original-name map
    {hash}.wasmdata          one committed file per entry
```

`FileStorageManager` speichert jede `.wasmdata`-Datei mit dem folgenden Aufbau.

```text
[ 1 byte      ] filename length (N), limit 100 chars
[ N bytes     ] UTF-8 filename
[ 128 bytes   ] random XOR key (one per file)
[ remaining   ] data XOR-masked with the 128-byte key (repeating)
```

Das Spiel schreibt zunächst in `{hash}.part.wasmdata`, bevor es die alte Datei `{hash}.wasmdata` löscht und die temporäre Datei an ihre Stelle verschiebt. Da das Spiel die Datei auch ersetzt, wenn der Schreibvorgang mit einer Ausnahme abbricht, kann nach einem Schreibfehler eine unvollständige Datei zurückbleiben.

Für `index.wasmdata` gelten wie für jede andere `.wasmdata`-Datei das Speicherkontingent und die Obergrenze von 1000 Dateien. Im aktuellen Spiel-Build liefert die Indexsuche nie eine Datei, weil sie selbst bei einem passenden Eintrag endet, ohne die Datei zurückzugeben. Das Spiel durchsucht deshalb den Ordner. Findet es dort die Datei, schreibt es einen weiteren Eintrag von (32 + Namenslänge) × 2 + 2 Byte an die Stelle im Index, an der die Suche aufgehört hat. Bei einem kleinen Index liegt diese Stelle am Dateiende, sodass der Index wächst. Ist der Index größer als der Lesepuffer oder ist die Suche zuvor schon auf einen passenden Eintrag gestoßen, kann der neue Eintrag stattdessen vorhandene Bytes überschreiben. In beiden Fällen ist der Index als Verzeichnis der gespeicherten Dateien unzuverlässig, seine volle Größe wird aber auf das Speicherkontingent angerechnet.

## Dateinamen [#addressing]

Die API erhält logische Dateinamen wie `"player_stats.bin"` oder `"session/last-run.json"`. Da auf dem Datenträger stets ein einzelner Hashwert als Dateiname dient, erzeugt ein Schrägstrich im übergebenen Namen keinen Unterordner. Alle Namen liegen damit in einem flachen Namensraum, in dem sich die Gruppierung nur im Namen selbst abbilden lässt.

## Speicherkontingent [#quota]

Eine Berechtigungsanfrage sieht standardmäßig 4 MB vor (`FileStorageStorageLimit = 4194304` in `WorldPermissions` und im CCK-Stub). Solange die Welt noch kein Kontingent aus einer Berechtigungsanfrage übernommen hat, beträgt es 0. Der Benutzer kann es schon bei der ersten Berechtigungsabfrage oder später in der CVR-Oberfläche ändern, wo 46 Stufen von 1 KB bis 16 GB zur Wahl stehen.

Wenn `sum(file sizes) + bufferSize` beim Schreiben den Wert `_maxSizeLimit` überschreiten würde, weist `FileStorageManager.CheckCanWrite` den Aufruf nach Prüfung des Ordnerinhalts mit einer Ausnahme ab. Auch das Anlegen einer weiteren `.wasmdata`-Datei löst eine Ausnahme aus, sobald 1000 solcher Dateien vorhanden sind (Obergrenze `MaxFileLimit = 1000`). Das aktuelle Speicherkontingent liefert `GetTotalCapacity()`, den belegten Speicherplatz einschließlich der Header und des Index liefert `GetTotalSize()`.

## Rohdateien [#raw-files]

Mit der zusätzlichen Berechtigung `FileStorageReadRawFiles` lassen sich in der Welt auch Dateien lesen, die der Benutzer selbst im Ordner abgelegt hat und die nicht von diesem Skript stammen. Solche Rohdateien fallen nicht unter das Speicherkontingent. Die Berechtigung ist für große Inhaltspakete vorgesehen, die der Benutzer eigens dort ablegt und die das Skript nur lesen soll. Für Schreibvorgänge gilt das Speicherkontingent weiterhin.

Im aktuellen Spiel-Build listet `GetFiles` unabhängig von der Berechtigung sämtliche Dateien in `LocalStorage/` ohne die Endung `.wasmdata` auf. Lesbar sind sie über ihren Namen aber nur mit erteilter Berechtigung. Diese Dateien gelten als `IsUserFile`, werden nicht per XOR maskiert und zählen nicht zum Speicherkontingent. Aufrufe von `DeleteFile` und `RenameFile` löschen beziehungsweise verschieben dabei die Originaldatei des Benutzers.

## Vergleich zwischen Spiel und Editor [#differences-in-the-current-game-build]

Der `FileStorageManager` im Spiel (public-scripting vom 8. Dezember 2026, Build 27217775, stabile Version 2026.4.0 mit Skripting) stammt weiterhin aus einer älteren Fassung als der in CCK 4.0.3-Preview.2-WASM. Weil der Testmodus im Editor die Fassung aus dem CCK verwendet, kann ein Skript beim Speichern im Play Mode funktionieren und im Spiel dennoch scheitern. Für die Skripterstellung ist deshalb die Spalte zum Spiel-Build maßgeblich.

| Aufruf | Aktueller Spiel-Build | CCK 4.0.3-Preview.2-WASM im Editor |
| --- | --- | --- |
| `WriteFile(name, bytes)` oder `RenameFile` mit freiem Zielnamen | Löst eine `ArgumentNullException` aus, sofern `FileStorageReadRawFiles` fehlt | Legt eine Datei mit dem Zielnamen an |
| `WriteFile(name, bytes, offset)` mit freiem Dateinamen | Löst mit und ohne Berechtigung für Rohdateien eine Ausnahme aus (`ArgumentNullException` oder `FileNotFoundException`) | Legt eine neue Datei an |
| `ReadFile(name)` oder `GetFileSize(name)` bei fehlender Datei | Löst eine Ausnahme aus (ohne Rohdateizugriff `ArgumentNullException`, mit Rohdateizugriff `FileNotFoundException`) | Liefert eine leere Datei beziehungsweise `0` |
| `DeleteFile(name)` bei fehlender Datei | Löst eine `ArgumentNullException` aus, sofern die Berechtigung für Rohdateien fehlt | Bleibt ohne Wirkung |
| `WriteFile(name, bytes, offset)` bei `offset` größer als 0 | Belässt den bisherigen Dateiinhalt vollständig und hängt `bytes` unabhängig vom angegebenen Offset an | Kopiert die ersten `offset` Byte, füllt bei Bedarf über das Dateiende hinaus mit Nullen auf, schreibt dann `bytes` und übernimmt anschließend den übrigen bisherigen Inhalt |
| `ReadFile(name, offset, 0)` bei `offset` größer als 0 | Liefert eine leere Datei | Liest den Inhalt ab `offset` bis zum Dateiende |
| `GetFileSize(name)` | Dateigröße auf dem Datenträger samt Header, der 129 Byte zuzüglich des Dateinamens umfasst | Ausschließlich die Länge der Nutzdaten |
| `GetFiles()` | Erfasst auch sämtliche Dateien ohne die Endung `.wasmdata`, unabhängig von der Berechtigung für Rohdateien | Erfasst Benutzerdateien nur bei erteilter Berechtigung für Rohdateien |
| `GetTotalSize()` vor dem ersten Anlegen von `LocalStorage/` durch einen anderen Aufruf | Löst bei fehlendem Ordner eine `DirectoryNotFoundException` aus | Liefert `0` |
| `DeleteFile` oder `RenameFile` bei einer Rohdatei des Benutzers | Löscht beziehungsweise verschiebt die Datei | Bricht mit einer `UnauthorizedAccessException` ab |
| Negative Werte für `offset` oder `length` | Keine Prüfung auf negative Werte | Löst bei negativen Werten eine `ArgumentOutOfRangeException` aus |
| Dateinamen mit Nicht-ASCII-Zeichen | Die Dateien werden gespeichert, lassen sich aber nicht wiederfinden, weil die Suche die im Header gespeicherte Zeichenanzahl mit der Anzahl der UTF-8-Bytes vergleicht | Namen lassen sich beim Speichern und Suchen verwenden |
| `index.wasmdata` | Über den Index lässt sich keine Datei finden. Aufrufe, die eine vorhandene Datei finden, schreiben jedoch in den Index, sodass er wachsen kann oder vorhandene Einträge überschrieben werden können | Der Index wird nicht verwendet |

Bis ein Spiel-Build die neuere Implementierung übernimmt, sollte das Skript `FileStorageReadRawFiles` zusammen mit `FileStorageApiAllowed` anfordern und Dateinamen auf ASCII-Zeichen beschränken. Der Aufruf von `FileExists` prüft, ob die Datei vorhanden ist, bevor `ReadFile`, `GetFileSize` oder `DeleteFile` ausgeführt werden. Ein Aufruf von `FileExists` legt zugleich den Ordner an, den `GetTotalSize` voraussetzt. Vor dem Anlegen einer Datei sind beide Berechtigungen zu prüfen. Für Änderungen am Dateiinhalt wird die Datei mit `WriteFile(name, bytes)` vollständig neu geschrieben. Sollen Daten angehängt werden, wird die Datei zunächst mit `WriteFile(name, bytes)` angelegt. Erst wenn sie vorhanden ist, lassen sich mit `WriteFile(name, bytes, GetFileSize(name))` Daten anhängen, da der Spiel-Build bei jedem Offset größer als 0 am Dateiende weiterschreibt.

## Atomarität [#atomicity]

Bei vollständigen Schreibvorgängen verwendet das Spiel eine temporäre Datei. Der aktuelle Spiel-Build löscht die alte Datei, bevor er die temporäre Datei an ihre Stelle verschiebt, und führt diesen Schritt auch nach einem Schreibfehler aus. Wenn der Verlust eines Spielstands problematisch wäre, empfiehlt sich eine zweite Kopie oder ein Versionsbyte in den Daten. Auch Schreibvorgänge, die nur einen Teil der Datei betreffen, sind nicht atomar.

## Sicherheit [#security]

Die XOR-Maskierung verschleiert den Dateiinhalt lediglich und bietet keinen kryptografischen Schutz. Da der Schlüssel an einer bekannten Stelle in der Datei steht, lässt sich der Inhalt mit Zugriff auf das Dateisystem lesen. Der Dateispeicher eignet sich für gewöhnliche Spielstände. Zugangsdaten, Tokens und andere Geheimnisse gehören dort nicht hinein.

Die gespeicherten Inhalte sind dem Verzeichnis `{worldId}` zugeordnet, sodass jede Welt ein eigenes Speicherkontingent und einen eigenen Namensraum hat.

## Serialisierung von Binärdaten [#working-with-binary-data]

Da die Dateien lediglich eine Folge von Bytes ohne Typinformationen enthalten, legt das Skript das Serialisierungsformat fest.

| Daten | Format |
|------|--------|
| Kleine strukturierte Zustandsdaten | JSON über `System.Text.Json` in .NET |
| Binärdaten mit festem Format | `BinaryWriter` und `BinaryReader` oder `MemoryMarshal.AsBytes` |
| Arrays mit Elementen primitiver Typen | Für eine schnelle Wiederverwendung genügt `MemoryMarshal.AsBytes`. |

## Referenztypen [#source]

| Typ | Aufgabe |
|------|------|
| `FileStorageManager` | XOR-Dateiformat auf dem Datenträger und Prüfung der Obergrenzen für Speicherplatz, Anzahl der Dateien (1000) und Länge der Dateinamen (100 Zeichen) |
| `FileStorageBindings` | Hostbindungen für elf Funktionen |
| `CVRFile` | Kapselt die Rückgabedaten für den Gast (`byte[] Bytes`, `int Length`). |
| `WasmScripting.FileStorage` | Schnittstelle, über die der Gast seine Aufrufe weiterleitet |

## Verwandte Themen [#related]

Die Seite [Weltberechtigungen](world-permissions.md) beschreibt die Berechtigung für den Dateispeicher und den Schieberegler für das Speicherkontingent. Warum die API ausschließlich in Welten verfügbar ist, erläutert die Seite [Berechtigungen](permissions.md). Das [Notizblock-Beispiel zum Dateispeicher](examples/05-file-storage-notepad.md) zeigt, wie diese Funktionen zusammenspielen.
