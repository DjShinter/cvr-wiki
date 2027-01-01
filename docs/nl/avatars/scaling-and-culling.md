---
title: "Schaling en culling"
description: "Grootte van de avatar: universele schaling (bereik, Generic-avatars, oudere schaalanimaties, OSC), culling, Lookalikes en ontladen van avatars van anderen."
tags: [avatars, runtime, scaling, culling, network, osc]
source: "ABI_RC.Systems.AvatarScaling.UniversalScaling (Assembly-CSharp.dll)"
sourceHash: "ae7e3ab24015"
---

Elke avatar is in het spel te vergroten of te verkleinen, ook zonder eigen schaalmenu. Als een kijker de volledige avatar van een andere speler niet nodig heeft, kan de ontvangende client de avatar verbergen, als Lookalike weergeven of minder netwerkgegevens opvragen. Deze mechanismen bepalen de schaal van het hoofdobject, het gedrag van de Animator en de gezichtsbewegingen zoals andere spelers die zien.

## Universele schaling [#universal-scaling]

Met universele schaling kan de speler voor elke avatar een hoogte kiezen. Deze hoogte is de ooghoogte van de avatar in meters. Bij het uploaden en laden gebruikt het spel de Y-waarde van View Position op [CVR Avatar](/cck/components/cvr-avatar) als oorspronkelijke ooghoogte van de avatar. Alle schaalwijzigingen zijn daarop gebaseerd.

### Bereik [#range]

Het toegestane bereik hangt af van de manier waarop de hoogte wordt ingesteld.

| Bron | Bereik | Gebruikt door |
|--------|-------|---------|
| De speler | `0.2` m tot `5` m | De schuifregelaar Avatar Height in het Main Menu (die begint bij `0.25` m), de bijbehorende resetknop, het schaalgebaar en de knop Copy Height op een spelerspagina |
| OSC | `0.01` m tot `10000` m | `/avatar/eyeheight`, zie [OSC](/avatars/osc/) |

In de huidige build kunnen werelden de schaling niet beperken. Het spel voorziet in een hoogtebereik per wereld en een mogelijkheid om handmatige schaling uit te schakelen. Die instellingen zijn via OSC beschikbaar als `/avatar/eyeheightmin`, `/avatar/eyeheightmax` en `/avatar/eyeheightscalingallowed`. De CCK, Lua en WASM bieden geen mogelijkheid om ze in te stellen, waardoor ze altijd `0.2`, `5` en `true` opleveren. Scripts kunnen de hoogte alleen uitlezen, in Lua via `Avatar` `GetHeight` en in WASM via `GetInitialHeight()` en `GetCurrentHeight()` op een `CVR.Player`, bijvoorbeeld `LocalPlayer.PlayerObject.GetCurrentHeight()` (zie [CVR-bindings](/wasm/api/cvr-bindings)).

Voor het schaalgebaar in VR worden beide greepknoppen ingedrukt (vuisten maken) en bewegen de handen naar elkaar toe of uit elkaar. Als Invert Scale Gesture uitstaat, wordt de avatar groter door de handen bij elkaar te brengen en kleiner door ze uit elkaar te bewegen. De tooltip bij de instelling in het menu beschrijft dit precies omgekeerd. Als Avatar Scale Gesture op Grip + Trigger staat, moeten ook beide trekkers ingedrukt blijven. Tijdens het gebaar toont het spel de hoogte tussen de handen en klikt de waarde vast op de oorspronkelijke ooghoogte zodra die wordt gepasseerd.

### Toepassing van de schaal [#how-the-scale-is-applied]

Op de lokale client stelt het spel elk frame de schaal van het hoofdobject op alle drie de assen in. Het vermenigvuldigt de Y-waarde van de schaal bij de upload met de gekozen hoogte gedeeld door de oorspronkelijke ooghoogte. Alleen de Y-waarde van de oorspronkelijke schaal telt mee, zodat een niet-uniforme schaal van het hoofdobject uniform wordt zolang universele schaling actief is. Na een schaalwijziging past het spel de spelerscollider (minimaal `0.05`), de speelruimte, de draagbare camera, de menu's en de stralen van de controllers aan.

Andere spelers ontvangen de hoogte als ooghoogte. Hun clients passen die op dezelfde manier toe op hun kopie van de avatar, op basis van de ooghoogte en de schaal van het hoofdobject van die kopie. Ook passen ze de spelerscapsule aan tot een hoogte van minimaal `0.5` m en een straal van `height / 6` (minimaal `0.05` m).

Dit geldt ook voor Generic-avatars. Andere clients schalen het hoofdobject van een Generic-avatar op basis van de doorgegeven ooghoogte van de speler en de hoogte van View Position op de avatar, mits die laatste groter is dan nul. Voor houdingen via netwerk-IK blijft een Humanoid-rig nodig. Als het spel op de lokale client geen IK kan instellen voor de avatar (in de praktijk wanneer de `Animator` geen Humanoid Avatar heeft), meldt de client de avatar bij andere spelers als Generic-avatar aan. Hun kopie krijgt dan geen netwerk-IK. Op de momenten dat de client anders een humanoïde Lookalike of de vervangende figuur zou weergeven, toont die het generieke vervangende model van het spel (zie [Lookalikes](/avatars/lookalikes)).

De volgende spelersinstellingen staan onder Settings > Interactions > Avatar Scaling.

| Instelling (sleutel) | Standaard | Betekenis |
|---------------|---------|---------|
| Detect Legacy Scaling (`ControlScalingDetectLegacy`) | aan | Laat een eigen schaalanimatie van de avatar de schaling overnemen, zoals hieronder beschreven. |
| Persistent Height (`AvatarScalingPersistHeight`) | uit | Behoudt de gekozen hoogte bij een avatarwisseling en na het herstarten van het spel. Als de instelling uitstaat, begint elke avatar op de eigen ooghoogte. |
| Invert Scale Gesture (`GestureAvatarScaleInvert`) | uit | Keert de richting van het gebaar om, zodat de avatar groter wordt als de handen uit elkaar bewegen. |
| Smooth Scaling (`AvatarScalingSmooth`) | uit | Gaat geleidelijk over naar de nieuwe hoogte. |
| Avatar Scale Gesture (`GestureAvatarScale`) | Grip + Trigger | Disabled, Grip of Grip + Trigger. |

De laatst gekozen hoogte wordt opgeslagen als `AvatarHeight` (`0` als er geen hoogte is opgeslagen).

### Oudere schaalanimaties [#legacy-scaling-animations]

Oudere avatars veranderen hun grootte door de schaal van het hoofdobject vanuit een schakelaar of schuifregelaar in het menu te animeren. Om te voorkomen dat universele schaling de animatie overschrijft, kan het spel zulke animaties detecteren. Als Detect Legacy Scaling aanstaat en de schaal van het hoofdobject meer dan een seconde na de laatste universele schaalwijziging verandert in een waarde die het spel zelf niet heeft ingesteld, schakelt het spel over naar de legacymodus. Het laat de animatie haar werk doen en werkt de opgeslagen hoogte bij. Andere spelers ontvangen die hoogte en zien daardoor ook de geanimeerde grootte.

Bij het volgende gebruik van de schuifregelaar, het schaalgebaar of OSC neemt universele schaling het weer over en overschrijft die de animatie. Met Detect Legacy Scaling uit blijft universele schaling altijd actief en hebben schaalanimaties op het hoofdobject geen effect. Ook tijdens de eerste seconde na het laden van de avatar is detectie geblokkeerd. Het spel overschrijft daardoor de schaal van het hoofdobject die een eventuele standaardtoestand instelt.

### OSC-adressen [#osc-endpoints]

De schaalgegevens zijn beschikbaar via OSC. OSCQuery vermeldt ook de alleen-lezen waarden. De overige OSC-adressen staan op [OSC](/avatars/osc/).

| Adres | Richting | Type | Betekenis |
|---------|-----------|------|---------|
| `/avatar/eyeheight` | in en uit | float | Huidige ooghoogte in meters. Het versturen van één float stelt de hoogte in. Het spel verzendt de waarde na elke hoogtewijziging en na een avatarwisseling. |
| `/avatar/eyeheightmin` | uit | float | Laagste hoogte die de speler kan kiezen. |
| `/avatar/eyeheightmax` | uit | float | Hoogste hoogte die de speler kan kiezen. |
| `/avatar/eyeheightscalingallowed` | uit | bool | Geeft aan of handmatige schaling is toegestaan. In de huidige build altijd `true`, zie [Bereik](#range). |

### Instellingen voor avatarmakers [#what-to-do-as-a-creator]

1. Plaats View Position op [CVR Avatar](/cck/components/cvr-avatar) ter hoogte van de ogen. Dit bepaalt de ooghoogte waarop alle schaling is gebaseerd. Bij een te hoog kijkpunt wordt de avatar voor elke gekozen hoogte te klein weergegeven. Dit is ook van belang voor Generic-avatars, omdat andere clients die alleen schalen als de hoogte van View Position groter is dan nul.
2. Verwijder schakelaars en schuifregelaars die de schaal van het hoofdobject animeren. Universele schaling is voor alle spelers beschikbaar en spelers met Detect Legacy Scaling uit zien zulke animaties nooit.
3. Animeer voor een schaaleffect op een deel van de avatar een onderliggend object. Het spel overschrijft alleen de schaal van het hoofdobject. Doe hetzelfde voor positie en rotatie. Het spel herstelt na het uitvoeren van de `Animator` de lokale positie en rotatie van het hoofdobject, zowel op de lokale client als op die van andere spelers (zie [Override-slots en Animator-lagen](/avatars/override-slots-and-layers)). Een animatie kan dus alleen een onderliggend object zoals het skelet verplaatsen.

Verstel bij het testen de schuifregelaar Avatar Height en bekijk de eigen avatar in een spiegel. Controleer vervolgens vanaf een tweede client of andere spelers dezelfde grootte zien.

## Culling van avatars van andere spelers [#remote-avatar-culling]

Elke client bepaalt per andere speler of diens avatar moet worden weergegeven en hoeveel netwerkgegevens nodig zijn.

### Camera's voor culling [#cameras-that-count]

Het spel beoordeelt elke andere speler ten opzichte van het eigen gezichtsveld van de kijker en de draagbare camera en de bijbehorende padmodus, zolang deze in gebruik zijn. Spelers die daarmee worden gefilmd, gelden dus als in beeld, ook als de kijker ergens anders naar kijkt. Spiegels en camera's in werelden of props tellen niet mee. Als Cull Avatars by View aanstaat, blijft een speler buiten beeld (zie hieronder) ook verborgen in een spiegel of op het scherm van een wereldcamera.

Een speler is in beeld als het hoofdobject zich binnen `3` m van een van die camera's bevindt of als de hoek ten opzichte van de kijkrichting van een camera minder dan ongeveer 101 graden bedraagt (inwendig product van minstens `-0.2`). De controle gebruikt een brede kegel, zonder het camerafrustum te testen. Voor alle afstanden hieronder telt de dichtstbijzijnde meetellende camera.

### Cullingcriteria [#why-an-avatar-gets-culled]

Voor elke reden hieronder heeft de kijker een instelling onder Settings > Content Filters > Avatar Distance Disabling. Als alle drie uitstaan, worden er geen avatars door culling verborgen. Afstandsculling is standaard ingeschakeld. Een nieuw of gereset instellingenbestand begint met Disable Avatars at Distance aan op `25` m en Filter Friends aan. Het spel slaat alle instellingen op, ook de standaardwaarden. Spelers die vóór 2026.6.0 al een instellingenbestand hadden, behouden dus hun opgeslagen waarden. Wie deze instellingen nooit heeft gewijzigd, behoudt de oude standaardwaarden, met afstandsculling uit op `10` m en een uitzondering voor vrienden. De tabel bevat de standaardwaarden van de huidige build.

| Reden | Instelling (sleutel) | Standaard | Regel |
|--------|---------------|---------|------|
| Afstand | Disable Avatars at Distance (`ContentFilterBlockAvatarsAtDistance`), afstand in Avatars Disable Distance (`ContentFilterBlockAvatarsAtDistanceDistance`, `5` tot `50` m) | aan, `25` m | Verbergt avatars buiten de ingestelde afstand. Een verborgen avatar verschijnt weer op `0.5` m binnen de grens. |
| Gezichtsveld | Cull Avatars by View (`ContentFilterBlockAvatarsOutsideView`) | uit | Verbergt avatars buiten beeld. |
| Rangorde | Use Max Avatar Limit (`ContentFilterBlockAvatarsUseMaximumLimit`), aantal in Max Shown Avatar Limit (`ContentFilterBlockAvatarsMaximumLimit`, `5` tot `50`) | uit, `10` | Toont alleen de dichtstbijzijnde avatars tot het ingestelde maximum. Al zichtbare avatars krijgen `1.5` m voordeel om snel wisselen rond de grens te voorkomen. |

Filter Friends (`ContentFilterBlockAvatarsAtDistanceDistanceFilterFriends`) staat standaard aan, zodat ook avatars van vrienden op basis van afstand en rangorde worden verborgen. Schakelt de kijker deze instelling uit, dan blijven vrienden buiten de afstands- en rangculling en tellen ze niet mee voor het maximale aantal. De oude schakelaar voor de weergave van een vervangende avatar op afstand bestaat niet meer. Het spel geeft een verborgen avatar nu weer als Lookalike.

Naamplaatjes hebben een eigen cullingcontrole. Het naamplaatje is zichtbaar zolang de bijbehorende speler in beeld en binnen `25` m is.

### Verloop van culling [#what-happens-when-an-avatar-is-culled]

Zolang een avatar door afstand of rangorde verborgen is, geeft de client van de kijker de [Lookalike](/avatars/lookalikes) of de vervangende figuur van die speler weer, met een houding op basis van netwerk-IK. Dit gebeurt zolang de speler in beeld is of Cull Avatars by View uitstaat. Als een speler door Cull Avatars by View verborgen is, wordt er niets weergegeven.

1. In het frame waarin de avatar door culling wordt verborgen, stelt het spel de kernparameter `IsAnimatorEnabled` in op `false`. De Animator verwerkt deze waarde nog eenmaal. Gebruik de parameter om de avatar vóór het stilzetten in een geschikte toestand te brengen (zie [Animator-parameters](/avatars/animator-parameters)).
2. In het volgende frame deactiveert het spel het hoofdobject van de avatar en verschijnt de Lookalike op die plek. De Animator behoudt zijn toestand zolang hij uitgeschakeld is.
3. Zolang de avatar verborgen is, past de client geen kernparameters uit de bewegingsgegevens van de speler meer toe en ontvangt die geen waarden meer van diens [Advanced Avatar Settings](/avatars/aas-bookkeeping).
4. Als de avatar weer zichtbaar wordt, verschijnt die aan het einde van dat frame, nadat de via het netwerk ontvangen houding voor dat frame is toegepast. Tegelijk verdwijnt de Lookalike. Het spel activeert het hoofdobject opnieuw, zet `IsAnimatorEnabled` terug op `true`, past de nieuwste waarden van Advanced Avatar Settings toe, schrijft alle kernwaarden opnieuw en zet `CancelEmote` geforceerd één frame aan.

Zolang het hoofdobject inactief is, stoppen alle onderdelen van de avatar. Hieronder vallen de Animator, Dynamic Bones en Magica Cloth (zie [Dynamica](/avatars/dynamics)), Unity-constraints, deeltjes, audiobronnen, lichten, Lua-scripts, updates van Custom Render Texture en alle andere onderdelen die een actief GameObject nodig hebben. Onderdelen buiten de avatar blijven werken. Dat zijn de stem van de speler, de spelerscapsulecollider (waarvan de afmetingen de hoogte van de speler blijven volgen), het naamplaatje, de positie van het hoofdobject, de Lookalike die de avatar vervangt en de netwerkoverdracht (zie [Interestniveau voor netwerk-IK](#network-ik-interest)).

Blijft een avatar door afstand of rangorde langer verborgen dan de tijd ingesteld bij Unload Hidden Avatars After (Settings > Experimental > Remote Avatar Optimizations, `ExperimentalDormantAvatarSeconds`, standaard `60`, met `0` blijven avatars geladen), dan verwijdert het spel de avatar volledig uit het geheugen. Zodra de speler weer binnen bereik komt, downloadt en bouwt het spel de avatar opnieuw op. Culling buiten beeld leidt nooit tot ontladen. De Lookalike blijft zichtbaar zolang de avatar ontladen is. Wanneer de speler weer binnen bereik komt, toont het naamplaatje de statussen Queued, Downloading N% en Loading totdat de avatar terug is. Bij het opnieuw laden begint de avatar met een schone lei en worden de componenten opnieuw ingesteld. Zolang een speler om een van de drie redenen verborgen blijft, stelt het spel de download van de avatar uit. Een speler die op grote afstand aansluit, blijft dus een Lookalike totdat die binnen bereik komt.

Een zichtbare avatar van een andere speler blijft animeren, ook als geen enkele renderer ervan in beeld is. Het spel stelt de `Animator` van alle avatars, zowel de lokale avatar als de kopieën van andere spelers, in op Always Animate. Daardoor blijft de toestandsmachine draaien en blijven de bones bijgewerkt worden. Alleen de afstands-, gezichtsveld- en rangculling van het spel zelf stoppen de animatie door de volledige avatar te deactiveren.

Met Dehumanize Remote Avatars aan (in dezelfde rubriek, standaard uit) verwijdert de client van de kijker de Humanoid-rig van avatars van andere spelers met maximaal 256 lagen en 1024 parameters zolang de client hun bewegingen via netwerk-IK aanstuurt. Tijdens een emote plaatst de client de rig terug met behoud van de toestand van de Animator. Het menu waarschuwt dat emotes kunnen haperen en lopende overgangen kunnen resetten.

## Interestniveau voor netwerk-IK [#network-ik-interest]

Los van de culling ontvangt de client van de kijker minder trackinggegevens van een speler naarmate de afstand tot de meetellende camera's groter wordt. Als de avatar verborgen of buiten beeld is, neemt de hoeveelheid gegevens verder af. De server bepaalt de precieze afstandsstappen.

Gegevens voor gezichts- en oogtracking en vingers worden alleen opgevraagd voor spelers in beeld. Bij een lager interestniveau vervallen eerst gezichts- en oogtracking en daarna vingergegevens. Op de laagste niveaus wordt vrijwel alleen informatie over het hoofdobject verzonden en is de frequentie van lichaamsupdates beperkt. Voor een verborgen speler die als Lookalike wordt weergegeven, blijft de client lichaamsupdates ontvangen met de normale frequentie voor die afstand, zonder gegevens over gezicht, ogen of vingers. Alleen bij verborgen spelers van wie niets wordt weergegeven (buiten beeld terwijl Cull Avatars by View aanstaat) geldt het verlaagde interestniveau voor verborgen avatars.

Als het interestniveau van de avatar van een andere speler geen gezichtsgegevens meer omvat, schakelt het spel de lipsynchronisatie en oogbewegingen uit. Visemen, knippergedrag, oogbewegingen en waarden voor [gezichtstracking via OSC](/avatars/osc-face-tracking) worden op die kopie pas weer bijgewerkt wanneer de speler dichtbij en in beeld is. Houd hier rekening mee bij het maken van effecten die afhangen van gezichtstrackingparameters. Kijkers op grote afstand of met de avatar achter zich zien die bewegingen niet.

## Verwante onderwerpen [#related]

[Animator-parameters](/avatars/animator-parameters) beschrijft `IsAnimatorEnabled` en de overige kernparameters. [Lookalikes](/avatars/lookalikes) behandelt wat kijkers in plaats van een verborgen avatar zien. De overige OSC-adressen staan op [OSC](/avatars/osc). View Position wordt ingesteld op [CVR Avatar](/cck/components/cvr-avatar).
