---
title: "Mga custom event sa pagitan ng mga script"
description: "Pagtawag sa global na function ng ibang Lua script gamit ang CallGlobalFunction."
tags: [lua, example]
sourceHash: "49bc4d97a199"
---

Para makatawag ang isang script sa function ng iba, i-bind ang `CVRLuaClientBehaviour` ng tatanggap na script sa `BoundObjects` at gamitin ang `CallGlobalFunction("Name", ...)` sa behaviour na iyon. Sapat nang may global na function ang tatanggap na script na tumutugma sa ipinasang pangalan.

## Nagpapadalang script [#sending-script]

Sa Bound Objects ng nagpapadalang script, i-bind ang behaviour ng tatanggap bilang `OtherScript`.

```lua
-- Called when the player clicks this object's collider
function OnMouseDown()
    local other = BoundObjects.OtherScript
    if IsValid(other) then
        other.CallGlobalFunction("RECEIVE_Click", Script.Hash)
    end
end
```

## Tumatanggap na script [#receiving-script]

```lua
function RECEIVE_Click(senderHash)
    print("Got a click from script " .. senderHash)
end
```

## Mga limitasyon at kaugnay na reperensiya [#notes]

Mga global na function lamang ang maaaring tawagin sa paraang ito, kaya ideklara bilang `local` ang mga function na dapat manatili sa loob ng script. Tinatanggihan ang mga pangalan ng function ng event gaya ng `Update` at `OnTriggerEnter`.

Dahil sa iisang client tumatakbo ang dalawang script, walang ipinapadala sa ibang manlalaro. Nakalista sa [Lua Behaviour](../api/lua-behaviour) ang iba pang member na magagamit sa reference sa isang behaviour.
