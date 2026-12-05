---
title: "Håndgestusser"
description: "De værdier, spillet skriver til GestureLeft og GestureRight, hvordan hver type VR-controller danner dem, og hvordan blokerede avatarer bruger dem."
tags: [avatars, animator, gestures, input]
source: "ABI_RC.Systems.InputManagement.XR.CVRXRModule (Assembly-CSharp.dll)"
sourceHash: "da6f53ec3c80"
---

Spillet skriver hver hånds gestus til `GestureLeft` og `GestureRight` som en float-værdi fra `-1` til `6`. `-1` er en åben hånd, `0` er neutral, og værdier fra `0` til `1` angiver, hvor meget hånden er knyttet. Værdierne fra `2` til `6` står for tommelfinger op, fingerpistol, pegefinger, V-tegn og rocktegn. Hvilke knapper du skal trykke på, eller hvordan du skal bøje fingrene, afhænger af din controllertype.

## Gestusværdier

I CCK finder du navnene i `ABI.CCK.Scripts.CVRCommon.GestureIndex`.

| Værdi | Gestus |
| --- | --- |
| `-1` | Åben hånd |
| `0` | Neutral |
| `0` til `1` | Analog knytnæve (`1` er en helt knyttet hånd) |
| `2` | Tommelfinger op |
| `3` | Fingerpistol |
| `4` | Peg med pegefingeren |
| `5` | V-tegn (fredstegn) |
| `6` | Rocktegn |

`GestureLeftIdx` og `GestureRightIdx` indeholder samme værdi afrundet til et heltal (se [Animator-parametre](/avatars/animator-parameters/)). I Lua kan du læse værdierne via `Player.Core` (se [PlayerAPI](/lua/api/player-api#gesture-values)).

## Sådan virker de enkelte controllertyper

`CVRXRModule.Update_Gestures()` vælger en af tre metoder alt efter controllertypen:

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

### Standard (controllere af Touch-typen)

Spillet bruger standardmetoden til controllere, der hverken er af typen Index, Vive eller Mixed Reality, og som ikke bruger håndsporing. Den ser efter, om tommelfingeren rører en af de registrerede flader (`Primary2DAxisTouch`, `PrimaryTouch`, `SecondaryTouch`), om aftrækkeren er aktiv (`TriggerTouch` eller `Trigger > 0`), og om grebet er aktivt (`GripTouch` eller `Grip > 0`).

| Berøring med tommelfingeren | Aftrækker | Greb | Gestus |
| --- | --- | --- | --- |
| nej | nej | nej | `-1` åben hånd |
| ja | ja | ja | analog knytnæve ud fra grebets værdi |
| nej | ja | `> 0.5` | `2` tommelfinger op |
| nej | nej | `> 0.5` | `3` fingerpistol |
| ja | nej | `> 0.5` | `4` peg med pegefingeren |
| ja | nej | nej | `5` V-tegn |
| ja | `> 0.5` | nej | `6` rocktegn |

Alle andre kombinationer giver `0`. Den analoge knytnæve kræver, at alle tre input er aktive. Det er grebets akse, der afgør, hvor meget hånden knytter sig.

### Vive og Windows Mixed Reality

Spillet aflæser touchpadens input som en vinkel (`Primary2DAxis` eller værdien fra en aktiv emote-override, mens du holder den nede). Din gestus afhænger af, hvilket felt tommelfingeren ligger i. Inden for `VrViveGestureDeadZone` følger den analoge knytnæve aftrækkerens værdi. Klemmer du grebet forbi `0.5` uden at klikke på touchpaden, får du `-1`.

| Felt på touchpaden | Venstre hånd | Højre hånd |
| --- | --- | --- |
| `(252°, 324°]` | `2` | `5` |
| `(180°, 252°]` | `3` | `6` |
| `(324°, 360°]` og `[0°, 36°]` | `4` | `4` |
| `(36°, 108°]` | `5` | `2` |
| `(108°, 180°]` | `6` | `3` |
| inden for dødzonen, uden klik | aftrækkerens værdi | aftrækkerens værdi |
| greb `> 0.5`, uden klik | `-1` | `-1` |

### Index og XR-håndsporing

`Update_Gestures_Index` sammenligner de fem normaliserede værdier for fingrenes bøjning med to tærskler. En finger under `VrIndexLowerBound` tæller som lav. En finger på eller over `VrIndexUpperBound` tæller som høj.

| Tommelfinger | Pegefinger | Langfinger | Ringfinger | Lillefinger | Gestus |
| --- | --- | --- | --- | --- | --- |
| lav | lav | lav | lav | lav | `-1` åben hånd |
| mindst én finger høj | | | | | aftrækkerens værdi (analog knytnæve), medmindre en af rækkerne nedenfor passer |
| lav | høj | høj | høj | høj | `2` tommelfinger op |
| lav | lav | høj | høj | høj | `3` fingerpistol |
| høj | lav | høj | høj | høj | `4` peg med pegefingeren |
| høj | lav | lav | høj | høj | `5` V-tegn |
| høj | høj | lav | høj | høj | `6` |
| høj | under øvre tærskel | mindst nedre tærskel | høj | under øvre tærskel | `6` rocktegn |

Spillet gemmer resultatet som `GestureRaw`. På Index-controllere følger gestussen den værdi, når skeletsporing er slået til, eller når spillet er sat til at udlede gestussen af fingersporingen. Med XR-håndsporing følger gestussen `GestureRaw`, når skeletsporing er slået til, og hånden ikke betjener en knap.

## Blokerede avatarer

Når en avatar er blokeret, viser `CVRBlockedAvatarController` et håndmesh med syv blendshapes og styrer det med `GestureLeft` og `GestureRight`. Hver gestusværdi omsættes til et blendshape-indeks.

| Gestus | Blendshape-indeks |
| --- | --- |
| `-1` åben hånd | `0` |
| `4` peg med pegefingeren | `1` |
| `3` fingerpistol | `2` |
| `5` V-tegn | `3` |
| alle andre værdier end nul (f.eks. den analoge knytnæve) | `4` |
| `2` tommelfinger op | `5` |
| `6` rocktegn | `6` |
