---
title: "Mga Halimbawang Lua Script"
description: "Mga kumpletong halimbawang script sa Lua para sa ChilloutVR, kasama ang angkop na uri ng content, pag-set up at paraan ng pag-test sa bawat isa."
tags: [lua, example]
sourceHash: "6b0aeca5daaf"
---

Ang bawat halimbawa ay isang kumpletong script para sa `CVR Lua ClientBehaviour`, kasama ang kinakailangang pag-set up at ang mga dapat obserbahan sa pag-test. Para sa partikular na uri ng content ang bawat script dahil nakadepende sa kinalalagyan nito (avatar, prop o world) ang mga pinapayagang gawin ng script (ipinaliliwanag ito sa [Context at mga Pahintulot](/lua/api/context-and-permissions/)). Suriin muna ang mga tala bago gamitin ang script sa ibang uri ng content.

| Halimbawa | Uri ng content | Gamit |
|---------|---------|--------------|
| [Kakaibang Cube](/lua/examples/funny-cube/) | Prop | Pagpapaikot at paglilipat ng prop sa random na axis. |
| [Pag-disable ng GameObject sa Home Instance](/lua/examples/instances-disable-go-in-home/) | Anuman | Pagtatago ng object habang nasa sariling home instance ang lokal na manlalaro. |
| [Mag-teleport Paalis sa Tubig](/lua/examples/player-teleport-away-from-water/) | World | Pag-teleport sa manlalaro kapag ganap na nakalubog sa tubig. |
| [Paglunsad sa Manlalaro Gamit ang Thumbs Up](/lua/examples/player-thumbs-up-launch/) | World | Paglunsad sa manlalaro paitaas kapag parehong naka-thumbs up ang mga kamay. |
| [Raycast mula sa Viewpoint](/lua/examples/viewpoint-raycast/) | Avatar | Pag-raycast mula sa viewpoint ng gumagamit ng avatar. |
| [Larawan sa Profile at Larawan ng Avatar](/lua/examples/player-profile-picture/) | Anuman | Pagpapakita ng sariling larawan sa profile at larawan ng avatar sa dalawang plane. |
| [Pagpapanatili ng Data sa Pagitan ng mga Session](/lua/examples/persistence/) | World | Pag-save at pag-load ng mga setting at progreso sa computer ng manlalaro. |
| [Paggawa ng Mesh sa Runtime (Umaalog na Cube)](/lua/examples/runtime-mesh-gen/) | World | Paggawa at pag-animate ng mesh gamit ang code. |
| [Pagpapadala ng mga Custom Event sa Script](/lua/examples/sending-events-to-a-script/) | Anuman | Pagtawag sa isang function ng ibang script. |

Para masubukan ang alinman sa mga ito, i-upload ang content gamit ang CCK at i-load ito sa laro sa branch na public-scripting o public-nightly. Makikita ang output ng `print` ng script at ang mga error sa Lua console ng main menu at sa `Player.log`. Kapag huminto ang script dahil sa error, mananatili itong nakahinto hanggang i-respawn ang prop, i-reload ang avatar o muling sumali sa world.
