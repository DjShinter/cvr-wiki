---
title: "UnityEngine-bindings"
description: "Overzicht van de Unity-typen die in ChilloutVR via de Lua-modules UnityEngine, UnityEngine.AI en UnityEngine.UI beschikbaar zijn."
tags: [lua, api, bindings, unity]
source: "ABI.Scripting.CVRSTL.Common.Modules.UnityEngineLuaModule (Assembly-CSharp.dll)"
sourceHash: "16facd4ab164"
---

Voor de meeste bewerkingen in een scène gebruikt een Lua-script deze drie modules. De aanroep `require("UnityEngine")` maakt de basistypen van Unity beschikbaar, waaronder wiskundige structs, GameObjects en typen voor rendering, animatie, fysica, audio en deeltjes. De navigatietypen zijn beschikbaar via `require("UnityEngine.AI")` en de uGUI-componenten via `require("UnityEngine.UI")`. API-elementen behouden in de wrapper hun Unity-naam en een script kan een object doorgaans alleen wijzigen als het binnen de eigen content valt.

Het [bindingsoverzicht](./bindings) legt uit hoe wrappers werken en [Context en rechten](./context-and-permissions) beschrijft de toegangsregels. Omdat de huidige build van het spel Unity 6 gebruikt, bevatten de wrappers nieuwere Unity-API-elementen zoals `PhysicsMaterial` (de opvolger van `PhysicMaterial`), `transformHandle`, `GetEntityId` en `Time.timeAsRational`.

## `UnityEngine` [#unityengine]

```lua
UnityEngine = require("UnityEngine")
```

Omdat dit de grootste module is, beperken de tabelrijen zich tot een overzicht per wrapper. Waar een rij een wrapperklasse noemt, bepaalt die klasse precies welke API-elementen in deze build beschikbaar zijn.

### Wiskunde en meetkunde (structs) [#core-math--geometry-structs]

Deze typen zijn beschikbaar via `_LUASTRUCT_Scripted<Name>` en worden op waarde doorgegeven. De module kan zulke waarden aanmaken met constructors zoals `UnityEngine.NewVector3(x, y, z)` en `UnityEngine.NewQuaternion(...)`.

| Type met wrapper | API-elementen |
| --- | --- |
| `Vector2` | Coördinaten `x` en `y`, met rekenbewerkingen en functies voor het inwendig product, lineaire interpolatie en de vectorlengte. Zie `_LUASTRUCT_ScriptedVector2`. |
| `Vector2Int` | 2D-vector met gehele coördinaten. |
| `Vector3` | Coördinaten `x`, `y` en `z` en de volledige API voor vectorbewerkingen (`Cross`, `Dot`, `Lerp`, `Slerp`, `Project`, `Reflect`, `Distance`, `magnitude`, `normalized`). |
| `Vector3Int` | 3D-vector met gehele coördinaten. |
| `Vector4` | Coördinaten `x`, `y`, `z` en `w`, met functies voor lineaire interpolatie, projectie, het inwendig product en de afstand. |
| `Quaternion` | `x`, `y`, `z` en `w`, plus `Euler`, `AngleAxis`, `LookRotation`, `Slerp`, `Inverse` en `RotateTowards`. |
| `Matrix4x4` | Basisfuncties voor matrices van 4 bij 4. |
| `Color` | `r`, `g`, `b` en `a`, plus `Lerp`, `HSVToRGB` en `RGBToHSV`. |
| `Color32` | Kleur waarvan elk kanaal één byte beslaat. |
| `Rect` | `x`, `y`, `width`, `height`, `Contains`, `Overlaps`. |
| `RectInt` | Rechthoek met gehele coördinaten en afmetingen. |
| `RectOffset` | Marges aan de linker-, rechter-, boven- en onderkant. |
| `Bounds` | Begrenzingskader met zijden evenwijdig aan de assen en de API-elementen `center`, `extents`, `size`, `Contains`, `Encapsulate`, `Expand`, `Intersects` en `SqrDistance`. |
| `BoundsInt` | Begrenzingskader met gehele waarden en zijden evenwijdig aan de assen. |
| `BoneWeight` | Tuple met gewichten van bones voor een skinned mesh. |
| `BoundingSphere` | Bol beschreven door het middelpunt en de straal. |
| `RaycastHit`, `RaycastHit2D` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `textureCoord`. |
| `ContactPoint` | Gegevens over een contactpunt bij een botsing (`point`, `normal`, `separation`, `thisCollider`, `otherCollider`). |
| `ConstraintSource` | `sourceTransform`, `weight`. |
| `JointDrive`, `JointLimits`, `JointMotor`, `JointSpring`, `SoftJointLimit`, `SoftJointLimitSpring` | Structs met instellingen voor gewrichten in de fysicasimulatie. |
| `ArticulationDrive` | Instellingen voor de aandrijving in een gewrichtsketen. |
| `SphericalHarmonicsL2` | Coëfficiënten waarmee een probe het omgevingslicht beschrijft. |
| `WheelHit` | Gegevens van een meting van het grondcontact van een wielcollider. |
| `LayerMask` | Hulpfuncties voor het werken met laagmaskers. |

### Statische hulpfuncties [#static-helpers]

Deze hulpfuncties zijn beschikbaar via de singleton van de module, bijvoorbeeld als `UnityEngine.Mathf.Sin(x)`.

| Type met wrapper | API-elementen |
| --- | --- |
| `Mathf` | De volledige statische API van Unity voor `Mathf`, waaronder `Sin`, `Cos`, `Lerp`, `Clamp`, `PerlinNoise` en `Approximately`. |
| `Time` | `time`, `deltaTime`, `fixedDeltaTime`, `timeScale`, `frameCount`. |
| `Random` | `value`, `Range`, `insideUnitSphere`, `onUnitSphere`, `rotation`. |
| `Physics` | `Raycast`, `SphereCast`, `BoxCast`, `OverlapSphere`, `CheckSphere` en `gravity`. De volledige lijst staat in `_LUAINSTANCE_ScriptedPhysics`. |
| `Graphics` | Hulpfuncties om blits en tekenopdrachten uit te voeren. |
| `ColorUtility` | `TryParseHtmlString`, `ToHtmlStringRGB`. |
| `AnimatorUtility` | Optimaliseert Transforms van humanoïde avatars en kan die optimalisatie ongedaan maken. |
| `AudioRenderer`, `AudioSettings` | Instellingen voor het afspelen van audio. |
| `RenderSettings` | Instellingen voor de skybox, het omgevingslicht en de mist. |
| `Compass` | Kompas voor mobiele apparaten dat ook op desktop beschikbaar is, maar daar mogelijk niets doet. |

### GameObject-hiërarchie, componenten en Transforms [#gameobject-tree-components-transforms]

| Type met wrapper | API-elementen (selectie) |
| --- | --- |
| `UnityEngine.Object` | Basisklasse van alle Unity-objecten, met `name`, `GetInstanceID`, `ToString`, `Destroy`, `DestroyImmediate` (met toegangscontrole) en ondersteuning voor vergelijkingen op gelijkheid. |
| `GameObject` | `name`, `tag`, `layer`, `activeSelf`, `activeInHierarchy`, `transform`, `SetActive`, `AddComponent(typeName)`, `GetComponent(typeName)`, `GetComponentInChildren`, `GetComponents`, `TryGetComponent`. Voor het opzoeken van componenten gebruikt de wrapper de gedeelde [hulpfuncties voor componenten](./bindings#component-helpers). |
| `Transform` | `position`, `localPosition`, `rotation`, `localRotation`, `eulerAngles`, `localScale`, `parent`, `forward`, `up`, `right`, `Translate`, `Rotate`, `LookAt`, `Find`, ondersteuning voor het doorlopen van onderliggende objecten, `DetachChildren`, `SetParent`, `SetSiblingIndex`, `InverseTransformPoint` en `TransformDirection`. Zie `_LUAINSTANCE_ScriptedTransform`. |
| `RectTransform` | Aanvullende API-elementen zijn `anchoredPosition`, `sizeDelta`, `pivot`, `anchorMin`, `anchorMax`, `offsetMin`, `offsetMax`, `GetWorldCorners` en `GetLocalCorners`. Zie `_LUAINSTANCE_ScriptedRectTransform`. |
| `Component`, `Behaviour`, `MonoBehaviour`, `ScriptableObject`, `StateMachineBehaviour`, `TrackedReference` | API van de basisklassen, met vooral `gameObject`, `transform`, `enabled` en ondersteuning voor vergelijkingen op gelijkheid. |

### Rendering en meshes [#rendering--mesh]

| Type met wrapper | Toelichting |
| --- | --- |
| `Renderer`, `MeshRenderer`, `SkinnedMeshRenderer`, `BillboardRenderer`, `CanvasRenderer` | `enabled`, `material`, `sharedMaterial`, `materials`, `bounds`, `sortingLayer`, `sortingOrder`, `receiveShadows`, `shadowCastingMode`. Een script kan het materiaal vervangen door `material` in te stellen, maar alleen binnen de scope `SELF`. Zie `_LUAINSTANCE_ScriptedMeshRenderer` en `_LUAINSTANCE_ScriptedSkinnedMeshRenderer`. |
| `Mesh` | `vertices`, `normals`, `tangents`, `uv`, `uv2` tot en met `uv8`, `colors`, `triangles`, `bounds`, `bindposes`, `boneWeights`, `blendShapeCount`, `GetBlendShapeName`, `SetVertices`, `SetTriangles`, `RecalculateNormals`, `RecalculateBounds` en `Clear`. De volledige lijst staat in `_LUAINSTANCE_ScriptedMesh`. |
| `MeshFilter` | `mesh`, `sharedMesh`. |
| `Material` | `color`, `mainTexture`, `mainTextureOffset`, `mainTextureScale`, `shader`, `SetColor`, `SetFloat`, `SetInt`, `SetVector`, `SetMatrix`, `SetTexture`, `GetColor`, `GetFloat`, `GetVector`, `HasProperty`, `EnableKeyword`, `DisableKeyword`. |
| `Texture`, `Texture2D`, `Texture3D`, `RenderTexture`, `Cubemap`, `CubemapArray`, `GraphicsTexture` | Basistypen voor texturen, met eigenschappen als `width`, `height`, `format`, `filterMode` en `wrapMode`. De huidige build voegt `GraphicsTexture` (`UnityEngine.Rendering.GraphicsTexture`) toe. Bij `Texture2D` komen daar `SetPixel`, `SetPixels`, `GetPixel`, `Apply`, `EncodeToPNG`, `EncodeToJPG` en `LoadImage` bij. |
| `Shader` | `Find(name)`, `isSupported`, `passCount`, `renderQueue`. |
| `Camera` | De volledige API staat in `_LUAINSTANCE_ScriptedCamera`, met onder meer `fieldOfView`, `nearClipPlane`, `farClipPlane`, `orthographic`, `orthographicSize`, `clearFlags`, `backgroundColor`, `cullingMask`, `targetTexture`, `Render`, `ScreenPointToRay`, `WorldToScreenPoint`, `ScreenToWorldPoint`, `ViewportToWorldPoint` en tal van alleen-lezen eigenschappen van de renderpipeline. |
| `Canvas` | `renderMode`, `worldCamera`, `sortingOrder`, `pixelPerfect`, `planeDistance`. |
| `CanvasGroup` | `alpha`, `interactable`, `blocksRaycasts`. |
| `LookAtConstraint`, `AimConstraint`, `ParentConstraint`, `PositionConstraint`, `RotationConstraint`, `ScaleConstraint` | `weight`, `constraintActive`, `AddSource`, `RemoveSource`, `SetSource`. |
| `Gradient` | `colorKeys`, `alphaKeys`, `Evaluate`, `mode`. |
| `ScriptableCullingParameters` | Struct met de parameters waarmee de renderpipeline culling uitvoert. |

### Animatie [#animation]

| Type met wrapper | Toelichting |
| --- | --- |
| `Animator` | `runtimeAnimatorController`, `avatar`, `rootPosition`, `rootRotation`, `applyRootMotion`, `speed`, `updateMode`, `cullingMode`, `GetFloat`/`SetFloat`, `GetBool`/`SetBool`, `GetInteger`/`SetInteger`, `SetTrigger`, `ResetTrigger`, `IsInTransition`, `Play`, `CrossFade`, `GetCurrentAnimatorStateInfo`, `GetLayerWeight`, `SetLayerWeight`, `GetIKPosition`, `SetIKPosition`, `SetIKRotation`, `GetBoneTransform`. |
| `Animation` | Animatiecomponent van het oudere animatiesysteem, met functies voor afspelen, overvloeien en de afspeelstatus (IsPlaying). |
| `AnimationClip` | `name`, `length`, `frameRate`, `wrapMode`, `events`. |
| `AnimationCurve` | `keys`, `Evaluate`, `AddKey`, `MoveKey`. |
| `AnimationEvent` | `functionName`, `time`, `floatParameter`, `intParameter`, `stringParameter`. |
| `AnimationState` | Toestand van een animatie in het oudere animatiesysteem. |
| `AnimatorOverrideController`, `RuntimeAnimatorController` | Animator Controller-assets. De Animator Override Controller heeft de indexer `this[clipName]`. |
| `AnimatorControllerParameter` | `name`, `type`, `defaultFloat`, `defaultInt`, `defaultBool`. |
| `Avatar`, `AvatarMask` | Asset voor een humanoïde avatar en het bijbehorende masker. |
| `Motion` | Basistype voor de bewegingen in een blend tree. |

De Animator geeft bij het opvragen van gegevens waarden van de typen `AnimatorClipInfo`, `AnimatorStateInfo` en `AnimatorTransitionInfo` terug. Ook deze structs hebben een wrapper.

### Fysica [#physics]

| Type met wrapper | Toelichting |
| --- | --- |
| `Rigidbody` | `mass`, `drag`, `angularDrag`, `useGravity`, `isKinematic`, `velocity`, `angularVelocity`, `position`, `rotation`, `AddForce`, `AddTorque`, `AddForceAtPosition`, `MovePosition`, `MoveRotation`, `Sleep`, `WakeUp`, `IsSleeping`. |
| `ArticulationBody` | Wrapper voor een gewrichtsketen in Physics-X. Bevat instellingen voor de aandrijving en gewrichten, plus `linearVelocity` en `AddForce`. |
| `Collider`, `BoxCollider`, `SphereCollider`, `CapsuleCollider`, `MeshCollider`, `WheelCollider`, `TerrainCollider`, `CharacterController` | `enabled`, `isTrigger`, `material`, `sharedMaterial`, `bounds` en velden die per type de afmetingen beschrijven (`size`, `radius`, `center`, `height`). |
| `CharacterJoint`, `ConfigurableJoint`, `FixedJoint`, `HingeJoint`, `SpringJoint`, `Joint` | Standaard-API voor gewrichten in de fysicasimulatie, met `connectedBody`, `anchor`, `breakForce`, `xMotion`, `yMotion`, `zMotion` en instelbare aandrijving per as. |
| `Collision`, `Collision2D` | Botsingsgegevens, waaronder `relativeVelocity`, `contacts`, `impulse`, `gameObject`, `transform` en `rigidbody`. |
| `Cloth` | Component die het gedrag van doek simuleert. |
| `ConstantForce`, `ConstantForce2D` | Componenten die een constante kracht uitoefenen. |
| `PhysicsMaterial2D` | Materiaal voor de 2D-fysicasimulatie. |
| `PhysicsUpdateBehaviour2D` | Basistype voor 2D-effectors. |

### 2D-fysica [#physics-2d]

| Type met wrapper | Toelichting |
| --- | --- |
| `AnchoredJoint2D`, `Joint2D` | Basistypen voor gewrichten in de 2D-fysicasimulatie. |
| `AreaEffector2D`, `BuoyancyEffector2D`, `Effector2D` | Effectors die 2D-krachtvelden aansturen. |
| `BoxCollider2D`, `CapsuleCollider2D`, `CircleCollider2D`, `CompositeCollider2D`, `Collider2D` | 2D-colliders met `size`, `radius`, `edgeRadius`, `usedByComposite` en functies voor het opvragen van contactgegevens. |

### Audio [#audio]

| Type met wrapper | Toelichting |
| --- | --- |
| `AudioSource` | `clip`, `outputAudioMixerGroup`, `volume`, `pitch`, `mute`, `loop`, `priority`, `spatialBlend`, `dopplerLevel`, `rolloffMode`, `minDistance`, `maxDistance`, `Play`, `PlayOneShot`, `Stop`, `Pause`, `UnPause`, `isPlaying`, `time`, `timeSamples`. |
| `AudioListener` | `volume`, `pause`. |
| `AudioClip` | `length`, `samples`, `channels`, `frequency`, `loadState`, `GetData`, `SetData`. |
| `AudioReverbZone` | Galmvoorinstelling voor een zone. |
| `AudioBehaviour` | Basisklasse voor audiocomponenten. |

### Deeltjes [#particles]

In de wrapper voor `ParticleSystem` zijn de volgende structs genest: `Burst`, `ColliderData`, `CollisionModule`, `ColorBySpeedModule`, `ColorOverLifetimeModule`, `CustomDataModule`, `EmissionModule`, `EmitParams`, `ExternalForcesModule`, `ForceOverLifetimeModule`, `InheritVelocityModule`, `LifetimeByEmitterSpeedModule`, `LightsModule`, `LimitVelocityOverLifetimeModule`, `SubEmittersModule`, `MinMaxGradient`, `NoiseModule`, `Particle`, `PlaybackState`, `RotationBySpeedModule`, `RotationOverLifetimeModule`, `ShapeModule`, `SizeBySpeedModule`, `SizeOverLifetimeModule`, `TextureSheetAnimationModule`, `TrailModule`, `Trails` en `VelocityOverLifetimeModule`. Per type zijn de schakelaars en animatiecurves van de gelijknamige Unity-module beschikbaar. De volledige API staat in `_LUAINSTANCE_ScriptedParticleSystem`.

### Scènes, assets en overige typen [#misc--scene--assets]

| Type met wrapper | Toelichting |
| --- | --- |
| `Scene` | Struct met scènegegevens, waaronder `name`, `path`, `buildIndex`, `rootCount` en `GetRootGameObjects`. |
| `TextMesh` | 3D-tekst uit het oudere tekstsysteem, met `text`, `font`, `fontSize`, `color` en `alignment`. |
| `BillboardAsset` | Billboard voor een boom of imposter. |

## `UnityEngine.AI` [#unityengineai]

```lua
UnityEngineAI = require("UnityEngine.AI")
```

| Type met wrapper | Overzicht |
| --- | --- |
| `NavMesh` | Statische API om de globale NavMesh te raadplegen, met `SamplePosition`, `Raycast`, `CalculatePath`, `FindClosestEdge`, `allAreas` en `GetAreaNames`, plus hulpfuncties voor NavMesh-links (`IsLinkActive`, `SetLinkActive`, `IsLinkOccupied`, `IsLinkValid`, `GetLinkOwner` en `SetLinkOwner`). Deze API is beschikbaar via `UnityEngineAI.NavMesh.*`. Zie `_LUASTATIC_ScriptedNavMesh`. |
| `NavMeshAgent` | Component voor een navigatieagent, met `destination`, `speed`, `angularSpeed`, `acceleration`, `stoppingDistance`, `SetDestination`, `ResetPath`, `Warp`, `isStopped`, `remainingDistance` en `pathStatus`. Zie `_LUAINSTANCE_ScriptedNavMeshAgent`. |
| `NavMeshData` | Asset waarin een gebakken NavMesh is opgeslagen. |
| `NavMeshHit` | Struct waarin `SamplePosition` of `Raycast` het resultaat teruggeeft, met `position`, `normal`, `distance`, `mask` en `hit`. |

## `UnityEngine.UI` [#unityengineui]

```lua
UI = require("UnityEngine.UI")
```

| Type met wrapper | Overzicht |
| --- | --- |
| `UIBehaviour` | Basisklasse van uGUI, met `IsActive` en `IsDestroyed`. |
| `AnimationTriggers` | Bundelt de triggernamen voor `Selectable` (`normalTrigger`, `highlightedTrigger`, `pressedTrigger`, `selectedTrigger`, `disabledTrigger`). |
| `BaseMeshEffect` | Basisklasse voor UI-effecten die een mesh aanpassen. |
| `BaseRaycaster` | Basisklasse voor UI-raycasters. |
| `Button` | De gebeurtenis `onClick`, de instelling `interactable`, de overgang en `OnSubmit`. Zie `_LUAINSTANCE_ScriptedButton`. |
| `CanvasScaler` | `uiScaleMode`, `referenceResolution`, `screenMatchMode`, `matchWidthOrHeight`, `dynamicPixelsPerUnit`. |
| `Dropdown` | `value`, `options`, `captionText`, `captionImage`, `itemText`, `itemImage`, `template`, `onValueChanged`. |
| `FontData` | Struct die de tekstopmaak beschrijft via `font`, `fontSize`, `fontStyle` en `alignment`. |
| `Graphic` | Basisklasse voor UI-elementen die Unity kan renderen, met `color`, `material`, `raycastTarget`, `canvas`, `SetVerticesDirty` en `SetLayoutDirty`. |
| `GraphicRaycaster` | Voert raycasts uit op een Canvas, met `ignoreReversedGraphics` en `blockingObjects`. |
| `GridLayoutGroup` | `cellSize`, `spacing`, `startCorner`, `startAxis`, `constraint`, `constraintCount`, `childAlignment`. |
| `HorizontalLayoutGroup`, `VerticalLayoutGroup`, `HorizontalOrVerticalLayoutGroup`, `LayoutGroup` | `spacing`, `childAlignment`, `childForceExpandWidth`/Height, `childControlWidth`/Height. |
| `Image` | `sprite`, `color`, `type`, `fillMethod`, `fillAmount`, `preserveAspect`, `raycastTarget`. |
| `InputField` | `text`, `placeholder`, `characterLimit`, `contentType`, `lineType`, `onValueChanged`, `onEndEdit`, `ActivateInputField`, `DeactivateInputField`, `Select`. |
| `LayoutElement` | `preferredWidth`, `preferredHeight`, `minWidth`, `minHeight`, `flexibleWidth`, `flexibleHeight`, `ignoreLayout`. |
| `Mask` | `showMaskGraphic`, `IsRaycastLocationValid`. |
| `MaskableGraphic` | De vlag `maskable` voor grafische elementen die onder een ander object hangen. |
| `Outline`, `Shadow` | `effectColor`, `effectDistance`, `useGraphicAlpha`. |
| `Scrollbar` | `value`, `size`, `numberOfSteps`, `direction`, `onValueChanged`. |
| `Selectable` | Basisklasse voor UI-elementen die kunnen worden geselecteerd, met `interactable`, `targetGraphic`, `transition`, `colors`, `spriteState`, `animationTriggers`, `navigation` en `Select`. |
| `Slider` | `minValue`, `maxValue`, `value`, `wholeNumbers`, `direction`, `onValueChanged`. |
| `Text` | `text`, `font`, `fontSize`, `fontStyle`, `alignment`, `color`, `supportRichText`, `horizontalOverflow`, `verticalOverflow`, `resizeTextForBestFit`. |
| `Toggle` | `isOn`, `group`, `graphic`, `onValueChanged`. |
| `ToggleGroup` | `allowSwitchOff`, `NotifyToggleOn`, `AnyTogglesOn`, `ActiveToggles`, `SetAllTogglesOff`. |
