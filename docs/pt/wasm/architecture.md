---
title: Arquitetura
description: Como o CVR incorpora o Wasmtime, divide os bindings do host entre um linker de mundos e um linker de props e usa um Store por raiz do conteúdo.
tags: [wasm, architecture]
source: "WasmScripting.WasmManager (Assembly-CSharp.dll)"
sourceHash: "98627a8e8659"
---

A cada sessão, o CVR cria um `Engine` compartilhado do Wasmtime e dois `Linker`, um para mundos e outro para props. A instanciação de mundos usa o linker de mundos. A de props e avatares usa o linker de props, que oferece os mesmos bindings, com exceção das importações exclusivas de mundos. Cada raiz do conteúdo que tem um módulo compilado recebe seu próprio `Store` e sua própria `Instance`. Se uma chamada ultrapassar o limite de processamento em milissegundos, o Wasmtime interrompe a execução por meio do mecanismo de épocas. Consulte esta página para entender por que uma chamada funciona de outro jeito em um prop ou o que um identificador interno representa.

## Camadas

```mermaid
flowchart LR
  guest["Your WASM module"] <-->|Wasmtime ABI| vm["WasmVM<br/>one per content root"]
  world["World linker"] --> vm
  prop["Prop linker"] --> vm
  engine["WasmManager<br/>shared Engine"] --> world
  engine --> prop
```

| Camada | O que contém |
| --- | --- |
| Seu módulo WASM | Importa de `CVR`, `UnityEngine`, `UnityEngine.UI`, `TMPro`, `env` e `wasi_snapshot_preview1`. Exporta `_initialize`, `scripting_initialize`, `scripting_create_instance`, `scripting_alloc`, `scripting_raise_exception` e os pontos de entrada `scripting_call_*`. |
| ABI do Wasmtime | Valores `i32`, `i64`, `f32` e `f64`, além da memória linear do módulo. |
| `WasmVM` (host, um por raiz do conteúdo) | O `Store`, o `Module`, a `Instance` e o `VMData` de um mundo, prop ou avatar. |
| Linkers de mundos e de props | `BindingManager.BindWorld` e `BindingManager.BindProp` registram os bindings. Mundos usam o primeiro linker, e props e avatares usam o segundo. |
| `WasmManager` | O `Config` e o `Engine` compartilhados, por meio do wrapper `CVR.Wasmtime`. |

## Objetos compartilhados no WasmManager

`WasmManager` gerencia os objetos do Wasmtime que o processo inteiro compartilha.

```csharp
public static Config Config { get; private set; }
public static Engine Engine { get; private set; }
public static Linker WorldLinker { get; private set; }
public static Linker PropLinker { get; private set; }
```

`Awake()` monta o `Config` com interrupção por épocas, tipos por referência, múltiplos valores, operações em massa na memória, informações de depuração, SIMD e exceções WASM. O suporte a threads no WASM fica desativado. Em seguida, o método cria o `Engine` e os dois linkers, registra a tabela de exceções (`BindingManager.Initialize`), registra os bindings em cada linker e inicia uma thread `WasmEpochTimer` em segundo plano. No Windows, ele também ajusta a resolução do temporizador do sistema para 1 ms, para medir o limite de processamento com precisão.

O wrapper do Wasmtime é o assembly `CVR.Wasmtime` do próprio CVR (`Assets/CVR.CCK.Wasm/Wasmtime/CVR.Wasmtime.dll`), com ambientes de execução nativos para `win-x64` e `android-aarch64` em `Assets/CVR.CCK.Wasm/Wasmtime/runtimes/`. Versões mais antigas do CCK incluíam o pacote `Wasmtime.Dotnet` 34.0.2.

## Linkers de mundos e de props

`WasmScripting.BindingManager` registra os bindings nos linkers. O CCK inclui a mesma classe.

```csharp
public static void BindWorld(Linker linker) {
    WasmStubs.DefineWasmStubs(linker);
    RegisterBindings.RegisterWorld(linker);
    BindManualShared(linker);
    ObjectLinks.BindWorldOnly(linker);
    GameObjectLinks.BindWorldOnly(linker);
    GraphicsBufferLinks.Bind(linker);
    WorldBindings.BindMethods(linker);
    WorldSettingsBindings.BindMethods(linker);
    WorldPermissionsBindings.BindMethods(linker);
    FileStorageBindings.BindMethods(linker);
}
```

`BindProp` registra apenas as mesmas implementações vazias e chama `RegisterBindings.RegisterProp` e `BindManualShared`. `BindManualShared` fornece `Debug.Log*`, `Object.Destroy*`, `GameObject.GetComponent*` e as APIs do CVR presentes nos dois linkers. Essas APIs são Player, Avatar, AvatarPoint, LocalPlayer, LocalPlayer.CharacterController, Networking, Portal, Prop e as funções auxiliares de WasmUtils.

`WasmScriptingBridge` escolhe qual linker cada máquina virtual usa.

| Conteúdo | Quem carrega | Linker |
| --- | --- | --- |
| Mundo | `SetupWasmInScene`, depois que a cena do mundo carrega | `WasmManager.WorldLinker` |
| Prop | `SetupWasmOnGameObject` (tarefa de carregamento do conteúdo) | `WasmManager.PropLinker` |
| Avatar | `SetupWasmOnGameObject` (tarefa de carregamento do conteúdo) | `WasmManager.PropLinker` |

O modo de teste do CCK no editor faz a mesma escolha com base em `CVRAssetInfo.type` (`WasmScripting.WasmVM`).

### O que só o linker de mundos oferece

| Grupo | Membros |
| --- | --- |
| Classes inteiras de registro de bindings | `Input`, `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`. |
| Criação de objetos | `Object.Instantiate*`, `GameObject.AddComponent` e construtores como `new GameObject`, `new Material`, `new Mesh`, `new Texture2D` e `new RenderTexture`, além de `RenderTexture.GetTemporary`, `Sprite.Create` e `AudioClip.Create`. |
| Escrita no estado global | Métodos de escrita de `RenderSettings.*`, `Shader.SetGlobal*`, `Physics.gravity`, `Physics2D.gravity`, `Time.timeScale`, configurações de sombras em `QualitySettings`, `Random.InitState`, registro de dados e ligações da `NavMesh` e `NavMeshSurface.BuildNavMesh`. |
| Renderização direta | `Camera.Render*`, buffers de comandos de câmera, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels`, `GraphicsBuffer.SetData` e `GetData`. |
| APIs do CVR | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage`. |

As listas por tipo estão em [Bindings disponíveis](api/bindings-surface.mdx) e [API exposta do UnityEngine](api/unity-surface.md).

Um módulo de prop ou avatar que importa uma função exclusiva de mundos ainda é vinculado, pois `WasmVM.FillNonLinkedWithEmptyStubs` preenche cada importação de função sem correspondência com uma implementação vazia que zera os resultados. A chamada não faz nada e retorna `0`, `false` ou `default`. Se o retorno for um objeto, o identificador interno vem como `0`. Como só `-1` representa um valor nulo, o módulo trata o resultado como um objeto não nulo. Por isso, uma chamada exclusiva de mundos em um prop pode devolver um objeto que só falha quando você tenta usá-lo.

## Bindings gerados e escritos à mão

Os bindings gerados do Unity têm uma classe por tipo em `WasmScripting.Bindings.<Namespace>`, no `Assembly-CSharp.dll` do jogo e do CCK. Alguns exemplos são `WasmScripting.Bindings.UnityEngine.TransformLinks`, `WasmScripting.Bindings.UnityEngine.UI.ImageLinks`, `WasmScripting.Bindings.TMPro.TMP_TextLinks` e `WasmScripting.Bindings.Unity.AI.Navigation.NavMeshSurfaceLinks`. Cada classe tem os métodos `BindWorld` e `BindProp`. `WasmScripting.Bindings.RegisterBindings` chama um ou outro para cada tipo.

Chamadas que precisam de conversão de dados específica ou de restrições adicionais usam bindings escritos à mão nas classes de `WasmScripting.Bindings.Manual` (`DebugLinks`, `ObjectLinks`, `GameObjectLinks`, `GraphicsBufferLinks`). Todos os bindings do CVR são escritos à mão (`WasmScripting.PlayerBindings`, `PropBindings`, `WorldBindings` e outros), com cópias correspondentes no CCK.

As chamadas do Unity que exigem mais cuidado passam por classes de proteção (`WasmEngineGuards`, `WasmGlobalStateGuards`, `WasmShaderGuards`, `WasmTextureGuards`, `WasmInputGate`) que validam os argumentos e ajustam os valores aos limites permitidos. A [seção de proteções em Limites](limits.md#guards) lista essas classes.

Builds anteriores também registravam `Legacy2022Links`, a classe que registra os bindings de compatibilidade com o Unity 2022, nos dois linkers. Na build atual do jogo, as importações antigas agora são resolvidas como implementações vazias. A página [APIs não expostas](api/not-exposed.md#unity-2022-names-the-game-no-longer-binds) lista essas importações.

Os nomes das importações seguem o padrão `<Type>_<kind>_<Member>_<overload>`, como em `Transform_get_position_1`, `Transform_set_position_1`, `Transform_fn_Find_1` e `GameObject_ctor_2`. As APIs do CVR usam o módulo de importação `CVR` (`Player_fn_GetUserId_1`), e as APIs do Unity usam um módulo com o nome do próprio namespace (`UnityEngine`, `TMPro`, ...).

## Ambiente de execução por raiz do conteúdo no WasmVM

Cada raiz com um `WasmVMAnchor` recebe um componente `WasmVM` (`WasmVM`). A máquina virtual mantém um `Module`, que carrega do cache em disco quando o hash dos bytes do módulo coincide, e um `Store` criado no `Engine` compartilhado. Ela também mantém a `Instance` criada por `linker.Instantiate(store, module)` e um `VMData` que contém o `WasmAccessManager`, a `memory` do módulo, as funções `scripting_alloc` e `scripting_raise_exception` exportadas pelo módulo e uma referência de volta à máquina virtual.

`VMData.Current` é um campo estático por thread que todo binding lê. A máquina virtual define esse campo antes de cada chamada ao módulo. Um binding executado fora da thread principal lança `InvalidOperationException` (`WasmBindingUtils.ThrowIfNotMainThread`).

## Interrupção por limite de processamento

`WasmVM.StartEpochTimer` calcula o tempo disponível em milissegundos com base na cota de processamento da máquina virtual e chama `WasmManager.StartEpochTimer(store, budgetMs)`. Essa chamada define o limite de época do Store em 1 e acorda a thread do temporizador. Se a chamada ao módulo ainda estiver em execução quando o tempo acabar, a thread chama `Engine.IncrementEpoch()` e o Wasmtime interrompe o módulo. Mundos recebem uma cota maior que props e avatares. Os valores estão na [seção de limite de processamento em Limites](limits.md#compute-budget).

## Identificadores internos de objetos

Os objetos do host atravessam a ABI como identificadores internos de 64 bits montados por `WasmAccessManager`. Os 32 bits menos significativos guardam o índice do slot, os 32 mais significativos guardam a versão e `-1` representa o identificador nulo. Cada slot também registra o escopo do objeto (`Self`, `ExternalContent`, ...) no momento em que o objeto foi exposto. Usar o identificador de um objeto destruído ou substituído lança `WasmInvalidHandleException` ("Handle ... is stale").

## Durante a build

Quando você gera uma build com o CCK, `WasmBuildProcessor` coleta todos os `WasmBehaviour` e os scripts listados em `CCKWasmProjectDescriptor`, gera `WasmModule.csproj`, executa `dotnet publish` e armazena `Assets/WasmModule.wasm` no `WasmVMAnchor` da raiz. O [Processo de build](build-pipeline.md) descreve cada etapa.

## Código de referência

| Tipo | O que contém |
| --- | --- |
| `WasmManager` | `Config`, `Engine`, os dois linkers e a thread do temporizador de épocas. |
| `BindingManager` | `BindWorld`, `BindProp`, `BindManualShared`. |
| `RegisterBindings` | Registro por tipo via `BindWorld` ou `BindProp`. |
| `WasmVM` | Store, cache do módulo, cota de processamento e preenchimento com implementações vazias. |
| `WasmAccessManager` | Tabela de identificadores internos e resolução de escopo. |
| `WasmScriptingBridge` | Escolha do linker por tipo de conteúdo. |

## Veja também

[Ciclo de vida em tempo de execução](runtime-lifecycle.md) acompanha o módulo do carregamento até o encerramento, [Permissões](permissions.md) explica as verificações de proprietário e de escopo em cada binding, e [Limites](limits.md) reúne o limite de processamento, as proteções e as cotas.
