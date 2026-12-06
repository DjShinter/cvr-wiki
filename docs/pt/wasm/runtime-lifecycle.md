---
title: Ciclo de vida em tempo de execução
description: Carregamento do módulo WASM referenciado pelo WasmVMAnchor, disparo de eventos pelo host e encerramento do script no CVR.
tags: [wasm, lifecycle]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "a866cb8f0407"
---

O ciclo de vida de um script começa no `WasmVMAnchor`, que guarda o `WasmModuleAsset` compilado na raiz do conteúdo. Durante o carregamento do conteúdo, o CVR adiciona um `WasmVM` e carrega ou compila o módulo. Depois de instanciar o módulo com o linker de mundos ou de props, o CVR chama `scripting_create_instance` e `scripting_deserialize_instance` para cada comportamento. Com os comportamentos inicializados, o host chama as funções exportadas `scripting_call_*` para encaminhar ao script os eventos do Unity, da física e do jogo.

## Etapas [#stages]

1. Durante a build, o [pipeline de build](build-pipeline.md) compila o código C# em `Assets/WasmModule.wasm`, substitui cada `WasmBehaviour` por um `WasmRuntimeBehaviour` e preenche o `WasmVMAnchor` (`behaviourInfos`, `moduleAsset`, `definedGameEvents`, `bindingVersion`).
2. No carregamento do conteúdo, `WasmScriptingBridge` integra a inicialização por dois caminhos. Para props e avatares, uma tarefa do carregador de conteúdo (`SetupWasmOnGameObject`) chama `WasmVM.Setup` com `WasmManager.PropLinker`. Para mundos, `SetupWasmInScene` é executado após o evento de carregamento da cena e usa `WasmManager.WorldLinker` para todos os componentes `WasmRuntimeBehaviour` encontrados durante a filtragem do mundo.
3. Para inicializar a máquina virtual, o host carrega o módulo, cria o Store e instancia o módulo. Em seguida, chama as funções de inicialização exportadas, cria os comportamentos e desserializa o estado de cada um.
4. Os callbacks do Unity em `WasmVM` e `WasmRuntimeBehaviour` e os eventos do jogo dão origem a chamadas ao módulo.
5. No encerramento, `WasmVM.OnDestroy` libera o Store e o Module. Quando o jogo é fechado, `WasmManager.OnDestroy` libera os linkers, o Engine e o Config.

Se o processamento do mundo ocorrer tarde demais (`FilteredInCVRWorldAwake` é falso), o código de integração registra no log a mensagem "World processing was done late, WASM will not be available for this world." e omite toda a inicialização.

## Inicialização de cada máquina virtual [#setup-per-vm]

O trecho abaixo resume `WasmVM.Setup`, método de `WasmVM`.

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

Para props e avatares, o carregador de conteúdo usa uma thread de trabalho para carregar o módulo e associar implementações vazias às importações sem binding, enquanto a instanciação e todas as chamadas ao módulo ocorrem na thread principal. Se houver uma exceção durante a inicialização, o host a registra no log e sinaliza a falha da máquina virtual com `IsCrashed`.

### Cache de módulos [#module-cache]

`LoadCachedWasmModule` calcula o hash FNV-1a dos bytes do módulo e procura a versão serializada no diretório de cache do conteúdo. Se a versão estiver no cache, o método a carrega com `Module.DeserializeFile` ou, quando o cliente é executado no Wine ou no Proton, lê um array de bytes e usa `Module.Deserialize`. Se o módulo estiver fora do cache, o método o compila com `Module.FromBytes` e grava no cache o resultado de `module.Serialize()`. Uma falha na leitura do cache também leva à compilação do módulo.

### Implementações vazias para importações sem binding [#stub-filling]

`FillNonLinkedWithEmptyStubs` percorre as funções importadas pelo módulo e, para cada importação que o linker não define, fornece uma implementação vazia que zera os espaços reservados aos valores de retorno. Com isso, um módulo de prop pode ser carregado mesmo quando importa uma função exclusiva de mundos, e um módulo compilado com um CCK mais recente pode ser executado em um cliente mais antigo.

## Instanciação de cada comportamento [#per-behaviour-instantiation]

```csharp
long handle = _data.AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true);
_createInstance(handle, behaviour.info.behaviourId);

int state = behaviour.serializationData.MarshalSerializedObject(_data);
_deserializeInstance(handle, state);
```

`behaviourId` é o índice que identifica a classe do comportamento na build e permite ao módulo instanciar a subclasse correspondente. Para atribuir esses índices, `WasmBuildProcessor` ordena as classes pelo hash FNV-1a de seus nomes e as numera a partir de 0. Se qualquer uma das duas chamadas sofrer uma interrupção do WASM, o host registra "WasmVM threw a trap exception" no log, define `IsCrashed` e desabilita o componente `WasmVM`.

Quando `WasmUtils.AddWasmBehaviour` adiciona um comportamento em tempo de execução, a inicialização passa por `WasmRuntimeBehaviour.LateInitialize`.

## Funções exportadas para eventos [#event-export-table]

`WasmVM.InitializeEvents` localiza as funções exportadas a seguir uma única vez e guarda as referências em cache.

### Ciclo de vida do Unity [#unity-lifecycle]

Os eventos destinados a um comportamento específico (`Awake`, `Start`, `OnEnable`, `OnDisable`, `OnDestroy`, eventos de renderização e de mouse, entre outros) passam todos pela função exportada `scripting_call_event(handle, scriptEventId)`, que recebe em `scriptEventId` um valor de `WasmScripting.Enums.ScriptEvent`.

Para cada evento de atualização, basta uma chamada para encaminhar o evento a todos os comportamentos ativos.

| Função exportada pelo módulo | Origem da chamada |
| --- | --- |
| `scripting_call_update(behavioursPtr, count)` | `WasmVM.Update` |
| `scripting_call_post_update(...)` | `CVRFrameDriver.OnPostUpdate` |
| `scripting_call_late_update(...)` | `WasmVM.LateUpdate` |
| `scripting_call_post_late_update(...)` | `CVRFrameDriver.OnPostLateUpdate` |
| `scripting_call_fixed_update(...)` | `WasmVM.FixedUpdate` |
| `scripting_call_post_fixed_update(...)` | `CVRFrameDriver.OnPostFixedUpdate` |

O argumento `behavioursPtr` aponta para um `long[count]` com os identificadores internos dos comportamentos. A cada chamada, o host aloca esse array na memória do módulo.

### Física [#physics]

| Função exportada pelo módulo | Evento |
| --- | --- |
| `scripting_call_on_collision_enter(handle, collisionHandle)` | `OnCollisionEnter` |
| `scripting_call_on_collision_stay(handle, collisionHandle)` | `OnCollisionStay` |
| `scripting_call_on_collision_exit(handle, collisionHandle)` | `OnCollisionExit` |
| `scripting_call_on_trigger_enter(handle, colliderHandle, colliderTypeId)` | `OnTriggerEnter` |
| `scripting_call_on_trigger_stay(handle, colliderHandle, colliderTypeId)` | `OnTriggerStay` |
| `scripting_call_on_trigger_exit(handle, colliderHandle, colliderTypeId)` | `OnTriggerExit` |

O módulo usa o `colliderTypeId` fornecido por `TypeMap` para criar um wrapper que corresponda ao tipo concreto do collider.

### Eventos de script [#script-events]

As funções da tabela atendem aos UnityEvents redirecionados e às chamadas a `TriggerScriptEvent`.

| Função exportada pelo módulo | Argumento |
| --- | --- |
| `scripting_call_trigger_script_event(handle, namePtr, nameLen)` | Nenhum |
| `scripting_call_trigger_script_event_string(handle, namePtr, nameLen, argPtr, argLen)` | string |
| `scripting_call_trigger_script_event_int(handle, namePtr, nameLen, value)` | Inteiro (int) |
| `scripting_call_trigger_script_event_float(handle, namePtr, nameLen, value)` | Valor de ponto flutuante (float) |
| `scripting_call_trigger_script_event_bool(handle, namePtr, nameLen, value)` | Booleano (bool) representado como i32 |
| `scripting_call_trigger_script_event_object(handle, namePtr, nameLen, objHandle, objTypeId)` | Objeto representado por um wrapper |
| `scripting_call_on_delegate_invoke(delegateId, argsPtr)` | Inscrições em eventos no host |

### Eventos do jogo [#game-events]

| Função exportada pelo módulo | Uso |
| --- | --- |
| `CVR_WasmBehaviour_OnPlayerEvent(behavioursPtr, count, playerHandle, scriptEventId)` | `OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned` e eventos de gatilho e colisão de jogadores |
| `CVR_WasmBehaviour_OnPropEvent(behavioursPtr, count, propHandle, scriptEventId)` | `OnPropSpawned`, `OnPropDespawned` |
| `CVR_WasmBehaviour_OnPropTriggerEvent(handle, propHandle, colliderHandle, scriptEventId)` | Eventos de gatilho de props |
| `CVR_WasmBehaviour_OnPropCollisionEvent(handle, propHandle, collisionHandle, scriptEventId)` | Eventos de colisão de props |
| `CVR_WasmBehaviour_OnPortalEvent(behavioursPtr, count, portalHandle, scriptEventId)` | `OnPortalCreated`, `OnPortalDestroyed` |
| `CVR_WasmBehaviour_OnInstanceOwnerChanged(behavioursPtr, count, playerHandle)` | `OnInstanceOwnerChange`, apenas quando o proprietário muda. Evite determinar a autoridade com `Networking.GetInstanceOwner()`, pois o método não retorna um jogador válido na build atual do jogo (consulte [Rede](networking.md#authority-patterns)). |
| `CVR_WasmBehaviour_OnInputReady(behavioursPtr, count)` | `OnInputReady` |
| `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` | Mensagem recebida pela rede |
| `CVR_WorldPermissions_OnWorldPermissionsChanged(structPtr)` | Apenas máquinas virtuais de mundos |
| `CVR_Input_GetInputPointer() -> i32` | Endereço consultado uma só vez na inicialização, no qual o host grava `CVRInputStruct` |

O host só se inscreve em um evento do jogo se pelo menos um comportamento do módulo definir esse evento (`WasmVMAnchor.definedGameEvents`). A lista completa de eventos disponíveis aos autores de scripts está em [Eventos](events.md).

## Sequência de cada chamada [#per-call-sequence]

O host segue as mesmas quatro etapas a cada disparo.

1. Retorna de imediato se `IsCrashed` estiver definido ou, no caso dos eventos de atualização e do jogo, se não houver nenhum comportamento ativo.
2. Chama `StartEpochTimer()`, que define `VMData.Current`, repõe o saldo da cota de processamento e ativa o limite de processamento da chamada (consulte [Limites](limits.md#compute-budget)).
3. Converte os argumentos para gravá-los na memória do módulo e então chama a função exportada.
4. Chama `StopEpochTimer()` para descontar da cota o tempo consumido e colocar a thread do temporizador em espera.

Nesta build, a captura de `TrapException` se limita à inicialização da máquina virtual, à criação de comportamentos e à desserialização. Durante um evento normal, uma interrupção do WASM aparece no log do Unity sem sinalizar falha na máquina virtual.

## Tratamento de exceções [#exception-flow]

Cada binding executa o próprio código em um bloco `try`/`catch` e encaminha as exceções capturadas a `WasmBindingUtils.RaiseException`.

```csharp
catch (Exception exception) {
    WasmBindingUtils.RaiseException(current, exception, "Transform_set_position_1");
}
```

`RaiseException` registra a exceção como erro no log e percorre a hierarquia do tipo da exceção em busca de um ID numérico. Em seguida, usa `scripting_alloc` para gravar a mensagem em UTF-8 na memória do módulo e chama `scripting_raise_exception(id, msgPtr, msgLen)`. Como nesta build `BindingManager.Initialize` só registra `System.Exception`, com ID 1, o script sempre recebe uma exceção genérica com a mensagem do host. Ao capturar uma dessas exceções, use o texto da mensagem para distinguir os casos, pois todos chegam com o mesmo tipo.

## Encerramento [#teardown]

`WasmRuntimeBehaviour` encaminha `OnDestroy` ao módulo quando o comportamento define esse evento. Depois, `WasmVM.OnDestroy` define `Disposed`, desfaz as inscrições no controlador de quadros e nos eventos do jogo, de entrada e de permissões do mundo e remove os manipuladores de eventos do host. O método então limpa `VMData.Current`, libera o Store e o Module e chama `WasmNetworkManager.UnregisterVM`. No encerramento do jogo, `WasmManager.OnDestroy` libera os dois linkers, o Engine e o Config e encerra a thread do temporizador.

Ao descarregar um mundo, o jogo também usa `WasmGlobalStateGuards.RestoreAll()` para restaurar o estado global alterado pelos scripts do mundo (consulte [Limites](limits.md#guards)).

## Tipos de origem [#source]

| Tipo | Responsabilidades |
| --- | --- |
| `WasmVM` | Inicialização, cache do módulo, eventos, cota de processamento e encerramento |
| `WasmRuntimeBehaviour` | Callbacks do Unity de cada comportamento |
| `VMData` | Dados de cada máquina virtual consultados pelos bindings |
| `WasmBindingUtils` | `RaiseException` |
| `WasmScriptingBridge` | Inicialização durante o carregamento do conteúdo e seleção do linker |

## Tópicos relacionados [#related]

A lista de [eventos](events.md) reúne as opções que os autores de scripts podem usar, e a página de [arquitetura](architecture.md) descreve como os componentes do sistema se conectam. As exceções que um binding pode lançar estão em [Permissões](permissions.md).
