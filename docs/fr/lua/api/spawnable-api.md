---
title: "SpawnableAPI"
description: "La variable globale SpawnableAPI et les objets Spawnable donnent accès à la liste des props, à leurs identifiants, aux joueurs qui les ont fait apparaître et à leurs images."
tags: [lua, api, props]
source: "ABI_RC.API.Spawnable (Assembly-CSharp.dll)"
sourceHash: "a4798356247b"
---

`SpawnableAPI` répertorie les props de l’instance. Chaque objet [Spawnable](#spawnable) contient les identifiants du prop, indique quel joueur l’a fait apparaître, donne accès à son objet racine et permet de demander son image. L’API ne permet pas de faire apparaître des props. Les [événements de prop](./events#spawnable-events) permettent toutefois de réagir à leur apparition ou à leur suppression.

Un script de prop peut supprimer le prop auquel il appartient. Chargez le module CCK avec `require("CVR.CCK")`, recherchez le composant `CVRSpawnable` du prop avec `gameObject.GetComponentInParent("ABI.CCK.Components.CVRSpawnable")` et appelez sa méthode `Delete()`. Sur le client du joueur qui a fait apparaître le prop, l’appel le supprime pour tous les joueurs. Sur tout autre client, il masque uniquement le prop pour le joueur concerné.

## Propriétés statiques [#static-properties]

| Nom | Description |
| --- | --- |
| `AllSpawnables : List<Spawnable>` | Ensemble des props de l’instance. |
| `MySpawnables : List<Spawnable>` | Props que le joueur local a fait apparaître. |
| `OthersSpawnables : List<Spawnable>` | Props que les joueurs distants ont fait apparaître. |

## Spawnable [#spawnable]

Le script peut obtenir un objet `Spawnable` via `SpawnableAPI` ou la propriété `Player.Spawnables` d’un objet [Player](./player-api#player).

### Propriétés [#properties]

| Propriété | Description |
| --- | --- |
| `SpawnableID : string` | Identifiant de la ressource du prop. |
| `SpawnableInstanceID : string` | Identifiant de cette instance du prop, permettant de distinguer plusieurs exemplaires d’un même prop. |
| `IsSpawnedByMe : bool` | Indique si le joueur local a fait apparaître le prop. |
| `Spawner : Player` | Objet [Player](./player-api#player) du joueur qui l’a fait apparaître. |
| `RootGameObject : GameObject` | GameObject racine du prop. |
| `RootTransform : Transform` | Transform racine du prop. |

Les objets racines des props apparus à l’initiative d’autres joueurs sont considérés comme du contenu externe. Ils sont donc accessibles en lecture seule. La page [Contexte et autorisations](./context-and-permissions) explique cette règle.

### Image du prop [#spawnable-picture]

| Méthode | Description |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Demande l’image du prop. Passez `true` pour obtenir une `Texture` au lieu d’une `Texture2D`. |
| `callback(texture, spawnableId)` | Appelée avec la texture (ou `nil` si le téléchargement échoue) et l’identifiant du prop. |

Le fonctionnement est le même que dans l’exemple [Images de profil et d’avatar](../examples/player-profile-picture).
