---
title: "Logs do jogo"
description: "Onde o ChilloutVR grava o log, como abri-lo pelo jogo, quais informações ele contém e onde encontrar o log do editor do Unity para builds do CCK."
tags: [logs, troubleshooting, support]
source: "ABI_RC.Core.InteractionSystem.ViewManager (Assembly-CSharp.dll)"
sourceHash: "cd1138ff0de6"
---

Quando um avatar aparece bloqueado, um mundo não carrega ou um script apresenta um comportamento inesperado, a causa geralmente está registrada no log do jogo. O ChilloutVR grava tudo no log padrão de execução do Unity, o `Player.log`, que costuma ser o primeiro arquivo solicitado por quem oferece suporte.

## Localização do log [#where-the-log-is]

O jogo grava o `Player.log` no caminho de dados persistentes do Unity, que no ChilloutVR corresponde à pasta `ChilloutVR\ChilloutVR` dentro de `AppData\LocalLow`.

| Sistema | Pasta |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux com Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` na biblioteca do Steam onde o jogo está instalado |

No Windows, cole `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR` na barra de endereços do Explorador de Arquivos ou na janela Executar (Win+R).

A cada inicialização, o jogo cria um novo `Player.log` e renomeia o anterior para `Player-prev.log`. Copie o log antes de reiniciar o jogo. Se o jogo já foi reiniciado uma vez, o registro da sessão em questão estará em `Player-prev.log`. Após a segunda reinicialização, esse registro se perde.

## Abertura pelo jogo [#opening-it-from-the-game]

Abra o menu principal, acesse Settings, selecione a categoria Support e pressione "Open Logs Folder". No Windows, o Explorador de Arquivos abre com o `Player.log` selecionado, ou apenas com a pasta aberta se o arquivo ainda não existir. O botão inicia o Explorador do próprio Wine no Proton, por isso é mais rápido abrir a pasta da tabela anterior pelo gerenciador de arquivos do sistema.

## Conteúdo do log [#what-is-in-it]

As primeiras linhas registram a versão do jogo, a branch do Steam, o ID da build em execução e os caminhos de dados usados na inicialização. Inclua essas informações ao relatar um problema, pois o comportamento costuma variar entre a branch pública e as branches de adesão opcional, como public-nightly.

Os registros gerados pelo próprio jogo incluem a data, a hora e o método responsável pela mensagem, como em `2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.` As mensagens emitidas diretamente pelo Unity não contêm data nem hora e muitas vezes vêm acompanhadas de algumas linhas de rastreamento de pilha. Comece pelos erros e pelas exceções. Busque `Exception` ou `Error` no arquivo para localizá-los rapidamente.

Alguns prefixos facilitam a busca por informações específicas.

| Termo de busca | Informação no log |
| --- | --- |
| `[AssetFilter]` | Verificação do conteúdo durante o carregamento, com o início da filtragem de um avatar, prop ou mundo (`AF0000`), o tempo gasto (`AF0002`) e os componentes que o jogo não conseguiu remover (`AF0004`). |
| `[Lua]` | Saída e erros de scripts Lua, seguidos do caminho do objeto ao qual o script está associado e do nome do script. |
| `threw` | Uma função do host do WASM lançou uma exceção dentro de um script. A página [Erros de compilação e depuração](/wasm/errors-and-debugging/) explica esses registros. |

As chamadas a `Debug.Log`, `Debug.LogWarning` e `Debug.LogError` em scripts WASM e a `print` em scripts Lua gravam mensagens no mesmo arquivo. Como as mensagens do WASM não têm tag própria, inicie-as com um prefixo fácil de buscar, como `[Door]`.

## Compartilhamento do log [#sharing-a-log]

O log é um arquivo de texto simples que pode ser aberto em qualquer editor e anexado diretamente a um relato de erro ou a uma publicação de suporte. Revise o arquivo antes de publicá-lo em um local público, pois ele pode conter o nome de usuário, os IDs dos mundos e dos conteúdos carregados e os caminhos da pasta de usuário do Windows.

## Log do editor do Unity (builds do CCK) [#the-unity-editor-log-cck-builds]

Os problemas durante a geração de builds ou o envio de conteúdo pelo CCK não aparecem no `Player.log`. Eles aparecem no Console do Unity e também ficam registrados no log do editor.

| Sistema | Log do editor |
| --- | --- |
| Windows | `%LOCALAPPDATA%\Unity\Editor\Editor.log` |
| Linux | `~/.config/unity3d/Editor.log` |
| macOS | `~/Library/Logs/Unity/Editor.log` |

Assim como no log do jogo, o Unity guarda o registro da sessão anterior na mesma pasta com o nome `Editor-prev.log`. O log do editor também contém os detalhes de falhas que encerram o editor antes que o Console consiga exibi-los.

## Tópicos relacionados [#related]

A página [ChilloutVR no Linux](/linux/) reúne soluções para problemas comuns com o Proton. Para investigar problemas com scripts, consulte [Erros de compilação e depuração](/wasm/errors-and-debugging/), que aborda erros de WASM desde a build até a execução no jogo, e a [seção de Lua](/lua/), dedicada à criação de scripts Lua.
