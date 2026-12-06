---
title: Сериализация
description: "Поля WasmBehaviour, значения которых передаются из окна Inspector в скрипт, и атрибуты для управления их сериализацией."
tags: [wasm, serialization]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
sourceHash: "325d825ffc60"
---

Значения полей `WasmBehaviour`, заданные в окне Inspector в Unity, передаются скрипту через сериализацию. При сборке сохраняются начальные значения, а при создании экземпляра компонента модуль WASM их восстанавливает. Публичные поля поддерживаемых типов сериализуются по умолчанию. Добавьте `[WasmSerialized]`, чтобы включить в сериализацию закрытое поле или собственный класс, либо `[NonWasmSerialized]`, чтобы исключить публичное поле.

## Сериализация по умолчанию [#default-behavior]

Без атрибута сериализуются только публичные поля экземпляра, объявленные в классе, производном от `WasmBehaviour`, или в цепочке классов, каждый из которых допускает сериализацию. При этом тип поля должен входить в список ниже, составленный по комментарию к `WasmSerializedAttribute`.

| Категория | Типы |
| --- | --- |
| Примитивные типы C# | `bool`, `byte`, `sbyte`, `short`, `ushort`, `int`, `uint`, `long`, `ulong`, `float`, `double`, `decimal`, `char`, `string` |
| Объекты Unity | Производные типы `UnityEngine.Object` (`GameObject`, `Component`, `ScriptableObject`, ресурсы) |
| Контейнеры | `T[]`, `IList<T>`, `IDictionary<K,V>`, если типы `T`/`K`/`V` тоже можно сериализовать |

Структуры Unity (`Vector3`, `Quaternion`, `Color`, `Bounds` и другие) сериализуются по правилам для типов Unity при наличии привязок WASM. Для стандартных структур такие привязки предусмотрены.

## Атрибуты сериализации [#the-attributes]

В пространстве имён `WasmScripting` объявлены оба атрибута, `WasmScripting.WasmSerializedAttribute` и `WasmScripting.NonWasmSerializedAttribute`.

```csharp
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Class)]
public class WasmSerializedAttribute : Attribute {}   // include

[AttributeUsage(AttributeTargets.Field)]
public class NonWasmSerializedAttribute : Attribute {} // exclude
```

### Атрибут `[WasmSerialized]` для поля [#wasmserialized-on-a-field]

Пометьте непубличное поле этим атрибутом, чтобы его значение сохранилось при сериализации.

```csharp
public partial class LapState : WasmBehaviour
{
    [WasmSerialized] private int bestLapMs = int.MaxValue;
}
```

### Атрибут `[WasmSerialized]` для класса [#wasmserialized-on-a-class]

Чтобы сериализатор сохранил поля собственного класса, который не относится к типам Unity, укажите атрибут на самом классе. Без атрибута сериализатор обработает ссылку на объект, а его содержимое пропустит.

```csharp
[WasmSerialized]
public class Checkpoint
{
    public int  index;
    public Vector3 position;
}

public partial class Track : WasmBehaviour
{
    public Checkpoint[] checkpoints;  // array of a WasmSerialized class -> deep serialized
}
```

### Атрибут `[NonWasmSerialized]` для публичного поля [#nonwasmserialized-on-a-public-field]

Чтобы исключить из сериализации временное состояние интерфейса или данные отладки, пометьте этим атрибутом соответствующее публичное поле.

```csharp
public partial class Hud : WasmBehaviour
{
    public int score;
    [NonWasmSerialized] public float debugAnimatedValue;  // not baked
}
```

## Этапы сериализации и десериализации [#when-serialization-happens]

1. Во время сборки `WasmBuildProcessor.BuildScripts` вызывает `WasmSerializer.SerializeBehaviour(component, eventContext)` для каждого компонента `WasmBehaviour` в сцене. Состояние из окна Inspector сохраняется в объекте `WasmSerializedObject`, который содержит массив `references[]` и двоичный блок данных. Этот объект записывается в поле `WasmRuntimeBehaviour.serializationData` компонента, созданного взамен исходного.
2. Во время выполнения, при инициализации виртуальной машины, `AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true)` возвращает дескриптор WASM для каждого компонента. Затем `MarshalSerializedObject(vmData)` копирует сериализованный двоичный блок в память модуля WASM и возвращает указатель, по которому модуль при вызове `_deserializeInstance(handle, ptr)` восстанавливает значения полей.
 81 Поскольку вместе с двоичным блоком передаётся массив `references[]` со ссылками на объекты Unity, ссылки в полях типов GameObject и Component остаются действительными и после сборки, и во время выполнения.

## Данные, которые не сохраняются при сериализации [#what-does-not-survive-serialization]

| Что | Почему |
| --- | --- |
| Поля неподдерживаемых типов без `[WasmSerialized]` | После десериализации всегда имеют значение null. |
| Локальные переменные в методах | Существуют только во время выполнения. |
| Статические поля | Хранятся в глобальном состоянии модуля WASM и относятся сразу ко всем его компонентам. При перезапуске виртуальной машины это состояние теряется. |
| Делегаты / указатели на функции / необработанные нативные указатели | Сериализация их пропускает. |

## События UnityEvent [#unityevents]

При сборке постоянные вызовы, настроенные в окне Inspector в Unity (например, для `Button.onClick`), перенаправляются на `WasmRuntimeBehaviour.TriggerScriptEvent*(...)`. При этом меняется только цель вызова, а исходные сериализованные значения `m_Arguments`/`m_Mode` сохраняются. Подробности приведены на странице [Перенастройка событий Unity](unity-events-rewiring.md).

## Интерфейс-маркер [#interface]

Сериализатор определяет, какие объекты обрабатывать, по интерфейсу-маркеру `IWasmSerialized`. Он распознаёт оба варианта интерфейса, `WasmScripting.IWasmSerialized` и `IWasmSerialized`. Класс `WasmBehaviour` реализует интерфейс неявно.

## Выбор атрибутов [#practical-guidance]

| Данные | Что делать |
| --- | --- |
| Значения, которые нужно показать в Inspector | Храните их в публичных полях, чтобы значения сохранялись и их было удобно менять. |
| Закрытые вспомогательные поля, значения которых нужно сохранять между игровыми сеансами | Добавьте `[WasmSerialized]`. |
| Кеши и состояние интерфейса, которые вы заново создаёте в `Start` или `OnEnable` | Добавьте `[NonWasmSerialized]` на публичное поле или оставьте его закрытым без `[WasmSerialized]`. |
| Собственные типы данных | Пометьте класс атрибутом `[WasmSerialized]`. Для полей действуют обычные правила с учётом доступности поля и атрибутов. |

## См. также [#related]

На странице [Создание скрипта WASM](authoring.md) описано, как применять эти атрибуты при работе над скриптом, а на странице [Жизненный цикл скрипта WASM](runtime-lifecycle.md) приведена последовательность вызовов, которая приводит к `_deserializeInstance`. Для изменения состояния перед сериализацией или после десериализации предусмотрены обработчики `OnBeforeSerialize` / `OnAfterDeserialize`, описанные на странице [События](events.md).
