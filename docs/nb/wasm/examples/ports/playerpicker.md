---
title: PlayerPicker i CVR WASM
description: Reimajos PickingAvatarsUp for VRChat Udon, portert til CVR WASM slik at spilleren som løftes, selv følger etter på grunnlag av nettverksmeldinger.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/PlayerPicker/PlayerPicker.cs
sourceHash: "d088020e9d6e"
---

I originalen løfter skriptet en annen spiller ved å måle avstanden fra hånden til beina i spillerens avatar og teleportere spillerens origo for hvert bilde. I CVR WASM kan hver klient bare flytte sin egen spiller. Ved et løft sender skriptet derfor en melding til alle om hvilken spiller som holdes, og skriptet på mottakerens klient flytter sin lokale spiller mot den som løfter. Dermed ser det fortsatt ut som et løft, samtidig som porteringen overholder sikkerhetsgrensen mellom klientene.

## Funksjoner i porteringen [#what-ports-and-what-doesnt]

| Funksjon | Støtte i porteringen |
| --- | --- |
| Søk etter nærmeste spiller innenfor en angitt radius | Ja, med `Player.GetRemotePlayers()` og `GetViewPoint().GetPointPosition()` |
| Forflytning av spilleren som løftes | Ja. Meldingen får mottakerens klient til å flytte sin egen spiller med `LocalPlayer.CharacterController.SetPosition()`. |
| Tillatelsesliste | Ja, med komma mellom bruker-ID-ene |
| Avstand fra hånden til bein i avataren | Nei. Skriptet har ikke tilgang til beina i andre spilleres avatarer og bruker derfor synspunktet ved hodet som tilnærming. |
| Eldre løsning for kunstig bakkekontakt | Utelatt fordi CVR ikke trenger den |
| Logging og store mengder hendelser | Ikke portert |

## Nettverksmeldinger for løft og slipp [#port-strategy]

Skriptet bruker én nettverksmelding for løft og én for slipp.

| Meldingskode | Meldingsinnhold | Fra og til | Virkning hos mottakeren |
| --- | --- | --- | --- |
| `MSG_HOLD` | Nettverks-ID-en til spilleren som løftes | Fra den som løfter, til den som løftes | Skriptet setter `beingHeld = true` og begynner å flytte den lokale spilleren. |
| `MSG_RELEASE` | Nettverks-ID-en til spilleren som holdes | Fra den som løfter, til den som holdes | Skriptet setter `beingHeld = false` og slutter å flytte den lokale spilleren. |

For hvert bilde flytter `LateUpdate` spilleren som holdes, til posisjonen som er angitt i Transform-komponenten til den som løfter. Skriptet nullstiller først hastigheten og kaller deretter `SetPosition` og `SignalDiscontinuity`. Alt skjer på mottakerens klient, som allerede har styringsrett over sin egen spiller.

## Lokal styring av spillerbevegelse [#why-the-inversion-matters]

I originalen styrer klienten til den som løfter, bevegelsen til den andre spilleren. I CVR kan `LocalPlayer.CharacterController` bare flytte spilleren på klienten som gjør kallet, så samme løsning trengs hver gang én spiller skal kunne flytte en annen. Se [Nettverk](../../networking.md) for en nærmere gjennomgang av meldingsmodellen.

## Oppsett og koblinger [#wiring]

1. Legg til `PlayerPicker` på triggervolumet som registrerer grep, eller på rotobjektet til en håndholdt prop.
2. Koble en knapp i CCK eller et triggervolum til `OnGrabClicked()` og `OnReleaseClicked()`.
3. La mottakersiden bruke samme oppsett. Verdensskriptet kjører på alle klienter, så mottakerens kopi av `PlayerPicker` tar imot meldingen og flytter den lokale spilleren uten ekstra koblinger.
4. La `whitelist` stå tom hvis alle skal kunne løfte andre spillere, eller angi bruker-ID-ene med komma mellom. Med en tillatelsesliste bruker skriptet `GetUserId()`, som returnerer en GUID med bare nuller hvis brukeren ikke har gitt verdenstillatelsen `AccessUserIdentity`. Be derfor om tillatelsen én gang ved oppstart, eller la listen stå tom. Se [Verdenstillatelser](../../world-permissions.md).

## Kildekode [#source]

Det fullstendige skriptet ligger i [`examples/ports/PlayerPicker/PlayerPicker.cs`](/assets/examples/ports/PlayerPicker/PlayerPicker.cs).
