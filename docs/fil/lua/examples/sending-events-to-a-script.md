---
title: "Pagpapadala ng mga Custom Event sa Script"
description: "Tumawag ng global na function sa ibang Lua script gamit ang CallGlobalFunction."
tags: [lua, example]
sourceHash: "49bc4d97a199"
---

Para makatawag ang isang script ng function sa ibang script, i-bind ang `CVRLuaClientBehaviour` ng kabilang script sa `BoundObjects`, saka tawagin ang `CallGlobalFunction("Name", ...)` sa behaviour na iyon. Kailangan lang ng tatanggap na script ng global na function na may ganoong pangalan.

## Script na nagpapadala

Sa Bound Objects ng nagpapadalang script, i-bind ang behaviour na tatanggap bilang `OtherScript`.

```lua
-- Called when the player clicks this object's collider
function OnMouseDown()
    local other = BoundObjects.OtherScript
    if IsValid(other) then
        other.CallGlobalFunction("RECEIVE_Click", Script.Hash)
    end
end
```

## Script na tumatanggap

```lua
function RECEIVE_Click(senderHash)
    print("Got a click from script " .. senderHash)
end
```

## Mga tala

Mga global na function lang ang puwede mong tawagin sa ganitong paraan. Gawing `local` ang mga function na ayaw mong ipatawag sa ibang script. Hindi rin tinatanggap ang mga pangalan ng event function gaya ng `Update` at `OnTriggerEnter`.

Parehong tumatakbo ang dalawang script sa iisang client. Walang ipinapadala sa ibang manlalaro. Nasa [Lua Behaviour](../api/lua-behaviour) ang iba pang miyembrong magagamit mo sa reference sa isang behaviour.
