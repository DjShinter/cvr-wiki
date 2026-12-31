---
title: "Bindinger for UnityEngine"
description: "Unity-typer som Lua kan bruke i ChilloutVR via modulene UnityEngine, UnityEngine.AI og UnityEngine.UI."
tags: [lua, api, bindings, unity]
source: "ABI.Scripting.CVRSTL.Common.Modules.UnityEngineLuaModule (Assembly-CSharp.dll)"
sourceHash: "b7b9d572684d"
---

Det meste et skript gjør i scenen, går gjennom disse tre modulene. `require("UnityEngine")` gir tilgang til de grunnleggende Unity-typene (matematiske strukturer, GameObject-er, gjengivelse, animasjon, fysikk, lyd og partikler), `require("UnityEngine.AI")` gir tilgang til navigasjonstypene, og `require("UnityEngine.UI")` gir tilgang til uGUI-komponentene. Medlemmene beholder navnene fra Unity, så Unitys egen dokumentasjon forklarer hva de gjør. Skriptet kan lese medlemmer på alle objekter det har tilgang til, men settermetoder og de fleste metodene som endrer noe fungerer bare på objekter i skriptets eget innhold ([Kontekst og tillatelser](./context-and-permissions#reading-and-changing-objects) beskriver unntakene).

Bare deler av hver Unity-type er tilgjengelige. Tabellene viser medlemmene som de fleste skript trenger, uten å ta med alle overlastede varianter. Forsøk på å bruke et utilgjengelig medlem gir en feil. Spillet bruker Unity 6, så Lua har navn fra Unity 6 som `Rigidbody.linearVelocity`, `linearDamping` og `angularDamping` (de gamle navnene `velocity`, `drag` og `angularDrag` fungerer fortsatt som aliaser), og nyere medlemmer som `GetEntityId` og `Time.timeAsRational`. [Bindingsoversikten](./bindings) forklarer hvordan verdier, operatorer og konstruktører fungerer, mens [Kontekst og tillatelser](./context-and-permissions) beskriver tilgangsreglene.

## `UnityEngine` [#unityengine]

```lua
UnityEngine = require("UnityEngine")
```

Dette er den største modulen, så hver rad gir en kort oversikt over typen. Fire typer fungerer bare i verdensskript, nemlig `Mesh`, `MeshFilter`, `CharacterController` og `RenderSettings`. All bruk av disse typene i avatar- eller propskript gir en feil.

### Grunnleggende matematikk og geometri (strukturer) [#core-math--geometry-structs]

Dette er verdityper, så skriptet får en kopi når det leser en verdi. Opprett dem ved å kalle typen, som i `UnityEngine.Vector3(x, y, z)`, eller med den tilsvarende funksjonen, for eksempel `UnityEngine.NewVector3(x, y, z)` og `UnityEngine.NewQuaternion(x, y, z, w)`.

| Type | Medlemmer |
| --- | --- |
| `Vector2` | `x`, `y`, samt regneoperasjoner, skalarprodukt, lineær interpolasjon og vektorlengde. |
| `Vector2Int` | Todimensjonal heltallsvektor. |
| `Vector3` | `x`, `y`, `z` og alle matematiske medlemmer (`Cross`, `Dot`, `Lerp`, `Slerp`, `Project`, `Reflect`, `Distance`, `magnitude`, `normalized`). |
| `Vector3Int` | Tredimensjonal heltallsvektor. |
| `Vector4` | `x`, `y`, `z`, `w`, samt lineær interpolasjon, projeksjon, skalarprodukt og avstand. |
| `Quaternion` | `x`, `y`, `z`, `w`, samt `Euler`, `AngleAxis`, `LookRotation`, `Slerp`, `Inverse`, `RotateTowards`. |
| `Matrix4x4` | Grunnleggende operasjoner for 4x4-matriser. |
| `Color` | `r`, `g`, `b`, `a`, samt `Lerp`, `HSVToRGB`, `RGBToHSV`. |
| `Color32` | Farge med én byte per kanal. |
| `Rect` | `x`, `y`, `width`, `height`, `Contains`, `Overlaps`. |
| `RectInt` | Rektangel med heltallsverdier. |
| `RectOffset` | Marger til venstre, høyre, øverst og nederst. |
| `Bounds` | Akserettet avgrensningsboks med `center`, `extents`, `size`, `Contains`, `Encapsulate`, `Expand`, `Intersects` og `SqrDistance`. |
| `BoundsInt` | Akserettet avgrensningsboks med heltallsverdier. |
| `BoneWeight` | Tuppel med beinvekter for en mesh med skinning. |
| `BoundingSphere` | Sentrum og radius. |
| `RaycastHit`, `RaycastHit2D` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `textureCoord`. |
| `ContactPoint` | Kontaktpunkt ved kollisjon (`point`, `normal`, `separation`, `thisCollider`, `otherCollider`). |
| `ConstraintSource` | `sourceTransform`, `weight`. |
| `JointDrive`, `JointLimits`, `JointMotor`, `JointSpring`, `SoftJointLimit`, `SoftJointLimitSpring` | Strukturer med parametere for fysikkledd. |
| `ArticulationDrive` | Styringsparametere for en Articulation Body-komponent. |
| `SphericalHarmonicsL2` | Koeffisienter for lysproben som beskriver omgivelseslyset. |
| `WheelHit` | Data om en Wheel Colliders kontakt med bakken. |
| `LayerMask` | Hjelpefunksjoner for bitmasker for lag. |

### Statiske hjelpefunksjoner [#static-helpers]

Du bruker disse direkte via modulens eneste instans, for eksempel `UnityEngine.Mathf.Sin(x)`.

| Type | Medlemmer |
| --- | --- |
| `Mathf` | Alle statiske medlemmer i Unitys `Mathf`, som `Sin`, `Cos`, `Lerp`, `Clamp`, `PerlinNoise`, `Approximately` osv. |
| `Time` | `time`, `deltaTime`, `fixedDeltaTime`, `timeScale`, `frameCount`. |
| `Random` | `value`, `Range`, `insideUnitSphere`, `onUnitSphere`, `rotation`. |
| `Physics` | `Raycast`, `SphereCast`, `BoxCast`, `Linecast`, `OverlapSphere`, `CheckSphere`, `gravity`, `AllLayers`. `IgnoreLayerCollision` fungerer bare i verdensskript. Med posisjon og retning tar `Raycast` argumentene `(origin, direction, maxDistance, layerMask, queryTriggerInteraction)` og returnerer et flagg for treff og `RaycastHit`. |
| `Graphics` | Hjelpefunksjoner for teksturoverføring og tegning. |
| `ColorUtility` | `TryParseHtmlString`, `ToHtmlStringRGB`. |
| `AnimatorUtility` | Optimaliserer eller opphever optimaliseringen av Transform-komponentene i en humanoidrigg. |
| `AudioRenderer`, `AudioSettings` | Avspillingsinnstillinger. |
| `RenderSettings` | Bare tilgjengelig i verdensskript. `skybox`, omgivelseslys (`ambientLight`, `ambientMode` og relaterte medlemmer), tåke (`fog`, `fogColor`, `fogDensity` og relaterte medlemmer). |
| `Compass` | Kompass på mobilenheter. Typen er tilgjengelig, men har kanskje ingen virkning i skrivebordsmodus. |

### GameObject-hierarki, komponenter og Transform [#gameobject-tree-components-transforms]

| Type | Medlemmer (oversikt) |
| --- | --- |
| `UnityEngine.Object` | Basistypen for alle Unity-objekter, med `name`, `GetInstanceID`, `GetEntityId`, `ToString` og likhetssammenligning. `Destroy` er utilgjengelig, så bruk `SetActive(false)` for å skjule objekter. |
| `GameObject` | `name`, `tag`, `layer`, `activeSelf`, `activeInHierarchy`, `transform`, `SetActive`, `GetComponent(typeName)`, `GetComponentInChildren`, `GetComponents`, `TryGetComponent`. `AddComponent` er utilgjengelig. Komponentoppslag tar et typenavn, se [hjelpefunksjoner for komponenter](./bindings#component-helpers). `UnityEngine.GameObject(name)` oppretter et objekt. `Instantiate` og `CreatePrimitive` fungerer bare i verdensskript. |
| `Transform` | `position`, `localPosition`, `rotation`, `localRotation`, `eulerAngles`, `localEulerAngles`, `localScale`, `lossyScale`, `parent`, `root`, `forward`, `up`, `right`, `Translate`, `Rotate`, `LookAt`, `Find`, `childCount`, `GetChild`, `SetParent`, `IsChildOf`, `GetSiblingIndex`, `SetSiblingIndex`, `TransformPoint`, `InverseTransformPoint`, `TransformDirection`, `InverseTransformDirection`. |
| `RectTransform` | Legger til `anchoredPosition`, `anchoredPosition3D`, `sizeDelta`, `pivot`, `anchorMin`, `anchorMax`, `offsetMin` og `offsetMax`. |
| `Component`, `Behaviour`, `MonoBehaviour`, `ScriptableObject`, `StateMachineBehaviour`, `TrackedReference` | Medlemmer fra basisklassene, hovedsakelig `gameObject`, `transform`, `enabled` og likhetssammenligning. |

### Gjengivelse og mesher [#rendering--mesh]

| Type | Merknader |
| --- | --- |
| `Renderer`, `MeshRenderer`, `SkinnedMeshRenderer`, `BillboardRenderer`, `CanvasRenderer` | `enabled`, `material`, `sharedMaterial`, `materials`, `sharedMaterials`, `bounds`, `sortingLayerName`, `sortingLayerID`, `sortingOrder`, `receiveShadows`, `shadowCastingMode`. `SkinnedMeshRenderer` har i tillegg `GetBlendShapeWeight`, `SetBlendShapeWeight`, `rootBone` og `bones`. Materialer kan bare endres på gjengivelseskomponenter i skriptets eget innhold. |
| `Mesh` | Bare tilgjengelig i verdensskript. `vertices`, `normals`, `tangents`, `uv` til `uv8`, `colors`, `triangles`, `bounds`, `bindposes`, `boneWeights`, `blendShapeCount`, `GetBlendShapeName`, `SetVertices`, `SetTriangles`, `RecalculateNormals`, `RecalculateBounds`, `Clear`. Opprett en mesh med `UnityEngine.Mesh()`. [Eksempelet på oppretting av mesher under kjøring](../examples/runtime-mesh-gen) bygger en kube. |
| `MeshFilter` | Bare tilgjengelig i verdensskript. `mesh`. |
| `Material` | `color`, `mainTexture`, `mainTextureOffset`, `mainTextureScale`, `shader`, `renderQueue`, `SetColor`, `SetFloat`, `SetInteger`, `SetVector`, `SetMatrix`, `SetTexture`, `GetColor`, `GetFloat`, `GetInteger`, `GetVector`, `HasProperty`, `EnableKeyword`, `DisableKeyword`. Lua kan ikke opprette materialer. |
| `Texture`, `Texture2D`, `Texture3D`, `RenderTexture`, `Cubemap`, `CubemapArray`, `GraphicsTexture` | `width`, `height`, `format`, `filterMode`, `wrapMode`. `Texture2D` har i tillegg `SetPixel`, `SetPixels`, `GetPixel`, `GetPixels`, `ReadPixels` og `Apply`. Bare `Cubemap` og `CubemapArray` kan opprettes fra Lua. |
| `Shader` | `Find(name)`, `isSupported`, `passCount`, `renderQueue`. |
| `Camera` | `fieldOfView`, `nearClipPlane`, `farClipPlane`, `orthographic`, `orthographicSize`, `clearFlags`, `backgroundColor`, `cullingMask`, `targetTexture`, `Render`, `ScreenPointToRay`, `WorldToScreenPoint`, `ScreenToWorldPoint`, `ViewportToWorldPoint` og mange skrivebeskyttede gjengivelsesegenskaper. `GetSkyboxMaterial` fungerer bare i verdensskript. |
| `Canvas` | `renderMode`, `worldCamera`, `sortingOrder`, `pixelPerfect`, `planeDistance`. |
| `CanvasGroup` | `alpha`, `interactable`, `blocksRaycasts`. |
| `LookAtConstraint`, `AimConstraint`, `ParentConstraint`, `PositionConstraint`, `RotationConstraint`, `ScaleConstraint` | `weight`, `constraintActive`, `AddSource`, `RemoveSource`. |
| `Gradient` | `colorKeys`, `alphaKeys`, `Evaluate`, `mode`. |
| `ScriptableCullingParameters` | Struktur med parametere for culling i gjengivelsespipelinen. |

### Animasjon [#animation]

| Type | Merknader |
| --- | --- |
| `Animator` | `runtimeAnimatorController`, `avatar`, `rootPosition`, `rootRotation`, `applyRootMotion`, `speed`, `updateMode`, `cullingMode`, `GetFloat`/`SetFloat`, `GetBool`/`SetBool`, `GetInteger`/`SetInteger`, `SetTrigger`, `ResetTrigger`, `IsInTransition`, `Play`, `CrossFade`, `GetCurrentAnimatorStateInfo`, `GetLayerWeight`, `SetLayerWeight`, `GetIKPosition`, `SetIKPosition`, `SetIKRotation`, `GetBoneTransform`. |
| `Animation` | Eldre animasjonskomponent (avspilling, myk overgang mellom animasjoner, IsPlaying). |
| `AnimationClip` | `name`, `length`, `frameRate`, `wrapMode`, `events`. |
| `AnimationCurve` | `keys`, `Evaluate`, `AddKey`, `MoveKey`. |
| `AnimationEvent` | `functionName`, `time`, `floatParameter`, `intParameter`, `stringParameter`. |
| `AnimationState` | Tilstand i det eldre animasjonssystemet. |
| `AnimatorOverrideController`, `RuntimeAnimatorController` | Ressurser for Animator-kontrollere. Overstyringskontrolleren har indekseringen `this[clipName]`. |
| `AnimatorControllerParameter` | `name`, `type`, `defaultFloat`, `defaultInt`, `defaultBool`. |
| `Avatar`, `AvatarMask` | Humanoid avatarressurs og avatarmaske. |
| `Motion` | Basistype for bevegelser i blendtrær. |

Strukturene `AnimatorClipInfo`, `AnimatorStateInfo` og `AnimatorTransitionInfo` har også innpakninger. Dette er verditypene som returneres ved oppslag i Animator.

### Fysikk [#physics]

| Type | Merknader |
| --- | --- |
| `Rigidbody` | `mass`, `linearDamping`, `angularDamping`, `useGravity`, `isKinematic`, `linearVelocity`, `angularVelocity`, `position`, `rotation`, `AddForce`, `AddTorque`, `AddForceAtPosition`, `MovePosition`, `MoveRotation`, `Sleep`, `WakeUp`, `IsSleeping`. |
| `ArticulationBody` | Articulation Body-komponent med innstillinger for styring og ledd, `linearVelocity`, `AddForce`. |
| `Collider`, `BoxCollider`, `SphereCollider`, `CapsuleCollider`, `MeshCollider`, `WheelCollider`, `TerrainCollider`, `CharacterController` | `enabled`, `isTrigger`, `material`, `sharedMaterial`, `bounds` og typespesifikke felt for størrelse (`size`, `radius`, `center`, `height`). `CharacterController` fungerer bare i verdensskript. |
| `CharacterJoint`, `ConfigurableJoint`, `FixedJoint`, `HingeJoint`, `SpringJoint`, `Joint` | Vanlige medlemmer for fysikkledd, med `connectedBody`, `anchor`, `breakForce`, `xMotion`, `yMotion`, `zMotion` og drivenheter for hver akse. |
| `Collision`, `Collision2D` | Kollisjonsdata med `relativeVelocity`, `contacts`, `impulse`, `gameObject`, `transform`, `rigidbody`. |
| `Cloth` | Komponent for tøysimulering. |
| `ConstantForce`, `ConstantForce2D` | Påfører konstant kraft. |
| `PhysicsMaterial2D` | 2D-materiale. |
| `PhysicsUpdateBehaviour2D` | Basistype for 2D-effektorer. |

### 2D-fysikk [#physics-2d]

| Type | Merknader |
| --- | --- |
| `AnchoredJoint2D`, `Joint2D` | Basistyper for 2D-ledd. |
| `AreaEffector2D`, `BuoyancyEffector2D`, `Effector2D` | Effektorer for kraftfelt i 2D. |
| `BoxCollider2D`, `CapsuleCollider2D`, `CircleCollider2D`, `CompositeCollider2D`, `Collider2D` | 2D-collidere med `size`, `radius`, `edgeRadius` og kontaktspørringer. |

### Lyd [#audio]

| Type | Merknader |
| --- | --- |
| `AudioSource` | `clip`, `outputAudioMixerGroup`, `volume`, `pitch`, `mute`, `loop`, `priority`, `spatialBlend`, `dopplerLevel`, `rolloffMode`, `minDistance`, `maxDistance`, `Play`, `PlayOneShot`, `Stop`, `Pause`, `UnPause`, `isPlaying`, `time`, `timeSamples`. |
| `AudioListener` | Selve komponenten (`enabled`, `velocityUpdateMode`). Det globale lyttevolumet er utilgjengelig. |
| `AudioClip` | `length`, `samples`, `channels`, `frequency`, `loadState`, `GetData`. |
| `AudioReverbZone` | Forhåndsinnstilling for romklang i en sone. |
| `AudioBehaviour` | Basisklasse. |

### Partikler [#particles]

`ParticleSystem` har følgende modultyper: `Burst`, `ColliderData`, `CollisionModule`, `ColorBySpeedModule`, `ColorOverLifetimeModule`, `CustomDataModule`, `EmissionModule`, `EmitParams`, `ExternalForcesModule`, `ForceOverLifetimeModule`, `InheritVelocityModule`, `LifetimeByEmitterSpeedModule`, `LightsModule`, `LimitVelocityOverLifetimeModule`, `SubEmittersModule`, `MinMaxGradient`, `NoiseModule`, `Particle`, `PlaybackState`, `RotationBySpeedModule`, `RotationOverLifetimeModule`, `ShapeModule`, `SizeBySpeedModule`, `SizeOverLifetimeModule`, `TextureSheetAnimationModule`, `TrailModule`, `Trails`, `VelocityOverLifetimeModule`. Hver type tilsvarer Unity-modulen med samme navn og gir tilgang til dens av/på-valg og kurver.

### Andre typer, scener og ressurser [#misc--scene--assets]

| Type | Merknader |
| --- | --- |
| `Scene` | `name`, `path`, `buildIndex`, `rootCount`, `isLoaded`, `IsValid`. |
| `TextMesh` | Eldre 3D-tekst med `text`, `font`, `fontSize`, `color` og `alignment`. |
| `BillboardAsset` | Billboard for trær eller erstatningsbilder av 3D-objekter. |

## `UnityEngine.AI` [#unityengineai]

```lua
UnityEngineAI = require("UnityEngine.AI")
```

| Type | Kort beskrivelse |
| --- | --- |
| `NavMesh` | NavMesh-spørringer med `SamplePosition`, `Raycast`, `CalculatePath`, `FindClosestEdge`, `AllAreas`, `GetAreaNames` og hjelpefunksjoner for forbindelser (`IsLinkActive`, `SetLinkActive`, `IsLinkOccupied`, `IsLinkValid`, `GetLinkOwner`, `SetLinkOwner`). Tilgjengelig som `UnityEngineAI.NavMesh.*`. |
| `NavMeshAgent` | Agentkomponent med `destination`, `speed`, `angularSpeed`, `acceleration`, `stoppingDistance`, `SetDestination`, `ResetPath`, `Warp`, `isStopped`, `remainingDistance` og `pathStatus`. |
| `NavMeshData` | Ressurs med forhåndsgenerert NavMesh. |
| `NavMeshHit` | Resultatstruktur fra `SamplePosition` eller `Raycast`, med `position`, `normal`, `distance`, `mask` og `hit`. |

## `UnityEngine.UI` [#unityengineui]

```lua
UI = require("UnityEngine.UI")
```

| Type | Kort beskrivelse |
| --- | --- |
| `UIBehaviour` | Basisklasse for uGUI med `IsActive` og `IsDestroyed`. |
| `AnimationTriggers` | Samling av navn på utløsere for `Selectable` (`normalTrigger`, `highlightedTrigger`, `pressedTrigger`, `selectedTrigger`, `disabledTrigger`). |
| `BaseMeshEffect` | Basistype for grensesnitteffekter som endrer mesher. |
| `BaseRaycaster` | Basistype for raycastere i brukergrensesnittet. |
| `Button` | `interactable`, overgang, `OnSubmit`. |
| `CanvasScaler` | `uiScaleMode`, `referenceResolution`, `screenMatchMode`, `matchWidthOrHeight`, `dynamicPixelsPerUnit`. |
| `Dropdown` | `value`, `options`, `captionText`, `captionImage`, `itemText`, `itemImage`, `template`. |
| `FontData` | Struktur for tekststil med `font`, `fontSize`, `fontStyle`, `alignment`. |
| `Graphic` | Basistype for grafiske elementer i brukergrensesnittet, med `color`, `raycastTarget`, `canvas`, `mainTexture`, `CrossFadeColor`, `CrossFadeAlpha`. |
| `GraphicRaycaster` | Raycaster for Canvas, med `ignoreReversedGraphics` og `blockingObjects`. |
| `GridLayoutGroup` | `cellSize`, `spacing`, `startCorner`, `startAxis`, `constraint`, `constraintCount`, `childAlignment`. |
| `HorizontalLayoutGroup`, `VerticalLayoutGroup`, `HorizontalOrVerticalLayoutGroup`, `LayoutGroup` | `spacing`, `childAlignment`, `childForceExpandWidth`/Height, `childControlWidth`/Height. |
| `Image` | `sprite`, `color`, `type`, `fillMethod`, `fillAmount`, `preserveAspect`, `raycastTarget`. |
| `InputField` | `text`, `placeholder`, `characterLimit`, `contentType`, `lineType`, `ActivateInputField`, `DeactivateInputField`, `Select`. |
| `LayoutElement` | `preferredWidth`, `preferredHeight`, `minWidth`, `minHeight`, `flexibleWidth`, `flexibleHeight`, `ignoreLayout`. |
| `Mask` | `showMaskGraphic`, `IsRaycastLocationValid`. |
| `MaskableGraphic` | `maskable`-flagget for underordnede grafiske elementer. |
| `Outline`, `Shadow` | `effectColor`, `effectDistance`, `useGraphicAlpha`. |
| `Scrollbar` | `value`, `size`, `numberOfSteps`, `direction`. |
| `Selectable` | Basistype for grensesnittelementer som kan velges, med `interactable`, `targetGraphic`, `transition`, `colors`, `spriteState`, `animationTriggers`, `navigation`, `Select`. |
| `Slider` | `minValue`, `maxValue`, `value`, `wholeNumbers`, `direction`. |
| `Text` | `text`, `font`, `fontSize`, `fontStyle`, `alignment`, `color`, `supportRichText`, `horizontalOverflow`, `verticalOverflow`, `resizeTextForBestFit`. |
| `Toggle` | `isOn`, `group`, `graphic`. |
| `ToggleGroup` | `allowSwitchOff`, `NotifyToggleOn`, `AnyTogglesOn`, `ActiveToggles`, `SetAllTogglesOff`. |

Hendelsesegenskapene i uGUI (`onClick`, `onValueChanged`, `onEndEdit`, `onSubmit`) kan ikke brukes fra Lua. Spillet har ingen Lua-versjon av disse hendelsesobjektene, så lesing gir en feil, og skriptet kan ikke legge til hendelseslyttere. Les `value`, `isOn` eller `text` i `Update` i stedet. For elementer spilleren skal klikke på, bruk en [CVR Interactable](/cck/components/cvr-interactable)-komponent med handlingen Lua Function Call.
