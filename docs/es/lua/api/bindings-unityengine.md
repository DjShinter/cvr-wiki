---
title: "Enlaces de UnityEngine"
description: "Tipos de Unity que los módulos UnityEngine, UnityEngine.AI y UnityEngine.UI exponen a los scripts de Lua de ChilloutVR."
tags: [lua, api, bindings, unity]
source: "ABI.Scripting.CVRSTL.Common.Modules.UnityEngineLuaModule (Assembly-CSharp.dll)"
sourceHash: "16facd4ab164"
---

Los scripts usan estos tres módulos para la mayoría de las operaciones en la escena. `require("UnityEngine")` da acceso a los tipos básicos de Unity, desde las estructuras matemáticas y los GameObject hasta los tipos de renderizado, animación, física, audio y partículas. Con `require("UnityEngine.AI")` se cargan los tipos de navegación y con `require("UnityEngine.UI")`, los componentes de uGUI. Los miembros expuestos conservan los nombres de Unity y, por lo general, para modificar un objeto este debe formar parte del mismo contenido que el script.

El [catálogo de enlaces de la API](./bindings) describe el funcionamiento de las clases envolventes y [Contexto y permisos](./context-and-permissions) explica las reglas de acceso. Como la versión actual del juego usa Unity 6, las clases envolventes incluyen miembros más recientes, como `PhysicsMaterial` (que sustituye a `PhysicMaterial`), `transformHandle`, `GetEntityId` y `Time.timeAsRational`.

## `UnityEngine` [#unityengine]

```lua
UnityEngine = require("UnityEngine")
```

Este es el módulo más amplio, por lo que cada fila resume una clase envolvente sin enumerar todos sus miembros. Si se indica el nombre de la clase, esa clase contiene la lista exacta de miembros disponibles en la versión del juego.

### Matemáticas y geometría básicas (estructuras) [#core-math--geometry-structs]

El módulo expone estas estructuras como `_LUASTRUCT_Scripted<Name>`, que se pasan por valor, y ofrece constructores para crearlas, como `UnityEngine.NewVector3(x, y, z)` y `UnityEngine.NewQuaternion(...)`.

| Tipo expuesto | Miembros |
| --- | --- |
| `Vector2` | Componentes `x`, `y` y funciones de aritmética, producto escalar, interpolación lineal y magnitud. La lista de miembros figura en `_LUASTRUCT_ScriptedVector2`. |
| `Vector2Int` | Vector de dos dimensiones con componentes enteros. |
| `Vector3` | Componentes `x`, `y` y `z`, con el conjunto completo de operaciones matemáticas (`Cross`, `Dot`, `Lerp`, `Slerp`, `Project`, `Reflect`, `Distance`, `magnitude`, `normalized`). |
| `Vector3Int` | Vector de tres dimensiones con componentes enteros. |
| `Vector4` | Componentes `x`, `y`, `z` y `w`, con interpolación lineal, proyección, producto escalar y distancia. |
| `Quaternion` | Componentes `x`, `y`, `z` y `w`, con `Euler`, `AngleAxis`, `LookRotation`, `Slerp`, `Inverse` y `RotateTowards`. |
| `Matrix4x4` | Funciones básicas para matrices de 4 × 4. |
| `Color` | Canales `r`, `g`, `b` y `a`, con `Lerp`, `HSVToRGB` y `RGBToHSV`. |
| `Color32` | Color con un byte por canal. |
| `Rect` | `x`, `y`, `width`, `height`, `Contains`, `Overlaps`. |
| `RectInt` | Rectángulo con coordenadas y dimensiones enteras. |
| `RectOffset` | Márgenes a la izquierda, a la derecha, arriba y abajo. |
| `Bounds` | Caja delimitadora alineada con los ejes, con `center`, `extents`, `size`, `Contains`, `Encapsulate`, `Expand`, `Intersects` y `SqrDistance`. |
| `BoundsInt` | Caja delimitadora de valores enteros alineada con los ejes. |
| `BoneWeight` | Tupla con los pesos de los huesos que deforman una malla. |
| `BoundingSphere` | Esfera delimitadora definida por su centro y su radio. |
| `RaycastHit`, `RaycastHit2D` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `textureCoord`. |
| `ContactPoint` | Punto de contacto de una colisión (`point`, `normal`, `separation`, `thisCollider`, `otherCollider`). |
| `ConstraintSource` | `sourceTransform`, `weight`. |
| `JointDrive`, `JointLimits`, `JointMotor`, `JointSpring`, `SoftJointLimit`, `SoftJointLimitSpring` | Estructuras con parámetros para las articulaciones de física. |
| `ArticulationDrive` | Parámetros de accionamiento de un cuerpo articulado. |
| `SphericalHarmonicsL2` | Coeficientes de la sonda de iluminación ambiental. |
| `WheelHit` | Datos que se obtienen al detectar el contacto del colisionador de una rueda con el suelo. |
| `LayerMask` | Funciones auxiliares para manejar las máscaras de bits que representan capas. |

### Funciones auxiliares estáticas [#static-helpers]

Estas funciones están disponibles a través de la instancia única del módulo, como en `UnityEngine.Mathf.Sin(x)`.

| Tipo expuesto | Miembros |
| --- | --- |
| `Mathf` | Todos los miembros estáticos de `Mathf` en Unity, entre ellos `Sin`, `Cos`, `Lerp`, `Clamp`, `PerlinNoise` y `Approximately`. |
| `Time` | `time`, `deltaTime`, `fixedDeltaTime`, `timeScale`, `frameCount`. |
| `Random` | `value`, `Range`, `insideUnitSphere`, `onUnitSphere`, `rotation`. |
| `Physics` | `Raycast`, `SphereCast`, `BoxCast`, `OverlapSphere`, `CheckSphere` y `gravity`. La lista de miembros figura en `_LUAINSTANCE_ScriptedPhysics`. |
| `Graphics` | Funciones auxiliares para copiar texturas y dibujar. |
| `ColorUtility` | `TryParseHtmlString`, `ToHtmlStringRGB`. |
| `AnimatorUtility` | Permite optimizar las transformaciones del rig humanoide o revertir esa optimización. |
| `AudioRenderer`, `AudioSettings` | Ajustes de reproducción de audio. |
| `RenderSettings` | Ajustes del skybox, la iluminación ambiental y la niebla. |
| `Compass` | Brújula para dispositivos móviles, disponible también en modo de escritorio, aunque puede no tener efecto en ese modo. |

### Jerarquía de los GameObject, componentes y transformaciones [#gameobject-tree-components-transforms]

| Tipo expuesto | Miembros (resumen) |
| --- | --- |
| `UnityEngine.Object` | Clase de la que derivan todos los objetos de Unity. Expone `name`, `GetInstanceID`, `ToString`, `Destroy`, `DestroyImmediate` (sujeto a permisos) y la comparación de igualdad. |
| `GameObject` | `name`, `tag`, `layer`, `activeSelf`, `activeInHierarchy`, `transform`, `SetActive`, `AddComponent(typeName)`, `GetComponent(typeName)`, `GetComponentInChildren`, `GetComponents` y `TryGetComponent`. Los métodos de búsqueda recurren a las [funciones auxiliares para buscar componentes](./bindings#component-helpers). |
| `Transform` | `position`, `localPosition`, `rotation`, `localRotation`, `eulerAngles`, `localScale`, `parent`, `forward`, `up`, `right`, `Translate`, `Rotate`, `LookAt`, `Find`, recorrido de los objetos hijos, `DetachChildren`, `SetParent`, `SetSiblingIndex`, `InverseTransformPoint` y `TransformDirection`. La lista de miembros figura en `_LUAINSTANCE_ScriptedTransform`. |
| `RectTransform` | Añade `anchoredPosition`, `sizeDelta`, `pivot`, `anchorMin`, `anchorMax`, `offsetMin`, `offsetMax`, `GetWorldCorners` y `GetLocalCorners`. La lista de miembros figura en `_LUAINSTANCE_ScriptedRectTransform`. |
| `Component`, `Behaviour`, `MonoBehaviour`, `ScriptableObject`, `StateMachineBehaviour`, `TrackedReference` | Miembros de las clases base, principalmente `gameObject`, `transform`, `enabled` y la comparación de igualdad. |

### Renderizado y mallas [#rendering--mesh]

| Tipo expuesto | Notas |
| --- | --- |
| `Renderer`, `MeshRenderer`, `SkinnedMeshRenderer`, `BillboardRenderer`, `CanvasRenderer` | `enabled`, `material`, `sharedMaterial`, `materials`, `bounds`, `sortingLayer`, `sortingOrder`, `receiveShadows` y `shadowCastingMode`. Asignar un valor a `material` sustituye el material y solo se permite dentro del alcance `SELF`. Las listas de miembros figuran en `_LUAINSTANCE_ScriptedMeshRenderer` y `_LUAINSTANCE_ScriptedSkinnedMeshRenderer`. |
| `Mesh` | `vertices`, `normals`, `tangents`, `uv`, de `uv2` a `uv8`, `colors`, `triangles`, `bounds`, `bindposes`, `boneWeights`, `blendShapeCount`, `GetBlendShapeName`, `SetVertices`, `SetTriangles`, `RecalculateNormals`, `RecalculateBounds` y `Clear`. La lista de miembros figura en `_LUAINSTANCE_ScriptedMesh`. |
| `MeshFilter` | `mesh`, `sharedMesh`. |
| `Material` | `color`, `mainTexture`, `mainTextureOffset`, `mainTextureScale`, `shader`, `SetColor`, `SetFloat`, `SetInt`, `SetVector`, `SetMatrix`, `SetTexture`, `GetColor`, `GetFloat`, `GetVector`, `HasProperty`, `EnableKeyword`, `DisableKeyword`. |
| `Texture`, `Texture2D`, `Texture3D`, `RenderTexture`, `Cubemap`, `CubemapArray`, `GraphicsTexture` | Tipos básicos de textura que exponen `width`, `height`, `format`, `filterMode` y `wrapMode`. La versión actual del juego incorpora `GraphicsTexture` (`UnityEngine.Rendering.GraphicsTexture`). Por su parte, `Texture2D` añade `SetPixel`, `SetPixels`, `GetPixel`, `Apply`, `EncodeToPNG`, `EncodeToJPG` y `LoadImage`. |
| `Shader` | `Find(name)`, `isSupported`, `passCount`, `renderQueue`. |
| `Camera` | La lista completa de `_LUAINSTANCE_ScriptedCamera` incluye `fieldOfView`, `nearClipPlane`, `farClipPlane`, `orthographic`, `orthographicSize`, `clearFlags`, `backgroundColor`, `cullingMask`, `targetTexture`, `Render`, `ScreenPointToRay`, `WorldToScreenPoint`, `ScreenToWorldPoint`, `ViewportToWorldPoint` y numerosas propiedades de solo lectura del proceso de renderizado. |
| `Canvas` | `renderMode`, `worldCamera`, `sortingOrder`, `pixelPerfect`, `planeDistance`. |
| `CanvasGroup` | `alpha`, `interactable`, `blocksRaycasts`. |
| `LookAtConstraint`, `AimConstraint`, `ParentConstraint`, `PositionConstraint`, `RotationConstraint`, `ScaleConstraint` | `weight`, `constraintActive`, `AddSource`, `RemoveSource`, `SetSource`. |
| `Gradient` | `colorKeys`, `alphaKeys`, `Evaluate`, `mode`. |
| `ScriptableCullingParameters` | Estructura con los parámetros de la fase de descarte del proceso de renderizado. |

### Animación [#animation]

| Tipo expuesto | Notas |
| --- | --- |
| `Animator` | `runtimeAnimatorController`, `avatar`, `rootPosition`, `rootRotation`, `applyRootMotion`, `speed`, `updateMode`, `cullingMode`, `GetFloat`/`SetFloat`, `GetBool`/`SetBool`, `GetInteger`/`SetInteger`, `SetTrigger`, `ResetTrigger`, `IsInTransition`, `Play`, `CrossFade`, `GetCurrentAnimatorStateInfo`, `GetLayerWeight`, `SetLayerWeight`, `GetIKPosition`, `SetIKPosition`, `SetIKRotation`, `GetBoneTransform`. |
| `Animation` | Componente del sistema de animación clásico, con reproducción, transiciones por fundido e IsPlaying. |
| `AnimationClip` | `name`, `length`, `frameRate`, `wrapMode`, `events`. |
| `AnimationCurve` | `keys`, `Evaluate`, `AddKey`, `MoveKey`. |
| `AnimationEvent` | `functionName`, `time`, `floatParameter`, `intParameter`, `stringParameter`. |
| `AnimationState` | Estado de una animación en el sistema de animación clásico. |
| `AnimatorOverrideController`, `RuntimeAnimatorController` | Recursos que actúan como controladores del Animator. El Animator Override Controller ofrece el indexador `this[clipName]`. |
| `AnimatorControllerParameter` | `name`, `type`, `defaultFloat`, `defaultInt`, `defaultBool`. |
| `Avatar`, `AvatarMask` | Recurso de avatar humanoide y recurso de máscara de avatar. |
| `Motion` | Clase de la que derivan los movimientos de un árbol de mezcla. |

Las estructuras `AnimatorClipInfo`, `AnimatorStateInfo` y `AnimatorTransitionInfo` también disponen de clases envolventes y son los tipos de valor que devuelven las consultas al Animator.

### Física [#physics]

| Tipo expuesto | Notas |
| --- | --- |
| `Rigidbody` | `mass`, `drag`, `angularDrag`, `useGravity`, `isKinematic`, `velocity`, `angularVelocity`, `position`, `rotation`, `AddForce`, `AddTorque`, `AddForceAtPosition`, `MovePosition`, `MoveRotation`, `Sleep`, `WakeUp`, `IsSleeping`. |
| `ArticulationBody` | Clase envolvente para las articulaciones de Physics-X, con los ajustes de accionamiento y de la articulación, `linearVelocity` y `AddForce`. |
| `Collider`, `BoxCollider`, `SphereCollider`, `CapsuleCollider`, `MeshCollider`, `WheelCollider`, `TerrainCollider`, `CharacterController` | `enabled`, `isTrigger`, `material`, `sharedMaterial`, `bounds` y campos de dimensiones específicos de cada tipo (`size`, `radius`, `center`, `height`). |
| `CharacterJoint`, `ConfigurableJoint`, `FixedJoint`, `HingeJoint`, `SpringJoint`, `Joint` | Miembros habituales de las articulaciones de física, como `connectedBody`, `anchor`, `breakForce`, `xMotion`, `yMotion`, `zMotion` y el accionamiento por eje. |
| `Collision`, `Collision2D` | Datos de una colisión, entre ellos `relativeVelocity`, `contacts`, `impulse`, `gameObject`, `transform` y `rigidbody`. |
| `Cloth` | Componente que simula el comportamiento de la tela. |
| `ConstantForce`, `ConstantForce2D` | Componentes que aplican una fuerza constante. |
| `PhysicsMaterial2D` | Material de física 2D. |
| `PhysicsUpdateBehaviour2D` | Clase de la que derivan los efectores 2D. |

### Física 2D [#physics-2d]

| Tipo expuesto | Notas |
| --- | --- |
| `AnchoredJoint2D`, `Joint2D` | Clases de las que derivan las articulaciones 2D. |
| `AreaEffector2D`, `BuoyancyEffector2D`, `Effector2D` | Efectores de campos en física 2D. |
| `BoxCollider2D`, `CapsuleCollider2D`, `CircleCollider2D`, `CompositeCollider2D`, `Collider2D` | Colisionadores 2D con `size`, `radius`, `edgeRadius`, `usedByComposite` y funciones para consultar contactos. |

### Audio [#audio]

| Tipo expuesto | Notas |
| --- | --- |
| `AudioSource` | `clip`, `outputAudioMixerGroup`, `volume`, `pitch`, `mute`, `loop`, `priority`, `spatialBlend`, `dopplerLevel`, `rolloffMode`, `minDistance`, `maxDistance`, `Play`, `PlayOneShot`, `Stop`, `Pause`, `UnPause`, `isPlaying`, `time`, `timeSamples`. |
| `AudioListener` | `volume`, `pause`. |
| `AudioClip` | `length`, `samples`, `channels`, `frequency`, `loadState`, `GetData`, `SetData`. |
| `AudioReverbZone` | Ajuste preestablecido de reverberación que se aplica en una zona. |
| `AudioBehaviour` | Clase base de los comportamientos de audio. |

### Partículas [#particles]

La clase envolvente de `ParticleSystem` incluye las estructuras anidadas `Burst`, `ColliderData`, `CollisionModule`, `ColorBySpeedModule`, `ColorOverLifetimeModule`, `CustomDataModule`, `EmissionModule`, `EmitParams`, `ExternalForcesModule`, `ForceOverLifetimeModule`, `InheritVelocityModule`, `LifetimeByEmitterSpeedModule`, `LightsModule`, `LimitVelocityOverLifetimeModule`, `SubEmittersModule`, `MinMaxGradient`, `NoiseModule`, `Particle`, `PlaybackState`, `RotationBySpeedModule`, `RotationOverLifetimeModule`, `ShapeModule`, `SizeBySpeedModule`, `SizeOverLifetimeModule`, `TextureSheetAnimationModule`, `TrailModule`, `Trails` y `VelocityOverLifetimeModule`. Cada estructura corresponde al módulo de Unity del mismo nombre, del que expone las opciones de activación y las curvas de animación. La lista completa de miembros figura en `_LUAINSTANCE_ScriptedParticleSystem`.

### Escenas, recursos y otros tipos [#misc--scene--assets]

| Tipo expuesto | Notas |
| --- | --- |
| `Scene` | Estructura que representa una escena, con `name`, `path`, `buildIndex`, `rootCount` y `GetRootGameObjects`. |
| `TextMesh` | Componente clásico de texto 3D, con `text`, `font`, `fontSize`, `color` y `alignment`. |
| `BillboardAsset` | Recurso que representa un árbol u otro objeto mediante un plano orientado hacia la cámara. |

## `UnityEngine.AI` [#unityengineai]

```lua
UnityEngineAI = require("UnityEngine.AI")
```

| Tipo expuesto | Resumen |
| --- | --- |
| `NavMesh` | Funciones estáticas globales de consulta de la malla de navegación, como `SamplePosition`, `Raycast`, `CalculatePath`, `FindClosestEdge`, `allAreas` y `GetAreaNames`, además de funciones auxiliares para gestionar enlaces (`IsLinkActive`, `SetLinkActive`, `IsLinkOccupied`, `IsLinkValid`, `GetLinkOwner`, `SetLinkOwner`). Se exponen mediante `UnityEngineAI.NavMesh.*` y la lista de miembros figura en `_LUASTATIC_ScriptedNavMesh`. |
| `NavMeshAgent` | Componente del agente de navegación, con `destination`, `speed`, `angularSpeed`, `acceleration`, `stoppingDistance`, `SetDestination`, `ResetPath`, `Warp`, `isStopped`, `remainingDistance` y `pathStatus`. La lista de miembros figura en `_LUAINSTANCE_ScriptedNavMeshAgent`. |
| `NavMeshData` | Recurso que contiene la malla de navegación generada. |
| `NavMeshHit` | Estructura que devuelve `SamplePosition` o `Raycast`, con `position`, `normal`, `distance`, `mask` y `hit`. |

## `UnityEngine.UI` [#unityengineui]

```lua
UI = require("UnityEngine.UI")
```

| Tipo expuesto | Resumen |
| --- | --- |
| `UIBehaviour` | Clase base de uGUI que expone `IsActive` e `IsDestroyed`. |
| `AnimationTriggers` | Nombres de los parámetros de tipo Trigger que usa `Selectable` (`normalTrigger`, `highlightedTrigger`, `pressedTrigger`, `selectedTrigger`, `disabledTrigger`). |
| `BaseMeshEffect` | Clase de la que derivan los efectos que modifican las mallas de la interfaz. |
| `BaseRaycaster` | Clase de la que derivan los componentes que lanzan rayos en la interfaz. |
| `Button` | Evento `onClick`, propiedad `interactable`, transición y `OnSubmit`. La lista de miembros figura en `_LUAINSTANCE_ScriptedButton`. |
| `CanvasScaler` | `uiScaleMode`, `referenceResolution`, `screenMatchMode`, `matchWidthOrHeight`, `dynamicPixelsPerUnit`. |
| `Dropdown` | `value`, `options`, `captionText`, `captionImage`, `itemText`, `itemImage`, `template`, `onValueChanged`. |
| `FontData` | Estructura que define el estilo del texto, con `font`, `fontSize`, `fontStyle` y `alignment`. |
| `Graphic` | Clase base de los elementos de la interfaz que se renderizan, con `color`, `material`, `raycastTarget`, `canvas`, `SetVerticesDirty` y `SetLayoutDirty`. |
| `GraphicRaycaster` | Componente que lanza rayos para detectar elementos del Canvas. Expone `ignoreReversedGraphics` y `blockingObjects`. |
| `GridLayoutGroup` | `cellSize`, `spacing`, `startCorner`, `startAxis`, `constraint`, `constraintCount`, `childAlignment`. |
| `HorizontalLayoutGroup`, `VerticalLayoutGroup`, `HorizontalOrVerticalLayoutGroup`, `LayoutGroup` | `spacing`, `childAlignment`, `childForceExpandWidth`/Height, `childControlWidth`/Height. |
| `Image` | `sprite`, `color`, `type`, `fillMethod`, `fillAmount`, `preserveAspect`, `raycastTarget`. |
| `InputField` | `text`, `placeholder`, `characterLimit`, `contentType`, `lineType`, `onValueChanged`, `onEndEdit`, `ActivateInputField`, `DeactivateInputField`, `Select`. |
| `LayoutElement` | `preferredWidth`, `preferredHeight`, `minWidth`, `minHeight`, `flexibleWidth`, `flexibleHeight`, `ignoreLayout`. |
| `Mask` | `showMaskGraphic`, `IsRaycastLocationValid`. |
| `MaskableGraphic` | Indicador `maskable` para los elementos gráficos hijos. |
| `Outline`, `Shadow` | `effectColor`, `effectDistance`, `useGraphicAlpha`. |
| `Scrollbar` | `value`, `size`, `numberOfSteps`, `direction`, `onValueChanged`. |
| `Selectable` | Clase base de los controles que se pueden seleccionar en la interfaz, con `interactable`, `targetGraphic`, `transition`, `colors`, `spriteState`, `animationTriggers`, `navigation` y `Select`. |
| `Slider` | `minValue`, `maxValue`, `value`, `wholeNumbers`, `direction`, `onValueChanged`. |
| `Text` | `text`, `font`, `fontSize`, `fontStyle`, `alignment`, `color`, `supportRichText`, `horizontalOverflow`, `verticalOverflow`, `resizeTextForBestFit`. |
| `Toggle` | `isOn`, `group`, `graphic`, `onValueChanged`. |
| `ToggleGroup` | `allowSwitchOff`, `NotifyToggleOn`, `AnyTogglesOn`, `ActiveToggles`, `SetAllTogglesOff`. |
