---
title: "Bindinger til CCK og RCC"
description: "CCK-komponenter og typer fra Realistic Car Controller, der er tilgængelige for Lua-scripts i ChilloutVR via modulerne CVR.CCK og RCC."
tags: [lua, api, bindings, cck]
source: "ABI.Scripting.CVRSTL.Common.Modules.CVR_CCKLuaModule (Assembly-CSharp.dll)"
sourceHash: "3e9728a02135"
---

Lua har adgang til CCK-komponenter og køretøjer via to moduler. Kaldet `require("CVR.CCK")` giver adgang til 83 CCK-komponenttyper, deres enumtyper og enkelte konstruktører, mens `require("RCC")` indlæser 20 typer fra Realistic Car Controller. Ældre scripts kan kræve tilpasning, fordi `CVRAvatarPickupMarker`, `SpawnablePickupMarker` og videoafspillerens `ControlPermission` ikke længere er tilgængelige i det nuværende spilbuild.

[Bindingskataloget](./bindings) beskriver, hvordan wrapperne fungerer, og [siderne om CCK-komponenter](/cck/) forklarer, hvad de enkelte komponenter gør.

## `CVR.CCK` [#cvrcck]

```lua
CCK = require("CVR.CCK")
```

Modulet registrerer 83 CCK-typer, som i tabellerne nedenfor er ordnet efter funktion.

### Avatarer og gribbare objekter [#avatar--pickup]

| Type med wrapper | Oversigt |
| --- | --- |
| `CVRAvatar` | Avatarens rodkomponent med `voicePitch`, `voiceGain`, visemindstillinger, `CVRAvatarVisemeMode` og `CVRAvatarVoiceParent`. |
| `CVRAvatarAdvancedTaggingEntry` | Enkelt post med mærketype og mærkemaske til avanceret mærkning af en avatar. |
| `CVRPickupObject` | Gør et objekt gribart og giver adgang til `gripType`, `maximumGrabDistance`, `autoHold`, `disallowTheft`, `IsPickedUp`, `GrabbedBy`, `HeldBy`, `IsHeldByOther` og `IsGrabbedByMe`. |
| `CVRAttachment` | Fastgør et objekt til en knogle eller en tracker med indstillingerne `AttachmentType`, `BoneType` og `TrackerType`. |
| `Pickupable`, `SnappingReference`, `CVRSnappingPoint` | Understøtter greb og fastgørelse af props. |

### Advanced Avatar Settings [#advanced-avatar-settings]

| Type med wrapper | Oversigt |
| --- | --- |
| `CVRAdvancedAvatarSettingsPointer` | En instans af pointeren til AAS-menuen. |
| `CVRAdvancedAvatarSettingsTrigger` | Triggerzone i AAS, som pointeren kan ramme. |

### Props og netværkssynkroniseret tilstand [#spawnable--networked-state]

| Type med wrapper | Oversigt |
| --- | --- |
| `CVRSpawnable` | Proppens rodkomponent med `props`, `subSyncs`, metadata om spawn, `SpawnableType` og `PropPrivacy`. |
| `CVRSpawnableValue` | En enkelt synkroniseringsværdi på en prop. |
| `CVRSpawnableMenuValue` | En propværdi, der er knyttet til menuen og oprettes med `CCK.NewCVRSpawnableMenuValue()`. |
| `CVRSpawnableSubSync` | Delsynkronisering af en props underliggende transform. Opret en delsynkronisering med `CCK.NewCVRSpawnableSubSync()`. |
| `CVRSpawnableTrigger` | Triggerzone på en prop. |
| `CVRObjectSync`, `CVRObjectSyncTask` | Komponent til generel netværkssynkronisering af objekter samt opgaven, der styrer den (`TaskType`). |
| `CVRParameterStream`, `CVRParameterStreamEntry` | Parametre, der synkroniseres over netværket via parameterstrømme (`ReferenceType`). |
| `CVRVariableBuffer` | Variabelbuffer, som scripts kan dele. |

### Drivere [#drivers]

| Type med wrapper | Oversigt |
| --- | --- |
| `AnimatorDriver`, `AnimatorDriverTask`, `CVRAnimatorDriver` | Bruger værdier fra CCK-kilder til at styre Animator-parametre (`AnimatorType`). |
| `BodyControl`, `BodyControlTask` | Zoner, hvor kroppens IK slås til eller fra (`BodyMask`). |
| `CVRAudioDriver`, `CVRAudioMaterialParser` | Bruger lyddata til at styre materialer (`AudioDataType`). |
| `CVRMaterialDriver`, `CVRMaterialDriverTask`, `CVRMaterialUpdater`, `CVRGlobalMaterialPropertyUpdater`, `CVRGlobalShaderUpdater` | Ændrer materialer og shadere under kørsel (`Type`). |
| `CVRCustomRenderTextureUpdater` | Opdaterer en brugerdefineret rendertekstur (CRT). |

:::note[Kommende ændring i public-nightly]
Fra build 27128313 (2026-12-03) har wrapperen til `CVRCustomRenderTextureUpdater` egenskaben `updatePeriod : float`, der angiver, hvor mange sekunder der går mellem opdateringerne (`0` opdaterer teksturen for hvert billede). Avatarscripts, propscripts og verdensscripts kan læse egenskaben uanset komponentens ejer, mens hændelsesscripts ikke har læseadgang. Et script kan kun skrive til egenskaben på en komponent i sit eget indhold (adgangsområdet `SELF`). Se [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater).
:::

### Interaktion [#interaction]

| Type med wrapper | Oversigt |
| --- | --- |
| `CVRInteractable` | Markerer objektet som interaktivt. Kaldet `CustomTrigger()` udløser handlingerne på objektets brugerdefinerede trigger, mens `CustomTriggerAtIndex(int)` udløser handlingen på det angivne indeks. |
| `CVRInteractableAction` | En enkelt handling, der kan bindes (`ActionRegister`, `ExecutionType`, `InteractionFilter`, `InteractionInput` og `InteractionInputModifier`). |
| `CVRInteractableActionData`, `CVRInteractableActionOperation` | Data af en bestemt type til en operation i en handling (`ActionType`). |
| `CVRToggleStatePointer`, `CVRToggleStateTrigger` | Zoner for skiftetilstande. |
| `CVRAction` | Markørkomponent til en handling. |
| `CVRPointer` | Komponent til en pointer, der bruges i menuer og til interaktion. |
| `Interactable` | Basistype fra `ABI_RC.Core.InteractionSystem.Base` til interaktive objekter. |

### Verdener og instanser [#world--instance]

| Type med wrapper | Oversigt |
| --- | --- |
| `CVRBuilderSpawnable` | Registrerer i verdenen de objekter, der kan spawnes. |
| `CVRDataStore` | Komponenten til en verdens datalager. |
| `CVRDistanceConstrain`, `CVRDistanceLod`, `CVRDistanceLodGroup` | Begrænsninger og detaljeniveauer (LOD), der afhænger af afstanden. |
| `CVRMovementParent` | Knytter spillerens bevægelse til en overordnet transform. |
| `CVRNavController` | Bruger NavMesh til at styre AI-navigation. |
| `CVRObjectCatalogCategory`, `CVRObjectCatalogEntry`, `CVRObjectLibrary` | Kataloger og biblioteker til objekter i verdener. |
| `CVRMirror` | Komponenten til et spejl. |
| `CVRPortalMarker` | Markør for portalens destination. |
| `CVRSkyboxManipulator` | Giver adgang til at styre skyboxen under kørsel. |
| `CVRCameraHelper` | Hjælpefunktioner til kameraets synsfrustum. |
| `CVRBlitter` | Blit-kopiering til renderteksturer. |
| `CVRSharedPhysicsController` | Styring af en fælles fysikscene. |
| `FluidVolume` | Område, hvor spillerne kan svømme. |
| `GravityZone` | Overstyrer tyngdekraften lokalt i zonen. |
| `GameInstanceController` | Styrer den enkelte instans. |
| `ScoreBoardController`, `ScoreBoardDisplayElementsTeam` | Pointtavlens brugerflade. |
| `ControlPoint` | Erobringspunkt som mål i spillet. |

### Haptik og ansigtssporing [#haptics--face-tracking]

| Type med wrapper | Oversigt |
| --- | --- |
| `CVRHapticZone`, `CVRHapticAreaChest` | Haptiske zoner. |
| `CVRFaceTracking` | Giver adgang til parametrene for ansigtssporing. |
| `CVRParticleSound` | Afspiller lyd ved partikelkollisioner. |

:::note[Kommende ændring i public-nightly]
Fra build 27075534 (2026-12-02) har wrapperen til `CVRFaceTracking` medlemmerne nedenfor. Ligesom for wrapperens eksisterende egenskaber har avatarscripts, propscripts og verdensscripts læseadgang uanset komponentens ejer, mens hændelsesscripts ikke kan læse dem. Et script kan kun skrive til de to `PauseBuiltIn`-egenskaber på en komponent i sit eget indhold (adgangsområdet `SELF`). Den statiske hjælpefunktion er tilgængelig via `CCK.CVRFaceTracking`. Siden om [CVR Face Tracking](/cck/components/cvr-face-tracking) beskriver, hvad medlemmerne styrer.

| Medlem | Beskrivelse |
| --- | --- |
| `PauseBuiltInBlinking : bool` | Egenskab med læse- og skriveadgang, som angiver, om komponenten må sætte det indbyggede blink på pause, når den knytter et udtryk for lukkede øjne til en parameter. |
| `PauseBuiltInGaze : bool` | Egenskab med læse- og skriveadgang, som angiver, om komponenten må sætte de indbyggede øjenbevægelser på pause, når den knytter et udtryk for blikretning til en parameter. |
| `AnySyncExpressions(components, out eyes, out mouth) : bool` | Statisk metode, der returnerer sand, hvis mindst én aktiv komponent på listen med ansigtssporing slået til ved sin seneste lokale opdatering behandlede tilgængelige data fra øjensporing (`FaceMesh` angivet og Unified Expressions valgt) eller mundsporing (uanset den valgte tilstand). `eyes` og `mouth` angiver, hvilken sporing komponenterne behandlede. Kun lokale kopier tæller med. |

Build 27128313 (2026-12-03) fjerner de øvrige medlemmer fra build 27075534, nemlig `IsLocal`, `OverridesBlinking`, `OverridesGaze`, `SyncUpdatedEyeExpressions`, `SyncUpdatedMouthExpressions` og de statiske metoder `AnyBlinkingOverride` og `AnyGazeOverride`. Hvis et script bruger dem i det tidligere nightly-build, skal du fjerne henvisningerne til dem fra scriptet.
:::

### Kamp og skade [#combat--damage]

| Type med wrapper | Oversigt |
| --- | --- |
| `CombatSystem` | Kampregler (`RespawnBehavior`). |
| `Damage`, `DamageHit` | Skadeshændelser. |
| `Health`, `ObjectHealth` | Komponenter, der håndterer livspoint. |
| `GunController` | Controller til et skydevåben. |
| `ForceApplicator` | Kilde til skub eller tilbageslag. |
| `PhysicsInfluencer` | Fysikpåvirkning på objektniveau. |

### Video [#video]

| Type med wrapper | Oversigt |
| --- | --- |
| `CVRVideoPlayer` | Videoafspilleren stiller `Play`, `Pause`, `Next`, `Previous`, `SetVideo`, `SetTime`, `IsPlaying`, `CurrentPlaylist` og `CurrentPlaylistVideo` til rådighed (`PlayerState`). |
| `CVRVideoPlayerPlaylist`, `CVRVideoPlayerPlaylistEntity` | Afspilning fra en afspilningsliste. |

### Shadere [#shaders]

| Type med wrapper | Oversigt |
| --- | --- |
| `PlayerMaterialParser` | Læser og fortolker globale shaderværdier pr. spiller. |

### Integration med Lua-scripts [#scripting-bridge]

| Type med wrapper | Oversigt |
| --- | --- |
| `CVRBaseLuaBehaviour` | Fælles basisklasse for CVR's Lua-komponenter. Se [Lua-komponenten](./lua-behaviour). |
| `CVRLuaClientBehaviour` | Lua-komponent til props og avatarer, som kører på klienten. |
| `CVRBaseLuaBehaviour.BoundObject` | Struct med navn og reference for en enkelt række i `BoundObjects`. |
| `CVRAssetInfo` | `AssetType`, GUID og oplysninger om upload på assetets rodobjekt. |

### CCK-modulets statiske enumtyper [#cck-module-enums-accessed-without-a-wrapper-instance]

`CVR_CCKLuaModule` registrerer enumtyperne med `UserData.CreateStatic`, så en værdi som `CCK.PropPrivacy.Private` kan bruges direkte uden en instans af wrapperen. Modulet registrerer `ActionRegister`, `ActionType`, `AnimatorType`, `AssetType`, `AttachmentType`, `AudioDataType`, `BodyMask`, `BoneType`, `CVRAvatarVisemeMode`, `CVRAvatarVoiceParent`, `ExecutionType`, `GripType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`, `PlayerState`, `PropPrivacy`, `ReferenceType`, `RespawnBehavior`, `SpawnableType`, `Tags`, `TaskType`, `TrackerType` og `Type` (`CVRMaterialDriverTask.Type`).

### CCK-modulets konstruktører [#cck-module-constructors]

Lua-scripts henter instanser af de fleste CCK-typer fra scenen, men med konstruktørerne nedenfor kan scriptet oprette enkelte af dem direkte i Lua.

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

| Type med wrapper | Oversigt |
| --- | --- |
| `RCC` | Den fælles indgang til modulets funktioner. |
| `RCC_CarControllerV3` | Køretøjscontroller med gas, bremse, styring, gear, lydindstillinger og skader på hjulene. |
| `RCC_CarControllerV3.ConfigureVehicleSubsteps` | Struct til konfiguration af fysiksimuleringens deltrin. |
| `RCC_CarControllerV3.Gear` | Struct med gearforholdet for det enkelte gear. |
| `RCC_Camera`, `RCC_CinematicCamera` | Kamerarigs til køretøjer. |
| `RCC_Caliper`, `RCC_Exhaust`, `RCC_Light`, `RCC_Mirror` | Visuelle køretøjsdele. |
| `RCC_Core`, `RCC_Settings`, `RCC_Version`, `RCC_AssetPaths` | RCC's globale tilstand og konfiguration. |
| `RCC_FuelStation`, `RCC_RepairStation`, `RCC_Teleporter`, `RCC_Waypoint`, `RCC_SceneManager` | Komponenter til køretøjsfunktioner, der placeres i verdenen. |
| `RCC_Inputs` | Struct, der samler input til gas, bremse, styring, håndbremse og kobling. |

Modulets fire enumtyper, `AudioType`, `IndicatorsOn`, `WheelDamage` og `WheelType`, er alle indlejret i `RCC_CarControllerV3`.
