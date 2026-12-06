---
title: "Bindings do CCK e do RCC"
description: "Referência dos componentes do CCK e dos tipos do Realistic Car Controller que os módulos CVR.CCK e RCC expõem a scripts Lua no ChilloutVR."
tags: [lua, api, bindings, cck]
source: "ABI.Scripting.CVRSTL.Common.Modules.CVR_CCKLuaModule (Assembly-CSharp.dll)"
sourceHash: "3e9728a02135"
---

Scripts Lua acessam componentes do CCK e interagem com veículos por meio de dois módulos. A chamada `require("CVR.CCK")` disponibiliza 83 tipos de componentes do CCK, além dos enums e de alguns construtores, enquanto `require("RCC")` expõe 20 tipos do Realistic Car Controller. Na adaptação de scripts antigos, considere que a build atual do jogo já não dá acesso a `CVRAvatarPickupMarker`, a `SpawnablePickupMarker` nem à propriedade `ControlPermission` do reprodutor de vídeo.

O [Catálogo de bindings](./bindings) explica o funcionamento dos wrappers, e as [páginas de componentes do CCK](/cck/) descrevem a função de cada componente.

## `CVR.CCK` [#cvrcck]

```lua
CCK = require("CVR.CCK")
```

As tabelas a seguir agrupam por função os 83 tipos do CCK que o módulo registra.

### Avatares e objetos que podem ser pegos [#avatar--pickup]

| Tipo exposto | Resumo |
| --- | --- |
| `CVRAvatar` | Componente raiz do avatar, com `voicePitch`, `voiceGain`, configurações de visemas, `CVRAvatarVisemeMode` e `CVRAvatarVoiceParent`. |
| `CVRAvatarAdvancedTaggingEntry` | Entrada de Advanced Tagging do avatar que reúne o tipo e a máscara da tag. |
| `CVRPickupObject` | Permite pegar o objeto e expõe `gripType`, `maximumGrabDistance`, `autoHold`, `disallowTheft`, `IsPickedUp`, `GrabbedBy`, `HeldBy`, `IsHeldByOther` e `IsGrabbedByMe`. |
| `CVRAttachment` | Componente de encaixe em um osso ou rastreador, com `AttachmentType`, `BoneType` e `TrackerType`. |
| `Pickupable`, `SnappingReference`, `CVRSnappingPoint` | Recursos para pegar e encaixar props. |

### Advanced Avatar Settings [#advanced-avatar-settings]

| Tipo exposto | Resumo |
| --- | --- |
| `CVRAdvancedAvatarSettingsPointer` | Instância do ponteiro do menu AAS. |
| `CVRAdvancedAvatarSettingsTrigger` | Zona de gatilho do AAS que serve de alvo para o ponteiro. |

### Props e estado em rede [#spawnable--networked-state]

| Tipo exposto | Resumo |
| --- | --- |
| `CVRSpawnable` | Componente raiz do prop, com `props`, `subSyncs`, metadados sobre a colocação do prop na cena, `SpawnableType` e `PropPrivacy`. |
| `CVRSpawnableValue` | Representa um valor sincronizado do prop. |
| `CVRSpawnableMenuValue` | Valor do prop associado ao menu, criado por meio de `CCK.NewCVRSpawnableMenuValue()`. |
| `CVRSpawnableSubSync` | Sincronização secundária de um transform filho do prop, criada por meio de `CCK.NewCVRSpawnableSubSync()`. |
| `CVRSpawnableTrigger` | Define uma zona de gatilho no prop. |
| `CVRObjectSync`, `CVRObjectSyncTask` | Componente genérico que sincroniza objetos pela rede e a tarefa que orienta essa sincronização (`TaskType`). |
| `CVRParameterStream`, `CVRParameterStreamEntry` | Parâmetros transmitidos pelo fluxo de rede, com `ReferenceType`. |
| `CVRVariableBuffer` | Buffer que permite compartilhar variáveis entre scripts. |

### Drivers [#drivers]

| Tipo exposto | Resumo |
| --- | --- |
| `AnimatorDriver`, `AnimatorDriverTask`, `CVRAnimatorDriver` | Usam fontes do CCK para controlar os parâmetros do Animator (`AnimatorType`). |
| `BodyControl`, `BodyControlTask` | Definem zonas de ativação ou desativação da cinemática inversa do corpo (`BodyMask`). |
| `CVRAudioDriver`, `CVRAudioMaterialParser` | Usam dados de áudio para controlar materiais (`AudioDataType`). |
| `CVRMaterialDriver`, `CVRMaterialDriverTask`, `CVRMaterialUpdater`, `CVRGlobalMaterialPropertyUpdater`, `CVRGlobalShaderUpdater` | Permitem controlar materiais e shaders em tempo de execução (`Type`). |
| `CVRCustomRenderTextureUpdater` | Atualiza o conteúdo de uma Custom Render Texture (CRT). |

:::note[Prévia na public-nightly]
Desde a build 27128313 (2026-12-03), o wrapper de `CVRCustomRenderTextureUpdater` expõe a propriedade `updatePeriod : float`, que indica quantos segundos se passam entre atualizações (`0` atualiza a cada quadro). A leitura está disponível para scripts de avatar, prop e mundo em componentes de qualquer proprietário e é vedada a scripts de evento. A escrita só é permitida em componentes do próprio conteúdo em que o script é executado (escopo `SELF`). Consulte [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater).
:::

### Interação [#interaction]

| Tipo exposto | Resumo |
| --- | --- |
| `CVRInteractable` | Identifica um objeto interativo. O método `CustomTrigger()` dispara as ações do gatilho personalizado, enquanto `CustomTriggerAtIndex(int)` dispara apenas a ação indicada pelo índice. |
| `CVRInteractableAction` | Representa uma ação que admite vinculação (`ActionRegister`, `ExecutionType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`). |
| `CVRInteractableActionData`, `CVRInteractableActionOperation` | Dados de uma operação da ação, de acordo com o tipo da operação (`ActionType`). |
| `CVRToggleStatePointer`, `CVRToggleStateTrigger` | Definem zonas associadas ao estado de alternância. |
| `CVRAction` | Componente que serve de marcador de ação. |
| `CVRPointer` | Componente que funciona como ponteiro no menu ou em interações. |
| `Interactable` | Tipo base de objetos interativos no namespace `ABI_RC.Core.InteractionSystem.Base`. |

### Mundo e instância [#world--instance]

| Tipo exposto | Resumo |
| --- | --- |
| `CVRBuilderSpawnable` | Registra no mundo os objetos que podem ser colocados na cena. |
| `CVRDataStore` | Componente que armazena dados do mundo. |
| `CVRDistanceConstrain`, `CVRDistanceLod`, `CVRDistanceLodGroup` | Aplicam restrições e níveis de detalhe (LOD) conforme a distância. |
| `CVRMovementParent` | Define o transform que serve de pai ao jogador para o cálculo do movimento. |
| `CVRNavController` | Orienta o deslocamento da IA pela malha de navegação. |
| `CVRObjectCatalogCategory`, `CVRObjectCatalogEntry`, `CVRObjectLibrary` | Tipos que organizam os catálogos e as bibliotecas de objetos do mundo. |
| `CVRMirror` | Componente que funciona como espelho. |
| `CVRPortalMarker` | Marca o destino de um portal. |
| `CVRSkyboxManipulator` | Controla a skybox em tempo de execução. |
| `CVRCameraHelper` | Componente auxiliar para o frustum de visão da câmera. |
| `CVRBlitter` | Componente que copia uma RenderTexture. |
| `CVRSharedPhysicsController` | Controla a cena de física compartilhada. |
| `FluidVolume` | Define um volume em que os jogadores podem nadar. |
| `GravityZone` | Sobrescreve a gravidade na área delimitada pela zona. |
| `GameInstanceController` | Controlador específico da instância. |
| `ScoreBoardController`, `ScoreBoardDisplayElementsTeam` | Tipos da interface do placar. |
| `ControlPoint` | Define um ponto de captura como objetivo. |

### Resposta háptica e rastreamento facial [#haptics--face-tracking]

| Tipo exposto | Resumo |
| --- | --- |
| `CVRHapticZone`, `CVRHapticAreaChest` | Definem zonas de resposta háptica. |
| `CVRFaceTracking` | Dá acesso aos parâmetros de rastreamento facial. |
| `CVRParticleSound` | Reproduz som em colisões de partículas. |

:::note[Prévia na public-nightly]
O wrapper de `CVRFaceTracking` passou a incluir os membros abaixo na build 27075534 (2026-12-02). Assim como nas propriedades que o wrapper já oferecia, a leitura está disponível para scripts de avatar, prop e mundo em componentes de qualquer proprietário e é vedada a scripts de evento. A escrita nas duas propriedades `PauseBuiltIn` é permitida apenas em componentes do próprio conteúdo em que o script é executado (escopo `SELF`), e a função auxiliar estática está disponível em `CCK.CVRFaceTracking`. A página [CVR Face Tracking](/cck/components/cvr-face-tracking) descreve o que esses membros controlam.

| Membro | Descrição |
| --- | --- |
| `PauseBuiltInBlinking : bool` | Propriedade de leitura e escrita que indica se o componente pode pausar as piscadas do jogo ao mapear uma expressão de olhos fechados. |
| `PauseBuiltInGaze : bool` | Propriedade de leitura e escrita que indica se o componente pode pausar o movimento dos olhos realizado pelo jogo ao mapear uma expressão que define a direção do olhar. |
| `AnySyncExpressions(components, out eyes, out mouth) : bool` | Método estático que retorna verdadeiro se, na última atualização local, ao menos um componente ativo da lista com rastreamento facial habilitado executou a etapa dos olhos (com `FaceMesh` definido e no modo Unified Expressions) ou a etapa da boca (em qualquer um dos modos), em cada caso com os dados de rastreamento correspondentes disponíveis. Os valores de `eyes` e `mouth` indicam quais etapas foram executadas. A verificação exclui as cópias remotas. |

A build 27128313 (2026-12-03) remove os demais membros introduzidos na build 27075534. A remoção afeta `IsLocal`, `OverridesBlinking`, `OverridesGaze`, `SyncUpdatedEyeExpressions`, `SyncUpdatedMouthExpressions` e os métodos estáticos `AnyBlinkingOverride` e `AnyGazeOverride`. Em scripts que usam esses membros na build noturna anterior, remova as referências a eles.
:::

### Combate e dano [#combat--damage]

| Tipo exposto | Resumo |
| --- | --- |
| `CombatSystem` | Define as regras de combate (`RespawnBehavior`). |
| `Damage`, `DamageHit` | Tipos que representam eventos de dano. |
| `Health`, `ObjectHealth` | Componentes que controlam os pontos de vida. |
| `GunController` | Componente que controla a arma. |
| `ForceApplicator` | Aplica uma força para empurrar ou lançar para trás. |
| `PhysicsInfluencer` | Aplica efeitos de física a objetos individuais. |

### Vídeo [#video]

| Tipo exposto | Resumo |
| --- | --- |
| `CVRVideoPlayer` | Reprodutor de vídeo, com `Play`, `Pause`, `Next`, `Previous`, `SetVideo`, `SetTime`, `IsPlaying`, `CurrentPlaylist` e `CurrentPlaylistVideo` (`PlayerState`). |
| `CVRVideoPlayerPlaylist`, `CVRVideoPlayerPlaylistEntity` | Tipos usados na reprodução de playlists. |

### Shaders [#shaders]

| Tipo exposto | Resumo |
| --- | --- |
| `PlayerMaterialParser` | Interpreta os valores globais de shader de cada jogador. |

### Integração com scripts [#scripting-bridge]

| Tipo exposto | Resumo |
| --- | --- |
| `CVRBaseLuaBehaviour` | Classe da qual derivam todos os componentes Lua do CVR. Consulte [Componente Lua](./lua-behaviour). |
| `CVRLuaClientBehaviour` | Componente Lua de props e avatares que executa o script no cliente. |
| `CVRBaseLuaBehaviour.BoundObject` | Estrutura com o nome e a referência de uma entrada de `BoundObjects`. |
| `CVRAssetInfo` | Reúne `AssetType`, GUID e informações de envio na raiz do recurso. |

### Enums do módulo CCK com acesso direto [#cck-module-enums-accessed-without-a-wrapper-instance]

Como `CVR_CCKLuaModule` registra esses enums com `UserData.CreateStatic`, o script pode acessar um valor diretamente, como em `CCK.PropPrivacy.Private`, sem instanciar o wrapper. O módulo registra `ActionRegister`, `ActionType`, `AnimatorType`, `AssetType`, `AttachmentType`, `AudioDataType`, `BodyMask`, `BoneType`, `CVRAvatarVisemeMode`, `CVRAvatarVoiceParent`, `ExecutionType`, `GripType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`, `PlayerState`, `PropPrivacy`, `ReferenceType`, `RespawnBehavior`, `SpawnableType`, `Tags`, `TaskType`, `TrackerType` e `Type` (`CVRMaterialDriverTask.Type`).

### Construtores do módulo CCK [#cck-module-constructors]

Na maioria dos casos, o script obtém na cena as instâncias dos tipos do CCK. Os construtores abaixo permitem criar algumas delas diretamente em Lua.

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

| Tipo exposto | Resumo |
| --- | --- |
| `RCC` | Interface principal de acesso ao RCC. |
| `RCC_CarControllerV3` | Controlador do veículo, com acesso ao acelerador, ao freio, à direção, à marcha, às configurações de áudio e aos danos nas rodas. |
| `RCC_CarControllerV3.ConfigureVehicleSubsteps` | Estrutura para configurar os subpassos da física do veículo. |
| `RCC_CarControllerV3.Gear` | Estrutura que define a relação de transmissão de uma marcha. |
| `RCC_Camera`, `RCC_CinematicCamera` | Rigs das câmeras de veículos. |
| `RCC_Caliper`, `RCC_Exhaust`, `RCC_Light`, `RCC_Mirror` | Elementos visuais dos veículos. |
| `RCC_Core`, `RCC_Settings`, `RCC_Version`, `RCC_AssetPaths` | Tipos que expõem o estado e as configurações globais do RCC. |
| `RCC_FuelStation`, `RCC_RepairStation`, `RCC_Teleporter`, `RCC_Waypoint`, `RCC_SceneManager` | Recursos de apoio a veículos que podem ser inseridos no mundo. |
| `RCC_Inputs` | Estrutura com os comandos do veículo (acelerador, freio, direção, freio de mão e embreagem). |

Os enums `AudioType`, `IndicatorsOn`, `WheelDamage` e `WheelType` do módulo estão todos aninhados em `RCC_CarControllerV3`.
