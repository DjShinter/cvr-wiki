---
title: Pipeline de build
description: Como o CCK transforma seus scripts C# em um módulo .wasm com o NativeAOT do .NET 10 preview, o WASI SDK 25 e o módulo WASM 0.0.86 do CCK.
tags: [wasm, build]
source: "WasmBuildUtility (Assembly-CSharp-Editor.dll)"
sourceHash: "89994f09ee9f"
---

Sempre que você gera uma build de um avatar, prop ou mundo com o CCK, `WasmBuildProcessor` reúne cada `WasmBehaviour` e todos os scripts em `CCKWasmProjectDescriptor.includedScripts`, gera um `WasmModule.csproj` e executa `dotnet publish` nesse projeto. O arquivo `Assets/WasmModule.wasm` resultante fica no `WasmVMAnchor` da raiz. Na primeira vez em que o CCK precisa das ferramentas de compilação (.NET 10 preview SDK, WASI SDK 25 e módulo WASM 0.0.86 do CCK), ele as baixa em `ChilloutVR/CVRBuildTools/`, dentro da pasta de dados locais de aplicativos.

## Versões fixadas das ferramentas

As versões são constantes em `WasmBuildUtility`.

```csharp
private const string DotnetVersion          = "10.0.100-preview.5.25277.114";
private const string WasiVersion            = "25.0";
private const string CCKWasmModuleVersion   = "0.0.86";
```

| Ferramenta | Função |
|------|------|
| .NET SDK 10.0.100-preview | Compilador NativeAOT (ILC) com destino a WASI/WASM. |
| WASI SDK 25.0 | Conjunto de ferramentas de compilação `clang`/`wasm-ld`. |
| Módulo WASM 0.0.86 do CCK (CCK 4.0.3-Preview.2-WASM) | `WasmModule.props` e os assemblies adaptadores usados na compilação dos seus scripts. |

## Local de instalação das ferramentas

As ferramentas ficam em `ChilloutVR/CVRBuildTools/`, dentro de `Environment.SpecialFolder.LocalApplicationData`, que no Windows corresponde a `%LOCALAPPDATA%`.

```text
CVRBuildTools
  local-dotnet       dotnet SDK 10 preview
  wasi-sdk           clang and sysroot, version pinned in .version
  CCKWasmModule      WasmModule.props and shim assemblies, version pinned in .version
```

As funções `EnsureDotnetInstalled`, `EnsureWasiInstalled` e `EnsureCCKWasmModuleInstalled` em `WasmBuildUtility` verificam a versão instalada e baixam a versão fixada se houver diferença. O .NET SDK vem do script oficial `dotnet-install.ps1` ou `dotnet-install.sh` (x64). O WASI SDK vem das versões publicadas em `github.com/WebAssembly/wasi-sdk` e o módulo WASM do CCK vem de `files.chilloutvr.net/wasm_module/` no arquivo `release-0.0.86.zip`. Se você ativar a preferência `UseDevWasmModule` no editor, o CCK pula o download do módulo e o csproj importa `CCKWasmModule-dev`.

## csproj gerado

No fluxo padrão, com `externalProjectPath` vazio, `WasmBuildUtility.GenerateCsproj` grava este arquivo de projeto.

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <WasmOutputPath>{Unity Application.dataPath}/</WasmOutputPath>
    <DefineConstants>CVR_SCRIPTING_CONTEXT_{AVATAR|PROP|WORLD};{custom defines}</DefineConstants>
    <!-- Added only if enableReflection == false on the descriptor: -->
    <IlcDisableReflection>true</IlcDisableReflection>
  </PropertyGroup>

  <ItemGroup>
    <Compile Include="{absolute path 1}" />
    <Compile Include="{absolute path 2}" />
    <!-- ... one line per script path collected ... -->
  </ItemGroup>

  <Import Project="{CVRBuildTools/CCKWasmModule[-dev]}/WasmModule.props" />
</Project>
```

A maior parte da configuração vem da importação de `WasmModule.props`. O arquivo define o framework e o RID de destino para WASI/WASM, os assemblies adaptadores para os tipos do Unity e a API exposta pelo CVR, as opções do ILC e o caminho de saída `{WasmOutputPath}WasmModule.wasm`.

## Coleta de scripts

`WasmBuildProcessor.BuildScripts` roda em `OnPreProcess{Avatar|Spawnable|World}` e segue estas etapas.

1. Percorre todos os componentes `WasmBehaviour` da hierarquia atual. Adiciona o caminho do `MonoScript` de origem à lista de arquivos a compilar e usa `CCKCommonTools.AddComponentInPlace` para colocar um `WasmRuntimeBehaviour` no lugar de cada componente, copiando `enabled` e os dados serializados dos campos. Remove o original depois de remapear as referências e os UnityEvents.
2. Percorre `CCKWasmProjectDescriptor.includedScripts` e adiciona o caminho do arquivo de cada `MonoScript`, ignorando tipos abstratos e tipos que não herdam de `WasmBehaviour`.
3. Usa reflexão para examinar cada tipo encontrado. Para cada sinalizador do enum `UnityEvents`, `ScanForUnityEvents` procura um método com o mesmo nome e, se o encontrar, ativa o bit correspondente. `ScanForGameEvents` faz o mesmo para `GameEvents`. O resultado fica em `WasmBehaviourInfo { behaviourId, definedEvents, definedGameEvents }`.
4. Ordena as classes por `WasmBuildUtility.GetHash` (FNV-1a aplicado ao nome da classe) e atribui índices a partir de 0. Esse índice é o `behaviourId`.
5. Gera `UnityEventRegister.cs` a partir de `UnityEventSerializationContext` e coloca o arquivo ao lado do csproj. O arquivo registra todos os listeners persistentes de eventos encontrados na cena.
6. Executa `dotnet publish -c Release`, ou usa `-c Debug` durante a depuração ou no Play Mode. Para o projeto gerado, acrescenta `--source https://api.nuget.org/v3/index.json`. Lê a saída padrão e a saída de erro padrão linha por linha e registra as mensagens com `Debug.LogWarning` (linhas com `: warning `), `Debug.LogError` (linhas com `: error `) ou, com o log detalhado da build ativado, `Debug.Log` para as demais linhas. Uma linha de erro ou um código de saída diferente de zero faz a build falhar com `WasmCompilationException`.
7. Importa o arquivo `Assets/WasmModule.wasm` gerado. A build lança `FileNotFoundException` se o arquivo estiver ausente ou se a importação falhar. Adiciona um `WasmVMAnchor` à raiz se ainda não houver um e define `moduleAsset`, `behaviourInfos`, a união de todos os `definedGameEvents` e `bindingVersion` (`WasmBuildProcessor.CurrentBindingInterfaceVersion`, atualmente `1`).

Se nenhum caminho de script for coletado, o processador para antes da compilação e o conteúdo sai sem módulo.

## Pasta do projeto

Sem um projeto externo, o projeto gerado fica em `Library/CCKWasmBuilds/{localEditorIdentifier}/`, dentro do seu projeto do Unity. O CCK só regrava o csproj e `UnityEventRegister.cs` quando o conteúdo deles muda, o que permite builds incrementais.

## Módulos de props e avatares

O processo de build é o mesmo para todos os tipos de conteúdo, com exceção do símbolo do pré-processador `CVR_SCRIPTING_CONTEXT_*`. A diferença aparece no carregamento. Os módulos de mundos usam o linker de mundos, e os de props e avatares usam o linker de props. Um módulo de prop ou avatar que chama APIs exclusivas de mundos ainda compila e carrega normalmente. Essas chamadas ficam sem efeito. A [seção sobre os dois linkers em Arquitetura](architecture.md#two-linkers-world-and-prop) explica o motivo.

## Caminho do projeto externo

Se você definir `CCKWasmProjectDescriptor.externalProjectPath`, o pipeline pula a geração do csproj e executa `dotnet publish` no seu projeto. Use essa opção se você quiser incluir pacotes NuGet (adicione as linhas `<PackageReference>`), organizar as pastas do seu jeito ou usar o projeto do módulo WASM com ferramentas que não dependem do Unity. O CCK publica seu projeto sem o argumento `--source`, então a restauração usa as fontes de pacotes configuradas no seu NuGet. O projeto gerado sempre restaura os pacotes de nuget.org.

Antes de iniciar `dotnet`, o CCK remove a variável `MSBuildSDKsPath` do ambiente que o processo herda do editor. Assim, um caminho de SDK definido em outro lugar da sua máquina não redireciona a build.

## Debug e Release

| Configuração | Quando | Comando | Resultado |
|---------------|------|---------|--------|
| Release | `enableDebugging == false`, fora do Play Mode | `dotnet publish -c Release` | `.wasm` menor e mais rápido, sem informações de depuração. |
| Debug | `enableDebugging == true` ou no Play Mode | `dotnet publish -c Debug` | `.wasm` maior, com seções DWARF. A opção `WithDebugInfo(true)` do Wasmtime na configuração de `WasmManager` permite usar os rastreamentos de pilha. |

`CCKEditorPrefs.WasmVerboseBuild` acrescenta `-bl` (log binário) ao comando de publicação e registra cada linha da saída com `Debug.Log`.

## Reflexão

Por padrão, o csproj define `<IlcDisableReflection>true</IlcDisableReflection>`, que instrui o ILC a remover as tabelas de metadados de reflexão. O módulo fica pequeno, mas qualquer trecho de código que use reflexão sobre tipos deixa de funcionar. Se você ativar `CCKWasmProjectDescriptor.enableReflection`, o CCK remove essa propriedade e publica um módulo com suporte completo a reflexão, em um arquivo bem maior.

## Redirecionamento de eventos do Unity

Durante `BuildScripts`, o processador também examina todas as instâncias de `SerializedProperty` do tipo `PersistentCall`, que guardam os dados serializados dos manipuladores de eventos do Unity. Se uma delas apontar para uma instância de `WasmBehaviour`, o processador redireciona a chamada para o `WasmRuntimeBehaviour` que a substituiu e passa o nome do método como string. Veja [Redirecionamento de eventos do Unity](unity-events-rewiring.md) para mais detalhes.

## Saída

| Saída | Descrição |
|--------|-------------|
| `Assets/WasmModule.wasm` | Binário do módulo. Cada build gera o arquivo de novo. Evite incluí-lo em commits ou editá-lo à mão. |
| `WasmVMAnchor` no GameObject raiz | Aponta para o módulo em tempo de execução e guarda os metadados dos comportamentos. |
| `{projectDirectory}/UnityEventRegister.cs` | É regravado quando seu conteúdo muda e registra os listeners persistentes de UnityEvent. |
| `{projectDirectory}/WasmModule.csproj` | É regravado quando seu conteúdo muda. |

## Problemas comuns

Se a build ficar parada em 50 %, geralmente é porque o CCK está instalando o .NET SDK ou o WASI SDK pela primeira vez. Confira o texto da barra de progresso. Se aparecer "Installing .NET SDK", ainda há um download em andamento.

Se você encontrar `error CS0103` nas classes de `WasmModule`, lembre que o csproj compila com `Microsoft.NET.Sdk` em vez do compilador do Unity. Tipos como `UnityEngine.Object` vêm dos assemblies adaptadores de `WasmModule.props`. Se os namespaces do código divergirem dos que o adaptador expõe, a compilação falha nessa etapa mesmo que tenha funcionado no editor do Unity.

Alguns bindings ainda lançam `NotImplementedException`, como `Player.SetOriginPosition`. A página [Funções do host do CVR](api/cvr-bindings.md) lista esses casos. Se uma chamada compila, mas fica sem efeito em um prop ou avatar, ela é exclusiva de mundos. Você pode conferir isso em [Bindings disponíveis](api/bindings-surface.mdx).

## Veja também

Veja [Criação de scripts](authoring.md) para saber como escrever os scripts, [Ciclo de vida em tempo de execução](runtime-lifecycle.md) para entender o que o módulo faz após a compilação e [Limites](limits.md) para ver o que acontece quando uma chamada demora demais.
