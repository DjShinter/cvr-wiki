---
title: "Indholdsgrænser"
description: "Alle faste grænser, som det aktuelle spilbuild håndhæver ved indlæsning af avatarer, props og verdener, med værdier og konsekvenser ved overskridelse."
tags: [cck, avatars, props, worlds, limits, reference]
source: "ABI_RC.Core.Util.ContentFiltering.ContentFilter (Assembly-CSharp.dll)"
sourceHash: "1c1a7abab867"
---

Inden en avatar, prop eller verden vises, fjerner spillet de komponenter, som ikke er tilladt, og håndhæver en række faste grænser. Her finder du grænserne for hver indholdstype, så du kan tage højde for dem, inden du bygger noget, der kun virker i editoren.

Alle oplysninger er kontrolleret mod det offentlige build 27800784 (31. december 2026). Rækkerne om scriptopstart stammer fra buildet med scriptunderstøttelse (public-scripting, build 27800895). Oversigten over hvilke komponenter der overhovedet må bruges, findes på [Tilladte komponenter](/cck/allowed-components).

## Håndhævelse af grænser [#how-limits-are-applied]

Spillet kontrollerer alle komponenter under indholdets rodobjekt, også komponenter på inaktive objekter, i den rækkefølge Unitys `GetComponentsInChildren` returnerer dem (dybde først, i hierarkiets rækkefølge). Hvis en komponent ikke består en kontrol, fjernes den sammen med alle komponenter på samme GameObject, som kræver den via `[RequireComponent]`. Når en antalsgrænse nås, beholder spillet de første komponenter i denne rækkefølge og fjerner resten. Det er derfor en kilde langt nede eller sent i hierarkiet, der forsvinder.

Antalsgrænserne gælder for hver kopi af en avatar eller prop, når den spawner, på alle klienter. Alle spilleres kopier er dermed underlagt samme grænser. Spillet viser ingen besked til spilleren, når det fjerner noget. Slå Enable Verbose Logging til under Content Filter i indstillingerne Experimental, og læs loggen for at se, hvad der blev fjernet, som beskrevet i [Sådan finder du fjernede komponenter](/cck/allowed-components#finding-out-what-was-removed).

## Avatarer [#avatars]

| Grænse | Værdi | Konsekvens ved overskridelse |
|-------|-------|----------------------|
| Lydkilder | 100 pr. avatar | Spillet fjerner den 101. `AudioSource` og alle efterfølgende. |
| Lydfiltre | 100 pr. avatar | Spillet tæller Unitys seks lydfilterkomponenter samt `SteamAudioSource`. Overskydende komponenter fjernes. |
| Aktive pointere og triggere | 256 på din egen avatar, 64 på hver anden spillers avatar | Spillet afregistrerer den kontakt på avataren, der har været registreret længst, for at gøre plads. Se [Pointere og triggere](#pointers-and-triggers). |
| Kameraer | Skal have en Target Texture | Spillet fjerner kameraer uden denne indstilling. Depth begrænses til 1 til 99. |
| `RectTransform` | Ikke tilladt | Hele GameObjectet slettes, inklusive underordnede objekter, fordi filteret fjerner en ikke-tilladt transform ved at destruere dens GameObject. |
| Lag | Fastlagt af spillet | Spillet flytter hvert objekt til lag 8 (PlayerLocal) på din egen avatar og lag 10 (PlayerNetwork) på andre spilleres avatarer. |
| Tags | Nulstilles | Alle GameObjects får tagget `Untagged`. |
| Sortering af renderere | Standardsorteringslag, sorteringsrækkefølge højst 1 | Spillet nulstiller `sortingLayerID` og begrænser `sortingOrder` til højst 1. |
| Collidere uden triggerfunktion | Under hofteknoglen på din egen avatar | Øvrige collidere fjernes. Collidere, som bevares, får en kinematisk `Rigidbody`, hvis de ikke allerede har en. Reglen berører ikke trigger-collidere på din egen avatar. |
| Partikelkollision | Rammer aldrig lag 2 (Ignore Raycast) | Spillet fjerner laget fra `collidesWith` og begrænser `colliderForce` til 1.000.000. |
| Scriptopstart | 30 sekunder | I buildet med scriptunderstøttelse skal avatarens Lua- og WASM-scripts være færdige med opsætningen inden for 30 sekunder. Ellers mislykkes indlæsningen af avataren på den pågældende klient, og loggen viser `Async tasks of ... did not finish in 30 seconds`. En anden spiller ser derefter reservefiguren som et rødt hologram med Failed to load på dit navneskilt. På din egen klient bærer du selv den røde reservefigur. Hvis et Lua-script kaster en undtagelse under opsætningen, mislykkes indlæsningen af avataren også. En fejl under opsætning af WASM skrives kun til loggen, og avataren indlæses med stoppede WASM-scripts. |
| Synkroniserede parametre | 3200 bit | Parametre ud over budgettet forbliver lokale uden advarsel. Se [Synkronisering og profiler i AAS](/avatars/aas-bookkeeping/). |

Komponenter, som kun er tilladt på den lokale avatar (f.eks. [FPR Exclusion](/cck/components/fpr-exclusion) og [CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger)), fjernes fra de kopier, andre spillere ser.

## Props [#props]

| Grænse | Værdi | Konsekvens ved overskridelse |
|-------|-------|----------------------|
| Lydkilder | 100 pr. prop | Efterfølgende `AudioSource`-komponenter fjernes. |
| Lydfiltre | 100 pr. prop | Tælles på samme måde som på avatarer. |
| Videoafspillere | 1 pr. prop | Spillet beholder kun den første [CVR Video Player](/cck/components/cvr-video-player). |
| Aktive pointere og triggere | 64 pr. prop | Spillet afregistrerer den kontakt på proppen, der har været registreret længst. |
| Canvas-komponenter | Kun World Space | En `Canvas` i tilstanden Screen Space Overlay eller Screen Space Camera slettes sammen med dens GameObject og underordnede objekter. |
| Kameraer | Skal have en Target Texture | Spillet fjerner kameraer uden denne indstilling. Depth begrænses til 1 til 99. |
| Lag | 0, 1, 2, 4, 5, 6, 7, 11 og 12 | Spillet ændrer alle øvrige lag til 0 (Default). |
| Tags | Nulstilles | Alle GameObjects får tagget `Untagged`. |
| Sortering af renderere | Standardsorteringslag, sorteringsrækkefølge højst 1 | Samme regel som på avatarer. |
| Indlejrede rodobjekter for indhold | Ikke tilladt | [CVR Spawnable](/cck/components/cvr-spawnable) i roden udgør selve proppen. En yderligere `CVRSpawnable` eller en `CVRAvatar` inde i proppen fjernes. |
| [CVR Interactable](/cck/components/cvr-interactable) | Kun triggere tilladt på props | Triggere, der ikke står på listen for props, fjernes. Alle handlinger ændres til Local Not Networked, og Spawn Object-operationer fjernes. |
| Lokale Lua-scripts | Kun spilleren, der spawnede proppen | En [CVR Lua Client Behaviour](/cck/components/cvr-lua-client-behaviour) med Local Only slået til fjernes hos alle andre end spilleren, der spawnede proppen. |
| Partikelkollision | Samme regel som på avatarer | Lag 2 fjernes, og `colliderForce` begrænses til 1.000.000. |
| Scriptopstart | 30 sekunder | Samme regel som på avatarer, kontrolleret på hver klient. Hvis fejlen opstår på klienten hos spilleren, der spawnede proppen, viser spillerens HUD Prop Failed to Load med årsagen Async Error, og spillet sletter proppen hos alle. På andre spilleres klienter udebliver proppen blot, uden at nogen får en besked. Proppen markeres med `Prop failed to load` på proplisten i Quick Menu, når listen er indstillet til at vise alle kendte props frem for kun spawnede props. |
| Synkroniseringsværdier og delsynkroniseringer | 160 byte, højst 160 poster på hver liste | Synkroniseringsværdier tælles først og derefter delsynkroniseringer. Fra og med den første post, der ikke er plads til, synkroniseres intet yderligere, og loggen viser `<prop name> is over the sync limit, only the first <n> of its <total> sync values will sync` (eller tilsvarende for sub-syncs). En liste med over 160 poster udelades helt. Se [CVR Spawnable](/cck/components/cvr-spawnable). |

De tilladte lag er Default (0), TransparentFX (1), Ignore Raycast (2), Water (4), UI (5), PassPlayer (6), BlockPlayer (7), MirrorReflection (11) og CameraOnly (12).

## Verdener [#worlds]

| Grænse | Værdi | Konsekvens ved overskridelse |
|-------|-------|----------------------|
| Lydkilder, lydfiltre, videoafspillere | Ingen grænse | For verdener har spillet ingen antalsgrænser for disse komponenter. |
| Aktive pointere og triggere | Resterende pladser af 4096 | Verdener har ingen særskilt grænse pr. indhold og deler scenens samlede kapacitet med alle avatarer og props. |
| Reserverede lag | 9, 13, 14 og 15 | Spillet flytter objekter på PlayerClone (9), de to reserverede CVR-lag (13, 14) og UIInternal (15) til lag 0. Træprefabs på en `Terrain` behandles på samme måde. |
| Tags | Nulstilles | Alle GameObjects får tagget `Untagged`. |
| Kameraer | Depth fra 1 til 99 | Depth begrænses til intervallet. Spillet beholder kameraer uden Target Texture, men deaktiverer dem. |
| `CVRWorld` | Præcis én, påkrævet | Hvis scenen mangler en [CVR World](/cck/components/cvr-world), mislykkes indlæsningen, og loggen viser `The world scene has no CVRWorld!`. |
| [Game Instance Controller](/cck/components/game-instance-controller) | 5 pr. verden, 16 hold pr. controller | En controller med over 16 hold fjernes ved indlæsning af verdenen. Efter registrering af fem controllere ignorerer spillet resten og skriver `Ignoring game instance controller <id>, the world already has 5` til loggen. |
| LOD bias | 2 ved et synsvinkel på 60 grader | Spillet sætter værdien til `2 * tan(fov / 2) / tan(30)` ved hver indlæsning af en verden, skaleret efter det aktive kameras synsvinkel. |
| Størrelse ved hentning og udpakket størrelse | Ingen grænse | Spillernes størrelsesgrænser gælder kun avatarer og props. |

## Enkeltlyde [#one-shot-sounds]

[CVR Particle Sound](/cck/components/cvr-particle-sound) og [Gun Controller](/cck/components/gun-controller) afspiller deres klip som enkeltlyde. Spillet begrænser, hvor mange af disse lyde der kan afspilles samtidigt på tværs af alt indlæst indhold i hver kategori.

| Kategori | Samtidige lyde |
|----------|----------------|
| Avatarer | 10 |
| Props | 25 |
| Verdener | 50 |

Når en kategori er fuld, leder spillet efter en anden avatar, prop eller verden i kategorien, som har flere aktive enkeltlyde, end det anmodende indhold ville have efter tilføjelse af den nye lyd. Hvis spillet finder en sådan, stopper det den ældste lyd hos det indhold, der har flest lyde, og afspiller den nye lyd. Ellers udelades den nye lyd. En lyd, som venter på den forsinkelse, der skyldes lydens hastighed, tæller allerede med. Spillet frigiver lydens plads, når afspilningen stopper, eller når der fra det planlagte starttidspunkt er gået klippets længde divideret med tonehøjdens absolutte værdi (dog mindst 0,1) plus ét sekund, alt efter hvad der indtræffer først. Hvis komponenten CVR Particle Sound eller våbnet, der startede lyden, destrueres, stopper lyden.

I praksis kan én avatar ikke lægge beslag på alle pladserne på bekostning af de øvrige, men hver klient kan højst afspille 10 enkeltlyde fra avatarer samtidigt, fordelt på alle indlæste avatarer. Hold enkeltlydsklippene korte, og undgå at udløse mange på samme tid, ellers afbrydes nogle af dem eller afspilles slet ikke.

## Pointere og triggere [#pointers-and-triggers]

[CVR Pointer](/cck/components/cvr-pointer) og triggerkomponenterne bruger ikke længere Unitys collidere. Spillet registrerer alle aktiverede pointere og triggere i sit eget kontaktsystem, som har faste kapacitetsgrænser.

| Grænse | Værdi | Konsekvens ved overskridelse |
|-------|-------|----------------------|
| Kontakter i scenen | 4096 | Når scenen er fuld, registreres nyaktiverede pointere og triggere slet ikke. |
| Din egen avatar | 256 | Når endnu en kontakt aktiveres, afregistrerer spillet den kontakt på avataren, der har været registreret længst. |
| Andre spilleres avatarer | 64 pr. avatar | Samme afregistreringsregel. |
| Hver prop | 64 | Samme afregistreringsregel. |
| Verdenen | Ingen særskilt grænse | Kun begrænset af scenens samlede kapacitet på 4096. |
| Pointere, som spillet føjer til spillerne | Tæller ikke med pr. avatar | De automatiske pointere Head, Hand, Finger, Foot, Torso og Mouth tilhører spilleren. De bruger derfor ingen af avatarens 256 eller 64 pladser, men tæller med i de 4096. |
| Typer pr. trigger | 16 | Kun de første 16 poster på triggerens liste over tilladte typer bruges. Hvis triggeren har en liste over tilladte pointere, erstatter den listen over typer og begrænses på samme måde til 16 poster. |
| Partikelpointere | 2 kontakter pr. pointer | En pointer på et Particle System kan berøre triggere med højst to partikler ad gangen. Den tager højst to partikler fra hver Enter-triggerhændelse i partikelsystemet, placerer en kugle ved hver partikels position med en størrelse svarende til partiklens størrelse ganget med Radius Scale i modulet Trigger og holder kuglen aktiv i 10 billeder. |
| Kontrollerede overlap | 512 pr. billede | Spillet kontrollerer højst 512 overlap mellem pointere og triggere i hele scenen pr. billede. Eksisterende kontakter beholder deres plads. Nye overlap ud over grænsen registreres ikke i det pågældende billede. |

Kun aktiverede kontakter tæller med. En pointer, der afregistreres på grund af grænsen, forbliver uregistreret, indtil dens GameObject eller komponent deaktiveres og aktiveres igen. Tags sammenlignes med små bogstaver, så `Hand` og `hand` matcher.

## Rendering og teksturer [#rendering-and-textures]

| Indstilling | Værdi | Virkning |
|---------|-------|--------|
| Knoglevægte | 4 knogler pr. toppunkt | Begge medfølgende kvalitetsniveauer (Low PC og High PC) bruger fire knoglevægte. Vægte ud over de første fire udelades. |
| Mipmapstreaming | Slået til som standard | Teksturbudgettet er 80 procent af grafikkortets hukommelse i MB. Hvis budgettet er mindre end 2048 MB, slår spillet streaming fra. Spillere kan slå den fra i de eksperimentelle indstillinger. |
| Reduktion af mipniveau | Højst 2 | Spillets kvalitetsindstillinger tillader kun, at streamingen reducerer en teksturs opløsning med højst to mipniveauer. |
| Navneskiltenes renderkø | 3010 | Navneskiltets tekst, indikatorfelter og chatbobler renderes ved køværdi 3010. Et materiale med en højere køværdi renderes senere og kan skjule dem. |
| Kameraets Depth | 1 til 99 | Gælder kameraer i alle indholdstyper. |

Mipmapstreaming påvirker kun teksturer, der er importeret med Streaming Mipmaps slået til. Antallet af knoglevægte og reduktionen af mipniveau bestemmes af spillets kvalitetsindstillinger frem for et script.

## Spillerskalering og verdensgrænser [#player-scaling-and-world-bounds]

| Grænse | Værdi | Konsekvens ved overskridelse |
|-------|-------|----------------------|
| Avatarhøjde, du selv indstiller | 0,2 m til 5 m | Skalering med gestus eller via menuen begrænses til dette interval. |
| Avatarhøjde fra andre kilder | 0,01 m til 10.000 m | Højder angivet via OSC eller af spillet selv begrænses til dette interval. |
| Afstand fra verdens nulpunkt | 50.000 m | Spillet afviser teleportering eller bevægelse, der ville føre spilleren uden for grænsen. Det har ingen virkning at sætte sig på et sæde uden for grænsen. En spiller, der ender uden for grænsen, respawner. |

Respawnhøjden kontrolleres særskilt som beskrevet på [CVR World](/cck/components/cvr-world).

## Spillernes egne grænser [#limits-viewers-set]

Visse komponenter fjernes afhængigt af indstillingerne hos spilleren, der ser dit indhold. Hver spillers indholdsfilter afgør særskilt for venner og andre spillere, om kategorier som lyd, lydfiltre, lyd med lang rækkevidde, partikler, kameraer, lys, collidere, dynamiske knogler, scripts og brugerdefinerede shadere fjernes fra avatarer og props. På [Tilladte komponenter](/cck/allowed-components) kan du se, hvilken kategori hver komponent tilhører. Kategorien for lyd med lang rækkevidde fjerner ingen komponenter. Den markerer lyden fra avatarer og props som lyd med kort rækkevidde som beskrevet på [Indholdsfiltrering](/cck/content-filtering#audio).

Hver spiller har også to størrelsesgrænser, som indstilles særskilt for avatarer og props. Størrelsen ved hentning er som standard 200 MB, og den udpakkede størrelse er som standard 500 MB. Størrelsen ved hentning er filens størrelse. Den udpakkede størrelse er den værdi, ChilloutVRs servere angiver for den uploadede fil, beskrevet i udgivelsesnoterne til 2026.6.0 som det anslåede hukommelsesforbrug. Spillet kontrollerer størrelsen ved hentning først. En upload uden en angivet udpakket størrelse består altid den anden kontrol, og en grænse på 0 betyder, at der ingen grænse er. En spiller, der havde valgt en grænse i den tidligere indstilling med kun én størrelsesgrænse (Max Avatar Size eller Max Prop Size), beholder den som grænse for størrelsen ved hentning. Alle andre spilleres grænse for størrelse ved hentning starter på 200 MB, og hos alle spillere starter grænsen for udpakket størrelse på 500 MB.

Enkelte typer indhold er undtaget fra disse grænser. Spillet kontrollerer aldrig din egen avatar mod dine egne grænser, heller ikke avatarer fra Build & Test. Det samme gælder avatarer eller props, som spilleren har valgt at gennemtvinge visningen af via personlig moderation. Verdener har ingen størrelsesgrænser.

Hvis din avatar overskrider en af grænserne hos en spiller, henter spillerens klient den ikke. Spilleren ser din [Lookalike](/avatars/lookalikes), hvis avataren har en, og spilleren har valgt at vise Lookalikes for dig. Ellers ser spilleren reservefiguren. Status på dit navneskilt viser Download size eller Decompressed size. Søg efter `Blocked download for <avatar id> - MaxDownloadSize` (eller `MaxDecompressedSize`) i den pågældende spillers log for at se, hvilken grænse der blokerede avataren.

Hvis en prop overskrider en grænse hos en spiller, spawnes den ikke på spillerens klient. Proplisten i spillerens Quick Menu markerer den med `Prop was filtered: Blocked by Download Size` (eller `Blocked by Decompressed Size`), når listen er indstillet til at vise alle kendte props frem for kun spawnede props. Dine egne props er underlagt dine egne grænser, så længe filtrering af egne props er slået til (`PlayerLocalPropFiltering`, som er slået til som standard). Din anmodning om at spawne en prop indeholder da dine størrelsesgrænser, og en prop, der overskrider en af dem, afvises med HUD-beskeden Prop spawn refused og "Over your max download size" eller "Over your max decompressed size". Hvis en af dine props alligevel modtages og overskrider en grænse, fjernes den med HUD-beskeden Your prop was removed og Blocked by Download Size eller Blocked by Decompressed Size. Når indstillingen er slået fra, er dine egne props undtaget fra begge grænser.

Den eksperimentelle indstilling Advanced Safety føjer yderligere grænser til avatarer og props. Den er som standard slået fra og anvendes ikke på venner, medmindre spilleren også slår det til. Standardværdierne er følgende.

| Grænse i Advanced Safety | Standard |
|-----------------------|---------|
| Transformer | 3000 |
| Hierarkidybde | 50 |
| Lydkilder | 128 |
| Rigidbody-komponenter | 32 |
| Constraints | 512 |
| Collidere | 256 |
| Animator-komponenter | 64 |
| Lys (lys med Not Important tæller ikke med) | 2 |
| Partikler | 1.000.000 |
| Partikelbånd | 10.000 |
| Mesh | 100 |
| Polygoner | 2.000.000 |
| Projector-komponenter | 20 |

Med Advanced Safety slået til begrænser spillet også partikelbyger til 10.000, kollisionsformer for partikler til 256, polygoner i meshpartikler til 100.000, materialer til 750 og værdier for spring joints til 512.000. Spillet bevarer først komponenter på aktive objekter højt oppe i hierarkiet og fjerner resten.

## Grænser fra tidligere udgivelsesnoter [#limits-from-older-release-notes]

Visse grænser fra tidligere udgivelser findes ikke i det aktuelle build. Grænsen på 1000 renderere pr. avatar og pr. prop (2025r181) gælder ikke længere. Det aktuelle spilbuild begrænser kun renderere via de valgfrie grænser i Advanced Safety ovenfor. Reglen om RectMask2D på props (én pr. prop med højst 250 renderere under sig, fra 2022r170) er også fjernet. `RectMask2D` er nu tilladt på props og i verdener. Grænsen på 256 pointere, som blev annonceret for avatarer i 2026r181, gælder kun din egen avatar. Hver anden spillers avatar har en grænse på 64.

## Relaterede sider [#related]

Se [Tilladte komponenter](/cck/allowed-components) for at finde ud af, hvilke komponenter spillet overhovedet bevarer, [Indholdsfiltrering](/cck/content-filtering) for spillernes filterindstillinger og [WASM-grænser](/wasm/limits) for scriptbudgetter.
