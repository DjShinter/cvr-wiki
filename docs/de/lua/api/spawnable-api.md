---
title: "SpawnableAPI"
description: "Die globale Variable SpawnableAPI liefert Listen gespawnter Props. Über ein Spawnable-Objekt lassen sich das jeweilige Prop und der Spieler, der es gespawnt hat, identifizieren und das Prop-Bild anfordern."
tags: [lua, api, props]
source: "ABI_RC.API.Spawnable (Assembly-CSharp.dll)"
sourceHash: "6c7e2df573be"
---

`SpawnableAPI` listet die Props einer Instanz auf. Jedes [Spawnable](#spawnable) liefert die IDs des Props, sein Wurzelobjekt und den Spieler, der es gespawnt hat. Über dasselbe Objekt lässt sich auch das Prop-Bild anfordern. Die Lua-API enthält keine Funktionen zum Spawnen oder Löschen von Props, Skripte können aber über die [Spawnable-Ereignisse](./events#spawnable-events) auf beide Vorgänge reagieren.

## Statische Eigenschaften [#static-properties]

| Name | Beschreibung |
| --- | --- |
| `AllSpawnables : List<Spawnable>` | Vollständige Liste der Props in der Instanz. |
| `MySpawnables : List<Spawnable>` | Vom lokalen Spieler gespawnte Props. |
| `OthersSpawnables : List<Spawnable>` | Von anderen Spielern gespawnte Props. |

## Spawnable [#spawnable]

Ein `Spawnable` lässt sich über `SpawnableAPI` oder über `Player.Spawnables` beim zugehörigen [Spieler](./player-api#player) abrufen.

### Eigenschaften [#properties]

| Eigenschaft | Beschreibung |
| --- | --- |
| `SpawnableID : string` | Asset-ID des Props. |
| `SpawnableInstanceID : string` | ID, anhand derer sich mehrere gespawnte Instanzen desselben Props unterscheiden lassen. |
| `IsSpawnedByMe : bool` | Gibt an, ob das Prop vom lokalen Spieler gespawnt wurde. |
| `Spawner : Player` | Der [Spieler](./player-api#player), der das Prop gespawnt hat. |
| `RootGameObject : GameObject` | Das Wurzelobjekt des Props. |
| `RootTransform : Transform` | Der Wurzel-Transform des Props. |

Da die Wurzelobjekte der Props anderer Spieler als fremde Inhalte gelten, sind sie nur lesbar. Die Zugriffsregeln sind unter [Kontext und Berechtigungen](./context-and-permissions) beschrieben.

### Prop-Bild [#spawnable-picture]

| Methode | Beschreibung |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Fordert das Prop-Bild an. Mit `true` als zweitem Argument erhält der Callback eine `Texture` statt einer `Texture2D`. |
| `callback(texture, spawnableId)` | Dem Callback werden die Textur (bei fehlgeschlagenem Download `nil`) und die ID des Props übergeben. |

Der Ablauf entspricht dem [Beispiel zu Spielerprofil und Avatarbild](../examples/player-profile-picture).
