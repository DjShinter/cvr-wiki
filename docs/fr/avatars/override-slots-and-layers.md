---
title: "Emplacements de remplacement et couches"
description: "Les noms des emplacements de remplacement de clips (Emote1..Emote8, ToggleDefault..ToggleState7, LocSitting), les constantes de nom des couches utilisées par le moteur et la façon dont les emotes héritées désactivent les couches des mains."
tags: [avatars, animator, emotes, layers]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "3271920252fd"
---

Pour jouer des emotes, changer d’état de bascule ou lancer une animation de siège ou de mort, le jeu cherche des emplacements de remplacement de clips précis dans l’`AnimatorOverrideController` de votre avatar. Il accède aussi à quatre couches d’Animator par leur nom. Pendant une emote héritée, il règle le poids des couches `LeftHand` et `RightHand` sur `0` pour que les gestes des mains n’interfèrent pas avec l’emote.

## Emplacements des emotes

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

Les deux colonnes sont disponibles sous forme de tableaux. `AvatarAnimatorManager.DefaultEmoteSlotNames` contient les noms des emplacements recherchés par `AnimatorOverrideController` et `AvatarAnimatorManager.DefaultEmoteNames` contient les noms des clips par défaut.

À l’initialisation de l’avatar, `FindLegacyEmotesAndToggles()` parcourt `_originalOverrides` et enregistre dans `_legacyOverrideEmoteNames` le nom du clip de remplacement de chaque emplacement modifié. Le menu affiche ensuite ces noms comme libellés des emotes (`AvatarAnimatorManager.GetLegacyEmoteNames()`). Les joueurs voient donc le nom que vous avez donné à votre clip.

## Emplacements des bascules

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

Les libellés du menu reprennent eux aussi les noms des clips de remplacement (`AvatarAnimatorManager.GetLegacyToggleNames()`). Par défaut, le menu affiche `Default, State 1..State 7`. Le paramètre d’Animator entier `Toggle` sélectionne l’emplacement actif (voir [Paramètres d’Animator](/avatars/animator-parameters/)).

## Emplacements spéciaux

### `LocSitting`

`CVRSeat` utilise cet emplacement quand un siège fournit une animation personnalisée pour la position assise. `PlayerSetup.SetSittingAnimation(AnimationClip clip)` effectue l’appel suivant.

```csharp
base.AnimatorManager.SetOverrideAnimation("LocSitting", clip);
```

Le contrôleur fourni par le jeu ne contient aucun clip par défaut portant ce nom. L’emplacement sert uniquement de cible de remplacement.

:::note[Coming in public-nightly]
Depuis la version 27075534 (2026-12-02), le jeu place l’animation personnalisée du siège dans l’emplacement `LocSitting` de chaque copie de votre avatar, ce qui permet aux autres joueurs de la voir aussi. Le jeu la réapplique si votre avatar se charge ou est remplacé alors que vous êtes toujours assis.
:::

### `Emote3` (animation de mort)

`PuppetMaster.PlayDeathAnimation(AnimationClip deathAnimation, float time)` remplace temporairement le clip de `Emote3`, joue l’animation de mort, puis rétablit le clip précédent.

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

Si vous avez personnalisé le clip de remplacement d’`Emote3` (« Die »), le jeu rétablit votre clip à la fin de l’animation de mort. Le système de combat récupère le clip de l’animation de mort dans le monde.

## Constantes de nom des couches d’Animator

`AvatarDefinitions` déclare les quatre noms de couche que le jeu utilise.

```csharp
public const string LOCOMOTION_EMOTES_LAYER_NAME = "Locomotion/Emotes";
public const string HAND_LEFT_LAYER_NAME         = "LeftHand";
public const string HAND_RIGHT_LAYER_NAME        = "RightHand";
public const string TOGGLES_LAYER_NAME           = "Toggles";
```

Le jeu ne modifie jamais le poids de la couche `Toggles`. La constante sert au contrôleur d’avatar par défaut et aux opérations de remplacement.

## Initialisation du contrôleur

Au chargement de l’avatar, `AvatarAnimatorManager.SetupManager` vérifie le contrôleur de l’Animator. S’il s’agit d’un `AnimatorOverrideController`, le jeu met ses animations par défaut dans les emplacements que vous n’avez pas remplacés (`CVRAnimatorManager.ReplaceDefaultAnimations`). Pour tout autre type de contrôleur, le jeu installe son contrôleur d’avatar par défaut à la place.

## Poids des couches des mains pendant les emotes héritées

Sur l’avatar local, `PlayerBase.LegacyEmoteCheck()` s’exécute à chaque mise à jour tardive et transmet le résultat d’`AnimatorManager.IsLegacyEmotePlaying()` à `ApplyEmoteState`.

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

`IsLegacyEmotePlaying()` examine le clip en cours sur la couche `Locomotion/Emotes` et renvoie `true` si son nom contient `Emote` ou correspond à l’un des noms des emotes de remplacement. Toute emote de la liste des remplacements, y compris une emote personnalisée, désactive donc les couches des mains pendant sa lecture.

Les avatars distants obtiennent cette information par le paquet de mouvement du joueur qui porte l’avatar. Son client y envoie un état IK indiquant qu’une emote est en cours. Chaque client distant transmet cet état à `ApplyEmoteState` pour appliquer les mêmes poids aux couches des mains.

Si vous voulez jouer un clip autre qu’une emote sur la couche `Locomotion/Emotes` sans mettre à zéro le poids des couches des mains, choisissez un nom qui ne contient pas `Emote` et qui ne correspond à aucun nom de remplacement. Si vous renommez le clip, le jeu peut se mettre à le reconnaître comme une emote. Placez le clip sur une couche séparée pour éviter cette dépendance au nom.
