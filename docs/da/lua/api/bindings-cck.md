---
title: "Bindinger til CCK og RCC"
description: "CCK-komponenter og typer fra Realistic Car Controller, som Lua i ChilloutVR har adgang til via modulerne CVR.CCK og RCC."
tags: [lua, api, bindings, cck]
source: "ABI.Scripting.CVRSTL.Common.Modules.CVR_CCKLuaModule (Assembly-CSharp.dll)"
sourceHash: "8c5786ddcee1"
---

Lua har adgang til CCK-komponenter og køretøjer gennem to moduler. `require("CVR.CCK")` stiller 83 CCK-komponenttyper til rådighed sammen med deres enumtyper og enkelte konstruktører, mens `require("RCC")` giver adgang til 20 typer fra Realistic Car Controller. Hvis du porterer et ældre script, skal du være opmærksom på, at `CVRAvatarPickupMarker`, `SpawnablePickupMarker` og videoafspillerens `ControlPermission` ikke længere er tilgængelige i det nuværende spilbuild.

Tabellerne nedenfor giver et overblik over hver type uden at opregne alle medlemmer. [Bindingskataloget](./bindings) beskriver, hvordan Unity- og CCK-typer fungerer i Lua, og [siderne om CCK-komponenter](/cck/) forklarer, hvad hver komponent gør. Et script kan læse alle komponenter, det har en reference til. Skrivning til felter og kald til de fleste metoder kræver, at komponenten ligger i dit eget indhold. Visse metoder kan dog kaldes uanset komponentens ejer, f.eks. `CVRSpawnable.SetValue`, de fleste metoder i `CVRPickupObject` (`ForcePickup`, `ForceRelease`, `ResetLocation`, `SetAutoHold`, skrivemetoderne til respawn, `UseDown` og `UseUp`), `CVRAttachment.DeAttach`, skademetoderne i `Health`, `ObjectHealth` og `CombatSystem`, `CVRAudioDriver.PlaySound` samt `CallGlobalFunction`, `Crash` og `Destroy` på en `CVRLuaClientBehaviour`. Scripts på andet indhold kan også kalde disse metoder på dine props, så sørg for, at proppen kan håndtere kald udefra.

## `CVR.CCK` [#cvrcck]

```lua
CCK = require("CVR.CCK")
```

Modulet indeholder 83 CCK-typer, som nedenfor er grupperet efter funktion. Enkelte typer virker kun i verdensscripts, nemlig `CVRVideoPlayer` og de tilhørende afspilningslister samt `CVRVariableBuffer`.

### Avatarer og gribbare objekter [#avatar--pickup]

| Type | Oversigt |
| --- | --- |
| `CVRAvatar` | Avatarens rodkomponent med `viewPosition`, `voicePosition`, `voiceParent`, `useVisemeLipsync`, `visemeMode`, indstillinger for blink og øjenbevægelser, `WornByMe`, `WornByFriend`, `GetViewWorldPosition` og `GetVoiceWorldPosition`. |
| `CVRAvatarAdvancedTaggingEntry` | En post til avanceret mærkning af en avatar med mærketype og mærkemaske. |
| `CVRPickupObject` | Komponent til gribbare objekter med `gripType`, `maximumGrabDistance`, `autoHold`, `disallowTheft`, `IsPickedUp`, `GrabbedBy`, `HeldBy`, `IsHeldByOther`, `IsGrabbedByMe` og `ControllerRay`. |
| `CVRAttachment` | Fastgørelse af et objekt til en knogle eller tracker med `attachmentType`, `boneType`, `trackerType`, `IsAttached`, `Attach` og `DeAttach`. |
| `Pickupable`, `SnappingReference`, `CVRSnappingPoint` | Understøtter gribning og fastgørelse af props. |

### Advanced Avatar Settings [#advanced-avatar-settings]

| Type | Oversigt |
| --- | --- |
| `CVRAdvancedAvatarSettingsPointer` | Instans af en menupointer. |
| `CVRAdvancedAvatarSettingsTrigger` | Triggerzone i AAS, der fungerer som mål for en pointer. |

### Props og netværkssynkroniseret tilstand [#spawnable--networked-state]

| Type | Oversigt |
| --- | --- |
| `CVRSpawnable` | Proppens rodkomponent med `syncValues`, `subSyncs`, `SetValue`, `IsMine`, `SpawnedByMe`, `ownerId`, `propPrivacy`, `spawnableType` og `Delete`. Et kald til `Delete()` på din egen prop fjerner den for alle, hvis klienten tilhørende spilleren, der spawnede proppen, foretager kaldet. På andre klienter skjuler kaldet kun proppen lokalt. `ForceUpdate` og `SetSyncTickRate` findes stadig, så ældre scripts kan indlæses, men metoderne har ingen virkning. |
| `CVRSpawnableValue` | En synkroniseringsværdi på en prop. |
| `CVRSpawnableMenuValue` | Propværdi knyttet til menuen (oprettes med `CCK.NewCVRSpawnableMenuValue()`). |
| `CVRSpawnableSubSync` | Delsynkronisering af en props underliggende transform (oprettes med `CCK.NewCVRSpawnableSubSync()`). |
| `CVRSpawnableTrigger` | Triggerzone på en prop. |
| `CVRObjectSync`, `CVRObjectSyncTask` | Synkroniserer for alle i instansen, hvor et objekt i verdenen befinder sig, hvordan det er roteret, om det er aktivt, og hvem der holder det. Se [CVR Object Sync](/cck/components/cvr-object-sync). |
| `CVRParameterStream`, `CVRParameterStreamEntry` | Overfører spilværdier som tid, input og sporingsdata til Animator-parametre, variabelbuffere eller synkroniseringsværdier. Se [CVR Parameter Stream](/cck/components/cvr-parameter-stream). |
| `CVRVariableBuffer` | En float-værdi, som andre CCK-komponenter kan læse og styre, med `value`, `defaultValue` og `SetValue`. Kun til verdensscripts. |

### Drivere [#drivers]

| Type | Oversigt |
| --- | --- |
| `AnimatorDriver`, `AnimatorDriverTask`, `CVRAnimatorDriver` | `AnimatorDriver` er den tilstandsadfærd, der ændrer Animator-parametre, når en tilstand aktiveres eller forlades. `CVRAnimatorDriver` kopierer værdier fra animerede pladser til parametre i andre Animator-komponenter. Se [Animator Driver](/cck/state-behaviours/animator-driver) og [CVR Animator Driver](/cck/components/cvr-animator-driver). |
| `BodyControl`, `BodyControlTask` | Tilstandsadfærd, der slår den lokale spillers IK for en kropsdel til eller fra. Se [BodyControl](/cck/state-behaviours/body-control). |
| `CVRAudioDriver`, `CVRAudioMaterialParser` | `CVRAudioDriver` skifter mellem lydklip på en Audio Source (`PlaySound`, `PlayNext`, `PlayPrev`). `CVRAudioMaterialParser` kopierer lyddata til shaderparametre. |
| `CVRMaterialDriver`, `CVRMaterialDriverTask`, `CVRMaterialUpdater`, `CVRGlobalMaterialPropertyUpdater`, `CVRGlobalShaderUpdater` | Ændrer materiale- og shaderegenskaber ud fra animerede pladser, objektets hastighed eller globale værdier. |
| `CVRCustomRenderTextureUpdater` | Opdaterer en brugerdefineret rendertekstur (CRT). |

`CVRCustomRenderTextureUpdater` har egenskaben `updatePeriod : float`, som angiver antallet af sekunder mellem opdateringerne (`0` giver en opdatering for hvert billede). Alle scripts kan læse egenskaben, men kun på en komponent i dit eget indhold kan du ændre den. Se [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater).

### Interaktion [#interaction]

| Type | Oversigt |
| --- | --- |
| `CVRInteractable` | Markerer et objekt som interaktivt. `CustomTrigger()` udløser objektets handlinger for den brugerdefinerede trigger, og `CustomTriggerAtIndex(int)` udløser en enkelt handling på det angivne indeks. |
| `CVRInteractableAction` | En handling, der kan bindes (`ActionRegister`, `ExecutionType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`). |
| `CVRInteractableActionData`, `CVRInteractableActionOperation` | En handlings nyttedata til en operation af en bestemt type (`ActionType`). |
| `CVRToggleStatePointer`, `CVRToggleStateTrigger` | Zoner for skiftetilstande. |
| `CVRAction` | Markørkomponent til en handling. |
| `CVRPointer` | Pointerkomponent til menuer og interaktion. |
| `Interactable` | Basistype for `CVRInteractable`, så disse skrivebeskyttede medlemmer findes også på en `CVRInteractable`. `IsHovering` og `IsInteracting` angiver, om den lokale spiller henholdsvis peger på objektet eller holder interaktionsknappen nede på det. `HoveringController` og `InteractingController` returnerer den lokale spillers [`ControllerRay`](./bindings#cvr), der udfører handlingen (et tomt objekt, hvis der ingen er, så kontrollér først `IsHovering` eller `IsInteracting`). `HoveringControllers` og `InteractingControllers` returnerer en liste over alle disse stråler. `IsInteractable` angiver, om interaktionsknappen overhovedet virker på objektet, `CanInteract` om objektet er ledigt til brug lige nu, `AllowMultipleInteractions` om flere stråler kan interagere samtidig (aldrig på en `CVRInteractable`), og `IsInteractableWithinRange(position)` om `position` er tæt nok på til at interagere med objektet. |

### Verdener og instanser [#world--instance]

| Type | Oversigt |
| --- | --- |
| `CVRBuilderSpawnable` | Registrering af props i verdenen. |
| `CVRDataStore` | Komponent til en verdens datalager. |
| `CVRDistanceConstrain`, `CVRDistanceLod`, `CVRDistanceLodGroup` | Afstandsafhængige begrænsninger og detaljeniveauer (LOD). |
| `CVRMovementParent` | Gør en transform til overordnet transform for spillerens bevægelse. |
| `CVRNavController` | Styring af AI-navigation via NavMesh. |
| `CVRObjectCatalogCategory`, `CVRObjectCatalogEntry`, `CVRObjectLibrary` | Objektkataloger og objektbiblioteker til verdener. |
| `CVRMirror` | Spejlkomponent. |
| `CVRPortalMarker` | Markør for portalens destination. |
| `CVRSkyboxManipulator` | Styring af skyboxen under kørsel. |
| `CVRCameraHelper` | Hjælpefunktioner til kameraets synsfrustum. |
| `CVRBlitter` | Blit-kopiering til renderteksturer. |
| `CVRSharedPhysicsController` | Controller for en fælles fysikscene. |
| `FluidVolume` | Område, hvor spillere kan svømme. |
| `GravityZone` | Overstyrer tyngdekraften inden for en zone. |
| `GameInstanceController` | Controller til den enkelte instans. |
| `ScoreBoardController`, `ScoreBoardDisplayElementsTeam` | Pointtavlens brugerflade. |
| `ControlPoint` | Erobringspunkt som spilmål. |

### Haptik og ansigtssporing [#haptics--face-tracking]

| Type | Oversigt |
| --- | --- |
| `CVRHapticZone`, `CVRHapticAreaChest` | Haptiske zoner. |
| `CVRFaceTracking` | Adgang til parametre for ansigtssporing. |
| `CVRParticleSound` | Afspiller lyd, når partikler kolliderer. |

`CVRFaceTracking` har nedenstående medlemmer ud over komponentens almindelige felter. Alle scripts kan læse dem, men du kan kun ændre de to `PauseBuiltIn`-egenskaber på komponenter i dit eget indhold. Se [CVR Face Tracking](/cck/components/cvr-face-tracking) for en beskrivelse af, hvad de styrer.

| Medlem | Beskrivelse |
| --- | --- |
| `PauseBuiltInBlinking : bool` | Læse- og skriveadgang. Angiver, om komponenten må sætte det indbyggede blink på pause, når den knytter et udtryk for lukkede øjne til en parameter. |
| `PauseBuiltInGaze : bool` | Læse- og skriveadgang. Angiver, om komponenten må sætte de indbyggede øjenbevægelser på pause, når den knytter et udtryk for blikretning til en parameter. |
| `AnySyncExpressions(components) : bool, bool, bool` | Statisk metode, tilgængelig som `CCK.CVRFaceTracking.AnySyncExpressions`. Den kræver en C#-liste med komponenter til ansigtssporing, som Lua ikke kan oprette. Hvis scriptet i stedet sender en tabel med komponenter hentet via `GetComponent`, opstår der en fejl. Hjælpefunktionen kan derfor ikke bruges fra Lua i det nuværende spilbuild. |

Hvis du skrev et script til nightly-builds før 2026.4.0, skal du fjerne `IsLocal`, `OverridesBlinking`, `OverridesGaze`, `SyncUpdatedEyeExpressions`, `SyncUpdatedMouthExpressions`, `AnyBlinkingOverride` og `AnyGazeOverride`. De blev fjernet igen inden den stabile udgivelse.

### Kamp og skade [#combat--damage]

| Type | Oversigt |
| --- | --- |
| `CombatSystem` | Verdens kampregler for den lokale spillers liv, rustning, skjold og respawn. Se [Combat System](/cck/components/combat-system). |
| `Damage`, `DamageHit` | Skadeshændelser. |
| `Health`, `ObjectHealth` | Komponenter til livspoint. |
| `GunController` | Controller til skydevåben. |
| `ForceApplicator` | Kilde til skub eller tilbageslag. |
| `PhysicsInfluencer` | Fysikpåvirkning af det enkelte objekt. |

### Video [#video]

| Type | Oversigt |
| --- | --- |
| `CVRVideoPlayer` | Kun til verdensscripts. Videoafspiller med `Play`, `Pause`, `Next`, `Previous`, `SetVideo`, `SetTime`, `IsPlaying`, `CurrentPlaylist`, `CurrentPlaylistVideo` og `PlayerState`. |
| `CVRVideoPlayerPlaylist`, `CVRVideoPlayerPlaylistEntity` | Kun til verdensscripts. Afspilningslister og deres poster. |

### Shadere [#shaders]

| Type | Oversigt |
| --- | --- |
| `PlayerMaterialParser` | Fortolker globale shaderværdier for den enkelte spiller. |

### Integration med Lua-scripts [#scripting-bridge]

| Type | Oversigt |
| --- | --- |
| `CVRBaseLuaBehaviour` | Basisklasse for alle CVR Lua-komponenter. Se [Lua-komponenten](./lua-behaviour). |
| `CVRLuaClientBehaviour` | Lua-komponent på props og avatarer, som kører på klienten. |
| `CVRBaseLuaBehaviour.BoundObject` | En post i Bound Objects (navn og reference). |
| `CVRAssetInfo` | `AssetType`, GUID og uploadoplysninger på assetets rodobjekt. |

### CCK-enumtyper [#cck-enums]

Modulet indeholder også CCK's enumtyper, så du kan skrive `CCK.PropPrivacy.owner` direkte (den anden værdi er `CCK.PropPrivacy.everyone`). Enumtyperne er `ActionRegister`, `ActionType`, `AnimatorType`, `AssetType`, `AttachmentType`, `AudioDataType`, `BodyMask`, `BoneType`, `CVRAvatarVisemeMode`, `CVRAvatarVoiceParent`, `ExecutionType`, `GripType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`, `PlayerState`, `PropPrivacy`, `ReferenceType`, `RespawnBehavior`, `SpawnableType`, `Tags`, `TaskType`, `TrackerType`, `Type` (`CVRMaterialDriverTask.Type`).

### Oprettelse af CCK-objekter [#creating-cck-objects]

Scriptet henter instanser af de fleste CCK-typer fra scenen, men enkelte typer kan oprettes fra Lua.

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

| Type | Oversigt |
| --- | --- |
| `RCC` | Modulets centrale indgang. Oprettelse af en instans og brug af typens statiske medlemmer virker kun i verdensscripts. |
| `RCC_CarControllerV3` | Køretøjscontroller med gas, bremse, styring, gear, lydindstillinger og hjulskader. |
| `RCC_CarControllerV3.ConfigureVehicleSubsteps` | Struct til indstilling af fysiksimuleringens deltrin. |
| `RCC_CarControllerV3.Gear` | Struct med udvekslingsforholdet for det enkelte gear. |
| `RCC_Camera`, `RCC_CinematicCamera` | Kamerarigs til køretøjer. |
| `RCC_Caliper`, `RCC_Exhaust`, `RCC_Light`, `RCC_Mirror` | Visuelle køretøjsdele. |
| `RCC_Core`, `RCC_Settings`, `RCC_Version`, `RCC_AssetPaths` | RCC's globale tilstand og konfiguration. |
| `RCC_FuelStation`, `RCC_RepairStation`, `RCC_Teleporter`, `RCC_Waypoint`, `RCC_SceneManager` | Komponenter til køretøjsfunktioner, som placeres i verdenen. |
| `RCC_Inputs` | Struct med input til gas, bremse, styring, håndbremse og kobling. |

Modulet indeholder enumtyperne `AudioType`, `IndicatorsOn`, `WheelDamage` og `WheelType`, som alle er indlejret i `RCC_CarControllerV3`.
