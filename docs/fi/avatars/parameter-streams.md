---
title: "Parametrivirrat"
description: "Kaikki CVRParameterStreamEntry.Type-arvot eli tietolähteet, joista CVRParameterStream voi välittää tietoa ajon aikana Animator-parametriin, muuttujapuskuriin, mukautettuun liukulukuun tai avatarin Animatoriin."
tags: [avatars, animator, parameter-stream, runtime]
source: "ABI.CCK.Components.CVRParameterStreamEntry (Assembly-CSharp.dll)"
sourceHash: "52b56a6678ba"
---

`CVRParameterStream` välittää sisältöösi pelin tietoja, kuten kellonajan, VR-lasien tilan, verkkoviiveen, nopeuden tai terveyden. Jokainen merkintä lukee arvon yhdestä alla olevista lähteistä ja kirjoittaa tuloksen Animator-parametriin, `CVRVariableBuffer`-puskuriin, maailmaan tuotavan esineen mukautettuun liukulukukenttään tai avatarin Animator-parametriin. Taulukoissa on koko `CVRParameterStreamEntry.Type`-luettelotyyppi numeerisine tunnisteineen. Unity serialisoi tunnisteet, joten numerointi ei ole yhtenäinen.

## Parametrivirran merkinnän toiminta

Jokaisessa merkinnässä on seuraavat kentät.

| Kenttä | Käyttötarkoitus |
|--------|-----------------|
| `type` | Luettava tietolähde. Katso alla olevat taulukot. |
| `targetType` | `Animator`, `VariableBuffer`, `AvatarAnimator` tai `CustomFloat`. |
| `applicationType` | Esimerkiksi `Override`, `AddToCurrent`, `MultiplyWithStatic`, `Clamp`, `Remap` tai `CompareEquals`. |
| `staticValue` (enintään kenttään `staticValue4` asti) | Yhteen- ja kertolaskun, vertailun, rajaamisen tai arvovälin muunnoksen operandit. |
| `parameterName`, `target` | Kohde, johon tulos kirjoitetaan. |

`CVRParameterStreamEntry.CheckUpdate(stream, slowUpdate)` suoritetaan jokaisessa Unityn päivityksessä tai hitaamman päivityksen tahdissa, jos kohde on `VariableBuffer`. Metodi lukee lähteen arvon paikalliseen muuttujaan `value` (siemenluvuilla muuttujaan `intValue`), soveltaa valittua käsittelytapaa ja kirjoittaa tuloksen kohteeseen.

Kirjoitustapa riippuu kohteesta. `AvatarAnimator` kirjoittaa arvon vain, jos parametrivirta kuuluu paikallisen pelaajan omalle avatarille. Se käyttää metodia `PlayerSetup.ChangeAnimatorParam`, joten ydinparametrit ohitetaan ja synkronoidut parametrit välittyvät muille pelaajille (katso [Parametrien asettaminen](/avatars/parameter-setters/)). `Animator` kirjoittaa suoraan Unityn `Animator`-komponenttiin, ja `CustomFloat` kirjoittaa arvon maailmaan tuotavan esineen `syncValues`-kenttään.

## Tietolähteet

### Aika

| Tunniste | Lähde | Kuvaus |
|----------|-------|--------|
| `0` | `TimeSeconds` | Paikallinen kellonaika sekunteina vuorokauden alusta. |
| `10` | `TimeSecondsUtc` | UTC-kellonaika sekunteina vuorokauden alusta. |
| `11` | `DateTimeSecondsUtc` | Sekunnit 1970-01-01 alkaen UTC-ajassa (Unix-aika). |

### VR-lasit, ikkunan aktiivisuus ja zoomaus

| Tunniste | Lähde | Kuvaus |
|----------|-------|--------|
| `20` | `DeviceMode` | VR-tilassa `1`, työpöytätilassa `0`. |
| `30` | `HeadsetOnHead` | `1`, kun lähestymisanturi havaitsee VR-lasien olevan päässä. |
| `31` | `GameFocused` | `1`, kun peli-ikkuna on aktiivinen. |
| `40` | `ZoomFactor` | Tähtäimen tai zoomauksen nykyinen suurennuskerroin. |
| `50` | `ZoomFactorCurve` | `ZoomFactor` käyrällä muunnettuna. |
| `130` | `TimeSinceHeadsetRemoved` | `Time.time - HeadsetLastOnHead` sekunteina. |
| `131` | `TimeSinceGameUnfocused` | `Time.time - LastFocusChangeTime` sekunteina. |
| `132` | `TimeSinceAFK` | `Time.time - TimeAFKStarted` pelaajan ollessa poissa, muutoin `0`. |

### Silmät ja viseemit

| Tunniste | Lähde | Kuvaus |
|----------|-------|--------|
| `60` / `70` | `EyeMovementLeftX` / `EyeMovementLeftY` | Vasemman silmän `EyeAngleInOut` / `EyeAngleDownUp`. |
| `80` / `90` | `EyeMovementRightX` / `EyeMovementRightY` | Samat arvot oikealle silmälle. |
| `100` / `110` | `EyeBlinkingLeft` / `EyeBlinkingRight` | `blinkProgressLeft` / `blinkProgressRight`. |
| `120` | `VisemeLevel` | `LipSyncManager._visemeLoudness`. |

### Avatarin mitat ja asento

| Tunniste | Lähde | Kuvaus |
|----------|-------|--------|
| `400` | `AvatarHeight` | Avatarin automaattisesti kalibroitu pituus. |
| `401` | `AvatarUpright` | Avatarin ja maailman yläsuuntavektorien pistetulo. |
| `140` | `TimeSinceLocalAvatarLoaded` | `Time.time - timeAvatarLoaded`. |

### Paikallisen pelaajan tila

| Tunniste | Lähde | Kuvaus |
|----------|-------|--------|
| `150` | `LocalWorldDownloadPercentage` | Latauksen edistyminen osuutena kokonaismäärästä (`0..1`). |
| `160` | `LocalFPS` | `1f / Time.deltaTime`. |
| `170` | `LocalPing` | `NetworkManager.GameNetworkPing`. |
| `180` | `LocalPlayerCount` | `NetworkPlayers.Count + 1` (oma pelaaja mukaan lukien). |
| `190` / `200` | `LocalTimeSinceFirstWorldJoin` / `LocalTimeSinceWorldJoin` | Sekunnit istunnon ensimmäiseen maailmaan tai nykyiseen maailmaan liittymisestä. |
| `210` | `LocalPlayerMuted` | Mikrofonin mykistystila. Huomioi, onko tekstistä puheeksi -toisto käynnissä. |
| `220` | `LocalPlayerHudEnabled` | Asetus `GeneralShowHud`. |
| `230` | `LocalPlayerNameplatesEnabled` | `ShouldDisplayRemoteNameplate()`. |
| `240` | `LocalPlayerHeight` | `playerHeight`. |
| `250` / `251` | `LocalPlayerLeftControllerType` / `LocalPlayerRightControllerType` | Luettelotyypin `eXRControllerType` arvo. |
| `260` | `LocalPlayerFullBodyEnabled` | `BodySystem.FullBodyActive`. |

### Liipaisin, tartuntapainike ja kädessä oleva objekti

| Tunniste | Lähde | Kuvaus |
|----------|-------|--------|
| `270` / `280` | `TriggerLeftValue` / `TriggerRightValue` | `interactLeftValue` / `interactRightValue` (vasemman ohjaimen arvo vain VR-tilassa). |
| `290` / `300` | `GripLeftValue` / `GripRightValue` | `gripLeftValue` / `gripRightValue` (vasemman ohjaimen arvo vain VR-tilassa). |
| `310` / `320` | `GrippedObjectLeft` / `GrippedObjectRight` | `1`, jos pelaaja pitää objektia kädessään. |

### Transform

Nämä lähteet lukevat kentässä `target` määritetyn GameObjectin Transform-komponenttia.

| Tunniste | Lähde | Kuvaus |
|----------|-------|--------|
| `500` / `501` / `502` | `TransformGlobalPositionX/Y/Z` | Sijainti maailman koordinaatistossa. |
| `510` / `511` / `512` | `TransformGlobalRotationX/Y/Z` | Euler-kulmat maailman koordinaatistossa. |
| `520` / `521` / `522` | `TransformLocalPositionX/Y/Z` | Sijainti paikallisessa koordinaatistossa. |
| `530` / `531` / `532` | `TransformLocalRotationX/Y/Z` | Euler-kulmat paikallisessa koordinaatistossa. |

### Nestealue

Jos viittaus on tyyppiä `Avatar`, lähteet lukevat tietonsa `BetterBetterCharacterController`-komponentista. Jos viittaus on tyyppiä `Spawnable`, ne lukevat tietonsa sidotusta `FluidInfluencer`-komponentista.

| Tunniste | Lähde | Kuvaus |
|----------|-------|--------|
| `600` | `FluidVolumeSubmerged` | `1`, jos avatar on hartioita myöten nesteessä tai jos esineen FluidInfluencer on nesteessä. |
| `601` | `FluidVolumeDepth` | `GetImmersionDepth()` / `GetDepth()`. |
| `602` | `FluidVolumeTimeSinceEntered` | Nestealueelle saapumisesta kulunut aika sekunteina. |
| `603` | `FluidVolumeTimeSinceExit` | Nestealueelta poistumisesta kulunut aika sekunteina. |

### Ohjaussyötteet

| Tunniste | Lähde | Kuvaus |
|----------|-------|--------|
| `1000` / `1001` / `1002` / `1003` / `1004` | `InputCarSteering` / `Accelerate` / `Brake` / `Handbrake` / `Boost` | Ajoneuvon ohjaussyötteet. |
| `1100` / `1101` | `InputMovementX` / `InputMovementY` | Käsittelemätön `movementVector.x` / `.z`. |
| `1110` / `1111` | `InputLookX` / `InputLookY` | Katselusuunnan ohjausakselin käsittelemätön arvo. |
| `1120` | `InputJump` | `1`, kun hyppypainike on pohjassa. |

### Instanssi

| Tunniste | Lähde | Kuvaus |
|----------|-------|--------|
| `1400` | `CurrentInstanceType` | Luettelotyypin `InstancePrivacyType` arvo. |
| `1401` | `IsPrivateInstance` | `1`, jos instanssi on yksityinen. |
| `1402` | `IsPublicInstance` | `1`, jos instanssi ei ole yksityinen. |
| `1403` | `IsGroupInstance` | `1`, jos kyseessä on ryhmäinstanssi. |

### Rigidbody

Nämä lähteet lukevat kenttään `stream.rigidBody` sidottua Rigidbody-komponenttia.

| Tunniste | Lähde | Kuvaus |
|----------|-------|--------|
| `1600` | `RigidBodySpeed` | `velocity.magnitude`. |
| `1601` / `1602` / `1603` | `RigidBodyVelocityX/Y/Z` | Nopeusvektorin komponentit maailman koordinaatistossa. |
| `1604` / `1605` / `1606` | `RigidBodyLocalVelocityX/Y/Z` | Nopeus paikallisessa koordinaatistossa (`InverseTransformDirection`). |
| `1610` | `RigidBodyAcceleration` | `deltaVelocity.magnitude`. |
| `1611` / `1612` / `1613` | `RigidBodyAccelerationX/Y/Z` | Kiihtyvyysvektorin komponentit maailman koordinaatistossa. |
| `1614` / `1615` / `1616` | `RigidBodyLocalAccelerationX/Y/Z` | Kiihtyvyys paikallisessa koordinaatistossa. |

### Pyöränohjaimet

| Tunniste | Lähde | Kuvaus |
|----------|-------|--------|
| `1700` | `WheelHubControllerForwardSpeed` | `GetForwardSpeed()`. |
| `1701` | `WheelHubControllerSpeedFactor` | `GetSpeedFactor()`. |
| `1710` | `WheelHubControllerGrounded` | `1`, jos vähintään yksi pyörä koskettaa maata. |
| `1720` | `WheelControllerGrounded` | Koskettaako kyseinen pyörä maata. |
| `1721` | `WheelControllerRPM` | Kyseisen pyörän kierrosnopeus kierroksina minuutissa. |

### Taistelu

| Tunniste | Lähde | Kuvaus |
|----------|-------|--------|
| `1800` | `CurrentHealth` | `CombatSystem.currentHealth` (avatar) tai `objectHealth.currentHealth` (maailmaan tuotava esine). |
| `1801` | `CurrentArmor` | Sama toimintaperiaate kuin terveydellä, mutta arvo kuvaa panssaria. |
| `1802` | `CurrentShield` | Sama toimintaperiaate kuin terveydellä, mutta arvo kuvaa suojakilpeä. |

### NavMesh Agent

| Tunniste | Lähde | Kuvaus |
|----------|-------|--------|
| `1900` | `NavMeshAgentSpeed` | `velocity.magnitude`. |
| `1901` | `NavMeshAgentRemainingDistance` | `remainingDistance`. |
| `1902` | `NavMeshAgentHasPath` | `1`, jos `hasPath` on tosi. |
| `1903` | `NavMeshAgentOnOffMeshLink` | `1`, jos agentti on Off-Mesh Link -linkillä. |
| `1904` | `NavMeshAgentOffMeshLinkType` | Aktiivisen linkin tyyppi, kun linkki on kelvollinen. |

### Muut lähteet

| Tunniste | Lähde | Kuvaus |
|----------|-------|--------|
| `2000` | `LegIsOnGround` | Metodi `CVRLeg.IsFootOnGround()` kertoo, koskettaako kyseinen jalka maata. |
| `3000` | `IsAnyMenuOpen` | `ViewManager.IsAnyMenuOpen`. |
| `3001` | `IsMainMenuOpen` | `ViewManager.IsViewShown`. |
| `3002` | `IsQuickMenuOpen` | `CVR_MenuManager.IsViewShown`. |
| `10000` | `ChatBoxIsTyping` | `LocalPlayerBubble.IsTypingIndicatorActive`. |

### Pysyvät siemenluvut ja omistajuus

| Tunniste | Lähde | Kuvaus |
|----------|-------|--------|
| `90000` | `SeedOwner` | Omistajan käyttäjätunnisteesta laskettu CRC32 (toisen pelaajan avatarin `PlayerDescriptor.ownerId`, oman avatarin paikallinen `ownerId` tai maailmaan tuotavan esineen `ownerId`). Tulos tallennetaan muuttujaan `intValue`, jotta `Mod` käsittelee sitä kokonaislukuna. |
| `90001` | `SeedInstance` | Maailmaan tuotavan esineen `instanceId`-tunnisteesta laskettu CRC32. Vain maailmaan tuotaville esineille. |
| `90010` | `IsOwner` | `1`, jos pelaaja, jonka pelissä parametrivirta toimii, omistaa avatarin tai maailmaan tuotavan esineen. |

:::note[Coming in public-nightly]
Koontiversiosta 27128313 (2026-12-03) alkaen yhdeksän uutta lähdettä lukee omistajan pelaajavärien kanava-arvot väliltä `0` ... `1`. Lähteet ovat `OwnerPrimaryColorR`, `G` ja `B` (`90100` ... `90102`), `OwnerSecondaryColorR`, `G` ja `B` (`90103` ... `90105`) sekä `OwnerEmissionColorR`, `G` ja `B` (`90106` ... `90108`). Avatarin omistaja määräytyy kentästä `PlayerDescriptor.ownerId` (tai sen puuttuessa paikallisesta kentästä `ownerId`) ja maailmaan tuotavan esineen omistaja kentästä `ownerId`. Emissioväri on ensisijainen väri, jos omistaja on valinnut sen emissioväriksi. Muussa tapauksessa emissioväri on toissijainen väri. Jos viittaus on tyyppiä `World`, näiden lähteiden arvo pysyy nollassa (`0`). Jos omistaja ei ole instanssissa, lähteet lukevat ChilloutVR:n oletusvärit.
:::

## Käsittelytavat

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
| `141` | `Mod` | `output = value % max(abs(staticValue), 0.0001)` (käsittelee siemenluvut kokonaislukuina) |
| `151` | `Pow` | `output = pow(value, staticValue)` |
| `200` | `Clamp` | `output = clamp(value, staticValue, staticValue2)` |
| `201` | `Remap` | `output = remap(value, 0, 1, staticValue, staticValue2)` |
| `202` | `ClampRemap` | Rajaa arvon ja muuntaa sen sitten toiselle arvovälille käyttäen kaikkia neljää `staticValue*`-operandia. |
