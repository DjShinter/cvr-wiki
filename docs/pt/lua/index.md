---
title: "Criação de scripts em Lua"
description: "O ChilloutVR executa scripts Lua em avatares, props e mundos com uma versão modificada do interpretador MoonSharp. Vincule o script com o componente CVRLuaClientBehaviour."
tags: [lua, overview]
sourceHash: "9eb49572f3dd"
---

O ChilloutVR executa [Lua](https://lua.org/about.html) com uma versão modificada do interpretador [MoonSharp](https://moonsharp.org). Você adiciona um script a um avatar, prop ou mundo com o componente `CVRLuaClientBehaviour`. Todo cliente que carrega o conteúdo executa o script.

Os scripts só rodam para quem opta por usar a branch public-scripting da Steam, que acompanha a versão estável, ou a public-nightly. A branch padrão, public, não executa scripts Lua nem WASM.

## O que um script pode fazer

Um script recebe eventos no estilo do Unity (`Start`, `Update`, colisões e outros) e eventos do jogo, como a entrada de jogadores, o carregamento de avatares e mudanças na conexão com a instância. Ele também tem acesso a APIs globais (`PlayerAPI`, `AvatarAPI`, `InstancesAPI`, `SpawnableAPI`, `WorldAPI`, `DebugAPI`), à persistência local de dados por meio de `Storage` e a tipos expostos do Unity e do CCK, que você carrega com `require(...)`. O acesso a cada membro exposto pelo wrapper passa pelo modelo de permissões em quatro eixos descrito em [Contexto e permissões](/lua/api/context-and-permissions/).

Os scripts rodam apenas no cliente. Cada jogador executa sua própria cópia e a build atual do jogo não oferece um módulo de rede para Lua.

O nome *Lua* vem do português e se escreve com apenas a inicial maiúscula.

## Comece por aqui

| Página | O que aborda |
| --- | --- |
| [Primeiros passos](/lua/getting-started/) | Configure o VSCode para um projeto do CCK. |
| [Seu primeiro script](/lua/hello-world/) | Crie e envie um prop que imprime "Hello, world!". |
| [Referência da API](/lua/api/) | Variáveis globais, eventos, bindings e permissões. |
| [Orientações de segurança](/lua/security/) | O que um script no cliente consegue proteger e quais são os limites dessa proteção. |
| [Criação de scripts com ajuda de IA](/lua/ai-assisted-authoring/) | Use apenas o que a API oferece ao escrever scripts com um modelo de linguagem. |

## Exemplos e receitas

Os [Exemplos](/lua/examples/) são scripts completos e cobrem assuntos como raycast, persistência de dados e geração de malha em tempo de execução. As [Receitas](/lua/recipes/) são trechos curtos para tarefas comuns. O [Histórico de alterações](/lua/changelog/) lista as mudanças na API entre as versões do jogo.
