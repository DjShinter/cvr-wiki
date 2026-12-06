---
title: "AvatarAPI"
description: "Zugriff auf Avatar-ID, Größe, Knochen, Animator-Parameter und Avatarbild über die globale Variable AvatarAPI und das Avatar-Objekt."
tags: [lua, api, avatar]
source: "ABI_RC.API.Avatar (Assembly-CSharp.dll)"
sourceHash: "09544e088ea5"
---

Die globale Variable `AvatarAPI` bietet zwei Eigenschaften für den Zugriff auf Avatare. `AvatarAPI.LocalAvatar` verweist auf den Avatar des lokalen Spielers, während `AvatarAPI.CurrentAvatar` den Avatar bezeichnet, auf dem das Skript läuft. Ein [Avatar-Objekt](#avatar) ermöglicht es, die ID, die Größe, die Knochen des Humanoid-Rigs und die Animator-Parameter abzufragen sowie das Avatarbild anzufordern. Die Callbacks beim Laden und Entfernen sind unter [Avatar-Ereignisse](./events#avatar-events) dokumentiert.

## Statische Eigenschaften [#static-properties]

| Name | Beschreibung |
| --- | --- |
| `LocalAvatar : Avatar` | Avatar des lokalen Spielers. |
| `CurrentAvatar : Avatar` | Avatar, auf dem das Skript läuft. Nur Avatar-Skripte können auf diese Eigenschaft zugreifen. Bei anderen Skripttypen führt der Zugriff zu einem Fehler. |

## Avatar [#avatar]

Ein `Avatar`-Objekt ist entweder über `AvatarAPI` oder über die Eigenschaft `Player.Avatar` eines [Spielers](./player-api#player) verfügbar.

### Eigenschaften [#properties]

| Eigenschaft | Beschreibung |
| --- | --- |
| `AvatarID : string` | Asset-ID des Avatars. |
| `Wearer : Player` | [Spieler](./player-api#player), der den Avatar trägt. |
| `IsLoaded : bool` | Gibt an, ob bereits ein Avatar geladen ist. |
| `IsHuman : bool` | Gibt an, ob der Animator des Avatars als humanoid eingerichtet ist. |

### Größe [#height]

| Methode | Beschreibung |
| --- | --- |
| `GetHeight() : float` | Liefert die Größe des Avatars. Ist kein Avatar geladen, wird die Höhe der Blickposition zurückgegeben. |
| `GetInitialHeight() : float` | Liefert die Ausgangsgröße des Avatars. Ist kein Avatar geladen, lautet der Rückgabewert `1.6`. |

### Knochen [#bones]

| Methode | Beschreibung |
| --- | --- |
| `HasBone(HumanBodyBones humanBone) : bool` | Gibt an, ob der angegebene Knochen im Humanoid-Rig des Avatars vorhanden ist. |
| `GetBonePosition(HumanBodyBones humanBone) : Vector3` | Position des Knochens im Weltkoordinatensystem. Fehlt der Knochen, lautet der Rückgabewert `nil`. |
| `GetBoneRotation(HumanBodyBones humanBone) : Quaternion` | Rotation des Knochens im Weltkoordinatensystem. Fehlt der Knochen, lautet der Rückgabewert `nil`. |
| `GetBonePositionAndRotation(HumanBodyBones humanBone) : Vector3, Quaternion` | Position und Rotation im Weltkoordinatensystem oder `nil`, falls der Knochen fehlt. |

Das Enum `HumanBodyBones` ist im Modul `UnityEngine` definiert. Einer seiner Werte ist `UnityEngine.HumanBodyBones.Head`.

### Animator-Parameter [#animator-parameters]

| Methode | Beschreibung |
| --- | --- |
| `HasParameter(string parameterName) : bool` | Gibt an, ob der angegebene Parameter im Animator des Avatars vorhanden ist. |
| `GetParameterAsBool(string parameterName) : bool` | Wert des Parameters als Bool oder `nil`, falls der Parameter fehlt. |
| `GetParameterAsInt(string parameterName) : int` | Wert des Parameters als Int oder `nil`, falls der Parameter fehlt. |
| `GetParameterAsFloat(string parameterName) : float` | Wert des Parameters als Float oder `nil`, falls der Parameter fehlt. |
| `SetParameter(string parameterName, bool/int/float value) : void` | Setzt den Parameter, nachdem der übergebene Wert in dessen tatsächlichen Typ umgewandelt wurde. |

Für `SetParameter` gelten dieselben Regeln wie für andere [Schreibzugriffe auf Animator-Parameter](/avatars/parameter-setters/). Da [Kernparameter](/avatars/animator-parameters/) wie `MovementX` und `GestureLeft` schreibgeschützt sind, werden Schreibversuche ohne Fehlermeldung ignoriert. Beim Avatar des lokalen Spielers verarbeitet `PlayerSetup.ChangeAnimatorParam` den Aufruf, sodass Änderungen an synchronisierten Parametern an andere Spieler übertragen werden und das AAS-Menü aktualisiert wird. Betrifft der Aufruf den Avatar eines anderen Spielers, ändert sich der Wert nur auf dem Client, auf dem der Aufruf erfolgt.

:::note[Vorschau in public-nightly]
Seit Build 27075534 (2026-12-02) bleibt `SetParameter` bei Float-, Int- und Bool-Parametern ohne Wirkung, wenn der übergebene Wert dem zuletzt vom Spiel geschriebenen Wert entspricht. Das gilt auch, wenn der Animator inzwischen direkt geändert wurde, etwa über einen Setter von `Animator` in Lua. Trigger-Parameter sind davon ausgenommen und werden bei jedem Aufruf erneut ausgelöst. Soll derselbe Wert bei einem weiteren Aufruf erneut wirksam werden, darf für den betreffenden Parameter nur eine der beiden Schreibmethoden verwendet werden. Weitere Einzelheiten stehen unter [Schreibzugriffe auf Animator-Parameter](/avatars/parameter-setters/).
:::

Da die Zugriffsprüfung weder den Skripttyp noch den Besitzer einschränkt, können auch Welt- und Prop-Skripte Parameter am lokalen Avatar setzen.

### Avatarbild [#avatar-picture]

Das Avatarbild muss zuerst heruntergeladen werden. Daher liefert `RequestImage` keinen Rückgabewert und ruft die übergebene Funktion erst auf, wenn die Anfrage abgeschlossen ist. Der Ablauf ist im [Beispiel zu Spielerprofil und Avatarbild](../examples/player-profile-picture) dargestellt.

| Methode | Beschreibung |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Fordert das Avatarbild an. Mit `true` erhält der Callback eine `Texture` anstelle einer `Texture2D`. |
| `callback(texture, avatarId)` | Der Callback erhält die Textur (bei einem fehlgeschlagenen Download `nil`) sowie die ID des Avatars. |
