---
title: "Contentlimieten"
description: "De harde limieten voor avatars, props en werelden in de huidige spelbuild, met grenswaarden en de gevolgen van overschrijding."
tags: [cck, avatars, props, worlds, limits, reference]
source: "ABI_RC.Core.Util.ContentFiltering.ContentFilter (Assembly-CSharp.dll)"
sourceHash: "42c587c92313"
---

Voordat een avatar, prop of wereld verschijnt, verwijdert het contentfilter niet-toegestane componenten en past het vaste limieten toe. De limieten per contenttype zijn van belang voor content die in de Unity-editor wel binnen de mogelijkheden lijkt te vallen.

De gegevens zijn gecontroleerd met de stabiele 2026.4.0-build (public, build 27217636) en de overeenkomstige scriptingbuild (public-scripting, build 27217775). De toegestane componenttypen staan op [Toegestane componenten](/cck/allowed-components).

## Toepassing van limieten [#how-the-filter-applies-limits]

Het filter (`ABI_RC.Core.Util.ContentFiltering.ContentFilter`) doorloopt alle componenten onder het hoofdobject van de content, inclusief inactieve objecten, in de volgorde van Unity’s `GetComponentsInChildren`. Als een component niet door de controle komt, verwijdert het filter die en alle componenten op hetzelfde GameObject die deze via `[RequireComponent]` vereisen. Bij een aantallimiet blijven de eerste componenten in die volgorde behouden. Een bron op een diep of laat bezocht onderliggend object verdwijnt daardoor eerder.

Het spel filtert avatars en props tweemaal. Eerst bereidt het de prefab uit de bundel voor, waarna het elk gespawnd exemplaar afzonderlijk filtert. Bij werelden gebeuren beide controles tegelijk terwijl de scène laadt. Bewerkingen per exemplaar, zoals het maken van materiaalkopieën en het toepassen van aantallimieten, worden over meerdere frames verdeeld. Alle lopende laadbewerkingen delen daarvoor een budget van 3 ms per frame. Schakel uitgebreide logregistratie voor het contentfilter in bij de experimentele instellingen om voor elke verwijderde component snel de reden te achterhalen.

## Avatars [#avatars]

| Limiet | Waarde | Gevolg |
|-------|-------|----------------------|
| Audiobronnen | 100 per avatar | Vanaf de 101e verwijdert het filter elke `AudioSource`. |
| Audiofilters | 100 per avatar | De zes Unity-audiofilters en `SteamAudioSource` tellen mee. Alles boven de limiet wordt verwijderd. |
| Actieve pointers en triggers | 256 op de lokale avatar, 64 op elke andere avatar | Het systeem maakt plaats door de oudste geregistreerde pointer of trigger op die avatar te verwijderen. Zie [Pointers en triggers](#pointers-and-triggers). |
| Camera’s | Target Texture vereist | Camera’s zonder doeltextuur worden verwijderd. Depth wordt begrensd tot 1 à 99. |
| `RectTransform` | Niet toegestaan | Bij een niet-toegestane Transform verwijdert het filter het hele GameObject, inclusief onderliggende objecten. |
| Lagen | Vastgelegd door het spel | Het spel verplaatst elk object naar laag 8 (PlayerLocal) op de lokale avatar en laag 10 (PlayerNetwork) op avatars van andere spelers. |
| Tags | Teruggezet | Elk GameObject krijgt de tag `Untagged`. |
| Sorteervolgorde van renderers | Standaardsorteerlaag, volgorde maximaal 1 | Het spel zet `sortingLayerID` terug en begrenst `sortingOrder` tot 1. |
| Colliders zonder triggerfunctie | Onder de heupbone op de lokale avatar | Het filter verwijdert deze colliders daar. Colliders die behouden blijven, krijgen zo nodig een kinematische `Rigidbody`. Deze regel heeft geen invloed op triggercolliders op de lokale avatar. |
| Botsingen met deeltjes | Geen botsing met laag 2 (Ignore Raycast) | Het filter verwijdert die laag uit `collidesWith` en begrenst `colliderForce` tot 1.000.000. |
| Opstarttijd voor scripts | 30 seconden | In de scriptingbuild moeten Lua-scripts op de avatar binnen `ContentLoadMeta.TaskTimeoutSeconds` klaar zijn met opstarten. Anders mislukt het laden met “Async Error”. |

Componenten die alleen op de lokale avatar zijn toegestaan, zoals [FPR Exclusion](/cck/components/fpr-exclusion) en [CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger), worden verwijderd uit de kopieën die andere spelers zien.

## Props [#props]

| Limiet | Waarde | Gevolg |
|-------|-------|----------------------|
| Audiobronnen | 100 per prop | Het filter verwijdert latere `AudioSource`-componenten. |
| Audiofilters | 100 per prop | Dezelfde telling als bij avatars. |
| Videospelers | 1 per prop | Alleen de eerste [CVR Video Player](/cck/components/cvr-video-player) blijft behouden. |
| Actieve pointers en triggers | 64 per prop | De oudste geregistreerde pointer of trigger op die prop vervalt. |
| Canvassen | Alleen World Space | Het filter verwijdert een `Canvas` in Screen Space Overlay of Screen Space Camera samen met het GameObject en de onderliggende objecten. |
| Camera’s | Target Texture vereist | Camera’s zonder doeltextuur worden verwijderd. Depth wordt begrensd tot 1 à 99. |
| Lagen | 0, 1, 2, 4, 5, 6, 7, 11 en 12 | Het filter vervangt elke andere laag door 0 (Default). |
| Tags | Teruggezet | Elk GameObject krijgt de tag `Untagged`. |
| Sorteervolgorde van renderers | Standaardsorteerlaag, volgorde maximaal 1 | Dezelfde regel als bij avatars. |
| Geneste hoofdcomponenten voor content | Niet toegestaan | De hoofdcomponent [CVR Spawnable](/cck/components/cvr-spawnable) is de prop zelf. Een tweede `CVRSpawnable` of een `CVRAvatar` binnen de prop wordt verwijderd. |
| [CVR Interactable](/cck/components/cvr-interactable) | Alleen triggers voor props | Het filter verwijdert triggers buiten de proplijst, zet elke actie op Local Not Networked en verwijdert Spawn Object-bewerkingen. |
| Lokale Lua-scripts | Alleen voor de speler die de prop heeft gespawnd | Het filter verwijdert een `CVRLuaClientBehaviour` met Local Only voor alle andere spelers. |
| Botsingen met deeltjes | Dezelfde regel als bij avatars | Laag 2 wordt verwijderd en `colliderForce` wordt begrensd tot 1.000.000. |
| Opstarttijd voor scripts | 30 seconden | Net als bij avatars mislukt het laden met “Async Error” wanneer de tijd verstreken is. |

De toegestane lagen zijn Default (0), TransparentFX (1), Ignore Raycast (2), Water (4), UI (5), PassPlayer (6), BlockPlayer (7), MirrorReflection (11) en CameraOnly (12).

## Werelden [#worlds]

| Limiet | Waarde | Gevolg |
|-------|-------|----------------------|
| Audiobronnen, audiofilters en videospelers | Geen maximum | Het wereldprofiel kent hiervoor geen aantallimieten. |
| Actieve pointers en triggers | Resterende ruimte tot 4096 | Werelden hebben geen eigen maximum en delen het scènetotaal met alle avatars en props. |
| Gereserveerde lagen | 9, 13, 14 en 15 | Het spel verplaatst objecten op PlayerClone (9), de twee gereserveerde CVR-lagen (13 en 14) en UIInternal (15) naar laag 0. Voor boomprefabs op een `Terrain` geldt dezelfde regel. |
| Tags | Teruggezet | Elk GameObject krijgt de tag `Untagged`. |
| Camera’s | Depth 1 tot 99 | Het spel begrenst Depth. Camera’s zonder Target Texture blijven aanwezig maar worden uitgeschakeld. |
| `CVRWorld` | Precies één, verplicht | Zonder [CVR World](/cck/components/cvr-world) in de scène mislukt het laden. |
| LOD Bias | 2 bij een gezichtsveld van 60 graden | Bij elke wereldlaadbeurt berekent het spel `2 * tan(fov / 2) / tan(30)` op basis van het gezichtsveld van de actieve camera. |

## Pointers en triggers [#pointers-and-triggers]

[CVR Pointer](/cck/components/cvr-pointer) en de triggercomponenten gebruiken geen Unity-colliders meer. Ze worden contactzenders of -ontvangers in `NAK.Contacts.ContactManager`, met vaste limieten uit `NAK.Contacts.ContactLimits`.

| Limiet | Waarde | Gevolg |
|-------|-------|----------------------|
| Contacten in de scène | 4096 | Zodra de scène vol is, registreert het systeem nieuw ingeschakelde pointers en triggers niet. |
| Lokale avatar | 256 | Bij het inschakelen van een nieuw exemplaar verwijdert het systeem het oudste geregistreerde contact van die avatar uit de registratie. |
| Avatars van andere spelers | 64 per avatar | Dezelfde verwijderingsregel. |
| Elke prop | 64 | Dezelfde verwijderingsregel. |
| Wereld | Geen eigen maximum | Alleen beperkt door het totaal van 4096. |
| Pointers die het spel aan spelers toevoegt | Tellen niet mee per avatar | De automatisch gegenereerde Head-, Hand-, Finger-, Foot-, Torso- en Mouth-pointers horen bij de speler. Ze tellen niet mee voor de 256 of 64 van de avatar, wel voor het scènetotaal van 4096. |
| Typen per trigger | 16 | Het systeem gebruikt alleen de eerste 16 toegestane typen. Als de trigger een lijst met toegestane pointers heeft, vervangt die de typen en tellen daarvan eveneens alleen de eerste 16 mee. |
| Deeltjespointers | Elk 2 contacten | Een pointer op een Particle System gebruikt twee bolvormige zenders, met maximaal 2 binnenkomende deeltjes per triggergebeurtenis. Elke zender blijft 10 frames actief. |
| Nieuwe botsingsparen | 512 per frame | Paren boven 512 worden dat frame niet verzameld. |

Alleen ingeschakelde contacten tellen mee. Een pointer die uit de registratie is verwijderd, komt pas terug als het GameObject of de component uit en weer aan is gezet. De vergelijking van tags gebruikt kleine letters, zodat `Hand` en `hand` overeenkomen.

## Rendering en texturen [#rendering-and-textures]

| Instelling | Waarde | Effect |
|---------|-------|--------|
| Skinweights | 4 bones per vertex | Beide kwaliteitsniveaus van het spel (Low PC en High PC) gebruiken vier skinweights. Gewichten na het vierde vervallen. |
| Mipmapstreaming | Standaard aan | Het textuurbudget is 80 procent van het videogeheugen in MB. Bij minder dan 2048 MB schakelt het spel streaming uit. Spelers kunnen dit ook zelf uitschakelen via de experimentele instellingen. |
| Verlaging van mipmapniveau | Maximaal 2 | De kwaliteitsinstellingen laten het systeem hoogstens twee mipmapniveaus per textuur teruggaan. |
| Render Queue van naamplaatjes | 3010 | Tekst van naamplaatjes, indicatorplaatjes en chatballonnen renderen in wachtrij 3010. Materialen met een hogere waarde renderen daarna en kunnen ze bedekken. |
| Camera Depth | 1 tot 99 | Geldt voor camera’s van elk contenttype. |

Mipmapstreaming heeft alleen effect op texturen die met Streaming Mipmaps aan zijn geïmporteerd. De skinweights en de verlaging van het mipmapniveau komen uit de kwaliteitsinstellingen van het spel.

## Spelerschaling en wereldgrenzen [#player-scaling-and-world-bounds]

| Limiet | Waarde | Gevolg |
|-------|-------|----------------------|
| Zelfgekozen avatarhoogte | 0,2 m tot 5 m | Schaling via gebaren of menu’s wordt begrensd door `UniversalScaling.UserMinHeight` en `UserMaxHeight`. |
| Avatarhoogte vanuit andere bronnen | 0,01 m tot 10.000 m | `AbsoluteMinHeight` en `AbsoluteMaxHeight` gelden voor hoogten ingesteld via OSC en door het spel zelf. |
| Afstand tot de wereldoorsprong | 50.000 m | `CVRTools.MaxWorldBounds`. Het spel weigert een teleport of beweging die voorbij deze grens zou eindigen. Een speler die op een zitplaats voorbij de grens gaat zitten of op een andere manier buiten de grens komt, wordt opnieuw gespawnd. |

De respawnhoogte wordt apart gecontroleerd en staat beschreven op [CVR World](/cck/components/cvr-world).

## Limieten per kijker [#limits-viewers-set]

Het contentfilter van elke kijker bepaalt afzonderlijk voor vrienden en andere spelers welke categorieën van avatars en props verdwijnen, zoals audio, audiofilters, audio op grote afstand, deeltjes, camera’s, lichten, colliders, Dynamic Bones, scripts en aangepaste shaders. Zie [Toegestane componenten](/cck/allowed-components) voor de categorie van elke component. Audio op grote afstand is een audiobron met Spatial Blend lager dan 1.

Een speler kan ook een maximale downloadgrootte instellen. Die geldt alleen voor avatars, staat standaard uit (0) en geldt nooit voor de lokale avatar. Een te grote avatar krijgt de melding “Blocked by Max Size”.

De experimentele optie Advanced Safety voegt eigen limieten toe voor avatars en props. Deze staat standaard uit en wordt alleen op vrienden toegepast als de speler dit inschakelt. De standaardwaarden zijn als volgt.

| Limiet van Advanced Safety | Standaard |
|-----------------------|---------|
| Transforms | 3000 |
| Diepte van de hiërarchie | 50 |
| Audiobronnen | 128 |
| Rigidbodies | 32 |
| Constraints | 512 |
| Colliders | 256 |
| Animators | 64 |
| Lichten (exclusief lichten met Not Important) | 2 |
| Deeltjes | 1.000.000 |
| Deeltjeslinten | 10.000 |
| Meshes | 100 |
| Polygonen | 2.000.000 |
| Projectors | 20 |

Met Advanced Safety aan begrenst het spel ook deeltjesbursts tot 10.000, botsingsvormen van deeltjes tot 256, polygonen van meshdeeltjes tot 100.000, materialen tot 750 en waarden van spring joints tot 512.000. Het behoudt eerst componenten op actieve objecten hoog in de hiërarchie en verwijdert de rest.

## Limieten uit oudere releaseopmerkingen [#limits-from-older-release-notes]

Enkele eerder aangekondigde limieten ontbreken in de huidige build. Het laad- en filtersysteem telt geen renderers meer, zodat het vroegere maximum van 1000 per avatar of prop (2025r181) is vervallen. Ook de regel voor RectMask2D op props (één per prop met maximaal 250 renderers eronder, uit 2022r170) geldt niet meer. `RectMask2D` is toegestaan op props en in werelden. De in 2026r181 aangekondigde limiet van 256 pointers geldt alleen voor de lokale avatar. Voor avatars van andere spelers geldt 64.

## Verwante onderwerpen [#related]

Deze pagina beschrijft `ABI_RC.Core.Util.ContentFiltering.ContentFilter`, `ABI_RC.Core.Util.ContentFiltering.ComponentHandlers`, `ABI_RC.Core.Util.ContentFiltering.ContentProfiles`, `ABI_RC.Core.Util.ContentFiltering.ContentPermissions`, `ABI_RC.Core.Util.ContentFiltering.AdvancedSafety`, `ABI_RC.Systems.ContentLoading.ContentLoadMeta`, `NAK.Contacts.ContactManager`, `NAK.Contacts.ContactLimits`, `ABI_RC.Systems.AvatarScaling.UniversalScaling` en `ABI_RC.Core.CVRTools` in `Assembly-CSharp.dll`. De toegestane componenten staan op [Toegestane componenten](/cck/allowed-components). Zie [WASM-limieten](/wasm/limits) voor scriptbudgetten.
