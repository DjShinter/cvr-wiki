---
title: "Synchronisation AAS"
description: "Quels paramètres d’Animator sont synchronisés par Advanced Avatar Settings, comment ils occupent le budget de 3200 bits, comment les données sont organisées, quels noms le menu AAS attend et quelles valeurs les profils enregistrent."
tags: [avatars, animator, aas, sync]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "01935c2abc87"
---

Advanced Avatar Settings (AAS) transmet vos paramètres d’Animator personnalisés aux autres joueurs. Quand cette option est activée sur l’avatar, les paramètres synchronisés se partagent un budget de 3200 bits. Chaque nombre flottant ou entier coûte 32 bits, et chaque groupe de huit booléens au maximum en coûte 8. Les paramètres qui dépassent le budget restent locaux. Les entrées de menu de couleur et de joystick exigent des noms de paramètres suffixés (`-r`/`-g`/`-b`, `-x`/`-y`/`-z`). Seuls les paramètres associés à une entrée de menu sont enregistrés dans les profils.

## Quels paramètres sont synchronisés

Au chargement de l’avatar, `AvatarAnimatorManager.CreateParameterDefinition` s’exécute une fois par paramètre d’Animator. Pour que le paramètre figure dans la structure de synchronisation, Advanced Avatar Settings doit être activé sur le `CVRAvatar` (`avatarUsesAdvancedSettings`). Le nom doit être valide et ne pas commencer par `#`. Le paramètre doit être d’un type autre que `Trigger`, ne doit être ni un [paramètre de base](/avatars/animator-parameters/) ni piloté par une courbe d’animation, et doit tenir dans le budget restant.

Tout paramètre du contrôleur qui remplit ces conditions compte dans le budget, même s’il ne figure pas dans le menu AAS ou que vous ne l’utilisez plus. Si Advanced Avatar Settings est désactivé sur l’avatar, aucun paramètre personnalisé n’est synchronisé.

## Budget en bits

`AvatarDefinitions` définit les limites suivantes.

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

Le jeu examine les paramètres un par un dans l’ordre du contrôleur. Un paramètre qui ferait dépasser les 3200 bits est ignoré et reste local. Un paramètre moins coûteux peut encore tenir plus loin dans la liste, par exemple un booléen qui prend une place libre dans un octet déjà entamé. Le jeu ne signale pas les paramètres ignorés. Gardez donc un peu de marge.

## Structure de synchronisation

Une fois l’initialisation terminée, le jeu regroupe les paramètres synchronisés en plaçant les nombres flottants en premier, puis les entiers et les booléens. Il attribue à chacun un indice de synchronisation et regroupe leurs valeurs par défaut dans un bloc de données. Il calcule aussi une empreinte de la structure (noms et types) pour que les clients destinataires puissent vérifier qu’ils ont construit la même structure à partir du même avatar.

Sur le client du joueur qui porte l’avatar, chaque écriture d’un paramètre synchronisé met à jour le bloc de données et marque l’entrée comme modifiée. Le client envoie soit le bloc complet accompagné de l’empreinte de sa structure, soit une mise à jour différentielle qui ne contient que les entrées modifiées, repérées par leur indice. Le destinataire accepte le bloc complet si l’empreinte et la taille correspondent aux siennes, et applique les mises à jour différentielles entrée par entrée. Les copies distantes ne renvoient jamais de modifications.

:::note[Coming in public-nightly]
Depuis la version 27128313 (2026-12-03), si un avatar distant doit attendre la première pose et les premiers réglages du joueur qui le porte, le client destinataire le laisse inactif et reporte son initialisation pendant l’attente. Auparavant, il l’activait puis le masquait. Tout bloc de données complet reçu entre-temps est conservé et vérifié à l’initialisation, avant que le jeu signale le chargement de l’avatar distant. Le jeu l’applique seulement si l’empreinte de la structure et la taille correspondent. L’avatar est activé avant l’initialisation, donc `Awake` et `OnEnable` s’exécutent toujours sur ses composants et scripts avant l’application de ces valeurs. Le jeu envoie aussi la notification de chargement si le bloc a été rejeté.
:::

## Entrées du menu AAS et noms des paramètres

À l’initialisation, le jeu lit chaque `CVRAdvancedSettingsEntry` et relève les noms des paramètres d’Animator que l’entrée pilote à partir de son `machineName`.

| Type d’entrée | Paramètres d’Animator |
| --- | --- |
| `MaterialColor` | `<machineName>-r`, `<machineName>-g`, `<machineName>-b` |
| `Joystick3D`, `InputVector3` | `<machineName>-x`, `<machineName>-y`, `<machineName>-z` |
| `Joystick2D`, `InputVector2` | `<machineName>-x`, `<machineName>-y` |
| Tous les autres types (`Slider`, `Dropdown`, `Toggle`, ...) | `<machineName>` |

Si votre sélecteur de couleur s’appelle `HairColor`, déclarez les trois paramètres flottants `HairColor-r`, `HairColor-g` et `HairColor-b` dans le contrôleur. Un paramètre nommé simplement `HairColor` ne reçoit aucune valeur du sélecteur.

Quand une entrée de menu désigne un paramètre, le jeu le marque comme `IsAAS`, ce qui permet de l’enregistrer dans les profils.

## Profils

`GetAdditionalSettingsCurrent()` rassemble les paramètres dont `CanSaveToProfile` est vrai.

```csharp
public bool CanSaveToProfile => isValid && !isCore && !IsReadOnly && IsAAS;
```

Les profils enregistrent seulement les paramètres valides associés à une entrée du menu AAS, en excluant les paramètres de base et ceux pilotés par une courbe. Si vous pilotez un paramètre uniquement par script, via des pilotes d’Animator ou par OSC, il peut être synchronisé tant qu’il tient dans le budget. Sa valeur n’est jamais enregistrée dans un profil.

Pour charger un profil, `ApplyAdvancedSettingsFileProfile(values)` appelle `SetParameter` pour chaque valeur enregistrée et en informe le menu avec `SendAdvancedAvatarUpdate(name, value, markChange: false)`. `ApplyDefaultAASProfile()` applique les valeurs par défaut de l’avatar de la même façon.

## Inspecter un avatar

Si vous écrivez un outil ou un mod, `AvatarAnimatorManager` expose deux valeurs en lecture seule.

| Propriété | Signification |
| --- | --- |
| `SyncedParameterCount` | Nombre de paramètres dans la structure de synchronisation. |
| `AasLayoutHash` | Empreinte de la structure de synchronisation. Deux clients qui chargent le même avatar devraient obtenir la même valeur. |

Les versions précédentes du jeu exposaient des compteurs par type (`AASBitUsage`, `AASSyncedFloatCount` et d’autres) ainsi qu’un seul indicateur de modification. Ces valeurs ont été retirées.
