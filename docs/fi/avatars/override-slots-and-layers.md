---
title: "Korvauspaikat ja tasot"
description: "Animatorin animaatioleikkeiden korvausnimet (Emote1..Emote8, ToggleDefault..ToggleState7, LocSitting), pelin käyttämät tasojen nimivakiot ja käsitasojen toiminta vanhanmallisten eleanimaatioiden aikana."
tags: [avatars, animator, emotes, layers]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "3271920252fd"
---

Peli hakee eleanimaatiot, vaihtovalintojen leikkeet sekä istumis- ja kuolema-animaatiot avatarisi `AnimatorOverrideController`-ohjaimesta korvauspaikkojen nimillä. Peli viittaa myös neljään Animatorin tasoon niiden nimillä. Kun vanhanmallinen eleanimaatio on käynnissä, peli asettaa tasojen `LeftHand` ja `RightHand` painoksi `0`, jotta käsien liikkeet eivät häiritse animaatiota.

## Eleanimaatioiden korvauspaikat

| Paikan nimi | Oletusleikkeen nimi | Käyttö |
|-----------|-------------------|------|
| `Emote1` | `Wave` | Oletusanimaatio 1 |
| `Emote2` | `Bow` | Oletusanimaatio 2 |
| `Emote3` | `Die` | Oletusanimaatio 3, käytetään tilapäisesti myös kuolema-animaation korvauspaikkana (katso alempaa) |
| `Emote4` | `Backflip` | Oletusanimaatio 4 |
| `Emote5` | `Point` | Oletusanimaatio 5 |
| `Emote6` | `Sad` | Oletusanimaatio 6 |
| `Emote7` | `Salute` | Oletusanimaatio 7 |
| `Emote8` | `Dance` | Oletusanimaatio 8 |

Molemmat nimisarakkeet ovat saatavilla taulukoina. `AvatarAnimatorManager.DefaultEmoteSlotNames` sisältää paikkojen nimet, joita `AnimatorOverrideController` hakee, ja `AvatarAnimatorManager.DefaultEmoteNames` sisältää oletusleikkeiden nimet.

Avatarin alustuksessa `FindLegacyEmotesAndToggles()` käy läpi taulukon `_originalOverrides` ja tallentaa jokaisen korvatun paikan leikkeen nimen taulukkoon `_legacyOverrideEmoteNames`. Valikko näyttää tämän listan eleanimaatioiden niminä (`AvatarAnimatorManager.GetLegacyEmoteNames()`). Pelaajat näkevät siis nimen, jonka annoit leikkeellesi.

## Vaihtovalintojen korvauspaikat

| Paikan nimi | Indeksi vaihtovalintojen luettelossa |
|-----------|----------------------|
| `ToggleDefault` | `0` (Default) |
| `ToggleState1` | `1` |
| `ToggleState2` | `2` |
| `ToggleState3` | `3` |
| `ToggleState4` | `4` |
| `ToggleState5` | `5` |
| `ToggleState6` | `6` |
| `ToggleState7` | `7` |

Valikossa näkyvät nimet tulevat tässäkin tapauksessa korvaavien leikkeiden nimistä (`AvatarAnimatorManager.GetLegacyToggleNames()`). Oletusnimet ovat `Default, State 1..State 7`. Animatorin kokonaislukuparametri `Toggle` valitsee aktiivisen paikan (katso [Animator-parametrit](/avatars/animator-parameters/)).

## Erityispaikat

### `LocSitting`

`CVRSeat` käyttää tätä paikkaa, kun istuin antaa oman istumisanimaationsa. `PlayerSetup.SetSittingAnimation(AnimationClip clip)` tekee seuraavan kutsun.

```csharp
base.AnimatorManager.SetOverrideAnimation("LocSitting", clip);
```

Pelin oletusohjaimessa ei ole tämännimistä oletusleikettä. Paikka on varattu korvaavalle leikkeelle.

:::note[Coming in public-nightly]
Koontiversiosta 27075534 (2026-12-02) lähtien peli asettaa istuimen oman istumisanimaation paikkaan `LocSitting` kaikissa avatarisi kopioissa, joten muutkin pelaajat näkevät animaation. Peli asettaa sen uudelleen myös, jos avatarisi latautuu tai vaihtuu istuessasi.
:::

### `Emote3` (kuolema-animaatio)

`PuppetMaster.PlayDeathAnimation(AnimationClip deathAnimation, float time)` asettaa paikkaan `Emote3` tilapäisesti kuolema-animaation, toistaa sen ja palauttaa sitten aiemman leikkeen.

```csharp
PlayDeathAnimation(deathAnimation, time):
    _deathAnimationRunning = true;
    AnimatorManager.CancelEmote = true;
    AnimatorManager.Grounded = true;
    StartCoroutine(ProcessDeathAnimation(deathAnimation, time));

ProcessDeathAnimation:
    yield return new WaitForSeconds(0.05);
    AnimatorManager.SetOverrideAnimation("Emote3", deathAnimation);
    yield return new WaitForSeconds(0.05);
    AnimatorManager.Emote = 3;                  // play the slot
    StartCoroutine(ResetDeathAnimation(time));

ResetDeathAnimation:
    yield return new WaitForSeconds(time);
    AnimatorManager.CancelEmote = true;
    yield return new WaitForSeconds(0.05);
    AnimatorManager.RestoreOverrideAnimation("Emote3");
    _deathAnimationRunning = false;
    yield return new WaitForSeconds(0.05);
    AnimatorManager.CancelEmote = true;         // belt-and-braces
```

Jos olet tehnyt oman korvaavan leikkeen paikkaan `Emote3` ("Die"), peli palauttaa sen kuolema-animaation päätyttyä. Kuolema-animaation leike tulee maailmasta taistelujärjestelmän kautta.

## Animatorin tasojen nimivakiot

`AvatarDefinitions` määrittää neljä tasojen nimeä, joihin peli viittaa.

```csharp
public const string LOCOMOTION_EMOTES_LAYER_NAME = "Locomotion/Emotes";
public const string HAND_LEFT_LAYER_NAME         = "LeftHand";
public const string HAND_RIGHT_LAYER_NAME        = "RightHand";
public const string TOGGLES_LAYER_NAME           = "Toggles";
```

Peli ei muuta `Toggles`-tason painoa. Vakio on tarkoitettu avatarin oletusohjaimelle ja animaatioiden korvaamiseen.

## Ohjaimen alustus

Kun avatar latautuu, `AvatarAnimatorManager.SetupManager` tarkistaa Animatorin ohjaimen. Jos se on `AnimatorOverrideController`, peli täydentää omilla oletusanimaatioillaan paikat, joihin et asettanut korvaavaa leikettä (`CVRAnimatorManager.ReplaceDefaultAnimations`). Jos avatarilla on muunlainen ohjain, peli vaihtaa tilalle avatarien oletusohjaimen.

## Käsitasojen painot vanhanmallisen eleanimaation aikana

Paikallisella avatarilla `PlayerBase.LegacyEmoteCheck()` suoritetaan jokaisessa kuvassa myöhäisen päivityksen aikana. Se välittää kutsun `AnimatorManager.IsLegacyEmotePlaying()` tuloksen metodille `ApplyEmoteState`.

```csharp
public void ApplyEmoteState(bool isEmotePlaying)
{
    if (isEmotePlaying && !IsEmotePlaying)
    {
        AnimatorManager.SetLayerWeight("LeftHand", 0f);
        AnimatorManager.SetLayerWeight("RightHand", 0f);
        IsEmotePlaying = true;
    }
    else if (!isEmotePlaying && IsEmotePlaying)
    {
        AnimatorManager.SetLayerWeight("LeftHand", 1f);
        AnimatorManager.SetLayerWeight("RightHand", 1f);
        IsEmotePlaying = false;
    }
}
```

`IsLegacyEmotePlaying()` tarkistaa tasolla `Locomotion/Emotes` parhaillaan toistettavan leikkeen. Se palauttaa arvon `true`, jos leikkeen nimessä on `Emote` tai nimi vastaa jonkin korvaavan eleanimaation nimeä. Kaikki korvauslistan eleanimaatiot, myös itse tekemäsi, kytkevät siis käsitasot pois päältä toiston ajaksi.

Toisten pelaajien avatareilla tätä tarkistusta ei tehdä. Avatarin käyttäjän peli lähettää liikepaketissa eleanimaation toistoa kuvaavan IK-tilan. Kukin vastaanottaja kutsuu tällä tilalla metodia `ApplyEmoteState`, joten avatarin kädet toimivat samoin kuin käyttäjän omassa pelissä.

Jos haluat käyttää tasolla `Locomotion/Emotes` leikettä, jonka toisto ei nollaa käsitasojen painoja, leikkeen nimessä ei saa olla merkkijonoa `Emote` eikä nimi saa vastata korvaavan leikkeen nimeä. Nimen vaihtaminen voi rikkoa tämän helposti, joten leike kannattaa laittaa omalle tasolleen.
