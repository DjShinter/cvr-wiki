---
title: "CCK- ja RCC-sidonnat"
description: "CCK-komponentit ja Realistic Car Controllerin tyypit, joita ChilloutVR:n Lua voi käyttää CVR.CCK- ja RCC-moduulien kautta."
tags: [lua, api, bindings, cck]
source: "ABI.Scripting.CVRSTL.Common.Modules.CVR_CCKLuaModule (Assembly-CSharp.dll)"
sourceHash: "8c5786ddcee1"
---

Lua saa CCK-komponentit ja ajoneuvot käyttöön kahden moduulin kautta. `require("CVR.CCK")` tarjoaa 83 CCK-komponenttityyppiä sekä niiden luettelotyypit ja muutamia konstruktoreita. `require("RCC")` tarjoaa 20 Realistic Car Controllerin tyyppiä. Huomioi vanhaa skriptiä sovittaessasi, että `CVRAvatarPickupMarker`, `SpawnablePickupMarker` ja videosoittimen `ControlPermission` eivät ole käytettävissä pelin nykyisessä buildissa.

Taulukoissa esitellään kunkin tyypin keskeiset ominaisuudet. Unityn ja CCK:n tyyppien toimintaa Luassa käsitellään [sidontaluettelossa](./bindings) ja komponenttien toimintaa [CCK-komponenttien sivuilla](/cck/). Skripti voi lukea kaikkia komponentteja, joihin sillä on pääsy. Kentän asettaminen ja useimmat metodikutsut edellyttävät, että komponentti kuuluu skriptin omaan sisältöön. Osa metodeista kuitenkin toimii kaikissa komponenteissa. Näitä ovat esimerkiksi `CVRSpawnable.SetValue`, useimmat `CVRPickupObject`-metodit (`ForcePickup`, `ForceRelease`, `ResetLocation`, `SetAutoHold`, palautusasetusten kirjoitusmetodit, `UseDown` ja `UseUp`), `CVRAttachment.DeAttach`, tyyppien `Health`, `ObjectHealth` ja `CombatSystem` vahinkometodit, `CVRAudioDriver.PlaySound` sekä metodit `CallGlobalFunction`, `Crash` ja `Destroy` komponentissa `CVRLuaClientBehaviour`. Myös muun sisällön skriptit voivat kutsua näitä metodeja propissa, joten varmista, että prop toimii myös ulkopuolisen kutsun jälkeen.

## `CVR.CCK` [#cvrcck]

```lua
CCK = require("CVR.CCK")
```

Moduulin 83 CCK-tyyppiä on ryhmitelty käyttötarkoituksen mukaan. Niistä `CVRVideoPlayer` soittolistoineen sekä `CVRVariableBuffer` toimivat vain maailmaskripteissä.

### Avatarit ja tartuttavat esineet [#avatar--pickup]

| Sidottu tyyppi | Kuvaus |
| --- | --- |
| `CVRAvatar` | Avatarin juurikomponentti, jonka jäseniä ovat `viewPosition`, `voicePosition`, `voiceParent`, `useVisemeLipsync`, `visemeMode`, räpyttelyn ja silmänliikkeiden asetukset, `WornByMe`, `WornByFriend`, `GetViewWorldPosition` ja `GetVoiceWorldPosition`. |
| `CVRAvatarAdvancedTaggingEntry` | Avatarin yksittäinen tarkennettu sisältötunniste (tunnistetyyppi ja tunnistemaski). |
| `CVRPickupObject` | Tartuttavan esineen komponentti, jonka jäseniä ovat `gripType`, `maximumGrabDistance`, `autoHold`, `disallowTheft`, `IsPickedUp`, `GrabbedBy`, `HeldBy`, `IsHeldByOther`, `IsGrabbedByMe` ja `ControllerRay`. |
| `CVRAttachment` | Kiinnittää objektin luuhun tai seurantalaitteeseen. Jäsenet `attachmentType`, `boneType`, `trackerType`, `IsAttached`, `Attach` ja `DeAttach`. |
| `Pickupable`, `SnappingReference`, `CVRSnappingPoint` | Propeihin tarttumista ja niiden kiinnittämistä tukevat tyypit. |

### Advanced Avatar Settings [#advanced-avatar-settings]

| Sidottu tyyppi | Kuvaus |
| --- | --- |
| `CVRAdvancedAvatarSettingsPointer` | Valikon osoitininstanssi. |
| `CVRAdvancedAvatarSettingsTrigger` | AAS:n laukaisualue tai osoittimen kohde. |

### Propit ja verkossa synkronoitava tila [#spawnable--networked-state]

| Sidottu tyyppi | Kuvaus |
| --- | --- |
| `CVRSpawnable` | Propin juurikomponentti, jonka jäseniä ovat `syncValues`, `subSyncs`, `SetValue`, `IsMine`, `SpawnedByMe`, `ownerId`, `propPrivacy`, `spawnableType` ja `Delete`. Kun oman propin `Delete()`-metodia kutsutaan propin maailmaan tuoneen pelaajan peliasiakkaassa, prop poistuu kaikilta pelaajilta. Muissa peliasiakkaissa kutsu vain piilottaa propin. Metodit `ForceUpdate` ja `SetSyncTickRate` ovat edelleen olemassa, jotta vanhat skriptit latautuvat, mutta ne eivät tee mitään. |
| `CVRSpawnableValue` | Propin yksittäinen synkronointiarvo. |
| `CVRSpawnableMenuValue` | Propin valikkoon sidottu arvo (luodaan kutsulla `CCK.NewCVRSpawnableMenuValue()`). |
| `CVRSpawnableSubSync` | Propin lapsiobjektin Transformin synkronointi (luodaan kutsulla `CCK.NewCVRSpawnableSubSync()`). |
| `CVRSpawnableTrigger` | Propin laukaisualue. |
| `CVRObjectSync`, `CVRObjectSyncTask` | Synkronoi maailman objektin sijainnin, kierron, aktiivisuustilan ja esinettä pitelevän pelaajan tiedot kaikille instanssissa. Katso [CVR Object Sync](/cck/components/cvr-object-sync). |
| `CVRParameterStream`, `CVRParameterStreamEntry` | Välittää pelin arvoja, kuten ajan, syötteen tai seurantatietoja, Animator-parametreihin, muuttujapuskureihin tai synkronointiarvoihin. Katso [CVR Parameter Stream](/cck/components/cvr-parameter-stream). |
| `CVRVariableBuffer` | Liukulukuarvo, jota muut CCK-komponentit voivat lukea ja ohjata. Jäsenet `value`, `defaultValue` ja `SetValue`. Vain maailmaskripteissä. |

### Ohjaimet [#drivers]

| Sidottu tyyppi | Kuvaus |
| --- | --- |
| `AnimatorDriver`, `AnimatorDriverTask`, `CVRAnimatorDriver` | `AnimatorDriver` on tilatoiminto, joka asettaa Animator-parametrit tilaan siirryttäessä tai siitä poistuttaessa. `CVRAnimatorDriver` kopioi animoitavien kenttien arvot muiden Animator-komponenttien parametreihin. Katso [Animator Driver](/cck/state-behaviours/animator-driver) ja [CVR Animator Driver](/cck/components/cvr-animator-driver). |
| `BodyControl`, `BodyControlTask` | Tilatoiminto, joka kytkee paikallisen pelaajan kehonosan IK:n päälle tai pois. Katso [BodyControl](/cck/state-behaviours/body-control). |
| `CVRAudioDriver`, `CVRAudioMaterialParser` | `CVRAudioDriver` vaihtaa AudioSource-komponentin äänileikettä (`PlaySound`, `PlayNext`, `PlayPrev`). `CVRAudioMaterialParser` kopioi äänidataa varjostimen parametreihin. |
| `CVRMaterialDriver`, `CVRMaterialDriverTask`, `CVRMaterialUpdater`, `CVRGlobalMaterialPropertyUpdater`, `CVRGlobalShaderUpdater` | Asettavat materiaali- ja varjostinominaisuuksia animoitavista kentistä, objektin nopeudesta tai globaaleista arvoista. |
| `CVRCustomRenderTextureUpdater` | Päivittää Custom Render Texture -resurssin (CRT). |

Tyypin `CVRCustomRenderTextureUpdater` ominaisuus `updatePeriod : float` määrittää päivitysvälin sekunteina (`0` päivittää tekstuurin jokaisella ruudunpäivityksellä). Kaikki skriptit voivat lukea ominaisuuden. Sen arvon voi asettaa vain skriptin omaan sisältöön kuuluvassa komponentissa. Katso [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater).

### Vuorovaikutus [#interaction]

| Sidottu tyyppi | Kuvaus |
| --- | --- |
| `CVRInteractable` | Tekee objektista vuorovaikutteisen. `CustomTrigger()` käynnistää Custom Trigger -toiminnot ja `CustomTriggerAtIndex(int)` käynnistää yksittäisen toiminnon indeksin perusteella. |
| `CVRInteractableAction` | Yksittäinen sidottavissa oleva toiminto (`ActionRegister`, `ExecutionType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`). |
| `CVRInteractableActionData`, `CVRInteractableActionOperation` | Toiminnon operaation tyyppikohtaiset tiedot (`ActionType`). |
| `CVRToggleStatePointer`, `CVRToggleStateTrigger` | Vaihtovalinnan tilaa ohjaavat alueet. |
| `CVRAction` | Toiminnon merkintäkomponentti. |
| `CVRPointer` | Valikossa ja muussa vuorovaikutuksessa käytettävä osoitinkomponentti. |
| `Interactable` | Tyypin `CVRInteractable` kantatyyppi. Myös tyypillä `CVRInteractable` on seuraavat vain luettavat jäsenet. `IsHovering` ja `IsInteracting` ilmaisevat, osoittaako paikallinen pelaaja objektia tai pitääkö hän vuorovaikutuspainiketta painettuna sen kohdalla. `HoveringController` ja `InteractingController` palauttavat paikallisen pelaajan kyseiseen vuorovaikutukseen käyttämän [`ControllerRay`](./bindings#cvr)-säteen (tyhjän objektin, jos sädettä ei ole, joten tarkista ensin `IsHovering` tai `IsInteracting`). `HoveringControllers` ja `InteractingControllers` luettelevat kaikki vastaavat säteet. `IsInteractable` ilmaisee, toimiiko vuorovaikutuspainike objektissa ylipäätään, `CanInteract` ilmaisee, onko objekti juuri nyt käytettävissä, ja `AllowMultipleInteractions` ilmaisee, voiko useampi säde käyttää objektia samanaikaisesti (ei koskaan tyypin `CVRInteractable` kohdalla). `IsInteractableWithinRange(position)` ilmaisee, onko `position` riittävän lähellä objektin käyttöä varten. |

### Maailma ja instanssi [#world--instance]

| Sidottu tyyppi | Kuvaus |
| --- | --- |
| `CVRBuilderSpawnable` | Propin rekisteröinti maailmassa. |
| `CVRDataStore` | Maailman tietojen tallennuskomponentti. |
| `CVRDistanceConstrain`, `CVRDistanceLod`, `CVRDistanceLodGroup` | Etäisyyteen perustuvat rajoitteet ja tarkkuustasot (LOD). |
| `CVRMovementParent` | Määrittää Transformin, jonka mukana pelaaja liikkuu. |
| `CVRNavController` | Ohjaa tekoälyä navigointiverkon avulla. |
| `CVRObjectCatalogCategory`, `CVRObjectCatalogEntry`, `CVRObjectLibrary` | Maailman objektiluettelot ja objektikirjastot. |
| `CVRMirror` | Peilikomponentti. |
| `CVRPortalMarker` | Portaalin määränpään merkintä. |
| `CVRSkyboxManipulator` | Skyboxin ajonaikainen ohjaus. |
| `CVRCameraHelper` | Kameran näkökartion apukomponentti. |
| `CVRBlitter` | Piirtää tekstuurin RenderTexture-kohteeseen. |
| `CVRSharedPhysicsController` | Jaetun fysiikkaskenen ohjain. |
| `FluidVolume` | Alue, jossa voi uida. |
| `GravityZone` | Aluekohtainen painovoiman korvaaminen. |
| `GameInstanceController` | Instanssikohtainen ohjain. |
| `ScoreBoardController`, `ScoreBoardDisplayElementsTeam` | Tulostaulun käyttöliittymä. |
| `ControlPoint` | Pelin tavoitteena toimiva valtauspiste. |

### Haptiikka ja kasvonseuranta [#haptics--face-tracking]

| Sidottu tyyppi | Kuvaus |
| --- | --- |
| `CVRHapticZone`, `CVRHapticAreaChest` | Haptiikka-alueet. |
| `CVRFaceTracking` | Kasvonseurannan parametrien käyttö. |
| `CVRParticleSound` | Toistaa äänen hiukkasen törmätessä. |

Tyypillä `CVRFaceTracking` on komponentin tavallisten kenttien lisäksi seuraavat jäsenet. Kaikki skriptit voivat lukea niitä. Molempien `PauseBuiltIn`-ominaisuuksien arvon voi asettaa vain skriptin omaan sisältöön kuuluvassa komponentissa. Ominaisuuksien vaikutus kuvataan sivulla [CVR Face Tracking](/cck/components/cvr-face-tracking).

| Jäsen | Kuvaus |
| --- | --- |
| `PauseBuiltInBlinking : bool` | Luettavissa ja kirjoitettavissa. Ilmaisee, voiko komponentti keskeyttää pelin oman räpyttelyn, kun komponentti välittää silmän sulkemista kuvaavan ilmeen kohteeseen. |
| `PauseBuiltInGaze : bool` | Luettavissa ja kirjoitettavissa. Ilmaisee, voiko komponentti keskeyttää pelin omat silmänliikkeet, kun komponentti välittää katseen suuntaa kuvaavan ilmeen kohteeseen. |
| `AnySyncExpressions(components) : bool, bool, bool` | Staattinen metodi, jota kutsutaan muodossa `CCK.CVRFaceTracking.AnySyncExpressions`. Metodi tarvitsee C#-luettelon kasvonseurantakomponenteista, mutta Lua ei voi luoda sellaista. Metodilla `GetComponent` haettujen komponenttien välittäminen taulukkona aiheuttaa virheen. Metodi ei ole käytettävissä Luasta pelin nykyisessä buildissa. |

Jos skripti on kirjoitettu versiota 2026.4.0 edeltäville yökoonneille, poista viittaukset jäseniin `IsLocal`, `OverridesBlinking`, `OverridesGaze`, `SyncUpdatedEyeExpressions`, `SyncUpdatedMouthExpressions`, `AnyBlinkingOverride` ja `AnyGazeOverride`. Ne poistettiin ennen vakaata julkaisua.

### Taistelu ja vahinko [#combat--damage]

| Sidottu tyyppi | Kuvaus |
| --- | --- |
| `CombatSystem` | Maailman taistelusäännöt, jotka määrittävät paikallisen pelaajan terveyden, panssarin, suojakilven ja henkiin palaamisen. Katso [Combat System](/cck/components/combat-system). |
| `Damage`, `DamageHit` | Vahinkotapahtumat. |
| `Health`, `ObjectHealth` | Terveyspisteiden komponentit. |
| `GunController` | Ampuma-aseen ohjain. |
| `ForceApplicator` | Työntövoiman tai takaiskun lähde. |
| `PhysicsInfluencer` | Objektikohtainen vaikutus fysiikkaan. |

### Video [#video]

| Sidottu tyyppi | Kuvaus |
| --- | --- |
| `CVRVideoPlayer` | Vain maailmaskripteissä. Videosoittimen jäsenet `Play`, `Pause`, `Next`, `Previous`, `SetVideo`, `SetTime`, `IsPlaying`, `CurrentPlaylist`, `CurrentPlaylistVideo` ja `PlayerState`. |
| `CVRVideoPlayerPlaylist`, `CVRVideoPlayerPlaylistEntity` | Vain maailmaskripteissä. Soittolistat ja niiden merkinnät. |

### Varjostimet [#shaders]

| Sidottu tyyppi | Kuvaus |
| --- | --- |
| `PlayerMaterialParser` | Tulkitsee pelaajakohtaiset globaalit varjostinarvot. |

### Lua-komponentit ja skriptien resurssit [#scripting-bridge]

| Sidottu tyyppi | Kuvaus |
| --- | --- |
| `CVRBaseLuaBehaviour` | Kaikkien CVR:n Lua-komponenttien kantaluokka. Katso [Lua-komponentit](./lua-behaviour). |
| `CVRLuaClientBehaviour` | Propin tai avatarin peliasiakkaassa toimiva Lua-komponentti. |
| `CVRBaseLuaBehaviour.BoundObject` | Yksi Bound Objects -merkintä (nimi ja viite). |
| `CVRAssetInfo` | Resurssin juuriobjektin tiedot (`AssetType`, GUID-tunniste ja lähetystiedot). |

### CCK:n luettelotyypit [#cck-enums]

Moduuli sisältää myös CCK:n luettelotyypit, joten arvon voi ilmaista suoraan muodossa `CCK.PropPrivacy.owner` (toinen arvo on `CCK.PropPrivacy.everyone`). Luettelotyypit ovat `ActionRegister`, `ActionType`, `AnimatorType`, `AssetType`, `AttachmentType`, `AudioDataType`, `BodyMask`, `BoneType`, `CVRAvatarVisemeMode`, `CVRAvatarVoiceParent`, `ExecutionType`, `GripType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`, `PlayerState`, `PropPrivacy`, `ReferenceType`, `RespawnBehavior`, `SpawnableType`, `Tags`, `TaskType`, `TrackerType` ja `Type` (`CVRMaterialDriverTask.Type`).

### CCK-objektien luominen [#creating-cck-objects]

Useimpien CCK-tyyppien instanssit saadaan skenestä, mutta muutamia voi luoda suoraan Luasta.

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
| `RCC` | RCC:n päärajapinta. Sen luominen ja staattiset jäsenet toimivat vain maailmaskripteissä. |
| `RCC_CarControllerV3` | Ajoneuvon ohjain, jonka tietoihin kuuluvat kaasu, jarru, ohjaus, vaihde, ääniasetukset ja pyörävauriot. |
| `RCC_CarControllerV3.ConfigureVehicleSubsteps` | Fysiikan osa-askelten asetusten tietuerakenne. |
| `RCC_CarControllerV3.Gear` | Vaihdekohtaisen välityssuhteen tietuerakenne. |
| `RCC_Camera`, `RCC_CinematicCamera` | Ajoneuvon kamerarigit. |
| `RCC_Caliper`, `RCC_Exhaust`, `RCC_Light`, `RCC_Mirror` | Ajoneuvon ulkoasuun vaikuttavat osat. |
| `RCC_Core`, `RCC_Settings`, `RCC_Version`, `RCC_AssetPaths` | RCC:n globaali tila ja asetukset. |
| `RCC_FuelStation`, `RCC_RepairStation`, `RCC_Teleporter`, `RCC_Waypoint`, `RCC_SceneManager` | Maailmaan sijoitettavat ajoneuvojen käyttöä tukevat komponentit. |
| `RCC_Inputs` | Syötteiden tietuerakenne (kaasu, jarru, ohjaus, käsijarru ja kytkin). |

Moduulin luettelotyypit `AudioType`, `IndicatorsOn`, `WheelDamage` ja `WheelType` on kaikki määritelty tyypin `RCC_CarControllerV3` sisällä.
