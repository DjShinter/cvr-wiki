---
title: OpenFlight-port
description: De CVR WASM-port van OpenFlight van Mattshark89 (VRChat Udon) behoudt de logica voor vliegmodi en laat de op handsnelheid gebaseerde vleugelslagen weg.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/OpenFlight/OpenFlight.cs
sourceHash: "fce75bdfb1be"
---

OpenFlight gebruikt de verplaatsing van de handen om de lift te bepalen. Zodra het script een vleugelslag herkent, geeft het de speler een opwaartse impuls die evenredig is aan de snelheid van de handen. Omdat CVR WASM scripts geen toegang geeft tot handtransforms, is die manier van vliegen niet over te nemen. De port behoudt wel de logica die bepaalt wie wanneer mag vliegen, met de toestandsmachine `FlightMode`, de controle op de toelatingslijst voor avatars en de methoden `CanFly` / `CannotFly`. Als vervanging voor de vliegtechniek met vleugelslagen gebruikt de port `SimpleHoverFlight`, dat de vlucht aanstuurt via de assen van `CVRInput`.

## Ondersteuning per onderdeel [#what-ports-and-what-doesnt]

| Onderdeel | Beschikbaarheid in de port | Toelichting |
| --- | --- | --- |
| Enum `FlightMode` en toestandsmachine | Ja | Ongewijzigd overgenomen. |
| Toelatingslijst van `AvatarDetection` | Ja | De port gebruikt het content-ID uit `Player.GetWornAvatar().GetContentId()` in plaats van het avatar-ID van VRChat. |
| Een onderliggend GameObject aan- of uitzetten met `SwitchFlight(bool)` | Ja | De aanroep naar `SetActive(bool)` werkt op dezelfde manier. |
| Lift door vleugelslagen met `WingFlightPlusGlide` | Nee | Deze functie heeft de handsnelheid nodig, die scripts niet kunnen uitlezen. |
| Vliegen uitsluitend in VR | Deels | Voor `IsUserInVR()` is er geen directe tegenhanger. Gebruik `LocalPlayer.GetPlaySpaceOffset()` als aanwijzing dat de speler in VR speelt. In desktopmodus geeft deze methode altijd `Vector3.zero` terug, terwijl de verschuiving van de speelruimte in VR doorgaans van nul afwijkt. Staat een VR-speler precies op het nulpunt van de tracking, dan blijft de waarde ook in VR nul totdat de speler beweegt. |
| JSON-toelatingslijst voor avatars downloaden tijdens het uitvoeren | Nee | De wereldrechten bevatten een optie voor HTTP-toegang (`HttpApiAllowed`). Het downloaden zelf is aan de maker. |

## Opbouw van de port [#port-strategy]

Het origineel bevat drie scripts die nodig zijn tijdens het uitvoeren (`OpenFlight.cs`, `AvatarDetection.cs`, `WingFlightPlusGlide.cs`), aangevuld met hulpscripts voor de UI, integraties en logregistratie. De port bestaat eveneens uit drie scripts. `OpenFlight` bevat de toestandsmachine en de koppelingen en is in opzet gelijk aan het origineel. `AvatarDetection` behoudt de openbare methode `ReevaluateFlight()` en gebruikt een statische `string[]` als toelatingslijst in de Inspector. `SimpleHoverFlight` vervangt `WingFlightPlusGlide`. Het leest `CVRInput.Movement` en de knoppen `Jump` / `Sprint` uit, draait de berekende snelheidsvector op basis van `LocalPlayer.CharacterController.GetRotation()` en stelt de snelheid in via `LocalPlayer.CharacterController.SetVelocity()`.

De overige onderdelen (`PoolController`, `PlayerInfoStore`, de UI en de integratie met `CyanPlayerObjectPool`) ontbreken in de port, omdat ze de spelerspools van VRChat synchroniseren en daarvoor in CVR geen directe tegenhanger bestaat.

## Configuratie van de vliegfunctie [#wiring]

1. Voeg `OpenFlight` toe aan een leeg hoofdobject waarvan de schaal in het wereldcoördinatenstelsel 1 is.
2. Voeg `SimpleHoverFlight` toe aan een onderliggend GameObject en wijs dat object toe aan `OpenFlight.wingedFlight`.
3. Voeg `AvatarDetection` toe aan een ander GameObject, wijs de component toe aan `OpenFlight.avatarDetection` en vul `flightWhitelist` met de content-ID's van de avatars.
4. Roep `avatarDetection.ReevaluateFlight()` aan wanneer de speler van avatar wisselt. Omdat scripts bij een avatarwissel geen gebeurtenis ontvangen, kan die aanroep worden gekoppeld aan een knop, een timer of `OnPlayerRespawned`.

## Broncode [#source]

De port gebruikt de scripts [`examples/ports/OpenFlight/OpenFlight.cs`](/assets/examples/ports/OpenFlight/OpenFlight.cs), [`examples/ports/OpenFlight/AvatarDetection.cs`](/assets/examples/ports/OpenFlight/AvatarDetection.cs) en [`examples/ports/OpenFlight/SimpleHoverFlight.cs`](/assets/examples/ports/OpenFlight/SimpleHoverFlight.cs).
