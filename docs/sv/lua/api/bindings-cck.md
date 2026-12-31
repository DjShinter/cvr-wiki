---
title: "CCK- och RCC-bindningar"
description: "CCK-komponenter och typer från Realistic Car Controller som är tillgängliga i ChilloutVR:s Lua-skript via modulerna CVR.CCK och RCC."
tags: [lua, api, bindings, cck]
source: "ABI.Scripting.CVRSTL.Common.Modules.CVR_CCKLuaModule (Assembly-CSharp.dll)"
sourceHash: "8c5786ddcee1"
---

Lua har tillgång till CCK-komponenter och fordon genom två moduler. Med `require("CVR.CCK")` blir 83 CCK-komponenttyper tillgängliga tillsammans med deras uppräkningstyper och ett fåtal konstruktorer. `require("RCC")` ger tillgång till 20 typer från Realistic Car Controller. Vid portering av äldre skript är det viktigt att känna till att `CVRAvatarPickupMarker`, `SpawnablePickupMarker` och videospelarens `ControlPermission` inte längre är tillgängliga i den aktuella spelbuilden.

Tabellerna nedan sammanfattar varje typ utan att räkna upp alla medlemmar. [Bindningskatalogen](./bindings) beskriver hur Unity- och CCK-typer fungerar i Lua. På [CCK:s komponentsidor](/cck/) beskrivs komponenternas funktioner. Ett skript kan läsa alla komponenter som det har tillgång till. För att ändra ett fält eller anropa de flesta metoder måste komponenten finnas i skriptets eget innehåll. Vissa metoder fungerar dock på komponenter oavsett ägare. Exempel är `CVRSpawnable.SetValue`, de flesta metoder i `CVRPickupObject` (`ForcePickup`, `ForceRelease`, `ResetLocation`, `SetAutoHold`, skrivmetoderna för respawn, `UseDown` och `UseUp`), `CVRAttachment.DeAttach`, metoderna för skada i `Health`, `ObjectHealth` och `CombatSystem`, `CVRAudioDriver.PlaySound` samt `CallGlobalFunction`, `Crash` och `Destroy` på en `CVRLuaClientBehaviour`. Även skript i annat innehåll kan anropa metoderna på propens komponenter, så bygg propen så att den fungerar även när metoderna anropas utifrån.

## `CVR.CCK` [#cvrcck]

```lua
CCK = require("CVR.CCK")
```

Modulens 83 CCK-typer är grupperade efter användningsområde nedan. Några typer fungerar bara i världsskript, nämligen `CVRVideoPlayer` med tillhörande spellistor samt `CVRVariableBuffer`.

### Avatarer och gripbara objekt [#avatar--pickup]

| Typ med bindning | Översikt |
| --- | --- |
| `CVRAvatar` | Avatarens rotkomponent med `viewPosition`, `voicePosition`, `voiceParent`, `useVisemeLipsync`, `visemeMode`, inställningar för blinkning och ögonrörelser, `WornByMe`, `WornByFriend`, `GetViewWorldPosition`, `GetVoiceWorldPosition`. |
| `CVRAvatarAdvancedTaggingEntry` | En post för avancerad taggning på en avatar (taggtyp och taggmask). |
| `CVRPickupObject` | Komponent för gripbara objekt med `gripType`, `maximumGrabDistance`, `autoHold`, `disallowTheft`, `IsPickedUp`, `GrabbedBy`, `HeldBy`, `IsHeldByOther`, `IsGrabbedByMe`, `ControllerRay`. |
| `CVRAttachment` | Fäster ett objekt på ett skelettben eller en spårare. Medlemmar är `attachmentType`, `boneType`, `trackerType`, `IsAttached`, `Attach`, `DeAttach`. |
| `Pickupable`, `SnappingReference`, `CVRSnappingPoint` | Stöd för att greppa props och snäppa fast dem. |

### Advanced Avatar Settings [#advanced-avatar-settings]

| Typ med bindning | Översikt |
| --- | --- |
| `CVRAdvancedAvatarSettingsPointer` | Instans av en menypekare. |
| `CVRAdvancedAvatarSettingsTrigger` | Utlösarzon i AAS som fungerar som mål för pekaren. |

### Props och tillstånd som synkroniseras över nätverket [#spawnable--networked-state]

| Typ med bindning | Översikt |
| --- | --- |
| `CVRSpawnable` | Propens rotkomponent med `syncValues`, `subSyncs`, `SetValue`, `IsMine`, `SpawnedByMe`, `ownerId`, `propPrivacy`, `spawnableType`, `Delete`. Om `Delete()` anropas på en egen prop från klienten som spawnade den tas propen bort för alla. På övriga klienter döljs den bara. `ForceUpdate` och `SetSyncTickRate` finns kvar så att äldre skript kan läsas in, men har ingen effekt. |
| `CVRSpawnableValue` | Ett synkroniserat värde på en prop. |
| `CVRSpawnableMenuValue` | Propvärde kopplat till menyn (skapas med `CCK.NewCVRSpawnableMenuValue()`). |
| `CVRSpawnableSubSync` | Synkronisering av en underordnad Transform på en prop (skapas med `CCK.NewCVRSpawnableSubSync()`). |
| `CVRSpawnableTrigger` | Utlösarzon på en prop. |
| `CVRObjectSync`, `CVRObjectSyncTask` | Synkroniserar ett världsobjekts position, rotation, aktiva tillstånd och vem som håller det för alla i instansen. Se [CVR Object Sync](/cck/components/cvr-object-sync). |
| `CVRParameterStream`, `CVRParameterStreamEntry` | För över spelvärden som tid, insignaler eller spårningsdata till Animator-parametrar, variabelbuffertar eller synkroniserade värden. Se [CVR Parameter Stream](/cck/components/cvr-parameter-stream). |
| `CVRVariableBuffer` | Ett flyttalsvärde som andra CCK-komponenter kan läsa och styra, med `value`, `defaultValue`, `SetValue`. Fungerar bara i världsskript. |

### Styrning och uppdatering [#drivers]

| Typ med bindning | Översikt |
| --- | --- |
| `AnimatorDriver`, `AnimatorDriverTask`, `CVRAnimatorDriver` | `AnimatorDriver` är tillståndsbeteendet som ställer in Animator-parametrar när ett tillstånd aktiveras eller lämnas. `CVRAnimatorDriver` kopierar värden från animerade fält till parametrar i andra Animator-komponenter. Se [Animator Driver](/cck/state-behaviours/animator-driver) och [CVR Animator Driver](/cck/components/cvr-animator-driver). |
| `BodyControl`, `BodyControlTask` | Tillståndsbeteendet som aktiverar eller inaktiverar den lokala spelarens IK för en kroppsdel. Se [BodyControl](/cck/state-behaviours/body-control). |
| `CVRAudioDriver`, `CVRAudioMaterialParser` | `CVRAudioDriver` växlar ljudklipp på en AudioSource (`PlaySound`, `PlayNext`, `PlayPrev`). `CVRAudioMaterialParser` kopierar ljuddata till shaderparametrar. |
| `CVRMaterialDriver`, `CVRMaterialDriverTask`, `CVRMaterialUpdater`, `CVRGlobalMaterialPropertyUpdater`, `CVRGlobalShaderUpdater` | Ställer in material- och shaderegenskaper utifrån animerade värden på respektive plats, objektets hastighet eller globala värden. |
| `CVRCustomRenderTextureUpdater` | Uppdaterar en Custom Render Texture (CRT). |

Komponenten `CVRCustomRenderTextureUpdater` har egenskapen `updatePeriod : float`, som anger antalet sekunder mellan uppdateringarna (`0` ger en uppdatering varje bildruta). Alla skript kan läsa värdet. Det går bara att ändra egenskapen på en komponent i skriptets eget innehåll. Se [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater).

### Interaktion [#interaction]

| Typ med bindning | Översikt |
| --- | --- |
| `CVRInteractable` | Markerar ett objekt som interaktivt. `CustomTrigger()` utlöser objektets åtgärder för anpassade utlösare och `CustomTriggerAtIndex(int)` utlöser en enskild åtgärd utifrån dess index. |
| `CVRInteractableAction` | En åtgärd som kan kopplas till en interaktion (`ActionRegister`, `ExecutionType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`). |
| `CVRInteractableActionData`, `CVRInteractableActionOperation` | Typade data för en åtgärds operation (`ActionType`). |
| `CVRToggleStatePointer`, `CVRToggleStateTrigger` | Zoner för tillståndsväxling. |
| `CVRAction` | Markörkomponent för åtgärder. |
| `CVRPointer` | Pekarkomponent för menyer och interaktion. |
| `Interactable` | Bastypen för `CVRInteractable`. En `CVRInteractable` har därmed också följande skrivskyddade medlemmar. `IsHovering` och `IsInteracting` anger om den lokala spelaren pekar på objektet respektive håller ned interaktionsknappen medan objektet används. `HoveringController` och `InteractingController` ger spelarens [`ControllerRay`](./bindings#cvr) som utför respektive interaktion (ett tomt objekt om ingen finns, så kontrollera först `IsHovering` eller `IsInteracting`). `HoveringControllers` och `InteractingControllers` listar samtliga sådana strålar. `IsInteractable` anger om objektet över huvud taget kan användas med interaktionsknappen, `CanInteract` om det är tillgängligt att använda just nu, `AllowMultipleInteractions` om flera strålar kan använda det samtidigt (aldrig på en `CVRInteractable`) och `IsInteractableWithinRange(position)` om `position` är tillräckligt nära för att använda det. |

### Världar och instanser [#world--instance]

| Typ med bindning | Översikt |
| --- | --- |
| `CVRBuilderSpawnable` | Registrering av props i världen. |
| `CVRDataStore` | Komponent för lagring av världsdata. |
| `CVRDistanceConstrain`, `CVRDistanceLod`, `CVRDistanceLodGroup` | Avståndsbaserade begränsningar och detaljnivåer (LOD). |
| `CVRMovementParent` | Gör en Transform till förälder för spelarens rörelser. |
| `CVRNavController` | Styr AI med hjälp av en navigeringsmesh. |
| `CVRObjectCatalogCategory`, `CVRObjectCatalogEntry`, `CVRObjectLibrary` | Världens objektkataloger och objektbibliotek. |
| `CVRMirror` | Spegelkomponent. |
| `CVRPortalMarker` | Markör för en portals mål. |
| `CVRSkyboxManipulator` | Styr skyboxen vid körning. |
| `CVRCameraHelper` | Hjälpkomponent för kamerans synvolym. |
| `CVRBlitter` | Kopierar bilddata till en RenderTexture. |
| `CVRSharedPhysicsController` | Styr en delad fysikscen. |
| `FluidVolume` | Volym där spelare kan simma. |
| `GravityZone` | Åsidosätter gravitationen i en zon. |
| `GameInstanceController` | Styr den enskilda instansen. |
| `ScoreBoardController`, `ScoreBoardDisplayElementsTeam` | Gränssnitt för resultattavlan. |
| `ControlPoint` | Erövringspunkt som spelmål. |

### Haptik och ansiktsspårning [#haptics--face-tracking]

| Typ med bindning | Översikt |
| --- | --- |
| `CVRHapticZone`, `CVRHapticAreaChest` | Zoner för haptisk återkoppling. |
| `CVRFaceTracking` | Åtkomst till parametrar för ansiktsspårning. |
| `CVRParticleSound` | Spelar upp ljud när partiklar kolliderar. |

Utöver komponentens vanliga fält har `CVRFaceTracking` medlemmarna nedan. Alla skript kan läsa dem, men de två egenskaperna `PauseBuiltIn` kan bara ändras på en komponent i skriptets eget innehåll. Sidan [CVR Face Tracking](/cck/components/cvr-face-tracking) beskriver vad egenskaperna styr.

| Medlem | Beskrivning |
| --- | --- |
| `PauseBuiltInBlinking : bool` | Läs- och skrivbar. Anger om komponenten får pausa den inbyggda blinkningen när den mappar ett uttryck för slutna ögon. |
| `PauseBuiltInGaze : bool` | Läs- och skrivbar. Anger om komponenten får pausa de inbyggda ögonrörelserna när den mappar ett uttryck för blickriktning. |
| `AnySyncExpressions(components) : bool, bool, bool` | Statisk metod som nås via `CCK.CVRFaceTracking.AnySyncExpressions`. Metoden kräver en C#-lista över komponenter för ansiktsspårning. Lua kan inte skapa en sådan lista och det uppstår ett fel om en tabell med komponenter från `GetComponent` skickas in. Hjälpfunktionen går därför inte att använda i Lua i den aktuella spelbuilden. |

Ta bort `IsLocal`, `OverridesBlinking`, `OverridesGaze`, `SyncUpdatedEyeExpressions`, `SyncUpdatedMouthExpressions`, `AnyBlinkingOverride` och `AnyGazeOverride` från skript som skrevs för nattliga builds före 2026.4.0. Medlemmarna togs bort igen före den stabila utgåvan.

### Strid och skada [#combat--damage]

| Typ med bindning | Översikt |
| --- | --- |
| `CombatSystem` | Världens stridsregler för den lokala spelarens hälsa, rustning, sköld och respawn. Se [Combat System](/cck/components/combat-system). |
| `Damage`, `DamageHit` | Skadehändelser. |
| `Health`, `ObjectHealth` | Komponenter för hälsopoäng. |
| `GunController` | Styrning av skjutvapen. |
| `ForceApplicator` | Kraftkälla som knuffar eller slår undan objekt. |
| `PhysicsInfluencer` | Fysikpåverkan på enskilda objekt. |

### Video [#video]

| Typ med bindning | Översikt |
| --- | --- |
| `CVRVideoPlayer` | Fungerar bara i världsskript. Videospelare med `Play`, `Pause`, `Next`, `Previous`, `SetVideo`, `SetTime`, `IsPlaying`, `CurrentPlaylist`, `CurrentPlaylistVideo`, `PlayerState`. |
| `CVRVideoPlayerPlaylist`, `CVRVideoPlayerPlaylistEntity` | Fungerar bara i världsskript. Spellistor och poster i dem. |

### Shaders [#shaders]

| Typ med bindning | Översikt |
| --- | --- |
| `PlayerMaterialParser` | Tolkar globala shadervärden för respektive spelare. |

### Koppling till Lua-skript [#scripting-bridge]

| Typ med bindning | Översikt |
| --- | --- |
| `CVRBaseLuaBehaviour` | Gemensam basklass för CVR:s Lua-skriptkomponenter. Se [Lua Behaviour](./lua-behaviour). |
| `CVRLuaClientBehaviour` | Lua-skriptkomponent på props och avatarer som körs på klienten. |
| `CVRBaseLuaBehaviour.BoundObject` | En post i Bound Objects (namn och referens). |
| `CVRAssetInfo` | `AssetType`, GUID och uppgifter om uppladdningen på resursens rotobjekt. |

### CCK-modulens uppräkningstyper [#cck-enums]

CCK:s uppräkningstyper finns också i modulen, så `CCK.PropPrivacy.owner` kan anges direkt (det andra värdet är `CCK.PropPrivacy.everyone`). Uppräkningstyperna är `ActionRegister`, `ActionType`, `AnimatorType`, `AssetType`, `AttachmentType`, `AudioDataType`, `BodyMask`, `BoneType`, `CVRAvatarVisemeMode`, `CVRAvatarVoiceParent`, `ExecutionType`, `GripType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`, `PlayerState`, `PropPrivacy`, `ReferenceType`, `RespawnBehavior`, `SpawnableType`, `Tags`, `TaskType`, `TrackerType`, `Type` (`CVRMaterialDriverTask.Type`).

### Instansiering av CCK-objekt [#creating-cck-objects]

De flesta CCK-typerna hämtas från scenen, men några kan även skapas från Lua.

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
| `RCC` | Modulens huvudingång. Instansiering av typen och användning av dess statiska medlemmar fungerar bara i världsskript. |
| `RCC_CarControllerV3` | Fordonsstyrning med gas, broms, styrning, växel, ljudinställningar och hjulskador. |
| `RCC_CarControllerV3.ConfigureVehicleSubsteps` | Struktur för konfiguration av delsteg i fysiken. |
| `RCC_CarControllerV3.Gear` | Struktur med utväxlingen för en enskild växel. |
| `RCC_Camera`, `RCC_CinematicCamera` | Riggar för fordonskameror. |
| `RCC_Caliper`, `RCC_Exhaust`, `RCC_Light`, `RCC_Mirror` | Delar som påverkar fordonets utseende. |
| `RCC_Core`, `RCC_Settings`, `RCC_Version`, `RCC_AssetPaths` | Globalt tillstånd och globala inställningar för RCC. |
| `RCC_FuelStation`, `RCC_RepairStation`, `RCC_Teleporter`, `RCC_Waypoint`, `RCC_SceneManager` | Komponenter som placeras i världen för att ge stöd åt fordon. |
| `RCC_Inputs` | Struktur för insignaler för gas, broms, styrning, handbroms och koppling. |

Modulens uppräkningstyper är `AudioType`, `IndicatorsOn`, `WheelDamage` och `WheelType`, som alla är nästlade i `RCC_CarControllerV3`.
