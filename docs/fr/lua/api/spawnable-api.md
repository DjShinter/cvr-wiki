---
title: "SpawnableAPI"
description: "Liste des props de l’instance, avec leurs identifiants, leurs images et les joueurs qui les ont fait apparaître, via la variable globale SpawnableAPI et les objets Spawnable."
tags: [lua, api, props]
source: "ABI_RC.API.Spawnable (Assembly-CSharp.dll)"
sourceHash: "6c7e2df573be"
---

`SpawnableAPI` répertorie les props de l’instance. Chaque objet [Spawnable](#spawnable) expose les identifiants et l’objet racine du prop, indique quel joueur l’a fait apparaître et permet de demander son image. L’API Lua ne fournit aucune fonction pour faire apparaître ou supprimer un prop, mais les [événements de prop](./events#spawnable-events) permettent aux scripts de réagir à son apparition ou à sa suppression.

## Propriétés statiques [#static-properties]

| Nom | Description |
| --- | --- |
| `AllSpawnables : List<Spawnable>` | Tous les props de l’instance. |
| `MySpawnables : List<Spawnable>` | Props que le joueur local a fait apparaître. |
| `OthersSpawnables : List<Spawnable>` | Props que les joueurs distants ont fait apparaître. |

## Spawnable [#spawnable]

Un objet `Spawnable` est accessible depuis `SpawnableAPI` ou via la propriété `Player.Spawnables` d’un objet [Player](./player-api#player).

### Propriétés [#properties]

| Propriété | Description |
| --- | --- |
| `SpawnableID : string` | Identifiant de la ressource du prop. |
| `SpawnableInstanceID : string` | Identifiant de cette instance du prop. Il permet de distinguer plusieurs exemplaires d’un même prop. |
| `IsSpawnedByMe : bool` | Indique si le joueur local a fait apparaître le prop. |
| `Spawner : Player` | L’objet [Player](./player-api#player) du joueur qui a fait apparaître le prop. |
| `RootGameObject : GameObject` | Le GameObject racine du prop. |
| `RootTransform : Transform` | Le Transform racine du prop. |

Les objets racines des props que d’autres joueurs ont fait apparaître relèvent du contenu externe et sont donc accessibles en lecture seule, conformément à la règle décrite dans [Contexte et autorisations](./context-and-permissions).

### Image du prop [#spawnable-picture]

| Méthode | Description |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Demande l’image du prop. Passez `true` pour recevoir une `Texture` au lieu d’une `Texture2D`. |
| `callback(texture, spawnableId)` | Fonction appelée avec la texture (ou `nil` si le téléchargement échoue) et l’identifiant du prop. |

La requête suit le même déroulement que dans l’exemple [Images de profil et d’avatar](../examples/player-profile-picture).
