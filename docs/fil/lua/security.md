---
title: "Gabay sa Seguridad para sa mga Creator"
description: "Modelo ng banta at mga patakaran sa pagdisenyo ng Lua script sa ChilloutVR upang hindi umasa sa client, malimitahan ang saklaw at manatili sa labas ng script ang mga secret."
tags: [lua, security]
sourceHash: "12e5c9537102"
---

Natatanggap ng bawat client ang script bilang plain text at pinapatakbo ito sa hardware na kontrolado ng manlalaro. Dahil dito, walang maitatagong secret ang script at hindi nito mapagkakatiwalaan ang sarili nitong state. Pinipigilan ng laro ang mga script na mag-access ng file at network, pati ang karamihan sa mga pagbabago sa content ng ibang manlalaro. Hindi maaaring baguhin ng script ang mga property ng mga object sa labas ng sarili nitong content, at ganoon din ang limitasyon ng karamihan sa mga method na may binabago. May ilang gumagana pa rin sa ibang content, gaya ng pagpapatugtog ng `AudioSource`, pagtulak sa `Rigidbody`, pagbabago ng material gamit ang `renderer.material` at pagtawag o pagpapahinto sa ibang script (tingnan ang [Patakaran 1](#rule-1-scope)). Maaari pa ring malantad ang data o mapagtiwalaan ang maling value dahil sa mismong disenyo ng script.

## Modelo ng banta [#threat-model]

Kasama sa avatar, prop o world ang script, kaya natatanggap ng bawat client na naglo-load ng content ang bawat byte nito, patakbuhin man ng client ang script o hindi. Nasa memory na kontrolado ng manlalaro ang lahat ng variable, kaya maaari niyang basahin o baguhin ang mga ito o palitan ang buong script. Walang Lua networking sa kasalukuyang build ng laro, kaya walang channel sa pagitan ng mga client upang masuri ang isang client gamit ang iba.

Tatlong patakaran ang nagmumula rito. Huwag kailanman magtiwala sa client. Ituring na maaaring pekein ang anumang iniuulat ng client (input, mga parameter ng Animator, laman ng storage), gaya ng ipinapakita sa [Patakaran 0](#rule-0-never-trust-the-client). Limitahan hangga't maaari ang saklaw. Mababasa ng ibang script ang mga global na variable at matatawag nito ang mga global na function, kaya gumamit ng `local` (tingnan ang [Patakaran 1](#rule-1-scope)). Iangkop sa aksiyon ang pagsusuri. Hindi kailangan ng validation kung pampaganda lamang ang epekto, pero kung may ibinibigay na anumang may halaga, kailangang ibatay ang desisyon sa mapagkakatiwalaang impormasyon mula sa labas ng script. Walang ganoong mapagkukunan ang Lua sa client.

## Pagkakakilanlan at pagmamay-ari [#identity-and-ownership]

Para sa mga allowlist at pagsusuri kung maaaring gawin ng may-ari ang isang aksiyon, gamitin ang `Player.UserID` sa halip na `Player.Username`. Maaaring magbago ang username at mas madali itong mapagkamalan.

Upang sa may-ari lamang tumakbo ang logic ng avatar at prop, panatilihing naka-on ang toggle ng component para sa pagpapatakbo ng script, upang ang gumagamit lamang ng avatar o nag-spawn ng prop ang magpatakbo nito. Kung naka-off ang toggle, suriin ang mga global na `IsWornByMe` at `IsSpawnedByMe`. Naglalabas na ng error ang mga tawag na para lamang sa may-ari, gaya ng `SetFlight`, `Respawn`, `SwitchAvatar` at pagsulat sa storage, kapag ibang manlalaro ang gumamit nito (tingnan ang [Context at mga Pahintulot](/lua/api/context-and-permissions/)). Lokal na isinasagawa ng bawat client ang mga pagsusuring ito, kaya maaaring laktawan ang mga ito ng binagong client.

## Pagpapanatili ng data sa pagitan ng mga session [#persistence]

Ang `Storage.Public` ay isang plain JSON file na maaaring i-edit ng user. Naka-encrypt ang `Storage.Private`, pero nasa computer pa rin ito ng user. Maaari lamang magsulat sa storage kung pag-aari ng lokal na manlalaro ang content (tingnan ang [Storage](/lua/api/storage/)). Huwag ituring na patunay ng anuman ang alinmang bin dahil maaaring burahin, kopyahin o ibalik ng manlalaro ang sarili niyang mga file.

## Mga impormasyong dapat manatili sa labas ng script [#what-never-goes-in-a-script]

Huwag kailanman direktang maglagay sa script ng mga secret (key, token, password) dahil mababasa ang mga ito ng sinumang makapag-extract ng content bundle. Hindi rin nakatutulong ang obfuscation, gaya ng ipinapakita sa [Patakaran 0](#rule-0-never-trust-the-client).

Iwan din sa labas ng script ang anumang maaaring ikahiya ng may-akda kung malantad, gaya ng mga debug flag, nakatagong test mode o mga comment tungkol sa ibang tao.

## Mga paraang magagamit sa client [#what-does-work]

Para sa pagsusuri kung tama ang code na inilagay ng manlalaro, gumamit ng hash. Ihambing ang hash ng input sa naka-save na hash upang hindi kailanman lumitaw sa script ang mismong code.

Panatilihing maliit ang input at limitahan ito sa mga tiyak na anyo. Mas madaling i-validate ang data kapag kakaunti ang anyong tinatanggap ng function.

Maglagay din ng limitasyon sa dalas ng paggamit. Maaaring tawagin ng ibang script ang anumang global na function, kaya limitahan kung gaano kadalas tatakbo ang mga operasyong mabigat sa pagproseso. May limitasyon ding 1 segundo ang bawat tawag sa script. Hihinto ang script kapag lumampas dito, kaya maaaring gamitin upang pahintuin ang script ang function na may loop sa input na ibinigay ng tumatawag dito.

## Patakaran 0. Mga panganib ng pagtitiwala sa client [#rule-0-never-trust-the-client]

:::caution
Maaaring baguhin ng isang determinadong umaatake ang sarili niyang client. Laging ipagpalagay na mababasa at mababago ng ibang tao ang mga script na tumatakbo sa client.
:::

Isang karaniwang halimbawa ang keypad na nagbubukas ng pinto.

### Direktang paglalagay ng code sa script [#the-wrong-way]

Sa simpleng paraang ito, direktang inilalagay ang code bilang constant sa script.

```lua
KEYCODE = "1234"

function Start()
    BoundObjects.Text.text = ""
end

-- Called by each key's script, for example BoundObjects.Keypad.CallGlobalFunction("Receive", "7")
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

Maaaring magmukhang mas ligtas ang constant kapag ginamitan ito ng obfuscation, halimbawa sa pagbuo ng `1234` mula sa mahabang sunod-sunod na kalkulasyon, pero hindi talaga ito mas ligtas. Sapat nang magdagdag ang manlalarong kayang baguhin ang script ng isang linya pagkatapos ng expression na ginamitan ng obfuscation.

```lua
print("KEYCODE=" .. tostring(KEYCODE))
```

May parehong problema ang encryption dahil kailangang nasa script din ang key.

### Paghahambing ng mga hash [#better-compare-hashes]

I-save ang cryptographic hash ng code at kunin ang hash ng input bago paghambingin ang dalawa. Dahil mga module lamang ng laro ang nilo-load ng `require`, kailangang i-paste sa script ang implementation ng hash na nakasulat nang buo sa Lua. Pumili ng nakasulat para sa Lua 5.2 na gumagamit ng library na `bit32` dahil hindi sinusuportahan ng interpreter ang mga bitwise operator ng Lua 5.3.

```lua
-- Blake2b, 64 bytes, hex encoded
KEYCODE_BLAKE2B_HEX = "da77bd2a1d857d88b31de27536b81df7f005027d4f847667df13a0569b6048e0454ce9480827789547cc174060c4f388866ebb0209929b0de414cc9ac571c421"

local function checkCode(input)
    return blake2b_hex(input) == KEYCODE_BLAKE2B_HEX -- blake2b_hex comes from the pasted library
end
```

Nananatiling nakatago ang code sa mga nagbabasa ng script. Maaari pa ring laktawan ng binagong client ang pagsusuri at buksan ang pinto nang lokal, kaya hindi dapat umasa sa pagsusuri lamang sa client ang anumang may halaga.

## Patakaran 1. Saklaw [#rule-1-scope]

Maaaring tawagin ng anumang script na may reference sa `CVR Lua ClientBehaviour` ang mga global na function nito, basahin ang mga global na variable nito, kunin ang mismong global na table nito gamit ang `Globals` at tuluyan itong pahintuin gamit ang `Crash` o `Destroy` (tingnan ang [Lua Behaviour](/lua/api/lua-behaviour/)). Walang pagsusuri kung kaninong content kabilang ang script na tumatawag, kaya saklaw din nito ang mga script sa avatar, prop at world ng ibang manlalaro, dahil gumagana ang paghahanap ng component sa anumang object na maa-access ng script. Kailangan ng `local` ang anumang dapat manatili sa loob ng script.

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

Ugaliing limitahan ang bawat function at variable sa pinakamaliit na saklaw na kailangan nito, at suriin ang type at range ng bawat argument na tinatanggap ng global na function. Dahil maaaring pahintuin ng ibang script ang script, idisenyo ito upang manatili sa ligtas na state ang content kapag huminto ang script, halimbawa, isang pintong nananatiling nakasara.
