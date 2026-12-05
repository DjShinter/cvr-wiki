---
title: "Handgester"
description: "Vilka värden spelet skriver till GestureLeft och GestureRight, hur värdena bestäms för olika typer av VR-handkontroller och hur blockerade avatarer använder dem."
tags: [avatars, animator, gestures, input]
source: "ABI_RC.Systems.InputManagement.XR.CVRXRModule (Assembly-CSharp.dll)"
sourceHash: "da6f53ec3c80"
---

Spelet skriver varje hands gest till `GestureLeft` och `GestureRight` som ett flyttal mellan `-1` och `6`. `-1` betyder öppen hand, `0` är neutralläget och `0` till `1` anger hur hårt handen knyts. `2` till `6` ger tummen upp, pistolgest, pekgest, segertecken och rocktecken. Vilka knappar du trycker på eller hur långt du behöver böja fingrarna beror på vilken typ av handkontroll du använder.

## Gestvärden

I CCK finns namnen på gesterna i `ABI.CCK.Scripts.CVRCommon.GestureIndex`.

| Värde | Gest |
| --- | --- |
| `-1` | Öppen hand |
| `0` | Neutralläge |
| `0` till `1` | Steglöst knuten hand (`1` är helt knuten hand) |
| `2` | Tummen upp |
| `3` | Pistolgest |
| `4` | Pekgest |
| `5` | Segertecken (fredstecken) |
| `6` | Rocktecken |

`GestureLeftIdx` och `GestureRightIdx` innehåller samma värden avrundade till heltal (se [Animator-parametrar](/avatars/animator-parameters/)). I Lua läser du dem via `Player.Core` (se [PlayerAPI](/lua/api/player-api#gesture-values)).

## Så beror gesterna på utrustningen

`CVRXRModule.Update_Gestures()` väljer mellan tre sätt att tolka gesterna beroende på typen av handkontroll.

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

### Standard (handkontroller av Touch-typ)

Standardläget gäller för övriga handkontroller, exempelvis Touch. Index, handspårning, Vive och Mixed Reality har egna lägen. Spelet läser av om tummen vidrör någon av kontrollerna (`Primary2DAxisTouch`, `PrimaryTouch` eller `SecondaryTouch`), om avtryckaren är aktiv (`TriggerTouch` eller `Trigger > 0`) och om greppet är aktivt (`GripTouch` eller `Grip > 0`).

| Tumkontakt | Avtryckare | Grepp | Gest |
| --- | --- | --- | --- |
| nej | nej | nej | `-1` öppen hand |
| ja | ja | ja | steglöst knuten hand, utifrån greppvärdet |
| nej | ja | `> 0.5` | `2` tummen upp |
| nej | nej | `> 0.5` | `3` pistolgest |
| ja | nej | `> 0.5` | `4` pekgest |
| ja | nej | nej | `5` segertecken |
| ja | `> 0.5` | nej | `6` rocktecken |

Alla andra kombinationer ger `0`. För att handen ska knytas steglöst måste alla tre insignaler vara aktiva. Hur hårt handen knyts följer greppaxeln.

### Vive och Windows Mixed Reality

Spelet läser av vinkeln för tummens läge på styrplattan (`Primary2DAxis`, eller ersättningsvärdet för emotes så länge du håller kvar det). Gesten styrs av vilken sektor tummen ligger i. Inom dödzonen `VrViveGestureDeadZone` följer den steglöst knutna handen avtryckaren. Om du trycker in greppet förbi `0.5` utan att klicka på styrplattan blir värdet `-1`.

| Sektor på styrplattan | Vänster hand | Höger hand |
| --- | --- | --- |
| `(252°, 324°]` | `2` | `5` |
| `(180°, 252°]` | `3` | `6` |
| `(324°, 360°]` och `[0°, 36°]` | `4` | `4` |
| `(36°, 108°]` | `5` | `2` |
| `(108°, 180°]` | `6` | `3` |
| inom dödzonen, utan klick | avtryckarens värde | avtryckarens värde |
| grepp `> 0.5`, utan klick | `-1` | `-1` |

### Index och XR-handspårning

`Update_Gestures_Index` jämför de normaliserade värdena för hur mycket de fem fingrarna är böjda med två tröskelvärden. Ett böjvärde räknas som lågt om det ligger under `VrIndexLowerBound` och som högt om det når upp till `VrIndexUpperBound` eller högre.

| Tumme | Pekfinger | Långfinger | Ringfinger | Lillfinger | Gest |
| --- | --- | --- | --- | --- | --- |
| lågt | lågt | lågt | lågt | lågt | `-1` öppen hand |
| något finger högt | | | | | avtryckarens värde (steglöst knuten hand), om ingen rad nedan stämmer |
| lågt | högt | högt | högt | högt | `2` tummen upp |
| lågt | lågt | högt | högt | högt | `3` pistolgest |
| högt | lågt | högt | högt | högt | `4` pekgest |
| högt | lågt | lågt | högt | högt | `5` segertecken |
| högt | högt | lågt | högt | högt | `6` |
| högt | under den övre tröskeln | minst den nedre tröskeln | högt | under den övre tröskeln | `6` rocktecken |

Resultatet sparas i `GestureRaw`. Med Index-handkontroller följer gesten det värdet när skelettspårning är på eller när gester härleds från fingerspårningen. Med XR-handspårning följer gesten `GestureRaw` när skelettspårning är på och handen inte används för att interagera med en knapp.

## Blockerade avatarer

När en avatar är blockerad visar `CVRBlockedAvatarController` en handmodell med sju blendshapes som styrs av `GestureLeft` och `GestureRight`. Spelet slår upp vilket blendshape-index som motsvarar varje gestvärde.

| Gest | Blendshape-index |
| --- | --- |
| `-1` öppen hand | `0` |
| `4` pekgest | `1` |
| `3` pistolgest | `2` |
| `5` segertecken | `3` |
| alla andra värden utom noll (till exempel steglöst knuten hand) | `4` |
| `2` tummen upp | `5` |
| `6` rocktecken | `6` |
