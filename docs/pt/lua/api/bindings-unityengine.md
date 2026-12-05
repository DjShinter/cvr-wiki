---
title: "Bindings do UnityEngine"
description: "Tipos do Unity que Lua pode acessar no ChilloutVR pelos módulos UnityEngine, UnityEngine.AI e UnityEngine.UI."
tags: [lua, api, bindings, unity]
source: "ABI.Scripting.CVRSTL.Common.Modules.UnityEngineLuaModule (Assembly-CSharp.dll)"
sourceHash: "16facd4ab164"
---

A maior parte do que um script faz na cena passa por estes três módulos. Use `require("UnityEngine")` para acessar os tipos básicos do Unity, como estruturas matemáticas, GameObjects e tipos de renderização, animação, física, áudio e partículas. Use `require("UnityEngine.AI")` para os tipos de navegação e `require("UnityEngine.UI")` para os componentes do uGUI. Os membros expostos mantêm os nomes do Unity. Para escrever neles, o objeto geralmente precisa estar dentro do seu próprio conteúdo.

O [Catálogo de bindings](./bindings) explica como os wrappers funcionam, e [Contexto e permissões](./context-and-permissions) descreve as regras de acesso. Como a build atual do jogo usa Unity 6, os wrappers incluem membros mais recentes do Unity, como `PhysicsMaterial` (no lugar de `PhysicMaterial`), `transformHandle`, `GetEntityId` e `Time.timeAsRational`.

## `UnityEngine`

```lua
UnityEngine = require("UnityEngine")
```

Este é o maior módulo, por isso cada linha resume o wrapper. Quando a linha indica uma classe de wrapper, consulte essa classe para ver a lista completa de membros disponíveis na build do jogo.

### Matemática e geometria básicas (estruturas)

Essas estruturas são expostas como `_LUASTRUCT_Scripted<Name>` e passadas por valor. O módulo também oferece construtores, como `UnityEngine.NewVector3(x, y, z)` e `UnityEngine.NewQuaternion(...)`.

| Tipo exposto | Membros |
| --- | --- |
| `Vector2` | `x` e `y`, além de operações aritméticas, produto escalar, interpolação linear e magnitude. Veja `_LUASTRUCT_ScriptedVector2`. |
| `Vector2Int` | Vetor 2D de inteiros. |
| `Vector3` | `x`, `y` e `z`, além do conjunto completo de operações matemáticas (`Cross`, `Dot`, `Lerp`, `Slerp`, `Project`, `Reflect`, `Distance`, `magnitude` e `normalized`). |
| `Vector3Int` | Vetor 3D de inteiros. |
| `Vector4` | `x`, `y`, `z` e `w`, além de interpolação linear, projeção, produto escalar e distância. |
| `Quaternion` | `x`, `y`, `z`, `w`; `Euler`, `AngleAxis`, `LookRotation`, `Slerp`, `Inverse`, `RotateTowards`. |
| `Matrix4x4` | Operações básicas com matrizes 4 × 4. |
| `Color` | `r`, `g`, `b`, `a`; `Lerp`, `HSVToRGB`, `RGBToHSV`. |
| `Color32` | Cor com um byte por canal. |
| `Rect` | `x`, `y`, `width`, `height`, `Contains`, `Overlaps`. |
| `RectInt` | Retângulo com coordenadas inteiras. |
| `RectOffset` | Margens esquerda, direita, superior e inferior. |
| `Bounds` | Caixa delimitadora alinhada aos eixos. Inclui `center`, `extents`, `size`, `Contains`, `Encapsulate`, `Expand`, `Intersects` e `SqrDistance`. |
| `BoundsInt` | Caixa delimitadora alinhada aos eixos, com coordenadas inteiras. |
| `BoneWeight` | Tupla de pesos dos ossos de uma malha deformada. |
| `BoundingSphere` | Centro e raio. |
| `RaycastHit`, `RaycastHit2D` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `textureCoord`. |
| `ContactPoint` | Ponto de contato da colisão (`point`, `normal`, `separation`, `thisCollider` e `otherCollider`). |
| `ConstraintSource` | `sourceTransform`, `weight`. |
| `JointDrive`, `JointLimits`, `JointMotor`, `JointSpring`, `SoftJointLimit`, `SoftJointLimitSpring` | Estruturas de parâmetros das juntas de física. |
| `ArticulationDrive` | Parâmetros de acionamento da articulação. |
| `SphericalHarmonicsL2` | Coeficientes da sonda de iluminação ambiente. |
| `WheelHit` | Amostra de contato do collider da roda com o chão. |
| `LayerMask` | Funções auxiliares para máscaras de bits de camadas. |

### Funções auxiliares estáticas

Acesse essas funções pela instância única do módulo, como em `UnityEngine.Mathf.Sin(x)`.

| Tipo exposto | Membros |
| --- | --- |
| `Mathf` | Todos os membros estáticos de `Mathf` no Unity, incluindo `Sin`, `Cos`, `Lerp`, `Clamp`, `PerlinNoise` e `Approximately`. |
| `Time` | `time`, `deltaTime`, `fixedDeltaTime`, `timeScale`, `frameCount`. |
| `Random` | `value`, `Range`, `insideUnitSphere`, `onUnitSphere`, `rotation`. |
| `Physics` | `Raycast`, `SphereCast`, `BoxCast`, `OverlapSphere`, `CheckSphere` e `gravity`. Veja `_LUAINSTANCE_ScriptedPhysics`. |
| `Graphics` | Funções auxiliares de cópia de textura e desenho. |
| `ColorUtility` | `TryParseHtmlString`, `ToHtmlStringRGB`. |
| `AnimatorUtility` | Aplica ou desfaz a otimização dos transforms humanoides. |
| `AudioRenderer`, `AudioSettings` | Configurações de reprodução. |
| `RenderSettings` | Skybox, iluminação ambiente e neblina. |
| `Compass` | Bússola de dispositivos móveis. Está disponível, mas pode não ter efeito no modo desktop. |

### Hierarquia de GameObjects, componentes e transforms

| Tipo exposto | Membros (resumo) |
| --- | --- |
| `UnityEngine.Object` | Classe base de todos os objetos do Unity. Inclui `name`, `GetInstanceID`, `ToString`, `Destroy`, `DestroyImmediate` (com restrição de acesso) e comparação por igualdade. |
| `GameObject` | `name`, `tag`, `layer`, `activeSelf`, `activeInHierarchy`, `transform`, `SetActive`, `AddComponent(typeName)`, `GetComponent(typeName)`, `GetComponentInChildren`, `GetComponents` e `TryGetComponent`. A busca de componentes usa as [funções auxiliares para componentes](./bindings#component-helpers) compartilhadas. |
| `Transform` | `position`, `localPosition`, `rotation`, `localRotation`, `eulerAngles`, `localScale`, `parent`, `forward`, `up`, `right`, `Translate`, `Rotate`, `LookAt`, `Find`, iteração pelos filhos, `DetachChildren`, `SetParent`, `SetSiblingIndex`, `InverseTransformPoint` e `TransformDirection`. Veja `_LUAINSTANCE_ScriptedTransform`. |
| `RectTransform` | Acrescenta `anchoredPosition`, `sizeDelta`, `pivot`, `anchorMin`, `anchorMax`, `offsetMin`, `offsetMax`, `GetWorldCorners` e `GetLocalCorners`. Veja `_LUAINSTANCE_ScriptedRectTransform`. |
| `Component`, `Behaviour`, `MonoBehaviour`, `ScriptableObject`, `StateMachineBehaviour`, `TrackedReference` | Membros das classes base, principalmente `gameObject`, `transform`, `enabled` e comparação por igualdade. |

### Renderização e malhas

| Tipo exposto | Observações |
| --- | --- |
| `Renderer`, `MeshRenderer`, `SkinnedMeshRenderer`, `BillboardRenderer`, `CanvasRenderer` | `enabled`, `material`, `sharedMaterial`, `materials`, `bounds`, `sortingLayer`, `sortingOrder`, `receiveShadows` e `shadowCastingMode`. Definir `material` troca o material e exige o escopo `SELF`. Veja `_LUAINSTANCE_ScriptedMeshRenderer` e `_LUAINSTANCE_ScriptedSkinnedMeshRenderer`. |
| `Mesh` | `vertices`, `normals`, `tangents`, `uv`, de `uv2` a `uv8`, `colors`, `triangles`, `bounds`, `bindposes`, `boneWeights`, `blendShapeCount`, `GetBlendShapeName`, `SetVertices`, `SetTriangles`, `RecalculateNormals`, `RecalculateBounds` e `Clear`. Veja `_LUAINSTANCE_ScriptedMesh`. |
| `MeshFilter` | `mesh`, `sharedMesh`. |
| `Material` | `color`, `mainTexture`, `mainTextureOffset`, `mainTextureScale`, `shader`, `SetColor`, `SetFloat`, `SetInt`, `SetVector`, `SetMatrix`, `SetTexture`, `GetColor`, `GetFloat`, `GetVector`, `HasProperty`, `EnableKeyword`, `DisableKeyword`. |
| `Texture`, `Texture2D`, `Texture3D`, `RenderTexture`, `Cubemap`, `CubemapArray`, `GraphicsTexture` | Tipos básicos de textura. Incluem `width`, `height`, `format`, `filterMode` e `wrapMode`. `GraphicsTexture` (`UnityEngine.Rendering.GraphicsTexture`) é novo na build atual do jogo. `Texture2D` acrescenta `SetPixel`, `SetPixels`, `GetPixel`, `Apply`, `EncodeToPNG`, `EncodeToJPG` e `LoadImage`. |
| `Shader` | `Find(name)`, `isSupported`, `passCount`, `renderQueue`. |
| `Camera` | Consulte `_LUAINSTANCE_ScriptedCamera` para ver a lista completa. Inclui `fieldOfView`, `nearClipPlane`, `farClipPlane`, `orthographic`, `orthographicSize`, `clearFlags`, `backgroundColor`, `cullingMask`, `targetTexture`, `Render`, `ScreenPointToRay`, `WorldToScreenPoint`, `ScreenToWorldPoint` e `ViewportToWorldPoint`, além de várias propriedades de somente leitura do pipeline de renderização. |
| `Canvas` | `renderMode`, `worldCamera`, `sortingOrder`, `pixelPerfect`, `planeDistance`. |
| `CanvasGroup` | `alpha`, `interactable`, `blocksRaycasts`. |
| `LookAtConstraint`, `AimConstraint`, `ParentConstraint`, `PositionConstraint`, `RotationConstraint`, `ScaleConstraint` | `weight`, `constraintActive`, `AddSource`, `RemoveSource`, `SetSource`. |
| `Gradient` | `colorKeys`, `alphaKeys`, `Evaluate`, `mode`. |
| `ScriptableCullingParameters` | Estrutura de parâmetros de descarte do pipeline de renderização. |

### Animação

| Tipo exposto | Observações |
| --- | --- |
| `Animator` | `runtimeAnimatorController`, `avatar`, `rootPosition`, `rootRotation`, `applyRootMotion`, `speed`, `updateMode`, `cullingMode`, `GetFloat`/`SetFloat`, `GetBool`/`SetBool`, `GetInteger`/`SetInteger`, `SetTrigger`, `ResetTrigger`, `IsInTransition`, `Play`, `CrossFade`, `GetCurrentAnimatorStateInfo`, `GetLayerWeight`, `SetLayerWeight`, `GetIKPosition`, `SetIKPosition`, `SetIKRotation`, `GetBoneTransform`. |
| `Animation` | Componente de animação legado (reprodução, transição suave e IsPlaying). |
| `AnimationClip` | `name`, `length`, `frameRate`, `wrapMode`, `events`. |
| `AnimationCurve` | `keys`, `Evaluate`, `AddKey`, `MoveKey`. |
| `AnimationEvent` | `functionName`, `time`, `floatParameter`, `intParameter`, `stringParameter`. |
| `AnimationState` | Estado de animação legado. |
| `AnimatorOverrideController`, `RuntimeAnimatorController` | Recursos de controlador do Animator. O controlador de substituição tem um indexador `this[clipName]`. |
| `AnimatorControllerParameter` | `name`, `type`, `defaultFloat`, `defaultInt`, `defaultBool`. |
| `Avatar`, `AvatarMask` | Recurso de avatar humanoide e máscara. |
| `Motion` | Tipo base de movimento para árvores de mesclagem. |

As estruturas `AnimatorClipInfo`, `AnimatorStateInfo` e `AnimatorTransitionInfo` também têm wrappers. Esses tipos por valor são retornados nas consultas ao Animator.

### Física

| Tipo exposto | Observações |
| --- | --- |
| `Rigidbody` | `mass`, `drag`, `angularDrag`, `useGravity`, `isKinematic`, `velocity`, `angularVelocity`, `position`, `rotation`, `AddForce`, `AddTorque`, `AddForceAtPosition`, `MovePosition`, `MoveRotation`, `Sleep`, `WakeUp`, `IsSleeping`. |
| `ArticulationBody` | Wrapper de articulação da física (PhysX), com configurações de acionamento e de junta, `linearVelocity` e `AddForce`. |
| `Collider`, `BoxCollider`, `SphereCollider`, `CapsuleCollider`, `MeshCollider`, `WheelCollider`, `TerrainCollider`, `CharacterController` | `enabled`, `isTrigger`, `material`, `sharedMaterial`, `bounds` e campos de tamanho específicos de cada tipo (`size`, `radius`, `center` e `height`). |
| `CharacterJoint`, `ConfigurableJoint`, `FixedJoint`, `HingeJoint`, `SpringJoint`, `Joint` | Membros padrão das juntas de física. Inclui `connectedBody`, `anchor`, `breakForce`, `xMotion`, `yMotion`, `zMotion` e acionamento por eixo. |
| `Collision`, `Collision2D` | Pacote de dados da colisão. Inclui `relativeVelocity`, `contacts`, `impulse`, `gameObject`, `transform` e `rigidbody`. |
| `Cloth` | Componente de simulação de tecido. |
| `ConstantForce`, `ConstantForce2D` | Aplica força constante. |
| `PhysicsMaterial2D` | Material de física 2D. |
| `PhysicsUpdateBehaviour2D` | Classe base dos efetores 2D. |

### Física 2D

| Tipo exposto | Observações |
| --- | --- |
| `AnchoredJoint2D`, `Joint2D` | Classes base das juntas 2D. |
| `AreaEffector2D`, `BuoyancyEffector2D`, `Effector2D` | Efetores de campo 2D. |
| `BoxCollider2D`, `CapsuleCollider2D`, `CircleCollider2D`, `CompositeCollider2D`, `Collider2D` | Colliders 2D. Incluem `size`, `radius`, `edgeRadius`, `usedByComposite` e consultas de contato. |

### Áudio

| Tipo exposto | Observações |
| --- | --- |
| `AudioSource` | `clip`, `outputAudioMixerGroup`, `volume`, `pitch`, `mute`, `loop`, `priority`, `spatialBlend`, `dopplerLevel`, `rolloffMode`, `minDistance`, `maxDistance`, `Play`, `PlayOneShot`, `Stop`, `Pause`, `UnPause`, `isPlaying`, `time`, `timeSamples`. |
| `AudioListener` | `volume`, `pause`. |
| `AudioClip` | `length`, `samples`, `channels`, `frequency`, `loadState`, `GetData`, `SetData`. |
| `AudioReverbZone` | Predefinição de reverberação da zona. |
| `AudioBehaviour` | Classe base. |

### Partículas

O wrapper de `ParticleSystem` inclui as estruturas aninhadas `Burst`, `ColliderData`, `CollisionModule`, `ColorBySpeedModule`, `ColorOverLifetimeModule`, `CustomDataModule`, `EmissionModule`, `EmitParams`, `ExternalForcesModule`, `ForceOverLifetimeModule`, `InheritVelocityModule`, `LifetimeByEmitterSpeedModule`, `LightsModule`, `LimitVelocityOverLifetimeModule`, `SubEmittersModule`, `MinMaxGradient`, `NoiseModule`, `Particle`, `PlaybackState`, `RotationBySpeedModule`, `RotationOverLifetimeModule`, `ShapeModule`, `SizeBySpeedModule`, `SizeOverLifetimeModule`, `TextureSheetAnimationModule`, `TrailModule`, `Trails` e `VelocityOverLifetimeModule`. Cada uma corresponde ao módulo de mesmo nome no Unity e expõe suas opções de ativação e curvas de animação. Consulte a lista completa de membros em `_LUAINSTANCE_ScriptedParticleSystem`.

### Outros tipos de cena e recursos

| Tipo exposto | Observações |
| --- | --- |
| `Scene` | Estrutura da cena. Inclui `name`, `path`, `buildIndex`, `rootCount` e `GetRootGameObjects`. |
| `TextMesh` | Texto 3D legado. Inclui `text`, `font`, `fontSize`, `color` e `alignment`. |
| `BillboardAsset` | Billboard para representar árvores ou outros objetos à distância (impostor). |

## `UnityEngine.AI`

```lua
UnityEngineAI = require("UnityEngine.AI")
```

| Tipo exposto | Resumo |
| --- | --- |
| `NavMesh` | Funções estáticas globais para consultar a malha de navegação. Incluem `SamplePosition`, `Raycast`, `CalculatePath`, `FindClosestEdge`, `allAreas` e `GetAreaNames`, além de funções para ligações (`IsLinkActive`, `SetLinkActive`, `IsLinkOccupied`, `IsLinkValid`, `GetLinkOwner` e `SetLinkOwner`). Acesse por `UnityEngineAI.NavMesh.*`. Veja `_LUASTATIC_ScriptedNavMesh`. |
| `NavMeshAgent` | Componente de agente de navegação. Inclui `destination`, `speed`, `angularSpeed`, `acceleration`, `stoppingDistance`, `SetDestination`, `ResetPath`, `Warp`, `isStopped`, `remainingDistance` e `pathStatus`. Veja `_LUAINSTANCE_ScriptedNavMeshAgent`. |
| `NavMeshData` | Recurso com a malha de navegação gerada. |
| `NavMeshHit` | Estrutura que `SamplePosition` ou `Raycast` retorna. Inclui `position`, `normal`, `distance`, `mask` e `hit`. |

## `UnityEngine.UI`

```lua
UI = require("UnityEngine.UI")
```

| Tipo exposto | Resumo |
| --- | --- |
| `UIBehaviour` | Classe base do uGUI com `IsActive` e `IsDestroyed`. |
| `AnimationTriggers` | Conjunto de nomes de gatilhos de `Selectable` (`normalTrigger`, `highlightedTrigger`, `pressedTrigger`, `selectedTrigger` e `disabledTrigger`). |
| `BaseMeshEffect` | Classe base dos efeitos de interface que modificam malhas. |
| `BaseRaycaster` | Classe base dos componentes que lançam raios na interface. |
| `Button` | Evento `onClick`, `interactable`, transição e `OnSubmit`. Veja `_LUAINSTANCE_ScriptedButton`. |
| `CanvasScaler` | `uiScaleMode`, `referenceResolution`, `screenMatchMode`, `matchWidthOrHeight`, `dynamicPixelsPerUnit`. |
| `Dropdown` | `value`, `options`, `captionText`, `captionImage`, `itemText`, `itemImage`, `template`, `onValueChanged`. |
| `FontData` | Estrutura de estilo de texto. Inclui `font`, `fontSize`, `fontStyle` e `alignment`. |
| `Graphic` | Classe base dos elementos gráficos renderizáveis da interface. Inclui `color`, `material`, `raycastTarget`, `canvas`, `SetVerticesDirty` e `SetLayoutDirty`. |
| `GraphicRaycaster` | Lança raios no Canvas. Inclui `ignoreReversedGraphics` e `blockingObjects`. |
| `GridLayoutGroup` | `cellSize`, `spacing`, `startCorner`, `startAxis`, `constraint`, `constraintCount`, `childAlignment`. |
| `HorizontalLayoutGroup`, `VerticalLayoutGroup`, `HorizontalOrVerticalLayoutGroup`, `LayoutGroup` | `spacing`, `childAlignment`, `childForceExpandWidth`/Height, `childControlWidth`/Height. |
| `Image` | `sprite`, `color`, `type`, `fillMethod`, `fillAmount`, `preserveAspect`, `raycastTarget`. |
| `InputField` | `text`, `placeholder`, `characterLimit`, `contentType`, `lineType`, `onValueChanged`, `onEndEdit`, `ActivateInputField`, `DeactivateInputField`, `Select`. |
| `LayoutElement` | `preferredWidth`, `preferredHeight`, `minWidth`, `minHeight`, `flexibleWidth`, `flexibleHeight`, `ignoreLayout`. |
| `Mask` | `showMaskGraphic`, `IsRaycastLocationValid`. |
| `MaskableGraphic` | Sinalizador `maskable` para elementos gráficos filhos. |
| `Outline`, `Shadow` | `effectColor`, `effectDistance`, `useGraphicAlpha`. |
| `Scrollbar` | `value`, `size`, `numberOfSteps`, `direction`, `onValueChanged`. |
| `Selectable` | Classe base de elementos selecionáveis da interface. Inclui `interactable`, `targetGraphic`, `transition`, `colors`, `spriteState`, `animationTriggers`, `navigation` e `Select`. |
| `Slider` | `minValue`, `maxValue`, `value`, `wholeNumbers`, `direction`, `onValueChanged`. |
| `Text` | `text`, `font`, `fontSize`, `fontStyle`, `alignment`, `color`, `supportRichText`, `horizontalOverflow`, `verticalOverflow`, `resizeTextForBestFit`. |
| `Toggle` | `isOn`, `group`, `graphic`, `onValueChanged`. |
| `ToggleGroup` | `allowSwitchOff`, `NotifyToggleOn`, `AnyTogglesOn`, `ActiveToggles`, `SetAllTogglesOff`. |
