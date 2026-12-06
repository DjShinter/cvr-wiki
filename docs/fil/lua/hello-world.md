---
title: "Hello World sa Lua"
description: "Panimula sa mga batayang termino ng Lua habang gumagawa ng unang script para sa prop ng ChilloutVR na nagpi-print ng \"Hello, world!\"."
tags: [lua, tutorial]
sourceHash: "b842d4249a8b"
---

Sa unang halimbawa, nagpi-print ang isang cube ng "Hello, world!" sa sandaling mag-spawn ito. Idagdag ang `CVRLuaClientBehaviour` sa cube, i-assign dito ang bagong CVR Lua Script na tumatawag sa `print("Hello, world!")` sa loob ng `Start()`, at i-upload ang cube bilang prop. Ipinapaliwanag din sa mga hakbang ang mga batayang termino sa Lua na kailangan sa halimbawang ito.

## Component ng script [#the-component]

Pinapatakbo ng `CVRLuaClientBehaviour` ang script na nakalagay rito.

1. Gumawa ng cube sa Unity Editor gamit ang *GameObject* > *3D Object* > *Cube*.
2. Piliin ang bagong cube.
3. Sa ibaba ng Inspector, piliin ang *Add Component*. Hanapin ang `cvrlua` at piliin ang *CVR Lua Client Behaviour*.

## Paggawa at pag-assign ng script [#the-script]

1. Para madaling maayos ang mga script, gumawa ng folder gaya ng `Lua/Hello World`. Opsyonal ang pagkakaroon ng hiwalay na folder.
2. Piliin ang *Create* > *CVR Lua Script* mula sa menu na lalabas kapag ni-right-click ang folder.
3. Pangalanang `helloworld.lua` ang file at i-assign ito sa field para sa script sa component.
4. Sa VSCode, buksan ang folder ng project (ang folder na naglalaman ng `Assets`) at saka buksan ang `helloworld.lua`. Kung hindi pa naka-set up ang VSCode, sundin ang [Pagsisimula sa Lua](/lua/getting-started/).

## Mga bahagi ng template [#what-the-template-contains]

```lua
-- Start is called before the first frame update
function Start()

end

-- Update is called once per frame
function Update()

end
```

May dalawang feature na ng Lua na makikita sa template, ang mga function at mga comment.

Sa pagdeklara ng *function*, nauuna ang keyword na `function` at kasunod nito ang pangalan, na hindi maaaring maglaman ng espasyo o magsimula sa digit. Pagkatapos ng pangalan, nasa loob ng panaklong ang mga *argument*, kung mayroon, kasunod ang mga *statement* na tatakbo at ang pangwakas na `end`. Maaaring tumanggap ang function ng iba't ibang type ng argument, gaya ng *number*, *string* (text) at *table* (listahan o istrukturang binubuo ng mga pares ng key at value), at maaari rin itong *magbalik* ng value.

Nagsisimula ang *comment* sa dalawang gitling (`--`). Para lamang ito sa nagbabasa ng code dahil nilalaktawan ng interpreter ang mga comment.

Gaya ng `MonoBehaviour` sa Unity, nagsisimula ang lifecycle ng Lua behaviour sa paglikha ng CVR ng instance ng avatar, prop o object sa world at nagtatapos kapag na-destroy ang object. Tumatawag ang CVR sa `Start()` nang isang beses sa pagsisimula ng script at sa `Update()` sa bawat frame habang aktibo ang component. Nakalista sa [Mga Event](/lua/api/events/) ang lahat ng function na maaaring tawagin ng CVR.

## Pag-print ng mensahe [#print-the-message]

Magdagdag ng tawag sa `print` sa loob ng `Start()`.

```lua
-- Start is called before the first frame update
function Start()
    print("Hello, world!")
end

-- Update is called once per frame
function Update()

end
```

Sa CVR, isinusulat ng built-in na function na `print` ang mensahe sa log ng laro at sa console ng script sa loob ng laro.

Kapag iisang string literal ang argument, pinapayagan ng Lua ang pagtawag nang walang panaklong, kaya katumbas ng naunang tawag ang `print "Hello, world!"`. Tinatawag na *syntax sugar* ang ganitong mga pinaikling paraan ng pagsulat.

*Positional* ang mga argument, kaya napupunta sa unang parameter ng function ang unang value na ipinapasa, sa pangalawang parameter ang pangalawang value, at gayon din sa mga kasunod.

## Pag-upload ng prop [#upload]

Idagdag ang `CVRSpawnable` sa cube at i-upload ang cube bilang prop. Sa pag-spawn ng prop sa laro, lilitaw ang "Hello, world!" sa log ng laro at sa console ng script.
