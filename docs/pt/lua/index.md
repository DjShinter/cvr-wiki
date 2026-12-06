---
title: "Criação de scripts em Lua"
description: "O ChilloutVR usa uma versão modificada do interpretador MoonSharp para executar scripts Lua associados a avatares, props e mundos pelo componente CVRLuaClientBehaviour."
tags: [lua, overview]
sourceHash: "9eb49572f3dd"
---

O ChilloutVR executa scripts em [Lua](https://lua.org/about.html) com uma versão modificada do interpretador [MoonSharp](https://moonsharp.org). O componente `CVRLuaClientBehaviour` associa o script a um avatar, prop ou mundo, e cada cliente que carrega o conteúdo executa o script.

No Steam, o jogo só executa scripts para jogadores que optam pela branch public-scripting, que acompanha a versão estável, ou pela public-nightly. A branch padrão public não executa scripts Lua nem WASM.

## Recursos dos scripts [#what-a-script-can-do]

Os scripts recebem eventos no estilo do Unity (`Start`, `Update`, colisões, entre outros) e eventos do jogo, como a entrada de jogadores, o carregamento de avatares e mudanças na conexão com a instância. Também têm acesso às APIs globais (`PlayerAPI`, `AvatarAPI`, `InstancesAPI`, `SpawnableAPI`, `WorldAPI`, `DebugAPI`) e podem persistir dados localmente por meio de `Storage` ou carregar os tipos expostos do Unity e do CCK com `require(...)`. O acesso a cada membro desses tipos segue o modelo de permissões em quatro eixos descrito em [Contexto e permissões](/lua/api/context-and-permissions/).

A execução ocorre exclusivamente no cliente, onde cada jogador executa a própria cópia do script. A build atual do jogo não inclui um módulo de rede para Lua.

O nome da linguagem se escreve *Lua*, com apenas a inicial maiúscula, porque vem da palavra portuguesa «lua» e não é uma sigla.

## Primeiros passos e referências [#start-here]

| Página | O que aborda |
| --- | --- |
| [Primeiros passos](/lua/getting-started/) | Configure o VSCode para um projeto do CCK. |
| [Seu primeiro script](/lua/hello-world/) | Crie e envie um prop que imprime "Hello, world!". |
| [Referência da API](/lua/api/) | Variáveis globais, eventos, bindings e permissões. |
| [Orientações de segurança](/lua/security/) | O que um script no cliente consegue proteger e quais são os limites dessa proteção. |
| [Criação de scripts com ajuda de IA](/lua/ai-assisted-authoring/) | Use apenas o que a API oferece ao escrever scripts com um modelo de linguagem. |

## Exemplos e receitas [#examples-and-recipes]

Os [exemplos](/lua/examples/) trazem scripts completos que cobrem desde raycasts e persistência de dados até geração de malhas em tempo de execução, enquanto as [receitas](/lua/recipes/) reúnem trechos curtos para tarefas comuns. O [histórico de alterações](/lua/changelog/) registra as mudanças na API entre as versões do jogo.
