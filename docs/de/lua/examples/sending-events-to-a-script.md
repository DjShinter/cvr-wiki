---
title: "Eigene Ereignisse an ein Skript senden"
description: "Rufe mit CallGlobalFunction eine globale Funktion in einem anderen Lua-Skript auf."
tags: [lua, example]
sourceHash: "49bc4d97a199"
---

Um aus einem Skript eine Funktion in einem anderen aufzurufen, binde dessen `CVRLuaClientBehaviour` in `BoundObjects` und rufe darauf `CallGlobalFunction("Name", ...)` auf. Im empfangenden Skript brauchst du nur eine globale Funktion mit diesem Namen.

## Sendendes Skript

Binde das empfangende Behaviour unter Bound Objects des sendenden Skripts als `OtherScript`.

```lua
-- Called when the player clicks this object's collider
function OnMouseDown()
    local other = BoundObjects.OtherScript
    if IsValid(other) then
        other.CallGlobalFunction("RECEIVE_Click", Script.Hash)
    end
end
```

## Empfangendes Skript

```lua
function RECEIVE_Click(senderHash)
    print("Got a click from script " .. senderHash)
end
```

## Hinweise

So kannst du nur globale Funktionen aufrufen. Deklariere Funktionen, die anderen Skripten verborgen bleiben sollen, mit `local`. Namen von Ereignisfunktionen wie `Update` oder `OnTriggerEnter` sind bei diesem Aufruf gesperrt.

Beide Skripte laufen auf demselben Client. Andere Spieler erhalten dabei keine Daten. Welche weiteren Member dir eine Referenz auf ein Behaviour bietet, steht unter [Lua Behaviour](../api/lua-behaviour).
