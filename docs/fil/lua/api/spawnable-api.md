---
title: "SpawnableAPI"
description: "Listahan ng mga prop mula sa global na SpawnableAPI, kasama ang mga ID, larawan at kung sino ang nag-spawn sa prop ayon sa bawat Spawnable object."
tags: [lua, api, props]
source: "ABI_RC.API.Spawnable (Assembly-CSharp.dll)"
sourceHash: "6c7e2df573be"
---

Inililista ng `SpawnableAPI` ang mga prop sa instance. Mula sa bawat [Spawnable](#spawnable), makukuha ang mga ID ng prop, ang manlalarong nag-spawn nito at ang root object. May method din para humiling ng larawan ng prop. Walang function sa Lua API para mag-spawn o mag-delete ng prop, pero maaaring tumugon sa mga aksiyong iyon gamit ang [Mga event ng spawnable](./events#spawnable-events).

## Mga static na property [#static-properties]

| Pangalan | Paglalarawan |
| --- | --- |
| `AllSpawnables : List<Spawnable>` | Buong listahan ng mga prop sa instance. |
| `MySpawnables : List<Spawnable>` | Mga prop na ini-spawn ng lokal na manlalaro. |
| `OthersSpawnables : List<Spawnable>` | Mga prop na ini-spawn ng mga remote na manlalaro. |

## Spawnable [#spawnable]

Makukuha ang `Spawnable` mula sa `SpawnableAPI` o sa `Player.Spawnables` ng isang [Player](./player-api#player).

### Mga property [#properties]

| Pangalan | Paglalarawan |
| --- | --- |
| `SpawnableID : string` | Asset ID ng prop. |
| `SpawnableInstanceID : string` | ID ng na-spawn na instance na ginagamit para matukoy kung aling kopya ng iisang prop ang tinutukoy. |
| `IsSpawnedByMe : bool` | Kung lokal na manlalaro ang nag-spawn ng prop. |
| `Spawner : Player` | Ang [Player](./player-api#player) na nag-spawn ng prop. |
| `RootGameObject : GameObject` | GameObject sa root ng prop. |
| `RootTransform : Transform` | Transform sa root ng prop. |

External content ang mga root object ng mga prop ng ibang manlalaro, kaya mababasa ang mga ito pero hindi mababago. Ipinaliliwanag ang tuntuning ito sa [Context at mga Pahintulot](./context-and-permissions).

### Larawan ng prop [#spawnable-picture]

| Pangalan | Paglalarawan |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Humihiling ng larawan ng prop. Ipasa ang `true` upang `Texture` ang matanggap sa halip na `Texture2D`. |
| `callback(texture, spawnableId)` | Tumatanggap ang callback ng texture (o `nil` kung nabigo ang pag-download) at ng ID ng prop. |

Ipinapakita ang parehong proseso sa halimbawang [Larawan sa Profile at Larawan ng Avatar](../examples/player-profile-picture).
