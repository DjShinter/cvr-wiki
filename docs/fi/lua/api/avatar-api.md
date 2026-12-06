---
title: "AvatarAPI"
description: "Globaali AvatarAPI-muuttuja ja Avatar-objekti. Avatarin tunniste, korkeus, luut ja Animator-parametrit sekä kuvan pyytäminen."
tags: [lua, api, avatar]
source: "ABI_RC.API.Avatar (Assembly-CSharp.dll)"
sourceHash: "09544e088ea5"
---

`AvatarAPI` antaa skriptille pääsyn kahteen avatariin. `AvatarAPI.LocalAvatar` viittaa paikallisen pelaajan avatariin ja `AvatarAPI.CurrentAvatar` avatariin, jossa skripti suoritetaan. [Avatar](#avatar)-objektin kautta voi lukea avatarin tunnisteen, korkeuden, humanoidiluut ja Animator-parametrit sekä pyytää avatarin kuvan. Avatarin lataamisesta ja tyhjentämisestä ilmoittavat takaisinkutsut kuvataan kohdassa [Avatarin tapahtumat](./events#avatar-events).

## Staattiset ominaisuudet [#static-properties]

| Nimi | Kuvaus |
| --- | --- |
| `LocalAvatar : Avatar` | Paikallisen pelaajan avatar. |
| `CurrentAvatar : Avatar` | Avatar, jossa skripti suoritetaan. Vain avatarskriptit voivat lukea ominaisuuden, sillä muille skripteille luku aiheuttaa käyttöoikeusvirheen. |

## Avatar [#avatar]

`Avatar`-objektin saa joko `AvatarAPI`-rajapinnasta tai [Player](./player-api#player)-objektin `Player.Avatar`-ominaisuudesta.

### Ominaisuudet [#properties]

| Ominaisuus | Kuvaus |
| --- | --- |
| `AvatarID : string` | Avatarin resurssitunniste. |
| `Wearer : Player` | Avataria käyttävän pelaajan [Player](./player-api#player)-objekti. |
| `IsLoaded : bool` | Ilmaisee, onko avatar ladattu. |
| `IsHuman : bool` | Ilmaisee, käyttääkö avatarin Animator humanoidirigiä. |

### Korkeus [#height]

| Metodi | Kuvaus |
| --- | --- |
| `GetHeight() : float` | Palauttaa avatarin korkeuden tai katselupisteen korkeuden, jos avataria ei ole ladattu. |
| `GetInitialHeight() : float` | Palauttaa avatarin alkuperäisen korkeuden tai arvon `1.6`, jos avataria ei ole ladattu. |

### Humanoidiluut [#bones]

| Metodi | Kuvaus |
| --- | --- |
| `HasBone(HumanBodyBones humanBone) : bool` | Ilmaisee, onko avatarilla parametrissa määritetty humanoidiluu. |
| `GetBonePosition(HumanBodyBones humanBone) : Vector3` | Palauttaa luun sijainnin maailmakoordinaatistossa tai arvon `nil`, jos luu puuttuu. |
| `GetBoneRotation(HumanBodyBones humanBone) : Quaternion` | Palauttaa luun kierron maailmakoordinaatistossa tai arvon `nil`, jos luu puuttuu. |
| `GetBonePositionAndRotation(HumanBodyBones humanBone) : Vector3, Quaternion` | Palauttaa sekä sijainnin että kierron tai arvon `nil`, jos luu puuttuu. |

`HumanBodyBones` on `UnityEngine`-moduulin luettelotyyppi, jossa esimerkiksi pään luuta vastaa `UnityEngine.HumanBodyBones.Head`.

### Animator-parametrit [#animator-parameters]

| Metodi | Kuvaus |
| --- | --- |
| `HasParameter(string parameterName) : bool` | Ilmaisee, onko avatarin Animatorissa nimetty parametri. |
| `GetParameterAsBool(string parameterName) : bool` | Palauttaa parametrin arvon totuusarvona tai arvon `nil`, jos parametria ei ole. |
| `GetParameterAsInt(string parameterName) : int` | Palauttaa parametrin arvon kokonaislukuna tai arvon `nil`, jos parametria ei ole. |
| `GetParameterAsFloat(string parameterName) : float` | Palauttaa parametrin arvon liukulukuna tai arvon `nil`, jos parametria ei ole. |
| `SetParameter(string parameterName, bool/int/float value) : void` | Muuntaa annetun arvon parametrin tyyppiin ja asettaa sen parametrin arvoksi. |

`SetParameter` noudattaa samoja sääntöjä kuin muut [parametrien kirjoitusmetodit](/avatars/parameter-setters/). Koska [ydinparametreja](/avatars/animator-parameters/) voi vain lukea, metodi ohittaa esimerkiksi parametreihin `MovementX` ja `GestureLeft` kohdistuvat kirjoitukset antamatta ilmoitusta. Paikallisen pelaajan avatarilla peli välittää kutsun `PlayerSetup.ChangeAnimatorParam`-metodille, jolloin synkronoitavien parametrien arvot välittyvät muille pelaajille ja AAS-valikko päivittyy. Jos kohteena on toisen pelaajan avatar, arvo muuttuu vain paikallisessa peliasiakkaassa.

:::note[Tulossa public-nightly-haaraan]
Buildista 27075534 (2026-12-02) alkaen `SetParameter` ohittaa liukuluku-, kokonaisluku- tai totuusarvoparametrin kirjoituksen, jos annettu arvo on sama kuin pelin viimeksi kyseiseen parametriin kirjoittama arvo. Kirjoitus ohitetaan silloinkin, kun parametri on välillä muuttunut suoraan Animatorissa esimerkiksi Luan `Animator`-kirjoitusmetodin kautta. Laukaisinparametrit ovat poikkeus, sillä ne laukeavat uudelleen jokaisella kutsulla. Käytä samalle parametrille vain yhtä kirjoitustapaa, jos saman arvon pitää vaikuttaa myös seuraavalla kirjoituskerralla. Tarkemmat tiedot ovat sivulla [Parametrien asettaminen](/avatars/parameter-setters/).
:::

Käyttöoikeus ei riipu skriptityypistä eikä omistajasta, joten myös maailma- tai propskripti voi asettaa paikallisen pelaajan avatarin parametreja.

### Avatarin kuva [#avatar-picture]

Koska kuva täytyy ensin ladata, `RequestImage` ei palauta arvoa, vaan kutsuu sille annettua funktiota, kun kuvapyyntö valmistuu. Toteutustapa näkyy esimerkissä [Pelaajaprofiili ja avatarin kuva](../examples/player-profile-picture).

| Metodi | Kuvaus |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Pyytää avatarin kuvan. Anna toisen argumentin arvoksi `true`, jotta funktio saa kuvan `Texture`-tyyppisenä `Texture2D`-tyypin sijaan. |
| `callback(texture, avatarId)` | Takaisinkutsussa funktiolle annetaan tekstuuri ja avatarin tunniste. Jos kuvan lataus epäonnistuu, tekstuurin paikalla on `nil`. |
