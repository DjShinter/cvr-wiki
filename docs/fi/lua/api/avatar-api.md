---
title: "AvatarAPI"
description: "Globaali AvatarAPI-muuttuja ja Avatar-objekti. Lue avatarin tunniste, korkeus, luut ja Animator-parametrit tai pyydä avatarin kuva."
tags: [lua, api, avatar]
source: "ABI_RC.API.Avatar (Assembly-CSharp.dll)"
sourceHash: "09544e088ea5"
---

`AvatarAPI` antaa käyttöösi kaksi avataria. `AvatarAPI.LocalAvatar` on paikallisen pelaajan avatar, ja `AvatarAPI.CurrentAvatar` on avatar, jossa skripti ajetaan. [Avatar](#avatar)-objektista voit lukea tunnisteen, korkeuden, humanoidiluut ja Animator-parametrit sekä pyytää avatarin kuvan. Latauksen ja tyhjennyksen takaisinkutsut kuvataan kohdassa [Avatarin tapahtumat](./events#avatar-events).

## Staattiset ominaisuudet

| Nimi | Kuvaus |
| --- | --- |
| `LocalAvatar : Avatar` | Paikallisen pelaajan avatar. |
| `CurrentAvatar : Avatar` | Avatar, jossa tämä skripti ajetaan. Ominaisuus on käytettävissä vain avatarskripteissä. Muissa skripteissä sen lukeminen aiheuttaa käyttöoikeusvirheen. |

## Avatar

Saat `Avatar`-objektin joko `AvatarAPI`-rajapinnasta tai lukemalla [Player](./player-api#player)-objektin `Player.Avatar`-ominaisuuden.

### Ominaisuudet

| Ominaisuus | Kuvaus |
| --- | --- |
| `AvatarID : string` | Avatarin resurssitunniste. |
| `Wearer : Player` | Avataria käyttävän pelaajan [Player](./player-api#player)-objekti. |
| `IsLoaded : bool` | Onko avatar ladattu. |
| `IsHuman : bool` | Onko avatarin Animator humanoidityyppinen. |

### Korkeus

| Metodi | Kuvaus |
| --- | --- |
| `GetHeight() : float` | Avatarin korkeus. Palauttaa katselupisteen korkeuden, jos avataria ei ole ladattu. |
| `GetInitialHeight() : float` | Avatarin alkuperäinen korkeus. Jos avataria ei ole ladattu, arvo on `1.6`. |

### Luut

| Metodi | Kuvaus |
| --- | --- |
| `HasBone(HumanBodyBones humanBone) : bool` | Onko avatarilla kyseinen humanoidiluu. |
| `GetBonePosition(HumanBodyBones humanBone) : Vector3` | Luun sijainti maailmakoordinaatistossa. Jos luu puuttuu, arvo on `nil`. |
| `GetBoneRotation(HumanBodyBones humanBone) : Quaternion` | Luun kierto maailmakoordinaatistossa. Jos luu puuttuu, arvo on `nil`. |
| `GetBonePositionAndRotation(HumanBodyBones humanBone) : Vector3, Quaternion` | Molemmat arvot. Jos luu puuttuu, paluuarvo on `nil`. |

`HumanBodyBones` tulee `UnityEngine`-moduulista. Esimerkiksi pään luu on `UnityEngine.HumanBodyBones.Head`.

### Animator-parametrit

| Metodi | Kuvaus |
| --- | --- |
| `HasParameter(string parameterName) : bool` | Onko avatarin Animatorissa kyseinen parametri. |
| `GetParameterAsBool(string parameterName) : bool` | Parametrin arvo totuusarvona. Jos parametria ei ole, paluuarvo on `nil`. |
| `GetParameterAsInt(string parameterName) : int` | Parametrin arvo kokonaislukuna. Jos parametria ei ole, paluuarvo on `nil`. |
| `GetParameterAsFloat(string parameterName) : float` | Parametrin arvo liukulukuna. Jos parametria ei ole, paluuarvo on `nil`. |
| `SetParameter(string parameterName, bool/int/float value) : void` | Asettaa parametrin arvon. Arvo muunnetaan parametrin varsinaiseen tyyppiin. |

`SetParameter` noudattaa samoja sääntöjä kuin muutkin [parametrien kirjoitusmetodit](/avatars/parameter-setters/). [Ydinparametrit](/avatars/animator-parameters/), kuten `MovementX` ja `GestureLeft`, ovat vain luettavissa. Metodi ohittaa niihin kohdistuvat kirjoitukset ilmoittamatta siitä. Paikallisen pelaajan avatarilla kutsu kulkee `PlayerSetup.ChangeAnimatorParam`-metodin kautta. Synkronoitavat parametrit välittyvät muille pelaajille ja AAS-valikko päivittyy. Toisen pelaajan avatarilla arvo muuttuu vain omassa peliasiakkaassasi.

:::note[Coming in public-nightly]
Koontiversiosta 27075534 (2026-12-02) alkaen `SetParameter` ohittaa liukuluku-, kokonaisluku- ja totuusarvoparametrien kirjoituksen, jos arvo on sama kuin pelin viimeksi parametriin kirjoittama arvo. Näin käy, vaikka olisit muuttanut arvoa välissä suoraan Animatorissa esimerkiksi Luan `Animator`-kirjoitusmetodilla. Laukaisinparametri aktivoituu jokaisella kutsulla. Käytä samalle parametrille vain yhtä kirjoitustapaa, jos haluat saman arvon kirjoittamisen vaikuttavan myös seuraavalla kerralla. Katso [Parametrien asettaminen](/avatars/parameter-setters/).
:::

Käyttöoikeustarkistus sallii kaikki skriptityypit ja omistajat, joten myös maailman tai esineen skripti voi asettaa paikallisen avatarin parametreja.

### Avatarin kuva

Kuva täytyy ensin ladata. `RequestImage` ei palauta arvoa. Se kutsuu funktiotasi, kun pyyntö on valmis. Katso [Pelaajaprofiili ja avatarin kuva](../examples/player-profile-picture).

| Metodi | Kuvaus |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Pyytää avatarin kuvan. Anna arvoksi `true`, jos haluat kuvan `Texture`-tyyppisenä `Texture2D`-tyypin sijaan. |
| `callback(texture, avatarId)` | Funktio saa tekstuurin (tai arvon `nil`, jos lataus epäonnistui) ja avatarin tunnisteen. |
