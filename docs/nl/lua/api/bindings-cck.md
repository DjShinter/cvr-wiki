---
title: "CCK- en RCC-bindings"
description: "CCK-componenten en typen van Realistic Car Controller die in ChilloutVR beschikbaar zijn voor Lua via de modules CVR.CCK en RCC."
tags: [lua, api, bindings, cck]
source: "ABI.Scripting.CVRSTL.Common.Modules.CVR_CCKLuaModule (Assembly-CSharp.dll)"
sourceHash: "8c5786ddcee1"
---

Twee modules geven Lua toegang tot CCK-componenten en voertuigen. Via `require("CVR.CCK")` zijn 83 CCK-componenttypen beschikbaar, samen met hun enums en enkele constructors. Via `require("RCC")` zijn 20 typen van Realistic Car Controller beschikbaar. Houd bij het overzetten van oudere scripts rekening met het vervallen van `CVRAvatarPickupMarker`, `SpawnablePickupMarker` en `ControlPermission` van de videospeler in de huidige build van het spel.

De tabellen geven per type een overzicht van de API. Het [bindingsoverzicht](./bindings) legt uit hoe Unity- en CCK-typen in Lua werken. De werking van de componenten zelf staat op de [CCK-componentpagina's](/cck/). Een script kan elke bereikbare component uitlezen. Voor het instellen van velden en het aanroepen van de meeste methoden moet de component zich binnen de eigen content bevinden. Sommige methoden werken ongeacht de eigenaar van de component, bijvoorbeeld `CVRSpawnable.SetValue`, de meeste methoden van `CVRPickupObject` (`ForcePickup`, `ForceRelease`, `ResetLocation`, `SetAutoHold`, de respawnsetters, `UseDown` en `UseUp`), `CVRAttachment.DeAttach`, de methoden voor het toebrengen van schade op `Health`, `ObjectHealth` en `CombatSystem`, `CVRAudioDriver.PlaySound` en `CallGlobalFunction`, `Crash` en `Destroy` op een `CVRLuaClientBehaviour`. Scripts op andere content kunnen deze methoden ook op props van anderen aanroepen. Zorg er daarom voor dat een prop blijft werken wanneer een van deze methoden van buitenaf wordt aangeroepen.

## `CVR.CCK` [#cvrcck]

```lua
CCK = require("CVR.CCK")
```

De module bevat 83 CCK-typen, hieronder gegroepeerd naar functie. Enkele typen werken uitsluitend in wereldscripts: `CVRVideoPlayer` en de bijbehorende afspeellijsten, en `CVRVariableBuffer`.

### Avatars en pickupobjecten [#avatar--pickup]

| Type | Overzicht |
| --- | --- |
| `CVRAvatar` | Component op het hoofdobject van de avatar met `viewPosition`, `voicePosition`, `voiceParent`, `useVisemeLipsync`, `visemeMode`, instellingen voor knippergedrag en oogbewegingen, `WornByMe`, `WornByFriend`, `GetViewWorldPosition`, `GetVoiceWorldPosition`. |
| `CVRAvatarAdvancedTaggingEntry` | Eén item onder Advanced Tagging van een avatar (tagtype en tagmasker). |
| `CVRPickupObject` | Component voor pickupobjecten met `gripType`, `maximumGrabDistance`, `autoHold`, `disallowTheft`, `IsPickedUp`, `GrabbedBy`, `HeldBy`, `IsHeldByOther`, `IsGrabbedByMe`, `ControllerRay`. |
| `CVRAttachment` | Bevestigt een object aan een bone of tracker via `attachmentType`, `boneType`, `trackerType`, `IsAttached`, `Attach`, `DeAttach`. |
| `Pickupable`, `SnappingReference`, `CVRSnappingPoint` | Ondersteuning voor het oppakken en vastklikken van props. |

### Advanced Avatar Settings [#advanced-avatar-settings]

| Type | Overzicht |
| --- | --- |
| `CVRAdvancedAvatarSettingsPointer` | Instantie van een menupointer. |
| `CVRAdvancedAvatarSettingsTrigger` | Triggergebied voor AAS waarop de pointer kan worden gericht. |

### Spawnables en netwerksynchronisatie [#spawnable--networked-state]

| Type | Overzicht |
| --- | --- |
| `CVRSpawnable` | Component op het hoofdobject van de prop met `syncValues`, `subSyncs`, `SetValue`, `IsMine`, `SpawnedByMe`, `ownerId`, `propPrivacy`, `spawnableType`, `Delete`. Een aanroep van `Delete()` op een eigen prop verwijdert de prop voor iedereen als de aanroep afkomstig is van de client van de speler die de prop heeft gespawnd. Op andere clients wordt de prop alleen lokaal verborgen. `ForceUpdate` en `SetSyncTickRate` bestaan nog zodat oudere scripts kunnen laden, maar hebben geen effect. |
| `CVRSpawnableValue` | Eén gesynchroniseerde waarde van een spawnable. |
| `CVRSpawnableMenuValue` | Waarde van een spawnable met een menukoppeling (aangemaakt via `CCK.NewCVRSpawnableMenuValue()`). |
| `CVRSpawnableSubSync` | Synchronisatie van een onderliggende Transform van een spawnable (aangemaakt via `CCK.NewCVRSpawnableSubSync()`). |
| `CVRSpawnableTrigger` | Triggergebied van een spawnable. |
| `CVRObjectSync`, `CVRObjectSyncTask` | Synchroniseert de positie, rotatie, actieve toestand en de speler die een wereldobject vasthoudt voor iedereen in de instantie. Zie [CVR Object Sync](/cck/components/cvr-object-sync). |
| `CVRParameterStream`, `CVRParameterStreamEntry` | Geeft spelwaarden zoals tijd, invoer of tracking door aan Animator-parameters, variabelenbuffers of synchronisatiewaarden. Zie [CVR Parameter Stream](/cck/components/cvr-parameter-stream). |
| `CVRVariableBuffer` | Een floatwaarde die andere CCK-componenten kunnen uitlezen en aansturen via `value`, `defaultValue`, `SetValue`. Alleen in wereldscripts. |

### Drivers [#drivers]

| Type | Overzicht |
| --- | --- |
| `AnimatorDriver`, `AnimatorDriverTask`, `CVRAnimatorDriver` | Het state behaviour `AnimatorDriver` stelt Animator-parameters in bij het betreden of verlaten van een toestand. `CVRAnimatorDriver` kopieert waarden uit geanimeerde slots naar parameters van andere Animators. Zie [Animator Driver](/cck/state-behaviours/animator-driver) en [CVR Animator Driver](/cck/components/cvr-animator-driver). |
| `BodyControl`, `BodyControlTask` | State behaviour dat de IK van de lokale speler voor een lichaamsdeel aan- of uitzet. Zie [BodyControl](/cck/state-behaviours/body-control). |
| `CVRAudioDriver`, `CVRAudioMaterialParser` | `CVRAudioDriver` wisselt tussen clips op een AudioSource (`PlaySound`, `PlayNext`, `PlayPrev`). `CVRAudioMaterialParser` kopieert audiogegevens naar shaderparameters. |
| `CVRMaterialDriver`, `CVRMaterialDriverTask`, `CVRMaterialUpdater`, `CVRGlobalMaterialPropertyUpdater`, `CVRGlobalShaderUpdater` | Stellen materiaal- en shadereigenschappen in op basis van geanimeerde slots, de snelheid van het object of globale waarden. |
| `CVRCustomRenderTextureUpdater` | Werkt een Custom Render Texture (CRT) bij. |

`CVRCustomRenderTextureUpdater` heeft de eigenschap `updatePeriod : float`, die het aantal seconden tussen updates bepaalt (bij `0` volgt elk frame een update). Elk script kan de eigenschap uitlezen. Een script kan de waarde alleen instellen op een component binnen de eigen content. Zie [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater).

### Interactie [#interaction]

| Type | Overzicht |
| --- | --- |
| `CVRInteractable` | Maakt een object interactief. `CustomTrigger()` voert de acties van de aangepaste trigger uit en `CustomTriggerAtIndex(int)` voert één actie uit op basis van de index. |
| `CVRInteractableAction` | Eén actie die aan een interactie kan worden gekoppeld (`ActionRegister`, `ExecutionType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`). |
| `CVRInteractableActionData`, `CVRInteractableActionOperation` | Getypeerde payload met de bewerking van een actie (`ActionType`). |
| `CVRToggleStatePointer`, `CVRToggleStateTrigger` | Gebieden voor het wijzigen van de schakelstand. |
| `CVRAction` | Component die een actie markeert. |
| `CVRPointer` | Pointercomponent voor menu's en interacties. |
| `Interactable` | Het basistype van `CVRInteractable`, dus ook een `CVRInteractable` heeft deze alleen-lezen API-elementen. `IsHovering` en `IsInteracting` geven aan of de lokale speler het object aanwijst of de interactieknop erop ingedrukt houdt. `HoveringController` en `InteractingController` geven de [`ControllerRay`](./bindings#cvr) van de lokale speler die dat doet (een leeg object als er geen is, controleer dus eerst `IsHovering` of `IsInteracting`). `HoveringControllers` en `InteractingControllers` geven een lijst van alle betreffende stralen. `IsInteractable` geeft aan of de interactieknop überhaupt werkt op het object, `CanInteract` of het momenteel beschikbaar is voor interactie, `AllowMultipleInteractions` of meerdere stralen het tegelijk kunnen gebruiken (nooit bij een `CVRInteractable`) en `IsInteractableWithinRange(position)` of `position` dichtbij genoeg is voor interactie. |

### Werelden en instanties [#world--instance]

| Type | Overzicht |
| --- | --- |
| `CVRBuilderSpawnable` | Registreert spawnables vanuit de wereld. |
| `CVRDataStore` | Component voor opslag van wereldgegevens. |
| `CVRDistanceConstrain`, `CVRDistanceLod`, `CVRDistanceLodGroup` | Beperkingen en detailniveaus (LOD) op basis van afstand. |
| `CVRMovementParent` | Maakt van een Transform een object waarmee spelers meebewegen. |
| `CVRNavController` | Stuurt AI-navigatie over de NavMesh aan. |
| `CVRObjectCatalogCategory`, `CVRObjectCatalogEntry`, `CVRObjectLibrary` | Objectcatalogi en objectbibliotheken voor werelden. |
| `CVRMirror` | Spiegelcomponent. |
| `CVRPortalMarker` | Markeert de bestemming van een portaal. |
| `CVRSkyboxManipulator` | Aansturing van de skybox tijdens het uitvoeren. |
| `CVRCameraHelper` | Hulpmiddel voor het zichtvolume van een camera. |
| `CVRBlitter` | Voert blits uit met een RenderTexture. |
| `CVRSharedPhysicsController` | Controller voor een gedeelde fysicascène. |
| `FluidVolume` | Volume waarin spelers kunnen zwemmen. |
| `GravityZone` | Stelt een afwijkende zwaartekracht in voor een gebied. |
| `GameInstanceController` | Controller per instantie. |
| `ScoreBoardController`, `ScoreBoardDisplayElementsTeam` | Interface van het scorebord. |
| `ControlPoint` | Een punt dat spelers als speldoel kunnen veroveren. |

### Haptiek en gezichtstracking [#haptics--face-tracking]

| Type | Overzicht |
| --- | --- |
| `CVRHapticZone`, `CVRHapticAreaChest` | Haptische zones. |
| `CVRFaceTracking` | Toegang tot parameters voor gezichtstracking. |
| `CVRParticleSound` | Speelt een geluid af bij een deeltjesbotsing. |

Naast de gewone componentvelden heeft `CVRFaceTracking` de onderstaande API-elementen. Elk script kan ze uitlezen. De twee eigenschappen met `PauseBuiltIn` zijn alleen instelbaar op een component binnen de eigen content. Zie [CVR Face Tracking](/cck/components/cvr-face-tracking) voor hun functie.

| API-element | Beschrijving |
| --- | --- |
| `PauseBuiltInBlinking : bool` | Met lees- en schrijftoegang. Bepaalt of de component het ingebouwde knippergedrag mag onderbreken bij het koppelen van een expressie voor gesloten ogen. |
| `PauseBuiltInGaze : bool` | Met lees- en schrijftoegang. Bepaalt of de component de ingebouwde oogbewegingen mag onderbreken bij het koppelen van een expressie voor de kijkrichting. |
| `AnySyncExpressions(components) : bool, bool, bool` | Statische methode, beschikbaar via `CCK.CVRFaceTracking.AnySyncExpressions`. De methode vereist een C#-lijst met componenten voor gezichtstracking, die Lua niet kan aanmaken. Een tabel met componenten die via `GetComponent` zijn opgehaald, leidt bij de aanroep tot een fout. Deze hulpfunctie is in de huidige build van het spel vanuit Lua niet bruikbaar. |

Verwijder bij scripts voor nightly-builds van vóór 2026.4.0 de verwijzingen naar `IsLocal`, `OverridesBlinking`, `OverridesGaze`, `SyncUpdatedEyeExpressions`, `SyncUpdatedMouthExpressions`, `AnyBlinkingOverride` en `AnyGazeOverride`. Deze API-elementen zijn vóór de stabiele release weer verwijderd.

### Gevechten en schade [#combat--damage]

| Type | Overzicht |
| --- | --- |
| `CombatSystem` | De gevechtsregels van de wereld, waaronder gezondheid, pantser, schild en respawn van de lokale speler. Zie [Combat System](/cck/components/combat-system). |
| `Damage`, `DamageHit` | Gebeurtenissen voor toegebrachte schade. |
| `Health`, `ObjectHealth` | Componenten voor gezondheidspunten. |
| `GunController` | Controller voor vuurwapens. |
| `ForceApplicator` | Bron van kracht om objecten weg te duwen of terug te stoten. |
| `PhysicsInfluencer` | Beïnvloedt de fysica per object. |

### Video [#video]

| Type | Overzicht |
| --- | --- |
| `CVRVideoPlayer` | Alleen in wereldscripts. Videospeler met `Play`, `Pause`, `Next`, `Previous`, `SetVideo`, `SetTime`, `IsPlaying`, `CurrentPlaylist`, `CurrentPlaylistVideo`, `PlayerState`. |
| `CVRVideoPlayerPlaylist`, `CVRVideoPlayerPlaylistEntity` | Alleen in wereldscripts. Afspeellijsten en de bijbehorende items. |

### Shaders [#shaders]

| Type | Overzicht |
| --- | --- |
| `PlayerMaterialParser` | Leest globale shaderwaarden per speler uit. |

### Koppeling met Lua-scripts [#scripting-bridge]

| Type | Overzicht |
| --- | --- |
| `CVRBaseLuaBehaviour` | Basisklasse voor elke Lua Behaviour in ChilloutVR. Zie [Lua Behaviour](./lua-behaviour). |
| `CVRLuaClientBehaviour` | Lua-scriptinstantie op de client voor props en avatars. |
| `CVRBaseLuaBehaviour.BoundObject` | Eén item onder Bound Objects (naam en referentie). |
| `CVRAssetInfo` | `AssetType`, GUID en uploadgegevens op het hoofdobject van de asset. |

### CCK-enums [#cck-enums]

De module bevat ook de CCK-enums, waardoor bijvoorbeeld `CCK.PropPrivacy.owner` rechtstreeks beschikbaar is (de andere waarde is `CCK.PropPrivacy.everyone`). Het gaat om de enums `ActionRegister`, `ActionType`, `AnimatorType`, `AssetType`, `AttachmentType`, `AudioDataType`, `BodyMask`, `BoneType`, `CVRAvatarVisemeMode`, `CVRAvatarVoiceParent`, `ExecutionType`, `GripType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`, `PlayerState`, `PropPrivacy`, `ReferenceType`, `RespawnBehavior`, `SpawnableType`, `Tags`, `TaskType`, `TrackerType`, `Type` (`CVRMaterialDriverTask.Type`).

### CCK-objecten aanmaken [#creating-cck-objects]

Voor de meeste CCK-typen komen de instanties uit de scène. Voor enkele typen kan Lua zelf een instantie aanmaken.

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

| Type | Overzicht |
| --- | --- |
| `RCC` | Centraal toegangspunt voor de voertuig-API. Instanties aanmaken en de statische API-elementen gebruiken kan alleen in wereldscripts. |
| `RCC_CarControllerV3` | Voertuigcontroller voor gas geven, remmen, sturen en schakelen, met audio-instellingen en wielschade. |
| `RCC_CarControllerV3.ConfigureVehicleSubsteps` | Struct voor de instellingen van deelstappen van de fysicasimulatie. |
| `RCC_CarControllerV3.Gear` | Struct met de overbrengingsverhouding per versnelling. |
| `RCC_Camera`, `RCC_CinematicCamera` | Camerarigs voor voertuigen. |
| `RCC_Caliper`, `RCC_Exhaust`, `RCC_Light`, `RCC_Mirror` | Visuele onderdelen van voertuigen. |
| `RCC_Core`, `RCC_Settings`, `RCC_Version`, `RCC_AssetPaths` | Globale toestand en instellingen van RCC. |
| `RCC_FuelStation`, `RCC_RepairStation`, `RCC_Teleporter`, `RCC_Waypoint`, `RCC_SceneManager` | Ondersteunende voertuigcomponenten voor plaatsing in een wereld. |
| `RCC_Inputs` | Struct met invoer voor gas, remmen, sturen, handrem en koppeling. |

De module bevat de enums `AudioType`, `IndicatorsOn`, `WheelDamage` en `WheelType`, die allemaal onder `RCC_CarControllerV3` vallen.
