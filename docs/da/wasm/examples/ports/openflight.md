---
title: Portering af OpenFlight
description: Portering af Mattshark89s OpenFlight (VRChat Udon) til CVR WASM med bevaret logik for flyvetilstande og udeladt flyvning med vingeslag styret af håndens hastighed.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/OpenFlight/OpenFlight.cs
sourceHash: "30be34ef9dd5"
---

I OpenFlight skabes løftet ud fra ændringer i hændernes position. Scriptet registrerer et vingeslag og giver spilleren en opadgående impuls, der er proportional med håndens hastighed. CVR WASM giver ikke scripts adgang til hændernes transformer, så denne form for flyvning kan ikke genskabes. Porteringen bevarer logikken, der afgør, hvem der kan flyve og hvornår (tilstandsmaskinen `FlightMode`, kontrollen af avataren mod en tilladelsesliste og kaldene til `CanFly` / `CannotFly`), og tilføjer erstatningen `SimpleHoverFlight`, der styres af akserne fra `CVRInput`.

## Funktioner i porteringen [#what-ports-and-what-doesnt]

| Del | Understøttelse | Bemærkninger |
| --- | --- | --- |
| Enumtypen `FlightMode` og tilstandsmaskinen | Ja | Identiske med originalen |
| Tilladelseslisten i `AvatarDetection` | Ja | Bruger `Player.GetWornAvatar().GetContentId()` i stedet for VRChats avatar-id |
| `SwitchFlight(bool)` slår et underobjekt af typen GameObject til eller fra | Ja | Samme brug af `SetActive(bool)` |
| Løft ved vingeslag i `WingFlightPlusGlide` | Nej | Kræver adgang til håndens hastighed, som scripts ikke har |
| Flyvning begrænset til VR | Delvis | Der er intet direkte modstykke til `IsUserInVR()`, men `LocalPlayer.GetPlaySpaceOffset()` returnerer altid `Vector3.zero` i skrivebordstilstand (i VR returnerer metoden en forskydning af spilleområdet, der ikke er nul). Brug det som en tilnærmet kontrol. Hvis en VR-spiller står præcis i sporingsområdets centrum, er forskydningen dog også nul, indtil spilleren flytter sig. |
| Hentning af en JSON-tilladelsesliste over avatarer under kørsel | Nej | Verdenstilladelserne omfatter HTTPS Requests, men det nuværende CCK-modul har ingen API til at foretage anmodningerne fra scripts |

## Scripts i porteringen [#port-strategy]

Originalen indeholder tre nødvendige scripts til brug under kørsel (`OpenFlight.cs`, `AvatarDetection.cs`, `WingFlightPlusGlide.cs`) samt en række hjælpefunktioner til brugerflade, integrationer og logning. Porteringen har også tre scripts. `OpenFlight` bevarer tilstandsmaskinens struktur og forbindelsen mellem delene. `AvatarDetection` bevarer den offentlige metode `ReevaluateFlight()` med tilladelseslisten som et statisk `string[]` i Inspector. `SimpleHoverFlight` erstatter `WingFlightPlusGlide`. Scriptet læser `CVRInput.Movement` og knapperne `Jump` / `Sprint`, og sætter hastigheden med `LocalPlayer.CharacterController.SetVelocity()` efter at have drejet hastighedsvektoren ud fra rotationen fra `LocalPlayer.CharacterController.GetRotation()`.

Al øvrig kode (`PoolController`, `PlayerInfoStore`, brugerfladen og integrationen med `CyanPlayerObjectPool`) er udeladt. Disse scripts synkroniserer VRChats puljer af spillerobjekter, som CVR ikke har et direkte modstykke til.

## Opsætning [#wiring]

1. Sæt `OpenFlight` på et tomt rodobjekt (skaleringen i verdensrummet skal være 1).
2. Sæt `SimpleHoverFlight` på et underordnet GameObject, og tildel det underobjekt i `OpenFlight.wingedFlight`.
3. Sæt `AvatarDetection` på et andet GameObject, tildel det i `OpenFlight.avatarDetection`, udfyld `flightWhitelist` med avatarernes indholds-id'er, og træk objektet med `OpenFlight` ind i feltet Open Flight på `AvatarDetection`, da `ReevaluateFlight` ikke gør noget, mens feltet er tomt.
4. Kald `avatarDetection.ReevaluateFlight()`, når spilleren skifter avatar. Scripts modtager ingen hændelse ved avatarskift, så kald metoden fra en knap, en timer eller `OnPlayerRespawned`.

## Afprøvning [#test-it]

OpenFlight er et verdensscript og tillader kun flyvning i VR. Ved opstart tolker scriptet en forskydning af spilleområdet på nul som skrivebordstilstand og skifter sig selv til Off, hvorefter `ReevaluateFlight` ikke ændrer noget. Til en Build & Test i skrivebordstilstand skal du først sætte flueben i Ignore VR Check på `OpenFlight`. Tag derefter en avatar på, hvis indholds-id står i `flightWhitelist`, og kald `ReevaluateFlight` (f.eks. fra en knap). Flyvning aktiveres, og hoppe- og sprintknapperne bevæger dig op og ned, mens bevægelsestasterne styrer retningen. Skift til en avatar, der ikke står på listen, og kald `ReevaluateFlight` igen. Flyvning deaktiveres.

## Kildekode [#source]

Porteringens scripts er [`examples/ports/OpenFlight/OpenFlight.cs`](/assets/examples/ports/OpenFlight/OpenFlight.cs), [`examples/ports/OpenFlight/AvatarDetection.cs`](/assets/examples/ports/OpenFlight/AvatarDetection.cs) og [`examples/ports/OpenFlight/SimpleHoverFlight.cs`](/assets/examples/ports/OpenFlight/SimpleHoverFlight.cs).
