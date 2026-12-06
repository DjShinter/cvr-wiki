---
title: HnFClimbing-sovitus
description: HeroesNFoolsin HnFClimbing on sovitettu VRChat Udonilta CVR WASMille, jossa kiipeäminen perustuu CVRInputin tarttumisakseleihin ja pään katselupisteeseen.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/HnFClimbing/HnFClimbing.cs
sourceHash: "ee74c00ee0ac"
---

HnFClimbingilla VR-pelaaja voi kiivetä seinää pitkin tarttumalla siihen. Skripti tunnistaa tarttumisen VR-ohjaimen syötteestä ja sitoo pelaajan liikkeen siihen käteen, jolla pelaaja tarttui seinään. CVR WASMissa skripti voi lukea tarttumisakseleita (`CVRInput.GripLeft`, `CVRInput.GripRight`), mutta sillä ei ole pääsyä käsien Transform-komponentteihin. Sovitus käyttää käden sijainnin sijasta pään katselupistettä (`Player.GetViewPoint()`) ja liikuttaa pelaajaa rajapinnalla `LocalPlayer.CharacterController`. Toiseen pelaajaan tarttuminen jää pois, sillä se edellyttäisi pääsyä tämän avatarin luihin.

## Sovituksen kattavuus [#what-ports-and-what-doesnt]

| Ominaisuus | Toimivuus sovituksessa |
| --- | --- |
| Tarttumisen tunnistus | Kyllä, `CVRInput.GripLeft` ja `GripRight` |
| Seinän laukaisualueen tunnistus | Kyllä, `OnPlayerTriggerEnter` ja `OnPlayerTriggerExit` |
| Pelaajan liike otteen aikana | Osittain. Pään katselupiste korvaa käden, ja `LocalPlayer.CharacterController.SetPosition` liikuttaa pelaajaa. |
| Kestävyysmittari ja kestävyyden palautuminen | Kyllä, pelkkää lukuarvojen käsittelyä |
| Käteen kiinnitetty HUD-näyttö | Osittain. Näyttö seuraa päätä, koska käsien Transform-komponentit ovat skriptin ulottumattomissa. |
| Pelaajan mittakaavan synkronointi | Osittain. CVR ei lähetä tapahtumaa avatarin mittakaavan muutoksesta. |
| Muihin pelaajiin tarttuminen luiden kohdalta | Ei. Muiden avatarien luihin ei ole pääsyä. |
| Hyppykorkeuden säätö | Mahdollinen metodilla `LocalPlayer.CharacterController.SetJumpImpulse`. Sovitus ei sisällä sitä. |

## Sovituksen toteutus [#port-strategy]

`OnPlayerTriggerEnter(Player player)` laukeaa seinään liitetyssä skriptissä, kun kuka tahansa pelaaja saapuu seinän laukaisualueelle. Skripti seuraa vain paikallista pelaajaa (`LocalPlayer.PlayerObject`) ja pitää muuttujassa `insideTrigger` tiedon siitä, onko pelaaja alueella. Kun `insideTrigger` on tosi ja tarttumisakselin arvo ylittää kynnysarvon, skripti mittaa metodissa `Update` pään katselupisteen sijainnin suhteessa metodin `LocalPlayer.CharacterController.GetPosition()` palauttamaan pelaajan sijaintiin. Skripti siirtää pelaajaa tämän suhteellisen sijainnin muutoksen verran vastakkaiseen suuntaan. Koska katselupiste mitataan suhteessa pelaajaan, skriptin itsensä aiheuttama liike ei vaikuta mittaustulokseen.

Kun pelaaja pitää kiinni seinästä, skripti nollaa nopeuden joka ruudulla, jotta painovoima ei vedä pelaajaa irti. Sen jälkeen skripti kutsuu metodeja `LocalPlayer.CharacterController.SetPosition(..., false)` ja `SignalDiscontinuity()`. Kestävyys vähenee otteen aikana ja palautuu, kun pelaaja päästää irti.

HUD-näyttö (`HnFStaminaBar`) seuraa päätä päivittämällä sijaintinsa jokaisella `LateUpdate`-kutsulla laskutoimituksella `view.GetPointPosition()` + `view.GetPointRotation() * headOffset`. Alkuperäinen `renderOnLeftHand`-asetus jää pois, koska skripti ei pääse käsiksi käden Transform-komponenttiin, johon näytön voisi kiinnittää.

## Kytkentä [#wiring]

1. Lisää kiivettävään seinään törmäytin asetuksella `IsTrigger = true` ja liitä samaan objektiin `HnFClimbing`.
2. Luo HUD-näytölle erillinen juuriobjekti ja lisää siihen `HnFStaminaBar`. Aseta kenttiin `currentStaminaOutput` ja `maxStaminaOutput` maailmakoordinaatistossa olevat `Text`-komponentit. Määritä myös `staminaGraphicAnimator`, jos käytössä on Animator-komponentti. Vedä sitten HUD-näyttö kenttään `HnFClimbing.staminaBar`.
3. Säädä tarttumisen kynnysarvoa `GripThreshold` (0,75 on hyvä oletusarvo), yhtäjaksoisen otteen enimmäiskestoa sekunteina `MaxStamina` ja kestävyyden palautumisnopeutta `StaminaRecoveryRate`.

## Lähdekoodi [#source]

Sovituksen lähdekoodi on tiedostoissa [`examples/ports/HnFClimbing/HnFClimbing.cs`](/assets/examples/ports/HnFClimbing/HnFClimbing.cs) ja [`examples/ports/HnFClimbing/HnFStaminaBar.cs`](/assets/examples/ports/HnFClimbing/HnFStaminaBar.cs).
