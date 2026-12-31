---
title: "Korvauspaikat ja tasot"
description: "Pelin korvaamat ele-, vaihtovalinta-, istumis- ja taistelun kuolemaleikkeet (Emote1 ... Emote8, ToggleDefault, LocSitting) sekä Animator-tasot."
tags: [avatars, animator, emotes, layers]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "78ce6c0ae1ce"
---

Eleanimaatiot, kahdeksan vaihtovalinnan tilaa, istumisanimaatiot ja taistelun kuolema-animaatio toimivat vaihtamalla animaatioleikkeitä [CVR Avatar](/cck/components/cvr-avatar) -komponentin Animation Overrides -kenttään määritetyssä ohjaimessa. Peli etsii kunkin korvauspaikan leikkeen nimen perusteella siitä ohjaimesta, johon korvaava ohjain perustuu. Paikka toimii siis vain, jos pohjana olevassa ohjaimessa on täsmälleen samanniminen leike. CCK:n oletusohjaimessa `AvatarAnimator` on kaikki nämä leikkeet.

## Animator-ohjaimen käyttöönotto pelissä [#how-the-game-sets-up-your-controller]

Avatarin latautuessa peli asettaa CVR Avatar -komponentin Animation Overrides -ohjaimen avatarin juuressa sijaitsevaan `Animator`-komponenttiin. Tyhjiksi jätettyihin korvauspaikkoihin asetetaan pelin omat samannimiset leikkeet, jos sellaiset ovat olemassa. Jos avatarilla ei ole korvaavaa ohjainta ja sen `Animator`-komponentissa on tavallinen Animator Controller, peli vaihtaa tilalle avatarien oletusohjaimen, jolloin itse määritetyt tasot katoavat.

Peli asettaa myös muutamia juuren `Animator`-komponentin asetuksia tallennetuista arvoista riippumatta:

| Asetus | Arvo |
|--------|-------|
| Apply Root Motion | Pois käytöstä, joten animaatioleikkeiden juuriliike ei koskaan liikuta pelaajaa |
| Update Mode | Normal (CCK ei hyväksy koontia muilla tiloilla) |
| Keep Animator State On Disable | Käytössä, jotta tilat ja parametrit säilyvät avatarin ollessa piilotettuna |
| Culling Mode | Always Animate sekä omassa avatarissa että muiden pelaajien kopioissa siitä |

Animaatioilla ei voi liikuttaa eikä kiertää itse juuriobjektia (GameObject, jossa ovat CVR Avatar ja `Animator`). Paikallisessa peliasiakkaassa peli tallentaa juuren paikallisen sijainnin ja kierron ennen `Animator`-komponentin päivitystä ja palauttaa ne heti sen jälkeen. Sama tehdään myös pelin itse pakottamien `Animator`-päivitysten yhteydessä. Muiden pelaajien peliasiakkaissa avatarin juuri palautetaan joka ruudussa pelaajan sijaintiin ja kiertoon. Juuren sijaintia tai kiertoa animoivalla leikkeellä ei siis ole näkyvää vaikutusta. Animoi sen sijaan lapsiobjektia, kuten luurankoa. Juuren skaalaa ei palauteta, joten vanhanmalliset skaalausanimaatiot tunnistetaan edelleen (katso [Skaalaus ja näkyvyysrajaus](/avatars/scaling-and-culling#legacy-scaling-animations)). Ennen versiota 2026.6.0 peli ei palauttanut juuren sijaintia ja kiertoa.

## Eleanimaatioiden korvauspaikat [#emote-slots]

| Korvauspaikka | Oletusleike |
|------|--------------|
| `Emote1` | `Wave` |
| `Emote2` | `Bow` |
| `Emote3` | `Die`, paikkaa käytetään myös taistelun kuolema-animaatioon (katso jäljempänä) |
| `Emote4` | `Backflip` |
| `Emote5` | `Point` |
| `Emote6` | `Sad` |
| `Emote7` | `Salute` |
| `Emote8` | `Dance` |

Quick Menun avatarin toimintosivulla on Emotes-luokka, jossa on kahdeksan painiketta. Painikkeessa näkyy kyseiseen korvauspaikkaan asetetun leikkeen nimi tai tyhjän paikan kohdalla yllä oleva oletusnimi. Pelaajat näkevät siis leikkeelle annetun nimen. Oletusniminen painike säilyttää kyseisen eleanimaation kuvakkeen, ja muilla nimillä käytetään mukautetun eleanimaation kuvaketta. Painikkeen painallus asettaa ydinparametrin `Emote` arvoksi korvauspaikan numeron 0,1 sekunniksi. Animator-ohjaimen täytyy siirtyä animaatiotilaan tämän arvon perusteella (katso [Animator-parametrit](/avatars/animator-parameters/)). Liikkuminen eleanimaation aikana asettaa parametrin `CancelEmote`, jonka perusteella oletusohjain poistuu eleanimaatiosta. Työpöytätilassa samat kahdeksan eleanimaatiota voi toistaa numeronäppäimillä 1...8.

## Vaihtovalintojen korvauspaikat [#toggle-slots]

| Korvauspaikka | Painikkeen oletusnimi | `Toggle`-arvo |
|------|---------------------|----------------|
| `ToggleDefault` | Default | `0` |
| `ToggleState1` | State 1 | `1` |
| `ToggleState2` | State 2 | `2` |
| `ToggleState3` | State 3 | `3` |
| `ToggleState4` | State 4 | `4` |
| `ToggleState5` | State 5 | `5` |
| `ToggleState6` | State 6 | `6` |
| `ToggleState7` | State 7 | `7` |

Samalla Quick Menun sivulla on Toggles-luokka, jossa on kahdeksan painiketta. Korvattujen vaihtovalintojen painikkeissa näkyvät niihin asetettujen animaatioleikkeiden nimet ja muissa oletusnimet. Painike asettaa ydinparametrin `Toggle` arvon, joka välittyy muille pelaajille liiketietojen mukana. Vaihtovalintojen tilat toimivat erillään Advanced Avatar Settings -asetuksista eivätkä kuluta niiden synkronointibudjettia. Työpöytätilassa Ctrl ja numeronäppäin 1...8 valitsevat vaihtovalinnan tilan väliltä `0` ... `7`.

## Istumisanimaatiot: `LocSitting` [#seat-animations-locsitting]

Kun maailman tai propin [CVR Interactable](/cck/components/cvr-interactable) -komponentin Sit At Position -toiminnolle on määritetty Overwrite Sit Animation, peli asettaa kyseisen leikkeen avatarin korvauspaikkaan `LocSitting` istumisen ajaksi ja palauttaa avatarin oman `LocSitting`-leikkeen, kun pelaaja nousee. Peli tekee vaihdon kaikkien pelaajien kopioihin avatarista. Muiden pelaajien peliasiakkaat tunnistavat istuimen pelaajan istumistilan ja sen perusteella, mihin istuimeen pelaaja on kiinnittynyt. Leike asetetaan uudelleen paikalleen myös, jos avatar latautuu tai vaihtuu pelaajan pysyessä istuimella. Ennen versiota 2026.4.0 istuimen animaatio näkyi vain paikallisessa avatarissa.

## Taistelun kuolema-animaatio: `Emote3` [#combat-death-animation-emote3]

[Combat System](/cck/components/combat-system) -komponenttia käyttävässä maailmassa muut pelaajat näkevät avatarin kuolema-animaation, kun pelaaja kaatuu taistelussa. Heidän peliasiakkaansa asettaa pelin oman kuolema-animaatioleikkeen avatarin korvauspaikkaan `Emote3`, toistaa paikan 3 animaation ja palauttaa avatarin oman `Emote3`-leikkeen Combat System -komponentin Respawn Time -ajan kuluttua. Maailma tai avatar ei voi valita kuolema-animaation leikettä, eikä sitä toisteta paikallisessa avatarissa. Animaation aikana muiden pelaajien kopiot avatarista ohittavat liiketietojen arvot `Grounded` ja `Emote`.

## Pelin käyttämät tasot [#layers-the-game-uses]

| Tason nimi | Pelin toiminta |
|------------|----------------------------|
| `Locomotion/Emotes` | Tarkistaa tasolla toistettavasta leikkeestä, onko eleanimaatio käynnissä |
| `LeftHand` | Asettaa painoksi `0` eleanimaation ajaksi ja `1` sen päätyttyä |
| `RightHand` | Sama kuin `LeftHand` |
| `Toggles` | Ei tee mitään. Nimi kuuluu vain oletusohjaimeen. |

Tasolla `Locomotion/Emotes` toistettava leike tulkitaan eleanimaatioksi, jos sen nimessä on merkkijono `Emote` tai nimi vastaa jotakin kahdeksasta eleanimaation nimestä. Näitä ovat korvaavien leikkeiden nimet sekä tyhjiksi jätettyjen paikkojen oletusnimet (`Wave`, `Bow` ja niin edelleen). Kaikki tällaiset leikkeet, myös itse tehdyt, kytkevät molemmat käsitasot pois käytöstä toiston ajaksi, jotta käsieleet eivät häiritse eleanimaatiota. Ensimmäisen eleanimaation jälkeen peli jättää kummankin käsitason painoksi `1`, vaikka ohjaimessa olisi alun perin ollut jokin muu paino.

Muiden pelaajien peliasiakkaissa olevissa avatarin kopioissa leikettä ei tarkisteta. Avatarin käyttäjän peliasiakas ilmoittaa liiketietojen mukana muille, että eleanimaatio on käynnissä. Vastaanottava peliasiakas säätää käsitasoja samalla tavalla, lakkaa seuraamasta käyttäjän liikkeenseurannasta saatua asentoa ja toistaa eleanimaatiota omalla `Animator`-komponentillaan animaation loppuun asti.

Jos tasolle `Locomotion/Emotes` tarvitaan leike, joka ei kytke käsitasoja pois käytöstä, anna sille nimi, joka ei sisällä merkkijonoa `Emote` eikä vastaa minkään eleanimaation nimeä. Leikkeen nimen muuttaminen voi helposti rikkoa ehdon, joten leikkeen sijoittaminen omalle tasolleen on varmempi ratkaisu.
