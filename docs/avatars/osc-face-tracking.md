---
title: "OSC Face Tracking"
description: "How OSC parameters dual-write into both the animator and the face-tracking buffer, plus the full Unified Expressions parameter list (eye, brow, mouth, jaw, tongue) recognised by CVR's OSC modules."
tags: [avatars, osc, face-tracking, animator]
source: "ABI_RC.Systems.OSC.Modules.OSCAvatarModule (Assembly-CSharp.dll)"
---

TL;DR: Every OSC **float** value sent to `/avatar/parameters/<Name>` is enqueued **into both** the avatar animator parameter queue and the face-tracking parameter queue. When the OSC eye or mouth tracking module is the active face-tracking module, the names below drive face tracking whether or not your animator declares them. `int` and `bool` OSC values only update the animator parameter. The OSC eye and mouth modules stop reporting data after 5 s without a recognised parameter.

## How the dual-write works

`OSCAvatarModule.HandleIncoming` parses the address and value type:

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

The face-tracking payload's hash is computed from the **last `/`-separated segment** of the path:

```csharp
ParameterHash = Animator.StringToHash(
    name.LastIndexOf('/') == -1 ? name : name.Substring(name.LastIndexOf('/') + 1));
```

So `/avatar/parameters/EyeLidRight` and `/avatar/parameters/v2/EyeLidRight` both resolve to the same face-tracking hash. The avatar animator queue uses the **full segment** (`v2/EyeLidRight`) as the parameter name, so prefixed VRC-style names won't collide with non-prefixed animator parameters unless your avatar declares a parameter literally called `v2/Foo`.

The avatar parameter dispatch always routes through `PlayerSetup.ChangeAnimatorParam(name, value, ParameterChangeSource.OSC)`. See [Parameter Setters](/avatars/parameter-setters/).

## Eye and brow parameters

The OSC eye module (`ABI_RC.Systems.FaceTracking.Impl.OSCEyeTrackingModule`) recognises these names:

| Parameter | Effect |
| --- | --- |
| `EyeLeftX`, `EyeLeftY`, `EyeRightX`, `EyeRightY` | Gaze per eye, `-1` to `1`. Combined into the gaze point, and also split by sign into the look-left/right and look-up/down expressions. |
| `EyeLidRight`, `EyeLidLeft` | Blink is `InverseLerp(0.75, 0, value)` (fully closed at `0`); eye wide is `InverseLerp(0.75, 1, value)`. |
| `EyeSquintRight`, `EyeSquintLeft` | Squint, written as is. |
| `PupilDiameterRight`, `PupilDiameterLeft` | Pupil size per eye. The module tracks the smallest and largest value it has seen; values above the midpoint drive pupil dilation and values below it drive constriction. |
| `BrowPinchRight`, `BrowPinchLeft` | Brow pinch. |
| `BrowLowererRight`, `BrowLowererLeft` | Brow lowerer. |
| `BrowInnerUpRight`, `BrowInnerUpLeft` | Inner brow raise. |
| `BrowOuterUpRight`, `BrowOuterUpLeft` | Outer brow raise. |

`PupilDiameterRight` and `PupilDiameterLeft` replace the single `PupilDilation` parameter of earlier game builds. Because the range is learned at runtime, the first values after the module starts may map unevenly.

## Mouth, jaw, tongue (Unified Expressions)

The OSC mouth module (`ABI_RC.Systems.FaceTracking.Impl.OSCMouthTrackingModule`) maps each Unified Expressions v2 name to one mouth expression. Names recognised:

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

`SoftPalateClose`, `ThroatSwallow`, `NeckFlexRight` and `NeckFlexLeft` are new in the current game build.

### Bipolar mouth parameters

These single floats are split into pairs of unified expression slots based on sign:

| Parameter | Positive value writes | Negative value writes |
|-----------|-----------------------|-----------------------|
| `CheekPuffSuckRight` | puff right | suck right |
| `CheekPuffSuckLeft` | puff left | suck left |
| `JawX` | jaw right | jaw left |
| `JawZ` | jaw forward | jaw back |
| `MouthUpperX` | upper-right | upper-left |
| `MouthLowerX` | lower-right | lower-left |
| `TongueX` | tongue right | tongue left |
| `TongueY` | tongue up | tongue down |
| `TongueArchY` | arch up | arch down |
| `TongueShape` | shape positive | shape negative |

The animator parameter still receives the raw signed float; the splitting only happens on the face-tracking side.

## Timeout

Both modules record the time of the last recognised parameter. After 5 s without one, `IsDataAvailable()` returns `false` until new data arrives. It also returns `false` while the OSC server is not running.

## OSCQuery surface

When an OSC server is bound, `OSCAvatarModule.SetupOSCQuery` exposes every parameter on the avatar under `/avatar/parameters/...`. If the active eye module is the OSC eye module, the `v2/` eye names (`v2/EyeLeftX`, `v2/EyeLidRight`, `v2/PupilDiameterRight` and so on) are added, and likewise for the mouth module, even when those names are not declared on the avatar's animator. This lets a remote OSCQuery client send face-tracking data through the standard `/avatar/parameters/` channel without the avatar author having to declare every shape.
