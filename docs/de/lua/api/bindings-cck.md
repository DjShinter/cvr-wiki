---
title: "CCK- und RCC-Bindungen"
description: "Lua-Zugriff auf CCK-Komponenten und Typen des Realistic Car Controller in ChilloutVR über die Module CVR.CCK und RCC."
tags: [lua, api, bindings, cck]
source: "ABI.Scripting.CVRSTL.Common.Modules.CVR_CCKLuaModule (Assembly-CSharp.dll)"
sourceHash: "3e9728a02135"
---

Für den Zugriff auf CCK-Komponenten und Fahrzeuge stehen in Lua zwei Module zur Verfügung. `require("CVR.CCK")` stellt 83 CCK-Komponententypen mit den zugehörigen Enums und einigen Konstruktoren bereit, `require("RCC")` weitere 20 Typen des Realistic Car Controller. Beim Portieren älterer Skripte ist zu beachten, dass `CVRAvatarPickupMarker`, `SpawnablePickupMarker` und `ControlPermission` des Videoplayers im aktuellen Spiel-Build nicht mehr aus Lua zugänglich sind.

Die [Bindungsübersicht](./bindings) beschreibt die Funktionsweise der Wrapper. Die [Referenz der CCK-Komponenten](/cck/) erläutert das Verhalten der einzelnen Komponenten.

## `CVR.CCK` [#cvrcck]

```lua
CCK = require("CVR.CCK")
```

Die folgenden Tabellen führen die 83 vom Modul registrierten CCK-Typen nach Einsatzbereich auf.

### Avatare und Pickups [#avatar--pickup]

| Bereitgestellter Typ | Kurzbeschreibung |
| --- | --- |
| `CVRAvatar` | Komponente am Wurzelobjekt des Avatars. Sie stellt `voicePitch`, `voiceGain`, die Einstellungen für Viseme, `CVRAvatarVisemeMode` und `CVRAvatarVoiceParent` bereit. |
| `CVRAvatarAdvancedTaggingEntry` | Einzelner Eintrag unter Advanced Tagging am Avatar mit Tag-Typ und Tag-Maske. |
| `CVRPickupObject` | Komponente für Pickups mit `gripType`, `maximumGrabDistance`, `autoHold`, `disallowTheft`, `IsPickedUp`, `GrabbedBy`, `HeldBy`, `IsHeldByOther` und `IsGrabbedByMe`. |
| `CVRAttachment` | Befestigung eines Objekts an einem Knochen oder Tracker über `AttachmentType`, `BoneType` und `TrackerType`. |
| `Pickupable`, `SnappingReference`, `CVRSnappingPoint` | Unterstützung für das Greifen und Einrasten von Props. |

### Advanced Avatar Settings (AAS) [#advanced-avatar-settings]

| Bereitgestellter Typ | Kurzbeschreibung |
| --- | --- |
| `CVRAdvancedAvatarSettingsPointer` | Pointer-Instanz für das AAS-Menü. |
| `CVRAdvancedAvatarSettingsTrigger` | Triggerbereich für die Advanced Avatar Settings, der dem Pointer als Ziel dient. |

### Spawnables und Netzwerksynchronisierung [#spawnable--networked-state]

| Bereitgestellter Typ | Kurzbeschreibung |
| --- | --- |
| `CVRSpawnable` | Komponente am Wurzelobjekt des Props. Sie stellt `props`, `subSyncs`, Metadaten zum Spawnen, `SpawnableType` und `PropPrivacy` bereit. |
| `CVRSpawnableValue` | Einzelner Synchronisierungswert eines Spawnables. |
| `CVRSpawnableMenuValue` | Mit dem Menü verknüpfter Wert eines Spawnables, der sich mit `CCK.NewCVRSpawnableMenuValue()` erzeugen lässt. |
| `CVRSpawnableSubSync` | Sub-Sync für einen untergeordneten Transform eines Spawnables, erzeugt mit `CCK.NewCVRSpawnableSubSync()`. |
| `CVRSpawnableTrigger` | Triggerbereich an einem Spawnable. |
| `CVRObjectSync`, `CVRObjectSyncTask` | Allgemeine Objektsynchronisierung über das Netzwerk mit der zugehörigen Steuerungsaufgabe (`TaskType`). |
| `CVRParameterStream`, `CVRParameterStreamEntry` | Parameter, deren Werte über das Netzwerk gestreamt werden (`ReferenceType`). |
| `CVRVariableBuffer` | Variablenpuffer, den mehrere Skripte gemeinsam nutzen. |

### Driver [#drivers]

| Bereitgestellter Typ | Kurzbeschreibung |
| --- | --- |
| `AnimatorDriver`, `AnimatorDriverTask`, `CVRAnimatorDriver` | Steuerung von Animator-Parametern über Datenquellen des CCK (`AnimatorType`). |
| `BodyControl`, `BodyControlTask` | Bereiche zum Ein- oder Ausschalten der Körper-IK (`BodyMask`). |
| `CVRAudioDriver`, `CVRAudioMaterialParser` | Audiogesteuerte Materialeigenschaften (`AudioDataType`). |
| `CVRMaterialDriver`, `CVRMaterialDriverTask`, `CVRMaterialUpdater`, `CVRGlobalMaterialPropertyUpdater`, `CVRGlobalShaderUpdater` | Steuerung von Materialien und Shadern zur Laufzeit (`Type`). |
| `CVRCustomRenderTextureUpdater` | Aktualisierung einer Custom Render Texture (CRT). |

:::note[Vorschau in public-nightly]
Seit Build 27128313 (2026-12-03) gibt der Wrapper `CVRCustomRenderTextureUpdater` über die Eigenschaft `updatePeriod : float` an, wie viele Sekunden zwischen zwei Aktualisierungen liegen (`0` für eine Aktualisierung in jedem Frame). Avatar-, Prop- und Weltskripte können den Wert unabhängig vom Besitzer der Komponente lesen. Ereignisskripte haben keinen Lesezugriff. Der Wert lässt sich nur an einer Komponente setzen, die zum selben Inhalt wie das Skript gehört (Geltungsbereich `SELF`). Weitere Angaben stehen unter [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater).
:::

### Interaktion [#interaction]

| Bereitgestellter Typ | Kurzbeschreibung |
| --- | --- |
| `CVRInteractable` | Kennzeichnet ein Objekt als interaktiv. `CustomTrigger()` löst alle Aktionen des benutzerdefinierten Triggers aus, `CustomTriggerAtIndex(int)` die Aktion am angegebenen Index. |
| `CVRInteractableAction` | Einzelne Aktion, die sich binden lässt (`ActionRegister`, `ExecutionType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`). |
| `CVRInteractableActionData`, `CVRInteractableActionOperation` | Typisierte Nutzdaten der Operation einer Aktion (`ActionType`). |
| `CVRToggleStatePointer`, `CVRToggleStateTrigger` | Interaktionsbereiche für Toggle-Zustände. |
| `CVRAction` | Komponente zur Kennzeichnung einer Aktion. |
| `CVRPointer` | Komponente für Pointer in Menüs und bei Interaktionen. |
| `Interactable` | Basisklasse interaktiver Objekte aus `ABI_RC.Core.InteractionSystem.Base`. |

### Welten und Instanzen [#world--instance]

| Bereitgestellter Typ | Kurzbeschreibung |
| --- | --- |
| `CVRBuilderSpawnable` | Registrierung eines Spawnables in der Welt. |
| `CVRDataStore` | Komponente für den Datenspeicher der Welt. |
| `CVRDistanceConstrain`, `CVRDistanceLod`, `CVRDistanceLodGroup` | Beschränkungen und Detailstufen (LOD), die von der Entfernung abhängen. |
| `CVRMovementParent` | Legt den Transform fest, auf den sich die Bewegung des Spielers beziehen soll. |
| `CVRNavController` | KI-Navigation auf dem NavMesh. |
| `CVRObjectCatalogCategory`, `CVRObjectCatalogEntry`, `CVRObjectLibrary` | Objektkataloge und -bibliotheken für Welten. |
| `CVRMirror` | Komponente für Spiegel. |
| `CVRPortalMarker` | Markierung für ein Portalziel. |
| `CVRSkyboxManipulator` | Steuerung der Skybox zur Laufzeit. |
| `CVRCameraHelper` | Hilfsfunktionen für das Sichtvolumen einer Kamera. |
| `CVRBlitter` | Führt Blits mit Render-Texturen aus. |
| `CVRSharedPhysicsController` | Steuerung der gemeinsam genutzten Physikszene. |
| `FluidVolume` | Flüssigkeitsbereich, in dem Spieler schwimmen können. |
| `GravityZone` | Überschreibt die Schwerkraft innerhalb der Zone. |
| `GameInstanceController` | Controller für eine einzelne Spielinstanz. |
| `ScoreBoardController`, `ScoreBoardDisplayElementsTeam` | Benutzeroberfläche der Spielstandsanzeige. |
| `ControlPoint` | Spielziel in Form eines Eroberungspunkts. |

### Haptik und Face-Tracking [#haptics--face-tracking]

| Bereitgestellter Typ | Kurzbeschreibung |
| --- | --- |
| `CVRHapticZone`, `CVRHapticAreaChest` | Komponenten für Haptikzonen. |
| `CVRFaceTracking` | Zugriff auf die Parameter des Face-Trackings. |
| `CVRParticleSound` | Löst bei der Kollision eines Partikels die Tonwiedergabe aus. |

:::note[Vorschau in public-nightly]
Seit Build 27075534 (2026-12-02) stellt der Wrapper `CVRFaceTracking` die folgenden API-Elemente bereit. Wie bei den bisherigen Eigenschaften können Avatar-, Prop- und Weltskripte die neuen Werte unabhängig vom Besitzer der Komponente lesen. Ereignisskripte haben keinen Lesezugriff. Die beiden Eigenschaften mit dem Präfix `PauseBuiltIn` lassen sich nur an einer Komponente setzen, die zum selben Inhalt wie das Skript gehört (Geltungsbereich `SELF`). Die statische Hilfsfunktion ist über `CCK.CVRFaceTracking` zugänglich. Die Seite [CVR Face Tracking](/cck/components/cvr-face-tracking) beschreibt die Wirkung dieser API-Elemente.

| API-Element | Beschreibung |
| --- | --- |
| `PauseBuiltInBlinking : bool` | Lese- und Schreibzugriff. Legt fest, ob die Komponente das eingebaute Blinzeln aussetzen darf, wenn sie einen Gesichtsausdruck für ein geschlossenes Auge zuordnet. |
| `PauseBuiltInGaze : bool` | Lese- und Schreibzugriff. Legt fest, ob die Komponente die eingebaute Augenbewegung aussetzen darf, wenn sie einen Gesichtsausdruck für eine Blickrichtung zuordnet. |
| `AnySyncExpressions(components, out eyes, out mouth) : bool` | Statische Methode. Der Rückgabewert ist true, wenn mindestens eine aktive Komponente aus der Liste mit eingeschaltetem Face-Tracking beim letzten lokalen Update Augen- oder Mundausdrücke verarbeitet hat und dabei die jeweiligen Tracking-Daten vorlagen. Die Verarbeitung der Augenausdrücke setzt voraus, dass `FaceMesh` gesetzt und Unified Expressions aktiv ist. Die Mundausdrücke lassen sich in beiden Modi verarbeiten. `eyes` und `mouth` geben an, welche Verarbeitung stattgefunden hat. Kopien auf anderen Clients bleiben unberücksichtigt. |

Mit Build 27128313 (2026-12-03) entfallen die übrigen API-Elemente aus Build 27075534. Betroffen sind `IsLocal`, `OverridesBlinking`, `OverridesGaze`, `SyncUpdatedEyeExpressions`, `SyncUpdatedMouthExpressions` sowie die statischen Methoden `AnyBlinkingOverride` und `AnyGazeOverride`. In Skripten für den älteren Nightly-Build müssen die Zugriffe auf diese API-Elemente entfernt werden.
:::

### Kampf und Schadensverarbeitung [#combat--damage]

| Bereitgestellter Typ | Kurzbeschreibung |
| --- | --- |
| `CombatSystem` | Regelsatz des Kampfsystems (`RespawnBehavior`). |
| `Damage`, `DamageHit` | Typen für Schadensereignisse. |
| `Health`, `ObjectHealth` | Komponenten zur Verwaltung von Lebenspunkten. |
| `GunController` | Steuerung einer Schusswaffe. |
| `ForceApplicator` | Erzeugt Schub oder Rückstoß. |
| `PhysicsInfluencer` | Physikeinwirkung auf einzelne Objekte. |

### Videowiedergabe [#video]

| Bereitgestellter Typ | Kurzbeschreibung |
| --- | --- |
| `CVRVideoPlayer` | Videoplayer mit den Methoden `Play`, `Pause`, `Next`, `Previous`, `SetVideo` und `SetTime` sowie `IsPlaying`, `CurrentPlaylist` und `CurrentPlaylistVideo` (`PlayerState`). |
| `CVRVideoPlayerPlaylist`, `CVRVideoPlayerPlaylistEntity` | Typen für die Wiedergabe von Playlists. |

### Shader [#shaders]

| Bereitgestellter Typ | Kurzbeschreibung |
| --- | --- |
| `PlayerMaterialParser` | Liest pro Spieler die Werte globaler Shader-Eigenschaften ein. |

### Lua-Anbindung [#scripting-bridge]

| Bereitgestellter Typ | Kurzbeschreibung |
| --- | --- |
| `CVRBaseLuaBehaviour` | Gemeinsame Basisklasse der Lua-Behaviours in CVR (siehe [Lua Behaviour](./lua-behaviour)). |
| `CVRLuaClientBehaviour` | Lua-Behaviour für die clientseitige Skriptausführung auf Props und Avataren. |
| `CVRBaseLuaBehaviour.BoundObject` | Struct für einen einzelnen Eintrag in `BoundObjects` mit Name und Referenz. |
| `CVRAssetInfo` | Daten am Wurzelobjekt des Assets mit `AssetType`, GUID und Angaben zum Upload. |

### Statische Enums des CCK-Moduls [#cck-module-enums-accessed-without-a-wrapper-instance]

Da `CVR_CCKLuaModule` die Enums mit `UserData.CreateStatic` registriert, lässt sich etwa `CCK.PropPrivacy.Private` direkt ohne Wrapperinstanz verwenden. Registriert werden `ActionRegister`, `ActionType`, `AnimatorType`, `AssetType`, `AttachmentType`, `AudioDataType`, `BodyMask`, `BoneType`, `CVRAvatarVisemeMode`, `CVRAvatarVoiceParent`, `ExecutionType`, `GripType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`, `PlayerState`, `PropPrivacy`, `ReferenceType`, `RespawnBehavior`, `SpawnableType`, `Tags`, `TaskType`, `TrackerType` und `Type` (`CVRMaterialDriverTask.Type`).

### Konstruktoren des CCK-Moduls [#cck-module-constructors]

Instanzen der meisten CCK-Typen stammen aus der Szene. Für einige Typen lassen sich Instanzen direkt in Lua erzeugen.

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

| Bereitgestellter Typ | Kurzbeschreibung |
| --- | --- |
| `RCC` | Zentraler Zugang zur RCC-API. |
| `RCC_CarControllerV3` | Fahrzeugcontroller für Gas, Bremse, Lenkung, Gangwahl, Audioeinstellungen und Radschäden. |
| `RCC_CarControllerV3.ConfigureVehicleSubsteps` | Struct mit Einstellungen für die Teilschritte der Physiksimulation. |
| `RCC_CarControllerV3.Gear` | Struct für das Übersetzungsverhältnis eines einzelnen Gangs. |
| `RCC_Camera`, `RCC_CinematicCamera` | Kamera-Rigs für Fahrzeuge. |
| `RCC_Caliper`, `RCC_Exhaust`, `RCC_Light`, `RCC_Mirror` | Teile für das Erscheinungsbild eines Fahrzeugs. |
| `RCC_Core`, `RCC_Settings`, `RCC_Version`, `RCC_AssetPaths` | Globaler Zustand und zentrale Einstellungen von RCC. |
| `RCC_FuelStation`, `RCC_RepairStation`, `RCC_Teleporter`, `RCC_Waypoint`, `RCC_SceneManager` | Komponenten, die sich für Fahrzeugfunktionen in der Welt platzieren lassen. |
| `RCC_Inputs` | Struct für die Eingaben für Gas, Bremse, Lenkung, Handbremse und Kupplung. |

Die Enums des Moduls (`AudioType`, `IndicatorsOn`, `WheelDamage` und `WheelType`) sind sämtlich in `RCC_CarControllerV3` definiert.
