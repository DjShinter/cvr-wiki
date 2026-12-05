---
title: "SpawnableAPI"
description: "Ang global na SpawnableAPI at ang Spawnable object para sa listahan ng mga prop, mga ID, kung sino ang nag-spawn at mga larawan ng prop."
tags: [lua, api, props]
source: "ABI_RC.API.Spawnable (Assembly-CSharp.dll)"
sourceHash: "6c7e2df573be"
---

Inililista ng `SpawnableAPI` ang mga prop sa instance. Sa bawat [Spawnable](#spawnable), makukuha mo ang mga ID, kung sino ang nag-spawn nito at ang root object. Puwede mo ring hingin ang larawan nito. Walang function sa Lua API para mag-spawn o mag-delete ng prop. Puwede kang tumugon sa pag-spawn at pag-delete gamit ang [Mga Event ng Spawnable](./events#spawnable-events).

## Mga static na property

| Pangalan | Paglalarawan |
| --- | --- |
| `AllSpawnables : List<Spawnable>` | Lahat ng prop sa instance. |
| `MySpawnables : List<Spawnable>` | Mga prop na ini-spawn ng lokal na manlalaro. |
| `OthersSpawnables : List<Spawnable>` | Mga prop na ini-spawn ng mga remote na manlalaro. |

## Spawnable

Makakakuha ka ng `Spawnable` mula sa `SpawnableAPI` o sa `Player.Spawnables` ng isang [Player](./player-api#player).

### Mga property

| Property | Paglalarawan |
| --- | --- |
| `SpawnableID : string` | Asset ID ng prop. |
| `SpawnableInstanceID : string` | ID ng na-spawn na instance. Gamitin ito para matukoy ang bawat kopya ng parehong prop. |
| `IsSpawnedByMe : bool` | Kung ang lokal na manlalaro ang nag-spawn ng prop. |
| `Spawner : Player` | Ang [Player](./player-api#player) na nag-spawn ng prop. |
| `RootGameObject : GameObject` | Root GameObject ng prop. |
| `RootTransform : Transform` | Root transform ng prop. |

Itinuturing na external content ang mga root object ng prop ng ibang manlalaro, kaya read-only ang access mo sa mga ito. Nasa [Context at mga Pahintulot](./context-and-permissions) ang tuntunin.

### Larawan ng spawnable

| Method | Paglalarawan |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Humihingi ng larawan ng prop. Ipasa ang `true` para makatanggap ng `Texture` sa halip na `Texture2D`. |
| `callback(texture, spawnableId)` | Tinatawag kasama ang texture (o `nil` kung pumalya ang pag-download) at ang ID ng prop. |

Pareho ang proseso sa [halimbawa ng larawan sa profile at larawan ng avatar ng manlalaro](../examples/player-profile-picture).
