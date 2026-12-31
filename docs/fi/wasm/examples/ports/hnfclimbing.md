---
title: HnFClimbing-sovitus
description: HeroesNFoolsin HnFClimbingin (VRChat Udon) CVR WASM -sovituksessa kiipeäminen perustuu CVRInputin tarttumisakseleihin ja pään katselupisteeseen.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/HnFClimbing/HnFClimbing.cs
sourceHash: "6dd076a053da"
---

HnFClimbingin avulla VR-pelaaja voi kiivetä seinillä tarttumalla niihin. Skripti tunnistaa tarttumisen ohjaimesta ja sitoo pelaajan liikkeen otteen aloittaneeseen käteen. CVR WASM tarjoaa tarttumisakselit (`CVRInput.GripLeft`, `CVRInput.GripRight`), mutta ei käsien Transform-komponentteja. Sovitus käyttää siksi käden tilalla pään katselupistettä (`Player.GetViewPoint()`) ja siirtää pelaajaa rajapinnalla `LocalPlayer.CharacterController`. Toiseen pelaajaan tarttuminen jää pois, sillä se edellyttää pääsyä muiden avatarien luihin.

## Sovituksen kattavuus [#what-ports-and-what-doesnt]

| Ominaisuus | Toimivuus sovituksessa |
| --- | --- |
| Tarttumisen tunnistus | Kyllä, `CVRInput.GripLeft` ja `GripRight` |
| Seinän laukaisualueen tunnistaminen | Kyllä, `OnPlayerTriggerEnter` ja `OnPlayerTriggerExit` |
| Pelaajan liike otteen aikana | Osittain. Pään katselupiste korvaa käden ja pelaajaa siirretään metodilla `LocalPlayer.CharacterController.SetPosition`. |
| Kestävyysmittari ja kestävyyden palautuminen | Kyllä, pelkkää lukuarvojen käsittelyä. |
| Käteen kiinnitettävä HUD-näyttö | Osittain. Näyttö kiinnitetään päähän, koska käsien Transform-komponentit eivät ole käytettävissä. |
| Pelaajan mittakaavan synkronointi | Osittain. CVR:ssä ei ole avatarin mittakaavan muutostapahtumaa. |
| Muihin pelaajiin tarttuminen luiden kohdalta | Ei. Muiden avatarien luihin ei ole pääsyä. |
| Hyppykorkeuden säätö | Mahdollinen metodilla `LocalPlayer.CharacterController.SetJumpImpulse`, mutta ei sisälly sovitukseen. |

## Sovituksen toteutus [#port-strategy]

`OnPlayerTriggerEnter(Player player)` laukeaa seinän skriptissä, kun kuka tahansa pelaaja saapuu sen laukaisualueelle. Skripti huomioi vain paikallisen pelaajan (`LocalPlayer.PlayerObject`) ja seuraa alueella oloa muuttujalla `insideTrigger`. Metodissa `Update`, kun `insideTrigger` on tosi ja tarttumisakseli ylittää kynnysarvon, skripti mittaa katselupisteen sijainnin suhteessa metodin `LocalPlayer.CharacterController.GetPosition()` palauttamaan sijaintiin. Pelaajaa siirretään suhteellisen sijainnin muutoksen verran vastakkaiseen suuntaan. Kun mittaus tehdään suhteessa pelaajaan, skriptin itsensä aiheuttama liike ei sisälly muutokseen.

Skripti nollaa nopeuden jokaisella ruudulla otteen aikana, jotta painovoima ei vedä pelaajaa irti seinästä. Sitten se kutsuu metodeja `LocalPlayer.CharacterController.SetPosition(..., false)` ja `SignalDiscontinuity()`. Kestävyys vähenee otteen aikana ja palautuu muulloin.

HUD-näyttö (`HnFStaminaBar`) kiinnittyy päähän jokaisella `LateUpdate`-kutsulla laskutoimituksella `view.GetPointPosition()` + `view.GetPointRotation() * headOffset`. Alkuperäisen toteutuksen `renderOnLeftHand`-valinta jää pois, sillä näytön kiinnittämiseen tarvittava käden Transform-komponentti ei ole käytettävissä.

## Kytkentä [#wiring]

1. Lisää kiivettävään seinään törmäytin asetuksella `IsTrigger = true` ja komponentti `HnFClimbing`.
2. Luo HUD-näytölle erillinen juuriobjekti ja lisää siihen `HnFStaminaBar`. Määritä kenttiin `currentStaminaOutput` ja `maxStaminaOutput` maailmakoordinaatistossa sijaitsevat `Text`-komponentit sekä `staminaGraphicAnimator`, jos sellainen on käytössä. Vedä sitten HUD-näyttö kenttään `HnFClimbing.staminaBar`.
3. Säädä kenttiä `GripThreshold` (0,75 on hyvä oletusarvo), `MaxStamina` (yhtäjaksoisen otteen kesto sekunteina) ja `StaminaRecoveryRate`.

## Testaus [#test-it]

Kiipeilyskripti on tarkoitettu maailmoille. Käytä CCK:n koontipaneelin Build & Test -toimintoa ja testaa VR-tilassa. Kävele seinän laukaisualueelle, pidä tarttumispainiketta painettuna yli kynnysarvon ja liikuta päätä alaspäin, jolloin pelaaja nousee seinää pitkin. Kestävyysmittari tyhjenee kiinni pidettäessä ja täyttyy, kun ote vapautetaan. Kestävyyden loppuessa pelaaja putoaa.

## Lähdekoodi [#source]

Sovitus on tiedostoissa [`examples/ports/HnFClimbing/HnFClimbing.cs`](/assets/examples/ports/HnFClimbing/HnFClimbing.cs) ja [`examples/ports/HnFClimbing/HnFStaminaBar.cs`](/assets/examples/ports/HnFClimbing/HnFStaminaBar.cs).
