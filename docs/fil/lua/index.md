---
title: "Pag-script sa Lua"
description: "Pinapatakbo ng ChilloutVR sa binagong MoonSharp interpreter ang mga Lua script na ikinakabit sa avatar, prop at world gamit ang CVRLuaClientBehaviour."
tags: [lua, overview]
sourceHash: "9eb49572f3dd"
---

Pinapatakbo ng ChilloutVR ang [Lua](https://lua.org/about.html) gamit ang binagong bersiyon ng interpreter na [MoonSharp](https://moonsharp.org). Kapag ikinabit ang script sa avatar, prop o world gamit ang `CVRLuaClientBehaviour`, pinapatakbo ito ng bawat client na naglo-load ng content.

Tumatakbo lamang ang mga script para sa mga manlalarong pumili sa Steam ng public-scripting (ang branch na sumusunod sa stable release) o public-nightly. Hindi nagpapatakbo ng mga Lua o WASM script ang default na public branch.

## Mga kakayahan ng script [#what-a-script-can-do]

Tumatanggap ang script ng mga event na gaya ng sa Unity (`Start`, `Update`, mga collision at iba pa) at mga event sa CVR, gaya ng pagsali ng manlalaro, pag-load ng avatar at pagbabago sa koneksiyon sa instance. Magagamit ng script ang mga global na API (`PlayerAPI`, `AvatarAPI`, `InstancesAPI`, `SpawnableAPI`, `WorldAPI`, `DebugAPI`) at ang `Storage` para mapanatili nang lokal ang data sa pagitan ng mga session. Maaari ring mag-load ng mga type ng Unity at CCK na may wrapper gamit ang `require(...)`. Ang access sa bawat member ng mga wrapper ay nakabatay sa apat na axis ng pahintulot na ipinaliliwanag sa [Context at mga Pahintulot](/lua/api/context-and-permissions/).

Sa client lamang tumatakbo ang mga script, kaya sariling kopya ang pinapatakbo ng bawat manlalaro. Walang Lua module para sa networking sa kasalukuyang build ng laro.

*Lua* ang baybay ng pangalan, mula sa salitang Portuges para sa buwan. Hindi ito acronym.

## Mga unang sanggunian [#start-here]

| Pahina | Saklaw |
| --- | --- |
| [Pagsisimula sa Lua](/lua/getting-started/) | Pag-set up ng VSCode para sa CCK project. |
| [Hello World sa Lua](/lua/hello-world/) | Pagsulat ng "Hello, world!" na script para sa prop at pag-upload ng prop. |
| [Reperensiya ng Lua API](/lua/api/) | Mga global, mga event, mga binding at mga pahintulot. |
| [Gabay sa Seguridad para sa mga Creator](/lua/security/) | Saklaw at mga limitasyon ng proteksiyong kayang ibigay ng script sa client. |
| [Paggawa ng Script sa Tulong ng AI](/lua/ai-assisted-authoring/) | Pagtiyak na aktuwal na API lamang ang ginagamit ng mga script na binuo ng LLM. |

## Mga halimbawa at snippet [#examples-and-recipes]

Nasa [Mga Halimbawang Lua Script](/lua/examples/) ang mga kumpletong script, mula sa raycast at pagpapanatili ng data sa pagitan ng mga session hanggang sa pagbuo ng mesh sa runtime. Ang [Mga Snippet](/lua/recipes/) naman ay naglalaman ng maiikling halimbawa ng code para sa mga karaniwang gawain. Nakalista sa [Changelog](/lua/changelog/) ang mga pagbabago sa API sa pagitan ng mga bersiyon ng laro.
