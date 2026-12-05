---
title: "AvatarAPI"
description: "Die globale Variable AvatarAPI und das Avatar-Objekt liefern ID, Größe, Knochen, Animator-Parameter und das Avatarbild."
tags: [lua, api, avatar]
source: "ABI_RC.API.Avatar (Assembly-CSharp.dll)"
sourceHash: "09544e088ea5"
---

Über `AvatarAPI` hast du Zugriff auf zwei Avatare. `AvatarAPI.LocalAvatar` ist der Avatar des lokalen Spielers und `AvatarAPI.CurrentAvatar` ist der Avatar, auf dem das Skript läuft. Von einem [Avatar](#avatar) kannst du die ID, die Größe, humanoide Knochen und Animator-Parameter abfragen und das Avatarbild anfordern. Die Rückrufe beim Laden und Entfernen findest du unter [Avatar-Ereignisse](./events#avatar-events).

## Statische Eigenschaften [#static-properties]

| Name | Beschreibung |
| --- | --- |
| `LocalAvatar : Avatar` | Der Avatar des lokalen Spielers. |
| `CurrentAvatar : Avatar` | Der Avatar, auf dem dieses Skript läuft. Nur in Avatar-Skripten verfügbar. Andere Skripte erhalten einen Zugriffsfehler. |

## Avatar

Ein `Avatar`-Objekt bekommst du über `AvatarAPI` oder über `Player.Avatar` eines [Spielers](./player-api#player).

### Eigenschaften

| Eigenschaft | Beschreibung |
| --- | --- |
| `AvatarID : string` | Die Asset-ID des Avatars. |
| `Wearer : Player` | Der [Spieler](./player-api#player), der den Avatar trägt. |
| `IsLoaded : bool` | Gibt an, ob ein Avatar geladen ist. |
| `IsHuman : bool` | Gibt an, ob der Animator des Avatars humanoid ist. |

### Größe

| Methode | Beschreibung |
| --- | --- |
| `GetHeight() : float` | Gibt die Größe des Avatars zurück. Wenn kein Avatar geladen ist, gibt die Methode die Höhe der Blickposition zurück. |
| `GetInitialHeight() : float` | Gibt die ursprüngliche Größe des Avatars zurück. Wenn kein Avatar geladen ist, lautet der Rückgabewert `1.6`. |

### Knochen

| Methode | Beschreibung |
| --- | --- |
| `HasBone(HumanBodyBones humanBone) : bool` | Gibt an, ob der Avatar diesen humanoiden Knochen hat. |
| `GetBonePosition(HumanBodyBones humanBone) : Vector3` | Position des Knochens im Weltkoordinatensystem oder `nil`, wenn er fehlt. |
| `GetBoneRotation(HumanBodyBones humanBone) : Quaternion` | Rotation des Knochens im Weltkoordinatensystem oder `nil`, wenn er fehlt. |
| `GetBonePositionAndRotation(HumanBodyBones humanBone) : Vector3, Quaternion` | Beide Werte oder `nil`, wenn der Knochen fehlt. |

`HumanBodyBones` kommt aus dem Modul `UnityEngine`. Ein Beispiel ist `UnityEngine.HumanBodyBones.Head`.

### Animator-Parameter [#animator-parameters]

| Methode | Beschreibung |
| --- | --- |
| `HasParameter(string parameterName) : bool` | Gibt an, ob der Animator des Avatars diesen Parameter hat. |
| `GetParameterAsBool(string parameterName) : bool` | Der Parameterwert als bool oder `nil`, wenn der Parameter fehlt. |
| `GetParameterAsInt(string parameterName) : int` | Der Parameterwert als int oder `nil`, wenn der Parameter fehlt. |
| `GetParameterAsFloat(string parameterName) : float` | Der Parameterwert als float oder `nil`, wenn der Parameter fehlt. |
| `SetParameter(string parameterName, bool/int/float value) : void` | Setzt einen Parameter. Die Methode wandelt den Wert in den tatsächlichen Typ des Parameters um. |

Für `SetParameter` gelten die üblichen Regeln für den [Parameter-Schreibzugriff](/avatars/parameter-setters/). [Kernparameter](/avatars/animator-parameters/) wie `MovementX` oder `GestureLeft` sind schreibgeschützt. Schreibversuche werden ohne Fehlermeldung ignoriert. Beim Avatar des lokalen Spielers läuft der Aufruf über `PlayerSetup.ChangeAnimatorParam`. Synchronisierte Parameter erreichen dadurch andere Spieler und das AAS-Menü wird aktualisiert. Beim Avatar eines anderen Spielers ändert sich der Wert nur auf deinem Client.

:::note[Coming in public-nightly]
Seit Build 27075534 (2026-12-02) ändert `SetParameter` einen Parameter vom Typ float, int oder bool nur, wenn der übergebene Wert vom letzten Wert abweicht, den das Spiel für diesen Parameter geschrieben hat. Das gilt auch, wenn du den Animator zwischendurch direkt geändert hast, etwa über einen Setter von `Animator` in Lua. Trigger-Parameter lösen bei jedem Aufruf erneut aus. Wenn derselbe Wert bei einem weiteren Aufruf wieder wirksam werden soll, verwende für den Parameter nur eine der beiden Schreibmethoden. Details findest du unter [Parameter-Schreibzugriff](/avatars/parameter-setters/).
:::

Die Zugriffsprüfung erlaubt alle Skripttypen und Besitzer. Du kannst also auch aus einem Welt- oder Prop-Skript Parameter am lokalen Avatar setzen.

### Avatarbild [#avatar-picture]

Das Bild muss erst heruntergeladen werden. `RequestImage` gibt deshalb keinen Wert zurück und ruft deine Funktion auf, sobald die Anfrage abgeschlossen ist. Wie du die Methode benutzt, zeigt das [Beispiel zu Spielerprofil und Avatarbild](../examples/player-profile-picture).

| Methode | Beschreibung |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Fordert das Avatarbild an. Übergib `true`, wenn du eine `Texture` statt einer `Texture2D` brauchst. |
| `callback(texture, avatarId)` | Erhält die Textur und die Avatar-ID. Falls der Download fehlschlägt, erhält die Funktion anstelle der Textur `nil`. |
