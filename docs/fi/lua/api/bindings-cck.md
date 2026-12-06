---
title: "CCK- ja RCC-sidonnat"
description: "CCK-komponentit ja Realistic Car Controllerin tyypit, jotka ovat ChilloutVR:n Luassa käytettävissä CVR.CCK- ja RCC-moduulien kautta."
tags: [lua, api, bindings, cck]
source: "ABI.Scripting.CVRSTL.Common.Modules.CVR_CCKLuaModule (Assembly-CSharp.dll)"
sourceHash: "3e9728a02135"
---

Lua voi käyttää CCK:n komponentteja ja ajoneuvoja kahden moduulin kautta. `require("CVR.CCK")` tuo käyttöön 83 CCK:n komponenttityyppiä sekä niiden luettelotyypit ja muutaman konstruktorin, kun taas `require("RCC")` lataa 20 Realistic Car Controllerin tyyppiä. Huomioi vanhaa skriptiä sovittaessasi, että `CVRAvatarPickupMarker`, `SpawnablePickupMarker` ja videosoittimen `ControlPermission` eivät ole enää käytettävissä pelin nykyisessä buildissa.

Kääreiden toimintaperiaate kuvataan [sidontaluettelossa](./bindings), ja kunkin komponentin toiminta selostetaan [CCK-komponenttien omilla sivuilla](/cck/).

## `CVR.CCK` [#cvrcck]

```lua
CCK = require("CVR.CCK")
```

Moduuli rekisteröi 83 CCK-tyyppiä, jotka on ryhmitelty taulukoissa käyttötarkoituksen mukaan.

### Avatarit ja tartuttavat esineet [#avatar--pickup]

| Sidottu tyyppi | Kuvaus |
| --- | --- |
| `CVRAvatar` | Avatarin juurikomponentti, johon kuuluvat `voicePitch`, `voiceGain`, viseemiasetukset, `CVRAvatarVisemeMode` ja `CVRAvatarVoiceParent`. |
| `CVRAvatarAdvancedTaggingEntry` | Avatarin tarkennettujen sisältötunnisteiden merkintä, joka sisältää tunnistetyypin ja tunnistemaskin. |
| `CVRPickupObject` | Tartuttavan esineen komponentti, jonka jäseniä ovat `gripType`, `maximumGrabDistance`, `autoHold`, `disallowTheft`, `IsPickedUp`, `GrabbedBy`, `HeldBy`, `IsHeldByOther` ja `IsGrabbedByMe`. |
| `CVRAttachment` | Kiinnittää objektin luuhun tai seurantalaitteeseen (`AttachmentType`, `BoneType`, `TrackerType`). |
| `Pickupable`, `SnappingReference`, `CVRSnappingPoint` | Propeihin tarttumisen ja niiden kiinnittämisen tukityypit. |

### Advanced Avatar Settings [#advanced-avatar-settings]

| Sidottu tyyppi | Kuvaus |
| --- | --- |
| `CVRAdvancedAvatarSettingsPointer` | AAS-valikossa käytettävä osoitininstanssi. |
| `CVRAdvancedAvatarSettingsTrigger` | AAS:n laukaisualue, joka toimii osoittimen kohteena. |

### Propit ja verkossa synkronoitava tila [#spawnable--networked-state]

| Sidottu tyyppi | Kuvaus |
| --- | --- |
| `CVRSpawnable` | Propin juurikomponentti, jonka jäseniä ovat `props`, `subSyncs`, maailmaan tuomisen metatiedot sekä `SpawnableType` ja `PropPrivacy`. |
| `CVRSpawnableValue` | Propin yksittäinen synkronoitava arvo. |
| `CVRSpawnableMenuValue` | Propin valikkoon sidottu arvo, jonka voi luoda `CCK.NewCVRSpawnableMenuValue()`-kutsulla. |
| `CVRSpawnableSubSync` | Propin lapsiobjektin Transformin synkronointimääritys, jonka voi luoda `CCK.NewCVRSpawnableSubSync()`-kutsulla. |
| `CVRSpawnableTrigger` | Propin laukaisualue. |
| `CVRObjectSync`, `CVRObjectSyncTask` | Yleinen objektien verkkosynkronoinnin komponentti ja sitä ohjaava tehtävä (`TaskType`). |
| `CVRParameterStream`, `CVRParameterStreamEntry` | Verkon kautta välitettävän parametrivirran parametrit (`ReferenceType`). |
| `CVRVariableBuffer` | Skriptien yhteinen muuttujapuskuri. |

### Ohjaimet [#drivers]

| Sidottu tyyppi | Kuvaus |
| --- | --- |
| `AnimatorDriver`, `AnimatorDriverTask`, `CVRAnimatorDriver` | Ohjaavat Animator-parametreja CCK:sta saatavilla arvoilla (`AnimatorType`). |
| `BodyControl`, `BodyControlTask` | Alueet, joilla kehon IK voidaan kytkeä käyttöön tai pois käytöstä (`BodyMask`). |
| `CVRAudioDriver`, `CVRAudioMaterialParser` | Materiaalien ohjaus äänidatan perusteella (`AudioDataType`). |
| `CVRMaterialDriver`, `CVRMaterialDriverTask`, `CVRMaterialUpdater`, `CVRGlobalMaterialPropertyUpdater`, `CVRGlobalShaderUpdater` | Materiaalien ja varjostimien ajonaikainen ohjaus (`Type`). |
| `CVRCustomRenderTextureUpdater` | Päivittää Custom Render Texture -resurssin (CRT). |

:::note[Tulossa public-nightly-haaraan]
Buildista 27128313 (2026-12-03) alkaen `CVRCustomRenderTextureUpdater`-kääreen ominaisuus `updatePeriod : float` määrittää päivitysvälin sekunteina. Arvolla `0` tekstuuri päivittyy joka ruudulla. Avatar-, prop- ja maailmaskriptit voivat lukea arvon komponentin omistajasta riippumatta. Tapahtumaskripteiltä luku on estetty, ja arvon voi asettaa vain komponentille, joka kuuluu skriptin omaan sisältöön (`SELF`-käyttöalue). Lisätiedot ovat sivulla [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater).
:::

### Vuorovaikutus [#interaction]

| Sidottu tyyppi | Kuvaus |
| --- | --- |
| `CVRInteractable` | Merkitsee objektin vuorovaikutteiseksi. `CustomTrigger()` käynnistää mukautetun laukaisimen toiminnot, ja `CustomTriggerAtIndex(int)` käynnistää yhden niistä annetun indeksin mukaan. |
| `CVRInteractableAction` | Yksittäinen toiminto, joka voidaan sitoa (`ActionRegister`, `ExecutionType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`). |
| `CVRInteractableActionData`, `CVRInteractableActionOperation` | Toimintoon kuuluvan operaation tiedot, joiden tyyppi määräytyy operaation mukaan (`ActionType`). |
| `CVRToggleStatePointer`, `CVRToggleStateTrigger` | Vaihtovalinnan tilaa ohjaavat alueet. |
| `CVRAction` | Toiminnon merkintäkomponentti. |
| `CVRPointer` | Valikossa tai muussa vuorovaikutuksessa käytettävä osoitinkomponentti. |
| `Interactable` | Vuorovaikutteisten objektien kantaluokka nimiavaruudessa `ABI_RC.Core.InteractionSystem.Base`. |

### Maailma ja instanssi [#world--instance]

| Sidottu tyyppi | Kuvaus |
| --- | --- |
| `CVRBuilderSpawnable` | Propin rekisteröinti maailmassa. |
| `CVRDataStore` | Komponentti maailman tietojen tallentamiseen. |
| `CVRDistanceConstrain`, `CVRDistanceLod`, `CVRDistanceLodGroup` | Rajoitteet ja yksityiskohtatasot (LOD), jotka määräytyvät etäisyyden mukaan. |
| `CVRMovementParent` | Määrittää Transformin, jonka mukana pelaaja liikkuu. |
| `CVRNavController` | Ohjaa tekoälyn liikkumista navigointiverkon avulla. |
| `CVRObjectCatalogCategory`, `CVRObjectCatalogEntry`, `CVRObjectLibrary` | Maailman objektien luettelot ja kirjastot. |
| `CVRMirror` | Peilikomponentti. |
| `CVRPortalMarker` | Portaalin määränpään merkki. |
| `CVRSkyboxManipulator` | Skyboxin ajonaikainen ohjaus. |
| `CVRCameraHelper` | Kameran näkökartion apukomponentti. |
| `CVRBlitter` | Piirtää tekstuurin RenderTexture-kohteeseen. |
| `CVRSharedPhysicsController` | Jaetun fysiikkaskenen ohjain. |
| `FluidVolume` | Nestettä sisältävä alue, jossa voi uida. |
| `GravityZone` | Määrittää alueella vaikuttavan painovoiman tavallisen painovoiman tilalle. |
| `GameInstanceController` | Instanssikohtainen ohjain. |
| `ScoreBoardController`, `ScoreBoardDisplayElementsTeam` | Tulostaulun käyttöliittymä. |
| `ControlPoint` | Pelin tavoitteena toimiva valtauspiste. |

### Haptiikka ja kasvonseuranta [#haptics--face-tracking]

| Sidottu tyyppi | Kuvaus |
| --- | --- |
| `CVRHapticZone`, `CVRHapticAreaChest` | Haptiikka-alueet. |
| `CVRFaceTracking` | Tuo kasvonseurannan parametrit skriptin käyttöön. |
| `CVRParticleSound` | Toistaa äänen hiukkasen törmätessä. |

:::note[Tulossa public-nightly-haaraan]
Seuraavat jäsenet ovat `CVRFaceTracking`-kääreessä buildista 27075534 (2026-12-02) alkaen. Kuten kääreen muitakin ominaisuuksia, niitä voivat lukea avatar-, prop- ja maailmaskriptit komponentin omistajasta riippumatta. Tapahtumaskripteiltä luku on estetty. Molemmat `PauseBuiltIn`-ominaisuudet voi asettaa vain komponentille, joka kuuluu skriptin omaan sisältöön (`SELF`-käyttöalue). Staattista apumetodia voi kutsua `CCK.CVRFaceTracking`-tyypin kautta. Jäsenten vaikutukset kuvataan sivulla [CVR Face Tracking](/cck/components/cvr-face-tracking).

| Jäsen | Kuvaus |
| --- | --- |
| `PauseBuiltInBlinking : bool` | Luettavissa ja kirjoitettavissa. Määrittää, saako komponentti keskeyttää pelin oman räpyttelyn, kun se ohjaa kohdetta silmän sulkemista kuvaavan ilmeen perusteella. |
| `PauseBuiltInGaze : bool` | Luettavissa ja kirjoitettavissa. Määrittää, saako komponentti keskeyttää pelin omat silmänliikkeet, kun se ohjaa kohdetta katseen suuntaa kuvaavan ilmeen perusteella. |
| `AnySyncExpressions(components, out eyes, out mouth) : bool` | Staattinen metodi palauttaa arvon tosi, jos vähintään yksi luettelon aktiivinen komponentti, jossa kasvonseuranta on käytössä, käsitteli viimeisimmässä paikallisessa päivityksessään silmien tai suun ilmeet vastaavan seurantadatan ollessa saatavilla. Silmien käsittely edellyttää Unified Expressions -tilaa ja sitä, että `FaceMesh` on asetettu. Suun ilmeitä voi käsitellä kummassakin tilassa. `eyes` ja `mouth` ilmaisevat, käsiteltiinkö silmät, suu vai molemmat. Muiden pelaajien kopioita ei lasketa mukaan. |

Build 27128313 (2026-12-03) poistaa muut buildissa 27075534 lisätyt jäsenet, joihin kuuluvat `IsLocal`, `OverridesBlinking`, `OverridesGaze`, `SyncUpdatedEyeExpressions`, `SyncUpdatedMouthExpressions` sekä staattiset `AnyBlinkingOverride` ja `AnyGazeOverride`. Jos skripti käyttää näitä jäseniä aiemmassa yökoonnissa, poista viittaukset niihin.
:::

### Taistelu ja vahinko [#combat--damage]

| Sidottu tyyppi | Kuvaus |
| --- | --- |
| `CombatSystem` | Taistelun säännöt (`RespawnBehavior`). |
| `Damage`, `DamageHit` | Vahinkotapahtumat. |
| `Health`, `ObjectHealth` | Terveyspisteitä käsittelevät komponentit. |
| `GunController` | Ampuma-aseen ohjain. |
| `ForceApplicator` | Tuottaa työntövoiman tai takaiskun. |
| `PhysicsInfluencer` | Vaikuttaa yksittäisen objektin fysiikkaan. |

### Video [#video]

| Sidottu tyyppi | Kuvaus |
| --- | --- |
| `CVRVideoPlayer` | Videosoittimen jäseniä ovat `Play`, `Pause`, `Next`, `Previous`, `SetVideo`, `SetTime`, `IsPlaying`, `CurrentPlaylist` ja `CurrentPlaylistVideo` (`PlayerState`). |
| `CVRVideoPlayerPlaylist`, `CVRVideoPlayerPlaylistEntity` | Soittolistan toisto. |

### Varjostimet [#shaders]

| Sidottu tyyppi | Kuvaus |
| --- | --- |
| `PlayerMaterialParser` | Tulkitsee pelaajakohtaiset globaalit varjostinarvot. |

### Lua-komponentit ja skriptien resurssit [#scripting-bridge]

| Sidottu tyyppi | Kuvaus |
| --- | --- |
| `CVRBaseLuaBehaviour` | Kaikkien CVR:n Lua-komponenttien kantaluokka. Tarkempi kuvaus on sivulla [Lua-komponentit](./lua-behaviour). |
| `CVRLuaClientBehaviour` | Propin tai avatarin Lua-komponentti, joka suorittaa skriptin peliasiakkaassa. |
| `CVRBaseLuaBehaviour.BoundObject` | Nimen ja viitteen sisältävä tietuerakenne vastaa yhtä `BoundObjects`-riviä. |
| `CVRAssetInfo` | Resurssin juuriobjektiin tallennetut tiedot (`AssetType`, GUID-tunniste ja lähetystiedot). |

### CCK-moduulin luettelotyypit ilman kääreen instanssia [#cck-module-enums-accessed-without-a-wrapper-instance]

`CVR_CCKLuaModule` rekisteröi luettelotyypit `UserData.CreateStatic`-kutsulla, joten niiden arvoja voi käyttää suoraan muodossa `CCK.PropPrivacy.Private`. Moduuli rekisteröi tyypit `ActionRegister`, `ActionType`, `AnimatorType`, `AssetType`, `AttachmentType`, `AudioDataType`, `BodyMask`, `BoneType`, `CVRAvatarVisemeMode`, `CVRAvatarVoiceParent`, `ExecutionType`, `GripType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`, `PlayerState`, `PropPrivacy`, `ReferenceType`, `RespawnBehavior`, `SpawnableType`, `Tags`, `TaskType`, `TrackerType` ja `Type` (`CVRMaterialDriverTask.Type`).

### CCK-moduulin konstruktorit [#cck-module-constructors]

Useimpien CCK-tyyppien instanssit haetaan skenestä, mutta muutamia voi luoda suoraan Luasta.

```lua
CCK.NewCVRDistanceLodGroup()
CCK.NewCVRObjectCatalogCategory()
CCK.NewCVRObjectCatalogEntry()
CCK.NewCVRSpawnableMenuValue()
CCK.NewCVRSpawnableSubSync()
CCK.NewCVRSpawnableValue()
```

## `RCC` (Realistic Car Controller) [#rcc-realistic-car-controller]

```lua
RCC = require("RCC")
```

| Sidottu tyyppi | Kuvaus |
| --- | --- |
| `RCC` | RCC:n päärajapinta. |
| `RCC_CarControllerV3` | Ajoneuvon ohjain, jonka tietoihin kuuluvat kaasu, jarru, ohjaus, vaihde, ääniasetukset ja pyörävauriot. |
| `RCC_CarControllerV3.ConfigureVehicleSubsteps` | Tietuerakenne fysiikan osa-askelten asetuksille. |
| `RCC_CarControllerV3.Gear` | Tietuerakenne yksittäisen vaihteen välityssuhteelle. |
| `RCC_Camera`, `RCC_CinematicCamera` | Ajoneuvon kamerarigit. |
| `RCC_Caliper`, `RCC_Exhaust`, `RCC_Light`, `RCC_Mirror` | Ajoneuvon ulkoasuun vaikuttavat osat. |
| `RCC_Core`, `RCC_Settings`, `RCC_Version`, `RCC_AssetPaths` | RCC:n yhteinen tila ja asetukset. |
| `RCC_FuelStation`, `RCC_RepairStation`, `RCC_Teleporter`, `RCC_Waypoint`, `RCC_SceneManager` | Maailmaan sijoitettavat komponentit, jotka tukevat ajoneuvojen käyttöä. |
| `RCC_Inputs` | Kaasun, jarrun, ohjauksen, käsijarrun ja kytkimen syötteet sisältävä tietuerakenne. |

Moduulin luettelotyypit `AudioType`, `IndicatorsOn`, `WheelDamage` ja `WheelType` on kaikki määritelty `RCC_CarControllerV3`-tyypin sisällä.
