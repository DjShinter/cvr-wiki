---
title: "UnityEngine-Bindungen"
description: "Unity-Typen, auf die du in ChilloutVR Lua über die Module UnityEngine, UnityEngine.AI und UnityEngine.UI zugreifen kannst."
tags: [lua, api, bindings, unity]
source: "ABI.Scripting.CVRSTL.Common.Modules.UnityEngineLuaModule (Assembly-CSharp.dll)"
sourceHash: "16facd4ab164"
---

Auf die meisten Funktionen für Skripte in der Szene greifst du über drei Module zu. `require("UnityEngine")` liefert die grundlegenden Unity-Typen für Mathematik, GameObjects, Rendering, Animation, Physik, Audio und Partikel. Mit `require("UnityEngine.AI")` bekommst du die Typen für die Navigation, mit `require("UnityEngine.UI")` die uGUI-Komponenten. Die bereitgestellten Member behalten ihre Namen aus Unity. Beim Schreiben muss das Objekt in der Regel zu deinen eigenen Inhalten gehören.

In der [Bindungsübersicht](./bindings) steht, wie Wrapper funktionieren. Die Zugriffsregeln findest du unter [Kontext und Berechtigungen](./context-and-permissions). Der aktuelle Build läuft auf Unity 6. Deshalb stellen die Wrapper auch neuere Unity-Member bereit, etwa `PhysicsMaterial` (früher `PhysicMaterial`), `transformHandle`, `GetEntityId` und `Time.timeAsRational`.

## `UnityEngine`

```lua
UnityEngine = require("UnityEngine")
```

Das ist das größte der drei Module. Jede Tabellenzeile fasst daher zusammen, was ein Wrapper bietet. Wenn eine Zeile die Wrapperklasse nennt, findest du dort die vollständige Liste der im aktuellen Build verfügbaren Member.

### Grundlagen für Mathematik und Geometrie (Structs)

Diese Structs stehen als `_LUASTRUCT_Scripted<Name>` bereit und werden als Wert übergeben. Das Modul bietet dafür auch Konstruktoren wie `UnityEngine.NewVector3(x, y, z)` und `UnityEngine.NewQuaternion(...)`.

| Bereitgestellter Typ | Member |
| --- | --- |
| `Vector2` | `x` und `y`, Rechenoperationen, Skalarprodukt, lineare Interpolation und Vektorlänge. Siehe `_LUASTRUCT_ScriptedVector2`. |
| `Vector2Int` | Ganzzahliger 2D-Vektor. |
| `Vector3` | `x`, `y` und `z` sowie die vollständigen Vektoroperationen (`Cross`, `Dot`, `Lerp`, `Slerp`, `Project`, `Reflect`, `Distance`, `magnitude`, `normalized`). |
| `Vector3Int` | Ganzzahliger 3D-Vektor. |
| `Vector4` | `x`, `y`, `z` und `w` sowie lineare Interpolation, Projektion, Skalarprodukt und Abstand. |
| `Quaternion` | `x`, `y`, `z` und `w` sowie `Euler`, `AngleAxis`, `LookRotation`, `Slerp`, `Inverse` und `RotateTowards`. |
| `Matrix4x4` | Grundfunktionen für 4×4-Matrizen. |
| `Color` | `r`, `g`, `b` und `a` sowie `Lerp`, `HSVToRGB` und `RGBToHSV`. |
| `Color32` | Farbe mit einem Byte pro Kanal. |
| `Rect` | `x`, `y`, `width`, `height`, `Contains`, `Overlaps`. |
| `RectInt` | Ganzzahliges Rechteck. |
| `RectOffset` | Randabstände links, rechts, oben und unten. |
| `Bounds` | Achsenparallele Begrenzungsbox mit `center`, `extents`, `size`, `Contains`, `Encapsulate`, `Expand`, `Intersects` und `SqrDistance`. |
| `BoundsInt` | Ganzzahlige achsenparallele Begrenzungsbox. |
| `BoneWeight` | Tupel mit Knochengewichtungen für ein Skinned Mesh. |
| `BoundingSphere` | Mittelpunkt und Radius. |
| `RaycastHit`, `RaycastHit2D` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `textureCoord`. |
| `ContactPoint` | Kontaktpunkt einer Kollision (`point`, `normal`, `separation`, `thisCollider`, `otherCollider`). |
| `ConstraintSource` | `sourceTransform`, `weight`. |
| `JointDrive`, `JointLimits`, `JointMotor`, `JointSpring`, `SoftJointLimit`, `SoftJointLimitSpring` | Structs für die Einstellungen von Physikgelenken. |
| `ArticulationDrive` | Antriebsparameter für einen Gelenkverbund. |
| `SphericalHarmonicsL2` | Koeffizienten der Ambient Probe. |
| `WheelHit` | Messwerte zum Bodenkontakt eines Wheel Colliders. |
| `LayerMask` | Hilfsfunktionen für Layermasken. |

### Statische Hilfsfunktionen

Du erreichst sie über die gemeinsame Modulinstanz, zum Beispiel mit `UnityEngine.Mathf.Sin(x)`.

| Bereitgestellter Typ | Member |
| --- | --- |
| `Mathf` | Alle statischen Member von Unitys `Mathf`, darunter `Sin`, `Cos`, `Lerp`, `Clamp`, `PerlinNoise` und `Approximately`. |
| `Time` | `time`, `deltaTime`, `fixedDeltaTime`, `timeScale`, `frameCount`. |
| `Random` | `value`, `Range`, `insideUnitSphere`, `onUnitSphere`, `rotation`. |
| `Physics` | `Raycast`, `SphereCast`, `BoxCast`, `OverlapSphere`, `CheckSphere` und `gravity`. Siehe `_LUAINSTANCE_ScriptedPhysics`. |
| `Graphics` | Hilfsfunktionen für Blit- und Zeichenoperationen. |
| `ColorUtility` | `TryParseHtmlString`, `ToHtmlStringRGB`. |
| `AnimatorUtility` | Optimiert humanoide Transforms oder hebt die Optimierung wieder auf. |
| `AudioRenderer`, `AudioSettings` | Wiedergabeeinstellungen. |
| `RenderSettings` | Skybox, Umgebungslicht und Nebel. |
| `Compass` | Kompass für Mobilgeräte. Der Typ ist verfügbar, kann aber auf Desktop-Systemen wirkungslos sein. |

### GameObject-Hierarchie, Komponenten und Transforms

| Bereitgestellter Typ | Member (Auswahl) |
| --- | --- |
| `UnityEngine.Object` | Basisklasse aller Unity-Objekte mit `name`, `GetInstanceID`, `ToString`, `Destroy`, `DestroyImmediate` (mit Zugriffsprüfung) und Gleichheitsvergleich. |
| `GameObject` | `name`, `tag`, `layer`, `activeSelf`, `activeInHierarchy`, `transform`, `SetActive`, `AddComponent(typeName)`, `GetComponent(typeName)`, `GetComponentInChildren`, `GetComponents` und `TryGetComponent`. Die Komponentensuche läuft über die gemeinsamen [Hilfsfunktionen für die Komponentensuche](./bindings#component-helpers). |
| `Transform` | `position`, `localPosition`, `rotation`, `localRotation`, `eulerAngles`, `localScale`, `parent`, `forward`, `up`, `right`, `Translate`, `Rotate`, `LookAt` und `Find`, Iteration über untergeordnete Transforms sowie `DetachChildren`, `SetParent`, `SetSiblingIndex`, `InverseTransformPoint` und `TransformDirection`. Siehe `_LUAINSTANCE_ScriptedTransform`. |
| `RectTransform` | Ergänzt `anchoredPosition`, `sizeDelta`, `pivot`, `anchorMin`, `anchorMax`, `offsetMin`, `offsetMax`, `GetWorldCorners` und `GetLocalCorners`. Siehe `_LUAINSTANCE_ScriptedRectTransform`. |
| `Component`, `Behaviour`, `MonoBehaviour`, `ScriptableObject`, `StateMachineBehaviour`, `TrackedReference` | Member der Basisklassen, vor allem `gameObject`, `transform`, `enabled` und Gleichheitsvergleich. |

### Rendering und Meshes

| Bereitgestellter Typ | Hinweise |
| --- | --- |
| `Renderer`, `MeshRenderer`, `SkinnedMeshRenderer`, `BillboardRenderer`, `CanvasRenderer` | `enabled`, `material`, `sharedMaterial`, `materials`, `bounds`, `sortingLayer`, `sortingOrder`, `receiveShadows` und `shadowCastingMode`. Wenn du `material` setzt, tauschst du das Material aus. Das geht nur im Geltungsbereich `SELF`. Siehe `_LUAINSTANCE_ScriptedMeshRenderer` und `_LUAINSTANCE_ScriptedSkinnedMeshRenderer`. |
| `Mesh` | `vertices`, `normals`, `tangents`, `uv`, `uv2` bis `uv8`, `colors`, `triangles`, `bounds`, `bindposes`, `boneWeights`, `blendShapeCount`, `GetBlendShapeName`, `SetVertices`, `SetTriangles`, `RecalculateNormals`, `RecalculateBounds` und `Clear`. Siehe `_LUAINSTANCE_ScriptedMesh`. |
| `MeshFilter` | `mesh`, `sharedMesh`. |
| `Material` | `color`, `mainTexture`, `mainTextureOffset`, `mainTextureScale`, `shader`, `SetColor`, `SetFloat`, `SetInt`, `SetVector`, `SetMatrix`, `SetTexture`, `GetColor`, `GetFloat`, `GetVector`, `HasProperty`, `EnableKeyword`, `DisableKeyword`. |
| `Texture`, `Texture2D`, `Texture3D`, `RenderTexture`, `Cubemap`, `CubemapArray`, `GraphicsTexture` | Grundtypen für Texturen mit `width`, `height`, `format`, `filterMode` und `wrapMode`. `GraphicsTexture` (`UnityEngine.Rendering.GraphicsTexture`) ist im aktuellen Build neu. `Texture2D` ergänzt `SetPixel`, `SetPixels`, `GetPixel`, `Apply`, `EncodeToPNG`, `EncodeToJPG` und `LoadImage`. |
| `Shader` | `Find(name)`, `isSupported`, `passCount`, `renderQueue`. |
| `Camera` | Die vollständige Liste findest du in `_LUAINSTANCE_ScriptedCamera`. Dazu gehören `fieldOfView`, `nearClipPlane`, `farClipPlane`, `orthographic`, `orthographicSize`, `clearFlags`, `backgroundColor`, `cullingMask`, `targetTexture`, `Render`, `ScreenPointToRay`, `WorldToScreenPoint`, `ScreenToWorldPoint` und `ViewportToWorldPoint` sowie viele schreibgeschützte Eigenschaften der Render-Pipeline. |
| `Canvas` | `renderMode`, `worldCamera`, `sortingOrder`, `pixelPerfect`, `planeDistance`. |
| `CanvasGroup` | `alpha`, `interactable`, `blocksRaycasts`. |
| `LookAtConstraint`, `AimConstraint`, `ParentConstraint`, `PositionConstraint`, `RotationConstraint`, `ScaleConstraint` | `weight`, `constraintActive`, `AddSource`, `RemoveSource`, `SetSource`. |
| `Gradient` | `colorKeys`, `alphaKeys`, `Evaluate`, `mode`. |
| `ScriptableCullingParameters` | Struct für die Parameter der Culling-Pipeline. |

### Animation

| Bereitgestellter Typ | Hinweise |
| --- | --- |
| `Animator` | `runtimeAnimatorController`, `avatar`, `rootPosition`, `rootRotation`, `applyRootMotion`, `speed`, `updateMode`, `cullingMode`, `GetFloat`/`SetFloat`, `GetBool`/`SetBool`, `GetInteger`/`SetInteger`, `SetTrigger`, `ResetTrigger`, `IsInTransition`, `Play`, `CrossFade`, `GetCurrentAnimatorStateInfo`, `GetLayerWeight`, `SetLayerWeight`, `GetIKPosition`, `SetIKPosition`, `SetIKRotation`, `GetBoneTransform`. |
| `Animation` | Ältere Animationskomponente zum Abspielen und Überblenden von Animationen mit einer Statusabfrage über IsPlaying. |
| `AnimationClip` | `name`, `length`, `frameRate`, `wrapMode`, `events`. |
| `AnimationCurve` | `keys`, `Evaluate`, `AddKey`, `MoveKey`. |
| `AnimationEvent` | `functionName`, `time`, `floatParameter`, `intParameter`, `stringParameter`. |
| `AnimationState` | Zustand einer Animation im älteren Animationssystem. |
| `AnimatorOverrideController`, `RuntimeAnimatorController` | Assets für Animator Controller. Der Override Controller hat einen Indexer `this[clipName]`. |
| `AnimatorControllerParameter` | `name`, `type`, `defaultFloat`, `defaultInt`, `defaultBool`. |
| `Avatar`, `AvatarMask` | Humanoides Avatar-Asset und Avatarmaske. |
| `Motion` | Basisklasse für Bewegungen in Blend Trees. |

Die Structs `AnimatorClipInfo`, `AnimatorStateInfo` und `AnimatorTransitionInfo` haben ebenfalls Wrapper. Diese Werttypen bekommst du aus den entsprechenden Animator-Abfragen zurück.

### Physik

| Bereitgestellter Typ | Hinweise |
| --- | --- |
| `Rigidbody` | `mass`, `drag`, `angularDrag`, `useGravity`, `isKinematic`, `velocity`, `angularVelocity`, `position`, `rotation`, `AddForce`, `AddTorque`, `AddForceAtPosition`, `MovePosition`, `MoveRotation`, `Sleep`, `WakeUp`, `IsSleeping`. |
| `ArticulationBody` | Wrapper für einen Gelenkverbund in PhysX mit Antriebs- und Gelenkeinstellungen sowie `linearVelocity` und `AddForce`. |
| `Collider`, `BoxCollider`, `SphereCollider`, `CapsuleCollider`, `MeshCollider`, `WheelCollider`, `TerrainCollider`, `CharacterController` | `enabled`, `isTrigger`, `material`, `sharedMaterial`, `bounds` und typspezifische Größenfelder (`size`, `radius`, `center`, `height`). |
| `CharacterJoint`, `ConfigurableJoint`, `FixedJoint`, `HingeJoint`, `SpringJoint`, `Joint` | Standard-Member für Physikgelenke mit `connectedBody`, `anchor`, `breakForce`, `xMotion`, `yMotion` und `zMotion` sowie Antriebseinstellungen pro Achse. |
| `Collision`, `Collision2D` | Nutzdaten einer Kollision mit `relativeVelocity`, `contacts`, `impulse`, `gameObject`, `transform` und `rigidbody`. |
| `Cloth` | Komponente zur Stoffsimulation. |
| `ConstantForce`, `ConstantForce2D` | Wirkt mit konstanter Kraft auf ein Objekt. |
| `PhysicsMaterial2D` | Physikmaterial für 2D. |
| `PhysicsUpdateBehaviour2D` | Basisklasse für 2D-Effektoren. |

### 2D-Physik

| Bereitgestellter Typ | Hinweise |
| --- | --- |
| `AnchoredJoint2D`, `Joint2D` | Basisklassen für 2D-Gelenke. |
| `AreaEffector2D`, `BuoyancyEffector2D`, `Effector2D` | Effektoren für Kraftfelder in 2D. |
| `BoxCollider2D`, `CapsuleCollider2D`, `CircleCollider2D`, `CompositeCollider2D`, `Collider2D` | 2D-Collider mit `size`, `radius`, `edgeRadius` und `usedByComposite` sowie Abfragen zu Kontakten. |

### Audio

| Bereitgestellter Typ | Hinweise |
| --- | --- |
| `AudioSource` | `clip`, `outputAudioMixerGroup`, `volume`, `pitch`, `mute`, `loop`, `priority`, `spatialBlend`, `dopplerLevel`, `rolloffMode`, `minDistance`, `maxDistance`, `Play`, `PlayOneShot`, `Stop`, `Pause`, `UnPause`, `isPlaying`, `time`, `timeSamples`. |
| `AudioListener` | `volume`, `pause`. |
| `AudioClip` | `length`, `samples`, `channels`, `frequency`, `loadState`, `GetData`, `SetData`. |
| `AudioReverbZone` | Hall-Preset für eine Hallzone. |
| `AudioBehaviour` | Basisklasse. |

### Partikel

Der Wrapper `ParticleSystem` enthält die folgenden verschachtelten Structs. `Burst`, `ColliderData`, `CollisionModule`, `ColorBySpeedModule`, `ColorOverLifetimeModule`, `CustomDataModule`, `EmissionModule`, `EmitParams`, `ExternalForcesModule`, `ForceOverLifetimeModule`, `InheritVelocityModule`, `LifetimeByEmitterSpeedModule`, `LightsModule`, `LimitVelocityOverLifetimeModule`, `SubEmittersModule`, `MinMaxGradient`, `NoiseModule`, `Particle`, `PlaybackState`, `RotationBySpeedModule`, `RotationOverLifetimeModule`, `ShapeModule`, `SizeBySpeedModule`, `SizeOverLifetimeModule`, `TextureSheetAnimationModule`, `TrailModule`, `Trails` und `VelocityOverLifetimeModule`. Die Structs entsprechen den gleichnamigen Unity-Modulen und stellen deren Toggles und Animationskurven bereit. Die vollständige Liste der Member findest du in `_LUAINSTANCE_ScriptedParticleSystem`.

### Szenen, Assets und weitere Typen

| Bereitgestellter Typ | Hinweise |
| --- | --- |
| `Scene` | Struct für eine Szene mit `name`, `path`, `buildIndex`, `rootCount` und `GetRootGameObjects`. |
| `TextMesh` | Ältere Komponente für 3D-Text mit `text`, `font`, `fontSize`, `color` und `alignment`. |
| `BillboardAsset` | Billboard für Bäume und andere Impostors. |

## `UnityEngine.AI`

```lua
UnityEngineAI = require("UnityEngine.AI")
```

| Bereitgestellter Typ | Kurzbeschreibung |
| --- | --- |
| `NavMesh` | Statische Funktionen für globale NavMesh-Abfragen mit `SamplePosition`, `Raycast`, `CalculatePath`, `FindClosestEdge`, `allAreas` und `GetAreaNames`. Für Links stehen `IsLinkActive`, `SetLinkActive`, `IsLinkOccupied`, `IsLinkValid`, `GetLinkOwner` und `SetLinkOwner` zur Verfügung. Du erreichst sie über `UnityEngineAI.NavMesh.*`. Siehe `_LUASTATIC_ScriptedNavMesh`. |
| `NavMeshAgent` | Agentenkomponente mit `destination`, `speed`, `angularSpeed`, `acceleration`, `stoppingDistance`, `SetDestination`, `ResetPath`, `Warp`, `isStopped`, `remainingDistance` und `pathStatus`. Siehe `_LUAINSTANCE_ScriptedNavMeshAgent`. |
| `NavMeshData` | Asset mit einem gebackenen NavMesh. |
| `NavMeshHit` | Ergebnis von `SamplePosition` oder `Raycast` als Struct mit `position`, `normal`, `distance`, `mask` und `hit`. |

## `UnityEngine.UI`

```lua
UI = require("UnityEngine.UI")
```

| Bereitgestellter Typ | Kurzbeschreibung |
| --- | --- |
| `UIBehaviour` | uGUI-Basisklasse mit `IsActive` und `IsDestroyed`. |
| `AnimationTriggers` | Bündelt die Triggernamen für `Selectable` (`normalTrigger`, `highlightedTrigger`, `pressedTrigger`, `selectedTrigger`, `disabledTrigger`). |
| `BaseMeshEffect` | Basisklasse für UI-Effekte, die das Mesh verändern. |
| `BaseRaycaster` | Basisklasse für UI-Raycaster. |
| `Button` | Ereignis `onClick`, `interactable`, Übergang und `OnSubmit`. Siehe `_LUAINSTANCE_ScriptedButton`. |
| `CanvasScaler` | `uiScaleMode`, `referenceResolution`, `screenMatchMode`, `matchWidthOrHeight`, `dynamicPixelsPerUnit`. |
| `Dropdown` | `value`, `options`, `captionText`, `captionImage`, `itemText`, `itemImage`, `template`, `onValueChanged`. |
| `FontData` | Struct für den Textstil mit `font`, `fontSize`, `fontStyle` und `alignment`. |
| `Graphic` | Basisklasse für sichtbare UI-Elemente mit `color`, `material`, `raycastTarget`, `canvas`, `SetVerticesDirty` und `SetLayoutDirty`. |
| `GraphicRaycaster` | Raycaster für den Canvas mit `ignoreReversedGraphics` und `blockingObjects`. |
| `GridLayoutGroup` | `cellSize`, `spacing`, `startCorner`, `startAxis`, `constraint`, `constraintCount`, `childAlignment`. |
| `HorizontalLayoutGroup`, `VerticalLayoutGroup`, `HorizontalOrVerticalLayoutGroup`, `LayoutGroup` | `spacing`, `childAlignment`, `childForceExpandWidth`/Height, `childControlWidth`/Height. |
| `Image` | `sprite`, `color`, `type`, `fillMethod`, `fillAmount`, `preserveAspect`, `raycastTarget`. |
| `InputField` | `text`, `placeholder`, `characterLimit`, `contentType`, `lineType`, `onValueChanged`, `onEndEdit`, `ActivateInputField`, `DeactivateInputField`, `Select`. |
| `LayoutElement` | `preferredWidth`, `preferredHeight`, `minWidth`, `minHeight`, `flexibleWidth`, `flexibleHeight`, `ignoreLayout`. |
| `Mask` | `showMaskGraphic`, `IsRaycastLocationValid`. |
| `MaskableGraphic` | Das Flag `maskable` für untergeordnete Grafikelemente. |
| `Outline`, `Shadow` | `effectColor`, `effectDistance`, `useGraphicAlpha`. |
| `Scrollbar` | `value`, `size`, `numberOfSteps`, `direction`, `onValueChanged`. |
| `Selectable` | Basisklasse für auswählbare UI-Elemente mit `interactable`, `targetGraphic`, `transition`, `colors`, `spriteState`, `animationTriggers`, `navigation` und `Select`. |
| `Slider` | `minValue`, `maxValue`, `value`, `wholeNumbers`, `direction`, `onValueChanged`. |
| `Text` | `text`, `font`, `fontSize`, `fontStyle`, `alignment`, `color`, `supportRichText`, `horizontalOverflow`, `verticalOverflow`, `resizeTextForBestFit`. |
| `Toggle` | `isOn`, `group`, `graphic`, `onValueChanged`. |
| `ToggleGroup` | `allowSwitchOff`, `NotifyToggleOn`, `AnyTogglesOn`, `ActiveToggles`, `SetAllTogglesOff`. |
