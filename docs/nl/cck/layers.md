---
title: "Lagen"
description: "De Unity-lagen die ChilloutVR reserveert, de toegestane lagen voor props, de botsingsmatrix voor werelden en de laag Camera Only."
tags: [cck, layers, worlds, props, avatars, physics]
source: "ABI_RC.Core.CVRLayers (Assembly-CSharp.dll)"
sourceHash: "f09bd8328f57"
---

ChilloutVR geeft de meeste van de 32 Unity-lagen een vaste functie en verplaatst objecten die op een laag staan die voor hun contenttype niet is toegestaan. De lagen bepalen onder meer welke wereldobjecten spelers tegenhouden, op welke lagen props kunnen staan en welke objecten alleen met de draagbare camera zichtbaar zijn.

## Lagenoverzicht [#the-layer-table]

De CCK schrijft de laagnamen naar de Tag Manager van het Unity-project. Lagen 6 tot en met 15 krijgen altijd de CCK-namen terug. Voor lagen 16 tot en met 31 blijven aangepaste namen behouden. De constanten van het spel in `ABI_RC.Core.CVRLayers` wijken voor lagen 13 tot en met 15 af van de CCK-namen.

| Index | Naam in een CCK-project | Constante in het spel | Functie | Toegestaan voor props |
|-------|-----------------------|---------------|----------------|---------------|
| 0 | `Default` | `Default` | Algemene geometrie. Objecten op niet-toegestane lagen komen op deze laag terecht. | ja |
| 1 | `TransparentFX` | `TransparentFX` | Ingebouwde Unity-laag. | ja |
| 2 | `Ignore Raycast` | `IgnoreRaycast` | Raycasts raken deze laag niet. Triggers van [Gravity Zone](/cck/components/gravity-zone) staan op deze laag. Deeltjes op avatars en props botsen er nooit mee. | ja |
| 3 | (leeg) | `Layer3` | Het spel gebruikt deze laag niet. | nee |
| 4 | `Water` | `Water` | Triggers van [Fluid Volume](/cck/components/fluid-volume) staan op deze laag. | ja |
| 5 | `UI` | `UI` | UI van werelden en props. De draagbare camera heeft hiervoor een eigen schakelaar. | ja |
| 6 | `PassPlayer` | `PassPlayer` | Houdt `Default` tegen en laat spelers door. | ja |
| 7 | `BlockPlayer` | `BlockPlayer` | Houdt spelers tegen en laat `Default` door. | ja |
| 8 | `PlayerLocal` | `PlayerLocal` | De lokale avatar en de botsingsdetectie van de lokale speler. | nee |
| 9 | `PlayerClone` | `PlayerClone` | Gereserveerd door het spel. | nee |
| 10 | `PlayerNetwork` | `PlayerNetwork` | Avatars van andere spelers. | nee |
| 11 | `MirrorReflection` | `MirrorReflection` | Onderdeel van de spiegelvoorinstelling **Reflect Players**. De spelerscamera rendert deze laag ook. | ja |
| 12 | `Camera Only` | `CameraOnly` | Zichtbaar in de draagbare camera. De spelerscamera toont deze laag niet. | ja |
| 13 | `CVRReserved1` | `CVRReserved2` | Het postprocessingvolume van het spel. | nee |
| 14 | `CVRReserved2` | `CVRReserved3` | Wereldspiegels, zodat die elkaar niet weerspiegelen. | nee |
| 15 | `CVRReserved3` | `UIInternal` | Spelmenu's en andere interne UI. | nee |
| 16 tot 31 | `CVRContent1` tot `CVRContent16` | `CVRContent1` tot `CVRContent16` | Vrij beschikbaar voor werelden en onderdeel van de aangepaste botsingsmatrix. | nee |

Het gedrag van `PassPlayer` en `BlockPlayer` komt uit de physicsinstellingen van het spel. Die instellingen staan buiten de spelcode. Volgens de releaseopmerkingen botst `PassPlayer` sinds 2024r174 ook met `Ignore Raycast` en botsen de spelmenu's met geen van beide lagen meer. Een barrière op een van deze lagen hindert de menu's daardoor niet. De derdepersoonscamera gaat door `PassPlayer` heen en ook door lagen 2, 4 en 8 tot en met 14.

## Avatars [#avatars]

Bij het filteren van een avatar verplaatst het spel alle GameObjects op de lokale avatar naar `PlayerLocal` (8) en op avatars van andere spelers naar `PlayerNetwork` (10). Voor de vervangende avatar bij geblokkeerde avatars gelden dezelfde lagen. Het avatarvoorbeeld in de menu's staat op `Camera Only` (12), de enige laag die de voorbeeldcamera rendert.

## Props [#props]

Props mogen alleen op de lagen 0, 1, 2, 4, 5, 6, 7, 11 en 12 staan (masker `6391` in `ABI_RC.Core.Util.ContentFiltering.ComponentHandlers`). Bij het filteren van een propbundel verplaatst het spel ieder object op een andere laag naar `Default`. Dit gebeurt eenmaal op de prefab en geldt dus voor alle onderdelen van de prop.

`MirrorReflection` staat in de huidige spelbuild op deze lijst, hoewel oudere releaseopmerkingen die laag er niet bij vermeldden.

## Werelden [#worlds]

Werelden mogen alle lagen gebruiken behalve de vier interne lagen 9 (`PlayerClone`), 13, 14 en 15. `CVRLayers.IsInternalLayer` geeft alleen voor deze vier lagen `true` terug. Zodra een wereld laadt, zet het spel objecten op die lagen op `Default`. Dit geldt voor de scène, voor prefabs die de wereld later spawnt en voor de prototypes van bomen op een terrein. De spiegelcomponent zelf plaatst wereldspiegels op laag 14 (zie [CVR Mirror](/cck/components/cvr-mirror)).

Dezelfde regel geldt tijdens het spelen voor Lua. Als `GameObject.layer` op een interne laag wordt gezet, volgt `InternalLayerUsedException`. Lua kan alle andere lagen instellen, ook op props en avatars, omdat de controles voor die content alleen tijdens het laden plaatsvinden.

## Botsingsmatrix [#the-collision-matrix]

Het spel wijzigt alleen botsingsparen met minstens één contentlaag (16 tot en met 31). Botsingen tussen lagen 0 tot en met 15 volgen altijd de vaste physicsinstellingen van het spel.

Zonder aangepaste matrix botsen alle lagen met lagen 16 tot en met 31, behalve `UI` (5) en `UIInternal` (15). Als **Use Advanced Settings** en **Use Custom Collision Matrix** aanstaan in [CVR World](/cck/components/cvr-world), gebruikt het spel voor die paren de opgegeven `collisionMatrix`. De CCK neemt die met Capture Collision Matrix over uit de Physics-instellingen van het project. Stel de matrix eerst in bij Project Settings in Unity en leg deze vóór de upload vast.

| Rij in de matrix | Effect in het spel |
|------------|----------------|
| Elke laag tegenover 16 tot 31 | Het spel stelt `Physics.IgnoreLayerCollision` in aan de hand van de tabel. |
| `PlayerLocal` (8) tegenover 16 tot 31 | Bepaalt ook of de controller van de lokale speler en de derdepersoonscamera met die contentlaag botsen. |
| Paren binnen 0 tot 15 | Het spel behoudt de eigen instellingen. |

Het spel stelt de matrix in bij het laden van de wereld en herstelt de standaardmatrix zodra een wereld zonder geavanceerde instellingen laadt.

## Camera's en de laag Camera Only [#cameras-and-the-camera-only-layer]

Het spel negeert het cullingmasker van de referentiecamera van een wereld. De spelerscamera rendert alle lagen behalve 12 (`Camera Only`), 13 en 15. Zonder referentiecamera gebruikt de spelerscamera het standaardmasker, eveneens zonder die drie lagen. De postprocessing van de spelerscamera gebruikt altijd het volume van het spel op laag 13 en leest nooit volumes op laag 12.

De draagbare camera neemt het masker van de spelerscamera als basis, voegt laag 12 toe en verwijdert laag 15. De camera behoudt eigen schakelaars voor `UI` (5), `PlayerLocal` (8), `PlayerClone` (9) en `PlayerNetwork` (10), en leest postprocessingvolumes op laag 12. De padcamera voegt laag 12 ook toe en verwijdert lagen 5 en 15.

Objecten op `Camera Only`, zoals verborgen hulpobjecten, fotoachtergronden en postprocessingvolumes voor foto's, verschijnen dus alleen in de draagbare camera en de bijbehorende padmodus. Een spiegel toont deze objecten alleen als het reflectiemasker de laag bevat. In dat geval geeft de CCK een waarschuwing.

## Verwante onderwerpen [#related]

[Contentfilters](/cck/content-filtering) beschrijft hoe objecten bij het laden naar andere lagen gaan. [CVR Mirror](/cck/components/cvr-mirror) beschrijft de lagen voor spiegels.

## Bron [#source]

`ABI_RC.Core.CVRLayers`, `ABI_RC.Core.Util.ContentFiltering.ComponentHandlers`, `ABI.CCK.Components.CVRWorld`, `ABI_RC.Core.Player.PlayerSetup` en `ABI_RC.Systems.Camera.PortableCamera` in `Assembly-CSharp.dll`.
