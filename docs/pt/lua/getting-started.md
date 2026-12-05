---
title: "Primeiros passos com Lua"
description: "Configure um projeto do CCK para editar scripts Lua do ChilloutVR no VSCode com a extensão LuaLS."
tags: [lua, setup, vscode]
source: "ABI.CCK.Scripting.LuaMenuItems (Assembly-CSharp-Editor.dll)"
sourceHash: "84d9b465fa2f"
---

Os scripts Lua do ChilloutVR são arquivos de texto simples. O editor compatível com o CCK é o VSCode com a extensão `sumneko.lua` (LuaLS). Instale o VSCode e a extensão. Depois, no Unity, execute *ChilloutVR CCK* > *Scripting* > *Set Up VSCode* uma vez por projeto.

## Instale as ferramentas

1. Tenha um projeto do CCK funcionando no Unity.
2. Instale o [Visual Studio Code](https://code.visualstudio.com/) e a extensão [sumneko.lua](https://marketplace.visualstudio.com/items?itemName=sumneko.lua).

## Configure o projeto

Você só precisa fazer isso uma vez por projeto.

1. Feche todas as janelas do VSCode. Se o arquivo de configurações estiver aberto, o VSCode pode sobrescrevê-lo.
2. No editor do Unity, execute *ChilloutVR CCK* > *Scripting* > *Set Up VSCode*.

Essa opção adiciona a pasta `LuaStubs/Common` do CCK a `Lua.workspace.library` em `.vscode/settings.json`, dentro do projeto. Execute a opção novamente para remover a entrada. Enquanto o projeto estiver configurado, a opção aparece marcada no menu. Depois da configuração, o CCK oferece a opção de abrir a página da extensão e a documentação de Lua.

:::note
No CCK 4.0.2 Preview.3, a pasta `LuaStubs/Common` vem apenas com o arquivo `config.json` e uma pasta `library` vazia. O LuaLS encontra a pasta, mas recebe poucas ou nenhuma definição da API. Para saber o que a API oferece, consulte a [Referência da API](/lua/api/) e o [Catálogo de bindings](/lua/api/bindings/).
:::

## Abra a pasta do projeto

Abra a pasta do projeto (a pasta que contém `Assets`) no VSCode. O LuaLS lê as configurações do espaço de trabalho nessa pasta. Se você abrir só arquivos `*.lua` avulsos, o LuaLS não encontra essas configurações e o preenchimento automático e a análise estática não funcionam.

## Crie um script

Clique com o botão direito em uma pasta na janela Project e selecione *Create* > *CVR Lua Script*. O arquivo novo usa o modelo do CCK, com as funções `Start()` e `Update()` vazias. Continue em [Seu primeiro script](/lua/hello-world/).
