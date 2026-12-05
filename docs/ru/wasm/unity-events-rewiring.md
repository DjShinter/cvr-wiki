---
title: Перенастройка событий Unity
description: Как CCK при сборке перенастраивает постоянные обработчики событий Unity, чтобы кнопки, переключатели и ползунки могли вызывать методы компонентов WASM.
tags: [wasm, unity-events]
source: "WasmBuildProcessor (Assembly-CSharp-Editor.dll)"
sourceHash: "7343b063ca07"
---

Когда вы привязываете кнопку к скрипту в Inspector, `UnityEvent` (его используют `Button.onClick`, `Slider.onValueChanged`, триггеры CCK и другие события) сохраняет привязку как постоянный вызов. В его сериализованных данных указаны конкретный `Object` и имя метода. При сборке CCK заменяет каждый `WasmBehaviour` и перенастраивает все постоянные вызовы, которые на него ссылаются. Новой целью становится `WasmRuntimeBehaviour`, а вместо исходного метода CCK подставляет один из фиксированного набора методов-посредников. Такой посредник вызывает метод модуля WASM по имени.

## Таблица перенастройки

Соответствия заданы в `WasmBuildProcessor.RewireMap`.

| Исходный тип аргумента (`m_Mode`) | Метод записи аргумента | Метод запуска вызова | Поле сериализованного аргумента |
| --- | --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject` | `m_ObjectArgument` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt` | `m_IntArgument` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat` | `m_FloatArgument` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString` | `m_StringArgument` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool` | `m_BoolArgument` |

Значения `m_Mode` соответствуют перечислению Unity `PersistentListenerMode`.

| Значение | Имя | Действие |
| --- | --- | --- |
| 0 | EventDefined | CCK берёт тип аргумента из параметра типа самого события и подставляет подходящую пару методов. Если аргумента нет, остаётся один вызов `TriggerScriptEvent`. |
| 1 | Void | Аргумента нет. CCK подставляет один вызов `TriggerScriptEvent("MethodName")`. |
| 2 | Object | CCK подставляет `set__InternalEventObjectArg` + `TriggerScriptEventObject`. |
| 3 | Int | `set__InternalEventIntArg` + `TriggerScriptEventInt`. |
| 4 | Float | `set__InternalEventFloatArg` + `TriggerScriptEventFloat`. |
| 5 | String | `set__InternalEventStringArg` + `TriggerScriptEventString`. |
| 6 | Bool | `set__InternalEventBoolArg` + `TriggerScriptEventBool`. |

## Два последовательных вызова

В любом режиме с аргументом обработчик сборки превращает один сериализованный вызов в два последовательных.

1. Метод записи `set__InternalEventXxxArg(value)` сохраняет в компоненте среды выполнения аргумент, заданный заранее или переданный событием.
2. Метод запуска `TriggerScriptEventXxx("MethodName")` передаёт вызов модулю WASM. Модуль берёт сохранённый аргумент и вызывает свой метод.

Режим вызова метода записи (от 2 до 6) соответствует исходному типу аргумента. У вызова метода запуска всегда режим `5` (String), потому что его сериализованный аргумент содержит имя метода в виде строки.

## Заранее заданный аргумент и аргумент, переданный событием

Заранее заданный аргумент хранится в сериализованных данных постоянного вызова. Например, вы можете ввести `42` в Inspector для события с целочисленным аргументом. В этом случае `isHardcoded = true`, и метод записи получает сохранённое значение.

Аргумент, переданный событием, поступает во время выполнения. Например, `Slider.onValueChanged(float)` передаёт текущее значение ползунка. В этом случае `isHardcoded = false`. При сборке поле аргумента метода записи обнуляется, а среда выполнения заполняет его при вызове.

## `m_TargetAssemblyTypeName`

Во всех перенастроенных вызовах это поле содержит `"WasmScripting.WasmRuntimeBehaviour, Assembly-CSharp"`, полное имя типа хоста с именем сборки. Unity использует его во время выполнения, чтобы найти метод через рефлексию, даже когда исходный MonoScript уже удалён.

## Когда требуется `[ExternallyVisible]`

Атрибут `WasmScripting.ExternallyVisibleAttribute` (`WasmScripting.ExternallyVisibleAttribute`) помечает метод, который можно вызвать извне модуля WASM. Такой вызов выполняет хост через `TriggerScriptEvent(methodName)`. Начиная с Preview.11-WASM это единственный способ, которым хост может вызвать метод по имени.

Поэтому любой метод, который вы привязываете к постоянному обработчику UnityEvent (Button.onClick, Toggle.onValueChanged, Slider.onValueChanged, события анимации, CVRInteractable и другие), должен быть `public` и иметь атрибут `[ExternallyVisible]`.

```csharp
using WasmScripting;

public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { /* wired to Button.onClick in inspector */ }
}
```

### Где нужен атрибут

Атрибут нужен любому методу, на который ссылается постоянный обработчик UnityEvent, даже если у обработчика нет аргументов (`UnityEngine.UI.Button.onClick`). Он нужен и всем методам, которые хост вызывает по имени. Сюда относятся вызовы методов из `CVRInteractable`, события `CVRPointer`, проходящие через `TriggerScriptEvent`, и обработчики событий анимации.

### Где можно обойтись без атрибута

Методы жизненного цикла Unity (`Start`, `Update`, `LateUpdate`, `FixedUpdate`, `OnEnable`, `OnDisable`, `OnDestroy`, семейства `OnTrigger*` / `OnCollision*`) обходятся без атрибута, потому что `WasmBuildProcessor.ScanForUnityEvents` находит их по именам из перечисления. Игровые события (`OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned`, `OnPropSpawned/Despawned`, `OnPlayerTriggerEnter/Stay/Exit`, `OnPlayerCollisionEnter/Stay/Exit`, `OnPropTrigger*`, `OnPropCollision*`, `OnPortalCreated/Destroyed`, `OnInstanceOwnerChange`, `OnInputReady`, `OnWorldPermissionsChanged`) так же находит `ScanForGameEvents`. Событие `OnInstanceOwnerChange` определяется наравне с остальными, но в текущей сборке игры `Networking.GetInstanceOwner()` не возвращает реального игрока. Для управления общим состоянием используйте схему из раздела [Сетевой обмен](networking.md#authority-patterns).

При подписке через делегат (например, `Networking.OnReceiveMessage += HandleMessage`) атрибут тоже не нужен. Хост вызывает обработчик через указатель делегата, поэтому диспетчеру не приходится искать метод по имени. Прямые вызовы между компонентами в одной виртуальной машине (`other.RunMethod()`) выполняются как обычный код C# в пределах модуля WASM.

### Что происходит без атрибута

Если у метода, привязанного к UnityEvent, нет атрибута, редактор и сборка не сообщат об ошибке. CCK всё равно заменит обработчик вызовом `TriggerScriptEvent("YourMethod")`, но инструменты сборки CCK не добавят это имя в диспетчер модуля WASM. В Inspector кнопка выглядит настроенной, однако при нажатии ваш код не выполняется и сообщения об ошибке нет.

## Поддерживаемые сигнатуры

Перенастройка работает только для методов без аргументов или с одним аргументом.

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

Постоянный вызов Unity может передать только один аргумент. Если вашему методу требуется несколько аргументов, упакуйте данные в один аргумент обработчика и вызовите метод из него.

## Перенастройка при сборке

В `WasmBuildProcessor.BuildScripts` перенастройка завершает последовательность из трёх шагов.

1. CCK заменяет `WasmBehaviour` на `WasmRuntimeBehaviour` и запоминает соответствие идентификаторов экземпляров.
2. В `RemapWasmBehaviourReferences(...)` CCK перенаправляет все сериализованные ссылки со старого компонента на новый компонент среды выполнения.
3. В `RewireUnityEvents(...)` CCK рекурсивно проверяет в каждом Component записи `SerializedProperty` типа `PersistentCall`. Вызовы, которые ссылаются на заменённые экземпляры, он перенастраивает по таблице выше.

## Отладочные записи в журнале

Обработчик сборки пишет в журнал о каждом перенастроенном вызове. Записи выглядят так.

```text
[RerouteUnityEvents] -> Step 1: Panel.set__InternalEventIntArg
[RerouteUnityEvents] -> Step 2: Panel.TriggerScriptEventInt("OnCountSet")
```

Если вы подозреваете, что постоянный вызов остался без изменений, поищите соответствующие строки в консоли Unity после сборки CCK.

## Чего избегать

Динамические обработчики, добавленные через `UnityEvent.AddListener(lambda)`, существуют только в среде выполнения C#. У компонента среды выполнения WASM нет аналога, поэтому настройте постоянные вызовы в Inspector или реализуйте рассылку событий в модуле WASM. Перенастройка вызовов из интерфейса работает с одним аргументом. Если его тип нельзя сериализовать, например если это пользовательская структура, вызов перенастроить не получится. Поддерживаются только сериализуемые типы Unity из таблицы выше, включая `Object`.

## Исходный код

| Тип | Назначение |
| --- | --- |
| `WasmBuildProcessor` | Методы `RewireUnityEvents`, `RecursiveRewire`, `RewireCall`, `RewireVoidTarget`, `RewireEventDefinedTarget` и словарь `RewireMap`, который сопоставляет каждому режиму пару методов записи и запуска вызова. |
| `WasmRuntimeBehaviour` | Методы записи `_InternalEventXxxArg` и методы-посредники `TriggerScriptEvent` / `TriggerScriptEvent{String,Int,Float,Bool,Object}`, на которые перенаправляются вызовы. |
| `WasmScripting.ExternallyVisibleAttribute` | Атрибут, по которому диспетчер модуля WASM находит доступные методы. |

## Связанные страницы

На странице [События](events.md) перечислены события Unity и игры, которые обработчик сборки находит отдельно. Страница [Жизненный цикл среды выполнения](runtime-lifecycle.md) описывает экспортируемые функции `scripting_call_trigger_script_event*`, которые принимают эти вызовы, а на странице [Создание скрипта WASM](authoring.md) приведены рекомендуемые сигнатуры методов компонента.
