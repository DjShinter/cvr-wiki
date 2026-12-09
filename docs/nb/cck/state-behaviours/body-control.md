---
title: "BodyControl"
description: "Tilstandsatferd som slår av eller på IK for den lokale spillerens hode, bekken, armer, bein og forflytning ved inngang til eller utgang fra en Animator-tilstand."
tags: [cck, animator, state-behaviours, ik, avatars]
source: "ABI.CCK.Components.BodyControl (Assembly-CSharp.dll)"
sourceHash: "ae29a925ffb2"
---

Med BodyControl kan en avataranimasjon overta styringen av en kroppsdel fra sporingen. Ved inngang eller utgang setter komponenten IK-vekten for kroppsdelen hos den lokale spilleren, slik at en emote kan bevege armene dine, en sittepositur kan holde beina i ro eller en dans kan stanse de automatiske stegene. Gjenopprett vekten i en senere tilstand eller i utgangsoppgavene for å gi sporingen styringen tilbake.

## Felt [#fields]

| Navn | Type | Standardverdi | Beskrivelse |
| --- | --- | --- | --- |
| `EnterTasks` | `List<BodyControlTask>` | tom | Kjører oppgavene i `OnStateEnter`. |
| `ExitTasks` | `List<BodyControlTask>` | tom | Kjører oppgavene i `OnStateExit`. |

Hver kroppsdel kan stå høyst én gang i hver liste. Editoren tilbyr bare kroppsdeler som ikke allerede står på listen, og `OnValidate` fjerner duplikater.

## Oppgavefelt [#task-fields]

Hver oppføring er en `ABI.CCK.Components.BodyControlTask`.

| Navn | Type | Standardverdi | Beskrivelse |
| --- | --- | --- | --- |
| `target` | `BodyMask` | `Head` | Kroppsdelen som skal styres. Velg `Head`, `Pelvis`, `LeftArm`, `RightArm`, `LeftLeg`, `RightLeg` eller `Locomotion`. |
| `targetWeight` | `float` (0 til 1) | `1` | IK-vekten oppgaven skal sette. I nedtrekksmenyen i Inspector skriver Enabled `1` og Disabled `0`. |
| `transitionDuration` | `float` | `0` | Gjeldende spillbuild bruker ikke feltet. |
| `isBlend` | `bool` | `false` | Reservert for en blandingsmodus som editoren skjuler. I gjeldende spillbuild har en oppgave med `isBlend` på ingen virkning. |

## Virkning per kroppsdel [#what-each-part-controls]

Spillet lagrer vektene for den lokale spilleren, og IK-systemet leser dem for hvert bilde. En kroppsdel følger sporingsenheten bare når sporingen for kroppsdelen er aktiv og vekten er over null. Ved `0` styrer animasjonen kroppsdelen.

| Mål | Virkning ved vekten `0` |
| --- | --- |
| `Head` | Hodet følger ikke lenger VR-hodesettet via IK. |
| `Pelvis` | Bekkenet følger ikke lenger sporingsenheten sin. |
| `LeftArm`, `RightArm` | Armen følger ikke lenger bevegelseskontrolleren. |
| `LeftLeg`, `RightLeg` | Beinet følger ikke lenger sporingsenheten på foten. |
| `Locomotion` | Systemet stanser de automatiske stegene, slik at føttene blir stående der animasjonen plasserer dem. |

## Inngang og utgang [#enter-and-exit]

Oppgavene kjører i listerekkefølge ved inngang til eller utgang fra tilstanden og setter vekten umiddelbart. Tilstanden tilbakestiller ingen vekter når den slutter. Hvis du deaktiverer IK for en kroppsdel, forblir den deaktivert til en annen oppgave eller et skript aktiverer den igjen. Spillet setter alle vektene tilbake til `1` når det fjerner avataren din, for eksempel ved avatarbytte, slik at en fastlåst vekt aldri følger med til neste avatar.

Lua-skript kan sette de samme vektene med metodene `SetBodyControl...Weight` i [Player API](/lua/api/player-api). Den sist skrevne verdien gjelder.

## Synkroniseringsregler [#sync-rules]

BodyControl virker bare når Animator ligger under den lokale spilleren i hierarkiet, altså på din egen avatar på din egen klient. På alle andre klienter sjekker tilstandsatferden dette første gang den kjører og foretar seg deretter ingenting. Andre spillere ser likevel resultatet fordi BodyControl endrer posituren din lokalt, og det er denne posituren de mottar. Atferden er alltid lokal og har derfor ikke noe Local Only-valg.

## Avatarer, propper og verdener [#avatars-props-and-worlds]

| Innhold | Støtte |
| --- | --- |
| Avatarer | Ja, for spilleren som bruker avataren, på hovedanimatoren eller en annen Animator-komponent på avataren. |
| Propper | Nei. En props Animator ligger ikke under den lokale spilleren. |
| Verdener | Nei. Bruk [Player API](/lua/api/player-api) i Lua hvis du vil endre vektene fra en verden. |
