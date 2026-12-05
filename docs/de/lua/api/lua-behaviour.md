---
title: "Lua Behaviour"
description: "Member der globalen Variablen Script (CVRLuaClientBehaviour), mit denen du das Skript identifizierst oder beendest sowie globale Variablen und Funktionen anderer Skripte nutzt."
tags: [lua, api]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "a2888ed76398"
---

Die globale Variable `Script` verweist auf das laufende `CVRLuaClientBehaviour`. Darüber kannst du das Skript beenden (`Crash`, `Destroy`) und herausfinden, wo es läuft (`GetPath`, `GetOwnerID`, `GetObjectID`). Wenn du eine Referenz auf ein anderes Skript hast, kannst du dessen globale Variablen lesen und globale Funktionen aufrufen.

## Auf ein Behaviour zugreifen

Mit `Script` greifst du auf dein eigenes Behaviour zu. Um auf ein anderes Skript zuzugreifen, binde dessen Komponente `CVRLuaClientBehaviour` in `BoundObjects` oder suche sie mit `GetComponent("ABI.CCK.Components.CVRLuaClientBehaviour")` an einem GameObject, auf das du Zugriff hast. In beiden Fällen stehen dir dieselben Member zur Verfügung.

Das Behaviour hat außerdem die üblichen Member einer Komponente. Dazu gehören `gameObject`, `transform`, `name`, `tag`, `enabled` (nur bei Behaviours in deinen eigenen Inhalten beschreibbar), `isActiveAndEnabled`, `CompareTag` und die Methoden der Familie `GetComponent*`.

## Eigenschaften

| Name | Beschreibung |
| --- | --- |
| `Hash : string` | SHA-512-Hash des Skripttexts, Base64-kodiert. |
| `HashBytes : byte[]` | Derselbe Hash als Bytefolge. |
| `TypeLabel : string` | `"Client Lua"`. |
| `ScriptName : string` | Name des Skript-Assets. |
| `PathArray : string[]` | Segmente des Pfads zum Behaviour in der Hierarchie. |
| `IsScriptInitialized : bool` | Gibt an, ob das Skript vollständig initialisiert ist. |
| `Globals : Table` | Tabelle der globalen Variablenn des Skripts. |

## Methoden

| Methode | Beschreibung |
| --- | --- |
| `Crash(string message) : void` | Schreibt `message` als Fehler ins Log, zeigt ein Fehlerfenster an, deaktiviert die Komponente und verwirft den Interpreter. Die Komponente bleibt am GameObject. |
| `Destroy(string message) : void` | Führt dieselben Schritte wie `Crash` aus und zerstört anschließend die Komponente. |
| `GetPath() : string` | Beginnt mit `/`, gefolgt von den Einträgen aus `PathArray`, die durch `/` verbunden sind. |
| `GetOwnerID() : string` | Benutzer-ID des Avatarträgers oder des Spielers, der das Prop gespawnt hat. Bei Welten lautet der Wert `"SYSTEM"`. |
| `GetObjectID() : string` | Asset-ID des Avatars, Props oder der Welt, zu der das Skript gehört. |
| `CallGlobalFunction(string name, ...) : value` | Ruft die globale Funktion `name` mit beliebig vielen Argumenten auf und gibt ihr Ergebnis zurück. Bei Namen von Ereignisfunktionen wie `Start`, `Update` oder `OnTriggerEnter` löst der Aufruf einen Fehler aus. |
| `GetGlobalBoolean(string name) : bool?` | Wert der globalen Variablen als boolescher Wert. Gibt `nil` zurück, wenn das Skript gerade nicht läuft. |
| `GetGlobalNumber(string name) : number?` | Wert der globalen Variablen als Zahl. |
| `GetGlobalString(string name) : string?` | Wert der globalen Variablen als Zeichenkette. |
| `GetGlobalTable(string name) : table?` | Die schreibgeschützte Tabelle der angegebenen globalen Variable. |

Auf diese Weise sind nur globale Variablen und Funktionen erreichbar. Mit `local` deklarierte Funktionen und Variablen bleiben für andere Skripte unzugänglich. Damit hältst du die internen Teile deines Skripts privat (siehe [Sicherheit](../security#rule-1-scope)).

## Beispiel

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
