---
title: "Skripting med Lua"
description: "ChilloutVR bruker en modifisert MoonSharp-tolk til å kjøre Lua-skript på avatarer, propper og verdener. Skriptene knyttes til innholdet med CVR Lua ClientBehaviour."
tags: [lua, overview]
sourceHash: "cc44eca42811"
---

ChilloutVR kjører skript skrevet i [Lua](https://lua.org/about.html) med en modifisert utgave av tolken [MoonSharp](https://moonsharp.org). Skriv en `.lua`-fil, knytt den til en avatar, prop eller verden med komponenten `CVR Lua ClientBehaviour` og last opp innholdet med CCK. Lua egner seg til enkle funksjoner som reagerer på spillere og hendelser, for eksempel en dør som åpnes for eieren, en prop som følger spilleren, eller en verden som husker en innstilling.

## Hvor skriptene kjører [#where-scripts-run]

Skript kjører bare for spillere som har valgt en av Steam-grenene public-scripting (som følger den stabile utgivelsen) eller public-nightly. Standardgrenen public fjerner Lua-komponenter fra alt innhold, så sørg for at innholdet også fungerer uten skriptet.

Hver spiller kjører sin egen kopi av et skript på sin egen maskin. Gjeldende spillbuild har ingen Lua-funksjoner for nettverkskommunikasjon, så kopiene på ulike maskiner kan ikke kommunisere med hverandre. Hvilke spillere som kjører skriptet, avhenger av innholdstypen.

| Innhold | Hvem kjører skriptet |
| --- | --- |
| Avatar | Som standard bare spilleren som bruker avataren. Slå av «Run only for Avatar's Wearer» på komponenten for å kjøre skriptet på alle klienter som laster inn avataren. |
| Prop | Som standard bare spilleren som satte ut proppen. Slå av «Run only for Prop's Spawner» for å kjøre skriptet på alle klienter som laster inn proppen. |
| Verden | Alle spillere i verdenen. |

Spillere kan også blokkere avatar- og propskript med Scripts-filteret i innholdsfilterinnstillingene. Som standard tillater det bare skript på innhold som venner bruker eller har satt ut, og eget innhold behandles på samme måte som en venns innhold. Verdensskript kan ikke blokkeres på denne måten. Se [Kontekst og tillatelser](/lua/api/context-and-permissions/) for detaljer.

## Skriptets funksjoner og tilgang [#what-a-script-can-do]

Et skript definerer funksjoner som spillet kaller ved Unity-hendelser som `Start`, `Update` og kollisjoner, og ved spillhendelser som når en spiller blir med, en avatar lastes inn eller tilkoblingen til instansen endres. I disse funksjonene bruker skriptet spillets globale API-er (`PlayerAPI`, `AvatarAPI`, `InstancesAPI`, `SpawnableAPI`, `WorldAPI`, `DebugAPI`), lokal, varig lagring via `Storage` og Unity- og CCK-typer som du laster inn med `require(...)`.

Et skript kan lese nesten alt i scenen. Skriptet kan bare sette egenskaper på objekter i sitt eget innhold. De fleste metoder som endrer noe, har samme begrensning, men enkelte virker også på annet innhold, for eksempel `AudioSource.Play`, `Rigidbody.AddForce`, materialendringer via `renderer.material` og kall til et annet skript. Noen kall fungerer bare for innholdets eier eller på én bestemt innholdstype. Kall uten tillatelse fører til en feil som stopper skriptet. Spillerne får ingen melding om dette. Feilen står i spilloggen eller i Lua-konsollen i hovedmenyen.

Skript kan ikke fange opp feil fordi `pcall` og `xpcall` ikke er tilgjengelige. Kontroller derfor verdier, for eksempel med `IsValid`, før du bruker dem. Et skript som har stoppet, forblir stoppet til innholdet lastes inn på nytt. Tolken følger Lua 5.2, så bruk biblioteket `bit32` i stedet for bitoperatorene i Lua 5.3. [Globale verdier](/lua/api/globals#standard-library) gir en oversikt over standardbiblioteket som er tilgjengelig.

Navnet skrives *Lua*, det portugisiske ordet for måne. Det er ingen forkortelse.

## Veiledninger og referanse [#start-here]

| Side | Innhold |
| --- | --- |
| [Grunnoppsett for Lua](/lua/getting-started/) | Oppsett av VSCode for et CCK-prosjekt. |
| [Første Lua-skript](/lua/hello-world/) | Oppretting, opplasting og testing av en prop med et «Hello, world!»-skript. |
| [API-referanse](/lua/api/) | Globale verdier, hendelser, spill-API-er, bindinger og tillatelser. |
| [Sikkerhetsråd](/lua/security/) | Muligheter og begrensninger for beskyttelse med skript på klientsiden. |
| [Skriptskriving med KI](/lua/ai-assisted-authoring/) | Bruk av språkmodeller til å skrive skript som holder seg innenfor det tilgjengelige API-et. |

## Eksempler og oppskrifter [#examples-and-recipes]

[Eksempler](/lua/examples/) inneholder komplette skript med tilhørende oppsett, fra raycast og varig lagring til generering av mesher under kjøring. [Oppskrifter](/lua/recipes/) gir korte kodeeksempler på vanlige oppgaver. [Endringsloggen](/lua/changelog/) viser endringer i API-et mellom spillversjoner.
