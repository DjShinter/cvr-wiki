---
title: Сериализация
description: "Какие поля WasmBehaviour сохраняют значения из Inspector при запуске скрипта и как включать или исключать поля с помощью атрибутов."
tags: [wasm, serialization]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
sourceHash: "325d825ffc60"
---

Значения, которые вы задаёте полям `WasmBehaviour` в Inspector Unity, попадают в скрипт через сериализацию. При сборке сохраняются начальные значения, а при создании экземпляра компонента модуль WASM восстанавливает их. Публичные поля поддерживаемых типов включаются по умолчанию. Чтобы включить закрытое поле или собственный класс, добавьте `[WasmSerialized]`. Чтобы исключить публичное поле, добавьте `[NonWasmSerialized]`.

## Поведение по умолчанию

Без атрибута поле сериализуется при двух условиях. Оно должно быть публичным полем экземпляра в классе, унаследованном от `WasmBehaviour`, или в цепочке классов, каждый из которых допускает сериализацию. Тип поля должен входить в список ниже. Список взят из комментария к `WasmSerializedAttribute`.

| Категория | Типы |
| --- | --- |
| Примитивные типы C# | `bool`, `byte`, `sbyte`, `short`, `ushort`, `int`, `uint`, `long`, `ulong`, `float`, `double`, `decimal`, `char`, `string` |
| Объекты Unity | Производные типы `UnityEngine.Object` (`GameObject`, `Component`, `ScriptableObject`, ресурсы) |
| Контейнеры | `T[]`, `IList<T>`, `IDictionary<K,V>`, если типы `T`/`K`/`V` тоже можно сериализовать |

Структуры Unity (`Vector3`, `Quaternion`, `Color`, `Bounds` и другие) сериализуются по правилам для типов Unity, если для них есть привязки WASM. У стандартных структур такие привязки есть.

## Атрибуты

Оба атрибута находятся в пространстве имён `WasmScripting` и полностью называются `WasmScripting.WasmSerializedAttribute` и `WasmScripting.NonWasmSerializedAttribute`.

```csharp
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Class)]
public class WasmSerializedAttribute : Attribute {}   // include

[AttributeUsage(AttributeTargets.Field)]
public class NonWasmSerializedAttribute : Attribute {} // exclude
```

### `[WasmSerialized]` на поле

Добавьте атрибут к полю, чтобы оно сериализовалось, даже если оно закрытое.

```csharp
public partial class LapState : WasmBehaviour
{
    [WasmSerialized] private int bestLapMs = int.MaxValue;
}
```

### `[WasmSerialized]` на классе

Если вам нужно сериализовать поля собственного класса, который не относится к Unity, укажите атрибут на самом классе. Без него сериализатор обработает ссылку на объект и пропустит его поля.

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

### `[NonWasmSerialized]` на публичном поле

Добавьте этот атрибут, если хотите исключить временное состояние интерфейса или данные для отладки.

```csharp
public partial class Hud : WasmBehaviour
{
    public int score;
    [NonWasmSerialized] public float debugAnimatedValue;  // not baked
}
```

## Когда происходит сериализация

1. При сборке `WasmBuildProcessor.BuildScripts` вызывает `WasmSerializer.SerializeBehaviour(component, eventContext)` для каждого `WasmBehaviour` в сцене. Значения из Inspector сохраняются в `WasmSerializedObject` (массив `references[]` и двоичный блок данных). Этот объект хранится в `WasmRuntimeBehaviour.serializationData` у компонента, который заменяет исходный.
2. При запуске виртуальной машины `AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true)` выдаёт каждому компоненту дескриптор WASM. Затем `MarshalSerializedObject(vmData)` копирует сериализованный блок в память модуля и возвращает указатель, а `_deserializeInstance(handle, ptr)` восстанавливает по нему значения полей в модуле.

Вместе с двоичным блоком передаётся `references[]`, массив ссылок на объекты Unity. Поэтому ссылки в полях типа GameObject и Component остаются действительными после сборки и при запуске.

## Что теряется при сериализации

| Что | Почему |
| --- | --- |
| Поля неподдерживаемых типов без `[WasmSerialized]` | После десериализации всегда имеют значение null. |
| Локальные переменные в методах | Существуют только во время выполнения. |
| Статические поля | Хранятся в глобальном состоянии модуля WASM и относятся сразу ко всем его компонентам. При перезапуске виртуальной машины это состояние теряется. |
| Делегаты / указатели на функции / необработанные нативные указатели | Сериализация их пропускает. |

## UnityEvents

Постоянные вызовы, которые вы добавляете в Inspector Unity (например, в `Button.onClick`), при сборке перенаправляются на `WasmRuntimeBehaviour.TriggerScriptEvent*(...)`. Меняется только цель вызова. Сериализованные значения `m_Arguments`/`m_Mode` сохраняются. Подробнее об этом на странице [Перенастройка событий Unity](unity-events-rewiring.md).

## Интерфейс

Сериализатор определяет, какие объекты обрабатывать, по интерфейсу-маркеру `IWasmSerialized` (в обеих формах, `WasmScripting.IWasmSerialized` и `IWasmSerialized`). Класс `WasmBehaviour` реализует этот интерфейс неявно.

## Как подобрать атрибуты

| Данные | Что делать |
| --- | --- |
| Значения, которые нужно показать в Inspector | Храните их в публичных полях, чтобы значения сохранялись и их было удобно менять. |
| Закрытые вспомогательные поля, значения которых нужно сохранять между игровыми сеансами | Добавьте `[WasmSerialized]`. |
| Кеши и состояние интерфейса, которые вы заново создаёте в `Start` или `OnEnable` | Добавьте `[NonWasmSerialized]` на публичное поле или оставьте его закрытым без `[WasmSerialized]`. |
| Собственные типы данных | Пометьте класс атрибутом `[WasmSerialized]`. Для полей действуют обычные правила с учётом доступности поля и атрибутов. |

## См. также

В разделе [Создание скрипта WASM](authoring.md) показано, где эти атрибуты используются при написании скрипта. На странице [Жизненный цикл среды выполнения](runtime-lifecycle.md) описано, в какой момент вызывается `_deserializeInstance`. Если нужно изменить состояние перед сохранением или после загрузки, на странице [События](events.md) описаны обработчики `OnBeforeSerialize` / `OnAfterDeserialize`.
