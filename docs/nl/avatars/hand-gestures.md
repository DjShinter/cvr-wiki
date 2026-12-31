---
title: "Handgebaren"
description: "GestureLeft en GestureRight in ChilloutVR: waarden per VR-controller, invoer in desktopmodus en via gamepad, en de handweergave bij een Lookalike."
tags: [avatars, animator, gestures, input]
source: "ABI_RC.Systems.InputManagement.XR.CVRXRModule (Assembly-CSharp.dll)"
sourceHash: "51173e6f70c1"
---

Het spel stelt via `GestureLeft` en `GestureRight` voor elke hand een floatwaarde van `-1` tot en met `6` in. Bij `-1` is de hand open, bij `0` staat de hand neutraal en van `0` tot en met `1` sluit de hand geleidelijk tot een vuist. De waarden `2` tot en met `6` staan achtereenvolgens voor duim omhoog, pistoolgebaar, wijzen, vredesteken en rockgebaar. Welke knoppen of vingerbewegingen een waarde opleveren, verschilt per type controller.

## Gebaarwaarden [#gesture-values]

De CCK gebruikt de volgende waarden en namen voor handgebaren:

| Waarde | Handgebaar |
| --- | --- |
| `-1` | Hand open |
| `0` | Neutral |
| `0` tot en met `1` | Fist, analoog (`1` staat voor een gesloten vuist) |
| `2` | Thumbs up |
| `3` | Hand gun |
| `4` | Finger point |
| `5` | Victory (vredesteken) |
| `6` | Rock and roll |

`GestureLeftIdx` en `GestureRightIdx` bevatten dezelfde waarde, afgerond op een geheel getal (zie [Animator-parameters](/avatars/animator-parameters/)). In Lua zijn deze waarden beschikbaar via `Player.Core` (zie [PlayerAPI](/lua/api/player-api#gesture-values)).

## Gebaarherkenning per type controller [#per-device-behaviour]

In VR kiest het spel voor elke hand een van drie invoerschema's op basis van het type controller. Valve Index-controllers en XR-handtracking gebruiken de buiging van de vingers, Vive-wands en Windows Mixed Reality-controllers gebruiken het trackpad en alle overige controllers, zoals Touch-controllers, volgen het standaardschema.

### Standaardschema voor onder meer Touch-controllers [#default-touch-style-controllers]

Voor controllers die niet onder Index, handtracking, Vive of Mixed Reality vallen, geldt het standaardschema. Het spel controleert of de duim op de thumbstick of een van de twee actieknoppen rust, of de trekker wordt aangeraakt of ingedrukt en of de greepknop wordt aangeraakt of ingedrukt.

| Duimcontact | Trekker | Greepknop | Handgebaar |
| --- | --- | --- | --- |
| nee | nee | nee | `-1` open hand |
| ja | ja | ja | analoge vuist volgens de waarde van de greepknop |
| nee | ja | `> 0.5` | `2` duim omhoog |
| nee | nee | `> 0.5` | `3` pistoolgebaar |
| ja | nee | `> 0.5` | `4` wijzen |
| ja | nee | nee | `5` vredesteken |
| ja | `> 0.5` | nee | `6` rockgebaar |

Alle andere combinaties leveren `0` op. Voor een analoge vuist moeten alle drie de invoerbronnen actief zijn. De waarde volgt de as van de greepknop en is onafhankelijk van de stand van de trekker.

### Vive en Windows Mixed Reality [#vive-and-windows-mixed-reality]

Het spel leest de trackpadinvoer (`Primary2DAxis`) als een hoek. De sector waarin de duim zich bevindt, bepaalt het gebaar. Binnen de dode zone in het midden van het trackpad (30% van de straal) volgt de analoge vuist de waarde van de trekker. Bij een greepknopwaarde boven `0.5` zonder klik op het trackpad is de gebaarwaarde `-1`.

| Trackpadsector | Linkerhand | Rechterhand |
| --- | --- | --- |
| `(252°, 324°]` | `2` | `5` |
| `(180°, 252°]` | `3` | `6` |
| `(324°, 360°]` en `[0°, 36°]` | `4` | `4` |
| `(36°, 108°]` | `5` | `2` |
| `(108°, 180°]` | `6` | `3` |
| binnen de dode zone, zonder klik | waarde van de trekker | waarde van de trekker |
| greepknop `> 0.5`, zonder klik | `-1` | `-1` |

### Index en XR-handtracking [#index-and-xr-hand-tracking]

Het spel vergelijkt de buigwaarden van alle vijf de vingers (van `0` voor gestrekt tot `1` voor volledig gebogen) met de drempels `0.5` en `0.75`.

| Buiging van de vingers | Handgebaar |
| --- | --- |
| Alle vijf onder `0.5` | `-1` open hand |
| Duim onder `0.5`, overige vier op `0.75` of hoger | `2` duim omhoog |
| Duim en wijsvinger onder `0.5`, overige drie op `0.75` of hoger | `3` pistoolgebaar |
| Wijsvinger onder `0.5`, overige vier op `0.75` of hoger | `4` wijzen |
| Wijs- en middelvinger onder `0.5`, duim, ringvinger en pink op `0.75` of hoger | `5` vredesteken |
| Middelvinger onder `0.5`, overige vier op `0.75` of hoger | `6` |
| Wijsvinger en pink onder `0.75`, middelvinger op `0.5` of hoger, duim en ringvinger op `0.75` of hoger | `6` rockgebaar |
| Elke andere handhouding met minstens één vinger op `0.75` of hoger | waarde van de trekker (analoge vuist) |
| Alle overige handhoudingen | de vorige waarde blijft behouden |

Op Index-controllers volgt het gebaar deze tabel zolang Finger Gesture Recognition (Settings > Controls > VR Finger Tracking, standaard ingeschakeld) of skeletinvoer voor gebaren aanstaat. Die tweede functie staat bij Index-controllers aanvankelijk uit. Druk op de primaire knop van de linkercontroller (als de eenhandige modus uitstaat) of gebruik de binding `ControllerToggleGestures` in SteamVR om de functie om te schakelen. Bij het inschakelen gaat individuele vingertracking uit. De HUD toont bij elke omschakeling een melding, tenzij Skeletal Input Change onder Settings > User Interface > HUD Notifications uitstaat. Als beide functies uitstaan, behoudt het gebaar zijn laatste waarde.

Bij XR-handtracking volgt het gebaar de tabel zolang zowel skeletinvoer voor gebaren als Enable Hand Gestures (Settings > Experimental > OpenXR Hand Tracking, standaard ingeschakeld) aanstaan. Skeletinvoer voor gebaren staat hier aanvankelijk aan. Raak met de rechterduim de rechterpink aan terwijl de handpalm naar de headset wijst om de functie om te schakelen. Het gebaar behoudt ook zijn laatste waarde zolang de handpalm naar de headset wijst of zolang een in die houding begonnen vingerknijpgebaar wordt aangehouden. Het spel interpreteert zulke knijpgebaren als knopinvoer.

In SteamVR is ook de binding `ControllerLockGestures` beschikbaar. Die zet de gebaarwaarden van beide handen vast tot de volgende keer dat de knop wordt ingedrukt.

### Desktopmodus en gamepad [#desktop-and-gamepad]

Houd met de standaardtoetstoewijzingen Left Shift voor de linkerhand of Right Shift voor de rechterhand ingedrukt en druk op een cijfertoets van 1 tot en met 8. De gebaarwaarde is het cijfer min twee. De toets 1 geeft een open hand (`-1`), 2 de neutrale stand (`0`), 3 een gesloten vuist (`1`), 4 duim omhoog, 5 het pistoolgebaar, 6 wijzen, 7 het vredesteken en 8 het rockgebaar. De waarde blijft behouden tot een ander gebaar wordt ingesteld. Shift en 2 zetten de betreffende hand dus terug in de neutrale stand. Houd op een gamepad de linker- of rechterschouderknop ingedrukt en kies een richting op de D-pad. De acht richtingen komen vanaf boven met de klok mee overeen met 1 tot en met 8. Dit is de snelste manier om gebaaranimaties zonder headset te testen.

## Handgebaren bij verborgen avatars [#when-a-viewer-doesnt-see-your-avatar]

Als een andere speler een avatar niet ziet omdat deze geblokkeerd of gefilterd is, nog laadt of vanwege afstand verborgen is, verschijnt in plaats daarvan een [Lookalike](/avatars/lookalikes) of de vervangende figuur. Geen van beide leest `GestureLeft` of `GestureRight` uit. Ze nemen de vingerpose van de avatar over via netwerk-IK. Het resultaat van gebaaranimaties en vingertracking is dus zichtbaar zolang de client van de andere speler vingergegevens ontvangt. Daarvoor moet de speler binnen diens gezichtsveld en dichtbij genoeg zijn. Bij een avatar die vanwege afstand of rangorde verborgen is en als Lookalike wordt weergegeven, vraagt de client alleen lichaamsgegevens op, waardoor de vingers de bewegingen niet meer volgen.
