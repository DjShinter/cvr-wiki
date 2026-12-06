---
title: Атрибуты скриптов WASM
description: Атрибуты C#, которые управляют сериализацией и вызовами через UnityEvent в скриптах WASM, и атрибуты Unity, которые среда выполнения CVR не учитывает.
tags: [wasm, api, attributes]
source: "WasmScripting (Assembly-CSharp.dll)"
sourceHash: "5273d362909f"
---

В пространстве имён `WasmScripting` у CVR есть четыре собственных атрибута. Первые три, `[WasmSerialized]`, `[NonWasmSerialized]` и `[ExternallyVisible]`, определяют, какие данные сериализуются в модуль и какие методы хост может вызывать по имени. Четвёртый, `[WasmRuntimeInitializeOnLoadMethod]`, пока служит заглушкой. Атрибуты Unity для окна Inspector по-прежнему действуют в редакторе, а среда выполнения CVR их не учитывает. В CCK 4.0.3-Preview.2-WASM эти правила остались прежними.

## Атрибуты CVR [#cvr-attributes]

В CCK атрибуты объявлены в пространстве имён `WasmScripting` в сборке Assembly-CSharp.dll. В игре им соответствуют типы из пространства имён `WasmScripting` (`WasmScripting.WasmSerializedAttribute`, `WasmScripting.NonWasmSerializedAttribute`, `WasmScripting.ExternallyVisibleAttribute` и `WasmScripting.WasmRuntimeInitializeOnLoadMethod`).

| Атрибут | К чему применяется | Назначение |
| --- | --- | --- |
| `[WasmSerialized]` | Поле, класс | Включает закрытое поле в сериализацию. На классе разрешает сериализовать поля этого типа. |
| `[NonWasmSerialized]` | Поле | Исключает открытое поле из сериализации. |
| `[ExternallyVisible]` | Метод | Позволяет хосту вызвать метод по имени через UnityEvent или событие скрипта. |
| `[WasmRuntimeInitializeOnLoadMethod]` | Без ограничений | Заглушка с пометкой TODO в исходном коде. Атрибут нигде не читается. |

### `[WasmSerialized]` [#wasmserialized]

Атрибут объявлен в `WasmScripting.allow`. Согласно комментарию к нему, по умолчанию сериализуются значения базовых типов C# (`int`, `bool`, `string` и других), объекты Unity, массивы, `IList` и `IDictionary`. Если поле имеет тип пользовательского класса без атрибута `[WasmSerialized]`, сериализатор пропустит его целиком, и заданные в Inspector значения в модуль не попадут.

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

При сборке сериализатор `WasmScripting.Serialization.WasmSerializer` записывает значения полей каждого компонента WASM в соответствующий `WasmRuntimeBehaviour`. Порядок записи описан на странице [«Сериализация»](../serialization.md).

### `[NonWasmSerialized]` [#nonwasmserialized]

Этот атрибут также объявлен в `WasmScripting.allow`. Пометьте им публичное поле, если его значение не должно попадать в модуль, например если поле нужно только для отладки или работы в редакторе.

```csharp
[NonWasmSerialized] public float debugTimer;
```

### `[ExternallyVisible]` [#externallyvisible]

В объявлении `WasmScripting.ExternallyVisibleAttribute` ограничение `[AttributeUsage(AttributeTargets.Method)]` разрешает применять атрибут только к методам.

Атрибут обязателен для всех методов, которые хост вызывает по имени. Это касается методов, назначенных через постоянные обработчики UnityEvent (например, `Button.onClick`, `Toggle.onValueChanged` и `Slider.onValueChanged`), обработчиков событий анимации и методов, которые хост вызывает по имени при событиях скрипта. При сборке CCK перенастраивает обработчик даже без атрибута, однако в таком случае в таблице вызовов модуля нет записи с нужным именем и метод не выполняется. Из-за этого кнопка в Inspector выглядит настроенной, но на нажатие не реагирует.

```csharp
public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { }
}
```

Методы жизненного цикла и обработчики событий физики Unity (`Start`, `Update`, `OnTriggerEnter` и другие), обработчики игровых событий CVR (`OnPlayerJoined`, `OnPlayerLeft` и другие), подписки через делегаты вроде `Networking.OnReceiveMessage` и прямые вызовы между собственными компонентами WASM работают и без этого атрибута. Механизм вызова по имени описан на странице [«Перенастройка событий Unity»](../unity-events-rewiring.md).

### `[WasmRuntimeInitializeOnLoadMethod]` [#wasmruntimeinitializeonloadmethod]

Для `WasmScripting.WasmRuntimeInitializeOnLoadMethod` пока есть лишь объявление класса с пометкой TODO о будущей реализации. Атрибут не учитывается ни при сборке в CCK, ни в игре, поэтому помеченные им методы автоматически не вызываются.

## Атрибуты Unity [#unity-attributes]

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

## См. также [#related]

В руководстве [по созданию скрипта WASM](../authoring.md) показано, когда нужны эти атрибуты, а на странице [«Сериализация»](../serialization.md) объясняется, какие данные попадают в модуль и как они записываются. Страница [«Перенастройка событий Unity»](../unity-events-rewiring.md) объясняет, зачем нужен `[ExternallyVisible]`.
