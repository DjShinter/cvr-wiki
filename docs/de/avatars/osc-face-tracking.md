---
title: "Gesichtstracking per OSC"
description: "Wie OSC-Parameter sowohl in den Animator als auch in den Puffer fürs Gesichtstracking gelangen und welche Unified-Expressions-Parameter die OSC-Module von CVR für Augen, Brauen, Mund, Kiefer und Zunge erkennen."
tags: [avatars, osc, face-tracking, animator]
source: "ABI_RC.Systems.OSC.Modules.OSCAvatarModule (Assembly-CSharp.dll)"
sourceHash: "8ac23679be27"
---

Jeder OSC-Float, den du an `/avatar/parameters/<Name>` schickst, landet in zwei Warteschlangen. Die eine ist für die Animator-Parameter des Avatars, die andere fürs Gesichtstracking. Wenn das OSC-Modul fürs Augen- oder Mundtracking aktiv ist, steuern die hier aufgeführten Namen das Gesichtstracking auch dann, wenn dein Animator sie nicht deklariert. OSC-Werte vom Typ `int` oder `bool` aktualisieren nur den Animator-Parameter. Empfangen die OSC-Module für Augen und Mund 5 s lang keinen erkannten Parameter, melden sie keine Daten mehr.

## Wie die Werte in beide Warteschlangen gelangen

`OSCAvatarModule.HandleIncoming` wertet die Adresse und den Typ des Werts aus.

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

Für den Hash der Gesichtstracking-Nutzdaten zählt nur der letzte durch `/` getrennte Abschnitt des Pfads.

```csharp
ParameterHash = Animator.StringToHash(
    name.LastIndexOf('/') == -1 ? name : name.Substring(name.LastIndexOf('/') + 1));
```

`/avatar/parameters/EyeLidRight` und `/avatar/parameters/v2/EyeLidRight` ergeben daher denselben Hash fürs Gesichtstracking. Die Warteschlange für den Animator verwendet den ganzen Teilpfad (`v2/EyeLidRight`) als Parameternamen. Namen mit Präfix im VRC-Stil kommen sich also mit Namen ohne Präfix nicht in die Quere. Soll die Variante mit Präfix auch im Animator ankommen, muss der Parameter am Avatar genauso heißen, etwa `v2/Foo`.

Der Schreibzugriff auf den Animator läuft immer über `PlayerSetup.ChangeAnimatorParam(name, value, ParameterChangeSource.OSC)`. Details findest du unter [Parameter-Schreibzugriffe](/avatars/parameter-setters/).

## Parameter für Augen und Brauen

Das OSC-Modul fürs Augentracking (`ABI_RC.Systems.FaceTracking.Impl.OSCEyeTrackingModule`) erkennt diese Namen.

| Parameter | Wirkung |
| --- | --- |
| `EyeLeftX`, `EyeLeftY`, `EyeRightX`, `EyeRightY` | Blickrichtung pro Auge, `-1` bis `1`. Das Modul führt die Werte zu einem Blickpunkt zusammen und verteilt sie je nach Vorzeichen auf die Ausdrücke für den Blick nach links, rechts, oben und unten. |
| `EyeLidRight`, `EyeLidLeft` | Der Wert fürs Blinzeln ist `InverseLerp(0.75, 0, value)` (bei `0` ganz geschlossen), der Wert fürs Aufreißen des Auges ist `InverseLerp(0.75, 1, value)`. |
| `EyeSquintRight`, `EyeSquintLeft` | Zusammenkneifen der Augen. Das Modul übernimmt den Wert unverändert. |
| `PupilDiameterRight`, `PupilDiameterLeft` | Pupillengröße pro Auge. Das Modul merkt sich den kleinsten und größten empfangenen Wert. Werte oberhalb der Mitte erweitern die Pupille, Werte darunter verengen sie. |
| `BrowPinchRight`, `BrowPinchLeft` | Brauen zusammenziehen. |
| `BrowLowererRight`, `BrowLowererLeft` | Brauen senken. |
| `BrowInnerUpRight`, `BrowInnerUpLeft` | Innere Brauenpartie heben. |
| `BrowOuterUpRight`, `BrowOuterUpLeft` | Äußere Brauenpartie heben. |

`PupilDiameterRight` und `PupilDiameterLeft` ersetzen den einzelnen Parameter `PupilDilation` aus älteren Builds. Da das Modul den Wertebereich erst zur Laufzeit ermittelt, können die ersten Werte nach dem Start ungleichmäßig abgebildet werden.

## Mund, Kiefer und Zunge (Unified Expressions)

Das OSC-Modul fürs Mundtracking (`ABI_RC.Systems.FaceTracking.Impl.OSCMouthTrackingModule`) ordnet jedem Namen aus Unified Expressions v2 einen Mundausdruck zu. Es erkennt die folgenden Namen.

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

`SoftPalateClose`, `ThroatSwallow`, `NeckFlexRight` und `NeckFlexLeft` sind im aktuellen Build neu.

### Bipolare Mundparameter

Bei einigen Parametern kommt ein einzelner Float mit Vorzeichen an. Das Modul schreibt ihn je nach Vorzeichen in einen von zwei Slots für Unified Expressions.

| Parameter | Wirkung bei positivem Wert | Wirkung bei negativem Wert |
|-----------|-----------------------|-----------------------|
| `CheekPuffSuckRight` | rechte Wange aufblasen | rechte Wange einziehen |
| `CheekPuffSuckLeft` | linke Wange aufblasen | linke Wange einziehen |
| `JawX` | Kiefer nach rechts | Kiefer nach links |
| `JawZ` | Kiefer nach vorne | Kiefer nach hinten |
| `MouthUpperX` | Oberlippe nach rechts | Oberlippe nach links |
| `MouthLowerX` | Unterlippe nach rechts | Unterlippe nach links |
| `TongueX` | Zunge nach rechts | Zunge nach links |
| `TongueY` | Zunge nach oben | Zunge nach unten |
| `TongueArchY` | Zunge nach oben wölben | Zunge nach unten wölben |
| `TongueShape` | positive Zungenform | negative Zungenform |

Der Animator-Parameter erhält weiter den unveränderten Float samt Vorzeichen. Nur das Gesichtstracking teilt den Wert nach Vorzeichen auf.

## Zeitüberschreitung

Beide Module merken sich, wann sie zuletzt einen erkannten Parameter empfangen haben. Bleibt ein solcher Parameter 5 s lang aus, liefert `IsDataAvailable()` bis zum Eintreffen neuer Daten `false`. Solange der OSC-Server nicht läuft, liefert die Methode ebenfalls `false`.

## Über OSCQuery verfügbare Parameter

Sobald ein OSC-Server gebunden ist, stellt `OSCAvatarModule.SetupOSCQuery` alle Parameter des Avatars unter `/avatar/parameters/...` bereit. Ist das OSC-Modul fürs Augentracking aktiv, kommen die Augenparameter mit dem Präfix `v2/` dazu (`v2/EyeLeftX`, `v2/EyeLidRight`, `v2/PupilDiameterRight` und weitere). Dasselbe gilt fürs Mundtracking. Diese Namen stehen selbst dann bereit, wenn der Animator des Avatars sie nicht deklariert. Ein externer OSCQuery-Client kann Gesichtstracking-Daten so über den üblichen Kanal `/avatar/parameters/` senden, ohne dass du für jeden Gesichtsausdruck einen Parameter anlegen musst.

:::note[Demnächst in public-nightly]
Seit Build 27002562 (2026-11-29) nimmt das Spiel Gesichtstracking-Daten auch als einzelne OSC-Nachricht an `/tracking/face/v1` entgegen. Ihr einziges Argument ist ein Blob mit genau 102 Bytes, je einem Byte pro Gesichtsausdruck aus Unified Expressions. Dabei werden die Werte von 0 bis 255 auf 0 bis 1 abgebildet. Das OSC-Modul fürs Augentracking liest die ersten 26 Bytes, das OSC-Modul fürs Mundtracking die übrigen 76 Bytes. Blobs mit einer anderen Länge ignoriert das Spiel. OSCQuery listet auch `/avatar/name` auf, den Namen des aktuellen Avatars als schreibgeschützten String, und `/avatar/avatarfullfacetracking` als schreibgeschützten booleschen Wert. Dieser Wert ist wahr, wenn der Avatar Gesichtstracking hat, keiner seiner synchronisierten Parameter das Präfix `v2/` trägt und ein OSC-Modul fürs Augen- oder Mundtracking läuft. Die sendende App kann den Wert abfragen und damit entscheiden, ob sie den Blob oder den Kanal `/avatar/parameters/` verwendet.
:::
