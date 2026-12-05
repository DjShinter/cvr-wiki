---
title: "CCK- och RCC-bindningar"
description: "CCK-komponenter och typer från Realistic Car Controller som du kan använda från Lua i ChilloutVR via modulerna CVR.CCK och RCC."
tags: [lua, api, bindings, cck]
source: "ABI.Scripting.CVRSTL.Common.Modules.CVR_CCKLuaModule (Assembly-CSharp.dll)"
sourceHash: "3e9728a02135"
---

Två moduler ger Lua åtkomst till CCK-komponenter och fordon. Med `require("CVR.CCK")` får du 83 typer för CCK-komponenter, tillsammans med deras uppräkningstyper och några konstruktorer. Med `require("RCC")` får du 20 typer från Realistic Car Controller. Om du anpassar ett äldre skript behöver du tänka på att `CVRAvatarPickupMarker`, `SpawnablePickupMarker` och videospelarens `ControlPermission` inte längre går att använda i det aktuella spelbygget.

I [Bindningskatalogen](./bindings) ser du hur omslagsklasserna fungerar. På [sidorna om CCK-komponenter](/cck/) kan du läsa vad varje komponent gör.

## `CVR.CCK`

```lua
CCK = require("CVR.CCK")
```

Modulen registrerar 83 CCK-typer. Tabellerna grupperar dem efter vad de används till.

### Avatarer och gripbara objekt

| Typ med omslag | Översikt |
| --- | --- |
| `CVRAvatar` | Avatarens rotkomponent. `voicePitch`, `voiceGain`, viseminställningar, `CVRAvatarVisemeMode`, `CVRAvatarVoiceParent`. |
| `CVRAvatarAdvancedTaggingEntry` | En post i avatarens avancerade taggning med taggtyp och taggmask. |
| `CVRPickupObject` | Komponent för gripbara objekt. `gripType`, `maximumGrabDistance`, `autoHold`, `disallowTheft`, `IsPickedUp`, `GrabbedBy`, `HeldBy`, `IsHeldByOther`, `IsGrabbedByMe`. |
| `CVRAttachment` | Fäster ett objekt vid ett skelettben eller en spårare. `AttachmentType`, `BoneType`, `TrackerType`. |
| `Pickupable`, `SnappingReference`, `CVRSnappingPoint` | Stöd för att greppa props och fästa dem vid fästpunkter. |

### Advanced Avatar Settings

| Typ med omslag | Översikt |
| --- | --- |
| `CVRAdvancedAvatarSettingsPointer` | Instans av menypekaren. |
| `CVRAdvancedAvatarSettingsTrigger` | Utlösarzon i AAS som fungerar som mål för pekaren. |

### Props och nätverkssynkronisering

| Typ med omslag | Översikt |
| --- | --- |
| `CVRSpawnable` | Propens rotkomponent. `props`, `subSyncs`, metadata om hur den spawnades, `SpawnableType`, `PropPrivacy`. |
| `CVRSpawnableValue` | Ett synkroniserat värde på en prop. |
| `CVRSpawnableMenuValue` | Ett värde på en prop som är kopplat till menyn. Skapas med `CCK.NewCVRSpawnableMenuValue()`. |
| `CVRSpawnableSubSync` | Delsynkning av en transformkomponent på en prop. Skapas med `CCK.NewCVRSpawnableSubSync()`. |
| `CVRSpawnableTrigger` | Utlösarzon på en prop. |
| `CVRObjectSync`, `CVRObjectSyncTask` | Allmän synkronisering av objekt över nätverket och uppgiften som styr den (`TaskType`). |
| `CVRParameterStream`, `CVRParameterStreamEntry` | Parametrar för nätverksströmmen (`ReferenceType`). |
| `CVRVariableBuffer` | Variabelbuffert som delas mellan skript. |

### Drivare

| Typ med omslag | Översikt |
| --- | --- |
| `AnimatorDriver`, `AnimatorDriverTask`, `CVRAnimatorDriver` | Styr Animator-parametrar med värden från CCK (`AnimatorType`). |
| `BodyControl`, `BodyControlTask` | Zoner som slår på och av IK för kroppen (`BodyMask`). |
| `CVRAudioDriver`, `CVRAudioMaterialParser` | Styr material med ljuddata (`AudioDataType`). |
| `CVRMaterialDriver`, `CVRMaterialDriverTask`, `CVRMaterialUpdater`, `CVRGlobalMaterialPropertyUpdater`, `CVRGlobalShaderUpdater` | Styr material och shaders vid körtid (`Type`). |
| `CVRCustomRenderTextureUpdater` | Uppdaterar en Custom Render Texture (CRT). |

:::note[Coming in public-nightly]
Från och med bygge 27128313 (2026-12-03) har omslaget för `CVRCustomRenderTextureUpdater` egenskapen `updatePeriod : float`. Den anger antalet sekunder mellan uppdateringarna (`0` ger en uppdatering varje bildruta). Avatar-, prop- och världsskript kan läsa egenskapen oavsett vem som äger komponenten. Händelseskript saknar läsåtkomst. Du kan bara sätta värdet på en komponent i ditt eget innehåll (åtkomstomfånget `SELF`). Läs mer under [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater).
:::

### Interaktion

| Typ med omslag | Översikt |
| --- | --- |
| `CVRInteractable` | Markerar ett objekt som interaktivt. `CustomTrigger()` kör objektets åtgärder för den anpassade utlösaren. Med `CustomTriggerAtIndex(int)` väljer du en enskild åtgärd via dess index. |
| `CVRInteractableAction` | En åtgärd som kan bindas (`ActionRegister`, `ExecutionType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`). |
| `CVRInteractableActionData`, `CVRInteractableActionOperation` | Typade data för operationen i en åtgärd (`ActionType`). |
| `CVRToggleStatePointer`, `CVRToggleStateTrigger` | Zoner för växlingslägen. |
| `CVRAction` | Komponent som markerar en åtgärd. |
| `CVRPointer` | Pekarkomponent för menyer och interaktion. |
| `Interactable` | Basklass för interaktiva objekt från `ABI_RC.Core.InteractionSystem.Base`. |

### Världar och instanser

| Typ med omslag | Översikt |
| --- | --- |
| `CVRBuilderSpawnable` | Registrerar props i en värld. |
| `CVRDataStore` | Komponent för datalagring i en värld. |
| `CVRDistanceConstrain`, `CVRDistanceLod`, `CVRDistanceLodGroup` | Avståndsbaserade begränsningar och detaljnivåer (LOD). |
| `CVRMovementParent` | Gör en transformkomponent till förälder för spelarens rörelse. |
| `CVRNavController` | Styr AI med hjälp av en navigeringsmesh. |
| `CVRObjectCatalogCategory`, `CVRObjectCatalogEntry`, `CVRObjectLibrary` | Objektkataloger och objektbibliotek för världar. |
| `CVRMirror` | Spegelkomponent. |
| `CVRPortalMarker` | Markerar en portals destination. |
| `CVRSkyboxManipulator` | Styr världens skybox vid körtid. |
| `CVRCameraHelper` | Hjälpfunktioner för kamerans synvolym. |
| `CVRBlitter` | Kopierar bilddata till en RenderTexture med blit. |
| `CVRSharedPhysicsController` | Kontroller för en delad fysikscen. |
| `FluidVolume` | Volym som du kan simma i. |
| `GravityZone` | Åsidosätter gravitationen inom en zon. |
| `GameInstanceController` | Kontroller för en enskild instans. |
| `ScoreBoardController`, `ScoreBoardDisplayElementsTeam` | Resultattavlans gränssnitt. |
| `ControlPoint` | Erövringspunkt som spelmål. |

### Haptik och ansiktsspårning

| Typ med omslag | Översikt |
| --- | --- |
| `CVRHapticZone`, `CVRHapticAreaChest` | Haptikzoner. |
| `CVRFaceTracking` | Åtkomst till parametrar för ansiktsspårning. |
| `CVRParticleSound` | Spelar upp ljud när en partikel kolliderar. |

:::note[Coming in public-nightly]
Från och med bygge 27075534 (2026-12-02) har omslaget för `CVRFaceTracking` medlemmarna nedan. Avatar-, prop- och världsskript kan läsa dem oavsett vem som äger komponenten. Precis som för omslagets övriga egenskaper saknar händelseskript läsåtkomst. Du kan bara sätta de två `PauseBuiltIn`-egenskaperna på en komponent i ditt eget innehåll (åtkomstomfånget `SELF`). Den statiska hjälpfunktionen når du via `CCK.CVRFaceTracking`. Under [CVR Face Tracking](/cck/components/cvr-face-tracking) kan du läsa vad medlemmarna styr.

| Medlem | Beskrivning |
| --- | --- |
| `PauseBuiltInBlinking : bool` | Kan läsas och sättas. Anger om komponenten får pausa den inbyggda blinkningen när den mappar ett uttryck för slutna ögon. |
| `PauseBuiltInGaze : bool` | Kan läsas och sättas. Anger om komponenten får pausa de inbyggda ögonrörelserna när den mappar ett uttryck för blickriktning. |
| `AnySyncExpressions(components, out eyes, out mouth) : bool` | Statisk. Returnerar sant om minst en aktiv komponent i listan med ansiktsspårning på vid sin senaste lokala uppdatering bearbetade antingen ögonuttryck (`FaceMesh` angiven, läget Unified Expressions) medan det fanns ögonspårningsdata eller munuttryck (i något av lägena) medan det fanns munspårningsdata. `eyes` och `mouth` visar vilken bearbetning som gjordes. Fjärrkopior räknas aldrig. |

Bygge 27128313 (2026-12-03) tar bort de övriga medlemmarna som tillkom i bygge 27075534. Det gäller `IsLocal`, `OverridesBlinking`, `OverridesGaze`, `SyncUpdatedEyeExpressions`, `SyncUpdatedMouthExpressions` och de statiska medlemmarna `AnyBlinkingOverride` och `AnyGazeOverride`. Om ditt skript använder någon av dem i det tidigare nattbygget behöver du ta bort de anropen.
:::

### Strid och skada

| Typ med omslag | Översikt |
| --- | --- |
| `CombatSystem` | Regler för strid (`RespawnBehavior`). |
| `Damage`, `DamageHit` | Skadehändelser. |
| `Health`, `ObjectHealth` | Komponenter för hälsa. |
| `GunController` | Kontroller för skjutvapen. |
| `ForceApplicator` | Kraftkälla som knuffar eller slår undan ett objekt. |
| `PhysicsInfluencer` | Påverkar fysiken för ett enskilt objekt. |

### Video

| Typ med omslag | Översikt |
| --- | --- |
| `CVRVideoPlayer` | Videospelare. `Play`, `Pause`, `Next`, `Previous`, `SetVideo`, `SetTime`, `IsPlaying`, `CurrentPlaylist`, `CurrentPlaylistVideo` (`PlayerState`). |
| `CVRVideoPlayerPlaylist`, `CVRVideoPlayerPlaylistEntity` | Uppspelning av spellistor. |

### Shaders

| Typ med omslag | Översikt |
| --- | --- |
| `PlayerMaterialParser` | Tolkar globala shadervärden för varje spelare. |

### Kopplingen till Lua-skript

| Typ med omslag | Översikt |
| --- | --- |
| `CVRBaseLuaBehaviour` | Basklass för alla Lua-beteenden i CVR. Läs mer under [Lua Behaviour](./lua-behaviour). |
| `CVRLuaClientBehaviour` | Lua-beteende som körs i klienten på props och avatarer. |
| `CVRBaseLuaBehaviour.BoundObject` | Struktur för en rad i `BoundObjects` med namn och objektreferens. |
| `CVRAssetInfo` | `AssetType`, GUID och uppladdningsinformation på resursens rotobjekt. |

### CCK-modulens uppräkningstyper (åtkomst utan omslagsinstans)

`CVR_CCKLuaModule` registrerar typerna med `UserData.CreateStatic`, så du kan skriva `CCK.PropPrivacy.Private` direkt. De registrerade uppräkningstyperna är `ActionRegister`, `ActionType`, `AnimatorType`, `AssetType`, `AttachmentType`, `AudioDataType`, `BodyMask`, `BoneType`, `CVRAvatarVisemeMode`, `CVRAvatarVoiceParent`, `ExecutionType`, `GripType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`, `PlayerState`, `PropPrivacy`, `ReferenceType`, `RespawnBehavior`, `SpawnableType`, `Tags`, `TaskType`, `TrackerType` och `Type` (`CVRMaterialDriverTask.Type`).

### CCK-modulens konstruktorer

De flesta CCK-typer hämtar du från scenen. Några kan du skapa direkt från Lua.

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

| Typ med omslag | Översikt |
| --- | --- |
| `RCC` | Huvudingång till RCC. |
| `RCC_CarControllerV3` | Fordonskontroller med gas, broms, styrning, växlar, ljudinställningar och hjulskador. |
| `RCC_CarControllerV3.ConfigureVehicleSubsteps` | Struktur med inställningar för fysikens delsteg. |
| `RCC_CarControllerV3.Gear` | Struktur med utväxlingen för en växel. |
| `RCC_Camera`, `RCC_CinematicCamera` | Kamerariggar för fordon. |
| `RCC_Caliper`, `RCC_Exhaust`, `RCC_Light`, `RCC_Mirror` | Visuella fordonsdelar. |
| `RCC_Core`, `RCC_Settings`, `RCC_Version`, `RCC_AssetPaths` | Globalt tillstånd och globala inställningar för RCC. |
| `RCC_FuelStation`, `RCC_RepairStation`, `RCC_Teleporter`, `RCC_Waypoint`, `RCC_SceneManager` | Fordonsrelaterade komponenter som placeras i världen. |
| `RCC_Inputs` | Struktur med insignaler för gas, broms, styrning, handbroms och koppling. |

Modulens uppräkningstyper är `AudioType`, `IndicatorsOn`, `WheelDamage` och `WheelType`. Alla är kapslade i `RCC_CarControllerV3`.
