---
title: OpenFlight-port
description: Een port van Mattshark89's OpenFlight (VRChat Udon) naar CVR WASM die de logica voor vliegmodi behoudt en de vleugelslag op basis van handsnelheid weglaat.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/OpenFlight/OpenFlight.cs
sourceHash: "fce75bdfb1be"
---

OpenFlight bepaalt de lift aan de hand van de verplaatsing van de handen. Bij een vleugelslag geeft het script een opwaartse impuls die evenredig is aan de handsnelheid. CVR WASM geeft scripts geen toegang tot handtransforms, dus die manier van vliegen is hier onbruikbaar. De port behoudt de logica die bepaalt wie wanneer mag vliegen (de toestandsmachine `FlightMode`, de controle tegen de toelatingslijst voor avatars en de hooks `CanFly` / `CannotFly`) en gebruikt `SimpleHoverFlight` voor de vluchtbesturing via de assen van `CVRInput`.

## Welke functies zijn overgezet?

| Onderdeel | Overgezet? | Toelichting |
| --- | --- | --- |
| Enum `FlightMode` en toestandsmachine | Ja | Werkt hetzelfde. |
| Toelatingslijst van `AvatarDetection` | Ja | Gebruikt `Player.GetWornAvatar().GetContentId()` voor het content-ID van de avatar waar het origineel het VRChat-avatar-ID gebruikt. |
| Een onderliggend GameObject aan- of uitzetten met `SwitchFlight(bool)` | Ja | Werkt ook met `SetActive(bool)`. |
| Lift door een vleugelslag met `WingFlightPlusGlide` | Nee | Hiervoor is de handsnelheid nodig, die scripts niet kunnen uitlezen. |
| Alleen vliegen in VR | Deels | Een directe tegenhanger van `IsUserInVR()` ontbreekt. Gebruik `LocalPlayer.GetPlaySpaceOffset()` als benadering. In desktopmodus geeft die aanroep altijd `Vector3.zero` terug. In VR wijkt de verschuiving van de speelruimte af van nul, behalve als de speler precies in het middelpunt van de tracking staat. Dan blijft de waarde nul tot de speler beweegt. |
| JSON-toelatingslijst voor avatars downloaden tijdens het uitvoeren | Nee | De wereldrechten voorzien in HTTP-toegang (`HttpApiAllowed`). Als maker kun je het downloaden zelf toevoegen. |

## Aanpak van de port

Het origineel heeft drie scripts die je tijdens het uitvoeren nodig hebt (`OpenFlight.cs`, `AvatarDetection.cs`, `WingFlightPlusGlide.cs`) en daarnaast hulpscripts voor de UI, integraties en logregels. De port heeft ook drie scripts. `OpenFlight` bevat de toestandsmachine en de koppelingen en behoudt dezelfde opzet. `AvatarDetection` behoudt de openbare methode `ReevaluateFlight()` en heeft een statische `string[]` als toelatingslijst in de Inspector. `SimpleHoverFlight` neemt de plaats in van `WingFlightPlusGlide`. Het script leest `CVRInput.Movement` en de knoppen `Jump` / `Sprint`, draait de berekende snelheid volgens `LocalPlayer.CharacterController.GetRotation()` en stelt die in via `LocalPlayer.CharacterController.SetVelocity()`.

De rest is weggelaten (`PoolController`, `PlayerInfoStore`, de UI en de integratie met `CyanPlayerObjectPool`). Die onderdelen synchroniseren de spelerspools van VRChat en hebben geen direct equivalent in CVR.

## Instellen

1. Zet `OpenFlight` op een leeg hoofdobject. De schaal in de wereldruimte moet 1 zijn.
2. Zet `SimpleHoverFlight` op een onderliggend GameObject en wijs dat object toe aan `OpenFlight.wingedFlight`.
3. Zet `AvatarDetection` op een ander GameObject, koppel het aan `OpenFlight.avatarDetection` en vul `flightWhitelist` met de content-ID's van de avatars.
4. Roep `avatarDetection.ReevaluateFlight()` aan als de speler van avatar wisselt. Scripts krijgen bij zo'n wissel geen gebeurtenis, dus gebruik een knop, een timer of `OnPlayerRespawned`.

## Broncode

De scripts van de port zijn [`examples/ports/OpenFlight/OpenFlight.cs`](/assets/examples/ports/OpenFlight/OpenFlight.cs), [`examples/ports/OpenFlight/AvatarDetection.cs`](/assets/examples/ports/OpenFlight/AvatarDetection.cs) en [`examples/ports/OpenFlight/SimpleHoverFlight.cs`](/assets/examples/ports/OpenFlight/SimpleHoverFlight.cs).
