---
title: "OSC-kasvonseuranta"
description: "Miten OSC-parametrit kirjoitetaan sekä Animatoriin että kasvonseurantapuskuriin ja mitkä Unified Expressions -parametrit ChilloutVR:n OSC-moduulit tunnistavat silmille, kulmille, suulle, leualle ja kielelle."
tags: [avatars, osc, face-tracking, animator]
source: "ABI_RC.Systems.OSC.Modules.OSCAvatarModule (Assembly-CSharp.dll)"
sourceHash: "8ac23679be27"
---

Jokainen osoitteeseen `/avatar/parameters/<Name>` lähetetty OSC-liukuluku menee kahteen jonoon, avatarin Animator-parametrien jonoon ja kasvonseurannan parametrien jonoon. Kun silmien tai suun OSC-seurantamoduuli on käytössä kasvonseurannassa, voit ohjata kasvonseurantaa tämän sivun parametrinimillä riippumatta siitä, onko ne määritetty Animatorissa. OSC:n `int`- ja `bool`-arvot päivittävät vain Animator-parametrin. Silmien ja suun OSC-moduulit lakkaavat ilmoittamasta dataa, jos ne eivät saa tunnistamaansa parametria viiteen sekuntiin.

## Miten arvo kirjoitetaan kahteen jonoon

`OSCAvatarModule.HandleIncoming` tulkitsee osoitteen ja arvon tyypin.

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

Kasvonseurantadataan tuleva tiiviste lasketaan polun viimeisestä osasta. Osat erotetaan merkillä `/`.

```csharp
ParameterHash = Animator.StringToHash(
    name.LastIndexOf('/') == -1 ? name : name.Substring(name.LastIndexOf('/') + 1));
```

Osoitteista `/avatar/parameters/EyeLidRight` ja `/avatar/parameters/v2/EyeLidRight` saadaan siis sama kasvonseurannan tiiviste. Avatarin Animator-jono käyttää parametrin nimenä koko loppuosaa (`v2/EyeLidRight`). VRC-tyylinen etuliitteellinen nimi ei siis osu Animatorin etuliitteettomaan parametriin. Osuma on mahdollinen, jos avatarisi määrittää parametrin nimeltä `v2/Foo`.

Animatoriin arvo kirjoitetaan aina kutsulla `PlayerSetup.ChangeAnimatorParam(name, value, ParameterChangeSource.OSC)`. Katso [Parametrien asettaminen](/avatars/parameter-setters/).

## Silmien ja kulmakarvojen parametrit

Silmien OSC-moduuli (`ABI_RC.Systems.FaceTracking.Impl.OSCEyeTrackingModule`) tunnistaa seuraavat nimet.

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

`PupilDiameterRight` ja `PupilDiameterLeft` korvaavat aiempien koontiversioiden yhteisen `PupilDilation`-parametrin. Moduuli oppii vaihteluvälin ajon aikana, joten ensimmäiset arvot voivat heti moduulin käynnistyttyä tuottaa epätasaisia muutoksia.

## Suu, leuka ja kieli (Unified Expressions)

Suun OSC-moduuli (`ABI_RC.Systems.FaceTracking.Impl.OSCMouthTrackingModule`) yhdistää jokaisen Unified Expressions v2 -nimen yhteen suun ilmeeseen. Se tunnistaa seuraavat nimet.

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

`SoftPalateClose`, `ThroatSwallow`, `NeckFlexRight` ja `NeckFlexLeft` ovat uusia nykyisessä koontiversiossa.

### Kaksisuuntaiset suun parametrit

Joissakin parametreissa on yksi etumerkillinen liukuluku. Moduuli kirjoittaa arvon etumerkin mukaan toiseen Unified Expressions -ilmeparin arvoista.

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

Animator-parametri saa yhä alkuperäisen etumerkillisen liukuluvun. Jako koskee ainoastaan kasvonseurantaa.

## Aikakatkaisu

Molemmat moduulit muistavat, milloin ne viimeksi saivat tunnistamansa parametrin. Kun siitä on kulunut viisi sekuntia, `IsDataAvailable()` palauttaa arvon `false`, kunnes uutta dataa saapuu. Se palauttaa arvon `false` myös silloin, kun OSC-palvelin ei ole käynnissä.

## OSCQueryn kautta näkyvät parametrit

Kun OSC-palvelin on sidottu osoitteeseen, `OSCAvatarModule.SetupOSCQuery` tuo kaikki avatarin parametrit näkyviin polkuun `/avatar/parameters/...`. Jos käytössä on silmien OSC-seurantamoduuli, metodi lisää myös silmäparametrit, joiden nimessä on etuliite `v2/` (esimerkiksi `v2/EyeLeftX`, `v2/EyeLidRight` ja `v2/PupilDiameterRight`). Sama koskee suun OSC-moduulia. Nimet lisätään, vaikka niitä ei olisi määritetty avatarin Animatorissa. Etäyhteydellä toimiva OSCQuery-asiakas voi näin lähettää kasvonseurantadataa tavallisen `/avatar/parameters/`-kanavan kautta ilman, että avatarin tekijän tarvitsee määrittää jokaista ilmettä.

:::note[Tulossa public-nightly-haaraan]
Koontiversiosta 27002562 (2026-11-29) alkaen peli vastaanottaa kasvonseurantadataa myös yhtenä OSC-viestinä osoitteessa `/tracking/face/v1`. Viestin ainoa argumentti on tasan 102 tavun binäärilohko, jossa on yksi tavu kutakin Unified Expressions -ilmettä kohti. Tavuarvot 0:sta 255:een muunnetaan asteikolle nollasta yhteen. Silmien OSC-moduuli lukee ensimmäiset 26 tavua ja suun OSC-moduuli loput 76. Peli ohittaa binäärilohkon, jos sen pituus ei ole 102 tavua. OSCQuery näyttää myös osoitteessa `/avatar/name` nykyisen avatarin nimen vain luettavana merkkijonona ja osoitteessa `/avatar/avatarfullfacetracking` vain luettavan totuusarvon. Arvo on tosi, kun avatarissa on kasvonseuranta, avatarilla ei ole yhtään synkronoitua parametria, jonka nimessä on etuliite `v2/`, ja silmien tai suun OSC-moduuli on käynnissä. Lähettävä sovellus voi lukea tämän arvon ja valita sen perusteella binäärilohkon tai `/avatar/parameters/`-kanavan.
:::
