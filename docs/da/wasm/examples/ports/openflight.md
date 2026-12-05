---
title: Portering af OpenFlight
description: Mattshark89s OpenFlight (VRChat Udon) overført til CVR WASM med den oprindelige flyvetilstand og uden vingeslag baseret på håndens hastighed.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/OpenFlight/OpenFlight.cs
sourceHash: "fce75bdfb1be"
---

I OpenFlight skaber ændringer i håndens position løft. Scriptet registrerer et vingeslag og giver spilleren en impuls opad, der er proportional med håndens hastighed. CVR WASM giver ikke scripts adgang til hændernes transformer, så modellen for vingeslag kan ikke genskabes. Porteringen bevarer logikken for, hvem der kan flyve og hvornår (tilstandsmaskinen `FlightMode`, kontrollen mod avatarernes tilladelsesliste og kaldene `CanFly` / `CannotFly`). Som erstatning for vingeslag bruger den `SimpleHoverFlight`, som styres af akser fra `CVRInput`.

## Hvilke funktioner kan overføres?

| Del | Kan overføres? | Bemærkninger |
| --- | --- | --- |
| Enumtypen `FlightMode` og tilstandsmaskinen | Ja | Identisk |
| Tilladelseslisten i `AvatarDetection` | Ja | Bruger `Player.GetWornAvatar().GetContentId()` i stedet for VRChats avatar-id. |
| `SwitchFlight(bool)`, der slår et underobjekt til eller fra | Ja | Bruger `SetActive(bool)` på samme måde. |
| Løft ved vingeslag i `WingFlightPlusGlide` | Nej | Kræver håndens hastighed, som scriptet ikke kan læse. |
| Flyvning kun i VR | Delvist | Der er ingen direkte pendant til `IsUserInVR()`. `LocalPlayer.GetPlaySpaceOffset()` returnerer altid `Vector3.zero` i skrivebordstilstand, mens VR normalt giver en forskydning af spilleområdet, som ikke er nul. Brug det til at anslå, om spilleren er i VR. Står en VR-spiller præcis i sporingsområdets centrum, er forskydningen dog nul, indtil spilleren flytter sig. |
| Tilladelsesliste over avatarer i JSON, hentet under kørsel | Nej | Du kan selv tilføje det med verdenstilladelsens HTTP-indstilling (`HttpApiAllowed`). |

## Sådan er porteringen lavet

Originalen har tre scripts, der skal bruges under kørsel (`OpenFlight.cs`, `AvatarDetection.cs`, `WingFlightPlusGlide.cs`), samt kode til brugerflade, integrationer og logning. Porteringen har også tre scripts. `OpenFlight` indeholder stadig tilstandsmaskinen og forbinder delene på samme måde. `AvatarDetection` bevarer den offentlige metode `ReevaluateFlight()`, og tilladelseslisten ligger som et statisk `string[]` i Inspector. `SimpleHoverFlight` erstatter `WingFlightPlusGlide`. Scriptet læser `CVRInput.Movement` og knapperne `Jump` / `Sprint`. Det sætter hastigheden med `LocalPlayer.CharacterController.SetVelocity()` efter at have drejet hastighedsvektoren med `LocalPlayer.CharacterController.GetRotation()`.

Resten (`PoolController`, `PlayerInfoStore`, brugerfladen og integrationen med `CyanPlayerObjectPool`) er udeladt. De scripts synkroniserer VRChats puljer af spillerobjekter, som ikke har nogen direkte pendant i CVR.

## Opsætning

1. Tilføj `OpenFlight` til et tomt rodobjekt (skaleringen i verdensrummet skal være 1).
2. Tilføj `SimpleHoverFlight` til et underobjekt, og tildel underobjektet til `OpenFlight.wingedFlight`.
3. Tilføj `AvatarDetection` til et andet GameObject, tildel det til `OpenFlight.avatarDetection`, og udfyld `flightWhitelist` med avatarernes indholds-id'er.
4. Kald `avatarDetection.ReevaluateFlight()`, når spilleren skifter avatar. Scripts får ingen hændelse ved avatarskift, så kald metoden fra en knap, en timer eller `OnPlayerRespawned`.

## Kildekode

Porteringens scripts er [`examples/ports/OpenFlight/OpenFlight.cs`](/assets/examples/ports/OpenFlight/OpenFlight.cs), [`examples/ports/OpenFlight/AvatarDetection.cs`](/assets/examples/ports/OpenFlight/AvatarDetection.cs) og [`examples/ports/OpenFlight/SimpleHoverFlight.cs`](/assets/examples/ports/OpenFlight/SimpleHoverFlight.cs).
