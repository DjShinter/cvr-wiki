---
title: "Logs do jogo"
description: "Localização e conteúdo do log do ChilloutVR, acesso pelo menu do jogo e localização do log do editor do Unity para builds do CCK."
tags: [logs, troubleshooting, support]
source: "ABI_RC.Core.InteractionSystem.ViewManager (Assembly-CSharp.dll)"
sourceHash: "b2193578d8d3"
---

O log do jogo costuma esclarecer por que um avatar aparece bloqueado, um mundo não carrega ou um script se comporta de maneira inesperada. Como o ChilloutVR registra tudo no log padrão do Unity para o jogo, o `Player.log` é o primeiro arquivo que se pede ao investigar o problema.

## Localização do log [#where-the-log-is]

O jogo grava o `Player.log` no local que o Unity reserva para os dados persistentes. No caso do ChilloutVR, esse local é a pasta `ChilloutVR\ChilloutVR`, dentro de `AppData\LocalLow`.

| Sistema | Pasta |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux com Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` na biblioteca do Steam em que o jogo está instalado |

Para abrir a pasta no Windows, cole `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR` diretamente na barra de endereços do Explorador de Arquivos ou na janela Executar (Win+R).

A cada inicialização, o jogo cria um novo `Player.log` e renomeia o anterior para `Player-prev.log`. Copie o log antes de reiniciar o jogo. Após uma reinicialização, o registro da sessão em questão ainda está em `Player-prev.log`, mas se perde na segunda.

## Abertura do log pelo jogo [#opening-it-from-the-game]

No menu principal, abra Settings, selecione a categoria Support e clique em "Open Logs Folder". No Windows, o botão abre o Explorador de Arquivos com `Player.log` já selecionado ou abre apenas a pasta, caso o arquivo ainda não exista. Com o Proton, o botão abre o Explorador do Wine em vez do gerenciador de arquivos do sistema, por isso é mais rápido abrir a pasta indicada na tabela acima.

## Conteúdo do log [#what-is-in-it]

As primeiras linhas identificam a versão do jogo, a branch do Steam e o ID da build em execução, além dos caminhos de dados usados na inicialização. Inclua essas informações ao relatar um problema, pois o comportamento do jogo costuma variar entre a branch pública e as branches que exigem ativação, como public-nightly.

Nas linhas que o próprio jogo grava, aparecem a data, a hora e o método responsável pelo registro, como em `2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.` Já os registros que vêm diretamente do Unity não trazem data nem hora e costumam vir acompanhados de algumas linhas de rastreamento de pilha. Comece pelos erros e pelas exceções, que podem ser localizados rapidamente com uma busca por `Exception` ou `Error` no arquivo.

Para encontrar registros específicos, busque prefixos como os da tabela.

| Termo de busca | Informação no log |
| --- | --- |
| `[AssetFilter]` | Verificação do conteúdo durante o carregamento, com o início da filtragem de um avatar, prop ou mundo (`AF0000`), o tempo gasto na filtragem (`AF0002`), os componentes que o jogo não conseguiu remover (`AF0004`) e as tentativas de recuperar shaders de conteúdo legado (`AF0010`). |
| `[Lua]` | Saída e erros de scripts Lua, seguidos do caminho do objeto ao qual o script está associado e do nome do script. |
| `threw` | Exceção lançada por uma função do host do WASM durante a execução de um script. A página [Erros de compilação e depuração](/wasm/errors-and-debugging/) explica como interpretar esses registros. |

As chamadas a `Debug.Log`, `Debug.LogWarning` e `Debug.LogError` em scripts WASM e a `print` em scripts Lua registram mensagens no mesmo arquivo. Como o log não identifica as mensagens de WASM com um prefixo próprio, acrescente ao início de cada mensagem um prefixo fácil de buscar, como `[Door]`.

## Compartilhamento do log [#sharing-a-log]

Por ser um arquivo de texto simples, o log pode ser aberto em qualquer editor de texto e anexado diretamente a um relato de erro ou a um pedido de suporte. Revise o conteúdo antes de publicar o arquivo, pois ele pode incluir o nome de usuário, os IDs dos mundos e dos conteúdos carregados e os caminhos da pasta de usuário do Windows.

## Log do editor do Unity (builds do CCK) [#the-unity-editor-log-cck-builds]

O Unity exibe no Console e registra no log do editor os problemas que ocorrem durante a geração de builds ou o envio de conteúdo pelo CCK. O `Player.log` não contém esses registros.

| Sistema | Log do editor |
| --- | --- |
| Windows | `%LOCALAPPDATA%\Unity\Editor\Editor.log` |
| Linux | `~/.config/unity3d/Editor.log` |
| macOS | `~/Library/Logs/Unity/Editor.log` |

Assim como no log do jogo, o Unity guarda o registro da sessão anterior na mesma pasta, com o nome `Editor-prev.log`. Se o editor fechar inesperadamente, o log também registra os detalhes da falha que o Console não chega a exibir.

## Tópicos relacionados [#related]

A página [ChilloutVR no Linux](/linux/) reúne soluções para os problemas mais comuns com o Proton. Para investigar problemas com scripts, consulte [Erros de compilação e depuração](/wasm/errors-and-debugging/), que aborda erros de WASM desde a build até a execução no jogo, e a [seção de Lua](/lua/), dedicada à criação de scripts em Lua.
