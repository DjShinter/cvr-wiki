---
title: "Calques"
description: "Calques Unity réservés par ChilloutVR, calques autorisés pour les props, traitement des calques réservés au chargement d’un monde, matrice de collision et calque réservé à la caméra."
tags: [cck, layers, worlds, props, avatars, physics]
source: "ABI_RC.Core.CVRLayers (Assembly-CSharp.dll)"
sourceHash: "085a62459203"
---

ChilloutVR attribue une fonction précise à la plupart des 32 calques de Unity et déplace les objets qui se trouvent sur un calque interdit pour leur type de contenu. Ces règles interviennent notamment dans la configuration des collisions d’un monde, des barrières qui arrêtent seulement les joueurs, des props qui doivent rester sur un calque particulier et des objets que seule la caméra portable doit afficher.

## Tableau des calques [#the-layer-table]

Le CCK inscrit les noms des calques dans le gestionnaire de tags du projet. Il rétablit systématiquement ses propres noms pour les calques 6 à 15 et conserve les noms personnalisés des calques 16 à 31. Les scripts accèdent aux indices des calques via `CVRLayers` (`CVR.CVRLayers` en Lua, `CVRLayers` dans l’espace de noms `CVR` en WASM). Les noms des calques 13 à 15 y diffèrent de ceux du CCK, d’où la présence des deux noms dans le tableau.

| Indice | Nom dans un projet CCK | Nom dans `CVRLayers` pour les scripts | Fonction | Autorisé pour les props |
|-------|-----------------------|---------------|----------------|---------------|
| 0 | `Default` | `Default` | Géométrie ordinaire. Les objets situés sur des calques interdits sont déplacés sur celui-ci. | Oui |
| 1 | `TransparentFX` | `TransparentFX` | Calque intégré à Unity. | Oui |
| 2 | `Ignore Raycast` | `IgnoreRaycast` | Ignoré par les lancers de rayon. Les déclencheurs [Gravity Zone](/cck/components/gravity-zone) utilisent ce calque. Les particules des avatars et des props n’entrent jamais en collision avec lui. | Oui |
| 3 | (vide) | `Layer3` | Inutilisé par le jeu. | Non |
| 4 | `Water` | `Water` | Calque des déclencheurs [Fluid Volume](/cck/components/fluid-volume). | Oui |
| 5 | `UI` | `UI` | Interfaces des mondes et des props. La caméra portable dispose d’un réglage d’affichage propre à ce calque. | Oui |
| 6 | `PassPlayer` | `PassPlayer` | Arrête les objets de `Default` et laisse passer les joueurs. | Oui |
| 7 | `BlockPlayer` | `BlockPlayer` | Arrête les joueurs et laisse passer les objets de `Default`. | Oui |
| 8 | `PlayerLocal` | `PlayerLocal` | Avatar et collisions du joueur local. | Non |
| 9 | `PlayerClone` | `PlayerClone` | Réservé par le jeu. | Non |
| 10 | `PlayerNetwork` | `PlayerNetwork` | Avatars des autres joueurs. | Non |
| 11 | `MirrorReflection` | `MirrorReflection` | Inclus dans le préréglage Reflect Players des miroirs. La caméra du joueur affiche aussi ce calque. | Oui |
| 12 | `Camera Only` | `CameraOnly` | Visible dans la caméra portable uniquement, hors de la vue du joueur (voir ci-dessous). | Oui |
| 13 | `CVRReserved1` | `CVRReserved2` | Volume de post-traitement du jeu. | Non |
| 14 | `CVRReserved2` | `CVRReserved3` | Miroirs du monde, pour éviter qu’ils se reflètent entre eux. | Non |
| 15 | `CVRReserved3` | `UIInternal` | Menus et autres interfaces internes du jeu. | Non |
| 16 à 31 | `CVRContent1` à `CVRContent16` | `CVRContent1` à `CVRContent16` | Libres d’utilisation dans les mondes et pris en charge par la matrice de collision personnalisée. | Non |

Le comportement de `PassPlayer` et de `BlockPlayer` est déterminé par les paramètres physiques du jeu, indépendamment des composants. La caméra à la troisième personne traverse `PassPlayer` ainsi que les calques 2, 4 et 8 à 14.

## Avatars [#avatars]

Les calques sont imposés pour tous les avatars. Lors du filtrage d’une copie d’avatar, chaque GameObject passe à `PlayerLocal` (8) pour l’avatar local ou à `PlayerNetwork` (10) pour un avatar distant. Un [Lookalike](/avatars/lookalikes) ou la silhouette de secours affichée à la place d’un avatar utilise les mêmes calques. Le modèle porté par le joueur local utilise `PlayerLocal` (8) pendant le chargement de son avatar ou la prévisualisation de son Lookalike, tandis que les modèles des autres joueurs utilisent `PlayerNetwork` (10). L’aperçu d’avatar dans les menus est placé sur `Camera Only` (12) et sa caméra affiche uniquement ce calque. L’aperçu du Lookalike dans les détails de l’avatar fonctionne de la même manière.

## Props [#props]

Les props peuvent utiliser uniquement les calques 0, 1, 2, 4, 5, 6, 7, 11 et 12. Au chargement d’un prop, tous ses objets situés sur un autre calque passent à `Default`. Ce traitement a lieu une seule fois, sur le prop tel qu’il a été créé. Un calque défini ultérieurement par un script ne fait donc pas l’objet d’une nouvelle vérification.

Le calque `MirrorReflection` figure bien parmi les calques autorisés dans la version actuelle du jeu, même si des notes de version antérieures ne le mentionnaient pas.

## Mondes [#worlds]

Les mondes peuvent utiliser tous les calques sauf les quatre que le jeu considère comme internes (9, `PlayerClone`, puis 13, 14 et 15). Dans les scripts, `CVRLayers.IsInternalLayer(layer)` renvoie `true` pour ces quatre calques uniquement. Au chargement du monde, les objets qui se trouvent sur l’un d’eux passent à `Default`, qu’ils se trouvent dans la scène, dans les prefabs que le monde fera apparaître plus tard ou dans les prototypes d’arbres du terrain. Le composant de miroir place lui-même les miroirs du monde sur le calque 14 (voir [CVR Mirror](/cck/components/cvr-mirror)).

Lua applique la même règle en jeu. L’affectation d’un calque interne à `GameObject.layer` lève une exception `InternalLayerUsedException`. Un script Lua peut affecter n’importe quel autre calque, y compris aux objets des props et des avatars, car les vérifications propres à ces types de contenu ont lieu uniquement au chargement. L’accesseur en écriture de `GameObject.layer` en WASM ne comporte pas cette vérification. Dans les scripts de monde et de prop, il fonctionne sur les objets du contenu auquel appartient le script et accepte n’importe quel calque. Vérifiez donc le calque avec `CVRLayers.IsInternalLayer` avant de l’affecter. Dans un script d’avatar, cet accesseur lève une exception, comme tout appel soumis à un contrôle d’accès (voir [Autorisations](/wasm/permissions#avatar-scripts)).

## Matrice de collision [#the-collision-matrix]

Le jeu modifie uniquement les collisions qui impliquent au moins un calque de contenu (16 à 31). Les collisions entre les calques 0 à 15 sont toujours régies par les paramètres physiques du jeu et ne sont pas modifiables.

En l’absence de matrice personnalisée, tous les calques entrent en collision avec les calques 16 à 31, à l’exception de `UI` (5) et de `UIInternal` (15). Lorsque les options Use Advanced Settings et Use Custom Collision Matrix sont activées dans le composant [CVR World](/cck/components/cvr-world), le jeu applique la `collisionMatrix` du monde à ces paires de calques. Le CCK la remplit à partir des paramètres Physics du projet à l’aide de Capture Collision Matrix. Configurez donc d’abord la matrice dans les Project Settings de Unity, puis capturez-la avant l’envoi.

| Ligne de la matrice | Effet en jeu |
|------------|----------------|
| Tout calque avec les calques 16 à 31 | Les collisions sont activées ou désactivées selon la matrice configurée. |
| `PlayerLocal` (8) avec les calques 16 à 31 | Détermine également si le contrôleur du joueur local et la caméra à la troisième personne entrent en collision avec le calque de contenu. |
| Paires entre les calques 0 à 15 | Ignorées. Les paramètres du jeu sont conservés. |

La matrice est appliquée au chargement du monde. Au chargement d’un monde sans paramètres avancés, le jeu rétablit la matrice par défaut.

## Caméras et calque Camera Only [#cameras-and-the-camera-only-layer]

Lorsque le monde possède une caméra de référence, le jeu ignore son masque de calques. La caméra du joueur affiche tous les calques à l’exception des calques 12 (`Camera Only`), 13 et 15. Sans caméra de référence, le jeu utilise le masque par défaut, qui exclut lui aussi ces trois calques. Le post-traitement de la caméra du joueur tient toujours compte du volume du jeu sur le calque 13 et ignore les volumes situés sur le calque 12.

La caméra portable reprend le masque de la caméra du joueur, y ajoute le calque 12 et en retire le calque 15. Elle dispose de ses propres commandes d’affichage pour `UI` (5), `PlayerLocal` (8), `PlayerClone` (9) et `PlayerNetwork` (10), et tient compte des volumes de post-traitement du calque 12. La caméra en mode trajectoire ajoute également le calque 12 et retire les calques 5 et 15.

Les éléments de `Camera Only` sont donc visibles uniquement dans la caméra portable et son mode trajectoire, par exemple des objets auxiliaires masqués, un décor pour les photos ou un volume de post-traitement réservé aux prises de vue. Les miroirs ne les reflètent que si leur masque de réflexion inclut ce calque. Le CCK émet un avertissement lorsqu’un miroir l’inclut.

## Pages associées [#related]

La page [Filtrage du contenu](/cck/content-filtering) décrit les étapes du chargement qui entraînent le changement de calque des objets. La page [CVR Mirror](/cck/components/cvr-mirror) explique le traitement des calques des miroirs.
