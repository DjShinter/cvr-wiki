---
title: "CCK- und RCC-Bindungen"
description: "Über die Module CVR.CCK und RCC aus Lua in ChilloutVR zugängliche CCK-Komponenten und Typen des Realistic Car Controller."
tags: [lua, api, bindings, cck]
source: "ABI.Scripting.CVRSTL.Common.Modules.CVR_CCKLuaModule (Assembly-CSharp.dll)"
sourceHash: "8c5786ddcee1"
---

Zwei Module ermöglichen aus Lua den Zugriff auf CCK-Komponenten und Fahrzeuge. `require("CVR.CCK")` stellt 83 CCK-Komponententypen samt Enums und einigen Konstruktoren bereit, während `require("RCC")` 20 Typen des Realistic Car Controller verfügbar macht. Bei der Portierung älterer Skripte ist zu berücksichtigen, dass `CVRAvatarPickupMarker`, `SpawnablePickupMarker` und `ControlPermission` des Videoplayers im aktuellen Spiel-Build nicht mehr zugänglich sind.

Die folgenden Tabellen fassen die Funktionen der einzelnen Typen zusammen und führen nur eine Auswahl ihrer API-Elemente auf. Die [Bindungsübersicht](./bindings) erläutert die Verwendung von Unity- und CCK-Typen in Lua. Die [CCK-Komponentenreferenz](/cck/) beschreibt die einzelnen Komponenten. Alle erreichbaren Komponenten lassen sich lesen. Schreibzugriffe auf Felder und die meisten Methoden sind auf Komponenten innerhalb desselben Inhalts wie das Skript beschränkt. Einige Methoden funktionieren jedoch unabhängig vom Besitzer der Komponente, etwa `CVRSpawnable.SetValue`, die meisten Methoden von `CVRPickupObject` (`ForcePickup`, `ForceRelease`, `ResetLocation`, `SetAutoHold`, die Setter für den Respawn, `UseDown` und `UseUp`), `CVRAttachment.DeAttach`, die Methoden zur Schadensverarbeitung von `Health`, `ObjectHealth` und `CombatSystem`, `CVRAudioDriver.PlaySound` sowie `CallGlobalFunction`, `Crash` und `Destroy` an einem `CVRLuaClientBehaviour`. Auch Skripte auf anderen Inhalten können diese Methoden an einem Prop aufrufen. Bei der Erstellung eines Props muss daher sichergestellt werden, dass solche externen Aufrufe seine Funktion nicht beeinträchtigen.

## `CVR.CCK` [#cvrcck]

```lua
CCK = require("CVR.CCK")
```

Die 83 CCK-Typen des Moduls sind nachfolgend nach Einsatzgebiet gruppiert. Einige lassen sich ausschließlich in Weltskripten verwenden, nämlich `CVRVideoPlayer` und dessen Playlists sowie `CVRVariableBuffer`.

### Avatare und Pickups [#avatar--pickup]

| Typ | Kurzbeschreibung |
| --- | --- |
| `CVRAvatar` | Komponente am Wurzelobjekt des Avatars mit `viewPosition`, `voicePosition`, `voiceParent`, `useVisemeLipsync`, `visemeMode`, Einstellungen für Blinzeln und Augenbewegungen, `WornByMe`, `WornByFriend`, `GetViewWorldPosition` und `GetVoiceWorldPosition`. |
| `CVRAvatarAdvancedTaggingEntry` | Einzelner Eintrag unter Advanced Tagging eines Avatars (Tag-Typ und Tag-Maske). |
| `CVRPickupObject` | Pickup-Komponente mit `gripType`, `maximumGrabDistance`, `autoHold`, `disallowTheft`, `IsPickedUp`, `GrabbedBy`, `HeldBy`, `IsHeldByOther`, `IsGrabbedByMe` und `ControllerRay`. |
| `CVRAttachment` | Befestigt ein Objekt an einem Knochen oder Tracker. Verfügbar sind `attachmentType`, `boneType`, `trackerType`, `IsAttached`, `Attach` und `DeAttach`. |
| `Pickupable`, `SnappingReference`, `CVRSnappingPoint` | Funktionen zum Greifen und Einrasten von Props. |

### Advanced Avatar Settings [#advanced-avatar-settings]

| Typ | Kurzbeschreibung |
| --- | --- |
| `CVRAdvancedAvatarSettingsPointer` | Instanz eines Pointers für das Menü. |
| `CVRAdvancedAvatarSettingsTrigger` | AAS-Triggerbereich, der als Ziel für den Pointer dient. |

### Spawnables und Netzwerksynchronisierung [#spawnable--networked-state]

| Typ | Kurzbeschreibung |
| --- | --- |
| `CVRSpawnable` | Komponente am Wurzelobjekt des Props mit `syncValues`, `subSyncs`, `SetValue`, `IsMine`, `SpawnedByMe`, `ownerId`, `propPrivacy`, `spawnableType` und `Delete`. Wird `Delete()` für ein eigenes Prop auf dem Client des Spielers aufgerufen, der es gespawnt hat, verschwindet es für alle. Auf anderen Clients wird es nur lokal ausgeblendet. `ForceUpdate` und `SetSyncTickRate` sind aus Kompatibilitätsgründen noch vorhanden, damit ältere Skripte geladen werden können, haben jedoch keine Wirkung. |
| `CVRSpawnableValue` | Einzelner Synchronisierungswert eines Spawnables. |
| `CVRSpawnableMenuValue` | An das Menü gebundener Wert eines Spawnables (erzeugt mit `CCK.NewCVRSpawnableMenuValue()`). |
| `CVRSpawnableSubSync` | Sub-Sync für einen untergeordneten Transform eines Spawnables (erzeugt mit `CCK.NewCVRSpawnableSubSync()`). |
| `CVRSpawnableTrigger` | Triggerbereich eines Spawnables. |
| `CVRObjectSync`, `CVRObjectSyncTask` | Synchronisiert Position, Rotation, Aktivierungszustand und den Spieler, der ein Weltobjekt hält, für alle in der Instanz. Siehe [CVR Object Sync](/cck/components/cvr-object-sync). |
| `CVRParameterStream`, `CVRParameterStreamEntry` | Überträgt Spielwerte wie Zeit, Eingaben oder Tracking-Daten an Animator-Parameter, Variablenpuffer oder Synchronisierungswerte. Siehe [CVR Parameter Stream](/cck/components/cvr-parameter-stream). |
| `CVRVariableBuffer` | Float-Wert, den andere CCK-Komponenten lesen und steuern können, mit `value`, `defaultValue` und `SetValue`. Nur in Weltskripten verfügbar. |

### Driver [#drivers]

| Typ | Kurzbeschreibung |
| --- | --- |
| `AnimatorDriver`, `AnimatorDriverTask`, `CVRAnimatorDriver` | `AnimatorDriver` ist das Zustandsverhalten, das beim Betreten oder Verlassen eines Zustands Animator-Parameter setzt. `CVRAnimatorDriver` kopiert die Werte animierter Slots in die Parameter anderer Animatoren. Siehe [Animator Driver](/cck/state-behaviours/animator-driver) und [CVR Animator Driver](/cck/components/cvr-animator-driver). |
| `BodyControl`, `BodyControlTask` | Zustandsverhalten zum Ein- oder Ausschalten der IK des lokalen Spielers für einen Körperteil. Siehe [BodyControl](/cck/state-behaviours/body-control). |
| `CVRAudioDriver`, `CVRAudioMaterialParser` | `CVRAudioDriver` wechselt zwischen den Clips einer Audio Source (`PlaySound`, `PlayNext`, `PlayPrev`). `CVRAudioMaterialParser` überträgt Audiodaten in Shader-Parameter. |
| `CVRMaterialDriver`, `CVRMaterialDriverTask`, `CVRMaterialUpdater`, `CVRGlobalMaterialPropertyUpdater`, `CVRGlobalShaderUpdater` | Setzen Material- und Shader-Eigenschaften anhand animierter Slots, der Geschwindigkeit des Objekts oder globaler Werte. |
| `CVRCustomRenderTextureUpdater` | Aktualisiert eine Custom Render Texture (CRT). |

`CVRCustomRenderTextureUpdater` besitzt die Eigenschaft `updatePeriod : float`, die das Aktualisierungsintervall in Sekunden angibt (`0` für eine Aktualisierung in jedem Frame). Jedes Skript kann die Eigenschaft lesen. Schreibzugriffe sind auf Komponenten im selben Inhalt wie das Skript beschränkt. Siehe [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater).

### Interaktion [#interaction]

| Typ | Kurzbeschreibung |
| --- | --- |
| `CVRInteractable` | Kennzeichnet ein Objekt als interaktiv. `CustomTrigger()` löst die Aktionen des benutzerdefinierten Triggers aus, während `CustomTriggerAtIndex(int)` eine einzelne Aktion anhand ihres Index auslöst. |
| `CVRInteractableAction` | Einzelne bindbare Aktion (`ActionRegister`, `ExecutionType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`). |
| `CVRInteractableActionData`, `CVRInteractableActionOperation` | Typisierte Nutzdaten für die Operation einer Aktion (`ActionType`). |
| `CVRToggleStatePointer`, `CVRToggleStateTrigger` | Bereiche für Toggle-Zustände. |
| `CVRAction` | Komponente zur Kennzeichnung einer Aktion. |
| `CVRPointer` | Pointer-Komponente für Menüs und Interaktionen. |
| `Interactable` | Basistyp von `CVRInteractable`, dessen schreibgeschützte API-Elemente auch an einem `CVRInteractable` verfügbar sind. `IsHovering` und `IsInteracting` geben an, ob der lokale Spieler auf das Objekt zeigt bzw. die Interaktionstaste dafür gedrückt hält. `HoveringController` und `InteractingController` liefern den dafür verwendeten [`ControllerRay`](./bindings#cvr) des lokalen Spielers (ein leeres Objekt, wenn kein Strahl vorhanden ist, daher muss zuerst `IsHovering` bzw. `IsInteracting` geprüft werden). `HoveringControllers` und `InteractingControllers` listen alle entsprechenden Strahlen auf. `IsInteractable` gibt an, ob die Interaktionstaste für das Objekt überhaupt funktioniert, `CanInteract`, ob es aktuell zur Interaktion frei ist, `AllowMultipleInteractions`, ob mehrere Strahlen gleichzeitig damit interagieren können (bei einem `CVRInteractable` nie), und `IsInteractableWithinRange(position)`, ob `position` innerhalb der Interaktionsreichweite liegt. |

### Welten und Instanzen [#world--instance]

| Typ | Kurzbeschreibung |
| --- | --- |
| `CVRBuilderSpawnable` | Registrierung von Spawnables seitens der Welt. |
| `CVRDataStore` | Komponente für den Datenspeicher einer Welt. |
| `CVRDistanceConstrain`, `CVRDistanceLod`, `CVRDistanceLodGroup` | Entfernungsabhängige Constraints und Detailstufen (LOD). |
| `CVRMovementParent` | Macht einen Transform zum übergeordneten Bezugspunkt für die Spielerbewegung. |
| `CVRNavController` | Steuert die KI-Navigation auf dem NavMesh. |
| `CVRObjectCatalogCategory`, `CVRObjectCatalogEntry`, `CVRObjectLibrary` | Objektkataloge und Objektbibliotheken für Welten. |
| `CVRMirror` | Spiegelkomponente. |
| `CVRPortalMarker` | Markierung des Portalziels. |
| `CVRSkyboxManipulator` | Steuerung der Skybox zur Laufzeit. |
| `CVRCameraHelper` | Hilfsfunktionen für das Sichtvolumen einer Kamera. |
| `CVRBlitter` | Führt Blits mit Render-Texturen aus. |
| `CVRSharedPhysicsController` | Steuert die gemeinsam genutzte Physikszene. |
| `FluidVolume` | Flüssigkeitsbereich, in dem geschwommen werden kann. |
| `GravityZone` | Überschreibt die Schwerkraft innerhalb einer Zone. |
| `GameInstanceController` | Controller für die jeweilige Instanz. |
| `ScoreBoardController`, `ScoreBoardDisplayElementsTeam` | Benutzeroberfläche der Spielstandsanzeige. |
| `ControlPoint` | Eroberungspunkt als Spielziel. |

### Haptik und Face-Tracking [#haptics--face-tracking]

| Typ | Kurzbeschreibung |
| --- | --- |
| `CVRHapticZone`, `CVRHapticAreaChest` | Haptikzonen. |
| `CVRFaceTracking` | Zugriff auf Parameter des Face-Trackings. |
| `CVRParticleSound` | Spielt bei einer Partikelkollision einen Ton ab. |

Neben den regulären Feldern der Komponente bietet `CVRFaceTracking` die nachstehenden API-Elemente. Jedes Skript kann sie lesen. Die zwei Eigenschaften mit dem Präfix `PauseBuiltIn` lassen sich nur an Komponenten innerhalb desselben Inhalts wie das Skript setzen. Ihre Funktion ist unter [CVR Face Tracking](/cck/components/cvr-face-tracking) beschrieben.

| API-Element | Beschreibung |
| --- | --- |
| `PauseBuiltInBlinking : bool` | Lese- und Schreibzugriff. Gibt an, ob die Komponente das integrierte Blinzeln unterbrechen darf, wenn sie einen Gesichtsausdruck für ein geschlossenes Auge zuordnet. |
| `PauseBuiltInGaze : bool` | Lese- und Schreibzugriff. Gibt an, ob die Komponente die integrierten Augenbewegungen unterbrechen darf, wenn sie einen Gesichtsausdruck für eine Blickrichtung zuordnet. |
| `AnySyncExpressions(components) : bool, bool, bool` | Statische Methode, erreichbar über `CCK.CVRFaceTracking.AnySyncExpressions`. Sie benötigt eine C#-Liste von Face-Tracking-Komponenten, die sich in Lua nicht erstellen lässt. Die Übergabe einer Tabelle mit über `GetComponent` abgerufenen Komponenten führt zu einem Fehler. Die Hilfsfunktion ist daher im aktuellen Spiel-Build nicht aus Lua verwendbar. |

Aus Skripten für Nightly-Builds vor 2026.4.0 müssen `IsLocal`, `OverridesBlinking`, `OverridesGaze`, `SyncUpdatedEyeExpressions`, `SyncUpdatedMouthExpressions`, `AnyBlinkingOverride` und `AnyGazeOverride` entfernt werden, da sie noch vor der stabilen Version wieder entfernt wurden.

### Kampf und Schaden [#combat--damage]

| Typ | Kurzbeschreibung |
| --- | --- |
| `CombatSystem` | Kampfregeln der Welt für Lebenspunkte, Rüstung, Schild und Respawn des lokalen Spielers. Siehe [Combat System](/cck/components/combat-system). |
| `Damage`, `DamageHit` | Schadensereignisse. |
| `Health`, `ObjectHealth` | Komponenten für Lebenspunkte. |
| `GunController` | Steuerung einer Schusswaffe. |
| `ForceApplicator` | Erzeugt Schub oder Rückstoß. |
| `PhysicsInfluencer` | Physikeinwirkung auf einzelne Objekte. |

### Videowiedergabe [#video]

| Typ | Kurzbeschreibung |
| --- | --- |
| `CVRVideoPlayer` | Nur in Weltskripten verfügbar. Videoplayer mit `Play`, `Pause`, `Next`, `Previous`, `SetVideo`, `SetTime`, `IsPlaying`, `CurrentPlaylist`, `CurrentPlaylistVideo` und `PlayerState`. |
| `CVRVideoPlayerPlaylist`, `CVRVideoPlayerPlaylistEntity` | Nur in Weltskripten verfügbar. Playlists und deren Einträge. |

### Shader [#shaders]

| Typ | Kurzbeschreibung |
| --- | --- |
| `PlayerMaterialParser` | Liest die globalen Shader-Werte je Spieler ein. |

### Lua-Anbindung [#scripting-bridge]

| Typ | Kurzbeschreibung |
| --- | --- |
| `CVRBaseLuaBehaviour` | Basisklasse aller CVR Lua-Behaviours. Siehe [Lua Behaviour](./lua-behaviour). |
| `CVRLuaClientBehaviour` | Lua-Behaviour zur clientseitigen Skriptausführung auf Props und Avataren. |
| `CVRBaseLuaBehaviour.BoundObject` | Einzelner Eintrag unter Bound Objects (Name und Referenz). |
| `CVRAssetInfo` | `AssetType`, GUID und Upload-Informationen am Wurzelobjekt des Assets. |

### CCK-Enums [#cck-enums]

Die CCK-Enums sind ebenfalls im Modul enthalten, sodass sich `CCK.PropPrivacy.owner` direkt verwenden lässt (der andere Wert ist `CCK.PropPrivacy.everyone`). Verfügbar sind `ActionRegister`, `ActionType`, `AnimatorType`, `AssetType`, `AttachmentType`, `AudioDataType`, `BodyMask`, `BoneType`, `CVRAvatarVisemeMode`, `CVRAvatarVoiceParent`, `ExecutionType`, `GripType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`, `PlayerState`, `PropPrivacy`, `ReferenceType`, `RespawnBehavior`, `SpawnableType`, `Tags`, `TaskType`, `TrackerType` und `Type` (`CVRMaterialDriverTask.Type`).

### Erstellung von CCK-Objekten [#creating-cck-objects]

Instanzen der meisten CCK-Typen werden aus der Szene abgerufen. Einige lassen sich direkt aus Lua erzeugen:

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

| Typ | Kurzbeschreibung |
| --- | --- |
| `RCC` | Zentraler Zugang zur RCC-API. Instanzen lassen sich nur in Weltskripten erzeugen. Auch die statischen API-Elemente sind auf Weltskripte beschränkt. |
| `RCC_CarControllerV3` | Fahrzeugcontroller mit Einstellungen für Gas, Bremse, Lenkung, Gangwahl, Audio und Radschäden. |
| `RCC_CarControllerV3.ConfigureVehicleSubsteps` | Struct mit Einstellungen für die Teilschritte der Physik. |
| `RCC_CarControllerV3.Gear` | Struct für das Übersetzungsverhältnis eines Gangs. |
| `RCC_Camera`, `RCC_CinematicCamera` | Kamera-Rigs für Fahrzeuge. |
| `RCC_Caliper`, `RCC_Exhaust`, `RCC_Light`, `RCC_Mirror` | Teile zur Gestaltung des Fahrzeugs. |
| `RCC_Core`, `RCC_Settings`, `RCC_Version`, `RCC_AssetPaths` | Globaler Zustand und globale Einstellungen von RCC. |
| `RCC_FuelStation`, `RCC_RepairStation`, `RCC_Teleporter`, `RCC_Waypoint`, `RCC_SceneManager` | In der Welt platzierbare Komponenten für Fahrzeugfunktionen. |
| `RCC_Inputs` | Struct für Fahreingaben (Gas, Bremse, Lenkung, Handbremse und Kupplung). |

Die Enums des Moduls lauten `AudioType`, `IndicatorsOn`, `WheelDamage` und `WheelType` und sind sämtlich in `RCC_CarControllerV3` verschachtelt.
