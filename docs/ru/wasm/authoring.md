---
title: Написание скрипта WASM
description: "Создание скриптов WASM для ChilloutVR: правила классов скриптов, взаимные вызовы, добавление скриптов во время выполнения и недоступные возможности C#."
tags: [wasm, authoring]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
sourceHash: "9c23dab2c3fb"
---

Скрипт WASM представляет собой класс C#, который наследуется от `WasmBehaviour` и добавляется как компонент на объект внутри мира, предмета или аватара. Он пишется почти так же, как `MonoBehaviour` в Unity, с учётом нескольких правил, связанных с компиляцией в модуль, работающий в песочнице. Здесь описаны эти правила и способы взаимодействия скриптов.

## Создание компонента WASM [#create-a-behaviour]

В окне Project выберите Create > CVR Wasm Behavior (C#). Unity создаст файл `NewWasmBehavior.cs` по следующему шаблону, присвоив классу имя файла:

```csharp
using UnityEngine;
using WasmScripting;

public partial class NewWasmBehavior : WasmBehaviour
{
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
```

Добавьте скрипт как компонент на любой объект внутри контента и выполните сборку. CCK самостоятельно находит все компоненты скриптов в контенте, включая компоненты на неактивных объектах. Дополнительная настройка не нужна. Компонент CCK Wasm Project Descriptor необязателен и содержит только настройки сборки (см. [Сборка](build-pipeline.md#project-descriptor)).

## Правила для классов скриптов [#rules-for-script-classes]

| Правило | Что произойдёт при несоблюдении |
| --- | --- |
| Наследуйтесь от `WasmBehaviour` напрямую или через собственный базовый класс. | Класс, наследующийся от `MonoBehaviour`, не компилируется в модуль из-за ошибки `CS7036` и не запускается в игре. |
| Объявляйте класс как `partial`. | При сборке к классу добавляется вторая часть, и возникает ошибка `CS0260`. |
| Оставляйте публичный конструктор без параметров или вовсе не объявляйте конструктор. | Конструктор с параметрами прерывает сборку с ошибкой `CS7036` в сгенерированном файле, а конструктор без параметров с модификатором `private` или `protected` приводит к ошибке `WASM0001`. Выполняйте инициализацию в `Awake` или `Start`. |
| Размещайте в каждом файле один класс скрипта с именем, совпадающим с именем файла. | Unity требует совпадения имён для компонентов. Дополнительный класс скрипта в файле также может привести к тому, что игра создаст экземпляр другого скрипта, поскольку при сборке классы скриптов нумеруются по имени. |
| Присваивайте каждому классу скрипта уникальное имя, даже в разных пространствах имён. | При сборке классы скриптов различаются только по имени, поэтому два одноимённых класса скриптов приводят к сбою даже в разных пространствах имён. Сначала предупреждение `CS8785` сообщает, что имя сгенерированного файла должно быть уникальным, затем появляется `error CS0103: The name 'WasmInitializationHelper' does not exist in the current context`. |
| Объявляйте методы обработки событий в общем базовом классе как `protected`. | Метод обработки события с модификатором `private` в базовом классе прерывает сборку с ошибкой `CS0122`. |
| Не объявляйте публичные поля как `readonly`. | Сборка прерывается с ошибкой `CS0192` (см. [Сериализация](serialization.md#which-fields-are-included)). |

Абстрактные базовые классы допустимы, если классы, добавляемые на объекты, не являются абстрактными. Пространства имён на уровне файла также поддерживаются.

## Взаимодействие скриптов [#how-scripts-work-together]

Все скрипты одного элемента контента работают в одном модуле и взаимодействуют так же, как обычные скрипты Unity. Поле, типом которого служит класс скрипта, отображается в окне Inspector и в игре содержит ссылку на экземпляр другого скрипта. Методы `GetComponent<T>()`, `GetComponentInChildren<T>()`, `GetComponentInParent<T>()` и их варианты для поиска нескольких компонентов находят скрипты собственного контента по классу. Поля `static` общие для всех скриптов этого контента. Вызов метода другого скрипта представляет собой обычный вызов C# без дополнительных затрат.

Эти два скрипта работают в мирах и предметах:

```csharp
using UnityEngine;
using WasmScripting;

public partial class Scoreboard : WasmBehaviour
{
    public int score;

    public void AddPoints(int points)
    {
        score += points;
        Debug.Log("[Scoreboard] score is now " + score);
    }
}
```

```csharp
using UnityEngine;
using WasmScripting;

public partial class Target : WasmBehaviour
{
    public Scoreboard scoreboard;   // drag the object with the Scoreboard here
    public int points = 10;

    void Start()
    {
        if (scoreboard == null)
            scoreboard = GetComponentInParent<Scoreboard>();
    }

    [ExternallyVisible]
    public void Hit()
    {
        if (scoreboard != null)
            scoreboard.AddPoints(points);
    }
}
```

Атрибут `[ExternallyVisible]` позволяет кнопке интерфейса или компоненту CVR Interactable вызвать `Hit` (см. [Вызов скриптов из событий Unity](unity-events-rewiring.md)). Скрипты другого контента недоступны: предмет не может найти или вызвать скрипт мира. Для связи с копиями собственного контента на других клиентах отправляйте сообщения через [сетевой обмен](networking.md).

## Добавление скриптов во время выполнения [#adding-scripts-at-run-time]

Вызов `AddComponent<T>()` для собственного класса скрипта компилируется и работает в тестовом режиме CCK в редакторе, но в текущей сборке игры вызывает исключение в скриптах миров и предметов. Добавьте скрипт на объект в Unity, снимите флажок у компонента, задайте значения его полей из кода и включите его через `enabled = true`. В этот момент вызывается `OnEnable`, а `Start` вызывается перед следующим `Update`. Эти два скрипта работают в мирах и предметах:

```csharp
using UnityEngine;
using WasmScripting;

public partial class SpinnerSwitch : WasmBehaviour
{
    public Spinner spinner;   // a Spinner in this prop or world, unticked in the inspector

    [ExternallyVisible]
    public void StartSpinning()
    {
        if (spinner == null) return;

        spinner.degreesPerSecond = 180f;
        spinner.enabled = true;   // OnEnable runs now, Start before its next Update
    }
}
```

```csharp
using UnityEngine;
using WasmScripting;

public partial class Spinner : WasmBehaviour
{
    public float degreesPerSecond = 45f;

    void Update()
    {
        transform.Rotate(0f, degreesPerSecond * Time.deltaTime, 0f);
    }
}
```

Компоненты Unity, например `Light`, можно добавлять только в мирах (см. [Вызовы, доступные только скриптам миров](architecture.md#what-only-world-scripts-can-call)). В текущей сборке игры скрипты аватаров вообще не могут добавлять компоненты.

## Символы условной компиляции [#compile-defines]

При сборке определяется ровно один символ типа контента. Благодаря этому можно исключить код, который неприменим к данному типу:

| Символ | Когда определяется |
| --- | --- |
| `CVR_SCRIPTING_CONTEXT_WORLD` | При сборке мира |
| `CVR_SCRIPTING_CONTEXT_PROP` | При сборке предмета |
| `CVR_SCRIPTING_CONTEXT_AVATAR` | При сборке аватара |
| `CVR_SCRIPTING_ENVIRONMENT` | Всегда при сборке WASM, но никогда при обычной компиляции в Unity |

Помещайте вызовы, доступные только в мирах, внутри блока `#if CVR_SCRIPTING_CONTEXT_WORLD`: в предмете или аватаре они компилируются, но ничего не делают. Используйте `#if !CVR_SCRIPTING_ENVIRONMENT` для кода, который нужен только Unity, например вспомогательных средств редактора или атрибутов, отсутствующих в модуле. Собственные символы задаются в поле Project Defines дескриптора проекта.

Этот пример предназначен для мира или предмета. На аватаре выражение `lamp.enabled = true` вызывает исключение в текущей сборке игры (см. [Скрипты аватаров](permissions.md#avatar-scripts)).

```csharp
using UnityEngine;
using WasmScripting;

public partial class Lamp : WasmBehaviour
{
    public Light lamp;

    void Start()
    {
#if CVR_SCRIPTING_CONTEXT_WORLD
        RenderSettings.fog = true;   // world only, so it is left out of prop and avatar builds
#endif
        lamp.enabled = true;
    }

#if !CVR_SCRIPTING_ENVIRONMENT
    // Compiled by Unity for the inspector, never compiled into the module.
    [ContextMenu("Find Lamp")]
    void FindLamp()
    {
        lamp = GetComponentInChildren<Light>();
    }
#endif
}
```

## Недоступные возможности [#what-is-not-available]

| Недоступная возможность | Что использовать взамен |
| --- | --- |
| `StartCoroutine`, `Invoke`, `InvokeRepeating` | Не компилируются. Отсчитывайте время в `Update`. |
| Потоки и код `async`, приостанавливающий выполнение в ожидании | В модуле нет потоков и некому возобновить выполнение ожидающего метода (см. [Выполнение скриптов](architecture.md#one-thread-one-call-at-a-time)). |
| `System.IO`, `System.Net`, `UnityEngine.Application` и другие API за пределами песочницы | На странице [Недоступный API](api/not-exposed.md) перечислены альтернативы, например [файловое хранилище](file-storage.md) в мирах. |
| Рефлексия (`Type.GetType`, `GetMethod`, `Activator.CreateInstance`) | Используйте `switch` или делегаты либо включите Enable Reflection (см. [Сборка](build-pipeline.md#reflection)). |
| `OnMouseDown` и остальные события мыши, `OnGUI` | Используйте кнопку интерфейса, компонент CVR Interactable или `CVRInput` (см. [События](events.md#mouse-events)). |
| `Debug.DrawLine` и `Debug.DrawRay` | Компилируются, но ничего не рисуют. |
| Данные в собственных ресурсах ScriptableObject | Храните общие данные в полях скрипта. |
| Скрипты на ресурсах префабов вне сцены | Поместите объект в сцену или предмет, при необходимости оставьте его неактивным, и копируйте через `Instantiate` (только в мирах). |
| Анимация полей скрипта через `Animator` | Изменяйте значения из кода или считывайте параметры Animator. |

## Проверка перед сборкой [#before-you-build]

Убедитесь, что каждый класс на объекте наследуется от `WasmBehaviour` и объявлен как `partial`, что вызовы, доступные только в мирах, в общих скриптах находятся внутри блока `#if CVR_SCRIPTING_CONTEXT_WORLD`, а каждый метод, вызываемый кнопкой, имеет атрибут `[ExternallyVisible]`. [Валидатор скриптов](validator.mdx) проверяет соответствие скрипта этим правилам до начала сборки в Unity.

## Связанные страницы [#related]

На странице [События](events.md) приведены все события с сигнатурами, на странице [Сериализация](serialization.md) указано, какие поля попадают в игру, на странице [Доступ скриптов к контенту](permissions.md) объясняются причины отказа в вызове, а на странице [Сборка](build-pipeline.md) описано, что происходит при запуске сборки.
