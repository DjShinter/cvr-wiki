---
title: PlayerPicker til CVR WASM
description: Reimajos PickingAvatarsUp (VRChat Udon) porteret til CVR WASM, så den spiller, der bliver holdt, selv følger den anden spiller ud fra netværksbeskeder.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/PlayerPicker/PlayerPicker.cs
sourceHash: "d088020e9d6e"
---

I originalen måler scriptet afstanden mellem hånden og den anden spillers knogler og samler spilleren op ved at teleportere spillerens koordinatudgangspunkt for hvert billede. I CVR WASM kan hver klient kun flytte sin egen lokale spiller, så porteringen lægger flytningen hos den spiller, der bliver grebet. Når en spiller griber fat i en anden, sender scriptet en besked om grebet til alle. Den grebne spillers eget script flytter derefter spilleren hen mod den, der holder fast. På den måde overholder porteringen sikkerhedsgrænsen, samtidig med at det stadig ser ud, som om den ene spiller samler den anden op.

## Funktioner i porteringen [#what-ports-and-what-doesnt]

| Funktion | Status i porteringen |
| --- | --- |
| Søgning efter den nærmeste spiller inden for en radius | Ja, med `Player.GetRemotePlayers()` + `GetViewPoint().GetPointPosition()` |
| Flytning af den spiller, der bliver samlet op | Ja, en besked får den grebne spillers klient til at flytte spilleren med `LocalPlayer.CharacterController.SetPosition()`. |
| Tilladelsesliste | Ja, som en liste med komma mellem bruger-id'erne. |
| Afstandsmåling fra hånden til knoglerne | Nej. Scriptet har ikke adgang til andre spilleres knogler og bruger i stedet synspunktet til at anslå afstanden. |
| Understøttelse af det ældre kunstige underlag | Udeladt, da CVR ikke har brug for det. |
| Omfattende logning og store mængder hændelser | Udeladt. |

## Netværksbeskeder i porteringen [#port-strategy]

Porteringen bruger én netværksbesked til at gribe fat og én til at give slip.

| Mærke | Nyttedata | Retning | Virkning på modtagerens klient |
| --- | --- | --- | --- |
| `MSG_HOLD` | Den grebne spillers netværks-id | Fra spilleren, der griber fat, til spilleren, der bliver grebet | Scriptet sætter `beingHeld = true` og begynder at flytte den lokale spiller. |
| `MSG_RELEASE` | Den grebne spillers netværks-id | Fra spilleren, der holder fast, til spilleren, der bliver sluppet | Scriptet sætter `beingHeld = false` og holder op med at flytte den lokale spiller. |

På den grebne spillers klient flytter `LateUpdate` for hvert billede den lokale spiller til positionen for den anden spillers transform. Metoden nulstiller først hastigheden og kalder derefter `SetPosition` og `SignalDiscontinuity`. Hele flytningen foregår på den grebne spillers egen klient og kræver derfor ingen styring på tværs af klienter.

## Flytning på spillerens egen klient [#why-the-inversion-matters]

Hvor flytningen i originalen sker fra den klient, som griber fat, kan `LocalPlayer.CharacterController` i CVR kun flytte spilleren på den klient, der foretager kaldet. Brug derfor samme fremgangsmåde, hver gang én spiller skal få en anden til at flytte sig. Siden om [netværk](../../networking.md) gennemgår beskedmodellen i detaljer.

## Tilknytning i scenen [#wiring]

1. Tilføj `PlayerPicker` til en triggerzone, der bruges til at gribe fat, eller til rodobjektet på en håndholdt prop.
2. Knyt en CCK-knap eller en triggerzone til `OnGrabClicked()` og `OnReleaseClicked()`.
3. Lad verdensscriptet håndtere modtagelsen. Det kører på alle klienter, så modtagerens kopi af `PlayerPicker` kan modtage beskeden og flytte den lokale spiller uden yderligere opsætning.
4. Lad `whitelist` stå tom for at give alle adgang, eller angiv de tilladte bruger-id'er med komma imellem. Med en tilladelsesliste kalder scriptet `GetUserId()`, som kun returnerer et GUID med nuller, medmindre brugeren har givet verdenstilladelsen `AccessUserIdentity`. Bed om tilladelsen én gang ved opstart (se [verdenstilladelser](../../world-permissions.md)), eller lad listen stå tom.

## Kildekode [#source]

Det komplette script findes i [`examples/ports/PlayerPicker/PlayerPicker.cs`](/assets/examples/ports/PlayerPicker/PlayerPicker.cs).
