---
title: "SpawnableAPI"
description: "Ang global na SpawnableAPI at ang Spawnable object para sa mga listahan ng prop, pagkakakilanlan ng prop, nag-spawn nito at mga larawan ng prop."
tags: [lua, api, props]
source: "ABI_RC.API.Spawnable (Assembly-CSharp.dll)"
sourceHash: "a4798356247b"
---

Inililista ng `SpawnableAPI` ang mga prop sa instance. Makukuha sa bawat [Spawnable](#spawnable) ang mga ID nito, ang manlalarong nag-spawn nito, ang root object at ang method para humiling ng larawan. Hindi maaaring mag-spawn ng prop gamit ang API, pero maaaring tumugon sa pag-spawn at pag-delete sa pamamagitan ng [Mga event ng spawnable](./events#spawnable-events).

Maaaring alisin ng script ng prop ang sarili nitong prop. I-load ang CCK module gamit ang `require("CVR.CCK")`, hanapin ang component na `CVRSpawnable` ng prop gamit ang `gameObject.GetComponentInParent("ABI.CCK.Components.CVRSpawnable")` at tawagin ang `Delete()` sa component. Sa client ng nag-spawn nito, nade-delete ang prop para sa lahat. Sa ibang client, ang prop ay itinatago lamang para sa manlalarong iyon.

## Mga static na property [#static-properties]

| Pangalan | Paglalarawan |
| --- | --- |
| `AllSpawnables : List<Spawnable>` | Lahat ng prop sa instance. |
| `MySpawnables : List<Spawnable>` | Mga prop na ini-spawn ng lokal na manlalaro. |
| `OthersSpawnables : List<Spawnable>` | Mga prop na ini-spawn ng mga remote na manlalaro. |

## Spawnable [#spawnable]

Makukuha ang isang `Spawnable` mula sa `SpawnableAPI` o sa `Player.Spawnables` ng isang [Player](./player-api#player).

### Mga property [#properties]

| Property | Paglalarawan |
| --- | --- |
| `SpawnableID : string` | Asset ID ng prop. |
| `SpawnableInstanceID : string` | ID ng na-spawn na instance na nagtatangi sa bawat kopya ng parehong prop. |
| `IsSpawnedByMe : bool` | Kung lokal na manlalaro ang nag-spawn ng prop. |
| `Spawner : Player` | Ang [Player](./player-api#player) na nag-spawn nito. |
| `RootGameObject : GameObject` | GameObject sa root ng prop. |
| `RootTransform : Transform` | Transform sa root ng prop. |

Itinuturing na external content ang mga root object ng mga prop ng ibang manlalaro, kaya mababasa ang mga ito pero hindi mababago. Ipinaliliwanag ang tuntuning ito sa [Context at mga Pahintulot](./context-and-permissions).

### Larawan ng prop [#spawnable-picture]

| Method | Paglalarawan |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Humihiling ng larawan ng prop. Ipasa ang `true` para makatanggap ng `Texture` sa halip na `Texture2D`. |
| `callback(texture, spawnableId)` | Tinatawag kasama ang texture (o `nil` kung nabigo ang pag-download) at ang ID ng prop. |

Kapareho ang proseso ng nasa halimbawang [Larawan sa Profile at Larawan ng Avatar](../examples/player-profile-picture).
