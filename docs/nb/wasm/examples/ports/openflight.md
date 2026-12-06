---
title: Portering av OpenFlight
description: Mattshark89s OpenFlight for VRChat Udon, portert til CVR WASM med flygemoduslogikken i behold. Vingeslag basert på håndhastighet er utelatt.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/OpenFlight/OpenFlight.cs
sourceHash: "fce75bdfb1be"
---

OpenFlight bruker endringer i håndens posisjon til å skape løft. Når skriptet registrerer et vingeslag, gir det spilleren en impuls oppover som er proporsjonal med håndens hastighet. Denne flygemodellen lar seg ikke gjenskape fordi CVR WASM ikke gir skript tilgang til hendenes Transform-komponenter. Porteringen beholder logikken som avgjør hvem som kan fly og når, med tilstandsmaskinen `FlightMode`, sjekken mot tillatelseslisten for avatarer og kallene `CanFly` / `CannotFly`. Selve flygingen håndteres av `SimpleHoverFlight`, som styres av aksene i `CVRInput`.

## Funksjoner i porteringen [#what-ports-and-what-doesnt]

| Del | Støtte i CVR WASM | Merknader |
| --- | --- | --- |
| Enumen `FlightMode` og tilstandsmaskinen | Ja | Begge er uendret. |
| Tillatelseslisten i `AvatarDetection` | Ja | Sjekker innholds-ID-en fra `Player.GetWornAvatar().GetContentId()` der originalen bruker avatar-ID-en i VRChat. |
| Aktivering og deaktivering av et underordnet GameObject med `SwitchFlight(bool)` | Ja | Bruker `SetActive(bool)` som i originalen. |
| Løft fra vingeslag i `WingFlightPlusGlide` | Nei | Modellen trenger håndhastighet, som skriptet ikke får tilgang til. |
| Flyging begrenset til VR | Delvis | Det finnes ingen direkte motpart til `IsUserInVR()`. Tilnærmingen er å sjekke `LocalPlayer.GetPlaySpaceOffset()`, som alltid returnerer `Vector3.zero` i skrivebordsmodus. I VR er forskyvningen av spilleområdet vanligvis ulik null. Hvis spilleren står nøyaktig i sentrum av sporingsområdet, blir verdien likevel null frem til spilleren beveger seg. |
| Tillatelsesliste for avatarer, lastet ned som JSON under kjøring | Nei | Denne delen kan du legge til selv med HTTP-flagget i verdenstillatelsene (`HttpApiAllowed`). |

## Skript i porteringen [#port-strategy]

Originalen bruker tre skript under kjøring (`OpenFlight.cs`, `AvatarDetection.cs` og `WingFlightPlusGlide.cs`) og har i tillegg hjelpeskript for brukergrensesnitt, integrasjoner og logging. Også porteringen har tre skript. `OpenFlight` beholder samme oppsett for tilstandsmaskinen og koblingene, mens `AvatarDetection` beholder det offentlige inngangspunktet `ReevaluateFlight()` og bruker en statisk `string[]` i Inspector som tillatelsesliste. `SimpleHoverFlight` erstatter `WingFlightPlusGlide` og leser `CVRInput.Movement` og knappene `Jump` / `Sprint`. Skriptet setter hastigheten med `LocalPlayer.CharacterController.SetVelocity()` etter å ha rotert hastighetsvektoren med rotasjonen fra `LocalPlayer.CharacterController.GetRotation()`.

Porteringen utelater de øvrige delene (`PoolController`, `PlayerInfoStore`, brukergrensesnittet og integrasjonen med `CyanPlayerObjectPool`). Disse delene synkroniserer spillerpoolene i VRChat og har ingen direkte motpart i CVR.

## Oppsett av flyging [#wiring]

1. Legg `OpenFlight` på et tomt rotobjekt med skala 1 i verdenskoordinater.
2. Legg `SimpleHoverFlight` på et underordnet GameObject, og tilordne objektet til `OpenFlight.wingedFlight`.
3. Legg `AvatarDetection` på et annet GameObject, koble komponenten til `OpenFlight.avatarDetection` og fyll `flightWhitelist` med avatarenes innholds-ID-er.
4. Kall `avatarDetection.ReevaluateFlight()` når spilleren bytter avatar. Siden skriptene ikke får noen egen hendelse for avatarbytte, kan du utløse kallet med en knapp, et tidsur eller `OnPlayerRespawned`.

## Kildekode [#source]

De tre skriptene i porteringen er [`examples/ports/OpenFlight/OpenFlight.cs`](/assets/examples/ports/OpenFlight/OpenFlight.cs), [`examples/ports/OpenFlight/AvatarDetection.cs`](/assets/examples/ports/OpenFlight/AvatarDetection.cs) og [`examples/ports/OpenFlight/SimpleHoverFlight.cs`](/assets/examples/ports/OpenFlight/SimpleHoverFlight.cs).
