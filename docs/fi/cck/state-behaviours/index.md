---
title: "Tilatoiminnot"
description: "CCK:n Animator-tiloille tarjoamat StateMachineBehaviour-tyypit Animator Driver, BodyControl ja StateMachineCallbackSender sekä niiden yhteiset säännöt."
tags: [cck, animator, state-behaviours]
source: "ABI.CCK.Components.AnimatorDriver (Assembly-CSharp.dll)"
sourceHash: "d201a159476d"
---

Tilatoiminnot ovat skriptejä, jotka liitetään GameObjectin sijaan Animator Controllerin tilaan tai alitilakoneeseen. Ne suoritetaan Animatorin siirtyessä tilaan tai poistuessa siitä, joten tilatoiminnot sopivat tehtäviin, jotka on tehtävä kerran siirtymää kohden eikä joka ruudulla.

Avaa Animator-ohjain Unityn Animator-ikkunassa, valitse tila ja napsauta Inspectorissa Add Behaviour -painiketta. Alitilakoneeseen lisätty tilatoiminto koskee kaikkia sen sisältämiä tiloja.

## CCK:n tilatoiminnot [#behaviours-in-the-cck]

CCK sisältää kolme tilatoimintoa.

| Tilatoiminto | Tehtävä | Avatarit | Propit | Maailmat |
| --- | --- | --- | --- | --- |
| [Animator Driver](/cck/state-behaviours/animator-driver) | Asettaa, kopioi, arpoo tai laskee Animator-parametrien arvoja tilaan siirryttäessä ja siitä poistuttaessa. | kyllä | kyllä | kyllä |
| [BodyControl](/cck/state-behaviours/body-control) | Ottaa paikallisen pelaajan pään, lantion, käsivarsien, jalkojen ja liikkumisen IK:n käyttöön tai pois käytöstä. | vain avatarin käyttäjällä | ei | ei |
| [StateMachineCallbackSender](/cck/state-behaviours/state-machine-callback-sender) | Välittää tilaan saapumisen ja tilasta poistumisen CVR Interactable -komponentille tai Lua-skriptille. | Lua-vastaanottimet | kyllä | kyllä |

Animator Driver -tilatoiminto ja [CVR Animator Driver](/cck/components/cvr-animator-driver) -komponentti toimivat eri tavoin. Komponentti liitetään GameObjectiin, ja se kopioi 16 animoitua liukulukuarvoa muihin Animator-komponentteihin joka ruudulla. Tilatoiminto puolestaan liitetään Animatorin tilaan, ja se suorittaa luettelon parametritehtävistä kerran tilaan siirryttäessä ja kerran siitä poistuttaessa.

## Tilaan saapuminen ja siitä poistuminen [#enter-and-exit]

Unity suorittaa tilatoiminnot tilaan siirryttäessä ja siitä poistuttaessa. Saapumistoiminnot suoritetaan heti, kun siirtymä uuteen tilaan alkaa, ja poistumistoiminnot vasta, kun siirtymä vanhasta tilasta päättyy. Siirtymän aikana uuden tilan saapumistoiminnot on siis jo suoritettu, mutta vanhan tilan poistumistoiminnot ovat vielä suorittamatta. Huomioi tämä, jos molemmat tilat kirjoittavat samaan parametriin.

## Animatorin luokittelu [#which-animator-is-running]

Animator Driver ja StateMachineCallbackSender selvittävät ensimmäisellä suorituskerralla seuraavassa järjestyksessä, minkä tyyppiseen Animator-komponenttiin ne on liitetty.

| Tyyppi | Luokkaan kuuluvat Animator-komponentit |
| --- | --- |
| Paikallinen avatar | Paikallisen pelaajan avatarin pääasiallinen Animator. |
| Toisen pelaajan avatar | Toisen pelaajan avatarin pääasiallinen Animator paikallisella peliasiakkaalla. |
| Prop | Mikä tahansa Animator, joka on objektihierarkiassa `CVRSpawnable`-komponentin alla. |
| Muu | Kaikki muut eli maailman Animator-komponentit ja avatarien muut Animator-komponentit. |

Local Only -asetuksella on merkitystä vain toisen pelaajan avatarin ja propin luokissa. Toisen pelaajan avatarin tapauksessa tilatoiminto ohitetaan kaikilla paitsi avatarin käyttäjällä. Propin tapauksessa tilatoiminto ohitetaan kaikilla paitsi propin maailmaan tuoneella pelaajalla. Kaikissa muissa Animator-komponenteissa, myös maailman Animator-komponenteissa ja avatarien muissa Animator-komponenteissa, Local Only jätetään huomiotta ja tilatoiminto suoritetaan jokaisella peliasiakkaalla, jolla kyseinen Animator on.

BodyControl toimii aina vain silloin, kun sen Animator sijaitsee paikallisen pelaajan alla objektihierarkiassa.

## Aiheesta lisää [#related]

[Parametrien asettaminen](/avatars/parameter-setters) käsittelee kaikkia muita tapoja kirjoittaa arvoja avatarin parametreihin. [Animator-parametrit](/avatars/animator-parameters) luettelee pelin keskeiset parametrit, jotka ovat vain luettavissa.
