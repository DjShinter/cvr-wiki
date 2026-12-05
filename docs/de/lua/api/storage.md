---
title: "Speicher"
description: "Storage stellt pro Inhalt einen öffentlichen JSON-Speicher und einen verschlüsselten privaten Speicher auf dem Rechner des lokalen Spielers bereit. Die öffentlichen Speicher anderer Inhalte sind lesbar."
tags: [lua, api, persistence]
source: "ABI_RC.Scripting.Persistence.PersistenceCollection (Assembly-CSharp.dll)"
sourceHash: "563efb600b54"
---

Mit `Storage` kann dein Skript Daten über mehrere Sitzungen hinweg behalten. `Storage.Public` und `Storage.Private` speichern Schlüssel-Wert-Paare auf dem Rechner des lokalen Spielers, jeweils für einen Avatar, ein Prop oder eine Welt. Schreibzugriff hat nur der Besitzer des Inhalts. Das Spiel schreibt Änderungen selbstständig auf die Festplatte. Eine Methode `Save()` gibt es nicht.

## So funktioniert der Speicher

Jeder Client verwaltet seine eigenen Dateien. Ein Speicherbereich ist einem lokalen Benutzer und einer Asset-ID zugeordnet. Dadurch hat jeder Spieler seine eigene Kopie deiner Daten. Denk bei Avataren daran, dass ein Skript auf einem fremden Avatar die Datei liest, die der lokale Spieler für diesen Avatar hat. Die Datei des Spielers, der den Avatar trägt, ist davon unabhängig.

Die Dateien liegen im Verzeichnis für dauerhafte Spieldaten unter `Persistence/<your user id>/<Avatars|Props|Worlds>/<asset id>/`. Der öffentliche Speicher liegt in `public.json`, der private in `private.dat`.

| Inhalt | Größenlimit pro Speicherbereich |
| --- | --- |
| Avatar | 100 KiB (102400 Byte) |
| Prop | 100 KiB (102400 Byte) |
| Welt | 4 MiB (4194304 Byte) |

Für das Limit zählen nur deine Daten. Dateikopf und zusätzlicher Platzbedarf durch die Verschlüsselung bleiben außen vor.

### Speichern

Änderungen bleiben im Arbeitsspeicher, bis das Spiel sie auf die Festplatte schreibt. Es prüft alle 5 Sekunden, ob Änderungen anstehen, und schreibt pro Speicherbereich höchstens einmal in 30 Sekunden. Es speichert auch, wenn das letzte Skript, das den Speicherbereich nutzt, beendet wird oder wenn du das Spiel schließt.

### Zugriffsregeln

| Vorgang | Erlaubt, wenn |
| --- | --- |
| `Get*`, `HasValue`, `CurrentSize`, `IsEncrypted` | Immer. |
| `Set*`, `Clear()` | Der Besitzerkontext des Skripts ist lokal (jedes Weltskript, dein eigener Avatar oder dein eigenes Prop). |
| `Storage.Private` | Es gilt dieselbe Regel wie beim Schreiben. Beim Lesen des privaten Speichers aus einem fremden Avatar oder Prop löst das Spiel daher eine Ausnahme aus. |
| `HasData`, `Path`, `SizeAllowed`, `GetPublicStorage` | Das Speicherobjekt gehört zum selben Inhalt wie das Skript. |

## Globale Variable Storage

| Member | Beschreibung |
| --- | --- |
| `Storage.Public` | Der [öffentliche Speicher](#public-bin). |
| `Storage.Private` | Der [private Speicher](#private-bin). |
| `Storage.GetPublicStorage(contentType, assetGuid)` | Der [schreibgeschützte öffentliche Speicher](#read-only-public-bin) eines anderen Inhalts. |

## Member der Speicherbereiche [#bin-members]

Beide Speicherbereiche haben dieselben Member.

### Eigenschaften

| Name | Typ | Beschreibung |
| --- | --- | --- |
| `HasData` | `bool` | Gibt an, ob eine Datei gefunden und geladen wurde. |
| `SizeAllowed` | `int` | Maximale Größe dieses Speicherbereichs in Byte (siehe Tabelle oben). |
| `CurrentSize` | `int` | Aktuell belegte Größe in Byte. |
| `Path` | `string` | Vollständiger Pfad zur Datei. |
| `IsEncrypted` | `bool` | `true` beim privaten Speicher, `false` beim öffentlichen Speicher. |

### Methoden

| Name | Beschreibung |
| --- | --- |
| `GetBoolean(string key) : bool?` | Der Wert als Wahrheitswert oder `nil`, wenn er fehlt. |
| `GetNumber(string key) : number?` | Der Wert als Zahl oder `nil`, wenn er fehlt. |
| `GetString(string key) : string?` | Der Wert als Zeichenkette oder `nil`, wenn er fehlt. |
| `GetTable(string key) : table?` | Der Wert als Tabelle oder `nil`, wenn er fehlt. |
| `HasValue(string key) : bool` | Gibt an, ob der Schlüssel vorhanden ist. |
| `SetBoolean(string key, bool? value) : void` | Setzt einen Wahrheitswert. Übergib `nil`, um den Schlüssel zu entfernen. |
| `SetNumber(string key, number? value) : void` | Setzt eine Zahl. Übergib `nil`, um den Schlüssel zu entfernen. |
| `SetString(string key, string? value) : void` | Setzt eine Zeichenkette. Übergib `nil`, um den Schlüssel zu entfernen. |
| `SetTable(string key, table? value) : void` | Setzt eine Tabelle. Übergib `nil`, um den Schlüssel zu entfernen. |
| `Clear() : void` | Entfernt alle Schlüssel. |

:::caution
`SetTable` übernimmt nur `nil`, Zahlen, Wahrheitswerte, Zeichenketten und Tabellen. Das gilt auch für verschachtelte Tabellen. Funktionen, Coroutines und Userdata werden ohne Meldung verworfen.
:::

## Öffentlicher Speicher [#public-bin]

`Storage.Public` speichert Daten als JSON im Klartext. Nutze ihn für Einstellungen, die der Benutzer von Hand ändern können soll, und für Daten, die andere Inhalte lesen sollen.

## Privater Speicher [#private-bin]

`Storage.Private` speichert die Daten verschlüsselt in einem Binärformat. Er eignet sich für Daten wie Punktestände und Fortschritte, die der Benutzer nur mit zusätzlichem Aufwand ändern können soll. Die Datei liegt auf seinem Rechner und kann daher manipuliert werden (siehe [Sicherheit](../security#persistence)).

## Schreibgeschützter öffentlicher Speicher [#read-only-public-bin]

`Storage.GetPublicStorage(contentType, assetGuid)` öffnet den öffentlichen Speicher eines anderen Assets zum Lesen. Der zurückgegebene Speicherbereich bietet nur `HasData`, `HasValue` und die `Get*`-Methoden. Fehlt die Datei, ist `HasData` gleich `false`. Eine ungültige GUID-Zeichenkette löst einen Fehler aus.

Da `contentType` ein Wert vom Typ `CVR.CVRContentType` ist, lade zuerst das Modul `CVR`.

```lua
CVR = require("CVR")

local bin = Storage.GetPublicStorage(CVR.CVRContentType.Spawnable, "f566d0c9-155a-4280-9eb6-7792f66b5597")
if bin.HasData then
    print(bin.GetNumber("num"))
end
```

Die möglichen Werte sind `CVR.CVRContentType.Avatar`, `CVR.CVRContentType.Spawnable` und `CVR.CVRContentType.World`.

Ein vollständiges Skript findest du im [Beispiel zum dauerhaften Speichern](../examples/persistence).
