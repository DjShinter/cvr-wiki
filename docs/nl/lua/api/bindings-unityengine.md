---
title: "UnityEngine-bindings"
description: "Unity-typen die in ChilloutVR voor Lua beschikbaar zijn via de modules UnityEngine, UnityEngine.AI en UnityEngine.UI."
tags: [lua, api, bindings, unity]
source: "ABI.Scripting.CVRSTL.Common.Modules.UnityEngineLuaModule (Assembly-CSharp.dll)"
sourceHash: "b7b9d572684d"
---

Voor de meeste bewerkingen in een scène gebruikt een script deze drie modules. Via `require("UnityEngine")` zijn de basistypen van Unity beschikbaar (wiskundige structs, GameObjects, rendering, animatie, fysica, audio en deeltjes). De navigatietypen zijn beschikbaar via `require("UnityEngine.AI")` en de uGUI-componenten via `require("UnityEngine.UI")`. API-elementen behouden hun Unity-naam, zodat de documentatie van Unity zelf de werking ervan beschrijft. Een script kan API-elementen van elk bereikbaar object uitlezen. Setters en de meeste methoden die iets wijzigen, werken alleen op objecten binnen de eigen content ([Context en rechten](./context-and-permissions#reading-and-changing-objects) vermeldt de uitzonderingen).

Per Unity-type is slechts een deel van de API beschikbaar. De tabellen vermelden de API-elementen die de meeste scripts nodig hebben. Niet alle overloads staan erin. Gebruik van een niet-beschikbaar API-element leidt tot een fout. Het spel draait op Unity 6, waardoor in Lua ook Unity 6-namen beschikbaar zijn zoals `Rigidbody.linearVelocity`, `linearDamping` en `angularDamping` (de oude namen `velocity`, `drag` en `angularDrag` werken nog als aliassen), plus nieuwere API-elementen zoals `GetEntityId` en `Time.timeAsRational`. Het [bindingsoverzicht](./bindings) legt uit hoe waarden, operators en constructors werken. De toegangsregels staan onder [Context en rechten](./context-and-permissions).

## `UnityEngine` [#unityengine]

```lua
UnityEngine = require("UnityEngine")
```

Dit is de grootste module. Elke tabelrij geeft daarom een overzicht van het type. Vier typen werken alleen in wereldscripts, namelijk `Mesh`, `MeshFilter`, `CharacterController` en `RenderSettings`. Elk gebruik ervan in een avatar- of propscript leidt tot een fout.

### Wiskundige en geometrische basistypen (structs) [#core-math--geometry-structs]

Dit zijn waardetypen. Bij uitlezen krijgt het script een kopie. Maak een waarde aan door het type aan te roepen, zoals `UnityEngine.Vector3(x, y, z)`, of via de bijbehorende functie, zoals `UnityEngine.NewVector3(x, y, z)` en `UnityEngine.NewQuaternion(x, y, z, w)`.

| Type | API-elementen |
| --- | --- |
| `Vector2` | `x`, `y`, plus rekenkundige bewerkingen, inwendig product, lineaire interpolatie en lengte. |
| `Vector2Int` | 2D-vector met gehele getallen. |
| `Vector3` | `x`, `y`, `z`, plus uitgebreide wiskundige bewerkingen (`Cross`, `Dot`, `Lerp`, `Slerp`, `Project`, `Reflect`, `Distance`, `magnitude`, `normalized`). |
| `Vector3Int` | 3D-vector met gehele getallen. |
| `Vector4` | `x`, `y`, `z`, `w`, plus lineaire interpolatie, projectie, inwendig product en afstand. |
| `Quaternion` | `x`, `y`, `z`, `w`, `Euler`, `AngleAxis`, `LookRotation`, `Slerp`, `Inverse`, `RotateTowards`. |
| `Matrix4x4` | Basisbewerkingen voor 4x4-matrices. |
| `Color` | `r`, `g`, `b`, `a`, `Lerp`, `HSVToRGB`, `RGBToHSV`. |
| `Color32` | Kleur met één byte per kanaal. |
| `Rect` | `x`, `y`, `width`, `height`, `Contains`, `Overlaps`. |
| `RectInt` | Rechthoek met gehele getallen. |
| `RectOffset` | Marges links, rechts, boven en onder. |
| `Bounds` | Begrenzingskader langs de assen met `center`, `extents`, `size`, `Contains`, `Encapsulate`, `Expand`, `Intersects`, `SqrDistance`. |
| `BoundsInt` | Begrenzingskader langs de assen, met gehele getallen. |
| `BoneWeight` | Tuple met skingewichten voor de bones van een skinned mesh. |
| `BoundingSphere` | Middelpunt en straal. |
| `RaycastHit`, `RaycastHit2D` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `textureCoord`. |
| `ContactPoint` | Contactpunt bij een botsing (`point`, `normal`, `separation`, `thisCollider`, `otherCollider`). |
| `ConstraintSource` | `sourceTransform`, `weight`. |
| `JointDrive`, `JointLimits`, `JointMotor`, `JointSpring`, `SoftJointLimit`, `SoftJointLimitSpring` | Structs met parameters voor fysicagewrichten. |
| `ArticulationDrive` | Aandrijfparameters voor een Articulation Body. |
| `SphericalHarmonicsL2` | Coëfficiënten voor omgevingslichtprobes. |
| `WheelHit` | Meting van het contact tussen een Wheel Collider en de grond. |
| `LayerMask` | Hulpfuncties voor laagmaskers. |

### Statische hulpfuncties [#static-helpers]

Deze zijn rechtstreeks beschikbaar via de module, bijvoorbeeld `UnityEngine.Mathf.Sin(x)`.

| Type | API-elementen |
| --- | --- |
| `Mathf` | Alle statische API-elementen van `Mathf` van Unity, waaronder `Sin`, `Cos`, `Lerp`, `Clamp`, `PerlinNoise`, `Approximately`, enz. |
| `Time` | `time`, `deltaTime`, `fixedDeltaTime`, `timeScale`, `frameCount`. |
| `Random` | `value`, `Range`, `insideUnitSphere`, `onUnitSphere`, `rotation`. |
| `Physics` | `Raycast`, `SphereCast`, `BoxCast`, `Linecast`, `OverlapSphere`, `CheckSphere`, `gravity`, `AllLayers`. `IgnoreLayerCollision` werkt alleen in wereldscripts. Bij een positie en richting verwacht `Raycast` de argumenten `(origin, direction, maxDistance, layerMask, queryTriggerInteraction)` en geeft twee waarden terug, een vlag die aangeeft of er een treffer is en de `RaycastHit`. |
| `Graphics` | Hulpfuncties voor blits en tekenopdrachten. |
| `ColorUtility` | `TryParseHtmlString`, `ToHtmlStringRGB`. |
| `AnimatorUtility` | Optimalisatie van humanoïde Transforms toepassen of ongedaan maken. |
| `AudioRenderer`, `AudioSettings` | Afspeelinstellingen. |
| `RenderSettings` | Alleen in wereldscripts. `skybox`, omgevingslicht (`ambientLight`, `ambientMode` en verwante API-elementen), mist (`fog`, `fogColor`, `fogDensity` en verwante API-elementen). |
| `Compass` | Kompas voor mobiele apparaten. De API is beschikbaar, maar heeft op desktop mogelijk geen effect. |

### GameObject-hiërarchie, componenten en Transforms [#gameobject-tree-components-transforms]

| Type | API-elementen (overzicht) |
| --- | --- |
| `UnityEngine.Object` | Basistype van alle Unity-objecten met `name`, `GetInstanceID`, `GetEntityId`, `ToString`, gelijkheidsvergelijking. Omdat `Destroy` ontbreekt, kunnen objecten worden verborgen met `SetActive(false)`. |
| `GameObject` | `name`, `tag`, `layer`, `activeSelf`, `activeInHierarchy`, `transform`, `SetActive`, `GetComponent(typeName)`, `GetComponentInChildren`, `GetComponents`, `TryGetComponent`. `AddComponent` ontbreekt. Voor het opzoeken van componenten is een typenaam nodig, zie [hulpfuncties voor componenten](./bindings#component-helpers). `UnityEngine.GameObject(name)` maakt een object aan. `Instantiate` en `CreatePrimitive` werken alleen in wereldscripts. |
| `Transform` | `position`, `localPosition`, `rotation`, `localRotation`, `eulerAngles`, `localEulerAngles`, `localScale`, `lossyScale`, `parent`, `root`, `forward`, `up`, `right`, `Translate`, `Rotate`, `LookAt`, `Find`, `childCount`, `GetChild`, `SetParent`, `IsChildOf`, `GetSiblingIndex`, `SetSiblingIndex`, `TransformPoint`, `InverseTransformPoint`, `TransformDirection`, `InverseTransformDirection`. |
| `RectTransform` | Heeft daarnaast `anchoredPosition`, `anchoredPosition3D`, `sizeDelta`, `pivot`, `anchorMin`, `anchorMax`, `offsetMin`, `offsetMax`. |
| `Component`, `Behaviour`, `MonoBehaviour`, `ScriptableObject`, `StateMachineBehaviour`, `TrackedReference` | API van de basisklassen, vooral `gameObject`, `transform`, `enabled` en gelijkheidsvergelijking. |

### Rendering en meshes [#rendering--mesh]

| Type | Toelichting |
| --- | --- |
| `Renderer`, `MeshRenderer`, `SkinnedMeshRenderer`, `BillboardRenderer`, `CanvasRenderer` | `enabled`, `material`, `sharedMaterial`, `materials`, `sharedMaterials`, `bounds`, `sortingLayerName`, `sortingLayerID`, `sortingOrder`, `receiveShadows`, `shadowCastingMode`. `SkinnedMeshRenderer` heeft daarnaast `GetBlendShapeWeight`, `SetBlendShapeWeight`, `rootBone` en `bones`. Een materiaal wijzigen kan alleen op renderers binnen de eigen content. |
| `Mesh` | Alleen in wereldscripts. `vertices`, `normals`, `tangents`, `uv` tot en met `uv8`, `colors`, `triangles`, `bounds`, `bindposes`, `boneWeights`, `blendShapeCount`, `GetBlendShapeName`, `SetVertices`, `SetTriangles`, `RecalculateNormals`, `RecalculateBounds`, `Clear`. Maak een mesh aan met `UnityEngine.Mesh()`. Het [voorbeeld voor meshgeneratie tijdens het uitvoeren](../examples/runtime-mesh-gen) bouwt een kubus. |
| `MeshFilter` | Alleen in wereldscripts. `mesh`. |
| `Material` | `color`, `mainTexture`, `mainTextureOffset`, `mainTextureScale`, `shader`, `renderQueue`, `SetColor`, `SetFloat`, `SetInteger`, `SetVector`, `SetMatrix`, `SetTexture`, `GetColor`, `GetFloat`, `GetInteger`, `GetVector`, `HasProperty`, `EnableKeyword`, `DisableKeyword`. Lua kan geen materialen aanmaken. |
| `Texture`, `Texture2D`, `Texture3D`, `RenderTexture`, `Cubemap`, `CubemapArray`, `GraphicsTexture` | `width`, `height`, `format`, `filterMode`, `wrapMode`. `Texture2D` heeft daarnaast `SetPixel`, `SetPixels`, `GetPixel`, `GetPixels`, `ReadPixels` en `Apply`. Alleen `Cubemap` en `CubemapArray` kunnen vanuit Lua worden aangemaakt. |
| `Shader` | `Find(name)`, `isSupported`, `passCount`, `renderQueue`. |
| `Camera` | `fieldOfView`, `nearClipPlane`, `farClipPlane`, `orthographic`, `orthographicSize`, `clearFlags`, `backgroundColor`, `cullingMask`, `targetTexture`, `Render`, `ScreenPointToRay`, `WorldToScreenPoint`, `ScreenToWorldPoint`, `ViewportToWorldPoint` en veel alleen-lezen rendereigenschappen. `GetSkyboxMaterial` werkt alleen in wereldscripts. |
| `Canvas` | `renderMode`, `worldCamera`, `sortingOrder`, `pixelPerfect`, `planeDistance`. |
| `CanvasGroup` | `alpha`, `interactable`, `blocksRaycasts`. |
| `LookAtConstraint`, `AimConstraint`, `ParentConstraint`, `PositionConstraint`, `RotationConstraint`, `ScaleConstraint` | `weight`, `constraintActive`, `AddSource`, `RemoveSource`. |
| `Gradient` | `colorKeys`, `alphaKeys`, `Evaluate`, `mode`. |
| `ScriptableCullingParameters` | Struct met parameters voor de cullingpipeline. |

### Animatie [#animation]

| Type | Toelichting |
| --- | --- |
| `Animator` | `runtimeAnimatorController`, `avatar`, `rootPosition`, `rootRotation`, `applyRootMotion`, `speed`, `updateMode`, `cullingMode`, `GetFloat`/`SetFloat`, `GetBool`/`SetBool`, `GetInteger`/`SetInteger`, `SetTrigger`, `ResetTrigger`, `IsInTransition`, `Play`, `CrossFade`, `GetCurrentAnimatorStateInfo`, `GetLayerWeight`, `SetLayerWeight`, `GetIKPosition`, `SetIKPosition`, `SetIKRotation`, `GetBoneTransform`. |
| `Animation` | Legacycomponent voor animatie (play, crossfade, IsPlaying). |
| `AnimationClip` | `name`, `length`, `frameRate`, `wrapMode`, `events`. |
| `AnimationCurve` | `keys`, `Evaluate`, `AddKey`, `MoveKey`. |
| `AnimationEvent` | `functionName`, `time`, `floatParameter`, `intParameter`, `stringParameter`. |
| `AnimationState` | Animatietoestand uit het legacyanimatiesysteem. |
| `AnimatorOverrideController`, `RuntimeAnimatorController` | Assets voor Animator Controllers. De overridecontroller heeft een indexer `this[clipName]`. |
| `AnimatorControllerParameter` | `name`, `type`, `defaultFloat`, `defaultInt`, `defaultBool`. |
| `Avatar`, `AvatarMask` | Humanoid-avatarasset en bijbehorend masker. |
| `Motion` | Basistype voor beweging in een blend tree. |

Ook voor de structs `AnimatorClipInfo`, `AnimatorStateInfo` en `AnimatorTransitionInfo` zijn wrappers beschikbaar. Dit zijn de waardetypen die Animator-query's teruggeven.

### Fysica [#physics]

| Type | Toelichting |
| --- | --- |
| `Rigidbody` | `mass`, `linearDamping`, `angularDamping`, `useGravity`, `isKinematic`, `linearVelocity`, `angularVelocity`, `position`, `rotation`, `AddForce`, `AddTorque`, `AddForceAtPosition`, `MovePosition`, `MoveRotation`, `Sleep`, `WakeUp`, `IsSleeping`. |
| `ArticulationBody` | Articulation Body met aandrijf- en gewrichtsinstellingen, `linearVelocity`, `AddForce`. |
| `Collider`, `BoxCollider`, `SphereCollider`, `CapsuleCollider`, `MeshCollider`, `WheelCollider`, `TerrainCollider`, `CharacterController` | `enabled`, `isTrigger`, `material`, `sharedMaterial`, `bounds`, typespecifieke velden voor afmetingen (`size`, `radius`, `center`, `height`). `CharacterController` werkt alleen in wereldscripts. |
| `CharacterJoint`, `ConfigurableJoint`, `FixedJoint`, `HingeJoint`, `SpringJoint`, `Joint` | Standaard-API voor fysicagewrichten met `connectedBody`, `anchor`, `breakForce`, `xMotion`, `yMotion`, `zMotion`, aandrijving per as. |
| `Collision`, `Collision2D` | Payload van een botsing met `relativeVelocity`, `contacts`, `impulse`, `gameObject`, `transform`, `rigidbody`. |
| `Cloth` | Component voor doekfysica. |
| `ConstantForce`, `ConstantForce2D` | Oefent een constante kracht uit. |
| `PhysicsMaterial2D` | Materiaal voor 2D-fysica. |
| `PhysicsUpdateBehaviour2D` | Basistype voor 2D-effectors. |

### 2D-fysica [#physics-2d]

| Type | Toelichting |
| --- | --- |
| `AnchoredJoint2D`, `Joint2D` | Basistypen voor gewrichten in 2D-fysica. |
| `AreaEffector2D`, `BuoyancyEffector2D`, `Effector2D` | Effectors voor 2D-krachtvelden. |
| `BoxCollider2D`, `CapsuleCollider2D`, `CircleCollider2D`, `CompositeCollider2D`, `Collider2D` | 2D-colliders met `size`, `radius`, `edgeRadius`, functies voor het opvragen van contactgegevens. |

### Audio [#audio]

| Type | Toelichting |
| --- | --- |
| `AudioSource` | `clip`, `outputAudioMixerGroup`, `volume`, `pitch`, `mute`, `loop`, `priority`, `spatialBlend`, `dopplerLevel`, `rolloffMode`, `minDistance`, `maxDistance`, `Play`, `PlayOneShot`, `Stop`, `Pause`, `UnPause`, `isPlaying`, `time`, `timeSamples`. |
| `AudioListener` | De component zelf (`enabled`, `velocityUpdateMode`). Het globale volume van de listener is niet beschikbaar. |
| `AudioClip` | `length`, `samples`, `channels`, `frequency`, `loadState`, `GetData`. |
| `AudioReverbZone` | Galmvoorinstelling voor een zone. |
| `AudioBehaviour` | Basisklasse. |

### Deeltjes [#particles]

Bij `ParticleSystem` horen de volgende moduletypen: `Burst`, `ColliderData`, `CollisionModule`, `ColorBySpeedModule`, `ColorOverLifetimeModule`, `CustomDataModule`, `EmissionModule`, `EmitParams`, `ExternalForcesModule`, `ForceOverLifetimeModule`, `InheritVelocityModule`, `LifetimeByEmitterSpeedModule`, `LightsModule`, `LimitVelocityOverLifetimeModule`, `SubEmittersModule`, `MinMaxGradient`, `NoiseModule`, `Particle`, `PlaybackState`, `RotationBySpeedModule`, `RotationOverLifetimeModule`, `ShapeModule`, `SizeBySpeedModule`, `SizeOverLifetimeModule`, `TextureSheetAnimationModule`, `TrailModule`, `Trails`, `VelocityOverLifetimeModule`. Elk type komt overeen met de gelijknamige Unity-module en geeft toegang tot de bijbehorende schakelaars en animatiecurves.

### Scènes, assets en overige typen [#misc--scene--assets]

| Type | Toelichting |
| --- | --- |
| `Scene` | `name`, `path`, `buildIndex`, `rootCount`, `isLoaded`, `IsValid`. |
| `TextMesh` | 3D-tekst uit het legacytekstsysteem met `text`, `font`, `fontSize`, `color`, `alignment`. |
| `BillboardAsset` | Billboard voor een boom of imposter. |

## `UnityEngine.AI` [#unityengineai]

```lua
UnityEngineAI = require("UnityEngine.AI")
```

| Type | Overzicht |
| --- | --- |
| `NavMesh` | NavMesh-query's met `SamplePosition`, `Raycast`, `CalculatePath`, `FindClosestEdge`, `AllAreas`, `GetAreaNames` en hulpfuncties voor NavMesh-links (`IsLinkActive`, `SetLinkActive`, `IsLinkOccupied`, `IsLinkValid`, `GetLinkOwner`, `SetLinkOwner`). Beschikbaar via `UnityEngineAI.NavMesh.*`. |
| `NavMeshAgent` | Component voor een navigatieagent met `destination`, `speed`, `angularSpeed`, `acceleration`, `stoppingDistance`, `SetDestination`, `ResetPath`, `Warp`, `isStopped`, `remainingDistance`, `pathStatus`. |
| `NavMeshData` | Asset met een gebakken NavMesh. |
| `NavMeshHit` | Struct met het resultaat van `SamplePosition` of `Raycast`, met `position`, `normal`, `distance`, `mask`, `hit`. |

## `UnityEngine.UI` [#unityengineui]

```lua
UI = require("UnityEngine.UI")
```

| Type | Overzicht |
| --- | --- |
| `UIBehaviour` | Basisklasse van uGUI met `IsActive` en `IsDestroyed`. |
| `AnimationTriggers` | Bundel met triggernamen voor `Selectable` (`normalTrigger`, `highlightedTrigger`, `pressedTrigger`, `selectedTrigger`, `disabledTrigger`). |
| `BaseMeshEffect` | Basistype voor UI-effecten die een mesh aanpassen. |
| `BaseRaycaster` | Basistype voor UI-raycasters. |
| `Button` | `interactable`, overgang, `OnSubmit`. |
| `CanvasScaler` | `uiScaleMode`, `referenceResolution`, `screenMatchMode`, `matchWidthOrHeight`, `dynamicPixelsPerUnit`. |
| `Dropdown` | `value`, `options`, `captionText`, `captionImage`, `itemText`, `itemImage`, `template`. |
| `FontData` | Struct voor tekstopmaak met `font`, `fontSize`, `fontStyle`, `alignment`. |
| `Graphic` | Basistype voor renderbare UI-elementen met `color`, `raycastTarget`, `canvas`, `mainTexture`, `CrossFadeColor`, `CrossFadeAlpha`. |
| `GraphicRaycaster` | Raycaster voor een Canvas met `ignoreReversedGraphics`, `blockingObjects`. |
| `GridLayoutGroup` | `cellSize`, `spacing`, `startCorner`, `startAxis`, `constraint`, `constraintCount`, `childAlignment`. |
| `HorizontalLayoutGroup`, `VerticalLayoutGroup`, `HorizontalOrVerticalLayoutGroup`, `LayoutGroup` | `spacing`, `childAlignment`, `childForceExpandWidth`/Height, `childControlWidth`/Height. |
| `Image` | `sprite`, `color`, `type`, `fillMethod`, `fillAmount`, `preserveAspect`, `raycastTarget`. |
| `InputField` | `text`, `placeholder`, `characterLimit`, `contentType`, `lineType`, `ActivateInputField`, `DeactivateInputField`, `Select`. |
| `LayoutElement` | `preferredWidth`, `preferredHeight`, `minWidth`, `minHeight`, `flexibleWidth`, `flexibleHeight`, `ignoreLayout`. |
| `Mask` | `showMaskGraphic`, `IsRaycastLocationValid`. |
| `MaskableGraphic` | De vlag `maskable` voor onderliggende grafische elementen. |
| `Outline`, `Shadow` | `effectColor`, `effectDistance`, `useGraphicAlpha`. |
| `Scrollbar` | `value`, `size`, `numberOfSteps`, `direction`. |
| `Selectable` | Basistype voor selecteerbare UI-elementen met `interactable`, `targetGraphic`, `transition`, `colors`, `spriteState`, `animationTriggers`, `navigation`, `Select`. |
| `Slider` | `minValue`, `maxValue`, `value`, `wholeNumbers`, `direction`. |
| `Text` | `text`, `font`, `fontSize`, `fontStyle`, `alignment`, `color`, `supportRichText`, `horizontalOverflow`, `verticalOverflow`, `resizeTextForBestFit`. |
| `Toggle` | `isOn`, `group`, `graphic`. |
| `ToggleGroup` | `allowSwitchOff`, `NotifyToggleOn`, `AnyTogglesOn`, `ActiveToggles`, `SetAllTogglesOff`. |

De gebeurteniseigenschappen van uGUI (`onClick`, `onValueChanged`, `onEndEdit`, `onSubmit`) zijn niet bruikbaar vanuit Lua. Het spel heeft geen Lua-versie van deze gebeurtenisobjecten, waardoor uitlezen een fout oplevert en een script geen listeners kan toevoegen. Lees in plaats daarvan `value`, `isOn` of `text` uit in `Update`. Gebruik voor een object waarop de speler klikt een [CVR Interactable](/cck/components/cvr-interactable) met een Lua Function Call-actie.
