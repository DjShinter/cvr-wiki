---
title: "Speicher"
description: "Die globale Variable Storage stellt je Inhalt einen öffentlichen JSON-Speicher und einen verschlüsselten privaten Speicher auf dem Rechner des lokalen Spielers bereit. Der öffentliche Speicher anderer Inhalte lässt sich auslesen."
tags: [lua, api, persistence]
source: "ABI_RC.Scripting.Persistence.PersistenceCollection (Assembly-CSharp.dll)"
sourceHash: "563efb600b54"
---

Mit `Storage` bleiben Skriptdaten über mehrere Sitzungen hinweg erhalten. `Storage.Public` und `Storage.Private` speichern Schlüssel-Wert-Paare für den jeweiligen Avatar, das jeweilige Prop oder die jeweilige Welt auf dem Rechner des lokalen Spielers. Nur der Besitzer des Inhalts hat Schreibzugriff. Da das Spiel Änderungen selbst auf die Festplatte schreibt, gibt es keine Methode `Save()`.

## Lokale Speicherdateien [#how-storage-works]

Jeder Client verwaltet seine eigenen Dateien. Da ein Speicherbereich dem lokalen Benutzer und einer bestimmten Asset-ID zugeordnet ist, hat jeder Spieler eine eigene Kopie der Daten. Ein Skript auf dem Avatar eines anderen Spielers liest daher die Datei, die für diesen Avatar beim lokalen Spieler gespeichert ist, und greift dabei nicht auf die Datei des Avatarträgers zu.

Im Verzeichnis für dauerhafte Spieldaten liegen die Dateien unter `Persistence/<your user id>/<Avatars|Props|Worlds>/<asset id>/`. Der öffentliche Speicher wird in `public.json` abgelegt, der private in `private.dat`.

| Inhaltstyp | Maximale Größe je Speicherbereich |
| --- | --- |
| Avatar | 100 KiB (102400 Byte) |
| Prop | 100 KiB (102400 Byte) |
| Welt | 4 MiB (4194304 Byte) |

Nur die eigentlichen Daten werden auf die Obergrenze angerechnet. Der Dateikopf und der zusätzliche Speicherbedarf durch die Verschlüsselung zählen dabei nicht mit.

### Speichervorgang [#saving]

Bis das Spiel die Änderungen auf die Festplatte schreibt, bleiben sie im Arbeitsspeicher. Das Spiel prüft alle 5 Sekunden auf ausstehende Änderungen und schreibt einen geänderten Speicherbereich höchstens einmal alle 30 Sekunden. Es speichert außerdem beim Beenden des letzten Skripts, das den Speicherbereich nutzt, sowie beim Schließen des Spiels.

### Zugriffsregeln [#who-can-do-what]

| Zugriff | Voraussetzung |
| --- | --- |
| `Get*`, `HasValue`, `CurrentSize`, `IsEncrypted` | Immer zulässig. |
| `Set*`, `Clear()` | Das Skript hat einen lokalen Besitzerkontext. Das gilt für jedes Weltskript und für Skripte auf Avataren oder Props des lokalen Spielers. |
| `Storage.Private` | Wie beim Schreibzugriff muss der Besitzerkontext lokal sein. Der Lesezugriff aus einem Avatar oder Prop eines anderen Spielers löst daher eine Ausnahme aus. |
| `HasData`, `Path`, `SizeAllowed`, `GetPublicStorage` | Speicherobjekt und Skript gehören zum selben Inhalt. |

## Globale Variable Storage [#storage-global]

| API-Element | Beschreibung |
| --- | --- |
| `Storage.Public` | Der [öffentliche Speicher](#public-bin). |
| `Storage.Private` | Der [private Speicher](#private-bin). |
| `Storage.GetPublicStorage(contentType, assetGuid)` | Liefert den [schreibgeschützten öffentlichen Speicher](#read-only-public-bin) eines anderen Inhalts. |

## Eigenschaften und Methoden der Speicherbereiche [#bin-members]

Für beide Speicherbereiche gelten dieselben Eigenschaften und Methoden.

### Eigenschaften [#properties]

| Name | Typ | Beschreibung |
| --- | --- | --- |
| `HasData` | `bool` | Gibt an, ob eine Speicherdatei gefunden und geladen wurde. |
| `SizeAllowed` | `int` | Zulässige Größe des Speicherbereichs in Byte gemäß der Tabelle oben. |
| `CurrentSize` | `int` | Anzahl der derzeit belegten Bytes. |
| `Path` | `string` | Vollständiger Dateipfad. |
| `IsEncrypted` | `bool` | Der Wert lautet `true` für den privaten und `false` für den öffentlichen Speicher. |

### Methoden [#methods]

| Name | Beschreibung |
| --- | --- |
| `GetBoolean(string key) : bool?` | Liest den Eintrag als booleschen Wert und liefert bei fehlendem Schlüssel `nil`. |
| `GetNumber(string key) : number?` | Liest den Eintrag als Zahl und liefert bei fehlendem Schlüssel `nil`. |
| `GetString(string key) : string?` | Liest den Eintrag als Zeichenkette und liefert bei fehlendem Schlüssel `nil`. |
| `GetTable(string key) : table?` | Liest den Eintrag als Tabelle und liefert bei fehlendem Schlüssel `nil`. |
| `HasValue(string key) : bool` | Prüft, ob der Schlüssel vorhanden ist. |
| `SetBoolean(string key, bool? value) : void` | Speichert einen booleschen Wert oder entfernt bei Übergabe von `nil` den Schlüssel. |
| `SetNumber(string key, number? value) : void` | Speichert eine Zahl oder entfernt bei Übergabe von `nil` den Schlüssel. |
| `SetString(string key, string? value) : void` | Speichert eine Zeichenkette oder entfernt bei Übergabe von `nil` den Schlüssel. |
| `SetTable(string key, table? value) : void` | Speichert eine Tabelle oder entfernt bei Übergabe von `nil` den Schlüssel. |
| `Clear() : void` | Löscht sämtliche Schlüssel aus dem Speicherbereich. |

:::caution
`SetTable` lässt auch in verschachtelten Tabellen nur `nil`, Zahlen, boolesche Werte, Zeichenketten und Tabellen zu. Funktionen, Coroutines und Userdata werden ohne Meldung ausgelassen.
:::

## Öffentlicher Speicher [#public-bin]

Die Daten in `Storage.Public` werden als JSON im Klartext gespeichert. Der Speicher eignet sich daher für Einstellungen, die der Benutzer von Hand bearbeiten können soll, und für Daten, die andere Inhalte auslesen sollen.

## Privater Speicher [#private-bin]

Die Daten in `Storage.Private` werden verschlüsselt im Binärformat gespeichert. Der Speicher ist für Punktestände, Spielfortschritte und andere Zustandsdaten vorgesehen, die sich nicht ohne Weiteres bearbeiten lassen sollen. Da die Datei auf dem Rechner des Benutzers liegt, ist sie nicht vor Manipulation geschützt (siehe [Sicherheit](../security#persistence)).

## Schreibgeschützter öffentlicher Speicher [#read-only-public-bin]

`Storage.GetPublicStorage(contentType, assetGuid)` öffnet den öffentlichen Speicher eines anderen Assets schreibgeschützt. Der zurückgegebene Speicherbereich bietet lediglich `HasData`, `HasValue` und die Methoden `Get*`. Fehlt die Datei, liefert `HasData` den Wert `false`, während eine ungültige GUID-Zeichenkette einen Fehler auslöst.

Für `contentType` wird ein Wert vom Typ `CVR.CVRContentType` benötigt. Deshalb wird zuerst das Modul `CVR` geladen.

```lua
CVR = require("CVR")

local bin = Storage.GetPublicStorage(CVR.CVRContentType.Spawnable, "f566d0c9-155a-4280-9eb6-7792f66b5597")
if bin.HasData then
    print(bin.GetNumber("num"))
end
```

Zulässig sind die Werte `CVR.CVRContentType.Avatar`, `CVR.CVRContentType.Spawnable` und `CVR.CVRContentType.World`.

Das [Beispiel zur dauerhaften Speicherung](../examples/persistence) zeigt ein vollständiges Skript.
