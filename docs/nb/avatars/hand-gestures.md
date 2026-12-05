---
title: "Håndbevegelser"
description: "Hvilke verdier spillet skriver til GestureLeft og GestureRight, hvordan de ulike VR-kontrollerne gir disse verdiene, og hvordan spillet bruker dem på blokkerte avatarer."
tags: [avatars, animator, gestures, input]
source: "ABI_RC.Systems.InputManagement.XR.CVRXRModule (Assembly-CSharp.dll)"
sourceHash: "da6f53ec3c80"
---

Spillet skriver bevegelsen for hver hånd som et flyttall fra `-1` til `6` i `GestureLeft` og `GestureRight`. `-1` er åpen hånd, `0` er nøytral, og fra `0` til `1` lukkes hånden gradvis til en knyttneve. `2` til `6` står for tommel opp, pistoltegn, pekefinger, V-tegn og rock and roll. Kontrollertypen avgjør hvilke knapper eller fingerbevegelser som gir hver verdi.

## Verdier for håndbevegelser

CCK navngir verdiene i `ABI.CCK.Scripts.CVRCommon.GestureIndex`.

| Verdi | Håndbevegelse |
| --- | --- |
| `-1` | Åpen hånd |
| `0` | Nøytral |
| `0` til `1` | Analog knyttneve (`1` er helt lukket hånd) |
| `2` | Tommel opp |
| `3` | Pistoltegn |
| `4` | Pekefinger |
| `5` | V-tegn (fredstegn) |
| `6` | Rock and roll |

`GestureLeftIdx` og `GestureRightIdx` inneholder de samme verdiene avrundet til heltall (se [Animator-parametere](/avatars/animator-parameters/)). I Lua kan du lese dem via `Player.Core` (se [PlayerAPI](/lua/api/player-api#gesture-values)).

## Slik virker de ulike kontrollertypene

`CVRXRModule.Update_Gestures()` velger én av tre måter å tolke inndata på, avhengig av kontrollertypen.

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

### Standard (kontrollere av Touch-typen)

Spillet bruker standardoppsettet for andre kontrollere enn Index, håndsporing, Vive og Mixed Reality. Det sjekker om tommelen berører en av knappene eller flatene (`Primary2DAxisTouch`, `PrimaryTouch`, `SecondaryTouch`), om avtrekkeren er aktiv (`TriggerTouch` eller `Trigger > 0`), og om grepet er aktivt (`GripTouch` eller `Grip > 0`).

| Tommel berører | Avtrekker | Grep | Håndbevegelse |
| --- | --- | --- | --- |
| nei | nei | nei | `-1` åpen hånd |
| ja | ja | ja | analog knyttneve, følger grepverdien |
| nei | ja | `> 0.5` | `2` tommel opp |
| nei | nei | `> 0.5` | `3` pistoltegn |
| ja | nei | `> 0.5` | `4` pekefinger |
| ja | nei | nei | `5` V-tegn |
| ja | `> 0.5` | nei | `6` rock and roll |

Alle andre kombinasjoner gir `0`. Den analoge knyttneven krever at alle tre inndata er aktive. Det er grepaksen som avgjør hvor mye hånden lukkes.

### Vive og Windows Mixed Reality

Spillet leser av vinkelen på berøringsflaten (`Primary2DAxis`, eller overstyringen for emote så lenge du holder den inne). Håndbevegelsen avhenger av hvilken sektor tommelen er i. Innenfor `VrViveGestureDeadZone` følger den analoge knyttneven verdien fra avtrekkeren. Hvis du klemmer grepet forbi `0.5` uten å klikke på berøringsflaten, får du `-1`.

| Sektor på berøringsflaten | Venstre hånd | Høyre hånd |
| --- | --- | --- |
| `(252°, 324°]` | `2` | `5` |
| `(180°, 252°]` | `3` | `6` |
| `(324°, 360°]` og `[0°, 36°]` | `4` | `4` |
| `(36°, 108°]` | `5` | `2` |
| `(108°, 180°]` | `6` | `3` |
| innenfor dødsonen, uten klikk | avtrekkerverdi | avtrekkerverdi |
| grep `> 0.5`, uten klikk | `-1` | `-1` |

### Index og XR-håndsporing

`Update_Gestures_Index` sammenligner de fem normaliserte verdiene for fingerbøy med to terskler. En verdi under `VrIndexLowerBound` regnes som lav, og en verdi som er lik eller høyere enn `VrIndexUpperBound` regnes som høy.

| Tommel | Pekefinger | Langfinger | Ringfinger | Lillefinger | Håndbevegelse |
| --- | --- | --- | --- | --- | --- |
| lav | lav | lav | lav | lav | `-1` åpen hånd |
| minst én finger høy | | | | | avtrekkerverdi (analog knyttneve), hvis ingen av radene under passer |
| lav | høy | høy | høy | høy | `2` tommel opp |
| lav | lav | høy | høy | høy | `3` pistoltegn |
| høy | lav | høy | høy | høy | `4` pekefinger |
| høy | lav | lav | høy | høy | `5` V-tegn |
| høy | høy | lav | høy | høy | `6` |
| høy | under øvre terskel | minst nedre terskel | høy | under øvre terskel | `6` rock and roll |

Resultatet lagres i `GestureRaw`. Med Index-kontrollere følger håndbevegelsen denne verdien når skjelettsporing er slått på eller du har aktivert håndbevegelser basert på fingersporing. Med XR-håndsporing følger håndbevegelsen `GestureRaw` når skjelettsporing er slått på og hånden ikke betjener en knapp.

## Blokkerte avatarer

Når en avatar er blokkert, viser `CVRBlockedAvatarController` en håndmodell med sju blendshapes og styrer den med `GestureLeft` og `GestureRight`. Spillet slår opp blendshape-indeksen som hører til hver verdi.

| Håndbevegelse | Blendshape-indeks |
| --- | --- |
| `-1` åpen hånd | `0` |
| `4` pekefinger | `1` |
| `3` pistoltegn | `2` |
| `5` V-tegn | `3` |
| alle andre verdier unntatt null (for eksempel analog knyttneve) | `4` |
| `2` tommel opp | `5` |
| `6` rock and roll | `6` |

