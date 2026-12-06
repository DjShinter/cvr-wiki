---
title: "PlayerAPI"
description: "Globaali PlayerAPI-muuttuja ja Player-objekti Lua-skripteissä. Pelaajaluettelot, Animatorin ydinparametrien arvot ja sijaintitiedot sekä paikallisen pelaajan liikkumisen, teleporttauksen ja IK:n ohjaus."
tags: [lua, api, player]
source: "ABI_RC.API.Player (Assembly-CSharp.dll)"
sourceHash: "29735b42b2a8"
---

`PlayerAPI` luettelee instanssin pelaajat ja palauttaa heitä vastaavat [Player](#player)-objektit, joista voi lukea tunnistetiedot, Animatorin ydinparametrien arvot ja sijaintitiedot. Rajapinnalla voi myös ohjata paikallisen pelaajan liikkumista, teleportata pelaajan, muuttaa lentotilaa, vaihtaa avataria ja säätää IK-painoja, mutta useimpien toimintojen käyttö riippuu omistajuudesta ja pelaajan liikkumisasetuksista. Instanssiin liittymisen ja sieltä poistumisen takaisinkutsut kuvataan kohdassa [Pelaajatapahtumat](./events#player-events).

## Staattiset funktiot [#static-functions]

| Nimi | Kuvaus |
| --- | --- |
| `FindPlayerByUsername(string username) : Player` | Pelaaja, jolla on kyseinen käyttäjänimi, tai `nil`. |
| `FindPlayerByUserId(string userId) : Player` | Pelaaja, jolla on kyseinen käyttäjätunniste, tai `nil`. |
| `GetClosestPlayer(Vector3 position) : Player` | Lähimpänä sijaintia `position` oleva pelaaja (paikallinen tai toinen pelaaja). |
| `IsFriendsWith(string userId) : bool` | Onko kyseinen käyttäjä paikallisen pelaajan kaveri. |

## Staattiset ominaisuudet [#static-properties]

| Nimi | Kuvaus |
| --- | --- |
| `LocalPlayer : Player` | Paikallinen pelaaja. |
| `AllPlayers : List<Player>` | Kaikki pelaajat, myös paikallinen pelaaja. |
| `RemotePlayers : List<Player>` | Kaikki muut pelaajat. |
| `PlayerCount : int` | Pelaajamäärä, mukaan lukien paikallinen pelaaja. |

## Player [#player]

`Player` edustaa joko paikallista tai toista pelaajaa, ja tämän osion jäsenet toimivat kummassakin tapauksessa. Jos skripti käyttää aiemmin talteen otettua pelaajaobjektia, tarkista sen kelpoisuus ensin kutsulla `IsValid(player)`, sillä objekti ei enää kelpaa pelaajan poistuttua instanssista.

### Ominaisuudet [#properties]

| Nimi | Kuvaus |
| --- | --- |
| `IsLocal : bool` | Onko kyseessä paikallinen pelaaja. |
| `IsRemote : bool` | Onko kyseessä toinen pelaaja. |
| `Username : string` | Pelaajan käyttäjänimi. |
| `UserID : string` | Pelaajan käyttäjätunniste. Tunnista pelaajat tämän arvon perusteella, sillä käyttäjänimi voi vaihtua. |
| `Avatar : Avatar` | Pelaajan [Avatar](./avatar-api#avatar)-objekti. |
| `Spawnables : List<Spawnable>` | Pelaajan maailmaan tuomat esineet (katso [Spawnable](./spawnable-api#spawnable)). |
| `Core` | Pelaajan [ydinparametrit](#core-parameters). |
| `IsNameplateActive : bool` | Näkyykö pelaajan nimikyltti paikallisen tai muiden pelaajien nimikylttiasetuksen mukaan. |

### Ydinparametrit [#core-parameters]

`Player.Core` näyttää avatarin Animatorin ydinparametrien arvot, joita skripti voi vain lukea. Peli asettaa arvot avatarin animointia varten, joten ne eivät välttämättä vastaa suoraan pelaajan syötteitä. Kunkin arvon muodostuminen kuvataan sivulla [Animator-parametrit](/avatars/animator-parameters/).

| Nimi | Kuvaus |
| --- | --- |
| `Core.MovementX : float` | Sivuttaisliikkeen arvo välillä `-1.0` ... `1.0`. |
| `Core.MovementY : float` | Etenemisliikkeen arvo välillä `-1.0` ... `1.0`. |
| `Core.GestureLeft : float` | Vasemman käden ele välillä `-1.0` ja `6.0`. Arvot välillä `0.0` ... `1.0` ilmaisevat nyrkin analogisen painon. Katso [eleiden arvot](#gesture-values). |
| `Core.GestureLeftIdx : float` | Vasemman käden ele pyöristettynä lähimpään kokonaislukuun. |
| `Core.GestureRight : float` | Oikean käden ele samalla arvoalueella. |
| `Core.GestureRightIdx : float` | Oikean käden ele pyöristettynä lähimpään kokonaislukuun. |
| `Core.Crouching : bool` | Pelaaja on kyykyssä. |
| `Core.Prone : bool` | Pelaaja makaa vatsallaan. |
| `Core.Flying : bool` | Pelaaja lentää tai käyttää painottoman tilan ohjausta. |
| `Core.Sitting : bool` | Pelaaja istuu. |
| `Core.Swimming : bool` | Pelaaja ui. |
| `Core.Grounded : bool` | Pelaaja on maassa. Arvo on tosi myös pelaajan uidessa, istuessa tai ollessa tauolla. |
| `Core.AFK : bool` | Pelaaja on poissa. Tila aktivoituu, kun VR-lasit riisutaan AFK-tunnistuksen ollessa käytössä tai kun pelaaja ottaa AFK-tilan käyttöön itse. |
| `Core.Toggle : int` | Valittu vaihtovalinnan tila välillä `0` ja `7`. |
| `Core.Emote : int` | Toistettava eleanimaatio välillä `0` (ei animaatiota) ja `8`. Paikallisella pelaajalla arvo palaa nollaan (`0`) 0,1 sekunnin kuluessa asetuksesta. |
| `Core.CancelEmote : bool` | Tosi, kun eleanimaatio pitää keskeyttää, esimerkiksi pelaajan liikkuessa. |
| `Core.VisemeIdx : int` | Nykyisen viseemin indeksi välillä `0` ja `14`. Katso [viseemien arvot](#viseme-values). |
| `Core.VisemeLoudness : float` | Viseemin äänenvoimakkuus välillä `0.0` ja `1.0`. |
| `Core.DistanceTo : float` | Etäisyys paikalliseen pelaajaan metreinä. Paikallisella pelaajalla arvo on aina `0.0`. |

:::note[Tulossa public-nightly-haaraan]
Buildista 27075534 (2026-12-02) lähtien `Core.GestureLeftIdx` ja `Core.GestureRightIdx` saavat eleen pyöristetyn arvon, vaikka avatarin Animator-ohjaimessa ei olisi samannimistä parametria. Aiemmin arvot päivittyivät vain, jos kyseinen parametri oli määritetty. Muiden pelaajien kohdalla `Core.CancelEmote` on tavallisesti `true` vain, jos pelaaja liikkuu eleanimaation aikana, ja muulloin `false`. Kun avatar tulee uudelleen näkyviin tai kun taistelussa toistetaan kuolinanimaatio, peli voi silti pakottaa arvoksi `true` seuraavaan tavanomaiseen päivitykseen saakka.
:::

#### Eleiden arvot [#gesture-values]

Arvot vastaavat CCK:n luettelotyyppiä `ABI.CCK.Scripts.CVRCommon.GestureIndex`, joka on määritelty `Assembly-CSharp.dll`-kokoonpanossa.

| Arvo | Ele |
| --- | --- |
| `-1` | Avoin käsi |
| `0` | Neutraali |
| `0` ... `1` | Nyrkki (analoginen paino, `1` on täysin suljettu nyrkki) |
| `2` | Peukku ylös |
| `3` | Sormipyssy |
| `4` | Osoitus etusormella |
| `5` | V-merkki (rauhanmerkki) |
| `6` | Rock-ele |

Sivulla [Käsieleet](/avatars/hand-gestures/) kuvataan, miten arvot muodostuvat eri syötelaitteilla.

#### Viseemien arvot [#viseme-values]

| Indeksi | Viseemi | Indeksi | Viseemi | Indeksi | Viseemi |
| --- | --- | --- | --- | --- | --- |
| `0` | sil | `5` | kk | `10` | aa |
| `1` | PP | `6` | CH | `11` | E |
| `2` | FF | `7` | SS | `12` | I |
| `3` | TH | `8` | nn | `13` | O |
| `4` | DD | `9` | RR | `14` | U |

### Sijainti ja suunta [#position-and-orientation]

| Nimi | Kuvaus |
| --- | --- |
| `GetPosition() : Vector3` | Pelaajan nykyinen sijainti maailmakoordinaatistossa. |
| `GetRotation() : Quaternion` | Pelaajan nykyinen kierto maailmakoordinaatistossa. |
| `GetForward(): Vector3` | Pelaajan etusuunnan vektori. |

### Katselu- ja äänipisteet [#view-and-voice-points]

| Nimi | Kuvaus |
| --- | --- |
| `GetViewPointPosition() : Vector3` | Katselupisteen sijainti maailmakoordinaatistossa. |
| `GetViewPointRotation() : Quaternion` | Katselupisteen kierto maailmakoordinaatistossa. |
| `GetVoicePointPosition() : Vector3` | Äänipisteen sijainti maailmakoordinaatistossa. |
| `GetVoicePointRotation() : Quaternion` | Äänipisteen kierto maailmakoordinaatistossa. |

### Painovoima [#gravity]

| Nimi | Kuvaus |
| --- | --- |
| `GetGravity() : Vector3` | Pelaajaan tällä hetkellä vaikuttava painovoimavektori. |
| `GetGravityDirection() : Vector3` | Pelaajaan vaikuttavan painovoiman suunta. |

### Profiilikuva [#profile-picture]

Koska kuva on ensin ladattava, `RequestProfileImage` ei palauta arvoa vaan kutsuu sille annettua funktiota, kun pyyntö valmistuu. Esimerkki [Pelaajan profiilikuva ja avatarin kuva](../examples/player-profile-picture) näyttää, miten pyyntö tehdään ja miten tulos käsitellään.

| Nimi | Kuvaus |
| --- | --- |
| `RequestProfileImage(function callback, bool castToTexture = false) : void` | Pyytää pelaajan profiilikuvan. Anna toiseksi argumentiksi `true`, jos haluat kuvan `Texture`-tyyppisenä `Texture2D`-tyypin sijaan. `Material.SetTexture` vaatii tämän. |
| `callback(texture, userId)` | Funktio saa tekstuurin (tai arvon `nil`, jos lataus epäonnistui) ja pelaajan käyttäjätunnisteen. |

### Nimikyltti [#nameplate]

| Nimi | Kuvaus |
| --- | --- |
| `GetNameplatePosition() : Vector3` | Nimikyltin sijainti pelaajan yläpuolella maailmakoordinaatistossa. |

## Paikallinen pelaaja [#local-player]

Tämän osion jäsenet palauttavat arvoja vain paikallisesta pelaajasta. Jos kohteena on toinen pelaaja, lukumetodit palauttavat arvon `nil` ja muut metodit eivät tee mitään.

### Metodien käyttöoikeudet [#who-can-call-what]

Sivulla [Konteksti ja käyttöoikeudet](./context-and-permissions) kuvattujen sääntöjen lisäksi peli tekee kaksi tarkistusta.

Vain omistajalle tarkoitetut metodit (`Respawn`, `SetFlight`, `SetImmobilized`, `SwitchAvatar`, `SetBodyControl*`) edellyttävät, että skriptin omistajakonteksti on paikallinen. Ehto täyttyy kaikissa maailmaskripteissä sekä skripteissä, jotka kuuluvat paikallisen pelaajan käyttämään avatariin (`IsWornByMe`) tai hänen maailmaan tuomaansa propiin (`IsSpawnedByMe`). Muista skripteistä tehdyt kutsut aiheuttavat käyttöoikeusvirheen.

Liikkumismetodeja (`SetPosition`, `SetRotation`, `SetControllerVelocity`, `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint`, `TeleportPlayerTo`) voi kutsua mistä tahansa skriptistä, mutta peli toteuttaa liikkeen vain, jos pelaajan *move without user input* -asetus sallii skriptin ohjata liikkumista. Asetus sallii aina maailmaskriptit ja propit, jotka maailma tuo instanssiin. Muissa propeissa ja avatareissa asetus määrää, toteutuuko liike. Oletusarvoisesti sallittuja ovat paikallisen pelaajan ja hänen kavereidensa käyttämät avatarit sekä heidän maailmaan tuomansa propit. Avatarien ja propien skripteissä metodit `AddForce`, `LaunchCharacter`, `ResetAllForces` ja `PauseGroundConstraint` sekä useimmat metodin `TeleportPlayerTo` ylikuormitukset toimivat lisäksi vain, jos maailma sallii lentämisen. Jos avatarin skriptistä tehty kutsu ei näytä liikuttavan pelaajaa, tarkista ensin nämä kaksi asetusta.

### Ominaisuudet [#properties-1]

| Nimi | Kuvaus |
| --- | --- |
| `IsAuthenticated : bool` | Onko pelaaja tunnistautunut. |
| `IsUsingVR : bool` | Onko pelaaja VR-tilassa. |
| `ImmersionDepth : float` | Kuinka syvällä vedessä pelaaja on. Arvo `0` tarkoittaa, että pelaaja on veden ulkopuolella, ja `1`, että hän on kokonaan pinnan alla. |
| `IsImmobilized : bool` | Onko pelaajan liikkuminen estetty. |
| `IsFlying : bool` | Lentääkö pelaaja. |
| `IsFlyingWithNoClip : bool` | Lentääkö pelaaja ilman törmäyksiä (no-clip). |
| `IsFlightAllowed : bool` | Salliiko nykyinen maailma lentämisen. |

### Metodit [#methods]

| Nimi | Kuvaus |
| --- | --- |
| `GetHeadingOffset() : float` | Pelialueen etusuunnan ja pelaajan nykyisen etusuunnan välinen kulma. |
| `GetPlaySpaceScale() : float` | Avatarin korkeuden suhde pelaajan todelliseen pituuteen. |
| `GetPlaySpaceOffset() : Vector3` | Siirtymä pelialueen keskeltä pelaajan sijaintiin paikallisessa koordinaatistossa. |
| `GetControllerVelocity() : Vector3` | Pelaajan liikeohjaimen nykyinen nopeusvektori. |

### Liikkuminen [#movement]

| Nimi | Kuvaus |
| --- | --- |
| `Respawn() : void` | Palauttaa pelaajan aloituspisteeseen. Vain omistajalle. |
| `SetFlight(bool flightEnable, bool noClipEnabled) : void` | Kytkee lentämisen ja törmäysten ohituksen päälle tai pois. Vain omistajalle. |
| `SetImmobilized(bool isImmobilized) : void` | Estää tai vapauttaa pelaajan liikkumisen. Vain omistajalle. |
| `AddForce(Vector3 force, ForceMode forceMode = Force) : void` | Kohdistaa pelaajaan voiman. |
| `LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity = false, bool overrideLateralVelocity = false) : void` | Sinkauttaa pelaajan annetulla lähtönopeudella. |
| `ResetAllForces() : void` | Nollaa kaikki pelaajaan vaikuttavat voimat. |
| `PauseGroundConstraint() : void` | Poistaa maassa pitävän rajoitteen 0,1 sekunniksi, jotta pelaaja voi irrota maasta. |
| `SetControllerVelocity(Vector3 velocity) : void` | Asettaa pelaajan liikeohjaimen nopeusvektorin. |
| `SetPosition(Vector3 worldPosition) : void` | Siirtää pelaajan ilman interpolointia, maakosketuksen päivitystä tai nopeuden säilyttämistä. Jos haluat säätää näitä, käytä [teleporttausta](#teleportation). |
| `SetRotation(Quaternion worldRotation) : void` | Kääntää pelaajaa samalla periaatteella. |

### Teleporttaus [#teleportation]

| Nimi | Kuvaus |
| --- | --- |
| `TeleportPlayerTo(Vector3 targetPos, bool interpolate, bool updateGround, bool preserveVelocity = false, Quaternion? rotationDifference = nil)` | Teleporttaa sijaintiin ja voi samalla kääntää pelaajaa annetun kiertoeron verran. |
| `TeleportPlayerTo(Vector3 targetPos, Vector3 targetEulerRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teleporttaa sijaintiin ja asettaa kierron Euler-kulmina. |
| `TeleportPlayerTo(Vector3 targetPos, Quaternion targetRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teleporttaa sijaintiin ja asettaa kierron. Tämä ylikuormitus ohittaa maailman lentorajoituksen tarkistuksen. |
| `TeleportPlayerTo(Transform targetTransform, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teleporttaa Transformin sijaintiin ja kääntää pelaajan sen suuntaan. |

### Avatarin hallinta [#avatar-management]

| Nimi | Kuvaus |
| --- | --- |
| `SwitchAvatar(string avatarId) : bool` | Lataa avatarin paikalliselle pelaajalle. Palauttaa `false`, kun avatarin vaihtojen yhteinen kolmen sekunnin käyttöväli on vielä kesken. Vain omistajalle. |

### IK-ohjaus [#ik-control]

#### Ominaisuudet [#properties-2]

| Nimi | Kuvaus |
| --- | --- |
| `IKLeftWristToPalmAxis : Vector3` | Vasemman käden luun paikallinen akseli ranteesta kämmentä kohti. |
| `IKLeftPalmToThumbAxis : Vector3` | Vasemman käden luun paikallinen akseli kämmenestä peukaloa kohti. |
| `IKRightWristToPalmAxis : Vector3` | Vastaava akseli oikeassa kädessä. |
| `IKRightPalmToThumbAxis : Vector3` | Vastaava akseli oikeassa kädessä. |

#### Metodit [#methods-1]

Kaikki painot ovat välillä `0.0` ja `1.0`, ja näitä metodeja voi kutsua vain skriptistä, jonka omistajakonteksti on paikallinen.

| Nimi | Kuvaus |
| --- | --- |
| `SetBodyControlHeadWeight(float value) : void` | Pään kehonohjauspaino. |
| `SetBodyControlPelvisWeight(float value) : void` | Lantion kehonohjauspaino. |
| `SetBodyControlLeftArmWeight(float value) : void` | Vasemman käsivarren kehonohjauspaino. |
| `SetBodyControlRightArmWeight(float value) : void` | Oikean käsivarren kehonohjauspaino. |
| `SetBodyControlLeftLegWeight(float value) : void` | Vasemman jalan kehonohjauspaino. |
| `SetBodyControlRightLegWeight(float value) : void` | Oikean jalan kehonohjauspaino. |
| `SetBodyControlLocomotionWeight(float value) : void` | Liikkumisen kehonohjauspaino. |
