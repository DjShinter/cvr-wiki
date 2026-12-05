---
title: "UnityEngine-bindings"
description: "Unity-typen die je in ChilloutVR vanuit Lua kunt gebruiken via de modules UnityEngine, UnityEngine.AI en UnityEngine.UI."
tags: [lua, api, bindings, unity]
source: "ABI.Scripting.CVRSTL.Common.Modules.UnityEngineLuaModule (Assembly-CSharp.dll)"
sourceHash: "16facd4ab164"
---

Voor de meeste dingen die je script in een scène doet, gebruik je deze drie modules. Met `require("UnityEngine")` krijg je de basistypen van Unity voor onder meer wiskunde, GameObjects, rendering, animatie, fysica, audio en deeltjes. Met `require("UnityEngine.AI")` krijg je de typen voor navigatie en met `require("UnityEngine.UI")` de uGUI-componenten. De leden in de wrappers houden hun Unity-naam. Om iets te wijzigen moet het object meestal binnen je eigen content vallen.

In het [bindingsoverzicht](./bindings) lees je hoe wrappers werken. De toegangsregels staan onder [Context en rechten](./context-and-permissions). De huidige build van het spel gebruikt Unity 6. De wrappers bevatten daardoor nieuwere Unity-leden zoals `PhysicsMaterial` (de opvolger van `PhysicMaterial`), `transformHandle`, `GetEntityId` en `Time.timeAsRational`.

## `UnityEngine`

```lua
UnityEngine = require("UnityEngine")
```

Dit is de grootste module. Elke rij geeft daarom een overzicht van de wrapper. Als er een wrapperklasse bij staat, vind je in die klasse de volledige lijst met leden voor deze build van het spel.

### Wiskunde en meetkunde (structs)

Deze typen zijn beschikbaar als `_LUASTRUCT_Scripted<Name>`. Je geeft ze door op waarde. De module heeft er ook constructors voor, zoals `UnityEngine.NewVector3(x, y, z)` en `UnityEngine.NewQuaternion(...)`.

| Type met wrapper | Leden |
| --- | --- |
| `Vector2` | `x` en `y`, rekenbewerkingen, inwendig product, lineaire interpolatie en lengte. Zie `_LUASTRUCT_ScriptedVector2`. |
| `Vector2Int` | 2D-vector met gehele getallen. |
| `Vector3` | `x`, `y` en `z`, plus alle wiskundige bewerkingen (`Cross`, `Dot`, `Lerp`, `Slerp`, `Project`, `Reflect`, `Distance`, `magnitude`, `normalized`). |
| `Vector3Int` | 3D-vector met gehele getallen. |
| `Vector4` | `x`, `y`, `z` en `w`, plus lineaire interpolatie, projectie, inwendig product en afstand. |
| `Quaternion` | `x`, `y`, `z` en `w`, plus `Euler`, `AngleAxis`, `LookRotation`, `Slerp`, `Inverse` en `RotateTowards`. |
| `Matrix4x4` | Basisbewerkingen voor 4×4-matrices. |
| `Color` | `r`, `g`, `b` en `a`, plus `Lerp`, `HSVToRGB` en `RGBToHSV`. |
| `Color32` | Kleur met één byte per kanaal. |
| `Rect` | `x`, `y`, `width`, `height`, `Contains`, `Overlaps`. |
| `RectInt` | Rechthoek met gehele getallen. |
| `RectOffset` | Marges links, rechts, boven en onder. |
| `Bounds` | Begrenzingskader dat is uitgelijnd op de assen, met `center`, `extents`, `size`, `Contains`, `Encapsulate`, `Expand`, `Intersects` en `SqrDistance`. |
| `BoundsInt` | Begrenzingskader met gehele getallen, uitgelijnd op de assen. |
| `BoneWeight` | Tuple met bonegewichten voor een skinned mesh. |
| `BoundingSphere` | Middelpunt en straal. |
| `RaycastHit`, `RaycastHit2D` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `textureCoord`. |
| `ContactPoint` | Contactpunt van een botsing (`point`, `normal`, `separation`, `thisCollider`, `otherCollider`). |
| `ConstraintSource` | `sourceTransform`, `weight`. |
| `JointDrive`, `JointLimits`, `JointMotor`, `JointSpring`, `SoftJointLimit`, `SoftJointLimitSpring` | Structs met parameters voor fysicagewrichten. |
| `ArticulationDrive` | Parameters voor de aandrijving van een gewrichtsketen. |
| `SphericalHarmonicsL2` | Coëfficiënten voor een probe voor omgevingslicht. |
| `WheelHit` | Meetgegevens over het grondcontact van een wielcollider. |
| `LayerMask` | Hulpfuncties voor laagmaskers. |

### Statische hulpfuncties

Je gebruikt deze via de singleton van de module, bijvoorbeeld `UnityEngine.Mathf.Sin(x)`.

| Type met wrapper | Leden |
| --- | --- |
| `Mathf` | Alle statische leden van Unity's `Mathf`, waaronder `Sin`, `Cos`, `Lerp`, `Clamp`, `PerlinNoise` en `Approximately`. |
| `Time` | `time`, `deltaTime`, `fixedDeltaTime`, `timeScale`, `frameCount`. |
| `Random` | `value`, `Range`, `insideUnitSphere`, `onUnitSphere`, `rotation`. |
| `Physics` | `Raycast`, `SphereCast`, `BoxCast`, `OverlapSphere`, `CheckSphere` en `gravity`. Zie `_LUAINSTANCE_ScriptedPhysics`. |
| `Graphics` | Hulpfuncties voor blits en tekenopdrachten. |
| `ColorUtility` | `TryParseHtmlString`, `ToHtmlStringRGB`. |
| `AnimatorUtility` | Optimaliseert transforms van humanoïde avatars of draait die optimalisatie terug. |
| `AudioRenderer`, `AudioSettings` | Afspeelinstellingen. |
| `RenderSettings` | Skybox, omgevingslicht en mist. |
| `Compass` | Kompas voor mobiele apparaten. Het is beschikbaar, maar doet op desktop mogelijk niets. |

### GameObject-hiërarchie, componenten en transforms

| Type met wrapper | Leden (overzicht) |
| --- | --- |
| `UnityEngine.Object` | Basis van alle Unity-objecten, met `name`, `GetInstanceID`, `ToString`, `Destroy`, `DestroyImmediate` (met toegangscontrole) en vergelijking op gelijkheid. |
| `GameObject` | `name`, `tag`, `layer`, `activeSelf`, `activeInHierarchy`, `transform`, `SetActive`, `AddComponent(typeName)`, `GetComponent(typeName)`, `GetComponentInChildren`, `GetComponents`, `TryGetComponent`. Componenten zoek je op via de gedeelde [hulpfuncties voor componenten](./bindings#component-helpers). |
| `Transform` | `position`, `localPosition`, `rotation`, `localRotation`, `eulerAngles`, `localScale`, `parent`, `forward`, `up`, `right`, `Translate`, `Rotate`, `LookAt`, `Find`, itereren over onderliggende objecten, `DetachChildren`, `SetParent`, `SetSiblingIndex`, `InverseTransformPoint` en `TransformDirection`. Zie `_LUAINSTANCE_ScriptedTransform`. |
| `RectTransform` | Voegt `anchoredPosition`, `sizeDelta`, `pivot`, `anchorMin`, `anchorMax`, `offsetMin`, `offsetMax`, `GetWorldCorners` en `GetLocalCorners` toe. Zie `_LUAINSTANCE_ScriptedRectTransform`. |
| `Component`, `Behaviour`, `MonoBehaviour`, `ScriptableObject`, `StateMachineBehaviour`, `TrackedReference` | Leden van basisklassen, vooral `gameObject`, `transform`, `enabled` en vergelijking op gelijkheid. |

### Rendering en meshes

| Type met wrapper | Toelichting |
| --- | --- |
| `Renderer`, `MeshRenderer`, `SkinnedMeshRenderer`, `BillboardRenderer`, `CanvasRenderer` | `enabled`, `material`, `sharedMaterial`, `materials`, `bounds`, `sortingLayer`, `sortingOrder`, `receiveShadows`, `shadowCastingMode`. Als je `material` instelt, vervang je het materiaal. Dat mag alleen binnen scope `SELF`. Zie `_LUAINSTANCE_ScriptedMeshRenderer` en `_LUAINSTANCE_ScriptedSkinnedMeshRenderer`. |
| `Mesh` | `vertices`, `normals`, `tangents`, `uv`, `uv2` tot en met `uv8`, `colors`, `triangles`, `bounds`, `bindposes`, `boneWeights`, `blendShapeCount`, `GetBlendShapeName`, `SetVertices`, `SetTriangles`, `RecalculateNormals`, `RecalculateBounds`, `Clear`. Zie `_LUAINSTANCE_ScriptedMesh`. |
| `MeshFilter` | `mesh`, `sharedMesh`. |
| `Material` | `color`, `mainTexture`, `mainTextureOffset`, `mainTextureScale`, `shader`, `SetColor`, `SetFloat`, `SetInt`, `SetVector`, `SetMatrix`, `SetTexture`, `GetColor`, `GetFloat`, `GetVector`, `HasProperty`, `EnableKeyword`, `DisableKeyword`. |
| `Texture`, `Texture2D`, `Texture3D`, `RenderTexture`, `Cubemap`, `CubemapArray`, `GraphicsTexture` | Basistypen voor texturen met `width`, `height`, `format`, `filterMode` en `wrapMode`. `GraphicsTexture` (`UnityEngine.Rendering.GraphicsTexture`) is nieuw in de huidige build van het spel. `Texture2D` voegt `SetPixel`, `SetPixels`, `GetPixel`, `Apply`, `EncodeToPNG`, `EncodeToJPG` en `LoadImage` toe. |
| `Shader` | `Find(name)`, `isSupported`, `passCount`, `renderQueue`. |
| `Camera` | Zie `_LUAINSTANCE_ScriptedCamera` voor de volledige lijst met leden, waaronder `fieldOfView`, `nearClipPlane`, `farClipPlane`, `orthographic`, `orthographicSize`, `clearFlags`, `backgroundColor`, `cullingMask`, `targetTexture`, `Render`, `ScreenPointToRay`, `WorldToScreenPoint`, `ScreenToWorldPoint`, `ViewportToWorldPoint` en veel alleen-lezen eigenschappen van de renderpipeline. |
| `Canvas` | `renderMode`, `worldCamera`, `sortingOrder`, `pixelPerfect`, `planeDistance`. |
| `CanvasGroup` | `alpha`, `interactable`, `blocksRaycasts`. |
| `LookAtConstraint`, `AimConstraint`, `ParentConstraint`, `PositionConstraint`, `RotationConstraint`, `ScaleConstraint` | `weight`, `constraintActive`, `AddSource`, `RemoveSource`, `SetSource`. |
| `Gradient` | `colorKeys`, `alphaKeys`, `Evaluate`, `mode`. |
| `ScriptableCullingParameters` | Struct met parameters voor de cullingpipeline. |

### Animatie

| Type met wrapper | Toelichting |
| --- | --- |
| `Animator` | `runtimeAnimatorController`, `avatar`, `rootPosition`, `rootRotation`, `applyRootMotion`, `speed`, `updateMode`, `cullingMode`, `GetFloat`/`SetFloat`, `GetBool`/`SetBool`, `GetInteger`/`SetInteger`, `SetTrigger`, `ResetTrigger`, `IsInTransition`, `Play`, `CrossFade`, `GetCurrentAnimatorStateInfo`, `GetLayerWeight`, `SetLayerWeight`, `GetIKPosition`, `SetIKPosition`, `SetIKRotation`, `GetBoneTransform`. |
| `Animation` | Oudere animatiecomponent (afspelen, crossfade, IsPlaying). |
| `AnimationClip` | `name`, `length`, `frameRate`, `wrapMode`, `events`. |
| `AnimationCurve` | `keys`, `Evaluate`, `AddKey`, `MoveKey`. |
| `AnimationEvent` | `functionName`, `time`, `floatParameter`, `intParameter`, `stringParameter`. |
| `AnimationState` | Animatietoestand van het oudere animatiesysteem. |
| `AnimatorOverrideController`, `RuntimeAnimatorController` | Assets voor Animator Controllers. De override-controller heeft een indexer `this[clipName]`. |
| `AnimatorControllerParameter` | `name`, `type`, `defaultFloat`, `defaultInt`, `defaultBool`. |
| `Avatar`, `AvatarMask` | Asset voor een humanoïde avatar en bijbehorend masker. |
| `Motion` | Basis voor motions in een Blend Tree. |

Ook de structs `AnimatorClipInfo`, `AnimatorStateInfo` en `AnimatorTransitionInfo` hebben wrappers. Dit zijn de waardetypen die je terugkrijgt als je de Animator bevraagt.

### Fysica

| Type met wrapper | Toelichting |
| --- | --- |
| `Rigidbody` | `mass`, `drag`, `angularDrag`, `useGravity`, `isKinematic`, `velocity`, `angularVelocity`, `position`, `rotation`, `AddForce`, `AddTorque`, `AddForceAtPosition`, `MovePosition`, `MoveRotation`, `Sleep`, `WakeUp`, `IsSleeping`. |
| `ArticulationBody` | Wrapper voor een gewrichtsketen in Physics-X, met instellingen voor aandrijving en gewrichten, `linearVelocity` en `AddForce`. |
| `Collider`, `BoxCollider`, `SphereCollider`, `CapsuleCollider`, `MeshCollider`, `WheelCollider`, `TerrainCollider`, `CharacterController` | `enabled`, `isTrigger`, `material`, `sharedMaterial`, `bounds` en velden voor de afmetingen per type (`size`, `radius`, `center`, `height`). |
| `CharacterJoint`, `ConfigurableJoint`, `FixedJoint`, `HingeJoint`, `SpringJoint`, `Joint` | Standaardleden voor fysicagewrichten, met `connectedBody`, `anchor`, `breakForce`, `xMotion`, `yMotion`, `zMotion` en aandrijving per as. |
| `Collision`, `Collision2D` | Gegevens over een botsing, met `relativeVelocity`, `contacts`, `impulse`, `gameObject`, `transform` en `rigidbody`. |
| `Cloth` | Component voor doeksimulatie. |
| `ConstantForce`, `ConstantForce2D` | Oefent een constante kracht uit. |
| `PhysicsMaterial2D` | Fysicamateriaal voor 2D. |
| `PhysicsUpdateBehaviour2D` | Basis voor 2D-effectors. |

### 2D-fysica

| Type met wrapper | Toelichting |
| --- | --- |
| `AnchoredJoint2D`, `Joint2D` | Basistypen voor 2D-gewrichten. |
| `AreaEffector2D`, `BuoyancyEffector2D`, `Effector2D` | Effectors voor 2D-krachtvelden. |
| `BoxCollider2D`, `CapsuleCollider2D`, `CircleCollider2D`, `CompositeCollider2D`, `Collider2D` | 2D-colliders met `size`, `radius`, `edgeRadius`, `usedByComposite` en functies om contactgegevens op te vragen. |

### Audio

| Type met wrapper | Toelichting |
| --- | --- |
| `AudioSource` | `clip`, `outputAudioMixerGroup`, `volume`, `pitch`, `mute`, `loop`, `priority`, `spatialBlend`, `dopplerLevel`, `rolloffMode`, `minDistance`, `maxDistance`, `Play`, `PlayOneShot`, `Stop`, `Pause`, `UnPause`, `isPlaying`, `time`, `timeSamples`. |
| `AudioListener` | `volume`, `pause`. |
| `AudioClip` | `length`, `samples`, `channels`, `frequency`, `loadState`, `GetData`, `SetData`. |
| `AudioReverbZone` | Voorinstelling voor de galm in een zone. |
| `AudioBehaviour` | Basisklasse. |

### Deeltjes

De wrapper voor `ParticleSystem` bevat de volgende geneste structs: `Burst`, `ColliderData`, `CollisionModule`, `ColorBySpeedModule`, `ColorOverLifetimeModule`, `CustomDataModule`, `EmissionModule`, `EmitParams`, `ExternalForcesModule`, `ForceOverLifetimeModule`, `InheritVelocityModule`, `LifetimeByEmitterSpeedModule`, `LightsModule`, `LimitVelocityOverLifetimeModule`, `SubEmittersModule`, `MinMaxGradient`, `NoiseModule`, `Particle`, `PlaybackState`, `RotationBySpeedModule`, `RotationOverLifetimeModule`, `ShapeModule`, `SizeBySpeedModule`, `SizeOverLifetimeModule`, `TextureSheetAnimationModule`, `TrailModule`, `Trails` en `VelocityOverLifetimeModule`. Elk type komt overeen met de gelijknamige Unity-module en geeft toegang tot de schakelaars en animatiecurves daarvan. De volledige lijst met leden staat in `_LUAINSTANCE_ScriptedParticleSystem`.

### Scènes, assets en overige typen

| Type met wrapper | Toelichting |
| --- | --- |
| `Scene` | Struct voor een scène, met `name`, `path`, `buildIndex`, `rootCount` en `GetRootGameObjects`. |
| `TextMesh` | 3D-tekst van het oudere tekstsysteem, met `text`, `font`, `fontSize`, `color` en `alignment`. |
| `BillboardAsset` | Billboard voor bomen of imposters. |

## `UnityEngine.AI`

```lua
UnityEngineAI = require("UnityEngine.AI")
```

| Type met wrapper | Overzicht |
| --- | --- |
| `NavMesh` | Statische hulpfuncties om de globale NavMesh te bevragen, met `SamplePosition`, `Raycast`, `CalculatePath`, `FindClosestEdge`, `allAreas` en `GetAreaNames`, plus hulpfuncties voor links (`IsLinkActive`, `SetLinkActive`, `IsLinkOccupied`, `IsLinkValid`, `GetLinkOwner` en `SetLinkOwner`). Beschikbaar via `UnityEngineAI.NavMesh.*`. Zie `_LUASTATIC_ScriptedNavMesh`. |
| `NavMeshAgent` | Agentcomponent met `destination`, `speed`, `angularSpeed`, `acceleration`, `stoppingDistance`, `SetDestination`, `ResetPath`, `Warp`, `isStopped`, `remainingDistance` en `pathStatus`. Zie `_LUAINSTANCE_ScriptedNavMeshAgent`. |
| `NavMeshData` | Asset met een gebakken NavMesh. |
| `NavMeshHit` | Struct met het resultaat van `SamplePosition` of `Raycast`, met `position`, `normal`, `distance`, `mask` en `hit`. |

## `UnityEngine.UI`

```lua
UI = require("UnityEngine.UI")
```

| Type met wrapper | Overzicht |
| --- | --- |
| `UIBehaviour` | Basisklasse voor uGUI met `IsActive` en `IsDestroyed`. |
| `AnimationTriggers` | Verzameling triggernamen voor `Selectable` (`normalTrigger`, `highlightedTrigger`, `pressedTrigger`, `selectedTrigger`, `disabledTrigger`). |
| `BaseMeshEffect` | Basis voor UI-effecten die meshes wijzigen. |
| `BaseRaycaster` | Basis voor raycasters in de UI. |
| `Button` | Gebeurtenis `onClick`, `interactable`, overgang en `OnSubmit`. Zie `_LUAINSTANCE_ScriptedButton`. |
| `CanvasScaler` | `uiScaleMode`, `referenceResolution`, `screenMatchMode`, `matchWidthOrHeight`, `dynamicPixelsPerUnit`. |
| `Dropdown` | `value`, `options`, `captionText`, `captionImage`, `itemText`, `itemImage`, `template`, `onValueChanged`. |
| `FontData` | Struct voor tekstopmaak, met `font`, `fontSize`, `fontStyle` en `alignment`. |
| `Graphic` | Basis voor renderbare UI-elementen, met `color`, `material`, `raycastTarget`, `canvas`, `SetVerticesDirty` en `SetLayoutDirty`. |
| `GraphicRaycaster` | Raycaster voor een Canvas, met `ignoreReversedGraphics` en `blockingObjects`. |
| `GridLayoutGroup` | `cellSize`, `spacing`, `startCorner`, `startAxis`, `constraint`, `constraintCount`, `childAlignment`. |
| `HorizontalLayoutGroup`, `VerticalLayoutGroup`, `HorizontalOrVerticalLayoutGroup`, `LayoutGroup` | `spacing`, `childAlignment`, `childForceExpandWidth`/Height, `childControlWidth`/Height. |
| `Image` | `sprite`, `color`, `type`, `fillMethod`, `fillAmount`, `preserveAspect`, `raycastTarget`. |
| `InputField` | `text`, `placeholder`, `characterLimit`, `contentType`, `lineType`, `onValueChanged`, `onEndEdit`, `ActivateInputField`, `DeactivateInputField`, `Select`. |
| `LayoutElement` | `preferredWidth`, `preferredHeight`, `minWidth`, `minHeight`, `flexibleWidth`, `flexibleHeight`, `ignoreLayout`. |
| `Mask` | `showMaskGraphic`, `IsRaycastLocationValid`. |
| `MaskableGraphic` | Vlag `maskable` voor onderliggende grafische elementen. |
| `Outline`, `Shadow` | `effectColor`, `effectDistance`, `useGraphicAlpha`. |
| `Scrollbar` | `value`, `size`, `numberOfSteps`, `direction`, `onValueChanged`. |
| `Selectable` | Basis voor selecteerbare UI-elementen, met `interactable`, `targetGraphic`, `transition`, `colors`, `spriteState`, `animationTriggers`, `navigation` en `Select`. |
| `Slider` | `minValue`, `maxValue`, `value`, `wholeNumbers`, `direction`, `onValueChanged`. |
| `Text` | `text`, `font`, `fontSize`, `fontStyle`, `alignment`, `color`, `supportRichText`, `horizontalOverflow`, `verticalOverflow`, `resizeTextForBestFit`. |
| `Toggle` | `isOn`, `group`, `graphic`, `onValueChanged`. |
| `ToggleGroup` | `allowSwitchOff`, `NotifyToggleOn`, `AnyTogglesOn`, `ActiveToggles`, `SetAllTogglesOff`. |
