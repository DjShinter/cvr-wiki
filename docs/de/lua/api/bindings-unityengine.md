---
title: "UnityEngine-Bindungen"
description: "Unity-Typen, die ChilloutVR für Lua über die Module UnityEngine, UnityEngine.AI und UnityEngine.UI bereitstellt."
tags: [lua, api, bindings, unity]
source: "ABI.Scripting.CVRSTL.Common.Modules.UnityEngineLuaModule (Assembly-CSharp.dll)"
sourceHash: "16facd4ab164"
---

Die meisten Zugriffe eines Skripts auf die Unity-Szene laufen über drei Module. `require("UnityEngine")` lädt grundlegende Unity-Typen wie mathematische Structs und GameObjects sowie Typen für Rendering, Animation, Physik, Audio und Partikel. `require("UnityEngine.AI")` lädt die Typen für die Navigation, `require("UnityEngine.UI")` die uGUI-Komponenten. Die gebundenen API-Elemente behalten ihre Unity-Namen. Schreibzugriffe setzen in der Regel voraus, dass das Objekt zum selben Inhalt wie das Skript gehört.

Die [Bindungsübersicht](./bindings) erläutert die Funktionsweise der Wrapper. Welche Aufrufe zulässig sind, beschreibt [Kontext und Berechtigungen](./context-and-permissions). Da der aktuelle Spiel-Build mit Unity 6 läuft, enthalten die Wrapper auch neuere API-Elemente wie `PhysicsMaterial` (früher `PhysicMaterial`), `transformHandle`, `GetEntityId` und `Time.timeAsRational`.

## `UnityEngine` [#unityengine]

```lua
UnityEngine = require("UnityEngine")
```

Da dieses Modul die meisten Typen umfasst, fasst jede Tabellenzeile die wichtigsten API-Elemente des jeweiligen Wrappers zusammen. Ist eine Wrapperklasse angegeben, ist sie für den Umfang der API im Spiel-Build maßgeblich.

### Mathematische und geometrische Structs [#core-math--geometry-structs]

Die Structs sind als `_LUASTRUCT_Scripted<Name>` gebunden und werden als Wert übergeben. Instanzen lassen sich mit den Konstruktoren des Moduls erzeugen, etwa mit `UnityEngine.NewVector3(x, y, z)` oder `UnityEngine.NewQuaternion(...)`.

| Bereitgestellter Typ | API-Elemente |
| --- | --- |
| `Vector2` | `x` und `y` sowie Rechenoperationen für Vektoren, Skalarprodukt, lineare Interpolation und Vektorlänge (siehe `_LUASTRUCT_ScriptedVector2`). |
| `Vector2Int` | Zweidimensionaler Vektor mit ganzzahligen Komponenten. |
| `Vector3` | `x`, `y` und `z` sowie die vollständige Vektor-API, etwa `Cross`, `Dot`, `Lerp`, `Slerp`, `Project`, `Reflect`, `Distance`, `magnitude` und `normalized`. |
| `Vector3Int` | Dreidimensionaler Vektor mit ganzzahligen Komponenten. |
| `Vector4` | `x`, `y`, `z` und `w` sowie Operationen für Interpolation, Projektion, Skalarprodukt und Abstand. |
| `Quaternion` | `x`, `y`, `z` und `w` sowie `Euler`, `AngleAxis`, `LookRotation`, `Slerp`, `Inverse` und `RotateTowards`. |
| `Matrix4x4` | Grundlegende Operationen für 4×4-Matrizen. |
| `Color` | `r`, `g`, `b` und `a` sowie `Lerp`, `HSVToRGB` und `RGBToHSV`. |
| `Color32` | Farbwert mit einem Byte je Kanal. |
| `Rect` | `x`, `y`, `width`, `height`, `Contains`, `Overlaps`. |
| `RectInt` | Rechteck mit ganzzahligen Koordinaten und Abmessungen. |
| `RectOffset` | Abstände zum linken, rechten, oberen und unteren Rand. |
| `Bounds` | Begrenzungsbox entlang der Koordinatenachsen mit `center`, `extents`, `size`, `Contains`, `Encapsulate`, `Expand`, `Intersects` und `SqrDistance`. |
| `BoundsInt` | Achsenparallele Begrenzungsbox mit ganzzahligen Werten. |
| `BoneWeight` | Tupel mit Knochengewichtungen eines Skinned Meshes. |
| `BoundingSphere` | Begrenzungskugel mit Mittelpunkt und Radius. |
| `RaycastHit`, `RaycastHit2D` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `textureCoord`. |
| `ContactPoint` | Daten am Kontaktpunkt zweier kollidierender Objekte (`point`, `normal`, `separation`, `thisCollider`, `otherCollider`). |
| `ConstraintSource` | `sourceTransform`, `weight`. |
| `JointDrive`, `JointLimits`, `JointMotor`, `JointSpring`, `SoftJointLimit`, `SoftJointLimitSpring` | Structs mit Parametern für Gelenke in der Physiksimulation. |
| `ArticulationDrive` | Parameter für den Antrieb eines Gelenkverbunds. |
| `SphericalHarmonicsL2` | Koeffizienten der Ambient Probe für das Umgebungslicht. |
| `WheelHit` | Angaben zum Bodenkontakt eines Wheel Collider. |
| `LayerMask` | Hilfsfunktionen für die Bitmasken von Layern. |

### Statische Hilfsfunktionen [#static-helpers]

Die statischen Hilfsfunktionen lassen sich über die Singleton-Instanz des Moduls aufrufen, etwa mit `UnityEngine.Mathf.Sin(x)`.

| Bereitgestellter Typ | API-Elemente |
| --- | --- |
| `Mathf` | Vollständige statische API von `Mathf` in Unity, darunter `Sin`, `Cos`, `Lerp`, `Clamp`, `PerlinNoise` und `Approximately`. |
| `Time` | `time`, `deltaTime`, `fixedDeltaTime`, `timeScale`, `frameCount`. |
| `Random` | `value`, `Range`, `insideUnitSphere`, `onUnitSphere`, `rotation`. |
| `Physics` | `Raycast`, `SphereCast`, `BoxCast`, `OverlapSphere`, `CheckSphere` und `gravity` (siehe `_LUAINSTANCE_ScriptedPhysics`). |
| `Graphics` | Hilfsfunktionen zum Übertragen von Texturen per Blit und zum Zeichnen. |
| `ColorUtility` | `TryParseHtmlString`, `ToHtmlStringRGB`. |
| `AnimatorUtility` | Optimiert die Transforms eines Humanoid-Rigs und kann die Optimierung wieder aufheben. |
| `AudioRenderer`, `AudioSettings` | Einstellungen für die Audiowiedergabe. |
| `RenderSettings` | Einstellungen für Skybox, Umgebungslicht und Nebel. |
| `Compass` | Kompass für Mobilgeräte, dessen Bindung im Desktop-Modus wirkungslos sein kann. |

### GameObject-Hierarchie, Komponenten und Transforms [#gameobject-tree-components-transforms]

| Bereitgestellter Typ | API-Elemente (Auswahl) |
| --- | --- |
| `UnityEngine.Object` | Basisklasse aller Unity-Objekte. Verfügbar sind `name`, `GetInstanceID`, `ToString`, `Destroy`, `DestroyImmediate` (mit Zugriffsprüfung) sowie der Gleichheitsvergleich. |
| `GameObject` | `name`, `tag`, `layer`, `activeSelf`, `activeInHierarchy`, `transform`, `SetActive`, `AddComponent(typeName)`, `GetComponent(typeName)`, `GetComponentInChildren`, `GetComponents` und `TryGetComponent`. Die Suche nutzt die gemeinsamen [Hilfsfunktionen für die Komponentensuche](./bindings#component-helpers). |
| `Transform` | `position`, `localPosition`, `rotation`, `localRotation`, `eulerAngles`, `localScale`, `parent`, `forward`, `up`, `right`, `Translate`, `Rotate`, `LookAt` und `Find`. Die untergeordneten Transforms lassen sich durchlaufen. Hinzu kommen `DetachChildren`, `SetParent`, `SetSiblingIndex`, `InverseTransformPoint` und `TransformDirection` (siehe `_LUAINSTANCE_ScriptedTransform`). |
| `RectTransform` | Zusätzlich `anchoredPosition`, `sizeDelta`, `pivot`, `anchorMin`, `anchorMax`, `offsetMin`, `offsetMax`, `GetWorldCorners` und `GetLocalCorners` (siehe `_LUAINSTANCE_ScriptedRectTransform`). |
| `Component`, `Behaviour`, `MonoBehaviour`, `ScriptableObject`, `StateMachineBehaviour`, `TrackedReference` | API-Elemente der Basisklassen, insbesondere `gameObject`, `transform` und `enabled` sowie der Gleichheitsvergleich. |

### Rendering und Meshes [#rendering--mesh]

| Bereitgestellter Typ | Hinweise |
| --- | --- |
| `Renderer`, `MeshRenderer`, `SkinnedMeshRenderer`, `BillboardRenderer`, `CanvasRenderer` | `enabled`, `material`, `sharedMaterial`, `materials`, `bounds`, `sortingLayer`, `sortingOrder`, `receiveShadows` und `shadowCastingMode`. Ein Schreibzugriff auf `material` tauscht das Material aus und ist nur im Geltungsbereich `SELF` zulässig (siehe `_LUAINSTANCE_ScriptedMeshRenderer` und `_LUAINSTANCE_ScriptedSkinnedMeshRenderer`). |
| `Mesh` | `vertices`, `normals`, `tangents`, `uv`, `uv2` bis `uv8`, `colors`, `triangles`, `bounds`, `bindposes`, `boneWeights`, `blendShapeCount`, `GetBlendShapeName`, `SetVertices`, `SetTriangles`, `RecalculateNormals`, `RecalculateBounds` und `Clear` (siehe `_LUAINSTANCE_ScriptedMesh`). |
| `MeshFilter` | `mesh`, `sharedMesh`. |
| `Material` | `color`, `mainTexture`, `mainTextureOffset`, `mainTextureScale`, `shader`, `SetColor`, `SetFloat`, `SetInt`, `SetVector`, `SetMatrix`, `SetTexture`, `GetColor`, `GetFloat`, `GetVector`, `HasProperty`, `EnableKeyword`, `DisableKeyword`. |
| `Texture`, `Texture2D`, `Texture3D`, `RenderTexture`, `Cubemap`, `CubemapArray`, `GraphicsTexture` | Grundtypen für Texturen mit `width`, `height`, `format`, `filterMode` und `wrapMode`. Im aktuellen Spiel-Build kommt `GraphicsTexture` (`UnityEngine.Rendering.GraphicsTexture`) hinzu. `Texture2D` bietet außerdem `SetPixel`, `SetPixels`, `GetPixel`, `Apply`, `EncodeToPNG`, `EncodeToJPG` und `LoadImage`. |
| `Shader` | `Find(name)`, `isSupported`, `passCount`, `renderQueue`. |
| `Camera` | `_LUAINSTANCE_ScriptedCamera` enthält die vollständige Kamera-API mit `fieldOfView`, `nearClipPlane`, `farClipPlane`, `orthographic`, `orthographicSize`, `clearFlags`, `backgroundColor`, `cullingMask`, `targetTexture`, `Render`, `ScreenPointToRay`, `WorldToScreenPoint`, `ScreenToWorldPoint` und `ViewportToWorldPoint` sowie zahlreichen Eigenschaften der Render-Pipeline, die sich nur lesen lassen. |
| `Canvas` | `renderMode`, `worldCamera`, `sortingOrder`, `pixelPerfect`, `planeDistance`. |
| `CanvasGroup` | `alpha`, `interactable`, `blocksRaycasts`. |
| `LookAtConstraint`, `AimConstraint`, `ParentConstraint`, `PositionConstraint`, `RotationConstraint`, `ScaleConstraint` | `weight`, `constraintActive`, `AddSource`, `RemoveSource`, `SetSource`. |
| `Gradient` | `colorKeys`, `alphaKeys`, `Evaluate`, `mode`. |
| `ScriptableCullingParameters` | Struct mit Parametern für die Sichtbarkeitsprüfung in der Render-Pipeline. |

### Animation [#animation]

| Bereitgestellter Typ | Hinweise |
| --- | --- |
| `Animator` | `runtimeAnimatorController`, `avatar`, `rootPosition`, `rootRotation`, `applyRootMotion`, `speed`, `updateMode`, `cullingMode`, `GetFloat`/`SetFloat`, `GetBool`/`SetBool`, `GetInteger`/`SetInteger`, `SetTrigger`, `ResetTrigger`, `IsInTransition`, `Play`, `CrossFade`, `GetCurrentAnimatorStateInfo`, `GetLayerWeight`, `SetLayerWeight`, `GetIKPosition`, `SetIKPosition`, `SetIKRotation`, `GetBoneTransform`. |
| `Animation` | Komponente aus dem älteren Animationssystem für die Wiedergabe und Überblendung von Animationen sowie die Statusabfrage mit IsPlaying. |
| `AnimationClip` | `name`, `length`, `frameRate`, `wrapMode`, `events`. |
| `AnimationCurve` | `keys`, `Evaluate`, `AddKey`, `MoveKey`. |
| `AnimationEvent` | `functionName`, `time`, `floatParameter`, `intParameter`, `stringParameter`. |
| `AnimationState` | Animationszustand des älteren Animationssystems. |
| `AnimatorOverrideController`, `RuntimeAnimatorController` | Assets für Animator Controller. Beim Animator Override Controller lassen sich Clips über den Indexer `this[clipName]` ansprechen. |
| `AnimatorControllerParameter` | `name`, `type`, `defaultFloat`, `defaultInt`, `defaultBool`. |
| `Avatar`, `AvatarMask` | Avatar-Asset für Humanoid-Rigs und Avatarmaske. |
| `Motion` | Basisklasse für Bewegungen innerhalb eines Blend Tree. |

Auch für die Structs `AnimatorClipInfo`, `AnimatorStateInfo` und `AnimatorTransitionInfo` gibt es Wrapper. Die Abfragen am Animator liefern diese Typen als Werte zurück.

### Physik [#physics]

| Bereitgestellter Typ | Hinweise |
| --- | --- |
| `Rigidbody` | `mass`, `drag`, `angularDrag`, `useGravity`, `isKinematic`, `velocity`, `angularVelocity`, `position`, `rotation`, `AddForce`, `AddTorque`, `AddForceAtPosition`, `MovePosition`, `MoveRotation`, `Sleep`, `WakeUp`, `IsSleeping`. |
| `ArticulationBody` | Wrapper für einen Gelenkverbund in PhysX. Er stellt Einstellungen für Antriebe und Gelenke sowie `linearVelocity` und `AddForce` bereit. |
| `Collider`, `BoxCollider`, `SphereCollider`, `CapsuleCollider`, `MeshCollider`, `WheelCollider`, `TerrainCollider`, `CharacterController` | `enabled`, `isTrigger`, `material`, `sharedMaterial` und `bounds` sowie Felder für die Abmessungen des jeweiligen Collider-Typs (`size`, `radius`, `center`, `height`). |
| `CharacterJoint`, `ConfigurableJoint`, `FixedJoint`, `HingeJoint`, `SpringJoint`, `Joint` | Gemeinsame API für Physikgelenke mit `connectedBody`, `anchor`, `breakForce`, `xMotion`, `yMotion` und `zMotion` sowie Antrieben pro Achse. |
| `Collision`, `Collision2D` | Nutzdaten zu einer Kollision mit `relativeVelocity`, `contacts`, `impulse`, `gameObject`, `transform` und `rigidbody`. |
| `Cloth` | Komponente zur Simulation von Stoff. |
| `ConstantForce`, `ConstantForce2D` | Übt eine konstante Kraft auf ein Physikobjekt aus. |
| `PhysicsMaterial2D` | Physikmaterial für die 2D-Simulation. |
| `PhysicsUpdateBehaviour2D` | Gemeinsame Basisklasse der 2D-Effektoren. |

### 2D-Physik [#physics-2d]

| Bereitgestellter Typ | Hinweise |
| --- | --- |
| `AnchoredJoint2D`, `Joint2D` | Basistypen der Gelenke in der 2D-Physik. |
| `AreaEffector2D`, `BuoyancyEffector2D`, `Effector2D` | Effektoren für Kraftfelder der 2D-Physik. |
| `BoxCollider2D`, `CapsuleCollider2D`, `CircleCollider2D`, `CompositeCollider2D`, `Collider2D` | Collider für die 2D-Physik mit `size`, `radius`, `edgeRadius` und `usedByComposite` sowie Methoden zur Kontaktabfrage. |

### Audio [#audio]

| Bereitgestellter Typ | Hinweise |
| --- | --- |
| `AudioSource` | `clip`, `outputAudioMixerGroup`, `volume`, `pitch`, `mute`, `loop`, `priority`, `spatialBlend`, `dopplerLevel`, `rolloffMode`, `minDistance`, `maxDistance`, `Play`, `PlayOneShot`, `Stop`, `Pause`, `UnPause`, `isPlaying`, `time`, `timeSamples`. |
| `AudioListener` | `volume`, `pause`. |
| `AudioClip` | `length`, `samples`, `channels`, `frequency`, `loadState`, `GetData`, `SetData`. |
| `AudioReverbZone` | Voreinstellung für den Hall innerhalb einer Zone. |
| `AudioBehaviour` | Basisklasse für Audio-Behaviours. |

### Partikel [#particles]

Zu `ParticleSystem` gehören die verschachtelten Structs `Burst`, `ColliderData`, `CollisionModule`, `ColorBySpeedModule`, `ColorOverLifetimeModule`, `CustomDataModule`, `EmissionModule`, `EmitParams`, `ExternalForcesModule`, `ForceOverLifetimeModule`, `InheritVelocityModule`, `LifetimeByEmitterSpeedModule`, `LightsModule`, `LimitVelocityOverLifetimeModule`, `SubEmittersModule`, `MinMaxGradient`, `NoiseModule`, `Particle`, `PlaybackState`, `RotationBySpeedModule`, `RotationOverLifetimeModule`, `ShapeModule`, `SizeBySpeedModule`, `SizeOverLifetimeModule`, `TextureSheetAnimationModule`, `TrailModule`, `Trails` und `VelocityOverLifetimeModule`. Sie entsprechen den gleichnamigen Unity-Modulen und geben Zugriff auf deren Schalter und Animationskurven. Die vollständige API steht in `_LUAINSTANCE_ScriptedParticleSystem`.

### Szenen, Assets und weitere Typen [#misc--scene--assets]

| Bereitgestellter Typ | Hinweise |
| --- | --- |
| `Scene` | Szenen-Struct mit `name`, `path`, `buildIndex`, `rootCount` und `GetRootGameObjects`. |
| `TextMesh` | Komponente für 3D-Text aus älteren Unity-Versionen mit `text`, `font`, `fontSize`, `color` und `alignment`. |
| `BillboardAsset` | Billboards für Bäume und andere Impostors. |

## `UnityEngine.AI` [#unityengineai]

```lua
UnityEngineAI = require("UnityEngine.AI")
```

| Bereitgestellter Typ | Kurzbeschreibung |
| --- | --- |
| `NavMesh` | Statische Hilfsfunktionen für globale NavMesh-Abfragen wie `SamplePosition`, `Raycast`, `CalculatePath`, `FindClosestEdge`, `allAreas` und `GetAreaNames` sowie für NavMesh-Links (`IsLinkActive`, `SetLinkActive`, `IsLinkOccupied`, `IsLinkValid`, `GetLinkOwner` und `SetLinkOwner`). Der Zugriff erfolgt über `UnityEngineAI.NavMesh.*` (siehe `_LUASTATIC_ScriptedNavMesh`). |
| `NavMeshAgent` | Komponente für NavMesh-Agenten mit `destination`, `speed`, `angularSpeed`, `acceleration`, `stoppingDistance`, `SetDestination`, `ResetPath`, `Warp`, `isStopped`, `remainingDistance` und `pathStatus` (siehe `_LUAINSTANCE_ScriptedNavMeshAgent`). |
| `NavMeshData` | Asset, in dem ein gebackenes NavMesh gespeichert ist. |
| `NavMeshHit` | Rückgabe-Struct von `SamplePosition` und `Raycast` mit `position`, `normal`, `distance`, `mask` und `hit`. |

## `UnityEngine.UI` [#unityengineui]

```lua
UI = require("UnityEngine.UI")
```

| Bereitgestellter Typ | Kurzbeschreibung |
| --- | --- |
| `UIBehaviour` | Basisklasse von uGUI mit `IsActive` und `IsDestroyed`. |
| `AnimationTriggers` | Namen der Animationstrigger für `Selectable` (`normalTrigger`, `highlightedTrigger`, `pressedTrigger`, `selectedTrigger`, `disabledTrigger`). |
| `BaseMeshEffect` | Basisklasse für Oberflächeneffekte, die das Mesh verändern. |
| `BaseRaycaster` | Basisklasse der Raycaster für die Benutzeroberfläche. |
| `Button` | Schaltfläche mit dem Ereignis `onClick`, `interactable`, Übergang und `OnSubmit` (siehe `_LUAINSTANCE_ScriptedButton`). |
| `CanvasScaler` | `uiScaleMode`, `referenceResolution`, `screenMatchMode`, `matchWidthOrHeight`, `dynamicPixelsPerUnit`. |
| `Dropdown` | `value`, `options`, `captionText`, `captionImage`, `itemText`, `itemImage`, `template`, `onValueChanged`. |
| `FontData` | Struct mit Einstellungen zur Textformatierung (`font`, `fontSize`, `fontStyle` und `alignment`). |
| `Graphic` | Basisklasse für renderbare Oberflächenelemente mit `color`, `material`, `raycastTarget`, `canvas`, `SetVerticesDirty` und `SetLayoutDirty`. |
| `GraphicRaycaster` | Raycaster für das Canvas mit `ignoreReversedGraphics` und `blockingObjects`. |
| `GridLayoutGroup` | `cellSize`, `spacing`, `startCorner`, `startAxis`, `constraint`, `constraintCount`, `childAlignment`. |
| `HorizontalLayoutGroup`, `VerticalLayoutGroup`, `HorizontalOrVerticalLayoutGroup`, `LayoutGroup` | `spacing`, `childAlignment`, `childForceExpandWidth`/Height, `childControlWidth`/Height. |
| `Image` | `sprite`, `color`, `type`, `fillMethod`, `fillAmount`, `preserveAspect`, `raycastTarget`. |
| `InputField` | `text`, `placeholder`, `characterLimit`, `contentType`, `lineType`, `onValueChanged`, `onEndEdit`, `ActivateInputField`, `DeactivateInputField`, `Select`. |
| `LayoutElement` | `preferredWidth`, `preferredHeight`, `minWidth`, `minHeight`, `flexibleWidth`, `flexibleHeight`, `ignoreLayout`. |
| `Mask` | `showMaskGraphic`, `IsRaycastLocationValid`. |
| `MaskableGraphic` | `maskable` legt für untergeordnete Grafikelemente fest, ob sie sich maskieren lassen. |
| `Outline`, `Shadow` | `effectColor`, `effectDistance`, `useGraphicAlpha`. |
| `Scrollbar` | `value`, `size`, `numberOfSteps`, `direction`, `onValueChanged`. |
| `Selectable` | Basisklasse für auswählbare Oberflächenelemente mit `interactable`, `targetGraphic`, `transition`, `colors`, `spriteState`, `animationTriggers`, `navigation` und `Select`. |
| `Slider` | `minValue`, `maxValue`, `value`, `wholeNumbers`, `direction`, `onValueChanged`. |
| `Text` | `text`, `font`, `fontSize`, `fontStyle`, `alignment`, `color`, `supportRichText`, `horizontalOverflow`, `verticalOverflow`, `resizeTextForBestFit`. |
| `Toggle` | `isOn`, `group`, `graphic`, `onValueChanged`. |
| `ToggleGroup` | `allowSwitchOff`, `NotifyToggleOn`, `AnyTogglesOn`, `ActiveToggles`, `SetAllTogglesOff`. |
