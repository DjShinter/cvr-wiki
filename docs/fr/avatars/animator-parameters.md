---
title: "Paramètres de l’Animator"
description: "Paramètres que ChilloutVR lit ou écrit dans l’Animator d’un avatar, dont les 25 paramètres de base, leur transmission aux autres joueurs, le préfixe # et l’accès depuis les scripts."
tags: [avatars, animator, parameters, runtime]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarDefinitions (Assembly-CSharp.dll)"
sourceHash: "627de9fda7c4"
---

`AvatarDefinitions.CoreParameter` répertorie les 25 paramètres de l’Animator que le jeu pilote sur un avatar. Dès qu’un paramètre est déclaré avec le nom et le type attendus, le jeu se charge d’y écrire la valeur. Les scripts, OSC et le menu AAS ne peuvent pas modifier ces paramètres. Sur les clients des autres joueurs, les valeurs proviennent du paquet de mouvement du joueur qui porte l’avatar ou sont calculées localement. La synchronisation des autres paramètres passe par [Advanced Avatar Settings](/avatars/aas-bookkeeping/).

## Paramètres de base [#core-parameters]

Les 25 paramètres de base restent en lecture seule pour tous les [mécanismes d’écriture externes](/avatars/parameter-setters/). Le jeu les renseigne au moyen des propriétés typées d’`AvatarAnimatorManager`.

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

:::note[À venir dans public-nightly]
Depuis le build 27075534 (2026-12-02), le jeu conserve une copie de la valeur de chaque paramètre de base. Il réécrit ces valeurs dans l’Animator à l’initialisation de l’avatar, après un remplacement de clip (animation de siège ou de mort), lors du remplacement de l’Avatar humanoïde d’un avatar distant et lorsqu’un avatar distant masqué redevient visible. À chacune de ces occasions, les valeurs conservées remplacent les valeurs par défaut des paramètres de base du contrôleur. Dans cette copie, `IsAnimatorEnabled` vaut initialement `true` et `DistanceTo` vaut `-1`. Le jeu initialise donc désormais `IsAnimatorEnabled` à `true` sur l’avatar local sans dépendre du réglage par défaut recommandé dans le tableau.
:::

:::note[À venir dans public-nightly]
Depuis le build 27075534 (2026-12-02), le jeu tient à jour `GestureLeftIdx` et `GestureRightIdx` même lorsque le contrôleur ne les déclare pas, de sorte que `Player.Core` les renvoie toujours en Lua. Sur un avatar distant, le jeu recalcule `CancelEmote` à chaque image, indépendamment de l’indicateur transmis par le joueur qui porte l’avatar. Hors animation de mort en combat, la valeur passe à `true` seulement si une emote est en cours et si le joueur actionne une commande de déplacement. Dans tous les autres cas, elle vaut `false`. Le jeu force toutefois la valeur à `true` lorsqu’un avatar distant masqué redevient visible, ainsi qu’au début et à la fin d’une animation de mort, jusqu’à la mise à jour suivante.
:::

### Évolution des paramètres de base [#what-changed]

`Swimming`, `AFK` et `IsAnimatorEnabled` font désormais partie des paramètres de base. Auparavant modifiables et limités au client local, `Swimming` et `AFK` sont à présent en lecture seule et parviennent aux autres joueurs par les indicateurs de mouvement. `IsAnimatorEnabled` est un nouveau paramètre.

## Transmission des paramètres de base aux autres joueurs [#how-core-values-reach-other-players]

Dans le paquet de mouvement du joueur qui porte l’avatar, `MovementX`, `MovementY`, `GestureLeft` et `GestureRight` sont transmis sous forme de nombres flottants, `Emote` et `Toggle` sous forme d’octets, et `Grounded`, `Sitting`, `Crouching`, `Flying`, `Prone`, `CancelEmote`, `Swimming` et `AFK` sous forme d’indicateurs codés sur un bit. À chaque image, les clients distants écrivent ces valeurs dans leur copie de l’avatar.

Les autres valeurs sont calculées par chaque client destinataire à partir de son propre état (`GestureLeftIdx`, `GestureRightIdx`, `IsLocal`, `IsFriend`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness`, `VelocityX/Y/Z` et `IsAnimatorEnabled`).

Si une animation de mort en combat est en cours, les clients distants cessent d’appliquer les valeurs de `Grounded` et `Emote` reçues dans le paquet de mouvement jusqu’à la fin de l’animation.

:::note[À venir dans public-nightly]
Depuis le build 27075534 (2026-12-02), le paquet de mouvement contient toujours le bit `CancelEmote`. Chaque client destinataire l’ignore et calcule lui-même `CancelEmote` selon qu’une emote est en cours sur l’avatar et que le joueur se déplace. Ce paramètre rejoint donc les valeurs calculées localement.
:::

## Préfixe `#` des paramètres locaux [#local-only--prefix]

Un nom qui commence par `#` réserve le paramètre au client local.

```csharp
public static bool IsLocalParameter(string name) => name.StartsWith("#");
```

Les paramètres locaux et les paramètres de type `Trigger` restent propres à chaque client et ne consomment aucun bit du budget AAS. Utilisez le préfixe `#` pour l’état d’un menu, les bascules de débogage ou toute autre valeur à conserver sur le client local.

## Synchronisation des autres paramètres par AAS [#everything-else-aas-sync]

La synchronisation par Advanced Avatar Settings suppose que la fonctionnalité soit activée sur le composant `CVRAvatar` (`avatarUsesAdvancedSettings`) et que le paramètre tienne dans le budget de 3 200 bits. Sont exclus les paramètres locaux, les déclencheurs, les paramètres de base et ceux que pilote une courbe d’animation. La page [Synchronisation AAS](/avatars/aas-bookkeeping/) détaille ces critères.

## Accès depuis les scripts [#scripting-view]

En Lua, `Player.Core` (voir [PlayerAPI](/lua/api/player-api#core-parameters)) donne accès en lecture aux paramètres de base `MovementX`, `MovementY`, `Grounded`, `Crouching`, `Prone`, `Flying`, `Sitting`, `Swimming`, `GestureLeft`, `GestureLeftIdx`, `GestureRight`, `GestureRightIdx`, `Toggle`, `Emote`, `CancelEmote`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness` et `AFK`.

`IsLocal`, `IsFriend`, `IsAnimatorEnabled` et `VelocityX/Y/Z` ne figurent pas dans `Player.Core`. Si l’avatar les déclare, lisez leurs valeurs directement sur l’avatar avec `Avatar.GetParameterAsBool` ou `GetParameterAsFloat`.
