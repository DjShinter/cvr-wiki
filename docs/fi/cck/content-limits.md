---
title: "Sisällön rajat"
description: "Nykyisen peliversion avatareille, propeille ja maailmoille latauksessa asettamat ehdottomat rajat ja niiden ylittämisen seuraukset."
tags: [cck, avatars, props, worlds, limits, reference]
source: "ABI_RC.Core.Util.ContentFiltering.ContentFilter (Assembly-CSharp.dll)"
sourceHash: "42c587c92313"
---

Ennen kuin avatar, propi tai maailma tulee näkyviin, peli poistaa sisältösuodattimella kielletyt komponentit ja soveltaa kiinteitä rajoja. Alla olevia sisältötyyppikohtaisia rajoja tarvitaan, kun arvioidaan, toimiiko editorissa rakennettu sisältö myös pelissä.

Tiedot on tarkistettu vakaalla versiolla 2026.4.0 (public, koontitunnus 27217636) ja vastaavalla skriptausversiolla (public-scripting, koontitunnus 27217775). Eri sisältötyypeille sallitut komponentit on lueteltu sivulla [Sallitut komponentit](/cck/allowed-components).

## Rajojen soveltaminen [#how-the-filter-applies-limits]

Suodatin (`ABI_RC.Core.Util.ContentFiltering.ContentFilter`) käy läpi kaikki sisällön juuren alla olevat komponentit, myös passiivisissa objekteissa, Unityn `GetComponentsInChildren`-järjestyksessä. Tarkistuksessa hylätty komponentti tuhotaan, samoin saman GameObjectin komponentit, jotka edellyttävät sitä määritteellä `[RequireComponent]`. Lukumäärärajan täyttyessä ensimmäiset komponentit säilyvät ja myöhemmät poistetaan. Näin esimerkiksi syvällä hierarkiassa tai myöhemmin läpikäytävässä lapsiobjektissa oleva lähde voi poistua.

Avatarit ja propit suodatetaan kahdesti, ensin sisältöpaketin prefabia valmisteltaessa ja sitten kunkin kopion luonnissa. Maailmoissa molemmat vaiheet tehdään näkymän latauksessa. Kopiokohtainen työ eli materiaalien kopiointi ja lukumäärärajojen tarkistaminen jaetaan usealle ruudulle. Kaikki meneillään olevat lataukset jakavat 3 ms:n ruutukohtaisen aikabudjetin. Jos jokin komponentti puuttuu pelissä, ota kokeellinen sisältösuodatuksen yksityiskohtainen lokitus käyttöön. Loki näyttää jokaisen tuhotun komponentin ja poistamisen syyn.

## Avatarit [#avatars]

| Rajoitus | Arvo | Seuraus |
|-------|-------|----------------------|
| Äänilähteet | 100 avataria kohden | Järjestyksessä 101. `AudioSource` ja sitä seuraavat poistetaan. |
| Äänisuodattimet | 100 avataria kohden | Mukaan lasketaan Unityn kuusi äänisuodatinkomponenttia ja `SteamAudioSource`. Ylimääräiset komponentit poistetaan. |
| Aktiiviset osoittimet ja laukaisimet | Omalla avatarilla 256, muiden pelaajien avatareilla 64 | Avatarin vanhin rekisteröity kontakti poistetaan uuden tieltä. Katso [Osoittimet ja laukaisimet](#pointers-and-triggers). |
| Kamerat | Target Texture vaaditaan | Kamera poistetaan, jos tekstuuria ei ole määritetty. Depth rajataan välille 1 ja 99. |
| `RectTransform` | Kielletty | Koko GameObject lapsineen poistetaan, koska suodatin poistaa kielletyn Transform-komponentin tuhoamalla sen GameObjectin. |
| Tasot | Pelin määräämät | Oman avatarin objektit siirretään tasolle 8 (PlayerLocal) ja muiden pelaajien avatarien objektit tasolle 10 (PlayerNetwork). |
| Tunnisteet | Nollataan | Jokaisen GameObjectin tunnisteeksi asetetaan `Untagged`. |
| Renderöijien piirtojärjestys | Oletustaso, järjestysluku enintään 1 | `sortingLayerID` nollataan ja `sortingOrder` rajataan enintään arvoon 1. |
| Muut törmäyttimet kuin laukaisutörmäyttimet | Vain oman avatarin lonkkaluun alla | Muualta ne poistetaan. Säilyviin törmäyttimiin lisätään kinemaattinen `Rigidbody`, jos sellaista ei ole. Sääntö ei koske oman avatarin laukaisutörmäyttimiä. |
| Hiukkasten törmäykset | Hiukkaset eivät osu tasoon 2 (Ignore Raycast) | Taso poistetaan kentästä `collidesWith`, ja `colliderForce` rajataan enintään arvoon 1 000 000. |
| Skriptien käynnistys | 30 sekuntia | Skriptausversiossa avatarin Lua-skriptien on käynnistyttävä kokonaan ajassa `ContentLoadMeta.TaskTimeoutSeconds`, tai avatarin lataus keskeytyy virheeseen ”Async Error”. |

Vain paikalliselle avatarille sallitut komponentit, kuten [FPR Exclusion](/cck/components/fpr-exclusion) ja [CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger), poistetaan muiden pelaajien näkemistä kopioista.

## Propit [#props]

| Rajoitus | Arvo | Seuraus |
|-------|-------|----------------------|
| Äänilähteet | 100 propia kohden | Myöhemmät `AudioSource`-komponentit poistetaan. |
| Äänisuodattimet | 100 propia kohden | Lasketaan kuten avatareilla. |
| Videosoittimet | 1 propia kohden | Vain ensimmäinen [CVR Video Player](/cck/components/cvr-video-player) säilytetään. |
| Aktiiviset osoittimet ja laukaisimet | 64 propia kohden | Propin vanhin rekisteröity kontakti poistetaan. |
| Canvas-komponentit | Vain World Space | Screen Space Overlay- tai Screen Space Camera -tilassa oleva `Canvas` poistetaan GameObjectinsa ja sen lasten kanssa. |
| Kamerat | Target Texture vaaditaan | Kamera poistetaan, jos tekstuuria ei ole määritetty. Depth rajataan välille 1 ja 99. |
| Tasot | 0, 1, 2, 4, 5, 6, 7, 11 ja 12 | Muu taso vaihdetaan tasoksi 0 (Default). |
| Tunnisteet | Nollataan | Jokaisen GameObjectin tunnisteeksi asetetaan `Untagged`. |
| Renderöijien piirtojärjestys | Oletustaso, järjestysluku enintään 1 | Sama kuin avatareilla. |
| Sisäkkäiset sisältöjuuret | Kielletty | Juuren [CVR Spawnable](/cck/components/cvr-spawnable) on itse propi. Propin sisältä poistetaan toinen `CVRSpawnable` tai `CVRAvatar`. |
| [CVR Interactable](/cck/components/cvr-interactable) | Vain propien laukaisimet | Propien luetteloon kuulumattomat laukaisimet poistetaan, kaikkien toimintojen suoritustavaksi asetetaan Local Not Networked ja Spawn Object -operaatiot poistetaan. |
| Vain paikalliset Lua-skriptit | Vain propin maailmaan tuoneella pelaajalla | `CVRLuaClientBehaviour`, jonka Local Only on käytössä, poistetaan kaikilta muilta pelaajilta. |
| Hiukkasten törmäykset | Sama kuin avatareilla | Taso 2 poistetaan ja `colliderForce` rajataan enintään arvoon 1 000 000. |
| Skriptien käynnistys | 30 sekuntia | Sama kuin avatareilla. Propin lataus keskeytyy virheeseen ”Async Error”. |

Sallitut tasot ovat Default (0), TransparentFX (1), Ignore Raycast (2), Water (4), UI (5), PassPlayer (6), BlockPlayer (7), MirrorReflection (11) ja CameraOnly (12).

## Maailmat [#worlds]

| Rajoitus | Arvo | Seuraus |
|-------|-------|----------------------|
| Äänilähteet, suodattimet ja videosoittimet | Ei enimmäismäärää | Maailman profiili ei rajoita määrää. |
| Aktiiviset osoittimet ja laukaisimet | 4 096:n yhteisrajasta jäljellä oleva määrä | Maailmalla ei ole sisältökohtaista rajaa. Koko näkymän raja jaetaan kaikkien avatarien ja propien kanssa. |
| Varatut tasot | 9, 13, 14 ja 15 | Tasolla PlayerClone (9), kahdella varatulla CVR-tasolla (13 ja 14) tai tasolla UIInternal (15) olevat objektit siirretään tasolle 0. Sama koskee `Terrain`-komponentin puuprefabeja. |
| Tunnisteet | Nollataan | Jokaisen GameObjectin tunnisteeksi asetetaan `Untagged`. |
| Kamerat | Depth 1:stä 99:ään | Depth rajataan sallitulle välille. Kamera, jolla ei ole Target Texturea, säilytetään mutta poistetaan käytöstä. |
| `CVRWorld` | Täsmälleen yksi, pakollinen | Jos näkymässä ei ole [CVR World](/cck/components/cvr-world) -komponenttia, lataus epäonnistuu. |
| LOD-kerroin | 2, kun näkökenttä on 60 astetta | Peli asettaa arvon maailman jokaisella latauskerralla kaavalla `2 * tan(fov / 2) / tan(30)` aktiivisen kameran näkökentän mukaan. |

## Osoittimet ja laukaisimet [#pointers-and-triggers]

[CVR Pointer](/cck/components/cvr-pointer) ja laukaisinkomponentit toimivat ilman Unityn törmäyttimiä. Kukin muuttuu kontaktilähettimeksi tai -vastaanottimeksi järjestelmässä `NAK.Contacts.ContactManager`. Järjestelmän kiinteät rajat tulevat tyypistä `NAK.Contacts.ContactLimits`.

| Rajoitus | Arvo | Seuraus |
|-------|-------|----------------------|
| Näkymän kontaktit | 4 096 | Näkymän täytyttyä vasta käyttöönotettuja osoittimia tai laukaisimia ei rekisteröidä. |
| Oma avatar | 256 | Kun uusi kontakti otetaan käyttöön, avatarin vanhin rekisteröity kontakti poistetaan rekisteristä. |
| Muiden pelaajien avatarit | 64 kullekin | Sama poistotapa. |
| Kukin propi | 64 | Sama poistotapa. |
| Maailma | Ei omaa rajaa | Vain 4 096 kontaktin yhteisraja koskee maailmaa. |
| Pelin pelaajille lisäämät osoittimet | Ei lasketa avatarikohtaiseen rajaan | Automaattiset Head-, Hand-, Finger-, Foot-, Torso- ja Mouth-osoittimet kuuluvat pelaajalle. Ne eivät vie paikkoja avatarin 256 tai 64 kontaktin rajasta, mutta sisältyvät 4 096 kontaktin yhteisrajaan. |
| Tyypit laukaisinta kohden | 16 | Sallituista tyypeistä käytetään vain 16 ensimmäistä. Jos laukaisimella on sallittujen osoittimien luettelo, se korvaa tyypit ja siitäkin käytetään vain 16 ensimmäistä. |
| Hiukkasosoittimet | 2 kontaktia kullekin | Particle Systemin osoittimella on kaksi uudelleenkäytettävää pallolähetintä. Osoitin käyttää enintään kahta saapuvaa hiukkasta laukaisutapahtumaa kohden, ja kukin lähetin pysyy aktiivisena 10 ruutua. |
| Uudet törmäysparit | 512 ruutua kohden | Ylimääräisiä pareja ei kerätä kyseisellä ruudulla. |

Vain käytössä olevat kontaktit lasketaan. Rekisteristä poistettu osoitin palaa rekisteriin vasta, kun sen GameObject tai komponentti poistetaan käytöstä ja otetaan taas käyttöön. Tunnisteita verrataan pieniksi kirjaimiksi muunnettuina, joten `Hand` ja `hand` täsmäävät.

## Renderöinti ja tekstuurit [#rendering-and-textures]

| Asetus | Arvo | Vaikutus |
|---------|-------|--------|
| Meshin luupainot | 4 luuta verteksiä kohden | Pelin molemmat laatutasot (Low PC ja High PC) käyttävät neljää painoa, joten ylimääräiset painot hylätään. |
| Mipmapien suoratoisto | Käytössä oletusarvoisesti | Tekstuuribudjetti on 80 prosenttia näytönohjaimen muistista megatavuina. Jos tulos on alle 2 048 Mt, suoratoisto poistetaan käytöstä. Pelaaja voi poistaa sen käytöstä kokeellisissa asetuksissa. |
| Mipmap-tason vähennys | Enintään 2 | Peli voi pienentää tekstuuria enintään kaksi mip-tasoa. |
| Nimikylttien renderöintijono | 3010 | Nimikylttien teksti, ilmaisinkyltit ja chatkuplat piirretään jonossa 3010. Suuremman jonon materiaalit piirretään niiden jälkeen ja voivat peittää ne. |
| Kameran Depth | 1:stä 99:ään | Koskee kaikkia sisältötyyppejä. |

Mipmapien suoratoisto koskee vain tekstuureja, joiden tuonnissa Streaming Mipmaps on käytössä. Luupainot ja mipmap-tason vähennys määräytyvät pelin laatuasetuksista.

## Avatarin skaalaus ja maailman rajat [#player-scaling-and-world-bounds]

| Rajoitus | Arvo | Seuraus |
|-------|-------|----------------------|
| Pelaajan itse asettama avatarin korkeus | 0,2 m:stä 5 m:iin | Eleellä ja valikolla asetettava skaalaus rajataan arvoilla `UniversalScaling.UserMinHeight` ja `UserMaxHeight`. |
| Muusta lähteestä asetettu avatarin korkeus | 0,01 m:stä 10 000 m:iin | `AbsoluteMinHeight` ja `AbsoluteMaxHeight` koskevat OSC:n ja pelin itsensä asettamia korkeuksia. |
| Etäisyys maailman origosta | 50 000 m | `CVRTools.MaxWorldBounds`. Rajan ulkopuolelle johtava teleportointi tai siirto estetään. Istuutuminen rajan ulkopuolella olevalle istuimelle tai päätyminen rajan ulkopuolelle palauttaa pelaajan aloituspisteeseen. |

Palautuskorkeus tarkistetaan erikseen. Katso [CVR World](/cck/components/cvr-world).

## Katsojan asettamat rajat [#limits-viewers-set]

Osa poistoista riippuu sisällön katsojan asetuksista. Pelaajan sisältösuodatin määrittää erikseen kavereille ja muille pelaajille, poistetaanko avatareista ja propeista esimerkiksi ääni, äänisuodattimet, pitkän kantaman ääni, hiukkaset, kamerat, valot, törmäyttimet, dynaamiset luut, skriptit tai mukautetut varjostimet. Komponenttien kategoriat on lueteltu sivulla [Sallitut komponentit](/cck/allowed-components). Pitkän kantaman äänen lähteen Spatial Blend on alle 1.

Pelaaja voi asettaa enimmäislatauskoon. Se koskee vain avatareja, on oletusarvoisesti pois käytöstä (0) eikä koske omaa avataria. Rajan ylittävästä avatarista näytetään ”Blocked by Max Size”.

Kokeellinen Advanced Safety on oletusarvoisesti pois käytöstä. Se ohittaa kaverit, ellei pelaaja ota asetusta käyttöön myös heille, ja asettaa avatareille ja propeille seuraavat oletusrajat.

| Advanced Safety -raja | Oletus |
|-----------------------|---------|
| Transform-komponentit | 3 000 |
| Hierarkian syvyys | 50 |
| Äänilähteet | 128 |
| Rigidbody-komponentit | 32 |
| Rajoitteet | 512 |
| Törmäyttimet | 256 |
| Animator-komponentit | 64 |
| Valot (pois lukien Not Important -valot) | 2 |
| Hiukkaset | 1 000 000 |
| Hiukkasnauhat | 10 000 |
| Meshit | 100 |
| Monikulmiot | 2 000 000 |
| Projector-komponentit | 20 |

Kun Advanced Safety on käytössä, peli sallii enintään 10 000 hiukkaspurkausta, 256 hiukkasten törmäysmuotoa, 100 000 mesh-hiukkasten monikulmiota, 750 materiaalia ja 512 000 jousiliitosten arvoa. Peli säilyttää ensin aktiivisten, hierarkian pinnassa olevien objektien komponentit ja poistaa loput.

## Aiempien julkaisutietojen rajat [#limits-from-older-release-notes]

Osa aiemmissa julkaisuissa ilmoitetuista rajoista on poistunut. Lataus- ja suodatuskoodi ei enää laske renderöijiä, joten version 2025r181 raja 1 000 renderöijää avataria tai propia kohden ei päde. Myös version 2022r170 RectMask2D-sääntö (yksi maski propia kohden ja enintään 250 renderöijää sen alla) on poistunut. `RectMask2D` on sallittu propeissa ja maailmoissa. Versiossa 2026r181 ilmoitettu 256 osoittimen raja koskee vain omaa avataria. Muiden pelaajien avatarien raja on 64.

## Aiheesta lisää [#related]

Toteutukseen liittyvät tyypit `ABI_RC.Core.Util.ContentFiltering.ContentFilter`, `ABI_RC.Core.Util.ContentFiltering.ComponentHandlers`, `ABI_RC.Core.Util.ContentFiltering.ContentProfiles`, `ABI_RC.Core.Util.ContentFiltering.ContentPermissions`, `ABI_RC.Core.Util.ContentFiltering.AdvancedSafety`, `ABI_RC.Systems.ContentLoading.ContentLoadMeta`, `NAK.Contacts.ContactManager`, `NAK.Contacts.ContactLimits`, `ABI_RC.Systems.AvatarScaling.UniversalScaling` ja `ABI_RC.Core.CVRTools` ovat kokoonpanossa `Assembly-CSharp.dll`. Suodatuksessa säilyvät komponentit on lueteltu sivulla [Sallitut komponentit](/cck/allowed-components) ja skriptien budjetit sivulla [WASM-rajat](/wasm/limits).
