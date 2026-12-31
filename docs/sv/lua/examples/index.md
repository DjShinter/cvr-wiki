---
title: "Exempelskript i Lua"
description: "Kompletta exempelskript i Lua för ChilloutVR, med uppgift om innehållstyp, konfiguration och hur varje skript testas."
tags: [lua, example]
sourceHash: "6b0aeca5daaf"
---

Varje exempel innehåller ett komplett skript för komponenten `CVR Lua ClientBehaviour`, med den konfiguration som behövs och vad som ska synas vid testning. Skripten är skrivna för en viss innehållstyp eftersom tillåtna åtgärder beror på om skriptet ligger på en avatar, en prop eller i en värld (se [Kontext och behörigheter](/lua/api/context-and-permissions/)). Läs därför anvisningarna innan ett exempel återanvänds i ett annat sammanhang.

| Exempel | Innehåll | Vad skriptet gör |
|---------|---------|--------------|
| [Kub med slumpmässig rörelse](/lua/examples/funny-cube/) | Prop | Roterar en prop kring en slumpmässigt vald axel och flyttar den. |
| [Inaktivering av ett GameObject i hemvärldsinstansen](/lua/examples/instances-disable-go-in-home/) | Alla | Döljer ett objekt medan spelaren befinner sig i sin hemvärldsinstans. |
| [Teleportering ur vatten](/lua/examples/player-teleport-away-from-water/) | Värld | Teleporterar spelaren när spelaren är helt under vatten. |
| [Skjut spelaren uppåt med tummarna upp](/lua/examples/player-thumbs-up-launch/) | Värld | Skjuter spelaren uppåt vid tummen upp med båda händerna. |
| [Stråltest från vypunkten](/lua/examples/viewpoint-raycast/) | Avatar | Utför ett stråltest från vypunkten för spelaren som bär avataren. |
| [Profilbild och avatarbild](/lua/examples/player-profile-picture/) | Alla | Visar spelarens profilbild och avatarbild på två plan. |
| [Lokal lagring mellan körningar](/lua/examples/persistence/) | Värld | Sparar och läser in inställningar och framsteg på spelarens dator. |
| [Skapa en mesh vid körtid (en vajande kub)](/lua/examples/runtime-mesh-gen/) | Värld | Skapar och animerar en mesh med kod. |
| [Skicka egna händelser till ett skript](/lua/examples/sending-events-to-a-script/) | Alla | Anropar en funktion i ett annat skript. |

För att testa exemplen, ladda upp innehållet med CCK och läs in det i spelet på grenen public-scripting eller public-nightly. Skriptets utskrifter med `print` och eventuella fel visas i huvudmenyns Lua-konsol och i `Player.log`. Ett skript som avbryts på grund av ett fel förblir stoppat tills propen spawnas igen, avataren läses in på nytt eller spelaren ansluter till världen igen.
