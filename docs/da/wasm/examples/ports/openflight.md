---
title: Portering af OpenFlight
description: Porteringen af Mattshark89s OpenFlight (VRChat Udon) til CVR WASM bevarer logikken for flyvetilstande og udelader flyvning med vingeslag styret af håndens hastighed.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/OpenFlight/OpenFlight.cs
sourceHash: "fce75bdfb1be"
---

OpenFlight registrerer vingeslag ud fra ændringer i håndens position og giver spilleren en impuls opad, der er proportional med håndens hastighed. CVR WASM giver ikke scripts adgang til hændernes transformer, så den form for flyvning kan ikke genskabes. Porteringen bevarer logikken for, hvem der kan flyve og hvornår, med tilstandsmaskinen `FlightMode`, kontrollen af avataren mod en tilladelsesliste og kaldene til `CanFly` / `CannotFly`. Selve flyvningen styres i stedet af `SimpleHoverFlight`, der bruger akserne fra `CVRInput`.

## Funktioner i porteringen [#what-ports-and-what-doesnt]

| Del | Understøttelse | Bemærkninger |
| --- | --- | --- |
| Enumtypen `FlightMode` og tilstandsmaskinen | Understøttet | Begge dele er overført uden ændringer. |
| Tilladelseslisten i `AvatarDetection` | Understøttet | I CVR bruger scriptet `Player.GetWornAvatar().GetContentId()` til at slå avataren op på listen i stedet for at bruge VRChats avatar-id. |
| Til- og frakobling af et underobjekt via `SwitchFlight(bool)` | Understøttet | Scriptet kalder `SetActive(bool)` på samme måde som originalen. |
| Løft ved vingeslag i `WingFlightPlusGlide` | Udeladt | Beregningen kræver adgang til håndens hastighed, som CVR WASM ikke giver scriptet. |
| Flyvning begrænset til VR | Delvist understøttet | CVR WASM har ingen funktion, der svarer direkte til `IsUserInVR()`. Metoden `LocalPlayer.GetPlaySpaceOffset()` returnerer altid `Vector3.zero` i skrivebordstilstand, så en forskydning af spilleområdet, der ikke er nul, kan bruges som tegn på, at spilleren er i VR. Står en VR-spiller præcis i sporingsområdets centrum, er forskydningen dog også nul, indtil spilleren flytter sig. |
| Hentning af en JSON-tilladelsesliste over avatarer under kørsel | Udeladt | Verdenstilladelserne omfatter en HTTP-indstilling (`HttpApiAllowed`), som du kan bruge, hvis du selv vil tilføje funktionen. |

## Scripts i porteringen [#port-strategy]

Originalen bruger tre scripts under kørsel (`OpenFlight.cs`, `AvatarDetection.cs`, `WingFlightPlusGlide.cs`) og har desuden hjælpekode til brugerflade, integrationer og logning. Porteringen består også af tre scripts. `OpenFlight` bevarer tilstandsmaskinen og forbinder de øvrige dele efter samme mønster. I `AvatarDetection` bruges den offentlige metode `ReevaluateFlight()` stadig til at kontrollere avataren igen, og tilladelseslisten angives som et statisk `string[]` i Inspector. `SimpleHoverFlight` erstatter `WingFlightPlusGlide` og læser `CVRInput.Movement` samt knapperne `Jump` / `Sprint`. Scriptet sætter hastigheden med `LocalPlayer.CharacterController.SetVelocity()` efter at have drejet hastighedsvektoren ud fra rotationen fra `LocalPlayer.CharacterController.GetRotation()`.

Den øvrige kode (`PoolController`, `PlayerInfoStore`, brugerfladen og integrationen med `CyanPlayerObjectPool`) er udeladt, fordi den synkroniserer VRChats puljer af spillerobjekter, som CVR ikke har et direkte modstykke til.

## Opsætning [#wiring]

1. Sæt `OpenFlight` på et tomt rodobjekt med skalering 1 i verdensrummet.
2. Sæt `SimpleHoverFlight` på et underobjekt, og træk underobjektet til feltet `OpenFlight.wingedFlight`.
3. Sæt `AvatarDetection` på et andet GameObject, tildel komponenten i `OpenFlight.avatarDetection`, og angiv indholds-id'erne for de tilladte avatarer i `flightWhitelist`.
4. Kald `avatarDetection.ReevaluateFlight()`, når spilleren skifter avatar. Spillet udløser ingen scripthændelse ved avatarskift, så brug en knap, en timer eller `OnPlayerRespawned` til at kalde metoden.

## Kildekode [#source]

Porteringen fordeler styringen af flyvetilstande, kontrollen af avatarer og selve flyvningen på [`examples/ports/OpenFlight/OpenFlight.cs`](/assets/examples/ports/OpenFlight/OpenFlight.cs), [`examples/ports/OpenFlight/AvatarDetection.cs`](/assets/examples/ports/OpenFlight/AvatarDetection.cs) og [`examples/ports/OpenFlight/SimpleHoverFlight.cs`](/assets/examples/ports/OpenFlight/SimpleHoverFlight.cs).
