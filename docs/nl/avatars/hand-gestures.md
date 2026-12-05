---
title: "Handgebaren"
description: "Welke waarden het spel schrijft naar GestureLeft en GestureRight, hoe elk type VR-controller die waarden bepaalt en hoe geblokkeerde avatars ze gebruiken."
tags: [avatars, animator, gestures, input]
source: "ABI_RC.Systems.InputManagement.XR.CVRXRModule (Assembly-CSharp.dll)"
sourceHash: "da6f53ec3c80"
---

Het spel schrijft de handgebaren naar `GestureLeft` en `GestureRight` als floats van `-1` tot en met `6`. Bij `-1` is de hand open en bij `0` is de stand neutraal. Tussen `0` en `1` sluit de hand geleidelijk tot een vuist. De waarden `2` tot en met `6` staan voor duim omhoog, pistoolgebaar, wijzen, vredesteken en rockgebaar. Welke knoppen of vingerbuigingen bij elke waarde horen, hangt af van het type controller.

## Gebaarwaarden

In de CCK staan deze waarden in `ABI.CCK.Scripts.CVRCommon.GestureIndex`.

| Waarde | Gebaar |
| --- | --- |
| `-1` | Open hand |
| `0` | Neutraal |
| `0` tot en met `1` | Analoge vuist (`1` is een volledig gesloten vuist) |
| `2` | Duim omhoog |
| `3` | Pistoolgebaar |
| `4` | Wijzen |
| `5` | Vredesteken (V-gebaar) |
| `6` | Rockgebaar |

`GestureLeftIdx` en `GestureRightIdx` bevatten dezelfde waarde, afgerond op een geheel getal (zie [Animator-parameters](/avatars/animator-parameters/)). In Lua lees je ze uit via `Player.Core` (zie [PlayerAPI](/lua/api/player-api#gesture-values)).

## Gedrag per type controller

`CVRXRModule.Update_Gestures()` kiest één van drie schema's op basis van het type controller.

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

### Standaard (controllers zoals Touch)

Het standaardschema geldt voor controllers die buiten de typen Index, handtracking, Vive en Mixed Reality vallen. Het schema kijkt of je duim een bedieningselement raakt (een van `Primary2DAxisTouch`, `PrimaryTouch` of `SecondaryTouch`), of de trekker actief is (`TriggerTouch` of `Trigger > 0`) en of de greepknop actief is (`GripTouch` of `Grip > 0`).

| Duimcontact | Trekker | Greepknop | Gebaar |
| --- | --- | --- | --- |
| nee | nee | nee | `-1` open hand |
| ja | ja | ja | analoge vuist op basis van de waarde van de greepknop |
| nee | ja | `> 0.5` | `2` duim omhoog |
| nee | nee | `> 0.5` | `3` pistoolgebaar |
| ja | nee | `> 0.5` | `4` wijzen |
| ja | nee | nee | `5` vredesteken |
| ja | `> 0.5` | nee | `6` rockgebaar |

Elke andere combinatie geeft `0`. Voor de analoge vuist moeten alle drie de invoerwaarden actief zijn. Hoe ver de vuist sluit, hangt af van de as van de greepknop.

### Vive en Windows Mixed Reality

Het spel leest de trackpadinvoer (`Primary2DAxis`, of de emote-override zolang je die ingedrukt houdt) als een hoek. Het gebaar hangt af van de sector waarin je duim zit. Binnen `VrViveGestureDeadZone` volgt de analoge vuist de trekker. Knijp je de greepknop voorbij `0.5` zonder op het trackpad te klikken, dan krijg je `-1`.

| Trackpadsector | Linkerhand | Rechterhand |
| --- | --- | --- |
| `(252°, 324°]` | `2` | `5` |
| `(180°, 252°]` | `3` | `6` |
| `(324°, 360°]` en `[0°, 36°]` | `4` | `4` |
| `(36°, 108°]` | `5` | `2` |
| `(108°, 180°]` | `6` | `3` |
| binnen de dode zone, zonder klik | waarde van de trekker | waarde van de trekker |
| greepknop `> 0.5`, zonder klik | `-1` | `-1` |

### Index en XR-handtracking

`Update_Gestures_Index` vergelijkt de genormaliseerde buigwaarden van de vijf vingers met twee drempels. Een vinger telt als laag als de waarde onder `VrIndexLowerBound` ligt, en als hoog als die gelijk is aan of hoger is dan `VrIndexUpperBound`.

| Duim | Wijsvinger | Middelvinger | Ringvinger | Pink | Gebaar |
| --- | --- | --- | --- | --- | --- |
| laag | laag | laag | laag | laag | `-1` open hand |
| een willekeurige vinger hoog | | | | | waarde van de trekker (analoge vuist), tenzij een rij hieronder overeenkomt |
| laag | hoog | hoog | hoog | hoog | `2` duim omhoog |
| laag | laag | hoog | hoog | hoog | `3` pistoolgebaar |
| hoog | laag | hoog | hoog | hoog | `4` wijzen |
| hoog | laag | laag | hoog | hoog | `5` vredesteken |
| hoog | hoog | laag | hoog | hoog | `6` |
| hoog | onder de bovengrens | op of boven de ondergrens | hoog | onder de bovengrens | `6` rockgebaar |

Het spel slaat het resultaat op als `GestureRaw`. Bij Index-controllers volgt het gebaar die waarde zolang skelettracking aanstaat of het afleiden van gebaren uit vingertracking is ingeschakeld. Bij XR-handtracking volgt het gebaar `GestureRaw` zolang skelettracking aanstaat en de hand geen knop bedient.

## Geblokkeerde avatars

Als een avatar geblokkeerd is, toont `CVRBlockedAvatarController` een handmesh met zeven blendshapes. De controller gebruikt `GestureLeft` en `GestureRight` om voor elk gebaar de bijbehorende blendshape-index te kiezen.

| Gebaar | Blendshape-index |
| --- | --- |
| `-1` open hand | `0` |
| `4` wijzen | `1` |
| `3` pistoolgebaar | `2` |
| `5` vredesteken | `3` |
| elke andere waarde behalve nul (bijvoorbeeld de analoge vuist) | `4` |
| `2` duim omhoog | `5` |
| `6` rockgebaar | `6` |
