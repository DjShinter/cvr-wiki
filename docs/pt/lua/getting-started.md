---
title: "Primeiros passos com Lua"
description: "Configuração de um projeto do CCK para editar scripts Lua do ChilloutVR com VSCode e a extensão LuaLS e criação do primeiro asset de script."
tags: [lua, setup, vscode]
source: "ABI.CCK.Scripting.LuaMenuItems (Assembly-CSharp-Editor.dll)"
sourceHash: "9325510391c0"
---

Os scripts Lua do ChilloutVR são arquivos de texto simples editados fora do Unity. O editor compatível com o CCK é o VSCode com a extensão `sumneko.lua` (LuaLS). Instale os dois e, no Unity, selecione *ChilloutVR CCK* > *Scripting* > *Set Up VSCode* uma vez por projeto.

## Instalação das ferramentas [#install-the-tools]

É necessário ter um projeto do CCK funcional no Unity e o [Visual Studio Code](https://code.visualstudio.com/) com a extensão [sumneko.lua](https://marketplace.visualstudio.com/items?itemName=sumneko.lua).

Para testar scripts no jogo, também é necessário usar a branch public-scripting ou public-nightly do Steam, pois a branch padrão não executa scripts.

## Configuração do projeto [#configure-the-project]

Essa configuração só precisa ser feita uma vez por projeto.

1. Feche todas as janelas do VSCode, pois o editor pode sobrescrever o arquivo de configurações enquanto estiver com ele aberto.
2. No editor do Unity, selecione *ChilloutVR CCK* > *Scripting* > *Set Up VSCode*.

A opção acrescenta a pasta `LuaStubs/Common` do CCK a `Lua.workspace.library` no arquivo `.vscode/settings.json` do projeto. A opção alterna o estado da configuração. Selecioná-la novamente remove a entrada, e uma marca de seleção no menu indica que o projeto está configurado. Depois da configuração, o CCK oferece a possibilidade de abrir a página da extensão e a documentação de Lua.

:::note
No CCK 4.0.3 Preview.2, a pasta `LuaStubs/Common` vem apenas com o arquivo `config.json` e a pasta vazia `library`. O LuaLS tem acesso à pasta, mas não recebe as definições da API, de modo que o preenchimento automático desconhece a API do jogo. Para consultar a API disponível, use a [Referência da API](/lua/api/) e o [Catálogo de bindings](/lua/api/bindings/).
:::

## Abertura da pasta do projeto [#open-the-project-not-the-file]

Abra no VSCode a pasta do projeto (a pasta que contém `Assets`), em vez de abrir arquivos `*.lua` avulsos. O LuaLS lê as configurações do espaço de trabalho nessa pasta. Sem elas, o preenchimento automático e a análise estática não funcionam.

## Criação de um script [#create-a-script]

Na janela Project, clique com o botão direito em uma pasta e selecione *Create* > *CVR Lua Script*. O CCK cria um arquivo chamado `NewLuaScript.lua`, até que ele seja renomeado, a partir de um modelo com as funções `Start()` e `Update()` vazias. Arraste o arquivo para o campo Script Asset de um componente `CVR Lua ClientBehaviour`. O campo só aceita arquivos `.lua`.

Ao importar o arquivo, o Unity armazena o texto do script no asset, e é esse texto armazenado que segue no envio do conteúdo. Depois de editar um script no VSCode, volte ao Unity para que ele importe a alteração antes de gerar a build. O Inspector do componente exibe o texto atual do script, o que permite conferir rapidamente se a alteração foi importada.

Em seguida, prossiga para [Olá, mundo em Lua](/lua/hello-world/).
