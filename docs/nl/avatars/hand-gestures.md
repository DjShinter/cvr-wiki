---
title: "Handgebaren"
description: "De gebaarwaarden van GestureLeft en GestureRight, de invoer per type VR-controller en de weergave van handgebaren bij geblokkeerde avatars."
tags: [avatars, animator, gestures, input]
source: "ABI_RC.Systems.InputManagement.XR.CVRXRModule (Assembly-CSharp.dll)"
sourceHash: "da6f53ec3c80"
---

Het spel legt het gebaar van de linker- en rechterhand vast in respectievelijk `GestureLeft` en `GestureRight`, als float van `-1` tot en met `6`. Een open hand heeft de waarde `-1` en de neutrale stand krijgt `0`. Van `0` tot en met `1` sluit de hand geleidelijk tot een vuist. De waarden `2` tot en met `6` staan achtereenvolgens voor duim omhoog, pistoolgebaar, wijzen, vredesteken en rockgebaar. Per type controller verschilt welke knoppen of vingerbewegingen het gebaar bepalen.

## Gebaarwaarden [#gesture-values]

De CCK legt de gebaarwaarden vast in `ABI.CCK.Scripts.CVRCommon.GestureIndex`.

| Waarde | Handgebaar |
| --- | --- |
| `-1` | Open hand |
| `0` | Neutrale stand |
| `0` tot en met `1` | Analoge vuist, volledig gesloten bij `1` |
| `2` | Duim omhoog |
| `3` | Pistoolgebaar |
| `4` | Wijzen met de wijsvinger |
| `5` | Vredesteken (V-gebaar) |
| `6` | Rockgebaar |

`GestureLeftIdx` en `GestureRightIdx` geven dezelfde gebaarwaarden, maar afgerond op een geheel getal (zie [Animator-parameters](/avatars/animator-parameters/)). In Lua zijn die waarden beschikbaar via `Player.Core` (zie [PlayerAPI](/lua/api/player-api#gesture-values)).

## Gebaarherkenning per type controller [#per-device-behaviour]

Afhankelijk van het type controller kiest `CVRXRModule.Update_Gestures()` een van drie invoerschema's.

```csharp
case eXRControllerType.Index:
case eXRControllerType.XRHand:
    Update_Gestures_Index(Type == eXRControllerType.Index);
    break;
case eXRControllerType.Vive:
case eXRControllerType.MixedReality:
    Update_Gestures_Vive();
    break;
default:
    Update_Gestures_Default();
    break;
```

### Standaardschema voor onder meer Touch-controllers [#default-touch-style-controllers]

Index, handtracking, Vive en Mixed Reality vallen onder een ander schema. Voor de overige controllers controleert het spel of de duim een bedieningselement raakt (`Primary2DAxisTouch`, `PrimaryTouch` of `SecondaryTouch`), of de trekker actief is (`TriggerTouch` of `Trigger > 0`) en of de greepknop actief is (`GripTouch` of `Grip > 0`).

| Duimcontact | Trekker | Greepknop | Handgebaar |
| --- | --- | --- | --- |
| nee | nee | nee | `-1` open hand |
| ja | ja | ja | analoge vuist volgens de waarde van de greepknop |
| nee | ja | `> 0.5` | `2` duim omhoog |
| nee | nee | `> 0.5` | `3` pistoolgebaar |
| ja | nee | `> 0.5` | `4` wijzen |
| ja | nee | nee | `5` vredesteken |
| ja | `> 0.5` | nee | `6` rockgebaar |

Alle overige combinaties leveren `0` op. Voor een analoge vuist moeten alle drie de invoerbronnen actief zijn. Hoe ver de vuist sluit, volgt uit de as van de greepknop, ongeacht hoe ver de trekker is ingedrukt.

### Vive en Windows Mixed Reality [#vive-and-windows-mixed-reality]

Het spel leest de trackpadinvoer (`Primary2DAxis`, of de emote-override zolang die wordt ingedrukt) als een hoek en kiest het gebaar bij de sector waarin de duim zich bevindt. Binnen `VrViveGestureDeadZone` volgt de analoge vuist de waarde van de trekker. Wordt de greepknop verder dan `0.5` ingedrukt zonder klik op het trackpad, dan is het resultaat `-1`.

| Trackpadsector | Linkerhand | Rechterhand |
| --- | --- | --- |
| `(252°, 324°]` | `2` | `5` |
| `(180°, 252°]` | `3` | `6` |
| `(324°, 360°]` en `[0°, 36°]` | `4` | `4` |
| `(36°, 108°]` | `5` | `2` |
| `(108°, 180°]` | `6` | `3` |
| binnen de dode zone, zonder trackpadklik | waarde van de trekker | waarde van de trekker |
| greepknop `> 0.5`, zonder trackpadklik | `-1` | `-1` |

### Index en XR-handtracking [#index-and-xr-hand-tracking]

`Update_Gestures_Index` vergelijkt de genormaliseerde buigwaarden van de vijf vingers met twee drempels. Onder `VrIndexLowerBound` telt de waarde als laag, vanaf `VrIndexUpperBound` als hoog.

| Duim | Wijsvinger | Middelvinger | Ringvinger | Pink | Handgebaar |
| --- | --- | --- | --- | --- | --- |
| laag | laag | laag | laag | laag | `-1` open hand |
| minstens één vinger hoog | | | | | waarde van de trekker (analoge vuist), tenzij een combinatie verderop in de tabel van toepassing is |
| laag | hoog | hoog | hoog | hoog | `2` duim omhoog |
| laag | laag | hoog | hoog | hoog | `3` pistoolgebaar |
| hoog | laag | hoog | hoog | hoog | `4` wijzen |
| hoog | laag | laag | hoog | hoog | `5` vredesteken |
| hoog | hoog | laag | hoog | hoog | `6` |
| hoog | onder de bovengrens | op of boven de ondergrens | hoog | onder de bovengrens | `6` rockgebaar |

Het spel bewaart de uitkomst als `GestureRaw`. Bij Index-controllers bepaalt die waarde het gebaar zolang skelettracking aanstaat of de optie om gebaren uit vingertracking af te leiden is ingeschakeld. Bij XR-handtracking volgt het gebaar `GestureRaw` zolang skelettracking aanstaat en de hand geen knop bedient.

## Geblokkeerde avatars [#blocked-avatars]

Voor een geblokkeerde avatar toont `CVRBlockedAvatarController` een mesh van een hand met zeven blendshapes. De controller zet de waarden van `GestureLeft` en `GestureRight` om in de bijbehorende blendshape-indexen.

| Handgebaar | Blendshape-index |
| --- | --- |
| `-1` open hand | `0` |
| `4` wijzen | `1` |
| `3` pistoolgebaar | `2` |
| `5` vredesteken | `3` |
| elke andere waarde behalve nul, bijvoorbeeld de analoge vuist | `4` |
| `2` duim omhoog | `5` |
| `6` rockgebaar | `6` |
