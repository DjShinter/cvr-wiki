---
title: Pipeline de build
description: Como o CCK compila scripts C# em um módulo .wasm com o NativeAOT da prévia do .NET 10, o WASI SDK 25 e o módulo WASM 0.0.86 do CCK.
tags: [wasm, build]
source: "WasmBuildUtility (Assembly-CSharp-Editor.dll)"
sourceHash: "89994f09ee9f"
---

A cada build de avatar, prop ou mundo no CCK, `WasmBuildProcessor` reúne todos os componentes `WasmBehaviour` e os scripts listados em `CCKWasmProjectDescriptor.includedScripts`, gera o projeto `WasmModule.csproj` e executa `dotnet publish` nesse projeto. O CCK armazena o arquivo `Assets/WasmModule.wasm` resultante no `WasmVMAnchor` do GameObject raiz. Na primeira vez em que precisa das ferramentas de compilação (SDK da prévia do .NET 10, WASI SDK 25 e módulo WASM 0.0.86 do CCK), o CCK as baixa para `ChilloutVR/CVRBuildTools/`, na pasta de dados locais de aplicativos.

## Versões fixadas das ferramentas [#pinned-tool-versions]

As constantes de `WasmBuildUtility` fixam as versões usadas na build.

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

## Local de instalação das ferramentas [#tool-install-location]

O CCK instala as ferramentas em `ChilloutVR/CVRBuildTools/`, na pasta de dados locais de aplicativos indicada por `Environment.SpecialFolder.LocalApplicationData`, que no Windows corresponde a `%LOCALAPPDATA%`.

```text
CVRBuildTools
  local-dotnet       dotnet SDK 10 preview
  wasi-sdk           clang and sysroot, version pinned in .version
  CCKWasmModule      WasmModule.props and shim assemblies, version pinned in .version
```

Em `EnsureDotnetInstalled`, `EnsureWasiInstalled` e `EnsureCCKWasmModuleInstalled`, `WasmBuildUtility` verifica a versão instalada de cada ferramenta e baixa a versão fixada se houver diferença. O CCK obtém o .NET SDK pelo script oficial `dotnet-install.ps1` ou `dotnet-install.sh` (x64) e baixa o WASI SDK entre as versões publicadas em `github.com/WebAssembly/wasi-sdk`. Para instalar o módulo WASM, o CCK baixa de `files.chilloutvr.net/wasm_module/` o arquivo `release-0.0.86.zip`. Com a preferência `UseDevWasmModule` ativada no editor, o CCK dispensa o download do módulo e o arquivo csproj passa a importar `CCKWasmModule-dev`.

## Arquivo csproj gerado [#generated-csproj]

No fluxo padrão, quando `externalProjectPath` está vazio, `WasmBuildUtility.GenerateCsproj` gera o seguinte arquivo de projeto.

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

A importação de `WasmModule.props` fornece a maior parte da configuração, incluindo o framework e o RID de destino para WASI/WASM, os assemblies adaptadores dos tipos do Unity e da API exposta pelo CVR, as opções do ILC e o caminho de saída `{WasmOutputPath}WasmModule.wasm`.

## Coleta de scripts [#script-discovery]

O CCK chama `WasmBuildProcessor.BuildScripts` em `OnPreProcess{Avatar|Spawnable|World}`, e o processador de build segue as etapas abaixo.

1. Para cada componente `WasmBehaviour` da hierarquia atual, o processador inclui o caminho do `MonoScript` de origem entre os arquivos a compilar e usa `CCKCommonTools.AddComponentInPlace` para adicionar um `WasmRuntimeBehaviour` na mesma posição, copiando `enabled` e os dados serializados dos campos. O processador só destrói o componente original depois de remapear as referências e os UnityEvents.
2. Em seguida, o processador percorre `CCKWasmProjectDescriptor.includedScripts` e inclui o caminho do arquivo de cada `MonoScript`, deixando de fora os tipos abstratos e os que não herdam de `WasmBehaviour`.
3. O processador usa reflexão para examinar cada tipo encontrado. Para cada sinalizador do enum `UnityEvents`, `ScanForUnityEvents` ativa o bit correspondente se encontrar um método com o mesmo nome. `ScanForGameEvents` aplica a mesma regra a `GameEvents`, e o processador registra o resultado em `WasmBehaviourInfo { behaviourId, definedEvents, definedGameEvents }`.
4. O processador ordena as classes pelo valor de `WasmBuildUtility.GetHash` (hash FNV-1a do nome da classe) e as numera a partir de 0. O índice de cada classe é o valor de `behaviourId`.
5. O processador gera `UnityEventRegister.cs` com base em `UnityEventSerializationContext` e grava o arquivo na mesma pasta do csproj. O código gerado registra todos os listeners persistentes de eventos encontrados na cena.
6. O processador executa `dotnet publish -c Release`, com `-c Debug` no lugar da configuração padrão se a depuração estiver ativada ou se o editor estiver no Play Mode. Para o projeto gerado, também inclui `--source https://api.nuget.org/v3/index.json` no comando. Ao ler a saída padrão e a saída de erro padrão linha por linha, usa `Debug.LogWarning` para as que contêm `: warning `, `Debug.LogError` para as que contêm `: error ` e `Debug.Log` para as demais, se o log detalhado da build estiver ativado. Se houver uma linha de erro ou se o código de saída for diferente de zero, o processador lança `WasmCompilationException` e interrompe a build.
7. O processador importa o arquivo `Assets/WasmModule.wasm` gerado e lança `FileNotFoundException` se o arquivo não existir ou se a importação falhar. Caso o GameObject raiz ainda não tenha um `WasmVMAnchor`, o processador adiciona o componente. Em seguida, preenche `moduleAsset` e `behaviourInfos`, reúne todos os eventos de `definedGameEvents` e define `bindingVersion` com o valor de `WasmBuildProcessor.CurrentBindingInterfaceVersion` (atualmente `1`).

Se não encontrar nenhum caminho de script, o processador encerra o trabalho antes da compilação e a build do conteúdo fica sem módulo.

## Pasta do projeto [#project-directory]

Quando não há um projeto externo, o CCK guarda o projeto gerado em `Library/CCKWasmBuilds/{localEditorIdentifier}/`, dentro do projeto do Unity. Como o CCK só regrava o arquivo csproj e `UnityEventRegister.cs` se o conteúdo mudar, as builds sem alterações continuam incrementais.

## Módulos de props e avatares [#prop-and-avatar-modules]

O pipeline de build só distingue os tipos de conteúdo pelo símbolo do pré-processador `CVR_SCRIPTING_CONTEXT_*`. No carregamento, os módulos de mundos usam o linker de mundos, enquanto os de props e avatares usam o linker de props. Mesmo que um módulo de prop ou avatar chame APIs exclusivas de mundos, o código compila e o módulo carrega normalmente, mas essas chamadas ficam sem efeito. A [seção de Arquitetura sobre os dois linkers](architecture.md#two-linkers-world-and-prop) explica essa diferença.

## Caminho do projeto externo [#external-project-path]

Se `CCKWasmProjectDescriptor.externalProjectPath` estiver preenchido, o pipeline dispensa a geração do arquivo csproj e executa `dotnet publish` diretamente no projeto indicado. Use esse fluxo para incluir pacotes NuGet (adicione as linhas `<PackageReference>` ao projeto), organizar as pastas em uma estrutura própria ou usar o projeto do módulo WASM com ferramentas externas ao Unity. O CCK publica o projeto externo sem o argumento `--source`, por isso a restauração consulta as fontes de pacotes definidas na configuração do NuGet, enquanto a do projeto gerado sempre consulta nuget.org.

Antes de iniciar `dotnet`, o CCK remove do ambiente que o processo herda do editor qualquer definição de `MSBuildSDKsPath`, para evitar que um caminho de SDK configurado em outro ponto do sistema redirecione a build.

## Configurações Debug e Release [#debug-vs-release]

| Configuração | Quando | Comando | Resultado |
|---------------|------|---------|--------|
| Release | `enableDebugging == false`, fora do Play Mode | `dotnet publish -c Release` | `.wasm` menor e mais rápido, sem informações de depuração. |
| Debug | `enableDebugging == true` ou no Play Mode | `dotnet publish -c Debug` | `.wasm` maior, com seções DWARF. A opção `WithDebugInfo(true)` do Wasmtime na configuração de `WasmManager` permite usar os rastreamentos de pilha. |

Com `CCKEditorPrefs.WasmVerboseBuild` ativado, o CCK inclui `-bl` (log binário) no comando de publicação e registra cada linha da saída por meio de `Debug.Log`.

## Reflexão [#reflection]

Por padrão, o arquivo csproj define `<IlcDisableReflection>true</IlcDisableReflection>` para que o ILC remova as tabelas de metadados de reflexão. Isso mantém o módulo pequeno, mas impede a execução dos trechos de código que usam reflexão sobre tipos. Com `CCKWasmProjectDescriptor.enableReflection` ativado, o CCK remove essa propriedade e publica um módulo com suporte completo à reflexão, em um arquivo consideravelmente maior.

## Redirecionamento de eventos do Unity [#unity-event-rewiring]

Durante `BuildScripts`, o processador também examina cada `SerializedProperty` do tipo `PersistentCall`, que representa os dados serializados dos manipuladores de eventos do Unity. Quando o destino é uma instância de `WasmBehaviour`, o processador redireciona a chamada para o `WasmRuntimeBehaviour` que a substitui e passa o nome do método como string. A página sobre o [redirecionamento de eventos do Unity](unity-events-rewiring.md) descreve esse processo em detalhes.

## Saídas da build [#output]

| Saída | Descrição |
|--------|-------------|
| `Assets/WasmModule.wasm` | Binário do módulo. Cada build gera o arquivo de novo. Evite incluí-lo em commits ou editá-lo à mão. |
| `WasmVMAnchor` no GameObject raiz | Aponta para o módulo em tempo de execução e guarda os metadados dos comportamentos. |
| `{projectDirectory}/UnityEventRegister.cs` | É regravado quando seu conteúdo muda e registra os listeners persistentes de UnityEvent. |
| `{projectDirectory}/WasmModule.csproj` | É regravado quando seu conteúdo muda. |

## Problemas comuns [#common-issues]

Quando a build permanece em 50 %, é provável que o CCK esteja instalando o .NET SDK ou o WASI SDK pela primeira vez. Confira o texto na barra de progresso. Se aparecer “Installing .NET SDK”, o download ainda está em andamento.

A mensagem `error CS0103` nas classes de `WasmModule` aparece porque a build usa `Microsoft.NET.Sdk` no lugar do compilador do Unity e obtém tipos como `UnityEngine.Object` dos assemblies adaptadores importados por `WasmModule.props`. Se o código usar namespaces diferentes dos que esses assemblies expõem, a compilação falha nessa etapa mesmo que tenha funcionado no editor do Unity.

Alguns bindings ainda lançam `NotImplementedException`, entre eles `Player.SetOriginPosition`. A página [Funções do host do CVR](api/cvr-bindings.md) lista esses casos. Se uma chamada compilar, mas ficar sem efeito em um prop ou avatar, a API é exclusiva de mundos. Consulte os [Bindings disponíveis](api/bindings-surface.mdx) para confirmar o contexto em que ela funciona.

## Tópicos relacionados [#related]

A página [Criação de scripts](authoring.md) explica como escrever scripts, [Ciclo de vida em tempo de execução](runtime-lifecycle.md) descreve o que o módulo faz após a compilação e [Limites](limits.md) trata do que acontece quando uma chamada demora demais.
