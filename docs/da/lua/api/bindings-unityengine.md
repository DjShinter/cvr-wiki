---
title: "UnityEngine-bindinger"
description: "Unity-typer, der er tilgængelige for Lua-scripts i ChilloutVR via modulerne UnityEngine, UnityEngine.AI og UnityEngine.UI."
tags: [lua, api, bindings, unity]
source: "ABI.Scripting.CVRSTL.Common.Modules.UnityEngineLuaModule (Assembly-CSharp.dll)"
sourceHash: "16facd4ab164"
---

Et Lua-script bruger disse tre moduler til det meste af sit arbejde i scenen. Med `require("UnityEngine")` indlæser scriptet de grundlæggende Unity-typer, herunder matematiske structs, GameObjects og typer til rendering, animation, fysik, lyd og partikler. Navigationstyperne er tilgængelige via `require("UnityEngine.AI")` og uGUI-komponenterne via `require("UnityEngine.UI")`. Medlemmerne har samme navne som i Unity, og et script kan som regel kun skrive til objekter i sit eget indhold.

[Bindingskataloget](./bindings) beskriver, hvordan wrapperne fungerer, og [Kontekst og tilladelser](./context-and-permissions) gennemgår adgangsreglerne. Fordi det nuværende spilbuild bruger Unity 6, giver wrapperne adgang til nyere Unity-medlemmer som `PhysicsMaterial` (der afløser `PhysicMaterial`), `transformHandle`, `GetEntityId` og `Time.timeAsRational`.

## `UnityEngine` [#unityengine]

```lua
UnityEngine = require("UnityEngine")
```

Da dette er det største modul, opsummerer hver tabelrække wrapperens vigtigste medlemmer. Hvis rækken henviser til en wrapperklasse, står den fulde medlemsliste i den pågældende klasse i spilbuildet.

### Structs til matematik og geometri [#core-math--geometry-structs]

Modulet stiller disse typer til rådighed som `_LUASTRUCT_Scripted<Name>`, og Lua overfører dem ved værdi. Modulet indeholder også konstruktører til dem, bl.a. `UnityEngine.NewVector3(x, y, z)` og `UnityEngine.NewQuaternion(...)`.

| Type med wrapper | Medlemmer |
| --- | --- |
| `Vector2` | `x` og `y` samt regneoperationer, prikprodukt, lineær interpolation og vektorlængde. Se `_LUASTRUCT_ScriptedVector2`. |
| `Vector2Int` | Todimensional vektor med heltalskoordinater. |
| `Vector3` | `x`, `y` og `z` samt det fulde sæt matematiske funktioner og egenskaber (`Cross`, `Dot`, `Lerp`, `Slerp`, `Project`, `Reflect`, `Distance`, `magnitude`, `normalized`). |
| `Vector3Int` | Tredimensional vektor med heltalskoordinater. |
| `Vector4` | `x`, `y`, `z` og `w` samt lineær interpolation, projektion, prikprodukt og afstand. |
| `Quaternion` | Komponenterne `x`, `y`, `z` og `w` samt `Euler`, `AngleAxis`, `LookRotation`, `Slerp`, `Inverse` og `RotateTowards`. |
| `Matrix4x4` | Grundlæggende operationer for matricer på 4 × 4. |
| `Color` | Kanalerne `r`, `g`, `b` og `a` samt `Lerp`, `HSVToRGB` og `RGBToHSV`. |
| `Color32` | Farvetype med én byte for hver kanal. |
| `Rect` | `x`, `y`, `width`, `height`, `Contains`, `Overlaps`. |
| `RectInt` | Rektangel med heltalskoordinater. |
| `RectOffset` | Margener langs venstre, højre, øverste og nederste kant. |
| `Bounds` | Afgrænsningsboks langs koordinatakserne med `center`, `extents`, `size`, `Contains`, `Encapsulate`, `Expand`, `Intersects` og `SqrDistance`. |
| `BoundsInt` | Afgrænsningsboks langs koordinatakserne, angivet med heltalskoordinater. |
| `BoneWeight` | Tupel med knoglevægte til skinning af et mesh. |
| `BoundingSphere` | Kuglens centrum og radius. |
| `RaycastHit`, `RaycastHit2D` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `textureCoord`. |
| `ContactPoint` | Oplysninger om et kontaktpunkt ved en kollision (`point`, `normal`, `separation`, `thisCollider` og `otherCollider`). |
| `ConstraintSource` | `sourceTransform`, `weight`. |
| `JointDrive`, `JointLimits`, `JointMotor`, `JointSpring`, `SoftJointLimit`, `SoftJointLimitSpring` | Structs med indstillinger for led i fysiksimuleringen. |
| `ArticulationDrive` | Indstillinger for drevet på et artikulationslegeme. |
| `SphericalHarmonicsL2` | Koefficienter for lysprober til omgivelseslys. |
| `WheelHit` | Data fra en hjulcolliders kontakt med underlaget. |
| `LayerMask` | Hjælpefunktioner til at arbejde med lagmasker som bitmasker. |

### Statiske hjælpefunktioner [#static-helpers]

De statiske funktioner er tilgængelige via modulets singleton, f.eks. som `UnityEngine.Mathf.Sin(x)`.

| Type med wrapper | Medlemmer |
| --- | --- |
| `Mathf` | Samtlige statiske medlemmer i Unitys `Mathf`, herunder `Sin`, `Cos`, `Lerp`, `Clamp`, `PerlinNoise` og `Approximately`. |
| `Time` | `time`, `deltaTime`, `fixedDeltaTime`, `timeScale`, `frameCount`. |
| `Random` | `value`, `Range`, `insideUnitSphere`, `onUnitSphere`, `rotation`. |
| `Physics` | `Raycast`, `SphereCast`, `BoxCast`, `OverlapSphere`, `CheckSphere` og `gravity`. Se `_LUAINSTANCE_ScriptedPhysics`. |
| `Graphics` | Hjælpefunktioner til blit-kopiering og tegning. |
| `ColorUtility` | `TryParseHtmlString`, `ToHtmlStringRGB`. |
| `AnimatorUtility` | Funktioner til at optimere humanoide transformer og ophæve optimeringen igen. |
| `AudioRenderer`, `AudioSettings` | Indstillinger for lydafspilning. |
| `RenderSettings` | Indstillinger for skybox, omgivelseslys og tåge. |
| `Compass` | Kompas til mobile enheder, som også er tilgængeligt på computere, hvor det dog muligvis ikke har nogen virkning. |

### GameObject-hierarki, komponenter og transformer [#gameobject-tree-components-transforms]

| Type med wrapper | Medlemmer (oversigt) |
| --- | --- |
| `UnityEngine.Object` | Basistype, som alle Unity-objekter har til fælles, med `name`, `GetInstanceID`, `ToString`, `Destroy`, `DestroyImmediate` (underlagt adgangskontrol) og lighedssammenligning. |
| `GameObject` | `name`, `tag`, `layer`, `activeSelf`, `activeInHierarchy`, `transform`, `SetActive`, `AddComponent(typeName)`, `GetComponent(typeName)`, `GetComponentInChildren`, `GetComponents` og `TryGetComponent`. Opslag går gennem de fælles [funktioner til komponentopslag](./bindings#component-helpers). |
| `Transform` | `position`, `localPosition`, `rotation`, `localRotation`, `eulerAngles`, `localScale`, `parent`, `forward`, `up`, `right`, `Translate`, `Rotate`, `LookAt` og `Find` samt mulighed for at gennemløbe underobjekterne og bruge `DetachChildren`, `SetParent`, `SetSiblingIndex`, `InverseTransformPoint` og `TransformDirection`. Se `_LUAINSTANCE_ScriptedTransform`. |
| `RectTransform` | Udvider Transform med `anchoredPosition`, `sizeDelta`, `pivot`, `anchorMin`, `anchorMax`, `offsetMin`, `offsetMax`, `GetWorldCorners` og `GetLocalCorners`. Se `_LUAINSTANCE_ScriptedRectTransform`. |
| `Component`, `Behaviour`, `MonoBehaviour`, `ScriptableObject`, `StateMachineBehaviour`, `TrackedReference` | Basisklassernes medlemmer, især `gameObject`, `transform`, `enabled` og lighedssammenligning. |

### Rendering og mesh [#rendering--mesh]

| Type med wrapper | Bemærkninger |
| --- | --- |
| `Renderer`, `MeshRenderer`, `SkinnedMeshRenderer`, `BillboardRenderer`, `CanvasRenderer` | `enabled`, `material`, `sharedMaterial`, `materials`, `bounds`, `sortingLayer`, `sortingOrder`, `receiveShadows` og `shadowCastingMode`. Et script udskifter materialet ved at skrive til `material`, hvilket kun er tilladt i adgangsområdet `SELF`. Se `_LUAINSTANCE_ScriptedMeshRenderer` og `_LUAINSTANCE_ScriptedSkinnedMeshRenderer`. |
| `Mesh` | `vertices`, `normals`, `tangents`, `uv`, `uv2`…`uv8`, `colors`, `triangles`, `bounds`, `bindposes`, `boneWeights`, `blendShapeCount`, `GetBlendShapeName`, `SetVertices`, `SetTriangles`, `RecalculateNormals`, `RecalculateBounds` og `Clear`. Se `_LUAINSTANCE_ScriptedMesh`. |
| `MeshFilter` | `mesh`, `sharedMesh`. |
| `Material` | `color`, `mainTexture`, `mainTextureOffset`, `mainTextureScale`, `shader`, `SetColor`, `SetFloat`, `SetInt`, `SetVector`, `SetMatrix`, `SetTexture`, `GetColor`, `GetFloat`, `GetVector`, `HasProperty`, `EnableKeyword`, `DisableKeyword`. |
| `Texture`, `Texture2D`, `Texture3D`, `RenderTexture`, `Cubemap`, `CubemapArray`, `GraphicsTexture` | Teksturtyper med grundlæggende egenskaber som `width`, `height`, `format`, `filterMode` og `wrapMode`. Det nuværende spilbuild tilføjer `GraphicsTexture` (`UnityEngine.Rendering.GraphicsTexture`). Typen `Texture2D` har desuden `SetPixel`, `SetPixels`, `GetPixel`, `Apply`, `EncodeToPNG`, `EncodeToJPG` og `LoadImage`. |
| `Shader` | `Find(name)`, `isSupported`, `passCount`, `renderQueue`. |
| `Camera` | Den fulde oversigt står i `_LUAINSTANCE_ScriptedCamera` og omfatter bl.a. `fieldOfView`, `nearClipPlane`, `farClipPlane`, `orthographic`, `orthographicSize`, `clearFlags`, `backgroundColor`, `cullingMask`, `targetTexture`, `Render`, `ScreenPointToRay`, `WorldToScreenPoint`, `ScreenToWorldPoint` og `ViewportToWorldPoint` samt en række skrivebeskyttede egenskaber for renderingspipelinen. |
| `Canvas` | `renderMode`, `worldCamera`, `sortingOrder`, `pixelPerfect`, `planeDistance`. |
| `CanvasGroup` | `alpha`, `interactable`, `blocksRaycasts`. |
| `LookAtConstraint`, `AimConstraint`, `ParentConstraint`, `PositionConstraint`, `RotationConstraint`, `ScaleConstraint` | `weight`, `constraintActive`, `AddSource`, `RemoveSource`, `SetSource`. |
| `Gradient` | `colorKeys`, `alphaKeys`, `Evaluate`, `mode`. |
| `ScriptableCullingParameters` | Struct med parametre, der styrer frasorteringen i renderingspipelinen. |

### Animation [#animation]

| Type med wrapper | Bemærkninger |
| --- | --- |
| `Animator` | `runtimeAnimatorController`, `avatar`, `rootPosition`, `rootRotation`, `applyRootMotion`, `speed`, `updateMode`, `cullingMode`, `GetFloat`/`SetFloat`, `GetBool`/`SetBool`, `GetInteger`/`SetInteger`, `SetTrigger`, `ResetTrigger`, `IsInTransition`, `Play`, `CrossFade`, `GetCurrentAnimatorStateInfo`, `GetLayerWeight`, `SetLayerWeight`, `GetIKPosition`, `SetIKPosition`, `SetIKRotation`, `GetBoneTransform`. |
| `Animation` | Komponent fra det ældre animationssystem med afspilning, bløde overgange og IsPlaying til at kontrollere, om en animation kører. |
| `AnimationClip` | `name`, `length`, `frameRate`, `wrapMode`, `events`. |
| `AnimationCurve` | `keys`, `Evaluate`, `AddKey`, `MoveKey`. |
| `AnimationEvent` | `functionName`, `time`, `floatParameter`, `intParameter`, `stringParameter`. |
| `AnimationState` | En animationstilstand fra det ældre animationssystem. |
| `AnimatorOverrideController`, `RuntimeAnimatorController` | Assets af typen Animator Controller. På controlleren til erstatningsklip fungerer `this[clipName]` som indeksopslag efter klipnavn. |
| `AnimatorControllerParameter` | `name`, `type`, `defaultFloat`, `defaultInt`, `defaultBool`. |
| `Avatar`, `AvatarMask` | Asset til den humanoide avatar samt avatarmasken. |
| `Motion` | Basistypen for en bevægelse i et Blend Tree. |

Også de værdityper, som Animator returnerer ved opslag, har wrappere, nemlig `AnimatorClipInfo`, `AnimatorStateInfo` og `AnimatorTransitionInfo`.

### Fysik [#physics]

| Type med wrapper | Bemærkninger |
| --- | --- |
| `Rigidbody` | `mass`, `drag`, `angularDrag`, `useGravity`, `isKinematic`, `velocity`, `angularVelocity`, `position`, `rotation`, `AddForce`, `AddTorque`, `AddForceAtPosition`, `MovePosition`, `MoveRotation`, `Sleep`, `WakeUp`, `IsSleeping`. |
| `ArticulationBody` | Wrapper til artikulationslegemer i PhysX med indstillinger for drev og led samt `linearVelocity` og `AddForce`. |
| `Collider`, `BoxCollider`, `SphereCollider`, `CapsuleCollider`, `MeshCollider`, `WheelCollider`, `TerrainCollider`, `CharacterController` | `enabled`, `isTrigger`, `material`, `sharedMaterial` og `bounds` samt felter for den enkelte types dimensioner (`size`, `radius`, `center` og `height`). |
| `CharacterJoint`, `ConfigurableJoint`, `FixedJoint`, `HingeJoint`, `SpringJoint`, `Joint` | Almindelige medlemmer for led i fysiksimuleringen, herunder `connectedBody`, `anchor`, `breakForce`, `xMotion`, `yMotion`, `zMotion` og drev for hver akse. |
| `Collision`, `Collision2D` | Kollisionsdata med `relativeVelocity`, `contacts`, `impulse`, `gameObject`, `transform` og `rigidbody`. |
| `Cloth` | Komponenten, der simulerer stof. |
| `ConstantForce`, `ConstantForce2D` | Komponenter, der påfører en konstant kraft. |
| `PhysicsMaterial2D` | Fysikmateriale til 2D-fysik. |
| `PhysicsUpdateBehaviour2D` | Fælles basistype for 2D-effektorer. |

### 2D-fysik [#physics-2d]

| Type med wrapper | Bemærkninger |
| --- | --- |
| `AnchoredJoint2D`, `Joint2D` | Basistyper for led i 2D-fysik. |
| `AreaEffector2D`, `BuoyancyEffector2D`, `Effector2D` | Effektorer til felter i 2D-fysik. |
| `BoxCollider2D`, `CapsuleCollider2D`, `CircleCollider2D`, `CompositeCollider2D`, `Collider2D` | 2D-collidere med `size`, `radius`, `edgeRadius` og `usedByComposite` samt funktioner til at finde kontakter. |

### Lyd [#audio]

| Type med wrapper | Bemærkninger |
| --- | --- |
| `AudioSource` | `clip`, `outputAudioMixerGroup`, `volume`, `pitch`, `mute`, `loop`, `priority`, `spatialBlend`, `dopplerLevel`, `rolloffMode`, `minDistance`, `maxDistance`, `Play`, `PlayOneShot`, `Stop`, `Pause`, `UnPause`, `isPlaying`, `time`, `timeSamples`. |
| `AudioListener` | `volume`, `pause`. |
| `AudioClip` | `length`, `samples`, `channels`, `frequency`, `loadState`, `GetData`, `SetData`. |
| `AudioReverbZone` | Rumklangsforudindstilling for en zone. |
| `AudioBehaviour` | Basisklasse for lydkomponenter. |

### Partikler [#particles]

Til wrapperen for `ParticleSystem` hører de indlejrede structs `Burst`, `ColliderData`, `CollisionModule`, `ColorBySpeedModule`, `ColorOverLifetimeModule`, `CustomDataModule`, `EmissionModule`, `EmitParams`, `ExternalForcesModule`, `ForceOverLifetimeModule`, `InheritVelocityModule`, `LifetimeByEmitterSpeedModule`, `LightsModule`, `LimitVelocityOverLifetimeModule`, `SubEmittersModule`, `MinMaxGradient`, `NoiseModule`, `Particle`, `PlaybackState`, `RotationBySpeedModule`, `RotationOverLifetimeModule`, `ShapeModule`, `SizeBySpeedModule`, `SizeOverLifetimeModule`, `TextureSheetAnimationModule`, `TrailModule`, `Trails` og `VelocityOverLifetimeModule`. Hver struct svarer til modulet af samme navn i Unity og giver adgang til både afkrydsningsfelterne og animationskurverne for modulet. Den fulde medlemsliste står i `_LUAINSTANCE_ScriptedParticleSystem`.

### Scener, assets og øvrige typer [#misc--scene--assets]

| Type med wrapper | Bemærkninger |
| --- | --- |
| `Scene` | Struct, der repræsenterer en scene med `name`, `path`, `buildIndex`, `rootCount` og `GetRootGameObjects`. |
| `TextMesh` | Komponent til 3D-tekst fra det ældre tekstsystem med `text`, `font`, `fontSize`, `color` og `alignment`. |
| `BillboardAsset` | Billboard til træer og impostors i scenen. |

## `UnityEngine.AI` [#unityengineai]

```lua
UnityEngineAI = require("UnityEngine.AI")
```

| Type med wrapper | Oversigt |
| --- | --- |
| `NavMesh` | Statiske medlemmer til globale NavMesh-opslag, herunder `SamplePosition`, `Raycast`, `CalculatePath`, `FindClosestEdge`, `allAreas` og `GetAreaNames` samt hjælpefunktioner til forbindelser (`IsLinkActive`, `SetLinkActive`, `IsLinkOccupied`, `IsLinkValid`, `GetLinkOwner` og `SetLinkOwner`). Medlemmerne er tilgængelige via `UnityEngineAI.NavMesh.*`. Se `_LUASTATIC_ScriptedNavMesh`. |
| `NavMeshAgent` | Komponent til en navigationsagent med `destination`, `speed`, `angularSpeed`, `acceleration`, `stoppingDistance`, `SetDestination`, `ResetPath`, `Warp`, `isStopped`, `remainingDistance` og `pathStatus`. Se `_LUAINSTANCE_ScriptedNavMeshAgent`. |
| `NavMeshData` | Asset, der indeholder data fra bagning af et NavMesh. |
| `NavMeshHit` | Resultat fra `SamplePosition` eller `Raycast` i en struct med `position`, `normal`, `distance`, `mask` og `hit`. |

## `UnityEngine.UI` [#unityengineui]

```lua
UI = require("UnityEngine.UI")
```

| Type med wrapper | Oversigt |
| --- | --- |
| `UIBehaviour` | uGUI's basisklasse med `IsActive` og `IsDestroyed`. |
| `AnimationTriggers` | Samling af triggernavne for `Selectable` (`normalTrigger`, `highlightedTrigger`, `pressedTrigger`, `selectedTrigger` og `disabledTrigger`). |
| `BaseMeshEffect` | Basistype for effekter, der ændrer et mesh i brugerfladen. |
| `BaseRaycaster` | Basistype for komponenter, der udfører raycasts i brugerfladen. |
| `Button` | Hændelsen `onClick`, egenskaben `interactable`, indstillingen for overgange og metoden `OnSubmit`. Se `_LUAINSTANCE_ScriptedButton`. |
| `CanvasScaler` | `uiScaleMode`, `referenceResolution`, `screenMatchMode`, `matchWidthOrHeight`, `dynamicPixelsPerUnit`. |
| `Dropdown` | `value`, `options`, `captionText`, `captionImage`, `itemText`, `itemImage`, `template`, `onValueChanged`. |
| `FontData` | Struct med tekstens typografiske indstillinger `font`, `fontSize`, `fontStyle` og `alignment`. |
| `Graphic` | Fælles basistype for elementer, som brugerfladen kan rendere, med `color`, `material`, `raycastTarget`, `canvas`, `SetVerticesDirty` og `SetLayoutDirty`. |
| `GraphicRaycaster` | Udfører raycasts på et Canvas og har egenskaberne `ignoreReversedGraphics` og `blockingObjects`. |
| `GridLayoutGroup` | `cellSize`, `spacing`, `startCorner`, `startAxis`, `constraint`, `constraintCount`, `childAlignment`. |
| `HorizontalLayoutGroup`, `VerticalLayoutGroup`, `HorizontalOrVerticalLayoutGroup`, `LayoutGroup` | `spacing`, `childAlignment`, `childForceExpandWidth`/Height, `childControlWidth`/Height. |
| `Image` | `sprite`, `color`, `type`, `fillMethod`, `fillAmount`, `preserveAspect`, `raycastTarget`. |
| `InputField` | `text`, `placeholder`, `characterLimit`, `contentType`, `lineType`, `onValueChanged`, `onEndEdit`, `ActivateInputField`, `DeactivateInputField`, `Select`. |
| `LayoutElement` | `preferredWidth`, `preferredHeight`, `minWidth`, `minHeight`, `flexibleWidth`, `flexibleHeight`, `ignoreLayout`. |
| `Mask` | `showMaskGraphic`, `IsRaycastLocationValid`. |
| `MaskableGraphic` | Flaget `maskable` til grafikelementer på underobjekter. |
| `Outline`, `Shadow` | `effectColor`, `effectDistance`, `useGraphicAlpha`. |
| `Scrollbar` | `value`, `size`, `numberOfSteps`, `direction`, `onValueChanged`. |
| `Selectable` | Basistype for brugerfladens valgbare elementer med `interactable`, `targetGraphic`, `transition`, `colors`, `spriteState`, `animationTriggers`, `navigation` og `Select`. |
| `Slider` | `minValue`, `maxValue`, `value`, `wholeNumbers`, `direction`, `onValueChanged`. |
| `Text` | `text`, `font`, `fontSize`, `fontStyle`, `alignment`, `color`, `supportRichText`, `horizontalOverflow`, `verticalOverflow`, `resizeTextForBestFit`. |
| `Toggle` | `isOn`, `group`, `graphic`, `onValueChanged`. |
| `ToggleGroup` | `allowSwitchOff`, `NotifyToggleOn`, `AnyTogglesOn`, `ActiveToggles`, `SetAllTogglesOff`. |
