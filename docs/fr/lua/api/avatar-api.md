---
title: "AvatarAPI"
description: "Accès à l’identité, à la taille, aux os, aux paramètres de l’Animator et à l’image d’un avatar par la variable globale AvatarAPI et l’objet Avatar."
tags: [lua, api, avatar]
source: "ABI_RC.API.Avatar (Assembly-CSharp.dll)"
sourceHash: "09544e088ea5"
---

`AvatarAPI` donne accès à l’avatar du joueur local par `AvatarAPI.LocalAvatar` et à celui sur lequel le script s’exécute par `AvatarAPI.CurrentAvatar`. Un objet [Avatar](#avatar) permet de lire l’identifiant de l’avatar, sa taille, les données de ses os humanoïdes et les paramètres de son Animator, ainsi que de demander son image. La rubrique [Événements d’avatar](./events#avatar-events) décrit les fonctions de rappel qui s’exécutent au chargement et au retrait de l’avatar.

## Propriétés statiques [#static-properties]

| Nom | Description |
| --- | --- |
| `LocalAvatar : Avatar` | L’avatar du joueur local. |
| `CurrentAvatar : Avatar` | L’avatar sur lequel le script s’exécute. Seuls les scripts d’avatar y ont accès. Les autres reçoivent une erreur d’accès. |

## Avatar [#avatar]

Un script obtient un objet `Avatar` par `AvatarAPI` ou en lisant la propriété `Player.Avatar` d’un objet [Player](./player-api#player).

### Propriétés [#properties]

| Propriété | Description |
| --- | --- |
| `AvatarID : string` | L’identifiant de la ressource de l’avatar. |
| `Wearer : Player` | L’objet [Player](./player-api#player) du joueur qui porte l’avatar. |
| `IsLoaded : bool` | Indique si un avatar est chargé. |
| `IsHuman : bool` | Indique si l’Animator de l’avatar est de type humanoïde. |

### Taille [#height]

| Méthode | Description |
| --- | --- |
| `GetHeight() : float` | Taille de l’avatar. Si aucun avatar n’est chargé, renvoie la hauteur du point de vue. |
| `GetInitialHeight() : float` | Taille initiale de l’avatar. Renvoie `1.6` si aucun avatar n’est chargé. |

### Os [#bones]

| Méthode | Description |
| --- | --- |
| `HasBone(HumanBodyBones humanBone) : bool` | Indique si l’avatar possède cet os humanoïde. |
| `GetBonePosition(HumanBodyBones humanBone) : Vector3` | Position de l’os dans le repère du monde, ou `nil` si l’os manque. |
| `GetBoneRotation(HumanBodyBones humanBone) : Quaternion` | Rotation de l’os dans le repère du monde, ou `nil` si l’os manque. |
| `GetBonePositionAndRotation(HumanBodyBones humanBone) : Vector3, Quaternion` | Les deux valeurs, ou `nil` si l’os manque. |

L’énumération `HumanBodyBones` est accessible dans le module `UnityEngine`, où `UnityEngine.HumanBodyBones.Head` désigne par exemple l’os de la tête.

### Paramètres de l’Animator [#animator-parameters]

| Méthode | Description |
| --- | --- |
| `HasParameter(string parameterName) : bool` | Indique si l’Animator de l’avatar possède ce paramètre. |
| `GetParameterAsBool(string parameterName) : bool` | Valeur du paramètre sous forme de booléen, ou `nil` s’il n’existe pas. |
| `GetParameterAsInt(string parameterName) : int` | Valeur du paramètre sous forme d’entier, ou `nil` s’il n’existe pas. |
| `GetParameterAsFloat(string parameterName) : float` | Valeur du paramètre sous forme de flottant, ou `nil` s’il n’existe pas. |
| `SetParameter(string parameterName, bool/int/float value) : void` | Modifie un paramètre. La valeur est convertie dans le type du paramètre. |

`SetParameter` obéit aux mêmes règles que les autres [mécanismes d’écriture de paramètres](/avatars/parameter-setters/) et ignore sans message les tentatives d’écriture dans les [paramètres de base](/avatars/animator-parameters/) en lecture seule, comme `MovementX` ou `GestureLeft`. Pour l’avatar du joueur local, l’appel passe par `PlayerSetup.ChangeAnimatorParam`, ce qui transmet les paramètres synchronisés aux autres joueurs et actualise le menu AAS. Pour l’avatar d’un joueur distant, la modification reste limitée au client sur lequel le script s’exécute.

:::note[À venir dans public-nightly]
Depuis le build 27075534 (2026-12-02), `SetParameter` ne modifie un paramètre flottant, entier ou booléen que si la valeur fournie diffère de la dernière valeur que le jeu a écrite dans ce paramètre. Cette règle vaut même si l’Animator a été modifié directement entre-temps, par exemple depuis Lua avec une méthode d’écriture de `Animator`. Les paramètres de type Trigger font exception et se déclenchent à chaque appel. Évitez de combiner ces deux mécanismes d’écriture sur un même paramètre si une valeur répétée doit prendre effet. La page sur les [mécanismes d’écriture de paramètres](/avatars/parameter-setters/) détaille ce comportement.
:::

Le contrôle des autorisations accepte tous les types de scripts, quel que soit le propriétaire, si bien qu’un script de monde ou de prop peut lui aussi modifier les paramètres de l’avatar local.

### Image de l’avatar [#avatar-picture]

Comme l’image doit d’abord être téléchargée, `RequestImage` ne renvoie aucune valeur et n’appelle la fonction de rappel fournie qu’une fois la requête terminée. L’[exemple consacré au profil du joueur et à l’image de l’avatar](../examples/player-profile-picture) illustre cet appel.

| Méthode | Description |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Demande l’image de l’avatar. Passez `true` pour recevoir une `Texture` au lieu d’une `Texture2D`. |
| `callback(texture, avatarId)` | Fonction appelée avec la texture (ou `nil` si le téléchargement échoue) et l’identifiant de l’avatar. |
