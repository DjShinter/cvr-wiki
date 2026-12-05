---
title: "Bindinger for UnityEngine"
description: "Unity-typer som er tilgjengelige fra Lua i ChilloutVR gjennom modulene UnityEngine, UnityEngine.AI og UnityEngine.UI."
tags: [lua, api, bindings, unity]
source: "ABI.Scripting.CVRSTL.Common.Modules.UnityEngineLuaModule (Assembly-CSharp.dll)"
sourceHash: "16facd4ab164"
---

Det meste skriptet ditt gjør i scenen, går gjennom disse tre modulene. `require("UnityEngine")` gir deg de grunnleggende Unity-typene, som omfatter matematiske strukturer, GameObject-objekter, gjengivelse, animasjon, fysikk, lyd og partikler. `require("UnityEngine.AI")` gir deg typene for navigasjon, og `require("UnityEngine.UI")` gir deg uGUI-komponentene. Medlemmene beholder navnene de har i Unity. Som regel kan du bare endre objekter i ditt eget innhold.

[Bindingsoversikten](./bindings) forklarer hvordan innpakningene fungerer. Tilgangsreglene står under [Kontekst og tillatelser](./context-and-permissions). Gjeldende spillbygg bruker Unity 6, så innpakningene har nyere Unity-medlemmer, blant annet `PhysicsMaterial` (som erstatter `PhysicMaterial`), `transformHandle`, `GetEntityId` og `Time.timeAsRational`.

## `UnityEngine`

```lua
UnityEngine = require("UnityEngine")
```

Dette er den største modulen. Hver rad gir en kort oversikt over en innpakning. Hvis raden oppgir en innpakningsklasse, finner du den fullstendige medlemslisten i den klassen i gjeldende spillbygg.

### Grunnleggende matematikk og geometri (strukturer)

Disse typene er tilgjengelige som `_LUASTRUCT_Scripted<Name>` og sendes som verdier. Modulen har også konstruktører for dem, for eksempel `UnityEngine.NewVector3(x, y, z)` og `UnityEngine.NewQuaternion(...)`.

| Innpakket type | Medlemmer |
| --- | --- |
| `Vector2` | `x`, `y`, samt regneoperasjoner, skalarprodukt, lineær interpolasjon og lengde. Se `_LUASTRUCT_ScriptedVector2`. |
| `Vector2Int` | 2D-vektor med heltall. |
| `Vector3` | `x`, `y`, `z` og et bredt utvalg av matematiske operasjoner (`Cross`, `Dot`, `Lerp`, `Slerp`, `Project`, `Reflect`, `Distance`, `magnitude`, `normalized`). |
| `Vector3Int` | 3D-vektor med heltall. |
| `Vector4` | `x`, `y`, `z`, `w`, samt lineær interpolasjon, projeksjon, skalarprodukt og avstand. |
| `Quaternion` | `x`, `y`, `z`, `w` og `Euler`, `AngleAxis`, `LookRotation`, `Slerp`, `Inverse`, `RotateTowards`. |
| `Matrix4x4` | Grunnleggende funksjoner for 4 × 4-matriser. |
| `Color` | `r`, `g`, `b`, `a` og `Lerp`, `HSVToRGB`, `RGBToHSV`. |
| `Color32` | Farge med én byte per kanal. |
| `Rect` | `x`, `y`, `width`, `height`, `Contains`, `Overlaps`. |
| `RectInt` | Rektangel med heltallskoordinater. |
| `RectOffset` | Marger til venstre, høyre, øverst og nederst. |
| `Bounds` | Aksejustert omsluttende boks med `center`, `extents`, `size`, `Contains`, `Encapsulate`, `Expand`, `Intersects` og `SqrDistance`. |
| `BoundsInt` | Aksejustert omsluttende boks med heltall. |
| `BoneWeight` | Tuppel med beinvekter for et mesh med skinning. |
| `BoundingSphere` | Sentrum og radius. |
| `RaycastHit`, `RaycastHit2D` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `textureCoord`. |
| `ContactPoint` | Kontaktpunkt ved kollisjon (`point`, `normal`, `separation`, `thisCollider`, `otherCollider`). |
| `ConstraintSource` | `sourceTransform`, `weight`. |
| `JointDrive`, `JointLimits`, `JointMotor`, `JointSpring`, `SoftJointLimit`, `SoftJointLimitSpring` | Strukturer med parametere for fysikkledd. |
| `ArticulationDrive` | Parametere for drivenheten i et ArticulationBody. |
| `SphericalHarmonicsL2` | Koeffisienter for proben som representerer omgivelseslyset. |
| `WheelHit` | Måling av bakkekontakten til en WheelCollider. |
| `LayerMask` | Hjelpefunksjoner for lagmasker. |

### Statiske hjelpefunksjoner

Du bruker dem via modulens ene instans, for eksempel med `UnityEngine.Mathf.Sin(x)`.

| Innpakket type | Medlemmer |
| --- | --- |
| `Mathf` | Alle de statiske medlemmene i Unitys `Mathf`, blant annet `Sin`, `Cos`, `Lerp`, `Clamp`, `PerlinNoise` og `Approximately`. |
| `Time` | `time`, `deltaTime`, `fixedDeltaTime`, `timeScale`, `frameCount`. |
| `Random` | `value`, `Range`, `insideUnitSphere`, `onUnitSphere`, `rotation`. |
| `Physics` | `Raycast`, `SphereCast`, `BoxCast`, `OverlapSphere`, `CheckSphere`, `gravity`. Se `_LUAINSTANCE_ScriptedPhysics`. |
| `Graphics` | Hjelpefunksjoner for blit og tegning. |
| `ColorUtility` | `TryParseHtmlString`, `ToHtmlStringRGB`. |
| `AnimatorUtility` | Slår optimalisering av eller på for transformasjoner i Humanoid-rigger. |
| `AudioRenderer`, `AudioSettings` | Avspillingsinnstillinger. |
| `RenderSettings` | Skyboks, omgivelseslys og tåke. |
| `Compass` | Kompass for mobilenheter. Det er tilgjengelig, men kan være uten effekt i skrivebordsmodus. |

### GameObject-hierarki, komponenter og transformasjoner

| Innpakket type | Medlemmer (oversikt) |
| --- | --- |
| `UnityEngine.Object` | Basistype for alle Unity-objekter. `name`, `GetInstanceID`, `ToString`, `Destroy`, `DestroyImmediate` (med tilgangskontroll) og likhetssammenligning. |
| `GameObject` | `name`, `tag`, `layer`, `activeSelf`, `activeInHierarchy`, `transform`, `SetActive`, `AddComponent(typeName)`, `GetComponent(typeName)`, `GetComponentInChildren`, `GetComponents`, `TryGetComponent`. Oppslag går via de felles [hjelpefunksjonene for komponentoppslag](./bindings#component-helpers). |
| `Transform` | `position`, `localPosition`, `rotation`, `localRotation`, `eulerAngles`, `localScale`, `parent`, `forward`, `up`, `right`, `Translate`, `Rotate`, `LookAt`, `Find`, iterasjon over underobjekter, `DetachChildren`, `SetParent`, `SetSiblingIndex`, `InverseTransformPoint`, `TransformDirection`. Se `_LUAINSTANCE_ScriptedTransform`. |
| `RectTransform` | Legger til `anchoredPosition`, `sizeDelta`, `pivot`, `anchorMin`, `anchorMax`, `offsetMin`, `offsetMax`, `GetWorldCorners` og `GetLocalCorners`. Se `_LUAINSTANCE_ScriptedRectTransform`. |
| `Component`, `Behaviour`, `MonoBehaviour`, `ScriptableObject`, `StateMachineBehaviour`, `TrackedReference` | Medlemmer i basisklassene, hovedsakelig `gameObject`, `transform`, `enabled` og likhetssammenligning. |

### Gjengivelse og mesh

| Innpakket type | Merknader |
| --- | --- |
| `Renderer`, `MeshRenderer`, `SkinnedMeshRenderer`, `BillboardRenderer`, `CanvasRenderer` | `enabled`, `material`, `sharedMaterial`, `materials`, `bounds`, `sortingLayer`, `sortingOrder`, `receiveShadows`, `shadowCastingMode`. Når du setter `material`, byttes materialet ut. Det krever `SELF`-tilgang. Se `_LUAINSTANCE_ScriptedMeshRenderer` og `_LUAINSTANCE_ScriptedSkinnedMeshRenderer`. |
| `Mesh` | `vertices`, `normals`, `tangents`, `uv`, `uv2` til `uv8`, `colors`, `triangles`, `bounds`, `bindposes`, `boneWeights`, `blendShapeCount`, `GetBlendShapeName`, `SetVertices`, `SetTriangles`, `RecalculateNormals`, `RecalculateBounds`, `Clear`. Se `_LUAINSTANCE_ScriptedMesh`. |
| `MeshFilter` | `mesh`, `sharedMesh`. |
| `Material` | `color`, `mainTexture`, `mainTextureOffset`, `mainTextureScale`, `shader`, `SetColor`, `SetFloat`, `SetInt`, `SetVector`, `SetMatrix`, `SetTexture`, `GetColor`, `GetFloat`, `GetVector`, `HasProperty`, `EnableKeyword`, `DisableKeyword`. |
| `Texture`, `Texture2D`, `Texture3D`, `RenderTexture`, `Cubemap`, `CubemapArray`, `GraphicsTexture` | Grunnleggende teksturtyper med `width`, `height`, `format`, `filterMode` og `wrapMode`. `GraphicsTexture` (`UnityEngine.Rendering.GraphicsTexture`) er ny i gjeldende spillbygg. `Texture2D` legger til `SetPixel`, `SetPixels`, `GetPixel`, `Apply`, `EncodeToPNG`, `EncodeToJPG` og `LoadImage`. |
| `Shader` | `Find(name)`, `isSupported`, `passCount`, `renderQueue`. |
| `Camera` | Se `_LUAINSTANCE_ScriptedCamera` for alle medlemmene, blant annet `fieldOfView`, `nearClipPlane`, `farClipPlane`, `orthographic`, `orthographicSize`, `clearFlags`, `backgroundColor`, `cullingMask`, `targetTexture`, `Render`, `ScreenPointToRay`, `WorldToScreenPoint`, `ScreenToWorldPoint`, `ViewportToWorldPoint` og mange skrivebeskyttede egenskaper for gjengivelsesløpet. |
| `Canvas` | `renderMode`, `worldCamera`, `sortingOrder`, `pixelPerfect`, `planeDistance`. |
| `CanvasGroup` | `alpha`, `interactable`, `blocksRaycasts`. |
| `LookAtConstraint`, `AimConstraint`, `ParentConstraint`, `PositionConstraint`, `RotationConstraint`, `ScaleConstraint` | `weight`, `constraintActive`, `AddSource`, `RemoveSource`, `SetSource`. |
| `Gradient` | `colorKeys`, `alphaKeys`, `Evaluate`, `mode`. |
| `ScriptableCullingParameters` | Struktur med parametere for utsiling av objekter før gjengivelse. |

### Animasjon

| Innpakket type | Merknader |
| --- | --- |
| `Animator` | `runtimeAnimatorController`, `avatar`, `rootPosition`, `rootRotation`, `applyRootMotion`, `speed`, `updateMode`, `cullingMode`, `GetFloat`/`SetFloat`, `GetBool`/`SetBool`, `GetInteger`/`SetInteger`, `SetTrigger`, `ResetTrigger`, `IsInTransition`, `Play`, `CrossFade`, `GetCurrentAnimatorStateInfo`, `GetLayerWeight`, `SetLayerWeight`, `GetIKPosition`, `SetIKPosition`, `SetIKRotation`, `GetBoneTransform`. |
| `Animation` | Eldre animasjonskomponent (play, crossfade, IsPlaying). |
| `AnimationClip` | `name`, `length`, `frameRate`, `wrapMode`, `events`. |
| `AnimationCurve` | `keys`, `Evaluate`, `AddKey`, `MoveKey`. |
| `AnimationEvent` | `functionName`, `time`, `floatParameter`, `intParameter`, `stringParameter`. |
| `AnimationState` | Animasjonstilstand for den eldre animasjonskomponenten. |
| `AnimatorOverrideController`, `RuntimeAnimatorController` | Ressurser for Animator-kontrollere. AnimatorOverrideController har indeksereren `this[clipName]`. |
| `AnimatorControllerParameter` | `name`, `type`, `defaultFloat`, `defaultInt`, `defaultBool`. |
| `Avatar`, `AvatarMask` | Avatarressurs og maske for Humanoid. |
| `Motion` | Basistype for bevegelser i et Blend Tree. |

Strukturene `AnimatorClipInfo`, `AnimatorStateInfo` og `AnimatorTransitionInfo` har også innpakninger. Dette er verditypene du får tilbake når du spør Animator om klipp, tilstander eller overganger.

### Fysikk

| Innpakket type | Merknader |
| --- | --- |
| `Rigidbody` | `mass`, `drag`, `angularDrag`, `useGravity`, `isKinematic`, `velocity`, `angularVelocity`, `position`, `rotation`, `AddForce`, `AddTorque`, `AddForceAtPosition`, `MovePosition`, `MoveRotation`, `Sleep`, `WakeUp`, `IsSleeping`. |
| `ArticulationBody` | Innpakning for leddkjeder i Physics-X med innstillinger for drivenheter og ledd, `linearVelocity` og `AddForce`. |
| `Collider`, `BoxCollider`, `SphereCollider`, `CapsuleCollider`, `MeshCollider`, `WheelCollider`, `TerrainCollider`, `CharacterController` | `enabled`, `isTrigger`, `material`, `sharedMaterial`, `bounds` og størrelsesfelt som avhenger av typen (`size`, `radius`, `center`, `height`). |
| `CharacterJoint`, `ConfigurableJoint`, `FixedJoint`, `HingeJoint`, `SpringJoint`, `Joint` | Standardmedlemmer for fysikkledd. `connectedBody`, `anchor`, `breakForce`, `xMotion`, `yMotion`, `zMotion` og drivenhet per akse. |
| `Collision`, `Collision2D` | Kollisjonsdata med `relativeVelocity`, `contacts`, `impulse`, `gameObject`, `transform` og `rigidbody`. |
| `Cloth` | Komponent som simulerer tøy. |
| `ConstantForce`, `ConstantForce2D` | Påfører en konstant kraft. |
| `PhysicsMaterial2D` | Fysikkmateriale for 2D. |
| `PhysicsUpdateBehaviour2D` | Basistype for effektorer i 2D. |

### 2D-fysikk

| Innpakket type | Merknader |
| --- | --- |
| `AnchoredJoint2D`, `Joint2D` | Basistyper for ledd i 2D. |
| `AreaEffector2D`, `BuoyancyEffector2D`, `Effector2D` | Feltbaserte effektorer i 2D. |
| `BoxCollider2D`, `CapsuleCollider2D`, `CircleCollider2D`, `CompositeCollider2D`, `Collider2D` | 2D-kolliderere med `size`, `radius`, `edgeRadius`, `usedByComposite` og metoder for kontaktoppslag. |

### Lyd

| Innpakket type | Merknader |
| --- | --- |
| `AudioSource` | `clip`, `outputAudioMixerGroup`, `volume`, `pitch`, `mute`, `loop`, `priority`, `spatialBlend`, `dopplerLevel`, `rolloffMode`, `minDistance`, `maxDistance`, `Play`, `PlayOneShot`, `Stop`, `Pause`, `UnPause`, `isPlaying`, `time`, `timeSamples`. |
| `AudioListener` | `volume`, `pause`. |
| `AudioClip` | `length`, `samples`, `channels`, `frequency`, `loadState`, `GetData`, `SetData`. |
| `AudioReverbZone` | Forhåndsinnstilt romklang for en sone. |
| `AudioBehaviour` | Basisklasse. |

### Partikler

Innpakningen for `ParticleSystem` har disse nøstede strukturene. `Burst`, `ColliderData`, `CollisionModule`, `ColorBySpeedModule`, `ColorOverLifetimeModule`, `CustomDataModule`, `EmissionModule`, `EmitParams`, `ExternalForcesModule`, `ForceOverLifetimeModule`, `InheritVelocityModule`, `LifetimeByEmitterSpeedModule`, `LightsModule`, `LimitVelocityOverLifetimeModule`, `SubEmittersModule`, `MinMaxGradient`, `NoiseModule`, `Particle`, `PlaybackState`, `RotationBySpeedModule`, `RotationOverLifetimeModule`, `ShapeModule`, `SizeBySpeedModule`, `SizeOverLifetimeModule`, `TextureSheetAnimationModule`, `TrailModule`, `Trails`, `VelocityOverLifetimeModule`. Hver struktur svarer til Unity-modulen med samme navn og gir deg tilgang til modulens vekslevalg og animasjonskurver. Den fullstendige medlemslisten finner du i `_LUAINSTANCE_ScriptedParticleSystem`.

### Øvrige typer, scener og ressurser

| Innpakket type | Merknader |
| --- | --- |
| `Scene` | Scenestruktur med `name`, `path`, `buildIndex`, `rootCount` og `GetRootGameObjects`. |
| `TextMesh` | Eldre 3D-tekst med `text`, `font`, `fontSize`, `color` og `alignment`. |
| `BillboardAsset` | Billboard som brukes til å vise trær eller erstatte 3D-modeller på avstand. |

## `UnityEngine.AI`

```lua
UnityEngineAI = require("UnityEngine.AI")
```

| Innpakket type | Kort beskrivelse |
| --- | --- |
| `NavMesh` | Globale, statiske hjelpefunksjoner for oppslag i NavMesh, med `SamplePosition`, `Raycast`, `CalculatePath`, `FindClosestEdge`, `allAreas`, `GetAreaNames` og funksjoner for forbindelser (`IsLinkActive`, `SetLinkActive`, `IsLinkOccupied`, `IsLinkValid`, `GetLinkOwner`, `SetLinkOwner`). Du finner dem under `UnityEngineAI.NavMesh.*`. Se `_LUASTATIC_ScriptedNavMesh`. |
| `NavMeshAgent` | Agentkomponent med `destination`, `speed`, `angularSpeed`, `acceleration`, `stoppingDistance`, `SetDestination`, `ResetPath`, `Warp`, `isStopped`, `remainingDistance` og `pathStatus`. Se `_LUAINSTANCE_ScriptedNavMeshAgent`. |
| `NavMeshData` | Ressurs med bakt NavMesh. |
| `NavMeshHit` | Resultatstruktur fra `SamplePosition` eller `Raycast` med `position`, `normal`, `distance`, `mask` og `hit`. |

## `UnityEngine.UI`

```lua
UI = require("UnityEngine.UI")
```

| Innpakket type | Kort beskrivelse |
| --- | --- |
| `UIBehaviour` | Basisklasse for uGUI med `IsActive` og `IsDestroyed`. |
| `AnimationTriggers` | Samling av utløsernavn for `Selectable` (`normalTrigger`, `highlightedTrigger`, `pressedTrigger`, `selectedTrigger`, `disabledTrigger`). |
| `BaseMeshEffect` | Basistype for grensesnitteffekter som endrer mesh. |
| `BaseRaycaster` | Basistype for strålekast i brukergrensesnittet. |
| `Button` | Hendelsen `onClick`, `interactable`, overgang og `OnSubmit`. Se `_LUAINSTANCE_ScriptedButton`. |
| `CanvasScaler` | `uiScaleMode`, `referenceResolution`, `screenMatchMode`, `matchWidthOrHeight`, `dynamicPixelsPerUnit`. |
| `Dropdown` | `value`, `options`, `captionText`, `captionImage`, `itemText`, `itemImage`, `template`, `onValueChanged`. |
| `FontData` | Struktur for tekststil med `font`, `fontSize`, `fontStyle` og `alignment`. |
| `Graphic` | Basistype for grafikk i brukergrensesnittet. `color`, `material`, `raycastTarget`, `canvas`, `SetVerticesDirty`, `SetLayoutDirty`. |
| `GraphicRaycaster` | Strålekast på Canvas med `ignoreReversedGraphics` og `blockingObjects`. |
| `GridLayoutGroup` | `cellSize`, `spacing`, `startCorner`, `startAxis`, `constraint`, `constraintCount`, `childAlignment`. |
| `HorizontalLayoutGroup`, `VerticalLayoutGroup`, `HorizontalOrVerticalLayoutGroup`, `LayoutGroup` | `spacing`, `childAlignment`, `childForceExpandWidth`/Height, `childControlWidth`/Height. |
| `Image` | `sprite`, `color`, `type`, `fillMethod`, `fillAmount`, `preserveAspect`, `raycastTarget`. |
| `InputField` | `text`, `placeholder`, `characterLimit`, `contentType`, `lineType`, `onValueChanged`, `onEndEdit`, `ActivateInputField`, `DeactivateInputField`, `Select`. |
| `LayoutElement` | `preferredWidth`, `preferredHeight`, `minWidth`, `minHeight`, `flexibleWidth`, `flexibleHeight`, `ignoreLayout`. |
| `Mask` | `showMaskGraphic`, `IsRaycastLocationValid`. |
| `MaskableGraphic` | Flagget `maskable` for underordnet grafikk. |
| `Outline`, `Shadow` | `effectColor`, `effectDistance`, `useGraphicAlpha`. |
| `Scrollbar` | `value`, `size`, `numberOfSteps`, `direction`, `onValueChanged`. |
| `Selectable` | Basistype for valgbare grensesnittelementer med `interactable`, `targetGraphic`, `transition`, `colors`, `spriteState`, `animationTriggers`, `navigation` og `Select`. |
| `Slider` | `minValue`, `maxValue`, `value`, `wholeNumbers`, `direction`, `onValueChanged`. |
| `Text` | `text`, `font`, `fontSize`, `fontStyle`, `alignment`, `color`, `supportRichText`, `horizontalOverflow`, `verticalOverflow`, `resizeTextForBestFit`. |
| `Toggle` | `isOn`, `group`, `graphic`, `onValueChanged`. |
| `ToggleGroup` | `allowSwitchOff`, `NotifyToggleOn`, `AnyTogglesOn`, `ActiveToggles`, `SetAllTogglesOff`. |
