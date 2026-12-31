---
title: "Eksempler på Lua-scripts"
description: "Komplette Lua-eksempler til ChilloutVR med oplysninger om indholdstype, opsætning og test for hvert script."
tags: [lua, example]
sourceHash: "6b0aeca5daaf"
---

Hvert eksempel indeholder et komplet script til en `CVR Lua ClientBehaviour`-komponent, den nødvendige opsætning og en beskrivelse af, hvad du skal se efter under testen. Hvert script er skrevet til en bestemt indholdstype, fordi dets tilladelser afhænger af, om det sidder på en avatar, en prop eller i en verden (se [Kontekst og tilladelser](/lua/api/context-and-permissions/)). Læs derfor bemærkningerne, før du genbruger et script til en anden indholdstype.

| Eksempel | Indhold | Funktion |
|---------|---------|--------------|
| [Terning med tilfældig bevægelse](/lua/examples/funny-cube/) | Prop | Drejer en prop om en tilfældig akse og flytter den. |
| [Deaktivering af et GameObject i hjemmeinstansen](/lua/examples/instances-disable-go-in-home/) | Alle typer | Skjuler et objekt, mens du er i din hjemmeinstans. |
| [Teleportering væk fra vand](/lua/examples/player-teleport-away-from-water/) | Verden | Teleporterer spilleren, når spilleren er helt nedsænket i vand. |
| [Afsæt med begge tommelfingre opad](/lua/examples/player-thumbs-up-launch/) | Verden | Slynger spilleren opad, når begge hænder viser tommelfinger op. |
| [Raycast fra spillerens synsposition](/lua/examples/viewpoint-raycast/) | Avatar | Udfører et raycast fra synspositionen hos den spiller, der bruger avataren. |
| [Spillerprofil og avatarbillede](/lua/examples/player-profile-picture/) | Alle typer | Viser dit profilbillede og avatarbillede på to planer. |
| [Vedvarende lagring](/lua/examples/persistence/) | Verden | Gemmer og indlæser indstillinger og fremskridt på spillerens computer. |
| [Meshgenerering under kørsel (en vaklende terning)](/lua/examples/runtime-mesh-gen/) | Verden | Opretter og animerer et mesh ved hjælp af kode. |
| [Brugerdefinerede hændelser mellem scripts](/lua/examples/sending-events-to-a-script/) | Alle typer | Kalder en funktion i et andet script. |

Upload indholdet med CCK, og indlæs det i spillet på grenen public-scripting eller public-nightly for at teste et af eksemplerne. Scriptets output fra `print` og fejl vises i Lua-konsollen i hovedmenuen og i `Player.log`. Et script, der stopper med en fejl, forbliver stoppet, indtil du respawner proppen, genindlæser avataren eller kommer ind i verdenen igen.
