---
title: "PlayerAPI"
description: "PlayerAPI und Player-Objekte liefern Spielerlisten, Kernparameter und Positionen. Beim lokalen Spieler kannst du Bewegung, Teleport und IK steuern."
tags: [lua, api, player]
source: "ABI_RC.API.Player (Assembly-CSharp.dll)"
sourceHash: "29735b42b2a8"
---

`PlayerAPI` listet die Spieler in der Instanz auf und liefert dir [Spielerobjekte](#player). Für jeden Spieler kannst du seine Identität, die Kernparameter des Animators und seine Positionen abfragen. Beim lokalen Spieler kannst du außerdem die Bewegung, Teleports, den Flugmodus, den Avatarwechsel und die IK-Gewichtungen steuern. Die meisten dieser Funktionen hängen davon ab, wem der Inhalt gehört und was der Spieler in seinen Bewegungseinstellungen erlaubt. Rückrufe beim Beitritt und Verlassen findest du unter [Spielerereignisse](./events#player-events).

## Statische Funktionen [#static-functions]

| Name | Beschreibung |
| --- | --- |
| `FindPlayerByUsername(string username) : Player` | Der Spieler mit diesem Benutzernamen oder `nil`. |
| `FindPlayerByUserId(string userId) : Player` | Der Spieler mit dieser Benutzer-ID oder `nil`. |
| `GetClosestPlayer(Vector3 position) : Player` | Der Spieler, der `position` am nächsten ist. Das kann auch der lokale Spieler sein. |
| `IsFriendsWith(string userId) : bool` | Gibt an, ob der lokale Spieler mit diesem Benutzer befreundet ist. |

## Statische Eigenschaften

| Name | Beschreibung |
| --- | --- |
| `LocalPlayer : Player` | Der lokale Spieler. |
| `AllPlayers : List<Player>` | Alle Spieler einschließlich des lokalen Spielers. |
| `RemotePlayers : List<Player>` | Alle anderen Spieler. |
| `PlayerCount : int` | Anzahl der Spieler einschließlich des lokalen Spielers. |

## Spieler [#player]

Ein `Player` steht entweder für den lokalen Spieler oder für einen anderen Spieler. Die Member in diesem Abschnitt funktionieren bei beiden. Wenn du eine Spielerreferenz speicherst, prüfe sie vor der Verwendung mit `IsValid(player)`. Sobald der Spieler die Instanz verlässt, wird die Referenz ungültig.

### Eigenschaften

| Name | Beschreibung |
| --- | --- |
| `IsLocal : bool` | Gibt an, ob dies der lokale Spieler ist. |
| `IsRemote : bool` | Gibt an, ob dies ein anderer Spieler ist. |
| `Username : string` | Benutzername des Spielers. |
| `UserID : string` | Benutzer-ID des Spielers. Verwende diese ID, um Spieler eindeutig zuzuordnen. |
| `Avatar : Avatar` | Der [Avatar](./avatar-api#avatar) des Spielers. |
| `Spawnables : List<Spawnable>` | Props, die der Spieler gespawnt hat (siehe [Spawnable](./spawnable-api#spawnable)). |
| `Core` | Die [Kernparameter](#core-parameters) des Spielers. |
| `IsNameplateActive : bool` | Gibt an, ob für diesen Spieler ein Namensschild angezeigt wird. Maßgeblich ist die jeweilige Einstellung für das eigene Namensschild oder die Namensschilder anderer Spieler. |

### Kernparameter [#core-parameters]

`Player.Core` bietet schreibgeschützten Zugriff auf die Kernparameter des Avatar-Animators. Das Spiel setzt diese Werte für die Avataranimation. Sie können daher von den direkten Eingaben des Spielers abweichen. Unter [Animator-Parameter](/avatars/animator-parameters/) erfährst du, wie die einzelnen Werte zustande kommen.

| Name | Beschreibung |
| --- | --- |
| `Core.MovementX : float` | Wert für die seitliche Bewegung, von `-1.0` bis `1.0`. |
| `Core.MovementY : float` | Wert für die Vorwärtsbewegung, von `-1.0` bis `1.0`. |
| `Core.GestureLeft : float` | Geste der linken Hand, von `-1.0` bis `6.0`. Von `0.0` bis `1.0` schließt sich die Faust stufenlos. Siehe [Gestenwerte](#gesture-values). |
| `Core.GestureLeftIdx : float` | Gestenwert der linken Hand, auf die nächste ganze Zahl gerundet. |
| `Core.GestureRight : float` | Geste der rechten Hand, mit demselben Wertebereich. |
| `Core.GestureRightIdx : float` | Gestenwert der rechten Hand, auf die nächste ganze Zahl gerundet. |
| `Core.Crouching : bool` | Der Spieler duckt sich. |
| `Core.Prone : bool` | Der Spieler liegt bäuchlings. |
| `Core.Flying : bool` | Der Spieler fliegt oder nutzt die Steuerung für Schwerelosigkeit. |
| `Core.Sitting : bool` | Der Spieler sitzt. |
| `Core.Swimming : bool` | Der Spieler schwimmt. |
| `Core.Grounded : bool` | Der Spieler hat Bodenkontakt. Gilt auch beim Schwimmen, Sitzen und im Pausenmodus. |
| `Core.AFK : bool` | Der Spieler ist abwesend. Der Zustand greift beim Absetzen des VR-Headsets mit aktiver AFK-Erkennung oder über den AFK-Toggle. |
| `Core.Toggle : int` | Gewählter Toggle-Zustand, von `0` bis `7`. |
| `Core.Emote : int` | Emote, das abgespielt werden soll, von `0` (kein Emote) bis `8`. Beim lokalen Spieler springt der Wert nach dem Setzen innerhalb von 0,1 Sekunden auf `0` zurück. |
| `Core.CancelEmote : bool` | Gibt an, ob das Emote abgebrochen werden soll, etwa wenn der Spieler sich bewegt. |
| `Core.VisemeIdx : int` | Aktueller Visemindex, von `0` bis `14`. Siehe [Visemwerte](#viseme-values). |
| `Core.VisemeLoudness : float` | Visemlautstärke, von `0.0` bis `1.0`. |
| `Core.DistanceTo : float` | Entfernung zum lokalen Spieler in Metern. Beim lokalen Spieler selbst ist der Wert immer `0.0`. |

:::note[Coming in public-nightly]
Seit Build 27075534 (2026-12-02) geben `Core.GestureLeftIdx` und `Core.GestureRightIdx` auch dann die gerundeten Gestenwerte zurück, wenn der Animator Controller des Avatars keinen gleichnamigen Parameter hat. Zuvor wurden die Werte nur aktualisiert, wenn der jeweilige Parameter existierte. Bei anderen Spielern ist `Core.CancelEmote` normalerweise nur dann `true`, wenn ein Emote läuft und der Spieler sich bewegt. Andernfalls ist der Wert `false`. Wenn der Avatar wieder sichtbar wird oder im Zusammenhang mit einer Todesanimation im Kampf kann das Spiel den Wert bis zur nächsten regulären Aktualisierung auf `true` setzen.
:::

#### Gestenwerte [#gesture-values]

Die Werte entsprechen dem CCK-Enum `ABI.CCK.Scripts.CVRCommon.GestureIndex` in `Assembly-CSharp.dll`.

| Wert | Geste |
| --- | --- |
| `-1` | Offene Hand |
| `0` | Neutral |
| `0` bis `1` | Faust (stufenlos, bei `1` ganz geschlossen) |
| `2` | Daumen hoch |
| `3` | Fingerpistole |
| `4` | Zeigen |
| `5` | Victory-Zeichen (Peace) |
| `6` | Rock-and-Roll-Zeichen |

Unter [Handgesten](/avatars/hand-gestures/) erfährst du, wie die verschiedenen Eingabegeräte diese Werte erzeugen.

#### Visemwerte [#viseme-values]

| Index | Visem | Index | Visem | Index | Visem |
| --- | --- | --- | --- | --- | --- |
| `0` | sil | `5` | kk | `10` | aa |
| `1` | PP | `6` | CH | `11` | E |
| `2` | FF | `7` | SS | `12` | I |
| `3` | TH | `8` | nn | `13` | O |
| `4` | DD | `9` | RR | `14` | U |

### Position und Ausrichtung

| Name                         | Beschreibung                                    |
|------------------------------|------------------------------------------------|
| `GetPosition() : Vector3` | Aktuelle Position des Spielers im Weltkoordinatensystem. |
| `GetRotation() : Quaternion` | Aktuelle Rotation des Spielers im Weltkoordinatensystem. |
| `GetForward(): Vector3` | Richtungsvektor, der für den Spieler nach vorn zeigt. |

### Blick- und Sprachposition

| Name                                   | Beschreibung                               |
|----------------------------------------|-------------------------------------------|
| `GetViewPointPosition() : Vector3` | Blickposition im Weltkoordinatensystem. |
| `GetViewPointRotation() : Quaternion` | Rotation an der Blickposition im Weltkoordinatensystem. |
| `GetVoicePointPosition() : Vector3` | Sprachposition im Weltkoordinatensystem. |
| `GetVoicePointRotation() : Quaternion` | Rotation an der Sprachposition im Weltkoordinatensystem. |

### Schwerkraft

| Name                              | Beschreibung                                    |
|-----------------------------------|------------------------------------------------|
| `GetGravity() : Vector3` | Aktueller Schwerkraftvektor, der auf den Spieler wirkt. |
| `GetGravityDirection() : Vector3` | Richtung der Schwerkraft, die auf den Spieler wirkt. |

### Profilbild [#profile-picture]

Das Bild muss erst heruntergeladen werden. `RequestProfileImage` gibt deshalb keinen Wert zurück und ruft deine Funktion auf, sobald die Anfrage abgeschlossen ist. Den gesamten Ablauf siehst du im [Beispiel zu Spielerprofil und Avatarbild](../examples/player-profile-picture).

| Name | Beschreibung |
| --- | --- |
| `RequestProfileImage(function callback, bool castToTexture = false) : void` | Fordert das Profilbild des Spielers an. Übergib als zweites Argument `true`, wenn du eine `Texture` statt einer `Texture2D` brauchst, etwa für `Material.SetTexture`. |
| `callback(texture, userId)` | Erhält die Textur und die Benutzer-ID des Spielers. Falls der Download fehlschlägt, erhält die Funktion anstelle der Textur `nil`. |

### Namensschild

| Name | Beschreibung |
| --- | --- |
| `GetNameplatePosition() : Vector3` | Position des Namensschilds über dem Spieler im Weltkoordinatensystem. |

## Lokaler Spieler [#local-player]

Die folgenden Member liefern nur für den lokalen Spieler Werte. Bei anderen Spielern geben die Getter `nil` zurück, und die Methoden haben keine Wirkung.

### Zugriffsregeln [#who-can-call-what]

Zusätzlich zu den [Kontextregeln](./context-and-permissions) gelten zwei Prüfungen.

Die Methoden `Respawn`, `SetFlight`, `SetImmobilized`, `SwitchAvatar` und `SetBodyControl*` setzen voraus, dass der Besitzerkontext des Skripts lokal ist. Das gilt für jedes Weltskript, für Skripte auf dem Avatar, den du trägst (`IsWornByMe`), und für Skripte auf Props, die du gespawnt hast (`IsSpawnedByMe`). Alle anderen Skripte erhalten einen Zugriffsfehler.

Die Bewegungsmethoden (`SetPosition`, `SetRotation`, `SetControllerVelocity`, `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint`, `TeleportPlayerTo`) kannst du aus jedem Skript aufrufen. Das Spiel führt die Bewegung aber nur aus, wenn die Einstellung *move without user input* des Spielers die Quelle des Skripts zulässt. Weltskripte und von der Welt gespawnte Props sind immer erlaubt. Bei Avatar- und Prop-Skripten entscheidet die Einstellung. Standardmäßig erlaubt sie Inhalte, die der lokale Spieler oder ein Freund trägt oder gespawnt hat. Bei Avataren und Props funktionieren `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint` und die meisten Überladungen von `TeleportPlayerTo` außerdem nur in Welten, die das Fliegen erlauben. Wenn ein Bewegungsaufruf aus deinem Avatar keine Wirkung zeigt, prüfe zuerst diese beiden Einstellungen.

### Eigenschaften

| Name | Beschreibung |
| --- | --- |
| `IsAuthenticated : bool` | Gibt an, ob der Spieler authentifiziert ist. |
| `IsUsingVR : bool` | Gibt an, ob der Spieler im VR-Modus ist. |
| `ImmersionDepth : float` | Gibt an, wie tief der Spieler im Wasser ist, von `0` (nicht eingetaucht) bis `1` (vollständig unter Wasser). |
| `IsImmobilized : bool` | Gibt an, ob die Bewegung des Spielers gesperrt ist. |
| `IsFlying : bool` | Gibt an, ob der Spieler fliegt. |
| `IsFlyingWithNoClip : bool` | Gibt an, ob der Spieler mit No-Clip fliegt. |
| `IsFlightAllowed : bool` | Gibt an, ob die aktuelle Welt das Fliegen erlaubt. |

### Methoden

| Name | Beschreibung |
| --- | --- |
| `GetHeadingOffset() : float` | Winkel zwischen der Vorwärtsrichtung des VR-Spielbereichs und der aktuellen Vorwärtsrichtung des Spielers. |
| `GetPlaySpaceScale() : float` | Verhältnis der Avatargröße zur tatsächlichen Körpergröße des Spielers. |
| `GetPlaySpaceOffset() : Vector3` | Lokaler Versatz von der Mitte des VR-Spielbereichs zur Position des Spielers. |
| `GetControllerVelocity() : Vector3` | Aktueller Geschwindigkeitsvektor des Spielercontrollers. |

### Bewegung

| Name | Beschreibung |
| --- | --- |
| `Respawn() : void` | Löst einen Respawn des Spielers aus. Nur bei lokalem Besitzerkontext. |
| `SetFlight(bool flightEnable, bool noClipEnabled) : void` | Schaltet Flugmodus und No-Clip ein oder aus. Nur bei lokalem Besitzerkontext. |
| `SetImmobilized(bool isImmobilized) : void` | Sperrt die Bewegung des Spielers oder gibt sie frei. Nur bei lokalem Besitzerkontext. |
| `AddForce(Vector3 force, ForceMode forceMode = Force) : void` | Übt eine Kraft auf den Spieler aus. |
| `LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity = false, bool overrideLateralVelocity = false) : void` | Schleudert den Spieler mit der angegebenen Geschwindigkeit in die vorgegebene Richtung. |
| `ResetAllForces() : void` | Setzt alle Kräfte zurück, die auf den Spieler wirken. |
| `PauseGroundConstraint() : void` | Setzt die Bodenhaftung für 0,1 Sekunden aus, damit der Spieler abheben kann. |
| `SetControllerVelocity(Vector3 velocity) : void` | Setzt den Geschwindigkeitsvektor des Spielercontrollers. |
| `SetPosition(Vector3 worldPosition) : void` | Versetzt den Spieler ohne Interpolation, Bodenanpassung oder Übernahme der bisherigen Geschwindigkeit. Für mehr Kontrolle nutze die [Teleportation](#teleportation). |
| `SetRotation(Quaternion worldRotation) : void` | Dreht den Spieler nach denselben Regeln. |

### Teleportation

| Name | Beschreibung |
| --- | --- |
| `TeleportPlayerTo(Vector3 targetPos, bool interpolate, bool updateGround, bool preserveVelocity = false, Quaternion? rotationDifference = nil)` | Teleportiert den Spieler an eine Position und wendet optional eine relative Drehung an. |
| `TeleportPlayerTo(Vector3 targetPos, Vector3 targetEulerRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teleportiert den Spieler an eine Position und richtet ihn anhand von Eulerwinkeln aus. |
| `TeleportPlayerTo(Vector3 targetPos, Quaternion targetRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teleportiert den Spieler an eine Position mit der angegebenen Rotation. Diese Überladung prüft die Flugfreigabe der Welt nicht. |
| `TeleportPlayerTo(Transform targetTransform, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teleportiert den Spieler an die Position und in die Ausrichtung eines Transforms. |

### Avatarverwaltung

| Name | Beschreibung |
| --- | --- |
| `SwitchAvatar(string avatarId) : bool` | Lädt einen Avatar für den lokalen Spieler. Gibt `false` zurück, solange die gemeinsame Wartezeit von drei Sekunden für Avatarwechsel läuft. Nur bei lokalem Besitzerkontext. |

### IK-Steuerung [#ik-control]

#### Eigenschaften

| Name | Beschreibung |
| --- | --- |
| `IKLeftWristToPalmAxis : Vector3` | Lokale Achse des linken Handknochens, die vom Handgelenk zur Handfläche zeigt. |
| `IKLeftPalmToThumbAxis : Vector3` | Lokale Achse des linken Handknochens, die von der Handfläche zum Daumen zeigt. |
| `IKRightWristToPalmAxis : Vector3` | Entsprechende Achse der rechten Hand. |
| `IKRightPalmToThumbAxis : Vector3` | Entsprechende Achse der rechten Hand. |

#### Methoden

Alle Gewichtungen reichen von `0.0` bis `1.0`. Die Methoden setzen einen lokalen Besitzerkontext voraus.

| Name | Beschreibung |
| --- | --- |
| `SetBodyControlHeadWeight(float value) : void` | Gewichtung für den Kopf im System zur Körpersteuerung. |
| `SetBodyControlPelvisWeight(float value) : void` | Gewichtung für das Becken im System zur Körpersteuerung. |
| `SetBodyControlLeftArmWeight(float value) : void` | Gewichtung für den linken Arm im System zur Körpersteuerung. |
| `SetBodyControlRightArmWeight(float value) : void` | Gewichtung für den rechten Arm im System zur Körpersteuerung. |
| `SetBodyControlLeftLegWeight(float value) : void` | Gewichtung für das linke Bein im System zur Körpersteuerung. |
| `SetBodyControlRightLegWeight(float value) : void` | Gewichtung für das rechte Bein im System zur Körpersteuerung. |
| `SetBodyControlLocomotionWeight(float value) : void` | Gewichtung für die Fortbewegung im System zur Körpersteuerung. |
