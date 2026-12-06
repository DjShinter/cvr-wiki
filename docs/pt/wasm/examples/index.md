---
title: Exemplos
description: Seis exemplos progressivos de WASM, do registro no log à sincronização de estado pela rede, além de scripts para avatares, props e mundos e adaptações de UdonSharp.
tags: [wasm, examples]
sourceHash: "dd08f47778bc"
---

Os seis scripts desta página funcionam de forma independente e apresentam usos comuns de WASM no ChilloutVR, do registro no log à sincronização de estado pela rede. A página também reúne exemplos específicos para avatares, props e mundos, além de [adaptações de UdonSharp](/wasm/examples/ports/) para quem já cria conteúdo no VRChat. Todos os exemplos têm como alvo o CCK 4.0.3-Preview.2-WASM.

## Configuração dos exemplos [#how-to-use]

1. Em um projeto do Unity com o pacote `CVR.CCK.Wasm`, adicione um `CCKWasmProjectDescriptor` à raiz do conteúdo, seja ele um mundo ou um prop.
2. Copie o arquivo `.cs` do exemplo e coloque-o na pasta `Assets/` do projeto.
3. Adicione o componente a um GameObject do conteúdo ou inclua o script em `includedScripts`, no descritor.
4. No Inspector, atribua as referências serializadas, como texto TMP, botões, transforms e o array de checkpoints.
5. Gere a build pelo CCK, que compila os scripts incluídos em um único módulo para o conteúdo e o vincula em tempo de execução.

## Exemplos [#the-examples]

Como cada exemplo amplia o anterior, siga a ordem da tabela se estiver começando a criar scripts em WASM.

| # | Exemplo | Contexto | O que demonstra |
| --- | --- | --- | --- |
| 01 | [Olá, mundo](/wasm/examples/01-hello-world/) | mundo, prop | `Start`, `Update`, `OnDestroy`, `Debug.Log`, `Time.time`, `[WasmSerialized]` |
| 02 | [Contador de cliques](/wasm/examples/02-click-counter/) | mundo | Redirecionamento de `Button.onClick`, `[ExternallyVisible]`, `TextMeshProUGUI` |
| 03 | [Animação por tempo](/wasm/examples/03-timed-animator/) | mundo, prop | Animação de um transform com `Update`, métodos de controle em tempo de execução, escritas no escopo `Self` |
| 04 | [Sistema de corrida com voltas](/wasm/examples/04-racing-system/) | mundo | Configuração com vários scripts, `OnPlayerTriggerEnter`, `LocalPlayer.PlayerObject`, validação de voltas, HUD |
| 05 | [Bloco de notas com armazenamento de arquivos](/wasm/examples/05-file-storage-notepad/) | mundo | `WorldPermissions.Request`, `FileStorage`, `TMP_InputField`, funcionamento parcial sem permissão |
| 06 | [Contador em rede](/wasm/examples/06-networked-counter/) | mundo | `Networking.SendMessage` e `OnReceiveMessage`, `BufferWriter` e `BufferReader`, autoridade pelo menor ID de rede, transferência com `OnPlayerJoined` e `OnPlayerLeft` |

## Exemplos por contexto [#context-packs]

Os exemplos por contexto são scripts menores, agrupados pelo tipo de conteúdo em que são executados. Há exemplos para [avatar](/wasm/examples/avatar/), [prop](/wasm/examples/prop/) e [mundo](/wasm/examples/world/).

## Adaptações de UdonSharp [#udonsharp-ports]

Para migrar um projeto do VRChat, consulte o [índice de adaptações](/wasm/examples/ports/), que reúne cinco pacotes da comunidade (AAChair, OpenFlight, HnFClimbing, PlayerPicker e UdonChat) e [seis trechos da documentação do VRChat](/wasm/examples/ports/snippets/), todos adaptados para CVR WASM. As páginas indicam o que foi aproveitado e o que precisou mudar.

## Preparação da build [#before-you-build]

Confira se o projeto já tem o pacote `CVR.CCK.Wasm` importado. Na primeira build, o CCK baixa as ferramentas de compilação e as mantém em cache em `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`, o que acelera as builds seguintes.

Avatares e props usam o mesmo conjunto de bindings. O conjunto de mundos inclui também `FileStorage`, `WorldPermissions`, `WorldSettings`, `World` e os tipos do Unity exclusivos de mundos (`Graphics`, `ComputeShader`, `Input`, ...). Quando um módulo de prop ou avatar faz uma chamada exclusiva de mundos, entra em ação uma implementação vazia, que apenas retorna um valor padrão. Além disso, na build atual do jogo, em avatares todo membro que verifica o acesso lança uma exceção, o que faz a maioria das chamadas do Unity falhar. A página [Exemplos no contexto de avatar](/wasm/examples/avatar/) descreve essas limitações.

Todos os exemplos seguem o [modelo de permissões](/wasm/permissions/). Nas operações de escrita, o alvo precisa pertencer ao mesmo conteúdo que o script, e algumas chamadas também exigem um contexto de proprietário específico.

## Tópicos relacionados [#related]

O guia de [criação de scripts](/wasm/authoring/) descreve o fluxo de trabalho, a referência de [eventos](/wasm/events/) lista os nomes de métodos que a build procura e a [visão geral da API](/wasm/api/) indica onde consultar os tipos usados nos exemplos.
