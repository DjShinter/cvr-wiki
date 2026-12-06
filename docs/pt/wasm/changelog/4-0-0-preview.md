---
title: Builds de prévia da versão 4.0.0
description: Builds do CCK 4.0.0 com suporte a WASM, da Preview.11.WASM.1 à Preview.27-WASM.27.
tags: [wasm, changelog, history]
sourceHash: "b4e4ff841386"
---

O histórico reúne as builds de prévia dos testes fechados, da primeira distribuição com WASM à última build `Preview.27`. As entradas mais recentes aparecem no fim da página.

## 4.0.0-Preview.11.WASM.1 [#400-preview11wasm1]

Esta foi a primeira build entregue ao grupo de testes fechados de WASM.

**Comunicado da equipe**

A build acrescentou o componente `CVRDataStore`, sem bindings e de uso exclusivo para quem desenvolve mods. O `CVRParameterStream` passou a oferecer `TimeSinceAFK`, e o `CVRInteractable`, `DisplayGroupDetailPage`. O painel de build passou a exibir uma prévia panorâmica, e a captura de imagens dos portais foi refeita para usar os novos panoramas com profundidade. O CCK dispensa a validação do uso de VRAM em mundos.

A correção automática de conflitos entre IDs de rede do `CVRInteractable` voltou a funcionar. No envio de conteúdo, o servidor passou a informar o status de cada arquivo, e um novo endpoint passou a aceitar atualizações de variáveis e envios parciais. O modo de teste foi reorganizado para processar o conteúdo antes dos eventos do ciclo de vida. A build também corrigiu uma falha do adaptador LTCGI com a versão mais recente do LTCGI.

**WASM**

Os testes no Play Mode voltaram a funcionar, e o `CVRInteractable` passou a chamar métodos WASM. Para fazer a chamada, invoque `TriggerScriptEvent` no componente `WasmBehaviour` com o nome do método, que precisa ter o atributo `[ExternallyVisible]`. O CCK agora baixa e extrai o módulo WASM automaticamente em `%APPDATA%` (`%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/` nas versões posteriores).

**[verificado]** O pacote inclui o Wasmtime 22.0.0 (`Packages/Wasmtime.22.0.0/`) e bibliotecas nativas para Windows, Linux, macOS-x64 e macOS-arm64.

## 4.0.0-Preview.11-WASM.2 [#400-preview11-wasm2]

**Comunicado da equipe**

Os mundos voltaram a funcionar em testes locais e no Play Mode após a correção da falha que descarregava as cenas originais e impedia esses testes. Na parte de **WASM**, um `MenuItem` cria um `WasmBehaviour` a partir de um modelo básico.

## 4.0.0-Preview.11-WASM.3 [#400-preview11-wasm3]

**Comunicado da equipe**

Na parte de **WASM**, a atualização do módulo corrigiu as interações que usam o CVRInteractable.

## 4.0.0-Preview.11-WASM.4 [#400-preview11-wasm4]

Branch WASM, com ID de build **20022802**.

**Comunicado da equipe**

O editor passou a adiar a execução de `EnvConfig` para evitar um travamento ao trocar a plataforma de destino durante a inicialização. Na parte de **WASM**, a build trouxe uma possível correção para a inicialização do WASM em builds de mundos, tanto em testes locais quanto em envios normais.

**[verificado]** A build restaurou a inicialização de `WasmScriptingBridge`, à qual o código de eventos das builds posteriores faz referência.

## 4.0.0-Preview.11-WASM.5 [#400-preview11-wasm5]

Branch WASM, com ID de build **20023329**.

**Comunicado da equipe**

A build faz com que o jogo dispare os eventos `OnBecameVisible` e `OnBecameInvisible` e acrescenta os métodos `LocalPlayer.GetPosition()` e `GetRotation()`.

## 4.0.0-Preview.11-WASM.6 [#400-preview11-wasm6]

**Comunicado da equipe**

As builds de mundos deixaram de corromper os dados de lightmap da cena de destino. Na parte de **WASM**, a build acrescenta o componente descritor de projeto e pode oferecer suporte ao Linux, ainda sem confirmação em testes.

## 4.0.0-Preview.12-WASM.8 [#400-preview12-wasm8]

Segundo o arquivo de versões, a WASM.7 nunca teve distribuição pública e, por isso, fica de fora do histórico.

**Comunicado da equipe**

**WASM.** A build corrige o `CCKWasmProjectDescriptor`. Adicione o componente à raiz do conteúdo para ativar ou desativar a depuração, forçar a inclusão de scripts, definir símbolos do pré-processador no projeto ou indicar uma pasta de projeto externa. A build também traz novas correções de suporte ao Linux e acrescenta a opção “Verbose Wasm Build”.

## 4.0.0-Preview.12-WASM.9 [#400-preview12-wasm9]

**Comunicado da equipe**

**WASM.** A build traz arquivos de bindings gerados com o `WasmBinder` corrigido e uma nova versão do módulo.

## 4.0.0-Preview.12-WASM.10 [#400-preview12-wasm10]

Branch temporária NAK, com ID de build **20249206**.

**Comunicado da equipe**

A API passou a oferecer `LocalPlayer.Get/SetVelocity` e as propriedades `LocalPlayer.Get/Set` de posição, rotação e velocidade.

As correções no gerador de código-fonte do serializador permitem usar tipos derivados de `WasmBehaviour` declarados em namespaces e tratar corretamente as propriedades automáticas de instância. Também foi resolvida a falha na geração do AssetBundle causada pela presença de tipos não serializáveis na classe espelho gerada.

**[contexto]** Como houve uma regressão na configuração de build da branch WASM, esta versão foi distribuída temporariamente na branch `NAK`.

## 4.0.0-Preview.12-WASM.12 [#400-preview12-wasm12]

O histórico segue sem a WASM.11.

**Comunicado da equipe**

A build acrescenta os eventos `OnPortalCreated(Portal portal)` e `OnPortalDestroyed(Portal portal)`, além dos bindings de `CustomRenderTexture`, `Texture2DArray` e `Texture3D`.

Com as mudanças na inicialização, na desserialização e nas chamadas de métodos dos componentes WasmBehaviour, essas operações **deixaram de exigir reflexão** no módulo. O descritor de projeto passou a oferecer a opção `Enable Reflection` para os casos em que a reflexão for necessária.

## 4.0.0-Preview.12-WASM.13 [#400-preview12-wasm13]

Branch WASM, com ID de build **20599241**.

**Comunicado da equipe**

A build corrige a serialização de `List<Object>` e `List<WasmBehaviour>`.

## 4.0.0-Preview.12-WASM.14 [#400-preview12-wasm14]

Branch WASM, com o mesmo ID de build **20599241**.

**Comunicado da equipe**

**Introdução do sistema de permissões.** Algumas operações, como `Instantiate` em props e avatares, foram bloqueadas de propósito. A maioria das falhas, porém, foi involuntária, pois as permissões padrão ainda não atendiam a todos os bindings.

Quando um binding gera uma exceção, o host a encaminha ao módulo, onde ela é lançada sem encerrar a máquina virtual. A build passou a serializar estruturas, que haviam ficado de fora, e corrigiu o funcionamento do atributo `[SerializeField]`.

## 4.0.0-Preview.12-WASM.15 [#400-preview12-wasm15]

**Comunicado da equipe**

A build corrige uma falha na serialização de `sbyte`. Os atributos exclusivos do editor do Unity (`ColorUsage`, `HideInInspector`, `Property`, `Space`, `Tooltip`, `Header`) só entram no módulo WASM compilado quando o símbolo do pré-processador `UNITY_EDITOR_ATTRIBUTES` está definido.

## 4.0.0-Preview.13-WASM.16 [#400-preview13-wasm16]

Branch WASM, com ID de build **20913710**.

**Comunicado da equipe**

O suporte a `WasmBehaviour` passou a abranger os métodos `Instantiate`, `AddComponent` e `GetComponent`. A build também corrige o retorno de `GetComponent` para que o objeto retornado tenha o tipo real do componente encontrado.

**Nova API `CVRInput`.** Com um módulo de entrada próprio no WASM, scripts de mundos e do avatar local podem definir valores de entrada. A build também corrige a criação das pastas de trabalho pela API `FileStorage`.

## 4.0.0-Preview.13-WASM.17 [#400-preview13-wasm17]

Branch WASM, com ID de build **20940079**.

**Comunicado da equipe**

A build corrige o tratamento de entradas de VR pelo módulo de entrada do WASM e resolve a falha que fazia `FileStorage` retornar um arquivo com ponteiro nulo.

## 4.0.0-Preview.13-WASM.18 [#400-preview13-wasm18]

Branch WASM, com ID de build **21097861**.

**Comunicado da equipe**

Além de corrigir os bindings de `GraphicsBuffer`, necessários para shaders de computação, a build introduz bindings de `GeometryUtility` e `CVRCamera` e define símbolos do pré-processador para execução nos contextos de avatar, prop e mundo (`CVR_SCRIPTING_CONTEXT_{AVATAR,PROP,WORLD}`).

## 4.0.0-Preview.13-WASM.18.1 [#400-preview13-wasm181]

**Comunicado da equipe**

A build resolve o conflito entre o assembly `Newtonsoft.Json` distribuído com o CCK e outros assemblies `Newtonsoft.Json`.

## 4.0.0-Preview.16-WASM.18.1 [#400-preview16-wasm181]

**Comunicado da equipe**

O envio de conteúdo voltou a funcionar nas versões do Unity 2022.

## 4.0.0-Preview.16-WASM.19 [#400-preview16-wasm19]

**Comunicado da equipe**

O módulo WASM passou a incluir `Unity.Mathematics` e a funcionar com tipos serializáveis que têm várias definições parciais. A build também eliminou a exigência de ativar a reflexão em vários caminhos de execução.

## 4.0.0-Preview.16-WASM.20 [#400-preview16-wasm20]

**Comunicado da equipe**

A build corrige a execução de comportamentos que herdam indiretamente de `WasmBehaviour` e estende a `Object.Instantiate` as correções para execução sem reflexão.

## 4.0.0-Preview.16-WASM.20.1 [#400-preview16-wasm201]

**Comunicado da equipe**

A build restabelece o funcionamento dos eventos do jogo.

## 4.0.0-Preview.16-WASM.20.2 [#400-preview16-wasm202]

**Comunicado da equipe**

A build restabelece todos os eventos de `WasmBehaviour`.

## 4.0.0-Preview.16-WASM.21 [#400-preview16-wasm21]

**Comunicado da equipe**

A serialização foi refeita com uma infraestrutura de testes para detectar regressões. A build acrescenta a serialização de `UnityEvent` em componentes `WasmBehaviour`, com uso restrito **ao código do próprio autor do script**. O objetivo é permitir que criadores que não usam WASM configurem as conexões dos prefabs arrastando e soltando. A build também aplica as correções para execução sem reflexão aos métodos `GetComponent` que ainda precisavam delas.

## 4.0.0-Preview.22-WASM.22 [#400-preview22-wasm22]

Branch WASM, com ID de build **22346714**.

**Comunicado da equipe**

A build acrescenta os eventos de `ISerializableCallbackReceiver` (OnBeforeSerialize e OnAfterDeserialize).

**Nova API `WorldPermissions`.** A API permite consultar as permissões atuais e solicitar alterações uma vez por sessão. O WasmBehaviour passou a oferecer o evento `OnWorldPermissionsChanged`. **A permissão User Identity controla o acesso a `UserId` e `Username`.** O armazenamento de arquivos depende das permissões File Storage, Read Raw Files e File Storage Limit, e os arquivos do mundo passaram a ficar em `AppData\Local\ChilloutVR\WorldData\[guid]\LocalStorage`. Para abrir a nova interface World Permissions, selecione Permissions no menu World Details. Um mundo pode solicitar permissões uma vez por sessão com `WorldPermissions.RequestPermissions(...)`.

A rede passou a identificar os jogadores pelo ID de cliente do DarkRift, que substituiu o hash do GUID do jogador. O gerenciador de acesso do WASM passou a usar uma nova implementação para administrar os identificadores internos. **A máquina virtual passou a usar interrupção por épocas no lugar do combustível do Wasmtime** para aplicar limites com melhor desempenho. A reorganização da serialização simplifica a implementação e elimina constantes numéricas sem nome.

## 4.0.0-Preview.27-WASM.23 [#400-preview27-wasm23]

Branch `feature_wasm`, com ID de build **22724834**.

**Comunicado da equipe**

A API **Prop** disponibiliza três novos métodos para uso em mundos, `SetCollisionExcludeLayers(LayerMask mask)`, `GetCollisionExcludeLayers()` e `ResetCollisionExcludeLayers()`. A build também os implementou para avatares, mas os bindings desse contexto ainda não funcionavam corretamente.

## 4.0.0-Preview.27-WASM.24 [#400-preview27-wasm24]

Branch `feature_wasm`, com ID de build **22727107**.

**Comunicado da equipe**

**Nova API `WasmUtils`.**

| Assinatura |
| --- |
| `CVRScriptObjectContext GetObjectContext()` |
| `CVRScriptScopeContext GetScopeContext(UnityEngine.Object unityObject)` |
| `CVRScriptOwnerContext GetOwnerContext()` |

Quando um binding lança uma exceção, o log do Unity identifica a classe do binding, o que dispensa o uso de try/catch em todas as chamadas feitas pelo módulo.

## 4.0.0-Preview.27-WASM.25 [#400-preview27-wasm25]

Branch `feature_wasm`, com ID de build **22791065**.

**Comunicado da equipe**

Novos membros de **LocalPlayer** disponíveis apenas em mundos.

| Membro | Observações |
| --- | --- |
| `IgnoreCollision(Collider collider, bool ignore)` | Aplica `Physics.IgnoreCollision` a todos os colliders do jogador. |
| `SetHeadHiddenCamera(Camera camera, bool hideHead)` | O sistema oculta a cabeça do jogador local quando a câmera informada dispara `OnPreCull`. |
| `Respawn()` | Nenhuma. |

A nova API **WorldSettings**, exclusiva de mundos, oferece `SetPropVisibility(bool)` e `SetPlayerVisibility(bool)`, que produzem o mesmo efeito que `CVRWorld.SetPlayerPropVisibility` e `SetPlayerRemotePlayerVisibility`, respectivamente. As implementações vazias e sem uso de `CanUseFileStorage` e `RequestUseFileStorage` foram removidas de `FileStorage`.

**[verificado]** O adaptador `FileStorage` do CCK atual já não oferece as funções auxiliares `CanUseFileStorage` e `RequestUseFileStorage`. Chame `WorldPermissions.Request(new WorldPermissions { FileStorageApiAllowed = true, ... })` e condicione o uso da API ao valor de `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` em `OnWorldPermissionsChanged`.

## 4.0.0-Preview.27-WASM.26 [#400-preview27-wasm26]

Branch `feature_wasm`, com ID de build **22792582**.

**Comunicado da equipe**

| API | Membro | Observações |
| --- | --- | --- |
| **LocalPlayer** (exclusiva de mundos) | `SetPositionAndRotation(Vector3 position, Quaternion rotation, bool updateGround = false)` | É mais eficiente e previsível que chamar `SetPosition` e `SetRotation` em sequência. Defina `updateGround = true` para recalcular o contato com o chão ou o vínculo com a plataforma. |
| **LocalPlayer** (exclusiva de mundos) | `SignalDiscontinuity()` | Chame depois de mover o jogador. A dinâmica do avatar e a interpolação do jogador remoto ignoram o movimento intermediário, então a posição muda de imediato para quem vê o avatar localmente ou à distância. |
| **Networking** | `long GetServerStartTime()` | Timestamp Unix (ms) do início da execução do servidor. |
| **Networking** | `long GetServerUptime()` | Tempo de execução do servidor (ms). |

## 4.0.0-Preview.27-WASM.27 [#400-preview27-wasm27]

Branch `feature_wasm`, com ID de build **22810120**.

> *"Esta build traz várias alterações incompatíveis nas APIs existentes. Como já mencionamos, ainda estamos nas etapas iniciais de concepção e desenvolvimento, por isso mudanças desse tipo serão frequentes. Quando as APIs mudarem, normalmente será preciso ajustar e recompilar o código."*

**Alteração incompatível na substituição de propriedades por métodos `Get*()`.** Segundo a equipe, a mudança torna explícito o custo da conversão de dados entre o host e o módulo. A convenção vale apenas para as APIs do CVR, sem afetar as de UnityEngine ou de outras bibliotecas. A equipe também discute acrescentar o sufixo `Api` a todas as APIs do CVR (por exemplo, `PlayerApi`, `AvatarApi`, `PropApi`, `PortalApi` e `CloneApi`) para evitar conflitos de nomes com `UnityEngine.Avatar` e com o componente `CVRAvatar`.

**Alterações na API Prop**

| Antes | Depois |
| --- | --- |
| Propriedade `Spawner` | `GetSpawner()` |
| Propriedade `RootObject` | `GetRootObject()` |
| Propriedade `RootTransform` | `GetRootTransform()` |
| Propriedade `Name` | `GetName()` |
| Propriedade `ContentId` | `GetContentId()` |

**Alterações na API Player**

| Antes | Depois |
| --- | --- |
| `UserId` | `GetUserId()` |
| `Username` | `GetUsername()` |
| `NetworkId` | `GetNetworkId()` |
| `GameObject` | `GetGameObject()` |
| `VoicePoint` | `GetVoicePoint()` |
| `ViewPoint` | `GetViewPoint()` |

**Alterações na API Avatar**

| Antes | Depois |
| --- | --- |
| `Wearer` | `GetWearer()` |
| `RootObject` | `GetRootObject()` |
| `RootTransform` | `GetRootTransform()` |
| `Name` | `GetName()` |
| `ContentId` | `GetContentId()` |

A build também acrescenta à API **Avatar** os métodos `SetCollisionExcludeLayers(LayerMask)`, `GetCollisionExcludeLayers()` e `ResetCollisionExcludeLayers()`.

A API `CVR.Avatar` e os bindings correspondentes passaram a funcionar (por exemplo, `Avatar localAvatar = LocalPlayer.PlayerObject.GetWornAvatar();`). A build corrige as verificações do tempo de vida dos objetos, que falhavam desde que o gerenciador de acesso mudou a forma de administrar identificadores internos. **`Username` deixou de exigir a permissão de mundo User Identity.** `GetUsername()` dispensa `AccessUserIdentity`, mas `GetUserId()` ainda exige essa permissão. Os bindings de Avatar, Prop e Player passaram a encapsular exceções para encaminhá-las entre o host e o módulo, e o log de erros agora identifica a classe do binding que lançou a exceção.
