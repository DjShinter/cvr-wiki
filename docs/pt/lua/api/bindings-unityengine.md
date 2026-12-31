---
title: "Bindings do UnityEngine"
description: "Tipos do Unity acessíveis por Lua no ChilloutVR por meio dos módulos UnityEngine, UnityEngine.AI e UnityEngine.UI."
tags: [lua, api, bindings, unity]
source: "ABI.Scripting.CVRSTL.Common.Modules.UnityEngineLuaModule (Assembly-CSharp.dll)"
sourceHash: "b7b9d572684d"
---

Esses três módulos dão acesso à maior parte das operações que um script realiza na cena. A chamada `require("UnityEngine")` disponibiliza os tipos básicos do Unity (estruturas matemáticas, GameObjects, renderização, animação, física, áudio e partículas), `require("UnityEngine.AI")` fornece os tipos de navegação e `require("UnityEngine.UI")` os componentes do uGUI. Os membros conservam os nomes usados no Unity, de modo que é possível consultar a documentação do próprio Unity para saber o que fazem. O script pode ler os membros de qualquer objeto acessível, mas os métodos de escrita e a maioria dos métodos que realizam alterações só funcionam em objetos do próprio conteúdo em que o script é executado (consulte as exceções em [Contexto e permissões](./context-and-permissions#reading-and-changing-objects)).

Apenas parte dos membros de cada tipo do Unity está disponível. As tabelas indicam os membros mais usados pelos scripts, sem enumerar todas as sobrecargas. O uso de um membro indisponível gera um erro. Como o jogo usa o Unity 6, Lua oferece os nomes dessa versão, como `Rigidbody.linearVelocity`, `linearDamping` e `angularDamping` (os antigos `velocity`, `drag` e `angularDrag` continuam funcionando como aliases), além de membros mais recentes, como `GetEntityId` e `Time.timeAsRational`. O [Catálogo de bindings](./bindings) explica o funcionamento dos valores, operadores e construtores, e [Contexto e permissões](./context-and-permissions) descreve as regras de acesso.

## `UnityEngine` [#unityengine]

```lua
UnityEngine = require("UnityEngine")
```

Este é o maior módulo, por isso cada linha resume um tipo sem listar todos os membros. Quatro tipos são exclusivos de scripts de mundo: `Mesh`, `MeshFilter`, `CharacterController` e `RenderSettings`. Qualquer uso desses tipos em um script de avatar ou prop gera um erro.

### Estruturas básicas de matemática e geometria [#core-math--geometry-structs]

Esses tipos são passados por valor. A leitura retorna uma cópia. Para criar uma instância, chame o tipo, como em `UnityEngine.Vector3(x, y, z)`, ou use a função correspondente, como `UnityEngine.NewVector3(x, y, z)` e `UnityEngine.NewQuaternion(x, y, z, w)`.

| Tipo | Membros |
| --- | --- |
| `Vector2` | `x` e `y`, operações aritméticas, produto escalar, interpolação linear e magnitude. |
| `Vector2Int` | Vetor 2D com componentes inteiros. |
| `Vector3` | `x`, `y` e `z`, com o conjunto completo de operações matemáticas (`Cross`, `Dot`, `Lerp`, `Slerp`, `Project`, `Reflect`, `Distance`, `magnitude` e `normalized`). |
| `Vector3Int` | Vetor 3D com componentes inteiros. |
| `Vector4` | `x`, `y`, `z` e `w`, com interpolação linear, projeção, produto escalar e cálculo de distância. |
| `Quaternion` | `x`, `y`, `z` e `w`, além de `Euler`, `AngleAxis`, `LookRotation`, `Slerp`, `Inverse` e `RotateTowards`. |
| `Matrix4x4` | Operações básicas com matrizes 4 × 4. |
| `Color` | `r`, `g`, `b` e `a`, além de `Lerp`, `HSVToRGB` e `RGBToHSV`. |
| `Color32` | Cor com um byte por canal. |
| `Rect` | `x`, `y`, `width`, `height`, `Contains`, `Overlaps`. |
| `RectInt` | Retângulo com coordenadas inteiras. |
| `RectOffset` | Margens esquerda, direita, superior e inferior. |
| `Bounds` | Caixa delimitadora alinhada aos eixos, com `center`, `extents`, `size`, `Contains`, `Encapsulate`, `Expand`, `Intersects` e `SqrDistance`. |
| `BoundsInt` | Caixa delimitadora alinhada aos eixos em coordenadas inteiras. |
| `BoneWeight` | Tupla de pesos dos ossos que deformam a malha. |
| `BoundingSphere` | Centro e raio. |
| `RaycastHit`, `RaycastHit2D` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `textureCoord`. |
| `ContactPoint` | Ponto de contato em uma colisão (`point`, `normal`, `separation`, `thisCollider` e `otherCollider`). |
| `ConstraintSource` | `sourceTransform`, `weight`. |
| `JointDrive`, `JointLimits`, `JointMotor`, `JointSpring`, `SoftJointLimit`, `SoftJointLimitSpring` | Estruturas com parâmetros das juntas de física. |
| `ArticulationDrive` | Parâmetros de acionamento de um corpo articulado. |
| `SphericalHarmonicsL2` | Coeficientes da sonda de iluminação ambiente. |
| `WheelHit` | Amostra do contato do collider da roda com o solo. |
| `LayerMask` | Funções auxiliares para máscaras de bits das camadas. |

### Funções auxiliares estáticas [#static-helpers]

O acesso ocorre pela instância única do módulo, por exemplo, `UnityEngine.Mathf.Sin(x)`.

| Tipo | Membros |
| --- | --- |
| `Mathf` | Todos os membros estáticos de `Mathf` do Unity, como `Sin`, `Cos`, `Lerp`, `Clamp`, `PerlinNoise` e `Approximately`. |
| `Time` | `time`, `deltaTime`, `fixedDeltaTime`, `timeScale`, `frameCount`. |
| `Random` | `value`, `Range`, `insideUnitSphere`, `onUnitSphere`, `rotation`. |
| `Physics` | `Raycast`, `SphereCast`, `BoxCast`, `Linecast`, `OverlapSphere`, `CheckSphere`, `gravity`, `AllLayers`. `IgnoreLayerCollision` só funciona em scripts de mundo. Na chamada com posição e direção, `Raycast` recebe `(origin, direction, maxDistance, layerMask, queryTriggerInteraction)` e retorna o sinalizador de acerto e o `RaycastHit`. |
| `Graphics` | Funções auxiliares de cópia de texturas e desenho. |
| `ColorUtility` | `TryParseHtmlString`, `ToHtmlStringRGB`. |
| `AnimatorUtility` | Otimiza os transforms humanoides ou reverte a otimização. |
| `AudioRenderer`, `AudioSettings` | Configurações de reprodução. |
| `RenderSettings` | Exclusivo de scripts de mundo. `skybox`, iluminação ambiente (`ambientLight`, `ambientMode` e relacionados), neblina (`fog`, `fogColor`, `fogDensity` e relacionados). |
| `Compass` | Bússola de dispositivos móveis. Está disponível, mas pode não ter efeito no modo desktop. |

### Hierarquia de GameObjects, componentes e transforms [#gameobject-tree-components-transforms]

| Tipo | Membros (resumo) |
| --- | --- |
| `UnityEngine.Object` | Classe base de todos os objetos do Unity, com `name`, `GetInstanceID`, `GetEntityId`, `ToString` e comparação de igualdade. Como `Destroy` não está disponível, use `SetActive(false)` para ocultar objetos. |
| `GameObject` | `name`, `tag`, `layer`, `activeSelf`, `activeInHierarchy`, `transform`, `SetActive`, `GetComponent(typeName)`, `GetComponentInChildren`, `GetComponents`, `TryGetComponent`. O método `AddComponent` não está disponível. As consultas de componentes recebem o nome do tipo, conforme descrito nas [funções auxiliares para componentes](./bindings#component-helpers). `UnityEngine.GameObject(name)` cria um objeto. `Instantiate` e `CreatePrimitive` só funcionam em scripts de mundo. |
| `Transform` | `position`, `localPosition`, `rotation`, `localRotation`, `eulerAngles`, `localEulerAngles`, `localScale`, `lossyScale`, `parent`, `root`, `forward`, `up`, `right`, `Translate`, `Rotate`, `LookAt`, `Find`, `childCount`, `GetChild`, `SetParent`, `IsChildOf`, `GetSiblingIndex`, `SetSiblingIndex`, `TransformPoint`, `InverseTransformPoint`, `TransformDirection`, `InverseTransformDirection`. |
| `RectTransform` | Acrescenta `anchoredPosition`, `anchoredPosition3D`, `sizeDelta`, `pivot`, `anchorMin`, `anchorMax`, `offsetMin` e `offsetMax`. |
| `Component`, `Behaviour`, `MonoBehaviour`, `ScriptableObject`, `StateMachineBehaviour`, `TrackedReference` | Membros das classes base, principalmente `gameObject`, `transform`, `enabled` e comparação de igualdade. |

### Renderização e malhas [#rendering--mesh]

| Tipo | Observações |
| --- | --- |
| `Renderer`, `MeshRenderer`, `SkinnedMeshRenderer`, `BillboardRenderer`, `CanvasRenderer` | `enabled`, `material`, `sharedMaterial`, `materials`, `sharedMaterials`, `bounds`, `sortingLayerName`, `sortingLayerID`, `sortingOrder`, `receiveShadows`, `shadowCastingMode`. `SkinnedMeshRenderer` acrescenta `GetBlendShapeWeight`, `SetBlendShapeWeight`, `rootBone` e `bones`. A alteração de um material só funciona em renderizadores do próprio conteúdo em que o script é executado. |
| `Mesh` | Exclusivo de scripts de mundo. `vertices`, `normals`, `tangents`, de `uv` a `uv8`, `colors`, `triangles`, `bounds`, `bindposes`, `boneWeights`, `blendShapeCount`, `GetBlendShapeName`, `SetVertices`, `SetTriangles`, `RecalculateNormals`, `RecalculateBounds`, `Clear`. Crie a malha com `UnityEngine.Mesh()`. O exemplo de [geração de malha em tempo de execução](../examples/runtime-mesh-gen) constrói um cubo. |
| `MeshFilter` | Exclusivo de scripts de mundo. `mesh`. |
| `Material` | `color`, `mainTexture`, `mainTextureOffset`, `mainTextureScale`, `shader`, `renderQueue`, `SetColor`, `SetFloat`, `SetInteger`, `SetVector`, `SetMatrix`, `SetTexture`, `GetColor`, `GetFloat`, `GetInteger`, `GetVector`, `HasProperty`, `EnableKeyword`, `DisableKeyword`. Não é possível criar materiais em Lua. |
| `Texture`, `Texture2D`, `Texture3D`, `RenderTexture`, `Cubemap`, `CubemapArray`, `GraphicsTexture` | `width`, `height`, `format`, `filterMode`, `wrapMode`. `Texture2D` acrescenta `SetPixel`, `SetPixels`, `GetPixel`, `GetPixels`, `ReadPixels` e `Apply`. Só é possível criar `Cubemap` e `CubemapArray` em Lua. |
| `Shader` | `Find(name)`, `isSupported`, `passCount`, `renderQueue`. |
| `Camera` | `fieldOfView`, `nearClipPlane`, `farClipPlane`, `orthographic`, `orthographicSize`, `clearFlags`, `backgroundColor`, `cullingMask`, `targetTexture`, `Render`, `ScreenPointToRay`, `WorldToScreenPoint`, `ScreenToWorldPoint`, `ViewportToWorldPoint` e várias propriedades de renderização de somente leitura. `GetSkyboxMaterial` só funciona em scripts de mundo. |
| `Canvas` | `renderMode`, `worldCamera`, `sortingOrder`, `pixelPerfect`, `planeDistance`. |
| `CanvasGroup` | `alpha`, `interactable`, `blocksRaycasts`. |
| `LookAtConstraint`, `AimConstraint`, `ParentConstraint`, `PositionConstraint`, `RotationConstraint`, `ScaleConstraint` | `weight`, `constraintActive`, `AddSource`, `RemoveSource`. |
| `Gradient` | `colorKeys`, `alphaKeys`, `Evaluate`, `mode`. |
| `ScriptableCullingParameters` | Estrutura de parâmetros do pipeline de descarte de objetos. |

### Animação [#animation]

| Tipo | Observações |
| --- | --- |
| `Animator` | `runtimeAnimatorController`, `avatar`, `rootPosition`, `rootRotation`, `applyRootMotion`, `speed`, `updateMode`, `cullingMode`, `GetFloat`/`SetFloat`, `GetBool`/`SetBool`, `GetInteger`/`SetInteger`, `SetTrigger`, `ResetTrigger`, `IsInTransition`, `Play`, `CrossFade`, `GetCurrentAnimatorStateInfo`, `GetLayerWeight`, `SetLayerWeight`, `GetIKPosition`, `SetIKPosition`, `SetIKRotation`, `GetBoneTransform`. |
| `Animation` | Componente de animação legado (reprodução, transição gradual entre animações, IsPlaying). |
| `AnimationClip` | `name`, `length`, `frameRate`, `wrapMode`, `events`. |
| `AnimationCurve` | `keys`, `Evaluate`, `AddKey`, `MoveKey`. |
| `AnimationEvent` | `functionName`, `time`, `floatParameter`, `intParameter`, `stringParameter`. |
| `AnimationState` | Estado de animação do sistema legado. |
| `AnimatorOverrideController`, `RuntimeAnimatorController` | Assets de controladores do Animator. O controlador de substituição oferece o indexador `this[clipName]`. |
| `AnimatorControllerParameter` | `name`, `type`, `defaultFloat`, `defaultInt`, `defaultBool`. |
| `Avatar`, `AvatarMask` | Asset de avatar humanoide e máscara de avatar. |
| `Motion` | Tipo base dos movimentos das árvores de mesclagem. |

O módulo também expõe as estruturas `AnimatorClipInfo`, `AnimatorStateInfo` e `AnimatorTransitionInfo`. Esses são os tipos por valor retornados pelas consultas ao Animator.

### Física [#physics]

| Tipo | Observações |
| --- | --- |
| `Rigidbody` | `mass`, `linearDamping`, `angularDamping`, `useGravity`, `isKinematic`, `linearVelocity`, `angularVelocity`, `position`, `rotation`, `AddForce`, `AddTorque`, `AddForceAtPosition`, `MovePosition`, `MoveRotation`, `Sleep`, `WakeUp`, `IsSleeping`. |
| `ArticulationBody` | Corpo articulado com configurações de acionamento e de juntas, `linearVelocity` e `AddForce`. |
| `Collider`, `BoxCollider`, `SphereCollider`, `CapsuleCollider`, `MeshCollider`, `WheelCollider`, `TerrainCollider`, `CharacterController` | `enabled`, `isTrigger`, `material`, `sharedMaterial`, `bounds` e campos de tamanho específicos de cada tipo (`size`, `radius`, `center`, `height`). `CharacterController` só funciona em scripts de mundo. |
| `CharacterJoint`, `ConfigurableJoint`, `FixedJoint`, `HingeJoint`, `SpringJoint`, `Joint` | Membros comuns das juntas de física, como `connectedBody`, `anchor`, `breakForce`, `xMotion`, `yMotion`, `zMotion` e acionamento por eixo. |
| `Collision`, `Collision2D` | Dados da colisão, com `relativeVelocity`, `contacts`, `impulse`, `gameObject`, `transform` e `rigidbody`. |
| `Cloth` | Componente de simulação de tecido. |
| `ConstantForce`, `ConstantForce2D` | Aplicam força constante. |
| `PhysicsMaterial2D` | Material de física 2D. |
| `PhysicsUpdateBehaviour2D` | Classe base dos effectors 2D. |

### Física 2D [#physics-2d]

| Tipo | Observações |
| --- | --- |
| `AnchoredJoint2D`, `Joint2D` | Classes base das juntas 2D. |
| `AreaEffector2D`, `BuoyancyEffector2D`, `Effector2D` | Effectors para campos de força 2D. |
| `BoxCollider2D`, `CapsuleCollider2D`, `CircleCollider2D`, `CompositeCollider2D`, `Collider2D` | Colliders 2D, com `size`, `radius`, `edgeRadius` e consultas de contato. |

### Áudio [#audio]

| Tipo | Observações |
| --- | --- |
| `AudioSource` | `clip`, `outputAudioMixerGroup`, `volume`, `pitch`, `mute`, `loop`, `priority`, `spatialBlend`, `dopplerLevel`, `rolloffMode`, `minDistance`, `maxDistance`, `Play`, `PlayOneShot`, `Stop`, `Pause`, `UnPause`, `isPlaying`, `time`, `timeSamples`. |
| `AudioListener` | Membros do próprio componente (`enabled`, `velocityUpdateMode`). O volume global do listener não está disponível. |
| `AudioClip` | `length`, `samples`, `channels`, `frequency`, `loadState`, `GetData`. |
| `AudioReverbZone` | Predefinição de reverberação da zona. |
| `AudioBehaviour` | Classe base. |

### Partículas [#particles]

`ParticleSystem` inclui os seguintes tipos de módulos: `Burst`, `ColliderData`, `CollisionModule`, `ColorBySpeedModule`, `ColorOverLifetimeModule`, `CustomDataModule`, `EmissionModule`, `EmitParams`, `ExternalForcesModule`, `ForceOverLifetimeModule`, `InheritVelocityModule`, `LifetimeByEmitterSpeedModule`, `LightsModule`, `LimitVelocityOverLifetimeModule`, `SubEmittersModule`, `MinMaxGradient`, `NoiseModule`, `Particle`, `PlaybackState`, `RotationBySpeedModule`, `RotationOverLifetimeModule`, `ShapeModule`, `SizeBySpeedModule`, `SizeOverLifetimeModule`, `TextureSheetAnimationModule`, `TrailModule`, `Trails`, `VelocityOverLifetimeModule`. Cada tipo corresponde ao módulo de mesmo nome no Unity e expõe as opções de ativação e as curvas correspondentes.

### Outros tipos de cena e assets [#misc--scene--assets]

| Tipo | Observações |
| --- | --- |
| `Scene` | `name`, `path`, `buildIndex`, `rootCount`, `isLoaded`, `IsValid`. |
| `TextMesh` | Texto 3D legado, com `text`, `font`, `fontSize`, `color` e `alignment`. |
| `BillboardAsset` | Billboard de árvore ou impostor. |

## `UnityEngine.AI` [#unityengineai]

```lua
UnityEngineAI = require("UnityEngine.AI")
```

| Tipo | Resumo |
| --- | --- |
| `NavMesh` | Consultas à malha de navegação, com `SamplePosition`, `Raycast`, `CalculatePath`, `FindClosestEdge`, `AllAreas`, `GetAreaNames` e funções auxiliares para ligações (`IsLinkActive`, `SetLinkActive`, `IsLinkOccupied`, `IsLinkValid`, `GetLinkOwner`, `SetLinkOwner`). O acesso ocorre por `UnityEngineAI.NavMesh.*`. |
| `NavMeshAgent` | Componente de agente de navegação, com `destination`, `speed`, `angularSpeed`, `acceleration`, `stoppingDistance`, `SetDestination`, `ResetPath`, `Warp`, `isStopped`, `remainingDistance` e `pathStatus`. |
| `NavMeshData` | Asset da malha de navegação gerada. |
| `NavMeshHit` | Estrutura retornada por `SamplePosition` ou `Raycast`, com `position`, `normal`, `distance`, `mask` e `hit`. |

## `UnityEngine.UI` [#unityengineui]

```lua
UI = require("UnityEngine.UI")
```

| Tipo | Resumo |
| --- | --- |
| `UIBehaviour` | Classe base do uGUI com `IsActive` e `IsDestroyed`. |
| `AnimationTriggers` | Reúne os nomes de gatilhos de `Selectable` (`normalTrigger`, `highlightedTrigger`, `pressedTrigger`, `selectedTrigger` e `disabledTrigger`). |
| `BaseMeshEffect` | Classe base dos efeitos de interface que modificam malhas. |
| `BaseRaycaster` | Classe base dos raycasters de interface. |
| `Button` | `interactable`, transição, `OnSubmit`. |
| `CanvasScaler` | `uiScaleMode`, `referenceResolution`, `screenMatchMode`, `matchWidthOrHeight`, `dynamicPixelsPerUnit`. |
| `Dropdown` | `value`, `options`, `captionText`, `captionImage`, `itemText`, `itemImage`, `template`. |
| `FontData` | Estrutura de estilo de texto, com `font`, `fontSize`, `fontStyle` e `alignment`. |
| `Graphic` | Classe base dos elementos gráficos renderizáveis da interface, com `color`, `raycastTarget`, `canvas`, `mainTexture`, `CrossFadeColor` e `CrossFadeAlpha`. |
| `GraphicRaycaster` | Raycaster do Canvas, com `ignoreReversedGraphics` e `blockingObjects`. |
| `GridLayoutGroup` | `cellSize`, `spacing`, `startCorner`, `startAxis`, `constraint`, `constraintCount`, `childAlignment`. |
| `HorizontalLayoutGroup`, `VerticalLayoutGroup`, `HorizontalOrVerticalLayoutGroup`, `LayoutGroup` | `spacing`, `childAlignment`, `childForceExpandWidth`/Height, `childControlWidth`/Height. |
| `Image` | `sprite`, `color`, `type`, `fillMethod`, `fillAmount`, `preserveAspect`, `raycastTarget`. |
| `InputField` | `text`, `placeholder`, `characterLimit`, `contentType`, `lineType`, `ActivateInputField`, `DeactivateInputField`, `Select`. |
| `LayoutElement` | `preferredWidth`, `preferredHeight`, `minWidth`, `minHeight`, `flexibleWidth`, `flexibleHeight`, `ignoreLayout`. |
| `Mask` | `showMaskGraphic`, `IsRaycastLocationValid`. |
| `MaskableGraphic` | Sinalizador `maskable` para elementos gráficos filhos. |
| `Outline`, `Shadow` | `effectColor`, `effectDistance`, `useGraphicAlpha`. |
| `Scrollbar` | `value`, `size`, `numberOfSteps`, `direction`. |
| `Selectable` | Classe base dos controles selecionáveis da interface, com `interactable`, `targetGraphic`, `transition`, `colors`, `spriteState`, `animationTriggers`, `navigation` e `Select`. |
| `Slider` | `minValue`, `maxValue`, `value`, `wholeNumbers`, `direction`. |
| `Text` | `text`, `font`, `fontSize`, `fontStyle`, `alignment`, `color`, `supportRichText`, `horizontalOverflow`, `verticalOverflow`, `resizeTextForBestFit`. |
| `Toggle` | `isOn`, `group`, `graphic`. |
| `ToggleGroup` | `allowSwitchOff`, `NotifyToggleOn`, `AnyTogglesOn`, `ActiveToggles`, `SetAllTogglesOff`. |

As propriedades de eventos do uGUI (`onClick`, `onValueChanged`, `onEndEdit`, `onSubmit`) não podem ser usadas em Lua. Como o jogo não oferece uma versão desses objetos de evento para Lua, a leitura gera um erro e o script não consegue adicionar listeners. Consulte `value`, `isOn` ou `text` em `Update`. Para um objeto em que o jogador clica, use um [CVR Interactable](/cck/components/cvr-interactable) com uma ação Lua Function Call.
