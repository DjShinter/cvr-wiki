---
title: "Animator-Parameter"
description: "Die vom Spiel gelesenen und gesetzten Animator-Parameter eines Avatars mit den 25 Kernparametern, der Übertragung an andere Clients, dem Präfix # für lokale Werte und dem Zugriff aus Skripten."
tags: [avatars, animator, parameters, runtime]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarDefinitions (Assembly-CSharp.dll)"
sourceHash: "033705b54b1a"
---

ChilloutVR setzt am Animator eines Avatars die 25 in `AvatarDefinitions.CoreParameter` aufgeführten Kernparameter, sofern sie mit dem passenden Namen und Typ deklariert sind. Für Skripte, OSC und das AAS-Menü sind diese Parameter schreibgeschützt. Auf anderen Clients stammen ihre Werte entweder aus dem Bewegungspaket des Avatarträgers oder werden lokal berechnet. Die Synchronisierung der übrigen Parameter läuft über die [Advanced Avatar Settings](/avatars/aas-bookkeeping/).

## Kernparameter [#core-parameters]

Die 25 Kernparameter lassen sich von außen nur lesen (siehe [Schreibzugriffe auf Avatar-Parameter](/avatars/parameter-setters/)). Das Spiel selbst setzt die Werte über typisierte Eigenschaften von `AvatarAnimatorManager`.

| Name | Typ | Quelle auf anderen Clients | Beschreibung |
| --- | --- | --- | --- |
| `MovementX` | `float` | Bewegungspaket | Eingabewert für die Seitwärtsbewegung. Beim lokalen Spieler wird die Eingabe mit dessen Sprintmultiplikator multipliziert und durch den Sprintmultiplikator der Welt geteilt, sodass der Wert beim Gehen unter `1.0` bleibt und beim Sprinten `1.0` erreicht. |
| `MovementY` | `float` | Bewegungspaket | Eingabewert für die Vorwärtsbewegung, nach demselben Verfahren skaliert. |
| `Grounded` | `bool` | Bewegungsflag | Wahr, wenn der Spieler Bodenkontakt hat, schwimmt, sitzt oder pausiert. |
| `Crouching` | `bool` | Bewegungsflag | Wahr, wenn der Spieler in der Hocke ist. |
| `Prone` | `bool` | Bewegungsflag | Wahr, wenn der Spieler flach auf dem Boden liegt. |
| `Flying` | `bool` | Bewegungsflag | Wahr, wenn der Spieler fliegt oder die Steuerung für Schwerelosigkeit verwendet. |
| `Sitting` | `bool` | Bewegungsflag | Wahr, solange der Spieler einen Sitz benutzt. |
| `Swimming` | `bool` | Bewegungsflag | Wahr bei aktiver Schwimmanimation im Controller. |
| `GestureLeft` | `float` | Bewegungspaket | Gestenwert der linken Hand (siehe [Handgesten](/avatars/hand-gestures/)). |
| `GestureRight` | `float` | Bewegungspaket | Gestenwert der rechten Hand. |
| `GestureLeftIdx` | `int` | lokal berechnet | `Mathf.RoundToInt(GestureLeft)` wird bei jedem Schreibzugriff auf `GestureLeft` als Index gesetzt. |
| `GestureRightIdx` | `int` | lokal berechnet | Gestenindex der rechten Hand, nach demselben Verfahren gesetzt. |
| `Toggle` | `int` | Bewegungspaket (Byte) | Index des gewählten Toggle-Zustands von `0` bis `7`. |
| `Emote` | `int` | Bewegungspaket (Byte) | Bei `0` wird kein Emote abgespielt, bei `1` bis `8` das entsprechende Emote von `Emote1` bis `Emote8`. Beim lokalen Spieler wird der Wert nach 0,1 s auf `0` zurückgesetzt. |
| `CancelEmote` | `bool` | lokal berechnet | Wird gesetzt, wenn ein Emote abgebrochen werden soll. Empfangende Clients berechnen den Wert in jedem Frame wie unten beschrieben. |
| `AFK` | `bool` | Bewegungsflag | Wahr, wenn das Headset bei aktiver VR-AFK-Erkennung abgesetzt ist oder AFK über den Toggle aktiviert wurde. |
| `IsLocal` | `bool` | lokal berechnet | `true` beim lokalen Avatar und `false` bei jeder Kopie auf einem anderen Client. |
| `IsFriend` | `bool` | lokal berechnet | Gibt an, ob der lokale Spieler mit dem Avatarträger befreundet ist. Beim lokalen Avatar lautet der Wert immer `false`. |
| `DistanceTo` | `float` | lokal berechnet | Entfernung vom lokalen Spieler zum Avatar in Metern, beim lokalen Avatar `0`. |
| `VisemeIdx` | `int` | lokal berechnet | Index des aktuellen Visems von `0` bis `14`, ermittelt von der Lippensynchronisierung auf dem empfangenden Client. |
| `VisemeLoudness` | `float` | lokal berechnet | Lautstärke des Visems. Bei der Lippensynchronisierung über Viseme beträgt der Wert `1 - peak`, solange das Visem `0` für Stille steht. Für eine Animationskurve, die Sprechen abbildet, muss der Wert daher invertiert werden. Bei Lippensynchronisierung über ein einzelnes Blendshape oder den Kieferknochen entspricht der Wert der unveränderten Gewichtung. |
| `VelocityX` | `float` | lokal berechnet | Geschwindigkeit entlang der X-Achse im Weltkoordinatensystem. Beim lokalen Avatar liefert der Controller den Wert, bei Avataren anderer Spieler stammt er aus der über das Netzwerk übertragenen Geschwindigkeit des Wurzelobjekts. |
| `VelocityY` | `float` | lokal berechnet | Geschwindigkeit entlang der Y-Achse (vertikal) im Weltkoordinatensystem. |
| `VelocityZ` | `float` | lokal berechnet | Geschwindigkeit entlang der Z-Achse im Weltkoordinatensystem. |
| `IsAnimatorEnabled` | `bool` | lokal berechnet | Ab der Einrichtung `true`. Bei Avataren anderer Spieler steht der Wert auf `false`, solange das Spiel sie aufgrund von Sichtfeld, Entfernung oder Rang ausblendet. |

Das Spiel hält die Werte aller Kernparameter in einer eigenen Kopie vor und schreibt sie gesammelt in den Animator, wenn ein Avatar eingerichtet oder ein Clip-Override für eine Sitz- oder Todesanimation angewendet wird. Bei Avataren anderer Spieler geschieht das auch, wenn der Humanoid-Avatar ausgetauscht oder ein ausgeblendeter Avatar wieder sichtbar wird. Dabei werden die Standardwerte der Kernparameter im Animator Controller überschrieben. In der spielinternen Kopie stehen `IsAnimatorEnabled` zunächst auf `true` und `DistanceTo` auf `-1`. Bei der Einrichtung jedes Avatars, einschließlich des lokalen Avatars, setzt das Spiel daher `IsAnimatorEnabled` auf `true`. Die Kopie erfasst `GestureLeftIdx` und `GestureRightIdx` auch dann, wenn der Animator Controller sie nicht deklariert. `Player.Core` in Lua liefert deshalb stets beide Werte.

### Änderungen an den Kernparametern [#what-changed]

Zu den Kernparametern zählen inzwischen `Swimming`, `AFK` und `IsAnimatorEnabled`. In früheren Spiel-Builds ließen sich `Swimming` und `AFK` setzen, blieben aber auf den lokalen Client beschränkt. Heute sind beide Parameter schreibgeschützt und werden über Bewegungsflags an andere Clients übertragen. `IsAnimatorEnabled` ist neu hinzugekommen.

## Kernparameter auf anderen Clients [#how-core-values-reach-other-players]

Im Bewegungspaket des Avatarträgers werden `MovementX`, `MovementY`, `GestureLeft` und `GestureRight` als Floats übertragen, `Emote` und `Toggle` als Bytes und `Grounded`, `Sitting`, `Crouching`, `Flying`, `Prone`, `Swimming` und `AFK` als einzelne Bits. Jeder empfangende Client übernimmt diese Werte in jedem Frame für seine Kopie des Avatars. Das Paket enthält weiterhin ein Bit für `CancelEmote`, das die empfangenden Clients nicht übernehmen.

Solange eine Todesanimation des Kampfsystems läuft, setzt der empfangende Client die Übernahme von `Grounded` und `Emote` aus dem Bewegungspaket für den betreffenden Avatar aus.

Die übrigen Werte berechnet jeder empfangende Client aus seinem eigenen Zustand. Dazu zählen `GestureLeftIdx`, `GestureRightIdx`, `CancelEmote`, `IsLocal`, `IsFriend`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness`, `VelocityX/Y/Z` und `IsAnimatorEnabled`.

Bei Avataren anderer Spieler setzt die reguläre Aktualisierung pro Frame `CancelEmote` nur dann auf `true`, wenn ein Emote läuft und eine Bewegungseingabe vorliegt, sofern gerade keine Todesanimation des Kampfsystems abgespielt wird. Andernfalls wird der Wert auf `false` gesetzt. Sobald ein ausgeblendeter Avatar wieder sichtbar wird oder eine Todesanimation beginnt oder endet, erzwingt das Spiel den Wert `true` bis zur nächsten regulären Aktualisierung. Vor 2026.4.0 übernahmen empfangende Clients das Flag `CancelEmote` aus dem Bewegungspaket des Avatarträgers.

## Präfix `#` für rein lokale Parameter [#local-only--prefix]

Beginnt der Name eines Parameters mit `#`, bleibt der Parameter lokal.

```csharp
public static bool IsLocalParameter(string name) => name.StartsWith("#");
```

Lokale Parameter und Parameter vom Typ `Trigger` sind von der Synchronisierung ausgenommen und belegen daher kein Bitbudget. Das Präfix `#` eignet sich für Menüzustände, Debug-Toggles und andere Werte, die auf dem eigenen Client bleiben sollen.

## AAS-Synchronisierung für die übrigen Parameter [#everything-else-aas-sync]

Für die Synchronisierung über die Advanced Avatar Settings kommen Parameter infrage, die weder lokal noch Trigger oder Kernparameter sind und von keiner Animationskurve gesteuert werden. Die Advanced Avatar Settings müssen dazu am `CVRAvatar` aktiviert sein (`avatarUsesAdvancedSettings`), und der Parameter muss ins Bitbudget von 3200 Bit passen. Die genaue Belegung des Budgets ist unter [AAS-Synchronisierung und Profile](/avatars/aas-bookkeeping/) beschrieben.

## Zugriff aus Skripten [#scripting-view]

Über `Player.Core` (siehe [PlayerAPI](/lua/api/player-api#core-parameters)) lassen sich in Lua die Werte für `MovementX`, `MovementY`, `Grounded`, `Crouching`, `Prone`, `Flying`, `Sitting`, `Swimming`, `GestureLeft`, `GestureLeftIdx`, `GestureRight`, `GestureRightIdx`, `Toggle`, `Emote`, `CancelEmote`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness` und `AFK` auslesen.

`IsLocal`, `IsFriend`, `IsAnimatorEnabled` und `VelocityX/Y/Z` sind über `Player.Core` nicht verfügbar. Sind die Parameter am Avatar deklariert, lassen sie sich dort mit `Avatar.GetParameterAsBool` oder `GetParameterAsFloat` auslesen.
