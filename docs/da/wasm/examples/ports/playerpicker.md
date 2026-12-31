---
title: PlayerPicker til CVR WASM
description: "Reimajos PickingAvatarsUp fra VRChat Udon til ChilloutVR WASM, hvor den grebne spiller følger den spiller, der holder fast, via netværksbeskeder."
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/PlayerPicker/PlayerPicker.cs
sourceHash: "0154a080d394"
---

Originalen samler en anden spiller op ved at måle afstanden fra hånden til spillerens knogler og teleportere spillerens koordinatudgangspunkt for hvert billede. I CVR WASM kan en klient kun flytte sin egen lokale spiller, så porteringen vender mekanikken om. Når en spiller griber fat i en anden, sender scriptet en besked til alle om grebet. På den grebne spillers egen klient flytter spillerens script vedkommende hen mod den, der holder fast. Dermed overholder porteringen sikkerhedsgrænsen, samtidig med at det stadig ser ud, som om spilleren bliver samlet op.

## Funktioner i porteringen [#what-ports-and-what-doesnt]

| Funktion | Porteret? |
| --- | --- |
| Søgning efter den nærmeste spiller inden for en radius | Ja, med `Player.GetRemotePlayers()` + `GetViewPoint().GetPointPosition()` |
| Flytning af den grebne spiller | Ja, via en besked. Spilleren flytter sig selv med `LocalPlayer.CharacterController.SetPosition()` |
| Tilladelsesliste | Ja, en kommasepareret liste over bruger-id'er |
| Afstand fra hånd til knogle | Nej, andre spilleres knogler er utilgængelige. Synspunktet bruges til at anslå afstanden |
| Understøttelse af ældre kunstigt underlag | Nej, det er unødvendigt i CVR |
| Omfattende logning og mange hændelser | Nej, udeladt |

## Netværksbeskeder i porteringen [#port-strategy]

Porteringen bruger to netværksbeskeder.

| Mærke | Nyttedata | Retning | Virkning hos modtageren |
| --- | --- | --- | --- |
| `MSG_HOLD` | Den grebne spillers netværks-id | Fra spilleren, der griber fat, til den grebne spiller | Scriptet sætter `beingHeld = true` og begynder at flytte den lokale spiller |
| `MSG_RELEASE` | Den grebne spillers netværks-id | Fra spilleren, der holder fast, til den grebne spiller | Scriptet sætter `beingHeld = false` og stopper flytningen af den lokale spiller |

På den grebne spillers klient flytter `LateUpdate` den lokale spiller til positionen for objektet `PlayerPicker` for hvert billede (først nulstilles hastigheden, derefter kaldes `SetPosition` og `SignalDiscontinuity`). Hele flytningen foregår på den klient, så der er ikke behov for styring på tværs af klienter.

## Flytning på spillerens egen klient [#why-the-inversion-matters]

I originalen flytter spilleren, der holder fast, den anden spiller fra sin egen klient, men i CVR kan `LocalPlayer.CharacterController` kun flytte spilleren på den klient, der foretager kaldet. Brug samme fremgangsmåde, hver gang én spiller skal flytte en anden. Siden om [netværk](../../networking.md) gennemgår beskedmodellen i detaljer.

## Tilknytning i scenen [#wiring]

1. Tilføj `PlayerPicker` til et objekt i verdenen, som spilleren bærer, f.eks. et objekt med `CVR Pickup Object` og `CVR Object Sync`. Den grebne spiller flyttes til objektets position på sin egen klient for hvert billede, så objektet skal bevæge sig på alle klienter. Det sørger Object Sync for, mens en spiller holder objektet.
2. Tilføj `CVR Interactable` til samme objekt (eller brug en `Button` i brugerfladen), og sæt Method Call på én handling til at kalde `PlayerPicker.OnGrabClicked` og på en anden til at kalde `OnReleaseClicked`, f.eks. på triggerne On Pickup Use Down og On Pickup Use Up. Behold Broadcast Type på Local Not Networked, så kun klienten hos spilleren, der griber fat, udfører kaldene.
3. Modtagersiden kræver ingen yderligere opsætning. Verdensscriptet kører på alle klienter, så den grebne spillers kopi af `PlayerPicker` modtager beskeden og flytter den lokale spiller.
4. Lad `whitelist` stå tom for at give alle adgang, eller angiv bruger-id'er med komma imellem. Med en tilladelsesliste kalder scriptet `GetUserId()`, som returnerer et GUID udelukkende med nuller, medmindre brugeren har givet verdenstilladelsen `AccessUserIdentity`. Bed derfor om tilladelsen én gang ved opstart (se [verdenstilladelser](../../world-permissions.md)), eller lad listen stå tom.

## Afprøvning [#test-it]

PlayerPicker er et verdensscript og kræver to spillere. Upload verdenen, og tilslut to klienter. Hold objektet `PlayerPicker` inden for `Grab Radius` (1 m som standard) af den anden spillers hoved, og tryk på knappen til at gribe fat. Afstanden måles fra objektet. På den anden klient flyttes spilleren til objektet for hvert billede, så spilleren følger det, mens du bærer det. Tryk på knappen til at give slip, så spilleren holder op med at følge objektet. Hvis du har udfyldt `whitelist`, skal du kontrollere, at en spiller uden for listen ikke kan samle andre op.

## Kildekode [#source]

Det komplette script findes i [`examples/ports/PlayerPicker/PlayerPicker.cs`](/assets/examples/ports/PlayerPicker/PlayerPicker.cs).
