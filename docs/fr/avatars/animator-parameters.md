---
title: "Paramètres d’Animator"
description: "Les 25 paramètres de base que ChilloutVR lit ou écrit dans l’Animator d’un avatar, leur transmission aux autres joueurs, le préfixe local # et l’accès depuis les scripts."
tags: [avatars, animator, parameters, runtime]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarDefinitions (Assembly-CSharp.dll)"
sourceHash: "627de9fda7c4"
---

Le jeu pilote les 25 paramètres d’Animator de votre avatar répertoriés dans `AvatarDefinitions.CoreParameter`. Déclarez un paramètre avec le nom et le type correspondants, et le jeu y écrit la valeur pour vous. Les scripts, OSC et le menu AAS ne peuvent pas les modifier. Chez les autres joueurs, ces valeurs proviennent de votre paquet de mouvement ou sont calculées localement. Les autres paramètres sont synchronisés par [Advanced Avatar Settings](/avatars/aas-bookkeeping/).

## Paramètres de base

Les 25 paramètres de base sont en lecture seule pour tout mécanisme d’écriture externe (voir [Écriture des paramètres](/avatars/parameter-setters/)). Le jeu les écrit lui-même via les propriétés typées d’`AvatarAnimatorManager`.

| Nom | Type | Transmission aux autres joueurs | Remarques |
| --- | --- | --- | --- |
| `MovementX` | `float` | paquet de mouvement | Entrée de déplacement latéral. Pour le joueur local, le jeu multiplie l’entrée par le multiplicateur de sprint et divise le résultat par le multiplicateur de sprint du monde. La marche reste sous `1.0` et le sprint atteint `1.0`. |
| `MovementY` | `float` | paquet de mouvement | Entrée de déplacement vers l’avant, avec le même calcul. |
| `Grounded` | `bool` | indicateur de mouvement | Vrai quand le joueur est au sol, nage, est assis ou a mis le jeu en pause. |
| `Crouching` | `bool` | indicateur de mouvement | Indique si le joueur est accroupi. |
| `Prone` | `bool` | indicateur de mouvement | Indique si le joueur est allongé. |
| `Flying` | `bool` | indicateur de mouvement | Vrai en vol ou quand les commandes en apesanteur sont actives. |
| `Sitting` | `bool` | indicateur de mouvement | Vrai quand le joueur occupe un siège. |
| `Swimming` | `bool` | indicateur de mouvement | Vrai tant que le contrôleur utilise l’animation de nage. |
| `GestureLeft` | `float` | paquet de mouvement | Geste de la main gauche, voir [Gestes des mains](/avatars/hand-gestures/). |
| `GestureRight` | `float` | paquet de mouvement | Geste de la main droite. |
| `GestureLeftIdx` | `int` | calcul local | Résultat de `Mathf.RoundToInt(GestureLeft)`, écrit à chaque écriture de `GestureLeft`. |
| `GestureRightIdx` | `int` | calcul local | Même calcul pour la main droite. |
| `Toggle` | `int` | paquet de mouvement (octet) | État de bascule sélectionné, de `0` à `7`. |
| `Emote` | `int` | paquet de mouvement (octet) | `0` ne joue aucune emote, les valeurs de `1` à `8` jouent les emotes d’`Emote1` à `Emote8`. Pour le joueur local, la valeur revient à `0` après 0,1 s. |
| `CancelEmote` | `bool` | indicateur de mouvement | Vrai lorsqu’une emote doit s’arrêter. Sur les copies distantes, le jeu le met aussi à vrai quand le joueur se déplace. |
| `AFK` | `bool` | indicateur de mouvement | Vrai si la détection d’absence en VR est activée et que le casque est retiré, ou quand le joueur active l’option AFK. |
| `IsLocal` | `bool` | calcul local | `true` sur l’avatar local, `false` sur toutes les copies distantes. |
| `IsFriend` | `bool` | calcul local | Indique si le joueur qui voit l’avatar est ami avec celui qui le porte. Toujours `false` sur l’avatar local. |
| `DistanceTo` | `float` | calcul local | Distance du joueur local à cet avatar, en mètres. `0` sur l’avatar local. |
| `VisemeIdx` | `int` | calcul local | Visème actuel, de `0` à `14`, calculé par la synchronisation labiale du client destinataire. |
| `VisemeLoudness` | `float` | calcul local | Intensité du visème. En mode de synchronisation labiale par visèmes, elle vaut `1 - peak` lorsque le visème vaut `0` (silence). Inversez-la si vous voulez une courbe qui monte quand le joueur parle. En mode à un seul blendshape ou avec un os de mâchoire, elle correspond au poids brut. |
| `VelocityX` | `float` | calcul local | Vitesse sur l’axe X dans le repère du monde. Sur l’avatar local, c’est la vitesse du contrôleur. Sur un avatar distant, c’est la vitesse de la racine reçue par le réseau. |
| `VelocityY` | `float` | calcul local | Vitesse sur l’axe Y (vertical) dans le repère du monde. |
| `VelocityZ` | `float` | calcul local | Vitesse sur l’axe Z dans le repère du monde. |
| `IsAnimatorEnabled` | `bool` | calcul local | Passe à `true` au chargement d’un avatar distant et à `false` quand le jeu le masque (hors champ, distance ou rang). Le jeu ne l’écrit jamais sur l’avatar local, donc donnez-lui la valeur par défaut `true`. |

:::note[Coming in public-nightly]
Depuis la version 27075534 (2026-12-02), le jeu conserve sa propre copie de chaque valeur de base et l’écrit dans l’Animator à l’initialisation de l’avatar, après le remplacement d’un clip (animation de siège ou de mort), quand l’Avatar humanoïde d’un avatar distant est remplacé et quand un avatar distant masqué redevient visible. À ces moments-là, le jeu écrase les valeurs par défaut du contrôleur pour les paramètres de base. Dans la copie, `IsAnimatorEnabled` vaut initialement `true` et `DistanceTo` vaut `-1`. Le jeu écrit donc désormais `IsAnimatorEnabled` à `true` à l’initialisation de l’avatar local, dont la valeur ne dépend plus de la valeur par défaut recommandée dans le tableau.
:::

:::note[Coming in public-nightly]
Depuis la version 27075534 (2026-12-02), le jeu suit `GestureLeftIdx` et `GestureRightIdx` même si le contrôleur ne les déclare pas. En Lua, `Player.Core` les renvoie donc toujours. Sur les avatars distants, la mise à jour à chaque image recalcule `CancelEmote` au lieu d’appliquer l’indicateur du joueur qui porte l’avatar. Elle le met à `true` uniquement si une emote est en cours et que le joueur utilise une commande de déplacement, sauf pendant une animation de mort en combat. Dans les autres cas, elle le met à `false`. Le jeu le force toujours à `true` quand un avatar distant masqué redevient visible et au début et à la fin d’une animation de mort, jusqu’à la mise à jour suivante.
:::

### Ce qui a changé

`Swimming`, `AFK` et `IsAnimatorEnabled` font désormais partie des paramètres de base. Dans les versions précédentes du jeu, `Swimming` et `AFK` étaient modifiables et restaient locaux. Ils sont maintenant en lecture seule et transmis aux autres joueurs par les indicateurs de mouvement. `IsAnimatorEnabled` est nouveau.

## Comment les valeurs de base parviennent aux autres joueurs

Votre paquet de mouvement contient `MovementX`, `MovementY`, `GestureLeft` et `GestureRight` sous forme de nombres flottants, `Emote` et `Toggle` sous forme d’octets, et `Grounded`, `Sitting`, `Crouching`, `Flying`, `Prone`, `CancelEmote`, `Swimming` et `AFK` sous forme de bits d’état. Chaque client distant écrit ces valeurs dans sa copie de votre avatar à chaque image.

Chaque client destinataire calcule les autres valeurs à partir de son propre état (`GestureLeftIdx`, `GestureRightIdx`, `IsLocal`, `IsFriend`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness`, `VelocityX/Y/Z` et `IsAnimatorEnabled`).

Pendant une animation de mort en combat, les clients distants font une exception et ignorent les valeurs de `Grounded` et `Emote` du paquet jusqu’à la fin de l’animation.

:::note[Coming in public-nightly]
Depuis la version 27075534 (2026-12-02), le bit `CancelEmote` est toujours transmis dans votre paquet de mouvement, mais les destinataires ne l’appliquent plus. Chacun calcule lui-même `CancelEmote` selon que votre emote est en cours et que vous vous déplacez. Il fait donc désormais partie des valeurs calculées localement.
:::

## Préfixe `#` pour les paramètres locaux

Un paramètre dont le nom commence par `#` reste local.

```csharp
public static bool IsLocalParameter(string name) => name.StartsWith("#");
```

Les paramètres locaux et ceux de type `Trigger` ne sont jamais synchronisés et n’utilisent aucune place dans le budget AAS. Donnez un nom commençant par `#` aux paramètres d’état du menu, aux options de débogage ou à toute autre valeur qui doit rester sur votre client.

## Synchronisation des autres paramètres par AAS

Advanced Avatar Settings synchronise les paramètres non locaux qui ne sont ni des déclencheurs ni des paramètres de base, et qui ne sont pas pilotés par une courbe d’animation. Pour cela, Advanced Avatar Settings doit être activé sur le `CVRAvatar` (`avatarUsesAdvancedSettings`) et le paramètre doit tenir dans le budget de 3200 bits. Voir [Synchronisation AAS](/avatars/aas-bookkeeping/).

## Accès depuis les scripts

Les scripts Lua peuvent lire une partie de ces paramètres via `Player.Core` (voir [PlayerAPI](/lua/api/player-api#core-parameters)). Il s’agit de `MovementX`, `MovementY`, `Grounded`, `Crouching`, `Prone`, `Flying`, `Sitting`, `Swimming`, `GestureLeft`, `GestureLeftIdx`, `GestureRight`, `GestureRightIdx`, `Toggle`, `Emote`, `CancelEmote`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness` et `AFK`.

`IsLocal`, `IsFriend`, `IsAnimatorEnabled` et `VelocityX/Y/Z` sont absents de `Player.Core`. Si l’avatar les déclare, lisez-les directement sur l’avatar avec `Avatar.GetParameterAsBool` ou `GetParameterAsFloat`.
