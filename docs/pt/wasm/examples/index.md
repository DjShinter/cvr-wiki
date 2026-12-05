---
title: Exemplos
description: Seis exemplos de WASM em sequência, do log ao estado em rede, além de conjuntos de exemplos para avatares, props e mundos e adaptações de UdonSharp.
tags: [wasm, examples]
sourceHash: "dd08f47778bc"
---

Estes seis scripts independentes mostram usos comuns de WASM no ChilloutVR, desde escrever no log até compartilhar estado em rede. Você também encontra conjuntos de exemplos para avatares, props e mundos e [adaptações de UdonSharp](/wasm/examples/ports/) para quem vem do VRChat. Todos os exemplos foram feitos para o CCK 4.0.3-Preview.2-WASM.

## Como usar

1. No seu projeto do Unity com o pacote `CVR.CCK.Wasm`, adicione um `CCKWasmProjectDescriptor` à raiz do conteúdo (a raiz do mundo ou do prop).
2. Copie o arquivo `.cs` do exemplo para a pasta `Assets/` do projeto.
3. Adicione o componente a um GameObject desse conteúdo ou inclua o script na lista `includedScripts` do descritor.
4. Atribua as referências serializadas no Inspector (texto TMP, botões, transforms e array de checkpoints).
5. Gere a build pelo CCK. A build compila todos os scripts incluídos em um único módulo do conteúdo e o vincula em tempo de execução.

## Exemplos

Cada exemplo acrescenta algo ao anterior. Se você está começando a criar scripts WASM, vale a pena seguir a ordem.

| # | Exemplo | Contexto | O que demonstra |
| --- | --- | --- | --- |
| 01 | [Olá, mundo](/wasm/examples/01-hello-world/) | mundo, prop | `Start`, `Update`, `OnDestroy`, `Debug.Log`, `Time.time`, `[WasmSerialized]` |
| 02 | [Contador de cliques](/wasm/examples/02-click-counter/) | mundo | Redirecionamento de `Button.onClick`, `[ExternallyVisible]`, `TextMeshProUGUI` |
| 03 | [Animação por tempo](/wasm/examples/03-timed-animator/) | mundo, prop | Animação de um transform com `Update`, métodos de controle em tempo de execução, escritas no escopo `Self` |
| 04 | [Sistema de corrida com voltas](/wasm/examples/04-racing-system/) | mundo | Configuração com vários scripts, `OnPlayerTriggerEnter`, `LocalPlayer.PlayerObject`, validação de voltas, HUD |
| 05 | [Bloco de notas com armazenamento de arquivos](/wasm/examples/05-file-storage-notepad/) | mundo | `WorldPermissions.Request`, `FileStorage`, `TMP_InputField`, funcionamento parcial sem permissão |
| 06 | [Contador em rede](/wasm/examples/06-networked-counter/) | mundo | `Networking.SendMessage` e `OnReceiveMessage`, `BufferWriter` e `BufferReader`, autoridade pelo menor ID de rede, transferência com `OnPlayerJoined` e `OnPlayerLeft` |

## Exemplos por contexto

São scripts menores, agrupados pelo tipo de conteúdo em que rodam ([Avatar](/wasm/examples/avatar/), [Prop](/wasm/examples/prop/) e [Mundo](/wasm/examples/world/)).

## Adaptações de UdonSharp

Se você está trazendo um projeto do VRChat, o [índice de adaptações](/wasm/examples/ports/) apresenta cinco pacotes da comunidade (AAChair, OpenFlight, HnFClimbing, PlayerPicker e UdonChat) e [seis trechos da documentação do VRChat](/wasm/examples/ports/snippets/) convertidos para CVR WASM, com notas sobre o que foi mantido e o que precisou mudar.

## Antes de gerar a build

Confira se o pacote `CVR.CCK.Wasm` foi importado. Na primeira build, o CCK baixa as ferramentas de compilação e as guarda em `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`. Assim, as próximas builds são mais rápidas.

Mundos e props usam conjuntos de bindings diferentes. Avatares e props compartilham o mesmo conjunto. O conjunto de mundos inclui também `FileStorage`, `WorldPermissions`, `WorldSettings`, `World` e os tipos do Unity exclusivos de mundos (`Graphics`, `ComputeShader`, `Input`, ...). Se um módulo de prop ou avatar fizer uma chamada exclusiva de mundos, ela é substituída por uma implementação vazia que retorna um valor padrão. Na build atual do jogo, em avatares qualquer membro que faça uma verificação de acesso lança uma exceção. Por isso, a maioria das chamadas do Unity falha. Consulte os [Exemplos no contexto de avatar](/wasm/examples/avatar/) para ver os detalhes.

Todos os exemplos seguem o [modelo de permissões](/wasm/permissions/). Para escrever, o alvo precisa estar dentro do seu próprio conteúdo. Algumas chamadas também exigem um contexto de proprietário específico.

## Veja também

[Criação de scripts](/wasm/authoring/) explica o fluxo de trabalho, [Eventos](/wasm/events/) lista os nomes de métodos que a build procura e a [Visão geral da API](/wasm/api/) mostra onde consultar os tipos de cada exemplo.
