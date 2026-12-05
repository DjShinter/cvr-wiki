---
title: "Skripting med Lua"
description: "ChilloutVR kjører Lua-skript på avatarer, rekvisitter og i verdener gjennom en modifisert MoonSharp-tolk. Du legger til skript med komponenten CVRLuaClientBehaviour."
tags: [lua, overview]
sourceHash: "9eb49572f3dd"
---

ChilloutVR kjører [Lua](https://lua.org/about.html) gjennom en modifisert [MoonSharp](https://moonsharp.org)-tolk. Du legger til et skript på en avatar, rekvisitt eller verden med komponenten `CVRLuaClientBehaviour`. Hver klient som laster inn innholdet, kjører skriptet.

Skriptene kjører bare for spillere som har valgt Steam-grenen public-scripting eller public-nightly. Grenen public-scripting følger den stabile utgivelsen. Standardgrenen public kjører verken Lua- eller WASM-skript.

## Hva et skript kan gjøre

Et skript mottar hendelser av samme type som i Unity (`Start`, `Update`, kollisjoner og så videre) og spillhendelser i CVR, for eksempel når spillere blir med, avatarer lastes inn eller tilkoblingen til en instans endres. Skriptet får også globale API-er (`PlayerAPI`, `AvatarAPI`, `InstancesAPI`, `SpawnableAPI`, `WorldAPI`, `DebugAPI`), lokal varig lagring gjennom `Storage` og innpakkede Unity- og CCK-typer som du laster inn med `require(...)`. Tilgang til hvert innpakkede medlem sjekkes langs de fire aksene som er beskrevet i [Kontekst og tillatelser](/lua/api/context-and-permissions/).

Skript kjører bare på klienten. Hver spiller kjører sin egen kopi, og gjeldende spillbygg har ingen nettverksmodul for Lua.

Navnet skrives *Lua* og er det portugisiske ordet for måne. Navnet er ikke en forkortelse.

## Start her

| Side | Innhold |
| --- | --- |
| [Kom i gang](/lua/getting-started/) | Sett opp VSCode for et CCK-prosjekt. |
| [Ditt første skript](/lua/hello-world/) | Skriv et «Hello, world!»-skript og last opp rekvisitten. |
| [API-referanse](/lua/api/) | Globale verdier, hendelser, bindinger og tillatelser. |
| [Sikkerhetsråd](/lua/security/) | Hva du kan beskytte med et skript på klientsiden, og hvor grensene går. |
| [Skriv Lua-skript med KI](/lua/ai-assisted-authoring/) | Få språkmodeller til å holde seg til API-et spillet tilbyr. |

## Eksempler og oppskrifter

[Eksempler](/lua/examples/) viser komplette skript for blant annet strålekast, varig lagring og generering av mesh mens spillet kjører. I [Oppskrifter](/lua/recipes/) finner du korte kodebiter for vanlige oppgaver. [Endringsloggen](/lua/changelog/) viser hva som har endret seg i API-et mellom spillversjoner.
