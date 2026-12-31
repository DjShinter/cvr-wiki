---
title: "Enlaces de UnityEngine"
description: "Tipos de Unity disponibles en Lua de ChilloutVR mediante los módulos UnityEngine, UnityEngine.AI y UnityEngine.UI."
tags: [lua, api, bindings, unity]
source: "ABI.Scripting.CVRSTL.Common.Modules.UnityEngineLuaModule (Assembly-CSharp.dll)"
sourceHash: "b7b9d572684d"
---

La mayoría de las operaciones de un script en la escena pasan por estos tres módulos. `require("UnityEngine")` da acceso a los tipos básicos de Unity (estructuras matemáticas, GameObject, renderizado, animación, física, audio y partículas), `require("UnityEngine.AI")` a los tipos de navegación y `require("UnityEngine.UI")` a los componentes de uGUI. Los miembros conservan los nombres de Unity, por lo que su funcionamiento se describe en la propia documentación de Unity. Se pueden consultar los miembros de cualquier objeto al que tenga acceso el script, pero los métodos de escritura y la mayoría de los métodos de modificación solo funcionan en objetos que pertenecen al mismo contenido que el script (en [Contexto y permisos](./context-and-permissions#reading-and-changing-objects) se enumeran las excepciones).

Solo está disponible una parte de cada tipo de Unity. Las tablas recogen los miembros más utilizados por los scripts, sin enumerar todas las sobrecargas. El uso de un miembro que no está disponible provoca un error. El juego usa Unity 6, por lo que Lua incluye nombres de Unity 6 como `Rigidbody.linearVelocity`, `linearDamping` y `angularDamping` (los antiguos `velocity`, `drag` y `angularDrag` siguen funcionando como alias), además de miembros más recientes como `GetEntityId` y `Time.timeAsRational`. El [catálogo de enlaces de la API](./bindings) explica cómo funcionan los valores, los operadores y los constructores. Las reglas de acceso se describen en [Contexto y permisos](./context-and-permissions).

## `UnityEngine` [#unityengine]

```lua
UnityEngine = require("UnityEngine")
```

Este es el módulo más amplio, por lo que cada fila resume un tipo sin enumerar todos sus miembros. Cuatro tipos solo funcionan en scripts de mundo: `Mesh`, `MeshFilter`, `CharacterController` y `RenderSettings`. Cualquier uso de estos tipos en un script de avatar o de prop provoca un error.

### Matemáticas y geometría básicas (estructuras) [#core-math--geometry-structs]

Estos tipos representan valores, por lo que al leer uno se obtiene una copia. Se pueden crear llamando al tipo, como en `UnityEngine.Vector3(x, y, z)`, o mediante la función correspondiente, como `UnityEngine.NewVector3(x, y, z)` y `UnityEngine.NewQuaternion(x, y, z, w)`.

| Tipo | Miembros |
| --- | --- |
| `Vector2` | `x`, `y`, operaciones aritméticas, producto escalar, interpolación lineal y magnitud. |
| `Vector2Int` | Vector 2D de componentes enteros. |
| `Vector3` | `x`, `y`, `z`, conjunto completo de operaciones matemáticas (`Cross`, `Dot`, `Lerp`, `Slerp`, `Project`, `Reflect`, `Distance`, `magnitude`, `normalized`). |
| `Vector3Int` | Vector 3D de componentes enteros. |
| `Vector4` | `x`, `y`, `z`, `w`, interpolación lineal, proyección, producto escalar y distancia. |
| `Quaternion` | `x`, `y`, `z`, `w`, `Euler`, `AngleAxis`, `LookRotation`, `Slerp`, `Inverse`, `RotateTowards`. |
| `Matrix4x4` | Operaciones básicas con matrices de 4 × 4. |
| `Color` | `r`, `g`, `b`, `a`, `Lerp`, `HSVToRGB`, `RGBToHSV`. |
| `Color32` | Color de un byte por canal. |
| `Rect` | `x`, `y`, `width`, `height`, `Contains`, `Overlaps`. |
| `RectInt` | Rectángulo de valores enteros. |
| `RectOffset` | Márgenes izquierdo, derecho, superior e inferior. |
| `Bounds` | Caja delimitadora alineada con los ejes: `center`, `extents`, `size`, `Contains`, `Encapsulate`, `Expand`, `Intersects`, `SqrDistance`. |
| `BoundsInt` | Caja delimitadora alineada con los ejes, de valores enteros. |
| `BoneWeight` | Tupla de pesos de los huesos que deforman una malla. |
| `BoundingSphere` | Centro y radio. |
| `RaycastHit`, `RaycastHit2D` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `textureCoord`. |
| `ContactPoint` | Contacto de una colisión (`point`, `normal`, `separation`, `thisCollider`, `otherCollider`). |
| `ConstraintSource` | `sourceTransform`, `weight`. |
| `JointDrive`, `JointLimits`, `JointMotor`, `JointSpring`, `SoftJointLimit`, `SoftJointLimitSpring` | Estructuras de parámetros de articulaciones de física. |
| `ArticulationDrive` | Parámetros de accionamiento de un cuerpo articulado. |
| `SphericalHarmonicsL2` | Coeficientes de la sonda de iluminación ambiental. |
| `WheelHit` | Datos del contacto del colisionador de una rueda con el suelo. |
| `LayerMask` | Funciones auxiliares para máscaras de bits de capas. |

### Funciones auxiliares estáticas [#static-helpers]

Se accede a estas funciones mediante la instancia única del módulo, por ejemplo `UnityEngine.Mathf.Sin(x)`.

| Tipo | Miembros |
| --- | --- |
| `Mathf` | Todos los miembros estáticos de `Mathf` de Unity: `Sin`, `Cos`, `Lerp`, `Clamp`, `PerlinNoise`, `Approximately`, etc. |
| `Time` | `time`, `deltaTime`, `fixedDeltaTime`, `timeScale`, `frameCount`. |
| `Random` | `value`, `Range`, `insideUnitSphere`, `onUnitSphere`, `rotation`. |
| `Physics` | `Raycast`, `SphereCast`, `BoxCast`, `Linecast`, `OverlapSphere`, `CheckSphere`, `gravity`, `AllLayers`. `IgnoreLayerCollision` solo funciona en scripts de mundo. Al especificar una posición y una dirección, `Raycast` recibe `(origin, direction, maxDistance, layerMask, queryTriggerInteraction)` y devuelve un indicador de impacto y el objeto `RaycastHit`. |
| `Graphics` | Funciones auxiliares de copia de texturas y dibujo. |
| `ColorUtility` | `TryParseHtmlString`, `ToHtmlStringRGB`. |
| `AnimatorUtility` | Permite optimizar las transformaciones humanoides o revertir la optimización. |
| `AudioRenderer`, `AudioSettings` | Configuración de reproducción. |
| `RenderSettings` | Solo para scripts de mundo. `skybox`, iluminación ambiental (`ambientLight`, `ambientMode` y otros miembros relacionados), niebla (`fog`, `fogColor`, `fogDensity` y otros relacionados). |
| `Compass` | Brújula de dispositivos móviles. Está disponible, aunque puede no tener efecto en modo de escritorio. |

### Jerarquía de GameObject, componentes y transformaciones [#gameobject-tree-components-transforms]

| Tipo | Miembros (resumen) |
| --- | --- |
| `UnityEngine.Object` | Tipo base de todos los objetos de Unity: `name`, `GetInstanceID`, `GetEntityId`, `ToString` y comparación de igualdad. No dispone de `Destroy`, por lo que los objetos se ocultan mediante `SetActive(false)`. |
| `GameObject` | `name`, `tag`, `layer`, `activeSelf`, `activeInHierarchy`, `transform`, `SetActive`, `GetComponent(typeName)`, `GetComponentInChildren`, `GetComponents`, `TryGetComponent`. No dispone de `AddComponent`. Las búsquedas de componentes reciben un nombre de tipo, como se explica en [funciones auxiliares para buscar componentes](./bindings#component-helpers). `UnityEngine.GameObject(name)` crea un objeto. `Instantiate` y `CreatePrimitive` solo funcionan en scripts de mundo. |
| `Transform` | `position`, `localPosition`, `rotation`, `localRotation`, `eulerAngles`, `localEulerAngles`, `localScale`, `lossyScale`, `parent`, `root`, `forward`, `up`, `right`, `Translate`, `Rotate`, `LookAt`, `Find`, `childCount`, `GetChild`, `SetParent`, `IsChildOf`, `GetSiblingIndex`, `SetSiblingIndex`, `TransformPoint`, `InverseTransformPoint`, `TransformDirection`, `InverseTransformDirection`. |
| `RectTransform` | Añade `anchoredPosition`, `anchoredPosition3D`, `sizeDelta`, `pivot`, `anchorMin`, `anchorMax`, `offsetMin`, `offsetMax`. |
| `Component`, `Behaviour`, `MonoBehaviour`, `ScriptableObject`, `StateMachineBehaviour`, `TrackedReference` | Miembros de las clases base, principalmente `gameObject`, `transform`, `enabled` y comparación de igualdad. |

### Renderizado y mallas [#rendering--mesh]

| Tipo | Notas |
| --- | --- |
| `Renderer`, `MeshRenderer`, `SkinnedMeshRenderer`, `BillboardRenderer`, `CanvasRenderer` | `enabled`, `material`, `sharedMaterial`, `materials`, `sharedMaterials`, `bounds`, `sortingLayerName`, `sortingLayerID`, `sortingOrder`, `receiveShadows`, `shadowCastingMode`. `SkinnedMeshRenderer` añade `GetBlendShapeWeight`, `SetBlendShapeWeight`, `rootBone` y `bones`. Solo se puede cambiar un material en renderizadores del mismo contenido que el script. |
| `Mesh` | Solo para scripts de mundo. `vertices`, `normals`, `tangents`, de `uv` a `uv8`, `colors`, `triangles`, `bounds`, `bindposes`, `boneWeights`, `blendShapeCount`, `GetBlendShapeName`, `SetVertices`, `SetTriangles`, `RecalculateNormals`, `RecalculateBounds`, `Clear`. Se crea con `UnityEngine.Mesh()`. El ejemplo de [generación de mallas durante la ejecución](../examples/runtime-mesh-gen) construye un cubo. |
| `MeshFilter` | Solo para scripts de mundo. `mesh`. |
| `Material` | `color`, `mainTexture`, `mainTextureOffset`, `mainTextureScale`, `shader`, `renderQueue`, `SetColor`, `SetFloat`, `SetInteger`, `SetVector`, `SetMatrix`, `SetTexture`, `GetColor`, `GetFloat`, `GetInteger`, `GetVector`, `HasProperty`, `EnableKeyword`, `DisableKeyword`. No se pueden crear materiales desde Lua. |
| `Texture`, `Texture2D`, `Texture3D`, `RenderTexture`, `Cubemap`, `CubemapArray`, `GraphicsTexture` | `width`, `height`, `format`, `filterMode`, `wrapMode`. `Texture2D` añade `SetPixel`, `SetPixels`, `GetPixel`, `GetPixels`, `ReadPixels` y `Apply`. Solo se pueden crear `Cubemap` y `CubemapArray` desde Lua. |
| `Shader` | `Find(name)`, `isSupported`, `passCount`, `renderQueue`. |
| `Camera` | `fieldOfView`, `nearClipPlane`, `farClipPlane`, `orthographic`, `orthographicSize`, `clearFlags`, `backgroundColor`, `cullingMask`, `targetTexture`, `Render`, `ScreenPointToRay`, `WorldToScreenPoint`, `ScreenToWorldPoint`, `ViewportToWorldPoint` y numerosas propiedades de renderizado de solo lectura. `GetSkyboxMaterial` solo funciona en scripts de mundo. |
| `Canvas` | `renderMode`, `worldCamera`, `sortingOrder`, `pixelPerfect`, `planeDistance`. |
| `CanvasGroup` | `alpha`, `interactable`, `blocksRaycasts`. |
| `LookAtConstraint`, `AimConstraint`, `ParentConstraint`, `PositionConstraint`, `RotationConstraint`, `ScaleConstraint` | `weight`, `constraintActive`, `AddSource`, `RemoveSource`. |
| `Gradient` | `colorKeys`, `alphaKeys`, `Evaluate`, `mode`. |
| `ScriptableCullingParameters` | Estructura de parámetros del proceso de descarte. |

### Animación [#animation]

| Tipo | Notas |
| --- | --- |
| `Animator` | `runtimeAnimatorController`, `avatar`, `rootPosition`, `rootRotation`, `applyRootMotion`, `speed`, `updateMode`, `cullingMode`, `GetFloat`/`SetFloat`, `GetBool`/`SetBool`, `GetInteger`/`SetInteger`, `SetTrigger`, `ResetTrigger`, `IsInTransition`, `Play`, `CrossFade`, `GetCurrentAnimatorStateInfo`, `GetLayerWeight`, `SetLayerWeight`, `GetIKPosition`, `SetIKPosition`, `SetIKRotation`, `GetBoneTransform`. |
| `Animation` | Componente del sistema de animación clásico (reproducción, transición por fundido, IsPlaying). |
| `AnimationClip` | `name`, `length`, `frameRate`, `wrapMode`, `events`. |
| `AnimationCurve` | `keys`, `Evaluate`, `AddKey`, `MoveKey`. |
| `AnimationEvent` | `functionName`, `time`, `floatParameter`, `intParameter`, `stringParameter`. |
| `AnimationState` | Estado del sistema de animación clásico. |
| `AnimatorOverrideController`, `RuntimeAnimatorController` | Recursos de controladores del Animator. El controlador de sustitución dispone del indexador `this[clipName]`. |
| `AnimatorControllerParameter` | `name`, `type`, `defaultFloat`, `defaultInt`, `defaultBool`. |
| `Avatar`, `AvatarMask` | Recurso de avatar humanoide y máscara de avatar. |
| `Motion` | Tipo base de los movimientos de un árbol de mezcla. |

Las estructuras `AnimatorClipInfo`, `AnimatorStateInfo` y `AnimatorTransitionInfo` también están expuestas. Son los tipos de valor que devuelven las consultas al Animator.

### Física [#physics]

| Tipo | Notas |
| --- | --- |
| `Rigidbody` | `mass`, `linearDamping`, `angularDamping`, `useGravity`, `isKinematic`, `linearVelocity`, `angularVelocity`, `position`, `rotation`, `AddForce`, `AddTorque`, `AddForceAtPosition`, `MovePosition`, `MoveRotation`, `Sleep`, `WakeUp`, `IsSleeping`. |
| `ArticulationBody` | Cuerpo articulado: ajustes de accionamiento y articulación, `linearVelocity`, `AddForce`. |
| `Collider`, `BoxCollider`, `SphereCollider`, `CapsuleCollider`, `MeshCollider`, `WheelCollider`, `TerrainCollider`, `CharacterController` | `enabled`, `isTrigger`, `material`, `sharedMaterial`, `bounds`, campos de dimensiones específicos del tipo (`size`, `radius`, `center`, `height`). `CharacterController` solo funciona en scripts de mundo. |
| `CharacterJoint`, `ConfigurableJoint`, `FixedJoint`, `HingeJoint`, `SpringJoint`, `Joint` | Miembros habituales de las articulaciones de física: `connectedBody`, `anchor`, `breakForce`, `xMotion`, `yMotion`, `zMotion`, accionamiento por eje. |
| `Collision`, `Collision2D` | Datos de colisión: `relativeVelocity`, `contacts`, `impulse`, `gameObject`, `transform`, `rigidbody`. |
| `Cloth` | Componente de simulación de tela. |
| `ConstantForce`, `ConstantForce2D` | Aplican una fuerza constante. |
| `PhysicsMaterial2D` | Material de física 2D. |
| `PhysicsUpdateBehaviour2D` | Clase base de los efectores 2D. |

### Física 2D [#physics-2d]

| Tipo | Notas |
| --- | --- |
| `AnchoredJoint2D`, `Joint2D` | Tipos base de las articulaciones 2D. |
| `AreaEffector2D`, `BuoyancyEffector2D`, `Effector2D` | Efectores de campos de fuerza en 2D. |
| `BoxCollider2D`, `CapsuleCollider2D`, `CircleCollider2D`, `CompositeCollider2D`, `Collider2D` | Colisionadores 2D: `size`, `radius`, `edgeRadius` y consultas de contactos. |

### Audio [#audio]

| Tipo | Notas |
| --- | --- |
| `AudioSource` | `clip`, `outputAudioMixerGroup`, `volume`, `pitch`, `mute`, `loop`, `priority`, `spatialBlend`, `dopplerLevel`, `rolloffMode`, `minDistance`, `maxDistance`, `Play`, `PlayOneShot`, `Stop`, `Pause`, `UnPause`, `isPlaying`, `time`, `timeSamples`. |
| `AudioListener` | El propio componente (`enabled`, `velocityUpdateMode`). El volumen global de AudioListener no está disponible. |
| `AudioClip` | `length`, `samples`, `channels`, `frequency`, `loadState`, `GetData`. |
| `AudioReverbZone` | Ajuste preestablecido de reverberación de una zona. |
| `AudioBehaviour` | Clase base. |

### Partículas [#particles]

`ParticleSystem` incluye los siguientes tipos de módulo: `Burst`, `ColliderData`, `CollisionModule`, `ColorBySpeedModule`, `ColorOverLifetimeModule`, `CustomDataModule`, `EmissionModule`, `EmitParams`, `ExternalForcesModule`, `ForceOverLifetimeModule`, `InheritVelocityModule`, `LifetimeByEmitterSpeedModule`, `LightsModule`, `LimitVelocityOverLifetimeModule`, `SubEmittersModule`, `MinMaxGradient`, `NoiseModule`, `Particle`, `PlaybackState`, `RotationBySpeedModule`, `RotationOverLifetimeModule`, `ShapeModule`, `SizeBySpeedModule`, `SizeOverLifetimeModule`, `TextureSheetAnimationModule`, `TrailModule`, `Trails`, `VelocityOverLifetimeModule`. Cada uno corresponde al módulo de Unity del mismo nombre y expone sus opciones de activación y sus curvas.

### Escenas, recursos y otros tipos [#misc--scene--assets]

| Tipo | Notas |
| --- | --- |
| `Scene` | `name`, `path`, `buildIndex`, `rootCount`, `isLoaded`, `IsValid`. |
| `TextMesh` | Componente clásico de texto 3D: `text`, `font`, `fontSize`, `color`, `alignment`. |
| `BillboardAsset` | Representación de árboles u objetos de sustitución mediante planos orientados a la cámara. |

## `UnityEngine.AI` [#unityengineai]

```lua
UnityEngineAI = require("UnityEngine.AI")
```

| Tipo | Resumen |
| --- | --- |
| `NavMesh` | Consultas de la malla de navegación: `SamplePosition`, `Raycast`, `CalculatePath`, `FindClosestEdge`, `AllAreas`, `GetAreaNames` y funciones auxiliares para enlaces (`IsLinkActive`, `SetLinkActive`, `IsLinkOccupied`, `IsLinkValid`, `GetLinkOwner`, `SetLinkOwner`). Se accede mediante `UnityEngineAI.NavMesh.*`. |
| `NavMeshAgent` | Componente del agente de navegación: `destination`, `speed`, `angularSpeed`, `acceleration`, `stoppingDistance`, `SetDestination`, `ResetPath`, `Warp`, `isStopped`, `remainingDistance`, `pathStatus`. |
| `NavMeshData` | Recurso de malla de navegación precalculada. |
| `NavMeshHit` | Estructura que devuelve `SamplePosition` o `Raycast`: `position`, `normal`, `distance`, `mask`, `hit`. |

## `UnityEngine.UI` [#unityengineui]

```lua
UI = require("UnityEngine.UI")
```

| Tipo | Resumen |
| --- | --- |
| `UIBehaviour` | Clase base de uGUI, con `IsActive` e `IsDestroyed`. |
| `AnimationTriggers` | Conjunto de nombres de parámetros de tipo Trigger de `Selectable` (`normalTrigger`, `highlightedTrigger`, `pressedTrigger`, `selectedTrigger`, `disabledTrigger`). |
| `BaseMeshEffect` | Tipo base de los efectos que modifican mallas de la interfaz. |
| `BaseRaycaster` | Tipo base de los componentes que lanzan rayos en la interfaz. |
| `Button` | `interactable`, transición, `OnSubmit`. |
| `CanvasScaler` | `uiScaleMode`, `referenceResolution`, `screenMatchMode`, `matchWidthOrHeight`, `dynamicPixelsPerUnit`. |
| `Dropdown` | `value`, `options`, `captionText`, `captionImage`, `itemText`, `itemImage`, `template`. |
| `FontData` | Estructura del estilo del texto: `font`, `fontSize`, `fontStyle`, `alignment`. |
| `Graphic` | Tipo base de los elementos de la interfaz que se renderizan: `color`, `raycastTarget`, `canvas`, `mainTexture`, `CrossFadeColor`, `CrossFadeAlpha`. |
| `GraphicRaycaster` | Componente de lanzamiento de rayos del Canvas: `ignoreReversedGraphics`, `blockingObjects`. |
| `GridLayoutGroup` | `cellSize`, `spacing`, `startCorner`, `startAxis`, `constraint`, `constraintCount`, `childAlignment`. |
| `HorizontalLayoutGroup`, `VerticalLayoutGroup`, `HorizontalOrVerticalLayoutGroup`, `LayoutGroup` | `spacing`, `childAlignment`, `childForceExpandWidth`/Height, `childControlWidth`/Height. |
| `Image` | `sprite`, `color`, `type`, `fillMethod`, `fillAmount`, `preserveAspect`, `raycastTarget`. |
| `InputField` | `text`, `placeholder`, `characterLimit`, `contentType`, `lineType`, `ActivateInputField`, `DeactivateInputField`, `Select`. |
| `LayoutElement` | `preferredWidth`, `preferredHeight`, `minWidth`, `minHeight`, `flexibleWidth`, `flexibleHeight`, `ignoreLayout`. |
| `Mask` | `showMaskGraphic`, `IsRaycastLocationValid`. |
| `MaskableGraphic` | Indicador `maskable` de los elementos gráficos hijos. |
| `Outline`, `Shadow` | `effectColor`, `effectDistance`, `useGraphicAlpha`. |
| `Scrollbar` | `value`, `size`, `numberOfSteps`, `direction`. |
| `Selectable` | Tipo base de los controles seleccionables de la interfaz: `interactable`, `targetGraphic`, `transition`, `colors`, `spriteState`, `animationTriggers`, `navigation`, `Select`. |
| `Slider` | `minValue`, `maxValue`, `value`, `wholeNumbers`, `direction`. |
| `Text` | `text`, `font`, `fontSize`, `fontStyle`, `alignment`, `color`, `supportRichText`, `horizontalOverflow`, `verticalOverflow`, `resizeTextForBestFit`. |
| `Toggle` | `isOn`, `group`, `graphic`. |
| `ToggleGroup` | `allowSwitchOff`, `NotifyToggleOn`, `AnyTogglesOn`, `ActiveToggles`, `SetAllTogglesOff`. |

Las propiedades de eventos de uGUI (`onClick`, `onValueChanged`, `onEndEdit`, `onSubmit`) no se pueden usar desde Lua. El juego carece de una versión de estos objetos de evento para Lua, por lo que al consultarlos se produce un error y el script no puede añadir escuchas. En su lugar, se consultan `value`, `isOn` o `text` en `Update`, y para un elemento en el que el jugador puede hacer clic se usa un [CVR Interactable](/cck/components/cvr-interactable) con una acción Lua Function Call.
