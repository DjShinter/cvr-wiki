---
title: "Lua-scriptudvikling"
description: "ChilloutVR kører Lua-scripts på avatarer, på props og i verdener med en tilpasset MoonSharp-fortolker. Scripts tilknyttes med komponenten CVR Lua ClientBehaviour."
tags: [lua, overview]
sourceHash: "cc44eca42811"
---

ChilloutVR kører [Lua](https://lua.org/about.html)-scripts med en tilpasset udgave af fortolkeren [MoonSharp](https://moonsharp.org). Skriv en `.lua`-fil, knyt den til en avatar, en prop eller en verden med komponenten `CVR Lua ClientBehaviour`, og upload indholdet med CCK. Brug Lua til mindre funktioner, der reagerer på spillere og hændelser, f.eks. en dør, der åbner for ejeren, en prop, der følger spilleren, eller en verden, der husker en indstilling.

## Hvor scripts kører [#where-scripts-run]

Spillet kører kun scripts for spillere, der selv har valgt Steam-grenen public-scripting, som følger den stabile udgivelse, eller public-nightly. Den offentlige standardgren fjerner Lua-komponenter fra alt indhold, så sørg for, at dit indhold også fungerer uden scriptet.

Hver spiller kører sin egen kopi af scriptet på sin egen computer. Det nuværende klientbuild har ingen netværksfunktioner til Lua, så kopier på forskellige computere kan ikke kommunikere med hinanden. Hvilke spillere der kører scriptet, afhænger af indholdstypen.

| Indhold | Hvem kører scriptet? |
| --- | --- |
| Avatar | Som standard kun spilleren, der bruger avataren. Slå "Run only for Avatar's Wearer" fra på komponenten for at køre scriptet på alle klienter, der indlæser avataren. |
| Prop | Som standard kun spilleren, der spawnede proppen. Slå "Run only for Prop's Spawner" fra for at køre scriptet på alle klienter, der indlæser proppen. |
| Verden | Alle spillere i verdenen. |

Spillere kan også blokere avatar- og propscripts med Scripts-filteret under indstillingerne for indholdsfiltre. Som standard kører spillet kun scripts på indhold, som venner bruger eller har spawnet, og ens eget indhold behandles som indhold fra en ven. Verdensscripts kan ikke blokeres på denne måde. Se [Kontekst og tilladelser](/lua/api/context-and-permissions/) for nærmere oplysninger.

## Scriptets muligheder [#what-a-script-can-do]

Et script definerer funktioner, som spillet kalder ved Unity-hændelser som `Start`, `Update` og kollisioner, samt ved spilhændelser som en spiller, der kommer ind i instansen, indlæsning af en avatar eller ændringer i forbindelsen til instansen. Funktionerne bruger de globale spil-API'er (`PlayerAPI`, `AvatarAPI`, `InstancesAPI`, `SpawnableAPI`, `WorldAPI`, `DebugAPI`), lokal vedvarende lagring via `Storage` og Unity- og CCK-typer, der indlæses med `require(...)`.

Et script kan læse næsten alt i scenen. Det kan kun skrive egenskaber på objekter i sit eget indhold, og de fleste metoder, der ændrer noget, har samme begrænsning. Enkelte virker også på andet indhold, f.eks. `AudioSource.Play`, `Rigidbody.AddForce`, materialeændringer via `renderer.material` og kald til andre scripts. Visse kald virker kun for indholdets ejer eller på én bestemt indholdstype. Et kald, der ikke er tilladt, udløser en fejl, som stopper scriptet. Spillerne får ingen besked om fejlen, men den kan findes i spillets log eller i Lua-konsollen i hovedmenuen.

Scripts kan ikke opfange fejl, fordi `pcall` og `xpcall` ikke er tilgængelige. Kontrollér derfor værdierne (f.eks. med `IsValid`), inden de bruges. Et stoppet script forbliver stoppet, indtil indholdet indlæses igen. Fortolkeren følger Lua 5.2, så brug biblioteket `bit32` i stedet for bitoperatorerne fra Lua 5.3. Under [Globale værdier og funktioner](/lua/api/globals#standard-library) er det tilgængelige standardbibliotek beskrevet.

Navnet skrives *Lua*, det portugisiske ord for måne. Det er ikke en forkortelse.

## Introduktion og reference [#start-here]

| Side | Indhold |
| --- | --- |
| [Projektopsætning til Lua](/lua/getting-started/) | Opsætning af VSCode til et CCK-projekt. |
| [Det første Lua-script](/lua/hello-world/) | Skriv, upload og test en prop, der skriver "Hello, world!". |
| [API-reference](/lua/api/) | Globale værdier og funktioner, hændelser, spil-API'er, bindinger og tilladelser. |
| [Sikkerhed for indholdsskabere](/lua/security/) | Muligheder og begrænsninger for beskyttelse i scripts, der kører på klienten. |
| [Scriptudvikling med AI](/lua/ai-assisted-authoring/) | Metoder til at sikre, at scripts skrevet af sprogmodeller kun bruger det API, der findes i spillet. |

## Eksempler og opskrifter [#examples-and-recipes]

Under [Eksempler](/lua/examples/) findes komplette scripts med tilhørende opsætning, fra raycasts og vedvarende lagring til meshgenerering under kørsel. Under [Opskrifter](/lua/recipes/) findes korte kodestykker til almindelige opgaver. [Ændringsloggen](/lua/changelog/) viser ændringer i API'et mellem spilversioner.
