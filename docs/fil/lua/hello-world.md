---
title: "Hello World sa Lua"
description: "Paggawa ng unang Lua script para sa ChilloutVR na nagpi-print ng \"Hello, world!\" mula sa prop, pag-upload nito at paghahanap ng output sa laro, kasama ang mga batayang termino."
tags: [lua, tutorial]
sourceHash: "2d783b45639c"
---

Sa unang halimbawa, isang cube na prop ang magpi-print ng "Hello, world!" kapag nag-spawn ito. Idagdag ang `CVR Lua ClientBehaviour` sa cube, i-assign dito ang bagong CVR Lua Script na tumatawag sa `print("Hello, world!")` sa loob ng `Start()`, i-upload ang cube bilang prop at basahin ang mensahe sa laro. Ipinapaliwanag din sa pahinang ito ang mga batayang termino sa Lua na kailangan sa halimbawa.

## Pag-set up ng cube [#set-up-the-cube]

1. Gumawa ng cube sa Unity Editor gamit ang *GameObject* > *3D Object* > *Cube*.
2. Piliin ang cube, pindutin ang *Add Component* at idagdag ang *CVR Spawnable*. Magiging prop ang cube.
3. Pindutin ulit ang *Add Component*, hanapin ang `Lua` at piliin ang *CVR Lua ClientBehaviour* (sa ilalim ng *ChilloutVR*). Dito inilalagay at pinapatakbo ang script.

May dalawang seksiyon ang component. Nasa Lua Script ang toggle na "Run only for Prop's Spawner", na naka-on bilang default upang ang manlalarong nag-spawn ng prop lamang ang magpatakbo ng script. Naroon din ang field na Script Asset at ang preview ng text ng script. Sa Bound Objects inililista ang iba pang object na kailangan ng script. Walang kailangan ang halimbawang ito.

## Paggawa ng script [#create-the-script]

1. Gumawa ng folder para sa mga script, halimbawa `Lua/Hello World`. Opsyonal ito, pero mas madaling ayusin ang mga script kung may hiwalay na folder.
2. I-right-click ang folder at piliin ang *Create* > *CVR Lua Script*.
3. Pangalanang `helloworld.lua` ang file at i-drag ito papunta sa field na Script Asset ng component.
4. Sa VSCode, buksan ang folder ng project (ang folder sa itaas ng `Assets`), pagkatapos ay buksan ang `helloworld.lua`. Kung hindi pa naka-set up ang VSCode, tingnan ang [Pagsisimula sa Lua](/lua/getting-started/).

## Mga bahagi ng template [#what-the-template-contains]

```lua
-- Start is called before the first frame update
function Start()

end

-- Update is called once per frame
function Update()

end
```

May dalawang feature na ng Lua sa template, ang mga function at comment.

Nagsisimula ang *function* sa keyword na `function` at pangalan na walang espasyo at hindi nagsisimula sa digit. Pagkatapos ng pangalan ay ang mga *argument* sa loob ng panaklong, kung mayroon, kasunod ang mga *statement* na tatakbo at ang pangwakas na `end`. Maaaring tumanggap ang mga function ng argument na may iba't ibang type, gaya ng *number*, *string* (text) at *table* (listahan o istrukturang binubuo ng mga pares ng key at value). Maaari rin itong *magbalik* ng value.

Nagsisimula ang *comment* sa dalawang gitling (`--`). Nilalaktawan ito ng interpreter at para lamang sa mga nagbabasa ng code.

Ang `Start` at `Update` ay mga *event*, mga function na may espesyal na pangalan na awtomatikong tinatawag ng laro. Gaya ng `MonoBehaviour` sa Unity, nagsisimula ang script kapag nilo-load ng laro ang avatar, prop o object sa world at nananatili hanggang ma-destroy ang object. Tinatawag ng laro ang `Start()` nang isang beses sa pagsisimula ng script, at pagkatapos ay ang `Update()` sa bawat frame habang naka-enable ang component. Nakalista sa [Mga Event](/lua/api/events/) ang lahat ng function na maaaring tawagin ng laro.

## Pag-print ng mensahe [#print-the-message]

Magdagdag ng tawag sa `print` sa loob ng `Start()` at burahin ang walang lamang `Update()` dahil hindi ito kailangan ng script na ito.

```lua
-- Start is called before the first frame update
function Start()
    print("Hello, world!")
end
```

Ang `print` ay isang built-in na function. Sa ChilloutVR, isinusulat nito ang mensahe sa log ng script na mababasa sa loob ng laro.

Kung ang tanging argument ay string literal, puwedeng alisin ang panaklong sa Lua. Kaya katumbas ng naunang tawag ang `print "Hello, world!"`. Tinatawag na *syntax sugar* ang ganitong mga pinaikling paraan ng pagsulat.

*Positional* ang mga argument, kaya napupunta sa unang parameter ng function ang unang value na ipinasa, sa pangalawang parameter ang pangalawang value, at gayon din sa mga kasunod.

I-save ang file at bumalik sa Unity. Makikita na ang bagong linya sa preview ng script sa component, na palatandaang nabasa na ng Unity ang pagbabago.

## Pag-upload at pag-test [#upload-and-test]

1. Tiyaking nasa public-scripting o public-nightly na branch ng Steam ang laro. Hindi tumatakbo ang mga script sa default na branch.
2. I-upload ang cube bilang prop gamit ang CCK.
3. I-spawn ang prop sa laro.
4. Buksan ang Main Menu at tingnan ang Lua console. Nakalista rito ang mga tumatakbong script ayon sa pangalan ng script asset. Piliin ang `helloworld` at makikita sa log nito ang `print: Hello, world!`.

Nasa `Player.log` din ng laro ang parehong linya, pagkatapos ng prefix na `[Lua]` na may kasamang path at pangalan ng cube.

```text
[Lua] /<path of the object>:Client Lua[<object name>]: print: Hello, world!
```

Nasa [Mga log ng laro](/logs/) ang lokasyon ng `Player.log`.

Dahil naka-on ang "Run only for Prop's Spawner", sa client lamang ng nag-spawn ng prop tumatakbo ang script. Hindi ito pinapatakbo sa client ng kaibigang nakakakita sa cube at walang lalabas na mensahe sa log niya. Kapag naka-off ang toggle, nagpapatakbo ng sariling kopya ang bawat manlalarong may content filter na pumapayag sa mga script ng prop ng nag-spawn, at may sariling mensahe sa log ng bawat isa. Bilang default, mga kaibigan lamang ng nag-spawn ang saklaw nito, dahil hinaharang ng filter na Scripts para sa mga prop ang mga script sa prop ng mga manlalarong hindi kaibigan.

## Bakit walang lumalabas na mensahe? [#if-nothing-shows-up]

Suriin kung may naka-assign sa field na Script Asset ng component, kung makikita sa preview ang code at kung nasa scripting branch ang laro. Pagkatapos, tingnan sa Lua console kung may entry na nagsisimula sa `Syntax Error:` (sa `Player.log`, lumalabas ang parehong text kasunod ng prefix na `[Lua] ...:`). Ibig sabihin, hindi na-parse ang script at walang bahagi nito ang tumakbo. Kung nagsisimula naman ang entry sa `Script Runtime Exception (Deferred):`, na-parse ang script pero nagka-error sa isang event gaya ng `Start`, halimbawa dahil mali ang baybay ng tinawag na function gaya ng `prnt`. Nakasaad sa mensahe ang path ng script at ang linya kung saan nagka-error. Mananatiling nakahinto ang script hanggang i-spawn ulit ang prop. Pinapayagan ng content filter ang mga script sa sariling prop ng lokal na manlalaro, maliban kung nakatakda ang filter na Scripts para sa mga prop na harangin ang lahat.
