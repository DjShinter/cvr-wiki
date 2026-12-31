---
title: "UnityEngine-Bindungen"
description: "Über die Module UnityEngine, UnityEngine.AI und UnityEngine.UI aus Lua in ChilloutVR zugängliche Unity-Typen."
tags: [lua, api, bindings, unity]
source: "ABI.Scripting.CVRSTL.Common.Modules.UnityEngineLuaModule (Assembly-CSharp.dll)"
sourceHash: "b7b9d572684d"
---

Die meisten Zugriffe eines Skripts auf die Szene erfolgen über drei Module. `require("UnityEngine")` stellt die grundlegenden Unity-Typen bereit (mathematische Structs, GameObjects, Rendering, Animation, Physik, Audio und Partikel). Mit `require("UnityEngine.AI")` werden die Navigationstypen geladen und mit `require("UnityEngine.UI")` die uGUI-Komponenten. Da die API-Elemente ihre Unity-Namen behalten, lassen sich ihre Funktionen in der Unity-Dokumentation nachlesen. Erreichbare Objekte lassen sich unabhängig vom Inhalt lesen. Setter und die meisten Methoden, die Änderungen vornehmen, funktionieren nur an Objekten innerhalb desselben Inhalts wie das Skript (die Ausnahmen sind unter [Kontext und Berechtigungen](./context-and-permissions#reading-and-changing-objects) aufgeführt).

Pro Unity-Typ ist nur ein Teil der API verfügbar. Die Tabellen nennen die API-Elemente, die für die meisten Skripte benötigt werden, ohne sämtliche Überladungen aufzuführen. Bei Verwendung eines nicht verfügbaren API-Elements tritt ein Fehler auf. Da das Spiel auf Unity 6 basiert, stehen in Lua die Bezeichnungen aus Unity 6 wie `Rigidbody.linearVelocity`, `linearDamping` und `angularDamping` zur Verfügung (die früheren Namen `velocity`, `drag` und `angularDrag` funktionieren weiterhin als Aliase). Hinzu kommen neuere API-Elemente wie `GetEntityId` und `Time.timeAsRational`. Die [Bindungsübersicht](./bindings) erläutert die Verwendung von Werten, Operatoren und Konstruktoren. Die Zugriffsregeln sind unter [Kontext und Berechtigungen](./context-and-permissions) beschrieben.

## `UnityEngine` [#unityengine]

```lua
UnityEngine = require("UnityEngine")
```

Für dieses umfangreichste Modul fasst jede Tabellenzeile die Funktionen eines Typs zusammen, ohne sämtliche API-Elemente aufzulisten. Vier Typen sind ausschließlich in Weltskripten verfügbar: `Mesh`, `MeshFilter`, `CharacterController` und `RenderSettings`. In Avatar- oder Prop-Skripten führt jede Verwendung dieser Typen zu einem Fehler.

### Mathematische und geometrische Structs [#core-math--geometry-structs]

Hier handelt es sich um Werttypen. Beim Lesen wird jeweils eine Kopie zurückgegeben. Instanzen lassen sich durch einen Aufruf des Typs erzeugen, etwa mit `UnityEngine.Vector3(x, y, z)`, oder über die entsprechende Funktion wie `UnityEngine.NewVector3(x, y, z)` und `UnityEngine.NewQuaternion(x, y, z, w)`.

| Typ | API-Elemente |
| --- | --- |
| `Vector2` | `x`, `y` sowie Rechenoperationen, Skalarprodukt, lineare Interpolation und Vektorlänge. |
| `Vector2Int` | Zweidimensionaler Vektor mit ganzzahligen Komponenten. |
| `Vector3` | `x`, `y`, `z` sowie die vollständige mathematische API (`Cross`, `Dot`, `Lerp`, `Slerp`, `Project`, `Reflect`, `Distance`, `magnitude`, `normalized`). |
| `Vector3Int` | Dreidimensionaler Vektor mit ganzzahligen Komponenten. |
| `Vector4` | `x`, `y`, `z`, `w` sowie lineare Interpolation, Projektion, Skalarprodukt und Abstand. |
| `Quaternion` | `x`, `y`, `z`, `w` sowie `Euler`, `AngleAxis`, `LookRotation`, `Slerp`, `Inverse`, `RotateTowards`. |
| `Matrix4x4` | Grundlegende Operationen für 4×4-Matrizen. |
| `Color` | `r`, `g`, `b`, `a` sowie `Lerp`, `HSVToRGB`, `RGBToHSV`. |
| `Color32` | Farbwert mit einem Byte pro Kanal. |
| `Rect` | `x`, `y`, `width`, `height`, `Contains`, `Overlaps`. |
| `RectInt` | Rechteck mit ganzzahligen Koordinaten und Abmessungen. |
| `RectOffset` | Abstände zum linken, rechten, oberen und unteren Rand. |
| `Bounds` | Achsenparallele Begrenzungsbox mit `center`, `extents`, `size`, `Contains`, `Encapsulate`, `Expand`, `Intersects` und `SqrDistance`. |
| `BoundsInt` | Achsenparallele Begrenzungsbox mit ganzzahligen Werten. |
| `BoneWeight` | Tupel von Knochengewichtungen eines Skinned Meshes. |
| `BoundingSphere` | Mittelpunkt und Radius. |
| `RaycastHit`, `RaycastHit2D` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `textureCoord`. |
| `ContactPoint` | Kontaktpunkt einer Kollision (`point`, `normal`, `separation`, `thisCollider`, `otherCollider`). |
| `ConstraintSource` | `sourceTransform`, `weight`. |
| `JointDrive`, `JointLimits`, `JointMotor`, `JointSpring`, `SoftJointLimit`, `SoftJointLimitSpring` | Structs mit Parametern für Physikgelenke. |
| `ArticulationDrive` | Antriebsparameter eines Gelenkverbunds. |
| `SphericalHarmonicsL2` | Koeffizienten der Ambient Probe. |
| `WheelHit` | Messwerte zum Bodenkontakt eines Wheel Collider. |
| `LayerMask` | Hilfsfunktionen für Layer-Bitmasken. |

### Statische Hilfsfunktionen [#static-helpers]

Die statischen Hilfsfunktionen lassen sich über die Singleton-Instanz des Moduls aufrufen, beispielsweise mit `UnityEngine.Mathf.Sin(x)`.

| Typ | API-Elemente |
| --- | --- |
| `Mathf` | Alle statischen API-Elemente von Unitys `Mathf`, darunter `Sin`, `Cos`, `Lerp`, `Clamp`, `PerlinNoise` und `Approximately`. |
| `Time` | `time`, `deltaTime`, `fixedDeltaTime`, `timeScale`, `frameCount`. |
| `Random` | `value`, `Range`, `insideUnitSphere`, `onUnitSphere`, `rotation`. |
| `Physics` | `Raycast`, `SphereCast`, `BoxCast`, `Linecast`, `OverlapSphere`, `CheckSphere`, `gravity`, `AllLayers`. `IgnoreLayerCollision` funktioniert nur in Weltskripten. Bei einer Abfrage mit Position und Richtung erwartet `Raycast` die Argumente `(origin, direction, maxDistance, layerMask, queryTriggerInteraction)` und gibt zurück, ob ein Treffer vorliegt, sowie den `RaycastHit`. |
| `Graphics` | Hilfsfunktionen für Blits und Zeichenoperationen. |
| `ColorUtility` | `TryParseHtmlString`, `ToHtmlStringRGB`. |
| `AnimatorUtility` | Optimiert die Transforms eines Humanoid-Rigs oder hebt die Optimierung auf. |
| `AudioRenderer`, `AudioSettings` | Einstellungen für die Wiedergabe. |
| `RenderSettings` | Nur in Weltskripten verfügbar. `skybox`, Umgebungslicht (`ambientLight`, `ambientMode` und verwandte Eigenschaften), Nebel (`fog`, `fogColor`, `fogDensity` und verwandte Eigenschaften). |
| `Compass` | Kompass für Mobilgeräte. Die API ist verfügbar, kann im Desktop-Modus jedoch wirkungslos sein. |

### GameObject-Hierarchie, Komponenten und Transforms [#gameobject-tree-components-transforms]

| Typ | API-Elemente (Auswahl) |
| --- | --- |
| `UnityEngine.Object` | Basisklasse aller Unity-Objekte mit `name`, `GetInstanceID`, `GetEntityId`, `ToString` und Gleichheitsvergleich. Da `Destroy` nicht verfügbar ist, lassen sich Objekte stattdessen mit `SetActive(false)` ausblenden. |
| `GameObject` | `name`, `tag`, `layer`, `activeSelf`, `activeInHierarchy`, `transform`, `SetActive`, `GetComponent(typeName)`, `GetComponentInChildren`, `GetComponents`, `TryGetComponent`. `AddComponent` ist nicht verfügbar. Bei der Komponentensuche wird der Typname übergeben, siehe [Hilfsfunktionen für Komponenten](./bindings#component-helpers). `UnityEngine.GameObject(name)` erzeugt ein Objekt. `Instantiate` und `CreatePrimitive` funktionieren nur in Weltskripten. |
| `Transform` | `position`, `localPosition`, `rotation`, `localRotation`, `eulerAngles`, `localEulerAngles`, `localScale`, `lossyScale`, `parent`, `root`, `forward`, `up`, `right`, `Translate`, `Rotate`, `LookAt`, `Find`, `childCount`, `GetChild`, `SetParent`, `IsChildOf`, `GetSiblingIndex`, `SetSiblingIndex`, `TransformPoint`, `InverseTransformPoint`, `TransformDirection`, `InverseTransformDirection`. |
| `RectTransform` | Zusätzlich `anchoredPosition`, `anchoredPosition3D`, `sizeDelta`, `pivot`, `anchorMin`, `anchorMax`, `offsetMin`, `offsetMax`. |
| `Component`, `Behaviour`, `MonoBehaviour`, `ScriptableObject`, `StateMachineBehaviour`, `TrackedReference` | API-Elemente der Basisklassen, vor allem `gameObject`, `transform`, `enabled` und Gleichheitsvergleich. |

### Rendering und Meshes [#rendering--mesh]

| Typ | Hinweise |
| --- | --- |
| `Renderer`, `MeshRenderer`, `SkinnedMeshRenderer`, `BillboardRenderer`, `CanvasRenderer` | `enabled`, `material`, `sharedMaterial`, `materials`, `sharedMaterials`, `bounds`, `sortingLayerName`, `sortingLayerID`, `sortingOrder`, `receiveShadows`, `shadowCastingMode`. Bei `SkinnedMeshRenderer` kommen `GetBlendShapeWeight`, `SetBlendShapeWeight`, `rootBone` und `bones` hinzu. Ein Material lässt sich nur an Renderern innerhalb desselben Inhalts wie das Skript ändern. |
| `Mesh` | Nur in Weltskripten verfügbar. `vertices`, `normals`, `tangents`, `uv` bis `uv8`, `colors`, `triangles`, `bounds`, `bindposes`, `boneWeights`, `blendShapeCount`, `GetBlendShapeName`, `SetVertices`, `SetTriangles`, `RecalculateNormals`, `RecalculateBounds`, `Clear`. Mit `UnityEngine.Mesh()` wird ein Mesh erstellt. Das [Beispiel zur Mesh-Erzeugung zur Laufzeit](../examples/runtime-mesh-gen) erzeugt einen Würfel. |
| `MeshFilter` | Nur in Weltskripten verfügbar. `mesh`. |
| `Material` | `color`, `mainTexture`, `mainTextureOffset`, `mainTextureScale`, `shader`, `renderQueue`, `SetColor`, `SetFloat`, `SetInteger`, `SetVector`, `SetMatrix`, `SetTexture`, `GetColor`, `GetFloat`, `GetInteger`, `GetVector`, `HasProperty`, `EnableKeyword`, `DisableKeyword`. Materialien lassen sich aus Lua nicht erstellen. |
| `Texture`, `Texture2D`, `Texture3D`, `RenderTexture`, `Cubemap`, `CubemapArray`, `GraphicsTexture` | `width`, `height`, `format`, `filterMode`, `wrapMode`. Bei `Texture2D` kommen `SetPixel`, `SetPixels`, `GetPixel`, `GetPixels`, `ReadPixels` und `Apply` hinzu. Aus Lua lassen sich nur `Cubemap` und `CubemapArray` erstellen. |
| `Shader` | `Find(name)`, `isSupported`, `passCount`, `renderQueue`. |
| `Camera` | `fieldOfView`, `nearClipPlane`, `farClipPlane`, `orthographic`, `orthographicSize`, `clearFlags`, `backgroundColor`, `cullingMask`, `targetTexture`, `Render`, `ScreenPointToRay`, `WorldToScreenPoint`, `ScreenToWorldPoint`, `ViewportToWorldPoint` sowie zahlreiche schreibgeschützte Rendering-Eigenschaften. `GetSkyboxMaterial` funktioniert nur in Weltskripten. |
| `Canvas` | `renderMode`, `worldCamera`, `sortingOrder`, `pixelPerfect`, `planeDistance`. |
| `CanvasGroup` | `alpha`, `interactable`, `blocksRaycasts`. |
| `LookAtConstraint`, `AimConstraint`, `ParentConstraint`, `PositionConstraint`, `RotationConstraint`, `ScaleConstraint` | `weight`, `constraintActive`, `AddSource`, `RemoveSource`. |
| `Gradient` | `colorKeys`, `alphaKeys`, `Evaluate`, `mode`. |
| `ScriptableCullingParameters` | Struct mit Parametern für das Culling in der Render-Pipeline. |

### Animation [#animation]

| Typ | Hinweise |
| --- | --- |
| `Animator` | `runtimeAnimatorController`, `avatar`, `rootPosition`, `rootRotation`, `applyRootMotion`, `speed`, `updateMode`, `cullingMode`, `GetFloat`/`SetFloat`, `GetBool`/`SetBool`, `GetInteger`/`SetInteger`, `SetTrigger`, `ResetTrigger`, `IsInTransition`, `Play`, `CrossFade`, `GetCurrentAnimatorStateInfo`, `GetLayerWeight`, `SetLayerWeight`, `GetIKPosition`, `SetIKPosition`, `SetIKRotation`, `GetBoneTransform`. |
| `Animation` | Komponente aus dem älteren Animationssystem (Wiedergabe, Überblendung, IsPlaying). |
| `AnimationClip` | `name`, `length`, `frameRate`, `wrapMode`, `events`. |
| `AnimationCurve` | `keys`, `Evaluate`, `AddKey`, `MoveKey`. |
| `AnimationEvent` | `functionName`, `time`, `floatParameter`, `intParameter`, `stringParameter`. |
| `AnimationState` | Animationszustand des älteren Animationssystems. |
| `AnimatorOverrideController`, `RuntimeAnimatorController` | Assets für Animator Controller. Der Override Controller besitzt den Indexer `this[clipName]`. |
| `AnimatorControllerParameter` | `name`, `type`, `defaultFloat`, `defaultInt`, `defaultBool`. |
| `Avatar`, `AvatarMask` | Avatar-Asset für Humanoid-Rigs und Avatarmaske. |
| `Motion` | Basistyp für Bewegungen in einem Blend Tree. |

Auch die Structs `AnimatorClipInfo`, `AnimatorStateInfo` und `AnimatorTransitionInfo` besitzen Wrapper. Es handelt sich um die Werttypen, die bei Abfragen am Animator zurückgegeben werden.

### Physik [#physics]

| Typ | Hinweise |
| --- | --- |
| `Rigidbody` | `mass`, `linearDamping`, `angularDamping`, `useGravity`, `isKinematic`, `linearVelocity`, `angularVelocity`, `position`, `rotation`, `AddForce`, `AddTorque`, `AddForceAtPosition`, `MovePosition`, `MoveRotation`, `Sleep`, `WakeUp`, `IsSleeping`. |
| `ArticulationBody` | Gelenkverbund mit Einstellungen für Antriebe und Gelenke sowie `linearVelocity` und `AddForce`. |
| `Collider`, `BoxCollider`, `SphereCollider`, `CapsuleCollider`, `MeshCollider`, `WheelCollider`, `TerrainCollider`, `CharacterController` | `enabled`, `isTrigger`, `material`, `sharedMaterial`, `bounds` sowie Felder für die typspezifischen Abmessungen (`size`, `radius`, `center`, `height`). `CharacterController` funktioniert nur in Weltskripten. |
| `CharacterJoint`, `ConfigurableJoint`, `FixedJoint`, `HingeJoint`, `SpringJoint`, `Joint` | Standard-API für Physikgelenke mit `connectedBody`, `anchor`, `breakForce`, `xMotion`, `yMotion`, `zMotion` und Antrieben pro Achse. |
| `Collision`, `Collision2D` | Nutzdaten einer Kollision mit `relativeVelocity`, `contacts`, `impulse`, `gameObject`, `transform`, `rigidbody`. |
| `Cloth` | Komponente zur Stoffsimulation. |
| `ConstantForce`, `ConstantForce2D` | Übt eine konstante Kraft aus. |
| `PhysicsMaterial2D` | Physikmaterial für die 2D-Simulation. |
| `PhysicsUpdateBehaviour2D` | Basisklasse für 2D-Effektoren. |

### 2D-Physik [#physics-2d]

| Typ | Hinweise |
| --- | --- |
| `AnchoredJoint2D`, `Joint2D` | Basistypen für 2D-Gelenke. |
| `AreaEffector2D`, `BuoyancyEffector2D`, `Effector2D` | Effektoren für Kraftfelder in der 2D-Physik. |
| `BoxCollider2D`, `CapsuleCollider2D`, `CircleCollider2D`, `CompositeCollider2D`, `Collider2D` | 2D-Collider mit `size`, `radius`, `edgeRadius` und Kontaktabfragen. |

### Audio [#audio]

| Typ | Hinweise |
| --- | --- |
| `AudioSource` | `clip`, `outputAudioMixerGroup`, `volume`, `pitch`, `mute`, `loop`, `priority`, `spatialBlend`, `dopplerLevel`, `rolloffMode`, `minDistance`, `maxDistance`, `Play`, `PlayOneShot`, `Stop`, `Pause`, `UnPause`, `isPlaying`, `time`, `timeSamples`. |
| `AudioListener` | Die Komponente selbst (`enabled`, `velocityUpdateMode`). Die globale Listener-Lautstärke ist nicht verfügbar. |
| `AudioClip` | `length`, `samples`, `channels`, `frequency`, `loadState`, `GetData`. |
| `AudioReverbZone` | Hallvoreinstellung für eine Zone. |
| `AudioBehaviour` | Basisklasse. |

### Partikel [#particles]

Zu `ParticleSystem` gehören folgende Modultypen: `Burst`, `ColliderData`, `CollisionModule`, `ColorBySpeedModule`, `ColorOverLifetimeModule`, `CustomDataModule`, `EmissionModule`, `EmitParams`, `ExternalForcesModule`, `ForceOverLifetimeModule`, `InheritVelocityModule`, `LifetimeByEmitterSpeedModule`, `LightsModule`, `LimitVelocityOverLifetimeModule`, `SubEmittersModule`, `MinMaxGradient`, `NoiseModule`, `Particle`, `PlaybackState`, `RotationBySpeedModule`, `RotationOverLifetimeModule`, `ShapeModule`, `SizeBySpeedModule`, `SizeOverLifetimeModule`, `TextureSheetAnimationModule`, `TrailModule`, `Trails`, `VelocityOverLifetimeModule`. Sie entsprechen den gleichnamigen Unity-Modulen und stellen deren Schalter und Kurven bereit.

### Szenen, Assets und weitere Typen [#misc--scene--assets]

| Typ | Hinweise |
| --- | --- |
| `Scene` | `name`, `path`, `buildIndex`, `rootCount`, `isLoaded`, `IsValid`. |
| `TextMesh` | 3D-Text aus älteren Unity-Versionen mit `text`, `font`, `fontSize`, `color`, `alignment`. |
| `BillboardAsset` | Billboard für Bäume und Impostors. |

## `UnityEngine.AI` [#unityengineai]

```lua
UnityEngineAI = require("UnityEngine.AI")
```

| Typ | Kurzbeschreibung |
| --- | --- |
| `NavMesh` | NavMesh-Abfragen mit `SamplePosition`, `Raycast`, `CalculatePath`, `FindClosestEdge`, `AllAreas`, `GetAreaNames` und Hilfsfunktionen für NavMesh-Links (`IsLinkActive`, `SetLinkActive`, `IsLinkOccupied`, `IsLinkValid`, `GetLinkOwner`, `SetLinkOwner`). Erreichbar über `UnityEngineAI.NavMesh.*`. |
| `NavMeshAgent` | Komponente für NavMesh-Agenten mit `destination`, `speed`, `angularSpeed`, `acceleration`, `stoppingDistance`, `SetDestination`, `ResetPath`, `Warp`, `isStopped`, `remainingDistance`, `pathStatus`. |
| `NavMeshData` | Asset mit einem vorberechneten NavMesh. |
| `NavMeshHit` | Rückgabe-Struct von `SamplePosition` bzw. `Raycast` mit `position`, `normal`, `distance`, `mask`, `hit`. |

## `UnityEngine.UI` [#unityengineui]

```lua
UI = require("UnityEngine.UI")
```

| Typ | Kurzbeschreibung |
| --- | --- |
| `UIBehaviour` | uGUI-Basisklasse mit `IsActive` und `IsDestroyed`. |
| `AnimationTriggers` | Zusammenfassung der Trigger-Namen für `Selectable` (`normalTrigger`, `highlightedTrigger`, `pressedTrigger`, `selectedTrigger`, `disabledTrigger`). |
| `BaseMeshEffect` | Basisklasse für Oberflächeneffekte, die das Mesh verändern. |
| `BaseRaycaster` | Basisklasse für Raycaster der Benutzeroberfläche. |
| `Button` | `interactable`, Übergang, `OnSubmit`. |
| `CanvasScaler` | `uiScaleMode`, `referenceResolution`, `screenMatchMode`, `matchWidthOrHeight`, `dynamicPixelsPerUnit`. |
| `Dropdown` | `value`, `options`, `captionText`, `captionImage`, `itemText`, `itemImage`, `template`. |
| `FontData` | Struct mit Einstellungen zur Textformatierung (`font`, `fontSize`, `fontStyle`, `alignment`). |
| `Graphic` | Basisklasse für renderbare Oberflächenelemente mit `color`, `raycastTarget`, `canvas`, `mainTexture`, `CrossFadeColor`, `CrossFadeAlpha`. |
| `GraphicRaycaster` | Raycaster für das Canvas mit `ignoreReversedGraphics` und `blockingObjects`. |
| `GridLayoutGroup` | `cellSize`, `spacing`, `startCorner`, `startAxis`, `constraint`, `constraintCount`, `childAlignment`. |
| `HorizontalLayoutGroup`, `VerticalLayoutGroup`, `HorizontalOrVerticalLayoutGroup`, `LayoutGroup` | `spacing`, `childAlignment`, `childForceExpandWidth`/Height, `childControlWidth`/Height. |
| `Image` | `sprite`, `color`, `type`, `fillMethod`, `fillAmount`, `preserveAspect`, `raycastTarget`. |
| `InputField` | `text`, `placeholder`, `characterLimit`, `contentType`, `lineType`, `ActivateInputField`, `DeactivateInputField`, `Select`. |
| `LayoutElement` | `preferredWidth`, `preferredHeight`, `minWidth`, `minHeight`, `flexibleWidth`, `flexibleHeight`, `ignoreLayout`. |
| `Mask` | `showMaskGraphic`, `IsRaycastLocationValid`. |
| `MaskableGraphic` | Flag `maskable` für untergeordnete Grafikelemente. |
| `Outline`, `Shadow` | `effectColor`, `effectDistance`, `useGraphicAlpha`. |
| `Scrollbar` | `value`, `size`, `numberOfSteps`, `direction`. |
| `Selectable` | Basisklasse für auswählbare Oberflächenelemente mit `interactable`, `targetGraphic`, `transition`, `colors`, `spriteState`, `animationTriggers`, `navigation`, `Select`. |
| `Slider` | `minValue`, `maxValue`, `value`, `wholeNumbers`, `direction`. |
| `Text` | `text`, `font`, `fontSize`, `fontStyle`, `alignment`, `color`, `supportRichText`, `horizontalOverflow`, `verticalOverflow`, `resizeTextForBestFit`. |
| `Toggle` | `isOn`, `group`, `graphic`. |
| `ToggleGroup` | `allowSwitchOff`, `NotifyToggleOn`, `AnyTogglesOn`, `ActiveToggles`, `SetAllTogglesOff`. |

Die uGUI-Ereigniseigenschaften (`onClick`, `onValueChanged`, `onEndEdit`, `onSubmit`) lassen sich aus Lua nicht verwenden, da das Spiel keine Lua-Variante dieser Ereignisobjekte bereitstellt. Schon beim Lesen tritt ein Fehler auf, sodass ein Skript auch keine Listener hinzufügen kann. Stattdessen lassen sich `value`, `isOn` oder `text` in `Update` abfragen. Für Objekte, auf die ein Spieler klickt, eignet sich ein [CVR Interactable](/cck/components/cvr-interactable) mit einer Aktion vom Typ Lua Function Call.
