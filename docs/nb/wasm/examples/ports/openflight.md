---
title: Portering av OpenFlight
description: Mattshark89s OpenFlight (VRChat Udon) portert til CVR WASM med de samme flygemodusene, uten vingeslag basert på håndhastighet.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/OpenFlight/OpenFlight.cs
sourceHash: "fce75bdfb1be"
---

I OpenFlight gir endringer i håndposisjonen løft. Skriptet registrerer et vingeslag og gir spilleren en impuls oppover som er proporsjonal med håndhastigheten. CVR WASM gir ikke skript tilgang til hendenes Transform-komponenter, så denne måten å fly på kan ikke gjenskapes. Porteringen beholder logikken som bestemmer hvem som kan fly og når, med tilstandsmaskinen `FlightMode`, sjekk av tillatelseslista for avatarer og metodene `CanFly` / `CannotFly`. Som erstatning for vingeslag bruker den `SimpleHoverFlight`, som styres av aksene i `CVRInput`.

## Hva kan porteres?

| Del | Kan porteres? | Merknader |
| --- | --- | --- |
| Enumen `FlightMode` og tilstandsmaskinen | Ja | Uendret |
| Tillatelseslista i `AvatarDetection` | Ja | Bruker `Player.GetWornAvatar().GetContentId()` i stedet for avatar-ID-en i VRChat. |
| `SwitchFlight(bool)` for å slå et underordnet GameObject av og på | Ja | Bruker `SetActive(bool)` på samme måte. |
| Løft fra vingeslag i `WingFlightPlusGlide` | Nei | Krever håndhastighet, som skript ikke får tilgang til. |
| Flyging bare i VR | Delvis | Det finnes ingen direkte motpart til `IsUserInVR()`. Som tommelfingerregel kan du bruke at `LocalPlayer.GetPlaySpaceOffset()` alltid returnerer `Vector3.zero` i skrivebordsmodus. I VR får du vanligvis en forskyvning av spilleområdet som ikke er null. Står en VR-spiller nøyaktig i sporingsområdets sentrum, får du også null fram til spilleren beveger seg. |
| Tillatelsesliste for avatarer som lastes ned som JSON mens skriptet kjører | Nei | Du kan legge til dette selv med HTTP-flagget i verdenstillatelsene (`HttpApiAllowed`). |

## Slik er skriptet portert

Originalen har tre skript du trenger når den kjører (`OpenFlight.cs`, `AvatarDetection.cs`, `WingFlightPlusGlide.cs`), samt hjelpeskript for brukergrensesnitt, integrasjoner og logging. Porteringen har også tre skript. `OpenFlight` beholder tilstandsmaskinen og koblingene. `AvatarDetection` beholder det offentlige inngangspunktet `ReevaluateFlight()` og bruker en statisk `string[]` i Inspector som tillatelsesliste. `SimpleHoverFlight` erstatter `WingFlightPlusGlide`. Det leser `CVRInput.Movement` og knappene `Jump` / `Sprint`, og setter hastigheten med `LocalPlayer.CharacterController.SetVelocity()`. Hastighetsvektoren roteres etter verdien fra `LocalPlayer.CharacterController.GetRotation()`.

Resten (`PoolController`, `PlayerInfoStore`, brukergrensesnittet og integrasjonen med `CyanPlayerObjectPool`) er utelatt. Skriptene synkroniserer VRChats spillerpooler og har ingen direkte motpart i CVR.

## Oppsett

1. Legg `OpenFlight` på et tomt rotobjekt (skalaen i verdenskoordinater må være 1).
2. Legg `SimpleHoverFlight` på et underordnet GameObject og tilordne underobjektet til `OpenFlight.wingedFlight`.
3. Legg `AvatarDetection` på et annet GameObject, koble det til `OpenFlight.avatarDetection` og fyll `flightWhitelist` med innholds-ID-ene til avatarene.
4. Kall `avatarDetection.ReevaluateFlight()` når spilleren bytter avatar. Skriptet mottar ingen hendelse for avatarbytte, så kall metoden fra en knapp, et tidsur eller `OnPlayerRespawned`.

## Kildekode

Porteringen består av [`examples/ports/OpenFlight/OpenFlight.cs`](/assets/examples/ports/OpenFlight/OpenFlight.cs), [`examples/ports/OpenFlight/AvatarDetection.cs`](/assets/examples/ports/OpenFlight/AvatarDetection.cs) og [`examples/ports/OpenFlight/SimpleHoverFlight.cs`](/assets/examples/ports/OpenFlight/SimpleHoverFlight.cs).
