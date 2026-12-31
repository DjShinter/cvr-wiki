---
title: "StateMachineCallbackSender"
description: "Tilatoiminto, joka välittää Animatorin tilaan saapumisen ja siitä poistumisen CVR Interactable -komponentille tai Lua-skriptille Animatoriin suhteutetun polun perusteella."
tags: [cck, animator, state-behaviours, interactable, lua]
source: "ABI.CCK.Components.StateMachineCallbackSender (Assembly-CSharp.dll)"
sourceHash: "2a08e3e5b993"
---

StateMachineCallbackSender käynnistää Animatorin tilasta toimintoja sen ulkopuolella. Tilaan siirryttäessä tai siitä poistuttaessa se ilmoittaa tapahtumasta Animatorin alla sijaitsevalle vastaanottajalle, joka on joko [CVR Interactable](/cck/components/cvr-interactable) tai Lua-skripti. Käytä tilatoimintoa CVR Interactable -toimintojen tai Lua-koodin suorittamiseen tietyssä animaation kohdassa, esimerkiksi kun ovi on avautunut kokonaan tai ajastintila päättyy.

## Kentät [#fields]

| Nimi | Tyyppi | Oletus | Kuvaus |
| --- | --- | --- | --- |
| `localOnly` | `bool` | `true` | Ohittaa takaisinkutsun avatarin muilla kuin käyttäjän peliasiakkaalla olevissa kopioissa ja propeissa, jotka toinen pelaaja toi maailmaan. Katso [Synkronointisäännöt](#sync-rules). |
| `receiverPath` | `string` | tyhjä | Polku Animatorin GameObjectista vastaanottajaan, jonka tilatoiminto etsii metodilla `Transform.Find`. |

Inspectorissa polun vieressä on objektikenttä. Vedä vastaanottajaobjekti kenttään, jolloin CCK täyttää suhteellisen polun automaattisesti. Suhteellisen polun ansiosta toiminto toimii silloinkin, kun samaa ohjainta käytetään useissa eri objekteissa.

## Vastaanottajat [#receivers]

Vastaanottajan on oltava jompikumpi seuraavista CCK-komponenteista. Peli poistaa itse kirjoitetun `MonoBehaviour`-komponentin sisältöä ladatessaan, eivätkä WASM-skriptit saa tilakoneen tapahtumia skriptausversiossa. Jos maailman tai propin skriptin on reagoitava tilaan, tarkista tila metodissa `Update` kutsumalla metodia `Animator.GetCurrentAnimatorStateInfo` tai anna [Animator Driver](/cck/state-behaviours/animator-driver) -tilatoiminnon asettaa parametrin arvo, jonka skripti lukee metodilla `GetBool` tai `GetFloat`.

| Vastaanottaja | Toiminta |
| --- | --- |
| [CVR Interactable](/cck/components/cvr-interactable) | Toiminnot, joiden laukaisimena on On State Machine Enter tai On State Machine Exit, suoritetaan. Toiminnon State Tag rajaa suorituksen tilan tunnisteen perusteella. Jätä kenttä tyhjäksi, jos toiminnon on reagoitava kaikkiin tiloihin. |
| [CVR Lua Client Behaviour](/cck/components/cvr-lua-client-behaviour) | Skriptin tapahtumafunktiota `OnStateMachineEnter(animator, stateInfo, layerIndex)` tai `OnStateMachineExit(...)` kutsutaan. Katso [Lua-tapahtumat](/lua/api/events). |

Lähetin käyttää ensimmäistä kohdeobjektista löytämäänsä vastaanottajakomponenttia.

## Tilaan saapuminen ja siitä poistuminen [#enter-and-exit]

Lähetin hakee vastaanottajan kerran, kun tilaan siirrytään tai siitä poistutaan ensimmäisen kerran. Jos polusta `receiverPath` ei silloin löydy CVR Interactable- tai CVR Lua Client Behaviour -komponenttia, lähetin ei enää välitä kutsuja kyseiselle Animatorille eikä yritä hakea vastaanottajaa uudelleen. Varmista siis, että vastaanottaja on olemassa jo ennen tilan ensimmäistä suoritusta. Vastaanottaja voi olla passiivinen. Ensimmäisen haun jälkeen lähetin ilmoittaa kaikista tilaan siirtymisistä ja siitä poistumisista samalle vastaanottajalle.

## Synkronointisäännöt [#sync-rules]

Lähetin välittää kutsut erikseen kullakin peliasiakkaalla eikä itse lähetä mitään verkon kautta. Kutsujen välitys riippuu Animatorin luokasta (katso [Tilatoiminnot](/cck/state-behaviours/)) ja Local Only -asetuksesta.

| Animator | Local Only käytössä (oletus) | Local Only pois käytöstä |
| --- | --- | --- |
| Oman avatarin pääasiallinen Animator | välittää | välittää |
| Toisen pelaajan avatarin pääasiallinen Animator | ohittaa | välittää |
| Propin Animator propin maailmaan tuoneen pelaajan peliasiakkaalla | välittää | välittää |
| Propin Animator muiden pelaajien peliasiakkailla | ohittaa | välittää |
| Maailman Animator-komponentit ja avatarien muut Animator-komponentit | välittää | välittää |

Vastaanottajan on huolehdittava muille pelaajille tarkoitettujen tietojen välityksestä verkossa. Propien CVR Interactable -toiminnot suoritetaan aina paikallisesti, joten jos tuloksen on näyttävä kaikille, käytä propissa synkronointiarvoa. Maailman CVR Interactable -komponentit voivat käyttää komponentin omalla sivulla lueteltuja verkon kautta välitettäviä suoritustapoja.

## Avatarit, propit ja maailmat [#avatars-props-and-worlds]

| Sisältö | Toimiiko |
| --- | --- |
| Avatarit | Kun vastaanottajana on Lua-skripti. CVR Interactable ei ole sallittu avatareissa, joten peli poistaa sen. |
| Propit | Kyllä, kummallakin vastaanottajalla. CVR Interactable -toiminnot suoritetaan paikallisesti. |
| Maailmat | Kyllä, kummallakin vastaanottajalla. Local Only ei vaikuta maailman Animator-komponentteihin. |
