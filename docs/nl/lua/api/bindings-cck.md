---
title: "CCK- en RCC-bindings"
description: "Overzicht van de CCK-componenten en typen van Realistic Car Controller die in ChilloutVR via de Lua-modules CVR.CCK en RCC beschikbaar zijn."
tags: [lua, api, bindings, cck]
source: "ABI.Scripting.CVRSTL.Common.Modules.CVR_CCKLuaModule (Assembly-CSharp.dll)"
sourceHash: "3e9728a02135"
---

Lua krijgt toegang tot CCK-componenten en voertuigen via twee modules. De aanroep `require("CVR.CCK")` maakt 83 typen CCK-componenten beschikbaar, samen met hun enums en enkele constructors, terwijl `require("RCC")` toegang geeft tot 20 typen van Realistic Car Controller. Houd bij het overzetten van oudere scripts rekening met het vervallen van `CVRAvatarPickupMarker`, `SpawnablePickupMarker` en `ControlPermission` van de videospeler in de huidige build.

Het [bindingsoverzicht](./bindings) legt uit hoe wrappers werken. Wat elke component doet, staat op de [CCK-componentpagina's](/cck/).

## `CVR.CCK` [#cvrcck]

```lua
CCK = require("CVR.CCK")
```

De tabellen groeperen de 83 CCK-typen die deze module registreert naar functie.

### Avatars en pickupobjecten [#avatar--pickup]

| Type met wrapper | Overzicht |
| --- | --- |
| `CVRAvatar` | Component op het hoofdobject van de avatar, met `voicePitch`, `voiceGain`, instellingen voor visemen, `CVRAvatarVisemeMode` en `CVRAvatarVoiceParent`. |
| `CVRAvatarAdvancedTaggingEntry` | Een afzonderlijk item onder Advanced Tagging op een avatar, bestaande uit een tagtype en een tagmasker. |
| `CVRPickupObject` | Maakt een object oppakbaar en geeft toegang tot `gripType`, `maximumGrabDistance`, `autoHold`, `disallowTheft`, `IsPickedUp`, `GrabbedBy`, `HeldBy`, `IsHeldByOther` en `IsGrabbedByMe`. |
| `CVRAttachment` | Bevestigt een object aan een bone of tracker, met instellingen voor `AttachmentType`, `BoneType` en `TrackerType`. |
| `Pickupable`, `SnappingReference`, `CVRSnappingPoint` | Ondersteuning voor props die spelers kunnen oppakken of vastklikken. |

### Advanced Avatar Settings [#advanced-avatar-settings]

| Type met wrapper | Overzicht |
| --- | --- |
| `CVRAdvancedAvatarSettingsPointer` | Een afzonderlijke pointer voor het AAS-menu. |
| `CVRAdvancedAvatarSettingsTrigger` | AAS-triggergebied waarop de pointer kan worden gericht. |

### Spawnables en netwerksynchronisatie [#spawnable--networked-state]

| Type met wrapper | Overzicht |
| --- | --- |
| `CVRSpawnable` | Component op het hoofdobject van de prop, met `props`, `subSyncs`, gegevens over het spawnen, `SpawnableType` en `PropPrivacy`. |
| `CVRSpawnableValue` | Een afzonderlijke waarde die de spawnable synchroniseert. |
| `CVRSpawnableMenuValue` | Waarde van een spawnable met een menukoppeling. Gebruik `CCK.NewCVRSpawnableMenuValue()` om de waarde aan te maken. |
| `CVRSpawnableSubSync` | Synchronisatie van een onderliggende Transform van een spawnable. Gebruik `CCK.NewCVRSpawnableSubSync()` om deze synchronisatie aan te maken. |
| `CVRSpawnableTrigger` | Triggergebied dat bij een spawnable hoort. |
| `CVRObjectSync`, `CVRObjectSyncTask` | Algemene objectcomponent voor netwerksynchronisatie, met de taak die de synchronisatie aanstuurt (`TaskType`). |
| `CVRParameterStream`, `CVRParameterStreamEntry` | Parameters die via een stream over het netwerk lopen (`ReferenceType`). |
| `CVRVariableBuffer` | Gedeelde variabelenbuffer voor meerdere scripts. |

### Drivers [#drivers]

| Type met wrapper | Overzicht |
| --- | --- |
| `AnimatorDriver`, `AnimatorDriverTask`, `CVRAnimatorDriver` | Stellen Animator-parameters in op basis van bronnen uit de CCK (`AnimatorType`). |
| `BodyControl`, `BodyControlTask` | Gebieden waar IK voor het lichaam wordt in- of uitgeschakeld (`BodyMask`). |
| `CVRAudioDriver`, `CVRAudioMaterialParser` | Gebruiken audiogegevens om materialen aan te sturen (`AudioDataType`). |
| `CVRMaterialDriver`, `CVRMaterialDriverTask`, `CVRMaterialUpdater`, `CVRGlobalMaterialPropertyUpdater`, `CVRGlobalShaderUpdater` | Aansturing van materialen en shaders tijdens het uitvoeren (`Type`). |
| `CVRCustomRenderTextureUpdater` | Werkt een Custom Render Texture (CRT) bij. |

:::note[Vooruitblik op public-nightly]
Sinds build 27128313 (2026-12-03) heeft de wrapper voor `CVRCustomRenderTextureUpdater` een eigenschap `updatePeriod : float` die het aantal seconden tussen twee updates bepaalt. Bij `0` volgt elk frame een update. Avatar-, prop- en wereldscripts mogen de waarde uitlezen ongeacht wie de component bezit. Gebeurtenisscripts hebben geen leestoegang. Een script kan de waarde alleen instellen op een component binnen de eigen content (scope `SELF`). Zie [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater).
:::

### Interactie [#interaction]

| Type met wrapper | Overzicht |
| --- | --- |
| `CVRInteractable` | Markeert een object als interactable. `CustomTrigger()` voert de acties van de aangepaste trigger uit, terwijl `CustomTriggerAtIndex(int)` alleen de actie op de opgegeven index uitvoert. |
| `CVRInteractableAction` | Een afzonderlijke actie die aan een interactie kan worden gekoppeld (`ActionRegister`, `ExecutionType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`). |
| `CVRInteractableActionData`, `CVRInteractableActionOperation` | Getypeerde payload voor de bewerking die bij een actie hoort (`ActionType`). |
| `CVRToggleStatePointer`, `CVRToggleStateTrigger` | Zones voor het schakelen tussen standen. |
| `CVRAction` | Markeert een actie. |
| `CVRPointer` | Component voor een pointer waarmee menu's en interacties worden bediend. |
| `Interactable` | Basistype uit `ABI_RC.Core.InteractionSystem.Base` waarvan interactables zijn afgeleid. |

### Werelden en instanties [#world--instance]

| Type met wrapper | Overzicht |
| --- | --- |
| `CVRBuilderSpawnable` | Registreert spawnables vanuit de wereld. |
| `CVRDataStore` | Slaat wereldgegevens op. |
| `CVRDistanceConstrain`, `CVRDistanceLod`, `CVRDistanceLodGroup` | Beperkingen en detailniveaus (LOD) die afhangen van de afstand. |
| `CVRMovementParent` | Stelt een Transform in waarmee spelers meebewegen. |
| `CVRNavController` | Stuurt de navigatie van AI over de NavMesh aan. |
| `CVRObjectCatalogCategory`, `CVRObjectCatalogEntry`, `CVRObjectLibrary` | Objectcatalogi en objectbibliotheken voor werelden. |
| `CVRMirror` | Component voor spiegels. |
| `CVRPortalMarker` | Markeert waar een portaal naartoe leidt. |
| `CVRSkyboxManipulator` | Aansturing van de skybox tijdens het uitvoeren. |
| `CVRCameraHelper` | Ondersteuning voor het zichtvolume van een camera. |
| `CVRBlitter` | Voert blits uit met een rendertextuur. |
| `CVRSharedPhysicsController` | Regelt de gedeelde fysicascène. |
| `FluidVolume` | Vloeistofvolume waarin spelers kunnen zwemmen. |
| `GravityZone` | Stelt een afwijkende zwaartekracht in voor een gebied. |
| `GameInstanceController` | Controller voor een afzonderlijke instantie. |
| `ScoreBoardController`, `ScoreBoardDisplayElementsTeam` | Grafische interface van het scorebord. |
| `ControlPoint` | Een punt dat spelers als speldoel kunnen veroveren. |

### Haptiek en gezichtstracking [#haptics--face-tracking]

| Type met wrapper | Overzicht |
| --- | --- |
| `CVRHapticZone`, `CVRHapticAreaChest` | Componenten voor haptische zones. |
| `CVRFaceTracking` | Maakt de parameters voor gezichtstracking toegankelijk. |
| `CVRParticleSound` | Speelt bij een deeltjesbotsing een geluid af. |

:::note[Vooruitblik op public-nightly]
Build 27075534 (2026-12-02) voegt de onderstaande API-elementen toe aan de wrapper voor `CVRFaceTracking`. Net als bij de bestaande eigenschappen hebben avatar-, prop- en wereldscripts leestoegang ongeacht wie de component bezit. Gebeurtenisscripts hebben geen leestoegang. Een script kan de twee eigenschappen met `PauseBuiltIn` alleen instellen op een component binnen de eigen content (scope `SELF`). De statische hulpfunctie is beschikbaar via `CCK.CVRFaceTracking`. De werking van de nieuwe API-elementen staat beschreven bij [CVR Face Tracking](/cck/components/cvr-face-tracking).

| API-element | Beschrijving |
| --- | --- |
| `PauseBuiltInBlinking : bool` | Met lees- en schrijftoegang. Deze eigenschap bepaalt of de component het ingebouwde knippergedrag mag onderbreken wanneer die een expressie voor gesloten ogen koppelt. |
| `PauseBuiltInGaze : bool` | Met lees- en schrijftoegang. Deze eigenschap bepaalt of de component de ingebouwde oogbewegingen mag onderbreken wanneer die een expressie voor de kijkrichting koppelt. |
| `AnySyncExpressions(components, out eyes, out mouth) : bool` | Deze statische functie geeft true terug als minstens één actieve component in de lijst gezichtstracking aan heeft en bij de laatste lokale update oogexpressies of mondexpressies heeft verwerkt. Oogexpressies tellen mee als `FaceMesh` is ingesteld, de modus Unified Expressions actief is en er gegevens voor oogtracking beschikbaar waren. Mondexpressies tellen in beide modi mee als er gegevens voor mondtracking beschikbaar waren. `eyes` en `mouth` geven aan welke expressies zijn verwerkt. Kopieën van componenten van andere clients tellen nooit mee. |

In build 27128313 (2026-12-03) vervallen de overige API-elementen die build 27075534 toevoegde. Het gaat om `IsLocal`, `OverridesBlinking`, `OverridesGaze`, `SyncUpdatedEyeExpressions`, `SyncUpdatedMouthExpressions` en de statische API-elementen `AnyBlinkingOverride` en `AnyGazeOverride`. Verwijder deze verwijzingen uit scripts die de API-elementen in de eerdere nightly-build gebruiken.
:::

### Gevechten en schade [#combat--damage]

| Type met wrapper | Overzicht |
| --- | --- |
| `CombatSystem` | Legt de gevechtsregels vast (`RespawnBehavior`). |
| `Damage`, `DamageHit` | Gebeurtenissen voor toegebrachte schade. |
| `Health`, `ObjectHealth` | Componenten die gezondheidspunten bijhouden. |
| `GunController` | Stuurt een vuurwapen aan. |
| `ForceApplicator` | Oefent kracht uit om objecten weg te duwen of terug te stoten. |
| `PhysicsInfluencer` | Past de fysica van een afzonderlijk object aan. |

### Video [#video]

| Type met wrapper | Overzicht |
| --- | --- |
| `CVRVideoPlayer` | API van de videospeler, met `Play`, `Pause`, `Next`, `Previous`, `SetVideo`, `SetTime`, `IsPlaying`, `CurrentPlaylist` en `CurrentPlaylistVideo` (`PlayerState`). |
| `CVRVideoPlayerPlaylist`, `CVRVideoPlayerPlaylistEntity` | Ondersteuning voor het afspelen van video's uit afspeellijsten. |

### Shaders [#shaders]

| Type met wrapper | Overzicht |
| --- | --- |
| `PlayerMaterialParser` | Leest per speler de waarden van globale shadereigenschappen uit. |

### Koppeling met Lua-scripts [#scripting-bridge]

| Type met wrapper | Overzicht |
| --- | --- |
| `CVRBaseLuaBehaviour` | Basisklasse voor alle Lua Behaviour-componenten in ChilloutVR. Zie [Lua Behaviour](./lua-behaviour). |
| `CVRLuaClientBehaviour` | Voert Lua-scripts op props en avatars uit op de client. |
| `CVRBaseLuaBehaviour.BoundObject` | Struct met de naam en referentie van één rij in `BoundObjects`. |
| `CVRAssetInfo` | `AssetType`, GUID en gegevens over de upload op het hoofdobject van de asset. |

### Enums van de CCK-module (zonder wrapperinstantie) [#cck-module-enums-accessed-without-a-wrapper-instance]

`CVR_CCKLuaModule` gebruikt `UserData.CreateStatic` om deze enums te registreren, zodat waarden zoals `CCK.PropPrivacy.Private` rechtstreeks beschikbaar zijn. De module registreert `ActionRegister`, `ActionType`, `AnimatorType`, `AssetType`, `AttachmentType`, `AudioDataType`, `BodyMask`, `BoneType`, `CVRAvatarVisemeMode`, `CVRAvatarVoiceParent`, `ExecutionType`, `GripType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`, `PlayerState`, `PropPrivacy`, `ReferenceType`, `RespawnBehavior`, `SpawnableType`, `Tags`, `TaskType`, `TrackerType` en `Type` (`CVRMaterialDriverTask.Type`).

### Constructors van de CCK-module [#cck-module-constructors]

Voor de meeste CCK-typen komen de instanties uit de scène. Met de volgende constructors kan Lua voor enkele typen zelf een instantie aanmaken.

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

| Type met wrapper | Overzicht |
| --- | --- |
| `RCC` | Centraal toegangspunt voor de voertuig-API. |
| `RCC_CarControllerV3` | Voertuigcontroller voor gas geven, remmen, sturen en schakelen, met audio-instellingen en wielschade. |
| `RCC_CarControllerV3.ConfigureVehicleSubsteps` | Struct voor het instellen van de deelstappen van de fysicasimulatie. |
| `RCC_CarControllerV3.Gear` | Struct met de overbrengingsverhouding voor één versnelling. |
| `RCC_Camera`, `RCC_CinematicCamera` | Camerarigs voor voertuigen. |
| `RCC_Caliper`, `RCC_Exhaust`, `RCC_Light`, `RCC_Mirror` | Onderdelen voor het uiterlijk van voertuigen. |
| `RCC_Core`, `RCC_Settings`, `RCC_Version`, `RCC_AssetPaths` | Toestand en instellingen voor RCC als geheel. |
| `RCC_FuelStation`, `RCC_RepairStation`, `RCC_Teleporter`, `RCC_Waypoint`, `RCC_SceneManager` | Ondersteunende voertuigcomponenten voor plaatsing in een wereld. |
| `RCC_Inputs` | Struct met de invoer voor gas, remmen, sturen, handrem en koppeling. |

De module bevat de enums `AudioType`, `IndicatorsOn`, `WheelDamage` en `WheelType`, die alle vier onder `RCC_CarControllerV3` vallen.
