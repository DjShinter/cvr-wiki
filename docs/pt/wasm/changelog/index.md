---
title: Histórico de alterações do CCK WASM
description: Histórico do CCK WASM do CVR, da primeira prévia de teste à versão 4.0.3-Preview.2-WASM, com todas as builds conferidas nos pacotes distribuídos.
tags: [wasm, changelog, history]
sourceHash: "52a770a7f377"
---

Este histórico reúne todas as builds do CCK WASM do CVR publicadas na branch de testes fechados. Abrange desde as séries `Preview.N-WASM.M` e `Release-WASM.M` até as séries `4.0.2 Preview.N` e `4.0.3`, cuja build mais recente é a `4.0.3-Preview.2-WASM`. Antes de atualizar, consulte a entrada da 4.0.2 Preview.3, pois a reescrita do código de registro dos bindings nessa versão tornou incompatível o conteúdo gerado com o CCK anterior.

Cada entrada registra o histórico de alterações publicado pela equipe e inclui o ID da build no Steam quando há registro. Para as branches do Steam, a página mantém os nomes e IDs das builds e omite as chaves de acesso. As marcações **[verificado]** e **[não anunciado]** identificam observações feitas ao conferir o conteúdo dos pacotes com os comunicados da equipe no chat.

## Versões [#versions]

| Página | Versões incluídas |
| --- | --- |
| [Builds da versão 4.0.3](./4-0-3.md) | 4.0.3-Preview.2-WASM (a mais recente) |
| [Builds da versão 4.0.2](./4-0-2.md) | Preview.1 a Preview.3-Wasm.44 |
| [Builds da versão 4.0.1](./4-0-1.md) | Release-WASM.35 a Release-WASM.38 |
| [Builds da versão 4.0.0 com a designação Release](./4-0-0-release.md) | Release-WASM.28 a Release-WASM.34 |
| [Builds de prévia da versão 4.0.0](./4-0-0-preview.md) | Preview.11.WASM.1 a Preview.27-WASM.27 |

## Principais mudanças [#at-a-glance]

| Versão | ID da build | Destaque |
| --- | --- | --- |
| Preview.11.WASM.1 | nenhum | Na primeira build, o módulo WASM é baixado automaticamente e aceita chamadas a métodos com `[ExternallyVisible]`. |
| Preview.11-WASM.2 | nenhum | Traz testes locais, corrige os testes em Play Mode e acrescenta um item de menu para criar WasmBehaviour. |
| Preview.11-WASM.3 | nenhum | Corrige as chamadas de métodos entre Interactable e WASM. |
| Preview.11-WASM.4 | 20022802 | Integra as alterações da branch develop e corrige a inicialização de `WasmScriptingBridge`. |
| Preview.11-WASM.5 | 20023329 | Integra os eventos `OnBecameVisible/Invisible` e acrescenta `GetPosition/GetRotation` a LocalPlayer. |
| Preview.11-WASM.6 | nenhum | Evita que as builds de mundos corrompam os dados de lightmap. Inclui um descritor de projeto e indica a possibilidade de suporte ao Linux. |
| Preview.12-WASM.8 | nenhum | Introduz o componente `CCKWasmProjectDescriptor` e a opção Verbose Wasm Build. |
| Preview.12-WASM.9 | nenhum | Regenera os arquivos de link usados no registro dos bindings. |
| Preview.12-WASM.10 | (NAK 20249206) | Acrescenta propriedades `Get/Set` a LocalPlayer e corrige o gerador de código-fonte. |
| Preview.12-WASM.12 | nenhum | Introduz eventos de portal e bindings de `CustomRenderTexture`, `Texture2DArray` e `Texture3D`. WasmBehaviour passa a ser inicializado sem reflexão. |
| Preview.12-WASM.13 | 20599241 | Corrige falhas na serialização de `List<Object>` e `List<WasmBehaviour>`. |
| Preview.12-WASM.14 | 20599241 | **Introdução do sistema de permissões.** As exceções dos bindings passam a ser encaminhadas à VM, e a build inclui suporte à serialização de estruturas. |
| Preview.12-WASM.15 | nenhum | O CCK omite os atributos do editor do módulo WASM, a menos que o símbolo de compilação `UNITY_EDITOR_ATTRIBUTES` esteja definido. |
| Preview.13-WASM.16 | 20913710 | `WasmBehaviour` passa a oferecer `Instantiate`, `AddComponent` e `GetComponent`. A build inclui a API CVR Input e passa a criar a pasta do FileStorage. |
| Preview.13-WASM.17 | 20940079 | Corrige problemas com entradas em VR e com um ponteiro de arquivo nulo no FileStorage. |
| Preview.13-WASM.18 | 21097861 | Acrescenta bindings de `GraphicsBuffer`, `GeometryUtility` e `CVRCamera`, além de símbolos de compilação de scripts que variam conforme o contexto do conteúdo. |
| Preview.13-WASM.18.1 | nenhum | Resolve um conflito de assemblies do Newtonsoft.Json. |
| Preview.16-WASM.18.1 | nenhum | Restaura o envio de conteúdo nas versões do Unity 2022. |
| Preview.16-WASM.19 | nenhum | Inclui `Unity.Mathematics`, permite serializar tipos divididos em várias declarações partial e elimina a necessidade de reflexão nos comportamentos. |
| Preview.16-WASM.20 | nenhum | Corrige a herança indireta de WasmBehaviour e o uso de `Object.Instantiate` sem reflexão. |
| Preview.16-WASM.20.1 | nenhum | Corrige falhas nos eventos do jogo. |
| Preview.16-WASM.20.2 | nenhum | Corrige falhas em todos os eventos de WasmBehaviour. |
| Preview.16-WASM.21 | nenhum | Reformula a serialização, acrescenta um framework de testes e passa a serializar UnityEvents em componentes WasmBehaviour. |
| Preview.22-WASM.22 | 22346714 | **API `WorldPermissions`.** O acesso a Username e UserId passa a exigir permissão de identidade do usuário. A build reformula o gerenciador de identificadores internos e troca o controle por combustível pela interrupção por épocas. |
| Preview.27-WASM.23 | 22724834 | Introduz APIs para definir as camadas que ficam de fora das colisões de props. |
| Preview.27-WASM.24 | 22727107 | Introduz a API `WasmUtils` para consultas de contexto e passa a registrar as exceções dos bindings no log do Unity. |
| Preview.27-WASM.25 | 22791065 | Acrescenta `IgnoreCollision`, `SetHeadHiddenCamera` e `Respawn` a LocalPlayer e inclui a API WorldSettings. Também remove as implementações vazias de permissões do FileStorage que já não eram usadas. |
| Preview.27-WASM.26 | 22792582 | Acrescenta `SetPositionAndRotation` e `SignalDiscontinuity` a LocalPlayer e métodos de consulta ao tempo do servidor a Networking. |
| Preview.27-WASM.27 | 22810120 | **Alteração incompatível.** As propriedades das APIs do CVR dão lugar a métodos `Get*()`. A build também libera os bindings de `CVR.Avatar` e deixa de exigir permissão de identidade do usuário para Username. |
| Release-WASM.28 | nenhum | **Primeiro CCK WASM identificado como Release.** A build encapsula todas as exceções em `ScriptException` e inclui o arquivo-fonte, o número e um trecho da linha que causou o erro e a pilha de chamadas por quadro. O módulo de execução passa da versão 0.0.65 para a 0.0.66. |
| Release-WASM.29 | nenhum | Restabelece o tratamento de exceções em projetos com muito código e atualiza o módulo de execução da versão 0.0.66 para a 0.0.67. |
| Release-WASM.30 | nenhum | Corrige falhas nos tipos matemáticos do Unity e atualiza o módulo de execução da versão 0.0.67 para a 0.0.68. |
| Release-WASM.31 | 23402374 | **Primeira mudança na API exposta desde a .28.** A build introduz bindings de `JointSpring`, `WheelCollider`, `WheelFrictionCurve`, `WheelHit` e do atributo `RequireComponent` e reformula o redirecionamento de eventos do Unity para propriedades no Behaviour de destino. O módulo de execução passa da versão 0.0.68 para a 0.0.71. |
| Release-WASM.32 | nenhum | **A versão base do CCK passa de 4.0.0 para 4.0.1.** A reformulação do serializador corrige o tratamento dos falsos nulos do Unity, casos em que o Unity trata como nula uma referência que ainda existe, e faz as referências usarem um wrapper `.Value`. A build introduz um gerador de nomes de arquivo para prévias (`PreviewNumber`) e corrige o rótulo de `CVRLineRendererHelper` em `[AddComponentMenu]`. O módulo de execução passa da versão 0.0.71 para a 0.0.72. |
| Release-WASM.33 | nenhum | **Correção emergencial.** Ao encontrar um elemento nulo, o serializador troca `return` por `continue`, o que evita que as listas sejam truncadas nesse ponto e corrompam os dados salvos sem aviso. O processador de build serializa cada `WasmBehaviour` uma única vez antes de processar os alvos, guarda o resultado em um dicionário e o reutiliza para cada alvo. A mudança afeta apenas o editor do CCK, e o módulo de execução permanece na versão 0.0.72. |
| Release-WASM.34 | nenhum | As referências a `AnimationCurve` e `Gradient` passam a ser preservadas ao serializar `WasmBehaviour`, e o módulo de execução passa da versão 0.0.72 para a 0.0.73. |
| Release-WASM.35 | nenhum | O nome do arquivo passa a indicar `4.0.1`. O processador de build preserva o componente original até concluir o remapeamento das referências e corrige o índice de campo de UnityEvent. |
| Release-WASM.36 | nenhum | **Alteração incompatível no código-fonte.** Cerca de 140 membros de `LocalPlayer` ligados ao movimento passam para a nova API `LocalPlayer.CharacterController`. O módulo de execução fica na versão 0.0.75. |
| Release-WASM.38 | nenhum | **Alteração incompatível no código-fonte.** `BufferReaderWriter` é dividido em `BufferReader` e `BufferWriter`, que usam um novo formato binário. A build quadruplica o limite de rede, introduz callbacks de renderização de câmera e remove `GetComponent(string)`. O módulo de execução fica na versão 0.0.81. |
| 4.0.2 Preview.1 | 24425111 | O CCK 4.0.2 passa a usar `CCK_WASM_` no nome do arquivo e inclui bindings para menu suspenso e campo de texto do TMP e para `Selectable`, `Slider` e `Toggle` do UGUI. Retira as antigas funções de `LocalPlayer` do host, introduz `CVRContentPlacard` e reforça as proteções do FileStorage. |
| 4.0.2 Preview.2 | 25082814 | Apenas o CCK muda. As builds de mundos dispensam a serialização em Force Text e passam a clonar os dados de iluminação também em cenas binárias. |
| 4.0.2 Preview.3 | 25084587 | **Alteração incompatível pela reescrita do código de registro dos bindings.** A build separa os linkers de mundos e de props, renomeia todas as funções do host e passa a usar strings em UTF-8 e identificadores internos com versão. Inclui limite de processamento, novas proteções e um binding do Wasmtime compilado pela equipe do CVR. O conteúdo já enviado precisa de novas builds. |
| 4.0.2 Preview.3-Wasm.44 | 25090977 | **Alteração incompatível para props.** `GameObject.AddComponent` fica restrito a mundos, e `RenderParams` volta também como exclusivo de mundos. A build corrige o uso de `TriggerScriptEvent` com um objeto como argumento e traz o módulo de execução 0.0.86. |
| 4.0.3-Preview.2-WASM | sem registro | O CCK 4.0.3 mantém os bindings e acrescenta entradas de expressão para rastreamento facial, com validação, além da verificação de Animator Update Mode e de novos tipos de Parameter Stream. Também trata com mais rigor os erros de compilação do WASM e reescreve o FileStorage apenas na cópia do CCK. O módulo de execução permanece na versão 0.0.86. |

Todas as builds `Preview.27-WASM.2x` foram publicadas na branch `feature_wasm` do Steam, que passou a concentrar os lançamentos depois das builds anteriores. A `Release-WASM.28` foi a primeira a dispensar o prefixo `Preview.N` no nome do arquivo (`CCK_4.0.0_Release-WASM.28.unitypackage`), embora as APIs ainda estivessem em desenvolvimento. A partir da Release-WASM.35, o nome do arquivo passou a indicar `4.0.1`. A série 4.0.2 retomou os nomes de prévia, primeiro com `CCK_WASM_4.0.2_Preview.N.unitypackage` e depois com `CCK_4.0.2_Preview.3-Wasm.44.unitypackage`. Como a equipe deixou de publicar históricos de alterações a partir da Release-WASM.34, as entradas dessas builds se baseiam apenas no conteúdo dos pacotes. O arquivo de versões não inclui o pacote `Release-WASM.37`.

## Builds do cliente sem novo pacote do CCK [#client-builds-without-a-cck]

A equipe anunciou as builds do cliente abaixo na branch `feature_wasm` sem publicar novos pacotes do CCK. A coluna CCK indica qual pacote foi previsto para uso com cada build.

| Publicação | ID da build | CCK | Alteração |
| --- | --- | --- | --- |
| 2025-10-08 | 20308432 | Preview.12-WASM.12 | Melhora o log de configuração da WasmVM e introduz o carregamento experimental de módulos do cache no Wine e no Proton. Se a instanciação de um WasmBehaviour falhar, o cliente desativa apenas esse comportamento e mantém a VM ativa. |
| 2025-10-30 | 20596438 | Preview.12-WASM.13 | Passa a serializar arrays, listas, enums e WasmBehaviours da mesma forma que o Unity. Declare os WasmBehaviours como `partial` e recompile-os. |
| 2025-11-11 | 20735372 | Preview.12-WASM.13 | `GetAllPlayers` deixa de acrescentar indevidamente o jogador local. |
| 2025-11-16 | 20813500 | Preview.12-WASM.14 | O cliente passa a filtrar componentes e UnityEvents a cada chamada a `Object.Instantiate`. |
| 2025-11-16 | 20814765 | Preview.12-WASM.15 | Elimina uma perda acentuada de desempenho ao encapsular milhares de componentes no sistema de contextos de script. |
| 2025-11-18 | 20839005 | Preview.12-WASM.15 | O sistema passa a conferir se os objetos recebidos como parâmetros de métodos estão no escopo adequado. |
| 2025-11-19 | 20862983 | Preview.12-WASM.15 | O cliente destrói junto com o conteúdo os objetos do Unity criados em tempo de execução, seja pelo construtor, seja por `Object.Instantiate`. Uma segunda build, publicada no mesmo dia, estende essa limpeza a `.materials` e `.mesh`. |
| 2026-04-10 | 22729983 | Preview.27-WASM.24 | Permite substituir permissões de bindings para cada membro. A build também corrige os bindings de `GetComponent` no contexto de proprietário Any e libera os bindings de somente leitura de `Transform` e `Camera` no escopo Any. |
| 2026-05-15 | 23246067 | Release-WASM.30 | Atualização com a build noturna mais recente. |
| 2026-05-25 | 23391138 | Release-WASM.30 | Atualização com a build noturna mais recente e consulta mais rápida do índice correspondente a cada objeto na VM. |
| 2026-06-19 | 23814647 | Release-WASM.34 | Atualização com a build estável mais recente. |
| 2026-06-30 | 23975742 | Release-WASM.34 | Atualização com a build estável mais recente. |
| 2026-08-07 | 24597916 | 4.0.2 Preview.1 | Sincronização com a branch pública de scripts. |
| 2026-08-29 | 24982377 | 4.0.2 Preview.1 | Como a build foi gerada com GS2, os jogadores que a usam não podem entrar em instâncias com jogadores de nenhuma outra branch. |
| 2026-11-02 | 26382578 | 4.0.2 Preview.3-Wasm.44 | Nova build com as mudanças mais recentes da branch develop (GS2), com exibição da tela de abertura do Unity. |
| 2026-11-24 | não publicado | 4.0.2 Preview.3-Wasm.44 | Sincronização com `public-scripting` para GS2. É preciso gerar novas builds do conteúdo anterior à mudança no código de registro dos bindings no CCK 4.0.2. |
| 2026-11-27 | não publicado | 4.0.2 Preview.3-Wasm.44 | Sincronização com a build noturna mais recente, com bindings WASM temporários do Unity 2022 para as APIs removidas quando o cliente passou para o Unity 6. |

## Notas [#notes]

As seções **Comunicado da equipe** reproduzem os anúncios que a equipe do CVR publicou no canal de testes fechados à medida que as builds foram lançadas. Como o projeto não mantém um histórico oficial de alterações do CCK WASM, esses comunicados são o único registro cronológico dos lançamentos.

As marcações **[verificado]**, **[não anunciado]** e **[correção]** assinalam observações feitas a partir dos pacotes distribuídos e da build atual do jogo. Se o conteúdo de um pacote divergir do comunicado, a entrada registra a diferença e toma o pacote como referência. A página preserva os nomes das branches do Steam (`WASM`, `NAK`, `feature_wasm`) e os IDs das builds, com as chaves de acesso omitidas intencionalmente.

## Tópicos relacionados [#related]

A página [Convenções da API](../api-conventions.md) descreve a API resultante dessas mudanças, e a página [Arquitetura](../architecture.md) explica como funciona o ambiente de execução atual. O [Validador de scripts](../validator.mdx) permite verificar os scripts de forma interativa com o conjunto atual de bindings.
