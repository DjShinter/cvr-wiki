---
title: "Håndgestusser"
description: "Gestusværdierne for GestureLeft og GestureRight, de knapper og fingerbevægelser, der udløser dem på forskellige VR-controllere, og deres betydning for blokerede avatarer."
tags: [avatars, animator, gestures, input]
source: "ABI_RC.Systems.InputManagement.XR.CVRXRModule (Assembly-CSharp.dll)"
sourceHash: "da6f53ec3c80"
---

Spillet skriver hver hånds gestusværdi til henholdsvis `GestureLeft` og `GestureRight` som en float-værdi fra `-1` til `6`. Værdien `-1` står for en åben hånd, `0` for en neutral håndstilling og intervallet fra `0` til `1` for, hvor meget hånden knyttes. Værdierne fra `2` til `6` står i rækkefølge for tommelfinger op, fingerpistol, udstrakt pegefinger, V-tegn og rocktegn. Hvilke tryk eller fingerbevægelser der giver de enkelte værdier, afhænger af controllertypen.

## Gestusværdier [#gesture-values]

CCK definerer navnene på håndgestusserne i `ABI.CCK.Scripts.CVRCommon.GestureIndex`.

| Værdi | Gestus |
| --- | --- |
| `-1` | Åben hånd |
| `0` | Neutral håndstilling |
| `0` til `1` | Knyttet hånd, analog værdi (`1` er en helt knyttet hånd) |
| `2` | Tommelfinger op |
| `3` | Fingerpistol |
| `4` | Udstrakt pegefinger |
| `5` | V-tegn (fredstegn) |
| `6` | Rocktegn |

Spillet gemmer de to gestusværdier afrundet til heltal i henholdsvis `GestureLeftIdx` og `GestureRightIdx` (se [Animator-parametre](/avatars/animator-parameters/)), så Lua kan læse dem via `Player.Core` (se [PlayerAPI](/lua/api/player-api#gesture-values)).

## Gestusregistrering efter controllertype [#per-device-behaviour]

Alt efter controllertypen vælger `CVRXRModule.Update_Gestures()` en af tre metoder til at beregne gestusværdien.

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

### Standardmetode for Touch-lignende controllere [#default-touch-style-controllers]

Standardmetoden gælder for controllere uden for kategorierne Index, håndsporing, Vive og Mixed Reality. Spillet registrerer, om tommelfingeren rører en af controllerens berøringsfølsomme flader (`Primary2DAxisTouch`, `PrimaryTouch`, `SecondaryTouch`), om aftrækkeren er aktiv (`TriggerTouch` eller `Trigger > 0`), og om grebet er aktivt (`GripTouch` eller `Grip > 0`).

| Tommelfinger i kontakt | Aftrækker | Greb | Gestus |
| --- | --- | --- | --- |
| nej | nej | nej | `-1` åben hånd |
| ja | ja | ja | knyttet hånd, analog værdi fra grebet |
| nej | ja | `> 0.5` | `2` tommelfinger op |
| nej | nej | `> 0.5` | `3` fingerpistol |
| ja | nej | `> 0.5` | `4` udstrakt pegefinger |
| ja | nej | nej | `5` V-tegn |
| ja | `> 0.5` | nej | `6` rocktegn |

Ved alle andre kombinationer bliver værdien `0`. Den analoge værdi for en knyttet hånd kræver, at alle tre input er aktive, og det er grebets akse, der afgør, hvor meget hånden knyttes.

### Vive og Windows Mixed Reality [#vive-and-windows-mixed-reality]

Spillet aflæser `Primary2DAxis` som en vinkel, så gestusværdien afhænger af, hvilken sektor på touchpaden tommelfingeren befinder sig i. Når spilleren holder en emote-knap nede, bruger spillet i stedet den værdi, som knappens input angiver. Inden for `VrViveGestureDeadZone` bestemmer aftrækkerens værdi, hvor meget hånden knyttes, mens et tryk på grebet over `0.5` uden klik på touchpaden giver `-1`.

| Sektor på touchpaden | Venstre hånd | Højre hånd |
| --- | --- | --- |
| `(252°, 324°]` | `2` | `5` |
| `(180°, 252°]` | `3` | `6` |
| `(324°, 360°]` og `[0°, 36°]` | `4` | `4` |
| `(36°, 108°]` | `5` | `2` |
| `(108°, 180°]` | `6` | `3` |
| inden for dødzonen, uden klik | aftrækkerens værdi | aftrækkerens værdi |
| greb `> 0.5`, uden klik | `-1` | `-1` |

### Index og XR-håndsporing [#index-and-xr-hand-tracking]

`Update_Gestures_Index` sammenligner de fem normaliserede værdier for fingrenes bøjning med to tærskler. En værdi regnes som lav under `VrIndexLowerBound` og som høj fra og med `VrIndexUpperBound`.

| Tommelfinger | Pegefinger | Langfinger | Ringfinger | Lillefinger | Gestus |
| --- | --- | --- | --- | --- | --- |
| lav | lav | lav | lav | lav | `-1` åben hånd |
| mindst én høj værdi | | | | | aftrækkerens værdi for en knyttet hånd, medmindre en af de følgende rækker passer |
| lav | høj | høj | høj | høj | `2` tommelfinger op |
| lav | lav | høj | høj | høj | `3` fingerpistol |
| høj | lav | høj | høj | høj | `4` udstrakt pegefinger |
| høj | lav | lav | høj | høj | `5` V-tegn |
| høj | høj | lav | høj | høj | `6` |
| høj | under øvre tærskel | mindst nedre tærskel | høj | under øvre tærskel | `6` rocktegn |

Spillet gemmer resultatet som `GestureRaw`. Med en Index-controller følger gestussen den gemte værdi, hvis skeletsporing er slået til, eller hvis spillet er sat til at udlede gestusser af fingersporingen. Ved XR-håndsporing følger gestussen `GestureRaw`, hvis skeletsporing er slået til, og hånden ikke betjener en knap.

## Blokerede avatarer [#blocked-avatars]

For en blokeret avatar viser `CVRBlockedAvatarController` et mesh til hånden med syv blendshapes. Komponenten omsætter værdierne fra `GestureLeft` og `GestureRight` til blendshape-indeks, som den bruger til at styre meshet.

| Gestus | Blendshape-indeks |
| --- | --- |
| `-1` åben hånd | `0` |
| `4` udstrakt pegefinger | `1` |
| `3` fingerpistol | `2` |
| `5` V-tegn | `3` |
| enhver anden værdi end nul (f.eks. den analoge værdi for en knyttet hånd) | `4` |
| `2` tommelfinger op | `5` |
| `6` rocktegn | `6` |
