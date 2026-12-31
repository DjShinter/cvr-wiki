---
title: "Handgester"
description: "ChilloutVR:s värden för GestureLeft och GestureRight från olika VR-handkontroller, skrivbordsläge och gamepad samt hur händer visas på en Lookalike."
tags: [avatars, animator, gestures, input]
source: "ABI_RC.Systems.InputManagement.XR.CVRXRModule (Assembly-CSharp.dll)"
sourceHash: "51173e6f70c1"
---

Spelet skriver respektive hands gestvärde till `GestureLeft` och `GestureRight` som flyttal från `-1` till `6`. Värdet `-1` motsvarar öppen hand, `0` neutralläge och intervallet `0` till `1` en hand som knyts steglöst. Värdena `2` till `6` motsvarar tummen upp, pistolgest, pekgest, segertecken och rocktecken. Vilka knappar eller fingerböjningar som ger respektive värde beror på typen av handkontroll.

## Gestvärden [#gesture-values]

Följande värden och namn används i CCK.

| Värde | Gest |
| --- | --- |
| `-1` | Öppen hand |
| `0` | Neutralläge |
| `0` till `1` | Steglöst knuten hand (`1` är helt knuten) |
| `2` | Tummen upp |
| `3` | Pistolgest |
| `4` | Pekgest |
| `5` | Segertecken (fredstecken) |
| `6` | Rocktecken |

`GestureLeftIdx` och `GestureRightIdx` innehåller samma värden avrundade till heltal (se [Animator-parametrar](/avatars/animator-parameters/)). Lua läser dem via `Player.Core` (se [PlayerAPI](/lua/api/player-api#gesture-values)).

## Gesttolkning per typ av handkontroll [#per-device-behaviour]

I VR väljer spelet en av tre metoder utifrån typen av handkontroll för respektive hand. Valve Index och XR-handspårning använder fingerböjningar, Vive och Windows Mixed Reality använder styrplattan och övriga handkontroller, till exempel Touch, använder standardmetoden.

### Standardmetod (handkontroller av Touch-typ) [#default-touch-style-controllers]

Standardmetoden gäller för handkontroller som varken hör till Index, handspårning, Vive eller Mixed Reality. Spelet läser av om tummen vilar på styrspaken eller någon av de två knapparna på handkontrollens ovansida, om avtryckaren vidrörs eller trycks in och om greppknappen vidrörs eller trycks in.

| Kontakt med tummen | Avtryckare | Grepp | Gest |
| --- | --- | --- | --- |
| nej | nej | nej | `-1` öppen hand |
| ja | ja | ja | handen knyts steglöst enligt greppvärdet |
| nej | ja | `> 0.5` | `2` tummen upp |
| nej | nej | `> 0.5` | `3` pistolgest |
| ja | nej | `> 0.5` | `4` pekgest |
| ja | nej | nej | `5` segertecken |
| ja | `> 0.5` | nej | `6` rocktecken |

Övriga kombinationer ger `0`. För att handen ska knytas steglöst måste alla tre insignaler vara aktiva. Hur mycket handen knyts följer greppaxeln, oberoende av avtryckaren.

### Vive och Windows Mixed Reality [#vive-and-windows-mixed-reality]

Styrplattans värde (`Primary2DAxis`) tolkas som en vinkel och gesten avgörs av vilken sektor tummen befinner sig i. Inom dödzonen i mitten av styrplattan (30 % av radien) styr avtryckaren steglöst hur mycket handen knyts. När greppet trycks in förbi `0.5` utan klick på styrplattan blir gestvärdet `-1`.

| Sektor på styrplattan | Vänster hand | Höger hand |
| --- | --- | --- |
| `(252°, 324°]` | `2` | `5` |
| `(180°, 252°]` | `3` | `6` |
| `(324°, 360°]` och `[0°, 36°]` | `4` | `4` |
| `(36°, 108°]` | `5` | `2` |
| `(108°, 180°]` | `6` | `3` |
| inom dödzonen, utan klick | avtryckarvärdet | avtryckarvärdet |
| greppvärde `> 0.5`, utan klick | `-1` | `-1` |

### Index och XR-handspårning [#index-and-xr-hand-tracking]

Spelet jämför de fem fingrarnas böjvärden (`0` för rakt till `1` för helt böjt finger) med `0.5` och `0.75`.

| Fingerböjningar | Gest |
| --- | --- |
| Alla fem under `0.5` | `-1` öppen hand |
| Tummen under `0.5`, övriga fyra minst `0.75` | `2` tummen upp |
| Tummen och pekfingret under `0.5`, övriga tre minst `0.75` | `3` pistolgest |
| Pekfingret under `0.5`, övriga fyra minst `0.75` | `4` pekgest |
| Pekfingret och långfingret under `0.5`, tummen, ringfingret och lillfingret minst `0.75` | `5` segertecken |
| Långfingret under `0.5`, övriga fyra minst `0.75` | `6` |
| Pekfingret och lillfingret under `0.75`, långfingret minst `0.5`, tummen och ringfingret minst `0.75` | `6` rocktecken |
| Övriga handformer med minst ett finger på `0.75` eller mer | avtryckarvärdet (steglöst knuten hand) |
| Alla övriga fall | föregående värde behålls |

Med Index följer gesten tabellen när Finger Gesture Recognition (Settings > Controls > VR Finger Tracking, aktiverat som standard) eller gestinmatning via skelettspårning är aktiverad. Gestinmatning via skelettspårning är avstängd från början med Index. Växla läge med den vänstra handkontrollens primära knapp (när enhandsläget är avstängt) eller knappbindningen `ControllerToggleGestures` i SteamVR. Vid aktivering stängs även individuell fingerspårning av. HUD visar en avisering vid varje växling om inte Skeletal Input Change under Settings > User Interface > HUD Notifications har stängts av. När båda gestlägena är avstängda behålls det senaste gestvärdet.

Med XR-handspårning följer gesten tabellen när både gestinmatning via skelettspårning och Enable Hand Gestures (Settings > Experimental > OpenXR Hand Tracking, aktiverat som standard) är aktiverade. Här är gestinmatning via skelettspårning aktiv från början och växlas genom att nypa med lillfingret när höger handflata är vänd mot headsetet. Gestvärdet behålls också när handflatan för respektive hand är vänd mot headsetet eller när en nypgest som påbörjades i det läget fortfarande hålls kvar, eftersom spelet tolkar dessa nypgester som knapptryckningar.

I SteamVR kan även `ControllerLockGestures` bindas till en knapp. Den låser båda händernas gester tills knappen trycks in igen.

### Skrivbordsläge och gamepad [#desktop-and-gamepad]

Med standardbindningarna hålls Left Shift ned för vänster hand eller Right Shift för höger hand samtidigt som en siffertangent från 1 till 8 trycks in. Gestvärdet blir tangentens siffra minus två. 1 motsvarar öppen hand (`-1`), 2 neutralläge (`0`), 3 helt knuten hand (`1`), 4 tummen upp, 5 pistolgest, 6 pekgest, 7 segertecken och 8 rocktecken. Gesten behålls tills en annan väljs. Shift och 2 återställer alltså handen till neutralläget. Med gamepad hålls vänster eller höger axelknapp ned samtidigt som styrkorset trycks åt något håll. De åtta riktningarna motsvarar 1 till 8, räknat medurs från uppåt. Det är det snabbaste sättet att testa gestanimationer utan headset.

## Handgester när avataren inte visas [#when-a-viewer-doesnt-see-your-avatar]

När en annan spelare inte ser avataren (den är blockerad, filtrerad, håller på att läsas in eller döljs på grund av avstånd) visas en [Lookalike](/avatars/lookalikes) eller reservfiguren i dess ställe. Ingen av dem läser `GestureLeft` eller `GestureRight`. Båda kopierar i stället avatarens fingerställning från IK-data som överförs över nätverket. Gestanimationer och fingerspårning syns därför på dem så länge den andra spelarens klient tar emot fingerdata. Det kräver att avataren är i spelarens synfält och tillräckligt nära. När en spelare döljs på grund av avstånd eller rang och visas som Lookalike begär den andra klienten bara kroppsdata, så fingrarna slutar följa avatarens rörelser.
