---
title: "PlayerAPI"
description: "Die globale Variable PlayerAPI und das Player-Objekt liefern Spielerlisten, Kernparameter und Positionen. Beim lokalen Spieler lassen sich Bewegung, Teleportation und IK steuern."
tags: [lua, api, player]
source: "ABI_RC.API.Player (Assembly-CSharp.dll)"
sourceHash: "29735b42b2a8"
---

`PlayerAPI` listet die Spieler einer Instanz auf und liefert die zugehörigen [Spielerobjekte](#player), über die sich Identität, Kernparameter des Animators und Positionen abfragen lassen. Beim lokalen Spieler kann ein Skript außerdem die Bewegung, die Teleportation, den Flugmodus, den Avatarwechsel und die IK-Gewichtungen steuern. Für die meisten dieser Funktionen sind der Besitzerkontext und die Bewegungseinstellungen des lokalen Spielers maßgeblich. Die Callbacks beim Beitritt zur Instanz und beim Verlassen der Instanz sind unter [Spielerereignisse](./events#player-events) beschrieben.

## Statische Funktionen [#static-functions]

| Name | Beschreibung |
| --- | --- |
| `FindPlayerByUsername(string username) : Player` | Gibt den Spieler mit dem angegebenen Benutzernamen zurück oder `nil`, falls kein Spieler diesen Namen hat. |
| `FindPlayerByUserId(string userId) : Player` | Gibt den Spieler mit der angegebenen Benutzer-ID zurück oder `nil`, falls kein Spieler diese ID hat. |
| `GetClosestPlayer(Vector3 position) : Player` | Gibt den Spieler zurück, der `position` am nächsten ist. Die Suche schließt den lokalen Spieler ein. |
| `IsFriendsWith(string userId) : bool` | Prüft, ob der lokale Spieler mit dem angegebenen Benutzer befreundet ist. |

## Statische Eigenschaften [#static-properties]

| Name | Beschreibung |
| --- | --- |
| `LocalPlayer : Player` | Der lokale Spieler. |
| `AllPlayers : List<Player>` | Alle Spieler einschließlich des lokalen Spielers. |
| `RemotePlayers : List<Player>` | Alle Spieler außer dem lokalen Spieler. |
| `PlayerCount : int` | Anzahl der Spieler einschließlich des lokalen Spielers. |

## Spieler [#player]

Ein `Player` repräsentiert entweder den lokalen Spieler oder einen anderen Spieler. Die Eigenschaften und Methoden in diesem Abschnitt gelten für beide. Da eine Spielerreferenz beim Verlassen der Instanz ungültig wird, sollte eine gespeicherte Referenz vor der Verwendung mit `IsValid(player)` geprüft werden.

### Eigenschaften [#properties]

| Name | Beschreibung |
| --- | --- |
| `IsLocal : bool` | Gibt an, ob das Objekt den lokalen Spieler repräsentiert. |
| `IsRemote : bool` | Gibt an, ob das Objekt einen anderen Spieler repräsentiert. |
| `Username : string` | Benutzername des Spielers. |
| `UserID : string` | Benutzer-ID des Spielers. Zur Identifikation von Spielern ist ausschließlich diese ID vorgesehen. |
| `Avatar : Avatar` | Der [Avatar](./avatar-api#avatar) des Spielers. |
| `Spawnables : List<Spawnable>` | Die vom Spieler gespawnten Props (siehe [Spawnable](./spawnable-api#spawnable)). |
| `Core` | Die [Kernparameter](#core-parameters) des Spielers. |
| `IsNameplateActive : bool` | Gibt an, ob für den Spieler ein Namensschild angezeigt wird. Je nach Spieler gilt die Einstellung für das eigene Namensschild oder für die Namensschilder anderer Spieler. |

### Kernparameter [#core-parameters]

Über `Player.Core` lassen sich die Kernparameter des Avatar-Animators auslesen. Da das Spiel diese Werte zur Animation des Avatars setzt, können sie von den direkten Eingaben des Spielers abweichen. Wie die einzelnen Werte entstehen, ist unter [Animator-Parameter](/avatars/animator-parameters/) beschrieben.

| Name | Beschreibung |
| --- | --- |
| `Core.MovementX : float` | Seitlicher Bewegungswert im Bereich von `-1.0` bis `1.0`. |
| `Core.MovementY : float` | Bewegungswert in Vorwärtsrichtung im Bereich von `-1.0` bis `1.0`. |
| `Core.GestureLeft : float` | Gestenwert der linken Hand im Bereich von `-1.0` bis `6.0`. Der Bereich von `0.0` bis `1.0` gibt stufenlos an, wie weit die Hand zur Faust geschlossen ist (siehe [Gestenwerte](#gesture-values)). |
| `Core.GestureLeftIdx : float` | Auf die nächstgelegene ganze Zahl gerundeter Gestenwert der linken Hand. |
| `Core.GestureRight : float` | Gestenwert der rechten Hand mit demselben Wertebereich wie bei der linken. |
| `Core.GestureRightIdx : float` | Auf die nächstgelegene ganze Zahl gerundeter Gestenwert der rechten Hand. |
| `Core.Crouching : bool` | Gibt an, ob der Spieler in der Hocke ist. |
| `Core.Prone : bool` | Gibt an, ob der Spieler auf dem Bauch liegt. |
| `Core.Flying : bool` | Gibt an, ob der Spieler fliegt oder die Schwerelosigkeitssteuerung nutzt. |
| `Core.Sitting : bool` | Gibt an, ob der Spieler sitzt. |
| `Core.Swimming : bool` | Gibt an, ob der Spieler schwimmt. |
| `Core.Grounded : bool` | Gibt an, ob der Spieler Bodenkontakt hat. Auch beim Schwimmen, beim Sitzen und im Pausenmodus ist der Wert wahr. |
| `Core.AFK : bool` | Gibt an, ob der Spieler abwesend ist. Der Zustand wird über den AFK-Toggle oder, bei aktiver AFK-Erkennung, durch Absetzen des VR-Headsets gesetzt. |
| `Core.Toggle : int` | Ausgewählter Toggle-Zustand im Bereich von `0` bis `7`. |
| `Core.Emote : int` | Kennzeichnet das abzuspielende Emote mit einem Wert von `0` (kein Emote) bis `8`. Beim lokalen Spieler fällt der Wert innerhalb von 0,1 Sekunden nach dem Setzen auf `0` zurück. |
| `Core.CancelEmote : bool` | Gibt an, ob das Emote beendet werden soll, etwa weil sich der Spieler bewegt. |
| `Core.VisemeIdx : int` | Index des aktuellen Visems im Bereich von `0` bis `14` (siehe [Visemwerte](#viseme-values)). |
| `Core.VisemeLoudness : float` | Lautstärke des Visems im Bereich von `0.0` bis `1.0`. |
| `Core.DistanceTo : float` | Abstand zum lokalen Spieler in Metern. Für den lokalen Spieler beträgt der Abstand immer `0.0`. |

:::note[Vorschau in public-nightly]
Seit Build 27075534 (2026-12-02) wird der gerundete Gestenwert in `Core.GestureLeftIdx` und `Core.GestureRightIdx` auch dann aktualisiert, wenn der Animator Controller des Avatars keinen gleichnamigen Parameter enthält. Zuvor war der jeweilige Parameter dafür erforderlich. Bei anderen Spielern ist `Core.CancelEmote` normalerweise nur dann `true`, wenn ein Emote läuft und sich der Spieler bewegt, und sonst `false`. Beim erneuten Einblenden des Avatars oder im Zusammenhang mit einer Todesanimation im Kampf kann das Spiel den Wert dennoch bis zur nächsten regulären Aktualisierung auf `true` setzen.
:::

#### Gestenwerte [#gesture-values]

Für die Gestenwerte gilt das CCK-Enum `ABI.CCK.Scripts.CVRCommon.GestureIndex` in `Assembly-CSharp.dll`.

| Wert | Geste |
| --- | --- |
| `-1` | Offene Hand |
| `0` | Neutral |
| `0` bis `1` | Faust mit stufenloser Gewichtung (`1` entspricht einer ganz geschlossenen Faust) |
| `2` | Daumen hoch |
| `3` | Fingerpistole |
| `4` | Zeigegeste |
| `5` | Victory-Zeichen (Peace) |
| `6` | Rock-and-Roll-Zeichen |

Wie die einzelnen Eingabegeräte diese Werte erzeugen, ist unter [Handgesten](/avatars/hand-gestures/) beschrieben.

#### Visemwerte [#viseme-values]

| Index | Visem | Index | Visem | Index | Visem |
| --- | --- | --- | --- | --- | --- |
| `0` | sil | `5` | kk | `10` | aa |
| `1` | PP | `6` | CH | `11` | E |
| `2` | FF | `7` | SS | `12` | I |
| `3` | TH | `8` | nn | `13` | O |
| `4` | DD | `9` | RR | `14` | U |

### Position und Ausrichtung [#position-and-orientation]

| Name                         | Beschreibung                                    |
|------------------------------|------------------------------------------------|
| `GetPosition() : Vector3` | Aktuelle Spielerposition im Weltkoordinatensystem. |
| `GetRotation() : Quaternion` | Aktuelle Ausrichtung des Spielers im Weltkoordinatensystem. |
| `GetForward(): Vector3` | Richtungsvektor für die Vorwärtsrichtung des Spielers. |

### Blick- und Sprachposition [#view-and-voice-points]

| Name                                   | Beschreibung                               |
|----------------------------------------|-------------------------------------------|
| `GetViewPointPosition() : Vector3` | Blickposition im Weltkoordinatensystem. |
| `GetViewPointRotation() : Quaternion` | Ausrichtung an der Blickposition im Weltkoordinatensystem. |
| `GetVoicePointPosition() : Vector3` | Sprachposition im Weltkoordinatensystem. |
| `GetVoicePointRotation() : Quaternion` | Ausrichtung an der Sprachposition im Weltkoordinatensystem. |

### Schwerkraft [#gravity]

| Name                              | Beschreibung                                    |
|-----------------------------------|------------------------------------------------|
| `GetGravity() : Vector3` | Aktuell auf den Spieler wirkender Schwerkraftvektor. |
| `GetGravityDirection() : Vector3` | Richtung, in die die Schwerkraft auf den Spieler wirkt. |

### Profilbild [#profile-picture]

Da das Profilbild zunächst heruntergeladen werden muss, liefert `RequestProfileImage` keinen Rückgabewert. Stattdessen wird der übergebene Callback aufgerufen, sobald die Anfrage abgeschlossen ist. Das [Beispiel zu Spielerprofil und Avatarbild](../examples/player-profile-picture) zeigt den vollständigen Ablauf.

| Name | Beschreibung |
| --- | --- |
| `RequestProfileImage(function callback, bool castToTexture = false) : void` | Fordert das Profilbild des Spielers an. Mit `true` als zweitem Argument erhält der Callback eine `Texture` statt einer `Texture2D`, wie für `Material.SetTexture` erforderlich. |
| `callback(texture, userId)` | Dem Callback werden die Textur (bei fehlgeschlagenem Download `nil`) und die Benutzer-ID des Spielers übergeben. |

### Namensschild [#nameplate]

| Name | Beschreibung |
| --- | --- |
| `GetNameplatePosition() : Vector3` | Position des Namensschilds oberhalb des Spielers im Weltkoordinatensystem. |

## Lokaler Spieler [#local-player]

Die folgenden Eigenschaften und Methoden sind für den lokalen Spieler vorgesehen. Bei anderen Spielern geben die Getter `nil` zurück, während die übrigen Methoden ohne Wirkung bleiben.

### Zugriffsregeln [#who-can-call-what]

Zu den [Kontextregeln](./context-and-permissions) kommen zwei Zugriffsprüfungen hinzu.

Die Methoden `Respawn`, `SetFlight`, `SetImmobilized`, `SwitchAvatar` und `SetBodyControl*` erfordern einen lokalen Besitzerkontext. Diese Voraussetzung erfüllen alle Weltskripte sowie Skripte auf dem Avatar, den der lokale Spieler trägt (`IsWornByMe`), oder auf Props, die er gespawnt hat (`IsSpawnedByMe`). Bei Aufrufen aus anderen Skripten tritt ein Zugriffsfehler auf.

Die Bewegungsmethoden (`SetPosition`, `SetRotation`, `SetControllerVelocity`, `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint`, `TeleportPlayerTo`) lassen sich aus jedem Skript aufrufen. Ob das Spiel die Bewegung tatsächlich ausführt, hängt davon ab, ob die Einstellung *move without user input* die Herkunft des Skripts zulässt. Weltskripte und von der Welt gespawnte Props sind grundsätzlich zugelassen. Für Avatar- und Prop-Skripte gilt die Einstellung des Spielers, die standardmäßig Inhalte zulässt, die der lokale Spieler oder ein Freund trägt oder gespawnt hat. Bei Aufrufen aus Avataren oder Props setzen `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint` und die meisten Überladungen von `TeleportPlayerTo` außerdem voraus, dass die Welt das Fliegen erlaubt. Bleibt eine aus dem eigenen Avatar ausgelöste Bewegung aus, sollten zuerst diese beiden Einstellungen geprüft werden.

### Eigenschaften [#properties-1]

| Name | Beschreibung |
| --- | --- |
| `IsAuthenticated : bool` | Gibt an, ob der Spieler authentifiziert ist. |
| `IsUsingVR : bool` | Gibt an, ob der Spieler den VR-Modus nutzt. |
| `ImmersionDepth : float` | Eintauchtiefe des Spielers im Wasser, von `0` (nicht eingetaucht) bis `1` (vollständig unter Wasser). |
| `IsImmobilized : bool` | Gibt an, ob eine Bewegungssperre für den Spieler aktiv ist. |
| `IsFlying : bool` | Gibt an, ob der Spieler fliegt. |
| `IsFlyingWithNoClip : bool` | Gibt an, ob der Spieler im Flugmodus No-Clip nutzt. |
| `IsFlightAllowed : bool` | Gibt an, ob das Fliegen in der aktuellen Welt erlaubt ist. |

### Methoden [#methods]

| Name | Beschreibung |
| --- | --- |
| `GetHeadingOffset() : float` | Winkel zwischen den Vorwärtsrichtungen des VR-Spielbereichs und des Spielers zum Zeitpunkt des Aufrufs. |
| `GetPlaySpaceScale() : float` | Verhältnis der Höhe des Avatars zur tatsächlichen Körpergröße des Spielers. |
| `GetPlaySpaceOffset() : Vector3` | Versatz von der Mitte des VR-Spielbereichs zur Spielerposition im lokalen Koordinatensystem. |
| `GetControllerVelocity() : Vector3` | Aktueller Geschwindigkeitsvektor des Spielercontrollers. |

### Bewegung [#movement]

| Name | Beschreibung |
| --- | --- |
| `Respawn() : void` | Löst bei lokalem Besitzerkontext einen Respawn des Spielers aus. |
| `SetFlight(bool flightEnable, bool noClipEnabled) : void` | Aktiviert oder deaktiviert den Flugmodus und No-Clip. Der Aufruf erfordert einen lokalen Besitzerkontext. |
| `SetImmobilized(bool isImmobilized) : void` | Sperrt die Bewegung des Spielers oder hebt die Sperre auf. Der Aufruf erfordert einen lokalen Besitzerkontext. |
| `AddForce(Vector3 force, ForceMode forceMode = Force) : void` | Wendet die angegebene Kraft auf den Spieler an. |
| `LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity = false, bool overrideLateralVelocity = false) : void` | Schleudert den Spieler mit dem angegebenen Geschwindigkeitsvektor fort. |
| `ResetAllForces() : void` | Setzt sämtliche auf den Spieler wirkenden Kräfte zurück. |
| `PauseGroundConstraint() : void` | Hebt die Bodenhaftung für 0,1 Sekunden auf, damit sich der Spieler vom Boden lösen kann. |
| `SetControllerVelocity(Vector3 velocity) : void` | Legt den Geschwindigkeitsvektor des Spielercontrollers fest. |
| `SetPosition(Vector3 worldPosition) : void` | Versetzt den Spieler ohne Interpolation oder Bodenanpassung und übernimmt seine bisherige Geschwindigkeit dabei nicht. Über die [Teleportation](#teleportation) lässt sich das Verhalten genauer steuern. |
| `SetRotation(Quaternion worldRotation) : void` | Ändert die Ausrichtung des Spielers unter denselben Bedingungen wie beim Versetzen. |

### Teleportation [#teleportation]

| Name | Beschreibung |
| --- | --- |
| `TeleportPlayerTo(Vector3 targetPos, bool interpolate, bool updateGround, bool preserveVelocity = false, Quaternion? rotationDifference = nil)` | Teleportiert den Spieler an die Zielposition und wendet bei Bedarf eine relative Drehung an. |
| `TeleportPlayerTo(Vector3 targetPos, Vector3 targetEulerRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teleportiert den Spieler an die Zielposition und übernimmt die als Eulerwinkel angegebene Ausrichtung. |
| `TeleportPlayerTo(Vector3 targetPos, Quaternion targetRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teleportiert den Spieler an die Zielposition und übernimmt die angegebene Ausrichtung, ohne die Flugfreigabe der Welt zu prüfen. |
| `TeleportPlayerTo(Transform targetTransform, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Übernimmt beim Teleportieren die Position und Ausrichtung des angegebenen Transforms. |

### Avatarverwaltung [#avatar-management]

| Name | Beschreibung |
| --- | --- |
| `SwitchAvatar(string avatarId) : bool` | Lädt bei lokalem Besitzerkontext einen Avatar für den lokalen Spieler. Solange die gemeinsame Wartezeit von drei Sekunden für Avatarwechsel läuft, liefert die Methode `false`. |

### IK-Steuerung [#ik-control]

#### Eigenschaften [#properties-2]

| Name | Beschreibung |
| --- | --- |
| `IKLeftWristToPalmAxis : Vector3` | Lokale Achse am linken Handknochen vom Handgelenk zur Handfläche. |
| `IKLeftPalmToThumbAxis : Vector3` | Lokale Achse am linken Handknochen von der Handfläche zum Daumen. |
| `IKRightWristToPalmAxis : Vector3` | Entsprechende Achse am rechten Handknochen vom Handgelenk zur Handfläche. |
| `IKRightPalmToThumbAxis : Vector3` | Entsprechende Achse am rechten Handknochen von der Handfläche zum Daumen. |

#### Methoden [#methods-1]

Alle Gewichtungen liegen im Bereich von `0.0` bis `1.0` und lassen sich nur bei lokalem Besitzerkontext setzen.

| Name | Beschreibung |
| --- | --- |
| `SetBodyControlHeadWeight(float value) : void` | Setzt die Gewichtung für den Kopf bei der Körpersteuerung. |
| `SetBodyControlPelvisWeight(float value) : void` | Setzt die Gewichtung für das Becken bei der Körpersteuerung. |
| `SetBodyControlLeftArmWeight(float value) : void` | Setzt die Gewichtung für den linken Arm bei der Körpersteuerung. |
| `SetBodyControlRightArmWeight(float value) : void` | Setzt die Gewichtung für den rechten Arm bei der Körpersteuerung. |
| `SetBodyControlLeftLegWeight(float value) : void` | Setzt die Gewichtung für das linke Bein bei der Körpersteuerung. |
| `SetBodyControlRightLegWeight(float value) : void` | Setzt die Gewichtung für das rechte Bein bei der Körpersteuerung. |
| `SetBodyControlLocomotionWeight(float value) : void` | Setzt die Gewichtung für die Fortbewegung bei der Körpersteuerung. |
