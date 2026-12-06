---
title: "Face-Tracking per OSC"
description: "Verarbeitung von OSC-Parametern im Animator und im Puffer für das Face-Tracking sowie alle von den OSC-Modulen erkannten Unified-Expressions-Parameter für Augen, Brauen, Mund, Kiefer und Zunge."
tags: [avatars, osc, face-tracking, animator]
source: "ABI_RC.Systems.OSC.Modules.OSCAvatarModule (Assembly-CSharp.dll)"
sourceHash: "8ac23679be27"
---

Jeder über OSC an `/avatar/parameters/<Name>` gesendete Float-Wert wird in zwei Warteschlangen eingereiht, eine für die Animator-Parameter des Avatars und eine für die Parameter des Face-Trackings. Ist das jeweilige OSC-Modul für Augen oder Mund als Face-Tracking-Modul aktiv, verarbeitet es die unten aufgeführten Parameter auch dann, wenn sie im Animator nicht deklariert sind. OSC-Werte vom Typ `int` oder `bool` erreichen nur den Animator. Sobald eines der beiden OSC-Module 5 s lang keinen ihm bekannten Parameter empfangen hat, meldet es keine Daten mehr.

## Warteschlangen für Animator und Face-Tracking [#how-the-dual-write-works]

`OSCAvatarModule.HandleIncoming` wertet die OSC-Adresse und den Datentyp aus, um den Wert den passenden Warteschlangen zuzuordnen.

```csharp
if (address.StartsWith("/avatar/parameters/"))
{
    string name = address.Substring("/avatar/parameters/".Length);

    if (arg is int   i) _avatarIntParamQueue.Enqueue(...);
    if (arg is float f)
    {
        _avatarFloatParamQueue.Enqueue(...);
        _faceTrackingParamQueue.Enqueue(new FaceTrackingParameterPayload(name, f));
    }
    if (arg is bool  b) _avatarBoolParamQueue.Enqueue(...);
    // a message with no argument goes to _avatarNullParamQueue and is applied as 1.0
}
```

Der Hash in den Nutzdaten für das Face-Tracking wird aus dem letzten durch `/` getrennten Abschnitt des Pfads gebildet.

```csharp
ParameterHash = Animator.StringToHash(
    name.LastIndexOf('/') == -1 ? name : name.Substring(name.LastIndexOf('/') + 1));
```

Für das Face-Tracking ergibt sich bei `/avatar/parameters/EyeLidRight` und `/avatar/parameters/v2/EyeLidRight` daher derselbe Hash. Die Warteschlange für den Animator übernimmt den vollständigen Namen aus dem Teilpfad (`v2/EyeLidRight`). Ein Name mit VRC-Präfix kann dadurch keinen Animator-Parameter ohne Präfix setzen. Er trifft nur dann auf einen Parameter im Animator Controller des Avatars, wenn dort der vollständige Name mit Präfix deklariert ist, etwa `v2/Foo`.

Der Animator-Parameter wird stets über `PlayerSetup.ChangeAnimatorParam(name, value, ParameterChangeSource.OSC)` gesetzt. Dieser Aufruf ist unter [Schreibzugriffe auf Avatar-Parameter](/avatars/parameter-setters/) beschrieben.

## Parameter für Augen und Brauen [#eye-and-brow-parameters]

Das OSC-Modul für Eye-Tracking (`ABI_RC.Systems.FaceTracking.Impl.OSCEyeTrackingModule`) erkennt die folgenden Parameternamen.

| Parameter | Wirkung |
| --- | --- |
| `EyeLeftX`, `EyeLeftY`, `EyeRightX`, `EyeRightY` | Blickrichtung für jedes Auge im Bereich von `-1` bis `1`. Die Werte werden zu einem gemeinsamen Blickpunkt zusammengeführt und je nach Vorzeichen den Ausdrücken für den Blick nach links, rechts, oben oder unten zugeordnet. |
| `EyeLidRight`, `EyeLidLeft` | `InverseLerp(0.75, 0, value)` steuert das Blinzeln (bei einem Eingabewert von `0` ist das Auge ganz geschlossen). `InverseLerp(0.75, 1, value)` steuert das weite Öffnen des Auges. |
| `EyeSquintRight`, `EyeSquintLeft` | Zusammengekniffenes Auge, der Wert wird unverändert übernommen. |
| `PupilDiameterRight`, `PupilDiameterLeft` | Pupillengröße für jedes Auge. Das Modul erfasst den kleinsten und größten bisher empfangenen Wert. Oberhalb der Mitte dieses Bereichs wird die Pupille erweitert, unterhalb wird sie verengt. |
| `BrowPinchRight`, `BrowPinchLeft` | Zusammenziehen der Augenbrauen. |
| `BrowLowererRight`, `BrowLowererLeft` | Senken der Augenbrauen. |
| `BrowInnerUpRight`, `BrowInnerUpLeft` | Anheben der inneren Brauenpartie. |
| `BrowOuterUpRight`, `BrowOuterUpLeft` | Anheben der äußeren Brauenpartie. |

`PupilDiameterRight` und `PupilDiameterLeft` ersetzen den gemeinsamen Parameter `PupilDilation` aus älteren Spiel-Builds. Weil das Modul den Wertebereich erst aus den empfangenen Daten ermittelt, kann es die Werte kurz nach dem Start noch ungleichmäßig auf Pupillenerweiterung und -verengung abbilden.

## Mund, Kiefer und Zunge (Unified Expressions) [#mouth-jaw-tongue-unified-expressions]

Das OSC-Modul für den Mund (`ABI_RC.Systems.FaceTracking.Impl.OSCMouthTrackingModule`) ordnet jedem der folgenden Namen aus Unified Expressions v2 einen Ausdruck für den Mund zu.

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

Mit dem aktuellen Spiel-Build sind `SoftPalateClose`, `ThroatSwallow`, `NeckFlexRight` und `NeckFlexLeft` hinzugekommen.

### Bipolare Mundparameter [#bipolar-mouth-parameters]

Einige Parameter liefern jeweils einen einzelnen Float-Wert mit Vorzeichen. Anhand des Vorzeichens bestimmt das Modul, welchen der beiden zugehörigen Ausdrücke aus Unified Expressions der Wert steuert.

| Parameter | Ausdruck für positive Werte | Ausdruck für negative Werte |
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

Die Zuordnung anhand des Vorzeichens gilt nur für das Face-Tracking. Der Animator übernimmt den Float-Wert einschließlich Vorzeichen unverändert.

## Zeitlimit für den Datenempfang [#timeout]

Beide Module speichern den Zeitpunkt, zu dem sie zuletzt einen ihnen bekannten Parameter empfangen haben. Bleibt ein solcher Parameter 5 s lang aus, gibt `IsDataAvailable()` bis zum nächsten Empfang `false` zurück. Bei ausgeschaltetem OSC-Server lautet der Rückgabewert ebenfalls `false`.

## Über OSCQuery verfügbare Parameter [#oscquery-surface]

Sobald ein OSC-Server gebunden ist, veröffentlicht `OSCAvatarModule.SetupOSCQuery` sämtliche Parameter des Avatars unter `/avatar/parameters/...`. Ist für die Augen das OSC-Modul aktiv, ergänzt die Methode die Augenparameter mit dem Präfix `v2/` (`v2/EyeLeftX`, `v2/EyeLidRight`, `v2/PupilDiameterRight` und weitere). Für das OSC-Modul für den Mund gilt dasselbe. Die Namen sind auch dann verfügbar, wenn der Animator des Avatars sie nicht deklariert. Ein externer OSCQuery-Client kann die Daten für das Face-Tracking daher über den üblichen Kanal `/avatar/parameters/` senden, ohne dass für jeden Gesichtsausdruck ein Animator-Parameter angelegt werden muss.

:::note[Vorschau in public-nightly]
Seit Build 27002562 (2026-11-29) kann das Spiel sämtliche Daten für das Face-Tracking auch als einzelne OSC-Nachricht unter `/tracking/face/v1` empfangen. Das einzige Argument muss ein Blob mit genau 102 Byte sein. Jedes Byte steht für einen Ausdruck aus Unified Expressions und bildet den Wertebereich von 0 bis 255 auf 0 bis 1 ab. Das OSC-Modul für die Augen liest die ersten 26 Byte, das Modul für den Mund die übrigen 76 Byte. Blobs anderer Länge werden ignoriert. OSCQuery führt außerdem `/avatar/name`, den Namen des aktuellen Avatars als schreibgeschützte Zeichenkette, und `/avatar/avatarfullfacetracking`, einen schreibgeschützten Bool-Wert. Dieser ist wahr, wenn der Avatar Face-Tracking unterstützt, kein synchronisierter Parameter einen Namen mit dem Präfix `v2/` trägt und ein OSC-Modul für Augen oder Mund aktiv ist. Eine sendende Anwendung kann anhand dieses Werts entscheiden, ob sie den Blob oder den Kanal `/avatar/parameters/` verwendet.
:::
