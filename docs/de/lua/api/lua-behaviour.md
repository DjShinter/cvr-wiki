---
title: "Lua Behaviour"
description: "Eigenschaften und Methoden der globalen Variablen Script (CVRLuaClientBehaviour) zur Identifikation, zum Beenden des Skripts und zum Lesen globaler Variablen oder Aufrufen globaler Funktionen anderer Skripte."
tags: [lua, api]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "2b20db67a9ba"
---

Die globale Variable `Script` verweist auf die laufende Komponente `CVR Lua ClientBehaviour` selbst. Über sie lässt sich das Skript beenden (`Crash`, `Destroy`), sein Ausführungskontext ermitteln (`GetPath`, `GetOwnerID`, `GetObjectID`) sowie auf globale Variablen und Funktionen eines anderen Skripts zugreifen, sofern eine Referenz darauf vorliegt. Da Lua über keinen eigenen Nachrichtenaustausch verfügt, dient diese Zugriffsmöglichkeit der Kommunikation zwischen Skripten.

## Zugriff auf ein Behaviour [#getting-a-behaviour]

Über `Script` greift ein Skript auf sein eigenes Behaviour zu. Für den Zugriff auf ein anderes Skript lässt sich dessen Komponente `CVR Lua ClientBehaviour` über [Bound Objects](./globals#bound-objects) binden (über die Schaltfläche C wird die Komponente anstelle des GameObjects ausgewählt). Alternativ lässt sie sich mit `GetComponent("ABI.CCK.Components.CVRLuaClientBehaviour")` an einem GameObject suchen. In beiden Fällen sind dieselben API-Elemente verfügbar.

Zusätzlich zu den unten aufgeführten API-Elementen besitzt ein Behaviour die üblichen Eigenschaften und Methoden einer Komponente: `gameObject`, `transform`, `name`, `tag`, `enabled` (nur bei Behaviours im eigenen Inhalt des aufrufenden Skripts beschreibbar), `isActiveAndEnabled`, `CompareTag` und die Methoden der Gruppe `GetComponent`.

## Eigenschaften [#properties]

| Name | Beschreibung |
| --- | --- |
| `Hash : string` | Base64-kodierter SHA-512-Hash des Skripttexts. |
| `HashBytes : byte[]` | Derselbe Hash als Bytefolge. |
| `TypeLabel : string` | `"Client Lua"`. |
| `ScriptName : string` | Name des Skript-Assets, der in der Lua-Konsole angezeigt wird. |
| `PathArray : string[]` | Namen der GameObjects im Hierarchiepfad von der Ebene unmittelbar unter dem obersten Objekt der Szene bis zum GameObject des Behaviours. Das oberste Objekt selbst bleibt ausgelassen. Bei einem Prop beginnt der Pfad mit dessen Wurzelobjekt (dem Objekt mit `CVR Spawnable`). Bei einem Avatar beginnt er mit den spieleigenen Objekten oberhalb des Avatar-Wurzelobjekts (`[PlayerAvatar]` bei anderen Spielern), gefolgt vom Wurzelobjekt des Avatars. Befindet sich das Behaviour auf einem Objekt der obersten Ebene, enthält der Pfad nur den Namen dieses GameObjects. |
| `IsScriptInitialized : bool` | Gibt an, ob das Skript vollständig geladen wurde. |
| `Globals : Table` | Tabelle der globalen Variablen des Skripts. |

## Methoden [#methods]

| Methode | Beschreibung |
| --- | --- |
| `Crash(string message) : void` | Protokolliert `message` als Fehler und beendet das Skript. Die Komponente wird deaktiviert und keine Ereignisfunktion mehr darauf aufgerufen. Die Komponente verbleibt am GameObject. Spieler sehen keine Meldung, der Fehler steht im Log und in der Lua-Konsole. |
| `Destroy(string message) : void` | Verhält sich wie `Crash` und entfernt anschließend die Komponente. |
| `GetPath() : string` | Gibt den Pfad mit führendem `/` zurück, gefolgt von den Einträgen aus `PathArray`, getrennt durch `/`. |
| `GetOwnerID() : string` | Gibt die Benutzer-ID des Avatarträgers oder des Spielers zurück, der das Prop gespawnt hat. Bei Welten lautet der Rückgabewert `"SYSTEM"`. |
| `GetObjectID() : string` | Asset-ID des Avatars, des Props oder der Welt, zu der das Skript gehört. |
| `CallGlobalFunction(string name, ...) : value` | Ruft die globale Funktion `name` des betreffenden Skripts mit beliebig vielen Argumenten auf und gibt ihr Ergebnis zurück. Siehe unten. |
| `GetGlobalBoolean(string name) : bool?` | Gibt den Inhalt der globalen Variablen als booleschen Wert zurück. Läuft das Skript gerade nicht, lautet der Rückgabewert `nil`. |
| `GetGlobalNumber(string name) : number?` | Gibt den Inhalt der globalen Variablen als Zahl zurück. Läuft das Skript gerade nicht, lautet der Rückgabewert `nil`. |
| `GetGlobalString(string name) : string?` | Gibt den Inhalt der globalen Variablen als Zeichenkette zurück. Läuft das Skript gerade nicht, lautet der Rückgabewert `nil`. |
| `GetGlobalTable(string name) : table?` | Gibt die Tabelle aus der globalen Variablen schreibgeschützt zurück. Läuft das Skript gerade nicht, lautet der Rückgabewert `nil`. |

`Crash` und `Destroy` eignen sich für Fälle, in denen ein Skript feststellt, dass es seine Aufgabe nicht erfüllen kann, etwa weil ein Bound Object fehlt oder es auf dem falschen Inhaltstyp ausgeführt wird. Ohne Angabe einer Meldung protokolliert `Crash` den Text `The Lua Script called the Crash(msg) function.` und `Destroy` den Text `The Lua Script called the $Destroy`. Ein beendetes Skript bleibt bis zum erneuten Laden des Inhalts beendet.

## Aufrufe in anderen Skripten [#calling-another-script]

`CallGlobalFunction` führt die Funktion des anderen Skripts unmittelbar aus und liefert ihren Rückgabewert. Beide Skripte laufen auf demselben Client. Es werden keine Daten an andere Spieler gesendet. Dabei gelten folgende Regeln.

| Situation | Verhalten |
| --- | --- |
| Im anderen Skript gibt es keine globale Funktion mit diesem Namen. | Es wird nichts ausgeführt und der Rückgabewert lautet `nil`. |
| Das andere Skript wurde beendet. | Es wird nichts ausgeführt und der Rückgabewert lautet `nil`. |
| Die Funktion löst einen Fehler aus oder läuft länger als eine Sekunde. | Das andere Skript wird wie bei einem Fehler in einer seiner Ereignisfunktionen beendet. Das aufrufende Skript läuft weiter und erhält `nil`. |
| `name` bezeichnet eine Ereignisfunktion des anderen Skripts (`Start`, `Update`, `OnTriggerEnter` usw.). | Der Aufruf wird verweigert und das andere Skript mit der Fehlermeldung `... is a Game Event function, and can't be manually called!` beendet. |

Auf diese Weise sind nur globale Variablen und Funktionen erreichbar. Andere Skripte können mit `local` deklarierte Funktionen nicht aufrufen und entsprechend deklarierte Variablen nicht lesen. So lassen sich die internen Daten und Funktionen eines Skripts vor fremden Zugriffen schützen. Jedes Skript mit einer Referenz auf das Behaviour kann dessen globale Funktionen aufrufen, globale Variablen über `Globals` lesen, das Skript mit `Crash` beenden und die Komponente mit `Destroy` entfernen. Das gilt auch für Skripte auf anderen Avataren, Props oder in der Welt. Da diese Aufrufe nicht auf den eigenen Inhalt des aufrufenden Skripts beschränkt sind, sollten empfangene Argumente geprüft und zu schützende Zustandsdaten in `local`-Variablen gespeichert werden (siehe [Sicherheit](../security#rule-1-scope)).

## Beispiel [#example]

```lua
-- Caller: OtherScript is a CVRLuaClientBehaviour bound in BoundObjects
function OnMouseDown()
    local other = BoundObjects.OtherScript
    if not IsValid(other) then return end
    other.CallGlobalFunction("OnClicked", Script.Hash)
end
```

```lua
-- Receiver
function OnClicked(senderHash)
    print("Clicked by script " .. senderHash)
end
```

Das Beispiel [Benutzerdefinierte Ereignisse an ein Skript senden](../examples/sending-events-to-a-script) beschreibt die Einrichtung Schritt für Schritt.
