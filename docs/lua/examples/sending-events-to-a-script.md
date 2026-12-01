---
title: "Sending Custom Events to a Script"
description: "Call a global function on another Lua script with CallGlobalFunction."
tags: [lua, example]
---

One script can call a function on another by binding the other script's `CVRLuaClientBehaviour` in `BoundObjects` and calling `CallGlobalFunction("Name", ...)` on it. The receiving script only needs a global function with that name.

## Sending script

In the sender's Bound Objects, bind the receiving behaviour as `OtherScript`.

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

Only global functions can be called this way, so make anything you don't want other scripts to call `local`. Event function names such as `Update` or `OnTriggerEnter` are refused.

Both scripts run on the same client, and nothing is sent to other players. The other members you can use on a behaviour reference are listed in [Lua Behaviour](../api/lua-behaviour).
