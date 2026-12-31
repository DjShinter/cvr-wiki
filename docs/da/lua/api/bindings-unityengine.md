---
title: "UnityEngine-bindinger"
description: "Unity-typer, som Lua i ChilloutVR har adgang til via modulerne UnityEngine, UnityEngine.AI og UnityEngine.UI."
tags: [lua, api, bindings, unity]
source: "ABI.Scripting.CVRSTL.Common.Modules.UnityEngineLuaModule (Assembly-CSharp.dll)"
sourceHash: "b7b9d572684d"
---

Et script arbejder med scenen primært gennem disse tre moduler. `require("UnityEngine")` giver adgang til Unitys grundlæggende typer (matematiske structs, GameObjects, rendering, animation, fysik, lyd og partikler), `require("UnityEngine.AI")` til navigationstyperne og `require("UnityEngine.UI")` til uGUI-komponenterne. Medlemmerne har samme navne som i Unity, så deres funktion er beskrevet i Unitys egen dokumentation. Scriptet kan læse medlemmer på alle objekter, det har adgang til, men skrivemetoder og de fleste metoder, der ændrer noget, virker kun på objekter i dit eget indhold ([Kontekst og tilladelser](./context-and-permissions#reading-and-changing-objects) beskriver undtagelserne).

Kun en del af hver Unity-type er tilgængelig. Tabellerne viser de medlemmer, de fleste scripts har brug for, uden at gennemgå alle overbelastninger. Hvis scriptet bruger et medlem, der ikke er tilgængeligt, opstår der en fejl. Spillet kører på Unity 6, så Lua bruger navne fra Unity 6 som `Rigidbody.linearVelocity`, `linearDamping` og `angularDamping` (de gamle navne `velocity`, `drag` og `angularDrag` virker stadig som aliaser) samt nyere medlemmer som `GetEntityId` og `Time.timeAsRational`. [Bindingskataloget](./bindings) forklarer, hvordan værdier, operatorer og konstruktører fungerer, og [Kontekst og tilladelser](./context-and-permissions) gennemgår adgangsreglerne.

## `UnityEngine` [#unityengine]

```lua
UnityEngine = require("UnityEngine")
```

Dette er det største modul, så hver række i tabellerne opsummerer en type uden at opregne alle medlemmer. Fire typer virker kun i verdensscripts, nemlig `Mesh`, `MeshFilter`, `CharacterController` og `RenderSettings`. Enhver brug af dem i et avatar- eller propscript medfører en fejl.

### Grundlæggende matematik og geometri (structs) [#core-math--geometry-structs]

Disse typer er værdityper, så scriptet får en kopi af værdien ved læsning. Opret dem ved at kalde typen som i `UnityEngine.Vector3(x, y, z)` eller med den tilsvarende funktion, f.eks. `UnityEngine.NewVector3(x, y, z)` og `UnityEngine.NewQuaternion(x, y, z, w)`.

| Type | Medlemmer |
| --- | --- |
| `Vector2` | `x`, `y` samt regneoperationer, prikprodukt, lineær interpolation og vektorlængde. |
| `Vector2Int` | Todimensional vektor med heltalskoordinater. |
| `Vector3` | `x`, `y`, `z` samt alle matematiske medlemmer (`Cross`, `Dot`, `Lerp`, `Slerp`, `Project`, `Reflect`, `Distance`, `magnitude`, `normalized`). |
| `Vector3Int` | Tredimensional vektor med heltalskoordinater. |
| `Vector4` | `x`, `y`, `z`, `w` samt lineær interpolation, projektion, prikprodukt og afstand. |
| `Quaternion` | `x`, `y`, `z`, `w` samt `Euler`, `AngleAxis`, `LookRotation`, `Slerp`, `Inverse`, `RotateTowards`. |
| `Matrix4x4` | Grundlæggende operationer for 4x4-matricer. |
| `Color` | `r`, `g`, `b`, `a` samt `Lerp`, `HSVToRGB`, `RGBToHSV`. |
| `Color32` | Farve med én byte pr. kanal. |
| `Rect` | `x`, `y`, `width`, `height`, `Contains`, `Overlaps`. |
| `RectInt` | Rektangel med heltalskoordinater. |
| `RectOffset` | Margener til venstre, højre, foroven og forneden. |
| `Bounds` | Afgrænsningsboks langs koordinatakserne med `center`, `extents`, `size`, `Contains`, `Encapsulate`, `Expand`, `Intersects` og `SqrDistance`. |
| `BoundsInt` | Afgrænsningsboks langs koordinatakserne med heltalskoordinater (AABB). |
| `BoneWeight` | Tupel med knoglevægte til skinning af et mesh. |
| `BoundingSphere` | Centrum og radius. |
| `RaycastHit`, `RaycastHit2D` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `textureCoord`. |
| `ContactPoint` | Kontaktpunkt ved en kollision (`point`, `normal`, `separation`, `thisCollider`, `otherCollider`). |
| `ConstraintSource` | `sourceTransform`, `weight`. |
| `JointDrive`, `JointLimits`, `JointMotor`, `JointSpring`, `SoftJointLimit`, `SoftJointLimitSpring` | Structs med parametre for led i fysiksimuleringen. |
| `ArticulationDrive` | Drevparametre for artikulationslegemer. |
| `SphericalHarmonicsL2` | Koefficienter for lysprober til omgivelseslys. |
| `WheelHit` | Data om en hjulcolliders kontakt med underlaget. |
| `LayerMask` | Hjælpefunktioner til at arbejde med lagmasker som bitmasker. |

### Statiske hjælpefunktioner [#static-helpers]

Disse medlemmer er tilgængelige via modulets singleton, f.eks. `UnityEngine.Mathf.Sin(x)`.

| Type | Medlemmer |
| --- | --- |
| `Mathf` | Alle statiske medlemmer i Unitys `Mathf`, herunder `Sin`, `Cos`, `Lerp`, `Clamp`, `PerlinNoise` og `Approximately`. |
| `Time` | `time`, `deltaTime`, `fixedDeltaTime`, `timeScale`, `frameCount`. |
| `Random` | `value`, `Range`, `insideUnitSphere`, `onUnitSphere`, `rotation`. |
| `Physics` | `Raycast`, `SphereCast`, `BoxCast`, `Linecast`, `OverlapSphere`, `CheckSphere`, `gravity`, `AllLayers`. `IgnoreLayerCollision` virker kun i verdensscripts. Ved et kald med position og retning tager `Raycast` argumenterne `(origin, direction, maxDistance, layerMask, queryTriggerInteraction)` og returnerer et flag, der angiver, om strålen ramte noget, samt objektet `RaycastHit`. |
| `Graphics` | Hjælpefunktioner til blit-kopiering og tegning. |
| `ColorUtility` | `TryParseHtmlString`, `ToHtmlStringRGB`. |
| `AnimatorUtility` | Optimerer humanoide transformer eller ophæver optimeringen. |
| `AudioRenderer`, `AudioSettings` | Afspilningsindstillinger. |
| `RenderSettings` | Kun til verdensscripts. `skybox`, omgivelseslys (`ambientLight`, `ambientMode` og relaterede medlemmer) samt tåge (`fog`, `fogColor`, `fogDensity` og relaterede medlemmer). |
| `Compass` | Kompas til mobile enheder. Det er tilgængeligt, men har muligvis ingen virkning på computere. |

### GameObject-hierarki, komponenter og transformer [#gameobject-tree-components-transforms]

| Type | Medlemmer (oversigt) |
| --- | --- |
| `UnityEngine.Object` | Basistype for alle Unity-objekter med `name`, `GetInstanceID`, `GetEntityId`, `ToString` og lighedssammenligning. `Destroy` er ikke tilgængelig, så skjul i stedet objekter med `SetActive(false)`. |
| `GameObject` | `name`, `tag`, `layer`, `activeSelf`, `activeInHierarchy`, `transform`, `SetActive`, `GetComponent(typeName)`, `GetComponentInChildren`, `GetComponents`, `TryGetComponent`. `AddComponent` er ikke tilgængelig. Komponentopslag tager et typenavn, se [funktioner til komponentopslag](./bindings#component-helpers). `UnityEngine.GameObject(name)` opretter et objekt. `Instantiate` og `CreatePrimitive` virker kun i verdensscripts. |
| `Transform` | `position`, `localPosition`, `rotation`, `localRotation`, `eulerAngles`, `localEulerAngles`, `localScale`, `lossyScale`, `parent`, `root`, `forward`, `up`, `right`, `Translate`, `Rotate`, `LookAt`, `Find`, `childCount`, `GetChild`, `SetParent`, `IsChildOf`, `GetSiblingIndex`, `SetSiblingIndex`, `TransformPoint`, `InverseTransformPoint`, `TransformDirection`, `InverseTransformDirection`. |
| `RectTransform` | Tilføjer `anchoredPosition`, `anchoredPosition3D`, `sizeDelta`, `pivot`, `anchorMin`, `anchorMax`, `offsetMin`, `offsetMax`. |
| `Component`, `Behaviour`, `MonoBehaviour`, `ScriptableObject`, `StateMachineBehaviour`, `TrackedReference` | Basisklassernes medlemmer, primært `gameObject`, `transform`, `enabled` og lighedssammenligning. |

### Rendering og mesh [#rendering--mesh]

| Type | Bemærkninger |
| --- | --- |
| `Renderer`, `MeshRenderer`, `SkinnedMeshRenderer`, `BillboardRenderer`, `CanvasRenderer` | `enabled`, `material`, `sharedMaterial`, `materials`, `sharedMaterials`, `bounds`, `sortingLayerName`, `sortingLayerID`, `sortingOrder`, `receiveShadows`, `shadowCastingMode`. `SkinnedMeshRenderer` tilføjer `GetBlendShapeWeight`, `SetBlendShapeWeight`, `rootBone` og `bones`. Ændring af et materiale virker kun på renderere i dit eget indhold. |
| `Mesh` | Kun til verdensscripts. `vertices`, `normals`, `tangents`, `uv` til `uv8`, `colors`, `triangles`, `bounds`, `bindposes`, `boneWeights`, `blendShapeCount`, `GetBlendShapeName`, `SetVertices`, `SetTriangles`, `RecalculateNormals`, `RecalculateBounds`, `Clear`. Opret et mesh med `UnityEngine.Mesh()`. Eksemplet [Meshgenerering under kørsel](../examples/runtime-mesh-gen) bygger en terning. |
| `MeshFilter` | Kun til verdensscripts. `mesh`. |
| `Material` | `color`, `mainTexture`, `mainTextureOffset`, `mainTextureScale`, `shader`, `renderQueue`, `SetColor`, `SetFloat`, `SetInteger`, `SetVector`, `SetMatrix`, `SetTexture`, `GetColor`, `GetFloat`, `GetInteger`, `GetVector`, `HasProperty`, `EnableKeyword`, `DisableKeyword`. Materialer kan ikke oprettes fra Lua. |
| `Texture`, `Texture2D`, `Texture3D`, `RenderTexture`, `Cubemap`, `CubemapArray`, `GraphicsTexture` | `width`, `height`, `format`, `filterMode`, `wrapMode`. `Texture2D` tilføjer `SetPixel`, `SetPixels`, `GetPixel`, `GetPixels`, `ReadPixels` og `Apply`. Kun `Cubemap` og `CubemapArray` kan oprettes fra Lua. |
| `Shader` | `Find(name)`, `isSupported`, `passCount`, `renderQueue`. |
| `Camera` | `fieldOfView`, `nearClipPlane`, `farClipPlane`, `orthographic`, `orthographicSize`, `clearFlags`, `backgroundColor`, `cullingMask`, `targetTexture`, `Render`, `ScreenPointToRay`, `WorldToScreenPoint`, `ScreenToWorldPoint`, `ViewportToWorldPoint` samt mange skrivebeskyttede renderingsegenskaber. `GetSkyboxMaterial` virker kun i verdensscripts. |
| `Canvas` | `renderMode`, `worldCamera`, `sortingOrder`, `pixelPerfect`, `planeDistance`. |
| `CanvasGroup` | `alpha`, `interactable`, `blocksRaycasts`. |
| `LookAtConstraint`, `AimConstraint`, `ParentConstraint`, `PositionConstraint`, `RotationConstraint`, `ScaleConstraint` | `weight`, `constraintActive`, `AddSource`, `RemoveSource`. |
| `Gradient` | `colorKeys`, `alphaKeys`, `Evaluate`, `mode`. |
| `ScriptableCullingParameters` | Struct med parametre til frasortering i renderingspipelinen. |

### Animation [#animation]

| Type | Bemærkninger |
| --- | --- |
| `Animator` | `runtimeAnimatorController`, `avatar`, `rootPosition`, `rootRotation`, `applyRootMotion`, `speed`, `updateMode`, `cullingMode`, `GetFloat`/`SetFloat`, `GetBool`/`SetBool`, `GetInteger`/`SetInteger`, `SetTrigger`, `ResetTrigger`, `IsInTransition`, `Play`, `CrossFade`, `GetCurrentAnimatorStateInfo`, `GetLayerWeight`, `SetLayerWeight`, `GetIKPosition`, `SetIKPosition`, `SetIKRotation`, `GetBoneTransform`. |
| `Animation` | Komponent fra det ældre animationssystem (afspilning, bløde overgange og IsPlaying). |
| `AnimationClip` | `name`, `length`, `frameRate`, `wrapMode`, `events`. |
| `AnimationCurve` | `keys`, `Evaluate`, `AddKey`, `MoveKey`. |
| `AnimationEvent` | `functionName`, `time`, `floatParameter`, `intParameter`, `stringParameter`. |
| `AnimationState` | Animationstilstand fra det ældre animationssystem. |
| `AnimatorOverrideController`, `RuntimeAnimatorController` | Animator Controller-assets. Controlleren til erstatningsklip har indeksopslaget `this[clipName]`. |
| `AnimatorControllerParameter` | `name`, `type`, `defaultFloat`, `defaultInt`, `defaultBool`. |
| `Avatar`, `AvatarMask` | Asset til det humanoide rig samt avatarmaske. |
| `Motion` | Basistype for bevægelse i et Blend Tree. |

Structs som `AnimatorClipInfo`, `AnimatorStateInfo` og `AnimatorTransitionInfo` har også wrappere. Det er de værdityper, som Animator returnerer ved opslag.

### Fysik [#physics]

| Type | Bemærkninger |
| --- | --- |
| `Rigidbody` | `mass`, `linearDamping`, `angularDamping`, `useGravity`, `isKinematic`, `linearVelocity`, `angularVelocity`, `position`, `rotation`, `AddForce`, `AddTorque`, `AddForceAtPosition`, `MovePosition`, `MoveRotation`, `Sleep`, `WakeUp`, `IsSleeping`. |
| `ArticulationBody` | Artikulationslegeme med indstillinger for drev og led, `linearVelocity` og `AddForce`. |
| `Collider`, `BoxCollider`, `SphereCollider`, `CapsuleCollider`, `MeshCollider`, `WheelCollider`, `TerrainCollider`, `CharacterController` | `enabled`, `isTrigger`, `material`, `sharedMaterial`, `bounds` samt typespecifikke dimensionsfelter (`size`, `radius`, `center`, `height`). `CharacterController` virker kun i verdensscripts. |
| `CharacterJoint`, `ConfigurableJoint`, `FixedJoint`, `HingeJoint`, `SpringJoint`, `Joint` | Standardmedlemmer for led i fysiksimuleringen, herunder `connectedBody`, `anchor`, `breakForce`, `xMotion`, `yMotion`, `zMotion` og drev pr. akse. |
| `Collision`, `Collision2D` | Kollisionsdata med `relativeVelocity`, `contacts`, `impulse`, `gameObject`, `transform`, `rigidbody`. |
| `Cloth` | Komponent til simulering af stof. |
| `ConstantForce`, `ConstantForce2D` | Påfører en konstant kraft. |
| `PhysicsMaterial2D` | Fysikmateriale til 2D-fysik. |
| `PhysicsUpdateBehaviour2D` | Basistype for 2D-effektorer. |

### 2D-fysik [#physics-2d]

| Type | Bemærkninger |
| --- | --- |
| `AnchoredJoint2D`, `Joint2D` | Basistyper for led i 2D-fysik. |
| `AreaEffector2D`, `BuoyancyEffector2D`, `Effector2D` | Effektorer til felter i 2D-fysik. |
| `BoxCollider2D`, `CapsuleCollider2D`, `CircleCollider2D`, `CompositeCollider2D`, `Collider2D` | 2D-collidere med `size`, `radius`, `edgeRadius` og funktioner til at finde kontakter. |

### Lyd [#audio]

| Type | Bemærkninger |
| --- | --- |
| `AudioSource` | `clip`, `outputAudioMixerGroup`, `volume`, `pitch`, `mute`, `loop`, `priority`, `spatialBlend`, `dopplerLevel`, `rolloffMode`, `minDistance`, `maxDistance`, `Play`, `PlayOneShot`, `Stop`, `Pause`, `UnPause`, `isPlaying`, `time`, `timeSamples`. |
| `AudioListener` | Selve komponenten (`enabled`, `velocityUpdateMode`). Den globale lydstyrke for Audio Listener er ikke tilgængelig. |
| `AudioClip` | `length`, `samples`, `channels`, `frequency`, `loadState`, `GetData`. |
| `AudioReverbZone` | Forudindstilling for en zones rumklang. |
| `AudioBehaviour` | Basisklasse. |

### Partikler [#particles]

Til `ParticleSystem` hører modultyperne `Burst`, `ColliderData`, `CollisionModule`, `ColorBySpeedModule`, `ColorOverLifetimeModule`, `CustomDataModule`, `EmissionModule`, `EmitParams`, `ExternalForcesModule`, `ForceOverLifetimeModule`, `InheritVelocityModule`, `LifetimeByEmitterSpeedModule`, `LightsModule`, `LimitVelocityOverLifetimeModule`, `SubEmittersModule`, `MinMaxGradient`, `NoiseModule`, `Particle`, `PlaybackState`, `RotationBySpeedModule`, `RotationOverLifetimeModule`, `ShapeModule`, `SizeBySpeedModule`, `SizeOverLifetimeModule`, `TextureSheetAnimationModule`, `TrailModule`, `Trails`, `VelocityOverLifetimeModule`. Hver type svarer til modulet af samme navn i Unity og giver adgang til dets afkrydsningsfelter og kurver.

### Scener, assets og øvrige typer [#misc--scene--assets]

| Type | Bemærkninger |
| --- | --- |
| `Scene` | `name`, `path`, `buildIndex`, `rootCount`, `isLoaded`, `IsValid`. |
| `TextMesh` | 3D-tekst fra det ældre tekstsystem med `text`, `font`, `fontSize`, `color`, `alignment`. |
| `BillboardAsset` | Billboard til træer og impostors. |

## `UnityEngine.AI` [#unityengineai]

```lua
UnityEngineAI = require("UnityEngine.AI")
```

| Type | Oversigt |
| --- | --- |
| `NavMesh` | NavMesh-forespørgsler med `SamplePosition`, `Raycast`, `CalculatePath`, `FindClosestEdge`, `AllAreas`, `GetAreaNames` samt hjælpefunktioner til forbindelser (`IsLinkActive`, `SetLinkActive`, `IsLinkOccupied`, `IsLinkValid`, `GetLinkOwner`, `SetLinkOwner`). Medlemmerne er tilgængelige via `UnityEngineAI.NavMesh.*`. |
| `NavMeshAgent` | Agentkomponent med `destination`, `speed`, `angularSpeed`, `acceleration`, `stoppingDistance`, `SetDestination`, `ResetPath`, `Warp`, `isStopped`, `remainingDistance`, `pathStatus`. |
| `NavMeshData` | Asset med data fra bagning af NavMesh. |
| `NavMeshHit` | Resultat fra `SamplePosition` eller `Raycast` i en struct med `position`, `normal`, `distance`, `mask`, `hit`. |

## `UnityEngine.UI` [#unityengineui]

```lua
UI = require("UnityEngine.UI")
```

| Type | Oversigt |
| --- | --- |
| `UIBehaviour` | uGUI's basisklasse med `IsActive` og `IsDestroyed`. |
| `AnimationTriggers` | Samling af triggernavne for `Selectable` (`normalTrigger`, `highlightedTrigger`, `pressedTrigger`, `selectedTrigger`, `disabledTrigger`). |
| `BaseMeshEffect` | Basistype for brugerfladeeffekter, der ændrer mesh. |
| `BaseRaycaster` | Basistype for raycastere i brugerfladen. |
| `Button` | `interactable`, indstilling for overgange og `OnSubmit`. |
| `CanvasScaler` | `uiScaleMode`, `referenceResolution`, `screenMatchMode`, `matchWidthOrHeight`, `dynamicPixelsPerUnit`. |
| `Dropdown` | `value`, `options`, `captionText`, `captionImage`, `itemText`, `itemImage`, `template`. |
| `FontData` | Struct til tekstens typografiske indstillinger med `font`, `fontSize`, `fontStyle`, `alignment`. |
| `Graphic` | Basistype for grafiske elementer i brugerfladen med `color`, `raycastTarget`, `canvas`, `mainTexture`, `CrossFadeColor`, `CrossFadeAlpha`. |
| `GraphicRaycaster` | Udfører raycasts på et Canvas med `ignoreReversedGraphics` og `blockingObjects`. |
| `GridLayoutGroup` | `cellSize`, `spacing`, `startCorner`, `startAxis`, `constraint`, `constraintCount`, `childAlignment`. |
| `HorizontalLayoutGroup`, `VerticalLayoutGroup`, `HorizontalOrVerticalLayoutGroup`, `LayoutGroup` | `spacing`, `childAlignment`, `childForceExpandWidth`/Height, `childControlWidth`/Height. |
| `Image` | `sprite`, `color`, `type`, `fillMethod`, `fillAmount`, `preserveAspect`, `raycastTarget`. |
| `InputField` | `text`, `placeholder`, `characterLimit`, `contentType`, `lineType`, `ActivateInputField`, `DeactivateInputField`, `Select`. |
| `LayoutElement` | `preferredWidth`, `preferredHeight`, `minWidth`, `minHeight`, `flexibleWidth`, `flexibleHeight`, `ignoreLayout`. |
| `Mask` | `showMaskGraphic`, `IsRaycastLocationValid`. |
| `MaskableGraphic` | Flaget `maskable` for grafiske elementer på underobjekter. |
| `Outline`, `Shadow` | `effectColor`, `effectDistance`, `useGraphicAlpha`. |
| `Scrollbar` | `value`, `size`, `numberOfSteps`, `direction`. |
| `Selectable` | Basistype for valgbare elementer i brugerfladen med `interactable`, `targetGraphic`, `transition`, `colors`, `spriteState`, `animationTriggers`, `navigation`, `Select`. |
| `Slider` | `minValue`, `maxValue`, `value`, `wholeNumbers`, `direction`. |
| `Text` | `text`, `font`, `fontSize`, `fontStyle`, `alignment`, `color`, `supportRichText`, `horizontalOverflow`, `verticalOverflow`, `resizeTextForBestFit`. |
| `Toggle` | `isOn`, `group`, `graphic`. |
| `ToggleGroup` | `allowSwitchOff`, `NotifyToggleOn`, `AnyTogglesOn`, `ActiveToggles`, `SetAllTogglesOff`. |

Hændelsesegenskaberne i uGUI (`onClick`, `onValueChanged`, `onEndEdit`, `onSubmit`) kan ikke bruges fra Lua. Spillet har ingen Lua-version af disse hændelsesobjekter, så et forsøg på at læse et af dem medfører en fejl, og scriptet kan ikke tilføje hændelseslyttere. Læs i stedet `value`, `isOn` eller `text` i `Update`. Til elementer, som spilleren skal klikke på, bruges en [CVR Interactable](/cck/components/cvr-interactable) med en Lua Function Call-handling.
