---
title: "AvatarAPI"
description: "Accès à l’identité, à la taille, aux os, aux paramètres de l’Animator et à l’image d’un avatar via la variable globale AvatarAPI et l’objet Avatar."
tags: [lua, api, avatar]
source: "ABI_RC.API.Avatar (Assembly-CSharp.dll)"
sourceHash: "5d8062948b73"
---

`AvatarAPI` donne accès à deux avatars : `AvatarAPI.LocalAvatar` désigne celui du joueur local, tandis que `AvatarAPI.CurrentAvatar` désigne celui sur lequel le script s’exécute. Un objet [Avatar](#avatar) permet de consulter l’identifiant et la taille de l’avatar, les données de ses os humanoïdes et les paramètres de son Animator, ainsi que de demander son image. Les fonctions de rappel au chargement et au retrait de l’avatar sont décrites dans la rubrique [Événements d’avatar](./events#avatar-events).

## Propriétés statiques [#static-properties]

| Nom | Description |
| --- | --- |
| `LocalAvatar : Avatar` | Avatar du joueur local. |
| `CurrentAvatar : Avatar` | Avatar sur lequel le script s’exécute. Seuls les scripts d’avatar ont accès à cette propriété. Dans un script de prop ou de monde, sa lecture provoque l’erreur `Access to property CurrentAvatar (get) denied in a PROP object context.` (ou `WORLD`) et arrête le script. |

## Avatar [#avatar]

Les objets de type `Avatar` sont accessibles via `AvatarAPI` ou la propriété `Player.Avatar` d’un objet [Player](./player-api#player).

### Propriétés [#properties]

| Propriété | Description |
| --- | --- |
| `AvatarID : string` | Identifiant de la ressource de l’avatar, ou chaîne vide tant qu’aucun avatar n’est chargé. |
| `Wearer : Player` | Objet [Player](./player-api#player) qui représente le joueur portant l’avatar. |
| `IsLoaded : bool` | Indique si l’avatar du joueur est chargé sur le client local. Vaut `false` pendant le chargement, lorsque le client affiche le Lookalike du joueur ou la silhouette de secours parce que l’avatar est bloqué ou que son chargement a échoué, ainsi qu’après le déchargement d’un avatar masqué (voir [Événements d’avatar](./events#avatar-events)). |
| `IsHuman : bool` | Indique si l’Animator de l’avatar est de type humanoïde. |

### Taille [#height]

| Méthode | Description |
| --- | --- |
| `GetHeight() : float` | Taille de l’avatar. Renvoie la hauteur du point de vue en l’absence d’avatar chargé. |
| `GetInitialHeight() : float` | Taille initiale de l’avatar. Renvoie `1.6` en l’absence d’avatar chargé. |

### Os [#bones]

| Méthode | Description |
| --- | --- |
| `HasBone(HumanBodyBones humanBone) : bool` | Indique si l’avatar possède l’os humanoïde spécifié. |
| `GetBonePosition(HumanBodyBones humanBone) : Vector3` | Position de l’os dans le repère du monde, ou `nil` si cet os est absent. |
| `GetBoneRotation(HumanBodyBones humanBone) : Quaternion` | Rotation de l’os dans le repère du monde, ou `nil` si cet os est absent. |
| `GetBonePositionAndRotation(HumanBodyBones humanBone) : Vector3, Quaternion` | Position et rotation, ou `nil` si l’os est absent. |

L’énumération `HumanBodyBones` est accessible dans le module `UnityEngine`, où `UnityEngine.HumanBodyBones.Head` désigne par exemple l’os de la tête.

### Paramètres de l’Animator [#animator-parameters]

| Méthode | Description |
| --- | --- |
| `HasParameter(string parameterName) : bool` | Indique si le paramètre existe dans l’Animator de l’avatar. |
| `GetParameterAsBool(string parameterName) : bool` | Valeur du paramètre convertie en booléen, ou `nil` si le paramètre est absent. |
| `GetParameterAsInt(string parameterName) : int` | Valeur du paramètre convertie en entier, ou `nil` si le paramètre est absent. |
| `GetParameterAsFloat(string parameterName) : float` | Valeur du paramètre convertie en nombre flottant, ou `nil` si le paramètre est absent. |
| `SetParameter(string parameterName, bool/int/float value) : void` | Écrit une valeur dans un paramètre, après conversion dans le type réel du paramètre. |

`SetParameter` suit les mêmes règles que les autres [mécanismes d’écriture de paramètres](/avatars/parameter-setters/). Les tentatives de modification des [paramètres de base](/avatars/animator-parameters/), comme `MovementX` ou `GestureLeft`, sont ignorées sans message, car ces paramètres sont en lecture seule. Sur l’avatar du joueur local, la modification a le même effet qu’un réglage effectué depuis le menu : les paramètres synchronisés sont transmis aux autres joueurs et les Advanced Avatar Settings affichent la nouvelle valeur dans le menu rapide et le menu principal. Sur un avatar distant, la modification reste limitée au client qui exécute le script.

Pour les paramètres flottants, entiers ou booléens, `SetParameter` reste sans effet si la valeur correspond à la dernière valeur écrite par le jeu, même si l’Animator a été modifié directement dans l’intervalle (par exemple via une méthode d’écriture de `Animator` en Lua). Les paramètres de type Trigger font exception et se déclenchent à chaque appel. Évitez d’utiliser les deux mécanismes d’écriture sur un même paramètre si l’écriture répétée d’une valeur doit prendre effet. La page [Mécanismes d’écriture de paramètres](/avatars/parameter-setters/) détaille ce fonctionnement.

Tous les scripts peuvent appeler `SetParameter`, quel que soit le contenu auquel ils appartiennent ou son propriétaire. Un script de monde ou de prop peut donc également modifier les paramètres de l’avatar local. Lorsque l’option d’exécution est activée, un script d’avatar s’exécute uniquement sur le client du joueur qui porte l’avatar. L’appel à `AvatarAPI.CurrentAvatar.SetParameter(...)` modifie ainsi son propre avatar et transmet les paramètres synchronisés aux autres joueurs.

### Image de l’avatar [#avatar-picture]

L’image doit d’abord être téléchargée. C’est pourquoi `RequestImage` ne renvoie aucune valeur et appelle la fonction de rappel une fois la requête terminée. L’[exemple sur le profil du joueur et l’image de l’avatar](../examples/player-profile-picture) montre comment utiliser cette méthode.

| Méthode | Description |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Demande l’image de l’avatar. Passez `true` pour obtenir une `Texture` au lieu d’une `Texture2D`. |
| `callback(texture, avatarId)` | Fonction appelée avec la texture (ou `nil` en cas d’échec du téléchargement) et l’identifiant de l’avatar. |
