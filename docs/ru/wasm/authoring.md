---
title: Создание скрипта WASM
description: "Создание скрипта WASM для CVR с нуля, от файла C# и наследования от WasmBehaviour до подключения обработчиков событий и регистрации скрипта в дескрипторе проекта."
tags: [wasm, authoring]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
sourceHash: "8276eecc362d"
---

Скрипты WASM для CVR пишутся на C# в виде классов, производных от `WasmBehaviour`. Создайте скрипт в проекте Unity с пакетом CCK Wasm через `Assets > Create > CVR Wasm Behavior (C#)` и добавьте `CCKWasmProjectDescriptor` на корневой объект аватара, предмета или мира. Затем добавьте компонент скрипта на любой дочерний объект или внесите скрипт в список `includedScripts` дескриптора. Система автоматически распознаёт методы, названные по значениям перечислений `UnityEvents` или `GameEvents`, и вызывает их во время выполнения.

## Требования к проекту [#prerequisites]

Импортируйте `CVR.CCK.Wasm` в проект, открытый в версии Unity, совместимой с CVR CCK. Для первой сборки понадобится подключение к интернету, поскольку CCK скачивает предварительный выпуск .NET 10 SDK, WASI SDK 25 и модуль WASM для CCK версии 0.0.86. Эти инструменты и модуль сохраняются в папке `ChilloutVR/CVRBuildTools/` в каталоге локальных данных приложений (`%LOCALAPPDATA%` в Windows).

## Создание класса компонента [#create-a-behaviour]

В Unity выберите Assets > Create > CVR Wasm Behavior (C#), чтобы создать файл по следующему шаблону.

```csharp
using UnityEngine;
using WasmScripting;

public partial class NewWasmBehavior : WasmBehaviour
{
    void Start()  { }
    void Update() { }
}
```

Класс должен прямо или косвенно наследоваться от `WasmBehaviour`. На игровой объект можно добавить только неабстрактный класс, а при сборке `WasmBuildProcessor` пропускает абстрактные типы, даже если они есть в списке дескриптора.

Сохраните ключевое слово `partial` в объявлении класса, унаследованного от `WasmBehaviour`, и в любом пользовательском классе с атрибутом `[WasmSerialized]`. При сборке генератор дополняет класс кодом, который подключает его к сериализатору. Класс на основе `WasmBehaviour` компилируется и без `partial`, но его состояние сериализуется некорректно, поэтому при сборке ошибку легко пропустить.

Поддерживаются и пространства имён на уровне файла, и файлы с одним типом верхнего уровня. CCK передаёт на компиляцию только файлы, которые нашёл обработчик сборки. Сборка Unity, заданная через `asmdef`, целиком в этот процесс не входит.

## Подключение обработчиков событий [#hook-events]

Обработчик сборки находит методы по имени. Назовите публичный или закрытый метод так же, как значение в одном из двух перечислений событий, и при наступлении этого события метод будет вызван автоматически.

### Основные события Unity [#unity-events-subset]

Ниже приведены наиболее распространённые события Unity. Остальные перечислены на странице [«События»](./events.md).

```csharp
void Awake()            { }
void Start()            { }
void Update()           { }
void LateUpdate()       { }
void FixedUpdate()      { }
void OnEnable()         { }
void OnDisable()        { }
void OnDestroy()        { }
void OnTriggerEnter(Collider other) { }
void OnCollisionEnter(Collision hit) { }
```

### Игровые события [#game-events]

```csharp
void OnPlayerJoined(Player p) { }
void OnPlayerLeft(Player p)   { }
void OnPropSpawned(Prop p)    { }
void OnInstanceOwnerChange(Player newOwner) { }
void OnWorldPermissionsChanged() { }
```

`OnInstanceOwnerChange` срабатывает только при смене владельца, а `Networking.GetInstanceOwner()` в текущей сборке игры не возвращает реального игрока, поэтому ни событие, ни метод не позволяют узнать, кто сейчас владелец. Если общим состоянием должен управлять один игрок, выберите игрока с наименьшим сетевым идентификатором по схеме из раздела [об управлении общим состоянием](networking.md#authority-patterns).

### Недоступные события Unity [#disallowed-unity-events]

В `WasmBehaviour` предусмотрены заглушки для `OnServerInitialized`, `OnConnectedToServer`, `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus(bool)` и `OnApplicationPause(bool)`. Обработчики этих событий не вызываются, даже если они определены в скрипте. Заглушки находятся в блоке `#if !CVR_SCRIPTING_ENVIRONMENT` класса `WasmScripting.WasmBehaviour`.

## Сериализация состояния [#serialize-state]

По умолчанию сериализуются публичные поля, а атрибуты из `WasmScripting` позволяют переопределить это правило для каждого поля отдельно.

```csharp
using WasmScripting;

public partial class Score : WasmBehaviour
{
    public int points;                 // serialized

    [NonWasmSerialized]
    public float uiJiggleTimer;        // NOT serialized (transient UI state)

    [WasmSerialized]
    private int hiddenCombo;           // private, BUT serialized

    [WasmSerialized]
    private CustomBag savedBag;        // custom class must also carry [WasmSerialized]
}
```

К типам, которые сериализуются по умолчанию без атрибута, относятся примитивные типы C# (`int`, `bool`, `string`, `float` и другие), ссылки на `UnityEngine.Object`, массивы, `IList<T>` и `IDictionary<K,V>`. Этот набор определён в `WasmScripting.allow`, а полные правила приведены на странице [«Сериализация»](serialization.md).

## Дескриптор проекта на корневом объекте [#attach-to-a-content-root]

Компонент `CCKWasmProjectDescriptor` должен находиться на корневом объекте аватара, предмета или мира. В окне Inspector выберите `Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor`. Поля типа `WasmScripting.CCKWasmProjectDescriptor` приведены в таблице.

| Поле | Назначение |
| --- | --- |
| `enableDebugging` | Включает сборку в конфигурации `Debug`. Она выполняется медленнее и включает отладочные символы. В Play Mode поле переключается автоматически. |
| `enableReflection` | Убирает `<IlcDisableReflection>true</IlcDisableReflection>` из сгенерированного csproj. Включает рефлексию во время выполнения и заметно увеличивает размер `.wasm`. |
| `includedScripts[]` | Скрипты C#, которые компилируются в модуль, даже если в иерархии нет использующего их компонента. Каждая запись содержит `isActive` и ссылку на `MonoScript`. |
| `projectDefines[]` | Пользовательские символы препроцессора (`isActive` и `define`). Имена автоматически приводятся к допустимым идентификаторам. |
| `externalProjectPath` | Путь к вашему `.csproj`. Если путь задан, процесс сборки запускает `dotnet publish` прямо для этого проекта, пропускает генерацию csproj и использует полученный результат как модуль. |

Есть два способа включить скрипт в сборку. Обычно достаточно поместить компонент на основе `WasmBehaviour` на любой игровой объект в составе контента. Обработчик сборки найдёт компонент при обходе иерархии корневого объекта. Для вспомогательного типа или обработчика, который вызывается динамически и не добавляется как компонент, внесите ссылку `MonoScript` в список `includedScripts`.

## Символы условной компиляции [#compile-defines]

При генерации файла csproj CCK всегда определяет ровно один из символов `CVR_SCRIPTING_CONTEXT_AVATAR`, `CVR_SCRIPTING_CONTEXT_PROP` или `CVR_SCRIPTING_CONTEXT_WORLD` в зависимости от типа собираемого контента, а затем добавляет пользовательские символы из `projectDefines`.

Теперь символ контекста позволяет исключить при компиляции вызовы, для которых нет привязок в нужном компоновщике. Начиная с CCK 4.0.2 Preview.3 модули миров используют компоновщик для миров, а модули предметов и аватаров используют компоновщик для предметов. В нём нет привязок для создания объектов, глобальных настроек рендеринга и физики, `Input`, вычислений на GPU, `World`, `WorldSettings`, `WorldPermissions` и `FileStorage`. В скриптах предметов и аватаров вызовы этих API компилируются, но во время выполнения не дают эффекта, поэтому поместите код, предназначенный только для миров, под условие `#if CVR_SCRIPTING_CONTEXT_WORLD`. Различия описаны в разделе [о компоновщике](permissions.md#layer-1-the-linker) на странице разрешений.

В среде выполнения скрипта также определён символ `CVR_SCRIPTING_ENVIRONMENT`, который `WasmScripting.WasmBehaviour` использует в начале файла. С помощью этого символа можно отделить инструменты редактора Unity от кода, компилируемого для WASM. Например, поместите типы, нужные только редактору, под условие `#if !CVR_SCRIPTING_ENVIRONMENT`.

## Вызовы методов [#invoke-and-call]

Из скрипта методы вызываются так же, как в обычном коде C#. Если к компоненту обращается система `UnityEvent`, например через `Button.onClick`, обработчик сборки автоматически переписывает постоянные вызовы так, чтобы они проходили через `TriggerScriptEvent(...)`. Подробнее это описано на странице [«Перенастройка событий Unity»](unity-events-rewiring.md).

## Текущие ограничения [#current-limitations]

Как указано выше, генератору сериализации требуется, чтобы каждый класс, унаследованный от `WasmBehaviour`, и каждый пользовательский класс с атрибутом `[WasmSerialized]` были объявлены с модификатором `partial`.

Из-за ограничения CCK скрипты, добавленные на префабы вне основной сцены, не попадают в модуль WASM. Поместите нужные объекты в основную сцену и оставьте их неактивными до момента, когда понадобится создать их экземпляры. Обход содержимого префабов вне сцены тоже приводит к ошибкам доступа, поскольку этому содержимому назначается область доступа `CVRScriptScopeContext.None`, при которой проверка всегда завершается отказом.

В текущей сборке клиент присваивает корневому объекту аватара контекст владельца `None`. Поэтому, если привязка, вызванная из скрипта аватара, выполняет `CheckAccess`, возникает исключение. Подробнее о причине см. в разделе [о контексте скрипта](permissions.md#layer-2-the-script-context) на странице разрешений.

Поскольку поля типа `ScriptableObject` не поддерживаются, храните общие данные в сериализуемых полях компонента `WasmBehaviour`.

Атрибут `[DefaultExecutionOrder]` не меняет порядок выполнения скриптов относительно встроенных систем Unity или CVR. На порядок выполнения компонентов WASM в одной виртуальной машине тоже нельзя полагаться. Чтобы выполнить код после всех остальных, используйте `PostUpdate`, `PostLateUpdate` или `PostFixedUpdate` (см. [порядок выполнения событий](events.md#execution-order)).

Поскольку компонент `Animator` не может анимировать поля `WasmBehaviour`, меняйте это состояние вызовами методов из скрипта.

Вызовы `StartCoroutine` и асинхронный код выполняются в одном потоке WASM, причём между точками ожидания управление Unity не возвращается. Для периодических задач используйте `Update` или `FixedUpdate`.

## Подготовка к сборке [#before-you-build]

Убедитесь, что на корневом объекте установлен `CCKWasmProjectDescriptor`, а каждый тип, на который ссылается `MonoScript`, наследуется от `WasmBehaviour` и объявлен с модификатором `partial`. Проверьте, что скрипт не использует недоступные API, например `Application`, `System.IO` и `System.Net`. Для скрипта предмета или аватара исключите также вызовы, доступные только в мирах (см. [список недоступного API](api/not-exposed.md)). Скрипт также не должен зависеть от перечисленных выше недоступных событий Unity.

Чтобы состояние сохранилось к моменту запуска в игре, храните его в полях, которые сериализуются по умолчанию или помечены атрибутом `[WasmSerialized]`. Объекты, экземпляры которых скрипт создаёт во время выполнения, должны заранее находиться в основной сцене. Их можно оставить неактивными. Проверьте также, что в `WasmBehaviour` нет полей типа `ScriptableObject`.

## Исходный код [#source]

| Источник | Содержимое |
| --- | --- |
| `WasmScripting.WasmBehaviour` | Базовый класс `MonoBehaviour` для скриптов WASM. Содержит также пустые заглушки для `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause`, `OnServerInitialized` и `OnConnectedToServer`. |
| Пространство имён `WasmScripting` (Assembly-CSharp.dll) | `ExternallyVisibleAttribute`, `SerializationAttributes` (`WasmSerialized`, `NonWasmSerialized`), `WasmRuntimeInitializeOnLoadMethod`. |
| `WasmScripting.CCKWasmProjectDescriptor` | Поля дескриптора (`enableDebugging`, `enableReflection`, `includedScripts`, `projectDefines`, `externalProjectPath`). |
| `Assets/CVR.CCK.Wasm/CCK/Editor/Templates/WasmBehaviorTemplate.cs.template` | Шаблон для пункта меню `Assets > Create > CVR Wasm Behavior (C#)`. |

## См. также [#related]

Полный каталог событий с сигнатурами приведён на странице [«События»](events.md). На странице [«Разрешения и контроль доступа»](permissions.md) разобрано, почему вызов может привести к исключению `WasmAccessDeniedException`, а на странице [«Процесс сборки»](build-pipeline.md) описаны действия CCK после нажатия кнопки сборки.
