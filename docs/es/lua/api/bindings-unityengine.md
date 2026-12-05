---
title: "Enlaces de UnityEngine"
description: "Tipos de Unity disponibles en Lua de ChilloutVR mediante los módulos UnityEngine, UnityEngine.AI y UnityEngine.UI."
tags: [lua, api, bindings, unity]
source: "ABI.Scripting.CVRSTL.Common.Modules.UnityEngineLuaModule (Assembly-CSharp.dll)"
sourceHash: "16facd4ab164"
---

La mayoría de las operaciones que hace un script en la escena pasan por estos tres módulos. `require("UnityEngine")` da acceso a los tipos básicos de Unity (estructuras matemáticas, instancias de GameObject, renderizado, animación, física, audio y partículas). `require("UnityEngine.AI")` da acceso a los tipos de navegación y `require("UnityEngine.UI")` a los componentes de uGUI. Los miembros expuestos conservan sus nombres de Unity. Por lo general, solo puedes modificar objetos que estén dentro de tu propio contenido.

El [catálogo de enlaces de la API](./bindings) explica cómo funcionan las clases envolventes. En [Contexto y permisos](./context-and-permissions) puedes consultar las reglas de acceso. La versión actual del juego usa Unity 6. Las clases envolventes incluyen miembros más recientes de Unity, como `PhysicsMaterial` (que sustituye a `PhysicMaterial`), `transformHandle`, `GetEntityId` y `Time.timeAsRational`.

## `UnityEngine`

```lua
UnityEngine = require("UnityEngine")
```

Este es el módulo más grande. Cada fila resume una clase envolvente. Si la fila indica el nombre de la clase, puedes consultarla para ver la lista exacta de miembros disponibles en la versión actual del juego.

### Matemáticas y geometría básicas (estructuras)

Estas estructuras se exponen como `_LUASTRUCT_Scripted<Name>` y se pasan por valor. Puedes crearlas con constructores del módulo, como `UnityEngine.NewVector3(x, y, z)` y `UnityEngine.NewQuaternion(...)`.

| Tipo expuesto | Miembros |
| --- | --- |
| `Vector2` | `x` y `y`. Operaciones aritméticas, producto escalar, interpolación lineal y magnitud. Consulta `_LUASTRUCT_ScriptedVector2`. |
| `Vector2Int` | Vector 2D de enteros. |
| `Vector3` | `x`, `y` y `z`. Operaciones matemáticas completas (`Cross`, `Dot`, `Lerp`, `Slerp`, `Project`, `Reflect`, `Distance`, `magnitude`, `normalized`). |
| `Vector3Int` | Vector 3D de enteros. |
| `Vector4` | `x`, `y`, `z` y `w`. Interpolación lineal, proyección, producto escalar y distancia. |
| `Quaternion` | `x`, `y`, `z` y `w`. `Euler`, `AngleAxis`, `LookRotation`, `Slerp`, `Inverse`, `RotateTowards`. |
| `Matrix4x4` | Operaciones básicas con matrices de 4 × 4. |
| `Color` | `r`, `g`, `b` y `a`. `Lerp`, `HSVToRGB`, `RGBToHSV`. |
| `Color32` | Color con un byte por canal. |
| `Rect` | `x`, `y`, `width`, `height`, `Contains`, `Overlaps`. |
| `RectInt` | Rectángulo con coordenadas y dimensiones enteras. |
| `RectOffset` | Márgenes izquierdo, derecho, superior e inferior. |
| `Bounds` | Caja delimitadora alineada con los ejes. `center`, `extents`, `size`, `Contains`, `Encapsulate`, `Expand`, `Intersects`, `SqrDistance`. |
| `BoundsInt` | Caja delimitadora alineada con los ejes, con valores enteros. |
| `BoneWeight` | Tupla de pesos de huesos de una malla deformable. |
| `BoundingSphere` | Centro y radio. |
| `RaycastHit`, `RaycastHit2D` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `textureCoord`. |
| `ContactPoint` | Contacto de una colisión (`point`, `normal`, `separation`, `thisCollider`, `otherCollider`). |
| `ConstraintSource` | `sourceTransform`, `weight`. |
| `JointDrive`, `JointLimits`, `JointMotor`, `JointSpring`, `SoftJointLimit`, `SoftJointLimitSpring` | Estructuras de parámetros de articulaciones físicas. |
| `ArticulationDrive` | Parámetros de accionamiento de un cuerpo articulado. |
| `SphericalHarmonicsL2` | Coeficientes de la sonda de iluminación ambiental. |
| `WheelHit` | Datos del contacto entre el colisionador de una rueda y el suelo. |
| `LayerMask` | Funciones auxiliares para máscaras de bits de capas. |

### Funciones auxiliares estáticas

Accede a estas funciones mediante la instancia única del módulo. Un ejemplo es `UnityEngine.Mathf.Sin(x)`.

| Tipo expuesto | Miembros |
| --- | --- |
| `Mathf` | Todos los miembros estáticos de `Mathf` en Unity. Entre ellos están `Sin`, `Cos`, `Lerp`, `Clamp`, `PerlinNoise` y `Approximately`. |
| `Time` | `time`, `deltaTime`, `fixedDeltaTime`, `timeScale`, `frameCount`. |
| `Random` | `value`, `Range`, `insideUnitSphere`, `onUnitSphere`, `rotation`. |
| `Physics` | `Raycast`, `SphereCast`, `BoxCast`, `OverlapSphere`, `CheckSphere`, `gravity`. Consulta `_LUAINSTANCE_ScriptedPhysics`. |
| `Graphics` | Funciones auxiliares de copia y dibujo. |
| `ColorUtility` | `TryParseHtmlString`, `ToHtmlStringRGB`. |
| `AnimatorUtility` | Aplica o revierte la optimización de las transformaciones de un humanoide. |
| `AudioRenderer`, `AudioSettings` | Ajustes de reproducción. |
| `RenderSettings` | Skybox, iluminación ambiental y niebla. |
| `Compass` | Brújula para dispositivos móviles. Está disponible, aunque puede no tener efecto en el modo de escritorio. |

### Jerarquía de GameObject, componentes y transformaciones

| Tipo expuesto | Miembros (resumen) |
| --- | --- |
| `UnityEngine.Object` | Clase base de todos los objetos de Unity. `name`, `GetInstanceID`, `ToString`, `Destroy`, `DestroyImmediate` (sujeto a permisos) y comparación de igualdad. |
| `GameObject` | `name`, `tag`, `layer`, `activeSelf`, `activeInHierarchy`, `transform`, `SetActive`, `AddComponent(typeName)`, `GetComponent(typeName)`, `GetComponentInChildren`, `GetComponents`, `TryGetComponent`. Las búsquedas de componentes usan las [funciones auxiliares compartidas](./bindings#component-helpers). |
| `Transform` | `position`, `localPosition`, `rotation`, `localRotation`, `eulerAngles`, `localScale`, `parent`, `forward`, `up`, `right`, `Translate`, `Rotate`, `LookAt`, `Find`, recorrido de los hijos, `DetachChildren`, `SetParent`, `SetSiblingIndex`, `InverseTransformPoint`, `TransformDirection`. Consulta `_LUAINSTANCE_ScriptedTransform`. |
| `RectTransform` | Añade `anchoredPosition`, `sizeDelta`, `pivot`, `anchorMin`, `anchorMax`, `offsetMin`, `offsetMax`, `GetWorldCorners` y `GetLocalCorners`. Consulta `_LUAINSTANCE_ScriptedRectTransform`. |
| `Component`, `Behaviour`, `MonoBehaviour`, `ScriptableObject`, `StateMachineBehaviour`, `TrackedReference` | Miembros de las clases base. Principalmente `gameObject`, `transform`, `enabled` y comparación de igualdad. |

### Renderizado y mallas

| Tipo expuesto | Notas |
| --- | --- |
| `Renderer`, `MeshRenderer`, `SkinnedMeshRenderer`, `BillboardRenderer`, `CanvasRenderer` | `enabled`, `material`, `sharedMaterial`, `materials`, `bounds`, `sortingLayer`, `sortingOrder`, `receiveShadows`, `shadowCastingMode`. Al asignar `material` se sustituye el material. La asignación solo se permite en el alcance `SELF`. Consulta `_LUAINSTANCE_ScriptedMeshRenderer` y `_LUAINSTANCE_ScriptedSkinnedMeshRenderer`. |
| `Mesh` | `vertices`, `normals`, `tangents`, `uv`, de `uv2` a `uv8`, `colors`, `triangles`, `bounds`, `bindposes`, `boneWeights`, `blendShapeCount`, `GetBlendShapeName`, `SetVertices`, `SetTriangles`, `RecalculateNormals`, `RecalculateBounds`, `Clear`. Consulta `_LUAINSTANCE_ScriptedMesh`. |
| `MeshFilter` | `mesh`, `sharedMesh`. |
| `Material` | `color`, `mainTexture`, `mainTextureOffset`, `mainTextureScale`, `shader`, `SetColor`, `SetFloat`, `SetInt`, `SetVector`, `SetMatrix`, `SetTexture`, `GetColor`, `GetFloat`, `GetVector`, `HasProperty`, `EnableKeyword`, `DisableKeyword`. |
| `Texture`, `Texture2D`, `Texture3D`, `RenderTexture`, `Cubemap`, `CubemapArray`, `GraphicsTexture` | Tipos básicos de textura. Exponen `width`, `height`, `format`, `filterMode` y `wrapMode`. `GraphicsTexture` (`UnityEngine.Rendering.GraphicsTexture`) se incorporó en la versión actual del juego. `Texture2D` añade `SetPixel`, `SetPixels`, `GetPixel`, `Apply`, `EncodeToPNG`, `EncodeToJPG` y `LoadImage`. |
| `Shader` | `Find(name)`, `isSupported`, `passCount`, `renderQueue`. |
| `Camera` | Consulta `_LUAINSTANCE_ScriptedCamera` para ver todos los miembros. Incluye `fieldOfView`, `nearClipPlane`, `farClipPlane`, `orthographic`, `orthographicSize`, `clearFlags`, `backgroundColor`, `cullingMask`, `targetTexture`, `Render`, `ScreenPointToRay`, `WorldToScreenPoint`, `ScreenToWorldPoint`, `ViewportToWorldPoint` y muchas propiedades de solo lectura del proceso de renderizado. |
| `Canvas` | `renderMode`, `worldCamera`, `sortingOrder`, `pixelPerfect`, `planeDistance`. |
| `CanvasGroup` | `alpha`, `interactable`, `blocksRaycasts`. |
| `LookAtConstraint`, `AimConstraint`, `ParentConstraint`, `PositionConstraint`, `RotationConstraint`, `ScaleConstraint` | `weight`, `constraintActive`, `AddSource`, `RemoveSource`, `SetSource`. |
| `Gradient` | `colorKeys`, `alphaKeys`, `Evaluate`, `mode`. |
| `ScriptableCullingParameters` | Estructura de parámetros de la fase de descarte del renderizado. |

### Animación

| Tipo expuesto | Notas |
| --- | --- |
| `Animator` | `runtimeAnimatorController`, `avatar`, `rootPosition`, `rootRotation`, `applyRootMotion`, `speed`, `updateMode`, `cullingMode`, `GetFloat`/`SetFloat`, `GetBool`/`SetBool`, `GetInteger`/`SetInteger`, `SetTrigger`, `ResetTrigger`, `IsInTransition`, `Play`, `CrossFade`, `GetCurrentAnimatorStateInfo`, `GetLayerWeight`, `SetLayerWeight`, `GetIKPosition`, `SetIKPosition`, `SetIKRotation`, `GetBoneTransform`. |
| `Animation` | Componente de animación antiguo (reproducción, fundido entre animaciones e IsPlaying). |
| `AnimationClip` | `name`, `length`, `frameRate`, `wrapMode`, `events`. |
| `AnimationCurve` | `keys`, `Evaluate`, `AddKey`, `MoveKey`. |
| `AnimationEvent` | `functionName`, `time`, `floatParameter`, `intParameter`, `stringParameter`. |
| `AnimationState` | Estado del sistema de animación antiguo. |
| `AnimatorOverrideController`, `RuntimeAnimatorController` | Recursos de controlador del Animator. El controlador de sustitución tiene un indexador `this[clipName]`. |
| `AnimatorControllerParameter` | `name`, `type`, `defaultFloat`, `defaultInt`, `defaultBool`. |
| `Avatar`, `AvatarMask` | Recurso de avatar humanoide y máscara de avatar. |
| `Motion` | Clase base de los movimientos de un árbol de mezcla. |

Las estructuras `AnimatorClipInfo`, `AnimatorStateInfo` y `AnimatorTransitionInfo` también tienen clases envolventes. Son los tipos de valor que devuelven las consultas al Animator.

### Física

| Tipo expuesto | Notas |
| --- | --- |
| `Rigidbody` | `mass`, `drag`, `angularDrag`, `useGravity`, `isKinematic`, `velocity`, `angularVelocity`, `position`, `rotation`, `AddForce`, `AddTorque`, `AddForceAtPosition`, `MovePosition`, `MoveRotation`, `Sleep`, `WakeUp`, `IsSleeping`. |
| `ArticulationBody` | Clase envolvente para articulaciones de Physics-X. Expone los ajustes del accionamiento y de la articulación, `linearVelocity` y `AddForce`. |
| `Collider`, `BoxCollider`, `SphereCollider`, `CapsuleCollider`, `MeshCollider`, `WheelCollider`, `TerrainCollider`, `CharacterController` | `enabled`, `isTrigger`, `material`, `sharedMaterial`, `bounds` y campos de dimensiones específicos de cada tipo (`size`, `radius`, `center`, `height`). |
| `CharacterJoint`, `ConfigurableJoint`, `FixedJoint`, `HingeJoint`, `SpringJoint`, `Joint` | Miembros habituales de las articulaciones físicas. `connectedBody`, `anchor`, `breakForce`, `xMotion`, `yMotion`, `zMotion` y accionamiento por eje. |
| `Collision`, `Collision2D` | Datos de la colisión. `relativeVelocity`, `contacts`, `impulse`, `gameObject`, `transform`, `rigidbody`. |
| `Cloth` | Componente de simulación de tela. |
| `ConstantForce`, `ConstantForce2D` | Aplican una fuerza constante. |
| `PhysicsMaterial2D` | Material 2D. |
| `PhysicsUpdateBehaviour2D` | Clase base de los efectores 2D. |

### Física 2D

| Tipo expuesto | Notas |
| --- | --- |
| `AnchoredJoint2D`, `Joint2D` | Clases base de las articulaciones 2D. |
| `AreaEffector2D`, `BuoyancyEffector2D`, `Effector2D` | Efectores para campos 2D. |
| `BoxCollider2D`, `CapsuleCollider2D`, `CircleCollider2D`, `CompositeCollider2D`, `Collider2D` | Colisionadores 2D. `size`, `radius`, `edgeRadius`, `usedByComposite` y consultas de contacto. |

### Audio

| Tipo expuesto | Notas |
| --- | --- |
| `AudioSource` | `clip`, `outputAudioMixerGroup`, `volume`, `pitch`, `mute`, `loop`, `priority`, `spatialBlend`, `dopplerLevel`, `rolloffMode`, `minDistance`, `maxDistance`, `Play`, `PlayOneShot`, `Stop`, `Pause`, `UnPause`, `isPlaying`, `time`, `timeSamples`. |
| `AudioListener` | `volume`, `pause`. |
| `AudioClip` | `length`, `samples`, `channels`, `frequency`, `loadState`, `GetData`, `SetData`. |
| `AudioReverbZone` | Ajuste preestablecido de reverberación para una zona. |
| `AudioBehaviour` | Clase base. |

### Partículas

La clase envolvente de `ParticleSystem` incluye las estructuras anidadas `Burst`, `ColliderData`, `CollisionModule`, `ColorBySpeedModule`, `ColorOverLifetimeModule`, `CustomDataModule`, `EmissionModule`, `EmitParams`, `ExternalForcesModule`, `ForceOverLifetimeModule`, `InheritVelocityModule`, `LifetimeByEmitterSpeedModule`, `LightsModule`, `LimitVelocityOverLifetimeModule`, `SubEmittersModule`, `MinMaxGradient`, `NoiseModule`, `Particle`, `PlaybackState`, `RotationBySpeedModule`, `RotationOverLifetimeModule`, `ShapeModule`, `SizeBySpeedModule`, `SizeOverLifetimeModule`, `TextureSheetAnimationModule`, `TrailModule`, `Trails` y `VelocityOverLifetimeModule`. Cada una corresponde al módulo de Unity del mismo nombre y expone sus opciones de activación y curvas de animación. Consulta `_LUAINSTANCE_ScriptedParticleSystem` para ver todos los miembros.

### Escenas, recursos y otros tipos

| Tipo expuesto | Notas |
| --- | --- |
| `Scene` | Estructura de escena. `name`, `path`, `buildIndex`, `rootCount`, `GetRootGameObjects`. |
| `TextMesh` | Texto 3D del sistema antiguo. `text`, `font`, `fontSize`, `color`, `alignment`. |
| `BillboardAsset` | Plano orientado hacia la cámara que representa un árbol u otro objeto. |

## `UnityEngine.AI`

```lua
UnityEngineAI = require("UnityEngine.AI")
```

| Tipo expuesto | Resumen |
| --- | --- |
| `NavMesh` | Funciones estáticas globales para consultar la malla de navegación. `SamplePosition`, `Raycast`, `CalculatePath`, `FindClosestEdge`, `allAreas`, `GetAreaNames` y funciones auxiliares para enlaces (`IsLinkActive`, `SetLinkActive`, `IsLinkOccupied`, `IsLinkValid`, `GetLinkOwner`, `SetLinkOwner`). Se exponen mediante `UnityEngineAI.NavMesh.*`. Consulta `_LUASTATIC_ScriptedNavMesh`. |
| `NavMeshAgent` | Componente de agente de navegación. `destination`, `speed`, `angularSpeed`, `acceleration`, `stoppingDistance`, `SetDestination`, `ResetPath`, `Warp`, `isStopped`, `remainingDistance`, `pathStatus`. Consulta `_LUAINSTANCE_ScriptedNavMeshAgent`. |
| `NavMeshData` | Recurso de malla de navegación generada. |
| `NavMeshHit` | Estructura con el resultado de `SamplePosition` o `Raycast`. `position`, `normal`, `distance`, `mask`, `hit`. |

## `UnityEngine.UI`

```lua
UI = require("UnityEngine.UI")
```

| Tipo expuesto | Resumen |
| --- | --- |
| `UIBehaviour` | Clase base de uGUI con `IsActive` e `IsDestroyed`. |
| `AnimationTriggers` | Conjunto de nombres de activadores de `Selectable` (`normalTrigger`, `highlightedTrigger`, `pressedTrigger`, `selectedTrigger`, `disabledTrigger`). |
| `BaseMeshEffect` | Clase base de los efectos de interfaz que modifican mallas. |
| `BaseRaycaster` | Clase base de los componentes que lanzan rayos en la interfaz. |
| `Button` | Evento `onClick`, `interactable`, transición y `OnSubmit`. Consulta `_LUAINSTANCE_ScriptedButton`. |
| `CanvasScaler` | `uiScaleMode`, `referenceResolution`, `screenMatchMode`, `matchWidthOrHeight`, `dynamicPixelsPerUnit`. |
| `Dropdown` | `value`, `options`, `captionText`, `captionImage`, `itemText`, `itemImage`, `template`, `onValueChanged`. |
| `FontData` | Estructura de estilo de texto. `font`, `fontSize`, `fontStyle`, `alignment`. |
| `Graphic` | Clase base de los elementos renderizables de la interfaz. `color`, `material`, `raycastTarget`, `canvas`, `SetVerticesDirty`, `SetLayoutDirty`. |
| `GraphicRaycaster` | Lanza rayos para detectar elementos del Canvas. `ignoreReversedGraphics`, `blockingObjects`. |
| `GridLayoutGroup` | `cellSize`, `spacing`, `startCorner`, `startAxis`, `constraint`, `constraintCount`, `childAlignment`. |
| `HorizontalLayoutGroup`, `VerticalLayoutGroup`, `HorizontalOrVerticalLayoutGroup`, `LayoutGroup` | `spacing`, `childAlignment`, `childForceExpandWidth`/Height, `childControlWidth`/Height. |
| `Image` | `sprite`, `color`, `type`, `fillMethod`, `fillAmount`, `preserveAspect`, `raycastTarget`. |
| `InputField` | `text`, `placeholder`, `characterLimit`, `contentType`, `lineType`, `onValueChanged`, `onEndEdit`, `ActivateInputField`, `DeactivateInputField`, `Select`. |
| `LayoutElement` | `preferredWidth`, `preferredHeight`, `minWidth`, `minHeight`, `flexibleWidth`, `flexibleHeight`, `ignoreLayout`. |
| `Mask` | `showMaskGraphic`, `IsRaycastLocationValid`. |
| `MaskableGraphic` | Indicador `maskable` de los elementos gráficos hijos. |
| `Outline`, `Shadow` | `effectColor`, `effectDistance`, `useGraphicAlpha`. |
| `Scrollbar` | `value`, `size`, `numberOfSteps`, `direction`, `onValueChanged`. |
| `Selectable` | Clase base de los controles seleccionables de la interfaz. `interactable`, `targetGraphic`, `transition`, `colors`, `spriteState`, `animationTriggers`, `navigation`, `Select`. |
| `Slider` | `minValue`, `maxValue`, `value`, `wholeNumbers`, `direction`, `onValueChanged`. |
| `Text` | `text`, `font`, `fontSize`, `fontStyle`, `alignment`, `color`, `supportRichText`, `horizontalOverflow`, `verticalOverflow`, `resizeTextForBestFit`. |
| `Toggle` | `isOn`, `group`, `graphic`, `onValueChanged`. |
| `ToggleGroup` | `allowSwitchOff`, `NotifyToggleOn`, `AnyTogglesOn`, `ActiveToggles`, `SetAllTogglesOff`. |
