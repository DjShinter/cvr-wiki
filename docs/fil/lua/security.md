---
title: "Gabay sa Seguridad para sa mga Creator"
description: "Modelo ng banta at mga tuntunin sa pagdisenyo ng Lua script sa ChilloutVR para hindi umasa sa client, malimitahan ang saklaw at manatili sa labas ng script ang mga secret."
tags: [lua, security]
sourceHash: "597a856c13e2"
---

Dumarating bilang plain text ang script sa bawat client at tumatakbo ito sa hardware na kontrolado ng manlalaro. Dahil dito, walang maitatagong secret ang script at hindi rin nito mapagkakatiwalaan ang sarili nitong state. Pinipigilan ng runtime ang mga script na lumabas sa sandbox, ngunit maaari pa ring malantad ang data dahil sa disenyo mismo ng script.

## Modelo ng banta [#threat-model]

Pinapatakbo ng CVR ang Lua sa client gamit ang [MoonSharp](https://moonsharp.org), at nakabatay ang access sa apat na axis ng pahintulot na inilalarawan sa [Context at mga Pahintulot](/lua/api/context-and-permissions/). Natatanggap ng bawat client na naglo-load ng content ang bawat byte ng script, at nasa memory na kontrolado ng manlalaro ang lahat ng variable. Kaya maaaring basahin o baguhin ng manlalaro ang mga variable o palitan ang buong script. Wala ring Lua module para sa networking sa kasalukuyang build ng laro, kaya walang magagamit na channel para direktang mag-ugnayan ang mga script sa magkakaibang client.

Dahil sa mga limitasyong ito, sundin ang sumusunod na mga patakaran sa pagdisenyo ng script.

1. Huwag kailanman magtiwala sa client. Ituring na maaaring pekein ang anumang iniuulat nito, kabilang ang input, mga parameter ng Animator at laman ng storage. May halimbawa sa [Patakaran 0](#rule-0-never-trust-the-client).
2. Limitahan hangga't maaari ang saklaw. Maaaring basahin ng ibang script ang mga global na variable at tawagin ang mga global na function gamit ang `CallGlobalFunction`, kaya gumamit ng `local` gaya ng ipinaliliwanag sa [Patakaran 1](#rule-1-scope).
3. Iangkop sa aksiyon ang pagsusuri. Hindi kailangan ng validation kung pampaganda lamang ang epekto. Kung may ibinibigay na anumang may halaga, kailangang ibatay ang desisyon sa mapagkakatiwalaang impormasyon mula sa labas ng script. Walang ganoong mapagkukunan ang Lua sa client.

## Pagkakakilanlan at pagmamay-ari [#identity-and-ownership]

Sa paggawa ng allowlist o pagsusuri kung maaaring gawin ng may-ari ang isang aksiyon, gamitin ang `Player.UserID`. Maaaring magbago ang `Player.Username`, at mas madaling mapagkamalan ang isang username.

Upang sa may-ari lamang tumakbo ang partikular na logic sa avatar o prop, suriin ang mga global na `IsWornByMe` at `IsSpawnedByMe`. Naglalabas na ng exception ang mga operasyong para lamang sa may-ari, gaya ng `SetFlight`, `Respawn`, `SwitchAvatar` at pagsulat sa storage, kapag sinubukang gamitin ng ibang manlalaro. Sa bawat client lokal na isinasagawa ang mga pagsusuring ito, kaya maaaring laktawan ang mga ito ng binagong client.

## Pagpapanatili ng data sa pagitan ng mga session [#persistence]

Nasa plain JSON file na maaaring i-edit ng user ang `Storage.Public`. Naka-encrypt ang `Storage.Private`, ngunit nasa computer pa rin ng user ang file. Maaari lamang magsulat sa storage kung pag-aari ng lokal na manlalaro ang content, gaya ng inilalarawan sa [Storage](/lua/api/storage/). Dahil maaaring burahin, kopyahin o ibalik ng manlalaro ang sarili niyang mga file, walang bin na maaaring gamiting patunay.

## Mga impormasyong dapat manatili sa labas ng script [#what-never-goes-in-a-script]

Huwag kailanman maglagay sa code ng mga secret gaya ng key, token at password, dahil mababasa ang mga ito ng sinumang makapag-extract ng content bundle. Hindi rin nakatutulong ang obfuscation, gaya ng ipinapakita sa [Patakaran 0](#rule-0-never-trust-the-client).

Iwan din sa labas ng script ang anumang maaaring ikahiya ng may-akda kung malantad, gaya ng mga debug flag, nakatagong test mode o mga comment tungkol sa ibang tao.

## Mga paraang magagamit sa client [#what-does-work]

Para masuri kung tama ang code na inilagay ng manlalaro, ihambing ang hash ng input sa naka-save na hash. Sa ganitong paraan, hindi kailangang lumitaw sa script ang mismong code.

Panatilihing maliit ang input at limitahan ito sa mga tiyak na anyo. Mas madaling i-validate ang data kapag kakaunti ang anyong tinatanggap ng function.

Maglagay din ng rate limit para makontrol kung gaano kadalas tatakbo ang mga operasyong mabigat sa pagproseso, dahil maaaring tawagin ng ibang script ang anumang global na function.

## Patakaran 0. Mga panganib ng pagtitiwala sa client [#rule-0-never-trust-the-client]

:::caution
Maaaring baguhin ng isang determinadong umaatake ang sarili niyang client, kaya laging ipagpalagay na mababasa at mababago ng iba ang mga script na tumatakbo rito.
:::

Isang kilalang halimbawa ang paggamit ng keypad upang magbukas ng pinto.

### Direktang paglalagay ng code sa script [#the-wrong-way]

Sa maling paraang ito, direktang inilalagay ang code bilang constant sa script.

```lua
KEYCODE = "1234"

function Start()
    BoundObjects.Text.text = ""
end

-- Called by each key, for example through Script.CallGlobalFunction("Receive", "7")
function Receive(key)
    local t = BoundObjects.Text
    if key == "C" then
        t.text = ""
        BoundObjects.DoorHandle.enabled = false
        return
    end
    if key == "E" and t.text == KEYCODE then
        BoundObjects.DoorHandle.enabled = true
        t.text = ""
        return
    end
    t.text = t.text .. key
end
```

Mababasa ng sinumang makapag-extract ng content ang `KEYCODE`.

### Mga limitasyon ng obfuscation [#slightly-less-wrong]

Maaaring magmukhang mas ligtas ang constant kapag ginamitan ito ng obfuscation, gaya ng pagbuo ng `1234` mula sa mahabang sunod-sunod na kalkulasyon. Gayunman, mababasa pa rin ng manlalarong kayang magbago ng script ang constant dahil sapat nang magdagdag ng isang linya kasunod ng expression na ginamitan ng obfuscation.

```lua
print("KEYCODE=" .. tostring(KEYCODE))
```

May parehong limitasyon ang encryption dahil kailangang kasama rin sa script ang key.

### Paghahambing ng mga hash [#better-compare-hashes]

Mas mainam na i-save ang cryptographic hash ng code at kunin din ang hash ng ibingin ang dalawa. Dahil mga module lamang ng CVR ang nilo-load ng `require`, kailangang i-paste sa script ang isang hash library na nakasulat nang buo sa Lua, gaya ng isa sa mga hash module ng [plc](https://github.com/philanc/plc/tree/master).

```lua
-- Blake2b, 64 bytes, hex encoded
KEYCODE_BLAKE2B_HEX = "da77bd2a1d857d88b31de27536b81df7f005027d4f847667df13a0569b6048e0454ce9480827789547cc174060c4f388866ebb0209929b0de414cc9ac571c421"

local function checkCode(input)
    return blake2b_hex(input) == KEYCODE_BLAKE2B_HEX -- blake2b_hex comes from the pasted library
end
```

Nananatiling nakatago ang code sa mga nagbabasa ng script. Maaari pa ring laktawan ng binagong client ang pagsusuri at buksan ang pinto nang lokal, kaya anumang may halaga ay nangangailangan ng batayan bukod sa pagsusuri sa client.

## Patakaran 1. Saklaw [#rule-1-scope]

Maaaring tumawag ang ibang script sa mga global na function at magbasa ng mga global na variable, gaya ng inilalarawan sa [Lua Behaviour](/lua/api/lua-behaviour/). Gamitin ang `local` sa mga deklarasyong dapat manatili sa loob ng script.

```lua
-- Any script that has a reference to this behaviour can call this:
function IncrementMoney(amount)
    money = money + amount
end

-- Only code in this file can call this:
local function SaferIncrementMoney(amount)
    money = money + amount
end
```

Ugaliing limitahan ang bawat function at variable sa pinakamaliit na saklaw na kailangan nito.
