---
title: "Bindings do UnityEngine"
description: "Referência dos tipos do Unity disponíveis para scripts Lua no ChilloutVR por meio de UnityEngine, UnityEngine.AI e UnityEngine.UI."
tags: [lua, api, bindings, unity]
source: "ABI.Scripting.CVRSTL.Common.Modules.UnityEngineLuaModule (Assembly-CSharp.dll)"
sourceHash: "16facd4ab164"
---

Esses três módulos permitem que scripts Lua realizem a maior parte das operações na cena. A chamada `require("UnityEngine")` disponibiliza os tipos básicos do Unity, como estruturas matemáticas, GameObjects e tipos de renderização, animação, física, áudio e partículas, enquanto `require("UnityEngine.AI")` dá acesso aos tipos de navegação e `require("UnityEngine.UI")` aos componentes do uGUI. Os membros expostos mantêm os nomes do Unity, e a escrita geralmente exige que o objeto pertença ao conteúdo em que o script é executado.

O funcionamento dos wrappers está descrito no [Catálogo de bindings](./bindings), e as regras de acesso estão em [Contexto e permissões](./context-and-permissions). A build atual do jogo usa o Unity 6, por isso os wrappers incluem membros mais recentes do Unity, como `PhysicsMaterial` (que substitui `PhysicMaterial`), `transformHandle`, `GetEntityId` e `Time.timeAsRational`.

## `UnityEngine` [#unityengine]

```lua
UnityEngine = require("UnityEngine")
```

Como este é o maior módulo, cada linha apresenta um resumo do wrapper, sem enumerar todos os membros. Quando a tabela indica a classe do wrapper, é nela que se encontra a lista definitiva dos membros expostos na build do jogo.

### Estruturas básicas de matemática e geometria [#core-math--geometry-structs]

O módulo expõe essas estruturas por meio de wrappers `_LUASTRUCT_Scripted<Name>` e as passa por valor. Também fornece construtores para instanciá-las, como `UnityEngine.NewVector3(x, y, z)` e `UnityEngine.NewQuaternion(...)`.

| Tipo exposto | Membros |
| --- | --- |
| `Vector2` | Componentes `x` e `y`, com operações aritméticas e recursos para cálculo de produto escalar, interpolação linear e magnitude. Consulte `_LUASTRUCT_ScriptedVector2`. |
| `Vector2Int` | Vetor bidimensional com componentes inteiros. |
| `Vector3` | Componentes `x`, `y` e `z`, com o conjunto completo de recursos matemáticos (`Cross`, `Dot`, `Lerp`, `Slerp`, `Project`, `Reflect`, `Distance`, `magnitude` e `normalized`). |
| `Vector3Int` | Vetor tridimensional com componentes inteiros. |
| `Vector4` | Componentes `x`, `y`, `z` e `w`, com interpolação linear, projeção, produto escalar e cálculo de distância. |
| `Quaternion` | Componentes `x`, `y`, `z` e `w` e operações `Euler`, `AngleAxis`, `LookRotation`, `Slerp`, `Inverse` e `RotateTowards`. |
| `Matrix4x4` | Recursos básicos para trabalhar com matrizes 4 × 4. |
| `Color` | Canais `r`, `g`, `b` e `a` e operações `Lerp`, `HSVToRGB` e `RGBToHSV`. |
| `Color32` | Representa uma cor com um byte por canal. |
| `Rect` | `x`, `y`, `width`, `height`, `Contains`, `Overlaps`. |
| `RectInt` | Representa um retângulo com coordenadas inteiras. |
| `RectOffset` | Reúne as margens esquerda, direita, superior e inferior. |
| `Bounds` | Caixa delimitadora alinhada aos eixos, com `center`, `extents`, `size`, `Contains`, `Encapsulate`, `Expand`, `Intersects` e `SqrDistance`. |
| `BoundsInt` | Representa uma caixa delimitadora alinhada aos eixos em coordenadas inteiras. |
| `BoneWeight` | Tupla com os pesos dos ossos que deformam a malha. |
| `BoundingSphere` | Esfera definida pelo centro e pelo raio. |
| `RaycastHit`, `RaycastHit2D` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `textureCoord`. |
| `ContactPoint` | Dados de um ponto de contato em uma colisão (`point`, `normal`, `separation`, `thisCollider` e `otherCollider`). |
| `ConstraintSource` | `sourceTransform`, `weight`. |
| `JointDrive`, `JointLimits`, `JointMotor`, `JointSpring`, `SoftJointLimit`, `SoftJointLimitSpring` | Estruturas que reúnem os parâmetros das juntas de física. |
| `ArticulationDrive` | Reúne os parâmetros de acionamento da articulação. |
| `SphericalHarmonicsL2` | Armazena os coeficientes da sonda de iluminação ambiente. |
| `WheelHit` | Dados de uma amostra do contato do collider da roda com o solo. |
| `LayerMask` | Funções auxiliares para manipular as máscaras de bits das camadas. |

### Funções auxiliares estáticas [#static-helpers]

As funções estáticas ficam disponíveis na instância única do módulo, como mostra a chamada `UnityEngine.Mathf.Sin(x)`.

| Tipo exposto | Membros |
| --- | --- |
| `Mathf` | Expõe todos os membros estáticos de `Mathf` no Unity, entre eles `Sin`, `Cos`, `Lerp`, `Clamp`, `PerlinNoise` e `Approximately`. |
| `Time` | `time`, `deltaTime`, `fixedDeltaTime`, `timeScale`, `frameCount`. |
| `Random` | `value`, `Range`, `insideUnitSphere`, `onUnitSphere`, `rotation`. |
| `Physics` | `Raycast`, `SphereCast`, `BoxCast`, `OverlapSphere`, `CheckSphere` e `gravity`. Consulte `_LUAINSTANCE_ScriptedPhysics`. |
| `Graphics` | Funções para copiar texturas e desenhar. |
| `ColorUtility` | `TryParseHtmlString`, `ToHtmlStringRGB`. |
| `AnimatorUtility` | Otimiza os transforms humanoides ou reverte essa otimização. |
| `AudioRenderer`, `AudioSettings` | Tipos que dão acesso às configurações de reprodução de áudio. |
| `RenderSettings` | Configurações da skybox, da iluminação ambiente e da neblina. |
| `Compass` | Expõe a bússola de dispositivos móveis, que pode não ter efeito no modo desktop. |

### Hierarquia de GameObjects, componentes e transforms [#gameobject-tree-components-transforms]

| Tipo exposto | Membros (resumo) |
| --- | --- |
| `UnityEngine.Object` | Classe da qual derivam todos os objetos do Unity, com `name`, `GetInstanceID`, `ToString`, `Destroy`, `DestroyImmediate` (de acesso restrito) e comparação de igualdade. |
| `GameObject` | `name`, `tag`, `layer`, `activeSelf`, `activeInHierarchy`, `transform`, `SetActive`, `AddComponent(typeName)`, `GetComponent(typeName)`, `GetComponentInChildren`, `GetComponents` e `TryGetComponent`. A busca usa as [funções auxiliares para componentes](./bindings#component-helpers) comuns aos wrappers. |
| `Transform` | `position`, `localPosition`, `rotation`, `localRotation`, `eulerAngles`, `localScale`, `parent`, `forward`, `up`, `right`, `Translate`, `Rotate`, `LookAt`, `Find`, iteração pelos objetos filhos, `DetachChildren`, `SetParent`, `SetSiblingIndex`, `InverseTransformPoint` e `TransformDirection`. Consulte `_LUAINSTANCE_ScriptedTransform`. |
| `RectTransform` | Acrescenta `anchoredPosition`, `sizeDelta`, `pivot`, `anchorMin`, `anchorMax`, `offsetMin`, `offsetMax`, `GetWorldCorners` e `GetLocalCorners` aos membros herdados. Consulte `_LUAINSTANCE_ScriptedRectTransform`. |
| `Component`, `Behaviour`, `MonoBehaviour`, `ScriptableObject`, `StateMachineBehaviour`, `TrackedReference` | Expõem os membros das classes base, em especial `gameObject`, `transform`, `enabled` e a comparação de igualdade. |

### Renderização e malhas [#rendering--mesh]

| Tipo exposto | Observações |
| --- | --- |
| `Renderer`, `MeshRenderer`, `SkinnedMeshRenderer`, `BillboardRenderer`, `CanvasRenderer` | `enabled`, `material`, `sharedMaterial`, `materials`, `bounds`, `sortingLayer`, `sortingOrder`, `receiveShadows` e `shadowCastingMode`. O script pode substituir o material ao atribuir um valor a `material`, desde que tenha acesso no escopo `SELF`. Consulte `_LUAINSTANCE_ScriptedMeshRenderer` e `_LUAINSTANCE_ScriptedSkinnedMeshRenderer`. |
| `Mesh` | `vertices`, `normals`, `tangents`, `uv`, de `uv2` a `uv8`, `colors`, `triangles`, `bounds`, `bindposes`, `boneWeights`, `blendShapeCount`, `GetBlendShapeName`, `SetVertices`, `SetTriangles`, `RecalculateNormals`, `RecalculateBounds` e `Clear`. Consulte `_LUAINSTANCE_ScriptedMesh`. |
| `MeshFilter` | `mesh`, `sharedMesh`. |
| `Material` | `color`, `mainTexture`, `mainTextureOffset`, `mainTextureScale`, `shader`, `SetColor`, `SetFloat`, `SetInt`, `SetVector`, `SetMatrix`, `SetTexture`, `GetColor`, `GetFloat`, `GetVector`, `HasProperty`, `EnableKeyword`, `DisableKeyword`. |
| `Texture`, `Texture2D`, `Texture3D`, `RenderTexture`, `Cubemap`, `CubemapArray`, `GraphicsTexture` | Tipos básicos de textura, com `width`, `height`, `format`, `filterMode` e `wrapMode`. A build atual do jogo passou a expor `GraphicsTexture` (`UnityEngine.Rendering.GraphicsTexture`). O tipo `Texture2D` inclui também `SetPixel`, `SetPixels`, `GetPixel`, `Apply`, `EncodeToPNG`, `EncodeToJPG` e `LoadImage`. |
| `Shader` | `Find(name)`, `isSupported`, `passCount`, `renderQueue`. |
| `Camera` | A lista completa está em `_LUAINSTANCE_ScriptedCamera` e inclui `fieldOfView`, `nearClipPlane`, `farClipPlane`, `orthographic`, `orthographicSize`, `clearFlags`, `backgroundColor`, `cullingMask`, `targetTexture`, `Render`, `ScreenPointToRay`, `WorldToScreenPoint`, `ScreenToWorldPoint` e `ViewportToWorldPoint`, além de várias propriedades de somente leitura do pipeline de renderização. |
| `Canvas` | `renderMode`, `worldCamera`, `sortingOrder`, `pixelPerfect`, `planeDistance`. |
| `CanvasGroup` | `alpha`, `interactable`, `blocksRaycasts`. |
| `LookAtConstraint`, `AimConstraint`, `ParentConstraint`, `PositionConstraint`, `RotationConstraint`, `ScaleConstraint` | `weight`, `constraintActive`, `AddSource`, `RemoveSource`, `SetSource`. |
| `Gradient` | `colorKeys`, `alphaKeys`, `Evaluate`, `mode`. |
| `ScriptableCullingParameters` | Estrutura que reúne os parâmetros usados no descarte de objetos pelo pipeline de renderização. |

### Animação [#animation]

| Tipo exposto | Observações |
| --- | --- |
| `Animator` | `runtimeAnimatorController`, `avatar`, `rootPosition`, `rootRotation`, `applyRootMotion`, `speed`, `updateMode`, `cullingMode`, `GetFloat`/`SetFloat`, `GetBool`/`SetBool`, `GetInteger`/`SetInteger`, `SetTrigger`, `ResetTrigger`, `IsInTransition`, `Play`, `CrossFade`, `GetCurrentAnimatorStateInfo`, `GetLayerWeight`, `SetLayerWeight`, `GetIKPosition`, `SetIKPosition`, `SetIKRotation`, `GetBoneTransform`. |
| `Animation` | Componente de animação legado, com reprodução, transição gradual entre animações e IsPlaying. |
| `AnimationClip` | `name`, `length`, `frameRate`, `wrapMode`, `events`. |
| `AnimationCurve` | `keys`, `Evaluate`, `AddKey`, `MoveKey`. |
| `AnimationEvent` | `functionName`, `time`, `floatParameter`, `intParameter`, `stringParameter`. |
| `AnimationState` | Representa um estado de animação do sistema legado. |
| `AnimatorOverrideController`, `RuntimeAnimatorController` | Assets de controladores do Animator. O controlador de substituição oferece o indexador `this[clipName]`. |
| `AnimatorControllerParameter` | `name`, `type`, `defaultFloat`, `defaultInt`, `defaultBool`. |
| `Avatar`, `AvatarMask` | Asset de avatar humanoide e máscara de avatar. |
| `Motion` | Tipo base dos movimentos usados nas árvores de mesclagem. |

As consultas ao Animator retornam as estruturas `AnimatorClipInfo`, `AnimatorStateInfo` e `AnimatorTransitionInfo`, que também são expostas por wrappers de tipos por valor.

### Física [#physics]

| Tipo exposto | Observações |
| --- | --- |
| `Rigidbody` | `mass`, `drag`, `angularDrag`, `useGravity`, `isKinematic`, `velocity`, `angularVelocity`, `position`, `rotation`, `AddForce`, `AddTorque`, `AddForceAtPosition`, `MovePosition`, `MoveRotation`, `Sleep`, `WakeUp`, `IsSleeping`. |
| `ArticulationBody` | Wrapper de articulações do PhysX, que expõe configurações de acionamento e de junta, `linearVelocity` e `AddForce`. |
| `Collider`, `BoxCollider`, `SphereCollider`, `CapsuleCollider`, `MeshCollider`, `WheelCollider`, `TerrainCollider`, `CharacterController` | `enabled`, `isTrigger`, `material`, `sharedMaterial` e `bounds`, além dos campos de tamanho que variam conforme o tipo (`size`, `radius`, `center` e `height`). |
| `CharacterJoint`, `ConfigurableJoint`, `FixedJoint`, `HingeJoint`, `SpringJoint`, `Joint` | Membros comuns das juntas de física, como `connectedBody`, `anchor`, `breakForce`, `xMotion`, `yMotion`, `zMotion` e os ajustes de acionamento por eixo. |
| `Collision`, `Collision2D` | Dados da colisão, com `relativeVelocity`, `contacts`, `impulse`, `gameObject`, `transform` e `rigidbody`. |
| `Cloth` | Componente que simula tecido. |
| `ConstantForce`, `ConstantForce2D` | Componentes que aplicam força constante. |
| `PhysicsMaterial2D` | Tipo que representa um material de física 2D. |
| `PhysicsUpdateBehaviour2D` | Classe da qual derivam os effectors 2D. |

### Física 2D [#physics-2d]

| Tipo exposto | Observações |
| --- | --- |
| `AnchoredJoint2D`, `Joint2D` | Classes das quais derivam as juntas 2D. |
| `AreaEffector2D`, `BuoyancyEffector2D`, `Effector2D` | Effectors para campos de força 2D. |
| `BoxCollider2D`, `CapsuleCollider2D`, `CircleCollider2D`, `CompositeCollider2D`, `Collider2D` | Colliders 2D, com `size`, `radius`, `edgeRadius`, `usedByComposite` e consultas de contato. |

### Áudio [#audio]

| Tipo exposto | Observações |
| --- | --- |
| `AudioSource` | `clip`, `outputAudioMixerGroup`, `volume`, `pitch`, `mute`, `loop`, `priority`, `spatialBlend`, `dopplerLevel`, `rolloffMode`, `minDistance`, `maxDistance`, `Play`, `PlayOneShot`, `Stop`, `Pause`, `UnPause`, `isPlaying`, `time`, `timeSamples`. |
| `AudioListener` | `volume`, `pause`. |
| `AudioClip` | `length`, `samples`, `channels`, `frequency`, `loadState`, `GetData`, `SetData`. |
| `AudioReverbZone` | Predefinição de reverberação aplicada na zona. |
| `AudioBehaviour` | Classe base dos componentes de áudio. |

### Partículas [#particles]

O wrapper de `ParticleSystem` oferece as estruturas aninhadas `Burst`, `ColliderData`, `CollisionModule`, `ColorBySpeedModule`, `ColorOverLifetimeModule`, `CustomDataModule`, `EmissionModule`, `EmitParams`, `ExternalForcesModule`, `ForceOverLifetimeModule`, `InheritVelocityModule`, `LifetimeByEmitterSpeedModule`, `LightsModule`, `LimitVelocityOverLifetimeModule`, `SubEmittersModule`, `MinMaxGradient`, `NoiseModule`, `Particle`, `PlaybackState`, `RotationBySpeedModule`, `RotationOverLifetimeModule`, `ShapeModule`, `SizeBySpeedModule`, `SizeOverLifetimeModule`, `TextureSheetAnimationModule`, `TrailModule`, `Trails` e `VelocityOverLifetimeModule`. Cada estrutura dá acesso às opções de ativação e às curvas de animação do módulo de mesmo nome no Unity. A lista completa de membros está em `_LUAINSTANCE_ScriptedParticleSystem`.

### Outros tipos de cena e assets [#misc--scene--assets]

| Tipo exposto | Observações |
| --- | --- |
| `Scene` | Estrutura que representa a cena, com `name`, `path`, `buildIndex`, `rootCount` e `GetRootGameObjects`. |
| `TextMesh` | Componente legado de texto 3D, com `text`, `font`, `fontSize`, `color` e `alignment`. |
| `BillboardAsset` | Asset de billboard para árvores ou impostores. |

## `UnityEngine.AI` [#unityengineai]

```lua
UnityEngineAI = require("UnityEngine.AI")
```

| Tipo exposto | Resumo |
| --- | --- |
| `NavMesh` | Membros estáticos globais para consultar a malha de navegação, como `SamplePosition`, `Raycast`, `CalculatePath`, `FindClosestEdge`, `allAreas` e `GetAreaNames`, além de funções para consultar ou alterar as ligações (`IsLinkActive`, `SetLinkActive`, `IsLinkOccupied`, `IsLinkValid`, `GetLinkOwner` e `SetLinkOwner`). O acesso é feito por `UnityEngineAI.NavMesh.*`. Consulte `_LUASTATIC_ScriptedNavMesh`. |
| `NavMeshAgent` | Componente de agente de navegação, com `destination`, `speed`, `angularSpeed`, `acceleration`, `stoppingDistance`, `SetDestination`, `ResetPath`, `Warp`, `isStopped`, `remainingDistance` e `pathStatus`. Consulte `_LUAINSTANCE_ScriptedNavMeshAgent`. |
| `NavMeshData` | Asset que armazena a malha de navegação gerada. |
| `NavMeshHit` | Estrutura retornada por `SamplePosition` ou `Raycast`, com `position`, `normal`, `distance`, `mask` e `hit`. |

## `UnityEngine.UI` [#unityengineui]

```lua
UI = require("UnityEngine.UI")
```

| Tipo exposto | Resumo |
| --- | --- |
| `UIBehaviour` | Classe base do uGUI que expõe `IsActive` e `IsDestroyed`. |
| `AnimationTriggers` | Reúne os nomes dos gatilhos de `Selectable` (`normalTrigger`, `highlightedTrigger`, `pressedTrigger`, `selectedTrigger` e `disabledTrigger`). |
| `BaseMeshEffect` | Classe da qual derivam os efeitos de interface que alteram malhas. |
| `BaseRaycaster` | Classe base dos raycasters da interface. |
| `Button` | Expõe o evento `onClick`, `interactable`, a transição e `OnSubmit`. Consulte `_LUAINSTANCE_ScriptedButton`. |
| `CanvasScaler` | `uiScaleMode`, `referenceResolution`, `screenMatchMode`, `matchWidthOrHeight`, `dynamicPixelsPerUnit`. |
| `Dropdown` | `value`, `options`, `captionText`, `captionImage`, `itemText`, `itemImage`, `template`, `onValueChanged`. |
| `FontData` | Estrutura que reúne os atributos de estilo do texto, como `font`, `fontSize`, `fontStyle` e `alignment`. |
| `Graphic` | Classe base dos elementos gráficos que podem ser renderizados na interface, com `color`, `material`, `raycastTarget`, `canvas`, `SetVerticesDirty` e `SetLayoutDirty`. |
| `GraphicRaycaster` | Raycaster do Canvas, com `ignoreReversedGraphics` e `blockingObjects`. |
| `GridLayoutGroup` | `cellSize`, `spacing`, `startCorner`, `startAxis`, `constraint`, `constraintCount`, `childAlignment`. |
| `HorizontalLayoutGroup`, `VerticalLayoutGroup`, `HorizontalOrVerticalLayoutGroup`, `LayoutGroup` | `spacing`, `childAlignment`, `childForceExpandWidth`/Height, `childControlWidth`/Height. |
| `Image` | `sprite`, `color`, `type`, `fillMethod`, `fillAmount`, `preserveAspect`, `raycastTarget`. |
| `InputField` | `text`, `placeholder`, `characterLimit`, `contentType`, `lineType`, `onValueChanged`, `onEndEdit`, `ActivateInputField`, `DeactivateInputField`, `Select`. |
| `LayoutElement` | `preferredWidth`, `preferredHeight`, `minWidth`, `minHeight`, `flexibleWidth`, `flexibleHeight`, `ignoreLayout`. |
| `Mask` | `showMaskGraphic`, `IsRaycastLocationValid`. |
| `MaskableGraphic` | Disponibiliza o sinalizador `maskable` para elementos gráficos filhos. |
| `Outline`, `Shadow` | `effectColor`, `effectDistance`, `useGraphicAlpha`. |
| `Scrollbar` | `value`, `size`, `numberOfSteps`, `direction`, `onValueChanged`. |
| `Selectable` | Classe base dos controles selecionáveis da interface, com `interactable`, `targetGraphic`, `transition`, `colors`, `spriteState`, `animationTriggers`, `navigation` e `Select`. |
| `Slider` | `minValue`, `maxValue`, `value`, `wholeNumbers`, `direction`, `onValueChanged`. |
| `Text` | `text`, `font`, `fontSize`, `fontStyle`, `alignment`, `color`, `supportRichText`, `horizontalOverflow`, `verticalOverflow`, `resizeTextForBestFit`. |
| `Toggle` | `isOn`, `group`, `graphic`, `onValueChanged`. |
| `ToggleGroup` | `allowSwitchOff`, `NotifyToggleOn`, `AnyTogglesOn`, `ActiveToggles`, `SetAllTogglesOff`. |
