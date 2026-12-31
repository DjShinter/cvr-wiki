---
title: "AvatarAPI"
description: "Die globale Variable AvatarAPI und das Avatar-Objekt ermöglichen den Zugriff auf Identität, Größe, Knochen, Animator-Parameter und Avatarbilder."
tags: [lua, api, avatar]
source: "ABI_RC.API.Avatar (Assembly-CSharp.dll)"
sourceHash: "5d8062948b73"
---

Über `AvatarAPI` lassen sich zwei Avatare ansprechen: `AvatarAPI.LocalAvatar` bezeichnet den Avatar des lokalen Spielers, `AvatarAPI.CurrentAvatar` den Avatar, auf dem das Skript ausgeführt wird. Ein [Avatar-Objekt](#avatar) erlaubt es, dessen ID, Größe, Knochen des Humanoid-Rigs und Animator-Parameter abzufragen sowie das Avatarbild anzufordern. Die Callbacks beim Laden und Entfernen sind unter [Avatar-Ereignisse](./events#avatar-events) dokumentiert.

## Statische Eigenschaften [#static-properties]

| Name | Beschreibung |
| --- | --- |
| `LocalAvatar : Avatar` | Avatar des lokalen Spielers. |
| `CurrentAvatar : Avatar` | Avatar, auf dem das Skript ausgeführt wird. Nur in Avatar-Skripten verfügbar. Beim Lesen der Eigenschaft in einem Prop- oder Weltskript tritt der Fehler `Access to property CurrentAvatar (get) denied in a PROP object context.` (bzw. `WORLD`) auf und das Skript wird beendet. |

## Avatar [#avatar]

Ein `Avatar`-Objekt lässt sich entweder über `AvatarAPI` oder über die Eigenschaft `Player.Avatar` eines [Spielers](./player-api#player) abrufen.

### Eigenschaften [#properties]

| Eigenschaft | Beschreibung |
| --- | --- |
| `AvatarID : string` | Asset-ID des Avatars. Solange kein Avatar geladen ist, wird eine leere Zeichenkette zurückgegeben. |
| `Wearer : Player` | [Spieler](./player-api#player), der den Avatar trägt. |
| `IsLoaded : bool` | Gibt an, ob der Avatar des Spielers auf dem lokalen Client geladen ist. Der Wert lautet `false`, während der Avatar geladen wird, wenn aufgrund einer Blockierung oder eines Fehlers das Lookalike oder das Ersatzmodell angezeigt wird sowie nachdem ein ausgeblendeter Avatar aus dem Speicher entfernt wurde (siehe [Avatar-Ereignisse](./events#avatar-events)). |
| `IsHuman : bool` | Gibt an, ob der Animator des Avatars humanoid ist. |

### Größe [#height]

| Methode | Beschreibung |
| --- | --- |
| `GetHeight() : float` | Gibt die Größe des Avatars zurück. Ist kein Avatar geladen, wird die Höhe der Blickposition geliefert. |
| `GetInitialHeight() : float` | Gibt die ursprüngliche Größe des Avatars zurück. Ist kein Avatar geladen, lautet der Rückgabewert `1.6`. |

### Knochen [#bones]

| Methode | Beschreibung |
| --- | --- |
| `HasBone(HumanBodyBones humanBone) : bool` | Prüft, ob der angegebene Knochen im Humanoid-Rig des Avatars vorhanden ist. |
| `GetBonePosition(HumanBodyBones humanBone) : Vector3` | Position des Knochens im Weltkoordinatensystem oder `nil`, falls er fehlt. |
| `GetBoneRotation(HumanBodyBones humanBone) : Quaternion` | Rotation des Knochens im Weltkoordinatensystem oder `nil`, falls er fehlt. |
| `GetBonePositionAndRotation(HumanBodyBones humanBone) : Vector3, Quaternion` | Beide Werte oder `nil`, falls der Knochen fehlt. |

Das Enum `HumanBodyBones` stammt aus dem Modul `UnityEngine`. Ein Beispiel für einen seiner Werte ist `UnityEngine.HumanBodyBones.Head`.

### Animator-Parameter [#animator-parameters]

| Methode | Beschreibung |
| --- | --- |
| `HasParameter(string parameterName) : bool` | Prüft, ob der Animator des Avatars den angegebenen Parameter enthält. |
| `GetParameterAsBool(string parameterName) : bool` | Parameter als boolescher Wert oder `nil`, falls er nicht existiert. |
| `GetParameterAsInt(string parameterName) : int` | Parameter als Int-Wert oder `nil`, falls er nicht existiert. |
| `GetParameterAsFloat(string parameterName) : float` | Parameter als Float-Wert oder `nil`, falls er nicht existiert. |
| `SetParameter(string parameterName, bool/int/float value) : void` | Setzt einen Parameter. Dabei wird der übergebene Wert in den tatsächlichen Typ des Parameters umgewandelt. |

Für `SetParameter` gelten dieselben Regeln wie für alle anderen [Schreibzugriffe auf Parameter](/avatars/parameter-setters/). Daher sind [Kernparameter](/avatars/animator-parameters/) wie `MovementX` oder `GestureLeft` schreibgeschützt und Schreibversuche werden ohne Fehlermeldung ignoriert. Beim Avatar des lokalen Spielers wirkt sich die Änderung genauso aus wie eine Änderung über das Menü. Synchronisierte Parameter werden an die anderen Spieler übertragen und die Advanced Avatar Settings im Quick Menu und im Main Menu zeigen den neuen Wert an. Beim Avatar eines anderen Spielers ändert sich der Wert ausschließlich auf dem lokalen Client.

Bei Float-, Int- und Bool-Parametern hat `SetParameter` keine Wirkung, wenn der übergebene Wert dem zuletzt vom Spiel gesetzten Wert entspricht. Das gilt auch, wenn der Wert zwischenzeitlich direkt im Animator geändert wurde (etwa über einen Setter von `Animator` in Lua). Trigger-Parameter sind davon ausgenommen und lösen bei jedem Aufruf erneut aus. Soll ein wiederholt übergebener Wert wirksam werden, dürfen die beiden Arten des Schreibzugriffs für denselben Parameter nicht kombiniert werden. Einzelheiten finden sich unter [Schreibzugriffe auf Parameter](/avatars/parameter-setters/).

Jedes Skript kann `SetParameter` unabhängig vom Inhalt und dessen Besitzer aufrufen. Somit lassen sich auch aus Welt- oder Prop-Skripten Parameter am lokalen Avatar setzen. Ist der Schalter für die Skriptausführung aktiviert, läuft ein Avatar-Skript nur beim Avatarträger. Entsprechend ändert `AvatarAPI.CurrentAvatar.SetParameter(...)` dessen eigenen Avatar und die synchronisierten Parameter werden an die anderen Spieler übertragen.

### Avatarbild [#avatar-picture]

Da das Bild zunächst heruntergeladen werden muss, liefert `RequestImage` keinen Rückgabewert und ruft die übergebene Funktion erst nach Abschluss der Anfrage auf. Die Anwendung zeigt das [Beispiel zu Spielerprofil und Avatarbild](../examples/player-profile-picture).

| Methode | Beschreibung |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Fordert das Avatarbild an. Bei Übergabe von `true` erhält der Callback eine `Texture` anstelle einer `Texture2D`. |
| `callback(texture, avatarId)` | Wird mit der Textur (bei fehlgeschlagenem Download mit `nil`) und der ID des Avatars aufgerufen. |
