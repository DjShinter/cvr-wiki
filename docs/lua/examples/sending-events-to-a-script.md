---
title: "Sending Custom Events to a Script"
description: "Call a global function on another Lua script with CallGlobalFunction."
tags: [lua, example]
---

TL;DR: Bind the other script's `CVRLuaClientBehaviour` in `BoundObjects` and call `CallGlobalFunction("Name", ...)` on it. The receiver only needs a global function with that name.

## Sending script

Bind the receiving behaviour as `OtherScript` in the sender's Bound Objects.

```lua
-- Called when the player clicks this object's collider
function OnMouseDown()
    local other = BoundObjects.OtherScript
    if IsValid(other) then
        other.CallGlobalFunction("RECEIVE_Click", Script.Hash)
    end
end
```

## Receiving script

```lua
function RECEIVE_Click(senderHash)
    print("Got a click from script " .. senderHash)
end
```

## Notes

Only global functions can be called. Make anything you don't want other scripts to call `local`. Event function names such as `Update` or `OnTriggerEnter` cannot be called this way.

Both scripts run on the same client. This does not send anything to other players.

See [Lua Behaviour](../api/lua-behaviour) for the other members you can use on a behaviour reference.
