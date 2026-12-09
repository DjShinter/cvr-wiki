---
title: "Korvauspaikat ja tasot"
description: "Animatorin korvauspaikat (Emote1..Emote8, ToggleDefault..ToggleState7, LocSitting), pelin käyttämien tasojen nimivakiot ja vanhanmallisten eleanimaatioiden vaikutus käsitasojen painoihin."
tags: [avatars, animator, emotes, layers]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "70408c688bcd"
---

Peli hakee eleanimaatiot, vaihtovalintojen animaatioleikkeet sekä istumis- ja kuolema-animaatiot avatarin `AnimatorOverrideController`-ohjaimesta korvauspaikkojen nimien perusteella. Peli viittaa nimellä myös neljään Animator-tasoon. Vanhanmallisen eleanimaation ajaksi se asettaa tasojen `LeftHand` ja `RightHand` painoksi `0`, jotta käsitasojen ohjaamat liikkeet eivät häiritse eleanimaatiota.

## Eleanimaatioiden korvauspaikat [#emote-slots]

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

Nimet ovat saatavilla kahdessa taulukossa. `AvatarAnimatorManager.DefaultEmoteSlotNames` sisältää korvauspaikkojen nimet, joiden perusteella `AnimatorOverrideController` hakee leikkeet, ja `AvatarAnimatorManager.DefaultEmoteNames` sisältää oletusleikkeiden nimet.

Kun peli alustaa avatarin, `FindLegacyEmotesAndToggles()` käy läpi taulukon `_originalOverrides` ja tallentaa kunkin korvaavan animaatioleikkeen nimen luetteloon `_legacyOverrideEmoteNames`. Valikko hakee eleanimaatioiden nimet tästä luettelosta (`AvatarAnimatorManager.GetLegacyEmoteNames()`), joten pelaajille näkyvät leikkeille annetut nimet.

## Vaihtovalintojen korvauspaikat [#toggle-slots]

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

Myös vaihtovalintojen nimet tulevat valikkoon korvaavista animaatioleikkeistä (`AvatarAnimatorManager.GetLegacyToggleNames()`), ja oletusnimet ovat `Default, State 1..State 7`. Käytössä olevan korvauspaikan määrää Animatorin kokonaislukuparametri `Toggle`, jota kuvataan sivulla [Animator-parametrit](/avatars/animator-parameters/).

## Korvauspaikat erikoistapauksissa [#special-slots]

### `LocSitting` [#locsitting]

`CVRSeat` käyttää tätä paikkaa, kun istuimelle on määritetty oma istumisanimaatio (`overrideAnimation`). Kun pelaajan istuin vaihtuu, `PlayerBase.SetSeat` ottaa animaation käyttöön seuraavasti.

```csharp
if (overrideAnimation != null)
    AnimatorManager.SetOverrideAnimation("LocSitting", overrideAnimation);
else
    AnimatorManager.RestoreOverrideAnimation("LocSitting");
```

Peli tekee tämän kaikissa avatarin kopioissa, joten istumisanimaatio näkyy myös muille pelaajille. Muiden pelaajien peliasiakkaat tunnistavat istuimen istumislipusta ja liike-emosta, johon istuva pelaaja on kiinnittynyt. Peli palauttaa leikkeen korvauspaikkaan myös, jos avatar latautuu tai vaihtuu pelaajan pysyessä istuimella. Ennen versiota 2026.4.0 istuimen animaatio asetettiin vain paikalliseen avatariin.

Vakio-ohjaimessa ei ole tämännimistä oletusleikettä. Paikka on varattu ainoastaan korvaavalle leikkeelle.

### `Emote3` (kuolema-animaatio) [#emote3-death-animation]

`PuppetMaster.PlayDeathAnimation(AnimationClip deathAnimation, float time)` vaihtaa korvauspaikkaan `Emote3` tilapäisesti kuolema-animaation ja palauttaa aiemman leikkeen, kun kuolema-animaatio on toistettu.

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

Jos avatarille on määritetty oma animaatioleike korvauspaikkaan `Emote3` (”Die”), peli palauttaa sen kuolema-animaation päätyttyä. Varsinaisen kuolema-animaation taistelujärjestelmä saa maailmasta, joten avatarin oma leike ei määrää sitä.

## Animatorin tasojen nimivakiot [#animator-layer-name-constants]

`AvatarDefinitions` määrittää neljän pelin käyttämän Animator-tason nimet.

```csharp
public const string LOCOMOTION_EMOTES_LAYER_NAME = "Locomotion/Emotes";
public const string HAND_LEFT_LAYER_NAME         = "LeftHand";
public const string HAND_RIGHT_LAYER_NAME        = "RightHand";
public const string TOGGLES_LAYER_NAME           = "Toggles";
```

Peli ei koskaan muuta `Toggles`-tason painoa. Nimivakio on tarkoitettu avatarin oletusohjaimelle ja animaatioleikkeiden korvaamiseen.

## Ohjaimen alustus [#controller-setup]

Avatarin latautuessa `AvatarAnimatorManager.SetupManager` tarkistaa, mikä ohjain Animator-komponentilla on. Jos ohjain on `AnimatorOverrideController`, peli täyttää korvaamatta jääneet paikat omilla oletusanimaatioillaan (`CVRAnimatorManager.ReplaceDefaultAnimations`). Kaikki muuntyyppiset ohjaimet peli vaihtaa avatarien oletusohjaimeen.

## Käsitasojen painot vanhanmallisen eleanimaation aikana [#legacy-emote-layer-weight-gating]

Paikallisen avatarin `PlayerBase.LegacyEmoteCheck()` suoritetaan jokaisessa myöhäisessä päivitysvaiheessa, ja se välittää kutsun `AnimatorManager.IsLegacyEmotePlaying()` tuloksen metodille `ApplyEmoteState`.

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

`IsLegacyEmotePlaying()` tarkistaa tasolla `Locomotion/Emotes` toistettavan leikkeen nimen ja palauttaa arvon `true`, jos nimessä on merkkijono `Emote` tai nimi vastaa jonkin korvaavan eleanimaation nimeä. Jokainen korvausluettelon eleanimaatio, myös avataria varten tehty oma leike, kytkee siten käsitasot pois käytöstä toiston ajaksi.

Muiden pelaajien avatareille tarkistusta ei tehdä, sillä avatarin käyttäjän peliasiakas lähettää liikepaketissa eleanimaation toistoa kuvaavan IK-tilan. Kukin vastaanottava peliasiakas antaa tilan metodille `ApplyEmoteState`, jotta käsitasot toimivat samoin kuin avatarin käyttäjän pelissä.

Jos tasolla `Locomotion/Emotes` toistetaan muu leike kuin eleanimaatio ja käsitasojen painot halutaan säilyttää, leikkeen nimessä ei saa olla merkkijonoa `Emote` eikä nimi saa vastata korvaavan leikkeen nimeä. Koska leikkeen nimen muuttaminen voi helposti rikkoa ehdon, sijoita leike mieluummin omalle tasolleen.
