---
title: "Speicher"
description: "Die globale Variable Storage stellt pro Inhalt einen öffentlichen JSON-Speicher und einen verschlüsselten privaten Speicher auf dem Rechner des lokalen Spielers bereit. Der öffentliche Speicher anderer Inhalte lässt sich schreibgeschützt öffnen."
tags: [lua, api, persistence]
source: "ABI_RC.Scripting.Persistence.PersistenceCollection (Assembly-CSharp.dll)"
sourceHash: "3bd1ad1763e7"
---

Mit `Storage` lassen sich beispielsweise Einstellungen, ein Höchstpunktestand oder der Fortschritt in einer Welt über mehrere Sitzungen hinweg speichern. `Storage.Public` und `Storage.Private` sind Schlüssel-Wert-Speicher für den jeweiligen Avatar, das jeweilige Prop oder die jeweilige Welt auf dem Rechner des lokalen Spielers. Nur der Besitzer des Inhalts hat Schreibzugriff. Da das Spiel Änderungen automatisch auf die Festplatte schreibt, gibt es keinen Aufruf `Save()`.

## Funktionsweise des Speichers [#how-storage-works]

Die Dateien liegen jeweils auf dem Rechner des Spielers und werden nicht über das Netzwerk ausgetauscht. Ein Speicherbereich ist dem lokalen Benutzer und einer Asset-ID zugeordnet, sodass bei jedem Spieler eine eigene Kopie der Daten vorliegt. Das ist bei Avataren und Props zu berücksichtigen, deren Ausführungsbeschränkung deaktiviert ist. Ein Skript auf dem Avatar eines anderen Spielers liest die Datei des lokalen Spielers für diesen Avatar und greift dabei nicht auf die Datei des Avatarträgers zu.

Die Dateien liegen im Datenordner des Spiels, unter Windows `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\`, im Unterordner `Persistence\<your user id>\<Avatars|Props|Worlds>\<asset id>\`. Der öffentliche Speicher liegt in `public.json`, der private in `private.dat`. In einem Skript lässt sich der vollständige Pfad mit `Storage.Public.Path` abrufen.

| Inhaltstyp | Maximale Größe je Speicherbereich |
| --- | --- |
| Avatar | 100 KiB (102400 Byte) |
| Prop | 100 KiB (102400 Byte) |
| Welt | 4 MiB (4194304 Byte) |

Auf die Obergrenze werden nur die eigentlichen Daten angerechnet. Dateiköpfe und zusätzlicher Speicherbedarf durch die Verschlüsselung bleiben unberücksichtigt.

### Speichervorgang [#saving]

Änderungen bleiben im Arbeitsspeicher, bis das Spiel sie auf die Festplatte schreibt. Es prüft alle 5 Sekunden auf Änderungen und schreibt einen geänderten Speicherbereich höchstens einmal alle 30 Sekunden. Das Spiel speichert auch, wenn das letzte Skript, das einen Speicherbereich nutzt, wegfällt (wenn das Prop gelöscht oder der Avatar beziehungsweise die Welt entladen wird) und wenn das Spiel beendet wird. Bei einem Absturz gehen die Änderungen seit dem letzten Schreibvorgang verloren.

### Zugriffsregeln [#who-can-do-what]

| Zugriff | Voraussetzung |
| --- | --- |
| `Get*`, `HasValue`, `HasData`, `CurrentSize`, `SizeAllowed`, `Path`, `IsEncrypted` auf `Storage.Public` | Immer zulässig. |
| `Set*` und `Clear()` auf beiden Speicherbereichen | Der lokale Spieler ist Besitzer des Inhalts. Das gilt für jedes Weltskript sowie den eigenen Avatar und die eigenen Props. |
| Alle Zugriffe auf `Storage.Private`, auch Lesezugriffe | Dieselbe Voraussetzung gilt: nur für den Besitzer. Bei Avataren oder Props anderer Spieler löst selbst das Lesen von `Storage.Private` einen Fehler aus. |
| `Storage.GetPublicStorage(...)` | Immer zulässig. |

Bei aktivierter Ausführungsbeschränkung führt nur der Besitzer ein Avatar- oder Prop-Skript aus. Die Zugriffsregeln wirken sich daher erst aus, wenn die Ausführungsbeschränkung deaktiviert wird. Die Einstellung ist unter [Kontext und Berechtigungen](./context-and-permissions) beschrieben.

## Globale Variable Storage [#storage-global]

| API-Element | Beschreibung |
| --- | --- |
| `Storage.Public` | Der [öffentliche Speicher](#public-bin). |
| `Storage.Private` | Der [private Speicher](#private-bin). |
| `Storage.GetPublicStorage(contentType, assetGuid)` | Ein [schreibgeschützter öffentlicher Speicher](#read-only-public-bin) eines anderen Inhalts. |

## API-Elemente der Speicherbereiche [#bin-members]

Beide Speicherbereiche verfügen über dieselben API-Elemente.

### Eigenschaften [#properties]

| Name | Typ | Beschreibung |
| --- | --- | --- |
| `HasData` | `bool` | Gibt an, ob eine Datei gefunden und geladen wurde. |
| `SizeAllowed` | `int` | Zulässige Größe des Speicherbereichs in Byte (siehe Tabelle oben). |
| `CurrentSize` | `int` | Größe der Daten beim letzten Speichervorgang. Beim öffentlichen Speicher wird der Wert auch beim Laden der Datei gesetzt. Beim privaten Speicher beträgt er bis zum ersten Speichervorgang `0`. Aufrufe von `Set*` ändern den Wert nicht. |
| `Path` | `string` | Vollständiger Dateipfad. |
| `IsEncrypted` | `bool` | `true` für den privaten Speicher, `false` für den öffentlichen Speicher. |

### Methoden [#methods]

| Name | Beschreibung |
| --- | --- |
| `GetBoolean(string key) : bool?` | Wert als boolescher Wert oder `nil`, falls der Eintrag fehlt. |
| `GetNumber(string key) : number?` | Wert als Zahl oder `nil`, falls der Eintrag fehlt. |
| `GetString(string key) : string?` | Wert als Zeichenkette oder `nil`, falls der Eintrag fehlt. |
| `GetTable(string key) : table?` | Wert als Tabelle oder `nil`, falls der Eintrag fehlt. |
| `HasValue(string key) : bool` | Gibt an, ob der Schlüssel vorhanden ist. |
| `SetBoolean(string key, bool? value) : void` | Setzt einen booleschen Wert oder entfernt den Schlüssel bei Übergabe von `nil`. |
| `SetNumber(string key, number? value) : void` | Setzt eine Zahl oder entfernt den Schlüssel bei Übergabe von `nil`. |
| `SetString(string key, string? value) : void` | Setzt eine Zeichenkette oder entfernt den Schlüssel bei Übergabe von `nil`. |
| `SetTable(string key, table? value) : void` | Speichert eine Kopie der Tabelle oder entfernt den Schlüssel bei Übergabe von `nil`. |
| `Clear() : void` | Entfernt sämtliche Schlüssel. |

:::caution
`SetTable` entfernt ohne Meldung alle Werte aus der Tabelle und aus verschachtelten Tabellen mit Ausnahme von `nil`, Zahlen, booleschen Werten, Zeichenketten und Tabellen. Funktionen, Coroutines und Userdata wie Vektoren oder GameObjects werden nicht gespeichert. Daher werden `x`, `y` und `z` als Zahlen anstelle eines `Vector3` gespeichert.

Enthält eine Tabelle am Index `1` einen Eintrag, übernimmt `SetTable` nur den Listenteil (`[1]`, `[2]` und so weiter bis zur ersten Lücke) und verwirft alle anderen Schlüssel dieser Tabelle, einschließlich benannter Schlüssel. Dasselbe gilt für verschachtelte Tabellen. Listen und benannte Felder sollten in getrennten Tabellen stehen, beispielsweise `{ items = {1, 2, 3}, count = 3 }`.
:::

Da `SetTable` eine Kopie speichert, wirken sich spätere Änderungen an der Tabelle nicht auf den gespeicherten Inhalt aus. Nach einer Änderung ist `SetTable` erneut aufzurufen.

## Öffentlicher Speicher [#public-bin]

`Storage.Public` wird als JSON im Klartext gespeichert. Dieser Speicher eignet sich für Einstellungen, die der Benutzer von Hand bearbeiten können soll, und für Daten, die andere Inhalte auslesen sollen.

## Privater Speicher [#private-bin]

`Storage.Private` wird verschlüsselt im Binärformat gespeichert. Dieser Speicher ist für Zustandsdaten wie Punktestände oder Spielfortschritte vorgesehen, die der Benutzer nicht ohne Weiteres bearbeiten können soll. Da die Datei dennoch auf dem Rechner des Benutzers liegt, ist sie nicht vor Manipulation geschützt (siehe [Sicherheit](../security#persistence)).

## Schreibgeschützter öffentlicher Speicher [#read-only-public-bin]

`Storage.GetPublicStorage(contentType, assetGuid)` öffnet den öffentlichen Speicher eines anderen Assets zum Lesen. So kann etwa ein Prop die Einstellungen auslesen, die eine Welt für denselben Spieler gespeichert hat. Der zurückgegebene Speicherbereich bietet lediglich `HasData`, `HasValue` und die Methoden `Get*`. Falls die Datei nicht existiert, lautet der Wert von `HasData` gleich `false`. Eine Zeichenkette ohne gültige GUID löst einen Fehler aus und beendet das Skript. Benutzereingaben sollten daher vor der Übergabe geprüft werden.

Da `contentType` einen Wert vom Typ `CVR.CVRContentType` erwartet, wird zunächst das Modul `CVR` geladen.

```lua
CVR = require("CVR")

local bin = Storage.GetPublicStorage(CVR.CVRContentType.Spawnable, "f566d0c9-155a-4280-9eb6-7792f66b5597")
if bin.HasData then
    print(bin.GetNumber("num"))
end
```

Die möglichen Werte sind `CVR.CVRContentType.Avatar`, `CVR.CVRContentType.Spawnable` und `CVR.CVRContentType.World`.

## Speicherfehler [#when-saving-goes-wrong]

Das Spiel löst bei Speicherproblemen keinen Fehler im Skript aus, sondern schreibt einen Eintrag in `Player.log`. Überschreitet ein Speicherbereich beim Speicherversuch die zulässige Größe, wird der Schreibvorgang übersprungen. Die Datei auf der Festplatte behält ihren bisherigen Inhalt und im Log erscheint eine Zeile, die mit `Failed to save the persistence file` beginnt. Da sich `CurrentSize` nur beim Speichern des Speicherbereichs ändert, berücksichtigt der Wert die seitdem vorgenommenen Änderungen noch nicht und bleibt nach einem fehlgeschlagenen Speichervorgang auf der letzten erfolgreich gespeicherten Größe. Das Spiel unternimmt erst bei einer weiteren Änderung des Speicherbereichs einen neuen Versuch. Wachsende Listen sollten daher im Skript begrenzt werden, etwa durch eine maximale Anzahl von Einträgen.

Kann eine Datei beim Laden des Inhalts nicht gelesen werden, beginnt das Spiel mit einem leeren Speicherbereich, legt die beschädigte Datei mit dem Dateinamenszusatz `.broken.load` daneben ab und protokolliert `Failed to load the persistence file ... The file has been Reset...`. Das Skript erhält für `HasData` den Wert `false`, wie bei der ersten Ausführung.

## Test [#testing]

Um die erste Ausführung erneut zu testen, wird der Ordner des Assets unter `Persistence` gelöscht, während der Inhalt nicht geladen ist, etwa bei geschlossenem Spiel. Andernfalls speichert das Spiel ausstehende Änderungen beim Entladen des Inhalts wieder in der Datei. Welche Daten das Skript gespeichert hat, lässt sich am schnellsten prüfen, indem `public.json` in einem Texteditor geöffnet wird.

Ein vollständiges Skript zeigt das [Beispiel zur dauerhaften Speicherung](../examples/persistence).
