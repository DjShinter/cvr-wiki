---
title: Histórico de alterações do CCK WASM
description: Histórico completo do CCK WASM do CVR, da primeira prévia de teste à versão 4.0.3-Preview.2-WASM, conferido com os pacotes distribuídos.
tags: [wasm, changelog, history]
sourceHash: "a7d52193b82d"
---

Esta página registra todas as builds do CCK WASM do CVR lançadas na branch de testes fechados, desde as séries `Preview.N-WASM.M` e `Release-WASM.M` até as builds `4.0.2 Preview.N` e `4.0.3` (a mais recente é a `4.0.3-Preview.2-WASM`). A versão 4.0.2 Preview.3 reformulou o código de registro dos bindings e tornou incompatível o conteúdo de builds anteriores. Consulte a entrada correspondente antes de atualizar.

Cada entrada apresenta as alterações divulgadas pelos desenvolvedores e o ID da build no Steam, quando disponível. Os nomes das branches e os IDs das builds foram mantidos, com as chaves de acesso omitidas. As marcações **[verificado]** e **[não anunciado]** indicam observações resultantes da comparação entre o conteúdo dos pacotes e as mensagens dos desenvolvedores no chat.

## Versões [#versions]

| Página | Versões incluídas |
| --- | --- |
| [Builds da versão 4.0.3](./4-0-3.md) | 4.0.3-Preview.2-WASM (a mais recente) |
| [Builds da versão 4.0.2](./4-0-2.md) | Preview.1 a Preview.3-Wasm.44 |
| [Builds da versão 4.0.1](./4-0-1.md) | Release-WASM.35 a Release-WASM.38 |
| [Builds Release da versão 4.0.0](./4-0-0-release.md) | Release-WASM.28 a Release-WASM.34 |
| [Builds de prévia da versão 4.0.0](./4-0-0-preview.md) | Preview.11.WASM.1 a Preview.27-WASM.27 |

## Principais mudanças [#at-a-glance]

| Versão | ID da build | Destaque |
| --- | --- | --- |
| Preview.11.WASM.1 | nenhum | Primeiro lançamento, com download automático do módulo WASM e chamadas a métodos WASM por meio de `[ExternallyVisible]`. |
| Preview.11-WASM.2 | nenhum | Suporte a testes locais, correção dos testes em Play Mode e opção no menu para criar WasmBehaviour. |
| Preview.11-WASM.3 | nenhum | As chamadas de métodos entre Interactable e WASM passam a funcionar nos dois sentidos. |
| Preview.11-WASM.4 | 20022802 | Incorporação das mudanças da branch develop e correção da inicialização de `WasmScriptingBridge`. |
| Preview.11-WASM.5 | 20023329 | Suporte aos eventos `OnBecameVisible/Invisible` e inclusão de `GetPosition/GetRotation` em LocalPlayer. |
| Preview.11-WASM.6 | nenhum | Correção da corrupção dos dados de lightmap durante a geração de builds de mundos. Inclusão do descritor de projeto e possibilidade de suporte ao Linux. |
| Preview.12-WASM.8 | nenhum | Inclusão do componente `CCKWasmProjectDescriptor` e de uma opção de log detalhado da build WASM. |
| Preview.12-WASM.9 | nenhum | Nova geração dos vínculos de registro dos bindings. |
| Preview.12-WASM.10 | (NAK 20249206) | Propriedades `Get/Set` em LocalPlayer e correções no gerador de código-fonte. |
| Preview.12-WASM.12 | nenhum | Eventos de portal e bindings de `CustomRenderTexture`, `Texture2DArray` e `Texture3D`. Inicialização de WasmBehaviour sem reflexão. |
| Preview.12-WASM.13 | 20599241 | Correção da serialização de `List<Object>` e `List<WasmBehaviour>`. |
| Preview.12-WASM.14 | 20599241 | **Introdução do sistema de permissões.** As exceções dos bindings chegam à VM. Suporte à serialização de estruturas. |
| Preview.12-WASM.15 | nenhum | Os atributos do editor ficam fora do módulo WASM, exceto quando o símbolo de compilação `UNITY_EDITOR_ATTRIBUTES` está definido. |
| Preview.13-WASM.16 | 20913710 | `WasmBehaviour` passa a funcionar com `Instantiate`, `AddComponent` e `GetComponent`. API CVR Input e criação da pasta do FileStorage. |
| Preview.13-WASM.17 | 20940079 | Correção das entradas em VR e de um ponteiro de arquivo nulo no FileStorage. |
| Preview.13-WASM.18 | 21097861 | Bindings de `GraphicsBuffer`, `GeometryUtility` e `CVRCamera`. Símbolos de compilação para scripts conforme o contexto do conteúdo. |
| Preview.13-WASM.18.1 | nenhum | Correção do conflito de assemblies do Newtonsoft.Json. |
| Preview.16-WASM.18.1 | nenhum | Correção do envio de conteúdo nas versões do Unity 2022. |
| Preview.16-WASM.19 | nenhum | Inclusão de `Unity.Mathematics`, suporte a tipos serializáveis com várias declarações partial e comportamentos sem reflexão. |
| Preview.16-WASM.20 | nenhum | Correções nas cadeias de herança de WasmBehaviour e no uso de `Object.Instantiate` sem reflexão. |
| Preview.16-WASM.20.1 | nenhum | Correção dos eventos do jogo. |
| Preview.16-WASM.20.2 | nenhum | Correção de todos os eventos de WasmBehaviour. |
| Preview.16-WASM.21 | nenhum | Reformulação da serialização, inclusão de um framework de testes e serialização de UnityEvents em WasmBehaviours. |
| Preview.22-WASM.22 | 22346714 | **API `WorldPermissions`.** Username e UserId passam a exigir permissão de identidade do usuário. Reformulação do gerenciamento de identificadores internos e substituição do controle por combustível pela interrupção por épocas. |
| Preview.27-WASM.23 | 22724834 | APIs para excluir camadas das colisões de props. |
| Preview.27-WASM.24 | 22727107 | API `WasmUtils` para consultar o contexto e registro de exceções dos bindings no log do Unity. |
| Preview.27-WASM.25 | 22791065 | Inclusão de `IgnoreCollision`, `SetHeadHiddenCamera` e `Respawn` em LocalPlayer e da API WorldSettings. Remoção das implementações vazias de permissões do FileStorage que não tinham uso. |
| Preview.27-WASM.26 | 22792582 | Novos métodos `SetPositionAndRotation` e `SignalDiscontinuity` em LocalPlayer e métodos de consulta ao tempo do servidor em Networking. |
| Preview.27-WASM.27 | 22810120 | **Alteração incompatível.** As propriedades das APIs do CVR passam a ser métodos `Get*()`. Os bindings de `CVR.Avatar` ficam disponíveis, e Username deixa de exigir permissão de identidade do usuário. |
| Release-WASM.28 | nenhum | **Primeiro CCK WASM com a designação Release.** Todas as exceções passam a ser encapsuladas em `ScriptException` com o arquivo-fonte, o número e uma prévia da linha que causou a exceção, além da pilha de chamadas por quadro. O módulo de execução passa de 0.0.65 para 0.0.66. |
| Release-WASM.29 | nenhum | Correção do tratamento de exceções, que falhava em projetos com muito código. Módulo de execução atualizado de 0.0.66 para 0.0.67. |
| Release-WASM.30 | nenhum | Correção de falhas nos tipos matemáticos do Unity. Módulo de execução atualizado de 0.0.67 para 0.0.68. |
| Release-WASM.31 | 23402374 | **Primeira alteração na API exposta desde a .28.** Bindings de `JointSpring`, `WheelCollider`, `WheelFrictionCurve`, `WheelHit` e do atributo `RequireComponent`. Reformulação do redirecionamento de eventos do Unity para propriedades no Behaviour de destino. O módulo de execução passa de 0.0.68 para 0.0.71. |
| Release-WASM.32 | nenhum | **Atualização da versão base do CCK de 4.0.0 para 4.0.1.** Reformulação do serializador, com tratamento correto dos falsos nulos do Unity e encapsulamento das referências em `.Value`. Novo gerador de nomes de arquivo para prévias (`PreviewNumber`) e correção do rótulo de `CVRLineRendererHelper` em `[AddComponentMenu]`. O módulo de execução passa de 0.0.71 para 0.0.72. |
| Release-WASM.33 | nenhum | **Correção emergencial.** Ao encontrar um valor nulo, o serializador substitui `return` por `continue`. Antes, um elemento nulo interrompia a serialização da lista, corrompendo os dados salvos sem aviso. O processador de build serializa cada `WasmBehaviour` antecipadamente uma única vez em um dicionário, em vez de repetir a operação para cada alvo. Mudança restrita ao editor do CCK, com o módulo de execução mantido em 0.0.72. |
| Release-WASM.34 | nenhum | As referências a `AnimationCurve` e `Gradient` passam a ser preservadas na serialização de `WasmBehaviour`. O módulo de execução passa de 0.0.72 para 0.0.73. |
| Release-WASM.35 | nenhum | O nome do arquivo passa a incluir `4.0.1`. O processador de build mantém o componente original até remapear as referências. Correção do índice de campo de UnityEvent. |
| Release-WASM.36 | nenhum | **Alteração incompatível no código-fonte.** Os membros de `LocalPlayer` relacionados ao movimento passam para a nova API `LocalPlayer.CharacterController` (cerca de 140 membros). Módulo de execução 0.0.75. |
| Release-WASM.38 | nenhum | **Alteração incompatível no código-fonte.** `BufferReaderWriter` dá lugar a `BufferReader` e `BufferWriter`, com um novo formato binário. O limite de rede quadruplica. Inclusão de callbacks de renderização de câmera e remoção de `GetComponent(string)`. Módulo de execução 0.0.81. |
| 4.0.2 Preview.1 | 24425111 | CCK 4.0.2, nome de arquivo com `CCK_WASM_`. Bindings de menu suspenso e campo de texto do TMP e de `Selectable`, `Slider` e `Toggle` do UGUI. Remoção das antigas funções de `LocalPlayer` no host. Inclusão de `CVRContentPlacard` e reforço das proteções do FileStorage. |
| 4.0.2 Preview.2 | 25082814 | Mudança exclusiva do CCK. A geração de builds de mundos dispensa a serialização em Force Text, com clonagem dos dados de iluminação em cenas binárias. |
| 4.0.2 Preview.3 | 25084587 | **Alteração incompatível: reformulação do código de registro dos bindings.** Separação do registro das APIs de mundos e props, com novos nomes para todas as funções do host, strings em UTF-8, identificadores internos com versão, limite de processamento, proteções e um binding do Wasmtime compilado pela equipe do CVR. É preciso gerar novas builds do conteúdo enviado anteriormente. |
| 4.0.2 Preview.3-Wasm.44 | 25090977 | **Alteração incompatível para props.** `GameObject.AddComponent` passa a funcionar apenas em mundos. `RenderParams` volta a ficar disponível, também apenas em mundos. Correção de `TriggerScriptEvent` com um objeto como argumento. Módulo de execução 0.0.86. |
| 4.0.3-Preview.2-WASM | sem registro | CCK 4.0.3, sem alterações nos bindings. Inclusão e validação de entradas de expressão para rastreamento facial, verificação de Animator Update Mode, novos tipos de Parameter Stream, tratamento mais rigoroso de erros de compilação WASM e reescrita do FileStorage apenas na cópia do CCK. O módulo de execução continua em 0.0.86. |

Todas as builds `Preview.27-WASM.2x` foram lançadas na branch `feature_wasm` do Steam. As versões anteriores foram lançadas antes de os testes se concentrarem nessa branch. A `Release-WASM.28` foi a primeira build a retirar o prefixo `Preview.N` do nome do arquivo (`CCK_4.0.0_Release-WASM.28.unitypackage`), abandonando a designação de prévia enquanto as APIs ainda estavam em desenvolvimento. A partir da Release-WASM.35, o nome do arquivo inclui `4.0.1`. A série 4.0.2 voltou a usar a designação de prévia em `CCK_WASM_4.0.2_Preview.N.unitypackage` e depois em `CCK_4.0.2_Preview.3-Wasm.44.unitypackage`. A partir da Release-WASM.34, os desenvolvedores deixaram de divulgar os históricos de alterações, por isso as entradas correspondentes foram elaboradas exclusivamente com base no conteúdo dos pacotes. O acervo não contém nenhum pacote `Release-WASM.37`.

## Builds do cliente sem novo pacote do CCK [#client-builds-without-a-cck]

As builds do cliente na branch `feature_wasm` a seguir foram anunciadas sem um novo pacote do CCK. A coluna CCK indica o pacote previsto para uso com cada build.

| Publicação | ID da build | CCK | Alteração |
| --- | --- | --- | --- |
| 2025-10-08 | 20308432 | Preview.12-WASM.12 | Log de configuração da WasmVM mais claro e carregamento experimental de módulos a partir do cache no Wine e no Proton. A falha ao instanciar um WasmBehaviour passa a desativar somente o comportamento em questão, sem desativar toda a VM. |
| 2025-10-30 | 20596438 | Preview.12-WASM.13 | Serialização de arrays, listas, enums e WasmBehaviours em conformidade com o Unity. A partir desta build, é necessário declarar os WasmBehaviours como `partial` e recompilá-los. |
| 2025-11-11 | 20735372 | Preview.12-WASM.13 | Correção de `GetAllPlayers`, que incluía o jogador local indevidamente. |
| 2025-11-16 | 20813500 | Preview.12-WASM.14 | A filtragem de componentes e UnityEvents passa a ocorrer a cada chamada a `Object.Instantiate`. |
| 2025-11-16 | 20814765 | Preview.12-WASM.15 | Correção de uma grave perda de desempenho ao encapsular milhares de componentes no sistema de contextos de script. |
| 2025-11-18 | 20839005 | Preview.12-WASM.15 | O sistema passa a verificar o escopo dos objetos passados como parâmetros de métodos. |
| 2025-11-19 | 20862983 | Preview.12-WASM.15 | Os objetos do Unity criados em tempo de execução, por construtor ou por `Object.Instantiate`, são destruídos junto com o conteúdo. Uma segunda build no mesmo dia incluiu `.materials` e `.mesh` nesse processo. |
| 2026-04-10 | 22729983 | Preview.27-WASM.24 | Possibilidade de substituir as permissões dos bindings por membro. Correção dos bindings de `GetComponent` no contexto de proprietário Any. Os bindings de somente leitura de `Transform` e `Camera` ficam disponíveis no escopo Any. |
| 2026-05-15 | 23246067 | Release-WASM.30 | Sincronização com a build noturna mais recente. |
| 2026-05-25 | 23391138 | Release-WASM.30 | Sincronização com a build noturna mais recente e mapeamento mais rápido dos objetos para os índices na VM. |
| 2026-06-19 | 23814647 | Release-WASM.34 | Sincronização com a build estável mais recente. |
| 2026-06-30 | 23975742 | Release-WASM.34 | Sincronização com a build estável mais recente. |
| 2026-08-07 | 24597916 | 4.0.2 Preview.1 | Sincronização com a branch pública de scripts. |
| 2026-08-29 | 24982377 | 4.0.2 Preview.1 | Build gerada com GS2, o que impede seus jogadores de entrar em instâncias com jogadores de qualquer outra branch. |
| 2026-11-02 | 26382578 | 4.0.2 Preview.3-Wasm.44 | Nova build com as mudanças mais recentes de develop (GS2). Exibe a tela de abertura do Unity. |
| 2026-11-24 | não publicado | 4.0.2 Preview.3-Wasm.44 | Sincronização com `public-scripting` para GS2. O conteúdo de builds anteriores à reformulação do registro dos bindings na versão 4.0.2 precisa de novas builds. |
| 2026-11-27 | não publicado | 4.0.2 Preview.3-Wasm.44 | Sincronização com a build noturna mais recente, com bindings WASM temporários do Unity 2022 para as APIs removidas na atualização do cliente para o Unity 6. |

## Builds do cliente na public-scripting [#public-scripting-client-builds]

As builds do cliente na branch `public-scripting` listadas aqui foram lançadas sem um novo pacote do CCK nem um comunicado dos desenvolvedores. Cada entrada descreve as diferenças de comportamento encontradas na build do jogo.

### 2027-01-01 [#2027-01-01]

A build 27823568 mantém a mesma API WASM e o CCK 4.0.3-Preview.2-WASM. Veja as [correções de áudio da versão 2026.6.1](/releases/2026-6-0#hotfix-202661).

### 2026-12-31 [#2026-12-31]

Build 27800895, para uso com o CCK 4.0.3-Preview.2-WASM. Sem mudanças nos bindings. O filtro de conteúdo Scripts passa a retirar scripts WASM de avatares e props nos clientes que os filtram, e os métodos de leitura dos pontos do avatar passam a acompanhar o Lookalike do jogador remoto. Consulte as [builds da versão 4.0.3](./4-0-3.md#game-build-27800895).

### 2026-12-20 [#2026-12-20]

Build 27542724, para uso com o CCK 4.0.3-Preview.2-WASM. O binding de `AudioSource.SetSpatializerFloat` foi removido, e a escrita de `priority` e `spatialize` passa a ser permitida apenas em mundos. Consulte as [builds da versão 4.0.3](./4-0-3.md#game-build-27542724).

## Notas [#notes]

As seções **Comunicado da equipe** citam os anúncios dos desenvolvedores no canal de testes fechados do CVR, preservados por ocasião de cada lançamento. Como não há um arquivo oficial de histórico de alterações do CCK WASM mantido pela equipe, essas mensagens são o único registro cronológico.

As marcações **[verificado]**, **[não anunciado]** e **[correção]** identificam observações obtidas pela análise dos pacotes distribuídos e da build atual do jogo, independentemente dos comunicados. Em caso de divergência, o conteúdo distribuído serve de referência, e a entrada indica a diferença. As chaves de acesso às branches do Steam foram omitidas de propósito. Os nomes das branches (`WASM`, `NAK`, `feature_wasm`) e os IDs das builds foram preservados.

## Tópicos relacionados [#related]

A página [Convenções da API](../api-conventions.md) descreve o estado atual da API após as reformulações, e [Arquitetura](../architecture.md) apresenta o ambiente de execução em uso hoje. O [Validador de scripts](../validator.mdx) permite conferir scripts de forma interativa com a versão atual da API exposta.
