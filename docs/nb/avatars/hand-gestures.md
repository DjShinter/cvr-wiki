---
title: "Håndbevegelser"
description: "Verdier for håndbevegelser i GestureLeft og GestureRight, inndata fra de ulike VR-kontrollerne og bruk av verdiene på blokkerte avatarer."
tags: [avatars, animator, gestures, input]
source: "ABI_RC.Systems.InputManagement.XR.CVRXRModule (Assembly-CSharp.dll)"
sourceHash: "da6f53ec3c80"
---

Spillet bruker et flyttall fra `-1` til `6` for å angi håndbevegelsen i `GestureLeft` og `GestureRight`. Verdien `-1` står for åpen hånd og `0` for nøytral hånd, mens hånden lukkes gradvis til en knyttneve fra `0` til `1`. Verdiene fra `2` til `6` står i tur og orden for tommel opp, pistoltegn, peking med pekefingeren, V-tegn og rock and roll. Typen VR-kontroller avgjør hvilke knapper eller grader av fingerbøy som gir de ulike verdiene.

## Verdier for håndbevegelser [#gesture-values]

Navnene på håndbevegelsene er definert i `ABI.CCK.Scripts.CVRCommon.GestureIndex` i CCK.

| Verdi | Håndbevegelse |
| --- | --- |
| `-1` | Åpen hånd |
| `0` | Nøytral hånd |
| `0` til `1` | Analog knyttneve (hånden er helt lukket ved `1`) |
| `2` | Tommel opp |
| `3` | Pistoltegn |
| `4` | Peking med pekefingeren |
| `5` | V-tegn (fredstegn) |
| `6` | Rock and roll |

`GestureLeftIdx` og `GestureRightIdx` inneholder håndbevegelsesverdiene avrundet til nærmeste heltall (se [Animator-parametere](/avatars/animator-parameters/)). Fra Lua kan du lese de avrundede verdiene via `Player.Core` (se [PlayerAPI](/lua/api/player-api#gesture-values)).

## Håndbevegelser etter kontrollertype [#per-device-behaviour]

`CVRXRModule.Update_Gestures()` bruker ett av tre oppsett for å tolke inndata, avhengig av typen kontroller.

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

### Standardoppsett for blant annet Touch-kontrollere [#default-touch-style-controllers]

Standardoppsettet gjelder kontrollerne som ikke faller inn under Index, håndsporing, Vive eller Mixed Reality. Spillet velger håndbevegelsen ut fra om tommelen berører en knapp eller flate (`Primary2DAxisTouch`, `PrimaryTouch`, `SecondaryTouch`), om avtrekkeren er aktiv (`TriggerTouch` eller `Trigger > 0`), og om grepet er aktivt (`GripTouch` eller `Grip > 0`).

| Tommelkontakt | Avtrekker | Grep | Håndbevegelse |
| --- | --- | --- | --- |
| nei | nei | nei | `-1` åpen hånd |
| ja | ja | ja | analog knyttneve etter verdien fra grepet |
| nei | ja | `> 0.5` | `2` tommel opp |
| nei | nei | `> 0.5` | `3` pistoltegn |
| ja | nei | `> 0.5` | `4` peking med pekefingeren |
| ja | nei | nei | `5` V-tegn |
| ja | `> 0.5` | nei | `6` rock and roll |

Spillet bruker `0` for alle andre kombinasjoner. Den analoge knyttneven krever at alle tre signalene er aktive, og det er verdien langs grepaksen som avgjør hvor mye hånden lukkes, uavhengig av verdien fra avtrekkeren.

### Vive og Windows Mixed Reality [#vive-and-windows-mixed-reality]

Spillet tolker inndata fra berøringsflaten som en vinkel (`Primary2DAxis`, eller emote-overstyringen så lenge den holdes inne). Sektoren tommelen ligger i, avgjør dermed hvilken håndbevegelse spillet velger. Innenfor `VrViveGestureDeadZone` angir avtrekkerverdien hvor mye hånden lukkes til en knyttneve. Hvis du klemmer grepet forbi `0.5` uten å trykke ned berøringsflaten, skriver spillet `-1`.

| Sektor på berøringsflaten | Venstre hånd | Høyre hånd |
| --- | --- | --- |
| `(252°, 324°]` | `2` | `5` |
| `(180°, 252°]` | `3` | `6` |
| `(324°, 360°]` og `[0°, 36°]` | `4` | `4` |
| `(36°, 108°]` | `5` | `2` |
| `(108°, 180°]` | `6` | `3` |
| innenfor dødsonen, uten trykk på berøringsflaten | verdien fra avtrekkeren | verdien fra avtrekkeren |
| grep `> 0.5`, uten trykk på berøringsflaten | `-1` | `-1` |

### Index og XR-håndsporing [#index-and-xr-hand-tracking]

`Update_Gestures_Index` sammenligner den normaliserte verdien for hver av de fem fingrene med to terskler for fingerbøy. Funksjonen regner verdier under `VrIndexLowerBound` som lave og verdier på eller over `VrIndexUpperBound` som høye.

| Tommel | Pekefinger | Langfinger | Ringfinger | Lillefinger | Håndbevegelse |
| --- | --- | --- | --- | --- | --- |
| lav | lav | lav | lav | lav | `-1` åpen hånd |
| høy verdi for minst én finger | | | | | verdien fra avtrekkeren (analog knyttneve) hvis ingen av radene nedenfor passer |
| lav | høy | høy | høy | høy | `2` tommel opp |
| lav | lav | høy | høy | høy | `3` pistoltegn |
| høy | lav | høy | høy | høy | `4` peking med pekefingeren |
| høy | lav | lav | høy | høy | `5` V-tegn |
| høy | høy | lav | høy | høy | `6` |
| høy | under øvre terskel | på eller over nedre terskel | høy | under øvre terskel | `6` rock and roll |

Spillet lagrer resultatet i `GestureRaw`. Med Index-kontrollere bruker spillet denne verdien når skjelettsporing er aktivert eller spillet er satt opp til å utlede håndbevegelser fra fingersporing. Med XR-håndsporing bruker spillet `GestureRaw` når skjelettsporing er aktivert og hånden ikke betjener en knapp.

## Blokkerte avatarer [#blocked-avatars]

Når en avatar er blokkert, viser `CVRBlockedAvatarController` en håndmesh med sju blendshapes. Komponenten slår opp hvilken blendshape-indeks som tilsvarer hver verdi i `GestureLeft` og `GestureRight`, og bruker indeksen til å forme hånden.

| Håndbevegelse | Blendshape-indeks |
| --- | --- |
| `-1` åpen hånd | `0` |
| `4` peking med pekefingeren | `1` |
| `3` pistoltegn | `2` |
| `5` V-tegn | `3` |
| øvrige verdier som ikke er null, for eksempel analog knyttneve | `4` |
| `2` tommel opp | `5` |
| `6` rock and roll | `6` |

