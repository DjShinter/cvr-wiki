---
title: "Hello World sa Lua"
description: "Gawin ang una mong ChilloutVR Lua script na nagpi-print ng \"Hello, world!\" mula sa prop habang inaaral mo ang mga batayang termino."
tags: [lua, tutorial]
sourceHash: "b842d4249a8b"
---

Para sa una mong script, gagawa ka ng cube na nagpi-print ng "Hello, world!" kapag nag-spawn ito. Magdadagdag ka ng `CVRLuaClientBehaviour` sa cube at bibigyan mo ito ng bagong CVR Lua Script na tumatawag sa `print("Hello, world!")` sa loob ng `Start()`. Pagkatapos, ia-upload mo ang cube bilang prop. Makikilala mo rin ang ilang batayang termino sa Lua habang ginagawa mo ito.

## Ang component

Sa component na `CVRLuaClientBehaviour` mo ilalagay ang script, at ito rin ang magpapatakbo nito.

1. Sa Unity Editor, gumawa ng cube gamit ang *GameObject* > *3D Object* > *Cube*.
2. Piliin ang cube.
3. Pindutin ang *Add Component* sa ibaba ng Inspector, hanapin ang `cvrlua` at piliin ang *CVR Lua Client Behaviour*.

## Ang script

1. Gumawa ng folder para sa mga script mo, halimbawa, `Lua/Hello World`. Opsyonal ito, pero mas madaling ayusin ang mga file kung may sariling folder ang mga script.
2. I-right-click ang folder at piliin ang *Create* > *CVR Lua Script*.
3. Pangalanan itong `helloworld.lua` at i-assign ito sa script field ng component.
4. Buksan sa VSCode ang folder ng project mo (ang folder sa itaas ng `Assets`), saka buksan ang `helloworld.lua`. Kung di mo pa nase-set up ang VSCode, tingnan ang [Pagsisimula sa Lua](/lua/getting-started/).

## Laman ng template

```lua
-- Start is called before the first frame update
function Start()

end

-- Update is called once per frame
function Update()

end
```

May dalawang feature na ng Lua sa template, ang mga function at mga comment.

Nagsisimula ang isang *function* sa keyword na `function` at sa pangalan nito. Bawal ang space sa pangalan at bawal itong magsimula sa digit. Kasunod ng pangalan ang mga parenthesis na puwedeng lagyan ng isa o higit pang *argument* o hayaang walang laman. Sunod ang mga *statement* na patatakbuhin, at sa huli ang `end`. Puwedeng tumanggap ang function ng iba't ibang type ng argument, gaya ng *number*, *string* (text) at *table* (listahan o mga pares ng key at value). Puwede rin itong mag-*return* ng value.

Dalawang gitling (`--`) ang simula ng isang *comment*. Binabalewala ng interpreter ang mga comment, kaya para lang ang mga ito sa mga nagbabasa ng code.

Gaya ng `MonoBehaviour` ng Unity, nagsisimula ang Lua behaviour kapag gumawa ang CVR ng instance ng avatar, prop o world object mo, at tumatagal ito hanggang sa ma-destroy ang object. Isang beses tinatawag ng CVR ang `Start()` sa pagsisimula ng script, tapos tinatawag nito ang `Update()` sa bawat frame habang aktibo ang component. Nasa [Mga Event](/lua/api/events/) ang lahat ng function na puwedeng tawagin ng CVR.

## I-print ang mensahe

Tumawag sa `print` sa loob ng `Start()`.

```lua
-- Start is called before the first frame update
function Start()
    print("Hello, world!")
end

-- Update is called once per frame
function Update()

end
```

Built-in na function ang `print`. Sa CVR, isinusulat nito ang mensahe sa log ng laro at sa script console sa loob ng laro.

Kapag string literal lang ang argument, puwede mong alisin ang mga parenthesis sa Lua, kaya pareho lang ang tawag na `print "Hello, world!"`. *Syntax sugar* ang tawag sa mga ganitong shortcut.

*Positional* ang mga argument. Ang una mong ipinapasang value ay mapupunta sa unang parameter ng function, ang pangalawa sa pangalawang parameter, at ganoon din ang mga kasunod.

## I-upload ang prop

Magdagdag ng `CVRSpawnable` sa cube at i-upload ito bilang prop. Kapag ini-spawn mo ito sa laro, lalabas ang "Hello, world!" sa log ng laro at sa script console.
