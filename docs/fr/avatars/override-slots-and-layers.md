---
title: "Emplacements de remplacement et couches"
description: "Noms des clips que le jeu remplace pour les emotes, les bascules, les animations de siège et l’animation de mort en combat (Emote1 à Emote8, ToggleDefault à ToggleState7, LocSitting), libellés du menu rapide et quatre couches de l’Animator utilisées par le jeu."
tags: [avatars, animator, emotes, layers]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "b9ef3ab8401c"
---

Les emotes, les huit états de bascule, les animations de siège et l’animation de mort en combat reposent sur le remplacement de clips dans le contrôleur Animation Overrides du composant [CVR Avatar](/cck/components/cvr-avatar). Le jeu repère chaque emplacement grâce au nom d’un clip dans le contrôleur d’animation sur lequel repose le contrôleur de remplacement. Un emplacement fonctionne donc uniquement si le contrôleur de base contient un clip portant exactement ce nom. Le contrôleur `AvatarAnimator` fourni par défaut dans le CCK contient tous ces clips.

## Configuration du contrôleur par le jeu [#how-the-game-sets-up-your-controller]

Au chargement de l’avatar, le jeu affecte le contrôleur Animation Overrides du composant CVR Avatar à l’`Animator` racine de l’avatar. Lorsqu’un emplacement est laissé vide et que le jeu dispose d’un clip du même nom, celui-ci est utilisé. Si l’avatar ne possède aucun contrôleur de remplacement et que son `Animator` utilise un simple Animator Controller, le jeu substitue son contrôleur d’avatar par défaut et les couches personnalisées disparaissent.

Le jeu impose aussi quelques options de l’`Animator` racine, indépendamment des valeurs enregistrées.

| Option | Valeur |
|--------|-------|
| Apply Root Motion | Désactivée, de sorte que le mouvement racine des clips ne déplace jamais le joueur |
| Update Mode | Normal (le CCK refuse de compiler avec tout autre mode) |
| Keep Animator State On Disable | Activée, afin que les états et les paramètres soient conservés lorsque l’avatar est masqué |
| Culling Mode | Always Animate, sur l’avatar local et sur ses copies chez les autres joueurs |

Les animations ne peuvent ni déplacer ni faire pivoter le GameObject racine lui-même (celui qui porte CVR Avatar et l’`Animator`). Sur le client local, le jeu mémorise la position et la rotation locales de la racine avant l’exécution de l’`Animator` et les rétablit aussitôt après, y compris lors des mises à jour de l’`Animator` que le jeu force lui-même. Sur les clients des autres joueurs, la racine de l’avatar est replacée à chaque image à la position et à la rotation du joueur qui le porte. Un clip qui anime la position ou la rotation de la racine n’a donc aucun effet visible. Animez plutôt un objet enfant, comme l’armature. L’échelle de la racine n’est pas rétablie, de sorte que les anciennes animations de mise à l’échelle sont toujours détectées (voir [Échelle et masquage des avatars](/avatars/scaling-and-culling#legacy-scaling-animations)). Avant la version 2026.6.0, le jeu ne rétablissait pas la position ni la rotation de la racine.

## Emplacements des emotes [#emote-slots]

| Emplacement | Clip par défaut |
|------|--------------|
| `Emote1` | `Wave` |
| `Emote2` | `Bow` |
| `Emote3` | `Die`, emplacement également utilisé pour l’animation de mort en combat (voir ci-dessous) |
| `Emote4` | `Backflip` |
| `Emote5` | `Point` |
| `Emote6` | `Sad` |
| `Emote7` | `Salute` |
| `Emote8` | `Dance` |

La page des actions de l’avatar dans le menu rapide contient une catégorie Emotes avec huit boutons. Chaque bouton affiche le nom du clip affecté à l’emplacement correspondant, ou le nom par défaut indiqué ci-dessus si l’emplacement est vide. Le nom donné au clip est donc celui que voient les joueurs. Un bouton dont le nom correspond à l’un des noms par défaut conserve l’icône de cette emote. Tout autre nom reçoit l’icône d’emote personnalisée. L’appui sur un bouton fixe le paramètre de base `Emote` au numéro de l’emplacement pendant 0,1 s, et le contrôleur doit effectuer une transition en fonction de cette valeur (voir [Paramètres de l’Animator](/avatars/animator-parameters/)). Lorsque le joueur se déplace pendant une emote, le jeu active `CancelEmote`, ce qui permet au contrôleur par défaut de quitter l’emote. En mode bureau, les touches numériques de 1 à 8 jouent les huit mêmes emotes.

## Emplacements des bascules [#toggle-slots]

| Emplacement | Libellé de bouton par défaut | Valeur de `Toggle` |
|------|---------------------|----------------|
| `ToggleDefault` | Default | `0` |
| `ToggleState1` | State 1 | `1` |
| `ToggleState2` | State 2 | `2` |
| `ToggleState3` | State 3 | `3` |
| `ToggleState4` | State 4 | `4` |
| `ToggleState5` | State 5 | `5` |
| `ToggleState6` | State 6 | `6` |
| `ToggleState7` | State 7 | `7` |

Cette même page du menu rapide contient une catégorie Toggles avec huit boutons, dont les libellés reprennent les noms des clips de remplacement des bascules personnalisées et les noms par défaut pour les autres. Chaque bouton affecte sa valeur au paramètre de base `Toggle`, qui est transmis aux autres joueurs dans les données de mouvement. Les états de bascule sont indépendants d’Advanced Avatar Settings et ne consomment rien de son budget de synchronisation. En mode bureau, la combinaison de Ctrl avec une touche numérique de 1 à 8 sélectionne les états de bascule de `0` à `7`.

## Animations de siège : `LocSitting` [#seat-animations-locsitting]

Lorsque l’action Sit At Position d’un composant [CVR Interactable](/cck/components/cvr-interactable) d’un monde ou d’un prop dispose d’une animation Overwrite Sit Animation, le jeu affecte ce clip à l’emplacement `LocSitting` de l’avatar tant que le joueur reste assis à cet endroit. Il rétablit le clip `LocSitting` propre à l’avatar lorsque le joueur se relève. Cette opération s’effectue sur toutes les copies de l’avatar, y compris sur les autres clients, qui identifient le siège grâce à l’état de position assise du joueur et au siège auquel il est rattaché. Le clip du siège est également réappliqué si l’avatar se charge ou change pendant que le joueur reste assis. Avant la version 2026.4.0, seule la copie locale recevait l’animation du siège.

## Animation de mort en combat : `Emote3` [#combat-death-animation-emote3]

Dans un monde doté d’un composant [Combat System](/cck/components/combat-system), les autres joueurs voient une animation de mort sur l’avatar d’un joueur mis à terre. Leur client affecte le clip de mort propre au jeu à l’emplacement `Emote3` de cet avatar, joue l’emplacement 3, puis rétablit le clip `Emote3` de l’avatar après le délai Respawn Time du composant Combat System. Le clip est imposé par le jeu, indépendamment du monde et de l’avatar, et la copie locale de l’avatar ne le joue pas. Pendant sa lecture, les copies distantes ignorent les valeurs de `Grounded` et d’`Emote` présentes dans les données de mouvement du joueur.

## Couches utilisées par le jeu [#layers-the-game-uses]

| Nom de la couche | Utilisation par le jeu |
|------------|----------------------------|
| `Locomotion/Emotes` | Examine le clip en cours de lecture sur cette couche pour déterminer si une emote est en cours |
| `LeftHand` | Fixe le poids de la couche à `0` pendant une emote et à `1` lorsqu’elle se termine |
| `RightHand` | Même comportement que `LeftHand` |
| `Toggles` | Aucune utilisation particulière, le nom fait simplement partie du contrôleur par défaut |

Un clip sur la couche `Locomotion/Emotes` est considéré comme une emote si son nom contient `Emote` ou correspond exactement à l’un des huit noms d’emote, à savoir les noms des clips de remplacement et les noms par défaut (`Wave`, `Bow`, etc.) des emplacements laissés vides. Tout clip répondant à ces critères, y compris un clip personnalisé, désactive les deux couches des mains pendant sa lecture, afin que les gestes des mains n’interfèrent pas avec l’emote. Après la première emote, le jeu laisse le poids des deux couches à `1`, même si le contrôleur leur avait attribué initialement un poids différent.

Les copies distantes ne vérifient pas le clip. Le client du joueur qui porte l’avatar leur indique dans les données de mouvement qu’une emote est en cours. Les copies distantes règlent alors les couches des mains de la même manière, cessent de suivre la pose issue du suivi du joueur et jouent l’emote avec leur propre `Animator` jusqu’à la fin.

Pour placer un clip sur la couche `Locomotion/Emotes` sans désactiver les couches des mains, donnez-lui un nom qui ne contient pas `Emote` et ne correspond à aucun nom d’emote. Un simple changement de nom peut compromettre ce fonctionnement. Il est donc plus sûr de placer le clip sur une couche distincte.
