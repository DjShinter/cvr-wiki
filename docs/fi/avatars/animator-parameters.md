---
title: "Animator-parametrit"
description: "Avatarin Animatorin parametrit, joita ChilloutVR lukee tai kirjoittaa. Kaikki 25 ydinparametria, niiden välittyminen muille, paikallisten parametrien #-etuliite ja käyttö skripteissä."
tags: [avatars, animator, parameters, runtime]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarDefinitions (Assembly-CSharp.dll)"
sourceHash: "627de9fda7c4"
---

Peli ohjaa avatarisi Animatorissa 25 parametria, jotka on lueteltu tyypissä `AvatarDefinitions.CoreParameter`. Kun määrität parametrin oikealla nimellä ja tyypillä, peli kirjoittaa sen arvon puolestasi. Skriptit, OSC ja AAS-valikko eivät voi kirjoittaa näihin parametreihin. Muiden pelaajien pelissä arvot saadaan joko liikepaketistasi tai laskemalla ne paikallisesti. Muut parametrit synkronoituvat [Advanced Avatar Settingsin](/avatars/aas-bookkeeping/) kautta.

## Ydinparametrit

Kaikki 25 ydinparametria ovat ulkopuolisille kirjoittajille vain luettavissa (katso [Parametrien asettaminen](/avatars/parameter-setters/)). Peli kirjoittaa niihin `AvatarAnimatorManager`-luokan tyypitettyjen ominaisuuksien kautta.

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
| `CancelEmote` | `bool` | liikelippu | Asetetaan, kun eleanimaatio pitää pysäyttää. Toisten pelaajien avatarit asettavat sen myös aina, kun pelaaja liikkuu. |
| `AFK` | `bool` | liikelippu | Tosi, kun VR:n AFK-tunnistus on käytössä ja lasit on otettu pois päästä tai kun AFK-valinta on käytössä. |
| `IsLocal` | `bool` | lasketaan paikallisesti | `true` paikallisella avatarilla, `false` kaikilla muilla kopioilla. |
| `IsFriend` | `bool` | lasketaan paikallisesti | Onko avataria katsova pelaaja sen käyttäjän kaveri. Paikallisella avatarilla aina `false`. |
| `DistanceTo` | `float` | lasketaan paikallisesti | Paikallisen pelaajan etäisyys tähän avatariin metreinä. Paikallisella avatarilla `0`. |
| `VisemeIdx` | `int` | lasketaan paikallisesti | Nykyinen viseemi väliltä `0` ja `14`, vastaanottajan omasta huulisynkronoinnista. |
| `VisemeLoudness` | `float` | lasketaan paikallisesti | Viseemin voimakkuus. Viseemipohjaisessa huulisynkronoinnissa arvo on `1 - peak`, kun viseemi on `0` eli hiljaisuus. Käännä arvo, jos haluat käyrän kuvaavan puhetta. Yhden blendshapen ja leukaluun tiloissa arvo on paino sellaisenaan. |
| `VelocityX` | `float` | lasketaan paikallisesti | X-suunnan nopeus maailmankoordinaatistossa. Paikallisella avatarilla käytetään ohjaimen nopeutta, muiden pelaajien avatareilla verkon kautta saatua juuren nopeutta. |
| `VelocityY` | `float` | lasketaan paikallisesti | Y-suunnan eli pystysuunnan nopeus maailmankoordinaatistossa. |
| `VelocityZ` | `float` | lasketaan paikallisesti | Z-suunnan nopeus maailmankoordinaatistossa. |
| `IsAnimatorEnabled` | `bool` | lasketaan paikallisesti | Arvoksi tulee `true`, kun toisen pelaajan avatar latautuu, ja `false`, kun peli rajaa avatarin pois näkymän, etäisyyden tai arvoluokan perusteella. Peli ei kirjoita arvoa paikallisella avatarilla, joten aseta sen oletusarvoksi `true`. |

:::note[Coming in public-nightly]
Koontiversiosta 27075534 (2026-12-02) lähtien peli pitää oman kopion jokaisesta ydinparametrin arvosta. Peli kirjoittaa sen Animatoriin, kun se alustaa avatarin, ottaa käyttöön korvaavan animaatioleikkeen (istumis- tai kuolema-animaation), vaihtaa toisen pelaajan avatarin humanoidimäärityksen tai tuo piilotetun avatarin taas näkyviin. Näissä tilanteissa arvot korvaavat ohjaimen oletusarvot. Kopiossa parametrin `IsAnimatorEnabled` alkuarvo on `true` ja parametrin `DistanceTo` alkuarvo on `-1`. Paikallisen avatarin alustuksessa peli kirjoittaa nyt parametrin `IsAnimatorEnabled` arvoksi `true`, joten yllä olevassa taulukossa suositeltua ohjaimen oletusarvoa ei enää tarvita.
:::

:::note[Coming in public-nightly]
Koontiversiosta 27075534 (2026-12-02) lähtien peli seuraa parametreja `GestureLeftIdx` ja `GestureRightIdx`, vaikka ohjain ei määrittäisi niitä. Luassa `Player.Core` palauttaa siis aina niiden arvot. Toisten pelaajien avatareilla tavallinen kuvakohtainen päivitys asettaa parametrin `CancelEmote` arvoksi `true` vain, jos eleanimaatio on käynnissä ja pelaajalta tulee liikesyötettä eikä taistelun kuolema-animaatio ole käynnissä. Muulloin se asettaa arvoksi `false`. Aiemmin päivitys käytti avatarin käyttäjän lähettämää lippua. Peli asettaa arvoksi edelleen itse `true`, kun piilotettu avatar tulee jälleen näkyviin tai kuolema-animaatio alkaa tai päättyy. Arvo pysyy voimassa seuraavaan kuvakohtaiseen päivitykseen asti.
:::

### Muutokset aiempiin koontiversioihin

`Swimming`, `AFK` ja `IsAnimatorEnabled` ovat nyt ydinparametreja. Aiemmissa koontiversioissa parametreihin `Swimming` ja `AFK` pystyi kirjoittamaan, ja ne olivat vain paikallisia. Nyt ne ovat vain luettavissa ja välittyvät muille pelaajille liikelippuina. `IsAnimatorEnabled` on uusi parametri.

## Miten ydinparametrien arvot välittyvät muille pelaajille

Liikepakettisi sisältää parametrit `MovementX`, `MovementY`, `GestureLeft` ja `GestureRight` liukulukuina, parametrit `Emote` ja `Toggle` tavuina sekä parametrit `Grounded`, `Sitting`, `Crouching`, `Flying`, `Prone`, `CancelEmote`, `Swimming` ja `AFK` lippubitteinä. Jokaisen muun pelaajan peli kirjoittaa nämä arvot avatarisi kopioon jokaisessa kuvassa.

Kukin vastaanottaja laskee loput arvot oman tilansa perusteella. Näitä ovat `GestureLeftIdx`, `GestureRightIdx`, `IsLocal`, `IsFriend`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness`, `VelocityX/Y/Z` ja `IsAnimatorEnabled`.

Taistelun kuolema-animaatio on poikkeus. Toisten pelaajien avatarit ohittavat paketista tulevat `Grounded`- ja `Emote`-arvot, kunnes animaatio päättyy.

:::note[Coming in public-nightly]
Koontiversiosta 27075534 (2026-12-02) lähtien `CancelEmote`-bitti kulkee yhä liikepaketissasi, mutta vastaanottajat ohittavat sen. Kukin vastaanottaja laskee arvon `CancelEmote` sen mukaan, onko eleanimaatiosi käynnissä ja liikutko. Se kuuluu siis yllä lueteltuihin paikallisesti laskettaviin arvoihin.
:::

## Paikallisen parametrin etuliite `#`

Parametri on paikallinen, jos sen nimi alkaa merkillä `#`.

```csharp
public static bool IsLocalParameter(string name) => name.StartsWith("#");
```

Paikalliset parametrit ja `Trigger`-parametrit eivät synkronoidu eivätkä vie tilaa AAS-budjetista. Aloita nimi merkillä `#`, jos parametri kuvaa esimerkiksi valikon tilaa, kytkee päälle virheenkorjaustoiminnon tai sen pitää muuten jäädä vain omaan peliisi.

## Muiden parametrien AAS-synkronointi

Advanced Avatar Settings voi synkronoida parametrin, jos se ei ole paikallinen, laukaisin tai ydinparametri eikä animaatiokäyrä ohjaa sitä. Lisäksi Advanced Avatar Settingsin on oltava käytössä `CVRAvatar`-komponentissa (`avatarUsesAdvancedSettings`), ja parametrin on mahduttava 3200 bitin budjettiin. Katso [AAS-synkronointi ja profiilit](/avatars/aas-bookkeeping/).

## Käyttö skripteissä

Lua-skriptit voivat lukea osan ydinparametreista `Player.Core`-rajapinnan kautta (katso [PlayerAPI](/lua/api/player-api#core-parameters)): `MovementX`, `MovementY`, `Grounded`, `Crouching`, `Prone`, `Flying`, `Sitting`, `Swimming`, `GestureLeft`, `GestureLeftIdx`, `GestureRight`, `GestureRightIdx`, `Toggle`, `Emote`, `CancelEmote`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness` ja `AFK`.

`IsLocal`, `IsFriend`, `IsAnimatorEnabled` ja `VelocityX/Y/Z` eivät kuulu `Player.Core`-rajapintaan. Jos avatar määrittää ne, lue ne avatarilta metodeilla `Avatar.GetParameterAsBool` tai `GetParameterAsFloat`.
