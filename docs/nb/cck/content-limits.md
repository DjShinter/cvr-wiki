---
title: "Innholdsgrenser"
description: "Alle faste grenser som gjeldende spillbuild håndhever ved innlasting av avatarer, propper og verdener, med verdier og følger ved overskridelse."
tags: [cck, avatars, props, worlds, limits, reference]
source: "ABI_RC.Core.Util.ContentFiltering.ContentFilter (Assembly-CSharp.dll)"
sourceHash: "1c1a7abab867"
---

Før en avatar, prop eller verden vises i spillet, fjerner spillet komponenter som ikke er tillatt, og håndhever en rekke faste grenser. Oversikten viser grensene for hver innholdstype, slik at du kan ta hensyn til dem under byggingen og unngå at innholdet bare fungerer i Unity-editoren.

Alle opplysningene er kontrollert mot den offentlige builden 27800784 (31. desember 2026). Radene om skriptoppstart gjelder builden med skriptstøtte (public-scripting, build 27800895). Se [Tillatte komponenter](/cck/allowed-components) for en egen oversikt over hvilke komponenter som kan brukes.

## Håndheving av grenser [#how-limits-are-applied]

Spillet kontrollerer alle komponenter under innholdets rotobjekt, også på inaktive objekter, i rekkefølgen Unitys `GetComponentsInChildren` returnerer dem (dybde først, i hierarkiets rekkefølge). Hvis en komponent ikke består en kontroll, fjerner spillet den sammen med alle komponenter på samme GameObject som er avhengige av den via `[RequireComponent]`. Når antallsgrensen nås, beholder spillet de første komponentene i denne rekkefølgen og fjerner de neste. En kilde på et underordnet objekt langt nede eller sent i hierarkiet er derfor den som forsvinner.

Antallsgrensene gjelder hver kopi av en avatar eller prop når den opprettes på hver klient, slik at alle kopier har de samme grensene. Spilleren får ingen beskjed når noe fjernes. For å finne ut hva som ble fjernet, slå på Enable Verbose Logging under Content Filter i Experimental-innstillingene og les loggen som beskrevet i [Finne ut hva som ble fjernet](/cck/allowed-components#finding-out-what-was-removed).

## Avatarer [#avatars]

| Grense | Verdi | Virkning ved overskridelse |
|-------|-------|----------------------|
| Lydkilder | 100 per avatar | Spillet fjerner den 101. `AudioSource` og alle påfølgende. |
| Lydfiltre | 100 per avatar | De seks lydfilterkomponentene i Unity samt `SteamAudioSource` teller med. Spillet fjerner de overskytende. |
| Aktive pekere og utløsere | 256 på egen avatar, 64 på andres | Spillet opphever den eldste registreringen på avataren for å gjøre plass. Se [Pekere og utløsere](#pointers-and-triggers). |
| Kameraer | Krever Target Texture | Spillet fjerner kameraer uten måltekstur og begrenser Depth til intervallet fra 1 til 99. |
| `RectTransform` | Ikke tillatt | Hele GameObject-et slettes med alle underordnede objekter, fordi filteret fjerner Transform-komponenter som ikke er tillatt ved å slette tilhørende GameObject. |
| Lag | Fastsettes av spillet | Spillet flytter alle objekter på din egen avatar til lag 8 (PlayerLocal) og på andres avatarer til lag 10 (PlayerNetwork). |
| Tagger | Tilbakestilles | Spillet setter alle GameObjects til `Untagged`. |
| Sortering av gjengivelseskomponenter | Standard sorteringslag, sorteringsrekkefølge høyst 1 | Spillet tilbakestiller `sortingLayerID` og begrenser `sortingOrder` til høyst 1. |
| Collidere uten trigger | Under hoftebeinet på egen avatar | Spillet fjerner dem. Collidere som beholdes, får en kinematisk `Rigidbody` hvis de ikke allerede har en. Triggercollidere på egen avatar omfattes ikke av regelen. |
| Partikkelkollisjon | Treffer aldri lag 2 (Ignore Raycast) | Spillet fjerner laget fra `collidesWith` og begrenser `colliderForce` til 1 000 000. |
| Skriptoppstart | 30 sekunder | I builden med skriptstøtte må Lua- og WASM-skriptene på avataren fullføre oppsettet innen 30 sekunder, ellers mislykkes innlastingen på den aktuelle klienten og loggen viser `Async tasks of ... did not finish in 30 seconds`. Andre spillere ser da reservefiguren som et rødt hologram med Failed to load på navneskiltet. På egen klient bruker du selv den røde reservefiguren. Hvis et Lua-skript kaster et unntak under oppsettet, mislykkes også innlastingen av avataren. Ved oppsettsfeil i WASM logger spillet bare feilen og laster inn avataren med WASM-skriptene stoppet. |
| Synkroniserte parametere | 3200 biter | Parametere utover budsjettet forblir lokale uten advarsel. Se [Synkronisering og profiler i AAS](/avatars/aas-bookkeeping/). |

Komponenter som bare er tillatt på den lokale avataren, for eksempel [FPR Exclusion](/cck/components/fpr-exclusion) og [CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger), fjernes fra kopiene som andre spillere ser.

## Propper [#props]

| Grense | Verdi | Virkning ved overskridelse |
|-------|-------|----------------------|
| Lydkilder | 100 per prop | Spillet fjerner påfølgende `AudioSource`-komponenter. |
| Lydfiltre | 100 per prop | Samme opptelling som for avatarer. |
| Videospillere | 1 per prop | Spillet beholder bare den første [CVR Video Player](/cck/components/cvr-video-player). |
| Aktive pekere og utløsere | 64 per prop | Spillet opphever den eldste registreringen på proppen. |
| Canvas-komponenter | Bare World Space | Spillet sletter en `Canvas` i modusen Screen Space Overlay eller Screen Space Camera sammen med tilhørende GameObject og alle underordnede objekter. |
| Kameraer | Krever Target Texture | Spillet fjerner kameraer uten måltekstur og begrenser Depth til intervallet fra 1 til 99. |
| Lag | 0, 1, 2, 4, 5, 6, 7, 11 og 12 | Spillet flytter objekter på andre lag til lag 0 (Default). |
| Tagger | Tilbakestilles | Spillet setter alle GameObjects til `Untagged`. |
| Sortering av gjengivelseskomponenter | Standard sorteringslag, sorteringsrekkefølge høyst 1 | Samme regel som for avatarer. |
| Nestede rotobjekter for innhold | Ikke tillatt | [CVR Spawnable](/cck/components/cvr-spawnable) på rotobjektet utgjør selve proppen. Spillet fjerner en ekstra `CVRSpawnable` eller en `CVRAvatar` inne i proppen. |
| [CVR Interactable](/cck/components/cvr-interactable) | Bare utløsere for propper | Spillet fjerner utløsere som ikke står på listen for propper, setter alle handlinger til Local Not Networked og fjerner Spawn Object-operasjoner. |
| Lokale Lua-skript | Bare spilleren som satte ut proppen | Spillet fjerner en [CVR Lua Client Behaviour](/cck/components/cvr-lua-client-behaviour) med Local Only på for alle unntatt spilleren som satte ut proppen. |
| Partikkelkollisjon | Samme som for avatarer | Spillet fjerner lag 2 og begrenser `colliderForce` til 1 000 000. |
| Skriptoppstart | 30 sekunder | Samme regel som for avatarer, med kontroll på hver klient. Hvis innlastingen mislykkes på klienten til spilleren som satte ut proppen, viser HUD meldingen Prop Failed to Load med årsaken Async Error, og spillet sletter proppen for alle. På andre klienter uteblir proppen uten at noen får en melding. Propplisten i Quick Menu merker den med `Prop failed to load` når listen er stilt inn på å vise alle kjente propper i stedet for bare dem som er satt ut. |
| Synkroniserte verdier og delsynkroniseringer | 160 byte, høyst 160 oppføringer i hver liste | Spillet teller de synkroniserte verdiene først, deretter delsynkroniseringene. Fra og med den første oppføringen som ikke får plass, synkroniseres ingen flere, og loggen viser `<prop name> is over the sync limit, only the first <n> of its <total> sync values will sync` (eller sub-syncs). Spillet forkaster hele listen hvis den har over 160 oppføringer. Se [CVR Spawnable](/cck/components/cvr-spawnable). |

Lagene som er tillatt, er Default (0), TransparentFX (1), Ignore Raycast (2), Water (4), UI (5), PassPlayer (6), BlockPlayer (7), MirrorReflection (11) og CameraOnly (12).

## Verdener [#worlds]

| Grense | Verdi | Virkning ved overskridelse |
|-------|-------|----------------------|
| Lydkilder, lydfiltre og videospillere | Ingen grense | Det er ingen antallsgrenser for disse i verdener. |
| Aktive pekere og utløsere | Gjenværende kapasitet av 4096 | Verdenen har ingen egen grense og deler scenens samlede kapasitet med alle avatarer og propper. |
| Reserverte lag | 9, 13, 14 og 15 | Spillet flytter objekter på PlayerClone (9), de to reserverte CVR-lagene (13 og 14) og UIInternal (15) til lag 0. Det samme gjelder treprefaber på en `Terrain`. |
| Tagger | Tilbakestilles | Spillet setter alle GameObjects til `Untagged`. |
| Kameraer | Depth fra 1 til 99 | Spillet begrenser Depth og beholder kameraer uten Target Texture, men deaktiverer dem. |
| `CVRWorld` | Nøyaktig én, obligatorisk | Uten [CVR World](/cck/components/cvr-world) i scenen mislykkes innlastingen, og loggen viser `The world scene has no CVRWorld!`. |
| [Game Instance Controller](/cck/components/game-instance-controller) | 5 per verden, 16 lag per kontroller | Spillet fjerner kontrollere med mer enn 16 lag når verdenen lastes inn. Når fem kontrollere er registrert, ignorerer spillet resten og logger `Ignoring game instance controller <id>, the world already has 5`. |
| LOD bias | 2 ved et synsfelt på 60 grader | Ved hver innlasting av en verden setter spillet verdien til `2 * tan(fov / 2) / tan(30)`, skalert etter synsfeltet til det aktive kameraet. |
| Nedlastingsstørrelse og utpakket størrelse | Gjelder ikke | Spillernes størrelsesgrenser gjelder bare avatarer og propper. |

## Engangslyder [#one-shot-sounds]

[CVR Particle Sound](/cck/components/cvr-particle-sound) og [Gun Controller](/cck/components/gun-controller) spiller av klippene sine som engangslyder. Spillet har en grense per kategori for hvor mange slike lyder som kan spilles av samtidig, på tvers av alt innlastet innhold.

| Kategori | Samtidige lyder |
|----------|----------------|
| Avatarer | 10 |
| Propper | 25 |
| Verdener | 50 |

Når kapasiteten i en kategori er oppbrukt, ser spillet etter en annen avatar, prop eller verden i samme kategori som har flere engangslyder enn den som ber om avspilling, ville hatt med den nye lyden. Hvis det finnes en slik, stopper spillet den eldste lyden hos den som har flest, og spiller av den nye. Ellers forkaster spillet den nye lyden. Lyder som venter på forsinkelsen som følger av lydhastigheten, teller allerede med. Plassen frigjøres når lyden slutter å spille, eller når klippets lengde delt på den absolutte tonehøydeverdien (regnet som minst 0,1) pluss ett sekund har gått siden planlagt avspillingsstart, avhengig av hva som skjer først. Hvis partikkellydkomponenten eller våpenet som startet lyden, blir ødelagt, stopper lyden.

En avatar kan altså ikke holde alle andre ute fra alle plassene, men hver klient spiller av høyst 10 engangslyder fra avatarer samtidig, fordelt på alle innlastede avatarer. Bruk korte klipp for engangslyder og unngå å starte mange samtidig, ellers kan noen avbrytes eller utebli helt.

## Pekere og utløsere [#pointers-and-triggers]

[CVR Pointer](/cck/components/cvr-pointer) og utløserkomponentene har sluttet å bruke collidere i Unity. Spillet holder oversikt over alle aktiverte pekere og utløsere i sitt eget kontaktsystem med faste kapasitetsgrenser.

| Grense | Verdi | Virkning ved overskridelse |
|-------|-------|----------------------|
| Kontakter i scenen | 4096 | Når scenen er full, registrerer spillet ikke pekere og utløsere som aktiveres deretter. |
| Egen avatar | 256 | Når en ny kontakt aktiveres, opphever spillet den eldste kontaktregistreringen på avataren. |
| Andre spilleres avatarer | 64 hver | Samme regel for å gjøre plass. |
| Hver prop | 64 | Samme regel for å gjøre plass. |
| Verdenen | Ingen egen grense | Bare den samlede grensen på 4096 gjelder. |
| Pekere som spillet legger til på spillere | Teller ikke per avatar | De automatiske pekerne Head, Hand, Finger, Foot, Torso og Mouth tilhører spilleren. De bruker derfor ikke av avatarens 256 eller 64 plasser, men teller mot grensen på 4096. |
| Typer per utløser | 16 | Spillet bruker bare de første 16 oppføringene blant utløserens tillatte typer. Har utløseren en liste over tillatte pekere, erstatter den typelisten og begrenses på samme måte til 16 oppføringer. |
| Partikkelpekere | 2 kontakter hver | En peker på en Particle System-komponent kan berøre utløsere med høyst 2 partikler om gangen. Pekeren tar høyst 2 partikler fra hver Enter-triggerhendelse i partikkelsystemet, plasserer en kule der hver partikkel er, med partikkelens størrelse multiplisert med Radius Scale i Trigger-modulen, og holder kulen aktiv i 10 bilder. |
| Kontrollerte overlapp | 512 per bilde | Spillet kontrollerer høyst 512 overlapp mellom pekere og utløsere per bilde i hele scenen. Overlapp som allerede var registrert, beholder plassen sin. Nye overlapp utover grensen registreres ikke i det aktuelle bildet. |

Bare aktiverte kontakter teller. Når spillet opphever registreringen av en peker, forblir den uregistrert til GameObject-et eller komponenten deaktiveres og aktiveres igjen. Spillet sammenligner tagger med små bokstaver, så `Hand` og `hand` regnes som like.

## Gjengivelse og teksturer [#rendering-and-textures]

| Innstilling | Verdi | Virkning |
|---------|-------|--------|
| Skinning-vekter | 4 bein per verteks | Begge kvalitetsnivåene som følger med spillet (Low PC og High PC), bruker fire skinning-vekter. Vekter etter den fjerde forkastes. |
| Mipmap-strømming | På som standard | Teksturbudsjettet er 80 prosent av grafikkortets minne i MB. Hvis dette gir under 2048 MB, slår spillet av strømmingen. Spillere kan slå den av i Experimental-innstillingene. |
| Reduksjon av mipnivå | Høyst 2 | Spillets kvalitetsinnstillinger lar strømmesystemet senke detaljnivået på en tekstur med høyst to mipnivåer. |
| Gjengivelseskø for navneskilt | 3010 | Tekst på navneskilt, indikatorfelt og chattebobler gjengis i kø 3010. Et materiale med høyere køverdi gjengis etter dem og kan dekke dem. |
| Kameradybde | 1 til 99 | Gjelder kameraer i alle innholdstyper. |

Mipmap-strømming gjelder bare teksturer som er importert med Streaming Mipmaps på. Skinning-vektene og reduksjonen av mipnivå følger spillets kvalitetsinnstillinger. Verdiene settes uten bruk av skript.

## Spillerskalering og verdensgrenser [#player-scaling-and-world-bounds]

| Grense | Verdi | Virkning ved overskridelse |
|-------|-------|----------------------|
| Avatarhøyde du angir selv | 0,2 m til 5 m | Spillet begrenser skalering med håndbevegelser eller via menyen til dette intervallet. |
| Avatarhøyde fra alle andre kilder | 0,01 m til 10 000 m | Høyder angitt via OSC eller av spillet selv begrenses til dette intervallet. |
| Avstand fra verdens origo | 50 000 m | Spillet avviser teleportering og forflytning som ville endt utenfor grensen. Det skjer ingenting hvis en spiller prøver å sette seg i et sete utenfor grensen, og en spiller som havner utenfor den, plasseres på nytt. |

Høydegrensen for å plassere spilleren på nytt kontrolleres separat og er beskrevet under [CVR World](/cck/components/cvr-world).

## Spillerstyrte grenser [#limits-viewers-set]

Enkelte komponenter fjernes ut fra innstillingene til spilleren som ser innholdet. Hver spiller velger i innholdsfilteret, separat for venner og alle andre, om kategorier som lyd, lydfiltre, lyd med lang rekkevidde, partikler, kameraer, lys, collidere, dynamiske bein, skript eller egendefinerte shadere skal fjernes fra avatarer og propper. [Tillatte komponenter](/cck/allowed-components) viser hvilken kategori hver komponent tilhører. Kategorien for lyd med lang rekkevidde fjerner ingen komponenter, men merker lyd fra avatarer og propper som lyd med kort rekkevidde, som beskrevet under [Innholdsfiltrering](/cck/content-filtering#audio).

Hver spiller har også to størrelsesgrenser, som angis separat for avatarer og propper: nedlastingsstørrelse, som er 200 MB som standard, og utpakket størrelse, som er 500 MB som standard. Nedlastingsstørrelsen er filens størrelse. Den utpakkede størrelsen er verdien som ChilloutVRs tjenere rapporterer for opplastingen, og som versjonsmerknadene for 2026.6.0 beskriver som estimert minnebruk. Spillet kontrollerer nedlastingsstørrelsen først. Opplastinger uten en rapportert utpakket størrelse består alltid den andre kontrollen, og verdien 0 betyr ubegrenset størrelse. Spillere som hadde valgt en grense i den tidligere felles størrelsesinnstillingen (Max Avatar Size eller Max Prop Size), beholder denne som grense for nedlastingsstørrelse. For alle andre starter nedlastingsgrensen på 200 MB, og grensen for utpakket størrelse starter på 500 MB for alle.

Enkelte typer innhold er unntatt fra disse grensene. Din egen avatar kontrolleres aldri mot grensene dine, heller ikke avatarer fra Build & Test. Det samme gjelder avatarer og propper som spilleren har valgt å tvinge frem visning av gjennom egenmoderering. Verdener har ingen størrelsesgrenser.

Hvis avataren din overskrider en av grensene til en spiller, laster ikke spillerens klient den ned. Spilleren ser din [Lookalike](/avatars/lookalikes) hvis avataren har en slik kopi og spilleren viser Lookalikes for deg, ellers reservefiguren. Statusen på navneskiltet ditt viser Download size eller Decompressed size. Søk i spilloggen til den aktuelle spilleren etter `Blocked download for <avatar id> - MaxDownloadSize` (eller `MaxDecompressedSize`) for å finne ut hvilken grense som stoppet avataren.

En prop som overskrider en grense, settes ikke ut på den aktuelle spillerens klient. Propplisten i spillerens Quick Menu merker den med `Prop was filtered: Blocked by Download Size` (eller `Blocked by Decompressed Size`) når listen viser alle kjente propper i stedet for bare dem som er satt ut. Dine egne propper omfattes av grensene dine så lenge filtrering av egne propper er på (`PlayerLocalPropFiltering`, på som standard). Forespørselen om å sette ut en prop inneholder da størrelsesgrensene dine. Hvis proppen overskrider en av dem, avviser spillet den med HUD-meldingen Prop spawn refused og "Over your max download size" eller "Over your max decompressed size". Hvis en prop du har satt ut, likevel ankommer og overskrider en grense, fjerner spillet den med HUD-meldingen Your prop was removed og Blocked by Download Size eller Blocked by Decompressed Size. Når innstillingen er av, er dine egne propper unntatt fra begge grensene.

Den eksperimentelle innstillingen Advanced Safety har egne grenser for avatarer og propper. Den er av som standard og gjelder ikke venners innhold med mindre spilleren slår på dette. Tabellen viser standardverdiene.

| Grense i Advanced Safety | Standardverdi |
|-----------------------|---------|
| Transform-komponenter | 3000 |
| Hierarkidybde | 50 |
| Lydkilder | 128 |
| Rigidbody-komponenter | 32 |
| Begrensningskomponenter | 512 |
| Collidere | 256 |
| Animator-komponenter | 64 |
| Lys (utenom lys merket Not Important) | 2 |
| Partikler | 1 000 000 |
| Partikkelbånd | 10 000 |
| Mesher | 100 |
| Polygoner | 2 000 000 |
| Projektorer | 20 |

Med Advanced Safety på begrenser spillet også partikkelpuljer til 10 000, kollisjonsformer for partikler til 256, polygoner for meshpartikler til 100 000, materialer til 750 og verdier i Spring Joint til 512 000. Spillet beholder først komponenter på aktive objekter høyt oppe i hierarkiet og fjerner resten.

## Grenser fra eldre versjonsmerknader [#limits-from-older-release-notes]

Enkelte grenser som ble kunngjort i tidligere utgivelser, finnes ikke i gjeldende spillbuild. Grensen på 1000 gjengivelseskomponenter per avatar og per prop (2025r181) gjelder ikke lenger. I gjeldende build begrenses gjengivelseskomponentene bare av grensene under Advanced Safety ovenfor, hvis spilleren slår på denne innstillingen. Regelen for RectMask2D på propper (én per prop med høyst 250 gjengivelseskomponenter under seg fra 2022r170) er også fjernet. `RectMask2D` er tillatt både på propper og i verdener. Grensen på 256 pekere som ble kunngjort for avatarer i 2026r181, gjelder bare din egen avatar. Andre spilleres avatarer har en grense på 64.

## Relaterte emner [#related]

Se [Tillatte komponenter](/cck/allowed-components) for hvilke komponenter som beholdes, [Innholdsfiltrering](/cck/content-filtering) for spillernes filterinnstillinger og [WASM-grenser](/wasm/limits) for skriptbudsjetter.
