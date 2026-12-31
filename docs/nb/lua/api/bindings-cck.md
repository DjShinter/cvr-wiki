---
title: "Bindinger for CCK og RCC"
description: "CCK-komponenter og typer fra Realistic Car Controller som Lua kan bruke i ChilloutVR via modulene CVR.CCK og RCC."
tags: [lua, api, bindings, cck]
source: "ABI.Scripting.CVRSTL.Common.Modules.CVR_CCKLuaModule (Assembly-CSharp.dll)"
sourceHash: "8c5786ddcee1"
---

To moduler gir Lua tilgang til CCK-komponenter og kjøretøy. `require("CVR.CCK")` gir tilgang til 83 CCK-komponenttyper med tilhørende enum-typer og noen konstruktører, mens `require("RCC")` gir tilgang til 20 typer fra Realistic Car Controller. Hvis du porterer et eldre skript, må du være klar over at `CVRAvatarPickupMarker`, `SpawnablePickupMarker` og videospillerens `ControlPermission` ikke lenger er tilgjengelige i gjeldende spillbuild.

Tabellene beskriver hver type i korte trekk. [Bindingsoversikten](./bindings) forklarer hvordan Unity- og CCK-typer fungerer i Lua, mens [sidene om CCK-komponenter](/cck/) beskriver hva hver komponent gjør. Skriptet kan lese alle komponenter det har tilgang til. For å sette et felt eller bruke de fleste metodene, må komponenten ligge i skriptets eget innhold. Enkelte metoder fungerer imidlertid på komponenter uansett eier, blant annet `CVRSpawnable.SetValue`, de fleste metodene i `CVRPickupObject` (`ForcePickup`, `ForceRelease`, `ResetLocation`, `SetAutoHold`, settermetodene for tilbakestilling, `UseDown` og `UseUp`), `CVRAttachment.DeAttach`, skademetodene i `Health`, `ObjectHealth` og `CombatSystem`, `CVRAudioDriver.PlaySound`, samt `CallGlobalFunction`, `Crash` og `Destroy` på en `CVRLuaClientBehaviour`. Skript på annet innhold kan også kalle disse metodene på dine propper. Sørg derfor for at proppen tåler slike kall utenfra.

## `CVR.CCK` [#cvrcck]

```lua
CCK = require("CVR.CCK")
```

Modulen inneholder 83 CCK-typer, ordnet etter bruksområde nedenfor. Noen fungerer bare i verdensskript, nemlig `CVRVideoPlayer` og tilhørende spillelister, samt `CVRVariableBuffer`.

### Avatarer og objekter som kan gripes [#avatar--pickup]

| Type | Kort beskrivelse |
| --- | --- |
| `CVRAvatar` | Komponenten på avatarens rotobjekt, med `viewPosition`, `voicePosition`, `voiceParent`, `useVisemeLipsync`, `visemeMode`, innstillinger for blunking og øyebevegelser, `WornByMe`, `WornByFriend`, `GetViewWorldPosition` og `GetVoiceWorldPosition`. |
| `CVRAvatarAdvancedTaggingEntry` | Én oppføring i avatarens avanserte merking (merketype og merkemaske). |
| `CVRPickupObject` | Komponent for objekter som kan gripes, med `gripType`, `maximumGrabDistance`, `autoHold`, `disallowTheft`, `IsPickedUp`, `GrabbedBy`, `HeldBy`, `IsHeldByOther`, `IsGrabbedByMe` og `ControllerRay`. |
| `CVRAttachment` | Fester et objekt til et bein eller en sporingsenhet, med `attachmentType`, `boneType`, `trackerType`, `IsAttached`, `Attach` og `DeAttach`. |
| `Pickupable`, `SnappingReference`, `CVRSnappingPoint` | Støtte for å gripe propper og sette dem på festepunkter. |

### Advanced Avatar Settings [#advanced-avatar-settings]

| Type | Kort beskrivelse |
| --- | --- |
| `CVRAdvancedAvatarSettingsPointer` | Instans av menypekeren. |
| `CVRAdvancedAvatarSettingsTrigger` | Utløsersone i AAS og mål for pekeren. |

### Propper og nettverkssynkronisert tilstand [#spawnable--networked-state]

| Type | Kort beskrivelse |
| --- | --- |
| `CVRSpawnable` | Komponenten på proppens rotobjekt, med `syncValues`, `subSyncs`, `SetValue`, `IsMine`, `SpawnedByMe`, `ownerId`, `propPrivacy`, `spawnableType` og `Delete`. Et kall til `Delete()` på din egen prop fjerner den for alle når klienten til spilleren som satte ut proppen, utfører kallet. På andre klienter skjuler kallet bare proppen lokalt. `ForceUpdate` og `SetSyncTickRate` finnes fortsatt slik at eldre skript kan lastes inn, men har ingen virkning. |
| `CVRSpawnableValue` | Én synkronisert verdi på en prop. |
| `CVRSpawnableMenuValue` | Verdi på en prop knyttet til menyen (opprettes med `CCK.NewCVRSpawnableMenuValue()`). |
| `CVRSpawnableSubSync` | Delsynkronisering av en Transform-komponent på en prop (opprettes med `CCK.NewCVRSpawnableSubSync()`). |
| `CVRSpawnableTrigger` | Utløsersone på en prop. |
| `CVRObjectSync`, `CVRObjectSyncTask` | Synkroniserer posisjonen, rotasjonen, aktiv tilstand og hvem som holder et objekt i verdenen, for alle i instansen. Se [CVR Object Sync](/cck/components/cvr-object-sync). |
| `CVRParameterStream`, `CVRParameterStreamEntry` | Skriver spillverdier som tid, inndata eller sporingsdata til Animator-parametere, variabelbuffere eller synkroniserte verdier. Se [CVR Parameter Stream](/cck/components/cvr-parameter-stream). |
| `CVRVariableBuffer` | Et flyttall som andre CCK-komponenter kan lese og styre, med `value`, `defaultValue` og `SetValue`. Bare tilgjengelig i verdensskript. |

### Drivere [#drivers]

| Type | Kort beskrivelse |
| --- | --- |
| `AnimatorDriver`, `AnimatorDriverTask`, `CVRAnimatorDriver` | `AnimatorDriver` er tilstandsatferden som setter Animator-parametere når en tilstand nås eller forlates. `CVRAnimatorDriver` kopierer verdier fra animerte plasser til parametere i andre Animator-komponenter. Se [Animator Driver](/cck/state-behaviours/animator-driver) og [CVR Animator Driver](/cck/components/cvr-animator-driver). |
| `BodyControl`, `BodyControlTask` | Tilstandsatferden som aktiverer eller deaktiverer IK for en kroppsdel hos den lokale spilleren. Se [BodyControl](/cck/state-behaviours/body-control). |
| `CVRAudioDriver`, `CVRAudioMaterialParser` | `CVRAudioDriver` bytter mellom lydklipp på en Audio Source-komponent (`PlaySound`, `PlayNext`, `PlayPrev`). `CVRAudioMaterialParser` kopierer lyddata til shaderparametere. |
| `CVRMaterialDriver`, `CVRMaterialDriverTask`, `CVRMaterialUpdater`, `CVRGlobalMaterialPropertyUpdater`, `CVRGlobalShaderUpdater` | Setter material- og shaderegenskaper ut fra animerte plasser, objektets hastighet eller globale verdier. |
| `CVRCustomRenderTextureUpdater` | Oppdaterer en Custom Render Texture (CRT). |

`CVRCustomRenderTextureUpdater` har egenskapen `updatePeriod : float`, som angir antall sekunder mellom oppdateringer (`0` gir en oppdatering per bilde). Alle skript kan lese verdien, men den kan bare settes på en komponent i skriptets eget innhold. Se [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater).

### Samhandling [#interaction]

| Type | Kort beskrivelse |
| --- | --- |
| `CVRInteractable` | Markerer et objekt som interaktivt. `CustomTrigger()` utløser handlingene tilknyttet den egendefinerte utløseren, mens `CustomTriggerAtIndex(int)` utløser én handling etter indeks. |
| `CVRInteractableAction` | Én handling som kan bindes (`ActionRegister`, `ExecutionType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`). |
| `CVRInteractableActionData`, `CVRInteractableActionOperation` | Operasjonsdata for en handling med angitt type (`ActionType`). |
| `CVRToggleStatePointer`, `CVRToggleStateTrigger` | Soner for tilstandsvalg. |
| `CVRAction` | Markørkomponent for handlinger. |
| `CVRPointer` | Pekerkomponent for menyer og samhandling. |
| `Interactable` | Basistypen til `CVRInteractable`. En `CVRInteractable` har derfor også disse skrivebeskyttede medlemmene. `IsHovering` og `IsInteracting` angir om den lokale spilleren peker på objektet eller holder inne samhandlingsknappen på det. `HoveringController` og `InteractingController` gir den lokale spillerens [`ControllerRay`](./bindings#cvr) som utfører handlingen (et tomt objekt hvis ingen gjør det, så sjekk `IsHovering` eller `IsInteracting` først). `HoveringControllers` og `InteractingControllers` inneholder alle slike stråler. `IsInteractable` angir om samhandlingsknappen kan brukes på objektet, `CanInteract` om objektet er tilgjengelig for bruk akkurat nå, `AllowMultipleInteractions` om flere stråler kan bruke det samtidig (aldri på en `CVRInteractable`), og `IsInteractableWithinRange(position)` om `position` er nær nok til å bruke det. |

### Verden og instans [#world--instance]

| Type | Kort beskrivelse |
| --- | --- |
| `CVRBuilderSpawnable` | Registrering av propper i verdenen. |
| `CVRDataStore` | Komponent for verdens datalager. |
| `CVRDistanceConstrain`, `CVRDistanceLod`, `CVRDistanceLodGroup` | Avstandsbaserte begrensninger og detaljnivåer (LOD). |
| `CVRMovementParent` | Gjør en Transform-komponent til bevegelsesforelder for spilleren. |
| `CVRNavController` | Styrer KI-navigasjon med NavMesh. |
| `CVRObjectCatalogCategory`, `CVRObjectCatalogEntry`, `CVRObjectLibrary` | Objektkataloger og objektbiblioteker for verdenen. |
| `CVRMirror` | Speilkomponent. |
| `CVRPortalMarker` | Markør for portalens mål. |
| `CVRSkyboxManipulator` | Styrer skyboksen under kjøring. |
| `CVRCameraHelper` | Hjelpekomponent for kameraets synsvolum. |
| `CVRBlitter` | Overfører teksturer til en rendertekstur. |
| `CVRSharedPhysicsController` | Kontroller for den delte fysikkscenen. |
| `FluidVolume` | Volum der spillere kan svømme. |
| `GravityZone` | Overstyrer tyngdekraften lokalt i en sone. |
| `GameInstanceController` | Kontroller for den enkelte instansen. |
| `ScoreBoardController`, `ScoreBoardDisplayElementsTeam` | Brukergrensesnitt for poengtavlen. |
| `ControlPoint` | Kontrollpunkt som spillerne kan erobre. |

### Haptikk og ansiktssporing [#haptics--face-tracking]

| Type | Kort beskrivelse |
| --- | --- |
| `CVRHapticZone`, `CVRHapticAreaChest` | Haptiske soner. |
| `CVRFaceTracking` | Tilgang til parametere for ansiktssporing. |
| `CVRParticleSound` | Spiller av lyd når en partikkel kolliderer. |

`CVRFaceTracking` har medlemmene nedenfor i tillegg til komponentens vanlige felt. Alle skript kan lese dem, men de to `PauseBuiltIn`-egenskapene kan bare settes på en komponent i skriptets eget innhold. Se [CVR Face Tracking](/cck/components/cvr-face-tracking) for hva de styrer.

| Medlem | Beskrivelse |
| --- | --- |
| `PauseBuiltInBlinking : bool` | Kan leses og skrives. Angir om komponenten kan sette den innebygde blunkingen på pause når den tilordner et uttrykk for et lukket øye. |
| `PauseBuiltInGaze : bool` | Kan leses og skrives. Angir om komponenten kan sette de innebygde øyebevegelsene på pause når den tilordner et uttrykk for blikkretning. |
| `AnySyncExpressions(components) : bool, bool, bool` | Statisk metode, tilgjengelig som `CCK.CVRFaceTracking.AnySyncExpressions`. Metoden krever en C#-liste over komponenter for ansiktssporing, og Lua kan ikke opprette en slik liste. Sender du inn en tabell med komponentene du henter med `GetComponent`, oppstår det en feil. Denne hjelpefunksjonen kan ikke brukes fra Lua i gjeldende spillbuild. |

Hvis du skrev et skript for nattlige builds før 2026.4.0, fjern `IsLocal`, `OverridesBlinking`, `OverridesGaze`, `SyncUpdatedEyeExpressions`, `SyncUpdatedMouthExpressions`, `AnyBlinkingOverride` og `AnyGazeOverride`. Disse medlemmene ble fjernet igjen før den stabile utgivelsen.

### Kamp og skade [#combat--damage]

| Type | Kort beskrivelse |
| --- | --- |
| `CombatSystem` | Verdens kampregler for den lokale spillerens helse, rustning, skjold og gjenoppliving. Se [Combat System](/cck/components/combat-system). |
| `Damage`, `DamageHit` | Skadehendelser. |
| `Health`, `ObjectHealth` | Komponenter for helsepoeng. |
| `GunController` | Kontroller for skytevåpen. |
| `ForceApplicator` | Kilde til skyvekraft eller tilbakeslag. |
| `PhysicsInfluencer` | Påvirker fysikksimuleringen for enkeltobjekter. |

### Video [#video]

| Type | Kort beskrivelse |
| --- | --- |
| `CVRVideoPlayer` | Bare tilgjengelig i verdensskript. Videospiller med `Play`, `Pause`, `Next`, `Previous`, `SetVideo`, `SetTime`, `IsPlaying`, `CurrentPlaylist`, `CurrentPlaylistVideo` og `PlayerState`. |
| `CVRVideoPlayerPlaylist`, `CVRVideoPlayerPlaylistEntity` | Bare tilgjengelig i verdensskript. Spillelister og oppføringene i dem. |

### Shadere [#shaders]

| Type | Kort beskrivelse |
| --- | --- |
| `PlayerMaterialParser` | Tolker globale shaderverdier for hver spiller. |

### Kobling mellom Lua og CCK [#scripting-bridge]

| Type | Kort beskrivelse |
| --- | --- |
| `CVRBaseLuaBehaviour` | Basisklassen for alle Lua-skriptkomponenter i ChilloutVR. Se [Lua Behaviour](./lua-behaviour). |
| `CVRLuaClientBehaviour` | Lua-skriptkomponent som kjører på klienten, på propper og avatarer. |
| `CVRBaseLuaBehaviour.BoundObject` | Én oppføring i Bound Objects (navn og referanse). |
| `CVRAssetInfo` | `AssetType`, GUID og opplysninger om opplastingen på ressursens rotobjekt. |

### Enum-typer i CCK [#cck-enums]

Modulen inneholder også CCKs enum-typer, slik at du kan skrive `CCK.PropPrivacy.owner` direkte (den andre verdien er `CCK.PropPrivacy.everyone`). Enum-typene er `ActionRegister`, `ActionType`, `AnimatorType`, `AssetType`, `AttachmentType`, `AudioDataType`, `BodyMask`, `BoneType`, `CVRAvatarVisemeMode`, `CVRAvatarVoiceParent`, `ExecutionType`, `GripType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`, `PlayerState`, `PropPrivacy`, `ReferenceType`, `RespawnBehavior`, `SpawnableType`, `Tags`, `TaskType`, `TrackerType` og `Type` (`CVRMaterialDriverTask.Type`).

### Oppretting av CCK-objekter [#creating-cck-objects]

Skriptet henter de fleste CCK-typene fra scenen, men noen kan opprettes fra Lua:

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

| Type | Kort beskrivelse |
| --- | --- |
| `RCC` | Hovedgrensesnittet. Oppretting av dette og bruk av de statiske medlemmene fungerer bare i verdensskript. |
| `RCC_CarControllerV3` | Kjøretøykontroller for gass, brems, styring, gir, lydinnstillinger og skader på hjulene. |
| `RCC_CarControllerV3.ConfigureVehicleSubsteps` | Struktur for innstillinger av delsteg i fysikksimuleringen. |
| `RCC_CarControllerV3.Gear` | Struktur med utvekslingsforhold for hvert gir. |
| `RCC_Camera`, `RCC_CinematicCamera` | Rigger for kjøretøykameraer. |
| `RCC_Caliper`, `RCC_Exhaust`, `RCC_Light`, `RCC_Mirror` | Kosmetiske kjøretøydeler. |
| `RCC_Core`, `RCC_Settings`, `RCC_Version`, `RCC_AssetPaths` | Global tilstand og innstillinger for RCC. |
| `RCC_FuelStation`, `RCC_RepairStation`, `RCC_Teleporter`, `RCC_Waypoint`, `RCC_SceneManager` | Støttekomponenter som plasseres i verdenen for bruk med kjøretøy. |
| `RCC_Inputs` | Struktur med inndata for gass, brems, styring, håndbrems og clutch. |

Modulens enum-typer er `AudioType`, `IndicatorsOn`, `WheelDamage` og `WheelType`, som alle ligger under `RCC_CarControllerV3`.
