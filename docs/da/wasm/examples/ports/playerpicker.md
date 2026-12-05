---
title: Portering af PlayerPicker
description: Reimajos PickingAvatarsUp (VRChat Udon) overført til CVR WASM, hvor den spiller, der bliver holdt, følger den anden spiller ved hjælp af netværksbeskeder.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/PlayerPicker/PlayerPicker.cs
sourceHash: "d088020e9d6e"
---

Originalen samler en anden spiller op ved at måle afstanden fra hånden til spillerens knogler og teleportere spillerens udgangspunkt for hvert billede. I CVR WASM kan hver klient kun flytte sin egen lokale spiller, så porteringen vender mekanikken om. Når en spiller griber fat i en anden, sender scriptet en besked om grebet til alle. På modtagerens klient flytter scriptet så den lokale spiller hen mod afsenderen. Sådan overholder scriptet sikkerhedsgrænsen, mens det stadig ser ud, som om den ene spiller samler den anden op.

## Hvad er overført?

| Funktion | Er den overført? |
| --- | --- |
| Find nærmeste spiller inden for en radius | Ja, med `Player.GetRemotePlayers()` + `GetViewPoint().GetPointPosition()` |
| Flyt spilleren, der bliver samlet op | Ja, via en besked. Modtageren flytter sig selv med `LocalPlayer.CharacterController.SetPosition()`. |
| Tilladelsesliste | Ja, en kommasepareret liste over bruger-id'er |
| Mål afstanden fra hånden til knoglerne | Nej. Der er ingen adgang til andre spilleres knogler, så scriptet bruger synspunktet til at anslå afstanden. |
| Understøttelse af det gamle kunstige underlag | Nej, CVR har ikke brug for det. |
| Logning og en strøm af hændelser | Nej, det er udeladt. |

## Sådan er porteringen lavet

Porteringen bruger to netværksbeskeder.

| Mærke | Datapakke | Retning | Virkning hos modtageren |
| --- | --- | --- | --- |
| `MSG_HOLD` | Modtagerens netværks-id | Fra den, der griber fat, til den, der bliver holdt | Modtageren sætter `beingHeld = true` og begynder at flytte sig selv. |
| `MSG_RELEASE` | Modtagerens netværks-id | Fra den, der holder, til den, der bliver sluppet | Modtageren sætter `beingHeld = false` og holder op med at flytte sig selv. |

På modtagerens klient flytter `LateUpdate` for hvert billede den lokale spiller hen til transformens position hos spilleren, der har grebet fat. Scriptet nulstiller først hastigheden og kalder så `SetPosition` og `SignalDiscontinuity`. Kun modtagerens egen klient flytter spilleren, så den behøver ingen styring på tværs af klienter.

## Hvorfor modtageren selv skal flytte sig

I originalen flytter den spiller, der holder, den anden spiller fra sin egen klient. I CVR flytter `LocalPlayer.CharacterController` kun spilleren på den klient, der foretager kaldet. Brug derfor samme fremgangsmåde, hvis én spiller skal få en anden til at flytte sig. Siden om [netværk](../../networking.md) gennemgår, hvordan beskederne fungerer.

## Opsætning

1. Tilføj `PlayerPicker` til en triggerzone til at gribe med eller til rodobjektet på en håndholdt prop.
2. Knyt en CCK-knap eller en triggerzone til `OnGrabClicked()` og `OnReleaseClicked()`.
3. Verdensscriptet kører på alle klienter, så modtagerens kopi af `PlayerPicker` modtager beskeden og flytter den lokale spiller uden yderligere opsætning.
4. Lad `whitelist` stå tom for at tillade alle, eller udfyld feltet med kommaseparerede bruger-id'er. Når scriptet bruger tilladelseslisten, kalder det `GetUserId()`, som returnerer et bruger-id i GUID-format med lutter nuller, medmindre brugeren har givet verdenstilladelsen `AccessUserIdentity`. Bed derfor om tilladelsen én gang ved opstart (se [verdenstilladelser](../../world-permissions.md)), eller lad tilladelseslisten stå tom.

## Kildekode

Hele scriptet ligger i [`examples/ports/PlayerPicker/PlayerPicker.cs`](/assets/examples/ports/PlayerPicker/PlayerPicker.cs).
