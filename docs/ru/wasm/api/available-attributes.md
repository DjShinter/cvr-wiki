---
title: Атрибуты скриптов WASM
description: "Атрибуты C# в скриптах WASM для ChilloutVR: какие поля получает скрипт, какие методы вызываются кнопками и какие атрибуты нарушают сборку."
tags: [wasm, api, attributes]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
sourceHash: "34a4c0f9f1b7"
---

Атрибуты скрипта WASM определяют, какие значения полей из окна Inspector попадут в скрипт в игре и какие методы можно вызвать кнопкой или другим событием UnityEvent. В CVR для этого предусмотрены атрибуты `[WasmSerialized]`, `[NonWasmSerialized]` и `[ExternallyVisible]` в пространстве имён `WasmScripting`. Некоторые атрибуты Unity тоже работают, а несколько распространённых атрибутов приводят к ошибкам сборки.

## Сохранение значений полей [#which-fields-reach-your-script]

Значения, заданные в окне Inspector, сохраняются при сборке и уже доступны в полях скрипта к моменту вызова `Awake`. Сохраняются следующие поля.

| Поле | Сохраняется |
| --- | --- |
| `public` | Да, если нет атрибута `[NonWasmSerialized]` или `[NonSerialized]` |
| `private` с `[WasmSerialized]` или `[SerializeField]` | Да |
| Любое другое поле `private` | Нет, начальное значение будет значением по умолчанию |

| Тип поля | Сохраняется |
| --- | --- |
| Числа, `bool`, перечисления и структуры Unity, например `Vector3`, `Color` или `LayerMask` | Да |
| `string` | Да |
| Ссылки на объекты Unity: компоненты, игровые объекты, материалы, аудиоклипы и другие ресурсы | Да |
| `UnityEvent` | Да |
| Пользовательские классы с `[WasmSerialized]` или `[Serializable]`, объявленные как `partial` и без параметров типов | Да, по отдельным полям, при условии, что каждое поле экземпляра класса сохраняется по этим правилам. Если хотя бы одно поле не сохраняется (закрытое поле без `[SerializeField]` или `[WasmSerialized]`, поле с `[NonSerialized]` или `[NonWasmSerialized]`, словарь, автосвойство), все поля этого типа пропускаются без предупреждения |
| Массивы и `List<T>` перечисленных выше типов | Да |
| Словари, поля интерфейсного типа, например `IList<T>`, и классы без обоих указанных атрибутов | Нет |

В комментарии к `[WasmSerialized]` сказано, что `IList` и `IDictionary` сохраняются по умолчанию. В текущем CCK поле типа `List<T>` сохраняется, а поля интерфейсного типа, например `IList<T>`, и любые словари пропускаются. Подробнее на странице [«Сериализация»](../serialization.md).

## Атрибуты CVR [#cvr-attributes]

| Атрибут | К чему применяется | Назначение |
| --- | --- | --- |
| `[WasmSerialized]` | Поле или класс | На закрытом поле сохраняет его значение. На классе разрешает сохранять поля этого типа |
| `[NonWasmSerialized]` | Поле | Исключает публичное поле из сохранения |
| `[ExternallyVisible]` | Метод | Позволяет событию UnityEvent, например `onClick` кнопки, вызвать метод по имени |

### `[WasmSerialized]` на классе [#wasmserialized-on-a-class]

Класс, используемый в качестве типа поля, должен иметь атрибут `[WasmSerialized]` или `[Serializable]` и быть объявлен как `partial`, поскольку CCK добавляет код сохранения в сам класс. Без `partial` при сборке CCK выдаёт исключение `InvalidCastException`, как только в поле есть значение, а Unity заполняет данными все поля с `[Serializable]`, которые показывает в окне Inspector. Для редактирования значений в Inspector добавьте `[Serializable]`, поскольку Unity показывает там только классы с `[Serializable]`.

Каждое поле экземпляра класса должно сохраняться по приведённым выше правилам. Достаточно одного закрытого вспомогательного поля, поля с `[NonSerialized]` или `[NonWasmSerialized]` либо автосвойства, чтобы CCK без предупреждения пропустил все поля этого типа, хотя Unity продолжает показывать класс с `[Serializable]` в окне Inspector. Храните вспомогательное состояние в самом компоненте WASM. Методы, поля `static` и поля `const` допустимы (см. раздел [о пользовательских классах и структурах](../serialization.md#your-own-classes-and-structs)).

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

[Serializable, WasmSerialized]
public partial class Checkpoint
{
    public int index;
    public Vector3 position;
}

public partial class Track : WasmBehaviour
{
    public Checkpoint[] checkpoints;                // saved: Checkpoint is partial and marked
    [SerializeField] private float lapRecord;       // private, opted in by [SerializeField]
    [WasmSerialized] private int bestLapIndex;      // private, opted in by [WasmSerialized]
    [NonWasmSerialized] public float debugTimer;    // public, left out

#if !CVR_SCRIPTING_ENVIRONMENT
    [TextArea]
#endif
    public string notes;                            // [TextArea] exists only in Unity, so guard it

    [ExternallyVisible]
    public void OnResetPressed()                    // wired to a Button's onClick in the inspector
    {
        bestLapIndex = 0;
        lapRecord = 0f;
    }
}
```

### `[ExternallyVisible]` [#externallyvisible]

Атрибут нужен каждому методу, который вызывается событием UnityEvent. Это касается постоянных обработчиков `Button.onClick`, `Toggle.onValueChanged`, `Slider.onValueChanged` и других событий UnityEvent в контенте. При сборке CCK перенастраивает такой обработчик на вызов метода по имени независимо от наличия атрибута, но в игре по имени доступны только методы с этим атрибутом. Без него кнопка выглядит настроенной в окне Inspector, однако при нажатии ничего не происходит. Сообщения об ошибке при этом нет. Допустимые типы аргументов метода перечислены на странице [«Перенастройка событий Unity»](../unity-events-rewiring.md).

Атрибут не нужен для сообщений Unity (`Start`, `Update`, `OnTriggerEnter` и других), событий CVR (`OnPlayerJoined`, `OnInputReady` и других), подписок через делегаты, например `Networking.OnReceiveMessage`, или вызовов между собственными компонентами WASM.

### `[WasmRuntimeInitializeOnLoadMethod]` [#wasmruntimeinitializeonloadmethod]

В версии API CCK для Unity этот атрибут объявлен как заглушка. Он нигде не используется и отсутствует в API для сборки WASM, поэтому скрипт с ним не собирается и выдаёт ошибку CS0246.

## Атрибуты Unity [#unity-attributes]

| Атрибут | Действие в скрипте WASM |
| --- | --- |
| `[SerializeField]` | Показывает закрытое поле в окне Inspector и сохраняет его значение, как и `[WasmSerialized]` |
| `[Serializable]` | Показывает пользовательский класс в окне Inspector и позволяет сохранять его данные при наличии `partial` (см. выше) |
| `[NonSerialized]` | Исключает публичное поле из сохранения, как и `[NonWasmSerialized]` |
| `[Header]`, `[Tooltip]`, `[Range]`, `[Space]`, `[ColorUsage]`, `[HideInInspector]`, `[RequireComponent]` | Сборка проходит, атрибуты действуют только в редакторе Unity. Публичное поле с `[HideInInspector]` всё равно сохраняется со значением, которое было в Unity |
| `[TextArea]`, `[Multiline]`, `[Min]`, `[FormerlySerializedAs]`, `[ContextMenu]` | Есть только в Unity, поэтому сборка завершается ошибкой. Поместите их в блок `#if !CVR_SCRIPTING_ENVIRONMENT`, как в примере |
| `[RuntimeInitializeOnLoadMethod]`, `[Preserve]` | Недоступны при сборке WASM, поэтому она завершается ошибкой. Даже если бы сборка прошла, эти атрибуты остались бы без действия |
| `[DefaultExecutionOrder]` | Сборка проходит, но в игре атрибут не действует: у всех компонентов WASM одинаковое значение порядка выполнения, а порядок вызова компонентов одного контента относительно друг друга не определён |
| `[DllImport]` | Сборка проходит, но в игре нет нативного кода для загрузки. Вызов метода вызывает исключение `PlatformNotSupportedException` (`Lazy PInvoke resolution is not supported when targeting WebAssembly.`) |

Если один компонент должен выполняться раньше другого, вызовите метод второго из первого. Например, пусть `Update` одного компонента вызывает метод другого.

## См. также [#related]

На странице [«Сериализация»](../serialization.md) описано, что и когда сохраняется, на странице [«Перенастройка событий Unity»](../unity-events-rewiring.md) объясняется необходимость `[ExternallyVisible]`, а в руководстве [по созданию скрипта WASM](../authoring.md) показано, на каком этапе работы нужны эти атрибуты.
