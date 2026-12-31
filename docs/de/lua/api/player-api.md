---
title: "PlayerAPI"
description: "Die globale Variable PlayerAPI und das Player-Objekt liefern Spielerlisten, Kernparameter des Animators und Positionen. Beim lokalen Spieler lassen sich Bewegung, Teleportation und IK steuern."
tags: [lua, api, player]
source: "ABI_RC.API.Player (Assembly-CSharp.dll)"
sourceHash: "f0df5179cb61"
---

`PlayerAPI` liefert für die Spieler in der Instanz eine Liste von [Player-Objekten](#player). Über diese Objekte lassen sich die Identität, die Kernparameter des Animators und die Positionen jedes Spielers abfragen. Beim lokalen Spieler lassen sich außerdem Bewegung, Teleportation, Flugmodus, Avatarwechsel und IK-Gewichtungen steuern. Einige dieser Funktionen setzen voraus, dass der lokale Spieler der Besitzer des Inhalts ist. Die Bewegung hängt zusätzlich von den Einstellungen des Spielers ab. Jeder Client kann stets nur seinen lokalen Spieler bewegen, sodass sich andere Spieler durch ein Skript nicht verschieben lassen. Die Callbacks beim Beitritt und Verlassen der Instanz sind unter [Spielerereignisse](./events#player-events) beschrieben.

## Statische Funktionen [#static-functions]

| Name | Beschreibung |
| --- | --- |
| `FindPlayerByUsername(string username) : Player` | Spieler mit exakt diesem Benutzernamen (Groß- und Kleinschreibung beachten) oder `nil`. |
| `FindPlayerByUserId(string userId) : Player` | Spieler mit dieser Benutzer-ID oder `nil`. |
| `GetClosestPlayer(Vector3 position) : Player` | Spieler (lokaler oder anderer Spieler) mit dem geringsten Abstand zu `position` oder `nil`, wenn sich im Umkreis von etwa 3 km kein Spieler befindet. |
| `IsFriendsWith(string userId) : bool` | Gibt an, ob der lokale Spieler mit diesem Benutzer befreundet ist. Auch für die eigene Benutzer-ID des lokalen Spielers lautet der Wert `true`. |

## Statische Eigenschaften [#static-properties]

| Name | Beschreibung |
| --- | --- |
| `LocalPlayer : Player` | Lokaler Spieler. |
| `AllPlayers : List<Player>` | Alle Spieler einschließlich des lokalen Spielers. |
| `RemotePlayers : List<Player>` | Alle anderen Spieler. |
| `PlayerCount : int` | Spieleranzahl einschließlich des lokalen Spielers. |

## Spieler [#player]

Ein `Player` repräsentiert den lokalen oder einen anderen Spieler. Die API-Elemente dieses Abschnitts gelten für beide. Da Spielerreferenzen beim Verlassen der Instanz ungültig werden, sollte eine zuvor gespeicherte Referenz vor der Verwendung mit `IsValid(player)` geprüft werden.

### Eigenschaften [#properties]

| Name | Beschreibung |
| --- | --- |
| `IsLocal : bool` | Gibt an, ob es sich um den lokalen Spieler handelt. |
| `IsRemote : bool` | Gibt an, ob es sich um einen anderen Spieler handelt. |
| `Username : string` | Benutzername des Spielers. |
| `UserID : string` | Benutzer-ID des Spielers. Zur eindeutigen Identifikation dient diese ID anstelle des Benutzernamens. |
| `Avatar : Avatar` | [Avatar](./avatar-api#avatar) des Spielers. |
| `Spawnables : List<Spawnable>` | Vom Spieler gespawnte Props (siehe [Spawnable](./spawnable-api#spawnable)). |
| `Core` | [Kernparameter](#core-parameters) des Spielers. |
| `IsNameplateActive : bool` | Gibt an, ob für diesen Spieler ein Namensschild angezeigt wird (Einstellung für das eigene Namensschild oder die Namensschilder anderer Spieler). |

### Kernparameter [#core-parameters]

Mit `Player.Core` lassen sich die Kernparameter des Avatar-Animators auslesen. Da das Spiel diese Werte für die Animation des Avatars setzt, können sie von den unmittelbaren Eingaben des Spielers abweichen. Die Entstehung der einzelnen Werte ist unter [Animator-Parameter](/avatars/animator-parameters/) beschrieben.

| Name | Beschreibung |
| --- | --- |
| `Core.MovementX : float` | Seitlicher Bewegungswert von `-1.0` bis `1.0`. |
| `Core.MovementY : float` | Bewegungswert in Vorwärtsrichtung von `-1.0` bis `1.0`. |
| `Core.GestureLeft : float` | Geste der linken Hand, von `-1.0` bis `6.0`. Der Bereich von `0.0` bis `1.0` gibt stufenlos an, wie weit die Hand zur Faust geschlossen ist. Siehe [Gestenwerte](#gesture-values). |
| `Core.GestureLeftIdx : float` | Auf die nächstgelegene ganze Zahl gerundeter Gestenwert der linken Hand. |
| `Core.GestureRight : float` | Geste der rechten Hand mit demselben Wertebereich. |
| `Core.GestureRightIdx : float` | Auf die nächstgelegene ganze Zahl gerundeter Gestenwert der rechten Hand. |
| `Core.Crouching : bool` | Der Spieler befindet sich in der Hocke. |
| `Core.Prone : bool` | Der Spieler liegt auf dem Bauch. |
| `Core.Flying : bool` | Der Spieler fliegt oder nutzt die Schwerelosigkeitssteuerung. |
| `Core.Sitting : bool` | Der Spieler sitzt. |
| `Core.Swimming : bool` | Der Spieler schwimmt. |
| `Core.Grounded : bool` | Der Spieler hat Bodenkontakt (auch beim Schwimmen, Sitzen oder im Pausenmodus ist der Wert wahr). |
| `Core.AFK : bool` | Der Spieler ist abwesend (abgesetztes VR-Headset bei aktiver AFK-Erkennung oder aktivierter AFK-Toggle). |
| `Core.Toggle : int` | Ausgewählter Toggle-Zustand von `0` bis `7`. |
| `Core.Emote : int` | Abzuspielendes Emote, von `0` (keines) bis `8`. Beim lokalen Spieler kehrt der Wert innerhalb von 0,1 s nach dem Setzen zu `0` zurück. |
| `Core.CancelEmote : bool` | Wahr, solange ein Emote beendet werden soll, etwa wenn sich der Spieler bewegt. |
| `Core.VisemeIdx : int` | Index des aktuellen Visems von `0` bis `14`. Siehe [Visemwerte](#viseme-values). |
| `Core.VisemeLoudness : float` | Lautstärke des Visems von `0.0` bis `1.0`. |
| `Core.DistanceTo : float` | Abstand zum lokalen Spieler in Metern. Beim lokalen Spieler immer `0.0`. |

`Core.GestureLeftIdx` und `Core.GestureRightIdx` liefern auch dann den gerundeten Gestenwert, wenn der Animator Controller des Avatars keinen gleichnamigen Parameter enthält. Bei anderen Spielern ist `Core.CancelEmote` normalerweise nur während eines laufenden Emotes bei gleichzeitiger Bewegung des Spielers `true` und ansonsten `false`. Beim erneuten Einblenden des Avatars oder im Zusammenhang mit einer Todesanimation im Kampf kann das Spiel den Wert dennoch bis zur nächsten regulären Aktualisierung auf `true` setzen. Vor 2026.4.0 wurden beide `Idx`-Werte nur aktualisiert, wenn der Animator Controller die entsprechenden Parameter deklarierte.

#### Gestenwerte [#gesture-values]

Die Werte entsprechen dem CCK-Enum `ABI.CCK.Scripts.CVRCommon.GestureIndex` in `Assembly-CSharp.dll`.

| Wert | Geste |
| --- | --- |
| `-1` | Offene Hand |
| `0` | Neutral |
| `0` bis `1` | Faust (stufenlose Gewichtung, `1` entspricht einer vollständig geschlossenen Faust) |
| `2` | Daumen hoch |
| `3` | Fingerpistole |
| `4` | Zeigegeste |
| `5` | Victory-Zeichen (Peace) |
| `6` | Rock-and-Roll-Zeichen |

Wie diese Werte mit den verschiedenen Eingabegeräten erzeugt werden, ist unter [Handgesten](/avatars/hand-gestures/) beschrieben.

#### Visemwerte [#viseme-values]

| Index | Visem | Index | Visem | Index | Visem |
| --- | --- | --- | --- | --- | --- |
| `0` | sil | `5` | kk | `10` | aa |
| `1` | PP | `6` | CH | `11` | E |
| `2` | FF | `7` | SS | `12` | I |
| `3` | TH | `8` | nn | `13` | O |
| `4` | DD | `9` | RR | `14` | U |

### Position und Ausrichtung [#position-and-orientation]

| Name | Beschreibung |
|------------------------------|------------------------------------------------|
| `GetPosition() : Vector3` | Aktuelle Position des Spielers im Weltkoordinatensystem. |
| `GetRotation() : Quaternion` | Aktuelle Ausrichtung des Spielers im Weltkoordinatensystem. |
| `GetForward(): Vector3` | Vektor in Vorwärtsrichtung des Spielers. |

### Blick- und Sprachposition [#view-and-voice-points]

| Name | Beschreibung |
|----------------------------------------|-------------------------------------------|
| `GetViewPointPosition() : Vector3` | Blickposition im Weltkoordinatensystem. |
| `GetViewPointRotation() : Quaternion` | Ausrichtung an der Blickposition im Weltkoordinatensystem. |
| `GetVoicePointPosition() : Vector3` | Sprachposition im Weltkoordinatensystem. |
| `GetVoicePointRotation() : Quaternion` | Ausrichtung an der Sprachposition im Weltkoordinatensystem. |

Solange ein anderer Spieler auf dem lokalen Client als Lookalike oder Ersatzfigur angezeigt wird, liefern diese vier Methoden die Blick- und Sprachpositionen beziehungsweise Ausrichtungen des Ersatzmodells, sodass die Werte dessen Kopfbewegungen folgen.

### Schwerkraft [#gravity]

| Name | Beschreibung |
|-----------------------------------|------------------------------------------------|
| `GetGravity() : Vector3` | Aktuell auf den Spieler wirkender Schwerkraftvektor. |
| `GetGravityDirection() : Vector3` | Richtung der auf den Spieler wirkenden Schwerkraft. |

### Profilbild [#profile-picture]

Da das Bild zunächst heruntergeladen werden muss, hat `RequestProfileImage` keinen Rückgabewert. Stattdessen wird die übergebene Funktion nach Abschluss der Anfrage aufgerufen. Das [Beispiel zu Spielerprofil und Avatarbild](../examples/player-profile-picture) zeigt den vollständigen Ablauf.

| Name | Beschreibung |
| --- | --- |
| `RequestProfileImage(function callback, bool castToTexture = false) : void` | Fordert das Profilbild des Spielers an. Mit `true` als zweitem Argument erhält der Callback eine `Texture` anstelle einer `Texture2D` (erforderlich für `Material.SetTexture`). |
| `callback(texture, userId)` | Beim Aufruf werden die Textur (bei fehlgeschlagenem Download `nil`) und die Benutzer-ID des Spielers übergeben. |

### Namensschild [#nameplate]

| Name | Beschreibung |
| --- | --- |
| `GetNameplatePosition() : Vector3` | Position des Namensschilds über dem Spieler im Weltkoordinatensystem. |

## Lokaler Spieler [#local-player]

Die folgenden API-Elemente liefern nur für den lokalen Spieler Werte. Bei anderen Spielern liefern die Getter `nil` und die Methoden bleiben ohne Wirkung.

### Zugriffsregeln [#who-can-call-what]

Zusätzlich zu den [Kontextregeln](./context-and-permissions) gelten zwei Zugriffsprüfungen.

Die dem Besitzer vorbehaltenen Methoden (`Respawn`, `SetFlight`, `SetImmobilized`, `SwitchAvatar`, `SetBodyControl*`) funktionieren nur, wenn der lokale Spieler der Besitzer des Inhalts ist, in dem das Skript ausgeführt wird. Das gilt für alle Weltskripte, für Avatar-Skripte auf dem Client des Avatarträgers (`IsWornByMe`) und für Prop-Skripte auf dem Client des Spielers, der das Prop gespawnt hat (`IsSpawnedByMe`). In allen anderen Fällen löst der Aufruf den Fehler `Access to method Respawn denied in a OTHER owner context.` aus und das Skript wird beendet.

Die Bewegungsmethoden (`SetPosition`, `SetRotation`, `SetControllerVelocity`, `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint`, `TeleportPlayerTo`) lassen sich aus jedem Skript aufrufen. Das Spiel führt die Bewegung jedoch nur aus, wenn die Einstellung *move without user input* des Spielers die Herkunft des Skripts zulässt. Weltskripte und von der Welt gespawnte Props sind immer zugelassen. Bei Avatar- und Prop-Skripten entscheidet die Einstellung, die standardmäßig Inhalte zulässt, die vom lokalen Spieler oder einem Freund getragen oder gespawnt wurden. Zusätzlich funktionieren `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint` und die meisten Überladungen von `TeleportPlayerTo` aus Avataren und Props nur, wenn die Welt das Fliegen erlaubt. Bleibt eine durch den eigenen Avatar ausgelöste Bewegung aus, sollten zuerst diese beiden Einstellungen geprüft werden.

### Eigenschaften [#properties-1]

| Name | Beschreibung |
| --- | --- |
| `IsAuthenticated : bool` | Gibt an, ob der Spieler authentifiziert ist. |
| `IsUsingVR : bool` | Gibt an, ob der Spieler den VR-Modus nutzt. |
| `ImmersionDepth : float` | Eintauchtiefe des Spielers im Wasser, von `0` (nicht eingetaucht) bis `1` (vollständig unter Wasser). |
| `IsImmobilized : bool` | Gibt an, ob die Bewegung des Spielers gesperrt ist. |
| `IsFlying : bool` | Gibt an, ob der Spieler fliegt. |
| `IsFlyingWithNoClip : bool` | Gibt an, ob der Spieler mit No-Clip fliegt. |
| `IsFlightAllowed : bool` | Gibt an, ob die aktuelle Welt das Fliegen erlaubt. |

### Methoden [#methods]

| Name | Beschreibung |
| --- | --- |
| `GetHeadingOffset() : float` | Winkel zwischen der Vorwärtsrichtung des VR-Spielbereichs und der aktuellen Vorwärtsrichtung des Spielers. |
| `GetPlaySpaceScale() : float` | Verhältnis der Größe des Avatars zur tatsächlichen Körpergröße des Spielers. |
| `GetPlaySpaceOffset() : Vector3` | Lokaler Versatz von der Mitte des VR-Spielbereichs zur Spielerposition. |
| `GetControllerVelocity() : Vector3` | Aktueller Geschwindigkeitsvektor des Spielercontrollers. |

### Bewegung [#movement]

| Name | Beschreibung |
| --- | --- |
| `Respawn() : void` | Löst einen Respawn des Spielers aus. Nur für den Besitzer. |
| `SetFlight(bool flightEnable, bool noClipEnabled) : void` | Aktiviert oder deaktiviert den Flugmodus und No-Clip. Nur für den Besitzer. |
| `SetImmobilized(bool isImmobilized) : void` | Sperrt die Bewegung des Spielers oder hebt die Sperre auf. Nur für den Besitzer. |
| `AddForce(Vector3 force, ForceMode forceMode = Force) : void` | Wendet eine Kraft auf den Spieler an. |
| `LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity = false, bool overrideLateralVelocity = false) : void` | Schleudert den Spieler mit dem angegebenen Geschwindigkeitsvektor fort. |
| `ResetAllForces() : void` | Setzt alle auf den Spieler wirkenden Kräfte zurück. |
| `PauseGroundConstraint() : void` | Hebt die Bodenhaftung für 0,1 s auf, damit sich der Spieler vom Boden lösen kann. |
| `SetControllerVelocity(Vector3 velocity) : void` | Setzt den Geschwindigkeitsvektor des Spielercontrollers. |
| `SetPosition(Vector3 worldPosition) : void` | Versetzt den Spieler ohne Interpolation, Bodenanpassung oder Beibehaltung der Geschwindigkeit. Mit der [Teleportation](#teleportation) lässt sich der Vorgang genauer steuern. |
| `SetRotation(Quaternion worldRotation) : void` | Ändert die Ausrichtung des Spielers auf dieselbe Weise. |

### Teleportation [#teleportation]

| Name | Beschreibung |
| --- | --- |
| `TeleportPlayerTo(Vector3 targetPos, bool interpolate, bool updateGround, bool preserveVelocity = false, Quaternion? rotationDifference = nil)` | Teleportiert den Spieler an eine Position, wahlweise mit zusätzlicher relativer Drehung. |
| `TeleportPlayerTo(Vector3 targetPos, Vector3 targetEulerRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teleportiert den Spieler an eine Position mit einer in Eulerwinkeln angegebenen Ausrichtung. |
| `TeleportPlayerTo(Vector3 targetPos, Quaternion targetRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teleportiert den Spieler an eine Position und übernimmt die angegebene Ausrichtung. Diese Überladung überspringt die Prüfung der Flugfreigabe der Welt. |
| `TeleportPlayerTo(Transform targetTransform, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Übernimmt beim Teleportieren die Position und Ausrichtung eines Transforms. |

### Avatarverwaltung [#avatar-management]

| Name | Beschreibung |
| --- | --- |
| `SwitchAvatar(string avatarId) : bool` | Lädt einen Avatar für den lokalen Spieler. Während der gemeinsamen Wartezeit von drei Sekunden zwischen Avatarwechseln lautet der Rückgabewert `false`. Nur für den Besitzer. |

### IK-Steuerung [#ik-control]

#### Eigenschaften [#properties-2]

| Name | Beschreibung |
| --- | --- |
| `IKLeftWristToPalmAxis : Vector3` | Lokale Achse des linken Handknochens vom Handgelenk in Richtung Handfläche. |
| `IKLeftPalmToThumbAxis : Vector3` | Lokale Achse des linken Handknochens von der Handfläche in Richtung Daumen. |
| `IKRightWristToPalmAxis : Vector3` | Entsprechende Achse für die rechte Hand. |
| `IKRightPalmToThumbAxis : Vector3` | Entsprechende Achse für die rechte Hand. |

#### Methoden [#methods-1]

Alle Gewichtungen reichen von `0.0` bis `1.0`. Sämtliche dieser Methoden sind dem Besitzer vorbehalten.

| Name | Beschreibung |
| --- | --- |
| `SetBodyControlHeadWeight(float value) : void` | Gewichtung des Kopfes bei der Körpersteuerung. |
| `SetBodyControlPelvisWeight(float value) : void` | Gewichtung des Beckens bei der Körpersteuerung. |
| `SetBodyControlLeftArmWeight(float value) : void` | Gewichtung des linken Arms bei der Körpersteuerung. |
| `SetBodyControlRightArmWeight(float value) : void` | Gewichtung des rechten Arms bei der Körpersteuerung. |
| `SetBodyControlLeftLegWeight(float value) : void` | Gewichtung des linken Beins bei der Körpersteuerung. |
| `SetBodyControlRightLegWeight(float value) : void` | Gewichtung des rechten Beins bei der Körpersteuerung. |
| `SetBodyControlLocomotionWeight(float value) : void` | Gewichtung der Fortbewegung bei der Körpersteuerung. |
