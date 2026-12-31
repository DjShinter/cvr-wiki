---
title: "Håndbevegelser"
description: "ChilloutVR-verdiene i GestureLeft og GestureRight fra ulike VR-kontrollere, skrivebordsmodus og spillkontrollere, og håndvisning på Lookalikes."
tags: [avatars, animator, gestures, input]
source: "ABI_RC.Systems.InputManagement.XR.CVRXRModule (Assembly-CSharp.dll)"
sourceHash: "51173e6f70c1"
---

Spillet skriver håndbevegelsen for hver hånd til henholdsvis `GestureLeft` og `GestureRight` som et flyttall fra `-1` til `6`. Verdien `-1` betyr åpen hånd, `0` betyr nøytral hånd, og verdiene fra `0` til `1` angir en analog knyttneve. Fra `2` til `6` følger tommel opp, pistoltegn, peking med pekefingeren, V-tegn og rock and roll. Hvilke knapper eller grader av fingerbøy som gir de ulike verdiene, avhenger av kontrollertypen.

## Verdier for håndbevegelser [#gesture-values]

Her er verdiene og navnene CCK bruker for dem:

| Verdi | Håndbevegelse |
| --- | --- |
| `-1` | Åpen hånd |
| `0` | Nøytral hånd |
| `0` til `1` | Analog knyttneve (`1` er helt lukket hånd) |
| `2` | Tommel opp |
| `3` | Pistoltegn |
| `4` | Peking med pekefingeren |
| `5` | V-tegn (fredstegn) |
| `6` | Rock and roll |

`GestureLeftIdx` og `GestureRightIdx` inneholder de samme verdiene avrundet til heltall (se [Animator-parametere](/avatars/animator-parameters/)). Lua leser dem via `Player.Core` (se [PlayerAPI](/lua/api/player-api#gesture-values)).

## Håndbevegelser etter kontrollertype [#per-device-behaviour]

I VR velger spillet ett av tre oppsett ut fra kontrollertypen for hver hånd. Valve Index-kontrollere og XR-håndsporing bruker fingerbøy, Vive- og Windows Mixed Reality-kontrollere bruker berøringsflaten, og alle andre kontrollere (for eksempel Touch-lignende kontrollere) bruker standardoppsettet.

### Standardoppsett (Touch-lignende kontrollere) [#default-touch-style-controllers]

Standardoppsettet gjelder kontrollere utenom Index, håndsporing, Vive og Mixed Reality. Spillet registrerer om tommelen hviler på styrespaken eller en av de to knappene på oversiden, om avtrekkeren berøres eller trykkes inn, og om grepet berøres eller klemmes sammen.

| Tommelkontakt | Avtrekker | Grep | Håndbevegelse |
| --- | --- | --- | --- |
| nei | nei | nei | `-1` åpen hånd |
| ja | ja | ja | analog knyttneve, etter grepverdien |
| nei | ja | `> 0.5` | `2` tommel opp |
| nei | nei | `> 0.5` | `3` pistoltegn |
| ja | nei | `> 0.5` | `4` peking med pekefingeren |
| ja | nei | nei | `5` V-tegn |
| ja | `> 0.5` | nei | `6` rock and roll |

Alle andre kombinasjoner gir `0`. En analog knyttneve krever at alle tre inndatasignalene er aktive, og følger grepaksen fremfor avtrekkeren.

### Vive og Windows Mixed Reality [#vive-and-windows-mixed-reality]

Spillet leser berøringsflaten (`Primary2DAxis`) som en vinkel, slik at sektoren tommelen befinner seg i, avgjør håndbevegelsen. Innenfor dødsonen midt på berøringsflaten (30 % av radiusen) følger den analoge knyttneven verdien fra avtrekkeren. Hvis du klemmer grepet forbi `0.5` uten å trykke ned berøringsflaten, blir verdien `-1`.

| Sektor på berøringsflaten | Venstre hånd | Høyre hånd |
| --- | --- | --- |
| `(252°, 324°]` | `2` | `5` |
| `(180°, 252°]` | `3` | `6` |
| `(324°, 360°]` og `[0°, 36°]` | `4` | `4` |
| `(36°, 108°]` | `5` | `2` |
| `(108°, 180°]` | `6` | `3` |
| innenfor dødsonen, uten trykk | avtrekkerverdi | avtrekkerverdi |
| grep `> 0.5`, uten trykk | `-1` | `-1` |

### Index og XR-håndsporing [#index-and-xr-hand-tracking]

Spillet sammenligner graden av fingerbøy for hver av de fem fingrene (`0` for rett finger til `1` for helt bøyd finger) med tersklene `0.5` og `0.75`:

| Fingerbøy | Håndbevegelse |
| --- | --- |
| Alle fem under `0.5` | `-1` åpen hånd |
| Tommel under `0.5`, de fire andre på `0.75` eller mer | `2` tommel opp |
| Tommel og pekefinger under `0.5`, de tre andre på `0.75` eller mer | `3` pistoltegn |
| Pekefinger under `0.5`, de fire andre på `0.75` eller mer | `4` peking med pekefingeren |
| Pekefinger og langfinger under `0.5`, tommel, ringfinger og lillefinger på `0.75` eller mer | `5` V-tegn |
| Langfinger under `0.5`, de fire andre på `0.75` eller mer | `6` |
| Pekefinger og lillefinger under `0.75`, langfinger på `0.5` eller mer, tommel og ringfinger på `0.75` eller mer | `6` rock and roll |
| Alle andre positurer med minst én finger på `0.75` eller mer | avtrekkerverdi (analog knyttneve) |
| Alle andre tilfeller | forrige verdi beholdes |

Med Index-kontrollere følger håndbevegelsen tabellen så lenge Finger Gesture Recognition er på (Settings > Controls > VR Finger Tracking, på som standard) eller skjelettbasert håndbevegelsesregistrering er på. Sistnevnte er en funksjon som i utgangspunktet er av med Index-kontrollere. Trykk på primærknappen på venstre kontroller (når enhåndsmodus er av), eller bruk tilordningen `ControllerToggleGestures` i SteamVR for å veksle. Når du slår på funksjonen, slår spillet samtidig av individuell fingersporing. HUD viser et varsel hver gang, med mindre du har slått av Skeletal Input Change under Settings > User Interface > HUD Notifications. Når begge funksjonene er av, beholder håndbevegelsen den siste verdien.

Med XR-håndsporing følger håndbevegelsen tabellen når både skjelettbasert håndbevegelsesregistrering og Enable Hand Gestures (Settings > Experimental > OpenXR Hand Tracking, på som standard) er på. Her er skjelettbasert håndbevegelsesregistrering på i utgangspunktet. Veksle ved å føre lillefingeren mot tommelen med høyre håndflate vendt mot hodesettet. Håndbevegelsen beholder også den siste verdien mens håndflaten vender mot hodesettet, eller mens du fortsatt holder et klypegrep du startet i denne posituren, fordi spillet tolker slike klypegrep som knappetrykk.

I SteamVR kan du også tilordne `ControllerLockGestures`, som låser håndbevegelsene for begge hender til du trykker på nytt.

### Skrivebordsmodus og spillkontroller [#desktop-and-gamepad]

Med standard tasteoppsett holder du venstre Shift for venstre hånd eller høyre Shift for høyre hånd og trykker på en talltast fra 1 til 8. Verdien blir tallet på tasten minus to. 1 gir åpen hånd (`-1`), 2 nøytral hånd (`0`), 3 helt lukket knyttneve (`1`), 4 tommel opp, 5 pistoltegn, 6 peking med pekefingeren, 7 V-tegn og 8 rock and roll. Verdien beholdes til du velger en ny, så Shift og 2 setter hånden tilbake til nøytral. På en spillkontroller holder du venstre eller høyre skulderknapp inne og trykker i en retning på retningskorset. De åtte retningene, med klokken fra opp, tilsvarer 1 til 8. Dette er den raskeste måten å teste håndbevegelsesanimasjoner på uten hodesett.

## Håndbevegelser når avataren er skjult for andre [#when-a-viewer-doesnt-see-your-avatar]

Når en annen spiller ikke ser avataren din (den er blokkert, filtrert, under innlasting eller skjult på grunn av avstand), ser spilleren din [Lookalike](/avatars/lookalikes) eller reservefiguren i stedet. Ingen av dem leser `GestureLeft` eller `GestureRight`. Begge kopierer i stedet avatarens fingerpositur fra nettverkssynkronisert IK, slik at resultatet av håndbevegelsesanimasjonene eller fingersporingen vises så lenge den andre spillerens klient mottar fingerdataene dine. Det krever at du er i synsfeltet og nær nok. Når en spiller er skjult på grunn av avstand eller rang og vises som en Lookalike, ber klienten som viser spilleren, bare om kroppsdata. Fingrene slutter da å følge avatarens fingerpositur.
