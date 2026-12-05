---
title: HnFClimbing-sovitus
description: HeroesNFoolsin VRChat Udonille tekemän HnFClimbingin CVR WASM -sovitus käyttää kiipeämiseen CVRInputin tarttumisakseleita ja pään katselupistettä.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/HnFClimbing/HnFClimbing.cs
sourceHash: "ee74c00ee0ac"
---

HnFClimbing antaa VR-pelaajan kiivetä seiniä tarttumalla niihin. Skripti tunnistaa ohjaimen tarttumissyötteen ja sitoo pelaajan liikkeen siihen käteen, jolla pelaaja tarttui seinään. CVR WASM tarjoaa tarttumisakselit (`CVRInput.GripLeft`, `CVRInput.GripRight`), mutta käsien Transform-komponentit ovat skriptin ulottumattomissa. Sovitus käyttää käden sijasta pään katselupistettä (`Player.GetViewPoint()`) ja liikuttaa pelaajaa rajapinnalla `LocalPlayer.CharacterController`. Toiseen pelaajaan tarttuminen vaatisi pääsyn tämän avatarin luihin, joten toiminto jää pois sovituksesta.

## Sovituksen kattavuus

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

## Sovituksen toteutus

`OnPlayerTriggerEnter(Player player)` laukeaa seinän käyttäytymiskomponentissa, kun kuka tahansa pelaaja saapuu sen laukaisualueelle. Skripti huomioi vain paikallisen pelaajan (`LocalPlayer.PlayerObject`) ja seuraa arvoa `insideTrigger`. Jos `insideTrigger` on tosi ja tarttumisakselin arvo ylittää kynnysarvon, skripti mittaa metodissa `Update` pään katselupisteen sijainnin suhteessa arvoon `LocalPlayer.CharacterController.GetPosition()`. Se liikuttaa pelaajaa siirtymän muutoksen verran vastakkaiseen suuntaan. Mittaus suhteessa pelaajaan jättää skriptin itsensä aiheuttaman liikkeen pois laskusta.

Jokaisella ruudulla, jolla ote on aktiivinen, skripti nollaa nopeuden, jotta painovoima ei vedä pelaajaa irti seinästä. Sitten se kutsuu metodeja `LocalPlayer.CharacterController.SetPosition(..., false)` ja `SignalDiscontinuity()`. Kestävyys vähenee otteen aikana ja palautuu, kun ote on irti.

HUD-näyttö (`HnFStaminaBar`) päivittää sijaintinsa pään mukaan joka kerta, kun `LateUpdate` ajetaan. Se laskee sijainnin lausekkeista `view.GetPointPosition()` + `view.GetPointRotation() * headOffset`. Alkuperäisen `renderOnLeftHand`-valinta jää pois, koska näytön kiinnittämiseen tarvittavaa käden Transform-komponenttia ei saa skriptissä käyttöön.

## Kytkentä

1. Lisää kiivettävään seinään törmäytin asetuksella `IsTrigger = true` ja lisää samaan objektiin `HnFClimbing`.
2. Luo HUD-näytölle oma juuriobjekti ja lisää siihen `HnFStaminaBar`. Määritä `currentStaminaOutput` ja `maxStaminaOutput` (maailmakoordinaatistossa olevat `Text`-komponentit) sekä `staminaGraphicAnimator`, jos käytät sellaista. Vedä sitten HUD-näyttö kenttään `HnFClimbing.staminaBar`.
3. Säädä `GripThreshold` (0,75 on hyvä oletusarvo), `MaxStamina` (yhtäjaksoisen otteen kesto sekunteina) ja `StaminaRecoveryRate`.

## Lähdekoodi

Sovituksen tiedostot ovat [`examples/ports/HnFClimbing/HnFClimbing.cs`](/assets/examples/ports/HnFClimbing/HnFClimbing.cs) ja [`examples/ports/HnFClimbing/HnFStaminaBar.cs`](/assets/examples/ports/HnFClimbing/HnFStaminaBar.cs).
