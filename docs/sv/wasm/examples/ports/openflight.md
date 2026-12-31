---
title: Portering av OpenFlight
description: Mattshark89s OpenFlight för VRChat Udon, porterad till CVR WASM med bibehållen logik för flyglägen, utan modellen för vingslag baserad på handens hastighet.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/OpenFlight/OpenFlight.cs
sourceHash: "30be34ef9dd5"
---

I OpenFlight beräknas lyftkraften utifrån förändringar i handens position. Skriptet känner av vingslag och ger spelaren en impuls uppåt som är proportionell mot handens fart. CVR WASM ger inte skript åtkomst till händernas transformkomponenter, så den flygmodellen går inte att återskapa. Porteringen behåller logiken som avgör vem som kan flyga och när (tillståndsmaskinen `FlightMode`, kontrollen mot listan över tillåtna avatarer och anropen `CanFly` och `CannotFly`) och lägger till ersättningsskriptet `SimpleHoverFlight`, som styrs av axlarna i `CVRInput`.

## Stöd för originalets funktioner [#what-ports-and-what-doesnt]

| Del | Stöd i porteringen | Kommentar |
| --- | --- | --- |
| Uppräkningstypen `FlightMode` och tillståndsmaskinen | Ja | Identiskt beteende |
| Lista över tillåtna avatarer i `AvatarDetection` | Ja | Använder `Player.GetWornAvatar().GetContentId()` i stället för avatarens VRChat-ID. |
| `SwitchFlight(bool)` för aktivering och inaktivering av ett barnobjekt | Ja | Samma användning av `SetActive(bool)` |
| Lyftkraft från vingslag i `WingFlightPlusGlide` | Nej | Kräver handens hastighet, som inte är tillgänglig. |
| Flygning enbart i VR | Delvis | En direkt motsvarighet till `IsUserInVR()` saknas, men `LocalPlayer.GetPlaySpaceOffset()` returnerar alltid `Vector3.zero` i skrivbordsläge (i VR returneras en förskjutning av spelytan som är skild från noll). Värdet används därför som en uppskattning av spelläget. Även en VR-spelare som befinner sig precis i spårningens centrum får värdet noll tills spelaren rör sig. |
| Lista över tillåtna avatarer som hämtas i JSON-format vid körning | Nej | Bland världsbehörigheterna finns HTTPS Requests, men den aktuella CCK-modulen saknar API för att göra sådana anrop från skript. |

## Anpassningar för CVR WASM [#port-strategy]

Originalet innehåller tre skript som krävs vid körning (`OpenFlight.cs`, `AvatarDetection.cs`, `WingFlightPlusGlide.cs`) samt flera hjälpskript för gränssnitt, integration och loggning. Porteringen består också av tre skript. `OpenFlight` behåller strukturen för tillståndsmaskinen och kopplingarna. `AvatarDetection` har kvar den publika metoden `ReevaluateFlight()`, med listan över tillåtna avatarer som en statisk `string[]` i Inspector. `SimpleHoverFlight` ersätter `WingFlightPlusGlide`. Skriptet läser `CVRInput.Movement` och knapparna `Jump` och `Sprint` och anger hastigheten med `LocalPlayer.CharacterController.SetVelocity()` efter att ha roterat hastighetsvektorn enligt `LocalPlayer.CharacterController.GetRotation()`.

Övriga delar (`PoolController`, `PlayerInfoStore`, gränssnittsskripten och integrationen med `CyanPlayerObjectPool`) har utelämnats. De skripten hanterar synkronisering av spelarpooler i VRChat och saknar direkta motsvarigheter i CVR.

## Koppling mellan komponenter [#wiring]

1. Lägg till `OpenFlight` på ett tomt rotobjekt (skalan i världskoordinater måste vara 1).
2. Lägg till `SimpleHoverFlight` på ett GameObject som är barn till rotobjektet och tilldela barnobjektet till `OpenFlight.wingedFlight`.
3. Lägg till `AvatarDetection` på ett annat GameObject och koppla komponenten till `OpenFlight.avatarDetection`. Fyll `flightWhitelist` med avatarernas innehålls-ID:n och dra objektet med `OpenFlight` till fältet Open Flight i `AvatarDetection`, eftersom `ReevaluateFlight` inte får någon effekt så länge fältet är tomt.
4. Anropa `avatarDetection.ReevaluateFlight()` när spelaren byter avatar. Skript får ingen händelse när avataren byts, så gör anropet från en knapp, en timer eller `OnPlayerRespawned`.

## Testning [#test-it]

OpenFlight är ett världsskript som bara tillåter flygning i VR. Vid start tolkar skriptet en förskjutning av spelytan på noll som skrivbordsläge och växlar till Off. Därefter får `ReevaluateFlight` ingen effekt. Markera först Ignore VR Check på `OpenFlight` för att testa i skrivbordsläge med Build & Test. Ta sedan på en avatar vars innehålls-ID finns i `flightWhitelist` och anropa `ReevaluateFlight` (exempelvis från en knapp). Flygning aktiveras och knapparna för hopp och sprint flyttar spelaren uppåt respektive nedåt, medan rörelseknapparna styr riktningen. Byt till en avatar som saknas i listan och anropa `ReevaluateFlight` igen, så stängs flygningen av.

## Källkod [#source]

Porteringen består av skripten [`examples/ports/OpenFlight/OpenFlight.cs`](/assets/examples/ports/OpenFlight/OpenFlight.cs), [`examples/ports/OpenFlight/AvatarDetection.cs`](/assets/examples/ports/OpenFlight/AvatarDetection.cs) och [`examples/ports/OpenFlight/SimpleHoverFlight.cs`](/assets/examples/ports/OpenFlight/SimpleHoverFlight.cs).
