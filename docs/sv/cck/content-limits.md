---
title: "Innehållsgränser"
description: "Fasta gränser som den aktuella spelbuilden tillämpar när avatarer, props och världar läses in, med värden och konsekvenser när innehållet överskrider dem."
tags: [cck, avatars, props, worlds, limits, reference]
source: "ABI_RC.Core.Util.ContentFiltering.ContentFilter (Assembly-CSharp.dll)"
sourceHash: "42c587c92313"
---

Innan en avatar, prop eller värld visas tar spelets innehållsfilter bort otillåtna komponenter och tillämpar fasta gränser. Gränserna per innehållstyp avgör om en konfiguration som fungerar i redigeraren också fungerar i spelet.

Uppgifterna har kontrollerats mot den stabila versionen 2026.4.0 (public, build 27217636) och motsvarande version med skriptstöd (public-scripting, build 27217775). Sidan om [tillåtna komponenter](/cck/allowed-components) listar vilka komponenter som över huvud taget får användas.

## Filtrets tillämpning av gränser [#how-the-filter-applies-limits]

Filtret (`ABI_RC.Core.Util.ContentFiltering.ContentFilter`) går igenom alla komponenter under innehållets rotobjekt i Unitys `GetComponentsInChildren`-ordning, även på inaktiva objekt. Om en komponent inte klarar en kontroll förstörs den tillsammans med alla komponenter på samma GameObject som kräver den via `[RequireComponent]`. När en antalsgräns nås behålls de första komponenterna i ordningen och resten tas bort. En komponent långt ned eller sent i hierarkin är därför den som försvinner.

Avatarer och props filtreras först när paketets prefab förbereds och sedan en gång per spawnad kopia. Världar genomgår båda stegen när scenen läses in. Arbetet per kopia, inklusive materialinstanser och antalsgränser, fördelas över flera bildrutor med en gemensam budget på 3 ms per bildruta för pågående inläsningar. Om den experimentella inställningen för detaljerad filterloggning är på loggar spelet varje komponent som förstörs och orsaken till det. Loggen visar då snabbt varför en komponent saknas i spelet.

## Avatarer [#avatars]

| Gräns | Värde | Konsekvens |
|-------|-------|----------------------|
| Ljudkällor | 100 per avatar | Komponent `AudioSource` nummer 101 och alla efter den tas bort. |
| Ljudfilter | 100 per avatar | Unitys sex ljudfilterkomponenter och `SteamAudioSource` räknas. Överskjutande komponenter tas bort. |
| Aktiva pekare och utlösare | 256 på den egna avataren, 64 på andra spelares avatarer | Den äldsta registrerade kontakten på avataren tas bort för att ge plats. Se [pekare och utlösare](#pointers-and-triggers). |
| Kameror | Target Texture krävs | Kameror utan måltextur tas bort. Depth begränsas till 1 till 99. |
| `RectTransform` | Otillåten | Hela GameObject med underordnade objekt tas bort, eftersom filtret förstör objektet när dess transformkomponent är otillåten. |
| Lager | Bestäms av spelet | Varje objekt flyttas till lager 8 (PlayerLocal) på den egna avataren och till lager 10 (PlayerNetwork) på andra spelares avatarer. |
| Taggar | Återställs | Varje GameObject får taggen `Untagged`. |
| Renderarnas sortering | Standardsorteringslager, sorteringsordning högst 1 | `sortingLayerID` återställs och `sortingOrder` begränsas till 1. |
| Colliders som inte är utlösare | Under höftbenet på den egna avataren | Tas bort. Colliders som behålls får en kinematisk `Rigidbody` om ingen finns. Utlösarcolliders på den egna avataren påverkas inte av regeln. |
| Partikelkollisioner | Träffar aldrig lager 2 (Ignore Raycast) | Lagret tas bort från `collidesWith` och `colliderForce` begränsas till 1 000 000. |
| Skriptstart | 30 sekunder | I versionen med skriptstöd måste avatarens Lua-skript starta inom `ContentLoadMeta.TaskTimeoutSeconds`. Annars misslyckas avatarinläsningen med ”Async Error”. |

Komponenter som bara tillåts på den lokala avataren, exempelvis [FPR Exclusion](/cck/components/fpr-exclusion) och [CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger), tas bort från kopior som andra spelare ser.

## Props [#props]

| Gräns | Värde | Konsekvens |
|-------|-------|----------------------|
| Ljudkällor | 100 per prop | Efterföljande `AudioSource`-komponenter tas bort. |
| Ljudfilter | 100 per prop | Räknas på samma sätt som för avatarer. |
| Videospelare | 1 per prop | Bara den första [CVR Video Player](/cck/components/cvr-video-player) behålls. |
| Aktiva pekare och utlösare | 64 per prop | Den äldsta registrerade kontakten på propen tas bort. |
| Canvas | Bara World Space | En `Canvas` i läget Screen Space Overlay eller Screen Space Camera tas bort tillsammans med sitt GameObject och dess underordnade objekt. |
| Kameror | Target Texture krävs | Kameror utan måltextur tas bort. Depth begränsas till 1 till 99. |
| Lager | 0, 1, 2, 4, 5, 6, 7, 11 och 12 | Övriga lager ändras till 0 (Default). |
| Taggar | Återställs | Varje GameObject får taggen `Untagged`. |
| Renderarnas sortering | Standardsorteringslager, sorteringsordning högst 1 | Samma som för avatarer. |
| Nästlade rotkomponenter | Otillåtna | Rotens [CVR Spawnable](/cck/components/cvr-spawnable) är själva propen. En ytterligare `CVRSpawnable` eller en `CVRAvatar` inuti propen tas bort. |
| [CVR Interactable](/cck/components/cvr-interactable) | Bara utlösare för props | Utlösare utanför listan för props tas bort, varje åtgärd får läget Local Not Networked och operationer av typen Spawn Object tas bort. |
| Lokala Lua-skript | Bara spelaren som spawnade propen | En `CVRLuaClientBehaviour` med Local Only aktiverat tas bort för alla utom spelaren som spawnade propen. |
| Partikelkollisioner | Samma som för avatarer | Lager 2 tas bort och `colliderForce` begränsas till 1 000 000. |
| Skriptstart | 30 sekunder | Samma som för avatarer. Inläsningen misslyckas med ”Async Error”. |

Tillåtna lager är Default (0), TransparentFX (1), Ignore Raycast (2), Water (4), UI (5), PassPlayer (6), BlockPlayer (7), MirrorReflection (11) och CameraOnly (12).

## Världar [#worlds]

| Gräns | Värde | Konsekvens |
|-------|-------|----------------------|
| Ljudkällor, ljudfilter och videospelare | Ingen gräns | Världsprofilen anger ingen antalsgräns. |
| Aktiva pekare och utlösare | Återstående platser av 4096 | Världen saknar egen gräns och delar scenens platser med alla avatarer och props. |
| Reserverade lager | 9, 13, 14 och 15 | Objekt på PlayerClone (9), de två reserverade CVR-lagren (13, 14) eller UIInternal (15) flyttas till lager 0. Samma sak gäller trädprefabs i `Terrain`. |
| Taggar | Återställs | Varje GameObject får taggen `Untagged`. |
| Kameror | Depth 1 till 99 | Depth begränsas. Kameror utan Target Texture behålls men inaktiveras. |
| `CVRWorld` | Exakt en krävs | Inläsningen misslyckas om scenen saknar [CVR World](/cck/components/cvr-world). |
| LOD-bias | 2 vid ett synfält på 60 grader | Beräknas som `2 * tan(fov / 2) / tan(30)` vid varje världsinläsning utifrån den aktiva kamerans synfält. |

## Pekare och utlösare [#pointers-and-triggers]

[CVR Pointer](/cck/components/cvr-pointer) och utlösarkomponenterna använder inte längre Unitys colliders. Varje komponent blir en kontaktsändare eller kontaktmottagare i `NAK.Contacts.ContactManager`, vars fasta kapacitetsgränser finns i `NAK.Contacts.ContactLimits`.

| Gräns | Värde | Konsekvens |
|-------|-------|----------------------|
| Kontakter i scenen | 4096 | När scenen är full registreras inga nyaktiverade pekare eller utlösare. |
| Den egna avataren | 256 | När ytterligare en kontakt aktiveras avregistreras avatarens äldsta registrerade kontakt. |
| Andra spelares avatarer | 64 vardera | Den äldsta kontakten avregistreras på samma sätt. |
| Varje prop | 64 | Den äldsta kontakten avregistreras på samma sätt. |
| Världen | Ingen egen gräns | Begränsas bara av scenens gemensamma gräns på 4096. |
| Pekare som spelet lägger till på spelare | Räknas inte per avatar | De automatiska pekarna Head, Hand, Finger, Foot, Torso och Mouth tillhör spelaren. De räknas därför inte mot avatarens 256 eller 64 platser men ingår i scenens gräns på 4096. |
| Typer per utlösare | 16 | Bara de första 16 posterna i utlösarens lista över tillåtna typer används. Om utlösaren anger en lista över tillåtna pekare används den i stället, med samma gräns på 16. |
| Partikelpekare | 2 kontakter var | En pekare på ett Particle System använder en pool med två sfäriska sändare. Högst 2 inkommande partiklar kopieras per utlösarhändelse och varje sändare hålls aktiv i 10 bildrutor. |
| Nya kollisionspar | 512 per bildruta | Par efter de första 512 samlas inte in under bildrutan. |

Bara aktiverade kontakter räknas. En avregistrerad pekare förblir oregistrerad tills dess GameObject eller komponent inaktiveras och aktiveras igen. Taggar jämförs med gemener, så `Hand` och `hand` matchar.

## Rendering och texturer [#rendering-and-textures]

| Inställning | Värde | Effekt |
|---------|-------|--------|
| Skinvikter | 4 ben per vertex | Spelets båda kvalitetsnivåer, Low PC och High PC, använder fyra skinvikter. Vikter utöver de fyra första tas bort. |
| Mipmap-strömning | På som standard | Texturbudgeten är 80 procent av grafikkortets minne i MB. Om det ger mindre än 2048 MB stängs strömningen av. Spelaren kan stänga av den i de experimentella inställningarna. |
| Minskning av mipmap-nivå | Högst 2 | Spelets kvalitetsinställningar tillåter högst två stegs minskning av texturens mipnivå. |
| Renderingskö för namnskyltar | 3010 | Namnskyltstext, indikatorskyltar och chattbubblor ritas vid 3010. Material med högre kövärde ritas efter dem och kan täcka dem. |
| Kamerans Depth | 1 till 99 | Gäller kameror i alla innehållstyper. |

Mipmap-strömning omfattar bara texturer som importerats med Streaming Mipmaps aktiverat. Skinvikter och minskningen av mipmap-nivån kommer från spelets kvalitetsinställningar.

## Spelarskalning och världsgränser [#player-scaling-and-world-bounds]

| Gräns | Värde | Konsekvens |
|-------|-------|----------------------|
| Avatarhöjd som spelaren väljer | 0,2 m till 5 m | Skalning via gest och meny begränsas av `UniversalScaling.UserMinHeight` och `UserMaxHeight`. |
| Avatarhöjd från övriga källor | 0,01 m till 10 000 m | `AbsoluteMinHeight` och `AbsoluteMaxHeight` används för höjder som anges via OSC och av spelet självt. |
| Avstånd från världens origo | 50 000 m | `CVRTools.MaxWorldBounds`. Teleportering och förflyttning som skulle sluta utanför gränsen nekas. Spelaren får respawn om spelaren sätter sig på ett säte utanför gränsen eller på annat sätt hamnar utanför den. |

Respawnhöjden kontrolleras separat. Se [CVR World](/cck/components/cvr-world).

## Gränser som betraktaren anger [#limits-viewers-set]

Vad som tas bort kan bero på vem som ser innehållet. Varje spelare väljer separat för vänner och övriga spelare om kategorier som ljud, ljudfilter, långdistansljud, partiklar, kameror, ljus, colliders, Dynamic Bones, skript och anpassade shaders ska filtreras bort från avatarer och props. [Tillåtna komponenter](/cck/allowed-components) anger vilken kategori varje komponent hör till. Långdistansljud är en ljudkälla med Spatial Blend under 1.

Spelaren kan också ange en maximal nedladdningsstorlek. Gränsen är av som standard (0) och gäller bara andra spelares avatarer. Avatarer som överskrider den visas som ”Blocked by Max Size”.

Det experimentella alternativet Advanced Safety lägger till egna gränser för avatarer och props. Det är av som standard och tillämpas bara på vänners innehåll om spelaren aktiverar det. Tabellen visar standardvärdena.

| Gräns i Advanced Safety | Standardvärde |
|-----------------------|---------|
| Transformkomponenter | 3000 |
| Hierarkidjup | 50 |
| Ljudkällor | 128 |
| Rigidbody-komponenter | 32 |
| Constraints | 512 |
| Colliders | 256 |
| Animator-komponenter | 64 |
| Ljus (ljus märkta Not Important räknas inte) | 2 |
| Partiklar | 1 000 000 |
| Partikelband | 10 000 |
| Meshar | 100 |
| Polygoner | 2 000 000 |
| Projektorer | 20 |

Med Advanced Safety aktiverat begränsar spelet också partikelutbrott till 10 000, partiklarnas kollisionsformer till 256, polygoner för meshpartiklar till 100 000, material till 750 och värden för Spring Joint till 512 000. Komponenter på aktiva objekt nära toppen av hierarkin behålls först. Övriga tas bort.

## Gränser från äldre versionsanteckningar [#limits-from-older-release-notes]

Vissa tidigare annonserade gränser saknas i den aktuella spelbuilden. Gränsen på 1000 renderare per avatar och prop (2025r181) har tagits bort. Inläsningen och filtret räknar inte längre renderare. Den äldre RectMask2D-regeln för props (högst en per prop med högst 250 underordnade renderare, från 2022r170) har också tagits bort. `RectMask2D` är tillåten på props och i världar. Pekargränsen på 256 som annonserades för avatarer i 2026r181 gäller bara den egna avataren. Andra spelares avatarer får 64.

## Vidare läsning [#related]

Implementationen finns i `ABI_RC.Core.Util.ContentFiltering.ContentFilter`, `ABI_RC.Core.Util.ContentFiltering.ComponentHandlers`, `ABI_RC.Core.Util.ContentFiltering.ContentProfiles`, `ABI_RC.Core.Util.ContentFiltering.ContentPermissions`, `ABI_RC.Core.Util.ContentFiltering.AdvancedSafety`, `ABI_RC.Systems.ContentLoading.ContentLoadMeta`, `NAK.Contacts.ContactManager`, `NAK.Contacts.ContactLimits`, `ABI_RC.Systems.AvatarScaling.UniversalScaling` och `ABI_RC.Core.CVRTools` i `Assembly-CSharp.dll`. [Tillåtna komponenter](/cck/allowed-components) visar vad filtret behåller. Skriptbudgetarna finns under [WASM-gränser](/wasm/limits).
