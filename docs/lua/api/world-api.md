---
title: "WorldAPI"
description: "The WorldAPI global and the World object: the current world's ID and picture."
tags: [lua, api, world]
source: "ABI_RC.API.World (Assembly-CSharp.dll)"
---

TL;DR: `WorldAPI.CurrentWorld` is the world you are in. It exposes the world's ID and a picture request.

## Static Properties

| Name | Description |
| --- | --- |
| `CurrentWorld : World` | The current [World](#world). |

## World

### Properties

| Property | Description |
| --- | --- |
| `WorldID : string` | The world's asset ID. |

### World Picture

| Method | Description |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Requests the world's picture. Pass `true` to receive a `Texture` instead of a `Texture2D`. |
| `callback(texture, worldId)` | Called with the texture (or `nil` if the download failed) and the world's ID. |

The pattern is the same as in the [Player Profile and Avatar Picture example](../examples/player-profile-picture).
