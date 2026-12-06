---
title: "Handgester"
description: "Gestvärdena i GestureLeft och GestureRight, hur de bestäms för olika VR-handkontroller och hur spelet använder dem för blockerade avatarer."
tags: [avatars, animator, gestures, input]
source: "ABI_RC.Systems.InputManagement.XR.CVRXRModule (Assembly-CSharp.dll)"
sourceHash: "da6f53ec3c80"
---

Spelet skriver vänster och höger hands gestvärde till `GestureLeft` respektive `GestureRight` som flyttal från `-1` till `6`. Värdet `-1` står för öppen hand, `0` är neutralläget och intervallet från `0` till `1` anger hur mycket handen knyts. Värdena `2` till `6` motsvarar i tur och ordning tummen upp, pistolgest, pekgest, segertecken och rocktecken. Vilka knapptryckningar eller fingerböjningar som ger de olika värdena beror på typen av handkontroll.

## Gestvärden [#gesture-values]

CCK anger gesternas namn i `ABI.CCK.Scripts.CVRCommon.GestureIndex`.

| Värde | Gest |
| --- | --- |
| `-1` | Öppen hand |
| `0` | Neutralläge |
| `0` till `1` | Handen knyts steglöst och är helt knuten vid `1`. |
| `2` | Tummen upp |
| `3` | Pistolgest |
| `4` | Pekgest |
| `5` | Segertecken (fredstecken) |
| `6` | Rocktecken |

`GestureLeftIdx` och `GestureRightIdx` innehåller gestvärdena avrundade till heltal (se [Animator-parametrar](/avatars/animator-parameters/)). Lua-skript kan läsa heltalsvärdena via `Player.Core` (se [PlayerAPI](/lua/api/player-api#gesture-values)).

## Gesttolkning per typ av handkontroll [#per-device-behaviour]

`CVRXRModule.Update_Gestures()` använder typen av handkontroll för att välja en av tre metoder för gesttolkning.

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

### Standardmetod för handkontroller av Touch-typ [#default-touch-style-controllers]

Standardmetoden gäller för handkontroller som Touch. Index, handspårning, Vive och Mixed Reality hanteras separat. Spelet läser av om tummen har kontakt (`Primary2DAxisTouch`, `PrimaryTouch` eller `SecondaryTouch`), om avtryckaren är aktiv (`TriggerTouch` eller `Trigger > 0`) och om greppet är aktivt (`GripTouch` eller `Grip > 0`).

| Kontakt med tummen | Avtryckare | Grepp | Gest |
| --- | --- | --- | --- |
| nej | nej | nej | `-1` öppen hand |
| ja | ja | ja | handen knyts steglöst enligt greppvärdet |
| nej | ja | `> 0.5` | `2` tummen upp |
| nej | nej | `> 0.5` | `3` pistolgest |
| ja | nej | `> 0.5` | `4` pekgest |
| ja | nej | nej | `5` segertecken |
| ja | `> 0.5` | nej | `6` rocktecken |

Alla kombinationer som saknas i tabellen ger `0`. När alla tre insignaler är aktiva knyts handen steglöst, och hur mycket den knyts avgörs av greppaxeln, oberoende av hur långt avtryckaren trycks in.

### Vive och Windows Mixed Reality [#vive-and-windows-mixed-reality]

Spelet tolkar styrplattans värde som en vinkel och väljer gest utifrån den sektor där tummen befinner sig. Vinkeln hämtas från `Primary2DAxis` eller från emotens ersättningsvärde så länge spelaren håller kvar emotevalet. Inom dödzonen `VrViveGestureDeadZone` styr avtryckaren steglöst hur mycket handen knyts. När greppet trycks in förbi `0.5` utan klick på styrplattan blir gestvärdet `-1`.

| Sektor på styrplattan | Vänster hand | Höger hand |
| --- | --- | --- |
| `(252°, 324°]` | `2` | `5` |
| `(180°, 252°]` | `3` | `6` |
| `(324°, 360°]` och `[0°, 36°]` | `4` | `4` |
| `(36°, 108°]` | `5` | `2` |
| `(108°, 180°]` | `6` | `3` |
| dödzon utan klick | avtryckarvärdet | avtryckarvärdet |
| greppvärde `> 0.5` utan klick | `-1` | `-1` |

### Index och XR-handspårning [#index-and-xr-hand-tracking]

`Update_Gestures_Index` jämför två tröskelvärden med det normaliserade böjvärdet för vart och ett av de fem fingrarna. Värden under `VrIndexLowerBound` räknas som låga, medan värden från och med `VrIndexUpperBound` räknas som höga.

| Tumme | Pekfinger | Långfinger | Ringfinger | Lillfinger | Gest |
| --- | --- | --- | --- | --- | --- |
| lågt | lågt | lågt | lågt | lågt | `-1` öppen hand |
| högt värde för något finger | | | | | avtryckarvärdet styr steglöst hur mycket handen knyts, om ingen rad nedan stämmer |
| lågt | högt | högt | högt | högt | `2` tummen upp |
| lågt | lågt | högt | högt | högt | `3` pistolgest |
| högt | lågt | högt | högt | högt | `4` pekgest |
| högt | lågt | lågt | högt | högt | `5` segertecken |
| högt | högt | lågt | högt | högt | `6` |
| högt | under den övre tröskeln | minst den nedre tröskeln | högt | under den övre tröskeln | `6` rocktecken |

Resultatet sparas i `GestureRaw`. Med Index-handkontroller används värdet som gest när skelettspårning eller gesttolkning från fingerspårning är aktiverad. Med XR-handspårning används `GestureRaw` bara när skelettspårning är aktiverad och handen inte interagerar med någon knapp.

## Blockerade avatarer [#blocked-avatars]

För blockerade avatarer visar `CVRBlockedAvatarController` en handmesh med sju blendshapes och styr den med `GestureLeft` och `GestureRight`. Varje gestvärde översätts till det blendshape-index som anges i tabellen.

| Gest | Blendshape-index |
| --- | --- |
| `-1` öppen hand | `0` |
| `4` pekgest | `1` |
| `3` pistolgest | `2` |
| `5` segertecken | `3` |
| övriga värden utom noll, till exempel när handen knyts steglöst | `4` |
| `2` tummen upp | `5` |
| `6` rocktecken | `6` |
