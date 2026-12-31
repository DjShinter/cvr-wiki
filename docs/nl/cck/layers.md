---
title: "Lagen"
description: "De gereserveerde Unity-lagen van ChilloutVR, de toegestane lagen voor props, de verwerking van gereserveerde lagen bij het laden van werelden, de botsingsmatrix en de cameralaag."
tags: [cck, layers, worlds, props, avatars, physics]
source: "ABI_RC.Core.CVRLayers (Assembly-CSharp.dll)"
sourceHash: "085a62459203"
---

ChilloutVR geeft de meeste van de 32 Unity-lagen een vaste functie. Het spel verplaatst objecten die op een voor het contenttype verboden laag staan. Dit speelt een rol bij botsingen in werelden, barrières die alleen spelers tegenhouden, props die op een specifieke laag moeten blijven en objecten die alleen met de draagbare camera zichtbaar mogen zijn.

## Lagenoverzicht [#the-layer-table]

De CCK schrijft de laagnamen naar de Tag Manager van het project. Lagen 6 tot en met 15 krijgen altijd de oorspronkelijke CCK-namen terug, terwijl lagen 16 tot en met 31 hun gekozen naam behouden. Scripts halen de laagnummers op uit `CVRLayers` (`CVR.CVRLayers` in Lua, `CVRLayers` in de naamruimte `CVR` in WASM). Voor lagen 13 tot en met 15 verschillen de namen van die in de CCK, zodat beide namen in de tabel staan.

| Index | Naam in een CCK-project | Naam in `CVRLayers` in scripts | Functie | Toegestaan voor props |
|-------|-----------------------|---------------|----------------|---------------|
| 0 | `Default` | `Default` | Gewone geometrie. Objecten op niet-toegestane lagen worden hierheen verplaatst. | ja |
| 1 | `TransparentFX` | `TransparentFX` | Ingebouwde laag van Unity. | ja |
| 2 | `Ignore Raycast` | `IgnoreRaycast` | Raycasts raken deze laag niet. Triggers van [Gravity Zone](/cck/components/gravity-zone) staan hierop. Deeltjes op avatars en props botsen nooit met deze laag. | ja |
| 3 | (leeg) | `Layer3` | Het spel gebruikt deze laag niet. | nee |
| 4 | `Water` | `Water` | Triggers van [Fluid Volume](/cck/components/fluid-volume) staan op deze laag. | ja |
| 5 | `UI` | `UI` | Gebruikersinterface van werelden en props. De draagbare camera heeft hiervoor een eigen schakelaar. | ja |
| 6 | `PassPlayer` | `PassPlayer` | Houdt `Default` tegen, maar laat spelers door. | ja |
| 7 | `BlockPlayer` | `BlockPlayer` | Houdt spelers tegen, maar laat `Default` door. | ja |
| 8 | `PlayerLocal` | `PlayerLocal` | De eigen avatar en de botsingen van de lokale speler. | nee |
| 9 | `PlayerClone` | `PlayerClone` | Gereserveerd door het spel. | nee |
| 10 | `PlayerNetwork` | `PlayerNetwork` | Avatars van andere spelers. | nee |
| 11 | `MirrorReflection` | `MirrorReflection` | Onderdeel van de spiegelpreset Reflect Players. De spelerscamera rendert deze laag ook. | ja |
| 12 | `Camera Only` | `CameraOnly` | Alleen zichtbaar voor de draagbare camera, buiten het directe zicht van de speler (zie verderop). | ja |
| 13 | `CVRReserved1` | `CVRReserved2` | Het eigen post-processingvolume van het spel. | nee |
| 14 | `CVRReserved2` | `CVRReserved3` | Spiegels in werelden, zodat ze elkaar niet weerspiegelen. | nee |
| 15 | `CVRReserved3` | `UIInternal` | De spelmenu's en andere interne gebruikersinterface. | nee |
| 16 tot en met 31 | `CVRContent1` tot en met `CVRContent16` | `CVRContent1` tot en met `CVRContent16` | Vrij te gebruiken in werelden en onderdeel van de aangepaste botsingsmatrix. | nee |

De fysica-instellingen van het spel bepalen de werking van `PassPlayer` en `BlockPlayer`, zonder dat daarvoor een component nodig is. De derdepersoonscamera gaat door `PassPlayer` en door lagen 2, 4 en 8 tot en met 14 heen.

## Avatars [#avatars]

Bij avatars is geen vrije laagkeuze mogelijk. Tijdens het filteren van een avatarkopie verplaatst het spel alle GameObjects naar `PlayerLocal` (8) voor de eigen avatar of naar `PlayerNetwork` (10) voor avatars van andere spelers. Een [Lookalike](/avatars/lookalikes) of vervangende figuur gebruikt dezelfde lagen. Voor de eigen avatar is dat `PlayerLocal` (8) tijdens het laden of bij het bekijken van de eigen Lookalike. Voor andere spelers is dat `PlayerNetwork` (10). Het avatarvoorbeeld in de menu's komt op `Camera Only` (12) terecht en de voorbeeldcamera rendert uitsluitend die laag. Het Lookalike-voorbeeld in de eigen avatardetails werkt op dezelfde manier.

## Props [#props]

Props mogen alleen lagen 0, 1, 2, 4, 5, 6, 7, 11 en 12 gebruiken. Bij het laden verplaatst het spel alle objecten op andere lagen naar `Default`. De controle vindt eenmaal plaats op de prop zoals die is gebouwd, zodat een later door een script ingestelde laag buiten deze controle valt.

`MirrorReflection` is in de huidige spelbuild toegestaan, hoewel deze laag in oudere releaseopmerkingen ontbrak.

## Werelden [#worlds]

Werelden mogen alle lagen gebruiken behalve de vier interne lagen van het spel, namelijk 9 (`PlayerClone`), 13, 14 en 15. In scripts geeft `CVRLayers.IsInternalLayer(layer)` precies voor die lagen `true` terug. Zodra een wereld laadt, verplaatst het spel alle objecten op die lagen naar `Default`. Dat geldt voor de scène, prefabs die de wereld later spawnt en boomprototypes van terreinen. De spiegelcomponent zelf plaatst wereldspiegels op laag 14 (zie [CVR Mirror](/cck/components/cvr-mirror)).

Lua hanteert tijdens het uitvoeren dezelfde regel. Het instellen van `GameObject.layer` op een interne laag leidt tot een `InternalLayerUsedException`. Lua kan alle andere lagen instellen, ook op props en avatars, omdat de controles daarop alleen bij het laden plaatsvinden. Een WASM-script heeft die controle niet in de setter voor `GameObject.layer`. In wereld- en propscripts werkt de setter op objecten binnen de eigen content en accepteert deze elke laag. Controleer daarom vooraf met `CVRLayers.IsInternalLayer` of de laag intern is. In een avatarscript leidt de setter, net als iedere aanroep met een toegangscontrole, tot een uitzondering (zie [Rechten](/wasm/permissions#avatar-scripts)).

## Botsingsmatrix [#the-collision-matrix]

Het spel wijzigt alleen botsingen waarbij minstens één contentlaag (16 tot en met 31) betrokken is. Botsingen tussen lagen 0 tot en met 15 volgen altijd de eigen fysica-instellingen van het spel en zijn niet aanpasbaar.

Zonder aangepaste matrix botsen alle lagen met lagen 16 tot en met 31, behalve `UI` (5) en `UIInternal` (15). Als Use Advanced Settings en Use Custom Collision Matrix in [CVR World](/cck/components/cvr-world) aanstaan, past het spel voor die paren de ingestelde `collisionMatrix` toe. Met Capture Collision Matrix neemt de CCK de matrix over uit de Physics-instellingen van het project. Stel de matrix daarom eerst in via Project Settings in Unity en leg deze vast vóór het uploaden.

| Rij van de matrix | Effect in het spel |
|------------|----------------|
| Elke laag tegenover 16 tot en met 31 | Botsingen volgens de ingestelde matrix. |
| `PlayerLocal` (8) tegenover 16 tot en met 31 | Bepaalt ook of de controller van de lokale speler en de derdepersoonscamera met die contentlaag botsen. |
| Paren tussen 0 en 15 | Worden genegeerd. De spelinstellingen blijven gelden. |

Het spel stelt de matrix in bij het laden van de wereld en herstelt de standaardmatrix zodra een wereld zonder geavanceerde instellingen laadt.

## Camera's en de laag Camera Only [#cameras-and-the-camera-only-layer]

Als de wereld een referentiecamera heeft, negeert het spel het cullingmasker ervan. De spelerscamera rendert alle lagen behalve 12 (`Camera Only`), 13 en 15. Zonder referentiecamera geldt het standaardmasker, eveneens zonder deze drie lagen. De post-processing van de spelerscamera neemt altijd het spelvolume op laag 13 mee en leest nooit volumes op laag 12.

De draagbare camera neemt het masker van de spelerscamera over, voegt laag 12 toe en verwijdert laag 15. De camera heeft eigen schakelaars voor `UI` (5), `PlayerLocal` (8), `PlayerClone` (9) en `PlayerNetwork` (10) en leest post-processingvolumes op laag 12. De camera die een pad volgt, voegt laag 12 eveneens toe en laat 5 en 15 weg.

Objecten op `Camera Only` zijn dus alleen zichtbaar in de draagbare camera en de padmodus ervan. Denk aan verborgen hulpobjecten, een achtergrond voor foto's of een post-processingvolume dat uitsluitend op foto's van toepassing is. Spiegels weerspiegelen de laag alleen als hun reflectiemasker deze bevat. De CCK geeft in dat geval een waarschuwing.

## Verwante onderwerpen [#related]

[Contentfilters](/cck/content-filtering) beschrijft de controles tijdens het laden die objecten tussen lagen verplaatsen. [CVR Mirror](/cck/components/cvr-mirror) behandelt de verwerking van spiegellagen.
