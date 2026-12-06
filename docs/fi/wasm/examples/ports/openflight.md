---
title: OpenFlight-sovitus
description: OpenFlightin CVR WASM -sovitus säilyttää Mattshark89:n VRChat Udon -toteutuksen lentotilojen logiikan ja jättää pois käden nopeuteen perustuvan lentomallin.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/OpenFlight/OpenFlight.cs
sourceHash: "fce75bdfb1be"
---

OpenFlight tunnistaa siiveniskun käsien sijainnin muutoksista ja tuottaa nosteen antamalla ylöspäin suuntautuvan impulssin, jonka voimakkuus on verrannollinen käden nopeuteen. CVR WASM -skripti ei pääse käsiksi käsien Transform-komponentteihin, joten tätä lentomallia ei voi toteuttaa sovituksessa. `FlightMode`-tilakone, sallittujen avatarien tunnistus sekä `CanFly`- ja `CannotFly`-kytkentäkohdat säilyvät, ja ne määräävät, kuka voi lentää ja milloin. Itse lentoliikkeen tuottaa korvaava `SimpleHoverFlight`, jota ohjataan `CVRInput`-akseleilla.

## Sovituksen kattavuus [#what-ports-and-what-doesnt]

| Osa | Toimivuus sovituksessa | Huomioita |
| --- | --- | --- |
| `FlightMode`-luettelotyyppi ja tilakone | Kyllä | Sama toteutus |
| `AvatarDetection`-komponentin sallittujen luettelo | Kyllä | Käyttää VRChatin avataritunnisteen tilalla arvoa `Player.GetWornAvatar().GetContentId()` |
| Lapsiobjektin tilan vaihto metodilla `SwitchFlight(bool)` | Kyllä | Sama `SetActive(bool)`-toteutus |
| `WingFlightPlusGlide`-komponentin räpyttelystä syntyvä noste | Ei | Vaatii käden nopeuden, jota skripti ei saa luettua |
| Lentäminen vain VR-tilassa | Osittain | Suoraa vastinetta kutsulle `IsUserInVR()` ei ole. Voit päätellä tilan arvosta `LocalPlayer.GetPlaySpaceOffset()`, joka palauttaa työpöytätilassa aina arvon `Vector3.zero` ja VR-tilassa yleensä nollasta poikkeavan pelialueen siirtymän. Jos VR-pelaaja on täsmälleen seuranta-alueen keskellä, arvo pysyy nollassa, kunnes hän liikkuu. |
| Ajonaikaisesti ladattava JSON-luettelo sallituista avatareista | Ei | Maailman käyttöoikeuksiin kuuluu HTTP-lippu (`HttpApiAllowed`). Voit toteuttaa latauksen itse. |

## Sovituksen toteutus [#port-strategy]

Alkuperäisessä paketissa on kolme ajon aikana tarvittavaa skriptiä (`OpenFlight.cs`, `AvatarDetection.cs`, `WingFlightPlusGlide.cs`) sekä apuskriptejä käyttöliittymää, integraatioita ja lokitusta varten. Sovituksessakin on kolme skriptiä. `OpenFlight` sisältää tilakoneen ja kytkennät alkuperäisessä muodossaan. `AvatarDetection` säilyttää julkisen metodin `ReevaluateFlight()`, ja sallittujen avatarien luettelo määritetään Inspectorissa staattisena `string[]`-taulukkona. `SimpleHoverFlight` korvaa skriptin `WingFlightPlusGlide` ja lukee arvon `CVRInput.Movement` sekä painikkeiden `Jump` ja `Sprint` tilan. Se asettaa metodilla `LocalPlayer.CharacterController.SetVelocity()` nopeuden, joka on sovitettu pelaajan suuntaan metodin `LocalPlayer.CharacterController.GetRotation()` palauttaman kierron perusteella.

Sovitus jättää muut osat pois (`PoolController`, `PlayerInfoStore`, käyttöliittymä ja `CyanPlayerObjectPool`-integraatio), sillä ne synkronoivat VRChatin pelaajavarantoja, joille CVR:ssä ei ole suoraa vastinetta.

## Kytkentä [#wiring]

1. Lisää `OpenFlight` tyhjään juuriobjektiin, jonka mittakaava maailmakoordinaatistossa on 1.
2. Lisää `SimpleHoverFlight` lapsiobjektiin ja aseta kyseinen GameObject kenttään `OpenFlight.wingedFlight`.
3. Lisää `AvatarDetection` erilliseen GameObjectiin, aseta viite kenttään `OpenFlight.avatarDetection` ja lisää sallittujen avatarien tunnisteet kenttään `flightWhitelist`.
4. Kutsu metodia `avatarDetection.ReevaluateFlight()`, kun pelaaja vaihtaa avataria. Koska skriptit eivät saa tapahtumaa avatarin vaihtuessa, kytke kutsu painikkeeseen, ajastimeen tai tapahtumaan `OnPlayerRespawned`.

## Lähdekoodi [#source]

Sovituksen lähdekoodi on tiedostoissa [`examples/ports/OpenFlight/OpenFlight.cs`](/assets/examples/ports/OpenFlight/OpenFlight.cs), [`examples/ports/OpenFlight/AvatarDetection.cs`](/assets/examples/ports/OpenFlight/AvatarDetection.cs) ja [`examples/ports/OpenFlight/SimpleHoverFlight.cs`](/assets/examples/ports/OpenFlight/SimpleHoverFlight.cs).
