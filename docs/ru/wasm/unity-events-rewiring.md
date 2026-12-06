---
title: Перенастройка событий Unity
description: CCK перенастраивает постоянные обработчики событий Unity при сборке проекта, чтобы кнопки, переключатели и ползунки могли вызывать методы компонентов WASM.
tags: [wasm, unity-events]
source: "WasmBuildProcessor (Assembly-CSharp-Editor.dll)"
sourceHash: "7343b063ca07"
---

При привязке кнопки к скрипту в окне Inspector событие `UnityEvent`, на котором основаны `Button.onClick`, `Slider.onValueChanged`, триггеры CCK и другие события, сохраняет постоянный вызов. В сериализованных данных вызова хранятся ссылка на конкретный `Object` и имя метода. Поскольку при сборке CCK заменяет каждый `WasmBehaviour`, он перенастраивает и все постоянные вызовы, адресованные этому компоненту. Новой целью вызова становится `WasmRuntimeBehaviour`, а исходный метод заменяется одним из фиксированного набора методов-посредников, которые вызывают методы модуля WASM по имени.

## Таблица перенастройки [#the-rewrite-map]

При перенастройке CCK выбирает методы по таблице соответствий `WasmBuildProcessor.RewireMap`.

| Исходный тип аргумента (`m_Mode`) | Метод записи аргумента | Метод запуска вызова | Поле сериализованного аргумента |
| --- | --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject` | `m_ObjectArgument` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt` | `m_IntArgument` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat` | `m_FloatArgument` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString` | `m_StringArgument` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool` | `m_BoolArgument` |

Режим `m_Mode` задаётся одним из значений перечисления Unity `PersistentListenerMode`.

| Значение | Имя | Действие |
| --- | --- | --- |
| 0 | EventDefined | CCK берёт тип аргумента из параметра типа самого события и подставляет подходящую пару методов. Если аргумента нет, остаётся один вызов `TriggerScriptEvent`. |
| 1 | Void | Аргумента нет. CCK подставляет один вызов `TriggerScriptEvent("MethodName")`. |
| 2 | Object | CCK подставляет `set__InternalEventObjectArg` + `TriggerScriptEventObject`. |
| 3 | Int | `set__InternalEventIntArg` + `TriggerScriptEventInt`. |
| 4 | Float | `set__InternalEventFloatArg` + `TriggerScriptEventFloat`. |
| 5 | String | `set__InternalEventStringArg` + `TriggerScriptEventString`. |
| 6 | Bool | `set__InternalEventBoolArg` + `TriggerScriptEventBool`. |

## Последовательность из двух вызовов [#the-two-call-pattern]

Если режим предусматривает аргумент, обработчик сборки заменяет исходный сериализованный вызов двумя последовательными вызовами.

1. Метод записи аргумента `set__InternalEventXxxArg(value)` сохраняет в компоненте среды выполнения значение, заданное заранее или полученное от события.
2. Метод запуска вызова `TriggerScriptEventXxx("MethodName")` передаёт управление модулю WASM, который извлекает сохранённый аргумент и вызывает с ним нужный метод.

Для вызова метода записи режим от 2 до 6 выбирается по исходному типу аргумента. Метод запуска всегда вызывается в режиме `5` (String), поскольку его сериализованный аргумент представляет собой строку с именем метода.

## Заранее заданный аргумент и аргумент, переданный событием [#hardcoded-vs-event-defined-arguments]

Если в окне Inspector для события с целочисленным аргументом указано, например, `42`, Unity сохраняет это значение в сериализованных данных постоянного вызова. Для заранее заданного аргумента `isHardcoded = true`, и метод записи получает сохранённое значение без изменений.

Если значение задаёт само событие, аргумент поступает во время выполнения. Так, `Slider.onValueChanged(float)` передаёт текущее значение ползунка. В таком режиме `isHardcoded = false`, поэтому при сборке поле аргумента метода записи обнуляется, а при вызове его заполняет среда выполнения.

## `m_TargetAssemblyTypeName` [#m_targetassemblytypename]

При перенастройке каждого вызова CCK записывает в это поле `"WasmScripting.WasmRuntimeBehaviour, Assembly-CSharp"`, полное имя типа компонента среды выполнения на стороне хоста с указанием сборки. По этому имени Unity через рефлексию находит метод во время выполнения, когда исходного MonoScript уже нет.

## Обязательный атрибут `[ExternallyVisible]` [#externallyvisible-is-required]

Атрибут `WasmScripting.ExternallyVisibleAttribute` делает метод доступным для вызова извне модуля WASM. Хост вызывает метод с атрибутом `WasmScripting.ExternallyVisibleAttribute` через `TriggerScriptEvent(methodName)`. Начиная с Preview.11-WASM это единственный способ для хоста вызвать метод по имени.

Поэтому любой метод, назначенный постоянному обработчику UnityEvent, должен быть объявлен как `public` и помечен атрибутом `[ExternallyVisible]`. Это касается Button.onClick, Toggle.onValueChanged, Slider.onValueChanged, событий анимации, CVRInteractable и других подобных источников событий.

```csharp
using WasmScripting;

public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { /* wired to Button.onClick in inspector */ }
}
```

### Методы с обязательным атрибутом [#what-needs-the-attribute]

Атрибут требуется каждому методу, на который ссылается постоянный обработчик UnityEvent, даже если событие не передаёт аргументов, как `UnityEngine.UI.Button.onClick`. То же правило действует для всех методов, которые хост вызывает по имени. Среди них методы, вызываемые из `CVRInteractable`, обработчики событий `CVRPointer`, передаваемых через `TriggerScriptEvent`, и обработчики событий анимации.

### Методы и подписки без обязательного атрибута [#what-doesnt]

Методам жизненного цикла Unity (`Start`, `Update`, `LateUpdate`, `FixedUpdate`, `OnEnable`, `OnDisable`, `OnDestroy`, семейства `OnTrigger*` / `OnCollision*`) атрибут не требуется, поскольку `WasmBuildProcessor.ScanForUnityEvents` находит их по именам из перечисления. По тому же принципу обработчики игровых событий (`OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned`, `OnPropSpawned/Despawned`, `OnPlayerTriggerEnter/Stay/Exit`, `OnPlayerCollisionEnter/Stay/Exit`, `OnPropTrigger*`, `OnPropCollision*`, `OnPortalCreated/Destroyed`, `OnInstanceOwnerChange`, `OnInputReady`, `OnWorldPermissionsChanged`) обнаруживает `ScanForGameEvents`. Обработчик `OnInstanceOwnerChange` находится так же, как остальные, однако в текущей сборке игры `Networking.GetInstanceOwner()` не возвращает реального игрока. Выбор игрока, который управляет общим состоянием, не должен зависеть от владельца экземпляра. Рабочая схема приведена в разделе [Сетевой обмен](networking.md#authority-patterns).

При подписке через делегат, например `Networking.OnReceiveMessage += HandleMessage`, хост вызывает обработчик по указателю делегата, поэтому поиск по имени в диспетчере и сам атрибут не требуются. Прямые вызовы между компонентами одной виртуальной машины, например `other.RunMethod()`, тоже обходятся без атрибута. Это обычные вызовы C# внутри модуля WASM, которые не обращаются к хосту.

### Почему метод, привязанный к UnityEvent, не вызывается? [#failure-mode]

Отсутствие атрибута у метода, привязанного к UnityEvent, не вызывает ошибок ни в редакторе, ни при сборке. CCK по-прежнему заменяет обработчик вызовом `TriggerScriptEvent("YourMethod")`, однако в диспетчере, который инструменты сборки CCK создают для модуля WASM, нет записи с этим именем. Поэтому привязка кнопки видна в окне Inspector, однако при нажатии код не выполняется и сообщения об ошибке нет.

## Поддерживаемые сигнатуры [#supported-signatures]

Перенастроить можно только вызовы методов, которые принимают не более одного аргумента.

```csharp
public partial class Panel : WasmBehaviour
{
    public void OnButtonClicked()             { }   // Void mode
    public void OnSliderChanged(float v)      { }   // Float mode
    public void OnNameEntered(string name)    { }   // String mode
    public void OnToggled(bool on)            { }   // Bool mode
    public void OnCountSet(int n)             { }   // Int mode
    public void OnObjectPicked(UnityEngine.Object o) { }  // Object mode
}
```

В самой Unity постоянный вызов рассчитан максимум на один аргумент. Если методу нужны несколько аргументов, объедините данные в одном аргументе обработчика и вызовите нужный метод из этого обработчика.

## Перенастройка при сборке [#integration-in-the-build-flow]

Перенастройка событий выполняется на последнем из трёх этапов `WasmBuildProcessor.BuildScripts`.

1. CCK заменяет `WasmBehaviour` на `WasmRuntimeBehaviour` и сохраняет соответствие между идентификаторами исходных и новых экземпляров.
2. Метод `RemapWasmBehaviourReferences(...)` заменяет все сериализованные ссылки на прежние компоненты ссылками на новые компоненты среды выполнения.
3. Метод `RewireUnityEvents(...)` рекурсивно ищет в каждом компоненте записи `SerializedProperty` типа `PersistentCall`. По идентификаторам экземпляров он определяет, какие вызовы были привязаны к заменённым компонентам, и перенастраивает их по таблице выше.

## Отладочные сообщения в журнале [#debug-logging]

Для каждого перенастроенного вызова обработчик сборки добавляет в журнал записи такого вида.

```text
[RerouteUnityEvents] -> Step 1: Panel.set__InternalEventIntArg
[RerouteUnityEvents] -> Step 2: Panel.TriggerScriptEventInt("OnCountSet")
```

Чтобы узнать, перенастроил ли CCK конкретный постоянный вызов, проверьте после сборки, есть ли соответствующие записи в окне Console редактора Unity.

## Ограничения перенастройки [#what-to-avoid]

Вызов `UnityEvent.AddListener(lambda)` добавляет динамический обработчик только на время выполнения кода C#, без постоянного вызова. У компонента среды выполнения WASM нет эквивалента такой подписки, поэтому настройте постоянные вызовы в окне Inspector или реализуйте рассылку событий в самом модуле WASM. При перенастройке вызовов из интерфейса поддерживаются методы с одним аргументом или без аргументов. Для аргумента подходят только перечисленные в таблице примитивные типы, которые Unity может сериализовать, и `Object`. Вызовы с несериализуемым аргументом, например пользовательской структурой, перенастроить нельзя.

## Исходный код [#source]

| Тип | Назначение |
| --- | --- |
| `WasmBuildProcessor` | Методы `RewireUnityEvents`, `RecursiveRewire`, `RewireCall`, `RewireVoidTarget`, `RewireEventDefinedTarget` и словарь `RewireMap`, который сопоставляет каждому режиму пару методов записи и запуска вызова. |
| `WasmRuntimeBehaviour` | Методы записи `_InternalEventXxxArg` и методы-посредники `TriggerScriptEvent` / `TriggerScriptEvent{String,Int,Float,Bool,Object}`, на которые перенаправляются вызовы. |
| `WasmScripting.ExternallyVisibleAttribute` | Атрибут, по которому диспетчер модуля WASM находит доступные методы. |

## См. также [#related]

События Unity и игры, которые обработчик сборки находит с помощью отдельного механизма, перечислены на странице [События](events.md). Экспортируемые функции `scripting_call_trigger_script_event*`, принимающие перенастроенные вызовы, описаны на странице [Жизненный цикл среды выполнения](runtime-lifecycle.md), а рекомендуемые сигнатуры методов компонента приведены на странице [Создание скрипта WASM](authoring.md).
