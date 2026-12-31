---
title: "Bindings do CCK e do RCC"
description: "Componentes do CCK e tipos do Realistic Car Controller acessíveis por Lua no ChilloutVR por meio dos módulos CVR.CCK e RCC."
tags: [lua, api, bindings, cck]
source: "ABI.Scripting.CVRSTL.Common.Modules.CVR_CCKLuaModule (Assembly-CSharp.dll)"
sourceHash: "8c5786ddcee1"
---

Dois módulos dão acesso a componentes do CCK e a veículos em Lua. A chamada `require("CVR.CCK")` expõe 83 tipos de componentes do CCK, além dos respectivos enums e de alguns construtores. Já `require("RCC")` expõe 20 tipos do Realistic Car Controller. Ao adaptar um script antigo, considere que a build atual do jogo já não permite acessar `CVRAvatarPickupMarker`, `SpawnablePickupMarker` nem a propriedade `ControlPermission` do reprodutor de vídeo.

As tabelas apresentam a função de cada tipo de forma resumida. O [Catálogo de bindings](./bindings) explica o funcionamento dos tipos do Unity e do CCK em Lua, e as [páginas de componentes do CCK](/cck/) descrevem cada componente. O script pode ler qualquer componente acessível. A escrita em um campo e a maioria dos métodos exigem que o componente esteja no próprio conteúdo em que o script é executado. Alguns métodos, porém, funcionam em componentes de qualquer proprietário, entre eles `CVRSpawnable.SetValue`, a maioria dos métodos de `CVRPickupObject` (`ForcePickup`, `ForceRelease`, `ResetLocation`, `SetAutoHold`, os métodos de escrita das configurações de reaparecimento, `UseDown` e `UseUp`), `CVRAttachment.DeAttach`, os métodos de dano de `Health`, `ObjectHealth` e `CombatSystem`, `CVRAudioDriver.PlaySound` e os métodos `CallGlobalFunction`, `Crash` e `Destroy` de um `CVRLuaClientBehaviour`. Scripts de outros conteúdos também podem chamar esses métodos nos props. Ao criar um prop, garanta que continue funcionando mesmo quando algum desses métodos for chamado de fora.

## `CVR.CCK` [#cvrcck]

```lua
CCK = require("CVR.CCK")
```

O módulo contém 83 tipos do CCK, agrupados abaixo por função. Alguns são exclusivos de scripts de mundo: `CVRVideoPlayer` e suas playlists, além de `CVRVariableBuffer`.

### Avatares e objetos que podem ser pegos [#avatar--pickup]

| Tipo | Resumo |
| --- | --- |
| `CVRAvatar` | Componente raiz do avatar, com `viewPosition`, `voicePosition`, `voiceParent`, `useVisemeLipsync`, `visemeMode`, configurações de piscadas e de movimento dos olhos, `WornByMe`, `WornByFriend`, `GetViewWorldPosition` e `GetVoiceWorldPosition`. |
| `CVRAvatarAdvancedTaggingEntry` | Uma entrada de aplicação avançada de tags do avatar (tipo e máscara da tag). |
| `CVRPickupObject` | Componente que permite pegar um objeto, com `gripType`, `maximumGrabDistance`, `autoHold`, `disallowTheft`, `IsPickedUp`, `GrabbedBy`, `HeldBy`, `IsHeldByOther`, `IsGrabbedByMe` e `ControllerRay`. |
| `CVRAttachment` | Encaixa um objeto em um osso ou rastreador. Expõe `attachmentType`, `boneType`, `trackerType`, `IsAttached`, `Attach` e `DeAttach`. |
| `Pickupable`, `SnappingReference`, `CVRSnappingPoint` | Recursos para pegar e encaixar props. |

### Advanced Avatar Settings [#advanced-avatar-settings]

| Tipo | Resumo |
| --- | --- |
| `CVRAdvancedAvatarSettingsPointer` | Instância do ponteiro do menu. |
| `CVRAdvancedAvatarSettingsTrigger` | Zona de gatilho do AAS que serve de alvo para o ponteiro. |

### Props e estado em rede [#spawnable--networked-state]

| Tipo | Resumo |
| --- | --- |
| `CVRSpawnable` | Componente raiz do prop, com `syncValues`, `subSyncs`, `SetValue`, `IsMine`, `SpawnedByMe`, `ownerId`, `propPrivacy`, `spawnableType` e `Delete`. A chamada a `Delete()` em um prop próprio remove o prop para todos quando parte do cliente de quem o colocou na cena. Nos demais clientes, a chamada apenas oculta o prop. Os métodos `ForceUpdate` e `SetSyncTickRate` ainda existem para permitir o carregamento de scripts antigos, mas não têm efeito. |
| `CVRSpawnableValue` | Um valor sincronizado do prop. |
| `CVRSpawnableMenuValue` | Valor do prop associado ao menu (criado com `CCK.NewCVRSpawnableMenuValue()`). |
| `CVRSpawnableSubSync` | Sincronização secundária de um transform do prop (criada com `CCK.NewCVRSpawnableSubSync()`). |
| `CVRSpawnableTrigger` | Zona de gatilho de um prop. |
| `CVRObjectSync`, `CVRObjectSyncTask` | Sincronizam a posição, a rotação, o estado de ativação de um objeto do mundo e quem o segura para todos na instância. Consulte [CVR Object Sync](/cck/components/cvr-object-sync). |
| `CVRParameterStream`, `CVRParameterStreamEntry` | Transferem valores do jogo, como dados de tempo, entrada ou rastreamento, para parâmetros do Animator, buffers de variáveis ou valores sincronizados. Consulte [CVR Parameter Stream](/cck/components/cvr-parameter-stream). |
| `CVRVariableBuffer` | Valor float que outros componentes do CCK podem consultar e controlar. Expõe `value`, `defaultValue` e `SetValue`. Exclusivo de scripts de mundo. |

### Drivers [#drivers]

| Tipo | Resumo |
| --- | --- |
| `AnimatorDriver`, `AnimatorDriverTask`, `CVRAnimatorDriver` | `AnimatorDriver` é o comportamento de estado que altera parâmetros do Animator na entrada ou saída de um estado, enquanto `CVRAnimatorDriver` copia valores de slots animados para parâmetros de outros Animators. Consulte [Animator Driver](/cck/state-behaviours/animator-driver) e [CVR Animator Driver](/cck/components/cvr-animator-driver). |
| `BodyControl`, `BodyControlTask` | Comportamento de estado que ativa ou desativa a IK de uma parte do corpo do jogador local. Consulte [BodyControl](/cck/state-behaviours/body-control). |
| `CVRAudioDriver`, `CVRAudioMaterialParser` | `CVRAudioDriver` alterna os clipes de um AudioSource (`PlaySound`, `PlayNext`, `PlayPrev`). `CVRAudioMaterialParser` copia dados de áudio para parâmetros de shader. |
| `CVRMaterialDriver`, `CVRMaterialDriverTask`, `CVRMaterialUpdater`, `CVRGlobalMaterialPropertyUpdater`, `CVRGlobalShaderUpdater` | Alteram propriedades de materiais e shaders a partir de slots animados, da velocidade do objeto ou de valores globais. |
| `CVRCustomRenderTextureUpdater` | Atualiza uma Custom Render Texture (CRT). |

O componente `CVRCustomRenderTextureUpdater` tem a propriedade `updatePeriod : float`, que indica o intervalo entre atualizações, em segundos (`0` atualiza a cada quadro). Qualquer script pode consultá-la, mas só pode alterá-la em um componente do próprio conteúdo em que é executado. Consulte [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater).

### Interação [#interaction]

| Tipo | Resumo |
| --- | --- |
| `CVRInteractable` | Torna um objeto interativo. `CustomTrigger()` dispara as ações do gatilho personalizado e `CustomTriggerAtIndex(int)` dispara uma única ação pelo índice. |
| `CVRInteractableAction` | Uma ação que pode ser vinculada (`ActionRegister`, `ExecutionType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`). |
| `CVRInteractableActionData`, `CVRInteractableActionOperation` | Dados da operação de uma ação, conforme o tipo (`ActionType`). |
| `CVRToggleStatePointer`, `CVRToggleStateTrigger` | Zonas associadas ao estado de alternância. |
| `CVRAction` | Componente que marca uma ação. |
| `CVRPointer` | Componente que serve de ponteiro para menu ou interação. |
| `Interactable` | Tipo base de `CVRInteractable`. Assim, um `CVRInteractable` também possui estes membros de somente leitura. `IsHovering` e `IsInteracting` indicam se o jogador local está apontando para o objeto ou mantendo pressionado o botão de interação sobre ele. `HoveringController` e `InteractingController` retornam o [`ControllerRay`](./bindings#cvr) do jogador local responsável pela ação (um objeto vazio quando não há nenhum, portanto verifique primeiro `IsHovering` ou `IsInteracting`), e `HoveringControllers` e `InteractingControllers` listam todos esses raios. `IsInteractable` indica se o botão de interação funciona no objeto, `CanInteract` se ele está disponível para interação naquele momento, `AllowMultipleInteractions` se vários raios podem interagir com ele ao mesmo tempo (nunca em um `CVRInteractable`) e `IsInteractableWithinRange(position)` se `position` está perto o suficiente para a interação. |

### Mundo e instância [#world--instance]

| Tipo | Resumo |
| --- | --- |
| `CVRBuilderSpawnable` | Registro de objetos que podem ser colocados na cena pelo mundo. |
| `CVRDataStore` | Componente de armazenamento de dados do mundo. |
| `CVRDistanceConstrain`, `CVRDistanceLod`, `CVRDistanceLodGroup` | Restrições e níveis de detalhe (LOD) em função da distância. |
| `CVRMovementParent` | Define um transform como pai para o movimento do jogador. |
| `CVRNavController` | Orienta a IA pela malha de navegação. |
| `CVRObjectCatalogCategory`, `CVRObjectCatalogEntry`, `CVRObjectLibrary` | Catálogos e bibliotecas de objetos do mundo. |
| `CVRMirror` | Componente de espelho. |
| `CVRPortalMarker` | Marcador de destino de portal. |
| `CVRSkyboxManipulator` | Controle da skybox em tempo de execução. |
| `CVRCameraHelper` | Componente auxiliar para o frustum de visão da câmera. |
| `CVRBlitter` | Componente para cópia de RenderTexture. |
| `CVRSharedPhysicsController` | Controlador da cena de física compartilhada. |
| `FluidVolume` | Volume em que é possível nadar. |
| `GravityZone` | Substitui a gravidade dentro de uma zona. |
| `GameInstanceController` | Controlador de cada instância. |
| `ScoreBoardController`, `ScoreBoardDisplayElementsTeam` | Interface do placar. |
| `ControlPoint` | Ponto de captura que serve de objetivo. |

### Resposta háptica e rastreamento facial [#haptics--face-tracking]

| Tipo | Resumo |
| --- | --- |
| `CVRHapticZone`, `CVRHapticAreaChest` | Zonas hápticas. |
| `CVRFaceTracking` | Acesso aos parâmetros de rastreamento facial. |
| `CVRParticleSound` | Reproduz um som quando uma partícula colide. |

Além dos campos usuais do componente, `CVRFaceTracking` oferece os membros abaixo. Qualquer script pode consultá-los, mas só pode alterar as duas propriedades `PauseBuiltIn` em um componente do próprio conteúdo em que é executado. A página [CVR Face Tracking](/cck/components/cvr-face-tracking) explica o que esses membros controlam.

| Membro | Descrição |
| --- | --- |
| `PauseBuiltInBlinking : bool` | Leitura e escrita. Indica se o componente pode pausar as piscadas do jogo ao mapear uma expressão de olhos fechados. |
| `PauseBuiltInGaze : bool` | Leitura e escrita. Indica se o componente pode pausar o movimento dos olhos realizado pelo jogo ao mapear uma expressão que define a direção do olhar. |
| `AnySyncExpressions(components) : bool, bool, bool` | Método estático acessível como `CCK.CVRFaceTracking.AnySyncExpressions`. Exige uma lista de componentes de rastreamento facial em C#, que Lua não consegue criar. Passar uma tabela com os componentes obtidos por `GetComponent` gera um erro. Essa função auxiliar não pode ser usada em Lua na build atual do jogo. |

Em scripts escritos para builds noturnas anteriores à versão 2026.4.0, remova `IsLocal`, `OverridesBlinking`, `OverridesGaze`, `SyncUpdatedEyeExpressions`, `SyncUpdatedMouthExpressions`, `AnyBlinkingOverride` e `AnyGazeOverride`. Esses membros foram removidos antes da versão estável.

### Combate e dano [#combat--damage]

| Tipo | Resumo |
| --- | --- |
| `CombatSystem` | Regras de combate do mundo, incluindo vida, armadura, escudo e reaparecimento do jogador local. Consulte [Combat System](/cck/components/combat-system). |
| `Damage`, `DamageHit` | Eventos de dano. |
| `Health`, `ObjectHealth` | Componentes de pontos de vida. |
| `GunController` | Controlador de arma. |
| `ForceApplicator` | Fonte de força para empurrar ou lançar para trás. |
| `PhysicsInfluencer` | Influência física sobre objetos individuais. |

### Vídeo [#video]

| Tipo | Resumo |
| --- | --- |
| `CVRVideoPlayer` | Exclusivo de scripts de mundo. Reprodutor de vídeo com `Play`, `Pause`, `Next`, `Previous`, `SetVideo`, `SetTime`, `IsPlaying`, `CurrentPlaylist`, `CurrentPlaylistVideo` e `PlayerState`. |
| `CVRVideoPlayerPlaylist`, `CVRVideoPlayerPlaylistEntity` | Exclusivos de scripts de mundo. Playlists e suas entradas. |

### Shaders [#shaders]

| Tipo | Resumo |
| --- | --- |
| `PlayerMaterialParser` | Interpreta os valores das variáveis globais de shader de cada jogador. |

### Integração com scripts [#scripting-bridge]

| Tipo | Resumo |
| --- | --- |
| `CVRBaseLuaBehaviour` | Classe base de todos os componentes Lua do CVR. Consulte [Componente Lua](./lua-behaviour). |
| `CVRLuaClientBehaviour` | Componente Lua de props e avatares que executa o script no cliente. |
| `CVRBaseLuaBehaviour.BoundObject` | Uma entrada de Bound Objects (nome e referência). |
| `CVRAssetInfo` | `AssetType`, GUID e informações de envio na raiz do recurso. |

### Enums do CCK [#cck-enums]

O módulo também contém os enums do CCK, o que permite usar `CCK.PropPrivacy.owner` diretamente (o outro valor é `CCK.PropPrivacy.everyone`). Os enums são `ActionRegister`, `ActionType`, `AnimatorType`, `AssetType`, `AttachmentType`, `AudioDataType`, `BodyMask`, `BoneType`, `CVRAvatarVisemeMode`, `CVRAvatarVoiceParent`, `ExecutionType`, `GripType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`, `PlayerState`, `PropPrivacy`, `ReferenceType`, `RespawnBehavior`, `SpawnableType`, `Tags`, `TaskType`, `TrackerType` e `Type` (`CVRMaterialDriverTask.Type`).

### Criação de objetos do CCK [#creating-cck-objects]

O script obtém a maioria dos tipos do CCK na cena, mas é possível criar alguns diretamente em Lua:

```lua
CCK.NewCVRDistanceLodGroup()
CCK.NewCVRObjectCatalogCategory()
CCK.NewCVRObjectCatalogEntry()
CCK.NewCVRSpawnableMenuValue()
CCK.NewCVRSpawnableSubSync()
CCK.NewCVRSpawnableValue()
```

## `RCC` (Realistic Car Controller) [#rcc-realistic-car-controller]

```lua
RCC = require("RCC")
```

| Tipo | Resumo |
| --- | --- |
| `RCC` | Interface principal de acesso ao RCC. Sua criação e seus membros estáticos só estão disponíveis em scripts de mundo. |
| `RCC_CarControllerV3` | Controlador de veículo com acelerador, freio, direção, marcha, configurações de áudio e danos nas rodas. |
| `RCC_CarControllerV3.ConfigureVehicleSubsteps` | Estrutura de configuração dos subpassos da física. |
| `RCC_CarControllerV3.Gear` | Estrutura que define a relação de transmissão de cada marcha. |
| `RCC_Camera`, `RCC_CinematicCamera` | Rigs de câmeras para veículos. |
| `RCC_Caliper`, `RCC_Exhaust`, `RCC_Light`, `RCC_Mirror` | Peças visuais dos veículos. |
| `RCC_Core`, `RCC_Settings`, `RCC_Version`, `RCC_AssetPaths` | Estado e configurações globais do RCC. |
| `RCC_FuelStation`, `RCC_RepairStation`, `RCC_Teleporter`, `RCC_Waypoint`, `RCC_SceneManager` | Recursos de apoio a veículos dispostos no mundo. |
| `RCC_Inputs` | Estrutura de entrada (acelerador, freio, direção, freio de mão e embreagem). |

Os enums do módulo são `AudioType`, `IndicatorsOn`, `WheelDamage` e `WheelType`, todos aninhados em `RCC_CarControllerV3`.
