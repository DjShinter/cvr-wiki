---
title: "Bindinger for CCK og RCC"
description: "Oversikt over CCK-komponentene og typene fra Realistic Car Controller som Lua kan bruke i ChilloutVR via CVR.CCK og RCC."
tags: [lua, api, bindings, cck]
source: "ABI.Scripting.CVRSTL.Common.Modules.CVR_CCKLuaModule (Assembly-CSharp.dll)"
sourceHash: "3e9728a02135"
---

Lua har tilgang til CCK-komponenter og kjøretøy gjennom to moduler. `require("CVR.CCK")` gir tilgang til 83 CCK-komponenttyper med tilhørende enum-typer og noen konstruktører, mens `require("RCC")` gir tilgang til 20 typer fra Realistic Car Controller. Skal du portere et eldre skript, må du ta høyde for at `CVRAvatarPickupMarker`, `SpawnablePickupMarker` og videospillerens `ControlPermission` ikke lenger er tilgjengelige fra Lua i gjeldende spillbuild.

[Bindingsoversikten](./bindings) beskriver hvordan innpakningene virker, mens [referansen for CCK-komponenter](/cck/) forklarer hva hver komponent gjør.

## `CVR.CCK` [#cvrcck]

```lua
CCK = require("CVR.CCK")
```

Tabellene viser de 83 CCK-typene modulen registrerer, ordnet etter bruksområde.

### Avatarer og objekter som kan gripes [#avatar--pickup]

| Innpakket type | Kort beskrivelse |
| --- | --- |
| `CVRAvatar` | Komponenten på avatarens rotobjekt, med `voicePitch`, `voiceGain`, viseminnstillinger, `CVRAvatarVisemeMode` og `CVRAvatarVoiceParent`. |
| `CVRAvatarAdvancedTaggingEntry` | Merketype og merkemaske for én oppføring i avatarens avanserte merking. |
| `CVRPickupObject` | Lar spillere gripe objektet. Medlemmer omfatter `gripType`, `maximumGrabDistance`, `autoHold`, `disallowTheft`, `IsPickedUp`, `GrabbedBy`, `HeldBy`, `IsHeldByOther` og `IsGrabbedByMe`. |
| `CVRAttachment` | Fester objektet til et bein eller en sporingsenhet, med innstillingene `AttachmentType`, `BoneType` og `TrackerType`. |
| `Pickupable`, `SnappingReference`, `CVRSnappingPoint` | Gjør det mulig for spillere å gripe propper og sette dem på festepunkter. |

### Advanced Avatar Settings [#advanced-avatar-settings]

| Innpakket type | Kort beskrivelse |
| --- | --- |
| `CVRAdvancedAvatarSettingsPointer` | Instans av pekeren for AAS-menyen. |
| `CVRAdvancedAvatarSettingsTrigger` | Utløsersone i AAS som pekeren kan rettes mot. |

### Propper og nettverkssynkronisert tilstand [#spawnable--networked-state]

| Innpakket type | Kort beskrivelse |
| --- | --- |
| `CVRSpawnable` | Komponenten på proppens rotobjekt, med `props`, `subSyncs`, metadata for utsetting, `SpawnableType` og `PropPrivacy`. |
| `CVRSpawnableValue` | Én verdi som synkroniseres for en prop. |
| `CVRSpawnableMenuValue` | Verdi på en prop med binding til menyen. Opprettes med `CCK.NewCVRSpawnableMenuValue()`. |
| `CVRSpawnableSubSync` | Delsynkronisering av en Transform-komponent på en prop. Opprettes med `CCK.NewCVRSpawnableSubSync()`. |
| `CVRSpawnableTrigger` | Utløsersone for en prop. |
| `CVRObjectSync`, `CVRObjectSyncTask` | Komponent for generell objektsynkronisering over nettverket og oppgaven som driver den (`TaskType`). |
| `CVRParameterStream`, `CVRParameterStreamEntry` | Parametere for strømming over nettverket, med `ReferenceType`. |
| `CVRVariableBuffer` | Felles variabelbuffer for flere skript. |

### Drivere [#drivers]

| Innpakket type | Kort beskrivelse |
| --- | --- |
| `AnimatorDriver`, `AnimatorDriverTask`, `CVRAnimatorDriver` | Bruker verdier fra CCK-kilder til å styre Animator-parametere (`AnimatorType`). |
| `BodyControl`, `BodyControlTask` | Soner som aktiverer eller deaktiverer IK for kroppen (`BodyMask`). |
| `CVRAudioDriver`, `CVRAudioMaterialParser` | Bruker lyddata til å styre materialer (`AudioDataType`). |
| `CVRMaterialDriver`, `CVRMaterialDriverTask`, `CVRMaterialUpdater`, `CVRGlobalMaterialPropertyUpdater`, `CVRGlobalShaderUpdater` | Styring av materialer og shadere under kjøring (`Type`). |
| `CVRCustomRenderTextureUpdater` | Oppdaterer en tekstur av typen Custom Render Texture. |

:::note[Kommer i public-nightly]
Fra og med spillbuild 27128313 (2026-12-03) har innpakningen for `CVRCustomRenderTextureUpdater` egenskapen `updatePeriod : float`, som angir hvor mange sekunder det går mellom oppdateringene (`0` gir én oppdatering per bilde). Avatar-, prop- og verdensskript kan lese verdien uansett hvem som eier komponenten, mens hendelsesskript mangler lesetilgang. Skriptet kan bare sette verdien på en komponent i sitt eget innhold (tilgangsområdet `SELF`). Se [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater).
:::

### Interaksjon [#interaction]

| Innpakket type | Kort beskrivelse |
| --- | --- |
| `CVRInteractable` | Markerer objektet som interaktivt. `CustomTrigger()` kjører handlingene som er knyttet til den egendefinerte utløseren, mens `CustomTriggerAtIndex(int)` kjører handlingen på den angitte indeksen. |
| `CVRInteractableAction` | Én handling med støtte for binding (`ActionRegister`, `ExecutionType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`). |
| `CVRInteractableActionData`, `CVRInteractableActionOperation` | Operasjonsdata for en handling der `ActionType` angir typen. |
| `CVRToggleStatePointer`, `CVRToggleStateTrigger` | Soner som brukes til tilstandsvalg. |
| `CVRAction` | Markørkomponent for handlinger. |
| `CVRPointer` | Peker for menyer og samhandling. |
| `Interactable` | Basistypen i `ABI_RC.Core.InteractionSystem.Base` for interaktive objekter. |

### Verden og instans [#world--instance]

| Innpakket type | Kort beskrivelse |
| --- | --- |
| `CVRBuilderSpawnable` | Verdenskomponent for registrering av propper. |
| `CVRDataStore` | Lagrer data for verdenen. |
| `CVRDistanceConstrain`, `CVRDistanceLod`, `CVRDistanceLodGroup` | Begrensninger og detaljnivåer (LOD) som avhenger av avstand. |
| `CVRMovementParent` | Gjør en Transform-komponent til overordnet referanse for spillerens bevegelse. |
| `CVRNavController` | Bruker NavMesh til å styre navigasjon for KI. |
| `CVRObjectCatalogCategory`, `CVRObjectCatalogEntry`, `CVRObjectLibrary` | Kataloger og biblioteker over objekter i verdenen. |
| `CVRMirror` | Komponent for speil. |
| `CVRPortalMarker` | Markør for portalens mål. |
| `CVRSkyboxManipulator` | Endrer skyboksen under kjøring. |
| `CVRCameraHelper` | Hjelpekomponent for kameraets synsvolum. |
| `CVRBlitter` | Overfører en tekstur til en rendertekstur. |
| `CVRSharedPhysicsController` | Styrer den delte fysikkscenen. |
| `FluidVolume` | Volum der spillere kan svømme. |
| `GravityZone` | Bruker en egen tyngdekraft innenfor sonen. |
| `GameInstanceController` | Styrer én spillinstans. |
| `ScoreBoardController`, `ScoreBoardDisplayElementsTeam` | Brukergrensesnitt for poengtavlen. |
| `ControlPoint` | Kontrollpunkt som spillerne kan erobre. |

### Haptikk og ansiktssporing [#haptics--face-tracking]

| Innpakket type | Kort beskrivelse |
| --- | --- |
| `CVRHapticZone`, `CVRHapticAreaChest` | Soner for haptikk. |
| `CVRFaceTracking` | Tilgang til parametere for ansiktssporing. |
| `CVRParticleSound` | Spiller av lyd når en partikkel kolliderer. |

:::note[Kommer i public-nightly]
Innpakningen for `CVRFaceTracking` fikk medlemmene i tabellen i spillbuild 27075534 (2026-12-02). Tilgangsreglene fra de eksisterende egenskapene gjelder også her. Avatar-, prop- og verdensskript kan lese medlemmene uavhengig av hvem som eier komponenten, mens hendelsesskript mangler lesetilgang. Skriptet kan bare skrive til de to `PauseBuiltIn`-egenskapene på en komponent i sitt eget innhold (tilgangsområdet `SELF`). Den statiske hjelpefunksjonen er tilgjengelig via `CCK.CVRFaceTracking`. [CVR Face Tracking](/cck/components/cvr-face-tracking) beskriver hva medlemmene styrer.

| Medlem | Beskrivelse |
| --- | --- |
| `PauseBuiltInBlinking : bool` | Skriptet kan lese eller angi om komponenten får sette den innebygde blunkingen på pause når den tilordner et uttrykk som angir at øyet er lukket. |
| `PauseBuiltInGaze : bool` | Skriptet kan lese eller angi om komponenten får sette de innebygde øyebevegelsene på pause når den tilordner et uttrykk for blikkretning. |
| `AnySyncExpressions(components, out eyes, out mouth) : bool` | Statisk metode som returnerer sann hvis minst én aktiv komponent i listen med ansiktssporing på behandlet øye- eller munnuttrykk i sin siste lokale oppdatering. Øyeuttrykk teller når `FaceMesh` er angitt, komponenten bruker Unified Expressions, og øyesporingsdata var tilgjengelige. Munnuttrykk teller i begge moduser når munnsporingsdata var tilgjengelige. `eyes` og `mouth` angir hva komponentene behandlet. Metoden teller aldri med kopier fra andre klienter. |

Spillbuild 27128313 (2026-12-03) fjerner de øvrige medlemmene som kom i spillbuild 27075534, nemlig `IsLocal`, `OverridesBlinking`, `OverridesGaze`, `SyncUpdatedEyeExpressions`, `SyncUpdatedMouthExpressions` og de statiske medlemmene `AnyBlinkingOverride` og `AnyGazeOverride`. Bruker skriptet disse medlemmene fra den tidligere nattlige builden, må du fjerne referansene til dem.
:::

### Kamp og skade [#combat--damage]

| Innpakket type | Kort beskrivelse |
| --- | --- |
| `CombatSystem` | Regelsett for kamp (`RespawnBehavior`). |
| `Damage`, `DamageHit` | Hendelser som gjelder skade. |
| `Health`, `ObjectHealth` | Komponenter som håndterer helsepoeng. |
| `GunController` | Kontroller for skytevåpen. |
| `ForceApplicator` | Kilde til skyvekraft eller tilbakeslag. |
| `PhysicsInfluencer` | Påvirker fysikksimuleringen for enkeltobjekter. |

### Video [#video]

| Innpakket type | Kort beskrivelse |
| --- | --- |
| `CVRVideoPlayer` | Tilgang til videospilleren via `Play`, `Pause`, `Next`, `Previous`, `SetVideo`, `SetTime`, `IsPlaying`, `CurrentPlaylist` og `CurrentPlaylistVideo` (`PlayerState`). |
| `CVRVideoPlayerPlaylist`, `CVRVideoPlayerPlaylistEntity` | Typer for avspilling av spillelister. |

### Shadere [#shaders]

| Innpakket type | Kort beskrivelse |
| --- | --- |
| `PlayerMaterialParser` | Tolker globale shaderverdier for hver spiller. |

### Kobling mellom Lua og CCK [#scripting-bridge]

| Innpakket type | Kort beskrivelse |
| --- | --- |
| `CVRBaseLuaBehaviour` | Basisklassen for Lua-skriptkomponentene i ChilloutVR. Se [Lua Behaviour](./lua-behaviour). |
| `CVRLuaClientBehaviour` | Skriptkomponent for Lua på propper og avatarer, med kjøring på klienten. |
| `CVRBaseLuaBehaviour.BoundObject` | Struktur med navn og referanse for én rad i `BoundObjects`. |
| `CVRAssetInfo` | Inneholder `AssetType`, GUID og opplysninger om opplastingen på ressursens rotobjekt. |

### Enum-typer i CCK-modulen (uten instans av innpakningen) [#cck-module-enums-accessed-without-a-wrapper-instance]

Siden `CVR_CCKLuaModule` registrerer enum-typene med `UserData.CreateStatic`, kan skriptet bruke `CCK.PropPrivacy.Private` direkte. Dette gjelder `ActionRegister`, `ActionType`, `AnimatorType`, `AssetType`, `AttachmentType`, `AudioDataType`, `BodyMask`, `BoneType`, `CVRAvatarVisemeMode`, `CVRAvatarVoiceParent`, `ExecutionType`, `GripType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`, `PlayerState`, `PropPrivacy`, `ReferenceType`, `RespawnBehavior`, `SpawnableType`, `Tags`, `TaskType`, `TrackerType` og `Type` (`CVRMaterialDriverTask.Type`).

### Konstruktører i CCK-modulen [#cck-module-constructors]

Som regel henter skriptet CCK-objekter fra scenen, men disse konstruktørene lar skriptet opprette noen typer direkte fra Lua.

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

| Innpakket type | Kort beskrivelse |
| --- | --- |
| `RCC` | RCC-modulens hovedgrensesnitt. |
| `RCC_CarControllerV3` | Kontroller for kjøretøyets gass, brems, styring og gir, samt lydinnstillinger og skader på hjulene. |
| `RCC_CarControllerV3.ConfigureVehicleSubsteps` | Struktur for innstillingene som styrer delstegene i fysikksimuleringen. |
| `RCC_CarControllerV3.Gear` | Struktur som angir utvekslingen for hvert gir. |
| `RCC_Camera`, `RCC_CinematicCamera` | Rigger for kjøretøykameraer. |
| `RCC_Caliper`, `RCC_Exhaust`, `RCC_Light`, `RCC_Mirror` | Kosmetiske deler til kjøretøy. |
| `RCC_Core`, `RCC_Settings`, `RCC_Version`, `RCC_AssetPaths` | Tilstand og innstillinger som gjelder hele RCC. |
| `RCC_FuelStation`, `RCC_RepairStation`, `RCC_Teleporter`, `RCC_Waypoint`, `RCC_SceneManager` | Støttekomponenter som plasseres i verdenen for bruk med kjøretøy. |
| `RCC_Inputs` | Struktur med inndata for gass, brems, styring, håndbrems og clutch. |

Modulens enum-typer `AudioType`, `IndicatorsOn`, `WheelDamage` og `WheelType` ligger alle under `RCC_CarControllerV3`.
