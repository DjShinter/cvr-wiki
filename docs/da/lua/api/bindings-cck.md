---
title: "Bindinger til CCK og RCC"
description: "De CCK-komponenter og typer fra Realistic Car Controller, som du kan bruge i ChilloutVR Lua gennem modulerne CVR.CCK og RCC."
tags: [lua, api, bindings, cck]
source: "ABI.Scripting.CVRSTL.Common.Modules.CVR_CCKLuaModule (Assembly-CSharp.dll)"
sourceHash: "3e9728a02135"
---

To moduler giver Lua adgang til CCK-komponenter og køretøjer. Med `require("CVR.CCK")` får du adgang til 83 CCK-komponenttyper, deres enumtyper og et par konstruktører. Med `require("RCC")` får du adgang til 20 typer fra Realistic Car Controller. Hvis du tilpasser et ældre script, skal du være opmærksom på, at `CVRAvatarPickupMarker`, `SpawnablePickupMarker` og videoafspillerens `ControlPermission` ikke længere er tilgængelige i det nuværende build af spillet.

I [bindingskataloget](./bindings) kan du læse, hvordan wrappere virker. På [siderne om CCK-komponenter](/cck/) kan du se, hvad de enkelte komponenter gør.

## `CVR.CCK`

```lua
CCK = require("CVR.CCK")
```

Modulet registrerer 83 CCK-typer. Tabellerne nedenfor grupperer dem efter formål.

### Avatarer og gribbare objekter

| Type med wrapper | Oversigt |
| --- | --- |
| `CVRAvatar` | Komponenten på avatarens rodobjekt. `voicePitch`, `voiceGain`, indstillinger for visemer, `CVRAvatarVisemeMode` og `CVRAvatarVoiceParent`. |
| `CVRAvatarAdvancedTaggingEntry` | En post i avatarens avancerede mærkning med mærketype og mærkemaske. |
| `CVRPickupObject` | Komponent til gribbare objekter med `gripType`, `maximumGrabDistance`, `autoHold`, `disallowTheft`, `IsPickedUp`, `GrabbedBy`, `HeldBy`, `IsHeldByOther` og `IsGrabbedByMe`. |
| `CVRAttachment` | Fastgør et objekt til en knogle eller tracker. Se `AttachmentType`, `BoneType` og `TrackerType`. |
| `Pickupable`, `SnappingReference`, `CVRSnappingPoint` | Gør det muligt at gribe og fastgøre props. |

### Avancerede avatarindstillinger

| Type med wrapper | Oversigt |
| --- | --- |
| `CVRAdvancedAvatarSettingsPointer` | Instans af en menupointer. |
| `CVRAdvancedAvatarSettingsTrigger` | Triggerzone i de avancerede avatarindstillinger og mål for en pointer. |

### Spawnables og netværkssynkroniseret tilstand

| Type med wrapper | Oversigt |
| --- | --- |
| `CVRSpawnable` | Komponenten på proppens rodobjekt. `props`, `subSyncs`, metadata om spawn, `SpawnableType` og `PropPrivacy`. |
| `CVRSpawnableValue` | En synkroniseret værdi på en spawnable. |
| `CVRSpawnableMenuValue` | En værdi på en spawnable, der er bundet til menuen. Oprettes med `CCK.NewCVRSpawnableMenuValue()`. |
| `CVRSpawnableSubSync` | Synkroniserer en underliggende transform på en spawnable. Oprettes med `CCK.NewCVRSpawnableSubSync()`. |
| `CVRSpawnableTrigger` | Triggerzone på en spawnable. |
| `CVRObjectSync`, `CVRObjectSyncTask` | Generel netværkssynkronisering af objekter og den opgave, der styrer den (`TaskType`). |
| `CVRParameterStream`, `CVRParameterStreamEntry` | Parametre til netværkssynkronisering via parameterstrømme. Se `ReferenceType`. |
| `CVRVariableBuffer` | Fælles variabelbuffer, som flere scripts kan bruge. |

### Drivere

| Type med wrapper | Oversigt |
| --- | --- |
| `AnimatorDriver`, `AnimatorDriverTask`, `CVRAnimatorDriver` | Styrer Animator-parametre ud fra kilder i CCK (`AnimatorType`). |
| `BodyControl`, `BodyControlTask` | Zoner, der slår kroppens IK til eller fra (`BodyMask`). |
| `CVRAudioDriver`, `CVRAudioMaterialParser` | Styrer materialer ud fra lyddata (`AudioDataType`). |
| `CVRMaterialDriver`, `CVRMaterialDriverTask`, `CVRMaterialUpdater`, `CVRGlobalMaterialPropertyUpdater`, `CVRGlobalShaderUpdater` | Styrer materialer og shadere under kørsel (`Type`). |
| `CVRCustomRenderTextureUpdater` | Opdaterer en CRT. |

:::note[Coming in public-nightly]
Fra build 27128313 (2026-12-03) har wrapperen til `CVRCustomRenderTextureUpdater` egenskaben `updatePeriod : float`, som angiver antallet af sekunder mellem opdateringerne. Med `0` opdateres teksturen for hvert billede. Scripts på avatarer, props og verdener kan læse egenskaben på komponenter uanset ejer. Hændelsesscripts har ingen læseadgang. Du kan kun sætte egenskaben på en komponent i dit eget indhold (adgangsområdet `SELF`). Se [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater).
:::

### Interaktion

| Type med wrapper | Oversigt |
| --- | --- |
| `CVRInteractable` | Gør et objekt interaktivt. `CustomTrigger()` udløser handlingerne for objektets brugerdefinerede trigger, og `CustomTriggerAtIndex(int)` udløser en enkelt handling ud fra dens indeks. |
| `CVRInteractableAction` | En handling, der kan bindes (`ActionRegister`, `ExecutionType`, `InteractionFilter`, `InteractionInput` og `InteractionInputModifier`). |
| `CVRInteractableActionData`, `CVRInteractableActionOperation` | Data af en bestemt type for en operation i en handling (`ActionType`). |
| `CVRToggleStatePointer`, `CVRToggleStateTrigger` | Zoner til skiftetilstande. |
| `CVRAction` | Komponent, der markerer en handling. |
| `CVRPointer` | Pointerkomponent til menuer og interaktion. |
| `Interactable` | Basistype for interaktive objekter fra `ABI_RC.Core.InteractionSystem.Base`. |

### Verdener og instanser

| Type med wrapper | Oversigt |
| --- | --- |
| `CVRBuilderSpawnable` | Registrerer spawnables i en verden. |
| `CVRDataStore` | Komponent til verdens datalager. |
| `CVRDistanceConstrain`, `CVRDistanceLod`, `CVRDistanceLodGroup` | Afstandsbaserede begrænsninger og detaljeniveauer (LOD). |
| `CVRMovementParent` | Gør en transform til den overordnede transform for spillerens bevægelse. |
| `CVRNavController` | Styrer AI-navigation via NavMesh. |
| `CVRObjectCatalogCategory`, `CVRObjectCatalogEntry`, `CVRObjectLibrary` | Objektkataloger og objektbiblioteker til verdener. |
| `CVRMirror` | Spejlkomponent. |
| `CVRPortalMarker` | Markerer en portals destination. |
| `CVRSkyboxManipulator` | Styrer skyboxen under kørsel. |
| `CVRCameraHelper` | Funktioner til kameraets synsvolumen. |
| `CVRBlitter` | Udfører blit-kopiering til renderteksturer. |
| `CVRSharedPhysicsController` | Styrer en fælles fysikscene. |
| `FluidVolume` | Volumen, som spillere kan svømme i. |
| `GravityZone` | Tilsidesætter tyngdekraften inden for zonen. |
| `GameInstanceController` | Controller for en enkelt instans. |
| `ScoreBoardController`, `ScoreBoardDisplayElementsTeam` | Brugerflade til pointtavlen. |
| `ControlPoint` | Erobringspunkt, der fungerer som mål i spillet. |

### Haptik og ansigtssporing

| Type med wrapper | Oversigt |
| --- | --- |
| `CVRHapticZone`, `CVRHapticAreaChest` | Haptiske zoner. |
| `CVRFaceTracking` | Adgang til ansigtssporingens parametre. |
| `CVRParticleSound` | Afspiller lyd, når partikler kolliderer. |

:::note[Coming in public-nightly]
Fra build 27075534 (2026-12-02) har wrapperen til `CVRFaceTracking` medlemmerne nedenfor. Ligesom med wrapperens eksisterende egenskaber kan scripts på avatarer, props og verdener læse dem på komponenter uanset ejer. Hændelsesscripts har ingen læseadgang. Du kan kun sætte de to `PauseBuiltIn`-egenskaber på en komponent i dit eget indhold (adgangsområdet `SELF`). Du kalder den statiske hjælpefunktion via `CCK.CVRFaceTracking`. Se [CVR Face Tracking](/cck/components/cvr-face-tracking) for at se, hvad medlemmerne styrer.

| Medlem | Beskrivelse |
| --- | --- |
| `PauseBuiltInBlinking : bool` | Kan læses og skrives. Angiver, om komponenten må sætte det indbyggede blink på pause, når den knytter et udtryk for lukkede øjne til en parameter. |
| `PauseBuiltInGaze : bool` | Kan læses og skrives. Angiver, om komponenten må sætte den indbyggede øjenbevægelse på pause, når den knytter et udtryk for blikretning til en parameter. |
| `AnySyncExpressions(components, out eyes, out mouth) : bool` | Statisk metode. Returnerer sand, hvis mindst én aktiv komponent på listen har ansigtssporing slået til og ved sin seneste lokale opdatering behandlede øjensporing med tilgængelige data (`FaceMesh` angivet og Unified Expressions aktiv) eller mundsporing med tilgængelige data (uanset tilstand). `eyes` og `mouth` angiver, hvilken sporing der blev behandlet. Kun lokale kopier tæller med. |

Build 27128313 (2026-12-03) fjerner de øvrige medlemmer, som kom med build 27075534. Det gælder `IsLocal`, `OverridesBlinking`, `OverridesGaze`, `SyncUpdatedEyeExpressions`, `SyncUpdatedMouthExpressions` og de statiske metoder `AnyBlinkingOverride` og `AnyGazeOverride`. Bruger dit script dem i det tidligere nightly-build, skal du fjerne kaldene.
:::

### Kamp og skade

| Type med wrapper | Oversigt |
| --- | --- |
| `CombatSystem` | Regler for kamp (`RespawnBehavior`). |
| `Damage`, `DamageHit` | Skadeshændelser. |
| `Health`, `ObjectHealth` | Komponenter til livspoint. |
| `GunController` | Styrer skydevåben. |
| `ForceApplicator` | Påfører et skub eller slår målet tilbage. |
| `PhysicsInfluencer` | Påvirker fysikken for et enkelt objekt. |

### Video

| Type med wrapper | Oversigt |
| --- | --- |
| `CVRVideoPlayer` | Videoafspiller med `Play`, `Pause`, `Next`, `Previous`, `SetVideo`, `SetTime`, `IsPlaying`, `CurrentPlaylist` og `CurrentPlaylistVideo` (`PlayerState`). |
| `CVRVideoPlayerPlaylist`, `CVRVideoPlayerPlaylistEntity` | Afspiller videoer fra en afspilningsliste. |

### Shadere

| Type med wrapper | Oversigt |
| --- | --- |
| `PlayerMaterialParser` | Fortolker globale shaderværdier for hver spiller. |

### Forbindelsen til Lua-scripts

| Type med wrapper | Oversigt |
| --- | --- |
| `CVRBaseLuaBehaviour` | Basisklasse for alle CVR Lua behaviours. Se [Lua-komponenter](./lua-behaviour). |
| `CVRLuaClientBehaviour` | Lua behaviour, der kører på klienten på en prop eller avatar. |
| `CVRBaseLuaBehaviour.BoundObject` | Struct, der svarer til en række i `BoundObjects` med navn og reference. |
| `CVRAssetInfo` | `AssetType`, GUID og uploadoplysninger på assettets rodobjekt. |

### CCK-modulets enumtyper uden en wrapperinstans

`CVR_CCKLuaModule` registrerer enumtyperne med `UserData.CreateStatic`, så du kan skrive `CCK.PropPrivacy.Private` direkte. De registrerede enumtyper er `ActionRegister`, `ActionType`, `AnimatorType`, `AssetType`, `AttachmentType`, `AudioDataType`, `BodyMask`, `BoneType`, `CVRAvatarVisemeMode`, `CVRAvatarVoiceParent`, `ExecutionType`, `GripType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`, `PlayerState`, `PropPrivacy`, `ReferenceType`, `RespawnBehavior`, `SpawnableType`, `Tags`, `TaskType`, `TrackerType` og `Type` (`CVRMaterialDriverTask.Type`).

### CCK-modulets konstruktører

De fleste CCK-typer får du fra scenen. Du kan oprette nogle få af dem direkte i Lua med disse konstruktører.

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

| Type med wrapper | Oversigt |
| --- | --- |
| `RCC` | Modulets primære grænseflade. |
| `RCC_CarControllerV3` | Controller til køretøjets gas, bremse, styring, gear, lydindstillinger og hjulskader. |
| `RCC_CarControllerV3.ConfigureVehicleSubsteps` | Struct med indstillinger for deltrin i fysiksimuleringen. |
| `RCC_CarControllerV3.Gear` | Struct med udvekslingen for hvert gear. |
| `RCC_Camera`, `RCC_CinematicCamera` | Kameraopsætninger til køretøjer. |
| `RCC_Caliper`, `RCC_Exhaust`, `RCC_Light`, `RCC_Mirror` | Visuelle dele til køretøjer. |
| `RCC_Core`, `RCC_Settings`, `RCC_Version`, `RCC_AssetPaths` | Global tilstand og konfiguration for RCC. |
| `RCC_FuelStation`, `RCC_RepairStation`, `RCC_Teleporter`, `RCC_Waypoint`, `RCC_SceneManager` | Komponenter, som du placerer i verdenen for at understøtte køretøjer. |
| `RCC_Inputs` | Struct med input til gas, bremse, styring, håndbremse og kobling. |

Modulets enumtyper er `AudioType`, `IndicatorsOn`, `WheelDamage` og `WheelType`. De ligger alle under `RCC_CarControllerV3`.
