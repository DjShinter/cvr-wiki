---
title: Portering av OpenFlight
description: Mattshark89s OpenFlight for VRChat Udon, portert til CVR WASM med flygemoduslogikken i behold. Vingeslag basert på håndhastighet er utelatt.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/OpenFlight/OpenFlight.cs
sourceHash: "30be34ef9dd5"
---

I OpenFlight oppstår løftet som følge av endringer i håndens posisjon. Når skriptet registrerer et vingeslag, gir det spilleren en impuls oppover som er proporsjonal med håndens fart. CVR WASM gir ikke skript tilgang til hendenes Transform-komponenter, så denne modellen for vingeslag lar seg ikke gjenskape. Porteringen beholder logikken som avgjør hvem som kan fly og når (tilstandsmaskinen `FlightMode`, sjekken mot tillatelseslisten for avatarer og kallene `CanFly` / `CannotFly`) og bruker `SimpleHoverFlight`, styrt av aksene i `CVRInput`, som erstatning for flygemodellen.

## Funksjoner i porteringen [#what-ports-and-what-doesnt]

| Del | Støtte i CVR WASM | Merknader |
| --- | --- | --- |
| Enumen `FlightMode` og tilstandsmaskinen | Ja | Identiske med originalen. |
| Tillatelseslisten i `AvatarDetection` | Ja | Bruker `Player.GetWornAvatar().GetContentId()` i stedet for avatar-ID-en i VRChat. |
| Aktivering og deaktivering av et underordnet GameObject med `SwitchFlight(bool)` | Ja | Bruker `SetActive(bool)` som i originalen. |
| Løft fra vingeslag i `WingFlightPlusGlide` | Nei | Krever håndhastighet, som skriptet ikke får tilgang til. |
| Flyging begrenset til VR | Delvis | Det finnes ingen direkte motpart til `IsUserInVR()`, men `LocalPlayer.GetPlaySpaceOffset()` returnerer alltid `Vector3.zero` i skrivebordsmodus (i VR returneres en forskyvning av spilleområdet ulik null). Bruk dette som en tilnærming. Et unntak er en VR-spiller som befinner seg nøyaktig i sentrum av sporingsområdet, der verdien også er null frem til spilleren beveger seg. |
| Tillatelsesliste for avatarer lastet ned som JSON under kjøring | Nei | Verdenstillatelsene omfatter HTTPS Requests, men gjeldende CCK-modul har ikke noe API som lar skript sende forespørslene. |

## Skript i porteringen [#port-strategy]

Originalen har tre nødvendige skript som kjøres i spillet (`OpenFlight.cs`, `AvatarDetection.cs`, `WingFlightPlusGlide.cs`) samt en rekke hjelpeskript for brukergrensesnitt, integrasjoner og logging. Porteringen har også tre skript. `OpenFlight` beholder oppbygningen av tilstandsmaskinen og koblingene. `AvatarDetection` beholder det offentlige inngangspunktet `ReevaluateFlight()`, med tillatelseslisten som en statisk `string[]` i Inspector. `SimpleHoverFlight` erstatter `WingFlightPlusGlide`. Skriptet leser `CVRInput.Movement` og knappene `Jump` / `Sprint` og setter hastigheten med `LocalPlayer.CharacterController.SetVelocity()` etter å ha rotert hastighetsvektoren med `LocalPlayer.CharacterController.GetRotation()`.

De øvrige delene (`PoolController`, `PlayerInfoStore`, brukergrensesnittet og integrasjonen med `CyanPlayerObjectPool`) er utelatt. Disse skriptene synkroniserer spillerpoolene i VRChat og har ingen direkte motpart i CVR.

## Oppsett av flyging [#wiring]

1. Legg `OpenFlight` på et tomt rotobjekt (skalaen i verdenskoordinater må være 1).
2. Legg `SimpleHoverFlight` på et underordnet GameObject og tilordne objektet til `OpenFlight.wingedFlight`.
3. Legg `AvatarDetection` på et annet GameObject, koble komponenten til `OpenFlight.avatarDetection`, fyll `flightWhitelist` med avatarenes innholds-ID-er og dra `OpenFlight`-objektet inn i feltet Open Flight på `AvatarDetection`. `ReevaluateFlight` har ingen virkning så lenge feltet er tomt.
4. Kall `avatarDetection.ReevaluateFlight()` når spilleren bytter avatar. Skript mottar ingen hendelse for avatarbytte, så bruk en knapp, et tidsur eller `OnPlayerRespawned` til å utløse kallet.

## Testing [#test-it]

OpenFlight er et verdensskript og tillater bare flyging i VR. Ved oppstart tolker skriptet en forskyvning av spilleområdet på null som skrivebordsmodus og bytter til Off. `ReevaluateFlight` har da ingen virkning. For Build & Test i skrivebordsmodus må du først krysse av for Ignore VR Check på `OpenFlight`. Ta deretter i bruk en avatar hvis innholds-ID ligger i `flightWhitelist`, og kall `ReevaluateFlight` (for eksempel med en knapp). Flyging aktiveres, og du kan bevege deg opp og ned med hopp- og sprintknappene og styre med bevegelsestastene. Bytt til en avatar som ikke er på listen og kall `ReevaluateFlight` igjen. Da deaktiveres flyging.

## Kildekode [#source]

Porteringen består av skriptene [`examples/ports/OpenFlight/OpenFlight.cs`](/assets/examples/ports/OpenFlight/OpenFlight.cs), [`examples/ports/OpenFlight/AvatarDetection.cs`](/assets/examples/ports/OpenFlight/AvatarDetection.cs) og [`examples/ports/OpenFlight/SimpleHoverFlight.cs`](/assets/examples/ports/OpenFlight/SimpleHoverFlight.cs).
