---
title: "Gabay sa Seguridad para sa mga Creator"
description: "Threat model at mga patakaran sa paggawa ng ChilloutVR Lua script. Huwag magtiwala sa client, limitahan ang saklaw, at huwag magsama ng mga secret sa script."
tags: [lua, security]
sourceHash: "597a856c13e2"
---

Natatanggap ng bawat client ang script mo bilang plain text at pinapatakbo ito sa hardware na kontrolado ng manlalaro. Ibig sabihin, di kayang magtago ng secret ang script, at di rin nito mapagkakatiwalaan ang sarili nitong state. Pinipigilan ng runtime na makalabas sa sandbox ang mga script, pero puwede pa ring may tumagas na data dahil sa pagkakagawa ng script mo.

## Threat model

Pinapatakbo ng CVR ang Lua sa client gamit ang [MoonSharp](https://moonsharp.org). Sinusuri ang access ayon sa apat na axis na inilalarawan sa [Context at mga Pahintulot](/lua/api/context-and-permissions/). Natatanggap ng bawat client na naglo-load ng content mo ang bawat byte ng script. Nasa memory na kontrolado ng manlalaro ang bawat variable, kaya puwede niya itong basahin o baguhin. Puwede pa nga niyang palitan ang buong script. Wala ring Lua networking module sa kasalukuyang build ng laro, kaya wala kang ibang channel na maaasahan para mag-usap ang mga script sa magkakaibang client.

Sundin ang mga patakarang ito sa paggawa ng script.

1. Huwag magtiwala sa client. Ipagpalagay na puwedeng pekein ang anumang iniuulat ng client, gaya ng input, mga parameter ng Animator at laman ng storage. May halimbawa sa [Patakaran 0](#rule-0-never-trust-the-client).
2. Gawing pinakamaliit hangga't maaari ang saklaw. Nababasa ng ibang script ang mga global mo at natatawag nila ang mga global na function mo gamit ang `CallGlobalFunction`, kaya gumamit ng `local`. Tingnan ang [Patakaran 1](#rule-1-scope).
3. Itugma ang pagsusuri sa aksiyon. Di kailangan ng validation ang epektong pampaganda lang. Pero kung may ibinibigay kang mahalaga, kailangan mong ibatay ang desisyon sa mapagkakatiwalaang data mula sa labas ng script. Walang ganoong mapagkukunan ang Lua sa client.

## Pagkakakilanlan at pagmamay-ari

Gamitin ang `Player.UserID` sa halip na `Player.Username` para sa mga allowlist at sa mga pagsusuri kung may pahintulot ang may-ari na gawin ang isang bagay. Puwedeng magbago ang username at mas madali itong mapagkamalan.

Para patakbuhin ang logic sa avatar o prop para sa may-ari lang, suriin ang mga global na `IsWornByMe` at `IsSpawnedByMe`. Nagti-throw na ng exception ang mga API na para lang sa may-ari, gaya ng `SetFlight`, `Respawn`, `SwitchAvatar` at pagsulat sa storage, kapag tinawag ng ibang tao. Tandaan na lokal na ginagawa ng bawat client ang mga pagsusuring ito, at puwedeng laktawan ang mga iyon sa binagong client.

## Persistence

Plain JSON file ang `Storage.Public`, at puwede itong i-edit ng user. Naka-encrypt ang `Storage.Private`, pero nasa computer pa rin ito ng user. Puwede lang magsulat kapag pag-aari ng lokal na manlalaro ang content (tingnan ang [Storage](/lua/api/storage/)). Huwag gamiting patunay ang alinmang bin dahil puwedeng i-delete, kopyahin o ibalik ng manlalaro ang sarili niyang mga file.

## Mga bawal ilagay sa script

Huwag direktang maglagay ng mga secret sa code, gaya ng mga key, token at password. Mababasa ang mga iyon ng sinumang makapag-extract ng content bundle. Wala ring maitutulong ang obfuscation, gaya ng ipinapakita sa [Patakaran 0](#rule-0-never-trust-the-client).

Alisin din ang anumang ikahihiya mo kung kumalat, gaya ng mga debug flag, nakatagong test mode o mga comment tungkol sa ibang tao.

## Mga puwedeng gawin

Gumamit ng mga hash para masuri kung tama ang code na inilagay ng manlalaro. Ikumpara ang hash ng input sa naka-save na hash para di mo kailangang ilagay sa script ang mismong code.

Limitahan ang laki ng input at itakda nang maaga ang mga format na tatanggapin mo. Mas madaling i-validate ang data kung kaunti lang ang mga format na tinatanggap ng function.

Maglagay din ng rate limit. Puwedeng tumawag ang ibang script sa anumang global na function, kaya limitahan kung gaano kadalas puwedeng patakbuhin ang mabibigat na operasyon.

## Rule 0. Never trust the client

:::caution
Kayang baguhin ng isang determinadong attacker ang sarili niyang client. Laging ipagpalagay na puwedeng basahin at baguhin ng mga tao ang mga script na tumatakbo sa client.
:::

Karaniwang halimbawa ang keypad na nagbubukas ng pinto.

### Maling paraan

Sa pinakasimpleng bersiyon, nakalagay mismo sa script ang code bilang constant.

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

### Mas tago pero mababasa pa rin

Mukhang mas ligtas kapag itinago mo ang constant gamit ang obfuscation, gaya ng pagbuo sa `1234` mula sa mahabang serye ng mga kalkulasyon. Makikita pa rin ito ng manlalarong kayang magbago ng script. Kailangan lang niyang magdagdag ng isang linya pagkatapos ng expression na na-obfuscate.

```lua
print("KEYCODE=" .. tostring(KEYCODE))
```

Ganoon din ang problema sa encryption dahil kailangan ding nasa script ang key.

### Mas maayos na paraan ang pagkumpara ng mga hash

Mag-save ng cryptographic hash ng code, at kunin ang hash ng input bago ikumpara ang dalawa. Mga CVR module lang ang nilo-load ng `require`, kaya kailangan mong mag-paste ng hash library na puro Lua sa script mo. Puwede mong gamitin ang isa sa mga hash module sa [plc](https://github.com/philanc/plc/tree/master).

```lua
-- Blake2b, 64 bytes, hex encoded
KEYCODE_BLAKE2B_HEX = "da77bd2a1d857d88b31de27536b81df7f005027d4f847667df13a0569b6048e0454ce9480827789547cc174060c4f388866ebb0209929b0de414cc9ac571c421"

local function checkCode(input)
    return blake2b_hex(input) == KEYCODE_BLAKE2B_HEX -- blake2b_hex comes from the pasted library
end
```

Nakatago ang mismong code sa mga nagbabasa ng script. Puwede pa ring laktawan ng binagong client ang pagsusuri at buksan ang pinto nang lokal. Kaya kung may mahalagang nakataya, huwag umasa sa pagsusuri sa client lang.

## Rule 1. Scope

Puwedeng tawagin ng ibang script ang mga global na function mo at basahin ang mga global na variable mo, gaya ng paliwanag sa [Lua Behaviour](/lua/api/lua-behaviour/). Gamitin ang `local` sa anumang dapat manatili sa loob ng script mo.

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

Ugaliing ibigay sa bawat function at variable ang pinakamaliit na saklaw na kailangan nito.
