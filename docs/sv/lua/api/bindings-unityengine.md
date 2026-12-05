---
title: "UnityEngine-bindningar"
description: "Unity-typer som du kan använda från Lua i ChilloutVR via modulerna UnityEngine, UnityEngine.AI och UnityEngine.UI."
tags: [lua, api, bindings, unity]
source: "ABI.Scripting.CVRSTL.Common.Modules.UnityEngineLuaModule (Assembly-CSharp.dll)"
sourceHash: "16facd4ab164"
---

Det mesta ett skript gör i scenen går via de här tre modulerna. Med `require("UnityEngine")` får du Unitys grundtyper för matematik, spelobjekt, rendering, animation, fysik, ljud och partiklar. Med `require("UnityEngine.AI")` får du typerna för navigering och med `require("UnityEngine.UI")` får du uGUI-komponenterna. Medlemmarna behåller sina namn från Unity. För att skriva till dem behöver objektet oftast ligga i ditt eget innehåll.

I [Bindningskatalogen](./bindings) ser du hur omslagsklasserna fungerar. Åtkomstreglerna finns under [Kontext och behörigheter](./context-and-permissions). Det aktuella spelbygget använder Unity 6, så omslagen innehåller nyare Unity-medlemmar som `PhysicsMaterial` (ersätter `PhysicMaterial`), `transformHandle`, `GetEntityId` och `Time.timeAsRational`.

## `UnityEngine`

```lua
UnityEngine = require("UnityEngine")
```

Det här är den största modulen, så varje rad sammanfattar ett omslag. Om en rad anger en omslagsklass kan du se den fullständiga medlemslistan för spelbygget i den klassen.

### Grundläggande matematik och geometri (strukturer)

De här typerna har omslag på formen `_LUASTRUCT_Scripted<Name>` och skickas som värden. Modulen har också konstruktorer för dem, till exempel `UnityEngine.NewVector3(x, y, z)` och `UnityEngine.NewQuaternion(...)`.

| Typ med omslag | Medlemmar |
| --- | --- |
| `Vector2` | `x`, `y`, räkneoperationer, skalärprodukt, linjär interpolering och längd. Se `_LUASTRUCT_ScriptedVector2`. |
| `Vector2Int` | Tvådimensionell heltalsvektor. |
| `Vector3` | `x`, `y`, `z` och en full uppsättning matematiska operationer (`Cross`, `Dot`, `Lerp`, `Slerp`, `Project`, `Reflect`, `Distance`, `magnitude`, `normalized`). |
| `Vector3Int` | Tredimensionell heltalsvektor. |
| `Vector4` | `x`, `y`, `z`, `w`, linjär interpolering, projektion, skalärprodukt och avstånd. |
| `Quaternion` | `x`, `y`, `z`, `w`. `Euler`, `AngleAxis`, `LookRotation`, `Slerp`, `Inverse`, `RotateTowards`. |
| `Matrix4x4` | Grundläggande operationer för 4 × 4-matriser. |
| `Color` | `r`, `g`, `b`, `a`. `Lerp`, `HSVToRGB`, `RGBToHSV`. |
| `Color32` | Färg med en byte per kanal. |
| `Rect` | `x`, `y`, `width`, `height`, `Contains`, `Overlaps`. |
| `RectInt` | Rektangel med heltalsvärden. |
| `RectOffset` | Marginaler till vänster, till höger, upptill och nedtill. |
| `Bounds` | Axelparallell begränsningslåda. `center`, `extents`, `size`, `Contains`, `Encapsulate`, `Expand`, `Intersects`, `SqrDistance`. |
| `BoundsInt` | Axelparallell begränsningslåda med heltalsvärden. |
| `BoneWeight` | Tupel med benvikter för en skinnad mesh. |
| `BoundingSphere` | Mittpunkt och radie. |
| `RaycastHit`, `RaycastHit2D` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `textureCoord`. |
| `ContactPoint` | Kontaktpunkt vid en kollision (`point`, `normal`, `separation`, `thisCollider`, `otherCollider`). |
| `ConstraintSource` | `sourceTransform`, `weight`. |
| `JointDrive`, `JointLimits`, `JointMotor`, `JointSpring`, `SoftJointLimit`, `SoftJointLimitSpring` | Strukturer med parametrar för fysikleder. |
| `ArticulationDrive` | Drivningsparametrar för en ledkedja. |
| `SphericalHarmonicsL2` | Koefficienter för en sond för omgivningsljus. |
| `WheelHit` | Information om hjulcolliderns markkontakt. |
| `LayerMask` | Hjälpfunktioner för lagermasker. |

### Statiska hjälpfunktioner

Du når dem via modulens enda instans, till exempel `UnityEngine.Mathf.Sin(x)`.

| Typ med omslag | Medlemmar |
| --- | --- |
| `Mathf` | Alla statiska medlemmar i Unitys `Mathf`, däribland `Sin`, `Cos`, `Lerp`, `Clamp`, `PerlinNoise`, `Approximately`. |
| `Time` | `time`, `deltaTime`, `fixedDeltaTime`, `timeScale`, `frameCount`. |
| `Random` | `value`, `Range`, `insideUnitSphere`, `onUnitSphere`, `rotation`. |
| `Physics` | `Raycast`, `SphereCast`, `BoxCast`, `OverlapSphere`, `CheckSphere`, `gravity`. Se `_LUAINSTANCE_ScriptedPhysics`. |
| `Graphics` | Hjälpfunktioner för blit och ritning. |
| `ColorUtility` | `TryParseHtmlString`, `ToHtmlStringRGB`. |
| `AnimatorUtility` | Aktiverar eller återställer optimering av humanoida transformkomponenter. |
| `AudioRenderer`, `AudioSettings` | Uppspelningsinställningar. |
| `RenderSettings` | Skybox, omgivningsljus och dimma. |
| `Compass` | Kompass för mobila enheter. Den går att anropa men kanske inte gör något i skrivbordsläget. |

### GameObject-hierarki, komponenter och transformkomponenter

| Typ med omslag | Medlemmar (översikt) |
| --- | --- |
| `UnityEngine.Object` | Basklass för alla Unity-objekt med `name`, `GetInstanceID`, `ToString`, `Destroy`, `DestroyImmediate` (med åtkomstkontroll) och likhetsjämförelse. |
| `GameObject` | `name`, `tag`, `layer`, `activeSelf`, `activeInHierarchy`, `transform`, `SetActive`, `AddComponent(typeName)`, `GetComponent(typeName)`, `GetComponentInChildren`, `GetComponents`, `TryGetComponent`. Komponenter slås upp via de gemensamma [hjälpfunktionerna för komponenter](./bindings#component-helpers). |
| `Transform` | `position`, `localPosition`, `rotation`, `localRotation`, `eulerAngles`, `localScale`, `parent`, `forward`, `up`, `right`, `Translate`, `Rotate`, `LookAt`, `Find`, iterering över barnobjekt, `DetachChildren`, `SetParent`, `SetSiblingIndex`, `InverseTransformPoint`, `TransformDirection`. Se `_LUAINSTANCE_ScriptedTransform`. |
| `RectTransform` | Lägger till `anchoredPosition`, `sizeDelta`, `pivot`, `anchorMin`, `anchorMax`, `offsetMin`, `offsetMax`, `GetWorldCorners`, `GetLocalCorners`. Se `_LUAINSTANCE_ScriptedRectTransform`. |
| `Component`, `Behaviour`, `MonoBehaviour`, `ScriptableObject`, `StateMachineBehaviour`, `TrackedReference` | Basklassernas medlemmar, främst `gameObject`, `transform`, `enabled` och likhetsjämförelse. |

### Rendering och meshar

| Typ med omslag | Kommentar |
| --- | --- |
| `Renderer`, `MeshRenderer`, `SkinnedMeshRenderer`, `BillboardRenderer`, `CanvasRenderer` | `enabled`, `material`, `sharedMaterial`, `materials`, `bounds`, `sortingLayer`, `sortingOrder`, `receiveShadows`, `shadowCastingMode`. När du sätter `material` byts materialet ut. Det kräver åtkomstomfånget `SELF`. Se `_LUAINSTANCE_ScriptedMeshRenderer` och `_LUAINSTANCE_ScriptedSkinnedMeshRenderer`. |
| `Mesh` | `vertices`, `normals`, `tangents`, `uv`, `uv2`…`uv8`, `colors`, `triangles`, `bounds`, `bindposes`, `boneWeights`, `blendShapeCount`, `GetBlendShapeName`, `SetVertices`, `SetTriangles`, `RecalculateNormals`, `RecalculateBounds`, `Clear`. Se `_LUAINSTANCE_ScriptedMesh`. |
| `MeshFilter` | `mesh`, `sharedMesh`. |
| `Material` | `color`, `mainTexture`, `mainTextureOffset`, `mainTextureScale`, `shader`, `SetColor`, `SetFloat`, `SetInt`, `SetVector`, `SetMatrix`, `SetTexture`, `GetColor`, `GetFloat`, `GetVector`, `HasProperty`, `EnableKeyword`, `DisableKeyword`. |
| `Texture`, `Texture2D`, `Texture3D`, `RenderTexture`, `Cubemap`, `CubemapArray`, `GraphicsTexture` | Grundläggande texturtyper med `width`, `height`, `format`, `filterMode`, `wrapMode`. `GraphicsTexture` (`UnityEngine.Rendering.GraphicsTexture`) är ny i det aktuella spelbygget. `Texture2D` lägger till `SetPixel`, `SetPixels`, `GetPixel`, `Apply`, `EncodeToPNG`, `EncodeToJPG`, `LoadImage`. |
| `Shader` | `Find(name)`, `isSupported`, `passCount`, `renderQueue`. |
| `Camera` | Hela medlemslistan finns i `_LUAINSTANCE_ScriptedCamera`. Där ingår `fieldOfView`, `nearClipPlane`, `farClipPlane`, `orthographic`, `orthographicSize`, `clearFlags`, `backgroundColor`, `cullingMask`, `targetTexture`, `Render`, `ScreenPointToRay`, `WorldToScreenPoint`, `ScreenToWorldPoint`, `ViewportToWorldPoint` och många skrivskyddade egenskaper för renderingspipelinen. |
| `Canvas` | `renderMode`, `worldCamera`, `sortingOrder`, `pixelPerfect`, `planeDistance`. |
| `CanvasGroup` | `alpha`, `interactable`, `blocksRaycasts`. |
| `LookAtConstraint`, `AimConstraint`, `ParentConstraint`, `PositionConstraint`, `RotationConstraint`, `ScaleConstraint` | `weight`, `constraintActive`, `AddSource`, `RemoveSource`, `SetSource`. |
| `Gradient` | `colorKeys`, `alphaKeys`, `Evaluate`, `mode`. |
| `ScriptableCullingParameters` | Parameterstruktur för gallring i renderingspipelinen. |

### Animation

| Typ med omslag | Kommentar |
| --- | --- |
| `Animator` | `runtimeAnimatorController`, `avatar`, `rootPosition`, `rootRotation`, `applyRootMotion`, `speed`, `updateMode`, `cullingMode`, `GetFloat`/`SetFloat`, `GetBool`/`SetBool`, `GetInteger`/`SetInteger`, `SetTrigger`, `ResetTrigger`, `IsInTransition`, `Play`, `CrossFade`, `GetCurrentAnimatorStateInfo`, `GetLayerWeight`, `SetLayerWeight`, `GetIKPosition`, `SetIKPosition`, `SetIKRotation`, `GetBoneTransform`. |
| `Animation` | Äldre animationskomponent med uppspelning, mjuka övergångar och IsPlaying. |
| `AnimationClip` | `name`, `length`, `frameRate`, `wrapMode`, `events`. |
| `AnimationCurve` | `keys`, `Evaluate`, `AddKey`, `MoveKey`. |
| `AnimationEvent` | `functionName`, `time`, `floatParameter`, `intParameter`, `stringParameter`. |
| `AnimationState` | Tillstånd för det äldre animationssystemet. |
| `AnimatorOverrideController`, `RuntimeAnimatorController` | Resurser för Animator-kontroller. Kontrollen som ersätter klipp har indexeraren `this[clipName]`. |
| `AnimatorControllerParameter` | `name`, `type`, `defaultFloat`, `defaultInt`, `defaultBool`. |
| `Avatar`, `AvatarMask` | Humanoid avatarresurs och mask. |
| `Motion` | Basklass för rörelser i blandningsträd. |

Strukturerna `AnimatorClipInfo`, `AnimatorStateInfo` och `AnimatorTransitionInfo` har också omslag. Det är värdetyperna du får tillbaka när du hämtar information från Animator.

### Fysik

| Typ med omslag | Kommentar |
| --- | --- |
| `Rigidbody` | `mass`, `drag`, `angularDrag`, `useGravity`, `isKinematic`, `velocity`, `angularVelocity`, `position`, `rotation`, `AddForce`, `AddTorque`, `AddForceAtPosition`, `MovePosition`, `MoveRotation`, `Sleep`, `WakeUp`, `IsSleeping`. |
| `ArticulationBody` | Omslag för en ledkedja i PhysX. Inställningar för drivning och leder samt `linearVelocity` och `AddForce`. |
| `Collider`, `BoxCollider`, `SphereCollider`, `CapsuleCollider`, `MeshCollider`, `WheelCollider`, `TerrainCollider`, `CharacterController` | `enabled`, `isTrigger`, `material`, `sharedMaterial`, `bounds` samt storleksfält för respektive typ (`size`, `radius`, `center`, `height`). |
| `CharacterJoint`, `ConfigurableJoint`, `FixedJoint`, `HingeJoint`, `SpringJoint`, `Joint` | Vanliga medlemmar för fysikleder. `connectedBody`, `anchor`, `breakForce`, `xMotion`, `yMotion`, `zMotion` och drivning per axel. |
| `Collision`, `Collision2D` | Kollisionsdata. `relativeVelocity`, `contacts`, `impulse`, `gameObject`, `transform`, `rigidbody`. |
| `Cloth` | Komponent för tygsimulering. |
| `ConstantForce`, `ConstantForce2D` | Lägger på en konstant kraft. |
| `PhysicsMaterial2D` | Fysikmaterial för 2D. |
| `PhysicsUpdateBehaviour2D` | Basklass för 2D-effektorer. |

### 2D-fysik

| Typ med omslag | Kommentar |
| --- | --- |
| `AnchoredJoint2D`, `Joint2D` | Basklasser för 2D-leder. |
| `AreaEffector2D`, `BuoyancyEffector2D`, `Effector2D` | Effektorer för kraftfält i 2D. |
| `BoxCollider2D`, `CapsuleCollider2D`, `CircleCollider2D`, `CompositeCollider2D`, `Collider2D` | 2D-colliders med `size`, `radius`, `edgeRadius`, `usedByComposite` och funktioner för att söka efter kontakter. |

### Ljud

| Typ med omslag | Kommentar |
| --- | --- |
| `AudioSource` | `clip`, `outputAudioMixerGroup`, `volume`, `pitch`, `mute`, `loop`, `priority`, `spatialBlend`, `dopplerLevel`, `rolloffMode`, `minDistance`, `maxDistance`, `Play`, `PlayOneShot`, `Stop`, `Pause`, `UnPause`, `isPlaying`, `time`, `timeSamples`. |
| `AudioListener` | `volume`, `pause`. |
| `AudioClip` | `length`, `samples`, `channels`, `frequency`, `loadState`, `GetData`, `SetData`. |
| `AudioReverbZone` | Förinställd efterklang inom en zon. |
| `AudioBehaviour` | Basklass. |

### Partiklar

Omslaget för `ParticleSystem` har följande nästlade strukturer. `Burst`, `ColliderData`, `CollisionModule`, `ColorBySpeedModule`, `ColorOverLifetimeModule`, `CustomDataModule`, `EmissionModule`, `EmitParams`, `ExternalForcesModule`, `ForceOverLifetimeModule`, `InheritVelocityModule`, `LifetimeByEmitterSpeedModule`, `LightsModule`, `LimitVelocityOverLifetimeModule`, `SubEmittersModule`, `MinMaxGradient`, `NoiseModule`, `Particle`, `PlaybackState`, `RotationBySpeedModule`, `RotationOverLifetimeModule`, `ShapeModule`, `SizeBySpeedModule`, `SizeOverLifetimeModule`, `TextureSheetAnimationModule`, `TrailModule`, `Trails`, `VelocityOverLifetimeModule`. Varje struktur motsvarar Unity-modulen med samma namn och ger åtkomst till dess reglage och animationskurvor. Hela medlemslistan finns i `_LUAINSTANCE_ScriptedParticleSystem`.

### Scener, resurser och övriga typer

| Typ med omslag | Kommentar |
| --- | --- |
| `Scene` | Scenstruktur med `name`, `path`, `buildIndex`, `rootCount`, `GetRootGameObjects`. |
| `TextMesh` | Äldre 3D-textkomponent med `text`, `font`, `fontSize`, `color`, `alignment`. |
| `BillboardAsset` | Bildyta som ersätter en modell, till exempel ett träd på avstånd. |

## `UnityEngine.AI`

```lua
UnityEngineAI = require("UnityEngine.AI")
```

| Typ med omslag | Översikt |
| --- | --- |
| `NavMesh` | Statiska hjälpfunktioner för sökningar i navigeringsmeshen (`SamplePosition`, `Raycast`, `CalculatePath`, `FindClosestEdge`, `allAreas`, `GetAreaNames`) och för navigeringslänkar (`IsLinkActive`, `SetLinkActive`, `IsLinkOccupied`, `IsLinkValid`, `GetLinkOwner`, `SetLinkOwner`). Du når dem via `UnityEngineAI.NavMesh.*`. Se `_LUASTATIC_ScriptedNavMesh`. |
| `NavMeshAgent` | Agentkomponent med `destination`, `speed`, `angularSpeed`, `acceleration`, `stoppingDistance`, `SetDestination`, `ResetPath`, `Warp`, `isStopped`, `remainingDistance`, `pathStatus`. Se `_LUAINSTANCE_ScriptedNavMeshAgent`. |
| `NavMeshData` | Resurs med en bakad navigeringsmesh. |
| `NavMeshHit` | Struktur som returneras av `SamplePosition` eller `Raycast`. `position`, `normal`, `distance`, `mask`, `hit`. |

## `UnityEngine.UI`

```lua
UI = require("UnityEngine.UI")
```

| Typ med omslag | Översikt |
| --- | --- |
| `UIBehaviour` | Basklass i uGUI med `IsActive` och `IsDestroyed`. |
| `AnimationTriggers` | Namn på de utlösare som `Selectable` använder (`normalTrigger`, `highlightedTrigger`, `pressedTrigger`, `selectedTrigger`, `disabledTrigger`). |
| `BaseMeshEffect` | Basklass för gränssnittseffekter som ändrar meshen. |
| `BaseRaycaster` | Basklass för stråltester i gränssnittet. |
| `Button` | Händelsen `onClick`, `interactable`, övergångar och `OnSubmit`. Se `_LUAINSTANCE_ScriptedButton`. |
| `CanvasScaler` | `uiScaleMode`, `referenceResolution`, `screenMatchMode`, `matchWidthOrHeight`, `dynamicPixelsPerUnit`. |
| `Dropdown` | `value`, `options`, `captionText`, `captionImage`, `itemText`, `itemImage`, `template`, `onValueChanged`. |
| `FontData` | Struktur för textformat med `font`, `fontSize`, `fontStyle`, `alignment`. |
| `Graphic` | Basklass för grafik som kan renderas i gränssnittet. `color`, `material`, `raycastTarget`, `canvas`, `SetVerticesDirty`, `SetLayoutDirty`. |
| `GraphicRaycaster` | Stråltester mot Canvas med `ignoreReversedGraphics` och `blockingObjects`. |
| `GridLayoutGroup` | `cellSize`, `spacing`, `startCorner`, `startAxis`, `constraint`, `constraintCount`, `childAlignment`. |
| `HorizontalLayoutGroup`, `VerticalLayoutGroup`, `HorizontalOrVerticalLayoutGroup`, `LayoutGroup` | `spacing`, `childAlignment`, `childForceExpandWidth`/Height, `childControlWidth`/Height. |
| `Image` | `sprite`, `color`, `type`, `fillMethod`, `fillAmount`, `preserveAspect`, `raycastTarget`. |
| `InputField` | `text`, `placeholder`, `characterLimit`, `contentType`, `lineType`, `onValueChanged`, `onEndEdit`, `ActivateInputField`, `DeactivateInputField`, `Select`. |
| `LayoutElement` | `preferredWidth`, `preferredHeight`, `minWidth`, `minHeight`, `flexibleWidth`, `flexibleHeight`, `ignoreLayout`. |
| `Mask` | `showMaskGraphic`, `IsRaycastLocationValid`. |
| `MaskableGraphic` | Flaggan `maskable` för grafiken i barnobjekt. |
| `Outline`, `Shadow` | `effectColor`, `effectDistance`, `useGraphicAlpha`. |
| `Scrollbar` | `value`, `size`, `numberOfSteps`, `direction`, `onValueChanged`. |
| `Selectable` | Basklass för valbara gränssnittselement. `interactable`, `targetGraphic`, `transition`, `colors`, `spriteState`, `animationTriggers`, `navigation`, `Select`. |
| `Slider` | `minValue`, `maxValue`, `value`, `wholeNumbers`, `direction`, `onValueChanged`. |
| `Text` | `text`, `font`, `fontSize`, `fontStyle`, `alignment`, `color`, `supportRichText`, `horizontalOverflow`, `verticalOverflow`, `resizeTextForBestFit`. |
| `Toggle` | `isOn`, `group`, `graphic`, `onValueChanged`. |
| `ToggleGroup` | `allowSwitchOff`, `NotifyToggleOn`, `AnyTogglesOn`, `ActiveToggles`, `SetAllTogglesOff`. |
