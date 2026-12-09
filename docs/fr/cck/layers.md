---
title: "Couches"
description: "Couches Unity réservées par ChilloutVR, couches autorisées pour les props, traitement au chargement des mondes, matrice de collision et couche réservée aux caméras."
tags: [cck, layers, worlds, props, avatars, physics]
source: "ABI_RC.Core.CVRLayers (Assembly-CSharp.dll)"
sourceHash: "f09bd8328f57"
---

ChilloutVR attribue une fonction à la plupart des 32 couches de Unity et déplace les objets hors des couches que leur contenu ne peut pas utiliser. Ces règles s’appliquent aux collisions des mondes, aux barrières qui arrêtent uniquement les joueurs, aux props qui nécessitent une couche particulière et aux objets visibles seulement par la caméra portable.

## Tableau des couches [#the-layer-table]

Le CCK inscrit les noms des couches dans le gestionnaire de tags du projet. Il rétablit toujours ses propres noms pour les couches 6 à 15 et conserve les noms personnalisés des couches 16 à 31. Les constantes de `ABI_RC.Core.CVRLayers` diffèrent légèrement des noms du CCK pour les couches 13 à 15. Le tableau indique les deux.

| Indice | Nom dans un projet CCK | Constante du jeu | Fonction | Autorisée pour les props |
|-------|-----------------------|---------------|----------------|---------------|
| 0 | `Default` | `Default` | Géométrie ordinaire. Les objets des couches interdites sont déplacés ici. | Oui |
| 1 | `TransparentFX` | `TransparentFX` | Couche intégrée de Unity. | Oui |
| 2 | `Ignore Raycast` | `IgnoreRaycast` | Ignorée par les raycasts. Les déclencheurs [Gravity Zone](/cck/components/gravity-zone) utilisent cette couche. Les particules des avatars et des props n’entrent jamais en collision avec elle. | Oui |
| 3 | (vide) | `Layer3` | Aucune utilisation par le jeu. | Non |
| 4 | `Water` | `Water` | Couche des déclencheurs [Fluid Volume](/cck/components/fluid-volume). | Oui |
| 5 | `UI` | `UI` | Interface des mondes et des props. La caméra portable possède son propre réglage pour cette couche. | Oui |
| 6 | `PassPlayer` | `PassPlayer` | Arrête `Default` et laisse passer les joueurs. | Oui |
| 7 | `BlockPlayer` | `BlockPlayer` | Arrête les joueurs et laisse passer `Default`. | Oui |
| 8 | `PlayerLocal` | `PlayerLocal` | Avatar et collisions du joueur local. | Non |
| 9 | `PlayerClone` | `PlayerClone` | Réservée par le jeu. | Non |
| 10 | `PlayerNetwork` | `PlayerNetwork` | Avatars des autres joueurs. | Non |
| 11 | `MirrorReflection` | `MirrorReflection` | Incluse dans le préréglage de miroir **Reflect Players**. La caméra du joueur la rend aussi. | Oui |
| 12 | `Camera Only` | `CameraOnly` | Visible par la caméra portable, mais pas dans la vue du joueur (voir ci-dessous). | Oui |
| 13 | `CVRReserved1` | `CVRReserved2` | Volume de post-traitement propre au jeu. | Non |
| 14 | `CVRReserved2` | `CVRReserved3` | Miroirs du monde, pour éviter qu’ils se reflètent entre eux. | Non |
| 15 | `CVRReserved3` | `UIInternal` | Menus et autres interfaces internes du jeu. | Non |
| 16 à 31 | `CVRContent1` à `CVRContent16` | `CVRContent1` à `CVRContent16` | Libres pour les mondes et prises en charge par la matrice de collision personnalisée. | Non |

Le comportement de `PassPlayer` et de `BlockPlayer` vient des réglages physiques du jeu. Ces réglages étant absents du code du jeu, les notes de version indiquent que depuis 2024r174, `PassPlayer` entre aussi en collision avec `Ignore Raycast` et que les menus ignorent les deux couches. Une barrière sur ces couches ne gêne donc pas les menus. La caméra à la troisième personne traverse `PassPlayer` et les couches 2, 4 et 8 à 14.

## Avatars [#avatars]

Le jeu impose les couches des avatars. Lors du filtrage d’une copie, chaque GameObject passe à `PlayerLocal` (8) pour l’avatar local ou à `PlayerNetwork` (10) pour un avatar distant. L’avatar de remplacement des avatars bloqués utilise les mêmes couches. L’aperçu d’avatar dans les menus utilise `Camera Only` (12) et sa caméra rend uniquement cette couche.

## Props [#props]

Les props peuvent utiliser uniquement les couches 0, 1, 2, 4, 5, 6, 7, 11 et 12 (masque `6391` dans `ABI_RC.Core.Util.ContentFiltering.ComponentHandlers`). Lorsque le bundle d’un prop est filtré, tout objet d’une autre couche passe à `Default`. Ce traitement s’exécute une seule fois sur le prefab et couvre tout le contenu du prop.

La version actuelle du jeu autorise `MirrorReflection`, même si d’anciennes notes de version ne la mentionnaient pas.

## Mondes [#worlds]

Les mondes peuvent utiliser toutes les couches sauf les quatre couches internes du jeu, à savoir 9 (`PlayerClone`), 13, 14 et 15. `CVRLayers.IsInternalLayer` renvoie `true` pour ces quatre couches uniquement. Au chargement du monde, le jeu déplace vers `Default` les objets qui utilisent ces couches, dans la scène, dans les prefabs que le monde instancie par la suite et dans les prototypes d’arbres du terrain. Le composant miroir place lui-même les miroirs du monde sur la couche 14 (voir [CVR Mirror](/cck/components/cvr-mirror)).

Lua applique la même règle à l’exécution. Affecter une couche interne à `GameObject.layer` lève `InternalLayerUsedException`. Lua peut définir les autres couches, y compris sur les props et les avatars, car les vérifications propres à ces deux types n’interviennent qu’au chargement.

## Matrice de collision [#the-collision-matrix]

Le jeu modifie uniquement les collisions qui impliquent au moins une couche de contenu (16 à 31). Les collisions entre les couches 0 à 15 proviennent toujours des réglages physiques du jeu et ne peuvent pas être modifiées.

Sans matrice personnalisée, toutes les couches entrent en collision avec les couches 16 à 31, à l’exception de `UI` (5) et `UIInternal` (15). Si **Use Advanced Settings** et **Use Custom Collision Matrix** sont activés dans [CVR World](/cck/components/cvr-world), le jeu applique la `collisionMatrix` du monde à ces paires. Le CCK la remplit à partir des réglages Physics du projet avec Capture Collision Matrix. Configurez d’abord la matrice dans Project Settings de Unity, puis capturez-la avant l’envoi.

| Ligne de la matrice | Effet en jeu |
|------------|----------------|
| Toute couche avec les couches 16 à 31 | `Physics.IgnoreLayerCollision` est défini d’après la matrice. |
| `PlayerLocal` (8) avec les couches 16 à 31 | Détermine aussi les collisions du contrôleur du joueur local et de la caméra à la troisième personne avec cette couche de contenu. |
| Paires entre les couches 0 à 15 | Ignorées. Les réglages du jeu sont conservés. |

La matrice est appliquée au chargement du monde. Le jeu rétablit la matrice par défaut au chargement d’un monde sans réglages avancés.

## Caméras et couche Camera Only [#cameras-and-the-camera-only-layer]

Si le monde possède une caméra de référence, le jeu ignore son masque de rendu. La caméra du joueur affiche toutes les couches sauf 12 (`Camera Only`), 13 et 15. En l’absence de caméra de référence, le masque par défaut exclut également ces trois couches. Le post-traitement de la caméra du joueur inclut toujours le volume du jeu sur la couche 13 et ignore les volumes de la couche 12.

La caméra portable reprend le masque de la caméra du joueur, ajoute la couche 12 et retire la couche 15. Elle conserve ses propres réglages pour `UI` (5), `PlayerLocal` (8), `PlayerClone` (9) et `PlayerNetwork` (10), et lit les volumes de post-traitement de la couche 12. La caméra de trajectoire ajoute aussi la couche 12 et retire les couches 5 et 15.

La couche `Camera Only` est donc visible dans la caméra portable et dans son mode de trajectoire. Elle peut servir aux objets auxiliaires masqués, aux décors de photo ou aux volumes de post-traitement réservés aux images. Les miroirs ne la reflètent que si leur masque de réflexion l’inclut. Le CCK signale cette configuration.

## Pages associées [#related]

La page [Filtrage du contenu](/cck/content-filtering) décrit les passes de chargement qui déplacent les objets entre les couches. [CVR Mirror](/cck/components/cvr-mirror) décrit le traitement des couches des miroirs.

## Source [#source]

`ABI_RC.Core.CVRLayers`, `ABI_RC.Core.Util.ContentFiltering.ComponentHandlers`, `ABI.CCK.Components.CVRWorld`, `ABI_RC.Core.Player.PlayerSetup` et `ABI_RC.Systems.Camera.PortableCamera` dans `Assembly-CSharp.dll`.
