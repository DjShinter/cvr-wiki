---
title: Создание скрипта WASM
description: "Как написать скрипт WASM для CVR с нуля, создать файл C#, унаследовать WasmBehaviour, добавить обработчики событий и зарегистрировать скрипт в дескрипторе проекта."
tags: [wasm, authoring]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
sourceHash: "8276eecc362d"
---

Скрипт WASM представляет собой класс C#, унаследованный от `WasmBehaviour`. Создайте его в проекте Unity с пакетом CCK Wasm (`Assets > Create > CVR Wasm Behavior (C#)`). Добавьте `CCKWasmProjectDescriptor` на корневой объект аватара, предмета или мира, затем добавьте компонент на любой дочерний объект или внесите скрипт в список `includedScripts` дескриптора. Система автоматически находит методы, названные по значениям перечислений `UnityEvents` или `GameEvents`, и вызывает их во время выполнения.

## Что понадобится

Используйте версию Unity, которая соответствует CVR CCK, и импортируйте в проект пакет `CVR.CCK.Wasm`. Для первой сборки также нужно подключение к интернету. В папку `ChilloutVR/CVRBuildTools/` внутри каталога локальных данных приложений (`%LOCALAPPDATA%` в Windows) скачиваются предварительная версия .NET 10 SDK, WASI SDK 25 и модуль WASM для CCK версии 0.0.86.

## Создайте класс поведения

В Unity выберите Assets > Create > CVR Wasm Behavior (C#). Новый файл создаётся по этому шаблону.

```csharp
using UnityEngine;
using WasmScripting;

public partial class NewWasmBehavior : WasmBehaviour
{
    void Start()  { }
    void Update() { }
}
```

Класс должен наследовать `WasmBehaviour` напрямую или через другой класс. Если вы хотите добавлять экземпляры класса на объекты GameObject, класс должен допускать создание экземпляров. `WasmBuildProcessor` пропускает абстрактные типы из списка дескриптора.

Сохраните ключевое слово `partial`. Оно нужно и классу, унаследованному от `WasmBehaviour`, и любому вашему классу с атрибутом `[WasmSerialized]`. При сборке генерируется вторая часть класса для подключения к сериализатору. Класс `WasmBehaviour` без `partial` всё равно компилируется, но сериализация работает некорректно, так что эту ошибку легко пропустить.

Можно объявить пространство имён на весь файл или поместить в файл один тип верхнего уровня. CCK компилирует только файлы по собранным путям. Вся сборка Unity, заданная через `asmdef`, в этот процесс не входит.

## Добавьте обработчики событий

Обработчик сборки распознаёт события по именам методов. Дайте открытому или закрытому методу имя одного из значений этих перечислений, и он будет вызываться автоматически.

### Основные события Unity

Ниже самые распространённые события. Полный список есть на странице [событий](./events.md).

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

### Игровые события

```csharp
void OnPlayerJoined(Player p) { }
void OnPlayerLeft(Player p)   { }
void OnPropSpawned(Prop p)    { }
void OnInstanceOwnerChange(Player newOwner) { }
void OnWorldPermissionsChanged() { }
```

Событие `OnInstanceOwnerChange` срабатывает только при смене владельца, а `Networking.GetInstanceOwner()` в текущей сборке игры не возвращает реального игрока. Поэтому ни событие, ни метод не сообщают скрипту, кто сейчас владелец. Чтобы поручить одному игроку управление общим состоянием, выберите игрока с наименьшим сетевым идентификатором по схеме из раздела [сетевого обмена](networking.md#authority-patterns).

### Недоступные события Unity

В `WasmBehaviour` для `OnServerInitialized`, `OnConnectedToServer`, `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus(bool)` и `OnApplicationPause(bool)` предусмотрены заглушки. Эти обработчики не запустятся, даже если вы их определите. Заглушки находятся в блоке `#if !CVR_SCRIPTING_ENVIRONMENT` класса `WasmScripting.WasmBehaviour`.

## Сериализуйте состояние

Открытые поля сериализуются по умолчанию. Атрибуты из `WasmScripting` позволяют менять это правило для отдельных полей.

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

Без атрибута по умолчанию сериализуются примитивные типы C# (`int`, `bool`, `string`, `float` и другие), ссылки на `UnityEngine.Object`, массивы, `IList<T>` и `IDictionary<K,V>`. Эти типы указаны в `WasmScripting.allow`. Полные правила приведены в разделе [сериализации](serialization.md).

## Добавьте дескриптор на корень контента

На корневом объекте GameObject аватара, предмета или мира должен быть компонент `CCKWasmProjectDescriptor`. В Inspector добавьте его через `Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor`. Ниже поля `WasmScripting.CCKWasmProjectDescriptor`.

| Поле | Назначение |
| --- | --- |
| `enableDebugging` | Включает сборку в конфигурации `Debug`. Она выполняется медленнее и включает отладочные символы. В Play Mode поле переключается автоматически. |
| `enableReflection` | Убирает `<IlcDisableReflection>true</IlcDisableReflection>` из сгенерированного csproj. Включает рефлексию во время выполнения и заметно увеличивает размер `.wasm`. |
| `includedScripts[]` | Скрипты C#, которые компилируются в модуль, даже если в иерархии нет использующего их компонента. Каждая запись содержит `isActive` и ссылку на `MonoScript`. |
| `projectDefines[]` | Пользовательские символы препроцессора (`isActive` и `define`). Имена автоматически приводятся к допустимым идентификаторам. |
| `externalProjectPath` | Путь к вашему `.csproj`. Если путь задан, процесс сборки запускает `dotnet publish` прямо для этого проекта, пропускает генерацию csproj и использует полученный результат как модуль. |

Скрипт попадает в сборку двумя способами. Обычно достаточно добавить класс, унаследованный от `WasmBehaviour`, как компонент на любой объект GameObject внутри корневого объекта. Обработчик сборки просматривает всю иерархию. Для вспомогательных типов или обработчиков, которые вы вызываете динамически и не добавляете как компоненты, внесите `MonoScript` в `includedScripts`.

## Символы условной компиляции

В сгенерированном csproj всегда определяется ровно один из символов `CVR_SCRIPTING_CONTEXT_AVATAR`, `CVR_SCRIPTING_CONTEXT_PROP` или `CVR_SCRIPTING_CONTEXT_WORLD` в зависимости от типа собираемого контента. К нему добавляются пользовательские символы из `projectDefines`.

Символ контекста теперь влияет на доступность вызовов. Начиная с CCK 4.0.2 Preview.3, для модулей миров используется компоновщик для миров, а для модулей предметов и аватаров используется компоновщик для предметов. В нём недоступны создание объектов, глобальные настройки рендеринга и физики, `Input`, вычисления на GPU, `World`, `WorldSettings`, `WorldPermissions` и `FileStorage`. Вызовы этих API из предмета или аватара компилируются, но ничего не делают во время выполнения, поэтому помещайте код только для миров под `#if CVR_SCRIPTING_CONTEXT_WORLD`. Подробнее об этом в разделе [компоновщика](permissions.md#layer-1-the-linker) на странице разрешений.

В среде выполнения скрипта также определён `CVR_SCRIPTING_ENVIRONMENT`. Класс `WasmScripting.WasmBehaviour` использует его в начале файла. С ним вы можете отделить инструменты редактора Unity от кода, который компилируется для WASM. Например, поместите типы, нужные только в редакторе, под `#if !CVR_SCRIPTING_ENVIRONMENT`.

## Вызовы методов

Внутри скрипта методы вызываются обычным способом C#. Вызовы вашего класса поведения из системы `UnityEvent` в Unity, например от `Button.onClick`, перенаправляются автоматически. Обработчик сборки переписывает вызовы постоянных обработчиков так, чтобы они шли через `TriggerScriptEvent(...)`. Подробности есть в разделе [перенастройки событий Unity](unity-events-rewiring.md).

## Текущие ограничения

Каждый класс, унаследованный от `WasmBehaviour`, и каждый пользовательский класс с `[WasmSerialized]` должны быть объявлены как `partial`. Это требование генератора сериализации.

Из-за ограничения CCK скрипты на префабах вне основной сцены не попадают в модуль WASM. Поместите нужные объекты в основную сцену, оставьте их неактивными до нужного момента и создавайте экземпляры из этих объектов. При обходе префабов вне сцены тоже возникают ошибки доступа. Система назначает их содержимому область доступа `CVRScriptScopeContext.None`, которую отклоняет любая проверка доступа.

Скрипты аватаров в текущем клиенте не проходят проверки доступа. Корневой объект аватара получает контекст владельца `None`, поэтому любая привязка с вызовом `CheckAccess` выбрасывает исключение для аватаров. Причина разобрана в разделе [контекста скрипта](permissions.md#layer-2-the-script-context) на странице разрешений.

Поля типа `ScriptableObject` не поддерживаются. Храните общие данные в сериализуемых полях компонента `WasmBehaviour`.

Атрибут `[DefaultExecutionOrder]` не меняет порядок запуска скриптов относительно встроенных систем Unity или CVR. Порядок запуска классов поведения внутри одной виртуальной машины тоже не гарантирован. Если нужно выполнить код после всех остальных, используйте `PostUpdate`, `PostLateUpdate` или `PostFixedUpdate` (см. [порядок выполнения событий](events.md#execution-order)).

Компонент `Animator` не может анимировать поля `WasmBehaviour`. Управляйте этим состоянием вызовами методов из скрипта.

Вызовы `StartCoroutine` и асинхронный код выполняются в единственном потоке WASM и не возвращают управление Unity между точками ожидания. Периодические задачи выполняйте в `Update` или `FixedUpdate`.

## Перед сборкой

Проверьте, что на корневом объекте есть `CCKWasmProjectDescriptor`, а каждый тип, на который ссылается `MonoScript`, наследует `WasmBehaviour` и объявлен как `partial`. Исключите из скрипта недоступные API, например `Application`, `System.IO` и `System.Net`. В предметах и аватарах также исключите API, доступные только в мирах (см. [список недоступного API](api/not-exposed.md)). Проверьте, что скрипт не зависит от недоступных событий Unity, описанных выше.

Храните состояние, которое должно сохраниться при запуске, в полях, которые сериализуются по умолчанию или имеют атрибут `[WasmSerialized]`. Любой объект GameObject, экземпляр которого вы создаёте во время выполнения, должен уже находиться в основной сцене. Он может быть неактивным. В `WasmBehaviour` не должно быть полей типа `ScriptableObject`.

## Исходный код

| Источник | Содержимое |
| --- | --- |
| `WasmScripting.WasmBehaviour` | Базовый класс `MonoBehaviour` для скриптов WASM. Содержит также пустые заглушки для `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause`, `OnServerInitialized` и `OnConnectedToServer`. |
| Пространство имён `WasmScripting` (Assembly-CSharp.dll) | `ExternallyVisibleAttribute`, `SerializationAttributes` (`WasmSerialized`, `NonWasmSerialized`), `WasmRuntimeInitializeOnLoadMethod`. |
| `WasmScripting.CCKWasmProjectDescriptor` | Поля дескриптора (`enableDebugging`, `enableReflection`, `includedScripts`, `projectDefines`, `externalProjectPath`). |
| `Assets/CVR.CCK.Wasm/CCK/Editor/Templates/WasmBehaviorTemplate.cs.template` | Шаблон для пункта меню `Assets > Create > CVR Wasm Behavior (C#)`. |

## См. также

В разделе [событий](events.md) приведён полный каталог с сигнатурами. На странице [разрешений](permissions.md) описано, почему вызов может выбросить `WasmAccessDeniedException`, а в разделе [процесса сборки](build-pipeline.md) разобрано, что происходит при запуске сборки в CCK.
