---
title: "Pag-teleport mula sa tubig"
description: "World script na nagte-teleport sa lokal na manlalaro sa nakatakdang posisyon kapag nakalubog na siya nang buo sa tubig."
tags: [lua, example]
sourceHash: "4aacf3572580"
---

Ite-teleport ng world script na ito ang lokal na manlalaro sa isang nakatakdang lugar sa sandaling tuluyan siyang malubog sa tubig, gaya ng pagpapabalik sa pampang kapag sumisid sa malalim na bahagi ng world. Ipinapakita rito kung paano basahin ang state ng lokal na manlalaro sa bawat frame at ilipat siya gamit ang `TeleportPlayerTo`.

## Pag-set up [#setup]

1. Lagyan ang world ng tubig na maaaring languyan ng manlalaro gamit ang [Fluid Volume](/cck/components/fluid-volume) ng CCK. Kung wala nito, hindi maituturing na nakalubog ang manlalaro.
2. Magdagdag ng `CVR Lua ClientBehaviour` sa anumang GameObject sa world, halimbawa sa isang walang lamang object na pinangalanang `Scripts`.
3. Gumawa ng CVR Lua Script gamit ang code sa ibaba at i-drag ito sa Script Asset. Palitan ang `(0, 10, 0)` ng ligtas na posisyon sa world.

## Code [#code]

```lua
UnityEngine = require("UnityEngine")

local function isPlayerFullyImmersed(player)
    return player.ImmersionDepth >= 1
end

-- Update is called once per frame
function Update()
    local localPlayer = PlayerAPI.LocalPlayer -- Get the local player

    if localPlayer and isPlayerFullyImmersed(localPlayer) then
        local targetPosition = UnityEngine.NewVector3(0, 10, 0) -- Teleport to position (0, 10, 0)
        localPlayer.TeleportPlayerTo(targetPosition, false, true, false)
        print("Player fully immersed in water. Teleporting to (0, 10, 0).")
    end
end
```

## Pag-andar ng script [#how-it-works]

Mula `0` (wala sa tubig) hanggang `1` (lubusang nakalubog sa tubig) ang value ng `ImmersionDepth` at para lamang ito sa lokal na manlalaro. May sariling kopya ng world script na pinapatakbo ang bawat manlalaro. Lokal na manlalaro lamang ang inililipat ng bawat kopya, kaya sariling client ng bawat manlalaro ang nagte-teleport sa kaniya.

Agad na inililipat ng `TeleportPlayerTo(position, interpolate, updateGround, preserveVelocity)` ang manlalaro sa halimbawang ito (walang interpolation), ina-update kung paano nakasayad sa lupa ang manlalaro sa bagong posisyon at hindi pinananatili ang velocity. Dahil dito, hindi patuloy na lulubog ang manlalaro matapos ang teleport.

## Paggamit sa labas ng world [#use-it-outside-a-world]

Panatilihin ito bilang world script. Palaging maaaring ilipat ng world script ang manlalaro. Puwede ring tawagin ng script sa avatar o prop ang parehong function, ngunit inilalapat lamang ito ng laro kung pinapayagan ng world ang flight at pinahihintulutan ng sariling setting ng manlalaro para sa paglipat nang walang input ang avatar o prop (bilang default, sariling content at content ng mga kaibigan ng manlalaro). Kung hindi, walang epekto ang tawag at walang abiso. Nasa [Mga pahintulot sa pagtawag ng method](../api/player-api#who-can-call-what) ang mga patakaran.

## Pagsubok [#test-it]

I-build ang world, tumalon sa tubig at lumangoy pababa hanggang tuluyang malubog. Darating ang manlalaro sa target na posisyon, at isang beses sa bawat teleport lalabas ang mensaheng "Teleporting" sa Lua console sa Main Menu.
