---
title: "Schaling en culling"
description: "Universele avatarschaling, met het schaalbereik, oudere schaalanimaties en OSC-adressen, en de culling en beperking van netwerkgegevens voor avatars van andere spelers."
tags: [avatars, runtime, scaling, culling, network, osc]
source: "ABI_RC.Systems.AvatarScaling.UniversalScaling (Assembly-CSharp.dll)"
sourceHash: "fc184f350df4"
---

Elke avatar kan in het spel worden geschaald, ook zonder eigen schaalmenu. Voor avatars van andere spelers bepaalt de ontvangende client bovendien of ze zichtbaar blijven en hoeveel netwerkgegevens nodig zijn. Deze mechanismen bepalen hoe de schaal, Animator en gezichtsbewegingen van een avatar op andere clients worden weergegeven.

## Universele schaling [#universal-scaling]

Met universele schaling kan de speler voor elke avatar een hoogte instellen. Die hoogte is de ooghoogte in meters. Tijdens het laden neemt het spel de Y-waarde van View Position op [CVR Avatar](/cck/components/cvr-avatar) als oorspronkelijke ooghoogte en gebruikt die als basis voor elke schaal. De schaallogica staat in `ABI_RC.Systems.AvatarScaling.UniversalScaling` en `ABI_RC.Core.Player.PlayerSetup` in `Assembly-CSharp.dll`.

### Bereik [#range]

Het toegestane bereik hangt af van de bron van het verzoek.

| Bron | Bereik | Gebruikt door |
|--------|-------|---------|
| Speler | `0.2` m tot `5` m, of het kleinere bereik uit een wereldregel | De schuifregelaar Avatar Scale, het schaalgebaar, de actie om de hoogte te herstellen en de knop Copy Height op een spelerspagina |
| Extern | `0.01` m tot `10000` m, of het ingestelde wereldbereik | OSC-adres `/avatar/eyeheight` en mods |
| Wereld | `0.01` m tot `10000` m | Wereldregels |

Een wereldregel kan handmatig schalen uitschakelen of het bereik beperken. Beide grenzen blijven tussen `0.2` en `5` m. Bij het verlaten van de wereld vervallen de regels. Heeft de wereld de hoogte ingesteld, dan keert de speler terug naar de zelfgekozen hoogte. In de huidige build kunnen alleen mods deze regels instellen. De CCK, Lua en WASM bieden die mogelijkheid niet. Zolang handmatige schaling uitstaat, negeert het spel verzoeken van spelers en via OSC. Scripts kunnen de hoogte alleen uitlezen (Lua `Avatar` `GetHeight`, WASM `GetInitialHeight` en `GetCurrentHeight`, zie [CVR-bindings](/wasm/api/cvr-bindings)).

### Toepassing van de schaal [#how-the-scale-is-applied]

Op de lokale client schrijft het spel elk frame de `localScale` van het hoofdobject van de avatar.

```csharp
float s = InitialScale.y * (height / initialEyeHeight);
AvatarTransform.localScale = new Vector3(s, s, s);
```

`InitialScale` is de schaal van het hoofdobject bij de upload. Alleen de Y-waarde telt, zodat een niet-uniforme schaal uniform wordt zolang universele schaling actief is. Na een schaalwijziging past het spel de spelerscollider (minimaal `0.05`), de speelruimte, de draagbare camera, menu’s en stralen van de controllers aan.

De ooghoogte zit in de netwerkgegevens van het hoofdobject. Andere clients schalen hun kopie van de avatar op dezelfde manier, aan de hand van de ooghoogte en schaal van hun kopie. Ze passen ook de spelerscapsule aan, met een hoogte van minimaal `0.5` m en een straal van `height / 6` (minimaal `0.05` m). Schaling op andere clients werkt alleen voor Humanoid-avatars, omdat die via de netwerk-IK-rig loopt.

| Instellingssleutel | Standaard | Betekenis |
|-------------|---------|---------|
| `AvatarHeight` | `0` (geen opgeslagen hoogte) | Laatst gekozen hoogte in meters. |
| `AvatarScalingPersistHeight` | `false` | Behoudt de hoogte bij een avatarwisseling. Als dit uitstaat, begint elke avatar op de eigen ooghoogte. |
| `AvatarScalingSmooth` | `false` | Gaat geleidelijk over naar de nieuwe hoogte. |
| `GestureAvatarScale` | `2` | Schaalgebaar in VR. `0` schakelt dit uit, `1` gebruikt de greepknop en `2` de greepknop en trekker. |
| `GestureAvatarScaleInvert` | `false` | Keert de handbewegingen voor vergroten en verkleinen om. |
| `ControlScalingDetectLegacy` | `true` | Detecteert schaalanimaties, zoals hieronder beschreven. |

### Oudere schaalanimaties [#legacy-scaling-animations]

Oudere avatars schalen zichzelf door vanuit een schakelaar of schuifregelaar in het menu de `localScale` van het hoofdobject te animeren. Om te voorkomen dat universele schaling dit overschrijft, kan het spel die animaties detecteren. Als detectie aanstaat en de schaal meer dan een seconde na de laatste universele schaalwijziging verandert in een waarde die het spel niet heeft geschreven, schakelt het spel over naar de oude modus. Het overschrijft de schaal dan niet meer, laat de animatie door en past de opgeslagen hoogte aan (`initialEyeHeight * animatedScale.y / InitialScale.y`). Andere spelers ontvangen die hoogte via het netwerk en zien dus ook de geanimeerde grootte.

Bij het volgende gebruik van de schuifregelaar, het schaalgebaar of OSC neemt universele schaling het weer over en overschrijft die de animatie. Met detectie uit hebben schaalanimaties op het hoofdobject geen effect. Ook in de eerste seconde na het laden van de avatar is detectie uitgeschakeld, zodat het spel de schaal van een eventuele standaardtoestand overschrijft.

### OSC-adressen [#osc-endpoints]

De OSC-avatarmodule stelt schaalgegevens beschikbaar. OSCQuery vermeldt ook de alleen-lezen waarden. Zie [Gezichtstracking via OSC](/avatars/osc-face-tracking) voor de overige OSC-adressen.

| Adres | Richting | Type | Betekenis |
|---------|-----------|------|---------|
| `/avatar/eyeheight` | in en uit | float | Huidige ooghoogte in meters. Eén float insturen stelt de hoogte in als extern verzoek. Het spel verzendt de waarde na elke hoogtewijziging en na een avatarwisseling. |
| `/avatar/eyeheightmin` | uit | float | Laagste hoogte die de speler kan kiezen. |
| `/avatar/eyeheightmax` | uit | float | Hoogste hoogte die de speler kan kiezen. |
| `/avatar/eyeheightscalingallowed` | uit | bool | `false` als een wereldregel schalen verbiedt. Het spel negeert dan schrijfacties naar `/avatar/eyeheight`. |

### Instellingen voor avatarmakers [#what-to-do-as-a-creator]

1. Plaats View Position op [CVR Avatar](/cck/components/cvr-avatar) ter hoogte van de ogen. Dit punt bepaalt de ooghoogte waarop de schaling is gebaseerd. Bij een te hoog kijkpunt wordt de avatar voor elke gekozen hoogte te klein weergegeven.
2. Verwijder schakelaars en schuifregelaars die de schaal van het hoofdobject animeren. Universele schaling is voor alle spelers beschikbaar en met detectie van oudere schaalanimaties uit blijft de animatie onzichtbaar.
3. Animeer voor een schaaleffect op een deel van de avatar een onderliggend object. Het spel overschrijft alleen de schaal van het hoofdobject.

## Culling van avatars van andere spelers [#remote-avatar-culling]

Elke client bepaalt per andere speler of diens avatar wordt gerenderd en hoeveel netwerkgegevens nodig zijn. De code staat in `ABI_RC.Systems.NetworkIK.NetworkPlayerSystem` met `CullingJob` in `Assembly-CSharp.dll`.

### Camera’s voor culling [#cameras-that-count]

Het spel beoordeelt elke andere speler ten opzichte van de eigen kijkpositie (de actieve audiolistener) en maximaal acht belangrijke camera’s. De draagbare camera en de padcamera melden zichzelf als belangrijk. Avatars in hun beeld gelden daardoor ook als zichtbaar wanneer de lokale speler ergens anders kijkt. Alleen actieve, ingeschakelde camera’s tellen mee. Spiegels staan niet in de lijst.

Een speler is in beeld als het hoofdobject zich binnen `3` m van een van die camera’s bevindt of onder een hoek van minder dan ongeveer 101 graden ten opzichte van de kijkrichting van een camera ligt (inwendig product van minstens `-0.2`). De test gebruikt een brede kegel, zonder het camerafrustum te testen. Voor de afstanden hieronder telt telkens de dichtstbijzijnde camera die meetelt.

### Cullingcriteria [#why-an-avatar-gets-culled]

Culling verbergt avatars alleen als de kijker een van de volgende opties in het contentfilter inschakelt.

| Reden | Instellingssleutel | Standaard | Regel |
|--------|-------------|---------|------|
| `Distance` | `ContentFilterBlockAvatarsAtDistance`, afstand in `ContentFilterBlockAvatarsAtDistanceDistance` | uit, `10` m | Verbergt avatars voorbij de grens. Een verborgen avatar verschijnt weer op `0.5` m binnen de grens. |
| `View` | `ContentFilterBlockAvatarsOutsideView` | uit | Verbergt avatars buiten beeld. |
| `Rank` | `ContentFilterBlockAvatarsUseMaximumLimit`, aantal in `ContentFilterBlockAvatarsMaximumLimit` | uit, `10` | Toont alleen de dichtstbijzijnde avatars tot het maximum. Al zichtbare avatars krijgen `1.5` m voordeel om snel wisselen rond de grens te voorkomen. |

Afstands- en rangculling gelden niet voor vrienden, tenzij de kijker `ContentFilterBlockAvatarsAtDistanceDistanceFilterFriends` inschakelt. Vrijgestelde vrienden tellen niet mee voor het maximale aantal.

Naamplaatjes hebben een eigen cullingcontrole. Een naamplaatje is zichtbaar zolang de speler in beeld en binnen `25` m is.

### Verloop van culling [#what-happens-when-an-avatar-is-culled]

1. In het frame waarin de avatar door culling wordt verborgen, stelt het spel de kernparameter `IsAnimatorEnabled` in op `false`. De Animator verwerkt die waarde nog eenmaal. Gebruik de parameter om de avatar vóór het stilzetten in een geschikte toestand te brengen (zie [Animator-parameters](/avatars/animator-parameters)).
2. In het volgende frame deactiveert het spel het hoofdobject van de avatar. De Animator behoudt zijn toestand zolang hij uitgeschakeld is.
3. Zolang de avatar verborgen is, past de client geen kernparameters uit het bewegingspakket toe en meldt de client zich af voor de stream [Advanced Avatar Settings](/avatars/aas-bookkeeping) van de speler.
4. Als de avatar weer zichtbaar wordt, activeert het spel het hoofdobject, zet het `IsAnimatorEnabled` terug op `true`, past het gebufferde AAS-waarden toe, schrijft het alle kernwaarden opnieuw en zet het `CancelEmote` één frame aan.

Zolang het hoofdobject inactief is, stoppen de Animator, Dynamic Bones en Magica Cloth (zie [Dynamica](/avatars/dynamics)), Unity-constraints, deeltjes, audiobronnen, lichten, Lua-scripts, updates van Custom Render Texture en andere onderdelen die een actief GameObject nodig hebben. Onderdelen buiten de avatar blijven werken. Dat zijn de stem, de spelerscapsulecollider (die de ooghoogte uit het netwerk blijft volgen), het naamplaatje, de positie van het hoofdobject en de netwerkoverdracht met een lager interestniveau.

Blijft een avatar vanwege afstand of rang langer verborgen dan `ExperimentalDormantAvatarSeconds` (standaard `60`), dan verwijdert het spel de avatar volledig uit het geheugen. Zodra de avatar weer binnen bereik komt, downloadt en bouwt het spel die opnieuw op. Culling buiten beeld leidt nooit tot ontladen.

Ook zichtbare avatars van andere spelers vallen onder de culling van Unity. Het spel stelt de Animator daarvoor in op Cull Update Transforms. De toestandsmachine blijft buiten beeld werken, maar schrijft geen bones zolang geen renderer van de avatar zichtbaar is.

## Interestniveau voor netwerk-IK [#network-ik-interest]

Elke client geeft onafhankelijk van de zichtbaarheid aan de spelserver door hoeveel gegevens per andere speler nodig zijn. Het interestniveau is gebaseerd op de afstand tot de dichtstbijzijnde meetellende camera, of de avatar wordt gerenderd en of die in beeld is. Een hysterese van `0.5` m voorkomt snel schommelen. De client verstuurt gewijzigde waarden hoogstens eenmaal per `0.15` s. De server beperkt daarop de omvang en frequentie van de netwerk-IK-pakketten van die speler, vergelijkbaar met stroomregeling voor stemgegevens.

Gegevens voor gezichtstracking, oogtracking en vingers worden alleen opgevraagd voor spelers in beeld. Bij een lager interestniveau vervallen eerst gezichts- en oogtracking en daarna vingergegevens. Op de laagste niveaus bevat het pakket vrijwel alleen gegevens voor het hoofdobject en geldt een frequentielimiet voor spierupdates. Verborgen avatars krijgen een eigen verlaagd interestniveau. De precieze afstandsstappen zitten in het serverprotocol en zijn niet zichtbaar in `Assembly-CSharp.dll`.

Wanneer het interestniveau geen gezichtsgegevens meer omvat, schakelt het spel de componenten voor lipsynchronisatie en oogbeweging van die avatar uit. Visemen, knippergedrag, oogbewegingen en waarden voor [gezichtstracking via OSC](/avatars/osc-face-tracking) worden op die kopie pas weer bijgewerkt zodra de speler dichtbij en in beeld is. Houd daar rekening mee bij effecten die afhangen van gezichtstrackingparameters. Op grotere afstand of achter de kijker zijn de bewegingen niet zichtbaar.

## Verwante onderwerpen [#related]

[Animator-parameters](/avatars/animator-parameters) beschrijft `IsAnimatorEnabled` en de overige kernparameters. [Gezichtstracking via OSC](/avatars/osc-face-tracking) behandelt de overige OSC-adressen. View Position staat op [CVR Avatar](/cck/components/cvr-avatar).
