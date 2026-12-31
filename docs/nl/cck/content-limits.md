---
title: "Contentlimieten"
description: "Alle harde limieten die de huidige spelbuild toepast bij het laden van avatars, props en werelden, met de grenswaarden en de gevolgen van overschrijding."
tags: [cck, avatars, props, worlds, limits, reference]
source: "ABI_RC.Core.Util.ContentFiltering.ContentFilter (Assembly-CSharp.dll)"
sourceHash: "1c1a7abab867"
---

Voordat een avatar, prop of wereld verschijnt, verwijdert het spel niet-toegestane componenten en past het enkele vaste limieten toe. De limieten per contenttype op deze pagina geven aan binnen welke grenzen content ook buiten de editor werkt.

Alle gegevens zijn gecontroleerd met build 27800784 van public (31 december 2026). De tabelrijen over het opstarten van scripts zijn gebaseerd op de scriptingbuild (public-scripting, build 27800895). Welke componenten überhaupt zijn toegestaan, staat op [Toegestane componenten](/cck/allowed-components).

## Toepassing van de limieten [#how-limits-are-applied]

Het spel controleert alle componenten onder het hoofdobject van de content, ook op inactieve objecten, in de volgorde waarin Unity's `GetComponentsInChildren` ze teruggeeft (op diepte, in hiërarchievolgorde). Als een component een controle niet doorstaat, verwijdert het spel deze samen met alle componenten op hetzelfde GameObject die deze via `[RequireComponent]` nodig hebben. Bij het bereiken van een aantalslimiet blijven de eerste componenten in die volgorde behouden. Een bron op een diep of laat in de hiërarchie geplaatst object verdwijnt dus eerder.

De aantalslimieten gelden voor elke kopie van een avatar of prop zodra die spawnt, op elke client. Voor alle spelers gelden daardoor dezelfde aantallen per kopie. Spelers krijgen geen melding wanneer het spel iets verwijdert. Schakel Enable Verbose Logging onder Content Filter in de Experimental-instellingen in en lees het logbestand om te achterhalen wat is verdwenen, zoals beschreven bij [Achterhalen wat is verwijderd](/cck/allowed-components#finding-out-what-was-removed).

## Avatars [#avatars]

| Limiet | Waarde | Gevolg van overschrijding |
|-------|-------|----------------------|
| Audiobronnen | 100 per avatar | De 101e `AudioSource` en alle volgende worden verwijderd. |
| Audiofilters | 100 per avatar | De zes audiofiltercomponenten van Unity en `SteamAudioSource` tellen mee. Overtollige componenten worden verwijderd. |
| Actieve pointers en triggers | 256 op de eigen avatar, 64 op avatars van anderen | Het spel verwijdert de langst geregistreerde pointer of trigger op die avatar uit de registratie om plaats te maken. Zie [Pointers en triggers](#pointers-and-triggers). |
| Camera's | Target Texture vereist | Een camera zonder doeltextuur wordt verwijderd. Depth wordt begrensd tot 1 tot en met 99. |
| `RectTransform` | Niet toegestaan | Het volledige GameObject wordt inclusief onderliggende objecten verwijderd, omdat het filter een niet-toegestane transform verwijdert door het bijbehorende GameObject te vernietigen. |
| Lagen | Vastgelegd door het spel | Elk object wordt verplaatst naar laag 8 (PlayerLocal) op de eigen avatar en naar laag 10 (PlayerNetwork) op avatars van andere spelers. |
| Tags | Teruggezet | Elk GameObject krijgt de tag `Untagged`. |
| Sorteervolgorde van renderers | Standaard sorteerlaag, volgorde maximaal 1 | Het spel zet `sortingLayerID` terug en begrenst `sortingOrder` tot 1. |
| Colliders zonder triggerfunctie | Onder het heupbot van de eigen avatar | Worden verwijderd. Overblijvende colliders krijgen een kinematische `Rigidbody` als ze er geen hebben. Triggercolliders op de eigen avatar vallen buiten deze regel. |
| Deeltjesbotsingen | Raken nooit laag 2 (Ignore Raycast) | Het spel verwijdert de laag uit `collidesWith` en begrenst `colliderForce` tot 1.000.000. |
| Opstarten van scripts | 30 seconden | In de scriptingbuild moeten Lua- en WASM-scripts op de avatar binnen 30 seconden klaar zijn met hun initialisatie. Anders laadt de avatar niet op die client en staat in het logbestand `Async tasks of ... did not finish in 30 seconds`. Andere spelers zien dan de vervangende figuur als rood hologram met Failed to load op het naamplaatje van de betreffende speler. Op de eigen client draagt de speler zelf die rode vervangende figuur. Een uitzondering tijdens de initialisatie van een Lua-script zorgt er ook voor dat de avatar niet laadt. Bij een WASM-initialisatiefout verschijnt alleen een logregel en laadt de avatar met stilgelegde WASM-scripts. |
| Gesynchroniseerde parameters | 3200 bits | Parameters buiten het budget blijven zonder waarschuwing lokaal. Zie [Synchronisatie en opslag met AAS](/avatars/aas-bookkeeping/). |

Componenten die uitsluitend op de lokale avatar zijn toegestaan, zoals [FPR Exclusion](/cck/components/fpr-exclusion) en [CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger), worden verwijderd uit de kopieën die andere spelers zien.

## Props [#props]

| Limiet | Waarde | Gevolg van overschrijding |
|-------|-------|----------------------|
| Audiobronnen | 100 per prop | Volgende `AudioSource`-componenten worden verwijderd. |
| Audiofilters | 100 per prop | Dezelfde telling als bij avatars. |
| Videospelers | 1 per prop | Alleen de eerste [CVR Video Player](/cck/components/cvr-video-player) blijft behouden. |
| Actieve pointers en triggers | 64 per prop | De langst geregistreerde pointer of trigger op die prop vervalt. |
| Canvassen | Alleen World Space | Het spel verwijdert een `Canvas` in de modus Screen Space Overlay of Screen Space Camera samen met het GameObject en de onderliggende objecten. |
| Camera's | Target Texture vereist | Een camera zonder doeltextuur wordt verwijderd. Depth wordt begrensd tot 1 tot en met 99. |
| Lagen | 0, 1, 2, 4, 5, 6, 7, 11 en 12 | Elke andere laag wordt gewijzigd in 0 (Default). |
| Tags | Teruggezet | Elk GameObject krijgt de tag `Untagged`. |
| Sorteervolgorde van renderers | Standaard sorteerlaag, volgorde maximaal 1 | Dezelfde regel als bij avatars. |
| Geneste hoofdobjecten van content | Niet toegestaan | De [CVR Spawnable](/cck/components/cvr-spawnable) op het hoofdobject is de prop zelf. Een tweede `CVRSpawnable` of een `CVRAvatar` binnen de prop wordt verwijderd. |
| [CVR Interactable](/cck/components/cvr-interactable) | Alleen proptriggers | Triggers buiten de lijst voor props worden verwijderd, elke actie wordt Local Not Networked en Spawn Object-bewerkingen verdwijnen. |
| Lua-scripts met Local Only | Alleen de speler die de prop heeft gespawnd | Een [CVR Lua Client Behaviour](/cck/components/cvr-lua-client-behaviour) met Local Only ingeschakeld wordt bij alle andere spelers verwijderd. |
| Deeltjesbotsingen | Dezelfde regel als bij avatars | Het spel sluit laag 2 uit en begrenst `colliderForce` tot 1.000.000. |
| Opstarten van scripts | 30 seconden | Dezelfde regel als bij avatars, met een controle op elke client. Als dit op de client van de speler gebeurt die de prop heeft gespawnd, toont de lokale HUD Prop Failed to Load met de reden Async Error en verwijdert het spel de prop bij iedereen. Op de client van een andere speler verschijnt de prop eenvoudigweg niet en krijgt niemand een melding. De proplijst in het Quick Menu toont `Prop failed to load` zodra die lijst alle bekende props weergeeft in plaats van alleen gespawnde props. |
| Gesynchroniseerde waarden en onderliggende synchronisaties | 160 bytes, maximaal 160 items in elke lijst | Het spel telt eerst de synchronisatiewaarden en daarna de onderliggende synchronisaties. Vanaf het eerste item dat niet meer past, wordt niets meer gesynchroniseerd. Het logbestand vermeldt `<prop name> is over the sync limit, only the first <n> of its <total> sync values will sync` (of sub-syncs). Een lijst met meer dan 160 items vervalt volledig. Zie [CVR Spawnable](/cck/components/cvr-spawnable). |

De toegestane lagen zijn Default (0), TransparentFX (1), Ignore Raycast (2), Water (4), UI (5), PassPlayer (6), BlockPlayer (7), MirrorReflection (11) en CameraOnly (12).

## Werelden [#worlds]

| Limiet | Waarde | Gevolg van overschrijding |
|-------|-------|----------------------|
| Audiobronnen, audiofilters, videospelers | Geen limiet | Het filterprofiel voor werelden stelt geen aantalslimieten. |
| Actieve pointers en triggers | Het resterende aantal van 4096 | Werelden hebben geen eigen contentlimiet en delen het scènetotaal met alle avatars en props. |
| Gereserveerde lagen | 9, 13, 14 en 15 | Objecten op PlayerClone (9), de twee gereserveerde CVR-lagen (13, 14) of UIInternal (15) worden verplaatst naar laag 0. Boomprefabs op een `Terrain` ondergaan dezelfde behandeling. |
| Tags | Teruggezet | Elk GameObject krijgt de tag `Untagged`. |
| Camera's | Depth 1 tot en met 99 | Depth wordt begrensd. Een camera zonder Target Texture blijft behouden, maar wordt uitgeschakeld. |
| `CVRWorld` | Precies één, verplicht | Als de scène geen [CVR World](/cck/components/cvr-world) bevat, mislukt het laden en staat in het logbestand `The world scene has no CVRWorld!`. |
| [Game Instance Controller](/cck/components/game-instance-controller) | 5 per wereld, elk 16 teams | Een controller met meer dan 16 teams wordt verwijderd bij het laden van de wereld. Na vijf geregistreerde controllers negeert het spel de overige en schrijft het `Ignoring game instance controller <id>, the world already has 5` naar het logbestand. |
| LOD Bias | 2 bij een gezichtsveld van 60 graden | Bij het laden van elke wereld ingesteld op `2 * tan(fov / 2) / tan(30)`, geschaald naar het gezichtsveld van de actieve camera. |
| Downloadgrootte en uitgepakte grootte | Niet toegepast | De groottelimieten van kijkers gelden alleen voor avatars en props. |

## Eenmalige geluiden [#one-shot-sounds]

[CVR Particle Sound](/cck/components/cvr-particle-sound) en [Gun Controller](/cck/components/gun-controller) spelen hun clips af als eenmalige geluiden. Per categorie begrenst het spel hoeveel van deze geluiden gelijktijdig mogen afspelen over alle geladen content.

| Categorie | Geluiden tegelijk |
|----------|----------------|
| Avatars | 10 |
| Props | 25 |
| Werelden | 50 |

Als een categorie vol is, zoekt het spel een andere avatar, prop of wereld in die categorie met meer eenmalige geluiden dan de aanvrager na deze aanvraag zou hebben. Als dat lukt, stopt het spel het oudste geluid van de content met de meeste geluiden en speelt het het nieuwe geluid af. Anders vervalt het nieuwe geluid. Een geluid dat nog wacht op de vertraging door de geluidssnelheid telt al mee. Een geluid maakt zijn plaats vrij zodra het stopt met afspelen of zodra sinds het geplande starttijdstip de cliplengte gedeeld door de absolute toonhoogtefactor (met een minimum van 0,1) plus één seconde is verstreken, afhankelijk van wat als eerste gebeurt. Vernietiging van de component voor het deeltjesgeluid of het wapen dat het geluid heeft gestart, stopt het geluid.

Eén avatar kan daardoor niet alle plaatsen voor de andere avatars bezet houden. Elke client speelt hoogstens 10 eenmalige avatargeluiden tegelijk af, gedeeld door alle geladen avatars. Houd zulke clips kort en start er weinig op hetzelfde moment, anders worden sommige voortijdig afgebroken of helemaal niet gehoord.

## Pointers en triggers [#pointers-and-triggers]

[CVR Pointer](/cck/components/cvr-pointer) en de triggercomponenten gebruiken geen Unity-colliders meer. Het spel houdt elke ingeschakelde pointer en trigger bij in een eigen contactsysteem met vaste capaciteiten.

| Limiet | Waarde | Gevolg van overschrijding |
|-------|-------|----------------------|
| Contacten in de scène | 4096 | Zodra de scène vol is, worden nieuw ingeschakelde pointers en triggers helemaal niet geregistreerd. |
| Eigen avatar | 256 | Als er nog een contact wordt ingeschakeld, vervalt de registratie van het langst geregistreerde contact op die avatar. |
| Avatars van andere spelers | Elk 64 | Dezelfde regel voor het vervallen van de registratie. |
| Elke prop | 64 | Dezelfde regel voor het vervallen van de registratie. |
| De wereld | Geen eigen limiet | Alleen begrensd door het totaal van 4096. |
| Pointers die het spel aan spelers toevoegt | Tellen niet per avatar mee | De automatische pointers Head, Hand, Finger, Foot, Torso en Mouth horen bij de speler. Ze vallen dus buiten de 256 of 64 plaatsen van de avatar, maar tellen wel mee voor het totaal van 4096. |
| Typen per trigger | 16 | Alleen de eerste 16 items van de toegestane typen van een trigger worden gebruikt. Als de trigger een lijst met toegestane pointers heeft, vervangt die lijst de typen en wordt deze op dezelfde wijze beperkt tot 16. |
| Deeltjespointers | Elk 2 contacten | Een pointer op een Particle System raakt triggers met maximaal 2 deeltjes tegelijk. De pointer neemt maximaal 2 deeltjes uit elke Enter-triggergebeurtenis van het deeltjessysteem, plaatst op elke positie een bol met als grootte de deeltjesgrootte maal Radius Scale van de Trigger-module en houdt die bol 10 frames actief. |
| Gecontroleerde overlappingen | 512 per frame | Het spel controleert per frame maximaal 512 overlappingen tussen pointers en triggers in de hele scène. Al bestaande contacten behouden hun plaats. Nieuwe overlappingen boven de limiet worden dat frame niet gedetecteerd. |

Alleen ingeschakelde contacten tellen mee. Een verdrongen pointer blijft uit de registratie totdat het GameObject of de component ervan wordt uitgeschakeld en opnieuw ingeschakeld. Het spel vergelijkt tags in kleine letters, zodat `Hand` en `hand` overeenkomen.

## Rendering en texturen [#rendering-and-textures]

| Instelling | Waarde | Effect |
|---------|-------|--------|
| Skingewichten | 4 botten per hoekpunt | Beide kwaliteitsniveaus van het spel (Low PC en High PC) gebruiken vier skingewichten. Gewichten na het vierde vervallen. |
| Mipmapstreaming | Standaard ingeschakeld | Het textuurbudget bedraagt 80 procent van het geheugen van de grafische kaart in MB. Bij minder dan 2048 MB schakelt het spel streaming uit. Spelers kunnen streaming uitschakelen in de experimentele instellingen. |
| Verlaging van mipniveau | Maximaal 2 | De kwaliteitsinstellingen van het spel staan toe dat streaming een textuur maximaal twee mipniveaus verlaagt. |
| Renderwachtrij voor naamplaatjes | 3010 | Tekst op naamplaatjes, indicatorplaatjes en chatballonnen worden in wachtrij 3010 getekend. Een materiaal met een hogere waarde wordt erna getekend en kan ze bedekken. |
| Cameradiepte | 1 tot en met 99 | Geldt voor camera's in elk contenttype. |

Mipmapstreaming heeft alleen invloed op texturen die met Streaming Mipmaps ingeschakeld zijn geïmporteerd. De skingewichten en de maximale verlaging van het mipniveau volgen uit de kwaliteitsinstellingen van het spel en worden niet door een script bepaald.

## Schaling van spelers en wereldgrenzen [#player-scaling-and-world-bounds]

| Limiet | Waarde | Gevolg van overschrijding |
|-------|-------|----------------------|
| Zelf ingestelde avatarhoogte | 0,2 m tot 5 m | Schaling met gebaren en via het menu blijft binnen dit bereik. |
| Avatarhoogte uit elke andere bron | 0,01 m tot 10.000 m | Hoogten ingesteld via OSC en door het spel zelf worden begrensd tot dit bereik. |
| Afstand tot de oorsprong van de wereld | 50.000 m | Een teleportatie of verplaatsing tot voorbij die grens wordt geweigerd. Gaan zitten op een zitplaats buiten die grens heeft geen effect. Een speler die toch voorbij de grens terechtkomt, respawnt. |

Voor de respawnhoogte geldt een afzonderlijke controle, beschreven op [CVR World](/cck/components/cvr-world).

## Limieten ingesteld door kijkers [#limits-viewers-set]

Sommige verwijderingen hangen af van de speler die de content ziet. De contentfilterinstellingen van elke speler bepalen afzonderlijk voor vrienden en alle anderen of categorieën zoals audio, audiofilters, audio met groot bereik, deeltjes, camera's, lichten, colliders, dynamic bones, scripts of aangepaste shaders uit avatars en props worden verwijderd. Op [Toegestane componenten](/cck/allowed-components) staat tot welke categorie elke component behoort. De categorie voor audio met groot bereik verwijdert niets, maar markeert avatar- en propaudio als audio met klein bereik, zoals beschreven op [Contentfilters](/cck/content-filtering#audio).

Elke speler heeft ook twee groottelimieten, afzonderlijk instelbaar voor avatars en props. De standaardwaarden zijn 200 MB voor de downloadgrootte en 500 MB voor de uitgepakte grootte. De downloadgrootte is de bestandsgrootte. De uitgepakte grootte is de waarde die de servers van ChilloutVR voor de upload melden en die in de releaseopmerkingen van 2026.6.0 wordt beschreven als geschat geheugengebruik. Het spel controleert eerst de downloadgrootte. Een upload zonder opgegeven uitgepakte grootte komt altijd door de tweede controle en de limietwaarde 0 betekent onbeperkt. Spelers die eerder één groottelimiet hadden gekozen (Max Avatar Size of Max Prop Size) behouden die als downloadlimiet. Voor alle andere spelers begint die limiet op 200 MB en voor elke speler begint de limiet voor de uitgepakte grootte op 500 MB.

Voor enkele gevallen gelden deze limieten niet. Het spel toetst de eigen avatar nooit aan de eigen groottelimieten, ook niet bij Build & Test-avatars. Hetzelfde geldt voor avatars of props waarvan een speler via zelfmoderatie de weergave afdwingt. Werelden hebben helemaal geen groottelimieten.

Als een avatar voor een speler een van beide limieten overschrijdt, downloadt de client van die speler de avatar niet. De speler ziet de [Lookalike](/avatars/lookalikes) van de avatar als die beschikbaar is en Lookalike-weergave voor de betreffende speler aanstaat, anders verschijnt de vervangende figuur. Op het naamplaatje staat Download size of Decompressed size. Zoek in het logbestand van de speler naar `Blocked download for <avatar id> - MaxDownloadSize` (of `MaxDecompressedSize`) om te zien welke limiet de avatar tegenhield.

Een prop die een limiet overschrijdt, spawnt niet op de client van die speler. De proplijst in het Quick Menu toont `Prop was filtered: Blocked by Download Size` (of `Blocked by Decompressed Size`) zodra de lijst alle bekende props weergeeft in plaats van alleen gespawnde props. Eigen props vallen onder de eigen limieten zolang filtering voor eigen props aanstaat (`PlayerLocalPropFiltering`, standaard ingeschakeld). Het spawnverzoek bevat dan de proplimieten van de speler en een prop die een van die limieten overschrijdt wordt geweigerd met de HUD-melding Prop spawn refused en "Over your max download size" of "Over your max decompressed size". Een eigen prop die alsnog boven een limiet binnenkomt, wordt verwijderd met de HUD-melding Your prop was removed en Blocked by Download Size of Blocked by Decompressed Size. Als de instelling uitstaat, gelden beide limieten niet voor eigen props.

De experimentele optie Advanced Safety (standaard uitgeschakeld en voor vrienden overgeslagen tenzij de speler dit ook voor hen inschakelt) voegt eigen limieten toe voor avatars en props. De standaardwaarden zijn als volgt.

| Advanced Safety-limiet | Standaardwaarde |
|-----------------------|---------|
| Transforms | 3000 |
| Hiërarchiediepte | 50 |
| Audiobronnen | 128 |
| Rigidbodies | 32 |
| Constraints | 512 |
| Colliders | 256 |
| Animators | 64 |
| Lichten (lichten met Not Important tellen niet mee) | 2 |
| Deeltjes | 1.000.000 |
| Deeltjeslinten | 10.000 |
| Meshes | 100 |
| Polygonen | 2.000.000 |
| Projectors | 20 |

Met Advanced Safety ingeschakeld begrenst het spel ook deeltjesbursts tot 10.000, botsingsvormen voor deeltjes tot 256, polygonen van meshdeeltjes tot 100.000, materialen tot 750 en waarden van veergewrichten tot 512.000. Het behoudt eerst componenten op actieve objecten die hoog in de hiërarchie staan en verwijdert de rest.

## Limieten uit oudere releaseopmerkingen [#limits-from-older-release-notes]

Sommige in eerdere releases aangekondigde limieten zitten niet meer in de huidige build. De limiet van 1000 renderers per avatar en per prop (2025r181) geldt niet meer. In de huidige spelbuild worden renderers alleen begrensd door de optionele Advanced Safety-limieten hierboven. Ook de RectMask2D-regel voor props (één per prop met maximaal 250 onderliggende renderers, uit 2022r170) is vervallen. `RectMask2D` is zonder die beperking toegestaan op props en in werelden. De in 2026r181 aangekondigde limiet van 256 pointers voor avatars geldt alleen voor de eigen avatar. Avatars van alle andere spelers krijgen er 64.

## Verwante onderwerpen [#related]

Zie [Toegestane componenten](/cck/allowed-components) voor de componenten die het filter doorlaat, [Contentfilters](/cck/content-filtering) voor de filterinstellingen van spelers en [WASM-limieten](/wasm/limits) voor scriptbudgetten.
