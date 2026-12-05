---
title: "Gestes des mains"
description: "Les valeurs que le jeu écrit dans GestureLeft et GestureRight, les commandes qui les produisent selon le type de manette VR et leur utilisation sur les avatars bloqués."
tags: [avatars, animator, gestures, input]
source: "ABI_RC.Systems.InputManagement.XR.CVRXRModule (Assembly-CSharp.dll)"
sourceHash: "da6f53ec3c80"
---

Le jeu écrit le geste de chaque main dans `GestureLeft` et `GestureRight` sous forme d’un nombre flottant de `-1` à `6`. La valeur `-1` correspond à la main ouverte et `0` à la position neutre. De `0` à `1`, la main se ferme progressivement. De `2` à `6`, les gestes sont le pouce levé, le pistolet, l’index pointé, le signe de victoire et les cornes du rock. Les boutons et la flexion des doigts qui produisent ces valeurs dépendent du type de manette.

## Valeurs des gestes

Le CCK répertorie ces gestes dans `ABI.CCK.Scripts.CVRCommon.GestureIndex`.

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

`GestureLeftIdx` et `GestureRightIdx` contiennent la même valeur arrondie à l’entier le plus proche (voir [Paramètres d’Animator](/avatars/animator-parameters/)). En Lua, vous pouvez les lire via `Player.Core` (voir [PlayerAPI](/lua/api/player-api#gesture-values)).

## Comportement selon le périphérique

`CVRXRModule.Update_Gestures()` choisit l’un des trois modes selon le type de manette.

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

### Mode par défaut (manettes de type Touch)

Le mode par défaut s’applique aux périphériques autres que les manettes Index, Vive et Windows Mixed Reality ou le suivi des mains. Il vérifie si le pouce touche une surface de la manette (au moins un de `Primary2DAxisTouch`, `PrimaryTouch` ou `SecondaryTouch`), si la gâchette est active (`TriggerTouch` ou `Trigger > 0`) et si la commande de préhension est active (`GripTouch` ou `Grip > 0`).

| Contact du pouce | Gâchette | Préhension | Geste |
| --- | --- | --- | --- |
| non | non | non | `-1` main ouverte |
| oui | oui | oui | fermeture progressive du poing selon la valeur de préhension |
| non | oui | `> 0.5` | `2` pouce levé |
| non | non | `> 0.5` | `3` pistolet |
| oui | non | `> 0.5` | `4` index pointé |
| oui | non | non | `5` signe de victoire |
| oui | `> 0.5` | non | `6` cornes du rock |

Toute autre combinaison donne `0`. La fermeture progressive du poing exige que les trois entrées soient actives et suit l’axe de préhension.

### Vive et Windows Mixed Reality

Le jeu lit la position sur le pavé tactile (`Primary2DAxis`, ou la valeur de remplacement liée à une emote tant que sa commande est maintenue) sous forme d’angle. Le geste dépend du secteur où se trouve votre pouce. Dans la zone morte `VrViveGestureDeadZone`, la gâchette règle la fermeture progressive du poing. Si vous serrez la commande de préhension au-delà de `0.5` sans cliquer sur le pavé tactile, la valeur est `-1`.

| Secteur du pavé tactile | Main gauche | Main droite |
| --- | --- | --- |
| `(252°, 324°]` | `2` | `5` |
| `(180°, 252°]` | `3` | `6` |
| `(324°, 360°]` et `[0°, 36°]` | `4` | `4` |
| `(36°, 108°]` | `5` | `2` |
| `(108°, 180°]` | `6` | `3` |
| dans la zone morte, sans clic | valeur de la gâchette | valeur de la gâchette |
| préhension `> 0.5`, sans clic | `-1` | `-1` |

### Index et suivi des mains en XR

`Update_Gestures_Index` compare la valeur normalisée de flexion de chacun des cinq doigts à deux seuils. La flexion est dite faible en dessous de `VrIndexLowerBound` et forte à partir de `VrIndexUpperBound`.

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

Le jeu stocke le résultat dans `GestureRaw`. Sur les manettes Index, le geste reprend cette valeur quand le suivi squelettique est activé ou quand le jeu déduit les gestes à partir du suivi des doigts. Avec le suivi des mains en XR, le geste reprend `GestureRaw` quand le suivi squelettique est activé et que la main n’interagit avec aucun bouton.

## Avatars bloqués

Quand un avatar est bloqué, `CVRBlockedAvatarController` affiche un maillage de main avec sept blendshapes et le pilote à partir de `GestureLeft` et `GestureRight`. Chaque valeur de geste est convertie en indice de blendshape selon le tableau suivant.

| Geste | Indice du blendshape |
| --- | --- |
| `-1` main ouverte | `0` |
| `4` index pointé | `1` |
| `3` pistolet | `2` |
| `5` signe de victoire | `3` |
| toute autre valeur non nulle (par exemple un poing fermé progressivement) | `4` |
| `2` pouce levé | `5` |
| `6` cornes du rock | `6` |
