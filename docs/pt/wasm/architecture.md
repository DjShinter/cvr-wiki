---
title: Arquitetura
description: Como o CVR incorpora o Wasmtime, distribui os bindings do host entre os linkers de mundos e de props e usa um Store por raiz do conteúdo.
tags: [wasm, architecture]
source: "WasmScripting.WasmManager (Assembly-CSharp.dll)"
sourceHash: "00438b7d8e22"
---

A cada sessão, o CVR cria um `Engine` compartilhado do Wasmtime e dois `Linker`, um para mundos e outro para props. O jogo usa o primeiro para instanciar os módulos de mundos e o segundo para os de props e avatares. Os dois linkers oferecem os mesmos bindings, com exceção das importações exclusivas de mundos, que ficam no primeiro. Cada raiz do conteúdo com um módulo compilado recebe um `Store` e uma `Instance` próprios, e o Wasmtime usa o mecanismo de épocas para interromper chamadas que ultrapassam o limite de processamento em milissegundos. Esta página explica por que uma chamada pode se comportar de forma diferente em um prop e em um mundo e o que um identificador interno representa.

## Camadas [#layers]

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

## Objetos compartilhados do WasmManager [#shared-objects-wasmmanager]

`WasmManager` mantém os objetos do Wasmtime compartilhados por todo o processo.

```csharp
public static Config Config { get; private set; }
public static Engine Engine { get; private set; }
public static Linker WorldLinker { get; private set; }
public static Linker PropLinker { get; private set; }
```

`Awake()` cria o `Config` com interrupção por épocas, tipos por referência, múltiplos valores, operações em massa na memória, informações de depuração, SIMD e exceções WASM, com o suporte a threads sempre desativado. Em seguida, o método cria o `Engine` e os dois linkers, registra a tabela de exceções por meio de `BindingManager.Initialize`, configura os bindings de cada linker e inicia a thread `WasmEpochTimer` em segundo plano. No Windows, o método também aumenta a resolução do temporizador do sistema para 1 ms, de modo que o temporizador de épocas possa medir com precisão o tempo disponível.

O CVR usa o próprio assembly `CVR.Wasmtime` como wrapper do Wasmtime (`Assets/CVR.CCK.Wasm/Wasmtime/CVR.Wasmtime.dll`). Os ambientes de execução nativos para `win-x64` e `android-aarch64` ficam em `Assets/CVR.CCK.Wasm/Wasmtime/runtimes/`. Em versões anteriores, o CCK incluía o pacote `Wasmtime.Dotnet` 34.0.2.

## Linkers de mundos e de props [#two-linkers-world-and-prop]

A classe `WasmScripting.BindingManager` registra os bindings nos linkers e também faz parte do CCK.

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

`BindProp` apenas registra as mesmas implementações vazias e chama `RegisterBindings.RegisterProp` e `BindManualShared`. É `BindManualShared` que fornece `Debug.Log*`, `Object.Destroy*`, `GameObject.GetComponent*` e as APIs do CVR comuns aos dois linkers. São elas Player, Avatar, AvatarPoint, LocalPlayer, LocalPlayer.CharacterController, Networking, Portal, Prop e as funções auxiliares de WasmUtils.

`WasmScriptingBridge` escolhe o linker de cada máquina virtual.

| Conteúdo | Quem carrega | Linker |
| --- | --- | --- |
| Mundo | `SetupWasmInScene`, depois que a cena do mundo carrega | `WasmManager.WorldLinker` |
| Prop | `SetupWasmOnGameObject` (tarefa de carregamento do conteúdo) | `WasmManager.PropLinker` |
| Avatar | `SetupWasmOnGameObject` (tarefa de carregamento do conteúdo) | `WasmManager.PropLinker` |

A ponte passa o linker selecionado para `WasmVM.Setup`. No modo de teste do editor, o CCK aplica o mesmo critério com base em `CVRAssetInfo.type` (`WasmScripting.WasmVM`).

### Recursos exclusivos do linker de mundos [#what-only-the-world-linker-has]

| Grupo | Membros |
| --- | --- |
| Classes inteiras de registro de bindings | `Input`, `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`. As importações de compatibilidade voltam a disponibilizar uma sobrecarga de `Graphics.DrawMeshInstanced` e `RenderParams.lightProbeProxyVolume` no linker de props. |
| Criação de objetos | `Object.Instantiate*`, `GameObject.AddComponent` e construtores como `new GameObject`, `new Material`, `new Mesh`, `new Texture2D` (com exceção de uma sobrecarga) e `new RenderTexture`, além de `RenderTexture.GetTemporary`, `Sprite.Create` e `AudioClip.Create`. |
| Escrita no estado global | Métodos de escrita de `RenderSettings.*`, `Shader.SetGlobal*`, `Physics.gravity`, `Physics2D.gravity`, `Time.timeScale`, configurações de sombras em `QualitySettings`, `Random.InitState`, registro de dados e ligações da `NavMesh` e `NavMeshSurface.BuildNavMesh`. |
| Renderização direta | `Camera.Render*`, buffers de comandos de câmera, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels`, `GraphicsBuffer.SetData` e `GetData`. |
| APIs do CVR | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage`. |

Consulte as listas de membros por tipo em [Bindings disponíveis](api/bindings-surface.mdx) e [API exposta do UnityEngine](api/unity-surface.md).

Mesmo quando importa uma função exclusiva de mundos, um módulo de prop ou avatar consegue resolver a importação, pois `WasmVM.FillNonLinkedWithEmptyStubs` fornece uma implementação vazia para cada função que o linker não encontrou. A chamada não tem efeito e retorna `0`, `false` ou `default`. Se o retorno for um objeto, a chamada devolve o identificador interno `0`. Como apenas `-1` representa um valor nulo, o módulo encapsula o resultado como um objeto não nulo. Por isso, uma chamada exclusiva de mundos pode devolver a um prop um objeto que só causa erro quando o script tenta usá-lo.

## Bindings gerados e manuais [#generated-and-hand-written-bindings]

Para os bindings gerados do Unity, tanto o jogo quanto o CCK têm uma classe por tipo em `WasmScripting.Bindings.<Namespace>`, na `Assembly-CSharp.dll`. É o caso de `WasmScripting.Bindings.UnityEngine.TransformLinks`, `WasmScripting.Bindings.UnityEngine.UI.ImageLinks`, `WasmScripting.Bindings.TMPro.TMP_TextLinks` e `WasmScripting.Bindings.Unity.AI.Navigation.NavMeshSurfaceLinks`. Cada classe oferece os métodos `BindWorld` e `BindProp`, e `WasmScripting.Bindings.RegisterBindings` chama o método correspondente ao linker para cada tipo.

As classes de `WasmScripting.Bindings.Manual` (`DebugLinks`, `ObjectLinks`, `GameObjectLinks`, `GraphicsBufferLinks`) fornecem bindings manuais para chamadas que exigem conversão específica de dados entre o host e o módulo ou verificações adicionais. Todos os bindings do CVR são manuais (`WasmScripting.PlayerBindings`, `PropBindings`, `WorldBindings` e outros) e têm cópias correspondentes no CCK.

As chamadas do Unity que exigem proteção passam por `WasmEngineGuards`, `WasmGlobalStateGuards`, `WasmShaderGuards`, `WasmTextureGuards` e `WasmInputGate`, que validam os argumentos e ajustam os valores aos limites permitidos. A seção sobre [proteções](limits.md#guards) da página Limites lista essas classes.

O jogo também inclui a classe de compatibilidade com o Unity 2022 `WasmScripting.Bindings.Legacy2022.Legacy2022Links`, chamada ao final de `RegisterWorld` e de `RegisterProp`. Nos dois linkers, esses registros podem substituir os anteriores. A classe atende aos nomes de importação antigos que o módulo do CCK ainda usa (`Rigidbody_get_velocity_1`, `PhysicMaterial_*`, `Object_fn_GetInstanceID_1` e cerca de 130 outros) encaminhando as chamadas para os membros do Unity 6 da mesma forma nos dois linkers. A seção [Importações para compatibilidade com o Unity 2022](api/unity-surface.md#compatibility-imports) lista esses nomes.

Os nomes das importações seguem o padrão `<Type>_<kind>_<Member>_<overload>`, como mostram `Transform_get_position_1`, `Transform_set_position_1`, `Transform_fn_Find_1` e `GameObject_ctor_2`. As APIs do CVR usam o módulo de importação `CVR` (`Player_fn_GetUserId_1`), enquanto as APIs do Unity usam um módulo com o nome do respectivo namespace (`UnityEngine`, `TMPro`, entre outros).

## WasmVM por raiz do conteúdo [#per-root-runtime-wasmvm]

Cada raiz que tem um `WasmVMAnchor` recebe um componente `WasmVM`. O `WasmVM` mantém um `Module`, que carrega do cache em disco quando o hash dos bytes do módulo coincide com o do cache, e um `Store` criado no `Engine` compartilhado. A máquina virtual também mantém a `Instance` criada por `linker.Instantiate(store, module)` e um `VMData`. Nesse último ficam o `WasmAccessManager`, a `memory` do módulo, as funções `scripting_alloc` e `scripting_raise_exception` que o módulo exporta e uma referência à própria máquina virtual.

Antes de cada chamada ao módulo, a máquina virtual define `VMData.Current`, um campo estático por thread que todos os bindings consultam. Se um binding for executado fora da thread principal, `WasmBindingUtils.ThrowIfNotMainThread` lança `InvalidOperationException`.

## Interrupção por limite de processamento [#preemption]

`WasmVM.StartEpochTimer` calcula o tempo disponível em milissegundos a partir da cota de processamento de cada máquina virtual e chama `WasmManager.StartEpochTimer(store, budgetMs)`, que fixa em 1 o limite de época do Store e reativa a thread do temporizador. Se a chamada ao módulo ainda estiver em execução quando o tempo se esgotar, a thread chama `Engine.IncrementEpoch()` e o Wasmtime interrompe a execução do módulo. A cota de mundos é maior que a de props e avatares, conforme os valores da seção sobre [limite de processamento](limits.md#compute-budget) da página Limites.

## Identificadores internos de objetos [#object-handles]

Para atravessar a ABI, os objetos do host são representados por identificadores internos de 64 bits que `WasmAccessManager` monta. Os 32 bits menos significativos guardam o índice do slot, e os 32 mais significativos, a versão. O valor `-1` representa o identificador nulo. Cada slot também registra qual era o escopo do objeto (`Self`, `ExternalContent`, entre outros) quando ele foi exposto ao módulo. Tentar usar o identificador de um objeto destruído ou substituído lança `WasmInvalidHandleException` ("Handle ... is stale").

## Compilação do módulo [#build-time-summary]

Durante a build do CCK, `WasmBuildProcessor` coleta todos os `WasmBehaviour` e os scripts listados em `CCKWasmProjectDescriptor`. Depois, gera `WasmModule.csproj`, executa `dotnet publish` e armazena `Assets/WasmModule.wasm` no `WasmVMAnchor` da raiz do conteúdo. A página [Pipeline de build](build-pipeline.md) descreve cada etapa.

## Código de referência [#source]

| Tipo | O que contém |
| --- | --- |
| `WasmManager` | `Config`, `Engine`, os dois linkers e a thread do temporizador de épocas. |
| `BindingManager` | `BindWorld`, `BindProp`, `BindManualShared`. |
| `RegisterBindings` | Registro por tipo via `BindWorld` ou `BindProp`. |
| `WasmVM` | Store, cache do módulo, cota de processamento e preenchimento com implementações vazias. |
| `WasmAccessManager` | Tabela de identificadores internos e resolução de escopo. |
| `WasmScriptingBridge` | Escolha do linker por tipo de conteúdo. |

## Tópicos relacionados [#related]

O [Ciclo de vida em tempo de execução](runtime-lifecycle.md) acompanha o módulo do carregamento ao encerramento. A página [Permissões](permissions.md) detalha as verificações de proprietário e de escopo em cada binding, e a página [Limites](limits.md) reúne o limite de processamento, as proteções e as cotas.
