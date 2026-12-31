---
title: "Referência da API Lua"
description: "Índice da API Lua do ChilloutVR, com variáveis globais, eventos, APIs do jogo, armazenamento, bindings e o modelo de permissões."
tags: [lua, api]
sourceHash: "528b7858f4f3"
---

Esta referência reúne todos os recursos disponíveis para chamadas em scripts Lua do ChilloutVR. Para começar, consulte [Variáveis globais](./globals), que descreve o que cada script recebe sem precisar de `require`, e depois [Eventos](./events), que explica as funções que o jogo chama no script. Quando uma chamada gera um erro e interrompe o script, a página [Contexto e permissões](./context-and-permissions) costuma ajudar a identificar a causa.

## Fundamentos dos scripts [#script-basics]

| Página | Conteúdo |
| --- | --- |
| [Variáveis globais](./globals) | Variáveis globais disponíveis desde o início de cada script, Bound Objects, módulos e biblioteca padrão. |
| [Eventos](./events) | Funções de evento do Unity e do jogo, ordem de inicialização, limites de tempo e erros. |
| [Componente Lua](./lua-behaviour) | A variável global `Script` e as chamadas a outros scripts. |
| [Contexto e permissões](./context-and-permissions) | Quais jogadores executam o script, o que ele pode alterar, chamadas restritas ao proprietário e erros de acesso. |

## APIs do jogo [#game-apis]

| Página | Conteúdo |
| --- | --- |
| [PlayerAPI](./player-api) | Jogadores, parâmetros principais, movimento e controle de IK. |
| [AvatarAPI](./avatar-api) | Avatares, ossos, parâmetros do Animator e imagens. |
| [InstancesAPI](./instances-api) | A instância atual. |
| [SpawnableAPI](./spawnable-api) | Props. |
| [WorldAPI](./world-api) | O mundo atual. |
| [DebugAPI](./debug-api) | Gizmos em tempo de execução. |
| [Storage](./storage) | Persistência local de dados. |

## Bindings [#bindings]

| Página | Conteúdo |
| --- | --- |
| [Catálogo de bindings](./bindings) | Comportamento dos tipos do Unity em Lua, objetos de API do jogo, busca por componentes e os módulos `System`, `CVR` e `TextMeshPro`. |
| [Bindings do UnityEngine](./bindings-unityengine) | `UnityEngine`, `UnityEngine.AI` e `UnityEngine.UI`. |
| [Bindings do CCK e do RCC](./bindings-cck) | `CVR.CCK` e `RCC`. |
