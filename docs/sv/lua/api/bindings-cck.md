---
title: "CCK- och RCC-bindningar"
description: "Lua-bindningar för CCK-komponenter och typer från Realistic Car Controller i ChilloutVR, via modulerna CVR.CCK och RCC."
tags: [lua, api, bindings, cck]
source: "ABI.Scripting.CVRSTL.Common.Modules.CVR_CCKLuaModule (Assembly-CSharp.dll)"
sourceHash: "3e9728a02135"
---

Två moduler ger Lua-skript tillgång till CCK-komponenter och fordon. `require("CVR.CCK")` gör 83 CCK-komponenttyper tillgängliga tillsammans med deras uppräkningstyper och några konstruktorer, medan `require("RCC")` ger åtkomst till 20 typer från Realistic Car Controller. Vid portering av äldre skript behöver eventuella referenser till `CVRAvatarPickupMarker`, `SpawnablePickupMarker` eller videospelarens `ControlPermission` ses över, eftersom de inte längre är tillgängliga i den aktuella spelbuilden.

[Bindningskatalogen](./bindings) beskriver hur omslagsklasserna fungerar. På [CCK:s komponentsidor](/cck/) framgår vad varje komponent gör.

## `CVR.CCK` [#cvrcck]

```lua
CCK = require("CVR.CCK")
```

De 83 CCK-typer som modulen registrerar är grupperade efter användningsområde i tabellerna nedan.

### Avatarer och greppbara objekt [#avatar--pickup]

| Typ med bindning | Översikt |
| --- | --- |
| `CVRAvatar` | Avatarens rotkomponent med bland annat `voicePitch`, `voiceGain`, viseminställningar, `CVRAvatarVisemeMode` och `CVRAvatarVoiceParent`. |
| `CVRAvatarAdvancedTaggingEntry` | Post med taggtyp och taggmask för avatarens avancerade taggning. |
| `CVRPickupObject` | Komponent för objekt som går att greppa, med `gripType`, `maximumGrabDistance`, `autoHold`, `disallowTheft`, `IsPickedUp`, `GrabbedBy`, `HeldBy`, `IsHeldByOther` och `IsGrabbedByMe`. |
| `CVRAttachment` | Fäster ett objekt på ett skelettben eller en spårare med `AttachmentType`, `BoneType` och `TrackerType`. |
| `Pickupable`, `SnappingReference`, `CVRSnappingPoint` | Stöd för att greppa props och snäppa fast dem i fästpunkter. |

### Advanced Avatar Settings [#advanced-avatar-settings]

| Typ med bindning | Översikt |
| --- | --- |
| `CVRAdvancedAvatarSettingsPointer` | En instans av pekaren för menyn. |
| `CVRAdvancedAvatarSettingsTrigger` | Utlösarzon i AAS som pekaren kan riktas mot. |

### Props och nätverkssynkroniserat tillstånd [#spawnable--networked-state]

| Typ med bindning | Översikt |
| --- | --- |
| `CVRSpawnable` | Propens rotkomponent med `props`, `subSyncs`, metadata om spawn, `SpawnableType` och `PropPrivacy`. |
| `CVRSpawnableValue` | Synkroniserat propvärde. |
| `CVRSpawnableMenuValue` | Propvärde som är kopplat till menyn och skapas med `CCK.NewCVRSpawnableMenuValue()`. |
| `CVRSpawnableSubSync` | Synkronisering av en underordnad transformkomponent på en prop. Skapas med `CCK.NewCVRSpawnableSubSync()`. |
| `CVRSpawnableTrigger` | En props utlösarzon. |
| `CVRObjectSync`, `CVRObjectSyncTask` | Generell synkronisering av objekt över nätverket och den uppgift som styr synkroniseringen (`TaskType`). |
| `CVRParameterStream`, `CVRParameterStreamEntry` | Parametrar i en parameterström över nätverket (`ReferenceType`). |
| `CVRVariableBuffer` | Buffert med variabler som flera skript delar. |

### Styrning och uppdatering [#drivers]

| Typ med bindning | Översikt |
| --- | --- |
| `AnimatorDriver`, `AnimatorDriverTask`, `CVRAnimatorDriver` | Styr Animator-parametrar utifrån värden från CCK (`AnimatorType`). |
| `BodyControl`, `BodyControlTask` | Zoner som aktiverar eller inaktiverar kroppens IK (`BodyMask`). |
| `CVRAudioDriver`, `CVRAudioMaterialParser` | Ljudstyrning av material (`AudioDataType`). |
| `CVRMaterialDriver`, `CVRMaterialDriverTask`, `CVRMaterialUpdater`, `CVRGlobalMaterialPropertyUpdater`, `CVRGlobalShaderUpdater` | Styrning av material och shaders vid körning (`Type`). |
| `CVRCustomRenderTextureUpdater` | Uppdaterar en textur av typen Custom Render Texture (CRT). |

:::note[Kommer i public-nightly]
Från och med build 27128313 (2026-12-03) har omslagsklassen för `CVRCustomRenderTextureUpdater` egenskapen `updatePeriod : float`, som anger antalet sekunder mellan uppdateringarna (`0` ger en uppdatering varje bildruta). Avatar-, prop- och världsskript kan läsa värdet oavsett vem som äger komponenten, medan händelseskript saknar läsåtkomst. Värdet kan bara ändras på en komponent som tillhör skriptets eget innehåll (åtkomstomfånget `SELF`). Mer information finns på sidan om [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater).
:::

### Interaktion [#interaction]

| Typ med bindning | Översikt |
| --- | --- |
| `CVRInteractable` | Markerar ett objekt som interaktivt. `CustomTrigger()` kör åtgärderna för objektets anpassade utlösare, medan `CustomTriggerAtIndex(int)` kör den enskilda åtgärd som indexet anger. |
| `CVRInteractableAction` | Åtgärd som kan kopplas till en interaktion (`ActionRegister`, `ExecutionType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`). |
| `CVRInteractableActionData`, `CVRInteractableActionOperation` | Typade data för den operation som hör till åtgärden (`ActionType`). |
| `CVRToggleStatePointer`, `CVRToggleStateTrigger` | Zoner för växling mellan tillstånd. |
| `CVRAction` | Markörkomponent för en åtgärd. |
| `CVRPointer` | Pekare för menyer och interaktion. |
| `Interactable` | Bastyp för interaktiva objekt i namnrymden `ABI_RC.Core.InteractionSystem.Base`. |

### Världar och instanser [#world--instance]

| Typ med bindning | Översikt |
| --- | --- |
| `CVRBuilderSpawnable` | Registrering av props på världssidan. |
| `CVRDataStore` | Komponent som lagrar data för en värld. |
| `CVRDistanceConstrain`, `CVRDistanceLod`, `CVRDistanceLodGroup` | Begränsningar och detaljnivåer (LOD) som styrs av avståndet. |
| `CVRMovementParent` | Anger vilken transformkomponent som spelarens rörelser ska följa. |
| `CVRNavController` | Styr AI-navigering med en navigeringsmesh. |
| `CVRObjectCatalogCategory`, `CVRObjectCatalogEntry`, `CVRObjectLibrary` | Kataloger och bibliotek med objekt för världar. |
| `CVRMirror` | Komponent för speglar. |
| `CVRPortalMarker` | Markör för portalens mål. |
| `CVRSkyboxManipulator` | Styr skyboxen vid körning. |
| `CVRCameraHelper` | Hjälpkomponent för kamerans synvolym. |
| `CVRBlitter` | Kopierar bilddata till en renderingstextur. |
| `CVRSharedPhysicsController` | Styr en delad fysikscen. |
| `FluidVolume` | Volym där spelaren kan simma. |
| `GravityZone` | Ersätter gravitationen lokalt i en zon. |
| `GameInstanceController` | Styr en enskild spelinstans. |
| `ScoreBoardController`, `ScoreBoardDisplayElementsTeam` | Gränssnitt för resultattavlan. |
| `ControlPoint` | Spelmål i form av en punkt som kan erövras. |

### Haptik och ansiktsspårning [#haptics--face-tracking]

| Typ med bindning | Översikt |
| --- | --- |
| `CVRHapticZone`, `CVRHapticAreaChest` | Zoner för haptisk återkoppling. |
| `CVRFaceTracking` | Ger åtkomst till parametrar för ansiktsspårning. |
| `CVRParticleSound` | Spelar upp ljud vid partikelkollisioner. |

:::note[Kommer i public-nightly]
Från och med build 27075534 (2026-12-02) har omslagsklassen för `CVRFaceTracking` medlemmarna nedan. Precis som för klassens befintliga egenskaper kan avatar-, prop- och världsskript läsa dem oavsett vem som äger komponenten, medan händelseskript saknar läsåtkomst. De två `PauseBuiltIn`-egenskaperna kan bara ändras på en komponent som tillhör skriptets eget innehåll (åtkomstomfånget `SELF`), och den statiska hjälpfunktionen är tillgänglig via `CCK.CVRFaceTracking`. Sidan om [CVR Face Tracking](/cck/components/cvr-face-tracking) beskriver vad medlemmarna styr.

| Medlem | Beskrivning |
| --- | --- |
| `PauseBuiltInBlinking : bool` | Läs- och skrivbar egenskap som anger om komponenten får pausa den inbyggda blinkningen när den mappar ett uttryck för slutna ögon. |
| `PauseBuiltInGaze : bool` | Läs- och skrivbar egenskap som anger om komponenten får pausa de inbyggda ögonrörelserna när den mappar ett uttryck för blickriktning. |
| `AnySyncExpressions(components, out eyes, out mouth) : bool` | Statisk metod som returnerar sant om minst en aktiv komponent i listan med ansiktsspårningen på bearbetade ögon- eller munuttryck vid sin senaste lokala uppdatering. Ögonbearbetningen räknas om `FaceMesh` var angiven, läget Unified Expressions var valt och det fanns ögonspårningsdata. Munbearbetningen räknas i båda lägena om det fanns munspårningsdata. `eyes` och `mouth` visar vilken bearbetning som gjordes. Kopior av andra klienters komponenter räknas aldrig. |

I build 27128313 (2026-12-03) försvinner de övriga medlemmar som lades till i build 27075534, nämligen `IsLocal`, `OverridesBlinking`, `OverridesGaze`, `SyncUpdatedEyeExpressions`, `SyncUpdatedMouthExpressions` samt de statiska medlemmarna `AnyBlinkingOverride` och `AnyGazeOverride`. Skript som använder dem i den tidigare nattliga builden behöver uppdateras så att de inte längre refererar till de borttagna medlemmarna.
:::

### Strid och skada [#combat--damage]

| Typ med bindning | Översikt |
| --- | --- |
| `CombatSystem` | Regeluppsättning för strid (`RespawnBehavior`). |
| `Damage`, `DamageHit` | Händelser som rör skada. |
| `Health`, `ObjectHealth` | Komponenter för hälsopoäng. |
| `GunController` | Styr ett skjutvapen. |
| `ForceApplicator` | Applicerar en kraft som knuffar eller slår undan ett objekt. |
| `PhysicsInfluencer` | Styr fysikpåverkan på ett enskilt objekt. |

### Video [#video]

| Typ med bindning | Översikt |
| --- | --- |
| `CVRVideoPlayer` | Videospelare med `Play`, `Pause`, `Next`, `Previous`, `SetVideo`, `SetTime`, `IsPlaying`, `CurrentPlaylist` och `CurrentPlaylistVideo` (`PlayerState`). |
| `CVRVideoPlayerPlaylist`, `CVRVideoPlayerPlaylistEntity` | Stöd för uppspelning från spellistor. |

### Shaders [#shaders]

| Typ med bindning | Översikt |
| --- | --- |
| `PlayerMaterialParser` | Tolkar de globala shadervärdena för respektive spelare. |

### Koppling till Lua-skript [#scripting-bridge]

| Typ med bindning | Översikt |
| --- | --- |
| `CVRBaseLuaBehaviour` | Gemensam basklass för CVR:s Lua-skriptkomponenter. Se referensen för [Lua Behaviour](./lua-behaviour). |
| `CVRLuaClientBehaviour` | Lua-skriptkomponent på props och avatarer som körs på klienten. |
| `CVRBaseLuaBehaviour.BoundObject` | Struktur med namn och objektreferens för en post i `BoundObjects`. |
| `CVRAssetInfo` | Information på resursens rotobjekt med `AssetType`, GUID och uppgifter om uppladdningen. |

### CCK-modulens uppräkningstyper utan krav på omslagsinstans [#cck-module-enums-accessed-without-a-wrapper-instance]

`CVR_CCKLuaModule` registrerar uppräkningstyperna med `UserData.CreateStatic`, vilket ger direkt åtkomst till värden som `CCK.PropPrivacy.Private`. Modulen registrerar `ActionRegister`, `ActionType`, `AnimatorType`, `AssetType`, `AttachmentType`, `AudioDataType`, `BodyMask`, `BoneType`, `CVRAvatarVisemeMode`, `CVRAvatarVoiceParent`, `ExecutionType`, `GripType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`, `PlayerState`, `PropPrivacy`, `ReferenceType`, `RespawnBehavior`, `SpawnableType`, `Tags`, `TaskType`, `TrackerType` och `Type` (`CVRMaterialDriverTask.Type`).

### CCK-modulens konstruktorer [#cck-module-constructors]

De flesta CCK-typer används via befintliga objekt i scenen, men några kan också instansieras direkt från Lua.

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

| Typ med bindning | Översikt |
| --- | --- |
| `RCC` | Modulens gemensamma ingång. |
| `RCC_CarControllerV3` | Fordonskomponent med gas, broms, styrning, växlar, ljudinställningar och uppgifter om hjulskador. |
| `RCC_CarControllerV3.ConfigureVehicleSubsteps` | Struktur som konfigurerar fysiksimuleringens delsteg. |
| `RCC_CarControllerV3.Gear` | Struktur som anger utväxlingen för en enskild växel. |
| `RCC_Camera`, `RCC_CinematicCamera` | Riggar för fordonskameror. |
| `RCC_Caliper`, `RCC_Exhaust`, `RCC_Light`, `RCC_Mirror` | Delar för fordonets utseende. |
| `RCC_Core`, `RCC_Settings`, `RCC_Version`, `RCC_AssetPaths` | Tillstånd och inställningar som gäller hela RCC. |
| `RCC_FuelStation`, `RCC_RepairStation`, `RCC_Teleporter`, `RCC_Waypoint`, `RCC_SceneManager` | Komponenter som placeras i världen för att ge stöd åt fordon. |
| `RCC_Inputs` | Insignaler för gas, broms, styrning, handbroms och koppling samlade i en struktur. |

Modulens uppräkningstyper `AudioType`, `IndicatorsOn`, `WheelDamage` och `WheelType` är alla nästlade i `RCC_CarControllerV3`.
