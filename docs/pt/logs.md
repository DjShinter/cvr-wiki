---
title: "Logs do jogo"
description: "Onde o ChilloutVR grava seu log, como abri-lo pelo jogo, o que você encontra nele e onde fica o log do editor do Unity para builds do CCK."
tags: [logs, troubleshooting, support]
source: "ABI_RC.Core.InteractionSystem.ViewManager (Assembly-CSharp.dll)"
sourceHash: "b2193578d8d3"
---

Quando um avatar aparece bloqueado, um mundo não carrega ou um script se comporta de forma inesperada, a resposta costuma estar no log do jogo. O ChilloutVR grava tudo no log padrão do Unity, o `Player.log`. Esse é o primeiro arquivo que vão pedir quando você procurar ajuda.

## Onde fica o log

O jogo grava o `Player.log` no caminho de dados persistentes do Unity. No ChilloutVR, ele fica na pasta `ChilloutVR\ChilloutVR` dentro de `AppData\LocalLow`.

| Sistema | Pasta |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux com Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` dentro da biblioteca do Steam onde o jogo está instalado |

No Windows, você pode colar `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR` direto na barra de endereços do Explorador de Arquivos ou na janela Executar (Win+R).

Sempre que você inicia o jogo, ele cria um novo `Player.log` e renomeia o anterior para `Player-prev.log`. Pegue o log antes de reiniciar o jogo. Se você já reiniciou uma vez, o log da sessão que interessa está em `Player-prev.log`. Ele se perde na segunda reinicialização.

## Como abrir o log pelo jogo

Abra o menu principal, vá a Settings, selecione a categoria Support e clique em "Open Logs Folder". No Windows, isso abre o Explorador de Arquivos com o `Player.log` já selecionado. Se o arquivo ainda não existir, só a pasta é aberta. No Proton, o botão abre o Explorador do próprio Wine, então é mais rápido abrir a pasta indicada na tabela acima.

## O que o log registra

As primeiras linhas registram a versão do jogo, a branch do Steam e o ID da build em execução, além dos caminhos de dados usados na inicialização. Inclua essas informações ao relatar um problema, pois o comportamento costuma variar entre a branch pública e as branches que você ativa manualmente, como public-nightly.

As linhas registradas pelo próprio jogo incluem a data e a hora e indicam o método que as gerou, como `2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.` As linhas que vêm direto do Unity não trazem data e hora e muitas vezes vêm seguidas de algumas linhas de rastreamento de pilha. Procure primeiro por erros e exceções. Você pode encontrá-los rapidamente pesquisando por `Exception` ou `Error` no arquivo.

Alguns prefixos ajudam a encontrar registros específicos.

| Procure por | O que mostra |
| --- | --- |
| `[AssetFilter]` | A verificação do conteúdo durante o carregamento. Registra o início da filtragem de um avatar, prop ou mundo (`AF0000`), quanto tempo ela levou (`AF0002`), quais componentes o jogo não conseguiu remover (`AF0004`) e as tentativas de recuperar shaders de conteúdo antigo (`AF0010`). |
| `[Lua]` | Saída e erros de scripts Lua, seguidos do caminho do objeto ao qual o script está anexado e do nome do script. |
| `threw` | Uma função do host do WASM lançou uma exceção dentro de um script. Veja [Erros de compilação e depuração](/wasm/errors-and-debugging/) para entender essas linhas. |

As mensagens de `Debug.Log`, `Debug.LogWarning` e `Debug.LogError` dos scripts WASM e de `print` dos scripts Lua vão todas para o mesmo arquivo. Como as mensagens de WASM não têm um prefixo próprio, comece suas mensagens com algo fácil de buscar, como `[Door]`.

## Como compartilhar um log

O log é um arquivo de texto simples. Você pode abri-lo em qualquer editor e anexá-lo direto a um relato de bug ou a uma publicação pedindo ajuda. Antes de postar em público, dê uma olhada no arquivo. Ele pode conter seu nome de usuário, os IDs dos mundos e conteúdos que você carregou e os caminhos da sua pasta de usuário do Windows.

## Log do editor do Unity (builds do CCK) [#the-unity-editor-log-cck-builds]

Os problemas que acontecem enquanto você gera uma build ou envia conteúdo pelo CCK aparecem no Console do Unity. O Unity também registra esses problemas no log do editor, em vez de gravá-los no `Player.log`.

| Sistema | Log do editor |
| --- | --- |
| Windows | `%LOCALAPPDATA%\Unity\Editor\Editor.log` |
| Linux | `~/.config/unity3d/Editor.log` |
| macOS | `~/Library/Logs/Unity/Editor.log` |

Assim como acontece com o log do jogo, o Unity guarda o log anterior na mesma pasta, com o nome `Editor-prev.log`. O log do editor também contém os detalhes de travamentos do editor que o Console não chega a exibir.

## Veja também

No Linux, [ChilloutVR no Linux](/linux/) apresenta soluções para os problemas mais comuns com o Proton. Se você tiver problemas com scripts, [Erros de compilação e depuração](/wasm/errors-and-debugging/) explica os erros de WASM da compilação até a execução no jogo, e a [seção de Lua](/lua/) aborda a criação de scripts em Lua.
