---
title: "Gestes des mains"
description: "Valeurs de GestureLeft et GestureRight, commandes qui déterminent le geste selon le type de manette VR et correspondance avec les blendshapes des avatars bloqués."
tags: [avatars, animator, gestures, input]
source: "ABI_RC.Systems.InputManagement.XR.CVRXRModule (Assembly-CSharp.dll)"
sourceHash: "da6f53ec3c80"
---

Le jeu encode le geste de chaque main dans `GestureLeft` et `GestureRight` sous forme d’un nombre flottant compris entre `-1` et `6`. La valeur `-1` représente la main ouverte et `0` la position neutre, tandis que l’intervalle de `0` à `1` traduit la fermeture progressive du poing. Les valeurs de `2` à `6` correspondent, dans l’ordre, au pouce levé, au pistolet, à l’index pointé, au signe de victoire et aux cornes du rock. Les boutons à actionner ou la flexion des doigts nécessaire pour produire chaque geste varient selon le type de manette.

## Valeurs des gestes [#gesture-values]

Les noms de ces gestes dans le CCK sont définis dans `ABI.CCK.Scripts.CVRCommon.GestureIndex`.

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

`GestureLeftIdx` et `GestureRightIdx` reprennent la valeur du geste de la main correspondante, arrondie à l’entier le plus proche (voir [Paramètres de l’Animator](/avatars/animator-parameters/)). Les scripts Lua y accèdent par `Player.Core` (voir [PlayerAPI](/lua/api/player-api#gesture-values)).

## Détection des gestes selon le périphérique [#per-device-behaviour]

Selon le type de périphérique, `CVRXRModule.Update_Gestures()` sélectionne l’un des trois modes de détection des gestes.

```csharp
case eXRControllerType.Index:
case eXRControllerType.XRHand:
    Update_Gestures_Index(Type == eXRControllerType.Index);
    break;
case eXRControllerType.Vive:
case eXRControllerType.MixedReality:
    Update_Gestures_Vive();
    break;
default:
    Update_Gestures_Default();
    break;
```

### Mode par défaut (manettes de type Touch) [#default-touch-style-controllers]

Le mode par défaut couvre les manettes qui ne relèvent ni du mode Index et suivi des mains, ni du mode Vive et Windows Mixed Reality. Le jeu détecte le contact du pouce dès que l’un des signaux `Primary2DAxisTouch`, `PrimaryTouch` ou `SecondaryTouch` est actif. Il vérifie aussi l’activation de la gâchette (`TriggerTouch` ou `Trigger > 0`) et de la commande de préhension (`GripTouch` ou `Grip > 0`).

| Contact du pouce | Gâchette | Préhension | Geste |
| --- | --- | --- | --- |
| non | non | non | `-1` main ouverte |
| oui | oui | oui | fermeture progressive du poing selon la valeur de préhension |
| non | oui | `> 0.5` | `2` pouce levé |
| non | non | `> 0.5` | `3` pistolet |
| oui | non | `> 0.5` | `4` index pointé |
| oui | non | non | `5` signe de victoire |
| oui | `> 0.5` | non | `6` cornes du rock |

Les combinaisons absentes du tableau donnent `0`. Pour obtenir une fermeture progressive du poing, les trois commandes doivent être actives. Le degré de fermeture suit alors l’axe de préhension, indépendamment de la valeur de la gâchette.

### Vive et Windows Mixed Reality [#vive-and-windows-mixed-reality]

Le jeu calcule un angle à partir de la position sur le pavé tactile (`Primary2DAxis`, ou la valeur de remplacement tant que la commande d’une emote reste enfoncée) et sélectionne le geste d’après le secteur occupé par le pouce. Dans la zone morte `VrViveGestureDeadZone`, la gâchette module la fermeture du poing. Si la préhension dépasse `0.5` sans clic sur le pavé tactile, le jeu renvoie `-1`.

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

Pour chacun des cinq doigts, `Update_Gestures_Index` compare la flexion normalisée à deux seuils. Une valeur inférieure à `VrIndexLowerBound` correspond à une flexion faible, tandis qu’une valeur supérieure ou égale à `VrIndexUpperBound` correspond à une flexion forte.

| Pouce | Index | Majeur | Annulaire | Auriculaire | Geste |
| --- | --- | --- | --- | --- | --- |
| faible | faible | faible | faible | faible | `-1` main ouverte |
| au moins un doigt à flexion forte | | | | | valeur de la gâchette (fermeture progressive du poing), sauf si une ligne ci-dessous correspond |
| faible | forte | forte | forte | forte | `2` pouce levé |
| faible | faible | forte | forte | forte | `3` pistolet |
| forte | faible | forte | forte | forte | `4` index pointé |
| forte | faible | faible | forte | forte | `5` signe de victoire |
| forte | forte | faible | forte | forte | `6` |
| forte | sous le seuil haut | au moins au seuil bas | forte | sous le seuil haut | `6` cornes du rock |

Le jeu enregistre le résultat dans `GestureRaw`. Avec les manettes Index, cette valeur détermine le geste si le suivi squelettique est actif ou si le jeu est configuré pour déduire les gestes du suivi des doigts. Avec le suivi des mains en XR, le geste est déterminé par `GestureRaw` si le suivi squelettique est activé et que la main n’interagit avec aucun bouton.

## Avatars bloqués [#blocked-avatars]

Lorsqu’un avatar est bloqué, `CVRBlockedAvatarController` affiche un maillage de main doté de sept blendshapes, qu’il anime à partir de `GestureLeft` et `GestureRight`. Le tableau donne l’indice du blendshape correspondant à chaque valeur de geste.

| Geste | Indice du blendshape |
| --- | --- |
| `-1` main ouverte | `0` |
| `4` index pointé | `1` |
| `3` pistolet | `2` |
| `5` signe de victoire | `3` |
| toute autre valeur non nulle (par exemple un poing fermé progressivement) | `4` |
| `2` pouce levé | `5` |
| `6` cornes du rock | `6` |
