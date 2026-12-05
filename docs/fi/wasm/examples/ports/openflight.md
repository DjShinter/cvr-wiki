---
title: OpenFlight-sovitus
description: Mattshark89:n VRChat Udonille tekemän OpenFlightin CVR WASM -sovitus säilyttää lentotilojen logiikan ja jättää käden nopeuteen perustuvan räpyttelymallin pois.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/OpenFlight/OpenFlight.cs
sourceHash: "fce75bdfb1be"
---

OpenFlight laskee nosteen käsien sijainnin muutoksista. Skripti tunnistaa räpäytyksen ja antaa käden nopeuteen suhteutetun impulssin ylöspäin. CVR WASM ei tarjoa käsien Transform-komponentteja skripteille, joten räpyttelymallia ei voi toteuttaa sellaisenaan. Sovitus säilyttää logiikan, joka määrää, kuka voi lentää ja milloin (`FlightMode`-tilakone, sallittujen avatarien tunnistus ja `CanFly`- ja `CannotFly`-kytkentäkohdat). Lentämisen hoitaa korvaava `SimpleHoverFlight`, jota ohjataan `CVRInput`-akseleilla.

## Sovituksen kattavuus

| Osa | Toimivuus sovituksessa | Huomioita |
| --- | --- | --- |
| `FlightMode`-luettelotyyppi ja tilakone | Kyllä | Sama toteutus |
| `AvatarDetection`-komponentin sallittujen luettelo | Kyllä | Käyttää VRChatin avataritunnisteen tilalla arvoa `Player.GetWornAvatar().GetContentId()` |
| Lapsiobjektin tilan vaihto metodilla `SwitchFlight(bool)` | Kyllä | Sama `SetActive(bool)`-toteutus |
| `WingFlightPlusGlide`-komponentin räpyttelystä syntyvä noste | Ei | Vaatii käden nopeuden, jota skripti ei saa luettua |
| Lentäminen vain VR-tilassa | Osittain | Suoraa vastinetta kutsulle `IsUserInVR()` ei ole. Voit päätellä tilan arvosta `LocalPlayer.GetPlaySpaceOffset()`, joka palauttaa työpöytätilassa aina arvon `Vector3.zero` ja VR-tilassa yleensä nollasta poikkeavan pelialueen siirtymän. Jos VR-pelaaja on täsmälleen seuranta-alueen keskellä, arvo pysyy nollassa, kunnes hän liikkuu. |
| Ajonaikaisesti ladattava JSON-luettelo sallituista avatareista | Ei | Maailman käyttöoikeuksiin kuuluu HTTP-lippu (`HttpApiAllowed`). Voit toteuttaa latauksen itse. |

## Sovituksen toteutus

Alkuperäinen paketti sisältää kolme tarvittavaa ajonaikaista skriptiä (`OpenFlight.cs`, `AvatarDetection.cs`, `WingFlightPlusGlide.cs`) sekä joukon käyttöliittymän, integraatioiden ja lokituksen apuskriptejä. Myös sovituksessa on kolme skriptiä. `OpenFlight` sisältää tilakoneen ja kytkennät entiseen tapaan. `AvatarDetection` säilyttää julkisen metodin `ReevaluateFlight()`. Sallittujen avatarien luettelo määritetään Inspectorissa staattisena `string[]`-taulukkona. `SimpleHoverFlight` korvaa skriptin `WingFlightPlusGlide`. Se lukee arvon `CVRInput.Movement` sekä painikkeet `Jump` ja `Sprint`. Se asettaa nopeuden metodilla `LocalPlayer.CharacterController.SetVelocity()` ja ottaa suunnan metodin `LocalPlayer.CharacterController.GetRotation()` palauttamasta kierrosta.

Muut osat (`PoolController`, `PlayerInfoStore`, käyttöliittymä ja `CyanPlayerObjectPool`-integraatio) jäävät pois. Ne synkronoivat VRChatin pelaajavarantoja, joille CVR:ssä ei ole suoraa vastinetta.

## Kytkentä

1. Lisää `OpenFlight` tyhjään juuriobjektiin. Mittakaavan on oltava maailmakoordinaatistossa 1.
2. Lisää `SimpleHoverFlight` lapsiobjektiin ja aseta lapsiobjekti kenttään `OpenFlight.wingedFlight`.
3. Lisää `AvatarDetection` toiseen GameObjectiin, kytke se kenttään `OpenFlight.avatarDetection` ja täytä `flightWhitelist` avatarien resurssitunnisteilla.
4. Kutsu metodia `avatarDetection.ReevaluateFlight()`, kun pelaaja vaihtaa avataria. Skriptit eivät saa avatarin vaihtumisesta tapahtumaa, joten käynnistä kutsu painikkeesta, ajastimesta tai tapahtumassa `OnPlayerRespawned`.

## Lähdekoodi

Sovituksen skriptit ovat [`examples/ports/OpenFlight/OpenFlight.cs`](/assets/examples/ports/OpenFlight/OpenFlight.cs), [`examples/ports/OpenFlight/AvatarDetection.cs`](/assets/examples/ports/OpenFlight/AvatarDetection.cs) ja [`examples/ports/OpenFlight/SimpleHoverFlight.cs`](/assets/examples/ports/OpenFlight/SimpleHoverFlight.cs).
