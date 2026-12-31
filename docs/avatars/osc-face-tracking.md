---
title: "OSC Face Tracking"
description: "How OSC face tracking reaches your avatar: floats on /avatar/parameters feed both the animator and face tracking, the eye and Unified Expressions names the OSC modules recognise, the v2/ prefix, the timeout, OSCQuery and the byte order of the face blob."
tags: [avatars, osc, face-tracking, animator]
source: "ABI_RC.Systems.OSC.Modules.OSCAvatarModule (Assembly-CSharp.dll)"
---

Face tracking apps on your PC can drive your avatar's face over OSC in two ways: as individual floats on `/avatar/parameters/<Name>`, or as one 102 byte blob on `/tracking/face/v1`. The game reads either one when OSC is chosen as the face tracking module, and your avatar shows it through its [CVR Face Tracking](/cck/components/cvr-face-tracking) components. This page lists the names and the byte order; ports and the rest of the OSC surface are on [OSC](/avatars/osc/).

## Turning it on

Pick OSC under Settings > Implementation > Face tracking > Eye Tracking Module and Mouth Tracking Module; each can be chosen on its own. OSC itself must be on (see [OSC](/avatars/osc/)). An OSC module reports data only while the OSC server runs, and stops reporting 5 s after the last recognised value, until new data arrives. The Local Player Eye Tracking and Local Player Mouth Tracking [parameter stream](/avatars/parameter-streams/) types read the same state.

## Floats feed the animator and face tracking

Every float sent to `/avatar/parameters/<Name>` does two things. It writes the animator parameter of that exact name if your avatar declares one, like any OSC parameter write. And it is handed to the active OSC face tracking modules, which match it by the last part of the name after the final `/`. So `/avatar/parameters/EyeLidRight` and `/avatar/parameters/v2/EyeLidRight` both drive the face tracking value for `EyeLidRight`, whether or not your animator declares either name.

On the animator side the full name counts: `v2/EyeLidRight` only writes a parameter literally called `v2/EyeLidRight`. Prefixed names therefore never collide with your own unprefixed parameters. Int and bool values, and messages with no argument, only write the animator parameter; face tracking takes floats only.

## Eye and brow parameters

The OSC eye module recognises these names:

| Parameter | Effect |
| --- | --- |
| `EyeLeftX`, `EyeLeftY`, `EyeRightX`, `EyeRightY` | Gaze per eye, `-1` to `1`. Combined into the gaze point, and also split by sign into the look left, right, up and down expressions. |
| `EyeLidRight`, `EyeLidLeft` | `0` is closed, `0.75` is open and relaxed, `1` is wide. Closing goes from `0.75` down to `0` and widening from `0.75` up to `1`. |
| `EyeSquintRight`, `EyeSquintLeft` | Squint, written as is. |
| `PupilDiameterRight`, `PupilDiameterLeft` | Pupil size per eye. The module tracks the smallest and largest value it has seen. Values above the midpoint drive pupil dilation and values below it drive constriction. |
| `BrowPinchRight`, `BrowPinchLeft` | Brow pinch. |
| `BrowLowererRight`, `BrowLowererLeft` | Brow lowerer. |
| `BrowInnerUpRight`, `BrowInnerUpLeft` | Inner brow raise. |
| `BrowOuterUpRight`, `BrowOuterUpLeft` | Outer brow raise. |

`PupilDiameterRight` and `PupilDiameterLeft` replace the single `PupilDilation` parameter from earlier game builds. Since the range is learned while the module runs, the first values after it starts may map unevenly.

## Mouth, jaw and tongue (Unified Expressions)

The OSC mouth module maps each Unified Expressions v2 name to one mouth expression. It recognises these names:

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

### Signed mouth parameters

A few parameters are a single signed float that the module splits into a pair of expressions depending on the sign:

| Parameter | Positive value writes | Negative value writes |
|-----------|-----------------------|-----------------------|
| `CheekPuffSuckRight` | puff right | suck right |
| `CheekPuffSuckLeft` | puff left | suck left |
| `JawX` | jaw right | jaw left |
| `JawZ` | jaw forward | jaw back |
| `MouthUpperX` | upper right | upper left |
| `MouthLowerX` | lower right | lower left |
| `TongueX` | tongue right | tongue left |
| `TongueY` | tongue up | tongue down |
| `TongueArchY` | arch up | arch down |
| `TongueShape` | shape positive | shape negative |

If your avatar declares one of these names, its animator parameter still receives the raw signed float. The splitting only happens on the face tracking side.

## OSCQuery

OSCQuery lists every parameter your avatar declares under `/avatar/parameters/`. While the OSC eye module is running it also lists `v2/EyeLeftX`, `v2/EyeLeftY`, `v2/EyeRightX`, `v2/EyeRightY`, `v2/EyeLidRight` and `v2/EyeLidLeft`. If the avatar has a CVR Face Tracking component, it adds the other `v2/` eye names (`v2/EyeSquintRight`, `v2/PupilDiameterRight` and so on) while the OSC eye module runs, and every `v2/` mouth name while the OSC mouth module runs. A name is left out when one of your own parameters already ends with it. That way an OSCQuery aware app finds a channel for every shape even though you didn't declare them.

OSCQuery also lists `/avatar/avatarfullfacetracking`, a read only bool that is true when the avatar has a CVR Face Tracking component, has no synced parameter whose name starts with `v2/` or contains `/v2/`, and an OSC eye or mouth module is running. A sending app can read that flag (the game also sends it after every avatar change) to decide between the face blob and the `/avatar/parameters/` channel.

## Face blob

The game also takes face tracking as a single OSC message at `/tracking/face/v1` whose only argument is a blob of exactly 102 bytes, one byte per Unified Expressions shape, with `0` to `255` mapped to `0` to `1`. The OSC eye module reads the first 26 bytes and the OSC mouth module the other 76. A blob of any other length, or a message with more than one argument, is ignored, and when several blobs arrive within one frame only the newest is used. The eye gaze is worked out from the four look shapes of each eye.

| Bytes | Shapes, in order |
|-------|------------------|
| `0` to `7` | EyeLookOutRight, EyeLookInRight, EyeLookUpRight, EyeLookDownRight, EyeLookOutLeft, EyeLookInLeft, EyeLookUpLeft, EyeLookDownLeft |
| `8` to `9` | EyeClosedRight, EyeClosedLeft |
| `10` to `13` | EyeDilationRight, EyeDilationLeft, EyeConstrictRight, EyeConstrictLeft |
| `14` to `17` | EyeSquintRight, EyeSquintLeft, EyeWideRight, EyeWideLeft |
| `18` to `25` | BrowPinchRight, BrowPinchLeft, BrowLowererRight, BrowLowererLeft, BrowInnerUpRight, BrowInnerUpLeft, BrowOuterUpRight, BrowOuterUpLeft |
| `26` to `35` | NasalDilationRight, NasalDilationLeft, NasalConstrictRight, NasalConstrictLeft, CheekSquintRight, CheekSquintLeft, CheekPuffRight, CheekPuffLeft, CheekSuckRight, CheekSuckLeft |
| `36` to `43` | JawOpen, JawRight, JawLeft, JawForward, JawBackward, JawClench, JawMandibleRaise, MouthClosed |
| `44` to `57` | LipSuckUpperRight, LipSuckUpperLeft, LipSuckLowerRight, LipSuckLowerLeft, LipSuckCornerRight, LipSuckCornerLeft, LipFunnelUpperRight, LipFunnelUpperLeft, LipFunnelLowerRight, LipFunnelLowerLeft, LipPuckerUpperRight, LipPuckerUpperLeft, LipPuckerLowerRight, LipPuckerLowerLeft |
| `58` to `65` | MouthUpperUpRight, MouthUpperUpLeft, MouthUpperDeepenRight, MouthUpperDeepenLeft, NoseSneerRight, NoseSneerLeft, MouthLowerDownRight, MouthLowerDownLeft |
| `66` to `85` | MouthUpperRight, MouthUpperLeft, MouthLowerRight, MouthLowerLeft, MouthCornerPullRight, MouthCornerPullLeft, MouthCornerSlantRight, MouthCornerSlantLeft, MouthFrownRight, MouthFrownLeft, MouthStretchRight, MouthStretchLeft, MouthDimpleRight, MouthDimpleLeft, MouthRaiserUpper, MouthRaiserLower, MouthPressRight, MouthPressLeft, MouthTightenerRight, MouthTightenerLeft |
| `86` to `101` | TongueOut, TongueUp, TongueDown, TongueRight, TongueLeft, TongueRoll, TongueBendDown, TongueCurlUp, TongueSquish, TongueFlat, TongueTwistRight, TongueTwistLeft, SoftPalateClose, ThroatSwallow, NeckFlexRight, NeckFlexLeft |

## Testing

Turn on Settings > Implementation > OSC > Enable Verbose Logging and check the game log for `[Receiving] Found handler and Queued action for /tracking/face/v1` or for your parameter addresses (see [OSC](/avatars/osc/#testing-your-setup)). Other players only see your face move while they are close and looking at you, see [Scaling and Culling](/avatars/scaling-and-culling/#network-ik-interest).
