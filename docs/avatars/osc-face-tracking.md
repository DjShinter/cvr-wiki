---
title: "OSC Face Tracking"
description: "How OSC parameters dual-write into both the animator and the face-tracking buffer, plus the full Unified Expressions parameter list (eye, brow, mouth, jaw, tongue) recognised by CVR's OSC modules."
tags: [avatars, osc, face-tracking, animator]
source: "ABI_RC.Systems.OSC.Modules.OSCAvatarModule (Assembly-CSharp.dll)"
---

Every OSC float sent to `/avatar/parameters/<Name>` goes into two queues: the avatar animator parameter queue and the face-tracking parameter queue. So when the OSC eye or mouth tracking module is the active face-tracking module, the names on this page drive face tracking whether or not your animator declares them. `int` and `bool` OSC values only update the animator parameter, and the OSC eye and mouth modules stop reporting data after 5 s without a recognised parameter.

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

The face-tracking payload's hash comes from the last `/`-separated segment of the path:

```csharp
ParameterHash = Animator.StringToHash(
    name.LastIndexOf('/') == -1 ? name : name.Substring(name.LastIndexOf('/') + 1));
```

That means `/avatar/parameters/EyeLidRight` and `/avatar/parameters/v2/EyeLidRight` resolve to the same face-tracking hash. The avatar animator queue, on the other hand, uses the full segment (`v2/EyeLidRight`) as the parameter name. Prefixed VRC-style names therefore won't collide with non-prefixed animator parameters unless your avatar declares a parameter literally called `v2/Foo`.

On the animator side, the write always goes through `PlayerSetup.ChangeAnimatorParam(name, value, ParameterChangeSource.OSC)`, as described in [Parameter Setters](/avatars/parameter-setters/).

## Eye and brow parameters

The OSC eye module (`ABI_RC.Systems.FaceTracking.Impl.OSCEyeTrackingModule`) recognises these names:

| Parameter | Effect |
| --- | --- |
| `EyeLeftX`, `EyeLeftY`, `EyeRightX`, `EyeRightY` | Gaze per eye, `-1` to `1`. Combined into the gaze point, and also split by sign into the look-left/right and look-up/down expressions. |
| `EyeLidRight`, `EyeLidLeft` | Blink is `InverseLerp(0.75, 0, value)` (fully closed at `0`) and eye wide is `InverseLerp(0.75, 1, value)`. |
| `EyeSquintRight`, `EyeSquintLeft` | Squint, written as is. |
| `PupilDiameterRight`, `PupilDiameterLeft` | Pupil size per eye. The module tracks the smallest and largest value it has seen. Values above the midpoint drive pupil dilation and values below it drive constriction. |
| `BrowPinchRight`, `BrowPinchLeft` | Brow pinch. |
| `BrowLowererRight`, `BrowLowererLeft` | Brow lowerer. |
| `BrowInnerUpRight`, `BrowInnerUpLeft` | Inner brow raise. |
| `BrowOuterUpRight`, `BrowOuterUpLeft` | Outer brow raise. |

`PupilDiameterRight` and `PupilDiameterLeft` replace the single `PupilDilation` parameter from earlier game builds. Since the range is learned at runtime, the first values after the module starts may map unevenly.

## Mouth, jaw, tongue (Unified Expressions)

The OSC mouth module (`ABI_RC.Systems.FaceTracking.Impl.OSCMouthTrackingModule`) maps each Unified Expressions v2 name to one mouth expression. It recognises these names:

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

A few parameters are a single signed float that the module splits into a pair of unified expression slots depending on the sign:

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

The animator parameter still receives the raw signed float. The splitting only happens on the face-tracking side.

## Face blob at `/tracking/face/v1`

Instead of one message per shape, a tracking app can send all face data in one OSC message at `/tracking/face/v1`. Its only argument is a blob of exactly 102 bytes, one byte per Unified Expressions shape, with `0` to `255` mapped to `0` to `1`. The OSC eye module reads the first 26 bytes and the OSC mouth module the other 76. A message with any other argument count, type or blob length is ignored. A blob counts as recognised data for the timeout below. It skips the `/avatar/parameters/` path, so no animator parameter is written by name from the message, but the expressions it fills still reach your avatar through [CVR Face Tracking](/cck/components/cvr-face-tracking), including any local parameters mapped there.

## Timeout

Both modules remember when they last saw a recognised parameter or blob. After 5 s without one, `IsDataAvailable()` returns `false` until new data arrives, and it also returns `false` while the OSC server is not running.

## OSCQuery surface

When an OSC server is bound, `OSCAvatarModule.SetupOSCQuery` exposes every parameter on the avatar under `/avatar/parameters/...`. If the active eye module is the OSC eye module, it also adds the `v2/` eye names (`v2/EyeLeftX`, `v2/EyeLidRight`, `v2/PupilDiameterRight` and so on), and the same goes for the mouth module, even when the avatar's animator doesn't declare those names. A remote OSCQuery client can then send face-tracking data through the standard `/avatar/parameters/` channel without the avatar author declaring every shape.

OSCQuery also lists `/avatar/name`, the current avatar's name as a read-only string, and `/avatar/avatarfullfacetracking`, a read-only bool that is true when the avatar has face tracking, an OSC eye or mouth module is running, and the animator has no parameter whose name starts with `v2/` or contains `/v2/` that could sync. "Could sync" here only means the parameter doesn't start with `#`, isn't a trigger, isn't a core parameter and isn't driven by an animation curve. The check ignores whether Advanced Avatar Settings is on and whether the parameter fits the AAS budget, so such a parameter turns the flag off even on an avatar without AAS or when it is over budget. The game also sends `/avatar/avatarfullfacetracking` as an OSC message right after `/avatar/change` when you switch avatars. A sending app can read that flag to decide between the blob and the `/avatar/parameters/` channel.
