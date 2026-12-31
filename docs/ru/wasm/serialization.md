---
title: Сериализация
description: "Значения из Inspector в полях скриптов WASM в ChilloutVR: поддерживаемые типы, ссылки на объекты и ресурсы, поля UnityEvent и несохраняемые данные."
tags: [wasm, serialization]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
sourceHash: "5145a39ff112"
---

Значения, заданные для скрипта в окне Inspector в Unity, сохраняются при сборке. При загрузке контента игра восстанавливает их в полях скрипта до вызова `Awake`. Сериализация нужна только для передачи значений из редактора в игру. Изменения, внесённые скриптом во время выполнения, не сохраняются, и при каждой загрузке используются исходные значения из Inspector. Чтобы сохранить данные между посещениями, скрипт мира должен записать их через [Файловое хранилище](file-storage.md).

## Сериализуемые поля [#which-fields-are-included]

| Поле | Сериализуется |
| --- | --- |
| Поле экземпляра с модификатором `public` поддерживаемого типа | Да, если у него нет атрибута `[NonWasmSerialized]` или `[System.NonSerialized]`. |
| Поле с модификатором `private`, `protected` или `internal` и атрибутом `[SerializeField]` | Да, и Unity показывает его в окне Inspector. |
| Поле с модификатором `private` и атрибутом `[WasmSerialized]` | Да, но Unity не показывает и не сохраняет его, поэтому передаётся только то значение, которое поле имеет в редакторе на момент сборки. |
| Поля с модификаторами `static` и `const` | Нет. |
| Свойства, включая автосвойства | Нет. |
| Поле с модификаторами `public readonly` | Сборка завершается с ошибкой `CS0192`. Добавьте `[NonWasmSerialized]` или уберите `readonly`. |

Чтобы редактировать закрытое поле в окне Inspector, используйте `[SerializeField]`, как в обычных скриптах Unity. Атрибут `[WasmSerialized]` пригодится только для значений, вычисляемых в редакторе, например в `OnBeforeSerialize`.

У поля, исключённого из сериализации, в игре будет значение, заданное инициализатором поля или конструктором, поскольку игра создаёт скрипт с помощью `new` до применения сохранённых значений.

```csharp
using System;
using System.Collections.Generic;
using UnityEngine;
using WasmScripting;

[Serializable]
public partial class Checkpoint
{
    public string name;
    public Transform marker;
    public float bonusSeconds;
}

public partial class FieldsDemo : WasmBehaviour
{
    [Header("Race")]
    [Range(1, 10)] public int laps = 3;
    [Tooltip("Seconds before the race starts")]
    public float countdown = 5f;
    public Checkpoint[] checkpoints;
    public List<Color> teamColors;
    public AnimationCurve speedCurve;

    [SerializeField] private Transform startLine;
    [NonWasmSerialized] public float elapsed;
    private int currentLap = 1;

    void Start()
    {
        Debug.Log("[Race] lap " + currentLap + ", " + checkpoints.Length + " checkpoints, start at " + startLine.position);
    }
}
```

## Поддерживаемые типы [#supported-types]

| Категория | Типы |
| --- | --- |
| Значения C# | `bool`, `byte`, `sbyte`, `short`, `ushort`, `int`, `uint`, `long`, `ulong`, `char`, `float`, `double`, `string` и любые перечисления `enum` |
| Значения Unity | `Vector2`, `Vector3`, `Vector4`, `Vector2Int`, `Vector3Int`, `Quaternion`, `Color`, `Color32`, `Rect`, `RectInt`, `Bounds`, `BoundsInt`, `Matrix4x4`, `LayerMask`, `Plane`, `Ray`, `Ray2D` |
| Объекты Unity | `GameObject`, любые компоненты, включая другие собственные скрипты, и ресурсы, например `Material`, `Mesh`, `Texture2D` или `AudioClip` |
| Кривые | `AnimationCurve`, `Gradient` |
| События | `UnityEvent` компилируется и сохраняет обработчики в окне Inspector, но в текущем CCK они никогда не вызываются (см. [Поля UnityEvent](#unityevent-fields)) |
| Собственные типы | Классы и структуры с атрибутом `[Serializable]` и ключевым словом `partial` (см. ниже) |
| Коллекции | `T[]` и `List<T>` любого из перечисленных выше типов |

Следующие типы не поддерживаются, и поля этих типов пропускаются без предупреждения: `decimal`, `Dictionary` и другие типы коллекций, массивы или списки массивов или списков (`int[][]`, `List<int[]>`), собственные обобщённые классы и поля, типом которых является интерфейс. Тип `UnityEvent<T>` вообще не компилируется.

## Собственные классы и структуры [#your-own-classes-and-structs]

Укажите для класса или структуры атрибут `[System.Serializable]` и ключевое слово `partial`. Атрибут `[Serializable]` нужен Unity для отображения типа в окне Inspector, а при сборке код его сериализации генерируется во второй части класса или структуры с ключевым словом `partial`. Атрибут `[WasmSerialized]` на классе тоже подходит для сборки, но в таком случае Unity не показывает и не сохраняет поле. На структуры этот атрибут вообще нельзя ставить.

Каждое поле экземпляра такого типа должно сериализоваться по приведённым выше правилам: быть публичным и поддерживаемого типа либо иметь атрибут `[SerializeField]`. Достаточно одного закрытого вспомогательного поля, поля с атрибутом `[NonSerialized]` или `[NonWasmSerialized]` либо автосвойства, чтобы весь тип стал неподдерживаемым. Все поля такого типа пропускаются без предупреждения. Храните вспомогательное состояние в самом скрипте или в отдельном типе, который не сериализуется. Методы и поля с модификаторами `static` и `const` допустимы.

## Ссылки на объекты и ресурсы [#references-to-objects-and-assets]

Поле со ссылкой хранит дескриптор объекта в игре (см. [Работа скриптов](architecture.md#object-references-are-handles)). Возможные операции с ним зависят от того, на что указывает ссылка:

| На что ссылается поле | В игре |
| --- | --- |
| Объект или компонент в собственном контенте скрипта | Действующая ссылка, через которую можно читать и изменять объект. |
| Другой собственный скрипт | Сам объект скрипта с его полями и методами. |
| Ресурс, например материал, меш, текстура или аудиоклип | Ссылка, через которую можно читать и изменять ресурс. |
| Префаб из ресурсов проекта | Недоступен для использования: все вызовы с проверкой доступа завершаются ошибкой, включая `Instantiate`. Укажите ссылку на копию в сцене или предмете. |
| Собственный ScriptableObject | Не поддерживается. В модуле нет копии класса или данных ресурса, поэтому храните общие данные в скрипте. |

Поля `AnimationCurve` и `Gradient` содержат действующие ссылки на экземпляры этих объектов в игре, поэтому `speedCurve.Evaluate(t)` вызывает метод игры. Если вычисления выполняются часто, кешируйте результаты.

## Поля UnityEvent [#unityevent-fields]

Поле `public UnityEvent` компилируется, и в окне Inspector отображается обычный список событий. Однако при сборке в текущем CCK добавленные в этом списке обработчики не подключаются. Вызов `Invoke()` для поля ничего не делает независимо от выбранных обработчиков, при этом ни при сборке, ни в игре предупреждений нет. Вызывайте нужные методы из скрипта напрямую, например через поле со ссылкой на другой скрипт.

В обратном направлении всё работает, в том числе с аргументами. Кнопка интерфейса или компонент CVR Interactable может вызывать скрипт, как описано на странице [Вызов скриптов из событий Unity](unity-events-rewiring.md).

## Выполнение кода при сериализации и десериализации [#running-code-around-serialization]

Для выполнения дополнительного кода предусмотрены два события. Событие `OnBeforeSerialize` вызывается в редакторе Unity при сборке, непосредственно перед считыванием значений. В нём можно вычислить данные, которые попадут в сборку. Событие `OnAfterDeserialize` вызывается в игре сразу после применения значений и до `Awake`. Исключение в `OnAfterDeserialize` останавливает весь модуль, поэтому оставляйте в нём только простые операции.

```csharp
using UnityEngine;
using WasmScripting;

public partial class BuildTimeTable : WasmBehaviour
{
    public float[] sineTable;

    // Runs in the Unity editor when you build, before the values are saved.
    void OnBeforeSerialize()
    {
        sineTable = new float[64];
        for (int i = 0; i < sineTable.Length; i++)
            sineTable[i] = Mathf.Sin(i / 64f * Mathf.PI * 2f);
    }

    // Runs in the game right after the saved values are applied, before Awake.
    void OnAfterDeserialize()
    {
        Debug.Log("[Table] loaded " + sineTable.Length + " entries");
    }
}
```

## Атрибуты Inspector [#inspector-attributes]

Модуль поддерживает следующие атрибуты Unity для полей: `[SerializeField]`, `[HideInInspector]`, `[Header]`, `[Space]`, `[Tooltip]`, `[Range]`, `[ColorUsage]`, а для классов доступны `[RequireComponent]` и `[DefaultExecutionOrder]` (последний компилируется, но не действует, см. [Порядок выполнения](events.md#execution-order)). Другие атрибуты Unity, например `[TextArea]`, `[Min]`, `[ContextMenu]` или `[FormerlySerializedAs]`, компилируются в Unity, но при сборке WASM возникает ошибка `CS0246`. Если они нужны в редакторе, поместите их под условие `#if !CVR_SCRIPTING_ENVIRONMENT` (см. [Создание скрипта WASM](authoring.md#compile-defines)).

## Данные, которые не сохраняются [#what-is-not-saved]

| Данные | Что происходит |
| --- | --- |
| Изменения, внесённые скриптом во время выполнения | Теряются при выгрузке контента. Для сохранения данных мира используйте [Файловое хранилище](file-storage.md). |
| Состояние на других клиентах | Каждый клиент, в том числе клиент игрока, подключившегося позже, начинает работу со значениями из Inspector. Передавайте состояние через [Сетевой обмен](networking.md). |
| Значения полей исходного объекта при его копировании с помощью `Instantiate` | Скрипты копии получают значения из Inspector, сохранённые при сборке. Установите нужные значения в копии после `Instantiate`. |
| Поля с модификатором `static` | Общие для всех скриптов одного контента. Сбрасываются при каждой его загрузке. |
| Поля неподдерживаемых типов | Значения, заданные инициализаторами полей. |

## См. также [#related]

На странице [Создание скрипта WASM](authoring.md) описано, как использовать эти атрибуты при написании скрипта, в разделе [Жизненный цикл скрипта](runtime-lifecycle.md) указано, когда применяются значения, а на странице [События](events.md) приведён полный список событий.
