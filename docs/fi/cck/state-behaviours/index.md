---
title: "Tilatoiminnot"
description: "CCK:n Animator-tiloille tarjoamat StateMachineBehaviour-tyypit Animator Driver, BodyControl ja StateMachineCallbackSender sekä niiden yhteiset säännöt."
tags: [cck, animator, state-behaviours]
source: "ABI.CCK.Components.AnimatorDriver (Assembly-CSharp.dll)"
sourceHash: "fb239cfa2177"
---

Tilatoiminnot ovat skriptejä, jotka liitetään Animator Controllerin tilaan tai alitilakoneeseen GameObjectin sijaan. Ne suoritetaan tilaan siirryttäessä tai siitä poistuttaessa, joten ne sopivat toimintoihin, jotka on tehtävä kerran siirtymää kohden.

Lisää tilatoiminto avaamalla ohjain Unityn Animator-ikkunassa. Valitse tila ja napsauta Inspectorissa Add Behaviour. Alitilakoneeseen liitetty tilatoiminto koskee kaikkia sen tiloja.

## CCK:n tilatoiminnot [#behaviours-in-the-cck]

CCK sisältää kolme tilatoimintoa. Ne kaikki kuuluvat nimiavaruuteen `ABI.CCK.Components` ja kääntyvät kokoonpanoon `Assembly-CSharp.dll`.

| Tilatoiminto | Tehtävä | Avatarit | Propit | Maailmat |
| --- | --- | --- | --- | --- |
| [Animator Driver](/cck/state-behaviours/animator-driver) | Asettaa, kopioi, arpoo tai laskee Animator-parametreja tilaan siirryttäessä ja siitä poistuttaessa. | kyllä | kyllä | kyllä |
| [BodyControl](/cck/state-behaviours/body-control) | Ottaa paikallisen pelaajan pään, lantion, käsivarsien, jalkojen ja liikkumisen IK:n käyttöön tai pois käytöstä. | vain avatarin käyttäjällä | ei | ei |
| [StateMachineCallbackSender](/cck/state-behaviours/state-machine-callback-sender) | Välittää tilaan saapumisen ja tilasta poistumisen CVR Interactable -komponentille tai Lua-skriptille. | Lua-vastaanottimet | kyllä | kyllä |

[CVR Animator Driver](/cck/components/cvr-animator-driver) -komponentti liitetään GameObjectiin, ja se kopioi 16 animoitua liukulukuarvoa muihin Animator-komponentteihin joka ruudulla. Animator Driver -tilatoiminto liitetään Animatorin tilaan, ja se suorittaa parametritehtävien luettelon kerran tilaan siirryttäessä ja kerran siitä poistuttaessa.

## Tilaan saapuminen ja siitä poistuminen [#enter-and-exit]

Peli käyttää Unityn tavallisia takaisinkutsuja `OnStateEnter` ja `OnStateExit`. Unity kutsuu ensimmäistä, kun siirtymä tilaan alkaa, ja jälkimmäistä, kun siirtymä tilasta päättyy. Siirtymän aikana uuden tilan saapumiskutsu on siis jo tehty, vaikka vanhan tilan poistumiskutsua ei ole vielä tehty. Huomioi tämä, jos kaksi tilaa kirjoittaa samaan parametriin.

## Animatorin luokittelu [#which-animator-is-running]

Animator Driver ja StateMachineCallbackSender selvittävät ensimmäisellä suorituskerralla, millaiseen Animator-komponenttiin ne on liitetty. Molemmat tekevät tarkistukset samassa järjestyksessä.

| Tyyppi | Pelin käyttämä ehto |
| --- | --- |
| Paikallinen avatar | Animator on paikallisen pelaajan avatarin pääasiallinen Animator. |
| Toisen pelaajan avatar | Animator on paikallisella peliasiakkaalla olevan toisen pelaajan avatarin pääasiallinen Animator. |
| Propi | Animator on hierarkiassa `CVRSpawnable`-komponentin alla. |
| Muu | Kaikki muut, kuten maailman Animator-komponentit ja avatarien muut Animator-komponentit. |

Local Only vaikuttaa vain toisten pelaajien avatarien ja propien luokissa. Avatarilla toiminto suoritetaan vain sen käyttäjän peliasiakkaalla ja propilla vain sen maailmaan tuoneen pelaajan peliasiakkaalla. Kaikissa muissa Animator-komponenteissa, myös maailman komponenteissa ja avatarien muissa Animator-komponenteissa, Local Only ohitetaan ja toiminto suoritetaan kaikilla peliasiakkailla, joilla Animator on.

BodyControl käyttää yksinkertaisempaa ehtoa. Se toimii vain, jos Animator on hierarkiassa paikallisen pelaajan alla.

## Aiheesta lisää [#related]

[Parametrien asettaminen](/avatars/parameter-setters) kuvaa muut tavat kirjoittaa avatarin parametreihin. [Animator-parametrit](/avatars/animator-parameters) luettelee pelin vain luettaviksi varaamat ydinparametrit.
