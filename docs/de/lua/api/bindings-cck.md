---
title: "CCK- und RCC-Bindungen"
description: "CCK-Komponenten und Typen des Realistic Car Controller, auf die du in ChilloutVR Lua über die Module CVR.CCK und RCC zugreifen kannst."
tags: [lua, api, bindings, cck]
source: "ABI.Scripting.CVRSTL.Common.Modules.CVR_CCKLuaModule (Assembly-CSharp.dll)"
sourceHash: "3e9728a02135"
---

Zwei Module geben Lua Zugriff auf CCK-Komponenten und Fahrzeuge. Mit `require("CVR.CCK")` erhältst du 83 Typen von CCK-Komponenten samt Enums und einigen Konstruktoren. `require("RCC")` stellt 20 Typen des Realistic Car Controller bereit. Wenn du ein älteres Skript portierst, beachte, dass `CVRAvatarPickupMarker`, `SpawnablePickupMarker` und `ControlPermission` des Videoplayers im aktuellen Build nicht mehr verfügbar sind.

Wie Wrapper funktionieren, steht in der [Bindungsübersicht](./bindings). Was die einzelnen Komponenten tun, erfährst du auf den [Seiten zu den CCK-Komponenten](/cck/).

## `CVR.CCK`

```lua
CCK = require("CVR.CCK")
```

Das Modul registriert 83 CCK-Typen. Die Tabellen gruppieren sie nach ihrem Einsatzbereich.

### Avatar und Pickups

| Bereitgestellter Typ | Kurzbeschreibung |
| --- | --- |
| `CVRAvatar` | Komponente am Wurzelobjekt des Avatars mit `voicePitch`, `voiceGain`, Visem-Einstellungen, `CVRAvatarVisemeMode` und `CVRAvatarVoiceParent`. |
| `CVRAvatarAdvancedTaggingEntry` | Ein Eintrag im Advanced Tagging des Avatars mit Tag-Typ und Tag-Maske. |
| `CVRPickupObject` | Pickup-Komponente mit `gripType`, `maximumGrabDistance`, `autoHold`, `disallowTheft`, `IsPickedUp`, `GrabbedBy`, `HeldBy`, `IsHeldByOther` und `IsGrabbedByMe`. |
| `CVRAttachment` | Befestigt ein Objekt an einem Knochen oder Tracker. Verwendet `AttachmentType`, `BoneType` und `TrackerType`. |
| `Pickupable`, `SnappingReference`, `CVRSnappingPoint` | Damit lassen sich Props greifen und an einem Snapping Point einrasten. |

### Advanced Avatar Settings (AAS)

| Bereitgestellter Typ | Kurzbeschreibung |
| --- | --- |
| `CVRAdvancedAvatarSettingsPointer` | Instanz des Pointers für das Menü. |
| `CVRAdvancedAvatarSettingsTrigger` | Triggerbereich der AAS, der als Ziel für den Pointer dient. |

### Spawnables und synchronisierter Zustand

| Bereitgestellter Typ | Kurzbeschreibung |
| --- | --- |
| `CVRSpawnable` | Komponente am Wurzelobjekt des Props mit `props`, `subSyncs`, Metadaten zum Spawn sowie `SpawnableType` und `PropPrivacy`. |
| `CVRSpawnableValue` | Ein synchronisierter Wert eines Spawnables. |
| `CVRSpawnableMenuValue` | An das Menü gebundener Wert eines Spawnables, den du mit `CCK.NewCVRSpawnableMenuValue()` erzeugst. |
| `CVRSpawnableSubSync` | Synchronisiert einen untergeordneten Transform eines Spawnables. Du erzeugst den Sub-Sync mit `CCK.NewCVRSpawnableSubSync()`. |
| `CVRSpawnableTrigger` | Triggerbereich eines Spawnables. |
| `CVRObjectSync`, `CVRObjectSyncTask` | Allgemeine Synchronisierung von Objekten über das Netzwerk und die zugehörige Aufgabe vom Typ `TaskType`. |
| `CVRParameterStream`, `CVRParameterStreamEntry` | Parameter, die über das Netzwerk gestreamt werden. Verwendet `ReferenceType`. |
| `CVRVariableBuffer` | Gemeinsamer Variablenpuffer für mehrere Skripte. |

### Driver

| Bereitgestellter Typ | Kurzbeschreibung |
| --- | --- |
| `AnimatorDriver`, `AnimatorDriverTask`, `CVRAnimatorDriver` | Steuern Animator-Parameter anhand von Werten aus dem CCK (`AnimatorType`). |
| `BodyControl`, `BodyControlTask` | Bereiche, die die Körper-IK für bestimmte Körperteile ein- oder ausschalten (`BodyMask`). |
| `CVRAudioDriver`, `CVRAudioMaterialParser` | Steuern Materialien anhand von Audiodaten (`AudioDataType`). |
| `CVRMaterialDriver`, `CVRMaterialDriverTask`, `CVRMaterialUpdater`, `CVRGlobalMaterialPropertyUpdater`, `CVRGlobalShaderUpdater` | Steuern Materialien und Shader zur Laufzeit (`Type`). |
| `CVRCustomRenderTextureUpdater` | Aktualisiert eine Custom Render Texture (CRT). |

:::note[Coming in public-nightly]
Seit Build 27128313 (2026-12-03) hat der Wrapper `CVRCustomRenderTextureUpdater` die Eigenschaft `updatePeriod : float`. Sie gibt an, wie viele Sekunden zwischen Aktualisierungen liegen. Mit `0` wird in jedem Frame aktualisiert. Avatar-, Prop- und Weltskripte können den Wert unabhängig vom Besitzer der Komponente lesen. Ereignisskripte haben keinen Lesezugriff. Du kannst den Wert nur auf einer Komponente in deinen eigenen Inhalten setzen (Geltungsbereich `SELF`). Siehe [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater).
:::

### Interaktion

| Bereitgestellter Typ | Kurzbeschreibung |
| --- | --- |
| `CVRInteractable` | Macht ein Objekt interaktiv. `CustomTrigger()` löst die Aktionen des benutzerdefinierten Triggers aus. Mit `CustomTriggerAtIndex(int)` löst du eine einzelne Aktion anhand ihres Index aus. |
| `CVRInteractableAction` | Eine Aktion, die du binden kannst (`ActionRegister`, `ExecutionType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`). |
| `CVRInteractableActionData`, `CVRInteractableActionOperation` | Typisierte Nutzdaten einer Operation innerhalb einer Aktion (`ActionType`). |
| `CVRToggleStatePointer`, `CVRToggleStateTrigger` | Bereiche für Toggle-Zustände. |
| `CVRAction` | Markiert eine Aktion. |
| `CVRPointer` | Pointer-Komponente für Menüs und Interaktionen. |
| `Interactable` | Basisklasse für interaktive Objekte aus `ABI_RC.Core.InteractionSystem.Base`. |

### Welt und Instanz

| Bereitgestellter Typ | Kurzbeschreibung |
| --- | --- |
| `CVRBuilderSpawnable` | Registriert ein Spawnable in der Welt. |
| `CVRDataStore` | Datenspeicher der Welt. |
| `CVRDistanceConstrain`, `CVRDistanceLod`, `CVRDistanceLodGroup` | Entfernungsabhängige Einschränkungen und Detailstufen (LOD). |
| `CVRMovementParent` | Legt einen Transform als übergeordnetes Objekt für die Spielerbewegung fest. |
| `CVRNavController` | Steuert die KI-Navigation über das NavMesh. |
| `CVRObjectCatalogCategory`, `CVRObjectCatalogEntry`, `CVRObjectLibrary` | Kataloge und Bibliotheken für Weltobjekte. |
| `CVRMirror` | Spiegelkomponente. |
| `CVRPortalMarker` | Markiert das Ziel eines Portals. |
| `CVRSkyboxManipulator` | Steuert die Skybox zur Laufzeit. |
| `CVRCameraHelper` | Hilfsfunktionen für den Sichtbereich der Kamera. |
| `CVRBlitter` | Führt Blit-Operationen mit Render-Texturen aus. |
| `CVRSharedPhysicsController` | Steuert die gemeinsam genutzte Physikszene. |
| `FluidVolume` | Bereich, in dem du schwimmen kannst. |
| `GravityZone` | Überschreibt die Schwerkraft innerhalb eines Bereichs. |
| `GameInstanceController` | Steuert eine Spielinstanz. |
| `ScoreBoardController`, `ScoreBoardDisplayElementsTeam` | Oberfläche für die Spielstandsanzeige. |
| `ControlPoint` | Eroberungspunkt als Spielziel. |

### Haptik und Gesichtstracking

| Bereitgestellter Typ | Kurzbeschreibung |
| --- | --- |
| `CVRHapticZone`, `CVRHapticAreaChest` | Haptikzonen. |
| `CVRFaceTracking` | Zugriff auf Parameter für das Gesichtstracking. |
| `CVRParticleSound` | Spielt bei Partikelkollisionen einen Ton ab. |

:::note[Coming in public-nightly]
Seit Build 27075534 (2026-12-02) stellt der Wrapper `CVRFaceTracking` die folgenden Member bereit. Wie bei den vorhandenen Eigenschaften des Wrappers können Avatar-, Prop- und Weltskripte sie unabhängig vom Besitzer der Komponente lesen. Ereignisskripte haben keinen Lesezugriff. Die beiden Eigenschaften mit dem Präfix `PauseBuiltIn` kannst du nur auf Komponenten in deinen eigenen Inhalten setzen (Geltungsbereich `SELF`). Die statische Hilfsfunktion erreichst du über `CCK.CVRFaceTracking`. Was die Member steuern, steht unter [CVR Face Tracking](/cck/components/cvr-face-tracking).

| Member | Beschreibung |
| --- | --- |
| `PauseBuiltInBlinking : bool` | Lese- und Schreibzugriff. Gibt an, ob die Komponente das eingebaute Blinzeln pausieren darf, wenn sie einen Ausdruck für ein geschlossenes Auge zuordnet. |
| `PauseBuiltInGaze : bool` | Lese- und Schreibzugriff. Gibt an, ob die Komponente die eingebaute Augenbewegung pausieren darf, wenn sie einen Ausdruck für die Blickrichtung zuordnet. |
| `AnySyncExpressions(components, out eyes, out mouth) : bool` | Statische Methode. Gibt true zurück, wenn mindestens eine aktive Komponente in der Liste bei eingeschaltetem Gesichtstracking im letzten lokalen Update Augen- oder Mundausdrücke verarbeitet hat. Die Augenverarbeitung setzt voraus, dass `FaceMesh` gesetzt ist, der Modus Unified Expressions aktiv ist und Augentrackingdaten vorliegen. Für die Mundverarbeitung müssen Mundtrackingdaten vorliegen. Sie kann in beiden Modi laufen. `eyes` und `mouth` geben an, welcher Teil verarbeitet wurde. Avatar-Kopien auf anderen Clients zählen dabei nie. |

Build 27128313 (2026-12-03) entfernt die übrigen Member, die mit Build 27075534 hinzugekommen sind. Dazu gehören `IsLocal`, `OverridesBlinking`, `OverridesGaze`, `SyncUpdatedEyeExpressions`, `SyncUpdatedMouthExpressions` sowie die statischen Methoden `AnyBlinkingOverride` und `AnyGazeOverride`. Wenn dein Skript sie im früheren Nightly-Build verwendet, musst du sie daraus entfernen.
:::

### Kampf und Schaden

| Bereitgestellter Typ | Kurzbeschreibung |
| --- | --- |
| `CombatSystem` | Kampfregeln (`RespawnBehavior`). |
| `Damage`, `DamageHit` | Schadensereignisse. |
| `Health`, `ObjectHealth` | Komponenten für Lebenspunkte. |
| `GunController` | Steuert eine Schusswaffe. |
| `ForceApplicator` | Quelle für Schub und Rückstoß. |
| `PhysicsInfluencer` | Beeinflusst die Physik einzelner Objekte. |

### Video

| Bereitgestellter Typ | Kurzbeschreibung |
| --- | --- |
| `CVRVideoPlayer` | Videoplayer mit `Play`, `Pause`, `Next`, `Previous`, `SetVideo`, `SetTime`, `IsPlaying`, `CurrentPlaylist` und `CurrentPlaylistVideo` (`PlayerState`). |
| `CVRVideoPlayerPlaylist`, `CVRVideoPlayerPlaylistEntity` | Wiedergabe von Playlists. |

### Shader

| Bereitgestellter Typ | Kurzbeschreibung |
| --- | --- |
| `PlayerMaterialParser` | Liest die Werte globaler Shader-Eigenschaften für einzelne Spieler ein. |

### Anbindung von Lua-Skripten

| Bereitgestellter Typ | Kurzbeschreibung |
| --- | --- |
| `CVRBaseLuaBehaviour` | Basisklasse aller Lua-Behaviours in CVR. Siehe [Lua Behaviour](./lua-behaviour). |
| `CVRLuaClientBehaviour` | Führt Lua-Skripte auf Props und Avataren im Client aus. |
| `CVRBaseLuaBehaviour.BoundObject` | Struct für eine Zeile in `BoundObjects` mit Name und Referenz. |
| `CVRAssetInfo` | `AssetType`, GUID und Upload-Informationen am Wurzelobjekt des Assets. |

### Enums des CCK-Moduls (Zugriff ohne Wrapperinstanz)

`CVR_CCKLuaModule` registriert die Enums mit `UserData.CreateStatic`. So kannst du `CCK.PropPrivacy.Private` direkt verwenden. Registriert sind `ActionRegister`, `ActionType`, `AnimatorType`, `AssetType`, `AttachmentType`, `AudioDataType`, `BodyMask`, `BoneType`, `CVRAvatarVisemeMode`, `CVRAvatarVoiceParent`, `ExecutionType`, `GripType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`, `PlayerState`, `PropPrivacy`, `ReferenceType`, `RespawnBehavior`, `SpawnableType`, `Tags`, `TaskType`, `TrackerType`, `Type` (`CVRMaterialDriverTask.Type`).

### Konstruktoren des CCK-Moduls

Die meisten CCK-Typen bekommst du aus der Szene. Einige kannst du direkt in Lua erzeugen.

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

| Bereitgestellter Typ | Kurzbeschreibung |
| --- | --- |
| `RCC` | Zentraler Einstiegspunkt. |
| `RCC_CarControllerV3` | Fahrzeugsteuerung mit Gas, Bremse, Lenkung, Gangwahl, Audioeinstellungen und Radschäden. |
| `RCC_CarControllerV3.ConfigureVehicleSubsteps` | Struct zur Konfiguration der Physik-Teilschritte. |
| `RCC_CarControllerV3.Gear` | Struct mit dem Übersetzungsverhältnis eines Gangs. |
| `RCC_Camera`, `RCC_CinematicCamera` | Kamerasysteme für Fahrzeuge. |
| `RCC_Caliper`, `RCC_Exhaust`, `RCC_Light`, `RCC_Mirror` | Optische Fahrzeugteile. |
| `RCC_Core`, `RCC_Settings`, `RCC_Version`, `RCC_AssetPaths` | Globaler Zustand und Konfiguration von RCC. |
| `RCC_FuelStation`, `RCC_RepairStation`, `RCC_Teleporter`, `RCC_Waypoint`, `RCC_SceneManager` | Komponenten, die du in der Welt platzierst, um Fahrzeugfunktionen bereitzustellen. |
| `RCC_Inputs` | Struct für Eingaben wie Gas, Bremse, Lenkung, Handbremse und Kupplung. |

Das Modul stellt die Enums `AudioType`, `IndicatorsOn`, `WheelDamage` und `WheelType` bereit. Sie sind alle in `RCC_CarControllerV3` definiert.
