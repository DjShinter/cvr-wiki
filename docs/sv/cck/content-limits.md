---
title: "Innehållsgränser"
description: "Samtliga fasta gränser som den aktuella spelbuilden tillämpar vid inläsning av avatarer, props och världar, med gränsvärden och följder när de överskrids."
tags: [cck, avatars, props, worlds, limits, reference]
source: "ABI_RC.Core.Util.ContentFiltering.ContentFilter (Assembly-CSharp.dll)"
sourceHash: "1c1a7abab867"
---

Innan en avatar, prop eller värld visas tar spelet bort otillåtna komponenter och tillämpar ett antal fasta gränser. Här anges gränserna per innehållstyp, så att de kan beaktas redan när innehållet byggs och inte upptäcks först när det slutar fungera utanför redigeraren.

Uppgifterna har kontrollerats mot den publika builden 27800784 (31 december 2026). Raderna om skriptstart gäller builden med skriptstöd (public-scripting, build 27800895). Vilka komponenter som över huvud taget får användas framgår av den separata listan över [tillåtna komponenter](/cck/allowed-components).

## Tillämpning av gränserna [#how-limits-are-applied]

Spelet kontrollerar alla komponenter under innehållets rotobjekt, även på inaktiva objekt, i den ordning som Unitys `GetComponentsInChildren` returnerar dem (djupet först, i hierarkins ordning). En komponent som inte klarar en kontroll tas bort tillsammans med alla komponenter på samma GameObject som kräver den via `[RequireComponent]`. När en antalsgräns nås behålls de första komponenterna i ordningen och resten tas bort. En källa på ett barnobjekt som ligger djupt eller sent i hierarkin är därför den som försvinner.

Antalsgränserna gäller för varje kopia av en avatar eller prop när den spawnas, på varje klient, så att alla kopior omfattas av samma gränsvärden. Spelaren får inget meddelande när något tas bort. Aktivera Enable Verbose Logging under Content Filter i inställningarna under Experimental och läs loggen för att se vad som försvann, enligt avsnittet [Kontroll av borttagna komponenter](/cck/allowed-components#finding-out-what-was-removed).

## Avatarer [#avatars]

| Gräns | Värde | Följd vid överskridande |
|-------|-------|----------------------|
| Ljudkällor | 100 per avatar | Den 101:a komponenten `AudioSource` och alla efterföljande tas bort. |
| Ljudfilter | 100 per avatar | Unitys sex ljudfilterkomponenter samt `SteamAudioSource` räknas. Överskjutande komponenter tas bort. |
| Aktiva pekare och utlösare | 256 på den egna avataren, 64 på andra spelares | Den äldsta registrerade kontakten på avataren tas bort för att ge plats. Se [pekare och utlösare](#pointers-and-triggers). |
| Kameror | Target Texture krävs | Kameror utan måltextur tas bort. Depth begränsas till intervallet 1 till 99. |
| `RectTransform` | Otillåten | Hela GameObject inklusive barnobjekt raderas, eftersom filtret tar bort en otillåten transformkomponent genom att förstöra dess GameObject. |
| Lager | Bestäms av spelet | Alla objekt flyttas till lager 8 (PlayerLocal) på den egna avataren och lager 10 (PlayerNetwork) på andra spelares avatarer. |
| Taggar | Återställs | Varje GameObject får taggen `Untagged`. |
| Renderarnas sortering | Standardsorteringslager, sorteringsordning högst 1 | `sortingLayerID` återställs och `sortingOrder` begränsas till 1. |
| Colliders som inte är utlösare | Under höftbenet på den egna avataren | Tas bort. Colliders som behålls får en kinematisk `Rigidbody` om de saknar en sådan. Colliders som fungerar som utlösare på den egna avataren påverkas inte av regeln. |
| Partikelkollisioner | Träffar aldrig lager 2 (Ignore Raycast) | Lagret tas bort från `collidesWith` och `colliderForce` begränsas till 1 000 000. |
| Skriptstart | 30 sekunder | I builden med skriptstöd måste avatarens Lua- och WASM-skript slutföra initieringen inom 30 sekunder. Annars misslyckas inläsningen på den berörda klienten och loggen visar `Async tasks of ... did not finish in 30 seconds`. Andra spelare på sådana klienter ser reservfiguren som ett rött hologram med statusen Failed to load på namnskylten. Om felet uppstår på den egna klienten används den röda reservfiguren som egen avatar. Avatarinläsningen misslyckas även om ett Lua-skript kastar ett undantag under initieringen. Ett fel vid initiering av WASM loggas enbart och avataren läses in med WASM-skripten stoppade. |
| Synkroniserade parametrar | 3200 bitar | Parametrar utanför budgeten förblir lokala utan varning. Se [beräkning av AAS-budgeten](/avatars/aas-bookkeeping/). |

Komponenter som enbart är tillåtna på den lokala avataren (exempelvis [FPR Exclusion](/cck/components/fpr-exclusion) och [CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger)) tas bort från de kopior som visas för andra spelare.

## Props [#props]

| Gräns | Värde | Följd vid överskridande |
|-------|-------|----------------------|
| Ljudkällor | 100 per prop | Efterföljande komponenter av typen `AudioSource` tas bort. |
| Ljudfilter | 100 per prop | Räknas på samma sätt som på avatarer. |
| Videospelare | 1 per prop | Endast den första [CVR Video Player](/cck/components/cvr-video-player) behålls. |
| Aktiva pekare och utlösare | 64 per prop | Den äldsta registrerade kontakten på propen tas bort. |
| Canvas | Bara World Space | En `Canvas` i läget Screen Space Overlay eller Screen Space Camera raderas tillsammans med sitt GameObject och dess barnobjekt. |
| Kameror | Target Texture krävs | Kameror utan måltextur tas bort. Depth begränsas till 1 till 99. |
| Lager | 0, 1, 2, 4, 5, 6, 7, 11 och 12 | Alla övriga lager ändras till 0 (Default). |
| Taggar | Återställs | Varje GameObject får taggen `Untagged`. |
| Renderarnas sortering | Standardsorteringslager, sorteringsordning högst 1 | Samma regel som för avatarer. |
| Nästlade rotkomponenter för innehåll | Otillåtna | Rotens [CVR Spawnable](/cck/components/cvr-spawnable) utgör själva propen. En ytterligare `CVRSpawnable` eller en `CVRAvatar` inne i propen tas bort. |
| [CVR Interactable](/cck/components/cvr-interactable) | Bara utlösare för props | Utlösare som inte ingår i listan för props tas bort, alla åtgärder ändras till Local Not Networked och operationer av typen Spawn Object tas bort. |
| Lokala Lua-skript | Bara spelaren som spawnade propen | En [CVR Lua Client Behaviour](/cck/components/cvr-lua-client-behaviour) med Local Only aktiverat tas bort på alla klienter utom hos spelaren som spawnade propen. |
| Partikelkollisioner | Samma som för avatarer | Lager 2 utesluts och `colliderForce` begränsas till 1 000 000. |
| Skriptstart | 30 sekunder | Samma regel som för avatarer, med kontroll på varje klient. Om felet uppstår på klienten som spawnade propen visar dess HUD meddelandet Prop Failed to Load med orsaken Async Error, och propen raderas för alla. På övriga klienter uteblir propen på den berörda klienten utan att någon får ett meddelande. I proplistan i Quick Menu markeras den med `Prop failed to load` när listan ställs in för att visa alla kända props i stället för bara spawnade props. |
| Synkvärden och delsynkningar | 160 byte, högst 160 poster per lista | Synkvärden räknas först och därefter delsynkningar. Från och med den första posten som inte ryms upphör synkroniseringen. Loggen visar `<prop name> is over the sync limit, only the first <n> of its <total> sync values will sync` (eller motsvarande för delsynkningar). En lista med fler än 160 poster utelämnas helt. Se [CVR Spawnable](/cck/components/cvr-spawnable). |

Tillåtna lager är Default (0), TransparentFX (1), Ignore Raycast (2), Water (4), UI (5), PassPlayer (6), BlockPlayer (7), MirrorReflection (11) och CameraOnly (12).

## Världar [#worlds]

| Gräns | Värde | Följd vid överskridande |
|-------|-------|----------------------|
| Ljudkällor, ljudfilter, videospelare | Ingen gräns | Världsprofilen har inga antalsgränser. |
| Aktiva pekare och utlösare | Återstående platser av 4096 | Världar har ingen egen gräns utan delar scenens totala antal platser med alla avatarer och props. |
| Reserverade lager | 9, 13, 14 och 15 | Objekt på PlayerClone (9), de två reserverade CVR-lagren (13, 14) eller UIInternal (15) flyttas till lager 0. Det gäller även trädprefabs i en `Terrain`. |
| Taggar | Återställs | Varje GameObject får taggen `Untagged`. |
| Kameror | Depth 1 till 99 | Depth begränsas till intervallet. Kameror utan Target Texture behålls i inaktiverat tillstånd. |
| `CVRWorld` | Exakt en krävs | Om scenen saknar [CVR World](/cck/components/cvr-world) misslyckas inläsningen och loggen visar `The world scene has no CVRWorld!`. |
| [Game Instance Controller](/cck/components/game-instance-controller) | 5 per värld, 16 lag vardera | En kontroller med fler än 16 lag tas bort vid världsinläsningen. När fem kontroller har registrerats ignorerar spelet resten och loggar `Ignoring game instance controller <id>, the world already has 5`. |
| LOD-bias | 2 vid ett synfält på 60 grader | Anges vid varje världsinläsning enligt `2 * tan(fov / 2) / tan(30)`, skalat efter den aktiva kamerans synfält. |
| Nedladdningsstorlek och dekomprimerad storlek | Tillämpas inte | Betraktarnas storleksgränser gäller enbart avatarer och props. |

## Engångsljud [#one-shot-sounds]

[CVR Particle Sound](/cck/components/cvr-particle-sound) och [Gun Controller](/cck/components/gun-controller) spelar upp ljudklipp som engångsljud. Spelet begränsar antalet samtidiga engångsljud i det inlästa innehållet per kategori.

| Kategori | Samtidiga ljud |
|----------|----------------|
| Avatarer | 10 |
| Props | 25 |
| Världar | 50 |

När alla platser i en kategori är upptagna letar spelet efter en annan avatar, prop eller värld i samma kategori som upptar fler platser för engångsljud än den som begär uppspelning skulle göra efter den nya begäran. Om en sådan hittas stoppas det äldsta ljudet hos den som har flest platser och det nya ljudet spelas upp. Annars utelämnas det nya ljudet. Ljud som ännu väntar på en fördröjning baserad på ljudhastigheten räknas redan. En plats frigörs när ljudet slutar spelas eller när tiden från dess schemalagda start har överskridit klippets längd dividerad med tonhöjdsvärdets absolutbelopp (minst 0,1), plus en sekund, beroende på vilket som inträffar först. Om det partikelljud eller vapen som startade ljudet förstörs stoppas ljudet.

En avatar kan alltså inte behålla alla platser på bekostnad av andra avatarer, men varje klient spelar upp högst 10 engångsljud från avatarer samtidigt, fördelat på alla inlästa avatarer. Håll engångsklippen korta och undvik att utlösa många på en gång, eftersom vissa då avbryts eller aldrig hörs.

## Pekare och utlösare [#pointers-and-triggers]

[CVR Pointer](/cck/components/cvr-pointer) och utlösarkomponenterna använder inte längre Unitys colliders. Spelet håller reda på alla aktiverade pekare och utlösare i sitt eget kontaktsystem med fasta kapacitetsgränser.

| Gräns | Värde | Följd vid överskridande |
|-------|-------|----------------------|
| Kontakter i scenen | 4096 | När samtliga platser i scenen är upptagna registreras inga nyaktiverade pekare eller utlösare. |
| Den egna avataren | 256 | När en till kontakt aktiveras avregistreras den äldsta registrerade kontakten på avataren. |
| Andra spelares avatarer | 64 vardera | Samma regel för avregistrering. |
| Varje prop | 64 | Samma regel för avregistrering. |
| Världen | Ingen egen gräns | Begränsas enbart av totalgränsen på 4096. |
| Pekare som spelet lägger till på spelare | Räknas inte per avatar | De automatiska pekarna Head, Hand, Finger, Foot, Torso och Mouth hör till spelaren. De tar därför inte upp någon av avatarens 256 eller 64 platser men räknas in i de 4096 kontakterna. |
| Typer per utlösare | 16 | Endast de första 16 posterna bland utlösarens tillåtna typer används. Om utlösaren har en lista över tillåtna pekare ersätter den listan typerna och begränsas på samma sätt till 16. |
| Partikelpekare | 2 kontakter vardera | En pekare på ett Particle System kan vidröra utlösare med högst två partiklar åt gången. Den hämtar högst två partiklar vid varje Enter-utlösarhändelse i partikelsystemet och placerar en sfär vid varje partikels position. Sfärens storlek är partikelns storlek multiplicerad med Radius Scale i modulen Trigger. Sfären hålls aktiv i 10 bildrutor. |
| Kontrollerade överlappningar | 512 per bildruta | Spelet kontrollerar högst 512 överlappningar mellan pekare och utlösare per bildruta i hela scenen. Befintliga överlappningar behåller sina platser. Nya överlappningar utöver gränsen upptäcks inte under den bildrutan. |

Endast aktiverade kontakter räknas. En pekare som avregistreras förblir oregistrerad tills dess GameObject eller komponent inaktiveras och aktiveras igen. Taggar jämförs med gemener, så `Hand` och `hand` matchar.

## Rendering och texturer [#rendering-and-textures]

| Inställning | Värde | Effekt |
|---------|-------|--------|
| Skinvikter | 4 ben per vertex | Båda kvalitetsnivåerna som medföljer spelet (Low PC och High PC) använder fyra skinvikter. Vikter efter den fjärde tas bort. |
| Mipmap-strömning | På som standard | Texturbudgeten är 80 procent av grafikkortets minne i MB. Om det motsvarar mindre än 2048 MB stängs strömningen av. Spelare kan stänga av den bland de experimentella inställningarna. |
| Minskning av mipnivå | Högst 2 | Spelets kvalitetsinställningar tillåter att texturströmningen sänker texturens detaljnivå med högst två mipnivåer. |
| Renderingskö för namnskyltar | 3010 | Namnskyltstext, indikatorskyltar och chattbubblor ritas i kö 3010. Ett material med högre kövärde ritas efter dem och kan täcka dem. |
| Kamerans Depth | 1 till 99 | Gäller kameror i samtliga innehållstyper. |

Mipmap-strömning påverkar endast texturer som importerats med Streaming Mipmaps aktiverat. Skinvikterna och minskningen av mipnivå styrs av spelets kvalitetsinställningar och kräver inget skript.

## Spelarskalning och världsgränser [#player-scaling-and-world-bounds]

| Gräns | Värde | Följd vid överskridande |
|-------|-------|----------------------|
| Avatarhöjd som spelaren själv anger | 0,2 m till 5 m | Skalning via gester och menyer begränsas till intervallet. |
| Avatarhöjd från övriga källor | 0,01 m till 10 000 m | Höjder som anges via OSC eller av själva spelet begränsas till intervallet. |
| Avstånd från världens origo | 50 000 m | Teleportering eller förflyttning som skulle sluta utanför gränsen nekas. Försök att sätta sig på ett säte utanför gränsen har ingen effekt. En spelare som hamnar utanför gränsen får respawn. |

Respawnhöjd kontrolleras separat enligt beskrivningen på sidan om [CVR World](/cck/components/cvr-world).

## Gränser som betraktaren anger [#limits-viewers-set]

Vissa komponenter tas bort beroende på vem som betraktar innehållet. Varje spelares inställningar för innehållsfiltrering avgör separat för vänner och övriga spelare om kategorier som ljud, ljudfilter, ljud med lång räckvidd, partiklar, kameror, ljus, colliders, Dynamic Bones, skript och anpassade shaders ska tas bort från avatarer och props. På sidan [Tillåtna komponenter](/cck/allowed-components) anges vilken kategori respektive komponent tillhör. Kategorin Long Range Audio tar inte bort något utan markerar ljud från avatarer och props som ljud med kort räckvidd, enligt beskrivningen av [innehållsfiltrering](/cck/content-filtering#audio).

Varje spelare har även två storleksgränser som ställs in separat för avatarer och props: en nedladdningsstorlek på som standard 200 MB och en dekomprimerad storlek på som standard 500 MB. Nedladdningsstorleken är filstorleken. Den dekomprimerade storleken är det värde som ChilloutVR:s servrar rapporterar för uppladdningen och som i versionsanteckningarna för 2026.6.0 beskrivs som uppskattad minnesanvändning. Spelet kontrollerar först nedladdningsstorleken. En uppladdning som saknar rapporterad dekomprimerad storlek klarar alltid den andra kontrollen, och värdet 0 innebär att ingen gräns tillämpas. Spelare som valde en gräns i den äldre storleksinställningen (Max Avatar Size eller Max Prop Size) behåller den som gräns för nedladdningsstorleken. För övriga spelare är den från början 200 MB och gränsen för dekomprimerad storlek är från början 500 MB för alla.

En del innehåll undantas från gränserna. Den egna avataren kontrolleras aldrig mot de egna gränserna, inklusive Build & Test-avatarer. Detsamma gäller avatarer eller props som spelaren tvingar fram visning av genom individuell moderering. Världar omfattas inte av några storleksgränser.

Om en avatar överskrider någon av betraktarens gränser laddas den inte ned av betraktarens klient. Betraktaren ser avatarens [Lookalike](/avatars/lookalikes) om en sådan finns och visning av Lookalikes är aktiverad för spelaren i fråga, annars visas reservfiguren. Avatarens namnskylt visar statusen Download size eller Decompressed size. Sök i betraktarens logg efter `Blocked download for <avatar id> - MaxDownloadSize` (eller `MaxDecompressedSize`) för att se vilken gräns som stoppade avataren.

En prop som överskrider en gräns spawnas inte på betraktarens klient. Proplistan i Quick Menu märker den med `Prop was filtered: Blocked by Download Size` (eller `Blocked by Decompressed Size`) när listan har ställts in för att visa alla kända props i stället för bara spawnade props. Spelarens egna props omfattas av de egna gränserna så länge de egna propsen filtreras (`PlayerLocalPropFiltering`, på som standard). Spelarens spawnbegäran innehåller då propgränserna. En prop som överskrider någon av dem nekas med HUD-meddelandet Prop spawn refused och texten "Over your max download size" eller "Over your max decompressed size". Om en egen prop ändå kommer fram och överskrider någon av gränserna tas den bort, med HUD-meddelandet Your prop was removed och Blocked by Download Size eller Blocked by Decompressed Size. När inställningen är av undantas de egna propsen från båda gränserna.

Det experimentella alternativet Advanced Safety (av som standard och tillämpas bara på vänners innehåll om spelaren aktiverar det) lägger till ytterligare gränser för avatarer och props. Följande standardvärden gäller.

| Gräns i Advanced Safety | Standardvärde |
|-----------------------|---------|
| Transformkomponenter | 3000 |
| Hierarkidjup | 50 |
| Ljudkällor | 128 |
| Rigidbody-komponenter | 32 |
| Constraints | 512 |
| Colliders | 256 |
| Animator-komponenter | 64 |
| Ljus (exklusive ljus märkta Not Important) | 2 |
| Partiklar | 1 000 000 |
| Partikelband | 10 000 |
| Meshar | 100 |
| Polygoner | 2 000 000 |
| Projektorer | 20 |

Med Advanced Safety aktiverat begränsar spelet även partikelsalvor till 10 000, partiklarnas kollisionsformer till 256, polygoner för meshpartiklar till 100 000, material till 750 och Spring Joint-värden till 512 000. Komponenter på aktiva objekt nära hierarkins rot prioriteras och övriga tas bort.

## Gränser från äldre versionsanteckningar [#limits-from-older-release-notes]

Vissa gränser som presenterades i tidigare utgåvor finns inte i den aktuella spelbuilden. Gränsen på 1000 renderare per avatar och per prop (2025r181) har upphört att gälla. Den aktuella spelbuilden begränsar renderare bara genom de valfria Advanced Safety-gränserna ovan. Även regeln för RectMask2D på props (högst en per prop med högst 250 underordnade renderare, från 2022r170) är borttagen. `RectMask2D` är tillåten på props och i världar. Gränsen på 256 pekare som presenterades för avatarer i 2026r181 gäller bara den egna avataren. Andra spelares avatarer får ha 64.

## Vidare läsning [#related]

[Tillåtna komponenter](/cck/allowed-components) visar vilka komponenter som får finnas kvar, [innehållsfiltrering](/cck/content-filtering) beskriver spelarens filterinställningar och [WASM-gränser](/wasm/limits) tar upp skriptbudgetarna.
