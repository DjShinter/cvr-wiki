---
title: Portering av OpenFlight
description: Mattshark89s OpenFlight (VRChat Udon) porterad till CVR WASM med flyglägeslogiken kvar och vingslagen baserade på handens hastighet utelämnade.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/OpenFlight/OpenFlight.cs
sourceHash: "fce75bdfb1be"
---

I OpenFlight kommer lyftkraften från förändringar i handens position. Skriptet känner av ett vingslag och ger en impuls uppåt som är proportionell mot handens fart. CVR WASM ger inte skript åtkomst till händernas transformkomponenter, så den typen av vingslag går inte att återskapa. Porteringen behåller logiken som avgör vem som får flyga och när. Den består av tillståndsmaskinen `FlightMode`, kontrollen mot listan över tillåtna avatarer samt anropen `CanFly` / `CannotFly`. Porteringen lägger till `SimpleHoverFlight`, som styrs med axlarna i `CVRInput`.

## Vad går att portera?

| Del | Går att portera? | Kommentar |
| --- | --- | --- |
| Uppräkningstypen `FlightMode` och tillståndsmaskinen | Ja | Identiskt beteende |
| Listan över tillåtna avatarer i `AvatarDetection` | Ja | Använder `Player.GetWornAvatar().GetContentId()` i stället för avatarens VRChat-ID. |
| `SwitchFlight(bool)` som växlar ett underordnat spelobjekt | Ja | Samma lösning med `SetActive(bool)`. |
| Lyftkraft från vingslag i `WingFlightPlusGlide` | Nej | Kräver handens hastighet, som skripten saknar åtkomst till. |
| Flygning enbart i VR | Delvis | Det finns ingen direkt motsvarighet till `IsUserInVR()`. `LocalPlayer.GetPlaySpaceOffset()` returnerar alltid `Vector3.zero` i skrivbordsläge. I VR är spelytans förskjutning normalt skild från noll, så du kan använda värdet som en ledtråd. Om spelaren står exakt i spårningens centrum blir värdet också noll tills spelaren rör sig. |
| Lista över tillåtna avatarer i JSON som hämtas vid körtid | Nej | Världsbehörigheterna har en HTTP-flagga (`HttpApiAllowed`). Du får själv lägga till hämtningen. |

## Så fungerar porteringen

Originalet innehåller tre skript som du behöver vid körtid (`OpenFlight.cs`, `AvatarDetection.cs`, `WingFlightPlusGlide.cs`) samt hjälpfunktioner för gränssnitt, integration och loggning. Porteringen har också tre skript. `OpenFlight` har kvar samma tillståndsmaskin och kopplingar. `AvatarDetection` behåller den publika metoden `ReevaluateFlight()` och anger listan över tillåtna avatarer som en statisk `string[]` i Inspector. `SimpleHoverFlight` ersätter `WingFlightPlusGlide` och läser `CVRInput.Movement` samt knapparna `Jump` / `Sprint`. Det använder `LocalPlayer.CharacterController.SetVelocity()` för att sätta hastigheten efter att ha vridit den enligt `LocalPlayer.CharacterController.GetRotation()`.

Resten har utelämnats (`PoolController`, `PlayerInfoStore`, gränssnittet och integrationen med `CyanPlayerObjectPool`). De skripten synkroniserar VRChats spelarpooler och saknar en direkt motsvarighet i CVR.

## Koppla komponenterna

1. Lägg `OpenFlight` på ett tomt rotobjekt (skalan i världskoordinater måste vara 1).
2. Lägg `SimpleHoverFlight` på ett barnobjekt av typen GameObject och tilldela det objektet till `OpenFlight.wingedFlight`.
3. Lägg `AvatarDetection` på ett annat GameObject, koppla det till `OpenFlight.avatarDetection` och fyll `flightWhitelist` med avatarernas innehålls-ID:n.
4. Anropa `avatarDetection.ReevaluateFlight()` när spelaren byter avatar. Skript får ingen händelse vid avatarbyte, så anropa metoden från en knapp, en timer eller `OnPlayerRespawned`.

## Källkod

Skripten finns i [`examples/ports/OpenFlight/OpenFlight.cs`](/assets/examples/ports/OpenFlight/OpenFlight.cs), [`examples/ports/OpenFlight/AvatarDetection.cs`](/assets/examples/ports/OpenFlight/AvatarDetection.cs) och [`examples/ports/OpenFlight/SimpleHoverFlight.cs`](/assets/examples/ports/OpenFlight/SimpleHoverFlight.cs).
