---
title: Доступные атрибуты
description: Атрибуты C# для сериализации и вызовов через UnityEvent в скриптах WASM, а также атрибуты Unity, которые среда выполнения CVR игнорирует.
tags: [wasm, api, attributes]
source: "WasmScripting (Assembly-CSharp.dll)"
sourceHash: "5273d362909f"
---

В пространстве имён `WasmScripting` у CVR есть четыре собственных атрибута: `[WasmSerialized]`, `[NonWasmSerialized]`, `[ExternallyVisible]` и заглушка `[WasmRuntimeInitializeOnLoadMethod]`. С помощью первых трёх вы указываете, какие данные попадут в модуль при сериализации и какие методы хост сможет вызывать по имени. Атрибуты Unity для Inspector по-прежнему работают в редакторе. Среда выполнения CVR их не читает. В CCK 4.0.3-Preview.2-WASM это поведение сохранилось.

## Атрибуты CVR

Типы CCK находятся в пространстве имён `WasmScripting` в Assembly-CSharp.dll. В игре в пространстве имён `WasmScripting` есть такие же типы (`WasmScripting.WasmSerializedAttribute`, `WasmScripting.NonWasmSerializedAttribute`, `WasmScripting.ExternallyVisibleAttribute`, `WasmScripting.WasmRuntimeInitializeOnLoadMethod`).

| Атрибут | К чему применяется | Назначение |
| --- | --- | --- |
| `[WasmSerialized]` | Поле, класс | Включает закрытое поле в сериализацию. На классе разрешает сериализовать поля этого типа. |
| `[NonWasmSerialized]` | Поле | Исключает открытое поле из сериализации. |
| `[ExternallyVisible]` | Метод | Позволяет хосту вызвать метод по имени через UnityEvent или событие скрипта. |
| `[WasmRuntimeInitializeOnLoadMethod]` | Без ограничений | Заглушка с пометкой TODO в исходном коде. Атрибут нигде не читается. |

### `[WasmSerialized]`

Определён в `WasmScripting.allow`. Согласно комментарию к атрибуту, по умолчанию сериализуются базовые типы C# (`int`, `bool`, `string` и другие), объекты Unity, массивы, `IList` и `IDictionary`. Если тип поля объявлен вашим классом без `[WasmSerialized]`, сериализатор пропустит поле целиком. Заданные в Inspector значения в модуль не попадут.

```csharp
[WasmSerialized]
public class Checkpoint
{
    public int index;
    public Vector3 position;
}

public partial class Track : WasmBehaviour
{
    public Checkpoint[] checkpoints;            // serialized: Checkpoint has the attribute
    [WasmSerialized] private int privateState;  // private field opted in
}
```

Сериализатор `WasmScripting.Serialization.WasmSerializer` запускается при сборке и записывает значения каждого компонента скрипта в соответствующий `WasmRuntimeBehaviour`. См. [Сериализация](../serialization.md).

### `[NonWasmSerialized]`

Этот атрибут тоже определён в `WasmScripting.allow`. Поставьте его на открытое поле, значение которого не должно попасть в модуль. Это может быть поле для отладки или данные, которые нужны только в редакторе.

```csharp
[NonWasmSerialized] public float debugTimer;
```

### `[ExternallyVisible]`

Для типа `WasmScripting.ExternallyVisibleAttribute` указано ограничение `[AttributeUsage(AttributeTargets.Method)]`.

Атрибут нужен каждому методу, который хост вызывает по имени. Это относится к методам, назначенным постоянными обработчиками UnityEvent (`Button.onClick`, `Toggle.onValueChanged`, `Slider.onValueChanged` и события анимации), а также к методам, которые хост вызывает по имени при событиях скрипта. При сборке CCK перенастраивает обработчик независимо от наличия атрибута. Без него в таблице вызовов модуля нет записи для этого имени, поэтому вызов ничего не делает. В Inspector кнопка выглядит настроенной, но на нажатие не реагирует.

```csharp
public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { }
}
```

Атрибут не нужен для методов жизненного цикла и физики Unity (`Start`, `Update`, `OnTriggerEnter` и других), игровых событий CVR (`OnPlayerJoined`, `OnPlayerLeft` и других), подписок через делегаты вроде `Networking.OnReceiveMessage` и прямых вызовов между вашими компонентами скриптов. См. [Перенастройка событий Unity](../unity-events-rewiring.md).

### `[WasmRuntimeInitializeOnLoadMethod]`

В `WasmScripting.WasmRuntimeInitializeOnLoadMethod` есть только объявление класса с пометкой TODO о будущей реализации. При сборке в CCK и во время игры атрибут нигде не читается, поэтому помеченный им метод не вызывается.

## Атрибуты Unity

| Атрибут | Действие в скрипте WASM |
| --- | --- |
| `[SerializeField]` | Показывает закрытое поле в Inspector. Чтобы его значение попало в модуль, добавьте `[WasmSerialized]`. По умолчанию сериализуются только открытые поля. |
| `[Serializable]` | Позволяет редактировать значения пользовательского класса в Inspector. Добавьте `[WasmSerialized]`, чтобы эти значения сериализовались. |
| `[Header]`, `[Tooltip]`, `[Range]`, `[Space]`, `[TextArea]`, `[ColorUsage]`, `[HideInInspector]`, `[FormerlySerializedAs]` | Действуют только в редакторе. Определяют, как поля `WasmBehaviour` представлены в Inspector при настройке скрипта. |
| `[ContextMenu]` | Запускает метод только в редакторе. |
| `[DefaultExecutionOrder]` | Не меняет порядок выполнения виртуальной машины относительно систем Unity и CVR. Для каждого события хост передаёт `Update`, `LateUpdate` или `FixedUpdate` одним вызовом на виртуальную машину. В вызов входят дескрипторы всех активных компонентов скриптов. Порядок их выполнения определяет сам модуль WASM, а его среда выполнения не входит в доступный исходный код. Не полагайтесь на этот атрибут. |
| `[RuntimeInitializeOnLoadMethod]` | Среда выполнения WASM не вызывает методы, помеченные этим атрибутом Unity. |
| `[DllImport]` | Не работает. Модуль может импортировать только то, что определено компоновщиком CVR. |
| `[Preserve]` | Не влияет на удаление неиспользуемого кода в NativeAOT. |

## Связанные страницы

В разделе [Создание скриптов](../authoring.md) описано, когда использовать эти атрибуты. В разделе [Сериализация](../serialization.md) объясняется, какие данные сериализуются и как это происходит. В разделе [Перенастройка событий Unity](../unity-events-rewiring.md) описано, зачем нужен `[ExternallyVisible]`.
