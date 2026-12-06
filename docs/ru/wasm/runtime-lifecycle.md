---
title: Жизненный цикл среды выполнения
description: Загрузка модуля WASM из WasmVMAnchor, передача событий от хоста и освобождение ресурсов в CVR.
tags: [wasm, lifecycle]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "a866cb8f0407"
---

Запуск скрипта начинается с компонента `WasmVMAnchor`, который расположен на корневом объекте контента и хранит скомпилированный модуль `WasmModuleAsset`. При загрузке контента CVR добавляет `WasmVM`, загружает или компилирует модуль и создаёт его экземпляр с помощью компоновщика для миров или для предметов. Затем CVR вызывает `scripting_create_instance` и `scripting_deserialize_instance` для каждого компонента WASM. С этого момента хост передаёт скрипту события Unity, физики и игры через экспортированные функции `scripting_call_*`.

## Этапы жизненного цикла [#stages]

1. Во время [сборки](build-pipeline.md) CCK компилирует код C# в `Assets/WasmModule.wasm`, заменяет каждый `WasmBehaviour` на `WasmRuntimeBehaviour` и заполняет поля компонента `WasmVMAnchor` (`behaviourInfos`, `moduleAsset`, `definedGameEvents`, `bindingVersion`).
2. `WasmScriptingBridge` подключает WASM к загрузке контента двумя способами. Для предметов и аватаров задача загрузчика контента (`SetupWasmOnGameObject`) вызывает `WasmVM.Setup` с компоновщиком `WasmManager.PropLinker`. В мире после события загрузки сцены вызывается `SetupWasmInScene` с компоновщиком `WasmManager.WorldLinker` для всех компонентов `WasmRuntimeBehaviour`, найденных при фильтрации мира.
3. При инициализации виртуальная машина загружает модуль, создаёт хранилище Store и экземпляр модуля, затем вызывает экспортированные функции инициализации, создаёт каждый компонент и десериализует его состояние.
4. При рассылке событий функции модуля WASM вызываются как из обработчиков Unity в `WasmVM` и `WasmRuntimeBehaviour`, так и при игровых событиях CVR.
5. За освобождение Store и Module отвечает `WasmVM.OnDestroy`, а при выходе из игры `WasmManager.OnDestroy` освобождает компоновщики, Engine и Config.

Если обработка мира завершилась слишком поздно (`FilteredInCVRWorldAwake` имеет значение false), подсистема записывает в журнал сообщение "World processing was done late, WASM will not be available for this world." и пропускает инициализацию WASM целиком.

## Инициализация виртуальной машины [#setup-per-vm]

Ниже приведена сокращённая реализация `WasmVM.Setup` из класса `WasmVM`.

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

Для предметов и аватаров загрузчик контента загружает модуль и подставляет заглушки в фоновой задаче, а экземпляр модуля создаётся в главном потоке, где затем выполняются все вызовы его функций. Если при инициализации возникает исключение, оно попадает в журнал, а у виртуальной машины устанавливается флаг `IsCrashed`.

### Кеш модуля [#module-cache]

`LoadCachedWasmModule` вычисляет хеш содержимого модуля по алгоритму FNV-1a и ищет сериализованный модуль в каталоге кеша контента. Если в кеше есть нужный модуль, он загружается через `Module.DeserializeFile`, а при запуске клиента через Wine или Proton десериализуется из массива байтов с помощью `Module.Deserialize`. Если записи нет или прочитать её не удалось, модуль компилируется через `Module.FromBytes`, а результат `module.Serialize()` записывается в кеш.

### Подстановка заглушек [#stub-filling]

`FillNonLinkedWithEmptyStubs` проверяет, какие из импортируемых модулем функций предоставляет компоновщик. Для каждой функции, которой у компоновщика нет, метод подставляет заглушку, обнуляющую ячейки возвращаемых значений. Благодаря этому модуль предмета загружается, даже если импортирует функцию, доступную только в мирах, а модуль, собранный с более новой версией CCK, может выполняться на более старом клиенте.

## Создание экземпляров компонентов [#per-behaviour-instantiation]

```csharp
long handle = _data.AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true);
_createInstance(handle, behaviour.info.behaviourId);

int state = behaviour.serializationData.MarshalSerializedObject(_data);
_deserializeInstance(handle, state);
```

`behaviourId` содержит индекс класса компонента в сборке. При сборке `WasmBuildProcessor` сортирует классы по хешам их имён, рассчитанным по алгоритму FNV-1a, и присваивает им номера начиная с нуля, чтобы модуль WASM мог по этому индексу создать экземпляр нужного производного класса. Если в одном из двух вызовов срабатывает ловушка WASM, в журнал попадает сообщение "WasmVM threw a trap exception", у виртуальной машины устанавливается флаг `IsCrashed`, а компонент `WasmVM` отключается.

Компоненты, добавленные во время выполнения с помощью `WasmUtils.AddWasmBehaviour`, инициализируются отдельно, через `WasmRuntimeBehaviour.LateInitialize`.

## Экспортированные функции для событий [#event-export-table]

`WasmVM.InitializeEvents` один раз находит перечисленные ниже функции, экспортированные модулем, и кеширует результат поиска.

### Жизненный цикл Unity [#unity-lifecycle]

Все события отдельного компонента, включая `Awake`, `Start`, `OnEnable`, `OnDisable`, `OnDestroy`, события рендеринга и мыши, передаются через общую экспортированную функцию `scripting_call_event(handle, scriptEventId)`, которая принимает идентификатор `scriptEventId` из перечисления `WasmScripting.Enums.ScriptEvent`.

Событие обновления передаётся всем активным компонентам за один вызов.

| Экспортированная функция модуля | Откуда вызывается |
| --- | --- |
| `scripting_call_update(behavioursPtr, count)` | `WasmVM.Update` |
| `scripting_call_post_update(...)` | `CVRFrameDriver.OnPostUpdate` |
| `scripting_call_late_update(...)` | `WasmVM.LateUpdate` |
| `scripting_call_post_late_update(...)` | `CVRFrameDriver.OnPostLateUpdate` |
| `scripting_call_fixed_update(...)` | `WasmVM.FixedUpdate` |
| `scripting_call_post_fixed_update(...)` | `CVRFrameDriver.OnPostFixedUpdate` |

Аргумент `behavioursPtr` указывает на массив `long[count]` с дескрипторами компонентов, под который хост при каждом вызове выделяет память внутри модуля.

### Физика [#physics]

| Экспортированная функция модуля | Событие |
| --- | --- |
| `scripting_call_on_collision_enter(handle, collisionHandle)` | `OnCollisionEnter` |
| `scripting_call_on_collision_stay(handle, collisionHandle)` | `OnCollisionStay` |
| `scripting_call_on_collision_exit(handle, collisionHandle)` | `OnCollisionExit` |
| `scripting_call_on_trigger_enter(handle, colliderHandle, colliderTypeId)` | `OnTriggerEnter` |
| `scripting_call_on_trigger_stay(handle, colliderHandle, colliderTypeId)` | `OnTriggerStay` |
| `scripting_call_on_trigger_exit(handle, colliderHandle, colliderTypeId)` | `OnTriggerExit` |

По идентификатору `colliderTypeId`, полученному из `TypeMap`, модуль определяет конкретный тип коллайдера и создаёт для него обёртку.

### События скриптов [#script-events]

Через следующие функции в модуль поступают вызовы от событий UnityEvent с переназначенными обработчиками и от `TriggerScriptEvent`.

| Экспортированная функция модуля | Аргумент |
| --- | --- |
| `scripting_call_trigger_script_event(handle, namePtr, nameLen)` | без аргумента |
| `scripting_call_trigger_script_event_string(handle, namePtr, nameLen, argPtr, argLen)` | string |
| `scripting_call_trigger_script_event_int(handle, namePtr, nameLen, value)` | int |
| `scripting_call_trigger_script_event_float(handle, namePtr, nameLen, value)` | float |
| `scripting_call_trigger_script_event_bool(handle, namePtr, nameLen, value)` | bool в виде i32 |
| `scripting_call_trigger_script_event_object(handle, namePtr, nameLen, objHandle, objTypeId)` | объект с обёрткой |
| `scripting_call_on_delegate_invoke(delegateId, argsPtr)` | подписки на события на стороне хоста |

### Игровые события [#game-events]

| Экспортированная функция модуля | Назначение |
| --- | --- |
| `CVR_WasmBehaviour_OnPlayerEvent(behavioursPtr, count, playerHandle, scriptEventId)` | `OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned`, события триггеров и столкновений игрока |
| `CVR_WasmBehaviour_OnPropEvent(behavioursPtr, count, propHandle, scriptEventId)` | `OnPropSpawned`, `OnPropDespawned` |
| `CVR_WasmBehaviour_OnPropTriggerEvent(handle, propHandle, colliderHandle, scriptEventId)` | события триггеров предмета |
| `CVR_WasmBehaviour_OnPropCollisionEvent(handle, propHandle, collisionHandle, scriptEventId)` | события столкновений предмета |
| `CVR_WasmBehaviour_OnPortalEvent(behavioursPtr, count, portalHandle, scriptEventId)` | `OnPortalCreated`, `OnPortalDestroyed` |
| `CVR_WasmBehaviour_OnInstanceOwnerChanged(behavioursPtr, count, playerHandle)` | `OnInstanceOwnerChange` срабатывает только при смене владельца экземпляра мира. В текущей сборке игры `Networking.GetInstanceOwner()` не возвращает действительного игрока, поэтому не используйте его для управления общим состоянием (см. [Сетевой обмен](networking.md#authority-patterns)) |
| `CVR_WasmBehaviour_OnInputReady(behavioursPtr, count)` | `OnInputReady` |
| `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` | входящее сетевое сообщение |
| `CVR_WorldPermissions_OnWorldPermissionsChanged(structPtr)` | только для виртуальных машин миров |
| `CVR_Input_GetInputPointer() -> i32` | при инициализации один раз считывается адрес, по которому хост записывает `CVRInputStruct` |

Виртуальная машина подписывается только на те игровые события, для которых хотя бы один компонент модуля объявляет обработчик (`WasmVMAnchor.definedGameEvents`). Полный список событий, доступных в скриптах, приведён на странице [«События»](events.md).

## Порядок действий при вызове [#per-call-sequence]

Виртуальная машина обрабатывает каждый вызов при рассылке событий в одном и том же порядке.

1. Завершает вызов досрочно, если установлен флаг `IsCrashed`. Для событий обновления и игровых событий вызов также завершается, если нет активных компонентов.
2. Вызывает `StartEpochTimer()`, который задаёт `VMData.Current`, пополняет запас вычислительного времени и запускает отсчёт времени, отведённого на вызов (см. раздел [о лимите вычислительного времени](limits.md#compute-budget)).
3. Преобразует аргументы, записывает их в память модуля и вызывает экспортированную функцию.
4. Вызывает `StopEpochTimer()`, который вычитает затраченное время из запаса и приостанавливает поток таймера.

В текущей сборке игра перехватывает `TrapException` только при инициализации виртуальной машины, а также при создании и десериализации экземпляров. Если ловушка WASM срабатывает при обработке обычного события, ошибка попадает в журнал Unity, но виртуальная машина не получает отметку о сбое.

## Передача исключений [#exception-flow]

Тело каждой привязки заключено в блок `try`/`catch`, который передаёт перехваченные исключения в `WasmBindingUtils.RaiseException`.

```csharp
catch (Exception exception) {
    WasmBindingUtils.RaiseException(current, exception, "Transform_set_position_1");
}
```

Метод `RaiseException` заносит исключение в журнал как ошибку и ищет соответствующий числовой идентификатор, проверяя тип исключения и его базовые типы. Затем метод выделяет память в модуле с помощью `scripting_alloc`, записывает туда сообщение в кодировке UTF-8 и вызывает `scripting_raise_exception(id, msgPtr, msgLen)`. В текущей сборке `BindingManager.Initialize` регистрирует только `System.Exception` с идентификатором 1, поэтому скрипт всегда получает исключение этого общего типа с сообщением хоста. При перехвате таких исключений определяйте причину по тексту сообщения, поскольку тип у них один и тот же.

## Освобождение ресурсов [#teardown]

`WasmRuntimeBehaviour` передаёт событие `OnDestroy` в модуль WASM, если компонент объявляет соответствующий обработчик. После этого `WasmVM.OnDestroy` устанавливает флаг `Disposed`, отменяет подписки на события драйвера кадров, игровые события, события ввода и изменения разрешений мира, а также отсоединяет обработчики событий хоста. Затем метод очищает `VMData.Current`, освобождает Store и Module и вызывает `WasmNetworkManager.UnregisterVM`. При выходе из игры `WasmManager.OnDestroy` освобождает оба компоновщика, Engine и Config, а также останавливает поток таймера.

Когда мир выгружается, `WasmGlobalStateGuards.RestoreAll()` также отменяет изменения глобального состояния, внесённые скриптами мира (см. раздел [о проверках глобального состояния](limits.md#guards)).

## Исходный код [#source]

| Источник | Содержимое |
| --- | --- |
| `WasmVM` | Инициализация, кеш модуля, события, запас вычислительного времени, освобождение ресурсов |
| `WasmRuntimeBehaviour` | Обработчики Unity для отдельных компонентов |
| `VMData` | Данные виртуальной машины, которые читают привязки |
| `WasmBindingUtils` | `RaiseException` |
| `WasmScriptingBridge` | Подключение к загрузчику контента и выбор компоновщика |

## См. также [#related]

Список событий для скриптов приведён на странице [«События»](events.md), а устройство системы и связи между её компонентами описаны на странице [«Архитектура»](architecture.md). Об исключениях, которые могут выбрасывать привязки, говорится на странице [«Разрешения и контроль доступа»](permissions.md).
