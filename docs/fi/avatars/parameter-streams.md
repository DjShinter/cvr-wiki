---
title: "Parametrivirrat"
description: "CVRParameterStreamEntry.Type-luettelon tietolähteet, joista CVRParameterStream voi ajon aikana välittää arvoja Animator-parametriin, muuttujapuskuriin, propin mukautettuun liukulukukenttään tai avatarin Animator-komponenttiin."
tags: [avatars, animator, parameter-stream, runtime]
source: "ABI.CCK.Components.CVRParameterStreamEntry (Assembly-CSharp.dll)"
sourceHash: "964b4ade2b96"
---

`CVRParameterStream` välittää sisällölle pelin tietoja, kuten kellonajan, VR-lasien tilan, verkkoviiveen, nopeuden ja terveyden. Kukin parametrivirran merkintä lukee arvon yhdestä alla kuvatuista lähteistä ja kirjoittaa tuloksen joko Animator-parametriin, `CVRVariableBuffer`-puskuriin, propin mukautettuun liukulukukenttään tai avatarin Animator-parametriin. Taulukot kattavat `CVRParameterStreamEntry.Type`-luettelotyypin kaikki arvot numeerisine tunnisteineen. Numeroinnissa on aukkoja, koska Unity serialisoi tunnisteet.

## Parametrivirran merkinnän toiminta [#how-a-stream-entry-works]

Alla olevat kentät määrittävät, mistä merkintä lukee arvon, miten se käsittelee arvon ja mihin tulos kirjoitetaan.

| Kenttä | Käyttötarkoitus |
|--------|-----------------|
| `type` | Tietolähde, josta merkintä lukee arvon. Vaihtoehdot on lueteltu alempana. |
| `targetType` | `Animator`, `VariableBuffer`, `AvatarAnimator` tai `CustomFloat`. |
| `applicationType` | Esimerkiksi `Override`, `AddToCurrent`, `MultiplyWithStatic`, `Clamp`, `Remap` tai `CompareEquals`. |
| `staticValue` (enintään kenttään `staticValue4` asti) | Lähtöarvot esimerkiksi yhteen- tai kertolaskua, vertailua, rajausta tai arvovälin muunnosta varten. |
| `parameterName`, `target` | Tuloksen kirjoituskohde. |

Peli kutsuu metodia `CVRParameterStreamEntry.CheckUpdate(stream, slowUpdate)` jokaisessa Unityn päivityksessä tai, jos kohteena on `VariableBuffer`, jokaisessa hitaassa päivityksessä. Metodi lukee lähteestä arvon paikalliseen muuttujaan `value` (siemenluvun tapauksessa muuttujaan `intValue`), käsittelee sen valitulla tavalla ja kirjoittaa tuloksen kohteeseen.

Kohdetyypillä `AvatarAnimator` peli kirjoittaa arvon vain paikallisen pelaajan oman avatarin parametrivirrasta. Peli käyttää tällöin metodia `PlayerSetup.ChangeAnimatorParam`, joten ydinparametrit ohitetaan ja synkronoitujen parametrien arvot välittyvät muille pelaajille (katso [parametrien asettaminen](/avatars/parameter-setters/)). Kohdetyypillä `Animator` arvo kirjoitetaan suoraan Unityn `Animator`-komponenttiin, kun taas `CustomFloat` kirjoittaa arvon propin `syncValues`-kenttään.

## Tietolähteet [#source-catalogue]

### Aika [#time]

| Tunniste | Lähde | Kuvaus |
|----------|-------|--------|
| `0` | `TimeSeconds` | Paikallinen kellonaika sekunteina vuorokauden alusta. |
| `10` | `TimeSecondsUtc` | UTC-kellonaika sekunteina vuorokauden alusta. |
| `11` | `DateTimeSecondsUtc` | UTC-sekunnit alkaen 1.1.1970 (Unix-aika). |

### VR-lasit, peli-ikkunan aktiivisuus ja zoomaus [#headset-focus-zoom]

| Tunniste | Lähde | Kuvaus |
|----------|-------|--------|
| `20` | `DeviceMode` | VR-tilassa `1`, työpöytätilassa `0`. |
| `30` | `HeadsetOnHead` | `1`, kun lähestymisanturi havaitsee, että VR-lasit ovat päässä. |
| `31` | `GameFocused` | `1`, kun kohdistus on peli-ikkunassa. |
| `40` | `ZoomFactor` | Tähtäimen tai zoomauksen käytössä oleva suurennuskerroin. |
| `50` | `ZoomFactorCurve` | Käyrän avulla muunnettu `ZoomFactor`-arvo. |
| `130` | `TimeSinceHeadsetRemoved` | `Time.time - HeadsetLastOnHead` sekunteina. |
| `131` | `TimeSinceGameUnfocused` | `Time.time - LastFocusChangeTime` sekunteina. |
| `132` | `TimeSinceAFK` | `Time.time - TimeAFKStarted`, kun pelaaja on merkitty poissa olevaksi, muuten `0`. |

### Silmät ja viseemit [#vision-eye--viseme]

| Tunniste | Lähde | Kuvaus |
|----------|-------|--------|
| `60` / `70` | `EyeMovementLeftX` / `EyeMovementLeftY` | Vasemman silmän `EyeAngleInOut` / `EyeAngleDownUp`. |
| `80` / `90` | `EyeMovementRightX` / `EyeMovementRightY` | Edellisen rivin arvot oikeasta silmästä. |
| `100` / `110` | `EyeBlinkingLeft` / `EyeBlinkingRight` | `blinkProgressLeft` / `blinkProgressRight`. |
| `120` | `VisemeLevel` | `LipSyncManager._visemeLoudness`. |

### Avatarin mitat ja asento [#avatar-metrics]

| Tunniste | Lähde | Kuvaus |
|----------|-------|--------|
| `400` | `AvatarHeight` | Automaattisen kalibroinnin määrittämä avatarin pituus. |
| `401` | `AvatarUpright` | Avatarin yläsuuntavektorin ja maailman yläsuuntavektorin pistetulo. |
| `140` | `TimeSinceLocalAvatarLoaded` | `Time.time - timeAvatarLoaded`. |

### Paikallisen pelaajan tila [#local-player-state]

| Tunniste | Lähde | Kuvaus |
|----------|-------|--------|
| `150` | `LocalWorldDownloadPercentage` | Maailman latauksen eteneminen suhteessa koko lataukseen (`0..1`). |
| `160` | `LocalFPS` | `1f / Time.deltaTime`. |
| `170` | `LocalPing` | `NetworkManager.GameNetworkPing`. |
| `180` | `LocalPlayerCount` | `NetworkPlayers.Count + 1` (mukaan lukien paikallinen pelaaja). |
| `190` / `200` | `LocalTimeSinceFirstWorldJoin` / `LocalTimeSinceWorldJoin` | Kulunut aika sekunteina siitä, kun pelaaja liittyi istunnon ensimmäiseen tai nykyiseen maailmaan. |
| `210` | `LocalPlayerMuted` | Tieto mikrofonin mykistyksestä, jossa huomioidaan myös mahdollinen tekstistä puheeksi -toisto. |
| `220` | `LocalPlayerHudEnabled` | HUD-näytön asetuksen `GeneralShowHud` arvo. |
| `230` | `LocalPlayerNameplatesEnabled` | `ShouldDisplayRemoteNameplate()`. |
| `240` | `LocalPlayerHeight` | `playerHeight`. |
| `250` / `251` | `LocalPlayerLeftControllerType` / `LocalPlayerRightControllerType` | Luettelotyypin `eXRControllerType` arvo. |
| `260` | `LocalPlayerFullBodyEnabled` | `BodySystem.FullBodyActive`. |

### Liipaisin, tarttumispainike ja kädessä pidettävä objekti [#trigger-grip-grabbed-object]

| Tunniste | Lähde | Kuvaus |
|----------|-------|--------|
| `270` / `280` | `TriggerLeftValue` / `TriggerRightValue` | `interactLeftValue` / `interactRightValue`. Vasemman ohjaimen arvo on käytettävissä vain VR-tilassa. |
| `290` / `300` | `GripLeftValue` / `GripRightValue` | `gripLeftValue` / `gripRightValue`. Vasemman ohjaimen arvo on käytettävissä vain VR-tilassa. |
| `310` / `320` | `GrippedObjectLeft` / `GrippedObjectRight` | `1`, jos pelaaja pitää kiinni objektista kyseisellä kädellä. |

### Transform [#transform]

Arvot luetaan sen GameObjectin Transform-komponentista, johon `target` viittaa.

| Tunniste | Lähde | Kuvaus |
|----------|-------|--------|
| `500` / `501` / `502` | `TransformGlobalPositionX/Y/Z` | Sijainti maailmakoordinaatistossa. |
| `510` / `511` / `512` | `TransformGlobalRotationX/Y/Z` | Euler-kulmat maailmakoordinaatistossa. |
| `520` / `521` / `522` | `TransformLocalPositionX/Y/Z` | Sijainti paikallisessa koordinaatistossa. |
| `530` / `531` / `532` | `TransformLocalRotationX/Y/Z` | Euler-kulmat paikallisessa koordinaatistossa. |

### Nestealue [#fluid-volume]

Jos viittaus on tyyppiä `Avatar`, tiedot luetaan `BetterBetterCharacterController`-komponentista. Tyypillä `Spawnable` lähteenä on viittaukseen sidottu `FluidInfluencer`-komponentti.

| Tunniste | Lähde | Kuvaus |
|----------|-------|--------|
| `600` | `FluidVolumeSubmerged` | `1`, kun avatar on hartioita myöten nesteessä tai viitattu FluidInfluencer on nesteessä. |
| `601` | `FluidVolumeDepth` | `GetImmersionDepth()` / `GetDepth()`. |
| `602` | `FluidVolumeTimeSinceEntered` | Nestealueelle saapumisesta kulunut aika sekunteina. |
| `603` | `FluidVolumeTimeSinceExit` | Nestealueelta poistumisesta kulunut aika sekunteina. |

### Ohjaussyötteet [#input]

| Tunniste | Lähde | Kuvaus |
|----------|-------|--------|
| `1000` / `1001` / `1002` / `1003` / `1004` | `InputCarSteering` / `Accelerate` / `Brake` / `Handbrake` / `Boost` | Ajoneuvon ohjaussyötteet. |
| `1100` / `1101` | `InputMovementX` / `InputMovementY` | Liikesyötteen käsittelemättömät arvot `movementVector.x` / `.z`. |
| `1110` / `1111` | `InputLookX` / `InputLookY` | Katselusuuntaa ohjaavien akselien käsittelemättömät arvot. |
| `1120` | `InputJump` | `1` niin kauan kuin hyppypainiketta pidetään painettuna. |

### Instanssi [#instance]

| Tunniste | Lähde | Kuvaus |
|----------|-------|--------|
| `1400` | `CurrentInstanceType` | Luettelotyypin `InstancePrivacyType` arvo. |
| `1401` | `IsPrivateInstance` | `1`, jos instanssi on yksityinen. |
| `1402` | `IsPublicInstance` | `1`, jos instanssi ei ole yksityinen. |
| `1403` | `IsGroupInstance` | `1` ryhmäinstanssissa. |

### Rigidbody [#rigidbody]

Arvot luetaan `stream.rigidBody`-kenttään sidotusta Rigidbody-komponentista.

| Tunniste | Lähde | Kuvaus |
|----------|-------|--------|
| `1600` | `RigidBodySpeed` | `velocity.magnitude`. |
| `1601` / `1602` / `1603` | `RigidBodyVelocityX/Y/Z` | Nopeusvektorin komponentit maailmakoordinaatistossa. |
| `1604` / `1605` / `1606` | `RigidBodyLocalVelocityX/Y/Z` | Nopeus paikallisessa koordinaatistossa (`InverseTransformDirection`). |
| `1610` | `RigidBodyAcceleration` | `deltaVelocity.magnitude`. |
| `1611` / `1612` / `1613` | `RigidBodyAccelerationX/Y/Z` | Kiihtyvyysvektorin komponentit maailmakoordinaatistossa. |
| `1614` / `1615` / `1616` | `RigidBodyLocalAccelerationX/Y/Z` | Kiihtyvyys paikallisessa koordinaatistossa. |

### Pyöränohjaimet [#wheel-controllers]

| Tunniste | Lähde | Kuvaus |
|----------|-------|--------|
| `1700` | `WheelHubControllerForwardSpeed` | `GetForwardSpeed()`. |
| `1701` | `WheelHubControllerSpeedFactor` | `GetSpeedFactor()`. |
| `1710` | `WheelHubControllerGrounded` | `1`, kun yksikin pyörä koskettaa maata. |
| `1720` | `WheelControllerGrounded` | Tieto kyseisen pyörän maakosketuksesta. |
| `1721` | `WheelControllerRPM` | Kyseisen pyörän pyörimisnopeus kierroksina minuutissa. |

### Terveys, panssari ja suojakilpi [#combat]

| Tunniste | Lähde | Kuvaus |
|----------|-------|--------|
| `1800` | `CurrentHealth` | Avatarilla `CombatSystem.currentHealth`, propilla `objectHealth.currentHealth`. |
| `1801` | `CurrentArmor` | Panssarin määrä luetaan samoista komponenteista kuin terveys. |
| `1802` | `CurrentShield` | Suojakilven määrä luetaan samoista komponenteista kuin terveys. |

### NavMesh Agent [#navmesh-agent]

| Tunniste | Lähde | Kuvaus |
|----------|-------|--------|
| `1900` | `NavMeshAgentSpeed` | `velocity.magnitude`. |
| `1901` | `NavMeshAgentRemainingDistance` | `remainingDistance`. |
| `1902` | `NavMeshAgentHasPath` | `1`, jos `hasPath` on tosi. |
| `1903` | `NavMeshAgentOnOffMeshLink` | `1`, kun agentti on Off-Mesh Linkillä. |
| `1904` | `NavMeshAgentOffMeshLinkType` | Aktiivisen linkin tyyppi, jos linkki on kelvollinen. |

### Muut lähteet [#misc]

| Tunniste | Lähde | Kuvaus |
|----------|-------|--------|
| `2000` | `LegIsOnGround` | `CVRLeg.IsFootOnGround()` kertoo, onko kyseinen jalka maassa. |
| `3000` | `IsAnyMenuOpen` | `ViewManager.IsAnyMenuOpen`. |
| `3001` | `IsMainMenuOpen` | `ViewManager.IsViewShown`. |
| `3002` | `IsQuickMenuOpen` | `CVR_MenuManager.IsViewShown`. |
| `10000` | `ChatBoxIsTyping` | `LocalPlayerBubble.IsTypingIndicatorActive`. |

### Pysyvät siemenluvut ja omistajuus [#stable-seeds--ownership]

| Tunniste | Lähde | Kuvaus |
|----------|-------|--------|
| `90000` | `SeedOwner` | Omistajan käyttäjätunnisteen CRC32. Tunniste on toisen pelaajan avatarilla `PlayerDescriptor.ownerId`, paikallisen pelaajan avatarilla paikallinen `ownerId` ja propilla sen `ownerId`. Arvo tallennetaan muuttujaan `intValue`, jotta `Mod` käsittelee siemenluvun kokonaislukuna. |
| `90001` | `SeedInstance` | Propin `instanceId`-tunnisteen CRC32. Käytettävissä vain propeissa. |
| `90010` | `IsOwner` | `1`, jos paikallinen pelaaja omistaa kyseisen avatarin tai propin. |

### Omistajan pelaajavärit [#owner-player-colors]

Nämä yhdeksän lähdettä lukevat omistajan pelaajavärien kanava-arvot väliltä `0` ja `1`. Avatarin omistaja tunnistetaan kentästä `PlayerDescriptor.ownerId` tai sen puuttuessa paikallisesta `ownerId`-kentästä. Propin omistaja tunnistetaan propin `ownerId`-kentästä. Kun viittaus on tyyppiä `World`, arvoiksi jää `0`. Jos omistaja ei ole instanssissa, lähteet palauttavat ChilloutVR:n oletusvärit.

| Tunniste | Lähde | Kuvaus |
|----|--------|-------------|
| `90100` ... `90102` | `OwnerPrimaryColorR`, `G`, `B` | Ensisijaisen värin kanavat. |
| `90103` ... `90105` | `OwnerSecondaryColorR`, `G`, `B` | Toissijaisen värin kanavat. |
| `90106` ... `90108` | `OwnerEmissionColorR`, `G`, `B` | Emissiovärin kanavat. Jos omistaja on valinnut emissioväriksi ensisijaisen värinsä, käytetään sitä. Muulloin käytetään toissijaista väriä. |

## Käsittelytavat [#application-modes]

| Tunniste | Tapa | Vaikutus |
|----------|------|----------|
| `0` | `Override` | `output = value` |
| `10` | `AddToCurrent` | `output = currentTargetValue + value` |
| `21` | `AddToStatic` | `output = staticValue + value` |
| `30` | `SubtractFromCurrent` | `output = currentTargetValue - value` |
| `41` | `SubtractFromStatic` | `output = staticValue - value` |
| `50` | `SubtractWithCurrent` | `output = value - currentTargetValue` |
| `61` | `SubtractWithStatic` | `output = value - staticValue` |
| `70` | `MultiplyWithCurrent` | `output = value * currentTargetValue` |
| `81` | `MultiplyWithStatic` | `output = value * staticValue` |
| `91` / `101` / `111` / `121` / `131` | `CompareLessThen` / `CompareLessThenEquals` / `CompareEquals` / `CompareMoreThenEquals` / `CompareMoreThen` | `output = (value <op> staticValue) ? 1 : 0` |
| `141` | `Mod` | `output = value % max(abs(staticValue), 0.0001)` (siemenluvuille laskenta kokonaisluvuilla) |
| `151` | `Pow` | `output = pow(value, staticValue)` |
| `200` | `Clamp` | `output = clamp(value, staticValue, staticValue2)` |
| `201` | `Remap` | `output = remap(value, 0, 1, staticValue, staticValue2)` |
| `202` | `ClampRemap` | Rajaa ensin arvon ja muuntaa sen sitten toiselle arvovälille. Laskentaan käytetään kaikkia neljää `staticValue*`-operandia. |
