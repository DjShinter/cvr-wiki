---
title: "CCK- en RCC-bindings"
description: "CCK-componenten en typen van Realistic Car Controller die je in ChilloutVR vanuit Lua kunt gebruiken via de modules CVR.CCK en RCC."
tags: [lua, api, bindings, cck]
source: "ABI.Scripting.CVRSTL.Common.Modules.CVR_CCKLuaModule (Assembly-CSharp.dll)"
sourceHash: "3e9728a02135"
---

Twee modules geven Lua toegang tot CCK-componenten en voertuigen. Met `require("CVR.CCK")` krijg je toegang tot 83 typen CCK-componenten, hun enums en een paar constructors. Met `require("RCC")` krijg je toegang tot 20 typen van Realistic Car Controller. Als je een ouder script omzet, houd er dan rekening mee dat `CVRAvatarPickupMarker`, `SpawnablePickupMarker` en `ControlPermission` van de videospeler in de huidige build van het spel niet meer beschikbaar zijn.

In het [bindingsoverzicht](./bindings) lees je hoe wrappers werken. In het [componentenoverzicht van de CCK](/cck/) staat wat elke component doet.

## `CVR.CCK`

```lua
CCK = require("CVR.CCK")
```

De module registreert 83 CCK-typen. In de tabellen staan ze gegroepeerd op functie.

### Avatars en pickupobjecten

| Type met wrapper | Overzicht |
| --- | --- |
| `CVRAvatar` | Component op het hoofdobject van de avatar. `voicePitch`, `voiceGain`, instellingen voor visemen, `CVRAvatarVisemeMode`, `CVRAvatarVoiceParent`. |
| `CVRAvatarAdvancedTaggingEntry` | Eén vermelding bij Advanced Tagging op een avatar, met een tagtype en tagmasker. |
| `CVRPickupObject` | Component voor pickupobjecten met `gripType`, `maximumGrabDistance`, `autoHold`, `disallowTheft`, `IsPickedUp`, `GrabbedBy`, `HeldBy`, `IsHeldByOther` en `IsGrabbedByMe`. |
| `CVRAttachment` | Bevestigt een object aan een bone of tracker via `AttachmentType`, `BoneType` en `TrackerType`. |
| `Pickupable`, `SnappingReference`, `CVRSnappingPoint` | Voor het oppakken en vastklikken van props. |

### Advanced Avatar Settings

| Type met wrapper | Overzicht |
| --- | --- |
| `CVRAdvancedAvatarSettingsPointer` | Instantie van een menupointer. |
| `CVRAdvancedAvatarSettingsTrigger` | Triggergebied voor AAS dat als doel voor de pointer dient. |

### Spawnables en netwerksynchronisatie

| Type met wrapper | Overzicht |
| --- | --- |
| `CVRSpawnable` | Component op het hoofdobject van de prop. `props`, `subSyncs`, metadata over het spawnen, `SpawnableType`, `PropPrivacy`. |
| `CVRSpawnableValue` | Eén gesynchroniseerde waarde op een spawnable. |
| `CVRSpawnableMenuValue` | Waarde van een spawnable die aan een menu is gekoppeld. Maak deze aan met `CCK.NewCVRSpawnableMenuValue()`. |
| `CVRSpawnableSubSync` | Onderliggende synchronisatie van een transform op een spawnable. Maak deze aan met `CCK.NewCVRSpawnableSubSync()`. |
| `CVRSpawnableTrigger` | Triggergebied op een spawnable. |
| `CVRObjectSync`, `CVRObjectSyncTask` | Algemene component voor netwerksynchronisatie van objecten en de taak die hem aanstuurt (`TaskType`). |
| `CVRParameterStream`, `CVRParameterStreamEntry` | Parameters voor netwerksynchronisatie (`ReferenceType`). |
| `CVRVariableBuffer` | Variabelenbuffer die scripts delen. |

### Drivers

| Type met wrapper | Overzicht |
| --- | --- |
| `AnimatorDriver`, `AnimatorDriverTask`, `CVRAnimatorDriver` | Sturen Animator-parameters aan vanuit bronnen in de CCK (`AnimatorType`). |
| `BodyControl`, `BodyControlTask` | Gebieden die lichaams-IK aan- of uitzetten (`BodyMask`). |
| `CVRAudioDriver`, `CVRAudioMaterialParser` | Sturen materialen aan op basis van audio (`AudioDataType`). |
| `CVRMaterialDriver`, `CVRMaterialDriverTask`, `CVRMaterialUpdater`, `CVRGlobalMaterialPropertyUpdater`, `CVRGlobalShaderUpdater` | Sturen materialen en shaders aan tijdens het uitvoeren (`Type`). |
| `CVRCustomRenderTextureUpdater` | Vernieuwt een CRT. |

:::note[Coming in public-nightly]
Sinds build 27128313 (2026-12-03) heeft de wrapper voor `CVRCustomRenderTextureUpdater` de eigenschap `updatePeriod : float`. Die bepaalt hoeveel seconden er tussen updates zitten (`0` werkt elk frame bij). Avatar-, prop- en wereldscripts kunnen de eigenschap uitlezen ongeacht de eigenaar van de component. Gebeurtenisscripts hebben geen leestoegang. Je kunt de eigenschap alleen instellen op een component binnen je eigen content (scope `SELF`). Zie [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater).
:::

### Interactie

| Type met wrapper | Overzicht |
| --- | --- |
| `CVRInteractable` | Markeert een object als interactable. `CustomTrigger()` voert de acties van de aangepaste trigger uit. Met `CustomTriggerAtIndex(int)` voer je één actie uit op basis van de index. |
| `CVRInteractableAction` | Eén actie die je kunt koppelen (`ActionRegister`, `ExecutionType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`). |
| `CVRInteractableActionData`, `CVRInteractableActionOperation` | Getypeerde payload voor de bewerking van een actie (`ActionType`). |
| `CVRToggleStatePointer`, `CVRToggleStateTrigger` | Gebieden voor schakelstanden. |
| `CVRAction` | Component die een actie markeert. |
| `CVRPointer` | Pointercomponent voor menu's en interacties. |
| `Interactable` | Basistype voor interactables uit `ABI_RC.Core.InteractionSystem.Base`. |

### Werelden en instanties

| Type met wrapper | Overzicht |
| --- | --- |
| `CVRBuilderSpawnable` | Registreert spawnables in een wereld. |
| `CVRDataStore` | Component voor gegevensopslag in een wereld. |
| `CVRDistanceConstrain`, `CVRDistanceLod`, `CVRDistanceLodGroup` | Beperkingen en LOD op basis van afstand. |
| `CVRMovementParent` | Laat spelers met een transform meebewegen. |
| `CVRNavController` | Stuurt AI-navigatie over de NavMesh aan. |
| `CVRObjectCatalogCategory`, `CVRObjectCatalogEntry`, `CVRObjectLibrary` | Catalogi en bibliotheken voor objecten in een wereld. |
| `CVRMirror` | Spiegelcomponent. |
| `CVRPortalMarker` | Markeert de bestemming van een portaal. |
| `CVRSkyboxManipulator` | Stuurt de skybox aan tijdens het uitvoeren. |
| `CVRCameraHelper` | Hulpfuncties voor het zichtvolume van een camera. |
| `CVRBlitter` | Voert blits uit met een RenderTexture. |
| `CVRSharedPhysicsController` | Bestuurt de gedeelde fysicascène. |
| `FluidVolume` | Vloeistofvolume waarin je kunt zwemmen. |
| `GravityZone` | Vervangt de zwaartekracht binnen een gebied. |
| `GameInstanceController` | Besturing per instantie. |
| `ScoreBoardController`, `ScoreBoardDisplayElementsTeam` | Interface van het scorebord. |
| `ControlPoint` | Veroveringspunt als speldoel. |

### Haptiek en gezichtstracking

| Type met wrapper | Overzicht |
| --- | --- |
| `CVRHapticZone`, `CVRHapticAreaChest` | Haptische zones. |
| `CVRFaceTracking` | Toegang tot parameters voor gezichtstracking. |
| `CVRParticleSound` | Speelt geluid af als een deeltje ergens tegenaan botst. |

:::note[Coming in public-nightly]
Sinds build 27075534 (2026-12-02) heeft de wrapper voor `CVRFaceTracking` de leden hieronder. Net als bij de bestaande eigenschappen hebben avatar-, prop- en wereldscripts leestoegang ongeacht de eigenaar van de component. Gebeurtenisscripts hebben geen leestoegang. De twee eigenschappen met `PauseBuiltIn` kun je alleen instellen op een component in je eigen content (scope `SELF`). De statische hulpfunctie is bereikbaar via `CCK.CVRFaceTracking`. Onder [CVR Face Tracking](/cck/components/cvr-face-tracking) lees je wat deze leden doen.

| Lid | Beschrijving |
| --- | --- |
| `PauseBuiltInBlinking : bool` | Lees- en schrijftoegang. Bepaalt of deze component het ingebouwde knipperen mag pauzeren wanneer die een expressie voor gesloten ogen koppelt. |
| `PauseBuiltInGaze : bool` | Lees- en schrijftoegang. Bepaalt of deze component de ingebouwde oogbewegingen mag pauzeren wanneer die een expressie voor de kijkrichting koppelt. |
| `AnySyncExpressions(components, out eyes, out mouth) : bool` | Statisch. Geeft true terug als minstens één actieve component in de lijst gezichtstracking aan heeft staan en tijdens de laatste lokale update de oogexpressies heeft verwerkt terwijl er gegevens voor oogtracking waren (met `FaceMesh` ingesteld en in de modus Unified Expressions), of mondexpressies heeft verwerkt terwijl er gegevens voor mondtracking waren (in beide modi). `eyes` en `mouth` geven aan welke verwerking plaatsvond. Kopieën van andere spelers tellen nooit mee. |

Build 27128313 (2026-12-03) verwijdert de overige leden die build 27075534 toevoegde, namelijk `IsLocal`, `OverridesBlinking`, `OverridesGaze`, `SyncUpdatedEyeExpressions`, `SyncUpdatedMouthExpressions` en de statische leden `AnyBlinkingOverride` en `AnyGazeOverride`. Als je script die leden op de eerdere nightly-build gebruikt, verwijder ze dan uit je script.
:::

### Gevechten en schade

| Type met wrapper | Overzicht |
| --- | --- |
| `CombatSystem` | Regels voor gevechten (`RespawnBehavior`). |
| `Damage`, `DamageHit` | Schadegebeurtenissen. |
| `Health`, `ObjectHealth` | Componenten voor gezondheidspunten. |
| `GunController` | Besturing van een vuurwapen. |
| `ForceApplicator` | Duwt objecten weg of stoot ze terug. |
| `PhysicsInfluencer` | Beïnvloedt de fysica per object. |

### Video

| Type met wrapper | Overzicht |
| --- | --- |
| `CVRVideoPlayer` | Videospeler met `Play`, `Pause`, `Next`, `Previous`, `SetVideo`, `SetTime`, `IsPlaying`, `CurrentPlaylist` en `CurrentPlaylistVideo` (`PlayerState`). |
| `CVRVideoPlayerPlaylist`, `CVRVideoPlayerPlaylistEntity` | Afspelen van afspeellijsten. |

### Shaders

| Type met wrapper | Overzicht |
| --- | --- |
| `PlayerMaterialParser` | Leest waarden van globale shadereigenschappen per speler uit. |

### Koppeling met Lua-scripts

| Type met wrapper | Overzicht |
| --- | --- |
| `CVRBaseLuaBehaviour` | Basisklasse voor elk Lua-gedrag in CVR. Zie [Lua Behaviour](./lua-behaviour). |
| `CVRLuaClientBehaviour` | Lua-gedrag dat op de client draait voor props en avatars. |
| `CVRBaseLuaBehaviour.BoundObject` | Struct voor één rij in `BoundObjects`, met naam en referentie. |
| `CVRAssetInfo` | `AssetType`, GUID en uploadinformatie op het hoofdobject van de asset. |

### Enums van de CCK-module (zonder wrapperinstantie)

`CVR_CCKLuaModule` registreert deze enums met `UserData.CreateStatic`. Je kunt dus rechtstreeks `CCK.PropPrivacy.Private` schrijven. De geregistreerde enums zijn `ActionRegister`, `ActionType`, `AnimatorType`, `AssetType`, `AttachmentType`, `AudioDataType`, `BodyMask`, `BoneType`, `CVRAvatarVisemeMode`, `CVRAvatarVoiceParent`, `ExecutionType`, `GripType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`, `PlayerState`, `PropPrivacy`, `ReferenceType`, `RespawnBehavior`, `SpawnableType`, `Tags`, `TaskType`, `TrackerType`, `Type` (`CVRMaterialDriverTask.Type`).

### Constructors van de CCK-module

De meeste CCK-typen haal je uit de scène. Een paar kun je vanuit Lua aanmaken.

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

| Type met wrapper | Overzicht |
| --- | --- |
| `RCC` | Centraal toegangspunt. |
| `RCC_CarControllerV3` | Voertuigbesturing, met gas, rem, stuur, versnelling, audio-instellingen en wielschade. |
| `RCC_CarControllerV3.ConfigureVehicleSubsteps` | Struct met instellingen voor deelstappen van de fysicasimulatie. |
| `RCC_CarControllerV3.Gear` | Struct voor de overbrengingsverhouding per versnelling. |
| `RCC_Camera`, `RCC_CinematicCamera` | Cameraopstellingen voor voertuigen. |
| `RCC_Caliper`, `RCC_Exhaust`, `RCC_Light`, `RCC_Mirror` | Visuele onderdelen van voertuigen. |
| `RCC_Core`, `RCC_Settings`, `RCC_Version`, `RCC_AssetPaths` | Globale toestand en instellingen van RCC. |
| `RCC_FuelStation`, `RCC_RepairStation`, `RCC_Teleporter`, `RCC_Waypoint`, `RCC_SceneManager` | Voorzieningen voor voertuigen die je in een wereld plaatst. |
| `RCC_Inputs` | Struct voor invoer van gas, rem, stuur, handrem en koppeling. |

De enums van deze module zijn `AudioType`, `IndicatorsOn`, `WheelDamage` en `WheelType`. Ze staan allemaal onder `RCC_CarControllerV3`.
