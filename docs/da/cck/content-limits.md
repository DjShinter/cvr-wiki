---
title: "Indholdsgrænser"
description: "Faste grænser for avatarer, props og verdener ved indlæsning i det aktuelle spilbuild samt spillets håndtering af indhold, der overskrider dem."
tags: [cck, avatars, props, worlds, limits, reference]
source: "ABI_RC.Core.Util.ContentFiltering.ContentFilter (Assembly-CSharp.dll)"
sourceHash: "42c587c92313"
---

Før en avatar, prop eller verden vises, kører spillet et indholdsfilter, der fjerner ikke-tilladte komponenter og håndhæver faste grænser. Oversigten viser grænserne for hver indholdstype, så du kan tage højde for dem i editoren.

Oplysningerne er kontrolleret mod det stabile 2026.4.0-build (public, build 27217636) og det tilsvarende scriptingbuild (public-scripting, build 27217775). [Tilladte komponenter](/cck/allowed-components) viser, hvilke komponenter der overhovedet må bruges.

## Anvendelse af grænser [#how-the-filter-applies-limits]

Filteret (`ABI_RC.Core.Util.ContentFiltering.ContentFilter`) gennemgår alle komponenter under indholdets rod, også på inaktive objekter, i den rækkefølge Unitys `GetComponentsInChildren` returnerer dem. Filteret fjerner komponenter, der ikke består en kontrol, sammen med andre komponenter på samme GameObject, hvis `[RequireComponent]` kræver den fjernede komponent. Når antalsgrænsen nås, beholder filteret de første komponenter og fjerner de senere. En kilde langt nede eller sent i hierarkiet fjernes derfor først.

Spillet filtrerer avatarer og props to gange, først når det klargør bundlets prefab, og igen for hver oprettet kopi. For verdener kører begge gennemløb ved indlæsning af scenen. Spillet fordeler arbejdet pr. kopi, herunder materialekopier og antalsgrænser, over flere billeder med et delt budget på 3 ms pr. billede for alle samtidige indlæsninger. Slå detaljeret logning for indholdsfilteret til under de eksperimentelle indstillinger for at se, hvilke komponenter spillet fjerner, og hvorfor.

## Avatarer [#avatars]

| Grænse | Værdi | Virkning |
|-------|-------|----------------------|
| Lydkilder | 100 pr. avatar | Spillet fjerner den 101. `AudioSource` og alle senere kilder. |
| Lydfiltre | 100 pr. avatar | Spillet tæller Unitys seks lydfilterkomponenter og `SteamAudioSource` og fjerner overskydende komponenter. |
| Aktive pointere og triggere | 256 på din egen avatar, 64 på hver anden spillers avatar | Spillet fjerner den tidligst registrerede kontakt på avataren for at gøre plads. Se [Pointere og triggere](#pointers-and-triggers). |
| Kameraer | Kræver en Target Texture | Spillet fjerner kameraer uden en måltekstur og begrænser Depth til 1 til 99. |
| `RectTransform` | Ikke tilladt | Filteret fjerner en ikke-tilladt transform ved at slette hele dens GameObject, inklusive underordnede objekter. |
| Lag | Spillet vælger laget | Spillet flytter alle objekter til lag 8 (PlayerLocal) på din egen avatar og lag 10 (PlayerNetwork) på andre spilleres avatarer. |
| Tags | Nulstilles | Spillet sætter hvert GameObject til `Untagged`. |
| Sortering af renderere | Standardsorteringslag og højst 1 som rækkefølge | Spillet nulstiller `sortingLayerID` og begrænser `sortingOrder` til 1. |
| Collidere uden trigger | Under hofteknoglen på din egen avatar | Spillet fjerner disse collidere. Øvrige collidere får en kinematisk `Rigidbody`, hvis de ikke allerede har en. Reglen påvirker ikke triggercollidere på din egen avatar. |
| Partikelkollision | Rammer aldrig lag 2 (Ignore Raycast) | Spillet fjerner laget fra `collidesWith` og begrænser `colliderForce` til 1.000.000. |
| Scriptstart | 30 sekunder | På scriptingbuildet skal avatarens Lua-scripts være startet inden for `ContentLoadMeta.TaskTimeoutSeconds`, ellers mislykkes indlæsningen med »Async Error«. |

Spillet fjerner komponenter, der kun er tilladt på den lokale avatar, fra kopierne på andre spilleres klienter. Det gælder f.eks. [FPR Exclusion](/cck/components/fpr-exclusion) og [CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger).

## Props [#props]

| Grænse | Værdi | Virkning |
|-------|-------|----------------------|
| Lydkilder | 100 pr. prop | Spillet fjerner efterfølgende `AudioSource`-komponenter. |
| Lydfiltre | 100 pr. prop | Spillet tæller som for avatarer. |
| Videoafspillere | 1 pr. prop | Spillet beholder kun den første [CVR Video Player](/cck/components/cvr-video-player). |
| Aktive pointere og triggere | 64 pr. prop | Spillet fjerner den tidligst registrerede kontakt på proppen. |
| Canvas-komponenter | Kun World Space | Spillet fjerner en `Canvas` i Screen Space Overlay eller Screen Space Camera sammen med dens GameObject og underordnede objekter. |
| Kameraer | Kræver en Target Texture | Spillet fjerner kameraer uden en måltekstur og begrænser Depth til 1 til 99. |
| Lag | 0, 1, 2, 4, 5, 6, 7, 11 og 12 | Spillet ændrer andre lag til 0 (Default). |
| Tags | Nulstilles | Spillet sætter hvert GameObject til `Untagged`. |
| Sortering af renderere | Standardsorteringslag og højst 1 som rækkefølge | Samme regel som for avatarer. |
| Indlejrede indholdsrødder | Ikke tilladt | Roden [CVR Spawnable](/cck/components/cvr-spawnable) er selve proppen. Spillet fjerner yderligere `CVRSpawnable`- eller `CVRAvatar`-komponenter inde i proppen. |
| [CVR Interactable](/cck/components/cvr-interactable) | Kun triggere tilladt for props | Spillet fjerner triggere uden for prop-listen og handlinger af typen Spawn Object. Det sætter alle øvrige handlinger til Local Not Networked. |
| Lokale Lua-scripts | Kun spilleren, der spawnede proppen | Spillet fjerner en `CVRLuaClientBehaviour` med Local Only slået til hos alle andre end spilleren, der spawnede proppen. |
| Partikelkollision | Samme regel som for avatarer | Spillet fjerner lag 2 og begrænser `colliderForce` til 1.000.000. |
| Scriptstart | 30 sekunder | Samme regel som for avatarer. Proppen kan ikke indlæses og får »Async Error«. |

De tilladte lag er Default (0), TransparentFX (1), Ignore Raycast (2), Water (4), UI (5), PassPlayer (6), BlockPlayer (7), MirrorReflection (11) og CameraOnly (12).

## Verdener [#worlds]

| Grænse | Værdi | Virkning |
|-------|-------|----------------------|
| Lydkilder, lydfiltre og videoafspillere | Ingen grænse | Verdensprofilen angiver ingen antalsgrænser. |
| Aktive pointere og triggere | Resterende pladser af 4096 | Verdener har ingen særskilt grænse og deler scenens kapacitet med avatarer og props. |
| Reserverede lag | 9, 13, 14 og 15 | Spillet flytter objekter fra PlayerClone (9), de to reserverede CVR-lag (13 og 14) og UIInternal (15) til lag 0. Det gælder også træ-prefabs på en `Terrain`. |
| Tags | Nulstilles | Spillet sætter hvert GameObject til `Untagged`. |
| Kameraer | Depth fra 1 til 99 | Spillet begrænser Depth. Det beholder kameraer uden Target Texture, men slår dem fra. |
| `CVRWorld` | Præcis én, påkrævet | Indlæsningen mislykkes, hvis scenen ikke har en [CVR World](/cck/components/cvr-world). |
| LOD-bias | 2 ved et synsfelt på 60 grader | Spillet sætter værdien til `2 * tan(fov / 2) / tan(30)` ved hver indlæsning ud fra det aktive kameras synsfelt. |

## Pointere og triggere [#pointers-and-triggers]

[CVR Pointer](/cck/components/cvr-pointer) og triggerkomponenterne bruger ikke længere Unity-collidere. Spillet omdanner dem til kontaktsendere eller kontaktmodtagere i `NAK.Contacts.ContactManager`, som bruger faste grænser fra `NAK.Contacts.ContactLimits`.

| Grænse | Værdi | Virkning |
|-------|-------|----------------------|
| Kontakter i scenen | 4096 | Når scenen er fuld, registrerer spillet ingen nye aktiverede pointere eller triggere. |
| Din egen avatar | 256 | Når en ny kontakt aktiveres, afregistrerer spillet avatarens tidligst registrerede kontakt. |
| Andre spilleres avatarer | 64 pr. avatar | Samme afregistrering. |
| Hver prop | 64 | Samme afregistrering. |
| Verdenen | Ingen særskilt grænse | Kun den samlede grænse på 4096 gælder. |
| Automatiske spillerpointere | Tæller ikke mod avatarens grænse | De automatiske pointere Head, Hand, Finger, Foot, Torso og Mouth tilhører spilleren. De tæller med i scenens samlede grænse på 4096, men ikke i avatarens grænse på 256 eller 64. |
| Typer pr. trigger | 16 | Triggeren bruger kun de første 16 tilladte typer. Hvis den har en liste over tilladte pointere, bruger den i stedet de første 16 poster fra den liste. |
| Partikelpointere | 2 kontakter pr. pointer | En pointer på et Particle System bruger to kugleformede sendere. Den bruger højst 2 indtrædende partikler pr. triggerhændelse, og hver sender er aktiv i 10 billeder. |
| Nye kollisionspar | 512 pr. billede | Spillet registrerer ikke par ud over 512 i det pågældende billede. |

Kun aktiverede kontakter tæller. En pointer, som spillet afregistrerer, forbliver uregistreret, indtil dens GameObject eller komponent slås fra og til igen. Spillet sammenligner tags med små bogstaver, så `Hand` og `hand` matcher.

## Rendering og teksturer [#rendering-and-textures]

| Indstilling | Værdi | Virkning |
|---------|-------|--------|
| Skin-vægte | 4 knogler pr. vertex | Begge kvalitetsniveauer, Low PC og High PC, bruger fire skin-vægte, så spillet kasserer efterfølgende vægte. |
| Mipmap-streaming | Til som standard | Teksturbudgettet er 80 procent af grafikkortets hukommelse i MB. Hvis det giver mindre end 2048 MB, slår spillet streaming fra. Spillere kan slå funktionen fra under de eksperimentelle indstillinger. |
| Reduktion af mipmap-niveau | Højst 2 | Kvalitetsindstillingerne tillader højst to lavere mipmap-niveauer for en tekstur. |
| Renderkø for navneskilte | 3010 | Tekst på navneskilte, indikatorer og chatbobler tegnes i kø 3010. Materialer med et højere kønummer tegnes bagefter og kan dække dem. |
| Kameraets Depth | 1 til 99 | Gælder kameraer i alle indholdstyper. |

Mipmap-streaming påvirker kun teksturer, der er importeret med Streaming Mipmaps slået til. Spillets kvalitetsindstillinger bestemmer skin-vægte og reduktion af mipmap-niveau.

## Spillerskalering og verdensgrænser [#player-scaling-and-world-bounds]

| Grænse | Værdi | Virkning |
|-------|-------|----------------------|
| Avatarhøjde valgt af spilleren | 0,2 m til 5 m | Spillet begrænser skalering via gestus og menu med `UniversalScaling.UserMinHeight` og `UserMaxHeight`. |
| Avatarhøjde fra andre kilder | 0,01 m til 10.000 m | `AbsoluteMinHeight` og `AbsoluteMaxHeight` begrænser højder angivet via OSC og af spillet selv. |
| Afstand fra verdens nulpunkt | 50.000 m | `CVRTools.MaxWorldBounds`. Spillet afviser teleportering og bevægelse, der ender uden for grænsen, og respawner spilleren, hvis spilleren sætter sig i et sæde uden for grænsen eller på anden vis ender udenfor. |

Spillet kontrollerer respawnhøjden separat som beskrevet under [CVR World](/cck/components/cvr-world).

## Spillerens egne grænser [#limits-viewers-set]

Hver spillers indholdsfilter afgør særskilt for venner og alle andre, om spillet fjerner kategorier som lyd, lydfiltre, lyd med lang rækkevidde, partikler, kameraer, lys, collidere, dynamiske knogler, scripts eller brugerdefinerede shadere fra avatarer og props. [Tilladte komponenter](/cck/allowed-components) angiver kategorien for hver komponent. Lydkilder med Spatial Blend under 1 tæller som lyd med lang rækkevidde.

Spilleren kan også sætte en maksimal downloadstørrelse. Grænsen gælder kun andre spilleres avatarer og er som standard slået fra (0). Spillet viser »Blocked by Max Size«, hvis avataren overskrider grænsen.

Den eksperimentelle indstilling Advanced Safety har egne grænser for avatarer og props. Den er slået fra som standard og gælder kun for venners indhold, hvis spilleren tilvælger det. Tabellen viser standardværdierne.

| Grænse i Advanced Safety | Standard |
|-----------------------|---------|
| Transform-komponenter | 3000 |
| Hierarkiets dybde | 50 |
| Lydkilder | 128 |
| Rigidbody-komponenter | 32 |
| Constraints | 512 |
| Collidere | 256 |
| Animator-komponenter | 64 |
| Lyskilder (undtagen lys med Not Important) | 2 |
| Partikler | 1.000.000 |
| Partikelbånd | 10.000 |
| Meshes | 100 |
| Polygoner | 2.000.000 |
| Projektorer | 20 |

Med Advanced Safety slået til begrænser spillet også partikeludbrud til 10.000, former til partikelkollision til 256, polygoner i meshpartikler til 100.000, materialer til 750 og værdier i Spring Joint til 512.000. Spillet beholder først komponenter på aktive objekter tæt ved roden og fjerner resten.

## Grænser fra ældre udgivelsesnoter [#limits-from-older-release-notes]

Nogle tidligere grænser findes ikke i det aktuelle build. Spillet tæller ikke længere renderere ved indlæsning eller filtrering, så grænsen på 1000 pr. avatar og prop fra 2025r181 er væk. Reglen fra 2022r170 om én RectMask2D pr. prop med højst 250 renderere under den er også fjernet. Spillet tillader `RectMask2D` på props og i verdener. Grænsen på 256 pointere fra 2026r181 gælder kun din egen avatar. Andre spilleres avatarer får 64 hver.

## Relaterede sider [#related]

Implementeringen ligger i `ABI_RC.Core.Util.ContentFiltering.ContentFilter`, `ABI_RC.Core.Util.ContentFiltering.ComponentHandlers`, `ABI_RC.Core.Util.ContentFiltering.ContentProfiles`, `ABI_RC.Core.Util.ContentFiltering.ContentPermissions`, `ABI_RC.Core.Util.ContentFiltering.AdvancedSafety`, `ABI_RC.Systems.ContentLoading.ContentLoadMeta`, `NAK.Contacts.ContactManager`, `NAK.Contacts.ContactLimits`, `ABI_RC.Systems.AvatarScaling.UniversalScaling` og `ABI_RC.Core.CVRTools` i `Assembly-CSharp.dll`. Se [Tilladte komponenter](/cck/allowed-components) om komponentfiltrering og [WASM-grænser](/wasm/limits) om scriptbudgetter.
