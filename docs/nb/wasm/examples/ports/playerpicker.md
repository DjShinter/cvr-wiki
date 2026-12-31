---
title: PlayerPicker i CVR WASM
description: "Reimajos PickingAvatarsUp portert fra VRChat Udon til ChilloutVR WASM. Spilleren som løftes, følger den som løfter, ved hjelp av nettverksmeldinger."
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/PlayerPicker/PlayerPicker.cs
sourceHash: "0154a080d394"
---

Originalen løfter en annen spiller ved å måle avstanden fra hånden til beina i spillerens avatar og teleportere spillerens origo for hvert bilde. I CVR WASM kan hver klient bare flytte sin egen lokale spiller. Porteringen snur derfor på mekanikken. Spilleren som løfter, sender en melding til alle om at en spiller holdes, og mottakerens eget skript flytter den lokale spilleren mot den som løfter. Løsningen overholder sikkerhetsgrensen og ser fortsatt ut som et løft.

## Funksjoner i porteringen [#what-ports-and-what-doesnt]

| Funksjon | Støtte i porteringen |
| --- | --- |
| Finne nærmeste spiller innenfor en radius | Ja, med `Player.GetRemotePlayers()` og `GetViewPoint().GetPointPosition()` |
| Flytte spilleren som løftes | Ja, via en melding. Mottakeren flytter sin egen spiller med `LocalPlayer.CharacterController.SetPosition()`. |
| Tillatelsesliste | Ja, en liste med kommaseparerte bruker-ID-er |
| Måle avstanden fra hånd til bein | Nei, beina i andre spilleres avatarer er utilgjengelige. Synspunktet brukes som tilnærming. |
| Eldre løsning for kunstig bakkekontakt | Nei, unødvendig i CVR |
| Logging og store mengder hendelser | Nei, utelatt fra porteringen |

## Nettverksmeldinger [#port-strategy]

Porteringen bruker to nettverksmeldinger.

| Meldingskode | Meldingsinnhold | Retning | Virkning hos mottakeren |
| --- | --- | --- | --- |
| `MSG_HOLD` | Nettverks-ID til spilleren som løftes | Fra den som løfter, til den som løftes | Mottakeren setter `beingHeld = true` og begynner å flytte den lokale spilleren. |
| `MSG_RELEASE` | Nettverks-ID til spilleren som holdes | Fra den som løfter, til den som holdes | Mottakeren setter `beingHeld = false` og slutter å flytte den lokale spilleren. |

På mottakerens klient flytter `LateUpdate` den lokale spilleren til posisjonen til objektet med `PlayerPicker` for hvert bilde (først nullstilling av hastigheten, deretter `SetPosition` og `SignalDiscontinuity`). Bare mottakerens klient gjør dette, så løsningen krever ingen styringsrett på tvers av klienter.

## Lokal styring av spillerbevegelse [#why-the-inversion-matters]

I originalen flytter klienten til den som løfter, spilleren som holdes. I CVR kan `LocalPlayer.CharacterController` bare flytte spilleren på klienten som utfører kallet. Alle mekanikker der én spiller flytter en annen, må derfor bygges om på tilsvarende måte. [Nettverk](../../networking.md) går grundig gjennom meldingsmodellen.

## Oppsett og koblinger [#wiring]

1. Legg til `PlayerPicker` på et objekt i verdenen som spilleren kan bære, for eksempel et objekt med `CVR Pickup Object` og `CVR Object Sync`. Spilleren som holdes, flyttes til objektets posisjon på sin egen klient for hvert bilde. Objektet må derfor bevege seg på alle klienter, noe Object Sync sørger for mens noen holder det.
2. Legg til en `CVR Interactable` på samme objekt (eller bruk en `Button` i brukergrensesnittet). Koble Method Call for én handling til `PlayerPicker.OnGrabClicked` og en annen til `OnReleaseClicked`, for eksempel med utløserne On Pickup Use Down og On Pickup Use Up. La Broadcast Type stå på Local Not Networked, slik at bare klienten til den som løfter, utfører handlingene.
3. Behold samme oppsett på mottakersiden. Verdensskriptet kjører på alle klienter, så mottakerens kopi av `PlayerPicker` mottar meldingen og flytter sin egen spiller uten ekstra oppsett.
4. La `whitelist` stå tom hvis alle skal ha tilgang, eller fyll den med kommaseparerte bruker-ID-er. Med en tillatelsesliste kaller skriptet `GetUserId()`, som returnerer en GUID med bare nuller hvis brukeren ikke har gitt verdenstillatelsen `AccessUserIdentity`. Be derfor om denne tillatelsen én gang ved oppstart (se [Verdenstillatelser](../../world-permissions.md)), eller la listen stå tom.

## Testing [#test-it]

PlayerPicker er et verdensskript som krever to spillere. Last opp verdenen og bli med i den fra to klienter. Hold objektet med `PlayerPicker` innenfor `Grab Radius` (1 m som standard) fra hodet til den andre spilleren, og trykk på knappen for å løfte. Avstanden måles fra objektet. På den andre klienten flyttes spilleren til objektet for hvert bilde, slik at spilleren følger etter når du bærer det. Trykk på knappen for å slippe, så stopper forflytningen. Hvis du har fylt ut `whitelist`, sjekk at en spiller utenfor listen ikke kan løfte noen.

## Kildekode [#source]

Hele skriptet ligger i [`examples/ports/PlayerPicker/PlayerPicker.cs`](/assets/examples/ports/PlayerPicker/PlayerPicker.cs).
