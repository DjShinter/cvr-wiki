---
title: "SpawnableAPI"
description: "The SpawnableAPI global and the Spawnable object: prop lists, prop identity, spawner and prop pictures."
tags: [lua, api, props]
source: "ABI_RC.API.Spawnable (Assembly-CSharp.dll)"
---

`SpawnableAPI` lists the props in the instance. Each [Spawnable](#spawnable) gives you its IDs, its spawner, its root object and a picture request. The API can't spawn props, but you can react to spawns and deletions through the [Spawnable Events](./events#spawnable-events).

A prop script can remove its own prop: load the CCK module with `require("CVR.CCK")`, find the prop's `CVRSpawnable` component with `gameObject.GetComponentInParent("ABI.CCK.Components.CVRSpawnable")` and call `Delete()` on it. On the spawner's client that deletes the prop for everyone; on any other client it only hides the prop for that player.

## Static properties

| Name | Description |
| --- | --- |
| `AllSpawnables : List<Spawnable>` | Every prop in the instance. |
| `MySpawnables : List<Spawnable>` | Props spawned by the local player. |
| `OthersSpawnables : List<Spawnable>` | Props spawned by remote players. |

## Spawnable

You get a `Spawnable` either from `SpawnableAPI` or from `Player.Spawnables` on a [Player](./player-api#player).

### Properties

| Property | Description |
| --- | --- |
| `SpawnableID : string` | The prop's asset ID. |
| `SpawnableInstanceID : string` | ID of this spawned instance, which tells apart several copies of the same prop. |
| `IsSpawnedByMe : bool` | Whether the local player spawned the prop. |
| `Spawner : Player` | The [Player](./player-api#player) who spawned it. |
| `RootGameObject : GameObject` | The prop's root GameObject. |
| `RootTransform : Transform` | The prop's root transform. |

The root objects of other people's props count as external content, so you can read them but not change them. [Context & Permissions](./context-and-permissions) explains the rule.

### Spawnable picture

| Method | Description |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Requests the prop's picture. Pass `true` to receive a `Texture` instead of a `Texture2D`. |
| `callback(texture, spawnableId)` | Called with the texture (or `nil` if the download failed) and the prop's ID. |

It works the same way as in the [Player Profile and Avatar Picture example](../examples/player-profile-picture).
