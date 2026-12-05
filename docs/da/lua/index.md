---
title: "Lua-scripting"
description: "Med komponenten CVRLuaClientBehaviour kan du køre Lua-scripts på avatarer, props og verdener i ChilloutVR gennem en modificeret MoonSharp-fortolker."
tags: [lua, overview]
sourceHash: "9eb49572f3dd"
---

ChilloutVR kører [Lua](https://lua.org/about.html) gennem en modificeret udgave af fortolkeren [MoonSharp](https://moonsharp.org). Med komponenten `CVRLuaClientBehaviour` kan du sætte et script på en avatar, prop eller verden. Scriptet kører på alle klienter, der indlæser indholdet.

Scripts kører kun for spillere, der har valgt enten public-scripting eller public-nightly på Steam. public-scripting følger den stabile udgivelse. Standardgrenen public kører hverken Lua- eller WASM-scripts.

## Hvad kan et script gøre?

Et script modtager Unity-lignende hændelser (`Start`, `Update`, kollisioner m.m.) og spilhændelser fra CVR, f.eks. når en spiller slutter sig til instansen, en avatar indlæses, eller forbindelsen til instansen ændrer sig. Du får også adgang til globale API'er (`PlayerAPI`, `AvatarAPI`, `InstancesAPI`, `SpawnableAPI`, `WorldAPI`, `DebugAPI`), lokal vedvarende lagring via `Storage` og wrappere til Unity- og CCK-typer, som du indlæser med `require(...)`. Adgangen til hvert medlem i en wrapper styres af tilladelsesmodellen med fire akser, som er beskrevet under [Kontekst og tilladelser](/lua/api/context-and-permissions/).

Scripts kører kun på klienten. Hver spiller kører sin egen kopi. Det nuværende build af spillet har intet netværksmodul til Lua.

Navnet skrives *Lua*. Det kommer af det portugisiske ord for måne og er ikke en forkortelse.

## Start her

| Side | Hvad du finder på siden |
| --- | --- |
| [Kom godt i gang med Lua](/lua/getting-started/) | Sæt VSCode op til et CCK-projekt. |
| [Dit første Lua-script](/lua/hello-world/) | Skriv scriptet til en prop, der logger "Hello, world!", og upload proppen. |
| [API-reference](/lua/api/) | Globale værdier, hændelser, bindinger og tilladelser. |
| [Sikkerhedsråd](/lua/security/) | Hvad et script på klienten kan beskytte, og hvor grænsen går. |
| [Skriv Lua-scripts med AI](/lua/ai-assisted-authoring/) | Få sprogmodeller til at holde sig til det API, spillet stiller til rådighed. |

## Eksempler og opskrifter

Under [Eksempler](/lua/examples/) finder du komplette scripts til bl.a. raycasts, vedvarende lagring og oprettelse af mesh under kørsel. Under [Opskrifter](/lua/recipes/) finder du korte kodeeksempler til almindelige opgaver. Ændringer i API'et fra den ene spilversion til den næste står i [ændringsloggen](/lua/changelog/).
