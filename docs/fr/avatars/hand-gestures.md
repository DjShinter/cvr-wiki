---
title: "Gestes des mains"
description: "Valeurs de GestureLeft et GestureRight dans ChilloutVR selon les manettes VR, les commandes en mode bureau ou la manette de jeu, et mains des Lookalikes."
tags: [avatars, animator, gestures, input]
source: "ABI_RC.Systems.InputManagement.XR.CVRXRModule (Assembly-CSharp.dll)"
sourceHash: "51173e6f70c1"
---

Le jeu écrit le geste de chaque main dans `GestureLeft` et `GestureRight` sous forme de nombre flottant compris entre `-1` et `6`. La valeur `-1` correspond à la main ouverte, `0` à la position neutre, l’intervalle de `0` à `1` à la fermeture progressive du poing, et les valeurs de `2` à `6` au pouce levé, au pistolet, à l’index pointé, au signe de victoire et aux cornes du rock. Les boutons et la flexion des doigts qui produisent chaque valeur dépendent du type de manette.

## Valeurs des gestes [#gesture-values]

Le CCK utilise les valeurs et les noms de gestes suivants.

| Valeur | Geste |
| --- | --- |
| `-1` | Main ouverte |
| `0` | Neutre |
| `0` à `1` | Fermeture progressive du poing (`1` pour un poing complètement fermé) |
| `2` | Pouce levé |
| `3` | Pistolet |
| `4` | Index pointé |
| `5` | Signe de victoire (ou de paix) |
| `6` | Cornes du rock |

`GestureLeftIdx` et `GestureRightIdx` contiennent les mêmes valeurs, arrondies à l’entier le plus proche (voir [Paramètres de l’Animator](/avatars/animator-parameters/)). Lua permet de les lire via `Player.Core` (voir [PlayerAPI](/lua/api/player-api#gesture-values)).

## Détection des gestes selon le périphérique [#per-device-behaviour]

En VR, le jeu choisit l’un des trois modes de détection selon le type de manette utilisé par chaque main. Les manettes Valve Index et le suivi des mains en XR se basent sur la flexion des doigts, les manettes Vive et Windows Mixed Reality sur le pavé tactile, et toutes les autres manettes (de type Touch, par exemple) utilisent le mode par défaut.

### Mode par défaut (manettes de type Touch) [#default-touch-style-controllers]

Le mode par défaut s’applique aux manettes qui ne relèvent ni des modes Index et suivi des mains, ni des modes Vive et Mixed Reality. Le jeu vérifie si le pouce touche le stick analogique ou l’un des deux boutons de façade, si la gâchette est touchée ou même légèrement enfoncée et si la commande de préhension est touchée ou même légèrement serrée.

| Contact du pouce | Gâchette | Préhension | Geste |
| --- | --- | --- | --- |
| non | non | non | `-1` main ouverte |
| oui | oui | oui | fermeture progressive du poing selon la valeur de préhension |
| non | oui | `> 0.5` | `2` pouce levé |
| non | non | `> 0.5` | `3` pistolet |
| oui | non | `> 0.5` | `4` index pointé |
| oui | non | non | `5` signe de victoire |
| oui | `> 0.5` | non | `6` cornes du rock |

Toute autre combinaison donne `0`. La fermeture progressive du poing nécessite que les trois commandes soient actives, et sa valeur suit l’axe de préhension, indépendamment de celle de la gâchette.

### Vive et Windows Mixed Reality [#vive-and-windows-mixed-reality]

Le jeu interprète la position sur le pavé tactile (`Primary2DAxis`) comme un angle et détermine le geste selon le secteur où se trouve le pouce. Dans la zone morte au centre du pavé (30 % de son rayon), la gâchette détermine la fermeture progressive du poing. Serrer la commande de préhension au-delà de `0.5` sans cliquer sur le pavé donne `-1`.

| Secteur du pavé tactile | Main gauche | Main droite |
| --- | --- | --- |
| `(252°, 324°]` | `2` | `5` |
| `(180°, 252°]` | `3` | `6` |
| `(324°, 360°]` et `[0°, 36°]` | `4` | `4` |
| `(36°, 108°]` | `5` | `2` |
| `(108°, 180°]` | `6` | `3` |
| dans la zone morte, sans clic | valeur de la gâchette | valeur de la gâchette |
| préhension `> 0.5`, sans clic | `-1` | `-1` |

### Index et suivi des mains en XR [#index-and-xr-hand-tracking]

Le jeu compare la flexion des cinq doigts (de `0` pour un doigt tendu à `1` pour un doigt entièrement replié) aux seuils `0.5` et `0.75`.

| Flexion des doigts | Geste |
| --- | --- |
| Les cinq doigts en dessous de `0.5` | `-1` main ouverte |
| Pouce en dessous de `0.5`, les quatre autres à `0.75` ou plus | `2` pouce levé |
| Pouce et index en dessous de `0.5`, les trois autres à `0.75` ou plus | `3` pistolet |
| Index en dessous de `0.5`, les quatre autres à `0.75` ou plus | `4` index pointé |
| Index et majeur en dessous de `0.5`, pouce, annulaire et auriculaire à `0.75` ou plus | `5` signe de victoire |
| Majeur en dessous de `0.5`, les quatre autres à `0.75` ou plus | `6` |
| Index et auriculaire en dessous de `0.75`, majeur à `0.5` ou plus, pouce et annulaire à `0.75` ou plus | `6` cornes du rock |
| Toute autre position avec au moins un doigt à `0.75` ou plus | valeur de la gâchette (fermeture progressive du poing) |
| Toute autre position | la valeur précédente est conservée |

Avec les manettes Index, le geste suit ce tableau lorsque Finger Gesture Recognition (Settings > Controls > VR Finger Tracking, activé par défaut) ou la détection des gestes à partir du suivi squelettique est active. Cette dernière est désactivée au départ sur les manettes Index. Pour changer de mode, appuyez sur le bouton principal de la manette gauche (si le mode à une main est désactivé), ou utilisez la commande `ControllerToggleGestures` dans SteamVR. L’activation de ce mode désactive aussi le suivi individuel des doigts. L’affichage tête haute indique chaque changement, sauf si l’option Skeletal Input Change est désactivée dans Settings > User Interface > HUD Notifications. Lorsque les deux modes de détection sont désactivés, le geste conserve sa dernière valeur.

Avec le suivi des mains en XR, le geste suit le tableau lorsque la détection des gestes à partir du suivi squelettique et l’option Enable Hand Gestures (Settings > Experimental > OpenXR Hand Tracking, activée par défaut) sont toutes deux actives. Dans ce cas, la détection squelettique est activée au départ. Pour changer de mode, effectuez un pincement avec l’auriculaire de la main droite en orientant la paume vers le casque. Le geste conserve également sa dernière valeur tant que la paume de la main concernée est tournée vers le casque ou qu’un pincement amorcé dans cette position est maintenu, car le jeu interprète ces pincements comme des pressions sur des boutons.

Dans SteamVR, la commande `ControllerLockGestures` peut aussi être affectée à un bouton. Elle fige le geste des deux mains jusqu’à la pression suivante.

### Mode bureau et manette de jeu [#desktop-and-gamepad]

Avec les raccourcis par défaut, maintenez la touche Maj gauche pour la main gauche ou Maj droite pour la main droite, puis appuyez sur une touche de 1 à 8. La valeur du geste correspond au chiffre saisi moins deux. La touche 1 donne la main ouverte (`-1`), 2 la position neutre (`0`), 3 le poing complètement fermé (`1`), 4 le pouce levé, 5 le pistolet, 6 l’index pointé, 7 le signe de victoire et 8 les cornes du rock. Le geste reste actif jusqu’à ce qu’un autre soit sélectionné. Maj et 2 ramènent donc la main concernée en position neutre. Sur une manette de jeu, maintenez le bouton de tranche gauche ou droit et appuyez dans une direction de la croix directionnelle. Les huit directions, dans le sens horaire à partir du haut, correspondent aux chiffres de 1 à 8. C’est la façon la plus rapide de tester des animations de gestes sans casque.

## Avatars masqués pour les autres joueurs [#when-a-viewer-doesnt-see-your-avatar]

Lorsqu’un joueur ne voit pas l’avatar d’un autre (avatar bloqué, filtré, en cours de chargement ou masqué à distance), il voit à sa place son [Lookalike](/avatars/lookalikes) ou la silhouette de secours. Aucun des deux ne lit `GestureLeft` ou `GestureRight`. Tous deux reproduisent la pose des doigts de l’avatar à partir de la cinématique inverse (IK) synchronisée sur le réseau. Les mouvements produits par les animations de gestes ou le suivi des doigts de l’avatar y sont donc visibles, à condition que le client du joueur qui regarde reçoive les données des doigts. L’avatar doit pour cela se trouver dans son champ de vision et être assez proche. Lorsqu’un joueur est masqué en raison de sa distance ou de son rang et représenté par un Lookalike, le client qui l’affiche demande uniquement les données du corps, et les doigts cessent de suivre les mouvements de l’avatar.
