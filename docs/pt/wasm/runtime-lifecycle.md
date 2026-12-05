---
title: Ciclo de vida em tempo de execução
description: Como o CVR carrega o módulo WASM do WasmVMAnchor, dispara eventos no script e encerra a execução.
tags: [wasm, lifecycle]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "a866cb8f0407"
---

O ciclo de vida de um script começa no `WasmVMAnchor` da raiz do conteúdo, que contém o `WasmModuleAsset` compilado. Quando o conteúdo é carregado, o CVR adiciona um `WasmVM`, carrega ou compila o módulo, instancia o módulo com o linker de mundos ou o de props e chama `scripting_create_instance` e `scripting_deserialize_instance` para cada comportamento. A partir daí, o host executa o script em resposta a eventos do Unity, da física e do jogo, chamando as funções exportadas `scripting_call_*`.

## Etapas

1. Build. O [pipeline de build](build-pipeline.md) compila seu código C# em `Assets/WasmModule.wasm`, substitui cada `WasmBehaviour` por um `WasmRuntimeBehaviour` e preenche o `WasmVMAnchor` (`behaviourInfos`, `moduleAsset`, `definedGameEvents`, `bindingVersion`).
2. Carregamento do conteúdo. O `WasmScriptingBridge` atua em dois pontos do carregamento. Props e avatares passam por uma tarefa do carregador de conteúdo (`SetupWasmOnGameObject`), que chama `WasmVM.Setup` com `WasmManager.PropLinker`. No caso dos mundos, após o evento de carregamento da cena, `SetupWasmInScene` usa `WasmManager.WorldLinker` para todos os componentes `WasmRuntimeBehaviour` coletados durante a filtragem do mundo.
3. Inicialização da máquina virtual. O host carrega o módulo, cria o Store, instancia o módulo e chama as funções de inicialização exportadas. Depois, cria e desserializa cada comportamento.
4. Disparo de eventos. Os callbacks do Unity em `WasmVM` e `WasmRuntimeBehaviour`, assim como os eventos do jogo, acionam funções no módulo.
5. Encerramento. `WasmVM.OnDestroy` libera o Store e o Module. Ao sair do jogo, `WasmManager.OnDestroy` libera os linkers, o Engine e o Config.

Se o processamento de um mundo ocorrer tarde demais (`FilteredInCVRWorldAwake` é falso), a ponte registra "World processing was done late, WASM will not be available for this world." no log e pula toda a inicialização.

## Inicialização de cada máquina virtual

Este é um trecho reduzido de `WasmVM.Setup` em `WasmVM`:

```csharp
LoadCachedWasmModule(assetInfo, moduleAsset, out _module);
_store = new Store(WasmManager.Engine);
FillNonLinkedWithEmptyStubs(linker, _store, _module);
MTJobManager.RunOnMainThread("InitializeVM", () => {
    _accessManager = new WasmAccessManager(rootTransform);
    StartEpochTimer();
    _instance = linker.Instantiate(_store, _module);
    _data = new VMData { VM = this, AccessManager = _accessManager,
        Memory = _instance.GetMemory("memory"),
        GuestAlloc = _instance.GetFunction<int, int>("scripting_alloc"),
        GuestRaiseException = _instance.GetAction<int, int, int>("scripting_raise_exception") };
    _instance.GetAction("_initialize")?.Invoke();
    _instance.GetAction("scripting_initialize")?.Invoke();
    // look up scripting_create_instance / scripting_deserialize_instance
    InitializeEvents();
    WasmNetworkManager.RegisterVM(this);
    // CreateInstance for every behaviour, then DeserializeInstance for every behaviour
    StopEpochTimer();
}, true);
```

Para props e avatares, uma tarefa do carregador de conteúdo carrega o módulo e preenche as importações com implementações vazias em uma thread de trabalho. A instanciação e todas as chamadas ao módulo ocorrem na thread principal. Se ocorrer uma exceção durante a inicialização, o host a registra no log e marca a máquina virtual como `IsCrashed`.

### Cache de módulos

`LoadCachedWasmModule` calcula o hash FNV-1a dos bytes do módulo e procura um módulo serializado no caminho de cache do conteúdo. Se encontrar, carrega o módulo com `Module.DeserializeFile`. Quando o cliente roda no Wine ou no Proton, usa `Module.Deserialize` para carregar o módulo a partir de um array de bytes. Se o módulo estiver ausente do cache, compila com `Module.FromBytes` e grava o resultado de `module.Serialize()` no cache. Se a leitura do cache falhar, também compila o módulo.

### Preenchimento com implementações vazias

`FillNonLinkedWithEmptyStubs` percorre as importações de funções do módulo. Para cada importação que o linker não define, instala uma implementação vazia que zera os slots de resultado. Assim, um módulo de prop que importa uma função exclusiva de mundos ainda carrega, e um módulo compilado com um CCK mais novo ainda roda em um cliente mais antigo.

## Instanciação de cada comportamento

```csharp
long handle = _data.AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true);
_createInstance(handle, behaviour.info.behaviourId);

int state = behaviour.serializationData.MarshalSerializedObject(_data);
_deserializeInstance(handle, state);
```

`behaviourId` é o índice da classe do comportamento na build. O `WasmBuildProcessor` ordena as classes pelo hash FNV-1a do nome de cada uma e as numera a partir de 0. O módulo usa esse ID para criar a subclasse correta. Se ocorrer uma interrupção do WASM em qualquer uma das duas chamadas, o host registra "WasmVM threw a trap exception" no log, define `IsCrashed` e desabilita o componente `WasmVM`.

Os comportamentos adicionados em tempo de execução com `WasmUtils.AddWasmBehaviour` são inicializados por `WasmRuntimeBehaviour.LateInitialize`.

## Tabela de funções exportadas para eventos

`WasmVM.InitializeEvents` procura as funções exportadas abaixo uma vez e as guarda em cache.

### Ciclo de vida do Unity

Todos os eventos por comportamento (`Awake`, `Start`, `OnEnable`, `OnDisable`, `OnDestroy`, eventos de renderização e de mouse, entre outros) passam por uma única função exportada, `scripting_call_event(handle, scriptEventId)`. O valor de `scriptEventId` vem de `WasmScripting.Enums.ScriptEvent`.

Nos eventos de atualização, uma única chamada alcança todos os comportamentos ativos.

| Função exportada pelo módulo | Origem da chamada |
| --- | --- |
| `scripting_call_update(behavioursPtr, count)` | `WasmVM.Update` |
| `scripting_call_post_update(...)` | `CVRFrameDriver.OnPostUpdate` |
| `scripting_call_late_update(...)` | `WasmVM.LateUpdate` |
| `scripting_call_post_late_update(...)` | `CVRFrameDriver.OnPostLateUpdate` |
| `scripting_call_fixed_update(...)` | `WasmVM.FixedUpdate` |
| `scripting_call_post_fixed_update(...)` | `CVRFrameDriver.OnPostFixedUpdate` |

Aqui, `behavioursPtr` aponta para um `long[count]` com os identificadores internos dos comportamentos. O host aloca esse array na memória do módulo a cada chamada.

### Física

| Função exportada pelo módulo | Evento |
| --- | --- |
| `scripting_call_on_collision_enter(handle, collisionHandle)` | `OnCollisionEnter` |
| `scripting_call_on_collision_stay(handle, collisionHandle)` | `OnCollisionStay` |
| `scripting_call_on_collision_exit(handle, collisionHandle)` | `OnCollisionExit` |
| `scripting_call_on_trigger_enter(handle, colliderHandle, colliderTypeId)` | `OnTriggerEnter` |
| `scripting_call_on_trigger_stay(handle, colliderHandle, colliderTypeId)` | `OnTriggerStay` |
| `scripting_call_on_trigger_exit(handle, colliderHandle, colliderTypeId)` | `OnTriggerExit` |

`colliderTypeId` vem de `TypeMap` e permite que o módulo crie um wrapper do tipo concreto do collider.

### Eventos de script

Os UnityEvents redirecionados e `TriggerScriptEvent` usam as funções abaixo.

| Função exportada pelo módulo | Argumento |
| --- | --- |
| `scripting_call_trigger_script_event(handle, namePtr, nameLen)` | Nenhum |
| `scripting_call_trigger_script_event_string(handle, namePtr, nameLen, argPtr, argLen)` | string |
| `scripting_call_trigger_script_event_int(handle, namePtr, nameLen, value)` | int |
| `scripting_call_trigger_script_event_float(handle, namePtr, nameLen, value)` | float |
| `scripting_call_trigger_script_event_bool(handle, namePtr, nameLen, value)` | bool representado como i32 |
| `scripting_call_trigger_script_event_object(handle, namePtr, nameLen, objHandle, objTypeId)` | Objeto com wrapper |
| `scripting_call_on_delegate_invoke(delegateId, argsPtr)` | Inscrições em eventos do host |

### Eventos do jogo

| Função exportada pelo módulo | Uso |
| --- | --- |
| `CVR_WasmBehaviour_OnPlayerEvent(behavioursPtr, count, playerHandle, scriptEventId)` | `OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned` e eventos de gatilho e colisão de jogadores |
| `CVR_WasmBehaviour_OnPropEvent(behavioursPtr, count, propHandle, scriptEventId)` | `OnPropSpawned`, `OnPropDespawned` |
| `CVR_WasmBehaviour_OnPropTriggerEvent(handle, propHandle, colliderHandle, scriptEventId)` | Eventos de gatilho de props |
| `CVR_WasmBehaviour_OnPropCollisionEvent(handle, propHandle, collisionHandle, scriptEventId)` | Eventos de colisão de props |
| `CVR_WasmBehaviour_OnPortalEvent(behavioursPtr, count, portalHandle, scriptEventId)` | `OnPortalCreated`, `OnPortalDestroyed` |
| `CVR_WasmBehaviour_OnInstanceOwnerChanged(behavioursPtr, count, playerHandle)` | `OnInstanceOwnerChange`, apenas quando o proprietário muda. Na build atual do jogo, `Networking.GetInstanceOwner()` não retorna um jogador válido. Evite usá-lo para determinar a autoridade (veja [Rede](networking.md#authority-patterns)). |
| `CVR_WasmBehaviour_OnInputReady(behavioursPtr, count)` | `OnInputReady` |
| `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` | Mensagem recebida pela rede |
| `CVR_WorldPermissions_OnWorldPermissionsChanged(structPtr)` | Apenas máquinas virtuais de mundos |
| `CVR_Input_GetInputPointer() -> i32` | Endereço em que o host escreve `CVRInputStruct`, consultado uma vez na inicialização |

O host só se inscreve em um evento do jogo se algum comportamento no módulo o definir (`WasmVMAnchor.definedGameEvents`). Consulte [Eventos](events.md) para ver a lista completa dos eventos que você pode usar nos seus scripts.

## Sequência de cada chamada

Todo disparo segue quatro etapas.

1. Retorna imediatamente se `IsCrashed` estiver definido. No caso de eventos de atualização e do jogo, também retorna se nenhum comportamento estiver ativo.
2. Chama `StartEpochTimer()`, que define `VMData.Current`, reabastece a cota de processamento e aciona o limite de tempo (veja [Limites](limits.md#compute-budget)).
3. Converte os argumentos, grava os dados na memória do módulo e invoca a função exportada.
4. Chama `StopEpochTimer()`, que desconta o tempo gasto da cota e coloca a thread do temporizador em espera.

Nesta build, apenas a inicialização, a criação e a desserialização capturam `TrapException`. Uma interrupção do WASM durante um evento normal aparece no log do Unity sem marcar a máquina virtual como tendo falhado.

## Tratamento de exceções

Cada binding coloca seu código dentro de um `try`/`catch` e encaminha as exceções a `WasmBindingUtils.RaiseException`.

```csharp
catch (Exception exception) {
    WasmBindingUtils.RaiseException(current, exception, "Transform_set_position_1");
}
```

`RaiseException` registra a exceção como erro no log e procura um ID numérico para o tipo da exceção, percorrendo seus tipos base. Depois, usa `scripting_alloc` para gravar a mensagem em UTF-8 na memória do módulo e chama `scripting_raise_exception(id, msgPtr, msgLen)`. Nesta build, `BindingManager.Initialize` registra apenas `System.Exception`, com ID 1. Por isso, seu script sempre recebe uma exceção genérica com a mensagem do host. Se você capturar a exceção, use a mensagem para distinguir os casos.

## Encerramento

`WasmRuntimeBehaviour` encaminha `OnDestroy` ao módulo se o comportamento tiver definido o evento. Depois, `WasmVM.OnDestroy` define `Disposed`, cancela as inscrições no controlador de quadros e nos eventos do jogo, de entrada e de permissões do mundo, e remove os handlers de eventos do host. Em seguida, limpa `VMData.Current`, libera o Store e o Module e chama `WasmNetworkManager.UnregisterVM`. Ao sair do jogo, `WasmManager.OnDestroy` libera os dois linkers, o Engine e o Config e encerra a thread do temporizador.

Quando um mundo é descarregado, `WasmGlobalStateGuards.RestoreAll()` também restaura o estado global que os scripts do mundo alteraram (veja [Limites](limits.md#guards)).

## Código-fonte

| Tipo | Responsabilidades |
| --- | --- |
| `WasmVM` | Inicialização, cache do módulo, eventos, cota de processamento e encerramento |
| `WasmRuntimeBehaviour` | Callbacks do Unity para cada comportamento |
| `VMData` | Dados da máquina virtual que os bindings leem |
| `WasmBindingUtils` | `RaiseException` |
| `WasmScriptingBridge` | Integração com o carregamento do conteúdo e escolha do linker |

## Leia também

[Eventos](events.md) traz a lista de eventos que você pode usar nos scripts. [Arquitetura](architecture.md) mostra como as partes do sistema se conectam. [Permissões](permissions.md) explica quais exceções um binding pode lançar.
