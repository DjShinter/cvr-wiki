---
title: "SpawnableAPI"
description: "Mit SpawnableAPI listest du Props auf und fragst IDs, den Spieler, der ein Prop gespawnt hat, und Prop-Bilder ab."
tags: [lua, api, props]
source: "ABI_RC.API.Spawnable (Assembly-CSharp.dll)"
sourceHash: "6c7e2df573be"
---

`SpawnableAPI` listet die Props in der Instanz auf. Für jedes [Spawnable](#spawnable) kannst du seine IDs, den Spieler, der es gespawnt hat, und sein Wurzelobjekt abfragen sowie ein Bild anfordern. Die API bietet keine Lua-Funktionen zum Spawnen oder Löschen von Props. Über die [Spawnable-Ereignisse](./events#spawnable-events) kannst du aber darauf reagieren, wenn ein Prop gespawnt oder gelöscht wird.

## Statische Eigenschaften

| Name | Beschreibung |
| --- | --- |
| `AllSpawnables : List<Spawnable>` | Alle Props in der Instanz. |
| `MySpawnables : List<Spawnable>` | Props, die der lokale Spieler gespawnt hat. |
| `OthersSpawnables : List<Spawnable>` | Props, die andere Spieler gespawnt haben. |

## Spawnable

Ein `Spawnable` bekommst du über `SpawnableAPI` oder über `Player.Spawnables` eines [Spielers](./player-api#player).

### Eigenschaften

| Eigenschaft | Beschreibung |
| --- | --- |
| `SpawnableID : string` | Asset-ID des Props. |
| `SpawnableInstanceID : string` | ID dieser gespawnten Instanz. Damit unterscheidest du mehrere Kopien desselben Props. |
| `IsSpawnedByMe : bool` | Gibt an, ob der lokale Spieler das Prop gespawnt hat. |
| `Spawner : Player` | Der [Spieler](./player-api#player), der das Prop gespawnt hat. |
| `RootGameObject : GameObject` | Das Wurzelobjekt des Props. |
| `RootTransform : Transform` | Der Wurzel-Transform des Props. |

Die Wurzelobjekte der Props anderer Spieler zählen als fremde Inhalte. Du hast darauf nur Lesezugriff. Details findest du unter [Kontext und Berechtigungen](./context-and-permissions).

### Prop-Bild

| Methode | Beschreibung |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Fordert das Prop-Bild an. Übergib `true`, wenn du eine `Texture` statt einer `Texture2D` brauchst. |
| `callback(texture, spawnableId)` | Erhält die Textur und die ID des Props. Falls der Download fehlschlägt, erhält die Funktion anstelle der Textur `nil`. |

Der Aufruf funktioniert genauso wie im [Beispiel zu Spielerprofil und Avatarbild](../examples/player-profile-picture).
