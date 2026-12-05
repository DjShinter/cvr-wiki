---
title: Builds de prévia da versão 4.0.0
description: Builds WASM do CCK da 4.0.0 Preview.11.WASM.1 à Preview.27-WASM.27.
tags: [wasm, changelog, history]
sourceHash: "b4e4ff841386"
---

Estas são as builds de prévia dos testes fechados, da primeira build com WASM à última build `Preview.27`. As entradas mais recentes ficam no fim da página.

## 4.0.0-Preview.11.WASM.1

Primeira build distribuída ao grupo de testes fechados de WASM.

**Comunicado da equipe**

O componente `CVRDataStore` foi adicionado para uso exclusivo de quem faz mods, sem bindings. O `CVRParameterStream` ganhou `TimeSinceAFK`, e o `CVRInteractable` ganhou `DisplayGroupDetailPage`. O painel de build ganhou uma prévia panorâmica, e a captura de portais foi refeita para os novos panoramas com profundidade. A validação do uso de VRAM é ignorada para mundos.

A correção automática de IDs de rede conflitantes do `CVRInteractable` voltou a funcionar. O processo de envio passou a registrar o estado de cada arquivo no servidor e ganhou um novo endpoint que aceita atualizações de variáveis e envios parciais. No modo de teste, o conteúdo passou a ser processado antes dos eventos do ciclo de vida. Uma falha do adaptador LTCGI com a versão mais recente do LTCGI foi corrigida.

**WASM**

Os testes no Play Mode voltaram a funcionar. O `CVRInteractable` pode chamar métodos WASM. Invoque `TriggerScriptEvent` no seu `WasmBehaviour` com o nome do método. O método precisa ter o atributo `[ExternallyVisible]`. O módulo WASM agora é baixado e extraído automaticamente em `%APPDATA%` (`%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/` nas versões posteriores).

**[verificado]** Inclui Wasmtime 22.0.0 (`Packages/Wasmtime.22.0.0/`), com bibliotecas nativas para Windows, Linux, macOS-x64 e macOS-arm64.

## 4.0.0-Preview.11-WASM.2

**Comunicado da equipe**

Os testes locais e no Play Mode de mundos voltaram a funcionar após uma correção no descarregamento das cenas originais. **WASM.** Um `MenuItem` cria um `WasmBehaviour` a partir de um modelo básico.

## 4.0.0-Preview.11-WASM.3

**Comunicado da equipe**

**WASM.** O módulo foi atualizado para que as interações via Interactable funcionem.

## 4.0.0-Preview.11-WASM.4

Branch WASM, ID da build **20022802**.

**Comunicado da equipe**

A execução de `EnvConfig` foi adiada para evitar um travamento ao trocar a plataforma de destino durante a inicialização do editor. **WASM.** A build inclui uma possível correção para a inicialização incorreta de WASM em builds de mundos, tanto em testes locais quanto em envios normais.

**[verificado]** A inicialização de `WasmScriptingBridge` foi restaurada. O código de eventos das builds seguintes faz referência a ela.

## 4.0.0-Preview.11-WASM.5

Branch WASM, ID da build **20023329**.

**Comunicado da equipe**

Os eventos `OnBecameVisible` e `OnBecameInvisible` passaram a funcionar. Foram adicionados `LocalPlayer.GetPosition()` e `GetRotation()`.

## 4.0.0-Preview.11-WASM.6

**Comunicado da equipe**

As builds de mundos deixaram de corromper os dados de lightmap da cena de destino. **WASM.** Foi adicionado o componente descritor de projeto. Há possível suporte a Linux, ainda sem testes.

## 4.0.0-Preview.12-WASM.8

A WASM.7 fica de fora. Segundo o arquivo de versões, ela nunca foi distribuída publicamente.

**Comunicado da equipe**

**WASM.** O `CCKWasmProjectDescriptor` foi corrigido. Adicione-o à raiz do conteúdo para ativar a depuração, forçar a inclusão de scripts, definir símbolos do pré-processador no projeto ou indicar uma pasta de projeto externa. A build traz mais correções de suporte a Linux e a opção "Verbose Wasm Build".

## 4.0.0-Preview.12-WASM.9

**Comunicado da equipe**

**WASM.** Os arquivos de bindings foram gerados de novo com o `WasmBinder` corrigido. A versão do módulo também foi atualizada.

## 4.0.0-Preview.12-WASM.10

Branch NAK (temporária), ID da build **20249206**.

**Comunicado da equipe**

Foram adicionadas as propriedades `LocalPlayer.Get/SetVelocity` e `LocalPlayer.Get/Set` (posição, rotação e velocidade).

O gerador de código-fonte do serializador foi corrigido. Tipos derivados de `WasmBehaviour` declarados em namespaces agora funcionam, e propriedades automáticas de instância passaram a ser tratadas corretamente. Também foi corrigida a falha de build do AssetBundle causada por "unserializable types" na classe espelho gerada.

**[contexto]** A build saiu temporariamente na branch `NAK` por causa de uma regressão na configuração de build da branch WASM.

## 4.0.0-Preview.12-WASM.12

A WASM.11 fica de fora.

**Comunicado da equipe**

Foram adicionados os eventos `OnPortalCreated(Portal portal)` e `OnPortalDestroyed(Portal portal)` e os bindings de `CustomRenderTexture`, `Texture2DArray` e `Texture3D`.

A inicialização, a desserialização e as chamadas de método de WasmBehaviour foram refeitas e **deixaram de exigir reflexão** no módulo. Se você precisar de reflexão, pode ativar a opção `Enable Reflection` no descritor de projeto.

## 4.0.0-Preview.12-WASM.13

Branch WASM, ID da build **20599241**.

**Comunicado da equipe**

Foi corrigida a serialização de `List<Object>` e `List<WasmBehaviour>`.

## 4.0.0-Preview.12-WASM.14

Branch WASM, ID da build **20599241** (reutilizado).

**Comunicado da equipe**

**Foi introduzido o sistema de permissões.** Algumas operações deixaram de funcionar de propósito, como `Instantiate` em props e avatares. A maioria das falhas ocorreu porque as permissões padrão ainda não eram adequadas para todos os bindings.

As exceções lançadas por bindings deixaram de encerrar a máquina virtual. Agora elas são encaminhadas ao módulo e lançadas lá. A serialização de estruturas, que havia ficado de fora, foi adicionada. Também foi corrigido o funcionamento do atributo `[SerializeField]`.

## 4.0.0-Preview.12-WASM.15

**Comunicado da equipe**

Foi corrigida uma falha na serialização de `sbyte`. Os atributos exclusivos do editor do Unity (`ColorUsage`, `HideInInspector`, `Property`, `Space`, `Tooltip`, `Header`) ficam fora do módulo WASM compilado por padrão. Para incluí-los, defina o símbolo do pré-processador `UNITY_EDITOR_ATTRIBUTES`.

## 4.0.0-Preview.13-WASM.16

Branch WASM, ID da build **20913710**.

**Comunicado da equipe**

O suporte a `WasmBehaviour` passou a abranger `Instantiate`, `AddComponent` e `GetComponent`. `GetComponent` foi corrigido para retornar um objeto com o tipo real do componente encontrado.

**A API `CVRInput` foi adicionada.** O WASM tem seu próprio módulo de entrada. Scripts de mundos e do seu próprio avatar podem definir entradas. O `FileStorage` passou a criar suas pastas de trabalho corretamente.

## 4.0.0-Preview.13-WASM.17

Branch WASM, ID da build **20940079**.

**Comunicado da equipe**

As entradas de VR passaram a funcionar com o módulo de entrada WASM. Também foi corrigido um caso em que `FileStorage` retornava um arquivo com ponteiro nulo.

## 4.0.0-Preview.13-WASM.18

Branch WASM, ID da build **21097861**.

**Comunicado da equipe**

Foram corrigidos os bindings de `GraphicsBuffer`, necessários para shaders de computação. A build adicionou bindings de `GeometryUtility` e `CVRCamera` e símbolos do pré-processador para os contextos de avatar, prop e mundo (`CVR_SCRIPTING_CONTEXT_{AVATAR,PROP,WORLD}`).

## 4.0.0-Preview.13-WASM.18.1

**Comunicado da equipe**

Foi corrigido o conflito entre o assembly `Newtonsoft.Json` incluído no CCK e outros assemblies `Newtonsoft.Json`.

## 4.0.0-Preview.16-WASM.18.1

**Comunicado da equipe**

Foi corrigido o envio de conteúdo em versões do Unity 2022.

## 4.0.0-Preview.16-WASM.19

**Comunicado da equipe**

`Unity.Mathematics` foi adicionado ao módulo WASM. Tipos serializáveis com várias definições parciais deixaram de quebrar o módulo. Vários caminhos de execução deixaram de exigir reflexão.

## 4.0.0-Preview.16-WASM.20

**Comunicado da equipe**

Os comportamentos que herdam indiretamente de `WasmBehaviour` passaram a funcionar. As correções para execução sem reflexão também passaram a valer para `Object.Instantiate`.

## 4.0.0-Preview.16-WASM.20.1

**Comunicado da equipe**

Os eventos do jogo voltaram a funcionar.

## 4.0.0-Preview.16-WASM.20.2

**Comunicado da equipe**

Todos os eventos de `WasmBehaviour` voltaram a funcionar.

## 4.0.0-Preview.16-WASM.21

**Comunicado da equipe**

A serialização foi refeita e ganhou uma infraestrutura de testes para detectar regressões. A serialização de `UnityEvent` em componentes `WasmBehaviour` pode ser usada **só dentro do seu próprio código**. Ela serve para criar prefabs que outras pessoas podem configurar arrastando e soltando, mesmo sem usar WASM. As correções para execução sem reflexão também foram aplicadas aos métodos `GetComponent` que ainda precisavam delas.

## 4.0.0-Preview.22-WASM.22

Branch WASM, ID da build **22346714**.

**Comunicado da equipe**

Foram adicionados os eventos de `ISerializableCallbackReceiver` (OnBeforeSerialize / OnAfterDeserialize).

**A API `WorldPermissions` foi adicionada.** Você pode consultar as permissões atuais e solicitar alterações uma vez por sessão. Foi adicionado o evento `OnWorldPermissionsChanged` de WasmBehaviour. **`UserId` e `Username` exigem a permissão User Identity.** O armazenamento de arquivos depende das permissões File Storage, Read Raw Files e File Storage Limit. O caminho para o armazenamento de arquivos do mundo mudou para `AppData\Local\ChilloutVR\WorldData\[guid]\LocalStorage`. Foi adicionada uma interface World Permissions (no menu World Details, abra Permissions). Mundos podem pedir permissões uma vez por sessão com `WorldPermissions.RequestPermissions(...)`.

A rede passou a identificar os jogadores pelo ID de cliente do DarkRift em vez do hash do GUID do jogador. O gerenciamento de identificadores internos do gerenciador de acesso WASM foi refeito. **O limite da máquina virtual passou do combustível do Wasmtime para a interrupção por épocas**, com melhor desempenho. A serialização foi reorganizada para simplificar a implementação e eliminar constantes numéricas sem nome.

## 4.0.0-Preview.27-WASM.23

Branch `feature_wasm`, ID da build **22724834**.

**Comunicado da equipe**

Três novos métodos da API **Prop** ficaram disponíveis para uso em mundos. São eles `SetCollisionExcludeLayers(LayerMask mask)`, `GetCollisionExcludeLayers()` e `ResetCollisionExcludeLayers()`. Eles também foram implementados para avatares, mas os bindings ainda não funcionavam corretamente.

## 4.0.0-Preview.27-WASM.24

Branch `feature_wasm`, ID da build **22727107**.

**Comunicado da equipe**

**A API `WasmUtils` foi adicionada.**

| Assinatura |
| --- |
| `CVRScriptObjectContext GetObjectContext()` |
| `CVRScriptScopeContext GetScopeContext(UnityEngine.Object unityObject)` |
| `CVRScriptOwnerContext GetOwnerContext()` |

Quando um binding lança uma exceção, o log do Unity informa a classe do binding. Assim, você não precisa envolver cada chamada do módulo em try/catch.

## 4.0.0-Preview.27-WASM.25

Branch `feature_wasm`, ID da build **22791065**.

**Comunicado da equipe**

Novos membros de **LocalPlayer** (exclusivos de mundos).

| Membro | Observações |
| --- | --- |
| `IgnoreCollision(Collider collider, bool ignore)` | Aplica `Physics.IgnoreCollision` a todos os colliders do jogador. |
| `SetHeadHiddenCamera(Camera camera, bool hideHead)` | O sistema oculta a cabeça do jogador local quando a câmera informada dispara `OnPreCull`. |
| `Respawn()` | Nenhuma. |

A nova API **WorldSettings**, exclusiva de mundos, adiciona `SetPropVisibility(bool)` e `SetPlayerVisibility(bool)`, com o mesmo efeito de `CVRWorld.SetPlayerPropVisibility` e `SetPlayerRemotePlayerVisibility`. As implementações vazias `CanUseFileStorage` e `RequestUseFileStorage` foram removidas de `FileStorage`.

**[verificado]** O adaptador `FileStorage` do CCK atual não tem as funções auxiliares `CanUseFileStorage` e `RequestUseFileStorage`. Chame `WorldPermissions.Request(new WorldPermissions { FileStorageApiAllowed = true, ... })` e verifique `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` em `OnWorldPermissionsChanged` antes de usar a API.

## 4.0.0-Preview.27-WASM.26

Branch `feature_wasm`, ID da build **22792582**.

**Comunicado da equipe**

| API | Membro | Observações |
| --- | --- | --- |
| **LocalPlayer** (exclusiva de mundos) | `SetPositionAndRotation(Vector3 position, Quaternion rotation, bool updateGround = false)` | É mais eficiente e previsível que chamar `SetPosition` e `SetRotation` em sequência. Defina `updateGround = true` para recalcular o contato com o chão ou o vínculo com a plataforma. |
| **LocalPlayer** (exclusiva de mundos) | `SignalDiscontinuity()` | Chame depois de mover o jogador. A dinâmica do avatar e a interpolação do jogador remoto ignoram o movimento intermediário, então a posição muda de imediato para quem vê o avatar localmente ou à distância. |
| **Networking** | `long GetServerStartTime()` | Timestamp Unix (ms) do início da execução do servidor. |
| **Networking** | `long GetServerUptime()` | Tempo de execução do servidor (ms). |

## 4.0.0-Preview.27-WASM.27

Branch `feature_wasm`, ID da build **22810120**.

> *"Esta build traz várias alterações incompatíveis nas APIs existentes. Como já comentamos, ainda estamos na fase inicial de projeto e desenvolvimento. Mudanças desse tipo serão frequentes e, quando as APIs mudarem, normalmente será preciso ajustar e recompilar o código."*

**Alteração incompatível. As propriedades viraram métodos `Get*()`.** Segundo a equipe, a mudança deixa explícito o custo da conversão de dados entre o host e o módulo. A convenção se aplica apenas às APIs do CVR. As APIs de UnityEngine e de outras bibliotecas seguem suas próprias convenções. A equipe também discute acrescentar o sufixo `Api` a todas as APIs do CVR (por exemplo, `PlayerApi`, `AvatarApi`, `PropApi`, `PortalApi` e `CloneApi`) para evitar conflitos de nome com `UnityEngine.Avatar` e com o componente `CVRAvatar`.

**Reorganização da API Prop**

| Antes | Depois |
| --- | --- |
| Propriedade `Spawner` | `GetSpawner()` |
| Propriedade `RootObject` | `GetRootObject()` |
| Propriedade `RootTransform` | `GetRootTransform()` |
| Propriedade `Name` | `GetName()` |
| Propriedade `ContentId` | `GetContentId()` |

**Reorganização da API Player**

| Antes | Depois |
| --- | --- |
| `UserId` | `GetUserId()` |
| `Username` | `GetUsername()` |
| `NetworkId` | `GetNetworkId()` |
| `GameObject` | `GetGameObject()` |
| `VoicePoint` | `GetVoicePoint()` |
| `ViewPoint` | `GetViewPoint()` |

**Reorganização da API Avatar**

| Antes | Depois |
| --- | --- |
| `Wearer` | `GetWearer()` |
| `RootObject` | `GetRootObject()` |
| `RootTransform` | `GetRootTransform()` |
| `Name` | `GetName()` |
| `ContentId` | `GetContentId()` |

A API **Avatar** também ganhou `SetCollisionExcludeLayers(LayerMask)`, `GetCollisionExcludeLayers()` e `ResetCollisionExcludeLayers()`.

A API `CVR.Avatar` e seus bindings estão disponíveis (por exemplo, `Avatar localAvatar = LocalPlayer.PlayerObject.GetWornAvatar();`). Foram corrigidas as verificações de tempo de vida que falhavam desde a reformulação dos identificadores internos no gerenciador de acesso. **`Username` deixou de depender da permissão de mundo User Identity.** `GetUsername()` dispensa `AccessUserIdentity`, mas `GetUserId()` ainda exige essa permissão. Os bindings de Avatar, Prop e Player passaram a usar o mecanismo de encaminhamento de exceções. O log de erro agora informa a classe do binding que lançou a exceção.
