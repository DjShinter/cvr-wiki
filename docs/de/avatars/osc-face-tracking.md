---
title: "Face-Tracking per OSC"
description: "OSC-Face-Tracking am Avatar: Floats unter /avatar/parameters, Namen für Augen und Unified Expressions, Präfix v2/, OSCQuery und Face-Tracking-Blob."
tags: [avatars, osc, face-tracking, animator]
source: "ABI_RC.Systems.OSC.Modules.OSCAvatarModule (Assembly-CSharp.dll)"
sourceHash: "02034ee2f5f5"
---

Face-Tracking-Anwendungen auf dem PC können das Gesicht des Avatars auf zwei Arten per OSC steuern: über einzelne Float-Werte unter `/avatar/parameters/<Name>` oder über einen 102 Byte großen Blob unter `/tracking/face/v1`. Wenn OSC als Face-Tracking-Modul ausgewählt ist, verarbeitet das Spiel beide Formate. Die Komponenten [CVR Face Tracking](/cck/components/cvr-face-tracking) des Avatars setzen die Daten in sichtbare Gesichtsausdrücke um. Die Parameternamen und die Byte-Reihenfolge sind hier aufgeführt. Angaben zu den Ports und den übrigen OSC-Adressen stehen unter [OSC](/avatars/osc/).

## Aktivierung [#turning-it-on]

Unter Settings > Implementation > Face tracking > Eye Tracking Module und Mouth Tracking Module lässt sich jeweils unabhängig OSC auswählen. Dazu muss OSC selbst aktiviert sein (siehe [OSC](/avatars/osc/)). Ein OSC-Modul meldet nur Daten, solange der OSC-Server läuft. Hat das Modul 5 s lang keinen bekannten Wert empfangen, meldet es bis zum nächsten Datenempfang keine Daten mehr. Die [Parameter-Stream](/avatars/parameter-streams/)-Typen Local Player Eye Tracking und Local Player Mouth Tracking lesen denselben Zustand.

## Float-Werte für Animator und Face-Tracking [#floats-feed-the-animator-and-face-tracking]

Jeder an `/avatar/parameters/<Name>` gesendete Float-Wert wird auf zwei Arten verarbeitet. Wie bei jedem OSC-Schreibzugriff setzt er den Animator-Parameter mit genau diesem Namen, sofern der Avatar ihn deklariert. Zusätzlich erhalten die aktiven OSC-Module für Face-Tracking den Wert und ordnen ihn anhand des Namensabschnitts hinter dem letzten `/` zu. Sowohl `/avatar/parameters/EyeLidRight` als auch `/avatar/parameters/v2/EyeLidRight` steuern daher den Face-Tracking-Wert für `EyeLidRight`, unabhängig davon, ob der Animator einen der beiden Namen deklariert.

Für den Animator zählt der vollständige Name. `v2/EyeLidRight` setzt ausschließlich einen Parameter, der tatsächlich `v2/EyeLidRight` heißt. Namen mit Präfix können daher keine eigenen Parameter ohne Präfix überschreiben. Int- und Bool-Werte sowie Nachrichten ohne Argument setzen nur den Animator-Parameter. Das Face-Tracking verarbeitet ausschließlich Float-Werte.

## Parameter für Augen und Augenbrauen [#eye-and-brow-parameters]

Das OSC-Modul für die Augen erkennt folgende Namen:

| Parameter | Wirkung |
| --- | --- |
| `EyeLeftX`, `EyeLeftY`, `EyeRightX`, `EyeRightY` | Blickrichtung je Auge von `-1` bis `1`. Die Werte werden zu einem gemeinsamen Blickpunkt zusammengeführt und je nach Vorzeichen den Ausdrücken für den Blick nach links, rechts, oben und unten zugeordnet. |
| `EyeLidRight`, `EyeLidLeft` | Bei `0` ist das Auge geschlossen, bei `0.75` entspannt geöffnet und bei `1` weit geöffnet. Das Schließen erfolgt von `0.75` abwärts bis `0`, das weite Öffnen von `0.75` aufwärts bis `1`. |
| `EyeSquintRight`, `EyeSquintLeft` | Zusammenkneifen des Auges. Der Wert wird unverändert übernommen. |
| `PupilDiameterRight`, `PupilDiameterLeft` | Pupillengröße je Auge. Das Modul erfasst den kleinsten und größten bisher empfangenen Wert. Werte oberhalb der Mitte steuern die Pupillenerweiterung, Werte unterhalb die Pupillenverengung. |
| `BrowPinchRight`, `BrowPinchLeft` | Zusammenziehen der Augenbrauen. |
| `BrowLowererRight`, `BrowLowererLeft` | Senken der Augenbrauen. |
| `BrowInnerUpRight`, `BrowInnerUpLeft` | Anheben der inneren Brauenpartie. |
| `BrowOuterUpRight`, `BrowOuterUpLeft` | Anheben der äußeren Brauenpartie. |

`PupilDiameterRight` und `PupilDiameterLeft` ersetzen den gemeinsamen Parameter `PupilDilation` aus älteren Spiel-Builds. Da das Modul den Wertebereich erst während des Betriebs ermittelt, kann die Zuordnung der ersten Werte nach dem Start noch ungleichmäßig ausfallen.

## Mund, Kiefer und Zunge (Unified Expressions) [#mouth-jaw-and-tongue-unified-expressions]

Das OSC-Modul für den Mund ordnet jedem Namen aus Unified Expressions v2 einen Ausdruck für den Mund zu. Folgende Namen werden erkannt:

```text
NoseSneerRight       NoseSneerLeft
NasalDilationRight   NasalDilationLeft
NasalConstrictRight  NasalConstrictLeft
CheekSquintRight     CheekSquintLeft
JawOpen              MouthClosed
JawClench            JawMandibleRaise
LipSuckUpperRight    LipSuckUpperLeft
LipSuckLowerRight    LipSuckLowerLeft
LipSuckCornerRight   LipSuckCornerLeft
LipFunnelUpperRight  LipFunnelUpperLeft
LipFunnelLowerRight  LipFunnelLowerLeft
LipPuckerUpperRight  LipPuckerUpperLeft
LipPuckerLowerRight  LipPuckerLowerLeft
MouthUpperUpRight    MouthUpperUpLeft
MouthLowerDownRight  MouthLowerDownLeft
MouthUpperDeepenRight MouthUpperDeepenLeft
MouthCornerPullRight MouthCornerPullLeft
MouthCornerSlantRight MouthCornerSlantLeft
MouthDimpleRight     MouthDimpleLeft
MouthFrownRight      MouthFrownLeft
MouthStretchRight    MouthStretchLeft
MouthRaiserUpper     MouthRaiserLower
MouthPressRight      MouthPressLeft
MouthTightenerRight  MouthTightenerLeft
TongueOut            TongueRoll
TongueTwistRight     TongueTwistLeft
SoftPalateClose      ThroatSwallow
NeckFlexRight        NeckFlexLeft
```

`SoftPalateClose`, `ThroatSwallow`, `NeckFlexRight` und `NeckFlexLeft` sind im aktuellen Spiel-Build hinzugekommen.

### Mundparameter mit Vorzeichen [#signed-mouth-parameters]

Einige Parameter liefern jeweils einen Float-Wert mit Vorzeichen. Anhand des Vorzeichens ordnet das Modul den Wert einem von zwei Ausdrücken zu:

| Parameter | Ausdruck bei positivem Wert | Ausdruck bei negativem Wert |
|-----------|-----------------------|-----------------------|
| `CheekPuffSuckRight` | Aufgeblasene rechte Wange | Eingezogene rechte Wange |
| `CheekPuffSuckLeft` | Aufgeblasene linke Wange | Eingezogene linke Wange |
| `JawX` | Kiefer nach rechts | Kiefer nach links |
| `JawZ` | Kiefer nach vorn | Kiefer nach hinten |
| `MouthUpperX` | Oberlippe nach rechts | Oberlippe nach links |
| `MouthLowerX` | Unterlippe nach rechts | Unterlippe nach links |
| `TongueX` | Zunge nach rechts | Zunge nach links |
| `TongueY` | Zunge nach oben | Zunge nach unten |
| `TongueArchY` | Nach oben gewölbte Zunge | Nach unten gewölbte Zunge |
| `TongueShape` | Positiver Anteil der Zungenform | Negativer Anteil der Zungenform |

Ist einer dieser Namen am Avatar deklariert, erhält der Animator-Parameter weiterhin den unveränderten Float-Wert einschließlich Vorzeichen. Die Aufteilung auf zwei Ausdrücke erfolgt nur beim Face-Tracking.

## OSCQuery [#oscquery]

OSCQuery listet unter `/avatar/parameters/` alle am Avatar deklarierten Parameter auf. Solange das OSC-Modul für die Augen läuft, erscheinen dort zusätzlich `v2/EyeLeftX`, `v2/EyeLeftY`, `v2/EyeRightX`, `v2/EyeRightY`, `v2/EyeLidRight` und `v2/EyeLidLeft`. Besitzt der Avatar eine Komponente CVR Face Tracking, ergänzt OSCQuery bei laufendem OSC-Modul für die Augen auch die übrigen Augennamen mit `v2/` (`v2/EyeSquintRight`, `v2/PupilDiameterRight` und weitere) sowie bei laufendem OSC-Modul für den Mund alle Mundnamen mit `v2/`. Ein Name entfällt, wenn bereits ein eigener Parameter auf diesen Namen endet. Eine Anwendung mit OSCQuery-Unterstützung findet so auch ohne entsprechende Parameterdeklarationen für jeden Gesichtsausdruck einen Kanal.

OSCQuery listet außerdem `/avatar/avatarfullfacetracking` auf, einen schreibgeschützten Bool-Wert. Er ist wahr, wenn der Avatar eine Komponente CVR Face Tracking besitzt, kein synchronisierter Parametername mit `v2/` beginnt oder `/v2/` enthält und mindestens eines der OSC-Module für Augen oder Mund läuft. Eine sendende Anwendung kann anhand dieses Flags zwischen dem Face-Tracking-Blob und dem Kanal `/avatar/parameters/` wählen. Das Spiel sendet das Flag auch nach jedem Avatarwechsel.

## Face-Tracking-Blob [#face-blob]

Das Spiel nimmt Face-Tracking-Daten auch als einzelne OSC-Nachricht unter `/tracking/face/v1` entgegen. Das einzige Argument ist ein Blob mit genau 102 Bytes, je ein Byte pro Gesichtsausdruck aus Unified Expressions. Der Bereich von `0` bis `255` wird auf `0` bis `1` abgebildet. Das OSC-Modul für die Augen liest die ersten 26 Bytes, das OSC-Modul für den Mund die übrigen 76. Blobs mit abweichender Länge und Nachrichten mit mehreren Argumenten werden ignoriert. Gehen innerhalb eines Frames mehrere Blobs ein, wird nur der neueste verwendet. Aus den vier Blickrichtungsausdrücken je Auge wird die Blickrichtung berechnet.

| Bytes | Gesichtsausdrücke in Reihenfolge |
|-------|------------------|
| `0` bis `7` | EyeLookOutRight, EyeLookInRight, EyeLookUpRight, EyeLookDownRight, EyeLookOutLeft, EyeLookInLeft, EyeLookUpLeft, EyeLookDownLeft |
| `8` bis `9` | EyeClosedRight, EyeClosedLeft |
| `10` bis `13` | EyeDilationRight, EyeDilationLeft, EyeConstrictRight, EyeConstrictLeft |
| `14` bis `17` | EyeSquintRight, EyeSquintLeft, EyeWideRight, EyeWideLeft |
| `18` bis `25` | BrowPinchRight, BrowPinchLeft, BrowLowererRight, BrowLowererLeft, BrowInnerUpRight, BrowInnerUpLeft, BrowOuterUpRight, BrowOuterUpLeft |
| `26` bis `35` | NasalDilationRight, NasalDilationLeft, NasalConstrictRight, NasalConstrictLeft, CheekSquintRight, CheekSquintLeft, CheekPuffRight, CheekPuffLeft, CheekSuckRight, CheekSuckLeft |
| `36` bis `43` | JawOpen, JawRight, JawLeft, JawForward, JawBackward, JawClench, JawMandibleRaise, MouthClosed |
| `44` bis `57` | LipSuckUpperRight, LipSuckUpperLeft, LipSuckLowerRight, LipSuckLowerLeft, LipSuckCornerRight, LipSuckCornerLeft, LipFunnelUpperRight, LipFunnelUpperLeft, LipFunnelLowerRight, LipFunnelLowerLeft, LipPuckerUpperRight, LipPuckerUpperLeft, LipPuckerLowerRight, LipPuckerLowerLeft |
| `58` bis `65` | MouthUpperUpRight, MouthUpperUpLeft, MouthUpperDeepenRight, MouthUpperDeepenLeft, NoseSneerRight, NoseSneerLeft, MouthLowerDownRight, MouthLowerDownLeft |
| `66` bis `85` | MouthUpperRight, MouthUpperLeft, MouthLowerRight, MouthLowerLeft, MouthCornerPullRight, MouthCornerPullLeft, MouthCornerSlantRight, MouthCornerSlantLeft, MouthFrownRight, MouthFrownLeft, MouthStretchRight, MouthStretchLeft, MouthDimpleRight, MouthDimpleLeft, MouthRaiserUpper, MouthRaiserLower, MouthPressRight, MouthPressLeft, MouthTightenerRight, MouthTightenerLeft |
| `86` bis `101` | TongueOut, TongueUp, TongueDown, TongueRight, TongueLeft, TongueRoll, TongueBendDown, TongueCurlUp, TongueSquish, TongueFlat, TongueTwistRight, TongueTwistLeft, SoftPalateClose, ThroatSwallow, NeckFlexRight, NeckFlexLeft |

## Funktionsprüfung [#testing]

Unter Settings > Implementation > OSC > Enable Verbose Logging lässt sich die ausführliche Protokollierung aktivieren. Im Spiellog kann anschließend nach `[Receiving] Found handler and Queued action for /tracking/face/v1` oder nach den verwendeten Parameteradressen gesucht werden (siehe [OSC](/avatars/osc/#testing-your-setup)). Andere Spieler sehen die Gesichtsbewegungen nur, solange sie sich in der Nähe befinden und zum Avatar blicken, siehe [Skalierung und Culling](/avatars/scaling-and-culling/#network-ik-interest).
