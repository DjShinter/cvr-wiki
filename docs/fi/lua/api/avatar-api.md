---
title: "AvatarAPI"
description: "Globaali AvatarAPI-rajapinta ja Avatar-objekti. Avatarin tunniste, korkeus, luut, Animator-parametrit ja kuvat."
tags: [lua, api, avatar]
source: "ABI_RC.API.Avatar (Assembly-CSharp.dll)"
sourceHash: "5d8062948b73"
---

`AvatarAPI` tarjoaa pääsyn kahteen avatariin. `AvatarAPI.LocalAvatar` viittaa paikallisen pelaajan avatariin ja `AvatarAPI.CurrentAvatar` avatariin, jonka skriptiä suoritetaan. [Avatar](#avatar)-objektista saa avatarin tunnisteen, korkeuden, humanoidiluut ja Animator-parametrit. Sen kautta voi myös pyytää avatarin kuvan. Avatarin lataukseen ja tyhjentämiseen liittyvät takaisinkutsut kuvataan kohdassa [Avatarin tapahtumat](./events#avatar-events).

## Staattiset ominaisuudet [#static-properties]

| Nimi | Kuvaus |
| --- | --- |
| `LocalAvatar : Avatar` | Paikallisen pelaajan avatar. |
| `CurrentAvatar : Avatar` | Avatar, jonka skriptiä suoritetaan. Käytettävissä vain avatarin skripteissä. Propin skriptissä tai maailmaskriptissä ominaisuuden lukeminen aiheuttaa virheen `Access to property CurrentAvatar (get) denied in a PROP object context.` (tai `WORLD`) ja pysäyttää skriptin. |

## Avatar [#avatar]

`Avatar`-objekti on saatavilla joko `AvatarAPI`-rajapinnasta tai [Player](./player-api#player)-objektin `Player.Avatar`-ominaisuudesta.

### Ominaisuudet [#properties]

| Ominaisuus | Kuvaus |
| --- | --- |
| `AvatarID : string` | Avatarin resurssitunniste tai tyhjä merkkijono, jos avataria ei ole ladattu. |
| `Wearer : Player` | Avataria käyttävän pelaajan [Player](./player-api#player)-objekti. |
| `IsLoaded : bool` | Ilmaisee, onko pelaajan avatar ladattu paikalliseen peliasiakkaaseen. Arvo on `false` latauksen aikana, kun estettyä tai virheellistä avataria korvaa Lookalike tai varahahmo, sekä sen jälkeen, kun piilotettu avatar on poistettu muistista (katso [Avatarin tapahtumat](./events#avatar-events)). |
| `IsHuman : bool` | Ilmaisee, käyttääkö avatarin Animator humanoidirigiä. |

### Korkeus [#height]

| Metodi | Kuvaus |
| --- | --- |
| `GetHeight() : float` | Avatarin korkeus. Jos avataria ei ole ladattu, palauttaa katselupisteen korkeuden. |
| `GetInitialHeight() : float` | Avatarin alkuperäinen korkeus. Jos avataria ei ole ladattu, palauttaa arvon `1.6`. |

### Humanoidiluut [#bones]

| Metodi | Kuvaus |
| --- | --- |
| `HasBone(HumanBodyBones humanBone) : bool` | Ilmaisee, löytyykö avatarilta määritetty humanoidiluu. |
| `GetBonePosition(HumanBodyBones humanBone) : Vector3` | Luun sijainti maailmakoordinaatistossa tai `nil`, jos luu puuttuu. |
| `GetBoneRotation(HumanBodyBones humanBone) : Quaternion` | Luun kierto maailmakoordinaatistossa tai `nil`, jos luu puuttuu. |
| `GetBonePositionAndRotation(HumanBodyBones humanBone) : Vector3, Quaternion` | Molemmat arvot tai `nil`, jos luu puuttuu. |

`HumanBodyBones` kuuluu `UnityEngine`-moduuliin. Esimerkiksi pääluuta vastaa `UnityEngine.HumanBodyBones.Head`.

### Animator-parametrit [#animator-parameters]

| Metodi | Kuvaus |
| --- | --- |
| `HasParameter(string parameterName) : bool` | Ilmaisee, löytyykö avatarin Animatorista määritetty parametri. |
| `GetParameterAsBool(string parameterName) : bool` | Parametrin arvo totuusarvona tai `nil`, jos parametria ei ole. |
| `GetParameterAsInt(string parameterName) : int` | Parametrin arvo kokonaislukuna tai `nil`, jos parametria ei ole. |
| `GetParameterAsFloat(string parameterName) : float` | Parametrin arvo liukulukuna tai `nil`, jos parametria ei ole. |
| `SetParameter(string parameterName, bool/int/float value) : void` | Asettaa parametrin arvon. Annettu arvo muunnetaan parametrin todelliseen tyyppiin. |

`SetParameter` noudattaa samoja sääntöjä kuin muutkin [parametrien kirjoitusmetodit](/avatars/parameter-setters/). [Ydinparametrit](/avatars/animator-parameters/), kuten `MovementX` ja `GestureLeft`, ovat vain luettavissa, joten metodi ohittaa niihin kohdistuvat kirjoitukset ilmoittamatta siitä. Paikallisen pelaajan avatarissa muutos toimii kuten valikosta tehty muutos. Synkronoitavat parametrit välittyvät muille pelaajille, ja uusi arvo näkyy sekä pikavalikon että päävalikon Advanced Avatar Settings -asetuksissa. Toisen pelaajan avatarissa arvo muuttuu vain paikallisessa peliasiakkaassa.

`SetParameter` ei muuta liukuluku-, kokonaisluku- tai totuusarvoparametria, jos annettu arvo vastaa viimeisintä pelin parametriin kirjoittamaa arvoa. Tämä pätee myös silloin, kun Animatorin arvoa on välillä muutettu suoraan (esimerkiksi Luan `Animator`-kirjoitusmetodilla). Laukaisinparametrit laukeavat poikkeuksellisesti uudelleen jokaisella kutsulla. Käytä samalle parametrille vain yhtä kirjoitustapaa, jos toistuvan arvon pitää vaikuttaa joka kerta. Katso tarkemmat tiedot sivulta [Parametrien asettaminen](/avatars/parameter-setters/).

Kaikki skriptit voivat kutsua metodia `SetParameter` sisällöstä ja sen omistajasta riippumatta. Myös maailman tai propin skripti voi siis asettaa paikallisen avatarin parametreja. Kun avatarin skriptin suoritus on kytketty päälle, skripti toimii vain avatarin käyttäjällä. Tällöin `AvatarAPI.CurrentAvatar.SetParameter(...)` muuttaa käyttäjän omaa avataria, ja sen synkronoitavat parametrit välittyvät muille pelaajille.

### Avatarin kuva [#avatar-picture]

Kuva on ensin ladattava, joten `RequestImage` ei palauta arvoa. Metodi kutsuu sille annettua funktiota, kun pyyntö on valmis. Käyttötapa näkyy esimerkissä [Pelaajaprofiili ja avatarin kuva](../examples/player-profile-picture).

| Metodi | Kuvaus |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Pyytää avatarin kuvan. Anna arvoksi `true`, jos funktiolle halutaan välittää `Texture`-tyyppinen kuva `Texture2D`-tyypin sijaan. |
| `callback(texture, avatarId)` | Funktiota kutsutaan tekstuurilla (tai arvolla `nil`, jos lataus epäonnistui) ja avatarin tunnisteella. |
