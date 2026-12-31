---
title: "SpawnableAPI"
description: "Die globale Variable SpawnableAPI und das Spawnable-Objekt liefern Prop-Listen, Kennungen der Props und die Spieler, die sie gespawnt haben. Außerdem lassen sich Prop-Bilder anfordern."
tags: [lua, api, props]
source: "ABI_RC.API.Spawnable (Assembly-CSharp.dll)"
sourceHash: "a4798356247b"
---

`SpawnableAPI` listet die Props in der Instanz auf. Über jedes [Spawnable](#spawnable) lassen sich dessen IDs, der Spieler, der es gespawnt hat, und das Wurzelobjekt abfragen sowie das Prop-Bild anfordern. Die API kann keine Props spawnen, über die [Spawnable-Ereignisse](./events#spawnable-events) lässt sich jedoch auf das Spawnen und Löschen von Props reagieren.

Ein Prop-Skript kann das eigene Prop entfernen. Dazu wird mit `require("CVR.CCK")` das CCK-Modul geladen, die Komponente `CVRSpawnable` des Props mit `gameObject.GetComponentInParent("ABI.CCK.Components.CVRSpawnable")` gesucht und darauf `Delete()` aufgerufen. Auf dem Client des Spielers, der das Prop gespawnt hat, wird das Prop dadurch für alle gelöscht. Auf jedem anderen Client wird es lediglich für den jeweiligen Spieler ausgeblendet.

## Statische Eigenschaften [#static-properties]

| Name | Beschreibung |
| --- | --- |
| `AllSpawnables : List<Spawnable>` | Alle Props in der Instanz. |
| `MySpawnables : List<Spawnable>` | Vom lokalen Spieler gespawnte Props. |
| `OthersSpawnables : List<Spawnable>` | Von anderen Spielern gespawnte Props. |

## Spawnable [#spawnable]

Ein `Spawnable` lässt sich über `SpawnableAPI` oder über `Player.Spawnables` eines [Player-Objekts](./player-api#player) abrufen.

### Eigenschaften [#properties]

| Eigenschaft | Beschreibung |
| --- | --- |
| `SpawnableID : string` | Asset-ID des Props. |
| `SpawnableInstanceID : string` | ID der gespawnten Instanz, anhand derer sich mehrere Kopien desselben Props unterscheiden lassen. |
| `IsSpawnedByMe : bool` | Gibt an, ob der lokale Spieler das Prop gespawnt hat. |
| `Spawner : Player` | [Spieler](./player-api#player), der das Prop gespawnt hat. |
| `RootGameObject : GameObject` | Wurzelobjekt des Props. |
| `RootTransform : Transform` | Wurzel-Transform des Props. |

Die Wurzelobjekte von Props anderer Spieler gelten als fremde Inhalte und sind daher schreibgeschützt. Die Zugriffsregel ist unter [Kontext und Berechtigungen](./context-and-permissions) beschrieben.

### Prop-Bild [#spawnable-picture]

| Methode | Beschreibung |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Fordert das Prop-Bild an. Mit `true` erhält der Callback eine `Texture` anstelle einer `Texture2D`. |
| `callback(texture, spawnableId)` | Beim Aufruf werden die Textur (bei fehlgeschlagenem Download `nil`) und die ID des Props übergeben. |

Der Ablauf entspricht dem [Beispiel zu Spielerprofil und Avatarbild](../examples/player-profile-picture).
