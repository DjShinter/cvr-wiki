---
title: "PlayerAPI"
description: "Globaali PlayerAPI-muuttuja ja Player-objekti. Pelaajaluettelot, Animatorin ydinparametrit ja sijaintitiedot sekä paikallisen pelaajan liikkumisen, teleporttauksen ja IK:n ohjaus."
tags: [lua, api, player]
source: "ABI_RC.API.Player (Assembly-CSharp.dll)"
sourceHash: "f0df5179cb61"
---

`PlayerAPI` luettelee instanssin pelaajat ja palauttaa heitä vastaavat [Player](#player)-objektit. Jokaisesta pelaajasta voi lukea tunnistetiedot, Animatorin ydinparametrien arvot ja sijaintitiedot. Paikallista pelaajaa koskevat lisäksi liikkuminen, teleporttaus, lentäminen, avatarin vaihtaminen ja IK-painojen säätö. Osa näistä toiminnoista on vain sisällön omistajan käytettävissä, ja liikkumiseen vaikuttavat myös pelaajan omat asetukset. Kukin peliasiakas liikuttaa ainoastaan paikallista pelaajaa, joten skriptillä ei voi tönäistä muita pelaajia. Instanssiin liittymisen ja sieltä poistumisen takaisinkutsut kuvataan kohdassa [Pelaajatapahtumat](./events#player-events).

## Staattiset funktiot [#static-functions]

| Nimi | Kuvaus |
| --- | --- |
| `FindPlayerByUsername(string username) : Player` | Pelaaja, jonka käyttäjänimi vastaa täsmälleen annettua nimeä (kirjainkoko huomioidaan), tai `nil`. |
| `FindPlayerByUserId(string userId) : Player` | Pelaaja, jolla on kyseinen käyttäjätunniste, tai `nil`. |
| `GetClosestPlayer(Vector3 position) : Player` | Lähimpänä sijaintia `position` oleva pelaaja (paikallinen tai toinen pelaaja), tai `nil`, jos noin kolmen kilometrin säteellä ei ole pelaajia. |
| `IsFriendsWith(string userId) : bool` | Onko kyseinen käyttäjä paikallisen pelaajan kaveri. Myös paikallisen pelaajan omalla käyttäjätunnisteella tulos on `true`. |

## Staattiset ominaisuudet [#static-properties]

| Nimi | Kuvaus |
| --- | --- |
| `LocalPlayer : Player` | Paikallinen pelaaja. |
| `AllPlayers : List<Player>` | Kaikki pelaajat paikallinen pelaaja mukaan lukien. |
| `RemotePlayers : List<Player>` | Kaikki muut pelaajat. |
| `PlayerCount : int` | Pelaajien määrä paikallinen pelaaja mukaan lukien. |

## Player [#player]

`Player` edustaa paikallista pelaajaa tai toista pelaajaa. Tämän osion jäsenet toimivat kummassakin tapauksessa. Tarkista aiemmin talteen otetun pelaajaobjektin kelpoisuus kutsulla `IsValid(player)` ennen käyttöä, sillä objekti ei enää kelpaa pelaajan poistuttua instanssista.

### Ominaisuudet [#properties]

| Nimi | Kuvaus |
| --- | --- |
| `IsLocal : bool` | Onko kyseessä paikallinen pelaaja. |
| `IsRemote : bool` | Onko kyseessä toinen pelaaja. |
| `Username : string` | Pelaajan käyttäjänimi. |
| `UserID : string` | Pelaajan käyttäjätunniste. Käytä pelaajan tunnistamiseen käyttäjätunnistetta käyttäjänimen sijaan. |
| `Avatar : Avatar` | Pelaajan [Avatar](./avatar-api#avatar)-objekti. |
| `Spawnables : List<Spawnable>` | Pelaajan maailmaan tuomat propit (katso [Spawnable](./spawnable-api#spawnable)). |
| `Core` | Pelaajan [ydinparametrit](#core-parameters). |
| `IsNameplateActive : bool` | Näytetäänkö pelaajan nimikyltti (paikallisen tai muiden pelaajien nimikylttiasetuksen mukaan). |

### Ydinparametrit [#core-parameters]

`Player.Core` tarjoaa avatarin Animatorin ydinparametrien arvot vain luettaviksi. Peli ohjaa näitä arvoja avatarin animointia varten, joten ne saattavat poiketa pelaajan käsittelemättömistä syötteistä. Sivulla [Animator-parametrit](/avatars/animator-parameters/) kuvataan kunkin arvon muodostuminen.

| Nimi | Kuvaus |
| --- | --- |
| `Core.MovementX : float` | Sivuttaisliikkeen arvo välillä `-1.0` ja `1.0`. |
| `Core.MovementY : float` | Etenemisliikkeen arvo välillä `-1.0` ja `1.0`. |
| `Core.GestureLeft : float` | Vasemman käden ele välillä `-1.0` ja `6.0`. Väli `0.0` ... `1.0` ilmaisee nyrkin analogisen painon. Katso [eleiden arvot](#gesture-values). |
| `Core.GestureLeftIdx : float` | Vasemman käden ele pyöristettynä lähimpään kokonaislukuun. |
| `Core.GestureRight : float` | Oikean käden ele samalla arvoalueella. |
| `Core.GestureRightIdx : float` | Oikean käden ele pyöristettynä lähimpään kokonaislukuun. |
| `Core.Crouching : bool` | Pelaaja on kyykyssä. |
| `Core.Prone : bool` | Pelaaja makaa vatsallaan. |
| `Core.Flying : bool` | Pelaaja lentää tai käyttää painottoman tilan ohjausta. |
| `Core.Sitting : bool` | Pelaaja istuu. |
| `Core.Swimming : bool` | Pelaaja ui. |
| `Core.Grounded : bool` | Pelaaja on maassa (arvo on tosi myös uidessa, istuessa tai tauolla). |
| `Core.AFK : bool` | Pelaaja on poissa (VR-lasit on riisuttu AFK-tunnistuksen ollessa käytössä tai AFK-tila on kytketty päälle). |
| `Core.Toggle : int` | Valitun vaihtovalinnan tila välillä `0` ja `7`. |
| `Core.Emote : int` | Toistettava eleanimaatio välillä `0` (ei animaatiota) ja `8`. Paikallisella pelaajalla arvo palautuu arvoon `0` 0,1 sekunnin kuluessa sen asettamisesta. |
| `Core.CancelEmote : bool` | Tosi, kun eleanimaatio pitää keskeyttää, esimerkiksi pelaajan liikkuessa. |
| `Core.VisemeIdx : int` | Nykyisen viseemin indeksi välillä `0` ja `14`. Katso [viseemien arvot](#viseme-values). |
| `Core.VisemeLoudness : float` | Viseemin äänenvoimakkuus välillä `0.0` ja `1.0`. |
| `Core.DistanceTo : float` | Etäisyys paikalliseen pelaajaan metreinä. Paikallisen pelaajan arvo on aina `0.0`. |

`Core.GestureLeftIdx` ja `Core.GestureRightIdx` seuraavat eleen pyöristettyä arvoa silloinkin, kun avatarin Animator-ohjaimessa ei ole samannimistä parametria. Muilla pelaajilla `Core.CancelEmote` on normaalisti `true` vain silloin, kun eleanimaatio on käynnissä ja pelaaja liikkuu, ja muuten `false`. Kun avatar tulee jälleen näkyviin tai taistelun kuolinanimaation yhteydessä, peli voi kuitenkin pakottaa arvoksi `true` seuraavaan tavanomaiseen päivitykseen asti. Ennen versiota 2026.4.0 kumpikin `Idx`-arvo päivittyi vain, jos ohjaimessa oli vastaava parametri.

#### Eleiden arvot [#gesture-values]

Arvot vastaavat CCK:n luettelotyyppiä `ABI.CCK.Scripts.CVRCommon.GestureIndex` kokoonpanossa `Assembly-CSharp.dll`.

| Arvo | Ele |
| --- | --- |
| `-1` | Avoin käsi |
| `0` | Neutraali |
| `0` ... `1` | Nyrkki (analoginen paino, `1` tarkoittaa täysin suljettua nyrkkiä) |
| `2` | Peukku ylös |
| `3` | Sormipyssy |
| `4` | Osoitus etusormella |
| `5` | V-merkki (rauhanmerkki) |
| `6` | Rock-ele |

Eri syötelaitteiden vaikutus arvoihin kuvataan sivulla [Käsieleet](/avatars/hand-gestures/).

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

Kun toinen pelaaja näkyy paikallisessa peliasiakkaassa Lookalikena tai varahahmona, nämä neljä metodia lukevat korvaavan hahmon katselu- ja äänipisteet ja seuraavat siten sen päätä.

### Painovoima [#gravity]

| Nimi | Kuvaus |
| --- | --- |
| `GetGravity() : Vector3` | Pelaajaan tällä hetkellä vaikuttava painovoimavektori. |
| `GetGravityDirection() : Vector3` | Pelaajaan vaikuttavan painovoiman suunta. |

### Profiilikuva [#profile-picture]

Kuva on ensin ladattava verkosta, joten `RequestProfileImage` ei palauta mitään. Se kutsuu sille annettua funktiota, kun pyyntö valmistuu. [Pelaajan profiilikuva ja avatarin kuva](../examples/player-profile-picture) näyttää koko menettelyn.

| Nimi | Kuvaus |
| --- | --- |
| `RequestProfileImage(function callback, bool castToTexture = false) : void` | Pyytää pelaajan profiilikuvan. Anna toiseksi argumentiksi `true`, jotta kuva saadaan `Texture`-tyyppisenä `Texture2D`-tyypin sijaan (tarpeen metodille `Material.SetTexture`). |
| `callback(texture, userId)` | Funktiota kutsutaan tekstuurilla (tai arvolla `nil`, jos lataus epäonnistui) ja pelaajan käyttäjätunnisteella. |

### Nimikyltti [#nameplate]

| Nimi | Kuvaus |
| --- | --- |
| `GetNameplatePosition() : Vector3` | Nimikyltin sijainti pelaajan yläpuolella maailmakoordinaatistossa. |

## Paikallinen pelaaja [#local-player]

Seuraavat jäsenet palauttavat arvoja vain paikallisesta pelaajasta. Toisella pelaajalla lukumetodit palauttavat arvon `nil` ja muut metodit eivät tee mitään.

### Metodien käyttöoikeudet [#who-can-call-what]

[Kontekstisääntöjen](./context-and-permissions) lisäksi peli tekee kaksi tarkistusta.

Vain omistajalle tarkoitetut metodit (`Respawn`, `SetFlight`, `SetImmobilized`, `SwitchAvatar`, `SetBodyControl*`) toimivat vain, kun paikallinen pelaaja omistaa skriptin sisällön. Tämä tarkoittaa kaikkia maailmaskriptejä, avatarin skriptiä avatarin käyttäjän peliasiakkaassa (`IsWornByMe`) ja propin skriptiä sen maailmaan tuoneen pelaajan peliasiakkaassa (`IsSpawnedByMe`). Muissa tapauksissa kutsu aiheuttaa virheen `Access to method Respawn denied in a OTHER owner context.` ja pysäyttää skriptin.

Liikkumismetodeja (`SetPosition`, `SetRotation`, `SetControllerVelocity`, `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint`, `TeleportPlayerTo`) voi kutsua mistä tahansa skriptistä, mutta peli toteuttaa liikkeen vain, jos pelaajan *move without user input* -asetus sallii liikkumisen kyseisestä sisällöstä. Maailmaskriptit ja maailman tuomat propit ovat aina sallittuja. Avatarien ja propien skripteissä asetus ratkaisee asian. Oletusarvoisesti sallittuja ovat paikallisen pelaajan tai hänen kaverinsa käyttämät avatarit ja maailmaan tuomat propit. Lisäksi `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint` ja useimmat metodin `TeleportPlayerTo` ylikuormitukset toimivat avatareissa ja propeissa vain, kun maailma sallii lentämisen. Jos avatarin skriptin liikkumiskutsulla ei näytä olevan vaikutusta, tarkista ensin nämä kaksi asetusta.

### Ominaisuudet [#properties-1]

| Nimi | Kuvaus |
| --- | --- |
| `IsAuthenticated : bool` | Onko pelaaja tunnistautunut. |
| `IsUsingVR : bool` | Onko pelaaja VR-tilassa. |
| `ImmersionDepth : float` | Pelaajan syvyys vedessä välillä `0` (veden ulkopuolella) ja `1` (kokonaan veden alla). |
| `IsImmobilized : bool` | Onko pelaajan liikkuminen estetty. |
| `IsFlying : bool` | Lentääkö pelaaja. |
| `IsFlyingWithNoClip : bool` | Lentääkö pelaaja törmäykset ohittaen (no-clip). |
| `IsFlightAllowed : bool` | Salliiko nykyinen maailma lentämisen. |

### Metodit [#methods]

| Nimi | Kuvaus |
| --- | --- |
| `GetHeadingOffset() : float` | Pelialueen etusuunnan ja pelaajan nykyisen etusuunnan välinen kulma. |
| `GetPlaySpaceScale() : float` | Avatarin korkeuden suhde pelaajan todelliseen pituuteen. |
| `GetPlaySpaceOffset() : Vector3` | Siirtymä pelialueen keskipisteestä pelaajan sijaintiin paikallisessa koordinaatistossa. |
| `GetControllerVelocity() : Vector3` | Pelaajan liikeohjaimen nykyinen nopeusvektori. |

### Liikkuminen [#movement]

| Nimi | Kuvaus |
| --- | --- |
| `Respawn() : void` | Palauttaa pelaajan aloituspisteeseen. Vain omistajalle. |
| `SetFlight(bool flightEnable, bool noClipEnabled) : void` | Kytkee lentämisen ja törmäysten ohituksen päälle tai pois. Vain omistajalle. |
| `SetImmobilized(bool isImmobilized) : void` | Estää pelaajan liikkumisen tai poistaa esteen. Vain omistajalle. |
| `AddForce(Vector3 force, ForceMode forceMode = Force) : void` | Kohdistaa pelaajaan voiman. |
| `LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity = false, bool overrideLateralVelocity = false) : void` | Sinkauttaa pelaajan annetulla lähtönopeudella. |
| `ResetAllForces() : void` | Nollaa kaikki pelaajaan vaikuttavat voimat. |
| `PauseGroundConstraint() : void` | Vapauttaa maassa pitävän rajoitteen 0,1 sekunniksi, jotta pelaaja voi irrota maasta. |
| `SetControllerVelocity(Vector3 velocity) : void` | Asettaa pelaajan liikeohjaimen nopeusvektorin. |
| `SetPosition(Vector3 worldPosition) : void` | Siirtää pelaajan ilman interpolointia, maakosketuksen päivitystä tai nopeuden säilyttämistä. Näiden tarkempaan säätöön käytä [teleporttausta](#teleportation). |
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
| `SwitchAvatar(string avatarId) : bool` | Lataa avatarin paikalliselle pelaajalle. Palauttaa arvon `false`, kun avatarin vaihtojen yhteinen kolmen sekunnin käyttöväli on vielä kesken. Vain omistajalle. |

### IK-ohjaus [#ik-control]

#### Ominaisuudet [#properties-2]

| Nimi | Kuvaus |
| --- | --- |
| `IKLeftWristToPalmAxis : Vector3` | Vasemman käden luun paikallinen akseli, joka osoittaa ranteesta kämmentä kohti. |
| `IKLeftPalmToThumbAxis : Vector3` | Vasemman käden luun paikallinen akseli, joka osoittaa kämmenestä peukaloa kohti. |
| `IKRightWristToPalmAxis : Vector3` | Vastaava akseli oikeassa kädessä. |
| `IKRightPalmToThumbAxis : Vector3` | Vastaava akseli oikeassa kädessä. |

#### Metodit [#methods-1]

Kaikki painot ovat välillä `0.0` ja `1.0`. Nämä metodit ovat vain omistajalle.

| Nimi | Kuvaus |
| --- | --- |
| `SetBodyControlHeadWeight(float value) : void` | Pään kehonohjauspaino. |
| `SetBodyControlPelvisWeight(float value) : void` | Lantion kehonohjauspaino. |
| `SetBodyControlLeftArmWeight(float value) : void` | Vasemman käsivarren kehonohjauspaino. |
| `SetBodyControlRightArmWeight(float value) : void` | Oikean käsivarren kehonohjauspaino. |
| `SetBodyControlLeftLegWeight(float value) : void` | Vasemman jalan kehonohjauspaino. |
| `SetBodyControlRightLegWeight(float value) : void` | Oikean jalan kehonohjauspaino. |
| `SetBodyControlLocomotionWeight(float value) : void` | Liikkumisen kehonohjauspaino. |
