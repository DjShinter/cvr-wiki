---
title: "CCK- ja RCC-sidonnat"
description: "CCK-komponentit ja Realistic Car Controllerin tyypit, joita voit käyttää ChilloutVR:n Luassa CVR.CCK- ja RCC-moduulien kautta."
tags: [lua, api, bindings, cck]
source: "ABI.Scripting.CVRSTL.Common.Modules.CVR_CCKLuaModule (Assembly-CSharp.dll)"
sourceHash: "3e9728a02135"
---

Lua käyttää CCK-komponentteja ja ajoneuvoja kahden moduulin kautta. `require("CVR.CCK")` tuo käyttöön 83 CCK-komponenttityyppiä, niiden luettelotyypit ja muutaman konstruktorin. `require("RCC")` tuo käyttöön 20 Realistic Car Controllerin tyyppiä. Jos päivität vanhaa skriptiä, huomaa, että `CVRAvatarPickupMarker`, `SpawnablePickupMarker` ja videosoittimen `ControlPermission` ovat poistuneet nykyisen koontiversion Lua-sidonnoista.

[Sidontaluettelo](./bindings) kuvaa kääreiden toiminnan. [CCK-komponenttien sivuilta](/cck/) näet, mitä kukin komponentti tekee.

## `CVR.CCK`

```lua
CCK = require("CVR.CCK")
```

Moduuli rekisteröi 83 CCK-tyyppiä. Alla tyypit on ryhmitelty käyttötarkoituksen mukaan.

### Avatarit ja tartuttavat esineet

| Kääritty tyyppi | Kuvaus |
| --- | --- |
| `CVRAvatar` | Avatarin juurikomponentti. `voicePitch`, `voiceGain`, viseemiasetukset, `CVRAvatarVisemeMode` ja `CVRAvatarVoiceParent`. |
| `CVRAvatarAdvancedTaggingEntry` | Avatarin tarkennettujen sisältötunnisteiden yksittäinen merkintä (tunnistetyyppi ja tunnistemaski). |
| `CVRPickupObject` | Tartuttavan esineen komponentti. `gripType`, `maximumGrabDistance`, `autoHold`, `disallowTheft`, `IsPickedUp`, `GrabbedBy`, `HeldBy`, `IsHeldByOther`, `IsGrabbedByMe`. |
| `CVRAttachment` | Kiinnittää objektin luuhun tai seurantalaitteeseen. `AttachmentType`, `BoneType`, `TrackerType`. |
| `Pickupable`, `SnappingReference`, `CVRSnappingPoint` | Esineisiin tarttuminen ja niiden kiinnittäminen. |

### Avatarin lisäasetukset

| Kääritty tyyppi | Kuvaus |
| --- | --- |
| `CVRAdvancedAvatarSettingsPointer` | Valikon osoittimen instanssi. |
| `CVRAdvancedAvatarSettingsTrigger` | AAS-laukaisualue ja osoittimen kohde. |

### Maailmaan tuotavat esineet ja verkossa synkronoitava tila

| Kääritty tyyppi | Kuvaus |
| --- | --- |
| `CVRSpawnable` | Esineen juurikomponentti. `props`, `subSyncs`, maailmaan tuonnin metatiedot, `SpawnableType` ja `PropPrivacy`. |
| `CVRSpawnableValue` | Esineen yksittäinen synkronointiarvo. |
| `CVRSpawnableMenuValue` | Esineen valikkoon sidottu arvo. Luo se `CCK.NewCVRSpawnableMenuValue()`-kutsulla. |
| `CVRSpawnableSubSync` | Esineen lapsiobjektin Transformin synkronointi. Luo se `CCK.NewCVRSpawnableSubSync()`-kutsulla. |
| `CVRSpawnableTrigger` | Maailmaan tuotavan esineen laukaisualue. |
| `CVRObjectSync`, `CVRObjectSyncTask` | Objektin yleinen verkkosynkronointi ja sitä ohjaava tehtävä (`TaskType`). |
| `CVRParameterStream`, `CVRParameterStreamEntry` | Parametrivirran parametrit (`ReferenceType`). |
| `CVRVariableBuffer` | Skriptien yhteinen muuttujapuskuri. |

### Ohjaimet

| Kääritty tyyppi | Kuvaus |
| --- | --- |
| `AnimatorDriver`, `AnimatorDriverTask`, `CVRAnimatorDriver` | Ohjaa Animator-parametreja CCK:n tietolähteistä (`AnimatorType`). |
| `BodyControl`, `BodyControlTask` | Alueet, jotka kytkevät kehon IK:n päälle tai pois (`BodyMask`). |
| `CVRAudioDriver`, `CVRAudioMaterialParser` | Materiaalin ohjaus äänen perusteella (`AudioDataType`). |
| `CVRMaterialDriver`, `CVRMaterialDriverTask`, `CVRMaterialUpdater`, `CVRGlobalMaterialPropertyUpdater`, `CVRGlobalShaderUpdater` | Materiaalin ja varjostimen ohjaus ajon aikana (`Type`). |
| `CVRCustomRenderTextureUpdater` | Päivittää Custom Render Texturen (CRT). |

:::note[Coming in public-nightly]
Koontiversiosta 27128313 (2026-12-03) alkaen `CVRCustomRenderTextureUpdater`-kääreessä on ominaisuus `updatePeriod : float`, joka ilmoittaa päivitysvälin sekunteina (arvolla `0` tekstuuri päivittyy joka ruudulla). Avatarin, esineen ja maailman skriptit voivat lukea ominaisuuden omistajasta riippumatta. Tapahtumaskripteillä ei ole lukuoikeutta. Voit asettaa arvon vain oman sisältösi komponentille (`SELF`-käyttöalue). Katso [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater).
:::

### Vuorovaikutus

| Kääritty tyyppi | Kuvaus |
| --- | --- |
| `CVRInteractable` | Merkitsee objektin vuorovaikutteiseksi. `CustomTrigger()` käynnistää mukautetun laukaisimen toiminnot, ja `CustomTriggerAtIndex(int)` käynnistää yhden toiminnon indeksin perusteella. |
| `CVRInteractableAction` | Yksi sidottavissa oleva toiminto (`ActionRegister`, `ExecutionType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`). |
| `CVRInteractableActionData`, `CVRInteractableActionOperation` | Toimintoon kuuluvan operaation tyypitetyt tiedot (`ActionType`). |
| `CVRToggleStatePointer`, `CVRToggleStateTrigger` | Vaihtovalinnan tilaan vaikuttavat alueet. |
| `CVRAction` | Toiminnon merkitsevä komponentti. |
| `CVRPointer` | Valikon tai vuorovaikutuksen osoitinkomponentti. |
| `Interactable` | Vuorovaikutusobjektin kantaluokka nimiavaruudessa `ABI_RC.Core.InteractionSystem.Base`. |

### Maailma ja instanssi

| Kääritty tyyppi | Kuvaus |
| --- | --- |
| `CVRBuilderSpawnable` | Maailmaan tuotavien esineiden rekisteröinti maailman puolella. |
| `CVRDataStore` | Maailman tietovarastokomponentti. |
| `CVRDistanceConstrain`, `CVRDistanceLod`, `CVRDistanceLodGroup` | Etäisyyteen perustuvat rajoitteet ja yksityiskohtatasot (LOD). |
| `CVRMovementParent` | Asettaa Transformin objektiksi, jonka mukana pelaaja liikkuu. |
| `CVRNavController` | Ohjaa tekoälyn liikkumista navigointiverkossa. |
| `CVRObjectCatalogCategory`, `CVRObjectCatalogEntry`, `CVRObjectLibrary` | Maailman objektiluettelot ja -kirjastot. |
| `CVRMirror` | Peilikomponentti. |
| `CVRPortalMarker` | Portaalin kohteen merkki. |
| `CVRSkyboxManipulator` | Ohjaa skyboxia ajon aikana. |
| `CVRCameraHelper` | Kameran näkökartion apukomponentti. |
| `CVRBlitter` | Piirtää tekstuurin RenderTexture-kohteeseen. |
| `CVRSharedPhysicsController` | Jaetun fysiikkaskenen ohjain. |
| `FluidVolume` | Nestealue, jossa voi uida. |
| `GravityZone` | Korvaa painovoiman alueen sisällä. |
| `GameInstanceController` | Instanssikohtainen ohjain. |
| `ScoreBoardController`, `ScoreBoardDisplayElementsTeam` | Tulostaulun käyttöliittymä. |
| `ControlPoint` | Valtauspiste, joka toimii pelin tavoitteena. |

### Haptiikka ja kasvonseuranta

| Kääritty tyyppi | Kuvaus |
| --- | --- |
| `CVRHapticZone`, `CVRHapticAreaChest` | Haptiikka-alueet. |
| `CVRFaceTracking` | Antaa pääsyn kasvonseurannan parametreihin. |
| `CVRParticleSound` | Toistaa äänen, kun hiukkanen törmää. |

:::note[Coming in public-nightly]
Koontiversiosta 27075534 (2026-12-02) alkaen `CVRFaceTracking`-kääre sisältää alla olevat jäsenet. Lukuoikeudet ovat samat kuin kääreen muissa ominaisuuksissa. Avatarin, esineen ja maailman skriptit voivat lukea arvot omistajasta riippumatta. Tapahtumaskripteillä ei ole lukuoikeutta. Molemmat `PauseBuiltIn`-ominaisuudet voi asettaa vain oman sisällön komponenteille (`SELF`-käyttöalue). Staattista apumetodia voit kutsua `CCK.CVRFaceTracking`-tyypin kautta. Jäsenten vaikutukset kuvataan sivulla [CVR Face Tracking](/cck/components/cvr-face-tracking).

| Jäsen | Kuvaus |
| --- | --- |
| `PauseBuiltInBlinking : bool` | Luettavissa ja kirjoitettavissa. Saako komponentti keskeyttää sisäänrakennetun silmien räpyttelyn, kun se yhdistää suljetun silmän ilmeen kohteeseen. |
| `PauseBuiltInGaze : bool` | Luettavissa ja kirjoitettavissa. Saako komponentti keskeyttää sisäänrakennetun silmänliikkeen, kun se yhdistää katseen suuntaa kuvaavan ilmeen kohteeseen. |
| `AnySyncExpressions(components, out eyes, out mouth) : bool` | Staattinen metodi. Palauttaa arvon tosi, jos yksikin listan aktiivinen komponentti, jolla kasvonseuranta on käytössä, käsitteli viimeisessä paikallisessa päivityksessään silmien tai suun ilmeet seurantadatan ollessa saatavilla. Silmien käsittely edellyttää, että `FaceMesh` on asetettu ja tilana on Unified Expressions. Suun ilmeitä voi käsitellä kummassakin tilassa. `eyes` ja `mouth` kertovat, kumpi käsittely tehtiin. Muiden pelaajien kopioita ei lasketa mukaan. |

Koontiversio 27128313 (2026-12-03) poistaa muut koontiversiossa 27075534 lisätyt jäsenet. Poistuvat jäsenet ovat `IsLocal`, `OverridesBlinking`, `OverridesGaze`, `SyncUpdatedEyeExpressions`, `SyncUpdatedMouthExpressions` sekä staattiset `AnyBlinkingOverride` ja `AnyGazeOverride`. Poista niiden käyttö skriptistä, jos otit ne käyttöön aiemmassa yökoonnissa.
:::

### Taistelu ja vahinko

| Kääritty tyyppi | Kuvaus |
| --- | --- |
| `CombatSystem` | Taistelun säännöt (`RespawnBehavior`). |
| `Damage`, `DamageHit` | Vahinkotapahtumat. |
| `Health`, `ObjectHealth` | Terveyttä käsittelevät komponentit. |
| `GunController` | Ampuma-aseen ohjain. |
| `ForceApplicator` | Työntövoiman tai takaiskun lähde. |
| `PhysicsInfluencer` | Objektikohtainen fysiikkavaikutus. |

### Video

| Kääritty tyyppi | Kuvaus |
| --- | --- |
| `CVRVideoPlayer` | Videosoitin. `Play`, `Pause`, `Next`, `Previous`, `SetVideo`, `SetTime`, `IsPlaying`, `CurrentPlaylist`, `CurrentPlaylistVideo` (`PlayerState`). |
| `CVRVideoPlayerPlaylist`, `CVRVideoPlayerPlaylistEntity` | Soittolistan toisto. |

### Varjostimet

| Kääritty tyyppi | Kuvaus |
| --- | --- |
| `PlayerMaterialParser` | Lukee pelaajakohtaiset globaalit varjostinarvot. |

### Skriptien kytkentä

| Kääritty tyyppi | Kuvaus |
| --- | --- |
| `CVRBaseLuaBehaviour` | CVR:n Lua-komponenttien kantaluokka. Katso [Lua-komponentit](./lua-behaviour). |
| `CVRLuaClientBehaviour` | Esineen tai avatarin Lua-komponentti, jonka skripti ajetaan peliasiakkaassa. |
| `CVRBaseLuaBehaviour.BoundObject` | Tietuerakenne. Yksi `BoundObjects`-rivi, jossa on nimi ja viite. |
| `CVRAssetInfo` | Resurssin juuriobjektin tiedot (`AssetType`, GUID-tunniste ja lähetystiedot). |

### CCK-moduulin luettelotyypit ilman kääreen instanssia

`CVR_CCKLuaModule` rekisteröi nämä tyypit `UserData.CreateStatic`-kutsulla, joten voit kirjoittaa suoraan `CCK.PropPrivacy.Private`. Rekisteröidyt luettelotyypit ovat `ActionRegister`, `ActionType`, `AnimatorType`, `AssetType`, `AttachmentType`, `AudioDataType`, `BodyMask`, `BoneType`, `CVRAvatarVisemeMode`, `CVRAvatarVoiceParent`, `ExecutionType`, `GripType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`, `PlayerState`, `PropPrivacy`, `ReferenceType`, `RespawnBehavior`, `SpawnableType`, `Tags`, `TaskType`, `TrackerType`, `Type` (`CVRMaterialDriverTask.Type`).

### CCK-moduulin konstruktorit

Useimmat CCK-tyypit saat skenestä. Seuraavat voit luoda Luasta.

```lua
CCK.NewCVRDistanceLodGroup()
CCK.NewCVRObjectCatalogCategory()
CCK.NewCVRObjectCatalogEntry()
CCK.NewCVRSpawnableMenuValue()
CCK.NewCVRSpawnableSubSync()
CCK.NewCVRSpawnableValue()
```

## `RCC` (Realistic Car Controller)

```lua
RCC = require("RCC")
```

| Kääritty tyyppi | Kuvaus |
| --- | --- |
| `RCC` | RCC:n päärajapinta. |
| `RCC_CarControllerV3` | Ajoneuvon ohjain. Kaasu, jarru, ohjaus, vaihde, ääniasetukset ja pyörävauriot. |
| `RCC_CarControllerV3.ConfigureVehicleSubsteps` | Fysiikan osa-askelten asetusten tietuerakenne. |
| `RCC_CarControllerV3.Gear` | Vaihdekohtaisen välityssuhteen tietuerakenne. |
| `RCC_Camera`, `RCC_CinematicCamera` | Ajoneuvon kamerarigit. |
| `RCC_Caliper`, `RCC_Exhaust`, `RCC_Light`, `RCC_Mirror` | Ajoneuvon ulkoasuun liittyvät osat. |
| `RCC_Core`, `RCC_Settings`, `RCC_Version`, `RCC_AssetPaths` | RCC:n globaali tila ja asetukset. |
| `RCC_FuelStation`, `RCC_RepairStation`, `RCC_Teleporter`, `RCC_Waypoint`, `RCC_SceneManager` | Maailmaan sijoitettavat ajoneuvojen tukikomponentit. |
| `RCC_Inputs` | Syötteen tietuerakenne (kaasu, jarru, ohjaus, käsijarru ja kytkin). |

Moduulin luettelotyypit ovat `AudioType`, `IndicatorsOn`, `WheelDamage` ja `WheelType`. Ne kaikki ovat `RCC_CarControllerV3`-tyypin sisäisiä tyyppejä.
