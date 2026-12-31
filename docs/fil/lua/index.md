---
title: "Pag-script sa Lua"
description: "Pinapatakbo ng ChilloutVR sa binagong MoonSharp interpreter ang mga Lua script na ikinakabit sa avatar, prop at world gamit ang CVR Lua ClientBehaviour."
tags: [lua, overview]
sourceHash: "3cf935876c5e"
---

Pinapatakbo ng ChilloutVR ang mga script na [Lua](https://lua.org/about.html) gamit ang binagong bersiyon ng interpreter na [MoonSharp](https://www.moonsharp.org/). Gumawa ng `.lua` file, ikabit ito sa avatar, prop o world gamit ang component na `CVR Lua ClientBehaviour` at i-upload ang content gamit ang CCK. Angkop ang Lua sa mga simpleng behaviour na tumutugon sa mga manlalaro at event, gaya ng pintong nabubuksan ng may-ari nito, prop na sumusunod sa manlalaro o world na nagtatanda ng setting.

## Saklaw ng pagpapatakbo ng script [#where-scripts-run]

Tumatakbo lamang ang mga script para sa mga manlalarong kusang pumili sa Steam ng public-scripting (ang branch na sumusunod sa stable release) o public-nightly. Tinatanggal ng default na public branch ang mga Lua component sa lahat ng content, kaya tiyaking gumagana pa rin ang content kahit walang script.

Sariling kopya ng script ang pinapatakbo ng bawat manlalaro sa sariling computer. Walang Lua networking sa kasalukuyang build ng laro, kaya hindi makakapag-ugnayan ang mga kopya sa iba't ibang computer. Depende sa uri ng content kung sinong manlalaro ang magpapatakbo ng script.

| Content | Nagpapatakbo ng script |
| --- | --- |
| Avatar | Bilang default, ang gumagamit lamang ng avatar. I-off ang "Run only for Avatar's Wearer" sa component upang tumakbo ang script sa bawat client na naglo-load ng avatar. |
| Prop | Bilang default, ang nag-spawn lamang ng prop. I-off ang "Run only for Prop's Spawner" upang tumakbo ang script sa bawat client na naglo-load ng prop. |
| World | Bawat manlalaro sa world. |

Maaari ding harangin ng mga manlalaro ang mga script ng avatar at prop gamit ang filter na Scripts sa mga setting ng content filter. Bilang default, mga script lamang sa content na ginagamit o ini-spawn ng mga kaibigan ang tumatakbo, at itinuturing na content ng kaibigan ang sariling content ng lokal na manlalaro. Hindi maaaring harangin sa ganitong paraan ang mga script ng world. Nasa [Context at mga Pahintulot](/lua/api/context-and-permissions/) ang mga detalye.

## Mga kakayahan ng script [#what-a-script-can-do]

Nagdedeklara ang script ng mga function na tinatawag ng laro para sa mga event ng Unity gaya ng `Start`, `Update` at mga collision, at mga event sa laro gaya ng pagsali ng manlalaro, pag-load ng avatar o pagbabago sa koneksiyon sa instance. Sa loob ng mga function, magagamit ang mga global na API ng laro (`PlayerAPI`, `AvatarAPI`, `InstancesAPI`, `SpawnableAPI`, `WorldAPI`, `DebugAPI`), ang `Storage` para sa lokal na pagpapanatili ng data sa pagitan ng mga session at ang mga type ng Unity at CCK na nilo-load gamit ang `require(...)`.

Mababasa ng script ang halos lahat ng nasa scene. Maaari lamang nitong itakda ang mga property ng mga object sa sarili nitong content. Ganoon din ang limitasyon ng karamihan sa mga method na may binabago, pero may ilang gumagana rin sa ibang content, gaya ng `AudioSource.Play`, `Rigidbody.AddForce`, pagbabago ng material gamit ang `renderer.material` at pagtawag sa ibang script. Ang ilang tawag ay para lamang sa may-ari ng content o sa isang uri ng content. Naglalabas ng error ang bawal na tawag at humihinto ang script. Walang mensaheng ipinapakita sa mga manlalaro tungkol dito. Makikita ang error sa log ng laro o sa Lua console sa Main Menu.

Hindi masasagap ng mga script ang mga error dahil hindi magagamit ang `pcall` at `xpcall`, kaya suriin muna ang mga value (halimbawa, gamit ang `IsValid`) bago gamitin ang mga ito. Mananatiling nakahinto ang script hanggang sa muling ma-load ang content. Sumusunod ang interpreter sa Lua 5.2, kaya gamitin ang library na `bit32` sa halip na ang mga bitwise operator ng Lua 5.3. Nakalista sa [Mga Global](/lua/api/globals#standard-library) ang mga magagamit sa standard library.

*Lua* ang baybay ng pangalan, mula sa salitang Portuges para sa buwan. Hindi ito acronym.

## Mga unang sanggunian [#start-here]

| Pahina | Saklaw |
| --- | --- |
| [Pagsisimula sa Lua](/lua/getting-started/) | Pag-set up ng VSCode para sa CCK project. |
| [Hello World sa Lua](/lua/hello-world/) | Pagsulat ng script para sa prop na nagpi-print ng "Hello, world!", pag-upload at pag-test nito. |
| [Reperensiya ng Lua API](/lua/api/) | Mga global, event, API ng laro, binding at pahintulot. |
| [Gabay sa Seguridad para sa mga Creator](/lua/security/) | Saklaw at mga limitasyon ng proteksiyong kayang ibigay ng script sa client. |
| [Paggawa ng Script sa Tulong ng AI](/lua/ai-assisted-authoring/) | Pagtitiyak na aktuwal na API lamang ang ginagamit ng mga script na binuo ng LLM. |

## Mga halimbawa at snippet [#examples-and-recipes]

Nasa [Mga Halimbawang Lua Script](/lua/examples/) ang mga kumpletong script kasama ang mga tagubilin sa pag-set up, mula sa raycast at pagpapanatili ng data sa pagitan ng mga session hanggang sa pagbuo ng mesh sa runtime. Ang [Mga Snippet](/lua/recipes/) naman ay maiikling halimbawa ng code para sa mga karaniwang gawain. Nakalista sa [Changelog](/lua/changelog/) ang mga pagbabago sa API sa pagitan ng mga bersiyon ng laro.
