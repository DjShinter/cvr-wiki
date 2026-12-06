---
title: "Exempelskript i Lua"
description: "Kompletta exempelskript i Lua för ChilloutVR."
tags: [lua, example]
sourceHash: "b6f1a29fc7b7"
---

Varje exempel innehåller ett komplett skript som går att lägga in i en `CVRLuaClientBehaviour`-komponent. Skripten är skrivna för en viss innehållstyp (prop, avatar eller värld), så anvisningarna på respektive sida bör läsas innan ett skript återanvänds i ett annat sammanhang.

| Exempel | Vad skriptet gör |
|---------|--------------|
| [Kub med slumpmässig rörelse](/lua/examples/funny-cube/) | Flyttar en prop och roterar den kring en slumpmässigt vald axel. |
| [Inaktivering av ett GameObject i hemvärldsinstansen](/lua/examples/instances-disable-go-in-home/) | Inaktiverar ett GameObject när spelaren är i sin hemvärldsinstans. |
| [Teleportera ur vattnet](/lua/examples/player-teleport-away-from-water/) | Teleporterar spelaren vid full nedsänkning i vatten. |
| [Skjut spelaren uppåt med tummarna upp](/lua/examples/player-thumbs-up-launch/) | Skjuter spelaren uppåt när spelaren gör tummen upp med båda händerna. |
| [Stråltest från vypunkten](/lua/examples/viewpoint-raycast/) | Utför ett stråltest med spelarens vypunkt som utgångspunkt. |
| [Profilbild och avatarbild](/lua/examples/player-profile-picture/) | Visar spelares profilbilder och avatarbilder. |
| [Lokal lagring mellan körningar](/lua/examples/persistence/) | Sparar data på användarens dator och läser in dem därifrån. |
| [Skapa en mesh vid körtid (en vajande kub)](/lua/examples/runtime-mesh-gen/) | Skapar och animerar en mesh i en värld. |
| [Skicka egna händelser till ett skript](/lua/examples/sending-events-to-a-script/) | Anropar en funktion som finns i ett annat skript. |
