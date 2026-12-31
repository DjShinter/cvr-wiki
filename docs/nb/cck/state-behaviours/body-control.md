---
title: "BodyControl"
description: "En tilstandsatferd som slår av eller på IK for den lokale spillerens hode, bekken, armer, bein og forflytning ved inngang til eller utgang fra en Animator-tilstand."
tags: [cck, animator, state-behaviours, ik, avatars]
source: "ABI.CCK.Components.BodyControl (Assembly-CSharp.dll)"
sourceHash: "8a8d6f8807b1"
---

BodyControl lar avatarens animasjon styre en kroppsdel i stedet for sporingssystemet. Når Animator går inn i eller ut av en tilstand, setter BodyControl IK-vekten for kroppsdelen hos den lokale spilleren. Dermed kan en emote styre armbevegelsene, en sittepositur holde beina i ro eller en danseanimasjon hindre forflytningssystemet i å flytte føttene. Sett vekten tilbake i en senere tilstand eller i utgangsoppgavene for å overlate styringen til sporingen igjen.

## Felt [#fields]

| Navn | Type | Standardverdi | Beskrivelse |
| --- | --- | --- | --- |
| `EnterTasks` | `List<BodyControlTask>` | tom | Oppgaver som kjører når Animator går inn i tilstanden. |
| `ExitTasks` | `List<BodyControlTask>` | tom | Oppgaver som kjører når Animator går ut av tilstanden. |

Hver liste kan inneholde én oppføring per kroppsdel. Editoren lar deg bare velge kroppsdeler som ennå ikke er på listen, og fjerner duplikater.

## Oppgavefelt [#task-fields]

Alle oppføringer i de to listene har følgende felt.

| Navn | Type | Standardverdi | Beskrivelse |
| --- | --- | --- | --- |
| `target` | `BodyMask` | `Head` | Kroppsdelen: `Head`, `Pelvis`, `LeftArm`, `RightArm`, `LeftLeg`, `RightLeg` eller `Locomotion`. |
| `targetWeight` | `float` (0 til 1) | `1` | IK-vekten som skal settes. Feltet vises som en nedtrekksmeny i Inspector. Enabled setter `1`, Disabled setter `0`. |
| `transitionDuration` | `float` | `0` | Feltet er uten virkning i gjeldende spillbuild. |
| `isBlend` | `bool` | `false` | Reservert for en blandingsmodus som er skjult i editoren. I gjeldende spillbuild gjør oppgaven ingenting hvis `isBlend` er på. |

## Virkning per kroppsdel [#what-each-part-controls]

IK-systemet leser de lagrede vektene for den lokale spilleren for hvert bilde. En kroppsdel følger bare sporingsenheten hvis sporingen av kroppsdelen er aktiv og vekten er større enn null. Med vekten `0` styres kroppsdelen av animasjonen.

| Mål | Virkning ved vekten `0` |
| --- | --- |
| `Head` | IK slutter å styre hodet etter VR-hodesettet. |
| `Pelvis` | Bekkenet slutter å følge sporingsenheten. |
| `LeftArm`, `RightArm` | Armen slutter å strekke seg mot bevegelseskontrolleren. |
| `LeftLeg`, `RightLeg` | Beinet slutter å følge sporingsenheten på foten. |
| `Locomotion` | Prosedyrestyrte steg slås av, slik at føttene blir der animasjonen plasserer dem. |

## Inngang og utgang [#enter-and-exit]

Ved inngang til eller utgang fra tilstanden kjører oppgavene i samme rekkefølge som de står i listen, og IK-vekten endres med en gang. Vektene tilbakestilles ikke automatisk når tilstanden er ferdig, så IK for en kroppsdel du deaktiverer, forblir av til en ny oppgave eller et skript aktiverer den igjen. Når spillet fjerner avataren din, for eksempel ved avatarbytte, setter det samtlige vekter til `1`. En fastlåst vekt blir dermed aldri med over til neste avatar.

Lua-skript kan også skrive til vektene via metodene `SetBodyControl...Weight` i [Player API](/lua/api/player-api). Den siste verdien som skrives, gjelder.

## Synkroniseringsregler [#sync-rules]

BodyControl virker bare hvis Animator-komponenten ligger under den lokale spilleren i hierarkiet, altså på din egen avatar på din egen klient. På andre spilleres klienter sjekker tilstandsatferden dette første gang den utløses, og gjør deretter ingenting. De andre spillerne ser likevel resultatet, fordi BodyControl endrer avatarens positur på din klient og spillet overfører denne posituren til dem. BodyControl kjører alltid lokalt, og har derfor ingen Local Only-innstilling.

## Avatarer, propper og verdener [#avatars-props-and-worlds]

| Innhold | Støtte |
| --- | --- |
| Avatarer | Ja, for spilleren som bruker avataren, både på hovedanimatoren og på andre Animator-komponenter på avataren. |
| Propper | Nei. Animator-komponenten på en prop ligger ikke under den lokale spilleren. |
| Verdener | Nei. Bruk i stedet [Player API](/lua/api/player-api) i Lua for å endre vektene fra en verden. |
