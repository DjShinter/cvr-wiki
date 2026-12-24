---
title: "Emplacements de remplacement et couches"
description: "Noms des emplacements de remplacement de clips (Emote1 à Emote8, ToggleDefault à ToggleState7 et LocSitting), constantes des noms de couches et désactivation des couches des mains pendant les emotes héritées."
tags: [avatars, animator, emotes, layers]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "70408c688bcd"
---

Pour jouer une emote ou une animation de siège ou de mort, ou encore pour changer d’état de bascule, le jeu recherche dans l’`AnimatorOverrideController` de l’avatar le nom de l’emplacement de remplacement correspondant. Il se réfère aussi par leur nom à quatre couches de l’Animator. Lorsqu’une emote héritée est en cours, le jeu fixe le poids des couches `LeftHand` et `RightHand` à `0` pour que les gestes des mains n’interfèrent pas avec l’animation.

## Emplacements des emotes [#emote-slots]

| Nom de l’emplacement | Nom du clip par défaut | Rôle |
|-----------|-------------------|------|
| `Emote1` | `Wave` | Emote 1 par défaut |
| `Emote2` | `Bow` | Emote 2 par défaut |
| `Emote3` | `Die` | Emote 3 par défaut, sert aussi temporairement à remplacer l’animation de mort (voir ci-dessous) |
| `Emote4` | `Backflip` | Emote 4 par défaut |
| `Emote5` | `Point` | Emote 5 par défaut |
| `Emote6` | `Sad` | Emote 6 par défaut |
| `Emote7` | `Salute` | Emote 7 par défaut |
| `Emote8` | `Dance` | Emote 8 par défaut |

Le jeu expose les deux colonnes de noms sous forme de tableaux. `AvatarAnimatorManager.DefaultEmoteSlotNames` contient les noms d’emplacement recherchés par `AnimatorOverrideController`, tandis que `AvatarAnimatorManager.DefaultEmoteNames` contient les noms des clips par défaut.

À l’initialisation de l’avatar, `FindLegacyEmotesAndToggles()` parcourt `_originalOverrides` et relève dans `_legacyOverrideEmoteNames` le nom du clip de remplacement de chaque emplacement personnalisé. Le menu reprend ensuite ces noms comme libellés des emotes (`AvatarAnimatorManager.GetLegacyEmoteNames()`), de sorte que le nom donné au clip est celui que voient les joueurs.

## Emplacements des bascules [#toggle-slots]

| Nom de l’emplacement | Indice dans la liste des bascules |
|-----------|----------------------|
| `ToggleDefault` | `0` (Default) |
| `ToggleState1` | `1` |
| `ToggleState2` | `2` |
| `ToggleState3` | `3` |
| `ToggleState4` | `4` |
| `ToggleState5` | `5` |
| `ToggleState6` | `6` |
| `ToggleState7` | `7` |

Le menu nomme également les bascules d’après leurs clips de remplacement (`AvatarAnimatorManager.GetLegacyToggleNames()`), avec `Default, State 1..State 7` comme libellés par défaut. L’emplacement actif est déterminé par la valeur du paramètre entier `Toggle` de l’Animator (voir [Paramètres de l’Animator](/avatars/animator-parameters/)).

## Emplacements spéciaux [#special-slots]

### `LocSitting` [#locsitting]

`CVRSeat` utilise cet emplacement lorsqu’un siège fournit une animation personnalisée pour la position assise (son champ `overrideAnimation`). Lorsque le siège occupé par un joueur change, `PlayerBase.SetSeat` applique l’animation.

```csharp
if (overrideAnimation != null)
    AnimatorManager.SetOverrideAnimation("LocSitting", overrideAnimation);
else
    AnimatorManager.RestoreOverrideAnimation("LocSitting");
```

Le jeu applique ce traitement à toutes les copies de l’avatar, ce qui permet aux autres joueurs de voir l’animation. Les copies distantes identifient le siège à partir de l’indicateur de position assise du joueur et du parent de déplacement auquel il est rattaché. Si l’avatar se charge ou est remplacé pendant que le joueur reste assis, le jeu réapplique le clip. Avant la version 2026.4.0, seule la copie locale recevait l’animation du siège.

Cet emplacement sert uniquement de cible de remplacement, car le contrôleur d’animation fourni avec le jeu ne contient aucun clip par défaut de ce nom.

### `Emote3` (animation de mort) [#emote3-death-animation]

`PuppetMaster.PlayDeathAnimation(AnimationClip deathAnimation, float time)` affecte temporairement l’animation de mort à l’emplacement `Emote3`, la joue, puis rétablit le remplacement précédent.

```csharp
PlayDeathAnimation(deathAnimation, time):
    _deathAnimationRunning = true;
    AnimatorManager.CancelEmote = true;
    AnimatorManager.Grounded = true;
    StartCoroutine(ProcessDeathAnimation(deathAnimation, time));

ProcessDeathAnimation:
    yield return new WaitForSeconds(0.05);
    AnimatorManager.SetOverrideAnimation("Emote3", deathAnimation);
    yield return new WaitForSeconds(0.05);
    AnimatorManager.Emote = 3;                  // play the slot
    StartCoroutine(ResetDeathAnimation(time));

ResetDeathAnimation:
    yield return new WaitForSeconds(time);
    AnimatorManager.CancelEmote = true;
    yield return new WaitForSeconds(0.05);
    AnimatorManager.RestoreOverrideAnimation("Emote3");
    _deathAnimationRunning = false;
    yield return new WaitForSeconds(0.05);
    AnimatorManager.CancelEmote = true;         // belt-and-braces
```

Si un clip personnalisé remplace celui d’`Emote3` (« Die »), le jeu le rétablit dès que l’animation de mort se termine. Le système de combat obtient le clip de l’animation de mort auprès du monde, indépendamment de l’avatar.

## Constantes des noms de couches de l’Animator [#animator-layer-name-constants]

Les quatre noms de couches auxquels le jeu se réfère sont définis dans `AvatarDefinitions`.

```csharp
public const string LOCOMOTION_EMOTES_LAYER_NAME = "Locomotion/Emotes";
public const string HAND_LEFT_LAYER_NAME         = "LeftHand";
public const string HAND_RIGHT_LAYER_NAME        = "RightHand";
public const string TOGGLES_LAYER_NAME           = "Toggles";
```

Le jeu ne modifie jamais le poids de la couche `Toggles`. La constante sert au contrôleur d’animation par défaut de l’avatar et aux opérations de remplacement.

## Initialisation du contrôleur [#controller-setup]

Au chargement de l’avatar, `AvatarAnimatorManager.SetupManager` vérifie le type de contrôleur associé à l’Animator. S’il s’agit d’un `AnimatorOverrideController`, le jeu affecte ses animations par défaut aux emplacements sans remplacement personnalisé (`CVRAnimatorManager.ReplaceDefaultAnimations`). Avec un contrôleur d’un autre type, le jeu substitue son propre contrôleur d’animation par défaut.

## Poids des couches des mains pendant les emotes héritées [#legacy-emote-layer-weight-gating]

À chaque mise à jour tardive de l’avatar local, `PlayerBase.LegacyEmoteCheck()` récupère le résultat d’`AnimatorManager.IsLegacyEmotePlaying()` et le transmet à `ApplyEmoteState`.

```csharp
public void ApplyEmoteState(bool isEmotePlaying)
{
    if (isEmotePlaying && !IsEmotePlaying)
    {
        AnimatorManager.SetLayerWeight("LeftHand", 0f);
        AnimatorManager.SetLayerWeight("RightHand", 0f);
        IsEmotePlaying = true;
    }
    else if (!isEmotePlaying && IsEmotePlaying)
    {
        AnimatorManager.SetLayerWeight("LeftHand", 1f);
        AnimatorManager.SetLayerWeight("RightHand", 1f);
        IsEmotePlaying = false;
    }
}
```

`IsLegacyEmotePlaying()` vérifie le nom du clip en cours de lecture sur la couche `Locomotion/Emotes` et renvoie `true` si le nom contient `Emote` ou correspond à celui d’un clip de remplacement d’emote. Toute emote de la liste des remplacements, y compris une emote personnalisée, désactive donc les couches des mains le temps de sa lecture.

Les copies distantes de l’avatar n’effectuent pas cette vérification. Le client du joueur qui porte l’avatar transmet dans son paquet de mouvement un état de cinématique inverse (IK) qui indique si une emote est en cours. Chaque client distant appelle `ApplyEmoteState` avec cet état pour régler le poids des couches des mains comme sur l’avatar local.

Pour jouer un clip autre qu’une emote sur la couche `Locomotion/Emotes` tout en conservant les couches des mains actives, choisissez un nom qui ne contient pas `Emote` et qui ne correspond à aucun nom de clip de remplacement. Un simple changement de nom peut modifier le résultat de la détection. Placez le clip sur une couche distincte pour éviter de dépendre de son nom.
