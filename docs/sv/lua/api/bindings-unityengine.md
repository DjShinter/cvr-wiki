---
title: "UnityEngine-bindningar"
description: "Unity-typer som är tillgängliga i ChilloutVR:s Lua-skript via modulerna UnityEngine, UnityEngine.AI och UnityEngine.UI."
tags: [lua, api, bindings, unity]
source: "ABI.Scripting.CVRSTL.Common.Modules.UnityEngineLuaModule (Assembly-CSharp.dll)"
sourceHash: "b7b9d572684d"
---

Det mesta som ett skript gör i scenen sker via dessa tre moduler. `require("UnityEngine")` ger tillgång till Unitys grundtyper (matematiska strukturer, GameObject samt typer för rendering, animation, fysik, ljud och partiklar), medan `require("UnityEngine.AI")` ger tillgång till navigeringstyperna och `require("UnityEngine.UI")` till uGUI-komponenterna. Medlemmarna har samma namn som i Unity och deras funktioner beskrivs därför i Unitys egen dokumentation. Skript kan läsa medlemmar på alla objekt som de har tillgång till. Skrivmetoder och de flesta metoder som ändrar något fungerar däremot bara på objekt i skriptets eget innehåll (undantagen finns under [Kontext och behörigheter](./context-and-permissions#reading-and-changing-objects)).

Bara en del av varje Unity-typ är tillgänglig. Tabellerna anger de medlemmar som de flesta skript behöver, utan att räkna upp alla överlagringar. Ett försök att använda en otillgänglig medlem ger ett fel. Spelet körs med Unity 6, så Lua har tillgång till Unity 6-namn som `Rigidbody.linearVelocity`, `linearDamping` och `angularDamping` (de äldre `velocity`, `drag` och `angularDrag` fungerar fortfarande som alias), liksom nyare medlemmar som `GetEntityId` och `Time.timeAsRational`. [Bindningskatalogen](./bindings) beskriver hur värden, operatorer och konstruktorer fungerar. Åtkomstreglerna finns under [Kontext och behörigheter](./context-and-permissions).

## `UnityEngine` [#unityengine]

```lua
UnityEngine = require("UnityEngine")
```

Det här är den största modulen. Varje tabellrad ger därför en översikt över typen. Fyra typer fungerar bara i världsskript, nämligen `Mesh`, `MeshFilter`, `CharacterController` och `RenderSettings`. All användning av dem i avatar- eller propskript ger fel.

### Grundläggande matematik och geometri (strukturer) [#core-math--geometry-structs]

Typerna är värdetyper. Vid läsning returneras en kopia. Skapa värden genom att anropa typen, som i `UnityEngine.Vector3(x, y, z)`, eller med motsvarande funktioner, exempelvis `UnityEngine.NewVector3(x, y, z)` och `UnityEngine.NewQuaternion(x, y, z, w)`.

| Typ med bindning | Medlemmar |
| --- | --- |
| `Vector2` | `x`, `y` samt räkneoperationer, skalärprodukt, linjär interpolering och vektorlängd. |
| `Vector2Int` | 2D-vektor med heltalsvärden. |
| `Vector3` | `x`, `y`, `z` samt en komplett uppsättning matematiska funktioner (`Cross`, `Dot`, `Lerp`, `Slerp`, `Project`, `Reflect`, `Distance`, `magnitude`, `normalized`). |
| `Vector3Int` | 3D-vektor med heltalsvärden. |
| `Vector4` | `x`, `y`, `z`, `w` samt linjär interpolering, projektion, skalärprodukt och avstånd. |
| `Quaternion` | `x`, `y`, `z`, `w` samt `Euler`, `AngleAxis`, `LookRotation`, `Slerp`, `Inverse`, `RotateTowards`. |
| `Matrix4x4` | Grundläggande operationer på 4 × 4-matriser. |
| `Color` | `r`, `g`, `b`, `a` samt `Lerp`, `HSVToRGB`, `RGBToHSV`. |
| `Color32` | Färg med en byte per kanal. |
| `Rect` | `x`, `y`, `width`, `height`, `Contains`, `Overlaps`. |
| `RectInt` | Rektangel med heltalsvärden. |
| `RectOffset` | Marginaler till vänster, höger, upptill och nedtill. |
| `Bounds` | Axelparallell omslutningslåda med `center`, `extents`, `size`, `Contains`, `Encapsulate`, `Expand`, `Intersects`, `SqrDistance`. |
| `BoundsInt` | Axelparallell omslutningslåda med heltalsvärden. |
| `BoneWeight` | Tupel med benvikter för en skinnad mesh. |
| `BoundingSphere` | Mittpunkt och radie. |
| `RaycastHit`, `RaycastHit2D` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `textureCoord`. |
| `ContactPoint` | Kontaktpunkt vid en kollision (`point`, `normal`, `separation`, `thisCollider`, `otherCollider`). |
| `ConstraintSource` | `sourceTransform`, `weight`. |
| `JointDrive`, `JointLimits`, `JointMotor`, `JointSpring`, `SoftJointLimit`, `SoftJointLimitSpring` | Strukturer med parametrar för fysikleder. |
| `ArticulationDrive` | Parametrar för drivningen i en ledkedja. |
| `SphericalHarmonicsL2` | Koefficienter för en prob för omgivningsljus. |
| `WheelHit` | Mätvärden för hjulcolliderns markkontakt. |
| `LayerMask` | Hjälpfunktioner för lagermasker. |

### Statiska hjälpfunktioner [#static-helpers]

De statiska hjälpfunktionerna nås via modulens enda instans, exempelvis `UnityEngine.Mathf.Sin(x)`.

| Typ med bindning | Medlemmar |
| --- | --- |
| `Mathf` | Alla statiska medlemmar i Unitys `Mathf`, exempelvis `Sin`, `Cos`, `Lerp`, `Clamp`, `PerlinNoise`, `Approximately`. |
| `Time` | `time`, `deltaTime`, `fixedDeltaTime`, `timeScale`, `frameCount`. |
| `Random` | `value`, `Range`, `insideUnitSphere`, `onUnitSphere`, `rotation`. |
| `Physics` | `Raycast`, `SphereCast`, `BoxCast`, `Linecast`, `OverlapSphere`, `CheckSphere`, `gravity`, `AllLayers`. `IgnoreLayerCollision` fungerar bara i världsskript. Vid ett anrop med position och riktning tar `Raycast` argumenten `(origin, direction, maxDistance, layerMask, queryTriggerInteraction)` och returnerar en flagga som anger om strålen träffade något samt ett `RaycastHit`. |
| `Graphics` | Hjälpfunktioner för bildkopiering med blit och för ritning. |
| `ColorUtility` | `TryParseHtmlString`, `ToHtmlStringRGB`. |
| `AnimatorUtility` | Optimerar eller återställer optimerade transformkomponenter i en humanoidrigg. |
| `AudioRenderer`, `AudioSettings` | Inställningar för uppspelning. |
| `RenderSettings` | Fungerar bara i världsskript. `skybox`, omgivningsljus (`ambientLight`, `ambientMode` med flera), dimma (`fog`, `fogColor`, `fogDensity` med flera). |
| `Compass` | Kompass för mobila enheter. Den är tillgänglig men kan sakna effekt i skrivbordsläge. |

### GameObject-hierarki, komponenter och transformkomponenter [#gameobject-tree-components-transforms]

| Typ med bindning | Medlemmar (översikt) |
| --- | --- |
| `UnityEngine.Object` | Basklass för alla Unity-objekt med `name`, `GetInstanceID`, `GetEntityId`, `ToString` och likhetsjämförelser. `Destroy` saknas, så dölj objekt med `SetActive(false)` i stället. |
| `GameObject` | `name`, `tag`, `layer`, `activeSelf`, `activeInHierarchy`, `transform`, `SetActive`, `GetComponent(typeName)`, `GetComponentInChildren`, `GetComponents`, `TryGetComponent`. `AddComponent` saknas. Vid uppslag av komponenter anges ett typnamn, se [hjälpfunktioner för komponenter](./bindings#component-helpers). `UnityEngine.GameObject(name)` skapar ett objekt. `Instantiate` och `CreatePrimitive` fungerar bara i världsskript. |
| `Transform` | `position`, `localPosition`, `rotation`, `localRotation`, `eulerAngles`, `localEulerAngles`, `localScale`, `lossyScale`, `parent`, `root`, `forward`, `up`, `right`, `Translate`, `Rotate`, `LookAt`, `Find`, `childCount`, `GetChild`, `SetParent`, `IsChildOf`, `GetSiblingIndex`, `SetSiblingIndex`, `TransformPoint`, `InverseTransformPoint`, `TransformDirection`, `InverseTransformDirection`. |
| `RectTransform` | Har dessutom `anchoredPosition`, `anchoredPosition3D`, `sizeDelta`, `pivot`, `anchorMin`, `anchorMax`, `offsetMin`, `offsetMax`. |
| `Component`, `Behaviour`, `MonoBehaviour`, `ScriptableObject`, `StateMachineBehaviour`, `TrackedReference` | Basklassernas medlemmar, främst `gameObject`, `transform`, `enabled` och likhetsjämförelser. |

### Rendering och meshar [#rendering--mesh]

| Typ med bindning | Kommentar |
| --- | --- |
| `Renderer`, `MeshRenderer`, `SkinnedMeshRenderer`, `BillboardRenderer`, `CanvasRenderer` | `enabled`, `material`, `sharedMaterial`, `materials`, `sharedMaterials`, `bounds`, `sortingLayerName`, `sortingLayerID`, `sortingOrder`, `receiveShadows`, `shadowCastingMode`. `SkinnedMeshRenderer` har dessutom `GetBlendShapeWeight`, `SetBlendShapeWeight`, `rootBone` och `bones`. Material kan bara ändras på renderare i skriptets eget innehåll. |
| `Mesh` | Fungerar bara i världsskript. `vertices`, `normals`, `tangents`, `uv` till `uv8`, `colors`, `triangles`, `bounds`, `bindposes`, `boneWeights`, `blendShapeCount`, `GetBlendShapeName`, `SetVertices`, `SetTriangles`, `RecalculateNormals`, `RecalculateBounds`, `Clear`. En mesh skapas med `UnityEngine.Mesh()`. Exemplet [Generering av meshar vid körning](../examples/runtime-mesh-gen) visar hur en kub byggs. |
| `MeshFilter` | Fungerar bara i världsskript. `mesh`. |
| `Material` | `color`, `mainTexture`, `mainTextureOffset`, `mainTextureScale`, `shader`, `renderQueue`, `SetColor`, `SetFloat`, `SetInteger`, `SetVector`, `SetMatrix`, `SetTexture`, `GetColor`, `GetFloat`, `GetInteger`, `GetVector`, `HasProperty`, `EnableKeyword`, `DisableKeyword`. Material går inte att skapa från Lua. |
| `Texture`, `Texture2D`, `Texture3D`, `RenderTexture`, `Cubemap`, `CubemapArray`, `GraphicsTexture` | `width`, `height`, `format`, `filterMode`, `wrapMode`. `Texture2D` har dessutom `SetPixel`, `SetPixels`, `GetPixel`, `GetPixels`, `ReadPixels` och `Apply`. Bara `Cubemap` och `CubemapArray` kan skapas från Lua. |
| `Shader` | `Find(name)`, `isSupported`, `passCount`, `renderQueue`. |
| `Camera` | `fieldOfView`, `nearClipPlane`, `farClipPlane`, `orthographic`, `orthographicSize`, `clearFlags`, `backgroundColor`, `cullingMask`, `targetTexture`, `Render`, `ScreenPointToRay`, `WorldToScreenPoint`, `ScreenToWorldPoint`, `ViewportToWorldPoint` samt många skrivskyddade renderingsegenskaper. `GetSkyboxMaterial` fungerar bara i världsskript. |
| `Canvas` | `renderMode`, `worldCamera`, `sortingOrder`, `pixelPerfect`, `planeDistance`. |
| `CanvasGroup` | `alpha`, `interactable`, `blocksRaycasts`. |
| `LookAtConstraint`, `AimConstraint`, `ParentConstraint`, `PositionConstraint`, `RotationConstraint`, `ScaleConstraint` | `weight`, `constraintActive`, `AddSource`, `RemoveSource`. |
| `Gradient` | `colorKeys`, `alphaKeys`, `Evaluate`, `mode`. |
| `ScriptableCullingParameters` | Parameterstruktur för synlighetsgallring i renderingspipelinen. |

### Animation [#animation]

| Typ med bindning | Kommentar |
| --- | --- |
| `Animator` | `runtimeAnimatorController`, `avatar`, `rootPosition`, `rootRotation`, `applyRootMotion`, `speed`, `updateMode`, `cullingMode`, `GetFloat`/`SetFloat`, `GetBool`/`SetBool`, `GetInteger`/`SetInteger`, `SetTrigger`, `ResetTrigger`, `IsInTransition`, `Play`, `CrossFade`, `GetCurrentAnimatorStateInfo`, `GetLayerWeight`, `SetLayerWeight`, `GetIKPosition`, `SetIKPosition`, `SetIKRotation`, `GetBoneTransform`. |
| `Animation` | Äldre animationskomponent för uppspelning, övertoning och kontroll av om en animation spelas (IsPlaying). |
| `AnimationClip` | `name`, `length`, `frameRate`, `wrapMode`, `events`. |
| `AnimationCurve` | `keys`, `Evaluate`, `AddKey`, `MoveKey`. |
| `AnimationEvent` | `functionName`, `time`, `floatParameter`, `intParameter`, `stringParameter`. |
| `AnimationState` | Tillstånd i det äldre animationssystemet. |
| `AnimatorOverrideController`, `RuntimeAnimatorController` | Resurser för Animator Controller. Kontrollern för ersättningsklipp har en indexerare, `this[clipName]`. |
| `AnimatorControllerParameter` | `name`, `type`, `defaultFloat`, `defaultInt`, `defaultBool`. |
| `Avatar`, `AvatarMask` | Avatarresurs och mask för en humanoidrigg. |
| `Motion` | Bastyp för rörelser i blend trees. |

Även strukturerna `AnimatorClipInfo`, `AnimatorStateInfo` och `AnimatorTransitionInfo` är tillgängliga genom bindningar. Dessa värdetyper returneras vid uppslag i Animator.

### Fysik [#physics]

| Typ med bindning | Kommentar |
| --- | --- |
| `Rigidbody` | `mass`, `linearDamping`, `angularDamping`, `useGravity`, `isKinematic`, `linearVelocity`, `angularVelocity`, `position`, `rotation`, `AddForce`, `AddTorque`, `AddForceAtPosition`, `MovePosition`, `MoveRotation`, `Sleep`, `WakeUp`, `IsSleeping`. |
| `ArticulationBody` | Ledkedja med inställningar för drivning och leder, `linearVelocity`, `AddForce`. |
| `Collider`, `BoxCollider`, `SphereCollider`, `CapsuleCollider`, `MeshCollider`, `WheelCollider`, `TerrainCollider`, `CharacterController` | `enabled`, `isTrigger`, `material`, `sharedMaterial`, `bounds` samt typspecifika storleksfält (`size`, `radius`, `center`, `height`). `CharacterController` fungerar bara i världsskript. |
| `CharacterJoint`, `ConfigurableJoint`, `FixedJoint`, `HingeJoint`, `SpringJoint`, `Joint` | Standardmedlemmar för fysikleder med `connectedBody`, `anchor`, `breakForce`, `xMotion`, `yMotion`, `zMotion` och drivning per axel. |
| `Collision`, `Collision2D` | Kollisionsdata med `relativeVelocity`, `contacts`, `impulse`, `gameObject`, `transform`, `rigidbody`. |
| `Cloth` | Komponent för tygsimulering. |
| `ConstantForce`, `ConstantForce2D` | Applicerar en konstant kraft. |
| `PhysicsMaterial2D` | Fysikmaterial för 2D-fysik. |
| `PhysicsUpdateBehaviour2D` | Bastyp för effektorer i 2D-fysik. |

### 2D-fysik [#physics-2d]

| Typ med bindning | Kommentar |
| --- | --- |
| `AnchoredJoint2D`, `Joint2D` | Bastyper för 2D-leder. |
| `AreaEffector2D`, `BuoyancyEffector2D`, `Effector2D` | Effektorer för kraftfält i 2D-fysik. |
| `BoxCollider2D`, `CapsuleCollider2D`, `CircleCollider2D`, `CompositeCollider2D`, `Collider2D` | Colliders för 2D-fysik med `size`, `radius`, `edgeRadius` och kontaktuppslag. |

### Ljud [#audio]

| Typ med bindning | Kommentar |
| --- | --- |
| `AudioSource` | `clip`, `outputAudioMixerGroup`, `volume`, `pitch`, `mute`, `loop`, `priority`, `spatialBlend`, `dopplerLevel`, `rolloffMode`, `minDistance`, `maxDistance`, `Play`, `PlayOneShot`, `Stop`, `Pause`, `UnPause`, `isPlaying`, `time`, `timeSamples`. |
| `AudioListener` | Själva komponenten (`enabled`, `velocityUpdateMode`). Den globala lyssnarvolymen är inte tillgänglig. |
| `AudioClip` | `length`, `samples`, `channels`, `frequency`, `loadState`, `GetData`. |
| `AudioReverbZone` | Förinställning för efterklang i en zon. |
| `AudioBehaviour` | Basklass. |

### Partiklar [#particles]

Följande modultyper hör till `ParticleSystem`: `Burst`, `ColliderData`, `CollisionModule`, `ColorBySpeedModule`, `ColorOverLifetimeModule`, `CustomDataModule`, `EmissionModule`, `EmitParams`, `ExternalForcesModule`, `ForceOverLifetimeModule`, `InheritVelocityModule`, `LifetimeByEmitterSpeedModule`, `LightsModule`, `LimitVelocityOverLifetimeModule`, `SubEmittersModule`, `MinMaxGradient`, `NoiseModule`, `Particle`, `PlaybackState`, `RotationBySpeedModule`, `RotationOverLifetimeModule`, `ShapeModule`, `SizeBySpeedModule`, `SizeOverLifetimeModule`, `TextureSheetAnimationModule`, `TrailModule`, `Trails`, `VelocityOverLifetimeModule`. Varje typ motsvarar Unity-modulen med samma namn och ger tillgång till dess av/på-inställningar och kurvor.

### Scener, resurser och övriga typer [#misc--scene--assets]

| Typ med bindning | Kommentar |
| --- | --- |
| `Scene` | `name`, `path`, `buildIndex`, `rootCount`, `isLoaded`, `IsValid`. |
| `TextMesh` | Äldre 3D-text med `text`, `font`, `fontSize`, `color`, `alignment`. |
| `BillboardAsset` | Billboard för träd eller andra ersättningsbilder för 3D-modeller. |

## `UnityEngine.AI` [#unityengineai]

```lua
UnityEngineAI = require("UnityEngine.AI")
```

| Typ med bindning | Översikt |
| --- | --- |
| `NavMesh` | Uppslag i navigeringsmeshen med `SamplePosition`, `Raycast`, `CalculatePath`, `FindClosestEdge`, `AllAreas`, `GetAreaNames` samt hjälpfunktioner för navigeringslänkar (`IsLinkActive`, `SetLinkActive`, `IsLinkOccupied`, `IsLinkValid`, `GetLinkOwner`, `SetLinkOwner`). Nås via `UnityEngineAI.NavMesh.*`. |
| `NavMeshAgent` | Komponent för navigeringsagenter med `destination`, `speed`, `angularSpeed`, `acceleration`, `stoppingDistance`, `SetDestination`, `ResetPath`, `Warp`, `isStopped`, `remainingDistance`, `pathStatus`. |
| `NavMeshData` | Resurs med en bakad navigeringsmesh. |
| `NavMeshHit` | Resultatstruktur från `SamplePosition` eller `Raycast` med `position`, `normal`, `distance`, `mask`, `hit`. |

## `UnityEngine.UI` [#unityengineui]

```lua
UI = require("UnityEngine.UI")
```

| Typ med bindning | Översikt |
| --- | --- |
| `UIBehaviour` | Basklass för uGUI med `IsActive` och `IsDestroyed`. |
| `AnimationTriggers` | Samling med utlösarnamn för `Selectable` (`normalTrigger`, `highlightedTrigger`, `pressedTrigger`, `selectedTrigger`, `disabledTrigger`). |
| `BaseMeshEffect` | Bastyp för effekter som ändrar meshar i gränssnittet. |
| `BaseRaycaster` | Bastyp för komponenter som gör stråltester i gränssnittet. |
| `Button` | `interactable`, övergång, `OnSubmit`. |
| `CanvasScaler` | `uiScaleMode`, `referenceResolution`, `screenMatchMode`, `matchWidthOrHeight`, `dynamicPixelsPerUnit`. |
| `Dropdown` | `value`, `options`, `captionText`, `captionImage`, `itemText`, `itemImage`, `template`. |
| `FontData` | Struktur för textformat med `font`, `fontSize`, `fontStyle`, `alignment`. |
| `Graphic` | Bastyp för grafikelement som kan renderas i gränssnittet, med `color`, `raycastTarget`, `canvas`, `mainTexture`, `CrossFadeColor`, `CrossFadeAlpha`. |
| `GraphicRaycaster` | Stråltester mot Canvas, med `ignoreReversedGraphics`, `blockingObjects`. |
| `GridLayoutGroup` | `cellSize`, `spacing`, `startCorner`, `startAxis`, `constraint`, `constraintCount`, `childAlignment`. |
| `HorizontalLayoutGroup`, `VerticalLayoutGroup`, `HorizontalOrVerticalLayoutGroup`, `LayoutGroup` | `spacing`, `childAlignment`, `childForceExpandWidth`/Height, `childControlWidth`/Height. |
| `Image` | `sprite`, `color`, `type`, `fillMethod`, `fillAmount`, `preserveAspect`, `raycastTarget`. |
| `InputField` | `text`, `placeholder`, `characterLimit`, `contentType`, `lineType`, `ActivateInputField`, `DeactivateInputField`, `Select`. |
| `LayoutElement` | `preferredWidth`, `preferredHeight`, `minWidth`, `minHeight`, `flexibleWidth`, `flexibleHeight`, `ignoreLayout`. |
| `Mask` | `showMaskGraphic`, `IsRaycastLocationValid`. |
| `MaskableGraphic` | Flaggan `maskable` för grafikelement i barnobjekt. |
| `Outline`, `Shadow` | `effectColor`, `effectDistance`, `useGraphicAlpha`. |
| `Scrollbar` | `value`, `size`, `numberOfSteps`, `direction`. |
| `Selectable` | Bastyp för valbara gränssnittselement, med `interactable`, `targetGraphic`, `transition`, `colors`, `spriteState`, `animationTriggers`, `navigation`, `Select`. |
| `Slider` | `minValue`, `maxValue`, `value`, `wholeNumbers`, `direction`. |
| `Text` | `text`, `font`, `fontSize`, `fontStyle`, `alignment`, `color`, `supportRichText`, `horizontalOverflow`, `verticalOverflow`, `resizeTextForBestFit`. |
| `Toggle` | `isOn`, `group`, `graphic`. |
| `ToggleGroup` | `allowSwitchOff`, `NotifyToggleOn`, `AnyTogglesOn`, `ActiveToggles`, `SetAllTogglesOff`. |

Händelseegenskaperna i uGUI (`onClick`, `onValueChanged`, `onEndEdit`, `onSubmit`) går inte att använda från Lua. Spelet saknar Lua-versioner av dessa händelseobjekt, så läsning ger fel och skriptet kan inte lägga till lyssnare. Läs i stället `value`, `isOn` eller `text` i `Update`. Använd en [CVR Interactable](/cck/components/cvr-interactable) med en Lua Function Call-åtgärd för objekt som spelaren klickar på.
