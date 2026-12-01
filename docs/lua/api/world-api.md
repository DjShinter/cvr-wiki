---
title: "WorldAPI"
description: "The WorldAPI global and the World object: the current world's ID and picture."
tags: [lua, api, world]
source: "ABI_RC.API.World (Assembly-CSharp.dll)"
---

`WorldAPI.CurrentWorld` is the world you are in. It is a small API: all you can get from it is the world's ID and its picture.

## Static properties

| Name | Description |
| --- | --- |
| `CurrentWorld : World` | The current [World](#world). |

## World

### Properties

| Property | Description |
| --- | --- |
| `WorldID : string` | The world's asset ID. |

### World picture

| Method | Description |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Requests the world's picture. Pass `true` to receive a `Texture` instead of a `Texture2D`. |
| `callback(texture, worldId)` | Called with the texture (or `nil` if the download failed) and the world's ID. |

It works the same way as in the [Player Profile and Avatar Picture example](../examples/player-profile-picture).
