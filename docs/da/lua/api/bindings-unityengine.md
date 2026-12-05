---
title: "UnityEngine-bindinger"
description: "De Unity-typer, som du kan bruge i ChilloutVR Lua gennem modulerne UnityEngine, UnityEngine.AI og UnityEngine.UI."
tags: [lua, api, bindings, unity]
source: "ABI.Scripting.CVRSTL.Common.Modules.UnityEngineLuaModule (Assembly-CSharp.dll)"
sourceHash: "16facd4ab164"
---

Det meste af det, dit script gør i scenen, går gennem disse tre moduler. Med `require("UnityEngine")` får du Unitys grundlæggende typer til matematik, spilobjekter, rendering, animation, fysik, lyd og partikler. Med `require("UnityEngine.AI")` får du navigationstyperne, og med `require("UnityEngine.UI")` får du uGUI-komponenterne. Medlemmerne beholder deres navne fra Unity, og du kan som regel kun skrive til objekter i dit eget indhold.

I [bindingskataloget](./bindings) kan du læse, hvordan wrappere virker, og under [Kontekst og tilladelser](./context-and-permissions) finder du adgangsreglerne. Det nuværende build af spillet bruger Unity 6, så wrapperne har nyere Unity-medlemmer som `PhysicsMaterial` (afløseren for `PhysicMaterial`), `transformHandle`, `GetEntityId` og `Time.timeAsRational`.

## `UnityEngine`

```lua
UnityEngine = require("UnityEngine")
```

Dette er det største modul. Hver række giver et overblik over en wrapper. Hvis der står en wrapperklasse i rækken, kan du slå den fulde liste over medlemmer i det nuværende build op i klassen.

### Grundlæggende matematik og geometri (structs)

Du får adgang til disse typer som `_LUASTRUCT_Scripted<Name>`, og de overføres som værdier. Modulet har også konstruktører til dem, f.eks. `UnityEngine.NewVector3(x, y, z)` og `UnityEngine.NewQuaternion(...)`.

| Type med wrapper | Medlemmer |
| --- | --- |
| `Vector2` | `x` og `y` samt aritmetik, prikprodukt, lineær interpolation og længde. Se `_LUASTRUCT_ScriptedVector2`. |
| `Vector2Int` | Todimensional vektor med heltalskoordinater. |
| `Vector3` | `x`, `y` og `z` samt alle de matematiske funktioner og egenskaber (`Cross`, `Dot`, `Lerp`, `Slerp`, `Project`, `Reflect`, `Distance`, `magnitude`, `normalized`). |
| `Vector3Int` | Tredimensional vektor med heltalskoordinater. |
| `Vector4` | `x`, `y`, `z` og `w` samt lineær interpolation, projektion, prikprodukt og afstand. |
| `Quaternion` | `x`, `y`, `z`, `w`; `Euler`, `AngleAxis`, `LookRotation`, `Slerp`, `Inverse`, `RotateTowards`. |
| `Matrix4x4` | Grundlæggende operationer for 4x4-matricer. |
| `Color` | `r`, `g`, `b`, `a`; `Lerp`, `HSVToRGB`, `RGBToHSV`. |
| `Color32` | Farve med én byte pr. kanal. |
| `Rect` | `x`, `y`, `width`, `height`, `Contains`, `Overlaps`. |
| `RectInt` | Rektangel med heltalskoordinater. |
| `RectOffset` | Margener i venstre og højre side samt foroven og forneden. |
| `Bounds` | Aksejusteret afgrænsningsboks med `center`, `extents`, `size`, `Contains`, `Encapsulate`, `Expand`, `Intersects` og `SqrDistance`. |
| `BoundsInt` | Aksejusteret afgrænsningsboks med heltalskoordinater. |
| `BoneWeight` | Tupel med knoglevægte til et mesh med skinning. |
| `BoundingSphere` | Centrum og radius. |
| `RaycastHit`, `RaycastHit2D` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `textureCoord`. |
| `ContactPoint` | Kontaktpunkt ved en kollision (`point`, `normal`, `separation`, `thisCollider` og `otherCollider`). |
| `ConstraintSource` | `sourceTransform`, `weight`. |
| `JointDrive`, `JointLimits`, `JointMotor`, `JointSpring`, `SoftJointLimit`, `SoftJointLimitSpring` | Structs med parametre for led i fysiksimuleringen. |
| `ArticulationDrive` | Parametre for drevet på et artikulationslegeme. |
| `SphericalHarmonicsL2` | Koefficienter for sonder til omgivelseslys. |
| `WheelHit` | Oplysninger om en hjulcolliders kontakt med underlaget. |
| `LayerMask` | Funktioner til bitmasker for lag. |

### Statiske hjælpefunktioner

Du tilgår dem via modulets singleton, f.eks. med `UnityEngine.Mathf.Sin(x)`.

| Type med wrapper | Medlemmer |
| --- | --- |
| `Mathf` | Alle statiske medlemmer på Unitys `Mathf`, bl.a. `Sin`, `Cos`, `Lerp`, `Clamp`, `PerlinNoise` og `Approximately`. |
| `Time` | `time`, `deltaTime`, `fixedDeltaTime`, `timeScale`, `frameCount`. |
| `Random` | `value`, `Range`, `insideUnitSphere`, `onUnitSphere`, `rotation`. |
| `Physics` | `Raycast`, `SphereCast`, `BoxCast`, `OverlapSphere`, `CheckSphere` og `gravity`. Se `_LUAINSTANCE_ScriptedPhysics`. |
| `Graphics` | Funktioner til blit-kopiering og tegning. |
| `ColorUtility` | `TryParseHtmlString`, `ToHtmlStringRGB`. |
| `AnimatorUtility` | Slår optimering af humanoide transformer til eller fra. |
| `AudioRenderer`, `AudioSettings` | Indstillinger for afspilning. |
| `RenderSettings` | Skybox, omgivelseslys og tåge. |
| `Compass` | Kompas til mobile enheder. Du kan også tilgå det på en computer, hvor det muligvis ingen effekt har. |

### GameObject-hierarki, komponenter og transformer

| Type med wrapper | Medlemmer (oversigt) |
| --- | --- |
| `UnityEngine.Object` | Basistype for alle Unity-objekter med `name`, `GetInstanceID`, `ToString`, `Destroy`, `DestroyImmediate` (med adgangskontrol) og sammenligning for lighed. |
| `GameObject` | `name`, `tag`, `layer`, `activeSelf`, `activeInHierarchy`, `transform`, `SetActive`, `AddComponent(typeName)`, `GetComponent(typeName)`, `GetComponentInChildren`, `GetComponents` og `TryGetComponent`. Du slår komponenterne op via de fælles [funktioner til komponentopslag](./bindings#component-helpers). |
| `Transform` | `position`, `localPosition`, `rotation`, `localRotation`, `eulerAngles`, `localScale`, `parent`, `forward`, `up`, `right`, `Translate`, `Rotate`, `LookAt` og `Find`, gennemløb af underobjekter samt `DetachChildren`, `SetParent`, `SetSiblingIndex`, `InverseTransformPoint` og `TransformDirection`. Se `_LUAINSTANCE_ScriptedTransform`. |
| `RectTransform` | Tilføjer `anchoredPosition`, `sizeDelta`, `pivot`, `anchorMin`, `anchorMax`, `offsetMin`, `offsetMax`, `GetWorldCorners` og `GetLocalCorners`. Se `_LUAINSTANCE_ScriptedRectTransform`. |
| `Component`, `Behaviour`, `MonoBehaviour`, `ScriptableObject`, `StateMachineBehaviour`, `TrackedReference` | Medlemmer på basisklasserne, primært `gameObject`, `transform`, `enabled` og sammenligning for lighed. |

### Rendering og mesh

| Type med wrapper | Bemærkninger |
| --- | --- |
| `Renderer`, `MeshRenderer`, `SkinnedMeshRenderer`, `BillboardRenderer`, `CanvasRenderer` | `enabled`, `material`, `sharedMaterial`, `materials`, `bounds`, `sortingLayer`, `sortingOrder`, `receiveShadows` og `shadowCastingMode`. Sætter du `material`, udskiftes materialet. Du kan kun gøre det i adgangsområdet `SELF`. Se `_LUAINSTANCE_ScriptedMeshRenderer` og `_LUAINSTANCE_ScriptedSkinnedMeshRenderer`. |
| `Mesh` | `vertices`, `normals`, `tangents`, `uv`, `uv2`…`uv8`, `colors`, `triangles`, `bounds`, `bindposes`, `boneWeights`, `blendShapeCount`, `GetBlendShapeName`, `SetVertices`, `SetTriangles`, `RecalculateNormals`, `RecalculateBounds` og `Clear`. Se `_LUAINSTANCE_ScriptedMesh`. |
| `MeshFilter` | `mesh`, `sharedMesh`. |
| `Material` | `color`, `mainTexture`, `mainTextureOffset`, `mainTextureScale`, `shader`, `SetColor`, `SetFloat`, `SetInt`, `SetVector`, `SetMatrix`, `SetTexture`, `GetColor`, `GetFloat`, `GetVector`, `HasProperty`, `EnableKeyword`, `DisableKeyword`. |
| `Texture`, `Texture2D`, `Texture3D`, `RenderTexture`, `Cubemap`, `CubemapArray`, `GraphicsTexture` | Grundlæggende teksturtyper med `width`, `height`, `format`, `filterMode` og `wrapMode`. `GraphicsTexture` (`UnityEngine.Rendering.GraphicsTexture`) er ny i det nuværende build af spillet. `Texture2D` tilføjer `SetPixel`, `SetPixels`, `GetPixel`, `Apply`, `EncodeToPNG`, `EncodeToJPG` og `LoadImage`. |
| `Shader` | `Find(name)`, `isSupported`, `passCount`, `renderQueue`. |
| `Camera` | Se `_LUAINSTANCE_ScriptedCamera` for alle medlemmerne, bl.a. `fieldOfView`, `nearClipPlane`, `farClipPlane`, `orthographic`, `orthographicSize`, `clearFlags`, `backgroundColor`, `cullingMask`, `targetTexture`, `Render`, `ScreenPointToRay`, `WorldToScreenPoint`, `ScreenToWorldPoint` og `ViewportToWorldPoint` samt mange skrivebeskyttede egenskaber for renderingspipelinen. |
| `Canvas` | `renderMode`, `worldCamera`, `sortingOrder`, `pixelPerfect`, `planeDistance`. |
| `CanvasGroup` | `alpha`, `interactable`, `blocksRaycasts`. |
| `LookAtConstraint`, `AimConstraint`, `ParentConstraint`, `PositionConstraint`, `RotationConstraint`, `ScaleConstraint` | `weight`, `constraintActive`, `AddSource`, `RemoveSource`, `SetSource`. |
| `Gradient` | `colorKeys`, `alphaKeys`, `Evaluate`, `mode`. |
| `ScriptableCullingParameters` | Struct med parametre for frasortering i renderingspipelinen. |

### Animation

| Type med wrapper | Bemærkninger |
| --- | --- |
| `Animator` | `runtimeAnimatorController`, `avatar`, `rootPosition`, `rootRotation`, `applyRootMotion`, `speed`, `updateMode`, `cullingMode`, `GetFloat`/`SetFloat`, `GetBool`/`SetBool`, `GetInteger`/`SetInteger`, `SetTrigger`, `ResetTrigger`, `IsInTransition`, `Play`, `CrossFade`, `GetCurrentAnimatorStateInfo`, `GetLayerWeight`, `SetLayerWeight`, `GetIKPosition`, `SetIKPosition`, `SetIKRotation`, `GetBoneTransform`. |
| `Animation` | Ældre animationskomponent (play, crossfade, IsPlaying). |
| `AnimationClip` | `name`, `length`, `frameRate`, `wrapMode`, `events`. |
| `AnimationCurve` | `keys`, `Evaluate`, `AddKey`, `MoveKey`. |
| `AnimationEvent` | `functionName`, `time`, `floatParameter`, `intParameter`, `stringParameter`. |
| `AnimationState` | Animationstilstand for det ældre animationssystem. |
| `AnimatorOverrideController`, `RuntimeAnimatorController` | Assets til Animator-controllere. Override-controlleren har en indekseringsegenskab, `this[clipName]`. |
| `AnimatorControllerParameter` | `name`, `type`, `defaultFloat`, `defaultInt`, `defaultBool`. |
| `Avatar`, `AvatarMask` | Humanoid avatar som asset og tilhørende maske. |
| `Motion` | Basistype for bevægelser i et Blend Tree. |

Structs som `AnimatorClipInfo`, `AnimatorStateInfo` og `AnimatorTransitionInfo` har også wrappere. Det er de værdityper, du får tilbage, når du slår oplysninger op på en Animator.

### Fysik

| Type med wrapper | Bemærkninger |
| --- | --- |
| `Rigidbody` | `mass`, `drag`, `angularDrag`, `useGravity`, `isKinematic`, `velocity`, `angularVelocity`, `position`, `rotation`, `AddForce`, `AddTorque`, `AddForceAtPosition`, `MovePosition`, `MoveRotation`, `Sleep`, `WakeUp`, `IsSleeping`. |
| `ArticulationBody` | Wrapper til artikulationslegemer i fysikmotoren med indstillinger for drev og led samt `linearVelocity` og `AddForce`. |
| `Collider`, `BoxCollider`, `SphereCollider`, `CapsuleCollider`, `MeshCollider`, `WheelCollider`, `TerrainCollider`, `CharacterController` | `enabled`, `isTrigger`, `material`, `sharedMaterial`, `bounds` og størrelsesfelter, der afhænger af typen (`size`, `radius`, `center` og `height`). |
| `CharacterJoint`, `ConfigurableJoint`, `FixedJoint`, `HingeJoint`, `SpringJoint`, `Joint` | Standardmedlemmer på led i fysiksimuleringen. Har `connectedBody`, `anchor`, `breakForce`, `xMotion`, `yMotion`, `zMotion` og et drev for hver akse. |
| `Collision`, `Collision2D` | Kollisionens datapakke med `relativeVelocity`, `contacts`, `impulse`, `gameObject`, `transform` og `rigidbody`. |
| `Cloth` | Komponent til simulering af stof. |
| `ConstantForce`, `ConstantForce2D` | Påfører en konstant kraft. |
| `PhysicsMaterial2D` | Materiale til 2D-fysik. |
| `PhysicsUpdateBehaviour2D` | Basistype for 2D-effektorer. |

### 2D-fysik

| Type med wrapper | Bemærkninger |
| --- | --- |
| `AnchoredJoint2D`, `Joint2D` | Basistyper for 2D-led. |
| `AreaEffector2D`, `BuoyancyEffector2D`, `Effector2D` | Effektorer, der påvirker objekter i et 2D-felt. |
| `BoxCollider2D`, `CapsuleCollider2D`, `CircleCollider2D`, `CompositeCollider2D`, `Collider2D` | 2D-collidere med `size`, `radius`, `edgeRadius`, `usedByComposite` og opslag af kontaktpunkter. |

### Lyd

| Type med wrapper | Bemærkninger |
| --- | --- |
| `AudioSource` | `clip`, `outputAudioMixerGroup`, `volume`, `pitch`, `mute`, `loop`, `priority`, `spatialBlend`, `dopplerLevel`, `rolloffMode`, `minDistance`, `maxDistance`, `Play`, `PlayOneShot`, `Stop`, `Pause`, `UnPause`, `isPlaying`, `time`, `timeSamples`. |
| `AudioListener` | `volume`, `pause`. |
| `AudioClip` | `length`, `samples`, `channels`, `frequency`, `loadState`, `GetData`, `SetData`. |
| `AudioReverbZone` | Forudindstilling for en rumklangszone. |
| `AudioBehaviour` | Basisklasse. |

### Partikler

Wrapperen til `ParticleSystem` har følgende indlejrede structs. `Burst`, `ColliderData`, `CollisionModule`, `ColorBySpeedModule`, `ColorOverLifetimeModule`, `CustomDataModule`, `EmissionModule`, `EmitParams`, `ExternalForcesModule`, `ForceOverLifetimeModule`, `InheritVelocityModule`, `LifetimeByEmitterSpeedModule`, `LightsModule`, `LimitVelocityOverLifetimeModule`, `SubEmittersModule`, `MinMaxGradient`, `NoiseModule`, `Particle`, `PlaybackState`, `RotationBySpeedModule`, `RotationOverLifetimeModule`, `ShapeModule`, `SizeBySpeedModule`, `SizeOverLifetimeModule`, `TextureSheetAnimationModule`, `TrailModule`, `Trails` og `VelocityOverLifetimeModule`. Hver struct svarer til Unity-modulet af samme navn og giver adgang til dets til- og fravalg samt animationskurver. Du finder alle medlemmerne på `_LUAINSTANCE_ScriptedParticleSystem`.

### Scener, assets og øvrige typer

| Type med wrapper | Bemærkninger |
| --- | --- |
| `Scene` | Struct til scener med `name`, `path`, `buildIndex`, `rootCount` og `GetRootGameObjects`. |
| `TextMesh` | Ældre 3D-tekstkomponent med `text`, `font`, `fontSize`, `color` og `alignment`. |
| `BillboardAsset` | Billboard til træer og impostors. |

## `UnityEngine.AI`

```lua
UnityEngineAI = require("UnityEngine.AI")
```

| Type med wrapper | Oversigt |
| --- | --- |
| `NavMesh` | Statiske funktioner til globale NavMesh-opslag. Omfatter `SamplePosition`, `Raycast`, `CalculatePath`, `FindClosestEdge`, `allAreas` og `GetAreaNames` samt funktioner til forbindelser (`IsLinkActive`, `SetLinkActive`, `IsLinkOccupied`, `IsLinkValid`, `GetLinkOwner` og `SetLinkOwner`). Du tilgår dem via `UnityEngineAI.NavMesh.*`. Se `_LUASTATIC_ScriptedNavMesh`. |
| `NavMeshAgent` | Agentkomponent med `destination`, `speed`, `angularSpeed`, `acceleration`, `stoppingDistance`, `SetDestination`, `ResetPath`, `Warp`, `isStopped`, `remainingDistance` og `pathStatus`. Se `_LUAINSTANCE_ScriptedNavMeshAgent`. |
| `NavMeshData` | Asset med et bagt NavMesh. |
| `NavMeshHit` | Den struct, som `SamplePosition` og `Raycast` returnerer, med `position`, `normal`, `distance`, `mask` og `hit`. |

## `UnityEngine.UI`

```lua
UI = require("UnityEngine.UI")
```

| Type med wrapper | Oversigt |
| --- | --- |
| `UIBehaviour` | Basisklasse for uGUI med `IsActive` og `IsDestroyed`. |
| `AnimationTriggers` | Samler triggernavnene for `Selectable` (`normalTrigger`, `highlightedTrigger`, `pressedTrigger`, `selectedTrigger` og `disabledTrigger`). |
| `BaseMeshEffect` | Basistype for brugerfladeeffekter, der ændrer meshes. |
| `BaseRaycaster` | Basistype for raycastere i brugerfladen. |
| `Button` | Hændelsen `onClick`, `interactable`, overgang og `OnSubmit`. Se `_LUAINSTANCE_ScriptedButton`. |
| `CanvasScaler` | `uiScaleMode`, `referenceResolution`, `screenMatchMode`, `matchWidthOrHeight`, `dynamicPixelsPerUnit`. |
| `Dropdown` | `value`, `options`, `captionText`, `captionImage`, `itemText`, `itemImage`, `template`, `onValueChanged`. |
| `FontData` | Struct til typografi med `font`, `fontSize`, `fontStyle` og `alignment`. |
| `Graphic` | Basistype for elementer, der kan renderes i brugerfladen. Har `color`, `material`, `raycastTarget`, `canvas`, `SetVerticesDirty` og `SetLayoutDirty`. |
| `GraphicRaycaster` | Raycaster til Canvas med `ignoreReversedGraphics` og `blockingObjects`. |
| `GridLayoutGroup` | `cellSize`, `spacing`, `startCorner`, `startAxis`, `constraint`, `constraintCount`, `childAlignment`. |
| `HorizontalLayoutGroup`, `VerticalLayoutGroup`, `HorizontalOrVerticalLayoutGroup`, `LayoutGroup` | `spacing`, `childAlignment`, `childForceExpandWidth`/Height, `childControlWidth`/Height. |
| `Image` | `sprite`, `color`, `type`, `fillMethod`, `fillAmount`, `preserveAspect`, `raycastTarget`. |
| `InputField` | `text`, `placeholder`, `characterLimit`, `contentType`, `lineType`, `onValueChanged`, `onEndEdit`, `ActivateInputField`, `DeactivateInputField`, `Select`. |
| `LayoutElement` | `preferredWidth`, `preferredHeight`, `minWidth`, `minHeight`, `flexibleWidth`, `flexibleHeight`, `ignoreLayout`. |
| `Mask` | `showMaskGraphic`, `IsRaycastLocationValid`. |
| `MaskableGraphic` | Flaget `maskable` for grafikelementer længere nede i hierarkiet. |
| `Outline`, `Shadow` | `effectColor`, `effectDistance`, `useGraphicAlpha`. |
| `Scrollbar` | `value`, `size`, `numberOfSteps`, `direction`, `onValueChanged`. |
| `Selectable` | Basistype for elementer, du kan vælge i brugerfladen. Har `interactable`, `targetGraphic`, `transition`, `colors`, `spriteState`, `animationTriggers`, `navigation` og `Select`. |
| `Slider` | `minValue`, `maxValue`, `value`, `wholeNumbers`, `direction`, `onValueChanged`. |
| `Text` | `text`, `font`, `fontSize`, `fontStyle`, `alignment`, `color`, `supportRichText`, `horizontalOverflow`, `verticalOverflow`, `resizeTextForBestFit`. |
| `Toggle` | `isOn`, `group`, `graphic`, `onValueChanged`. |
| `ToggleGroup` | `allowSwitchOff`, `NotifyToggleOn`, `AnyTogglesOn`, `ActiveToggles`, `SetAllTogglesOff`. |
