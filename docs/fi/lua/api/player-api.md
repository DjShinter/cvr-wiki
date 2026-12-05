---
title: "PlayerAPI"
description: "Globaali PlayerAPI-muuttuja ja Player-objekti. Lue pelaajalistat, Animatorin ydinparametrit ja sijainnit tai ohjaa paikallisen pelaajan liikkumista, teleporttausta ja IK:ta."
tags: [lua, api, player]
source: "ABI_RC.API.Player (Assembly-CSharp.dll)"
sourceHash: "29735b42b2a8"
---

`PlayerAPI` listaa instanssin pelaajat ja antaa heistä [Player](#player)-objektit. Voit lukea kustakin pelaajasta tunnistetiedot, Animatorin ydinparametrit ja sijainnit. Paikallista pelaajaa voit lisäksi liikuttaa ja teleportata, kytkeä lennon päälle, vaihtaa avataria ja säätää IK-painoja. Useimpien toimintojen käyttö riippuu skriptin omistajasta ja pelaajan liikkumisasetuksista. Liittymisen ja poistumisen takaisinkutsut kuvataan kohdassa [Pelaajan tapahtumat](./events#player-events).

## Staattiset funktiot

| Nimi | Kuvaus |
| --- | --- |
| `FindPlayerByUsername(string username) : Player` | Pelaaja, jolla on kyseinen käyttäjänimi, tai `nil`. |
| `FindPlayerByUserId(string userId) : Player` | Pelaaja, jolla on kyseinen käyttäjätunniste, tai `nil`. |
| `GetClosestPlayer(Vector3 position) : Player` | Lähimpänä sijaintia `position` oleva pelaaja (paikallinen tai toinen pelaaja). |
| `IsFriendsWith(string userId) : bool` | Onko kyseinen käyttäjä paikallisen pelaajan kaveri. |

## Staattiset ominaisuudet

| Nimi | Kuvaus |
| --- | --- |
| `LocalPlayer : Player` | Paikallinen pelaaja. |
| `AllPlayers : List<Player>` | Kaikki pelaajat, myös paikallinen pelaaja. |
| `RemotePlayers : List<Player>` | Kaikki muut pelaajat. |
| `PlayerCount : int` | Pelaajamäärä, mukaan lukien paikallinen pelaaja. |

## Player

`Player` voi olla paikallinen tai toinen pelaaja. Tämän osion jäsenet toimivat molemmille. Jos tallensit pelaajaobjektin aiemmin, tarkista sen kelpoisuus kutsulla `IsValid(player)` ennen käyttöä. Objekti ei ole enää kelvollinen, kun pelaaja poistuu.

### Ominaisuudet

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

### Ydinparametrit

`Player.Core` näyttää avatarin Animatorin ydinparametrit, jotka ovat vain luettavissa. Peli animoi avataria näillä arvoilla, joten ne voivat poiketa pelaajan käsittelemättömistä syötteistä. Katso [Animator-parametrit](/avatars/animator-parameters/), jos haluat tietää, miten kukin arvo muodostuu.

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

:::note[Coming in public-nightly]
Koontiversiosta 27075534 (2026-12-02) alkaen `Core.GestureLeftIdx` ja `Core.GestureRightIdx` seuraavat pyöristettyä eleen arvoa silloinkin, kun avatarin Animator-ohjaimessa ei ole samannimistä parametria. Aiemmin ne päivittyivät vain, jos parametri oli olemassa. Muilla pelaajilla `Core.CancelEmote` on yleensä `true` vain silloin, kun eleanimaatio toistuu ja pelaaja liikkuu. Muulloin se on `false`. Kun avatar tulee taas näkyviin tai taistelun kuolinanimaation yhteydessä, peli voi pakottaa arvoksi `true` seuraavaan normaaliin päivitykseen saakka.
:::

#### Eleiden arvot

Arvot vastaavat CCK:n luettelotyyppiä `ABI.CCK.Scripts.CVRCommon.GestureIndex` tiedostossa `Assembly-CSharp.dll`.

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

Katso [Käsieleet](/avatars/hand-gestures/), jos haluat tietää, miten kukin syötelaite tuottaa nämä arvot.

#### Viseemien arvot

| Indeksi | Viseemi | Indeksi | Viseemi | Indeksi | Viseemi |
| --- | --- | --- | --- | --- | --- |
| `0` | sil | `5` | kk | `10` | aa |
| `1` | PP | `6` | CH | `11` | E |
| `2` | FF | `7` | SS | `12` | I |
| `3` | TH | `8` | nn | `13` | O |
| `4` | DD | `9` | RR | `14` | U |

### Sijainti ja suunta

| Nimi | Kuvaus |
| --- | --- |
| `GetPosition() : Vector3` | Pelaajan nykyinen sijainti maailmakoordinaatistossa. |
| `GetRotation() : Quaternion` | Pelaajan nykyinen kierto maailmakoordinaatistossa. |
| `GetForward(): Vector3` | Pelaajan etusuunnan vektori. |

### Katselu- ja äänipisteet

| Nimi | Kuvaus |
| --- | --- |
| `GetViewPointPosition() : Vector3` | Katselupisteen sijainti maailmakoordinaatistossa. |
| `GetViewPointRotation() : Quaternion` | Katselupisteen kierto maailmakoordinaatistossa. |
| `GetVoicePointPosition() : Vector3` | Äänipisteen sijainti maailmakoordinaatistossa. |
| `GetVoicePointRotation() : Quaternion` | Äänipisteen kierto maailmakoordinaatistossa. |

### Painovoima

| Nimi | Kuvaus |
| --- | --- |
| `GetGravity() : Vector3` | Pelaajaan tällä hetkellä vaikuttava painovoimavektori. |
| `GetGravityDirection() : Vector3` | Pelaajaan vaikuttavan painovoiman suunta. |

### Profiilikuva

Kuva täytyy ensin ladata, joten `RequestProfileImage` ei palauta arvoa. Se kutsuu funktiotasi, kun pyyntö on valmis. [Pelaajaprofiili ja avatarin kuva](../examples/player-profile-picture) näyttää koko vaihesarjan.

| Nimi | Kuvaus |
| --- | --- |
| `RequestProfileImage(function callback, bool castToTexture = false) : void` | Pyytää pelaajan profiilikuvan. Anna toiseksi argumentiksi `true`, jos haluat kuvan `Texture`-tyyppisenä `Texture2D`-tyypin sijaan. `Material.SetTexture` vaatii tämän. |
| `callback(texture, userId)` | Funktio saa tekstuurin (tai arvon `nil`, jos lataus epäonnistui) ja pelaajan käyttäjätunnisteen. |

### Nimikyltti

| Nimi | Kuvaus |
| --- | --- |
| `GetNameplatePosition() : Vector3` | Nimikyltin sijainti pelaajan yläpuolella maailmakoordinaatistossa. |

## Paikallinen pelaaja

Alla olevat jäsenet toimivat vain paikallisella pelaajalla. Toisella pelaajalla lukumetodit palauttavat `nil` ja muut metodit eivät tee mitään.

### Metodien käyttöoikeudet

Peli tekee [kontekstisääntöjen](./context-and-permissions) lisäksi kaksi tarkistusta.

Omistajalle rajatut metodit (`Respawn`, `SetFlight`, `SetImmobilized`, `SwitchAvatar`, `SetBodyControl*`) edellyttävät, että skriptin omistaja on paikallinen. Sallittuja ovat kaikki maailmaskriptit, paikallisen pelaajan käyttämän avatarin skriptit (`IsWornByMe`) ja paikallisen pelaajan maailmaan tuoman esineen skriptit (`IsSpawnedByMe`). Muissa skripteissä kutsu aiheuttaa käyttöoikeusvirheen.

Voit kutsua liikkumismetodeja (`SetPosition`, `SetRotation`, `SetControllerVelocity`, `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint`, `TeleportPlayerTo`) mistä tahansa skriptistä. Peli toteuttaa liikkeen vain, jos pelaajan *move without user input* -asetus sallii sen kyseisestä skriptistä. Maailmaskriptit ja maailman tuomat esineet ovat aina sallittuja. Avatarien ja esineiden skripteissä asetus ratkaisee. Oletuksena se sallii paikallisen pelaajan tai hänen kaverinsa käyttämät avatarit ja maailmaan tuomat esineet. Avatarien ja esineiden skripteissä `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint` ja useimmat `TeleportPlayerTo`-ylikuormitukset toimivat lisäksi vain maailmoissa, joissa lentäminen on sallittu. Jos avatarisi skripti ei liikuta pelaajaa, tarkista ensin nämä kaksi asetusta.

### Ominaisuudet

| Nimi | Kuvaus |
| --- | --- |
| `IsAuthenticated : bool` | Onko pelaaja tunnistautunut. |
| `IsUsingVR : bool` | Onko pelaaja VR-tilassa. |
| `ImmersionDepth : float` | Kuinka syvällä vedessä pelaaja on. Arvo `0` tarkoittaa, että pelaaja on veden ulkopuolella, ja `1`, että hän on kokonaan pinnan alla. |
| `IsImmobilized : bool` | Onko pelaajan liikkuminen estetty. |
| `IsFlying : bool` | Lentääkö pelaaja. |
| `IsFlyingWithNoClip : bool` | Lentääkö pelaaja ilman törmäyksiä (no-clip). |
| `IsFlightAllowed : bool` | Salliiko nykyinen maailma lentämisen. |

### Metodit

| Nimi | Kuvaus |
| --- | --- |
| `GetHeadingOffset() : float` | Pelialueen etusuunnan ja pelaajan nykyisen etusuunnan välinen kulma. |
| `GetPlaySpaceScale() : float` | Avatarin korkeuden suhde pelaajan todelliseen pituuteen. |
| `GetPlaySpaceOffset() : Vector3` | Siirtymä pelialueen keskeltä pelaajan sijaintiin paikallisessa koordinaatistossa. |
| `GetControllerVelocity() : Vector3` | Pelaajan liikeohjaimen nykyinen nopeusvektori. |

### Liikkuminen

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

### Teleporttaus

| Nimi | Kuvaus |
| --- | --- |
| `TeleportPlayerTo(Vector3 targetPos, bool interpolate, bool updateGround, bool preserveVelocity = false, Quaternion? rotationDifference = nil)` | Teleporttaa sijaintiin ja voi samalla kääntää pelaajaa annetun kiertoeron verran. |
| `TeleportPlayerTo(Vector3 targetPos, Vector3 targetEulerRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teleporttaa sijaintiin ja asettaa kierron Euler-kulmina. |
| `TeleportPlayerTo(Vector3 targetPos, Quaternion targetRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teleporttaa sijaintiin ja asettaa kierron. Tämä ylikuormitus ohittaa maailman lentorajoituksen tarkistuksen. |
| `TeleportPlayerTo(Transform targetTransform, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teleporttaa Transformin sijaintiin ja kääntää pelaajan sen suuntaan. |

### Avatarin hallinta

| Nimi | Kuvaus |
| --- | --- |
| `SwitchAvatar(string avatarId) : bool` | Lataa avatarin paikalliselle pelaajalle. Palauttaa `false`, kun avatarin vaihtojen yhteinen kolmen sekunnin käyttöväli on vielä kesken. Vain omistajalle. |

### IK-ohjaus

#### Ominaisuudet

| Nimi | Kuvaus |
| --- | --- |
| `IKLeftWristToPalmAxis : Vector3` | Vasemman käden luun paikallinen akseli ranteesta kämmentä kohti. |
| `IKLeftPalmToThumbAxis : Vector3` | Vasemman käden luun paikallinen akseli kämmenestä peukaloa kohti. |
| `IKRightWristToPalmAxis : Vector3` | Vastaava akseli oikeassa kädessä. |
| `IKRightPalmToThumbAxis : Vector3` | Vastaava akseli oikeassa kädessä. |

#### Metodit

Kaikki painot ovat välillä `0.0` ja `1.0`. Vain omistaja voi kutsua näitä metodeja.

| Nimi | Kuvaus |
| --- | --- |
| `SetBodyControlHeadWeight(float value) : void` | Pään kehonohjauspaino. |
| `SetBodyControlPelvisWeight(float value) : void` | Lantion kehonohjauspaino. |
| `SetBodyControlLeftArmWeight(float value) : void` | Vasemman käsivarren kehonohjauspaino. |
| `SetBodyControlRightArmWeight(float value) : void` | Oikean käsivarren kehonohjauspaino. |
| `SetBodyControlLeftLegWeight(float value) : void` | Vasemman jalan kehonohjauspaino. |
| `SetBodyControlRightLegWeight(float value) : void` | Oikean jalan kehonohjauspaino. |
| `SetBodyControlLocomotionWeight(float value) : void` | Liikkumisen kehonohjauspaino. |
