---
title: "Lua Behaviour"
description: "Eigenschaften und Methoden der globalen Variablen Script (CVRLuaClientBehaviour) zur Identifikation, zum Beenden des Skripts und zum Zugriff auf globale Variablen und Funktionen anderer Skripte."
tags: [lua, api]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "a2888ed76398"
---

Die globale Variable `Script` verweist auf das laufende `CVRLuaClientBehaviour`. Über das Behaviour lässt sich das Skript beenden (`Crash`, `Destroy`) oder ermitteln, wo es ausgeführt wird (`GetPath`, `GetOwnerID`, `GetObjectID`). Liegt eine Referenz auf ein anderes Skript vor, lassen sich über dessen Behaviour auch globale Variablen lesen und globale Funktionen aufrufen.

## Zugriff auf ein Behaviour [#getting-a-behaviour]

Über `Script` greift das Skript auf sein eigenes Behaviour zu. Das `CVRLuaClientBehaviour` eines anderen Skripts lässt sich entweder über `BoundObjects` binden oder mit `GetComponent("ABI.CCK.Components.CVRLuaClientBehaviour")` an einem zugänglichen GameObject suchen. Über beide Wege sind dieselben API-Elemente erreichbar.

Zum Behaviour gehören auch die üblichen Eigenschaften und Methoden einer Komponente. Dazu zählen `gameObject`, `transform`, `name`, `tag`, `enabled` (nur bei Behaviours im eigenen Inhalt des Skripts beschreibbar), `isActiveAndEnabled`, `CompareTag` und die Methoden der Gruppe `GetComponent*`.

## Eigenschaften [#properties]

| Name | Beschreibung |
| --- | --- |
| `Hash : string` | Base64-kodierter SHA-512-Hash des Skripttexts. |
| `HashBytes : byte[]` | Enthält denselben Hash als Bytefolge. |
| `TypeLabel : string` | `"Client Lua"`. |
| `ScriptName : string` | Name des Skript-Assets. |
| `PathArray : string[]` | Einzelne Abschnitte des Hierarchiepfads zum Behaviour. |
| `IsScriptInitialized : bool` | Gibt an, ob die Initialisierung des Skripts abgeschlossen ist. |
| `Globals : Table` | Tabelle mit den globalen Variablen des Skripts. |

## Methoden [#methods]

| Methode | Beschreibung |
| --- | --- |
| `Crash(string message) : void` | Protokolliert `message` als Fehler und zeigt ein Fehlerfenster an. Die Methode deaktiviert die Komponente und verwirft den Interpreter. Die Komponente verbleibt am GameObject. |
| `Destroy(string message) : void` | Verhält sich wie `Crash` und zerstört danach die Komponente. |
| `GetPath() : string` | Gibt den Pfad mit einem führenden `/` zurück, gefolgt von den Einträgen aus `PathArray`, die durch `/` getrennt sind. |
| `GetOwnerID() : string` | Gibt die Benutzer-ID des Avatarträgers oder des Spielers zurück, der das Prop gespawnt hat. Bei Welten lautet der Rückgabewert `"SYSTEM"`. |
| `GetObjectID() : string` | Gibt die Asset-ID des Inhalts zurück, zu dem das Skript gehört, also des Avatars, des Props oder der Welt. |
| `CallGlobalFunction(string name, ...) : value` | Gibt das Ergebnis der globalen Funktion `name` zurück, die sich mit beliebig vielen Argumenten aufrufen lässt. Wird der Name einer Ereignisfunktion wie `Start`, `Update` oder `OnTriggerEnter` übergeben, schlägt der Aufruf mit einem Fehler fehl. |
| `GetGlobalBoolean(string name) : bool?` | Gibt den Inhalt der globalen Variablen als booleschen Wert zurück. Läuft das Skript gerade nicht, lautet der Rückgabewert `nil`. |
| `GetGlobalNumber(string name) : number?` | Gibt den Inhalt der globalen Variablen als Zahl zurück. |
| `GetGlobalString(string name) : string?` | Gibt den Inhalt der globalen Variablen als Zeichenkette zurück. |
| `GetGlobalTable(string name) : table?` | Gibt die Tabelle aus der angegebenen globalen Variablen schreibgeschützt zurück. |

Der Zugriff über diese Methoden ist auf globale Variablen und Funktionen beschränkt. Deklarationen mit `local` sind das wichtigste Mittel, um interne Funktionen und Variablen vor Zugriffen durch andere Skripte zu schützen (siehe [Sicherheit](../security#rule-1-scope)).

## Beispiel [#example]

```lua
-- Caller: OtherScript is a CVRLuaClientBehaviour bound in BoundObjects
function OnMouseDown()
    BoundObjects.OtherScript.CallGlobalFunction("OnClicked", Script.Hash)
end
```

```lua
-- Receiver
function OnClicked(senderHash)
    print("Clicked by script " .. senderHash)
end
```
