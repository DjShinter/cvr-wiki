---
title: "Pag-script sa Lua"
description: "Pinapatakbo ng ChilloutVR ang mga Lua script sa mga avatar, prop at world gamit ang binagong MoonSharp interpreter. Ikinakabit ang mga script gamit ang CVRLuaClientBehaviour component."
tags: [lua, overview]
sourceHash: "9eb49572f3dd"
---

Pinapatakbo ng ChilloutVR ang [Lua](https://lua.org/about.html) gamit ang binagong [MoonSharp](https://moonsharp.org) interpreter. Ikabit ang script sa avatar, prop o world gamit ang component na `CVRLuaClientBehaviour`. Patatakbuhin ito ng bawat client na maglo-load ng content.

Tumatakbo lang ang mga script kung pinili mo ang public-scripting o public-nightly na Steam branch. Sumusunod ang public-scripting sa stable release. Hindi nagpapatakbo ng mga Lua o WASM script ang default na public branch.

## Mga puwedeng gawin ng script

Tumatanggap ang script ng mga event gaya ng sa Unity (`Start`, `Update`, mga collision at iba pa) at mga event sa laro ng CVR, gaya ng pagsali ng manlalaro, pag-load ng avatar at pagbabago sa koneksiyon sa instance. Magagamit din nito ang mga global na API (`PlayerAPI`, `AvatarAPI`, `InstancesAPI`, `SpawnableAPI`, `WorldAPI`, `DebugAPI`), ang `Storage` para sa lokal na pagpapanatili ng data sa pagitan ng mga session, at ang mga Unity at CCK type na may wrapper na nilo-load mo gamit ang `require(...)`. Saklaw ang bawat miyembrong may wrapper ng pagsusuri ng access ayon sa apat na axis na ipinaliliwanag sa [Context at mga Pahintulot](/lua/api/context-and-permissions/).

Sa client lang tumatakbo ang mga script. Sariling kopya ang pinapatakbo ng bawat manlalaro, at walang Lua networking module sa kasalukuyang build ng laro.

*Lua* ang baybay ng pangalan, mula sa salitang Portuges na nangangahulugang buwan. Buong salita ito at walang pinaiikling pangalan.

## Dito ka magsimula

| Page | Saklaw |
| --- | --- |
| [Pagsisimula sa Lua](/lua/getting-started/) | I-set up ang VSCode para sa CCK project. |
| [Una Mong Script](/lua/hello-world/) | Magsulat ng script para sa prop na nagpi-print ng "Hello, world!" at i-upload ang prop. |
| [Reperensiya ng API](/lua/api/) | Mga global, event, binding at pahintulot. |
| [Gabay sa Seguridad](/lua/security/) | Kung ano ang kayang protektahan ng script sa client at kung saan ito may limitasyon. |
| [Paggawa ng Script sa Tulong ng AI](/lua/ai-assisted-authoring/) | Tiyaking totoong API ng laro lang ang ginagamit ng mga script na isinulat ng LLM. |

## Mga halimbawa at snippet

Sa [Mga Halimbawa](/lua/examples/) makikita ang mga kumpletong script, mula sa pag-cast ng ray at pagpapanatili ng data sa pagitan ng mga session hanggang sa paggawa ng mesh sa runtime. Sa [Mga Snippet](/lua/recipes/) naman makikita ang maiikling piraso ng code para sa mga karaniwang gawain. Nasa [Changelog](/lua/changelog/) ang mga pagbabago sa API sa bawat bersiyon ng laro.
