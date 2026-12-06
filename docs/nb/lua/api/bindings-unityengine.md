---
title: "Bindinger for UnityEngine"
description: "Oversikt over Unity-typene Lua kan bruke i ChilloutVR via modulene UnityEngine, UnityEngine.AI og UnityEngine.UI."
tags: [lua, api, bindings, unity]
source: "ABI.Scripting.CVRSTL.Common.Modules.UnityEngineLuaModule (Assembly-CSharp.dll)"
sourceHash: "16facd4ab164"
---

Lua-skript bruker disse tre modulene til det meste de gjør i scenen. `require("UnityEngine")` gir tilgang til grunnleggende Unity-typer, fra matematiske strukturer og GameObject til typer for gjengivelse, animasjon, fysikk, lyd og partikler. `require("UnityEngine.AI")` gir tilgang til typene for navigasjon, mens `require("UnityEngine.UI")` gir tilgang til uGUI-komponentene. Innpakningene bruker de samme medlemsnavnene som Unity, og skriptet kan som regel bare skrive til medlemmer på objekter i sitt eget innhold.

[Bindingsoversikten](./bindings) beskriver hvordan innpakningene virker, mens [Kontekst og tillatelser](./context-and-permissions) forklarer tilgangsreglene. Siden gjeldende spillbuild bruker Unity 6, omfatter bindingene nyere Unity-medlemmer som `PhysicsMaterial` (tidligere `PhysicMaterial`), `transformHandle`, `GetEntityId` og `Time.timeAsRational`.

## `UnityEngine` [#unityengine]

```lua
UnityEngine = require("UnityEngine")
```

Dette er den største modulen, så tabellene gir bare et sammendrag av hver innpakning. Der en rad viser til en innpakningsklasse, er det den klassen i gjeldende spillbuild som gir den fullstendige medlemslisten.

### Grunnleggende matematikk og geometri (strukturer) [#core-math--geometry-structs]

Lua får tilgang til strukturene gjennom `_LUASTRUCT_Scripted<Name>`, og de sendes som verdier. Modulen har også konstruktører for disse typene, blant annet `UnityEngine.NewVector3(x, y, z)` og `UnityEngine.NewQuaternion(...)`.

| Innpakket type | Medlemmer |
| --- | --- |
| `Vector2` | `x` og `y`, samt regneoperasjoner, skalarprodukt, lineær interpolasjon og vektorlengde. Se `_LUASTRUCT_ScriptedVector2`. |
| `Vector2Int` | Todimensjonal vektor med heltallskomponenter. |
| `Vector3` | `x`, `y` og `z`, samt alle de matematiske medlemmene (`Cross`, `Dot`, `Lerp`, `Slerp`, `Project`, `Reflect`, `Distance`, `magnitude`, `normalized`). |
| `Vector3Int` | Tredimensjonal vektor med heltallskomponenter. |
| `Vector4` | `x`, `y`, `z` og `w`, samt lineær interpolasjon, projeksjon, skalarprodukt og avstandsberegning. |
| `Quaternion` | `x`, `y`, `z`, `w` og `Euler`, `AngleAxis`, `LookRotation`, `Slerp`, `Inverse`, `RotateTowards`. |
| `Matrix4x4` | Grunnleggende funksjoner for 4 × 4-matriser. |
| `Color` | `r`, `g`, `b`, `a` og `Lerp`, `HSVToRGB`, `RGBToHSV`. |
| `Color32` | Farge der hver kanal opptar én byte. |
| `Rect` | `x`, `y`, `width`, `height`, `Contains`, `Overlaps`. |
| `RectInt` | Rektangel som bruker heltall. |
| `RectOffset` | Marger på venstre og høyre side samt øverst og nederst. |
| `Bounds` | Aksejustert avgrensningsboks med `center`, `extents`, `size`, `Contains`, `Encapsulate`, `Expand`, `Intersects` og `SqrDistance`. |
| `BoundsInt` | Aksejustert avgrensningsboks som bruker heltall. |
| `BoneWeight` | Tuppel med beinvekter for en mesh med skinning. |
| `BoundingSphere` | Kule angitt med sentrum og radius. |
| `RaycastHit`, `RaycastHit2D` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `textureCoord`. |
| `ContactPoint` | Kontaktdata fra en kollisjon (`point`, `normal`, `separation`, `thisCollider`, `otherCollider`). |
| `ConstraintSource` | `sourceTransform`, `weight`. |
| `JointDrive`, `JointLimits`, `JointMotor`, `JointSpring`, `SoftJointLimit`, `SoftJointLimitSpring` | Parameterstrukturer for ledd i fysikksimuleringen. |
| `ArticulationDrive` | Parametere som styrer drivenheten i en Articulation Body-komponent. |
| `SphericalHarmonicsL2` | Koeffisientene som lysproben bruker til å beskrive omgivelseslyset. |
| `WheelHit` | Måledata om bakkekontakt fra en Wheel Collider-komponent. |
| `LayerMask` | Hjelpefunksjoner for bitmasker som angir lag. |

### Statiske hjelpefunksjoner [#static-helpers]

De statiske hjelpefunksjonene er tilgjengelige via modulens felles instans, som i `UnityEngine.Mathf.Sin(x)`.

| Innpakket type | Medlemmer |
| --- | --- |
| `Mathf` | Alle de statiske medlemmene i Unitys `Mathf`, blant annet `Sin`, `Cos`, `Lerp`, `Clamp`, `PerlinNoise` og `Approximately`. |
| `Time` | `time`, `deltaTime`, `fixedDeltaTime`, `timeScale`, `frameCount`. |
| `Random` | `value`, `Range`, `insideUnitSphere`, `onUnitSphere`, `rotation`. |
| `Physics` | `Raycast`, `SphereCast`, `BoxCast`, `OverlapSphere`, `CheckSphere`, `gravity`. Se `_LUAINSTANCE_ScriptedPhysics`. |
| `Graphics` | Hjelpefunksjoner for teksturoverføring og tegning. |
| `ColorUtility` | `TryParseHtmlString`, `ToHtmlStringRGB`. |
| `AnimatorUtility` | Optimaliserer Transform-hierarkiet i humanoidrigger eller opphever optimaliseringen. |
| `AudioRenderer`, `AudioSettings` | Innstillinger for lydavspilling. |
| `RenderSettings` | Innstillinger for skyboks, omgivelseslys og tåke. |
| `Compass` | Kompass for mobilenheter. Bindingen er også tilgjengelig i skrivebordsmodus, der den kan være uten virkning. |

### GameObject-hierarki, komponenter og Transform [#gameobject-tree-components-transforms]

| Innpakket type | Medlemmer (oversikt) |
| --- | --- |
| `UnityEngine.Object` | Felles basistype for Unity-objekter, med `name`, `GetInstanceID`, `ToString`, `Destroy`, `DestroyImmediate` (med tilgangskontroll) og likhetssammenligning. |
| `GameObject` | `name`, `tag`, `layer`, `activeSelf`, `activeInHierarchy`, `transform`, `SetActive`, `AddComponent(typeName)`, `GetComponent(typeName)`, `GetComponentInChildren`, `GetComponents`, `TryGetComponent`. Innpakningen bruker de felles [hjelpefunksjonene for komponentoppslag](./bindings#component-helpers) til å finne komponenter. |
| `Transform` | `position`, `localPosition`, `rotation`, `localRotation`, `eulerAngles`, `localScale`, `parent`, `forward`, `up`, `right`, `Translate`, `Rotate`, `LookAt`, `Find`, gjennomgang av underordnede objekter, `DetachChildren`, `SetParent`, `SetSiblingIndex`, `InverseTransformPoint`, `TransformDirection`. Se `_LUAINSTANCE_ScriptedTransform`. |
| `RectTransform` | Utvider Transform med `anchoredPosition`, `sizeDelta`, `pivot`, `anchorMin`, `anchorMax`, `offsetMin`, `offsetMax`, `GetWorldCorners` og `GetLocalCorners`. Se `_LUAINSTANCE_ScriptedRectTransform`. |
| `Component`, `Behaviour`, `MonoBehaviour`, `ScriptableObject`, `StateMachineBehaviour`, `TrackedReference` | Basisklassenes medlemmer, særlig `gameObject`, `transform`, `enabled` og likhetssammenligning. |

### Gjengivelse og mesh [#rendering--mesh]

| Innpakket type | Merknader |
| --- | --- |
| `Renderer`, `MeshRenderer`, `SkinnedMeshRenderer`, `BillboardRenderer`, `CanvasRenderer` | `enabled`, `material`, `sharedMaterial`, `materials`, `bounds`, `sortingLayer`, `sortingOrder`, `receiveShadows`, `shadowCastingMode`. Skriptet bytter ut materialet når det setter `material`, noe som krever tilgangsområdet `SELF`. Se `_LUAINSTANCE_ScriptedMeshRenderer` og `_LUAINSTANCE_ScriptedSkinnedMeshRenderer`. |
| `Mesh` | `vertices`, `normals`, `tangents`, `uv`, `uv2` til `uv8`, `colors`, `triangles`, `bounds`, `bindposes`, `boneWeights`, `blendShapeCount`, `GetBlendShapeName`, `SetVertices`, `SetTriangles`, `RecalculateNormals`, `RecalculateBounds` og `Clear`. Se `_LUAINSTANCE_ScriptedMesh`. |
| `MeshFilter` | `mesh`, `sharedMesh`. |
| `Material` | `color`, `mainTexture`, `mainTextureOffset`, `mainTextureScale`, `shader`, `SetColor`, `SetFloat`, `SetInt`, `SetVector`, `SetMatrix`, `SetTexture`, `GetColor`, `GetFloat`, `GetVector`, `HasProperty`, `EnableKeyword`, `DisableKeyword`. |
| `Texture`, `Texture2D`, `Texture3D`, `RenderTexture`, `Cubemap`, `CubemapArray`, `GraphicsTexture` | De grunnleggende teksturtypene har `width`, `height`, `format`, `filterMode` og `wrapMode`. I gjeldende spillbuild er `GraphicsTexture` (`UnityEngine.Rendering.GraphicsTexture`) ny. `Texture2D` har i tillegg `SetPixel`, `SetPixels`, `GetPixel`, `Apply`, `EncodeToPNG`, `EncodeToJPG` og `LoadImage`. |
| `Shader` | `Find(name)`, `isSupported`, `passCount`, `renderQueue`. |
| `Camera` | Den fullstendige medlemslisten står i `_LUAINSTANCE_ScriptedCamera` og omfatter blant annet `fieldOfView`, `nearClipPlane`, `farClipPlane`, `orthographic`, `orthographicSize`, `clearFlags`, `backgroundColor`, `cullingMask`, `targetTexture`, `Render`, `ScreenPointToRay`, `WorldToScreenPoint`, `ScreenToWorldPoint`, `ViewportToWorldPoint` og mange skrivebeskyttede egenskaper for gjengivelsespipelinen. |
| `Canvas` | `renderMode`, `worldCamera`, `sortingOrder`, `pixelPerfect`, `planeDistance`. |
| `CanvasGroup` | `alpha`, `interactable`, `blocksRaycasts`. |
| `LookAtConstraint`, `AimConstraint`, `ParentConstraint`, `PositionConstraint`, `RotationConstraint`, `ScaleConstraint` | `weight`, `constraintActive`, `AddSource`, `RemoveSource`, `SetSource`. |
| `Gradient` | `colorKeys`, `alphaKeys`, `Evaluate`, `mode`. |
| `ScriptableCullingParameters` | Parameterstruktur som avgjør hvilke objekter som filtreres bort før gjengivelse. |

### Animasjon [#animation]

| Innpakket type | Merknader |
| --- | --- |
| `Animator` | `runtimeAnimatorController`, `avatar`, `rootPosition`, `rootRotation`, `applyRootMotion`, `speed`, `updateMode`, `cullingMode`, `GetFloat`/`SetFloat`, `GetBool`/`SetBool`, `GetInteger`/`SetInteger`, `SetTrigger`, `ResetTrigger`, `IsInTransition`, `Play`, `CrossFade`, `GetCurrentAnimatorStateInfo`, `GetLayerWeight`, `SetLayerWeight`, `GetIKPosition`, `SetIKPosition`, `SetIKRotation`, `GetBoneTransform`. |
| `Animation` | Eldre animasjonskomponent med Play, CrossFade og IsPlaying. |
| `AnimationClip` | `name`, `length`, `frameRate`, `wrapMode`, `events`. |
| `AnimationCurve` | `keys`, `Evaluate`, `AddKey`, `MoveKey`. |
| `AnimationEvent` | `functionName`, `time`, `floatParameter`, `intParameter`, `stringParameter`. |
| `AnimationState` | Tilstand i den eldre animasjonskomponenten. |
| `AnimatorOverrideController`, `RuntimeAnimatorController` | Ressurser for Animator-kontrollere, med indeksereren `this[clipName]` i AnimatorOverrideController. |
| `AnimatorControllerParameter` | `name`, `type`, `defaultFloat`, `defaultInt`, `defaultBool`. |
| `Avatar`, `AvatarMask` | Avatarressurs og maske for humanoidrigger. |
| `Motion` | Basistypen for bevegelser i et Blend Tree. |

Animator-komponenten returnerer også de innpakkede verditypene `AnimatorClipInfo`, `AnimatorStateInfo` og `AnimatorTransitionInfo` ved oppslag av henholdsvis klipp, tilstander og overganger.

### Fysikk [#physics]

| Innpakket type | Merknader |
| --- | --- |
| `Rigidbody` | `mass`, `drag`, `angularDrag`, `useGravity`, `isKinematic`, `velocity`, `angularVelocity`, `position`, `rotation`, `AddForce`, `AddTorque`, `AddForceAtPosition`, `MovePosition`, `MoveRotation`, `Sleep`, `WakeUp`, `IsSleeping`. |
| `ArticulationBody` | Innpakning for leddkjeder i PhysX, med innstillinger for ledd og drivenheter samt `linearVelocity` og `AddForce`. |
| `Collider`, `BoxCollider`, `SphereCollider`, `CapsuleCollider`, `MeshCollider`, `WheelCollider`, `TerrainCollider`, `CharacterController` | `enabled`, `isTrigger`, `material`, `sharedMaterial` og `bounds`, samt størrelsesfelt som varierer etter type (`size`, `radius`, `center`, `height`). |
| `CharacterJoint`, `ConfigurableJoint`, `FixedJoint`, `HingeJoint`, `SpringJoint`, `Joint` | Standardmedlemmer for fysikkledd, blant annet `connectedBody`, `anchor`, `breakForce`, `xMotion`, `yMotion`, `zMotion` og innstillinger for drivenheten på hver akse. |
| `Collision`, `Collision2D` | Data fra kollisjoner, med `relativeVelocity`, `contacts`, `impulse`, `gameObject`, `transform` og `rigidbody`. |
| `Cloth` | Komponent for simulering av tekstiler. |
| `ConstantForce`, `ConstantForce2D` | Komponenter som virker med konstant kraft. |
| `PhysicsMaterial2D` | Materiale for 2D-fysikk. |
| `PhysicsUpdateBehaviour2D` | Felles basistype for 2D-effektorer. |

### 2D-fysikk [#physics-2d]

| Innpakket type | Merknader |
| --- | --- |
| `AnchoredJoint2D`, `Joint2D` | Basistyper for ledd i 2D-fysikken. |
| `AreaEffector2D`, `BuoyancyEffector2D`, `Effector2D` | 2D-effektorer som virker i et felt. |
| `BoxCollider2D`, `CapsuleCollider2D`, `CircleCollider2D`, `CompositeCollider2D`, `Collider2D` | 2D-collidere med `size`, `radius`, `edgeRadius`, `usedByComposite` og metoder for å slå opp kontakter. |

### Lyd [#audio]

| Innpakket type | Merknader |
| --- | --- |
| `AudioSource` | `clip`, `outputAudioMixerGroup`, `volume`, `pitch`, `mute`, `loop`, `priority`, `spatialBlend`, `dopplerLevel`, `rolloffMode`, `minDistance`, `maxDistance`, `Play`, `PlayOneShot`, `Stop`, `Pause`, `UnPause`, `isPlaying`, `time`, `timeSamples`. |
| `AudioListener` | `volume`, `pause`. |
| `AudioClip` | `length`, `samples`, `channels`, `frequency`, `loadState`, `GetData`, `SetData`. |
| `AudioReverbZone` | Forhåndsinnstilling for romklang innenfor en sone. |
| `AudioBehaviour` | Basisklasse for lydkomponenter. |

### Partikler [#particles]

Innpakningen for `ParticleSystem` omfatter de nøstede strukturene `Burst`, `ColliderData`, `CollisionModule`, `ColorBySpeedModule`, `ColorOverLifetimeModule`, `CustomDataModule`, `EmissionModule`, `EmitParams`, `ExternalForcesModule`, `ForceOverLifetimeModule`, `InheritVelocityModule`, `LifetimeByEmitterSpeedModule`, `LightsModule`, `LimitVelocityOverLifetimeModule`, `SubEmittersModule`, `MinMaxGradient`, `NoiseModule`, `Particle`, `PlaybackState`, `RotationBySpeedModule`, `RotationOverLifetimeModule`, `ShapeModule`, `SizeBySpeedModule`, `SizeOverLifetimeModule`, `TextureSheetAnimationModule`, `TrailModule`, `Trails` og `VelocityOverLifetimeModule`. Hver struktur svarer til Unity-modulen med samme navn og gir skriptet tilgang til modulens av/på-brytere og animasjonskurver. Alle medlemmene står i `_LUAINSTANCE_ScriptedParticleSystem`.

### Øvrige typer, scener og ressurser [#misc--scene--assets]

| Innpakket type | Merknader |
| --- | --- |
| `Scene` | Struktur som beskriver scenen med `name`, `path`, `buildIndex`, `rootCount` og `GetRootGameObjects`. |
| `TextMesh` | Eldre komponent for 3D-tekst, med `text`, `font`, `fontSize`, `color` og `alignment`. |
| `BillboardAsset` | Billboard som viser et tre eller erstatter en 3D-modell på avstand. |

## `UnityEngine.AI` [#unityengineai]

```lua
UnityEngineAI = require("UnityEngine.AI")
```

| Innpakket type | Kort beskrivelse |
| --- | --- |
| `NavMesh` | Globale, statiske hjelpefunksjoner for spørringer mot NavMesh. Medlemmer omfatter `SamplePosition`, `Raycast`, `CalculatePath`, `FindClosestEdge`, `allAreas`, `GetAreaNames` og hjelpefunksjoner for forbindelser (`IsLinkActive`, `SetLinkActive`, `IsLinkOccupied`, `IsLinkValid`, `GetLinkOwner`, `SetLinkOwner`). Medlemmene er tilgjengelige via `UnityEngineAI.NavMesh.*`. Se `_LUASTATIC_ScriptedNavMesh`. |
| `NavMeshAgent` | Komponent for navigasjonsagenter med `destination`, `speed`, `angularSpeed`, `acceleration`, `stoppingDistance`, `SetDestination`, `ResetPath`, `Warp`, `isStopped`, `remainingDistance` og `pathStatus`. Se `_LUAINSTANCE_ScriptedNavMeshAgent`. |
| `NavMeshData` | Ressurs som inneholder et bakt NavMesh. |
| `NavMeshHit` | Resultatstruktur for oppslag med `SamplePosition` eller `Raycast`, med `position`, `normal`, `distance`, `mask` og `hit`. |

## `UnityEngine.UI` [#unityengineui]

```lua
UI = require("UnityEngine.UI")
```

| Innpakket type | Kort beskrivelse |
| --- | --- |
| `UIBehaviour` | Felles basisklasse i uGUI, med `IsActive` og `IsDestroyed`. |
| `AnimationTriggers` | Navnene på animasjonsutløserne til `Selectable` (`normalTrigger`, `highlightedTrigger`, `pressedTrigger`, `selectedTrigger`, `disabledTrigger`). |
| `BaseMeshEffect` | Basistype for effekter som endrer mesher i brukergrensesnittet. |
| `BaseRaycaster` | Basistype for komponenter som utfører raycasts i brukergrensesnittet. |
| `Button` | Klikkhendelsen `onClick`, `interactable`, overganger og `OnSubmit`. Se `_LUAINSTANCE_ScriptedButton`. |
| `CanvasScaler` | `uiScaleMode`, `referenceResolution`, `screenMatchMode`, `matchWidthOrHeight`, `dynamicPixelsPerUnit`. |
| `Dropdown` | `value`, `options`, `captionText`, `captionImage`, `itemText`, `itemImage`, `template`, `onValueChanged`. |
| `FontData` | Struktur som angir tekststilen med `font`, `fontSize`, `fontStyle` og `alignment`. |
| `Graphic` | Basistype for grensesnittelementer som kan gjengis. Medlemmer omfatter `color`, `material`, `raycastTarget`, `canvas`, `SetVerticesDirty` og `SetLayoutDirty`. |
| `GraphicRaycaster` | Utfører raycasts på en Canvas-komponent og har `ignoreReversedGraphics` og `blockingObjects`. |
| `GridLayoutGroup` | `cellSize`, `spacing`, `startCorner`, `startAxis`, `constraint`, `constraintCount`, `childAlignment`. |
| `HorizontalLayoutGroup`, `VerticalLayoutGroup`, `HorizontalOrVerticalLayoutGroup`, `LayoutGroup` | `spacing`, `childAlignment`, `childForceExpandWidth`/Height, `childControlWidth`/Height. |
| `Image` | `sprite`, `color`, `type`, `fillMethod`, `fillAmount`, `preserveAspect`, `raycastTarget`. |
| `InputField` | `text`, `placeholder`, `characterLimit`, `contentType`, `lineType`, `onValueChanged`, `onEndEdit`, `ActivateInputField`, `DeactivateInputField`, `Select`. |
| `LayoutElement` | `preferredWidth`, `preferredHeight`, `minWidth`, `minHeight`, `flexibleWidth`, `flexibleHeight`, `ignoreLayout`. |
| `Mask` | `showMaskGraphic`, `IsRaycastLocationValid`. |
| `MaskableGraphic` | Flagget `maskable` angir om underordnet grafikk kan maskeres. |
| `Outline`, `Shadow` | `effectColor`, `effectDistance`, `useGraphicAlpha`. |
| `Scrollbar` | `value`, `size`, `numberOfSteps`, `direction`, `onValueChanged`. |
| `Selectable` | Basistype for grensesnittelementer som kan velges, med `interactable`, `targetGraphic`, `transition`, `colors`, `spriteState`, `animationTriggers`, `navigation` og `Select`. |
| `Slider` | `minValue`, `maxValue`, `value`, `wholeNumbers`, `direction`, `onValueChanged`. |
| `Text` | `text`, `font`, `fontSize`, `fontStyle`, `alignment`, `color`, `supportRichText`, `horizontalOverflow`, `verticalOverflow`, `resizeTextForBestFit`. |
| `Toggle` | `isOn`, `group`, `graphic`, `onValueChanged`. |
| `ToggleGroup` | `allowSwitchOff`, `NotifyToggleOn`, `AnyTogglesOn`, `ActiveToggles`, `SetAllTogglesOff`. |
