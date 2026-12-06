---
title: "Eigene Ereignisse zwischen Lua-Skripten"
description: "Mit CallGlobalFunction lässt sich eine globale Funktion in einem anderen Lua-Skript aufrufen."
tags: [lua, example]
sourceHash: "49bc4d97a199"
---

Für den Aufruf wird das `CVRLuaClientBehaviour` des empfangenden Skripts in `BoundObjects` gebunden. Über diese Referenz kann das sendende Skript mit `CallGlobalFunction("Name", ...)` eine Funktion ausführen, sofern sie im empfangenden Skript als globale Funktion mit dem angegebenen Namen definiert ist.

## Sendendes Skript [#sending-script]

Im sendenden Skript wird das empfangende Behaviour unter Bound Objects als `OtherScript` gebunden.

```lua
-- Called when the player clicks this object's collider
function OnMouseDown()
    local other = BoundObjects.OtherScript
    if IsValid(other) then
        other.CallGlobalFunction("RECEIVE_Click", Script.Hash)
    end
end
```

## Empfangendes Skript [#receiving-script]

```lua
function RECEIVE_Click(senderHash)
    print("Got a click from script " .. senderHash)
end
```

## Hinweise [#notes]

Über diesen Weg lassen sich nur globale Funktionen aufrufen. Funktionen, die anderen Skripten nicht zugänglich sein sollen, werden deshalb mit `local` deklariert. Aufrufe mit den Namen von Ereignisfunktionen wie `Update` oder `OnTriggerEnter` werden abgewiesen.

Da beide Skripte auf demselben Client laufen, werden keine Daten an andere Spieler gesendet. Welche weiteren API-Elemente über eine Referenz auf ein Behaviour verfügbar sind, ist unter [Lua Behaviour](../api/lua-behaviour) beschrieben.
