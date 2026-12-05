---
title: "Bindinger for CCK og RCC"
description: "CCK-komponenter og typer fra Realistic Car Controller som er tilgjengelige fra Lua i ChilloutVR gjennom modulene CVR.CCK og RCC."
tags: [lua, api, bindings, cck]
source: "ABI.Scripting.CVRSTL.Common.Modules.CVR_CCKLuaModule (Assembly-CSharp.dll)"
sourceHash: "3e9728a02135"
---

To moduler gir Lua tilgang til CCK-komponenter og kjøretøy. `require("CVR.CCK")` gjør 83 CCK-komponenttyper tilgjengelige sammen med tilhørende enum-typer og noen konstruktører. Med `require("RCC")` får du tilgang til 20 typer fra Realistic Car Controller. Hvis du tilpasser et eldre skript, må du ta høyde for at `CVRAvatarPickupMarker`, `SpawnablePickupMarker` og videospillerens `ControlPermission` ikke lenger er tilgjengelige i gjeldende spillbygg.

[Bindingsoversikten](./bindings) forklarer hvordan innpakningene fungerer. På [sidene om CCK-komponentene](/cck/) kan du lese hva hver komponent gjør.

## `CVR.CCK`

```lua
CCK = require("CVR.CCK")
```

Modulen registrerer 83 CCK-typer. Tabellene nedenfor grupperer dem etter bruksområde.

### Avatarer og objekter du kan gripe

| Innpakket type | Kort beskrivelse |
| --- | --- |
| `CVRAvatar` | Avatarens rotkomponent. `voicePitch`, `voiceGain`, viseminnstillinger, `CVRAvatarVisemeMode`, `CVRAvatarVoiceParent`. |
| `CVRAvatarAdvancedTaggingEntry` | En oppføring for avansert merking av en avatar (merketype og merkemaske). |
| `CVRPickupObject` | Lar deg gripe objektet. `gripType`, `maximumGrabDistance`, `autoHold`, `disallowTheft`, `IsPickedUp`, `GrabbedBy`, `HeldBy`, `IsHeldByOther`, `IsGrabbedByMe`. |
| `CVRAttachment` | Fester et objekt til et bein eller en sporingsenhet. `AttachmentType`, `BoneType`, `TrackerType`. |
| `Pickupable`, `SnappingReference`, `CVRSnappingPoint` | Lar deg gripe rekvisitter og feste dem til festepunkter. |

### Avanserte avatarinnstillinger

| Innpakket type | Kort beskrivelse |
| --- | --- |
| `CVRAdvancedAvatarSettingsPointer` | En instans av en menypeker. |
| `CVRAdvancedAvatarSettingsTrigger` | Utløsersone for AAS som fungerer som mål for pekeren. |

### Objekter som kan settes ut og tilstand over nettverket

| Innpakket type | Kort beskrivelse |
| --- | --- |
| `CVRSpawnable` | Rekvisittens rotkomponent. `props`, `subSyncs`, metadata for utsetting, `SpawnableType`, `PropPrivacy`. |
| `CVRSpawnableValue` | Én synkronisert verdi på et objekt som kan settes ut. |
| `CVRSpawnableMenuValue` | Verdi på et objekt som kan settes ut, knyttet til menyen (opprettes med `CCK.NewCVRSpawnableMenuValue()`). |
| `CVRSpawnableSubSync` | Delsynkronisering av en Transform på et objekt som kan settes ut (opprettes med `CCK.NewCVRSpawnableSubSync()`). |
| `CVRSpawnableTrigger` | Utløsersone på et objekt som kan settes ut. |
| `CVRObjectSync`, `CVRObjectSyncTask` | Generell synkronisering av objekter over nettverket og driveroppgaven som styrer den (`TaskType`). |
| `CVRParameterStream`, `CVRParameterStreamEntry` | Parametere i en nettverksstrøm, blant annet `ReferenceType`. |
| `CVRVariableBuffer` | Variabelbuffer som deles mellom skript. |

### Drivere

| Innpakket type | Kort beskrivelse |
| --- | --- |
| `AnimatorDriver`, `AnimatorDriverTask`, `CVRAnimatorDriver` | Styrer Animator-parametere fra CCK-kilder (`AnimatorType`). |
| `BodyControl`, `BodyControlTask` | Soner som slår av eller på IK for kroppen (`BodyMask`). |
| `CVRAudioDriver`, `CVRAudioMaterialParser` | Styrer materialer ut fra lyddata (`AudioDataType`). |
| `CVRMaterialDriver`, `CVRMaterialDriverTask`, `CVRMaterialUpdater`, `CVRGlobalMaterialPropertyUpdater`, `CVRGlobalShaderUpdater` | Styrer materialer og shadere mens skriptet kjører (`Type`). |
| `CVRCustomRenderTextureUpdater` | Oppdaterer en Custom Render Texture. |

:::note[Kommer i public-nightly]
Fra og med bygg 27128313 (2026-12-03) har innpakningen for `CVRCustomRenderTextureUpdater` egenskapen `updatePeriod : float`. Verdien angir antall sekunder mellom oppdateringer (`0` oppdaterer for hvert bilde). Avatar-, rekvisitt- og verdensskript kan lese verdien uansett hvem som eier komponenten. Hendelsesskript har ingen tilgang. Du kan bare sette verdien på en komponent i ditt eget innhold (tilgangsområdet `SELF`). Se [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater).
:::

### Interaksjon

| Innpakket type | Kort beskrivelse |
| --- | --- |
| `CVRInteractable` | Gjør et objekt interaktivt. `CustomTrigger()` kjører handlingene som bruker en egendefinert utløser, og `CustomTriggerAtIndex(int)` kjører én handling ut fra indeksen. |
| `CVRInteractableAction` | Én handling som kan bindes (`ActionRegister`, `ExecutionType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`). |
| `CVRInteractableActionData`, `CVRInteractableActionOperation` | Data for en operasjon i en handling, med typen angitt av `ActionType`. |
| `CVRToggleStatePointer`, `CVRToggleStateTrigger` | Soner for tilstandsvalg. |
| `CVRAction` | Komponent som markerer en handling. |
| `CVRPointer` | Pekerkomponent for menyer og interaksjon. |
| `Interactable` | Basistype for interaktive objekter fra `ABI_RC.Core.InteractionSystem.Base`. |

### Verden og instans

| Innpakket type | Kort beskrivelse |
| --- | --- |
| `CVRBuilderSpawnable` | Registrerer objekter som kan settes ut, i verdenen. |
| `CVRDataStore` | Komponent som lagrer data for verdenen. |
| `CVRDistanceConstrain`, `CVRDistanceLod`, `CVRDistanceLodGroup` | Avstandsbaserte begrensninger og detaljnivåer (LOD). |
| `CVRMovementParent` | Gjør en Transform til forelder for spillerens bevegelser. |
| `CVRNavController` | Styrer navigasjon med NavMesh for KI. |
| `CVRObjectCatalogCategory`, `CVRObjectCatalogEntry`, `CVRObjectLibrary` | Objektkataloger og objektbiblioteker for verdenen. |
| `CVRMirror` | Speilkomponent. |
| `CVRPortalMarker` | Markerer målet for en portal. |
| `CVRSkyboxManipulator` | Styrer skyboksen mens spillet kjører. |
| `CVRCameraHelper` | Hjelpeklasse for kameraets synsvolum. |
| `CVRBlitter` | Kopierer til en RenderTexture med blit. |
| `CVRSharedPhysicsController` | Kontroller for den delte fysikkscenen. |
| `FluidVolume` | Volum du kan svømme i. |
| `GravityZone` | Overstyrer tyngdekraften i sonen. |
| `GameInstanceController` | Kontroller for én instans. |
| `ScoreBoardController`, `ScoreBoardDisplayElementsTeam` | Grensesnitt for poengtavlen. |
| `ControlPoint` | Kontrollpunkt som kan erobres. |

### Haptikk og ansiktssporing

| Innpakket type | Kort beskrivelse |
| --- | --- |
| `CVRHapticZone`, `CVRHapticAreaChest` | Haptiske soner. |
| `CVRFaceTracking` | Gir tilgang til parametere for ansiktssporing. |
| `CVRParticleSound` | Spiller av lyd ved partikkelkollisjon. |

:::note[Kommer i public-nightly]
Fra og med bygg 27075534 (2026-12-02) har innpakningen for `CVRFaceTracking` medlemmene nedenfor. Tilgangen er den samme som for egenskapene innpakningen allerede har. Avatar-, rekvisitt- og verdensskript kan lese dem uansett hvem som eier komponenten. Hendelsesskript har ingen tilgang. Du kan bare sette de to `PauseBuiltIn`-egenskapene på en komponent i ditt eget innhold (tilgangsområdet `SELF`). Den statiske hjelpefunksjonen finner du under `CCK.CVRFaceTracking`. Se [CVR Face Tracking](/cck/components/cvr-face-tracking) for hva medlemmene styrer.

| Medlem | Beskrivelse |
| --- | --- |
| `PauseBuiltInBlinking : bool` | Kan leses og skrives. Angir om komponenten kan sette den innebygde blunkingen på pause når den tilordner et uttrykk for lukket øye. |
| `PauseBuiltInGaze : bool` | Kan leses og skrives. Angir om komponenten kan sette de innebygde øyebevegelsene på pause når den tilordner et uttrykk for blikkretning. |
| `AnySyncExpressions(components, out eyes, out mouth) : bool` | Statisk. Returnerer sann hvis minst én aktiv komponent i listen hadde ansiktssporing på og i sin siste lokale oppdatering behandlet øyeuttrykk (`FaceMesh` angitt, Unified Expressions-modus) mens øyesporingsdata var tilgjengelige, eller munnuttrykk (i en av de to modusene) mens munnsporingsdata var tilgjengelige. `eyes` og `mouth` viser hvilke uttrykk som ble behandlet. Kopier fra andre klienter teller aldri med. |

Bygg 27128313 (2026-12-03) fjerner de øvrige medlemmene fra bygg 27075534. Det gjelder `IsLocal`, `OverridesBlinking`, `OverridesGaze`, `SyncUpdatedEyeExpressions`, `SyncUpdatedMouthExpressions` og de statiske medlemmene `AnyBlinkingOverride` og `AnyGazeOverride`. Hvis skriptet ditt bruker dem fra det tidligere nattlige bygget, må du fjerne bruken av dem.
:::

### Kamp og skade

| Innpakket type | Kort beskrivelse |
| --- | --- |
| `CombatSystem` | Kampregler (`RespawnBehavior`). |
| `Damage`, `DamageHit` | Skadehendelser. |
| `Health`, `ObjectHealth` | Komponenter for helsepoeng. |
| `GunController` | Våpenkontroller. |
| `ForceApplicator` | Påfører kraft som skyver objektet bort. |
| `PhysicsInfluencer` | Påvirker fysikken til enkeltobjekter. |

### Video

| Innpakket type | Kort beskrivelse |
| --- | --- |
| `CVRVideoPlayer` | Videospiller med `Play`, `Pause`, `Next`, `Previous`, `SetVideo`, `SetTime`, `IsPlaying`, `CurrentPlaylist` og `CurrentPlaylistVideo` (`PlayerState`). |
| `CVRVideoPlayerPlaylist`, `CVRVideoPlayerPlaylistEntity` | Avspilling av spillelister. |

### Shadere

| Innpakket type | Kort beskrivelse |
| --- | --- |
| `PlayerMaterialParser` | Tolker globale shaderverdier per spiller. |

### Kobling til Lua-skript

| Innpakket type | Kort beskrivelse |
| --- | --- |
| `CVRBaseLuaBehaviour` | Basisklasse for alle Lua Behaviour-komponenter i CVR. Se [Lua Behaviour](./lua-behaviour). |
| `CVRLuaClientBehaviour` | Lua Behaviour som kjører på klienten, på rekvisitter og avatarer. |
| `CVRBaseLuaBehaviour.BoundObject` | Struktur for én rad i `BoundObjects`, med navn og referanse. |
| `CVRAssetInfo` | `AssetType`, GUID og opplastingsinformasjon på ressursens rotobjekt. |

### Enum-typer i CCK-modulen (tilgjengelige uten en innpakningsinstans)

`CVR_CCKLuaModule` registrerer dem med `UserData.CreateStatic`, så du kan skrive `CCK.PropPrivacy.Private` direkte. Modulen registrerer `ActionRegister`, `ActionType`, `AnimatorType`, `AssetType`, `AttachmentType`, `AudioDataType`, `BodyMask`, `BoneType`, `CVRAvatarVisemeMode`, `CVRAvatarVoiceParent`, `ExecutionType`, `GripType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`, `PlayerState`, `PropPrivacy`, `ReferenceType`, `RespawnBehavior`, `SpawnableType`, `Tags`, `TaskType`, `TrackerType` og `Type` (`CVRMaterialDriverTask.Type`).

### Konstruktører i CCK-modulen

Du henter de fleste CCK-typene fra scenen. Noen kan du opprette direkte fra Lua.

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

| Innpakket type | Kort beskrivelse |
| --- | --- |
| `RCC` | Hovedgrensesnittet for RCC. |
| `RCC_CarControllerV3` | Kjøretøykontroller for gass, brems, styring, gir, lydinnstillinger og hjulskader. |
| `RCC_CarControllerV3.ConfigureVehicleSubsteps` | Struktur med innstillinger for delsteg i fysikksimuleringen. |
| `RCC_CarControllerV3.Gear` | Struktur med utvekslingsforhold for hvert gir. |
| `RCC_Camera`, `RCC_CinematicCamera` | Kamerarigger for kjøretøy. |
| `RCC_Caliper`, `RCC_Exhaust`, `RCC_Light`, `RCC_Mirror` | Visuelle deler på kjøretøyet. |
| `RCC_Core`, `RCC_Settings`, `RCC_Version`, `RCC_AssetPaths` | Global tilstand og globale innstillinger for RCC. |
| `RCC_FuelStation`, `RCC_RepairStation`, `RCC_Teleporter`, `RCC_Waypoint`, `RCC_SceneManager` | Støttefunksjoner for kjøretøy som plasseres i verdenen. |
| `RCC_Inputs` | Struktur for inndata (gass, brems, styring, håndbrems og clutch). |

Modulen har enum-typene `AudioType`, `IndicatorsOn`, `WheelDamage` og `WheelType`. Alle ligger under `RCC_CarControllerV3`.
