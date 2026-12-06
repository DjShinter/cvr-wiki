---
title: "Primeiros passos com Lua"
description: "Configuração de um projeto do CCK para editar scripts Lua do ChilloutVR no VSCode com a extensão LuaLS."
tags: [lua, setup, vscode]
source: "ABI.CCK.Scripting.LuaMenuItems (Assembly-CSharp-Editor.dll)"
sourceHash: "84d9b465fa2f"
---

Os scripts Lua do ChilloutVR são arquivos de texto simples, e o CCK oferece suporte à edição no VSCode com a extensão `sumneko.lua` (LuaLS). Instale o editor e a extensão e, no Unity, selecione *ChilloutVR CCK* > *Scripting* > *Set Up VSCode* uma vez por projeto.

## Instalação das ferramentas [#install-the-tools]

1. Use um projeto do CCK que já esteja funcionando no Unity.
2. Instale o [Visual Studio Code](https://code.visualstudio.com/) com a extensão [sumneko.lua](https://marketplace.visualstudio.com/items?itemName=sumneko.lua).

## Configuração do projeto [#configure-the-project]

Basta configurar cada projeto uma vez.

1. Feche todas as janelas do VSCode, pois o editor pode sobrescrever o arquivo de configurações enquanto o mantiver aberto.
2. No editor do Unity, selecione *ChilloutVR CCK* > *Scripting* > *Set Up VSCode*.

A opção adiciona a pasta `LuaStubs/Common` do CCK a `Lua.workspace.library` no arquivo `.vscode/settings.json` do projeto. Para remover a entrada, selecione a mesma opção novamente. Uma marca de seleção no menu indica que o projeto está configurado. Ao concluir a configuração, o CCK oferece a opção de abrir a página da extensão e a documentação de Lua.

:::note
No CCK 4.0.2 Preview.3, a pasta `LuaStubs/Common` contém apenas o arquivo `config.json` e a pasta vazia `library`. Assim, o LuaLS encontra a pasta, mas recebe poucas definições da API ou nenhuma. Para consultar os recursos disponíveis na API, use a [Referência da API](/lua/api/) e o [Catálogo de bindings](/lua/api/bindings/).
:::

## Abertura da pasta do projeto [#open-the-project-not-the-file]

Abra no VSCode a pasta do projeto que contém `Assets`, pois é nela que o LuaLS lê as configurações do espaço de trabalho. O preenchimento automático e a análise estática dependem dessas configurações e ficam indisponíveis quando o editor abre somente arquivos `*.lua` avulsos.

## Criação de um script [#create-a-script]

Na janela Project, clique com o botão direito em uma pasta e selecione *Create* > *CVR Lua Script*. O CCK cria o arquivo a partir de um modelo que contém as funções `Start()` e `Update()` vazias. Em seguida, prossiga para o tutorial [Olá, mundo em Lua](/lua/hello-world/).
