---
title: "OSC-kasvonseuranta"
description: "OSC-arvojen välitys Animatoriin ja kasvonseurantapuskuriin sekä luettelo kaikista ChilloutVR:n tunnistamista silmien, kulmakarvojen, suun, leuan ja kielen Unified Expressions -parametreista."
tags: [avatars, osc, face-tracking, animator]
source: "ABI_RC.Systems.OSC.Modules.OSCAvatarModule (Assembly-CSharp.dll)"
sourceHash: "171e8157dead"
---

Peli lisää jokaisen osoitteeseen `/avatar/parameters/<Name>` lähetetyn OSC-liukuluvun sekä avatarin Animator-parametrien jonoon että kasvonseurannan parametrien jonoon. Kun kasvonseurantaa hoitaa silmän- tai suunseurannan OSC-moduuli, tämän sivun parametrinimet ohjaavat seurantaa silloinkin, kun avatarin Animatorissa ei ole samannimisiä parametreja. OSC:n `int`- ja `bool`-arvot päivittävät vain Animator-parametrin. Kumpikin seurantamoduuli lakkaa ilmoittamasta seurantatietoa, jos se ei saa tunnistamaansa parametria viiteen sekuntiin.

## Arvon välitys kahteen jonoon [#how-the-dual-write-works]

`OSCAvatarModule.HandleIncoming` poimii parametrin nimen OSC-viestin osoitteesta ja lisää arvon sen tyyppiä vastaavaan jonoon.

```csharp
if (address.StartsWith("/avatar/parameters/"))
{
    string name = address.Substring("/avatar/parameters/".Length);

    if (arg is int   i) _avatarIntParamQueue.Enqueue(...);
    if (arg is float f)
    {
        _avatarFloatParamQueue.Enqueue(...);
        _faceTrackingParamQueue.Enqueue(new FaceTrackingParameterPayload(name, f));
    }
    if (arg is bool  b) _avatarBoolParamQueue.Enqueue(...);
    // a message with no argument goes to _avatarNullParamQueue and is applied as 1.0
}
```

Kasvonseurannan tiiviste lasketaan polun viimeisestä osasta, kun polku jaetaan `/`-merkkien kohdalta.

```csharp
ParameterHash = Animator.StringToHash(
    name.LastIndexOf('/') == -1 ? name : name.Substring(name.LastIndexOf('/') + 1));
```

Osoitteet `/avatar/parameters/EyeLidRight` ja `/avatar/parameters/v2/EyeLidRight` tuottavat siksi saman tiivisteen kasvonseurannassa. Avatarin Animator-parametrien jonossa nimeksi jää koko loppuosa (`v2/EyeLidRight`), joten VRC-tyylinen etuliite erottaa nimen etuliitteettomista Animator-parametreista. Jos OSC-nimi on esimerkiksi `v2/Foo`, se osuu vain täsmälleen samannimiseen avatarin parametriin.

Peli asettaa Animator-parametrin arvon aina kutsulla `PlayerSetup.ChangeAnimatorParam(name, value, ParameterChangeSource.OSC)`, jonka toimintaa kuvataan sivulla [Parametrien asettaminen](/avatars/parameter-setters/).

## Silmien ja kulmakarvojen parametrit [#eye-and-brow-parameters]

Silmänseurannan OSC-moduuli (`ABI_RC.Systems.FaceTracking.Impl.OSCEyeTrackingModule`) tunnistaa taulukossa luetellut parametrinimet.

| Parametri | Vaikutus |
| --- | --- |
| `EyeLeftX`, `EyeLeftY`, `EyeRightX`, `EyeRightY` | Kummankin silmän katsesuunta, väliltä `-1` ja `1`. Arvot yhdistetään katsepisteeksi ja jaetaan etumerkin perusteella myös vasemmalle, oikealle, ylös ja alas katsomisen ilmeiksi. |
| `EyeLidRight`, `EyeLidLeft` | Räpäytys on `InverseLerp(0.75, 0, value)` (silmä on täysin kiinni arvolla `0`) ja silmän avaaminen suureksi on `InverseLerp(0.75, 1, value)`. |
| `EyeSquintRight`, `EyeSquintLeft` | Siristys. Arvo kirjoitetaan sellaisenaan. |
| `PupilDiameterRight`, `PupilDiameterLeft` | Mustuaisen koko silmäkohtaisesti. Moduuli seuraa pienintä ja suurinta saamaansa arvoa. Vaihteluvälin keskipisteen ylittävät arvot laajentavat mustuaista ja alittavat arvot supistavat sitä. |
| `BrowPinchRight`, `BrowPinchLeft` | Kulmakarvan vetäminen kohti nenää. |
| `BrowLowererRight`, `BrowLowererLeft` | Kulmakarvan lasku. |
| `BrowInnerUpRight`, `BrowInnerUpLeft` | Kulmakarvan sisäpään nosto. |
| `BrowOuterUpRight`, `BrowOuterUpLeft` | Kulmakarvan ulkopään nosto. |

`PupilDiameterRight` ja `PupilDiameterLeft` korvaavat aiemmissa buildeissa käytetyn yhteisen `PupilDilation`-parametrin. Koska moduuli määrittää vaihteluvälin sitä mukaa kuin arvoja saapuu, ensimmäiset arvot voivat käynnistyksen jälkeen vaikuttaa mustuaisen kokoon epätasaisesti.

## Suu, leuka ja kieli (Unified Expressions) [#mouth-jaw-tongue-unified-expressions]

Suunseurannan OSC-moduuli (`ABI_RC.Systems.FaceTracking.Impl.OSCMouthTrackingModule`) tulkitsee jokaisen seuraavista Unified Expressions v2 -nimistä yhdeksi suun ilmeeksi.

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

Nykyisen buildin uusia parametreja ovat `SoftPalateClose`, `ThroatSwallow`, `NeckFlexRight` ja `NeckFlexLeft`.

### Suun ilmeparien parametrit [#bipolar-mouth-parameters]

Osa parametreista välittää yhden etumerkillisen liukuluvun, jonka etumerkistä suunseurannan OSC-moduuli päättelee, kumpaa Unified Expressions -ilmeparin ilmettä arvo ohjaa.

| Parametri | Positiivinen arvo ohjaa | Negatiivinen arvo ohjaa |
|-----------|-----------------------|-----------------------|
| `CheekPuffSuckRight` | oikean posken pullistusta | oikean posken imemistä sisään |
| `CheekPuffSuckLeft` | vasemman posken pullistusta | vasemman posken imemistä sisään |
| `JawX` | leukaa oikealle | leukaa vasemmalle |
| `JawZ` | leukaa eteen | leukaa taakse |
| `MouthUpperX` | suun yläosaa oikealle | suun yläosaa vasemmalle |
| `MouthLowerX` | suun alaosaa oikealle | suun alaosaa vasemmalle |
| `TongueX` | kieltä oikealle | kieltä vasemmalle |
| `TongueY` | kieltä ylös | kieltä alas |
| `TongueArchY` | kielen kaartumista ylös | kielen kaartumista alas |
| `TongueShape` | kielen muotoa positiiviseen suuntaan | kielen muotoa negatiiviseen suuntaan |

Animator-parametrin arvoksi jää alkuperäinen etumerkillinen liukuluku, sillä etumerkki määrää ilmeen vain kasvonseurannassa.

## Aikakatkaisu [#timeout]

Kumpikin moduuli pitää kirjaa siitä, milloin se viimeksi sai tunnistamansa parametrin. Kun siitä on kulunut viisi sekuntia, `IsDataAvailable()` palauttaa arvon `false`, kunnes uutta seurantatietoa saapuu. Paluuarvo on `false` myös silloin, kun OSC-palvelin ei ole käynnissä.

## OSCQueryn kautta näkyvät parametrit [#oscquery-surface]

Kun OSC-palvelin on sidottu osoitteeseen, `OSCAvatarModule.SetupOSCQuery` julkaisee kaikki avatarin parametrit polun `/avatar/parameters/...` alla. Jos silmänseurannan OSC-moduuli on käytössä, metodi lisää myös silmäparametrien `v2/`-alkuiset nimet, kuten `v2/EyeLeftX`, `v2/EyeLidRight` ja `v2/PupilDiameterRight`. Sama koskee suunseurannan OSC-moduulia. Kummassakin tapauksessa metodi lisää nimet, vaikka niitä ei olisi määritetty avatarin Animatorissa. Etäyhteydellä toimiva OSCQuery-asiakas voi siten lähettää kasvonseurantatietoa tavallisen `/avatar/parameters/`-kanavan kautta ilman, että avatarin tekijän tarvitsee määrittää jokaista ilmettä.

OSCQuery listaa myös osoitteet `/avatar/name` ja `/avatar/avatarfullfacetracking`. Ensimmäinen palauttaa nykyisen avatarin nimen merkkijonona. Jälkimmäinen palauttaa totuusarvon, joka on tosi, kun avatarilla on kasvonseuranta, minkään synkronoitavan parametrin nimi ei ala merkkijonolla `v2/` eikä sisällä merkkijonoa `/v2/` ja silmän- tai suunseurannan OSC-moduuli on käynnissä. Kumpikin osoite on vain luettavissa. Lähettävä sovellus voi valita totuusarvon perusteella alla kuvatun binäärilohkon tai kanavan `/avatar/parameters/`.

## Kasvonseurannan binäärilohko [#face-blob]

Peli vastaanottaa kasvonseurantatiedot myös yhtenä OSC-viestinä osoitteessa `/tracking/face/v1`. Viestin ainoa argumentti on täsmälleen 102 tavun binäärilohko, jossa kutakin Unified Expressions -ilmettä vastaa yksi tavu. Peli muuntaa arvot väliltä 0 ja 255 välille 0 ja 1. Silmänseurannan OSC-moduuli lukee ensimmäiset 26 tavua ja suunseurannan OSC-moduuli loput 76. Peli ohittaa muunpituiset lohkot ja viestit, joissa on useampi kuin yksi argumentti.
