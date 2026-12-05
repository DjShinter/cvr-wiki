---
title: Histórico de alterações do CCK WASM
description: Histórico completo do CCK WASM do CVR, da primeira prévia de teste à 4.0.3-Preview.2-WASM, conferido com os pacotes distribuídos.
tags: [wasm, changelog, history]
sourceHash: "52a770a7f377"
---

Aqui você encontra todas as builds do CCK WASM do CVR lançadas na branch de testes fechados, das versões `Preview.N-WASM.M` e `Release-WASM.M` às builds `4.0.2 Preview.N` e `4.0.3`. A mais recente é a `4.0.3-Preview.2-WASM`. A 4.0.2 Preview.3 reescreveu o código que registra os bindings e tornou incompatível o conteúdo gerado com versões anteriores. Leia a entrada dessa build antes de atualizar.

Cada entrada traz o comunicado publicado pela equipe e, quando disponível, o ID da build na Steam. As chaves das branches Steam foram omitidas. Os nomes das branches e os IDs das builds foram mantidos. As marcações **[verificado]** e **[não anunciado]** indicam observações feitas ao comparar o conteúdo dos pacotes com os comunicados da equipe no chat.

## Versões

| Página | Versões incluídas |
| --- | --- |
| [Builds da versão 4.0.3](./4-0-3.md) | 4.0.3-Preview.2-WASM (a mais recente) |
| [Builds da versão 4.0.2](./4-0-2.md) | Preview.1 a Preview.3-Wasm.44 |
| [Builds da versão 4.0.1](./4-0-1.md) | Release-WASM.35 a Release-WASM.38 |
| [Builds finais da versão 4.0.0](./4-0-0-release.md) | Release-WASM.28 a Release-WASM.34 |
| [Builds de prévia da versão 4.0.0](./4-0-0-preview.md) | Preview.11.WASM.1 a Preview.27-WASM.27 |

## Principais mudanças

| Versão | ID da build | Destaque |
| --- | --- | --- |
| Preview.11.WASM.1 | nenhum | Primeira build. Download automático do módulo Wasm e chamadas de métodos no WASM com `[ExternallyVisible]`. |
| Preview.11-WASM.2 | nenhum | Testes locais, correção dos testes em Play Mode e item de menu para criar WasmBehaviour. |
| Preview.11-WASM.3 | nenhum | As chamadas de métodos entre Interactable e WASM passam a funcionar. |
| Preview.11-WASM.4 | 20022802 | Incorpora mudanças da branch develop e corrige a inicialização de `WasmScriptingBridge`. |
| Preview.11-WASM.5 | 20023329 | Integração dos eventos `OnBecameVisible/Invisible` e adição de `GetPosition/GetRotation` a LocalPlayer. |
| Preview.11-WASM.6 | nenhum | Corrige a corrupção dos dados de lightmap ao gerar builds de mundos. Adiciona o descritor de projeto e abre a possibilidade de suporte ao Linux. |
| Preview.12-WASM.8 | nenhum | Inclui o componente `CCKWasmProjectDescriptor` e a opção Verbose Wasm Build. |
| Preview.12-WASM.9 | nenhum | Novos arquivos gerados para o registro dos bindings. |
| Preview.12-WASM.10 | (NAK 20249206) | Propriedades `Get/Set` de LocalPlayer e correções no gerador de código-fonte. |
| Preview.12-WASM.12 | nenhum | Eventos de portal e bindings para `CustomRenderTexture`, `Texture2DArray` e `Texture3D`. Inicialização de WasmBehaviour sem reflexão. |
| Preview.12-WASM.13 | 20599241 | Corrige a serialização de `List<Object>` e `List<WasmBehaviour>`. |
| Preview.12-WASM.14 | 20599241 | **Introdução do sistema de permissões.** A VM passa a receber as exceções dos bindings. Inclui serialização de estruturas. |
| Preview.12-WASM.15 | nenhum | Os atributos do editor só entram no módulo WASM quando o símbolo do pré-processador `UNITY_EDITOR_ATTRIBUTES` está definido. |
| Preview.13-WASM.16 | 20913710 | `WasmBehaviour` com `Instantiate`, `AddComponent` e `GetComponent`. API CVR Input. Criação da pasta do FileStorage. |
| Preview.13-WASM.17 | 20940079 | Corrige as entradas de VR e o caso de nullptr para um arquivo no FileStorage. |
| Preview.13-WASM.18 | 21097861 | Bindings de `GraphicsBuffer`, `GeometryUtility` e `CVRCamera`. Símbolos de compilação de scripts conforme o contexto do conteúdo. |
| Preview.13-WASM.18.1 | nenhum | Corrige o conflito de assemblies do Newtonsoft.Json. |
| Preview.16-WASM.18.1 | nenhum | Corrige o envio de conteúdo nas versões do Unity 2022. |
| Preview.16-WASM.19 | nenhum | Inclui `Unity.Mathematics` e tipos serializáveis divididos em várias declarações partial. Comportamento sem reflexão. |
| Preview.16-WASM.20 | nenhum | Corrige as cadeias de herança até WasmBehaviour e o uso de `Object.Instantiate` sem reflexão. |
| Preview.16-WASM.20.1 | nenhum | Corrige os eventos do jogo. |
| Preview.16-WASM.20.2 | nenhum | Corrige todos os eventos de WasmBehaviour. |
| Preview.16-WASM.21 | nenhum | Reformula a serialização e adiciona uma estrutura de testes. Serialização de UnityEvent em componentes WasmBehaviour. |
| Preview.22-WASM.22 | 22346714 | **API `WorldPermissions`.** Username e UserId passam a exigir permissão de identidade do usuário. Reformula o gerenciador de identificadores internos e substitui o combustível pela interrupção por épocas. |
| Preview.27-WASM.23 | 22724834 | APIs para excluir camadas de colisão de props. |
| Preview.27-WASM.24 | 22727107 | API `WasmUtils` para consultar o contexto. Registro de exceções de bindings no log do Unity. |
| Preview.27-WASM.25 | 22791065 | `IgnoreCollision`, `SetHeadHiddenCamera` e `Respawn` em LocalPlayer. API WorldSettings. Remove as implementações vazias de permissões do FileStorage que já não eram usadas. |
| Preview.27-WASM.26 | 22792582 | `SetPositionAndRotation` e `SignalDiscontinuity` em LocalPlayer. Métodos de tempo do servidor no Networking. |
| Preview.27-WASM.27 | 22810120 | **Alteração incompatível.** Propriedades das APIs do CVR passam a ser métodos `Get*()`. Os bindings de `CVR.Avatar` ficam disponíveis. Username deixa de exigir permissão de identidade do usuário. |
| Release-WASM.28 | nenhum | **Primeiro CCK WASM com a marca Release.** Todas as exceções são encapsuladas em `ScriptException`, com o arquivo-fonte e o número da linha, um trecho da linha que causou o erro e a pilha de chamadas por quadro. O módulo de execução passa de 0.0.65 para 0.0.66. |
| Release-WASM.29 | nenhum | Corrige o tratamento de exceções em projetos com muito código. O módulo de execução passa de 0.0.66 para 0.0.67. |
| Release-WASM.30 | nenhum | Corrige os tipos matemáticos do Unity. O módulo de execução passa de 0.0.67 para 0.0.68. |
| Release-WASM.31 | 23402374 | **Primeira mudança na API exposta desde a .28.** Inclui bindings de `JointSpring`, `WheelCollider`, `WheelFrictionCurve`, `WheelHit` e do atributo `RequireComponent`. Reformula o redirecionamento de eventos do Unity para propriedades no Behaviour de destino. O módulo de execução passa de 0.0.68 para 0.0.71. |
| Release-WASM.32 | nenhum | **A versão base do CCK passa de 4.0.0 para 4.0.1.** O serializador passa a tratar corretamente o falso nulo do Unity, e as referências passam a usar um wrapper `.Value`. Novo gerador de nomes de arquivo para prévias (`PreviewNumber`). Corrige, em `CVRLineRendererHelper`, o rótulo de `[AddComponentMenu]`. O módulo de execução passa de 0.0.71 para 0.0.72. |
| Release-WASM.33 | nenhum | **Correção emergencial.** Ao encontrar um elemento nulo, o serializador troca `return` por `continue`. Antes, as listas eram truncadas nesse ponto e corrompiam os dados de salvamento sem aviso. O processador de build pré-serializa cada `WasmBehaviour` uma vez em um dicionário e reutiliza o resultado para os alvos. A mudança é exclusiva do editor do CCK, e o módulo de execução continua em 0.0.72. |
| Release-WASM.34 | nenhum | Preserva referências a `AnimationCurve` e `Gradient` na serialização de `WasmBehaviour`. O módulo de execução passa de 0.0.72 para 0.0.73. |
| Release-WASM.35 | nenhum | O nome do arquivo passa a usar `4.0.1`. O processador de build mantém o componente original até remapear as referências. Corrige o índice de campo de UnityEvent. |
| Release-WASM.36 | nenhum | **Alteração incompatível no código-fonte.** Os membros de movimento de `LocalPlayer` passam para a nova API `LocalPlayer.CharacterController` (cerca de 140 membros). Módulo de execução 0.0.75. |
| Release-WASM.38 | nenhum | **Alteração incompatível no código-fonte.** `BufferReaderWriter` dá lugar a `BufferReader` e `BufferWriter`, com um novo formato binário. O limite de rede quadruplica. Novos callbacks de renderização de câmera. Remoção de `GetComponent(string)`. Módulo de execução 0.0.81. |
| 4.0.2 Preview.1 | 24425111 | CCK 4.0.2, com `CCK_WASM_` no nome do arquivo. Bindings de menu suspenso e campo de texto do TMP e de `Selectable`, `Slider` e `Toggle` do UGUI. Remove as funções antigas do host para `LocalPlayer`. Inclui `CVRContentPlacard` e novas proteções no FileStorage. |
| 4.0.2 Preview.2 | 25082814 | Mudanças só no CCK. As builds de mundos deixam de exigir a serialização em Force Text, e os dados de iluminação podem ser clonados em cenas binárias. |
| 4.0.2 Preview.3 | 25084587 | **Alteração incompatível no código de registro dos bindings.** Linkers separados para mundos e props, novos nomes para todas as funções do host, strings em UTF-8, identificadores internos com versão, limite de processamento, proteções e um binding do Wasmtime compilado pela equipe do CVR. Você precisa gerar novas builds do conteúdo já enviado. |
| 4.0.2 Preview.3-Wasm.44 | 25090977 | **Alteração incompatível para props.** `GameObject.AddComponent` passa a ser exclusivo de mundos. `RenderParams` volta, também exclusivo de mundos. Corrige `TriggerScriptEvent` com um objeto como argumento. Módulo de execução 0.0.86. |
| 4.0.3-Preview.2-WASM | sem registro | CCK 4.0.3, com os mesmos bindings. Entradas de expressão para rastreamento facial e sua validação, verificação de Animator Update Mode, novos tipos de Parameter Stream, tratamento mais rigoroso dos erros na build do WASM e reescrita do FileStorage só na cópia do CCK. O módulo de execução continua em 0.0.86. |

Todas as builds `Preview.27-WASM.2x` saíram na branch Steam `feature_wasm`. As anteriores vieram antes da unificação nessa branch. `Release-WASM.28` foi a primeira build a retirar o prefixo `Preview.N` do nome do arquivo (`CCK_4.0.0_Release-WASM.28.unitypackage`). O nome deixou de indicar uma prévia enquanto as APIs ainda estavam em desenvolvimento. A partir da Release-WASM.35, o nome do arquivo passou a incluir `4.0.1`. A série 4.0.2 voltou a usar nomes de prévia, primeiro como `CCK_WASM_4.0.2_Preview.N.unitypackage` e depois como `CCK_4.0.2_Preview.3-Wasm.44.unitypackage`. A partir da Release-WASM.34, a equipe deixou de publicar históricos de alterações, então as entradas correspondentes se baseiam inteiramente no conteúdo dos pacotes. O pacote `Release-WASM.37` está ausente do arquivo de versões.

## Builds do cliente sem um novo CCK

Estas builds do cliente na branch `feature_wasm` foram anunciadas sem um novo pacote do CCK. A coluna CCK indica o pacote correspondente a cada build.

| Publicação | ID da build | CCK | Mudança |
| --- | --- | --- | --- |
| 2025-10-08 | 20308432 | Preview.12-WASM.12 | Log de configuração da WasmVM mais claro. Carregamento experimental de módulos a partir do cache no Wine e Proton. Se um WasmBehaviour falhar na instanciação, só esse comportamento é desativado. |
| 2025-10-30 | 20596438 | Preview.12-WASM.13 | Serialização de arrays, listas, enums e WasmBehaviours como no Unity. Você precisa declarar os WasmBehaviours como `partial` e recompilá-los. |
| 2025-11-11 | 20735372 | Preview.12-WASM.13 | Corrige a inclusão indevida do jogador local em `GetAllPlayers`. |
| 2025-11-16 | 20813500 | Preview.12-WASM.14 | Cada chamada a `Object.Instantiate` passa pelo filtro de componentes e UnityEvents. |
| 2025-11-16 | 20814765 | Preview.12-WASM.15 | Corrige uma lentidão acentuada ao encapsular milhares de componentes no sistema de contextos de script. |
| 2025-11-18 | 20839005 | Preview.12-WASM.15 | O sistema passa a verificar o escopo dos objetos recebidos como parâmetros de métodos. |
| 2025-11-19 | 20862983 | Preview.12-WASM.15 | Objetos do Unity criados em tempo de execução, pelo construtor ou por `Object.Instantiate`, são destruídos junto com o conteúdo. Uma segunda build no mesmo dia incluiu `.materials` e `.mesh` nessa limpeza. |
| 2026-04-10 | 22729983 | Preview.27-WASM.24 | Permite substituir as permissões dos bindings por membro. Corrige os bindings de `GetComponent` no contexto de proprietário Any. Libera os bindings de somente leitura de `Transform` e `Camera` para o escopo Any. |
| 2026-05-15 | 23246067 | Release-WASM.30 | Sincronizada com a build noturna mais recente. |
| 2026-05-25 | 23391138 | Release-WASM.30 | Sincronizada com a build noturna mais recente, com consulta mais rápida do índice de um objeto na VM. |
| 2026-06-19 | 23814647 | Release-WASM.34 | Sincronizada com a build estável mais recente. |
| 2026-06-30 | 23975742 | Release-WASM.34 | Sincronizada com a build estável mais recente. |
| 2026-08-07 | 24597916 | 4.0.2 Preview.1 | Sincronizada com a branch pública de scripts. |
| 2026-08-29 | 24982377 | 4.0.2 Preview.1 | Gerada com GS2, por isso quem usa esta build não consegue entrar em instâncias com jogadores de outras branches. |
| 2026-11-02 | 26382578 | 4.0.2 Preview.3-Wasm.44 | Gerada novamente com as mudanças mais recentes da branch develop (GS2). Exibe a tela de abertura do Unity. |
| 2026-11-24 | não publicado | 4.0.2 Preview.3-Wasm.44 | Sincronizada com `public-scripting` para GS2. Você precisa gerar novas builds do conteúdo feito antes da mudança no registro dos bindings no CCK 4.0.2. |
| 2026-11-27 | não publicado | 4.0.2 Preview.3-Wasm.44 | Sincronizada com a build noturna mais recente. Inclui bindings WASM temporários do Unity 2022 para o que foi removido na atualização do cliente para o Unity 6. |

## Notas

As seções **Comunicado da equipe** reproduzem os anúncios que a equipe do CVR publicou no canal de testes fechados quando as builds saíram. Esses comunicados são o único registro cronológico, pois o projeto não mantém um arquivo oficial com o histórico de alterações do CCK WASM.

As marcações **[verificado]**, **[não anunciado]** e **[correção]** identificam observações feitas ao examinar os pacotes distribuídos e a build atual do jogo. Quando há divergência entre um comunicado e o conteúdo do pacote, a entrada indica a diferença e segue o que foi distribuído. As chaves das branches Steam foram omitidas de propósito. Os nomes das branches (`WASM`, `NAK`, `feature_wasm`) e os IDs das builds foram mantidos.

## Páginas relacionadas

[Convenções da API](../api-conventions.md) descreve como a API ficou depois dessas mudanças, [Arquitetura](../architecture.md) mostra como o ambiente de execução funciona hoje e o [Validador](../validator.mdx) permite conferir os scripts com o conjunto atual de bindings.
