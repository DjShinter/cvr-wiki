---
title: "Criação de scripts em Lua"
description: "O ChilloutVR usa uma versão modificada do interpretador MoonSharp para executar scripts Lua em avatares, props e mundos por meio do componente CVR Lua ClientBehaviour."
tags: [lua, overview]
sourceHash: "cc44eca42811"
---

O ChilloutVR executa scripts em [Lua](https://lua.org/about.html) com uma versão modificada do interpretador [MoonSharp](https://moonsharp.org). Para criar um script, escreva um arquivo `.lua`, associe-o a um avatar, prop ou mundo com o componente `CVR Lua ClientBehaviour` e envie o conteúdo pelo CCK. Use Lua para criar pequenos comportamentos que reagem aos jogadores e a eventos, como uma porta que se abre para o proprietário, um prop que acompanha o jogador ou um mundo que guarda uma configuração.

## Contextos de execução [#where-scripts-run]

O jogo só executa scripts para jogadores que optaram pelas branches public-scripting (que acompanha a versão estável) ou public-nightly no Steam. A branch padrão public remove os componentes Lua de todo o conteúdo, por isso é importante que o conteúdo funcione mesmo sem o script.

Cada jogador executa uma cópia do script no próprio computador. Como a build atual do jogo não oferece recursos de rede para Lua, as cópias em computadores diferentes não conseguem se comunicar. O tipo de conteúdo determina quais jogadores executam o script.

| Conteúdo | Quem executa o script |
| --- | --- |
| Avatar | Por padrão, apenas quem usa o avatar. Desative a opção "Run only for Avatar's Wearer" no componente para executar o script em todos os clientes que carregarem o avatar. |
| Prop | Por padrão, apenas quem colocou o prop na cena. Desative a opção "Run only for Prop's Spawner" para executar o script em todos os clientes que carregarem o prop. |
| Mundo | Todos os jogadores no mundo. |

Os jogadores também podem bloquear scripts de avatares e props pelo filtro Scripts nas configurações de filtro de conteúdo. Por padrão, o filtro só permite scripts em avatares usados por amigos e props colocados na cena por amigos, incluindo o próprio conteúdo do jogador. Os scripts de mundos não podem ser bloqueados por esse filtro. Consulte [Contexto e permissões](/lua/api/context-and-permissions/) para saber mais.

## Recursos dos scripts [#what-a-script-can-do]

O script define funções que o jogo chama em eventos do Unity, como `Start`, `Update` e colisões, e em eventos do jogo, como a entrada de um jogador, o carregamento de um avatar ou uma mudança na conexão com a instância. Nessas funções, o script usa as APIs globais do jogo (`PlayerAPI`, `AvatarAPI`, `InstancesAPI`, `SpawnableAPI`, `WorldAPI`, `DebugAPI`), os recursos de persistência de dados local de `Storage` e os tipos do Unity e do CCK carregados com `require(...)`.

Um script consegue ler praticamente tudo na cena. Ele só pode definir propriedades de objetos que pertencem ao mesmo conteúdo que o script. A maioria dos métodos que alteram o estado tem a mesma restrição, mas alguns também funcionam em outros conteúdos, como `AudioSource.Play`, `Rigidbody.AddForce`, alterações de material por meio de `renderer.material` e chamadas a outro script. Algumas chamadas só funcionam para o proprietário do conteúdo ou em um tipo específico de conteúdo. Uma chamada sem permissão gera um erro e interrompe a execução do script, sem exibir nenhum aviso aos jogadores. O erro fica registrado no log do jogo ou no console Lua do menu principal.

Como `pcall` e `xpcall` não estão disponíveis, os scripts não conseguem capturar erros. Portanto, verifique os valores (por exemplo, com `IsValid`) antes de usá-los. Um script cuja execução foi interrompida permanece parado até que o conteúdo seja carregado novamente. O interpretador segue a versão 5.2 de Lua, por isso use a biblioteca `bit32` no lugar dos operadores bit a bit de Lua 5.3. A página [Variáveis globais](/lua/api/globals#standard-library) lista os recursos disponíveis da biblioteca padrão.

O nome da linguagem se escreve *Lua*, com apenas a inicial maiúscula, pois vem da palavra portuguesa "lua" e não é uma sigla.

## Primeiros passos [#start-here]

| Página | O que aborda |
| --- | --- |
| [Primeiros passos](/lua/getting-started/) | Configuração do VSCode para um projeto do CCK. |
| [Primeiro script](/lua/hello-world/) | Criação, envio e teste de um prop que imprime "Hello, world!". |
| [Referência da API](/lua/api/) | Variáveis globais, eventos, APIs do jogo, bindings e permissões. |
| [Orientações de segurança](/lua/security/) | Possibilidades e limites da proteção oferecida por scripts executados no cliente. |
| [Criação de scripts com ajuda de IA](/lua/ai-assisted-authoring/) | Como restringir os scripts escritos por modelos de linguagem aos recursos disponíveis na API. |

## Exemplos e receitas [#examples-and-recipes]

Os [exemplos](/lua/examples/) trazem scripts completos com as respectivas configurações, desde raycasts e persistência de dados até a geração de malhas em tempo de execução. As [receitas](/lua/recipes/) reúnem trechos curtos de código para tarefas comuns. O [histórico de alterações](/lua/changelog/) registra as mudanças na API entre as versões do jogo.
