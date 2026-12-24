---
title: "Animator-parametrit"
description: "Avatarin Animator-parametrit, joita ChilloutVR lukee tai joihin se kirjoittaa. Kaikki 25 ydinparametria, niiden arvojen välittyminen muille pelaajille, paikallisten parametrien #-etuliite ja käyttö skripteissä."
tags: [avatars, animator, parameters, runtime]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarDefinitions (Assembly-CSharp.dll)"
sourceHash: "033705b54b1a"
---

Peli ohjaa avatarin Animator-komponentissa 25 ydinparametria, jotka on lueteltu tyypissä `AvatarDefinitions.CoreParameter`. Peli kirjoittaa ydinparametrin arvon, kun parametri on määritetty oikealla nimellä ja tyypillä. Ydinparametreihin ei voi kirjoittaa skripteillä, OSC:n kautta tai AAS-valikosta. Muiden pelaajien peliasiakkaat saavat ydinparametrien arvot avatarin käyttäjän liikepaketista tai laskevat ne itse. Muut parametrit synkronoituvat [Advanced Avatar Settingsin](/avatars/aas-bookkeeping/) kautta.

## Ydinparametrit [#core-parameters]

Kaikki 25 ydinparametria ovat vain luettavissa pelin oman käsittelyn ulkopuolella (katso [Parametrien asettaminen](/avatars/parameter-setters/)). Peli asettaa ydinparametrien arvot `AvatarAnimatorManager`-luokan tyypitettyjen ominaisuuksien kautta.

| Nimi | Tyyppi | Miten muut pelaajat saavat arvon | Huomioita |
| --- | --- | --- | --- |
| `MovementX` | `float` | liikepaketti | Sivuttaisliikkeen syöte. Paikallisella pelaajalla syöte kerrotaan juoksukertoimella ja jaetaan maailman juoksukertoimella. Kävellessä arvo jää alle arvon `1.0`, juostessa se saavuttaa arvon `1.0`. |
| `MovementY` | `float` | liikepaketti | Eteenpäin liikkumisen syöte. Skaalataan samalla tavalla. |
| `Grounded` | `bool` | liikelippu | Tosi, kun pelaaja on maassa, ui, istuu tai peli on tauolla. |
| `Crouching` | `bool` | liikelippu | Pelaaja on kyykyssä. |
| `Prone` | `bool` | liikelippu | Pelaaja on makuulla. |
| `Flying` | `bool` | liikelippu | Tosi, kun pelaaja lentää tai käyttää painottoman tilan ohjausta. |
| `Sitting` | `bool` | liikelippu | Tosi, kun pelaaja istuu istuimella. |
| `Swimming` | `bool` | liikelippu | Tosi, kun ohjain käyttää uintianimaatiota. |
| `GestureLeft` | `float` | liikepaketti | Vasemman käden ele. Katso [Käsieleet](/avatars/hand-gestures/). |
| `GestureRight` | `float` | liikepaketti | Oikean käden ele. |
| `GestureLeftIdx` | `int` | lasketaan paikallisesti | `Mathf.RoundToInt(GestureLeft)`, kirjoitetaan aina, kun `GestureLeft` kirjoitetaan. |
| `GestureRightIdx` | `int` | lasketaan paikallisesti | Sama oikealle kädelle. |
| `Toggle` | `int` | liikepaketti (tavu) | Valittu vaihtotila, arvot väliltä `0` ja `7`. |
| `Emote` | `int` | liikepaketti (tavu) | Arvo `0` tarkoittaa, ettei eleanimaatiota toisteta. Arvo väliltä `1` ja `8` toistaa vastaavan animaation (`Emote1` alkaen ja `Emote8` asti). Paikallisella pelaajalla arvo palaa arvoon `0` 0,1 sekunnin kuluttua. |
| `CancelEmote` | `bool` | lasketaan paikallisesti | Asetetaan, kun eleanimaatio pitää pysäyttää. Muiden pelaajien avatarien kopioille arvo lasketaan joka ruudulla jäljempänä kuvatulla tavalla. |
| `AFK` | `bool` | liikelippu | Tosi, kun VR:n AFK-tunnistus on käytössä ja lasit on otettu pois päästä tai kun AFK-valinta on käytössä. |
| `IsLocal` | `bool` | lasketaan paikallisesti | `true` paikallisella avatarilla, `false` kaikilla muilla kopioilla. |
| `IsFriend` | `bool` | lasketaan paikallisesti | Onko avataria katsova pelaaja sen käyttäjän kaveri. Paikallisella avatarilla aina `false`. |
| `DistanceTo` | `float` | lasketaan paikallisesti | Paikallisen pelaajan etäisyys tähän avatariin metreinä. Paikallisella avatarilla `0`. |
| `VisemeIdx` | `int` | lasketaan paikallisesti | Nykyinen viseemi väliltä `0` ja `14`, vastaanottajan omasta huulisynkronoinnista. |
| `VisemeLoudness` | `float` | lasketaan paikallisesti | Viseemin voimakkuus. Viseemipohjaisessa huulisynkronoinnissa arvo on `1 - peak`, kun viseemi on `0` eli hiljaisuus. Käännä arvo, jos haluat käyrän kuvaavan puhetta. Yhden blendshapen ja leukaluun tiloissa arvo on paino sellaisenaan. |
| `VelocityX` | `float` | lasketaan paikallisesti | X-suunnan nopeus maailmankoordinaatistossa. Paikallisella avatarilla käytetään ohjaimen nopeutta, muiden pelaajien avatareilla verkon kautta saatua juuren nopeutta. |
| `VelocityY` | `float` | lasketaan paikallisesti | Y-suunnan eli pystysuunnan nopeus maailmankoordinaatistossa. |
| `VelocityZ` | `float` | lasketaan paikallisesti | Z-suunnan nopeus maailmankoordinaatistossa. |
| `IsAnimatorEnabled` | `bool` | lasketaan paikallisesti | `true` alustuksesta lähtien. Toisen pelaajan avatarilla arvo on `false`, kun peli rajaa avatarin pois näkymän, etäisyyden tai arvoluokan perusteella. |

Peli säilyttää oman kopion kaikista ydinparametrien arvoista ja kirjoittaa koko kopion Animatoriin avatarin alustuksessa, korvaavan animaatioleikkeen (istumis- tai kuolema-animaation) käyttöönoton jälkeen, toisen pelaajan avatarin humanoidimäärityksen vaihtuessa ja piilotetun avatarin tullessa jälleen näkyviin. Näissä tilanteissa pelin tallentamat arvot korvaavat ohjaimen oletusarvot. Kopiossa parametrin `IsAnimatorEnabled` alkuarvo on `true` ja parametrin `DistanceTo` alkuarvo on `-1`, joten peli kirjoittaa jokaisen avatarin alustuksessa parametrin `IsAnimatorEnabled` arvoksi `true`, myös paikallisella avatarilla. Peli seuraa kopiossa parametrien `GestureLeftIdx` ja `GestureRightIdx` arvoja silloinkin, kun niitä ei ole määritetty ohjaimessa, joten `Player.Core` palauttaa ne Luassa aina.

### Ydinparametrien muutokset [#what-changed]

`Swimming`, `AFK` ja `IsAnimatorEnabled` kuuluvat nyt ydinparametreihin. Aiemmissa buildeissa `Swimming` ja `AFK` olivat paikallisia parametreja, joihin sai kirjoittaa. Nyt ne ovat vain luettavissa ja niiden arvot välittyvät muille pelaajille liikelippuina. `IsAnimatorEnabled` on kokonaan uusi parametri.

## Ydinparametrien arvojen välittyminen muille pelaajille [#how-core-values-reach-other-players]

Avatarin käyttäjän peliasiakas lähettää liikepaketissa arvot `MovementX`, `MovementY`, `GestureLeft` ja `GestureRight` liukulukuina, arvot `Emote` ja `Toggle` tavuina sekä arvot `Grounded`, `Sitting`, `Crouching`, `Flying`, `Prone`, `Swimming` ja `AFK` lippubitteinä. Kukin vastaanottava peliasiakas kirjoittaa arvot kyseisen avatarin paikalliseen kopioon joka ruudun päivityksessä. Liikepaketissa on edelleen `CancelEmote`-bitti, mutta vastaanottajat ohittavat sen.

Jos toisen pelaajan avatar toistaa taistelun kuolema-animaatiota, peliasiakas ohittaa liikepaketin `Grounded`- ja `Emote`-arvot animaation loppuun asti.

Kukin vastaanottaja laskee oman tilansa perusteella loput arvot (`GestureLeftIdx`, `GestureRightIdx`, `CancelEmote`, `IsLocal`, `IsFriend`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness`, `VelocityX/Y/Z` ja `IsAnimatorEnabled`).

Toisen pelaajan avatarilla ruutukohtainen päivitys asettaa parametrin `CancelEmote` arvoksi `true` vain, jos eleanimaatio on käynnissä ja pelaajalta tulee liikesyötettä eikä taistelun kuolema-animaatio ole käynnissä. Muulloin arvo on `false`. Peli pakottaa arvoksi `true` seuraavaan tavalliseen päivitykseen asti myös silloin, kun piilotettu avatar tulee jälleen näkyviin tai kuolema-animaatio alkaa tai päättyy. Ennen versiota 2026.4.0 vastaanottajat käyttivät avatarin käyttäjän liikepaketissa lähettämää `CancelEmote`-lippua.

## Paikallisten parametrien etuliite `#` [#local-only--prefix]

Nimen alussa oleva `#` tekee parametrista paikallisen.

```csharp
public static bool IsLocalParameter(string name) => name.StartsWith("#");
```

Paikalliset parametrit ja `Trigger`-parametrit eivät synkronoidu, joten ne eivät vie tilaa AAS:n bittibudjetista. Aloita parametrin nimi merkillä `#`, jos parametri kuvaa esimerkiksi valikon tilaa tai virheenkorjauksen vaihtovalintaa tai jos arvo on muusta syystä rajattava paikalliseen peliasiakkaaseen.

## Muiden parametrien AAS-synkronointi [#everything-else-aas-sync]

Parametri voi synkronoitua AAS:n kautta, jos se ei ole paikallinen, laukaisin tai ydinparametri eikä animaatiokäyrä ohjaa sitä. Synkronointi edellyttää lisäksi, että AAS on käytössä `CVRAvatar`-komponentissa (`avatarUsesAdvancedSettings`) ja että parametri mahtuu 3 200 bitin budjettiin. Katso [AAS-synkronointi ja profiilit](/avatars/aas-bookkeeping/).

## Käyttö skripteissä [#scripting-view]

Lua-skriptit voivat lukea `Player.Core`-rajapinnasta (katso [PlayerAPI](/lua/api/player-api#core-parameters)) ydinparametrit `MovementX`, `MovementY`, `Grounded`, `Crouching`, `Prone`, `Flying`, `Sitting`, `Swimming`, `GestureLeft`, `GestureLeftIdx`, `GestureRight`, `GestureRightIdx`, `Toggle`, `Emote`, `CancelEmote`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness` ja `AFK`.

Parametrit `IsLocal`, `IsFriend`, `IsAnimatorEnabled` ja `VelocityX/Y/Z` puuttuvat `Player.Core`-rajapinnasta. Lue niiden arvot suoraan avatarilta metodilla `Avatar.GetParameterAsBool` tai `GetParameterAsFloat`, jos parametrit on määritetty avatarissa.
