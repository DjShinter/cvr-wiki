---
title: cvr.wiki
description: Referência não oficial para criar conteúdo no ChilloutVR, de componentes do CCK e avatares a scripts em WASM e Lua.
tags: [cvr, overview]
sourceHash: "a633c58d0920"
---

cvr.wiki é uma referência não oficial para quem cria conteúdo para o ChilloutVR, seja um avatar, um prop, um mundo ou um script. As páginas são conferidas com o CCK atual (4.0.3) e com a build atual do jogo. Escolha a seção que corresponde ao que você quer criar.

## Seções

| Seção | O que você encontra |
|---------|--------|
| [ChilloutVR no Linux](/linux/) | Soluções para jogar e criar conteúdo usando o Proton, incluindo problemas com reprodutores de vídeo, vídeos que param de funcionar após uma atualização do yt-dlp, VR e o CCK. |
| [Logs do jogo](/logs/) | Onde o jogo grava o `Player.log`, como abrir o arquivo e o que procurar nele. Também explica onde encontrar o log do editor do Unity para builds do CCK. |
| [Avatares](/avatars/) | Parâmetros do Animator, gestos das mãos, slots de substituição, rastreamento facial via OSC, fluxos de parâmetros e sincronização de Advanced Avatar Settings. |
| [Componentes do CCK](/cck/) | Propriedades de cada componente do CCK, seu comportamento em tempo de execução e os casos em que exigem atenção. |
| [Scripts em Lua](/lua/) | O ambiente de execução MoonSharp para Lua, com variáveis globais, eventos, bindings, permissões, exemplos e histórico de alterações. |
| [Scripts em WASM](/wasm/) | O ambiente de execução isolado do WASM, com a referência da API, exemplos, adaptações de UdonSharp e o validador. |

## Fontes

As páginas são conferidas com os pacotes do CCK e do WASM CCK conforme distribuídos e com a build atual do jogo. Quando ajuda na consulta, o campo `source:` da página indica a classe documentada, como `ABI.CCK.Components.CVRAvatar (Assembly-CSharp.dll)`, para que você possa encontrá-la por conta própria.

Este site não tem vínculo com a Alpha Blend Interactive.
