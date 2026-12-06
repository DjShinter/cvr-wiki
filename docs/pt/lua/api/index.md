---
title: "Referência da API Lua"
description: "Índice da API Lua do ChilloutVR, com variáveis globais, eventos, APIs do jogo, armazenamento, bindings e o modelo de permissões."
tags: [lua, api]
sourceHash: "a82eeb5ff4b9"
---

Esta referência reúne os recursos disponíveis para chamadas em scripts Lua do ChilloutVR. Para começar, consulte [Variáveis globais](./globals), que descreve os recursos disponíveis em todos os scripts sem uma chamada a `require`, e depois [Eventos](./events), que mostra quais funções o jogo chama no script. Quando uma chamada lança uma exceção cuja causa não está clara, a página [Contexto e permissões](./context-and-permissions) costuma indicar o motivo.

## Fundamentos dos scripts [#script-basics]

| Página | Conteúdo |
| --- | --- |
| [Variáveis globais](./globals) | Variáveis globais registradas de antemão, módulos e funções auxiliares. |
| [Eventos](./events) | Funções de evento do Unity e do CVR. |
| [Componente Lua](./lua-behaviour) | A variável global `Script` e como fazer chamadas a outros scripts. |
| [Contexto e permissões](./context-and-permissions) | A verificação de acesso em quatro eixos aplicada a cada membro exposto pelo wrapper. |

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
| [Catálogo de bindings](./bindings) | Como funcionam os wrappers, `_CVRSpecial`, `System`, `CVR`, `TextMeshPro` e as funções auxiliares para componentes. |
| [Bindings do UnityEngine](./bindings-unityengine) | `UnityEngine`, `UnityEngine.AI` e `UnityEngine.UI`. |
| [Bindings do CCK e do RCC](./bindings-cck) | `CVR.CCK` e `RCC`. |
