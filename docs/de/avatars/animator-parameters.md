---
title: "Animator-Parameter"
description: "Welche Parameter ChilloutVR am Animator eines Avatars liest oder schreibt, wie die 25 Kernparameter andere Spieler erreichen, was das lokale Präfix # bedeutet und wie Skripte auf die Werte zugreifen."
tags: [avatars, animator, parameters, runtime]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarDefinitions (Assembly-CSharp.dll)"
sourceHash: "627de9fda7c4"
---

Das Spiel steuert am Animator deines Avatars 25 Parameter, die in `AvatarDefinitions.CoreParameter` aufgeführt sind. Legst du einen davon mit dem passenden Namen und Typ an, setzt das Spiel den Wert für dich. Skripte, OSC und das AAS-Menü können diese Werte nicht schreiben. Bei anderen Spielern stammen die Werte aus deinem Bewegungspaket oder werden auf ihrem Client berechnet. Alle übrigen Parameter werden über [Advanced Avatar Settings](/avatars/aas-bookkeeping/) synchronisiert.

## Kernparameter

Alle 25 Kernparameter sind für externe Schreibzugriffe schreibgeschützt (siehe [Parameter-Schreibzugriffe](/avatars/parameter-setters/)). Das Spiel selbst setzt sie über typisierte Eigenschaften in `AvatarAnimatorManager`.

| Name | Typ | Übertragung an andere Spieler | Hinweise |
| --- | --- | --- | --- |
| `MovementX` | `float` | Bewegungspaket | Eingabe für Seitwärtsbewegung. Beim lokalen Spieler multipliziert das Spiel die Eingabe mit dem Sprintmultiplikator und teilt sie durch den Sprintmultiplikator der Welt. Beim Gehen bleibt der Wert dadurch unter `1.0`, beim Sprinten erreicht er `1.0`. |
| `MovementY` | `float` | Bewegungspaket | Eingabe für Vorwärtsbewegung, mit derselben Skalierung. |
| `Grounded` | `bool` | Bewegungsflag | Wahr bei Bodenkontakt, beim Schwimmen, beim Sitzen oder während einer Pause. |
| `Crouching` | `bool` | Bewegungsflag | Gibt an, ob der Spieler in der Hocke ist. |
| `Prone` | `bool` | Bewegungsflag | Gibt an, ob der Spieler flach auf dem Boden liegt. |
| `Flying` | `bool` | Bewegungsflag | Wahr beim Fliegen oder bei aktiver Steuerung für Schwerelosigkeit. |
| `Sitting` | `bool` | Bewegungsflag | Wahr, solange der Spieler auf einem Sitz sitzt. |
| `Swimming` | `bool` | Bewegungsflag | Wahr, solange der Controller die Schwimmanimation verwendet. |
| `GestureLeft` | `float` | Bewegungspaket | Geste der linken Hand, siehe [Handgesten](/avatars/hand-gestures/). |
| `GestureRight` | `float` | Bewegungspaket | Geste der rechten Hand. |
| `GestureLeftIdx` | `int` | lokal berechnet | `Mathf.RoundToInt(GestureLeft)`, wird bei jedem Schreibzugriff auf `GestureLeft` gesetzt. |
| `GestureRightIdx` | `int` | lokal berechnet | Dasselbe für die rechte Hand. |
| `Toggle` | `int` | Bewegungspaket (Byte) | Ausgewählter Toggle-Zustand, `0` bis `7`. |
| `Emote` | `int` | Bewegungspaket (Byte) | `0` steht für kein Emote, `1` bis `8` spielen `Emote1` bis `Emote8` ab. Beim lokalen Spieler kehrt der Wert nach 0,1 s zu `0` zurück. |
| `CancelEmote` | `bool` | Bewegungsflag | Wird gesetzt, wenn ein Emote enden soll. Bei Avatar-Kopien auf anderen Clients wird der Wert auch gesetzt, sobald sich der Spieler bewegt. |
| `AFK` | `bool` | Bewegungsflag | Wahr, wenn die VR-AFK-Erkennung aktiv ist und du das Headset abgesetzt hast oder AFK manuell einschaltest. |
| `IsLocal` | `bool` | lokal berechnet | `true` auf dem lokalen Avatar, `false` auf jeder Kopie bei anderen Spielern. |
| `IsFriend` | `bool` | lokal berechnet | Gibt an, ob der lokale Spieler mit dem Spieler befreundet ist, der den Avatar trägt. Beim lokalen Avatar immer `false`. |
| `DistanceTo` | `float` | lokal berechnet | Abstand vom lokalen Spieler zu diesem Avatar in Metern. Beim lokalen Avatar `0`. |
| `VisemeIdx` | `int` | lokal berechnet | Aktuelles Visem von `0` bis `14`, aus der Lippensynchronisierung des empfangenden Clients. |
| `VisemeLoudness` | `float` | lokal berechnet | Lautstärke des Visems. Bei Lippensynchronisierung über Viseme beträgt der Wert `1 - peak`, solange das Visem `0` ist (Stille). Kehre den Wert um, wenn du eine Kurve fürs Sprechen brauchst. Bei Lippensynchronisierung über ein einzelnes Blendshape oder einen Kieferknochen ist es die unveränderte Gewichtung. |
| `VelocityX` | `float` | lokal berechnet | Geschwindigkeit entlang der X-Achse im Weltkoordinatensystem. Beim lokalen Avatar stammt sie vom Controller, bei anderen Avataren vom Root-Objekt im Netzwerk. |
| `VelocityY` | `float` | lokal berechnet | Geschwindigkeit entlang der Y-Achse (vertikal) im Weltkoordinatensystem. |
| `VelocityZ` | `float` | lokal berechnet | Geschwindigkeit entlang der Z-Achse im Weltkoordinatensystem. |
| `IsAnimatorEnabled` | `bool` | lokal berechnet | Beim Laden des Avatars eines anderen Spielers auf `true` gesetzt und auf `false`, solange das Spiel ihn wegen Sichtfeld, Entfernung oder Rang ausblendet. Beim lokalen Avatar schreibt das Spiel den Wert nie. Setze daher `true` als Standardwert. |

:::note[Coming in public-nightly]
Seit Build 27075534 (2026-12-02) hält das Spiel eine eigene Kopie jedes Kernwerts vor. Es schreibt diese Werte bei der Einrichtung eines Avatars in den Animator, nach einem Clip-Override (Sitz- oder Todesanimation), beim Austausch des Humanoid-Avatars eines anderen Spielers und sobald ein zuvor ausgeblendeter Avatar eines anderen Spielers wieder sichtbar wird. Dabei überschreibt das Spiel die Standardwerte der Kernparameter im Controller. Die Kopie startet mit `IsAnimatorEnabled` auf `true` und `DistanceTo` auf `-1`. Damit bekommt auch der lokale Avatar bei der Einrichtung `IsAnimatorEnabled` auf `true` gesetzt und ist nicht mehr auf den in der Tabelle empfohlenen Standardwert angewiesen.
:::

:::note[Coming in public-nightly]
Seit Build 27075534 (2026-12-02) hält das Spiel `GestureLeftIdx` und `GestureRightIdx` auch dann vor, wenn sie im Controller fehlen. Dadurch liefert `Player.Core` in Lua beide Werte immer. Bei Avataren anderer Spieler setzt das Spiel `CancelEmote` bei der regulären Aktualisierung pro Frame nur dann auf `true`, wenn ein Emote läuft, der Spieler gleichzeitig eine Bewegungseingabe macht und keine Todesanimation aus dem Kampfsystem läuft. Sonst setzt es den Wert auf `false`. Das Flag aus dem Bewegungspaket des Spielers übernimmt es dabei nicht mehr. Wenn ein ausgeblendeter Avatar wieder sichtbar wird oder eine Todesanimation beginnt oder endet, erzwingt das Spiel weiterhin `true`, bis die reguläre Aktualisierung wieder läuft.
:::

### Was sich geändert hat

`Swimming`, `AFK` und `IsAnimatorEnabled` sind jetzt Kernparameter. In früheren Builds waren `Swimming` und `AFK` beschreibbare, rein lokale Parameter. Inzwischen sind sie schreibgeschützt und erreichen andere Spieler über die Bewegungsflags. `IsAnimatorEnabled` ist neu.

## Wie Kernwerte andere Spieler erreichen

Dein Bewegungspaket enthält `MovementX`, `MovementY`, `GestureLeft` und `GestureRight` als Floats, `Emote` und `Toggle` als Bytes sowie `Grounded`, `Sitting`, `Crouching`, `Flying`, `Prone`, `CancelEmote`, `Swimming` und `AFK` als einzelne Flag-Bits. Jeder andere Client schreibt diese Werte in jedem Frame in seine Kopie deines Avatars.

Die übrigen Werte berechnet jeder empfangende Client aus seinem eigenen Zustand. Dazu gehören `GestureLeftIdx`, `GestureRightIdx`, `IsLocal`, `IsFriend`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness`, `VelocityX/Y/Z` und `IsAnimatorEnabled`.

Während einer Todesanimation aus dem Kampfsystem übernehmen Avatar-Kopien auf anderen Clients vorübergehend weder `Grounded` noch `Emote` aus dem Bewegungspaket.

:::note[Coming in public-nightly]
Seit Build 27075534 (2026-12-02) wird das Bit für `CancelEmote` weiter im Bewegungspaket mitgeschickt, aber vom empfangenden Client nicht mehr übernommen. Jeder empfangende Client berechnet `CancelEmote` selbst daraus, ob dein Emote läuft und ob du dich bewegst. Der Parameter gehört damit zu den oben genannten berechneten Werten.
:::

## Präfix `#` für rein lokale Parameter

Ein Parameter bleibt lokal, wenn sein Name mit `#` beginnt.

```csharp
public static bool IsLocalParameter(string name) => name.StartsWith("#");
```

Lokale Parameter und Parameter vom Typ `Trigger` werden nie synchronisiert und belegen nichts vom AAS-Budget. Verwende Namen mit `#` für Menüzustände, Debug-Schalter oder andere Werte, die auf deinem Client bleiben sollen.

## AAS-Synchronisierung für die übrigen Parameter

Advanced Avatar Settings synchronisiert einen Parameter, wenn er weder lokal noch ein Trigger oder Kernparameter ist und von keiner Animationskurve gesteuert wird. Dazu muss Advanced Avatar Settings am `CVRAvatar` aktiviert sein (`avatarUsesAdvancedSettings`), und der Parameter muss ins Budget von 3200 Bit passen. Einzelheiten findest du unter [AAS-Synchronisierung und Profile](/avatars/aas-bookkeeping/).

## Zugriff aus Skripten

Lua-Skripte können einen Teil der Werte über `Player.Core` lesen (siehe [PlayerAPI](/lua/api/player-api#core-parameters)). Dazu gehören `MovementX`, `MovementY`, `Grounded`, `Crouching`, `Prone`, `Flying`, `Sitting`, `Swimming`, `GestureLeft`, `GestureLeftIdx`, `GestureRight`, `GestureRightIdx`, `Toggle`, `Emote`, `CancelEmote`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness` und `AFK`.

`IsLocal`, `IsFriend`, `IsAnimatorEnabled` und `VelocityX/Y/Z` fehlen in `Player.Core`. Wenn der Avatar sie deklariert, kannst du sie mit `Avatar.GetParameterAsBool` oder `GetParameterAsFloat` am Avatar abfragen.
