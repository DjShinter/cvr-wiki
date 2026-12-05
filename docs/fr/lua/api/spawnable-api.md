---
title: "SpawnableAPI"
description: "La variable globale SpawnableAPI et l’objet Spawnable donnent accès à la liste des props, à leurs identifiants, au joueur qui les a fait apparaître et à leurs images."
tags: [lua, api, props]
source: "ABI_RC.API.Spawnable (Assembly-CSharp.dll)"
sourceHash: "6c7e2df573be"
---

`SpawnableAPI` répertorie les props de l’instance. Chaque objet [Spawnable](#spawnable) vous donne accès aux identifiants du prop, au joueur qui l’a fait apparaître et à son objet racine. Vous pouvez aussi demander son image. L’API Lua ne permet ni de faire apparaître ni de supprimer un prop. Pour réagir à ces opérations, utilisez les [événements de prop](./events#spawnable-events).

## Propriétés statiques

| Nom | Description |
| --- | --- |
| `AllSpawnables : List<Spawnable>` | Tous les props de l’instance. |
| `MySpawnables : List<Spawnable>` | Props que le joueur local a fait apparaître. |
| `OthersSpawnables : List<Spawnable>` | Props que les joueurs distants ont fait apparaître. |

## Spawnable

Pour obtenir un objet `Spawnable`, utilisez `SpawnableAPI` ou la propriété `Player.Spawnables` d’un objet [Player](./player-api#player).

### Propriétés

| Propriété | Description |
| --- | --- |
| `SpawnableID : string` | Identifiant de la ressource du prop. |
| `SpawnableInstanceID : string` | Identifiant de cette instance du prop. Il permet de distinguer plusieurs exemplaires d’un même prop. |
| `IsSpawnedByMe : bool` | Indique si le joueur local a fait apparaître le prop. |
| `Spawner : Player` | L’objet [Player](./player-api#player) du joueur qui a fait apparaître le prop. |
| `RootGameObject : GameObject` | Le GameObject racine du prop. |
| `RootTransform : Transform` | Le Transform racine du prop. |

Les objets racines des props des autres joueurs sont considérés comme du contenu externe. Vous y avez accès en lecture seule. La page [Contexte et autorisations](./context-and-permissions) détaille cette règle.

### Image du prop

| Méthode | Description |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Demande l’image du prop. Passez `true` pour recevoir une `Texture` au lieu d’une `Texture2D`. |
| `callback(texture, spawnableId)` | Fonction appelée avec la texture (ou `nil` si le téléchargement échoue) et l’identifiant du prop. |

La méthode s’utilise comme dans l’[exemple sur l’image de profil du joueur et l’image de l’avatar](../examples/player-profile-picture).
