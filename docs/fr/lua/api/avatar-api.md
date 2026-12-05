---
title: "AvatarAPI"
description: "La variable globale AvatarAPI et l’objet Avatar donnent accès à l’identité, à la taille, aux os, aux paramètres d’Animator et à l’image de l’avatar."
tags: [lua, api, avatar]
source: "ABI_RC.API.Avatar (Assembly-CSharp.dll)"
sourceHash: "09544e088ea5"
---

`AvatarAPI` vous donne accès à deux avatars. `AvatarAPI.LocalAvatar` désigne celui du joueur local et `AvatarAPI.CurrentAvatar` celui sur lequel le script s’exécute. Avec un objet [Avatar](#avatar), vous pouvez lire son identifiant, sa taille, ses os humanoïdes et ses paramètres d’Animator, ainsi que demander son image. Les rappels de chargement et de retrait de l’avatar sont décrits dans [Événements d’avatar](./events#avatar-events).

## Propriétés statiques

| Nom | Description |
| --- | --- |
| `LocalAvatar : Avatar` | L’avatar du joueur local. |
| `CurrentAvatar : Avatar` | L’avatar sur lequel le script s’exécute. Seuls les scripts d’avatar y ont accès. Les autres reçoivent une erreur d’accès. |

## Avatar

Pour obtenir un objet `Avatar`, utilisez `AvatarAPI` ou la propriété `Player.Avatar` d’un objet [Player](./player-api#player).

### Propriétés

| Propriété | Description |
| --- | --- |
| `AvatarID : string` | L’identifiant de la ressource de l’avatar. |
| `Wearer : Player` | L’objet [Player](./player-api#player) du joueur qui porte l’avatar. |
| `IsLoaded : bool` | Indique si un avatar est chargé. |
| `IsHuman : bool` | Indique si l’Animator de l’avatar est de type humanoïde. |

### Taille

| Méthode | Description |
| --- | --- |
| `GetHeight() : float` | Taille de l’avatar. Si aucun avatar n’est chargé, renvoie la hauteur du point de vue. |
| `GetInitialHeight() : float` | Taille initiale de l’avatar. Renvoie `1.6` si aucun avatar n’est chargé. |

### Os

| Méthode | Description |
| --- | --- |
| `HasBone(HumanBodyBones humanBone) : bool` | Indique si l’avatar possède cet os humanoïde. |
| `GetBonePosition(HumanBodyBones humanBone) : Vector3` | Position de l’os dans le repère du monde, ou `nil` si l’os manque. |
| `GetBoneRotation(HumanBodyBones humanBone) : Quaternion` | Rotation de l’os dans le repère du monde, ou `nil` si l’os manque. |
| `GetBonePositionAndRotation(HumanBodyBones humanBone) : Vector3, Quaternion` | Les deux valeurs, ou `nil` si l’os manque. |

`HumanBodyBones` provient du module `UnityEngine`. Pour la tête, utilisez par exemple `UnityEngine.HumanBodyBones.Head`.

### Paramètres d’Animator

| Méthode | Description |
| --- | --- |
| `HasParameter(string parameterName) : bool` | Indique si l’Animator de l’avatar possède ce paramètre. |
| `GetParameterAsBool(string parameterName) : bool` | Valeur du paramètre sous forme de booléen, ou `nil` s’il n’existe pas. |
| `GetParameterAsInt(string parameterName) : int` | Valeur du paramètre sous forme d’entier, ou `nil` s’il n’existe pas. |
| `GetParameterAsFloat(string parameterName) : float` | Valeur du paramètre sous forme de flottant, ou `nil` s’il n’existe pas. |
| `SetParameter(string parameterName, bool/int/float value) : void` | Modifie un paramètre. La valeur est convertie dans le type du paramètre. |

`SetParameter` suit les mêmes règles que les autres [mécanismes d’écriture des paramètres](/avatars/parameter-setters/). Les [paramètres de base](/avatars/animator-parameters/) comme `MovementX` et `GestureLeft` sont en lecture seule. Toute tentative d’écriture est ignorée sans message. Sur l’avatar du joueur local, l’appel passe par `PlayerSetup.ChangeAnimatorParam`. Les autres joueurs reçoivent donc les paramètres synchronisés et le menu AAS se met à jour. Sur l’avatar d’un joueur distant, la valeur change uniquement sur votre client.

:::note[Coming in public-nightly]
Depuis la version 27075534 (2026-12-02), sur un paramètre flottant, entier ou booléen, `SetParameter` est sans effet si la valeur passée est identique à la dernière valeur écrite par le jeu. Cela vaut même si vous avez modifié l’Animator directement entre-temps, par exemple avec une méthode d’écriture de `Animator` depuis Lua. Les paramètres de type Trigger se déclenchent à chaque appel. Si vous devez réappliquer une même valeur, utilisez un seul de ces mécanismes d’écriture pour le paramètre concerné. Consultez les [mécanismes d’écriture des paramètres](/avatars/parameter-setters/) pour les détails.
:::

Le contrôle d’accès autorise tous les types de scripts, quel que soit le propriétaire. Un script de monde ou de prop peut donc aussi modifier les paramètres de l’avatar local.

### Image de l’avatar

`RequestImage` télécharge l’image et appelle votre fonction une fois la requête terminée. La méthode ne renvoie aucune valeur. L’[exemple de profil du joueur et d’image d’avatar](../examples/player-profile-picture) montre comment l’utiliser.

| Méthode | Description |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Demande l’image de l’avatar. Passez `true` pour recevoir une `Texture` au lieu d’une `Texture2D`. |
| `callback(texture, avatarId)` | Fonction appelée avec la texture (ou `nil` si le téléchargement échoue) et l’identifiant de l’avatar. |
