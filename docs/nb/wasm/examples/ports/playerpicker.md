---
title: Portering av PlayerPicker
description: En portering av Reimajos PickingAvatarsUp (VRChat Udon) til CVR WASM, der spilleren som holdes, følger den som løfter ved hjelp av nettverksmeldinger.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/PlayerPicker/PlayerPicker.cs
sourceHash: "d088020e9d6e"
---

Originalen løfter en annen spiller ved å måle avstanden fra hånden til spillerens bein og teleportere spillerens origo for hvert bilde. I CVR WASM kan hver klient bare flytte sin egen lokale spiller, så porteringen snur på opplegget. Spilleren som løfter, sender en melding om at den andre holdes fast. Skriptet på mottakerens klient flytter så den lokale spilleren mot den som løfter. Slik ser det fortsatt ut som om den ene løfter den andre, samtidig som hver klient holder seg innenfor sine egne tillatelser.

## Hva kan porteres?

| Funksjon | Kan porteres? |
| --- | --- |
| Finne nærmeste spiller innenfor en radius | Ja, med `Player.GetRemotePlayers()` + `GetViewPoint().GetPointPosition()` |
| Flytte spilleren som løftes | Ja, via en melding. Mottakeren flytter seg selv med `LocalPlayer.CharacterController.SetPosition()` |
| Tillatelsesliste | Ja, en kommadelt liste over bruker-ID-er |
| Måle avstanden fra hånden til spillerens bein | Nei. Du har ikke tilgang til beina til andre spillere, så bruk synspunktet som tilnærming |
| Eldre løsning med kunstig bakkekontakt | Nei, den trengs ikke i CVR |
| Logging og hyppige hendelser | Nei, dette er utelatt |

## Slik fungerer porteringen

Porteringen bruker to nettverksmeldinger.

| Meldingskode | Meldingsinnhold | Retning | Virkning hos mottakeren |
| --- | --- | --- | --- |
| `MSG_HOLD` | Mottakerens nettverks-ID | Fra spilleren som løfter, til spilleren som løftes | Mottakeren setter `beingHeld = true` og begynner å flytte seg selv |
| `MSG_RELEASE` | Mottakerens nettverks-ID | Fra spilleren som løfter, til spilleren som holdes | Mottakeren setter `beingHeld = false` og slutter å flytte seg selv |

På mottakerens klient flytter `LateUpdate` den lokale spilleren til Transform-komponenten til spilleren som løfter, for hvert bilde. Skriptet nullstiller først hastigheten og kaller så `SetPosition` og `SignalDiscontinuity`. Alt skjer på mottakerens klient, som allerede har autoritet over sin egen spiller.

## Hvorfor mottakeren flytter seg selv

I originalen er det spilleren som løfter, som flytter den andre. I CVR flytter `LocalPlayer.CharacterController` bare spilleren på klienten som kjører kallet. Bruk samme løsning hver gang én spiller skal kunne flytte en annen. [Nettverk](../../networking.md) går nærmere inn på hvordan meldingene fungerer.

## Slik kobler du opp skriptet

1. Legg `PlayerPicker` på et triggervolum for grep eller på roten til en håndholdt rekvisitt.
2. Koble en CCK-knapp eller et triggervolum til `OnGrabClicked()` og `OnReleaseClicked()`.
3. Verdensskriptet kjører på alle klienter. Mottakerens kopi av `PlayerPicker` tar imot meldingen og flytter sin egen spiller uten ekstra oppsett.
4. La `whitelist` stå tom for å gi alle tilgang, eller fyll inn bruker-ID-er med komma mellom. Når du bruker tillatelseslista, kalles `GetUserId()`. Det gir en GUID med bare nuller med mindre brukeren har innvilget verdenstillatelsen `AccessUserIdentity`. Be om tillatelsen én gang ved oppstart (se [Verdenstillatelser](../../world-permissions.md)), eller la lista stå tom.

## Kildekode

Hele skriptet ligger i [`examples/ports/PlayerPicker/PlayerPicker.cs`](/assets/examples/ports/PlayerPicker/PlayerPicker.cs).
