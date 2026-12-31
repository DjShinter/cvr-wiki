---
title: "Lua-voorbeeldscripts"
description: "Volledige Lua-voorbeeldscripts voor ChilloutVR, met per voorbeeld het contenttype, de configuratie en de testprocedure."
tags: [lua, example]
sourceHash: "6b0aeca5daaf"
---

Elk voorbeeld bevat een volledig script voor een `CVR Lua ClientBehaviour`, met de vereiste configuratie en het verwachte gedrag tijdens een test. De voorbeelden zijn geschreven voor een specifiek contenttype, omdat de mogelijkheden van een script afhangen van de vraag of het op een avatar, prop of wereld staat ([Context en rechten](/lua/api/context-and-permissions/) legt uit waarom). Lees daarom de toelichting voordat een script in andere content wordt hergebruikt.

| Voorbeeld | Content | Werking |
|---------|---------|--------------|
| [Kubus met wisselende draaias](/lua/examples/funny-cube/) | Prop | Laat een prop om een willekeurige as draaien en verplaatst deze. |
| [Inactief GameObject in de thuisinstantie](/lua/examples/instances-disable-go-in-home/) | Alle typen | Verbergt een object zolang de speler zich in de eigen thuisinstantie bevindt. |
| [Teleportatie uit het water](/lua/examples/player-teleport-away-from-water/) | Wereld | Teleporteert de speler wanneer die volledig onder water is. |
| [Lancering met twee opgestoken duimen](/lua/examples/player-thumbs-up-launch/) | Wereld | Lanceert de speler omhoog bij twee duimen omhoog. |
| [Raycast vanuit het kijkpunt](/lua/examples/viewpoint-raycast/) | Avatar | Voert een raycast uit vanaf het kijkpunt van de speler die de avatar draagt. |
| [Profiel- en avatarafbeelding van de lokale speler](/lua/examples/player-profile-picture/) | Alle typen | Toont de eigen profiel- en avatarafbeelding op twee vlakken. |
| [Permanente lokale opslag](/lua/examples/persistence/) | Wereld | Bewaart instellingen en voortgang op de computer van de speler en laadt deze opnieuw. |
| [Meshgeneratie tijdens het uitvoeren (wiebelende kubus)](/lua/examples/runtime-mesh-gen/) | Wereld | Maakt en animeert een mesh vanuit code. |
| [Eigen gebeurtenissen tussen scripts](/lua/examples/sending-events-to-a-script/) | Alle typen | Roept een functie aan op een ander script. |

Upload de content met de CCK en laad deze in het spel op de branch public-scripting of public-nightly om een voorbeeld te testen. De uitvoer van `print` en foutmeldingen van het script verschijnen in de Lua-console van het hoofdmenu en in `Player.log`. Een script dat door een fout is gestopt, blijft gestopt totdat de prop respawnt, de avatar opnieuw wordt geladen of de speler opnieuw de wereld betreedt.
