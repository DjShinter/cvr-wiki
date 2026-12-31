---
title: Pipeline de build
description: "O que ocorre em Build & Test ou Build & Upload de scripts WASM: o que a primeira build instala, leitura de erros de build e builds Debug e Release."
tags: [wasm, build]
source: "WasmBuildUtility (Assembly-CSharp-Editor.dll)"
sourceHash: "6bd203f7a9c0"
---

Os scripts são compilados a cada build de mundo, prop ou avatar no CCK, seja pelo botão Build & Test, seja pelo botão Build & Upload no painel de controle do CCK. Esta página explica como a build processa os scripts, o que a primeira build instala, como interpretar as falhas e quais configurações estão disponíveis no CCK Wasm Project Descriptor.

## Etapas da build [#what-happens-when-you-build]

O CCK trabalha com uma cópia do conteúdo, de modo que a cena conserva os scripts e as configurações.

1. O CCK coleta todos os componentes de script do conteúdo, tanto em objetos ativos quanto inativos, além dos scripts listados em Included Scripts no descritor de projeto.
2. Salva os valores de cada script definidos no Inspector (consulte [Serialização](serialization.md)) e redireciona as chamadas de UnityEvent destinadas aos scripts (consulte [Chamadas a scripts por eventos do Unity](unity-events-rewiring.md)).
3. Instala as ferramentas de compilação se estiverem ausentes ou desatualizadas.
4. Compila todos os arquivos de scripts coletados em um único módulo. A barra de progresso exibe "Compiling Wasm" e "Compiling Scripts".
5. Importa o resultado como `Assets/WasmModule.wasm` ("Importing Compiled Wasm Module") e inclui o módulo no pacote do conteúdo.

Se o conteúdo não tem scripts, o CCK pula a compilação. Quando a build é concluída com sucesso, Build & Test inicia o ChilloutVR com o conteúdo local, enquanto Build & Upload prossegue com o envio.

## Primeira build [#the-first-build]

A primeira build em um computador baixa três ferramentas para uma pasta CVRBuildTools. As builds seguintes reutilizam essas ferramentas:

| Pasta | Conteúdo | Origem do download |
| --- | --- | --- |
| `local-dotnet` | .NET SDK 10.0.100-preview.5.25277.114, o compilador | `dot.net` |
| `wasi-sdk` | WASI SDK 25.0, o conjunto de ferramentas de compilação do WebAssembly | `github.com` |
| `CCKWasmModule` | Módulo WASM do CCK 0.0.86, com as APIs do Unity e do CVR usadas na compilação dos scripts | `files.chilloutvr.net` |

No Windows, a pasta fica em `%LOCALAPPDATA%\ChilloutVR\CVRBuildTools` e no Linux, em `~/.local/share/ChilloutVR/CVRBuildTools`. Durante o download, a barra de progresso exibe "Installing .NET SDK", "Installing WASI SDK" e "Installing CCK Wasm Module". A primeira compilação também baixa os pacotes do compilador, incluindo o compilador WebAssembly do feed `dotnet-experimental` da Microsoft em `pkgs.dev.azure.com` e os demais pacotes de `nuget.org`. Por isso, a primeira build demora alguns minutos e exige uma conexão com a internet que permita acessar ambos os servidores. Quando uma atualização do CCK fixa versões mais recentes, a próxima build as baixa novamente. O CCK instala as ferramentas apenas nos editores do Windows e do Linux.

Se uma instalação falhar, o Console exibe `Failed to install .NET SDK 10.0.100-preview.5.25277.114`, `Failed to install WASI SDK 25.0` ou `Failed to install latest CCK Wasm Module`, acompanhado do motivo. Verifique se o editor consegue acessar os servidores anteriores, exclua a pasta da ferramenta cuja instalação falhou dentro de CVRBuildTools e gere a build novamente. Se a primeira compilação falhar durante a restauração dos pacotes, verifique também se o editor consegue acessar `pkgs.dev.azure.com` e `nuget.org`.

## Localização dos erros de compilação [#where-build-errors-appear]

Os erros do compilador aparecem como linhas vermelhas no Console do Unity, uma para cada problema, neste formato:

```text
<project>/Assets/Scripts/Door.cs(12,19): error CS1061: 'Transform' does not contain a definition for 'positon' and no accessible extension method 'positon' accepting a first argument of type 'Transform' could be found [<project>/Library/CCKWasmBuilds/<id>/WasmModule.csproj]
WasmCompilationException: Failed To Compile Wasm. dotnet publish exited with code 1.
```

O trecho anterior a `: error` indica o arquivo, a linha e a coluna, seguidos pelo código e pela mensagem de erro. A build então é interrompida com `WasmCompilationException`, que repete a saída do compilador, e uma caixa de diálogo intitulada "Script Compilation Failed", que exibe apenas "Check logs for more info". Role sempre o Console para cima até localizar as linhas vermelhas. As linhas amarelas de aviso não interrompem a build.

O Unity também compila os scripts, mas usa a API completa do Unity. A compilação WASM usa o módulo WASM do CCK, cuja API é menor. Por isso, um código aceito pelo Unity ainda pode falhar nessa etapa, normalmente com `CS0103` ou `CS0246` devido a um tipo ou membro ausente na sandbox. Alguns erros apontam para arquivos gerados pela build, como `Door.WasmBehaviour.g.cs`. Esses erros decorrem das declarações do script, por exemplo um campo `public readonly` (`CS0192`) ou um método de evento `private` em uma classe base (`CS0122`). A página [Erros do compilador e depuração](errors-and-debugging.md) explica os códigos mais comuns, e o [Validador de scripts](validator.mdx) indica os mesmos erros sem precisar de uma build no Unity.

Se a compilação for concluída com sucesso, mas não for possível importar o módulo, a build é interrompida com `FileNotFoundException: Compiled wasm module Assets/WasmModule.wasm was not found or failed to import.`

## Builds Debug e Release [#debug-and-release-builds]

| Build | Quando é usada | Resultado |
| --- | --- | --- |
| Release | Build & Test e Build & Upload, exceto quando Enable Debugging está ativado | Um módulo menor e mais rápido. O texto das exceções não inclui rastreamento de pilha. |
| Debug | Com Enable Debugging ativado no descritor de projeto e sempre no modo de teste do CCK dentro do editor | Um módulo maior e mais lento. O log de uma exceção emitido pelos scripts lista cada método pelo qual ela passou, com o arquivo e o número da linha, e mostra a instrução em execução naquele ponto. |

Uma build Debug altera um comportamento perceptível nos scripts. Toda exceção lançada dentro de um bloco `try` chega às cláusulas `catch` encapsulada em outra exceção, com a original em `InnerException`. Por isso, uma cláusula com tipo específico, como `catch (FormatException)`, nunca corresponde à exceção em uma build Debug, e a propriedade `Message` da exceção externa não contém a mensagem original. Capture `Exception` e leia `e.GetBaseException()`, que retorna a mesma exceção nos dois tipos de build (consulte [Execução dos scripts](architecture.md#when-your-script-throws)).

Ative Enable Debugging para investigar uma exceção e desative a opção antes do envio.

## Reflexão [#reflection]

O módulo é compilado sem metadados de reflexão para reduzir seu tamanho. Por isso, `Type.GetType`, `GetMethod`, `Activator.CreateInstance` e chamadas semelhantes não funcionam. A opção Enable Reflection do descritor de projeto conserva os metadados, mas aumenta consideravelmente o tamanho do módulo.

## Descritor de projeto [#project-descriptor]

O CCK Wasm Project Descriptor é opcional. Quando precisar de alguma de suas configurações, adicione-o à raiz do conteúdo, o objeto com o CVR World, o CVR Spawnable ou o CVR Avatar, pelo menu Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor. O componente permanece no editor e não é enviado.

| Campo | Função |
| --- | --- |
| Enable Debugging | Compila um módulo Debug (consulte a seção anterior). |
| Enable Reflection | Conserva os metadados de reflexão no módulo. |
| Included Scripts | Arquivos de scripts compilados no módulo mesmo quando não estão presentes em nenhum objeto do conteúdo. Cada entrada tem uma caixa de seleção para desativá-la. |
| Project Defines | Símbolos adicionais de compilação para `#if`, cada um com uma caixa de seleção. |
| External Project Path | Pasta com um projeto C# personalizado para compilar no lugar do projeto gerado (consulte a seção seguinte). |

Use Included Scripts para classes auxiliares que não são componentes. Na build atual do jogo, adicionar classes de scripts personalizadas em tempo de execução com `AddComponent<T>()` lança uma exceção. Adicione esses scripts diretamente aos objetos. Para acrescentar scripts rapidamente, selecione-os na janela Project e use Assets > ChilloutVR > Add To Wasm Project Descriptor. Em seguida, selecione o conteúdo. O CCK adiciona o descritor caso esteja ausente.

Os símbolos de Project Defines são ajustados para conter apenas letras, dígitos e sublinhados. Comece cada símbolo com uma letra ou um sublinhado. Quando o CCK atual precisa remover caracteres do início, ele também corta a mesma quantidade de caracteres do final. Os símbolos de tipo de conteúdo que a build acrescenta automaticamente estão em [Símbolos de compilação](authoring.md#compile-defines).

## Caminho do projeto externo [#external-project-path]

Configure External Project Path para usar pacotes NuGet ou uma estrutura de projeto personalizada. O CCK passa a executar `dotnet publish` nessa pasta, sem gerar um projeto. Os scripts da cena não são adicionados a esse projeto. A restauração usa as configurações de NuGet do projeto, além dos dois feeds acrescentados por `WasmModule.props`, `nuget.org` e o feed `dotnet-experimental` em `pkgs.dev.azure.com`. Antes de cada build, o CCK grava `UnityEventRegister.cs` na pasta e, ao final, espera encontrar o módulo em `Assets/WasmModule.wasm` no projeto do Unity.

O projeto precisa, portanto, importar o arquivo `WasmModule.props` do módulo WASM do CCK, manter o nome de assembly `WasmModule`, definir `WasmOutputPath` com a pasta `Assets` do projeto do Unity, definir o símbolo correspondente ao tipo de conteúdo e compilar `UnityEventRegister.cs` com exatamente as classes de scripts usadas pelo conteúdo. A build numera as classes de scripts pelo nome. Por isso, incluir no projeto uma classe `WasmBehaviour` adicional que o conteúdo não usa faz o jogo criar os scripts errados.

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <WasmOutputPath>{your Unity project}/Assets/</WasmOutputPath>
    <DefineConstants>CVR_SCRIPTING_CONTEXT_WORLD</DefineConstants>
  </PropertyGroup>
  <ItemGroup>
    <Compile Include="{your Unity project}/Assets/Scripts/World/*.cs" />
    <PackageReference Include="{package}" Version="{version}" />
  </ItemGroup>
  <Import Project="{CVRBuildTools}/CCKWasmModule/WasmModule.props" />
</Project>
```

O botão Generate Project solicita uma pasta e grava nela um arquivo `WasmModule.csproj` inicial, com o caminho de saída e a importação já configurados, reflexão ativada, sem símbolo de tipo de conteúdo e sem lista de scripts. Um projeto sem lista de scripts compila todos os arquivos `.cs` da pasta, incluindo `UnityEventRegister.cs`.

## Verbose Wasm Build [#verbose-wasm-build]

A aba Settings do painel de controle do CCK tem a opção Verbose Wasm Build. Quando ativada, cada linha emitida pelo compilador aparece no Console, e o compilador grava um log binário da build (`msbuild.binlog`) na pasta do projeto. O projeto gerado fica em `Library/CCKWasmBuilds/`, dentro do projeto do Unity, em uma pasta cujo nome é um ID que o CCK atribui a cada conteúdo.

## Arquivos gerados pela build [#build-output]

| Arquivo | Observações |
| --- | --- |
| `Assets/WasmModule.wasm` | O módulo da última build de conteúdo. Cada build sobrescreve o arquivo, portanto não o edite nem o mantenha no controle de versão. |
| `Library/CCKWasmBuilds/<id>/WasmModule.csproj` | O projeto gerado. Só é regravado quando seu conteúdo muda. |
| `Library/CCKWasmBuilds/<id>/UnityEventRegister.cs` | Gerado a partir dos campos UnityEvent dos scripts. Só é regravado quando muda. |

## Tópicos relacionados [#related]

[Criação de scripts](authoring.md) aborda a escrita dos scripts, [Erros do compilador e depuração](errors-and-debugging.md) apresenta cada código de erro e o log do jogo, e [Solução de problemas](troubleshooting.md) explica os problemas mais comuns da primeira build.
