---
title: cvr.wiki
description: Referência não oficial sobre criação de conteúdo para o ChilloutVR, com informações sobre componentes do CCK, avatares e scripts em WASM e Lua.
tags: [cvr, overview]
sourceHash: "5d5b610eb5d4"
---

A cvr.wiki é uma referência não oficial para a criação de avatares, props, mundos e scripts para o ChilloutVR. O conteúdo das páginas é conferido com base na versão atual do CCK (4.0.3) e na build atual do jogo. Consulte a seção correspondente ao conteúdo em desenvolvimento.

## Seções [#sections]

| Seção | Conteúdo |
|---------|--------|
| [ChilloutVR no Linux](/linux/) | Soluções para problemas ao jogar e criar conteúdo com o Proton, incluindo falhas nos reprodutores de vídeo, interrupções na reprodução após atualizações do yt-dlp, VR e builds do CCK. |
| [Logs do jogo](/logs/) | Localização do `Player.log`, instruções para abrir o arquivo e identificar as informações relevantes, além do log do editor do Unity para builds do CCK. |
| [Avatares](/avatars/) | Parâmetros do Animator, gestos das mãos, slots de substituição, rastreamento facial por OSC, fluxos de parâmetros e sincronização das Advanced Avatar Settings. |
| [Componentes do CCK](/cck/) | Propriedades de todos os componentes do CCK, com detalhes sobre o comportamento em tempo de execução e os casos-limite de cada um. |
| [Scripts em Lua](/lua/) | Variáveis globais, eventos, bindings e permissões do ambiente de execução MoonSharp para Lua, além de exemplos e do histórico de alterações. |
| [Scripts em WASM](/wasm/) | Ambiente de execução do WASM em sandbox, com referência da API, exemplos, adaptações de UdonSharp e o validador. |

## Fontes [#sources]

O conteúdo das páginas é conferido com base nos pacotes do CCK e do WASM CCK tal como são distribuídos e na build atual do jogo. Quando a identificação facilita a consulta direta, o campo `source:` indica a classe documentada, como `ABI.CCK.Components.CVRAvatar (Assembly-CSharp.dll)`.

A cvr.wiki não tem vínculo com a Disconeering LLC, empresa responsável pelo ChilloutVR, nem com a ChilloutVR Team.
