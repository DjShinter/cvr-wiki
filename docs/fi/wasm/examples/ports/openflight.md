---
title: OpenFlight-sovitus
description: Mattshark89:n OpenFlightin (VRChat Udon) CVR WASM -sovitus säilyttää lentotilojen logiikan ja jättää pois käsien nopeuteen perustuvan siiveniskumallin.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/OpenFlight/OpenFlight.cs
sourceHash: "30be34ef9dd5"
---

OpenFlightissa noste syntyy käsien sijainnin muutoksista. Skripti tunnistaa siiveniskun ja antaa ylöspäin suuntautuvan impulssin, jonka voimakkuus on verrannollinen käden nopeuteen. CVR WASM -skripteillä ei ole pääsyä käsien Transform-komponentteihin, joten tätä lentomallia ei voi toteuttaa. Sovitus säilyttää logiikan, joka määrää, kuka voi lentää ja milloin (`FlightMode`-tilakone, sallittujen avatarien tunnistus sekä `CanFly`- ja `CannotFly`-kytkentäkohdat), ja lisää korvaavan `SimpleHoverFlight`-skriptin, jota ohjataan `CVRInput`-akseleilla.

## Sovituksen kattavuus [#what-ports-and-what-doesnt]

| Osa | Toimivuus sovituksessa | Huomioita |
| --- | --- | --- |
| `FlightMode`-luettelotyyppi ja tilakone | Kyllä | Sama toteutus |
| `AvatarDetection`-komponentin sallittujen avatarien luettelo | Kyllä | VRChatin avataritunnisteen tilalla on `Player.GetWornAvatar().GetContentId()` |
| Lapsiobjektin tilan vaihtaminen metodilla `SwitchFlight(bool)` | Kyllä | Sama `SetActive(bool)`-toteutustapa |
| `WingFlightPlusGlide`-komponentin siiveniskuista syntyvä noste | Ei | Edellyttää käden nopeutta, jota skripti ei saa luettua. |
| Lentäminen vain VR-tilassa | Osittain | Kutsulle `IsUserInVR()` ei ole suoraa vastinetta, mutta `LocalPlayer.GetPlaySpaceOffset()` palauttaa työpöytätilassa aina arvon `Vector3.zero` (VR-tilassa nollasta poikkeavan pelialueen siirtymän). Päättele tila tämän perusteella. Poikkeuksena täsmälleen seuranta-alueen keskellä olevan VR-pelaajan arvo on myös nolla, kunnes hän liikkuu. |
| Ajonaikaisesti ladattava sallittujen avatarien JSON-luettelo | Ei | Maailman käyttöoikeuksiin kuuluu HTTPS Requests, mutta nykyisessä CCK-moduulissa ei ole rajapintaa pyyntöjen tekemiseen skripteistä. |

## Sovituksen toteutus [#port-strategy]

Alkuperäinen paketti sisältää kolme ajonaikaista skriptiä (`OpenFlight.cs`, `AvatarDetection.cs`, `WingFlightPlusGlide.cs`) sekä lukuisia käyttöliittymän, integraatioiden ja lokituksen apuskriptejä. Sovituksessakin on kolme skriptiä. `OpenFlight` sisältää tilakoneen ja kytkennät alkuperäisessä rakenteessaan. `AvatarDetection` säilyttää julkisen metodin `ReevaluateFlight()`, ja sallittujen avatarien luettelo määritetään Inspectorissa staattisena `string[]`-taulukkona. `SimpleHoverFlight` korvaa skriptin `WingFlightPlusGlide`. Se lukee arvon `CVRInput.Movement` sekä painikkeiden `Jump` ja `Sprint` tilan ja asettaa metodilla `LocalPlayer.CharacterController.SetVelocity()` nopeuden, jonka suunta on kierretty metodin `LocalPlayer.CharacterController.GetRotation()` palauttaman arvon mukaan.

Muut osat (`PoolController`, `PlayerInfoStore`, käyttöliittymä ja `CyanPlayerObjectPool`-integraatio) jätetään pois. Nämä skriptit synkronoivat VRChatin pelaajavarantoja, joille ei ole suoraa vastinetta CVR:ssä.

## Kytkentä [#wiring]

1. Lisää `OpenFlight` tyhjään juuriobjektiin (mittakaavan maailmakoordinaatistossa on oltava 1).
2. Lisää `SimpleHoverFlight` GameObject-lapsiobjektiin ja aseta tämä lapsiobjekti kenttään `OpenFlight.wingedFlight`.
3. Lisää `AvatarDetection` toiseen GameObjectiin, kytke se kenttään `OpenFlight.avatarDetection` ja täytä `flightWhitelist` avatarien sisältötunnisteilla. Vedä `OpenFlight`-objekti komponentin `AvatarDetection` Open Flight -kenttään, sillä `ReevaluateFlight` ei tee mitään kentän ollessa tyhjä.
4. Kutsu metodia `avatarDetection.ReevaluateFlight()` pelaajan vaihtaessa avataria. Skriptit eivät saa avatarin vaihtotapahtumaa, joten kytke kutsu painikkeeseen, ajastimeen tai tapahtumaan `OnPlayerRespawned`.

## Testaus [#test-it]

OpenFlight on maailmaskripti, joka sallii lentämisen vain VR-tilassa. Käynnistyessään se tulkitsee pelialueen nollasiirtymän työpöytätilaksi ja vaihtaa tilaan Off, jolloin `ReevaluateFlight` ei muuta mitään. Ota työpöytätilassa tehtävää Build & Test -testiä varten ensin käyttöön komponentin `OpenFlight` Ignore VR Check -valinta. Ota sitten käyttöön avatar, jonka sisältötunniste on luettelossa `flightWhitelist`, ja kutsu metodia `ReevaluateFlight` esimerkiksi painikkeella. Lentotila kytkeytyy päälle. Hyppy- ja juoksupainikkeilla liikutaan ylös ja alas, ja liikkumisnäppäimillä ohjataan suuntaa. Vaihda avatariin, joka ei ole luettelossa, ja kutsu uudestaan metodia `ReevaluateFlight`, jolloin lentotila kytkeytyy pois.

## Lähdekoodi [#source]

Sovituksen skriptit ovat tiedostoissa [`examples/ports/OpenFlight/OpenFlight.cs`](/assets/examples/ports/OpenFlight/OpenFlight.cs), [`examples/ports/OpenFlight/AvatarDetection.cs`](/assets/examples/ports/OpenFlight/AvatarDetection.cs) ja [`examples/ports/OpenFlight/SimpleHoverFlight.cs`](/assets/examples/ports/OpenFlight/SimpleHoverFlight.cs).
