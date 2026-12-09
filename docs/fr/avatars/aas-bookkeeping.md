---
title: "Synchronisation AAS"
description: "Paramètres de l’Animator synchronisés par Advanced Avatar Settings, calcul du budget de 3 200 bits, structure des données, noms attendus par le menu AAS et valeurs enregistrées dans les profils."
tags: [avatars, animator, aas, sync]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "5ce2fa1c31f5"
---

La fonctionnalité Advanced Avatar Settings (AAS) transmet aux autres joueurs les paramètres personnalisés de l’Animator. Lorsqu’elle est activée sur l’avatar, les paramètres synchronisés se partagent un budget de 3 200 bits. Chaque nombre flottant ou entier occupe 32 bits, tandis qu’un groupe de huit booléens au maximum en occupe 8. Les paramètres qui ne tiennent pas dans ce budget restent locaux. Les entrées de couleur et de joystick du menu exigent des suffixes dans les noms des paramètres (`-r`/`-g`/`-b`, `-x`/`-y`/`-z`), et seuls les paramètres associés à une entrée du menu sont enregistrés dans les profils.

## Critères de synchronisation [#which-parameters-sync]

Au chargement de l’avatar, le jeu appelle `AvatarAnimatorManager.CreateParameterDefinition` une fois pour chaque paramètre de l’Animator. Pour qu’un paramètre figure dans la structure de synchronisation, il faut que l’option Advanced Avatar Settings soit activée sur le composant `CVRAvatar` (`avatarUsesAdvancedSettings`) et que le paramètre porte un nom valide qui ne commence pas par `#`. Le paramètre doit aussi tenir dans le budget restant, être d’un type autre que `Trigger` et n’être ni un [paramètre de base](/avatars/animator-parameters/) ni un paramètre piloté par une courbe d’animation.

Tout paramètre du contrôleur qui remplit ces conditions entre dans le calcul du budget, qu’il figure ou non dans le menu AAS et même s’il ne sert plus. Si l’option Advanced Avatar Settings est désactivée sur l’avatar, tous les paramètres personnalisés restent locaux.

## Budget en bits [#bit-budget]

Les limites sont définies dans `AvatarDefinitions`.

```csharp
public const int AAS_MAX_SYNCED_BITS = 3200;
public const int AAS_FLOAT_BIT_USAGE = 32;
public const int AAS_INT_BIT_USAGE = 32;
public const int AAS_BOOL_BYTE_BIT_USAGE = 8;
```

| Type de paramètre | Coût |
| --- | --- |
| `Float` | 32 bits |
| `Int` | 32 bits |
| `Bool` | 8 bits pour le premier booléen de chaque groupe de huit, `0` pour les sept suivants |
| `Trigger` | 0 (toujours local) |

Le jeu examine les paramètres un à un, dans l’ordre du contrôleur. Tout paramètre qui ferait dépasser le budget de 3 200 bits reste local, mais un paramètre moins coûteux examiné ensuite peut encore y tenir, par exemple un booléen s’il reste de la place dans un octet déjà entamé. Prévoyez une marge, car le jeu ne signale pas les paramètres écartés.

## Structure de synchronisation [#sync-layout]

Une fois l’initialisation terminée, le jeu ordonne les paramètres synchronisés par type, en commençant par les nombres flottants, suivis des entiers puis des booléens. Il leur attribue chacun un indice de synchronisation et rassemble leurs valeurs par défaut dans un bloc de données. Il calcule également une empreinte à partir des noms et des types de paramètres, ce qui permet aux clients destinataires de vérifier qu’ils ont obtenu la même structure de synchronisation à partir du même avatar.

Sur le client du joueur qui porte l’avatar, chaque écriture dans un paramètre synchronisé actualise le bloc de données et marque l’entrée correspondante comme modifiée. Le client transmet soit le bloc complet avec l’empreinte de sa structure, soit une mise à jour différentielle qui désigne uniquement les entrées modifiées, par leur indice. Le destinataire accepte le bloc complet uniquement si l’empreinte et la taille correspondent à celles qu’il attend. Il applique les mises à jour différentielles entrée par entrée. Les copies distantes ne renvoient jamais leurs modifications.

Le client destinataire garde l’avatar distant inactif et en diffère l’initialisation tant qu’il attend la première pose et les premiers réglages du joueur qui le porte. Si un bloc de données complet arrive entre-temps, le client le conserve et le vérifie à l’initialisation, avant que le jeu signale le chargement de l’avatar distant. Il applique ce bloc uniquement si son empreinte de structure et sa taille correspondent aux valeurs attendues. Comme l’avatar est activé avant son initialisation, ses composants et ses scripts exécutent toujours `Awake` et `OnEnable` avant l’application de ces valeurs. Le jeu signale aussi la fin du chargement si le bloc a été rejeté. Avant la version 2026.4.0, le client destinataire activait l’avatar, puis le masquait pendant l’attente.

## Entrées du menu AAS et noms des paramètres [#aas-menu-entries-and-parameter-names]

Lors de l’initialisation, le jeu lit chaque entrée `CVRAdvancedSettingsEntry` et se sert de son `machineName` pour relever les noms des paramètres de l’Animator qu’elle pilote.

| Type d’entrée | Paramètres d’Animator |
| --- | --- |
| `MaterialColor` | `<machineName>-r`, `<machineName>-g`, `<machineName>-b` |
| `Joystick3D`, `InputVector3` | `<machineName>-x`, `<machineName>-y`, `<machineName>-z` |
| `Joystick2D`, `InputVector2` | `<machineName>-x`, `<machineName>-y` |
| Tous les autres types (`Slider`, `Dropdown`, `Toggle`, ...) | `<machineName>` |

Un sélecteur de couleur nommé `HairColor` a donc besoin des trois paramètres flottants `HairColor-r`, `HairColor-g` et `HairColor-b` dans le contrôleur d’animation. Un paramètre qui s’appelle simplement `HairColor` ne reçoit aucune valeur du sélecteur.

Lorsqu’une entrée du menu désigne un paramètre, le jeu lui attribue l’indicateur `IsAAS`, qui permet son enregistrement dans les profils.

## Profils [#profiles]

`GetAdditionalSettingsCurrent()` recueille tous les paramètres pour lesquels `CanSaveToProfile` vaut vrai.

```csharp
public bool CanSaveToProfile => isValid && !isCore && !IsReadOnly && IsAAS;
```

Pour être enregistré dans un profil, un paramètre doit être valide, figurer dans une entrée du menu AAS et n’être ni un paramètre de base ni un paramètre piloté par une courbe d’animation. Un paramètre piloté uniquement par des scripts, des pilotes de l’Animator ou OSC est tout de même synchronisé s’il remplit les critères et tient dans le budget, mais sa valeur n’est jamais enregistrée dans un profil.

Lors du chargement d’un profil, `ApplyAdvancedSettingsFileProfile(values)` applique chaque valeur enregistrée en appelant `SetParameter`, puis en informe le menu par `SendAdvancedAvatarUpdate(name, value, markChange: false)`. `ApplyDefaultAASProfile()` procède de la même manière avec les valeurs par défaut de l’avatar. Le jeu ne l’appelle qu’à l’initialisation de l’avatar local.

## Inspection d’un avatar [#inspecting-an-avatar]

Pour les outils et les mods, `AvatarAnimatorManager` expose deux valeurs en lecture seule.

| Propriété | Signification |
| --- | --- |
| `SyncedParameterCount` | Nombre de paramètres dans la structure de synchronisation. |
| `AasLayoutHash` | Empreinte de la structure de synchronisation. Deux clients qui chargent le même avatar devraient obtenir la même valeur. |

Les anciens builds du jeu exposaient des compteurs par type de paramètre (`AASBitUsage`, `AASSyncedFloatCount` et d’autres), ainsi qu’un indicateur de modification unique. Ces valeurs ont depuis été retirées.
