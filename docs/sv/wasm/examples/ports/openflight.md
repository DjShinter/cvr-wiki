---
title: Portering av OpenFlight
description: Mattshark89s OpenFlight för VRChat Udon, porterad till CVR WASM med bibehållen logik för flyglägen. Modellen som beräknar vingslagens lyftkraft utifrån handens fart ingår inte.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/OpenFlight/OpenFlight.cs
sourceHash: "fce75bdfb1be"
---

OpenFlight känner av vingslag genom att mäta hur handens position förändras. När skriptet registrerar ett vingslag ger det spelaren en impuls uppåt som är proportionell mot handens fart. Eftersom CVR WASM inte ger skript tillgång till händernas transformkomponenter går det inte att återskapa den flygmodellen. Porteringen behåller den logik som avgör vem som får flyga och när, alltså tillståndsmaskinen `FlightMode`, kontrollen mot listan över tillåtna avatarer och anropen `CanFly` och `CannotFly`. Själva flygningen hanteras av ersättningsskriptet `SimpleHoverFlight`, som styrs med axlarna i `CVRInput`.

## Stöd för originalets funktioner [#what-ports-and-what-doesnt]

| Del | Stöd i porteringen | Kommentar |
| --- | --- | --- |
| Uppräkningstypen `FlightMode` och tillståndsmaskinen | Ja | Oförändrat beteende |
| Lista över tillåtna avatarer i `AvatarDetection` | Ja | Avatarens VRChat-ID ersätts av innehålls-ID:t från `Player.GetWornAvatar().GetContentId()`. |
| `SwitchFlight(bool)` för aktivering och inaktivering av ett barnobjekt | Ja | Barnobjektet växlas på samma sätt med `SetActive(bool)`. |
| Lyftkraft från vingslag i `WingFlightPlusGlide` | Nej | Modellen kräver handens hastighet, som inte är tillgänglig för skript. |
| Flygning enbart i VR | Delvis | `IsUserInVR()` saknar en direkt motsvarighet. Eftersom `LocalPlayer.GetPlaySpaceOffset()` alltid returnerar `Vector3.zero` i skrivbordsläge och normalt en förskjutning av spelytan skild från noll i VR, kan värdet ge en indikation på vilket läge som används. En VR-spelare som står exakt i spårningens centrum får också värdet noll tills spelaren rör sig. |
| Lista över tillåtna avatarer som hämtas i JSON-format vid körning | Nej | Hämtningen lämnas åt skaparen. Världsbehörigheterna omfattar HTTP-flaggan `HttpApiAllowed`. |

## Anpassningar för CVR WASM [#port-strategy]

Originalet innehåller tre skript som behövs vid körning (`OpenFlight.cs`, `AvatarDetection.cs` och `WingFlightPlusGlide.cs`) samt ett antal hjälpskript för gränssnitt, integration och loggning. Även porteringen består av tre skript. `OpenFlight` behåller tillståndsmaskinens och kopplingarnas struktur. `AvatarDetection` har kvar den publika metoden `ReevaluateFlight()` och använder en statisk `string[]` i Inspector för listan över tillåtna avatarer. Ersättaren `SimpleHoverFlight` tar över efter `WingFlightPlusGlide` och läser `CVRInput.Movement` samt knapparna `Jump` och `Sprint`. Skriptet använder `LocalPlayer.CharacterController.SetVelocity()` för att sätta hastigheten efter att ha roterat hastighetsvektorn enligt `LocalPlayer.CharacterController.GetRotation()`.

Övriga delar (`PoolController`, `PlayerInfoStore`, gränssnittet och integrationen med `CyanPlayerObjectPool`) har utelämnats eftersom de finns för att synkronisera spelarpooler i VRChat och saknar direkta motsvarigheter i CVR.

## Koppling mellan komponenter [#wiring]

1. Lägg komponenten `OpenFlight` på ett tomt rotobjekt. Rotobjektets skala i världskoordinater måste vara 1.
2. Lägg komponenten `SimpleHoverFlight` på ett GameObject som är barn till rotobjektet och tilldela barnobjektet till fältet `OpenFlight.wingedFlight`.
3. Lägg komponenten `AvatarDetection` på ett annat GameObject, koppla komponenten till `OpenFlight.avatarDetection` och ange de tillåtna avatarernas innehålls-ID:n i `flightWhitelist`.
4. Anropa `avatarDetection.ReevaluateFlight()` när spelaren byter avatar. Eftersom skript inte får någon händelse när avataren byts kan anropet göras från en knapp, en timer eller `OnPlayerRespawned`.

## Källkod [#source]

Porteringen består av skripten [`examples/ports/OpenFlight/OpenFlight.cs`](/assets/examples/ports/OpenFlight/OpenFlight.cs), [`examples/ports/OpenFlight/AvatarDetection.cs`](/assets/examples/ports/OpenFlight/AvatarDetection.cs) och [`examples/ports/OpenFlight/SimpleHoverFlight.cs`](/assets/examples/ports/OpenFlight/SimpleHoverFlight.cs).
