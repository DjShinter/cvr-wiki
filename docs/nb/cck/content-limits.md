---
title: "Innholdsgrenser"
description: "Faste grenser for avatarer, propper og verdener i gjeldende spillbuild, med verdiene og hva som skjer når innhold overskrider dem."
tags: [cck, avatars, props, worlds, limits, reference]
source: "ABI_RC.Core.Util.ContentFiltering.ContentFilter (Assembly-CSharp.dll)"
sourceHash: "42c587c92313"
---

Før en avatar, prop eller verden vises, filtrerer spillet bort komponenter det ikke tillater og håndhever faste grenser. Oversikten viser grensene per innholdstype, slik at du kan ta hensyn til dem før du bygger noe som bare virker i editoren.

Opplysningene er kontrollert mot den stabile 2026.4.0-builden (public, build 27217636) og den tilsvarende builden med skriptstøtte (public-scripting, build 27217775). Se [Tillatte komponenter](/cck/allowed-components) for komponentene hver innholdstype kan bruke.

## Kontroll av grenser ved filtrering [#how-the-filter-applies-limits]

Filteret (`ABI_RC.Core.Util.ContentFiltering.ContentFilter`) går gjennom alle komponenter under innholdsroten, også på inaktive objekter, i rekkefølgen fra `GetComponentsInChildren` i Unity. Hvis en komponent ikke består en sjekk, fjerner spillet den og alle komponenter på samme GameObject som krever den via `[RequireComponent]`. Når antallsgrensen er nådd, beholder spillet de første komponentene i rekkefølgen og fjerner resten. En lydkilde på et objekt langt nede eller sent i hierarkiet er derfor mer utsatt.

Spillet filtrerer avatarer og propper to ganger, først når det klargjør prefaben i pakken, deretter for hver kopi det oppretter. For verdener kjører det begge rundene samtidig ved innlasting av scenen. Materialinstanser og antallsgrenser kontrolleres per kopi over flere bilder. Alle pågående innlastinger deler et budsjett på 3 ms per bilde. Hvis du slår på detaljert logging for innholdsfilteret under de eksperimentelle innstillingene, logger spillet hver komponent det fjerner, med årsaken. Det er den raskeste måten å finne ut hvorfor en komponent mangler i spillet.

## Avatarer [#avatars]

| Grense | Verdi | Virkning ved overskridelse |
|-------|-------|----------------------|
| Lydkilder | 100 per avatar | Spillet fjerner den 101. `AudioSource` og alle etter den. |
| Lydfiltre | 100 per avatar | De seks lydfilterkomponentene i Unity og `SteamAudioSource` teller med. Spillet fjerner filtrene over grensen. |
| Aktive pekere og utløsere | 256 på din egen avatar, 64 på andres | Spillet fjerner den eldste registreringen på avataren for å gjøre plass. Se [Pekere og utløsere](#pointers-and-triggers). |
| Kameraer | Krever Target Texture | Spillet fjerner kameraer uten måltekstur. Det begrenser Depth til 1 til 99. |
| `RectTransform` | Ikke tillatt | Spillet fjerner et ikke-tillatt Transform ved å slette hele GameObject-et og alle underordnede objekter. |
| Lag | Fastsettes av spillet | Spillet flytter alle objekter til lag 8 (PlayerLocal) på din egen avatar og lag 10 (PlayerNetwork) på andre spilleres avatarer. |
| Tagger | Tilbakestilles | Spillet setter alle GameObjects til `Untagged`. |
| Sortering for rendere | Standard sorteringslag, rekkefølge på høyst 1 | Spillet tilbakestiller `sortingLayerID` og begrenser `sortingOrder` til 1. |
| Collidere uten trigger | Under hoftebeinet på din egen avatar | Spillet fjerner dem. Collidere som blir igjen, får en kinematisk `Rigidbody` hvis de mangler en. Regelen gjelder ikke trigger-collidere på din egen avatar. |
| Partikkelkollisjon | Treffer aldri lag 2 (Ignore Raycast) | Spillet fjerner laget fra `collidesWith` og begrenser `colliderForce` til 1 000 000. |
| Oppstart av skript | 30 sekunder | I builden med skriptstøtte må Lua-skriptene på avataren fullføre oppstarten innen `ContentLoadMeta.TaskTimeoutSeconds`. Ellers mislykkes innlastingen med «Async Error». |

Spillet fjerner komponenter som bare er tillatt på den lokale avataren, fra kopiene andre spillere ser. Det gjelder for eksempel [FPR Exclusion](/cck/components/fpr-exclusion) og [CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger).

## Propper [#props]

| Grense | Verdi | Virkning ved overskridelse |
|-------|-------|----------------------|
| Lydkilder | 100 per prop | Spillet fjerner de senere `AudioSource`-komponentene. |
| Lydfiltre | 100 per prop | Spillet teller på samme måte som for avatarer. |
| Videospillere | 1 per prop | Spillet beholder bare den første [CVR Video Player](/cck/components/cvr-video-player). |
| Aktive pekere og utløsere | 64 per prop | Spillet fjerner den eldste registreringen på proppen. |
| Canvas-komponenter | Bare World Space | Spillet sletter `Canvas` i Screen Space Overlay eller Screen Space Camera sammen med GameObject-et og de underordnede objektene. |
| Kameraer | Krever Target Texture | Spillet fjerner kameraer uten måltekstur. Det begrenser Depth til 1 til 99. |
| Lag | 0, 1, 2, 4, 5, 6, 7, 11 og 12 | Spillet flytter objekter på andre lag til 0 (Default). |
| Tagger | Tilbakestilles | Spillet setter alle GameObjects til `Untagged`. |
| Sortering for rendere | Standard sorteringslag, rekkefølge på høyst 1 | Samme regel som for avatarer. |
| Nestede innholdsrøtter | Ikke tillatt | [CVR Spawnable](/cck/components/cvr-spawnable) på roten er selve proppen. Spillet fjerner en ekstra `CVRSpawnable` eller en `CVRAvatar` inne i proppen. |
| [CVR Interactable](/cck/components/cvr-interactable) | Bare utløsere for propper | Spillet fjerner utløsere utenfor proplisten og operasjoner av typen Spawn Object. Alle handlinger blir Local Not Networked. |
| Lokale Lua-skript | Bare spilleren som satte ut proppen | Spillet fjerner `CVRLuaClientBehaviour` med Local Only på for alle unntatt spilleren som satte ut proppen. |
| Partikkelkollisjon | Samme som for avatarer | Spillet fjerner lag 2 og begrenser `colliderForce` til 1 000 000. |
| Oppstart av skript | 30 sekunder | Samme regel som for avatarer. Innlastingen av proppen mislykkes med «Async Error». |

De tillatte lagene er Default (0), TransparentFX (1), Ignore Raycast (2), Water (4), UI (5), PassPlayer (6), BlockPlayer (7), MirrorReflection (11) og CameraOnly (12).

## Verdener [#worlds]

| Grense | Verdi | Virkning ved overskridelse |
|-------|-------|----------------------|
| Lydkilder, lydfiltre og videospillere | Ingen grense | Verdensprofilen har ingen antallsgrenser. |
| Aktive pekere og utløsere | Gjenværende kapasitet av 4096 | Verdener har ingen egen grense og deler scenens kapasitet med alle avatarer og propper. |
| Reserverte lag | 9, 13, 14 og 15 | Spillet flytter objekter på PlayerClone (9), de to reserverte CVR-lagene (13 og 14) og UIInternal (15) til lag 0. Det gjør det samme for treprefaber på en `Terrain`. |
| Tagger | Tilbakestilles | Spillet setter alle GameObjects til `Untagged`. |
| Kameraer | Depth fra 1 til 99 | Spillet begrenser Depth og deaktiverer kameraer uten Target Texture, men lar dem ligge i scenen. |
| `CVRWorld` | Nøyaktig én, obligatorisk | Hvis scenen mangler [CVR World](/cck/components/cvr-world), mislykkes innlastingen. |
| LOD bias | 2 ved et synsfelt på 60 grader | Ved hver innlasting av en verden bruker spillet `2 * tan(fov / 2) / tan(30)`, skalert etter synsfeltet til det aktive kameraet. |

## Pekere og utløsere [#pointers-and-triggers]

[CVR Pointer](/cck/components/cvr-pointer) og utløserkomponentene bruker ikke lenger Unity-collidere. Spillet gjør hver komponent til en kontaktsender eller kontaktmottaker i `NAK.Contacts.ContactManager`. Systemet har faste grenser fra `NAK.Contacts.ContactLimits`.

| Grense | Verdi | Virkning ved overskridelse |
|-------|-------|----------------------|
| Kontakter i scenen | 4096 | Når scenen er full, registrerer spillet ingen flere pekere eller utløsere som aktiveres. |
| Din egen avatar | 256 | Når en ny kontakt aktiveres, fjerner spillet den eldste registrerte kontakten på avataren. |
| Andre spilleres avatarer | 64 hver | Spillet fjerner den eldste registrerte kontakten. |
| Hver prop | 64 | Spillet fjerner den eldste registrerte kontakten. |
| Verdenen | Ingen egen grense | Bare den samlede grensen på 4096 gjelder. |
| Pekere spillet legger til på spillere | Teller ikke per avatar | De automatiske pekerne Head, Hand, Finger, Foot, Torso og Mouth tilhører spilleren. De teller mot scenegrensen på 4096, men ikke mot avatargrensen på 256 eller 64. |
| Typer per utløser | 16 | Spillet bruker bare de første 16 oppføringene i listen over tillatte typer. Hvis utløseren har en liste over tillatte pekere, erstatter den typelisten og begrenses på samme måte til 16 oppføringer. |
| Partikkelpekere | 2 kontakter hver | En peker på en Particle System bruker to gjenbrukbare kuleformede sendere. Den behandler høyst 2 partikler som kommer inn per triggerhendelse, og hver sender forblir aktiv i 10 bilder. |
| Nye kollisjonspar | 512 per bilde | Spillet samler ikke inn flere par i det bildet. |

Bare aktive kontakter teller. En peker spillet fjerner fra registeret, forblir uregistrert til GameObject-et eller komponenten deaktiveres og aktiveres igjen. Spillet sammenligner taggene med små bokstaver, så `Hand` og `hand` samsvarer.

## Gjengivelse og teksturer [#rendering-and-textures]

| Innstilling | Verdi | Virkning |
|---------|-------|--------|
| Skinning-vekter | 4 bein per toppunkt | Begge kvalitetsnivåene i spillet (Low PC og High PC) bruker fire skinning-vekter. Spillet hopper over vekter etter den fjerde. |
| Strømming av mipmaps | På som standard | Teksturbudsjettet er 80 prosent av grafikkortets minne i MB. Hvis det gir mindre enn 2048 MB, slår spillet av strømming. Spillere kan slå den av i de eksperimentelle innstillingene. |
| Reduksjon av mipmap-nivå | Høyst 2 | Spillets kvalitetsinnstillinger lar strømmesystemet redusere en tekstur med høyst to mipmap-nivåer. |
| Gjengivelseskø for navneskilt | 3010 | Tekst på navneskilt, indikatorfelt og chattebobler tegnes i kø 3010. Et materiale med en høyere køverdi tegnes senere og kan dekke dem. |
| Kameradybde | 1 til 99 | Gjelder kameraer i alle innholdstyper. |

Mipmap-strømming påvirker bare teksturer importert med Streaming Mipmaps på. Verdiene for skinning-vekter og reduksjon av mipmap-nivå følger spillets kvalitetsinnstillinger.

## Spillerskalering og verdensgrenser [#player-scaling-and-world-bounds]

| Grense | Verdi | Virkning ved overskridelse |
|-------|-------|----------------------|
| Avatarhøyde du setter selv | 0,2 m til 5 m | Spillet begrenser skalering med håndbevegelse og meny til `UniversalScaling.UserMinHeight` og `UserMaxHeight`. |
| Avatarhøyde fra andre kilder | 0,01 m til 10 000 m | `AbsoluteMinHeight` og `AbsoluteMaxHeight` gjelder for høyder som angis over OSC eller av spillet selv. |
| Avstand fra verdens origo | 50 000 m | `CVRTools.MaxWorldBounds`. Spillet avviser teleportering og forflytning forbi grensen. Hvis du setter deg i et sete utenfor grensen, plasserer spillet deg på nytt. Det samme skjer med alle spillere som havner utenfor grensen. |

Høydegrensen for å plassere spilleren på nytt sjekkes separat og er beskrevet under [CVR World](/cck/components/cvr-world).

## Spillerstyrte grenser [#limits-viewers-set]

Noen komponenter fjernes ut fra filterinnstillingene til spilleren som ser innholdet. Hver spiller velger separat for venner og alle andre om kategorier som lyd, lydfiltre, lyd med lang rekkevidde, partikler, kameraer, lys, collidere, Dynamic Bones, skript eller egendefinerte shadere skal filtreres bort fra avatarer og propper. [Tillatte komponenter](/cck/allowed-components) viser hvilke komponenter som hører til hver kategori. Lyd med lang rekkevidde er lyd fra en lydkilde med Spatial Blend under 1.

Spillere kan også angi en maksimal nedlastingsstørrelse. Grensen gjelder bare avatarer, er av som standard (0) og gjelder aldri din egen avatar. Avatarer over grensen vises som «Blocked by Max Size».

Det eksperimentelle valget Advanced Safety har egne grenser for avatarer og propper. Det er av som standard, og spillet bruker det ikke på venners innhold med mindre spilleren slår på dette. Tabellen viser standardverdiene.

| Grense i Advanced Safety | Standard |
|-----------------------|---------|
| Transform-komponenter | 3000 |
| Dybde i hierarkiet | 50 |
| Lydkilder | 128 |
| Rigidbody-komponenter | 32 |
| Begrensningskomponenter | 512 |
| Collidere | 256 |
| Animator-komponenter | 64 |
| Lys (utenom lys merket Not Important) | 2 |
| Partikler | 1 000 000 |
| Partikkelbånd | 10 000 |
| Mesh | 100 |
| Polygoner | 2 000 000 |
| Projektorer | 20 |

Med Advanced Safety på begrenser spillet også partikkelutbrudd til 10 000, kollisjonsformer for partikler til 256, polygoner for meshpartikler til 100 000, materialer til 750 og verdier i Spring Joint til 512 000. Spillet prioriterer komponenter på aktive objekter nær toppen av hierarkiet og fjerner de øvrige.

## Grenser fra eldre versjonsmerknader [#limits-from-older-release-notes]

Gjeldende spillbuild har fjernet enkelte grenser fra tidligere utgivelser. Grensen på 1000 rendere per avatar og per prop (2025r181) er borte. Verken innlasting eller filtrering teller rendere lenger. Regelen om høyst én RectMask2D per prop med opptil 250 rendere under seg (fra 2022r170) er også borte. `RectMask2D` er tillatt på propper og i verdener. Grensen på 256 pekere som ble kunngjort for avatarer i 2026r181, gjelder bare din egen avatar. Andre spilleres avatarer har en grense på 64.

## Relaterte emner [#related]

Implementasjonen ligger i `ABI_RC.Core.Util.ContentFiltering.ContentFilter`, `ABI_RC.Core.Util.ContentFiltering.ComponentHandlers`, `ABI_RC.Core.Util.ContentFiltering.ContentProfiles`, `ABI_RC.Core.Util.ContentFiltering.ContentPermissions`, `ABI_RC.Core.Util.ContentFiltering.AdvancedSafety`, `ABI_RC.Systems.ContentLoading.ContentLoadMeta`, `NAK.Contacts.ContactManager`, `NAK.Contacts.ContactLimits`, `ABI_RC.Systems.AvatarScaling.UniversalScaling` og `ABI_RC.Core.CVRTools` i `Assembly-CSharp.dll`. Se [Tillatte komponenter](/cck/allowed-components) for hvilke komponenter som kommer gjennom filteret, og [WASM-grenser](/wasm/limits) for skriptbudsjetter.
