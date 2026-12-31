---
title: "Håndgestusser"
description: "De værdier, spillet skriver til GestureLeft og GestureRight, hvordan de udløses med forskellige VR-controllere, tastatur og gamepad, og hvordan en Lookalike viser dine hænder."
tags: [avatars, animator, gestures, input]
source: "ABI_RC.Systems.InputManagement.XR.CVRXRModule (Assembly-CSharp.dll)"
sourceHash: "f4b47bdb845b"
---

Spillet skriver gestusværdien for hver hånd til henholdsvis `GestureLeft` og `GestureRight` som en float-værdi fra `-1` til `6`. Værdien `-1` står for en åben hånd, `0` for en neutral håndstilling, intervallet fra `0` til `1` for en analog værdi for en knyttet hånd, og værdierne fra `2` til `6` står i rækkefølge for tommelfinger op, fingerpistol, udstrakt pegefinger, V-tegn og rocktegn. Hvilke knapper eller fingerbøjninger der udløser hver værdi, afhænger af controllertypen. Her gennemgås de enkelte typer.

## Gestusværdier [#gesture-values]

Her er værdierne og de tilhørende gestusnavne i CCK:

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

`GestureLeftIdx` og `GestureRightIdx` indeholder de samme værdier afrundet til heltal (se [Animator-parametre](/avatars/animator-parameters/)), og Lua læser dem via `Player.Core` (se [PlayerAPI](/lua/api/player-api#gesture-values)).

## Gestusregistrering efter controllertype [#per-device-behaviour]

I VR vælger spillet en af tre metoder ud fra controllertypen for hver hånd. Valve Index-controllere og XR-håndsporing bruger fingrenes bøjning, Vive-controllere og Windows Mixed Reality-controllere bruger touchpaden, og alle øvrige controllere (f.eks. Touch-lignende controllere) bruger standardmetoden.

### Standardmetode for Touch-lignende controllere [#default-touch-style-controllers]

Standardmetoden gælder for controllere uden for kategorierne Index, håndsporing, Vive og Mixed Reality. Spillet registrerer, om tommelfingeren hviler på styrepinden eller en af de to knapper på controllerens overside, om aftrækkeren berøres eller trykkes ind, og om grebet berøres eller klemmes.

| Tommelfinger i kontakt | Aftrækker | Greb | Gestus |
| --- | --- | --- | --- |
| nej | nej | nej | `-1` åben hånd |
| ja | ja | ja | knyttet hånd, analog værdi fra grebet |
| nej | ja | `> 0.5` | `2` tommelfinger op |
| nej | nej | `> 0.5` | `3` fingerpistol |
| ja | nej | `> 0.5` | `4` udstrakt pegefinger |
| ja | nej | nej | `5` V-tegn |
| ja | `> 0.5` | nej | `6` rocktegn |

Alle andre kombinationer giver `0`. Den analoge værdi for en knyttet hånd kræver, at alle tre input er aktive, og følger grebsaksen frem for aftrækkeren.

### Vive og Windows Mixed Reality [#vive-and-windows-mixed-reality]

Spillet aflæser touchpaden (`Primary2DAxis`) som en vinkel, så gestussen afhænger af, hvilken sektor tommelfingeren befinder sig i. Inden for dødzonen midt på touchpaden (30 % af radius) bestemmer aftrækkerens værdi, hvor meget hånden knyttes. Et tryk på grebet over `0.5` uden klik på touchpaden giver `-1`.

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

Spillet sammenligner værdierne for de fem fingres bøjning (fra `0` for en strakt finger til `1` for en helt bøjet finger) med `0.5` og `0.75`:

| Fingrenes bøjning | Gestus |
| --- | --- |
| Alle fem under `0.5` | `-1` åben hånd |
| Tommelfinger under `0.5`, de øvrige fire mindst `0.75` | `2` tommelfinger op |
| Tommelfinger og pegefinger under `0.5`, de øvrige tre mindst `0.75` | `3` fingerpistol |
| Pegefinger under `0.5`, de øvrige fire mindst `0.75` | `4` udstrakt pegefinger |
| Pegefinger og langfinger under `0.5`, tommelfinger, ringfinger og lillefinger mindst `0.75` | `5` V-tegn |
| Langfinger under `0.5`, de øvrige fire mindst `0.75` | `6` |
| Pegefinger og lillefinger under `0.75`, langfinger mindst `0.5`, tommelfinger og ringfinger mindst `0.75` | `6` rocktegn |
| Enhver anden håndstilling med mindst én finger på `0.75` eller derover | aftrækkerens værdi (analog værdi for en knyttet hånd) |
| Alle øvrige håndstillinger | den forrige værdi bevares |

På Index-controllere følger gestussen tabellen, når Finger Gesture Recognition er slået til (Settings > Controls > VR Finger Tracking, slået til som standard), eller når skeletbaseret gestusinput er slået til. Sidstnævnte funktion kan slås til og fra og er som udgangspunkt slået fra med Index-controllere. Tryk på venstre controllers primære knap (når enhåndstilstand er slået fra), eller brug tildelingen `ControllerToggleGestures` i SteamVR for at skifte tilstand. Når funktionen slås til, deaktiveres individuel fingersporing også. HUD viser en meddelelse ved hvert skift, medmindre Skeletal Input Change er slået fra under Settings > User Interface > HUD Notifications. Når begge funktioner er slået fra, beholder gestussen sin seneste værdi.

Med XR-håndsporing følger gestussen tabellen, når både skeletbaseret gestusinput og Enable Hand Gestures (Settings > Experimental > OpenXR Hand Tracking, slået til som standard) er slået til. Her er skeletbaseret gestusinput slået til fra start, og du skifter tilstand ved at samle lillefingeren og tommelfingeren med højre håndflade vendt mod headsettet. Gestussen beholder også sin seneste værdi, mens håndfladen vender mod headsettet, eller mens du fortsat holder to fingerspidser sammen efter at have samlet dem i den stilling, fordi spillet fortolker disse bevægelser som knaptryk.

I SteamVR kan du også tildele `ControllerLockGestures` til en knap, som låser begge hænders gestusser, indtil du trykker igen.

### Tastatur og gamepad [#desktop-and-gamepad]

Med standardtastetildelingerne skal du holde venstre Shift nede for venstre hånd eller højre Shift for højre hånd og trykke på en taltast fra 1 til 8. Gestusværdien bliver tallet minus to. 1 giver åben hånd (`-1`), 2 neutral håndstilling (`0`), 3 en helt knyttet hånd (`1`), 4 tommelfinger op, 5 fingerpistol, 6 udstrakt pegefinger, 7 V-tegn og 8 rocktegn. Værdien bevares, indtil du vælger en ny, så Shift og 2 bringer hånden tilbage til neutral håndstilling. På en gamepad skal du holde venstre eller højre skulderknap nede og trykke i en af retningerne på retningsknappen. De otte retninger svarer til 1 til 8, med uret fra øverste retning. Det er den hurtigste måde at teste gestusanimationer uden et headset.

## Håndgestusser på skjulte avatarer [#when-a-viewer-doesnt-see-your-avatar]

Når en anden spiller ikke får vist din avatar (fordi den er blokeret, filtreret, stadig indlæses eller er skjult på grund af afstand), ser spilleren i stedet din [Lookalike](/avatars/lookalikes) eller reservefiguren. Ingen af dem læser `GestureLeft` eller `GestureRight`. Begge kopierer i stedet avatarens fingerstillinger fra IK-netværksdata, så gestusanimationer og fingersporing også påvirker deres fingre, men kun mens den anden spillers klient modtager dine fingerdata. Det kræver, at du er inden for spillerens synsfelt og tæt nok på. Når en spiller vises som en Lookalike på grund af frasortering efter afstand eller rang, anmoder den anden spillers klient kun om kropsdata, så fingrene ikke længere følger bevægelserne.
