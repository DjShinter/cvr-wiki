---
title: "Skripting med Lua"
description: "Med CVRLuaClientBehaviour kan du knytte Lua-skript til avatarer, propper og verdener. ChilloutVR kjører dem i en modifisert MoonSharp-tolk."
tags: [lua, overview]
sourceHash: "9eb49572f3dd"
---

ChilloutVR kjører [Lua](https://lua.org/about.html) med en modifisert versjon av tolken [MoonSharp](https://moonsharp.org). Når du knytter et skript til en avatar, en prop eller en verden med `CVRLuaClientBehaviour`, kjører hver klient skriptet når den laster inn innholdet.

## Skriptets funksjoner og tilgang [#what-a-script-can-do]

Skriptet mottar både hendelser av samme type som i Unity (`Start`, `Update`, kollisjoner og lignende) og spillhendelser fra CVR, for eksempel når spillere blir med i en instans, avatarer lastes inn eller tilkoblingen til en instans endres. Det har tilgang til globale API-er (`PlayerAPI`, `AvatarAPI`, `InstancesAPI`, `SpawnableAPI`, `WorldAPI`, `DebugAPI`) og lokal, varig lagring gjennom `Storage`. Med `require(...)` kan du laste inn innpakkede Unity- og CCK-typer. Tilgangskontrollen følger modellen med fire akser som er beskrevet i [Kontekst og tillatelser](/lua/api/context-and-permissions/), og avgjør hvilke medlemmer i innpakningene skriptet får bruke.

Skript kjører bare på klienten, der hver spiller har sin egen kopi. Gjeldende spillbuild har ingen nettverksmodul for Lua.

Navnet skrives *Lua*, det portugisiske ordet for måne. Det er ingen forkortelse.

## Veiledninger og referanse [#start-here]

| Side | Dekker |
| --- | --- |
| [Grunnoppsett for Lua](/lua/getting-started/) | Oppsett av VSCode for et CCK-prosjekt. |
| [Første Lua-skript](/lua/hello-world/) | Oppretting og opplasting av en prop med et «Hello, world!»-skript. |
| [API-referanse](/lua/api/) | Referanse for globale verdier, hendelser, bindinger og tillatelser. |
| [Sikkerhetsråd](/lua/security/) | Muligheter og begrensninger for beskyttelse i skript på klientsiden. |
| [Skriptskriving med KI](/lua/ai-assisted-authoring/) | Bruk av språkmodeller til å skrive skript som holder seg innenfor det tilgjengelige API-et. |

## Eksempler og oppskrifter [#examples-and-recipes]

[Eksempler](/lua/examples/) inneholder komplette skript for blant annet raycast, varig lagring og generering av mesh under kjøring, mens [Oppskrifter](/lua/recipes/) gir korte kodebiter til vanlige oppgaver. [Endringsloggen](/lua/changelog/) beskriver API-endringene fra én spillversjon til den neste.
