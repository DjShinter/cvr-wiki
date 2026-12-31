---
title: "OSC-kasvonseuranta"
description: "OSC-kasvonseuranta avatarissa: /avatar/parameters-liukuluvut, silmien ja Unified Expressions -nimet, v2/-etuliite, OSCQuery ja kasvojen binäärilohko."
tags: [avatars, osc, face-tracking, animator]
source: "ABI_RC.Systems.OSC.Modules.OSCAvatarModule (Assembly-CSharp.dll)"
sourceHash: "02034ee2f5f5"
---

Tietokoneen kasvonseurantasovellukset voivat ohjata avatarin kasvoja OSC:n kautta joko yksittäisillä liukuluvuilla osoitteessa `/avatar/parameters/<Name>` tai yhdellä 102 tavun binäärilohkolla osoitteessa `/tracking/face/v1`. Peli lukee kumpaakin muotoa, kun kasvonseurantamoduuliksi on valittu OSC. Ilmeet näkyvät avatarissa [CVR Face Tracking](/cck/components/cvr-face-tracking) -komponenttien kautta. Tällä sivulla luetellaan parametrinimet ja tavujärjestys. Portit ja muut OSC-toiminnot kuvataan sivulla [OSC](/avatars/osc/).

## Käyttöönotto [#turning-it-on]

Valitse OSC kohdissa Settings > Implementation > Face tracking > Eye Tracking Module ja Mouth Tracking Module. Moduulit voi valita toisistaan riippumatta. Myös OSC:n on oltava käytössä (katso [OSC](/avatars/osc/)). OSC-moduuli ilmoittaa seurantatietoa vain palvelimen ollessa käynnissä. Kun viimeisen tunnistetun arvon saapumisesta on kulunut 5 sekuntia, moduuli lakkaa ilmoittamasta seurantatietoa, kunnes uutta tietoa saapuu. [Parametrivirtojen](/avatars/parameter-streams/) tyypit Local Player Eye Tracking ja Local Player Mouth Tracking lukevat samaa tilaa.

## Liukulukujen välitys Animatoriin ja kasvonseurantaan [#floats-feed-the-animator-and-face-tracking]

Jokainen osoitteeseen `/avatar/parameters/<Name>` lähetetty liukuluku vaikuttaa kahdella tavalla. Arvo kirjoitetaan täsmälleen samannimiseen Animator-parametriin, jos avatarille on määritetty sellainen, aivan kuten muissakin OSC:n parametrikirjoituksissa. Arvo välitetään lisäksi aktiivisille kasvonseurannan OSC-moduuleille, jotka tunnistavat parametrin nimen viimeisen `/`-merkin jälkeisestä osasta. Sekä `/avatar/parameters/EyeLidRight` että `/avatar/parameters/v2/EyeLidRight` ohjaavat siis kasvonseurannan arvoa `EyeLidRight` riippumatta siitä, onko Animatorissa määritetty kumpaakaan nimeä.

Animatorissa ratkaisee koko nimi. `v2/EyeLidRight` kirjoittaa vain parametriin, jonka nimi on täsmälleen `v2/EyeLidRight`. Etuliitteelliset nimet eivät näin ollen mene sekaisin avatarin omien etuliitteettömien parametrien kanssa. Kokonaisluvut, totuusarvot ja argumentittomat viestit kirjoittavat vain Animator-parametriin. Kasvonseuranta hyväksyy ainoastaan liukulukuja.

## Silmien ja kulmakarvojen parametrit [#eye-and-brow-parameters]

Silmänseurannan OSC-moduuli tunnistaa seuraavat nimet:

| Parametri | Vaikutus |
| --- | --- |
| `EyeLeftX`, `EyeLeftY`, `EyeRightX`, `EyeRightY` | Kummankin silmän katsesuunta väliltä `-1` ... `1`. Arvot yhdistetään katsepisteeksi, ja niiden etumerkit määräävät myös vasemmalle, oikealle, ylös ja alas katsomisen ilmeet. |
| `EyeLidRight`, `EyeLidLeft` | Arvolla `0` silmä on kiinni, arvolla `0.75` rennosti auki ja arvolla `1` täysin auki. Silmä sulkeutuu arvon laskiessa arvosta `0.75` arvoon `0` ja avautuu suuremmaksi arvon noustessa arvosta `0.75` arvoon `1`. |
| `EyeSquintRight`, `EyeSquintLeft` | Siristys. Arvo käytetään sellaisenaan. |
| `PupilDiameterRight`, `PupilDiameterLeft` | Mustuaisen koko silmäkohtaisesti. Moduuli pitää kirjaa pienimmästä ja suurimmasta saamastaan arvosta. Vaihteluvälin keskipisteen ylittävät arvot laajentavat mustuaista ja alittavat arvot supistavat sitä. |
| `BrowPinchRight`, `BrowPinchLeft` | Kulmakarvan vetäminen nenää kohti. |
| `BrowLowererRight`, `BrowLowererLeft` | Kulmakarvan laskeminen. |
| `BrowInnerUpRight`, `BrowInnerUpLeft` | Kulmakarvan sisäpään nostaminen. |
| `BrowOuterUpRight`, `BrowOuterUpLeft` | Kulmakarvan ulkopään nostaminen. |

`PupilDiameterRight` ja `PupilDiameterLeft` korvaavat aiempien peliversioiden yhteisen parametrin `PupilDilation`. Moduuli määrittää vaihteluvälin toimintansa aikana, joten ensimmäiset arvot käynnistyksen jälkeen voivat vaikuttaa mustuaisen kokoon epätasaisesti.

## Suu, leuka ja kieli (Unified Expressions) [#mouth-jaw-and-tongue-unified-expressions]

Suunseurannan OSC-moduulissa jokainen Unified Expressions v2 -nimi vastaa yhtä suun ilmettä. Moduuli tunnistaa seuraavat nimet:

```text
NoseSneerRight       NoseSneerLeft
NasalDilationRight   NasalDilationLeft
NasalConstrictRight  NasalConstrictLeft
CheekSquintRight     CheekSquintLeft
JawOpen              MouthClosed
JawClench            JawMandibleRaise
LipSuckUpperRight    LipSuckUpperLeft
LipSuckLowerRight    LipSuckLowerLeft
LipSuckCornerRight   LipSuckCornerLeft
LipFunnelUpperRight  LipFunnelUpperLeft
LipFunnelLowerRight  LipFunnelLowerLeft
LipPuckerUpperRight  LipPuckerUpperLeft
LipPuckerLowerRight  LipPuckerLowerLeft
MouthUpperUpRight    MouthUpperUpLeft
MouthLowerDownRight  MouthLowerDownLeft
MouthUpperDeepenRight MouthUpperDeepenLeft
MouthCornerPullRight MouthCornerPullLeft
MouthCornerSlantRight MouthCornerSlantLeft
MouthDimpleRight     MouthDimpleLeft
MouthFrownRight      MouthFrownLeft
MouthStretchRight    MouthStretchLeft
MouthRaiserUpper     MouthRaiserLower
MouthPressRight      MouthPressLeft
MouthTightenerRight  MouthTightenerLeft
TongueOut            TongueRoll
TongueTwistRight     TongueTwistLeft
SoftPalateClose      ThroatSwallow
NeckFlexRight        NeckFlexLeft
```

`SoftPalateClose`, `ThroatSwallow`, `NeckFlexRight` ja `NeckFlexLeft` ovat nykyisen peliversion uusia parametreja.

### Suun etumerkilliset parametrit [#signed-mouth-parameters]

Osa parametreista välittää yhden etumerkillisen liukuluvun. Moduuli jakaa nämä arvot kahden ilmeen kesken etumerkin perusteella.

| Parametri | Positiivinen arvo ohjaa | Negatiivinen arvo ohjaa |
|-----------|-----------------------|-----------------------|
| `CheekPuffSuckRight` | oikean posken pullistusta | oikean posken vetämistä sisään |
| `CheekPuffSuckLeft` | vasemman posken pullistusta | vasemman posken vetämistä sisään |
| `JawX` | leukaa oikealle | leukaa vasemmalle |
| `JawZ` | leukaa eteenpäin | leukaa taaksepäin |
| `MouthUpperX` | suun yläosaa oikealle | suun yläosaa vasemmalle |
| `MouthLowerX` | suun alaosaa oikealle | suun alaosaa vasemmalle |
| `TongueX` | kieltä oikealle | kieltä vasemmalle |
| `TongueY` | kieltä ylöspäin | kieltä alaspäin |
| `TongueArchY` | kielen kaartumista ylöspäin | kielen kaartumista alaspäin |
| `TongueShape` | kielen muotoa positiiviseen suuntaan | kielen muotoa negatiiviseen suuntaan |

Jos avatarille on määritetty jokin näistä nimistä, sen Animator-parametriin välitetään edelleen alkuperäinen etumerkillinen liukuluku. Jako tehdään vain kasvonseurannassa.

## OSCQuery [#oscquery]

OSCQuery luettelee kaikki avatarille määritetyt parametrit osoitteen `/avatar/parameters/` alla. Silmänseurannan OSC-moduulin ollessa käynnissä luettelossa ovat myös `v2/EyeLeftX`, `v2/EyeLeftY`, `v2/EyeRightX`, `v2/EyeRightY`, `v2/EyeLidRight` ja `v2/EyeLidLeft`. Jos avatarilla on CVR Face Tracking -komponentti, luetteloon lisätään muutkin `v2/`-alkuiset silmäparametrit (`v2/EyeSquintRight`, `v2/PupilDiameterRight` ja niin edelleen) silmänseurannan OSC-moduulin ollessa käynnissä sekä kaikki `v2/`-alkuiset suun parametrit suunseurannan OSC-moduulin ollessa käynnissä. Nimi jätetään pois, jos jokin avatarin omista parametreista päättyy siihen. OSCQuerya tukeva sovellus löytää näin kanavan jokaiselle ilmeelle, vaikka avatarille ei olisi määritetty vastaavia parametreja.

OSCQuery luettelee myös osoitteen `/avatar/avatarfullfacetracking`. Sen vain luettavissa oleva totuusarvo on tosi, kun avatarilla on CVR Face Tracking -komponentti, minkään synkronoitavan parametrin nimi ei ala merkkijonolla `v2/` eikä sisällä merkkijonoa `/v2/` ja silmän- tai suunseurannan OSC-moduuli on käynnissä. Lähettävä sovellus voi lukea lipun (peli lähettää sen myös jokaisen avatarin vaihdon jälkeen) ja valita sen perusteella kasvonseurannan binäärilohkon tai kanavan `/avatar/parameters/`.

## Kasvonseurannan binäärilohko [#face-blob]

Peli vastaanottaa kasvonseurantatietoa myös yhtenä OSC-viestinä osoitteessa `/tracking/face/v1`. Viestin ainoa argumentti on täsmälleen 102 tavun binäärilohko, jossa jokaista Unified Expressions -ilmettä vastaa yksi tavu. Arvot väliltä `0` ... `255` muunnetaan välille `0` ... `1`. Silmänseurannan OSC-moduuli lukee ensimmäiset 26 tavua ja suunseurannan OSC-moduuli loput 76 tavua. Peli ohittaa muunpituiset lohkot ja viestit, joissa on useampi kuin yksi argumentti. Jos saman ruudun aikana saapuu useita lohkoja, käytetään vain uusinta. Katsesuunta lasketaan kummankin silmän neljästä katsesuunnan ilmeestä.

| Tavut | Ilmeet järjestyksessä |
|-------|------------------|
| `0` ... `7` | EyeLookOutRight, EyeLookInRight, EyeLookUpRight, EyeLookDownRight, EyeLookOutLeft, EyeLookInLeft, EyeLookUpLeft, EyeLookDownLeft |
| `8` ... `9` | EyeClosedRight, EyeClosedLeft |
| `10` ... `13` | EyeDilationRight, EyeDilationLeft, EyeConstrictRight, EyeConstrictLeft |
| `14` ... `17` | EyeSquintRight, EyeSquintLeft, EyeWideRight, EyeWideLeft |
| `18` ... `25` | BrowPinchRight, BrowPinchLeft, BrowLowererRight, BrowLowererLeft, BrowInnerUpRight, BrowInnerUpLeft, BrowOuterUpRight, BrowOuterUpLeft |
| `26` ... `35` | NasalDilationRight, NasalDilationLeft, NasalConstrictRight, NasalConstrictLeft, CheekSquintRight, CheekSquintLeft, CheekPuffRight, CheekPuffLeft, CheekSuckRight, CheekSuckLeft |
| `36` ... `43` | JawOpen, JawRight, JawLeft, JawForward, JawBackward, JawClench, JawMandibleRaise, MouthClosed |
| `44` ... `57` | LipSuckUpperRight, LipSuckUpperLeft, LipSuckLowerRight, LipSuckLowerLeft, LipSuckCornerRight, LipSuckCornerLeft, LipFunnelUpperRight, LipFunnelUpperLeft, LipFunnelLowerRight, LipFunnelLowerLeft, LipPuckerUpperRight, LipPuckerUpperLeft, LipPuckerLowerRight, LipPuckerLowerLeft |
| `58` ... `65` | MouthUpperUpRight, MouthUpperUpLeft, MouthUpperDeepenRight, MouthUpperDeepenLeft, NoseSneerRight, NoseSneerLeft, MouthLowerDownRight, MouthLowerDownLeft |
| `66` ... `85` | MouthUpperRight, MouthUpperLeft, MouthLowerRight, MouthLowerLeft, MouthCornerPullRight, MouthCornerPullLeft, MouthCornerSlantRight, MouthCornerSlantLeft, MouthFrownRight, MouthFrownLeft, MouthStretchRight, MouthStretchLeft, MouthDimpleRight, MouthDimpleLeft, MouthRaiserUpper, MouthRaiserLower, MouthPressRight, MouthPressLeft, MouthTightenerRight, MouthTightenerLeft |
| `86` ... `101` | TongueOut, TongueUp, TongueDown, TongueRight, TongueLeft, TongueRoll, TongueBendDown, TongueCurlUp, TongueSquish, TongueFlat, TongueTwistRight, TongueTwistLeft, SoftPalateClose, ThroatSwallow, NeckFlexRight, NeckFlexLeft |

## Testaus [#testing]

Ota käyttöön Settings > Implementation > OSC > Enable Verbose Logging ja etsi pelin lokista rivi `[Receiving] Found handler and Queued action for /tracking/face/v1` tai vastaavat käytössä olevien parametrien osoitteet (katso [Testaus](/avatars/osc/#testing-your-setup) OSC-sivulla). Muut pelaajat näkevät avatarin kasvojen liikkeet vain ollessaan lähellä ja katsoessaan avataria. Katso [Skaalaus ja näkyvyysrajaus](/avatars/scaling-and-culling/#network-ik-interest).
