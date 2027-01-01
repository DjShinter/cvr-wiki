---
title: Exemplos
description: Seis exemplos progressivos de WASM, do registro no log ao estado em rede, além de exemplos para avatares, props e mundos e adaptações de UdonSharp.
tags: [wasm, examples]
sourceHash: "0af8a260db14"
---

Os seis scripts completos desta seção apresentam as formas mais comuns de usar WASM no ChilloutVR, desde registrar mensagens no log até compartilhar o estado com todos os jogadores de uma instância. Também há exemplos específicos para avatares, props e mundos e [adaptações de UdonSharp](/wasm/examples/ports/) para criadores que vêm do VRChat. Todos os exemplos têm como alvo o CCK 4.0.3-Preview.2-WASM e foram verificados na build public-scripting 27823568 do jogo.

## Configuração dos exemplos [#how-to-use-an-example]

1. Importe o CCK com o pacote `CVR.CCK.Wasm` para o projeto do Unity.
2. Copie o script do exemplo para a pasta `Assets/` do projeto. Todos os scripts também estão disponíveis em `/assets/examples/` e podem ser baixados pelo link na página de cada exemplo.
3. Adicione o componente a um GameObject no mundo, prop ou avatar, conforme a configuração da cena descrita na página.
4. Preencha os campos no Inspector (rótulos, botões, transforms e arrays de checkpoints) e vincule os botões aos métodos do script.
5. Gere a build pelo CCK e teste no jogo conforme a seção de teste da página.

Estes exemplos dispensam um `CCK Wasm Project Descriptor`. Ao gerar a build, o CCK compila todos os componentes `WasmBehaviour` encontrados no conteúdo em um único módulo. Adicione o descritor à raiz do conteúdo apenas para compilar arquivos de script adicionais, definir símbolos de compilação do projeto ou ativar Enable Debugging ou Enable Reflection.

## Exemplos [#the-examples]

Cada exemplo acrescenta recursos ao anterior. Ao começar a criar scripts em WASM, vale a pena seguir a ordem da tabela.

| # | Exemplo | Tipo de conteúdo | O que demonstra |
| --- | --- | --- | --- |
| 01 | [Olá, mundo](/wasm/examples/01-hello-world/) | mundo, prop | `Start`, `Update`, `OnDestroy`, `Debug.Log`, `Time.time`, `[WasmSerialized]` |
| 02 | [Contador de cliques](/wasm/examples/02-click-counter/) | mundo | Chamada de métodos do script por um botão de interface, `[ExternallyVisible]`, `TextMeshProUGUI` |
| 03 | [Animação por tempo](/wasm/examples/03-timed-animator/) | mundo, prop | Animação de transforms com `Update`, métodos acionados por botões, alterações em objetos do próprio conteúdo |
| 04 | [Sistema de corrida com voltas](/wasm/examples/04-racing-system/) | mundo | Dois scripts que trabalham em conjunto, `OnPlayerTriggerEnter`, `LocalPlayer.PlayerObject`, validação de voltas, HUD |
| 05 | [Bloco de notas com armazenamento de arquivos](/wasm/examples/05-file-storage-notepad/) | mundo | `WorldPermissions.Request`, `FileStorage`, `TMP_InputField`, continuidade do funcionamento quando o jogador nega a permissão |
| 06 | [Contador em rede](/wasm/examples/06-networked-counter/) | mundo | `Networking.SendMessage` e `OnReceiveMessage`, `BufferWriter` e `BufferReader`, autoridade única definida pelo menor ID de rede, transferência de autoridade em `OnPlayerJoined` e `OnPlayerLeft` |

## Exemplos por contexto [#context-packs]

Os exemplos por contexto são scripts menores, agrupados pelo tipo de conteúdo em que são executados: [avatar](/wasm/examples/avatar/), [prop](/wasm/examples/prop/) e [mundo](/wasm/examples/world/).

## Adaptações de UdonSharp [#udonsharp-ports]

Para migrar um projeto do VRChat, consulte o [índice de adaptações](/wasm/examples/ports/). Ele reúne cinco pacotes da comunidade (AAChair, OpenFlight, HnFClimbing, PlayerPicker, UdonChat) e [seis trechos da documentação do VRChat](/wasm/examples/ports/snippets/) adaptados para CVR WASM, com observações sobre o que foi possível aproveitar e o que ficou de fora.

## Preparação da build [#before-you-build]

A primeira build em uma máquina demora um pouco porque baixa as ferramentas de compilação para `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`. As builds seguintes reutilizam essas ferramentas.

As chamadas disponíveis dependem do tipo de conteúdo em que o script é executado. Os scripts de mundo têm mais recursos: `FileStorage`, `WorldPermissions`, `WorldSettings`, `World`, a criação de objetos (`Instantiate`, `AddComponent`, `new GameObject()`, `new Material()`) e tipos do Unity exclusivos de mundos, como `Graphics`, `ComputeShader` e `Input`, só funcionam em mundos. Em um prop ou avatar, essas chamadas ainda compilam, mas não têm efeito e retornam valores padrão, o que pode ocultar um erro. Na build atual do jogo, as limitações para avatares são ainda maiores. A página [Exemplos no contexto de avatar](/wasm/examples/avatar/) apresenta os detalhes.

As operações de escrita só funcionam em objetos do mesmo conteúdo que o script. Um script de mundo pode modificar objetos na cena do mundo, e um script de prop pode modificar objetos dentro do próprio prop. Qualquer outra alteração lança uma exceção com o motivo da falha. A página [Permissões](/wasm/permissions/) explica as regras.

## Testes [#testing]

No builder do CCK, Build & Test gera a build de um mundo ou avatar e o abre no ChilloutVR na máquina local, iniciando o jogo se necessário. Essa é a forma mais rápida de verificar a maioria dos exemplos. Os props são uma exceção: na build atual do jogo, Build & Test não os coloca na cena (o ChilloutVR exibe "Loading local test prop" e nada aparece). Nesse caso, envie o prop e coloque-o na cena. Os exemplos em rede exigem um segundo cliente na mesma instância (outro jogador ou uma segunda conta). Envie o conteúdo e entre na mesma instância com ambos. Em um prop, o segundo jogador precisa ser amigo de quem o colocou na cena ou definir o filtro Scripts para props como Show. Caso contrário, o cliente não executará o script do prop. As mensagens de `Debug.Log` e as exceções dos scripts vão para o log do jogo. A página [Logs do jogo](/logs/) mostra onde encontrá-lo.

## Tópicos relacionados [#related]

O guia de [criação de scripts](/wasm/authoring/) descreve o fluxo de trabalho, a referência de [eventos](/wasm/events/) lista os nomes dos métodos que o script pode definir e a [visão geral da API](/wasm/api/) indica onde encontrar os tipos usados em cada exemplo.
