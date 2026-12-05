---
title: Жизненный цикл среды выполнения
description: Как CVR запускает модуль WASM из WasmVMAnchor, передаёт ему события и освобождает ресурсы после завершения работы.
tags: [wasm, lifecycle]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "a866cb8f0407"
---

Жизненный цикл скрипта начинается с `WasmVMAnchor` на корневом объекте контента. В нём хранится скомпилированный `WasmModuleAsset`. При загрузке контента CVR добавляет `WasmVM`, загружает или компилирует модуль, создаёт его экземпляр с компоновщиком для миров или предметов и вызывает `scripting_create_instance` и `scripting_deserialize_instance` для каждого компонента. Дальше хост передаёт скрипту события Unity, физики и игры, вызывая экспортированные функции `scripting_call_*`.

## Этапы

1. На этапе [сборки](build-pipeline.md) CCK компилирует ваш код C# в `Assets/WasmModule.wasm`, заменяет каждый `WasmBehaviour` на `WasmRuntimeBehaviour` и заполняет `WasmVMAnchor` (`behaviourInfos`, `moduleAsset`, `definedGameEvents`, `bindingVersion`).
2. При загрузке контента `WasmScriptingBridge` подключается к двум путям загрузки. Для предметов и аватаров задача загрузчика контента (`SetupWasmOnGameObject`) вызывает `WasmVM.Setup` с `WasmManager.PropLinker`. Для мира после события загрузки сцены запускается `SetupWasmInScene` с `WasmManager.WorldLinker` для всех компонентов `WasmRuntimeBehaviour`, собранных при фильтрации мира.
3. При инициализации виртуальной машины загружается модуль, создаются Store и экземпляр модуля, вызываются экспортированные функции инициализации, затем создаётся и десериализуется каждый компонент.
4. При рассылке событий обработчики Unity в `WasmVM` и `WasmRuntimeBehaviour`, как и игровые события CVR, вызывают функции модуля WASM.
5. При освобождении ресурсов `WasmVM.OnDestroy` освобождает Store и Module. При выходе из игры `WasmManager.OnDestroy` освобождает компоновщики, Engine и Config.

Если мир обработан слишком поздно (`FilteredInCVRWorldAwake` имеет значение false), подсистема записывает в журнал "World processing was done late, WASM will not be available for this world." и пропускает инициализацию.

## Инициализация виртуальной машины

Сокращённый код метода `WasmVM.Setup` из `WasmVM` выглядит так.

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

Для предметов и аватаров модуль загружается и заглушки добавляются в фоновой задаче загрузчика контента. Экземпляр модуля создаётся в главном потоке, где выполняются и все вызовы его функций. Если при инициализации возникает исключение, оно попадает в журнал, а виртуальная машина получает флаг `IsCrashed`.

### Кеш модуля

`LoadCachedWasmModule` вычисляет хеш байтов модуля по алгоритму FNV-1a и ищет сериализованный модуль в каталоге кеша контента. Если модуль найден, его загружает `Module.DeserializeFile`. Если клиент запущен через Wine или Proton, для чтения из массива байтов используется `Module.Deserialize`. Если модуля в кеше нет, `Module.FromBytes` компилирует его, а результат `module.Serialize()` сохраняется в кеше. При ошибке чтения кеша модуль тоже компилируется заново.

### Добавление заглушек

`FillNonLinkedWithEmptyStubs` перебирает импортируемые функции модуля и для каждой функции, которую не предоставляет компоновщик, подставляет заглушку. Она обнуляет ячейки для возвращаемых значений. Поэтому модуль предмета загружается, даже если импортирует функцию, доступную только в мирах, а модуль, собранный с более новой версией CCK, запускается на более старом клиенте.

## Создание экземпляра компонента

```csharp
long handle = _data.AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true);
_createInstance(handle, behaviour.info.behaviourId);

int state = behaviour.serializationData.MarshalSerializedObject(_data);
_deserializeInstance(handle, state);
```

`behaviourId` хранит индекс класса компонента в сборке. `WasmBuildProcessor` сортирует классы по хешу их имён, вычисленному по алгоритму FNV-1a, и нумерует их с нуля. Модуль WASM по идентификатору создаёт экземпляр нужного производного класса. При ловушке WASM в любом из двух вызовов в журнал пишется "WasmVM threw a trap exception", выставляется флаг `IsCrashed`, а компонент `WasmVM` отключается.

Компоненты, добавленные во время выполнения через `WasmUtils.AddWasmBehaviour`, инициализируются через `WasmRuntimeBehaviour.LateInitialize`.

## Экспортированные функции для событий

`WasmVM.InitializeEvents` один раз находит перечисленные ниже экспортированные функции модуля и кеширует их.

### Жизненный цикл Unity

События отдельных компонентов (`Awake`, `Start`, `OnEnable`, `OnDisable`, `OnDestroy`, события рендеринга и мыши и так далее) проходят через одну экспортированную функцию `scripting_call_event(handle, scriptEventId)`. Значение `scriptEventId` берётся из `WasmScripting.Enums.ScriptEvent`.

Для событий обновления один вызов охватывает все активные компоненты сразу.

| Экспортированная функция модуля | Откуда вызывается |
| --- | --- |
| `scripting_call_update(behavioursPtr, count)` | `WasmVM.Update` |
| `scripting_call_post_update(...)` | `CVRFrameDriver.OnPostUpdate` |
| `scripting_call_late_update(...)` | `WasmVM.LateUpdate` |
| `scripting_call_post_late_update(...)` | `CVRFrameDriver.OnPostLateUpdate` |
| `scripting_call_fixed_update(...)` | `WasmVM.FixedUpdate` |
| `scripting_call_post_fixed_update(...)` | `CVRFrameDriver.OnPostFixedUpdate` |

Здесь `behavioursPtr` указывает на массив `long[count]` с дескрипторами компонентов. Хост выделяет память под этот массив в модуле при каждом вызове.

### Физика

| Экспортированная функция модуля | Событие |
| --- | --- |
| `scripting_call_on_collision_enter(handle, collisionHandle)` | `OnCollisionEnter` |
| `scripting_call_on_collision_stay(handle, collisionHandle)` | `OnCollisionStay` |
| `scripting_call_on_collision_exit(handle, collisionHandle)` | `OnCollisionExit` |
| `scripting_call_on_trigger_enter(handle, colliderHandle, colliderTypeId)` | `OnTriggerEnter` |
| `scripting_call_on_trigger_stay(handle, colliderHandle, colliderTypeId)` | `OnTriggerStay` |
| `scripting_call_on_trigger_exit(handle, colliderHandle, colliderTypeId)` | `OnTriggerExit` |

Идентификатор `colliderTypeId` берётся из `TypeMap`, чтобы модуль мог создать обёртку нужного типа коллайдера.

### События скриптов

Перенастроенные UnityEvents и `TriggerScriptEvent` используют следующие функции.

| Экспортированная функция модуля | Аргумент |
| --- | --- |
| `scripting_call_trigger_script_event(handle, namePtr, nameLen)` | без аргумента |
| `scripting_call_trigger_script_event_string(handle, namePtr, nameLen, argPtr, argLen)` | string |
| `scripting_call_trigger_script_event_int(handle, namePtr, nameLen, value)` | int |
| `scripting_call_trigger_script_event_float(handle, namePtr, nameLen, value)` | float |
| `scripting_call_trigger_script_event_bool(handle, namePtr, nameLen, value)` | bool в виде i32 |
| `scripting_call_trigger_script_event_object(handle, namePtr, nameLen, objHandle, objTypeId)` | объект с обёрткой |
| `scripting_call_on_delegate_invoke(delegateId, argsPtr)` | подписки на события на стороне хоста |

### Игровые события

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

Виртуальная машина подписывается на игровое событие, только если хотя бы у одного компонента в модуле задан его обработчик (`WasmVMAnchor.definedGameEvents`). Полный список доступных событий есть в разделе [События](events.md).

## Порядок действий при вызове

При каждой рассылке событий виртуальная машина выполняет четыре шага.

1. Сразу выходит, если выставлен флаг `IsCrashed`. Для событий обновления и игровых событий она также выходит, если ни один компонент не активен.
2. Вызывает `StartEpochTimer()`. Тот задаёт `VMData.Current`, пополняет запас вычислительного времени и включает отсчёт лимита (см. [Ограничения](limits.md#compute-budget)).
3. Выполняет маршалинг аргументов в память модуля и вызывает экспортированную функцию.
4. Вызывает `StopEpochTimer()`. Тот вычитает потраченное время из запаса и приостанавливает поток таймера.

В этой сборке `TrapException` перехватывается только при инициализации виртуальной машины, создании и десериализации экземпляров. При ловушке WASM в обычном событии ошибка попадает в журнал Unity, а виртуальная машина не помечается как аварийно завершившая работу.

## Передача исключений

Тело каждой привязки обёрнуто в `try`/`catch`. Исключения передаются в `WasmBindingUtils.RaiseException`.

```csharp
catch (Exception exception) {
    WasmBindingUtils.RaiseException(current, exception, "Transform_set_position_1");
}
```

`RaiseException` записывает исключение в журнал как ошибку, ищет числовой идентификатор по типу исключения и его базовым типам, записывает сообщение в UTF-8 в память модуля с помощью `scripting_alloc` и вызывает `scripting_raise_exception(id, msgPtr, msgLen)`. В этой сборке `BindingManager.Initialize` регистрирует только `System.Exception` с идентификатором 1, поэтому скрипт всегда получает исключение общего типа с сообщением хоста. Если вы перехватываете такие исключения, определяйте причину по тексту сообщения.

## Освобождение ресурсов

`WasmRuntimeBehaviour` передаёт `OnDestroy` в модуль WASM, если у компонента есть соответствующий обработчик. Затем `WasmVM.OnDestroy` выставляет флаг `Disposed`, отменяет подписки на события драйвера кадров, игры, ввода и разрешений мира, отсоединяет обработчики событий хоста, очищает `VMData.Current`, освобождает Store и Module и вызывает `WasmNetworkManager.UnregisterVM`. При выходе из игры `WasmManager.OnDestroy` освобождает оба компоновщика, Engine и Config и останавливает поток таймера.

При выгрузке мира `WasmGlobalStateGuards.RestoreAll()` также восстанавливает глобальное состояние, которое изменили скрипты мира (см. [Ограничения](limits.md#guards)).

## Исходный код

| Источник | Содержимое |
| --- | --- |
| `WasmVM` | Инициализация, кеш модуля, события, запас вычислительного времени, освобождение ресурсов |
| `WasmRuntimeBehaviour` | Обработчики Unity для отдельных компонентов |
| `VMData` | Данные виртуальной машины, которые читают привязки |
| `WasmBindingUtils` | `RaiseException` |
| `WasmScriptingBridge` | Подключение к загрузчику контента и выбор компоновщика |

## См. также

В разделе [События](events.md) перечислены события, которые можно обрабатывать в скриптах. В разделе [Архитектура](architecture.md) описано, как связаны компоненты системы, а в разделе [Разрешения и контроль доступа](permissions.md) разобраны исключения, которые могут выбрасывать привязки.
