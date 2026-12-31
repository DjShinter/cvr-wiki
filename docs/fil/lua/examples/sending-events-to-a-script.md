---
title: "Mga custom event sa pagitan ng mga script"
description: "Pagtawag sa global na function ng ibang Lua script gamit ang CallGlobalFunction at paggamit sa ibinabalik nitong value."
tags: [lua, example]
sourceHash: "0b14f24bdf3d"
---

Maaaring tumawag ang isang script sa function ng ibang script. I-bind ang `CVR Lua ClientBehaviour` ng kabilang script sa Bound Objects ng una at tawagin ang `CallGlobalFunction("Name", ...)` sa behaviour na iyon. Sa ganitong paraan, maaaring hatiin sa maliliit na script ang mas malaking build, halimbawa kapag may ilang button na nag-uulat sa iisang controller. Kailangan lamang ng tumatanggap na script ng global na function na may ganoong pangalan at naka-define sa top-level ng script, gaya ng `RECEIVE_Touch` sa ibaba. Isang beses lamang itinatala ng laro ang mga global na function ng script, pagkatapos na pagkatapos ng unang pagtakbo nito, kaya hindi matatawag ang function na ginawa sa kalaunan (halimbawa sa loob ng `Start`) at `nil` ang makukuha ng nagpapadalang script.

Sa halimbawang ito, iniuulat ng trigger zone sa script ng counter ang bawat collider na pumapasok dito, at ibinabalik ng counter ang bilang ng mga nakapasok. Kailangang nasa iisang content ang dalawang script (avatar, prop o world). Pinakamadali itong subukan sa world.

## Pag-set up [#setup]

1. Gumawa ng GameObject na pinangalanang `Counter`, magdagdag ng `CVR Lua ClientBehaviour` at ilagay rito ang tumatanggap na script sa ibaba.
2. Gumawa ng GameObject na pinangalanang `Zone` na may `BoxCollider` at naka-on ang Is Trigger, magdagdag ng `CVR Lua ClientBehaviour` at ilagay rito ang nagpapadalang script sa ibaba.
3. Sa component ng `Zone`, magdagdag ng Bound Object na pinangalanang `OtherScript`, i-drag dito ang `Counter` at gamitin ang C button upang piliin ang component na `CVRLuaClientBehaviour` nito.

## Tumatanggap na script [#receiving-script]

```lua
local touches = 0

-- Global, so other scripts can call it. Everything else stays local.
function RECEIVE_Touch(whoName)
    touches = touches + 1
    print("Touched by " .. whoName .. ", " .. touches .. " times in total")
    return touches
end
```

## Nagpapadalang script [#sending-script]

```lua
-- Load the Unity types that the trigger event passes in.
UnityEngine = require("UnityEngine")

-- Called by Unity when a collider enters this trigger
function OnTriggerEnter(other)
    local counter = BoundObjects.OtherScript
    if not IsValid(counter) then return end

    local total = counter.CallGlobalFunction("RECEIVE_Touch", other.gameObject.name)
    print("The counter has seen " .. tostring(total) .. " touches")
end
```

## Pag-andar ng mga script [#how-it-works]

Agad na pinapatakbo ng `CallGlobalFunction` ang function ng tumatanggap na script at ibinabalik ang resulta nito, kaya nasa `total` ang bilang mula sa tumatanggap na script. Mga global na function lamang ang puwedeng tawagin sa ganitong paraan. Dahil `local` ang `touches`, hindi ito mababasa o mababago ng nagpapadalang script. Sa ganitong paraan pinananatiling pribado ang state ng script.

Walang abiso kapag hindi maisagawa ang tawag. `nil` ang ibinabalik kapag wala sa tumatanggap na script ang naturang function o tumigil na ang script. Kung maglalabas ng error ang function ng tumatanggap na script, titigil ang tumatanggap na script, at magpapatuloy ang nagpapadalang script na may resultang `nil`. Kasama rin ang tagal ng pagtakbo ng tumatanggap na script sa sariling limitasyong isang segundo ng nagpapadalang script. Kaya kung lumampas sa isang segundo ang tumatanggap na script, ito ang unang titigil, at titigil ang nagpapadalang script sa sandaling patakbuhin nito ang susunod na linya. Hindi puwedeng tawagin sa ganitong paraan ang mga pangalan ng function ng event gaya ng `Update` o `OnTriggerEnter`. Kung naka-define ang function sa tumatanggap na script, patitigilin ito ng tawag at maglalagay sa log ng mensahe gaya ng `Update is a Game Event function, and can't be manually called!`. Kung wala ang function, `nil` lamang ang ibabalik.

Sa iisang client tumatakbo ang dalawang script at walang ipinapadala sa ibang manlalaro. Nakalista sa [Lua Behaviour](../api/lua-behaviour) ang iba pang member na magagamit sa reference sa isang behaviour.

## Pagsubok [#test-it]

Maglakad papasok sa zone. Sa Lua console sa Main Menu, lalabas ang mensahe ng counter sa ilalim ng pangalan ng tumatanggap na script at ang kabuuang bilang sa ilalim ng pangalan ng nagpapadalang script. Parehong tataas ang bilang sa bawat collider na pumapasok.
