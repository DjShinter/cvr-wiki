---
title: OpenFlight-port
description: Een port van OpenFlight van Mattshark89 (VRChat Udon) naar CVR WASM die de logica voor vliegmodi behoudt en de op handsnelheid gebaseerde vleugelslagen weglaat.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/OpenFlight/OpenFlight.cs
sourceHash: "30be34ef9dd5"
---

In OpenFlight bepaalt de verandering van de handposities de lift. Het script herkent een vleugelslag en geeft de speler een opwaartse impuls die evenredig is aan de snelheid van de handen. CVR WASM geeft scripts geen toegang tot handtransforms, waardoor dit model voor vleugelslagen niet is over te nemen. De port behoudt de logica die bepaalt wie wanneer mag vliegen (de toestandsmachine `FlightMode`, de controle op de toelatingslijst voor avatars en de aanroeppunten `CanFly` / `CannotFly`) en voegt als alternatief `SimpleHoverFlight` toe, aangestuurd door de assen van `CVRInput`.

## Ondersteuning per onderdeel [#what-ports-and-what-doesnt]

| Onderdeel | Beschikbaarheid in de port | Toelichting |
| --- | --- | --- |
| Enum `FlightMode` en toestandsmachine | Ja | Identiek |
| Toelatingslijst van `AvatarDetection` | Ja | Gebruikt `Player.GetWornAvatar().GetContentId()` in plaats van het avatar-ID van VRChat |
| Een onderliggend GameObject aan- of uitzetten met `SwitchFlight(bool)` | Ja | Dezelfde werkwijze met `SetActive(bool)` |
| Lift door vleugelslagen in `WingFlightPlusGlide` | Nee | Vereist handsnelheid, die niet beschikbaar is |
| Vliegen uitsluitend in VR | Deels | Er is geen direct equivalent van `IsUserInVR()`, maar `LocalPlayer.GetPlaySpaceOffset()` geeft in desktopmodus altijd `Vector3.zero` terug (in VR wijkt de verschuiving van de speelruimte af van nul). Gebruik dit als indicatie. Uitzondering: bij een VR-speler die precies op het middelpunt van de tracking staat, blijft de waarde ook nul totdat de speler beweegt. |
| Downloaden van een JSON-toelatingslijst voor avatars tijdens het uitvoeren | Nee | De wereldrechten bevatten het recht HTTPS Requests, maar de huidige CCK-module biedt scripts geen API voor het uitvoeren van de verzoeken |

## Opbouw van de port [#port-strategy]

Het origineel bevat drie scripts die nodig zijn tijdens het uitvoeren (`OpenFlight.cs`, `AvatarDetection.cs`, `WingFlightPlusGlide.cs`) en diverse hulpscripts voor de UI, integraties en logregistratie. De port bevat ook drie scripts. `OpenFlight` bevat de toestandsmachine en de koppelingen, die in opzet gelijk zijn gebleven. `AvatarDetection` behoudt de openbare methode `ReevaluateFlight()`, met de toelatingslijst als statische `string[]` in de Inspector. `SimpleHoverFlight` vervangt `WingFlightPlusGlide`: het script leest `CVRInput.Movement` en de knoppen `Jump` / `Sprint` uit en stelt met `LocalPlayer.CharacterController.SetVelocity()` de snelheidsvector in, gedraaid volgens `LocalPlayer.CharacterController.GetRotation()`.

De overige onderdelen (`PoolController`, `PlayerInfoStore`, de UI en de integratie met `CyanPlayerObjectPool`) ontbreken in de port. Die scripts synchroniseren de spelerspools van VRChat en hebben geen directe tegenhanger in CVR.

## Configuratie van de vliegfunctie [#wiring]

1. Voeg `OpenFlight` toe aan een leeg hoofdobject (de schaal in het wereldcoördinatenstelsel moet 1 zijn).
2. Voeg `SimpleHoverFlight` toe aan een onderliggend GameObject en wijs dat object toe aan `OpenFlight.wingedFlight`.
3. Voeg `AvatarDetection` toe aan een ander GameObject, koppel de component aan `OpenFlight.avatarDetection`, vul `flightWhitelist` met de content-ID's van de avatars en sleep het object met `OpenFlight` naar het veld Open Flight van `AvatarDetection`, omdat `ReevaluateFlight` niets doet zolang dat veld leeg is.
4. Roep `avatarDetection.ReevaluateFlight()` aan wanneer de speler van avatar wisselt. Scripts ontvangen geen gebeurtenis bij een avatarwissel. Koppel de aanroep daarom aan een knop, een timer of `OnPlayerRespawned`.

## Testen [#test-it]

OpenFlight is een wereldscript en staat alleen vliegen in VR toe. Bij het starten interpreteert het script een verschuiving van de speelruimte van nul als desktopmodus en schakelt het zichzelf op Off. `ReevaluateFlight` verandert dan niets. Vink voor een Build & Test in desktopmodus eerst Ignore VR Check aan bij `OpenFlight`. Draag vervolgens een avatar waarvan het content-ID in `flightWhitelist` staat en roep `ReevaluateFlight` aan (bijvoorbeeld vanaf een knop). De vliegfunctie gaat aan. Met de spring- en sprintknop beweegt de speler omhoog en omlaag, en met de bewegingstoetsen bepaalt de speler de richting. Wissel naar een avatar die niet op de lijst staat en roep `ReevaluateFlight` opnieuw aan. De vliegfunctie gaat uit.

## Broncode [#source]

De scripts van de port zijn [`examples/ports/OpenFlight/OpenFlight.cs`](/assets/examples/ports/OpenFlight/OpenFlight.cs), [`examples/ports/OpenFlight/AvatarDetection.cs`](/assets/examples/ports/OpenFlight/AvatarDetection.cs) en [`examples/ports/OpenFlight/SimpleHoverFlight.cs`](/assets/examples/ports/OpenFlight/SimpleHoverFlight.cs).
