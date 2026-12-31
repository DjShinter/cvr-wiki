---
title: "Eksempler på Lua-skript"
description: "Komplette eksempelskript for Lua i ChilloutVR, med innholdstype, oppsett og fremgangsmåte for testing."
tags: [lua, example]
sourceHash: "6b0aeca5daaf"
---

Hvert eksempel inneholder et komplett skript for en `CVR Lua ClientBehaviour`, med nødvendig oppsett og hva du skal se etter når du tester det. Skriptene er skrevet for bestemte innholdstyper fordi tilgangen til funksjoner avhenger av om skriptet ligger på en avatar, en prop eller en verden ([Kontekst og tillatelser](/lua/api/context-and-permissions/) forklarer hvorfor). Les derfor merknadene før du bruker et skript i en annen sammenheng.

| Eksempel | Innhold | Funksjon |
|---------|---------|--------------|
| [Roterende kube](/lua/examples/funny-cube/) | Prop | Roterer en prop rundt en tilfeldig akse og flytter den. |
| [Deaktivering av GameObject i hjemmeinstansen](/lua/examples/instances-disable-go-in-home/) | Alle | Skjuler et objekt mens du er i hjemmeinstansen din. |
| [Teleportering ut av vannet](/lua/examples/player-teleport-away-from-water/) | Verden | Teleporterer spilleren når hele kroppen er under vann. |
| [Oppskyting med tommel opp](/lua/examples/player-thumbs-up-launch/) | Verden | Skyter spilleren oppover når begge hendene viser tommel opp. |
| [Raycast fra synspunktet](/lua/examples/viewpoint-raycast/) | Avatar | Gjør en raycast fra synspunktet til spilleren som bruker avataren. |
| [Profil- og avatarbilder](/lua/examples/player-profile-picture/) | Alle | Viser profil- og avatarbildet ditt på to plan. |
| [Varig lagring](/lua/examples/persistence/) | Verden | Lagrer og laster inn innstillinger og framdrift på spillerens maskin. |
| [Meshgenerering under kjøring (vinglete kube)](/lua/examples/runtime-mesh-gen/) | Verden | Bygger og animerer en mesh fra kode. |
| [Egendefinerte hendelser til et skript](/lua/examples/sending-events-to-a-script/) | Alle | Kaller en funksjon i et annet skript. |

Test eksemplene ved å laste opp innholdet med CCK og laste det inn i spillet på grenen public-scripting eller public-nightly. Utskrifter fra `print` og feil i skriptet vises i Lua-konsollen i hovedmenyen og i `Player.log`. Et skript som stopper med feil, forblir stoppet til du setter ut proppen på nytt, laster inn avataren på nytt eller går inn i verdenen igjen.
