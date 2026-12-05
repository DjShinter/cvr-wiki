---
title: "Bindings do CCK e do RCC"
description: "Componentes do CCK e tipos do Realistic Car Controller que Lua pode acessar no ChilloutVR pelos módulos CVR.CCK e RCC."
tags: [lua, api, bindings, cck]
source: "ABI.Scripting.CVRSTL.Common.Modules.CVR_CCKLuaModule (Assembly-CSharp.dll)"
sourceHash: "3e9728a02135"
---

Dois módulos dão acesso a componentes do CCK e a veículos em Lua. `require("CVR.CCK")` expõe 83 tipos de componentes do CCK, com seus enums e alguns construtores. `require("RCC")` expõe 20 tipos do Realistic Car Controller. Se você estiver adaptando um script antigo, a build atual do jogo já não oferece acesso a `CVRAvatarPickupMarker`, `SpawnablePickupMarker` nem à propriedade `ControlPermission` do reprodutor de vídeo.

Consulte o [Catálogo de bindings](./bindings) para entender como funcionam os wrappers e as [páginas de componentes do CCK](/cck/) para saber o que cada componente faz.

## `CVR.CCK`

```lua
CCK = require("CVR.CCK")
```

O módulo registra 83 tipos do CCK. As tabelas abaixo agrupam esses tipos por função.

### Avatar e objetos que você pode pegar

| Tipo exposto | Resumo |
| --- | --- |
| `CVRAvatar` | Componente raiz do avatar. Inclui `voicePitch`, `voiceGain`, configurações de visemas, `CVRAvatarVisemeMode` e `CVRAvatarVoiceParent`. |
| `CVRAvatarAdvancedTaggingEntry` | Uma entrada de marcação avançada de um avatar, com tipo e máscara de tag. |
| `CVRPickupObject` | Componente para pegar objetos. Inclui `gripType`, `maximumGrabDistance`, `autoHold`, `disallowTheft`, `IsPickedUp`, `GrabbedBy`, `HeldBy`, `IsHeldByOther` e `IsGrabbedByMe`. |
| `CVRAttachment` | Encaixa um objeto em um osso ou rastreador. Inclui `AttachmentType`, `BoneType` e `TrackerType`. |
| `Pickupable`, `SnappingReference`, `CVRSnappingPoint` | Permitem pegar e encaixar props. |

### Advanced Avatar Settings

| Tipo exposto | Resumo |
| --- | --- |
| `CVRAdvancedAvatarSettingsPointer` | Instância do ponteiro do menu. |
| `CVRAdvancedAvatarSettingsTrigger` | Zona de gatilho de AAS que serve de alvo para o ponteiro. |

### Props e estado sincronizado

| Tipo exposto | Resumo |
| --- | --- |
| `CVRSpawnable` | Componente raiz do prop. Inclui `props`, `subSyncs`, metadados de criação, `SpawnableType` e `PropPrivacy`. |
| `CVRSpawnableValue` | Um valor sincronizado de um prop. |
| `CVRSpawnableMenuValue` | Valor de um prop vinculado ao menu. Você pode criá-lo com `CCK.NewCVRSpawnableMenuValue()`. |
| `CVRSpawnableSubSync` | Sincronização secundária do transform de um prop. Você pode criá-la com `CCK.NewCVRSpawnableSubSync()`. |
| `CVRSpawnableTrigger` | Zona de gatilho de um prop. |
| `CVRObjectSync`, `CVRObjectSyncTask` | Sincronização genérica de objetos pela rede e a tarefa que a controla (`TaskType`). |
| `CVRParameterStream`, `CVRParameterStreamEntry` | Parâmetros do fluxo de rede, com `ReferenceType`. |
| `CVRVariableBuffer` | Buffer de variáveis compartilhado entre scripts. |

### Drivers

| Tipo exposto | Resumo |
| --- | --- |
| `AnimatorDriver`, `AnimatorDriverTask`, `CVRAnimatorDriver` | Controlam parâmetros do Animator a partir de fontes do CCK (`AnimatorType`). |
| `BodyControl`, `BodyControlTask` | Zonas que ativam ou desativam a cinemática inversa do corpo (`BodyMask`). |
| `CVRAudioDriver`, `CVRAudioMaterialParser` | Controlam materiais com dados de áudio (`AudioDataType`). |
| `CVRMaterialDriver`, `CVRMaterialDriverTask`, `CVRMaterialUpdater`, `CVRGlobalMaterialPropertyUpdater`, `CVRGlobalShaderUpdater` | Controlam materiais e shaders em tempo de execução (`Type`). |
| `CVRCustomRenderTextureUpdater` | Atualiza uma Custom Render Texture (CRT). |

:::note[Coming in public-nightly]
Desde a build 27128313 (2026-12-03), o wrapper de `CVRCustomRenderTextureUpdater` tem a propriedade `updatePeriod : float`, que define o intervalo em segundos entre as atualizações (`0` atualiza a cada quadro). Scripts de avatar, prop e mundo podem ler essa propriedade em componentes de qualquer proprietário. Scripts de evento não têm acesso à leitura. Você só pode definir o valor em um componente dentro do seu próprio conteúdo (escopo `SELF`). Veja [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater).
:::

### Interação

| Tipo exposto | Resumo |
| --- | --- |
| `CVRInteractable` | Marca um objeto como interativo. `CustomTrigger()` dispara as ações do gatilho personalizado. `CustomTriggerAtIndex(int)` dispara uma ação pelo índice. |
| `CVRInteractableAction` | Uma ação que pode ser vinculada (`ActionRegister`, `ExecutionType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`). |
| `CVRInteractableActionData`, `CVRInteractableActionOperation` | Pacote de dados de uma operação tipada dentro de uma ação (`ActionType`). |
| `CVRToggleStatePointer`, `CVRToggleStateTrigger` | Zonas de estado de alternância. |
| `CVRAction` | Componente que marca uma ação. |
| `CVRPointer` | Componente de ponteiro para o menu ou para interações. |
| `Interactable` | Tipo base dos objetos interativos de `ABI_RC.Core.InteractionSystem.Base`. |

### Mundo e instância

| Tipo exposto | Resumo |
| --- | --- |
| `CVRBuilderSpawnable` | Registra no mundo objetos que podem ser colocados na cena. |
| `CVRDataStore` | Componente de armazenamento de dados do mundo. |
| `CVRDistanceConstrain`, `CVRDistanceLod`, `CVRDistanceLodGroup` | Restrições e níveis de detalhe (LOD) baseados na distância. |
| `CVRMovementParent` | Usa um transform como pai do jogador para fins de movimento. |
| `CVRNavController` | Controla a malha de navegação para IA. |
| `CVRObjectCatalogCategory`, `CVRObjectCatalogEntry`, `CVRObjectLibrary` | Catálogos e bibliotecas de objetos do mundo. |
| `CVRMirror` | Componente de espelho. |
| `CVRPortalMarker` | Marcador de destino de portal. |
| `CVRSkyboxManipulator` | Controle da skybox em tempo de execução. |
| `CVRCameraHelper` | Funções auxiliares para o volume de visão da câmera. |
| `CVRBlitter` | Copia uma RenderTexture. |
| `CVRSharedPhysicsController` | Controlador da cena de física compartilhada. |
| `FluidVolume` | Volume onde o jogador pode nadar. |
| `GravityZone` | Substitui a gravidade dentro de uma zona. |
| `GameInstanceController` | Controlador próprio de cada instância. |
| `ScoreBoardController`, `ScoreBoardDisplayElementsTeam` | Interface do placar. |
| `ControlPoint` | Objetivo de ponto de captura. |

### Resposta háptica e rastreamento facial

| Tipo exposto | Resumo |
| --- | --- |
| `CVRHapticZone`, `CVRHapticAreaChest` | Zonas hápticas. |
| `CVRFaceTracking` | Acesso a parâmetros de rastreamento facial. |
| `CVRParticleSound` | Reproduz um som quando uma partícula colide. |

:::note[Coming in public-nightly]
Desde a build 27075534 (2026-12-02), o wrapper de `CVRFaceTracking` inclui os membros abaixo. Assim como nas propriedades que o wrapper já oferecia, scripts de avatar, prop e mundo podem ler esses membros em componentes de qualquer proprietário. Scripts de evento não têm acesso à leitura. Você só pode definir as duas propriedades `PauseBuiltIn` em um componente dentro do seu próprio conteúdo (escopo `SELF`). A função auxiliar estática fica em `CCK.CVRFaceTracking`. Veja [CVR Face Tracking](/cck/components/cvr-face-tracking) para saber o que esses membros controlam.

| Membro | Descrição |
| --- | --- |
| `PauseBuiltInBlinking : bool` | Leitura e escrita. Indica se o componente pode pausar o movimento de piscar nativo ao mapear uma expressão de olhos fechados. |
| `PauseBuiltInGaze : bool` | Leitura e escrita. Indica se o componente pode pausar o movimento ocular nativo ao mapear uma expressão de direção do olhar. |
| `AnySyncExpressions(components, out eyes, out mouth) : bool` | Método estático. Retorna verdadeiro se, na última atualização local, pelo menos um componente ativo da lista com rastreamento facial habilitado executou a passagem dos olhos (com `FaceMesh` definido e no modo Unified Expressions) enquanto havia dados de rastreamento ocular, ou a passagem da boca (em qualquer um dos modos) enquanto havia dados de rastreamento da boca. `eyes` e `mouth` indicam quais passagens ocorreram. Cópias remotas ficam fora da verificação. |

A build 27128313 (2026-12-03) remove os outros membros que a build 27075534 acrescentou. São eles `IsLocal`, `OverridesBlinking`, `OverridesGaze`, `SyncUpdatedEyeExpressions`, `SyncUpdatedMouthExpressions` e os métodos estáticos `AnyBlinkingOverride` e `AnyGazeOverride`. Se o seu script usa esses membros na build noturna anterior, remova as referências a eles.
:::

### Combate e dano

| Tipo exposto | Resumo |
| --- | --- |
| `CombatSystem` | Regras de combate (`RespawnBehavior`). |
| `Damage`, `DamageHit` | Eventos de dano. |
| `Health`, `ObjectHealth` | Componentes de vida. |
| `GunController` | Controlador de arma. |
| `ForceApplicator` | Fonte de força para empurrar ou produzir recuo. |
| `PhysicsInfluencer` | Influência física por objeto. |

### Vídeo

| Tipo exposto | Resumo |
| --- | --- |
| `CVRVideoPlayer` | Reprodutor de vídeo. Inclui `Play`, `Pause`, `Next`, `Previous`, `SetVideo`, `SetTime`, `IsPlaying`, `CurrentPlaylist` e `CurrentPlaylistVideo` (`PlayerState`). |
| `CVRVideoPlayerPlaylist`, `CVRVideoPlayerPlaylistEntity` | Reprodução de playlists. |

### Shaders

| Tipo exposto | Resumo |
| --- | --- |
| `PlayerMaterialParser` | Interpreta valores globais de shader por jogador. |

### Integração com scripts

| Tipo exposto | Resumo |
| --- | --- |
| `CVRBaseLuaBehaviour` | Classe base dos componentes de comportamento Lua do CVR. Veja [Componentes de comportamento Lua](./lua-behaviour). |
| `CVRLuaClientBehaviour` | Comportamento Lua que roda no cliente em props e avatares. |
| `CVRBaseLuaBehaviour.BoundObject` | Estrutura que representa uma linha de `BoundObjects`, com nome e referência. |
| `CVRAssetInfo` | `AssetType`, GUID e dados de envio na raiz do recurso. |

### Enums do módulo CCK (acesso sem instância do wrapper)

`CVR_CCKLuaModule` registra esses enums com `UserData.CreateStatic`. Assim, você pode escrever `CCK.PropPrivacy.Private` diretamente. Os enums registrados são `ActionRegister`, `ActionType`, `AnimatorType`, `AssetType`, `AttachmentType`, `AudioDataType`, `BodyMask`, `BoneType`, `CVRAvatarVisemeMode`, `CVRAvatarVoiceParent`, `ExecutionType`, `GripType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`, `PlayerState`, `PropPrivacy`, `ReferenceType`, `RespawnBehavior`, `SpawnableType`, `Tags`, `TaskType`, `TrackerType` e `Type` (`CVRMaterialDriverTask.Type`).

### Construtores do módulo CCK

Você obtém na cena a maioria das instâncias dos tipos do CCK. Também pode criar algumas delas em Lua.

```lua
CCK.NewCVRDistanceLodGroup()
CCK.NewCVRObjectCatalogCategory()
CCK.NewCVRObjectCatalogEntry()
CCK.NewCVRSpawnableMenuValue()
CCK.NewCVRSpawnableSubSync()
CCK.NewCVRSpawnableValue()
```

## `RCC` (Realistic Car Controller)

```lua
RCC = require("RCC")
```

| Tipo exposto | Resumo |
| --- | --- |
| `RCC` | Interface principal do módulo. |
| `RCC_CarControllerV3` | Controlador do veículo. Abrange acelerador, freio, direção, marcha, configurações de áudio e dano nas rodas. |
| `RCC_CarControllerV3.ConfigureVehicleSubsteps` | Estrutura de configuração dos subpassos da física. |
| `RCC_CarControllerV3.Gear` | Estrutura com a relação de transmissão de cada marcha. |
| `RCC_Camera`, `RCC_CinematicCamera` | Rigs de câmera para veículos. |
| `RCC_Caliper`, `RCC_Exhaust`, `RCC_Light`, `RCC_Mirror` | Peças visuais de veículos. |
| `RCC_Core`, `RCC_Settings`, `RCC_Version`, `RCC_AssetPaths` | Estado e configurações globais do RCC. |
| `RCC_FuelStation`, `RCC_RepairStation`, `RCC_Teleporter`, `RCC_Waypoint`, `RCC_SceneManager` | Recursos que você coloca no mundo para dar suporte a veículos. |
| `RCC_Inputs` | Estrutura de entradas do veículo (acelerador, freio, direção, freio de mão e embreagem). |

Os enums do módulo são `AudioType`, `IndicatorsOn`, `WheelDamage` e `WheelType`. Todos ficam dentro de `RCC_CarControllerV3`.
