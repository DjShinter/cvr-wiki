---
title: "Lua-scriptudvikling"
description: "ChilloutVR kører Lua-scripts på avatarer, på props og i verdener med en tilpasset MoonSharp-fortolker og komponenten CVR Lua Client Behaviour."
tags: [lua, overview]
sourceHash: "9eb49572f3dd"
---

ChilloutVR kører [Lua](https://lua.org/about.html) med en tilpasset udgave af fortolkeren [MoonSharp](https://moonsharp.org). Når et script er knyttet til en avatar, en prop eller en verden via komponenten `CVRLuaClientBehaviour`, kører det på alle klienter, der indlæser indholdet.

Spillet kører kun scripts, hvis spilleren selv har valgt Steam-grenen public-scripting eller public-nightly. Grenen public-scripting følger den stabile udgivelse. Den offentlige standardgren kører hverken Lua- eller WASM-scripts.

## Hændelser, API'er og tilladelser [#what-a-script-can-do]

Et script modtager både hændelser efter Unitys model (`Start`, `Update`, kollisioner m.m.) og spilhændelser fra CVR, f.eks. når en spiller kommer ind i en instans, en avatar indlæses, eller forbindelsen til instansen ændrer sig. Scriptet har også adgang til globale API'er (`PlayerAPI`, `AvatarAPI`, `InstancesAPI`, `SpawnableAPI`, `WorldAPI`, `DebugAPI`) og til lokal vedvarende lagring via `Storage`. Scriptet indlæser wrappere til Unity- og CCK-typer med `require(...)`, og tilladelsesmodellen med fire akser afgør, hvilke medlemmer af hver wrapper scriptet kan bruge. Modellen er beskrevet under [Kontekst og tilladelser](/lua/api/context-and-permissions/).

Scripts kører kun på klienten, og hver spiller har sin egen kopi. Det nuværende klientbuild har intet netværksmodul til Lua.

Navnet skrives *Lua*, det portugisiske ord for måne, og er ikke en forkortelse.

## Introduktion og reference [#start-here]

| Side | Indhold |
| --- | --- |
| [Projektopsætning til Lua](/lua/getting-started/) | Opsætning af VSCode til et CCK-projekt. |
| [Det første Lua-script](/lua/hello-world/) | Et script til en prop, der skriver "Hello, world!", og trin til at uploade proppen. |
| [API-reference](/lua/api/) | Globale værdier og funktioner samt hændelser, bindinger og tilladelser. |
| [Sikkerhed for indholdsskabere](/lua/security/) | Muligheder og begrænsninger for beskyttelse i scripts, der kører på klienten. |
| [Scriptudvikling med AI](/lua/ai-assisted-authoring/) | Metoder til at få sprogmodeller til kun at bruge de API'er, der findes i spillet. |

## Eksempler og opskrifter [#examples-and-recipes]

Under [Eksempler](/lua/examples/) ligger komplette scripts til blandt andet raycasts, vedvarende lagring og meshgenerering under kørsel, mens [Opskrifter](/lua/recipes/) samler korte kodestykker til almindelige opgaver. [Ændringsloggen](/lua/changelog/) beskriver, hvad der ændrer sig i API'et mellem spilversioner.
