---
title: "UnityEngine-bindningar"
description: "Bindningar till Unity-typer för Lua-skript i ChilloutVR via modulerna UnityEngine, UnityEngine.AI och UnityEngine.UI."
tags: [lua, api, bindings, unity]
source: "ABI.Scripting.CVRSTL.Common.Modules.UnityEngineLuaModule (Assembly-CSharp.dll)"
sourceHash: "16facd4ab164"
---

Lua-skript använder främst tre moduler för att arbeta med Unity-scenen. `require("UnityEngine")` ger tillgång till Unitys grundtyper, däribland matematiska strukturer, GameObject och typer för rendering, animation, fysik, ljud och partiklar. `require("UnityEngine.AI")` gör navigeringstyperna tillgängliga och `require("UnityEngine.UI")` ger åtkomst till uGUI-komponenterna. Medlemmarna behåller sina Unity-namn, och skrivning kräver i regel att objektet finns i skriptets eget innehåll.

Hur omslagsklasserna fungerar beskrivs i [bindningskatalogen](./bindings), och åtkomstreglerna finns på sidan [Kontext och behörigheter](./context-and-permissions). Den aktuella spelbuilden använder Unity 6, vilket innebär att omslagsklasserna innehåller nyare Unity-medlemmar som `PhysicsMaterial` (som ersätter `PhysicMaterial`), `transformHandle`, `GetEntityId` och `Time.timeAsRational`.

## `UnityEngine` [#unityengine]

```lua
UnityEngine = require("UnityEngine")
```

Eftersom det här är den största modulen ger varje rad en översikt över en bindning. Där tabellen hänvisar till en omslagsklass finns den fullständiga medlemslistan för spelbuilden i den klassen.

### Grundläggande matematik och geometri (strukturer) [#core-math--geometry-structs]

Strukturerna görs tillgängliga under namn på formen `_LUASTRUCT_Scripted<Name>` och överförs som värden. Modulen innehåller även konstruktorer för dem, till exempel `UnityEngine.NewVector3(x, y, z)` och `UnityEngine.NewQuaternion(...)`.

| Typ med bindning | Medlemmar |
| --- | --- |
| `Vector2` | Utöver `x` och `y` ingår räkneoperationer, skalärprodukt, linjär interpolering och vektorlängd. Medlemmarna finns i `_LUASTRUCT_ScriptedVector2`. |
| `Vector2Int` | 2D-vektor med heltalskomponenter. |
| `Vector3` | Utöver `x`, `y` och `z` finns en komplett uppsättning matematiska operationer (`Cross`, `Dot`, `Lerp`, `Slerp`, `Project`, `Reflect`, `Distance`, `magnitude`, `normalized`). |
| `Vector3Int` | 3D-vektor med heltalskomponenter. |
| `Vector4` | Vektor med `x`, `y`, `z` och `w` samt stöd för linjär interpolering, projektion, skalärprodukt och avståndsberäkning. |
| `Quaternion` | `x`, `y`, `z`, `w` samt `Euler`, `AngleAxis`, `LookRotation`, `Slerp`, `Inverse` och `RotateTowards`. |
| `Matrix4x4` | Grundläggande operationer på matriser med fyra rader och fyra kolumner. |
| `Color` | `r`, `g`, `b` och `a` samt `Lerp`, `HSVToRGB` och `RGBToHSV`. |
| `Color32` | Färgvärde som använder en byte per kanal. |
| `Rect` | `x`, `y`, `width`, `height`, `Contains`, `Overlaps`. |
| `RectInt` | Rektangel med heltalskoordinater och heltalsmått. |
| `RectOffset` | Vänster-, höger-, över- och undermarginal. |
| `Bounds` | Axelparallell omslutningslåda med `center`, `extents`, `size`, `Contains`, `Encapsulate`, `Expand`, `Intersects` och `SqrDistance`. |
| `BoundsInt` | Axelparallell omslutningslåda med heltalsvärden. |
| `BoneWeight` | Benvikter för en skinnad mesh, samlade i en tupel. |
| `BoundingSphere` | Sfär som anges med mittpunkt och radie. |
| `RaycastHit`, `RaycastHit2D` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `textureCoord`. |
| `ContactPoint` | Kontaktpunkt i kollisionsdata (`point`, `normal`, `separation`, `thisCollider`, `otherCollider`). |
| `ConstraintSource` | `sourceTransform`, `weight`. |
| `JointDrive`, `JointLimits`, `JointMotor`, `JointSpring`, `SoftJointLimit`, `SoftJointLimitSpring` | Parameterstrukturer för leder i fysiksimuleringen. |
| `ArticulationDrive` | Parametrar för drivningen i en ledkedja. |
| `SphericalHarmonicsL2` | Koefficienter för en prob för omgivningsljus. |
| `WheelHit` | Mätvärden från hjulcolliderns kontakt med underlaget. |
| `LayerMask` | Hjälpfunktioner för de bitmasker som anger lager. |

### Statiska hjälpfunktioner [#static-helpers]

De statiska hjälpfunktionerna anropas via modulens enda instans, som i `UnityEngine.Mathf.Sin(x)`.

| Typ med bindning | Medlemmar |
| --- | --- |
| `Mathf` | Unitys samtliga statiska medlemmar i `Mathf`, bland annat `Sin`, `Cos`, `Lerp`, `Clamp`, `PerlinNoise` och `Approximately`. |
| `Time` | `time`, `deltaTime`, `fixedDeltaTime`, `timeScale`, `frameCount`. |
| `Random` | `value`, `Range`, `insideUnitSphere`, `onUnitSphere`, `rotation`. |
| `Physics` | `Raycast`, `SphereCast`, `BoxCast`, `OverlapSphere`, `CheckSphere` och `gravity` finns i `_LUAINSTANCE_ScriptedPhysics`. |
| `Graphics` | Hjälpfunktioner för bildkopiering med blit och för ritning. |
| `ColorUtility` | `TryParseHtmlString`, `ToHtmlStringRGB`. |
| `AnimatorUtility` | Optimerar transformkomponenterna i en humanoidrigg eller återställer dem efter optimering. |
| `AudioRenderer`, `AudioSettings` | Inställningar för ljuduppspelning. |
| `RenderSettings` | Inställningar för skybox, omgivningsljus och dimma. |
| `Compass` | Mobilkompassen är tillgänglig via bindningen, men anrop i skrivbordsläge kan vara utan effekt. |

### GameObject-hierarkin, komponenter och transformkomponenter [#gameobject-tree-components-transforms]

| Typ med bindning | Medlemmar (översikt) |
| --- | --- |
| `UnityEngine.Object` | Gemensam basklass för Unity-objekt med `name`, `GetInstanceID`, `ToString`, `Destroy`, `DestroyImmediate` (som omfattas av åtkomstkontroll) och stöd för likhetsjämförelser. |
| `GameObject` | `name`, `tag`, `layer`, `activeSelf`, `activeInHierarchy`, `transform`, `SetActive`, `AddComponent(typeName)`, `GetComponent(typeName)`, `GetComponentInChildren`, `GetComponents`, `TryGetComponent`. Uppslag av komponenter använder de gemensamma [hjälpfunktionerna för komponenter](./bindings#component-helpers). |
| `Transform` | `position`, `localPosition`, `rotation`, `localRotation`, `eulerAngles`, `localScale`, `parent`, `forward`, `up`, `right`, `Translate`, `Rotate`, `LookAt`, `Find`, möjlighet att iterera över barnobjekten, `DetachChildren`, `SetParent`, `SetSiblingIndex`, `InverseTransformPoint` och `TransformDirection`. Medlemmarna finns i `_LUAINSTANCE_ScriptedTransform`. |
| `RectTransform` | Utökar bastypen med `anchoredPosition`, `sizeDelta`, `pivot`, `anchorMin`, `anchorMax`, `offsetMin`, `offsetMax`, `GetWorldCorners` och `GetLocalCorners`. Medlemmarna finns i `_LUAINSTANCE_ScriptedRectTransform`. |
| `Component`, `Behaviour`, `MonoBehaviour`, `ScriptableObject`, `StateMachineBehaviour`, `TrackedReference` | Basklasser med främst `gameObject`, `transform`, `enabled` och stöd för likhetsjämförelser. |

### Rendering och meshar [#rendering--mesh]

| Typ med bindning | Kommentar |
| --- | --- |
| `Renderer`, `MeshRenderer`, `SkinnedMeshRenderer`, `BillboardRenderer`, `CanvasRenderer` | `enabled`, `material`, `sharedMaterial`, `materials`, `bounds`, `sortingLayer`, `sortingOrder`, `receiveShadows`, `shadowCastingMode`. En tilldelning till `material` byter ut materialet och kräver åtkomstomfånget `SELF`. Medlemmarna beskrivs i `_LUAINSTANCE_ScriptedMeshRenderer` och `_LUAINSTANCE_ScriptedSkinnedMeshRenderer`. |
| `Mesh` | `vertices`, `normals`, `tangents`, `uv`, `uv2`…`uv8`, `colors`, `triangles`, `bounds`, `bindposes`, `boneWeights`, `blendShapeCount`, `GetBlendShapeName`, `SetVertices`, `SetTriangles`, `RecalculateNormals`, `RecalculateBounds`, `Clear`. Se `_LUAINSTANCE_ScriptedMesh`. |
| `MeshFilter` | `mesh`, `sharedMesh`. |
| `Material` | `color`, `mainTexture`, `mainTextureOffset`, `mainTextureScale`, `shader`, `SetColor`, `SetFloat`, `SetInt`, `SetVector`, `SetMatrix`, `SetTexture`, `GetColor`, `GetFloat`, `GetVector`, `HasProperty`, `EnableKeyword`, `DisableKeyword`. |
| `Texture`, `Texture2D`, `Texture3D`, `RenderTexture`, `Cubemap`, `CubemapArray`, `GraphicsTexture` | Grundläggande texturtyper med `width`, `height`, `format`, `filterMode` och `wrapMode`. Typen `GraphicsTexture` (`UnityEngine.Rendering.GraphicsTexture`) tillkom i den aktuella spelbuilden. `Texture2D` har dessutom `SetPixel`, `SetPixels`, `GetPixel`, `Apply`, `EncodeToPNG`, `EncodeToJPG` och `LoadImage`. |
| `Shader` | `Find(name)`, `isSupported`, `passCount`, `renderQueue`. |
| `Camera` | Den fullständiga medlemslistan finns i `_LUAINSTANCE_ScriptedCamera` och omfattar `fieldOfView`, `nearClipPlane`, `farClipPlane`, `orthographic`, `orthographicSize`, `clearFlags`, `backgroundColor`, `cullingMask`, `targetTexture`, `Render`, `ScreenPointToRay`, `WorldToScreenPoint`, `ScreenToWorldPoint`, `ViewportToWorldPoint` samt många skrivskyddade egenskaper för renderingspipelinen. |
| `Canvas` | `renderMode`, `worldCamera`, `sortingOrder`, `pixelPerfect`, `planeDistance`. |
| `CanvasGroup` | `alpha`, `interactable`, `blocksRaycasts`. |
| `LookAtConstraint`, `AimConstraint`, `ParentConstraint`, `PositionConstraint`, `RotationConstraint`, `ScaleConstraint` | `weight`, `constraintActive`, `AddSource`, `RemoveSource`, `SetSource`. |
| `Gradient` | `colorKeys`, `alphaKeys`, `Evaluate`, `mode`. |
| `ScriptableCullingParameters` | Struktur med parametrar för synlighetsgallring i renderingspipelinen. |

### Animation [#animation]

| Typ med bindning | Kommentar |
| --- | --- |
| `Animator` | `runtimeAnimatorController`, `avatar`, `rootPosition`, `rootRotation`, `applyRootMotion`, `speed`, `updateMode`, `cullingMode`, `GetFloat`/`SetFloat`, `GetBool`/`SetBool`, `GetInteger`/`SetInteger`, `SetTrigger`, `ResetTrigger`, `IsInTransition`, `Play`, `CrossFade`, `GetCurrentAnimatorStateInfo`, `GetLayerWeight`, `SetLayerWeight`, `GetIKPosition`, `SetIKPosition`, `SetIKRotation`, `GetBoneTransform`. |
| `Animation` | Äldre animationskomponent som kan spela upp och tona över mellan animationer samt ange om uppspelning pågår med IsPlaying. |
| `AnimationClip` | `name`, `length`, `frameRate`, `wrapMode`, `events`. |
| `AnimationCurve` | `keys`, `Evaluate`, `AddKey`, `MoveKey`. |
| `AnimationEvent` | `functionName`, `time`, `floatParameter`, `intParameter`, `stringParameter`. |
| `AnimationState` | Animationstillstånd i det äldre animationssystemet. |
| `AnimatorOverrideController`, `RuntimeAnimatorController` | Resurstyper för Animator-kontroller. Kontrollern för ersättningsklipp har indexeraren `this[clipName]`. |
| `AnimatorControllerParameter` | `name`, `type`, `defaultFloat`, `defaultInt`, `defaultBool`. |
| `Avatar`, `AvatarMask` | Avatarresurs och mask för en humanoidrigg. |
| `Motion` | Basklass för rörelser i blend trees. |

Även strukturerna `AnimatorClipInfo`, `AnimatorStateInfo` och `AnimatorTransitionInfo` har bindningar. Animator returnerar de här värdetyperna när ett skript hämtar uppgifter om klipp, tillstånd eller övergångar.

### Fysik [#physics]

| Typ med bindning | Kommentar |
| --- | --- |
| `Rigidbody` | `mass`, `drag`, `angularDrag`, `useGravity`, `isKinematic`, `velocity`, `angularVelocity`, `position`, `rotation`, `AddForce`, `AddTorque`, `AddForceAtPosition`, `MovePosition`, `MoveRotation`, `Sleep`, `WakeUp`, `IsSleeping`. |
| `ArticulationBody` | Omslag för ledkedjor i PhysX med inställningar för drivning och leder samt `linearVelocity` och `AddForce`. |
| `Collider`, `BoxCollider`, `SphereCollider`, `CapsuleCollider`, `MeshCollider`, `WheelCollider`, `TerrainCollider`, `CharacterController` | `enabled`, `isTrigger`, `material`, `sharedMaterial`, `bounds` samt fält för storlek och placering, beroende på typ (`size`, `radius`, `center`, `height`). |
| `CharacterJoint`, `ConfigurableJoint`, `FixedJoint`, `HingeJoint`, `SpringJoint`, `Joint` | Standardmedlemmar för fysikleder, däribland `connectedBody`, `anchor`, `breakForce`, `xMotion`, `yMotion`, `zMotion` och drivning per axel. |
| `Collision`, `Collision2D` | Data om kollisionen i `relativeVelocity`, `contacts`, `impulse`, `gameObject`, `transform` och `rigidbody`. |
| `Cloth` | Komponent som simulerar tyg. |
| `ConstantForce`, `ConstantForce2D` | Applicerar en konstant kraft. |
| `PhysicsMaterial2D` | Material för 2D-fysik. |
| `PhysicsUpdateBehaviour2D` | Basklass för effektorer i 2D-fysiken. |

### 2D-fysik [#physics-2d]

| Typ med bindning | Kommentar |
| --- | --- |
| `AnchoredJoint2D`, `Joint2D` | Basklasser för leder i 2D-fysiken. |
| `AreaEffector2D`, `BuoyancyEffector2D`, `Effector2D` | Komponenter som påverkar 2D-fysiken inom ett kraftfält. |
| `BoxCollider2D`, `CapsuleCollider2D`, `CircleCollider2D`, `CompositeCollider2D`, `Collider2D` | Colliders för 2D-fysik med `size`, `radius`, `edgeRadius`, `usedByComposite` och funktioner som hämtar kontaktpunkter. |

### Ljud [#audio]

| Typ med bindning | Kommentar |
| --- | --- |
| `AudioSource` | `clip`, `outputAudioMixerGroup`, `volume`, `pitch`, `mute`, `loop`, `priority`, `spatialBlend`, `dopplerLevel`, `rolloffMode`, `minDistance`, `maxDistance`, `Play`, `PlayOneShot`, `Stop`, `Pause`, `UnPause`, `isPlaying`, `time`, `timeSamples`. |
| `AudioListener` | `volume`, `pause`. |
| `AudioClip` | `length`, `samples`, `channels`, `frequency`, `loadState`, `GetData`, `SetData`. |
| `AudioReverbZone` | Förinställning för efterklangen inom en zon. |
| `AudioBehaviour` | Gemensam basklass för ljudkomponenter. |

### Partiklar [#particles]

I omslagsklassen för `ParticleSystem` ingår de nästlade strukturerna `Burst`, `ColliderData`, `CollisionModule`, `ColorBySpeedModule`, `ColorOverLifetimeModule`, `CustomDataModule`, `EmissionModule`, `EmitParams`, `ExternalForcesModule`, `ForceOverLifetimeModule`, `InheritVelocityModule`, `LifetimeByEmitterSpeedModule`, `LightsModule`, `LimitVelocityOverLifetimeModule`, `SubEmittersModule`, `MinMaxGradient`, `NoiseModule`, `Particle`, `PlaybackState`, `RotationBySpeedModule`, `RotationOverLifetimeModule`, `ShapeModule`, `SizeBySpeedModule`, `SizeOverLifetimeModule`, `TextureSheetAnimationModule`, `TrailModule`, `Trails`, `VelocityOverLifetimeModule`. Varje struktur motsvarar Unity-modulen med samma namn och ger tillgång till dess av/på-inställningar och animationskurvor. Alla tillgängliga medlemmar finns i `_LUAINSTANCE_ScriptedParticleSystem`.

### Scener, resurser och övriga typer [#misc--scene--assets]

| Typ med bindning | Kommentar |
| --- | --- |
| `Scene` | Struktur för en scen med `name`, `path`, `buildIndex`, `rootCount` och `GetRootGameObjects`. |
| `TextMesh` | Äldre komponent för text i 3D med `text`, `font`, `fontSize`, `color` och `alignment`. |
| `BillboardAsset` | En bildyta som ersätter en 3D-modell, till exempel modellen av ett träd. |

## `UnityEngine.AI` [#unityengineai]

```lua
UnityEngineAI = require("UnityEngine.AI")
```

| Typ med bindning | Översikt |
| --- | --- |
| `NavMesh` | Statiska hjälpfunktioner för uppslag i navigeringsmeshen (`SamplePosition`, `Raycast`, `CalculatePath`, `FindClosestEdge`, `allAreas`, `GetAreaNames`) och hantering av navigeringslänkar (`IsLinkActive`, `SetLinkActive`, `IsLinkOccupied`, `IsLinkValid`, `GetLinkOwner`, `SetLinkOwner`). Funktionerna nås via `UnityEngineAI.NavMesh.*` och finns i `_LUASTATIC_ScriptedNavMesh`. |
| `NavMeshAgent` | Komponent för en navigeringsagent med `destination`, `speed`, `angularSpeed`, `acceleration`, `stoppingDistance`, `SetDestination`, `ResetPath`, `Warp`, `isStopped`, `remainingDistance` och `pathStatus`. Medlemmarna finns i `_LUAINSTANCE_ScriptedNavMeshAgent`. |
| `NavMeshData` | Resurs som innehåller den bakade navigeringsmeshen. |
| `NavMeshHit` | Resultatstruktur från `SamplePosition` eller `Raycast` med `position`, `normal`, `distance`, `mask` och `hit`. |

## `UnityEngine.UI` [#unityengineui]

```lua
UI = require("UnityEngine.UI")
```

| Typ med bindning | Översikt |
| --- | --- |
| `UIBehaviour` | Basklass för uGUI-komponenter med `IsActive` och `IsDestroyed`. |
| `AnimationTriggers` | Samlar namnen på de utlösare som `Selectable` använder (`normalTrigger`, `highlightedTrigger`, `pressedTrigger`, `selectedTrigger`, `disabledTrigger`). |
| `BaseMeshEffect` | Basklass för effekter som ändrar gränssnittets meshar. |
| `BaseRaycaster` | Basklass för komponenter som gör stråltester i gränssnittet. |
| `Button` | Knappens klickhändelse `onClick`, `interactable`, övergångar och `OnSubmit` finns i `_LUAINSTANCE_ScriptedButton`. |
| `CanvasScaler` | `uiScaleMode`, `referenceResolution`, `screenMatchMode`, `matchWidthOrHeight`, `dynamicPixelsPerUnit`. |
| `Dropdown` | `value`, `options`, `captionText`, `captionImage`, `itemText`, `itemImage`, `template`, `onValueChanged`. |
| `FontData` | Struktur som anger textens format med `font`, `fontSize`, `fontStyle` och `alignment`. |
| `Graphic` | Basklass för grafikelement som renderas i gränssnittet, med `color`, `material`, `raycastTarget`, `canvas`, `SetVerticesDirty` och `SetLayoutDirty`. |
| `GraphicRaycaster` | Komponent som gör stråltester mot Canvas, med `ignoreReversedGraphics` och `blockingObjects`. |
| `GridLayoutGroup` | `cellSize`, `spacing`, `startCorner`, `startAxis`, `constraint`, `constraintCount`, `childAlignment`. |
| `HorizontalLayoutGroup`, `VerticalLayoutGroup`, `HorizontalOrVerticalLayoutGroup`, `LayoutGroup` | `spacing`, `childAlignment`, `childForceExpandWidth`/Height, `childControlWidth`/Height. |
| `Image` | `sprite`, `color`, `type`, `fillMethod`, `fillAmount`, `preserveAspect`, `raycastTarget`. |
| `InputField` | `text`, `placeholder`, `characterLimit`, `contentType`, `lineType`, `onValueChanged`, `onEndEdit`, `ActivateInputField`, `DeactivateInputField`, `Select`. |
| `LayoutElement` | `preferredWidth`, `preferredHeight`, `minWidth`, `minHeight`, `flexibleWidth`, `flexibleHeight`, `ignoreLayout`. |
| `Mask` | `showMaskGraphic`, `IsRaycastLocationValid`. |
| `MaskableGraphic` | `maskable` anger om grafiken i barnobjekt kan maskas. |
| `Outline`, `Shadow` | `effectColor`, `effectDistance`, `useGraphicAlpha`. |
| `Scrollbar` | `value`, `size`, `numberOfSteps`, `direction`, `onValueChanged`. |
| `Selectable` | Basklass för valbara gränssnittselement med `interactable`, `targetGraphic`, `transition`, `colors`, `spriteState`, `animationTriggers`, `navigation` och `Select`. |
| `Slider` | `minValue`, `maxValue`, `value`, `wholeNumbers`, `direction`, `onValueChanged`. |
| `Text` | `text`, `font`, `fontSize`, `fontStyle`, `alignment`, `color`, `supportRichText`, `horizontalOverflow`, `verticalOverflow`, `resizeTextForBestFit`. |
| `Toggle` | `isOn`, `group`, `graphic`, `onValueChanged`. |
| `ToggleGroup` | `allowSwitchOff`, `NotifyToggleOn`, `AnyTogglesOn`, `ActiveToggles`, `SetAllTogglesOff`. |
