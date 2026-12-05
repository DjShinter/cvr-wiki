---
title: Архитектура
description: Как CVR встраивает Wasmtime, распределяет привязки хоста между компоновщиками для миров и предметов и создаёт отдельный Store для каждого корня контента.
tags: [wasm, architecture]
source: "WasmScripting.WasmManager (Assembly-CSharp.dll)"
sourceHash: "98627a8e8659"
---

В каждом сеансе CVR создаёт общий `Engine` Wasmtime и два объекта `Linker`. При создании экземпляра модуля мира используется компоновщик для миров. Для модулей предметов и аватаров используется компоновщик для предметов, из которого исключены импорты, доступные только в мирах. Каждый корень контента со скомпилированным модулем получает собственные `Store` и `Instance`. Если вызов превышает отведённый лимит времени в миллисекундах, Wasmtime прерывает его с помощью механизма эпох. По этой схеме можно разобраться, почему вызов в предмете ведёт себя иначе, чем в мире, и что хранится в дескрипторе объекта.

## Уровни

```mermaid
flowchart LR
  guest["Your WASM module"] <-->|Wasmtime ABI| vm["WasmVM<br/>one per content root"]
  world["World linker"] --> vm
  prop["Prop linker"] --> vm
  engine["WasmManager<br/>shared Engine"] --> world
  engine --> prop
```

| Уровень | Что в него входит |
| --- | --- |
| Ваш модуль WASM | Импорты из `CVR`, `UnityEngine`, `UnityEngine.UI`, `TMPro`, `env` и `wasi_snapshot_preview1`. Экспортированные функции `_initialize`, `scripting_initialize`, `scripting_create_instance`, `scripting_alloc`, `scripting_raise_exception` и точки входа `scripting_call_*`. |
| ABI Wasmtime | Значения `i32`, `i64`, `f32` и `f64`, а также линейная память модуля. |
| `WasmVM` (хост, по одному на корень контента) | `Store`, `Module`, `Instance` и `VMData` одного мира, предмета или аватара. |
| Компоновщики для миров и предметов | Заполняются методами `BindingManager.BindWorld` и `BindingManager.BindProp`. Первый используется для миров, второй для предметов и аватаров. |
| `WasmManager` | Общие `Config` и `Engine`, доступные через обёртку `CVR.Wasmtime`. |

## Общие объекты WasmManager

`WasmManager` хранит объекты Wasmtime, общие для всего процесса.

```csharp
public static Config Config { get; private set; }
public static Engine Engine { get; private set; }
public static Linker WorldLinker { get; private set; }
public static Linker PropLinker { get; private set; }
```

Метод `Awake()` создаёт `Config`, включая прерывание по эпохам, ссылочные типы, возврат нескольких значений, операции над блоками памяти, отладочную информацию, SIMD и исключения WASM. Поддержка потоков всегда выключена. Затем метод создаёт `Engine` и оба компоновщика, регистрирует таблицу исключений (`BindingManager.Initialize`), добавляет привязки в каждый компоновщик и запускает фоновый поток `WasmEpochTimer`. В Windows он также повышает разрешение системного таймера до 1 мс, чтобы точнее отсчитывать лимит времени.

Обёртка Wasmtime входит в собственную сборку CVR `CVR.Wasmtime` (`Assets/CVR.CCK.Wasm/Wasmtime/CVR.Wasmtime.dll`). Нативные библиотеки для `win-x64` и `android-aarch64` лежат в `Assets/CVR.CCK.Wasm/Wasmtime/runtimes/`. В старых версиях CCK использовался пакет `Wasmtime.Dotnet` 34.0.2.

## Компоновщики для миров и предметов

Класс `WasmScripting.BindingManager` заполняет компоновщики. Этот же класс входит в CCK.

```csharp
public static void BindWorld(Linker linker) {
    WasmStubs.DefineWasmStubs(linker);
    RegisterBindings.RegisterWorld(linker);
    BindManualShared(linker);
    ObjectLinks.BindWorldOnly(linker);
    GameObjectLinks.BindWorldOnly(linker);
    GraphicsBufferLinks.Bind(linker);
    WorldBindings.BindMethods(linker);
    WorldSettingsBindings.BindMethods(linker);
    WorldPermissionsBindings.BindMethods(linker);
    FileStorageBindings.BindMethods(linker);
}
```

Метод `BindProp` регистрирует те же заглушки и вызывает только `RegisterBindings.RegisterProp` и `BindManualShared`. Через `BindManualShared` оба компоновщика получают `Debug.Log*`, `Object.Destroy*`, `GameObject.GetComponent*` и общие API CVR. К ним относятся Player, Avatar, AvatarPoint, LocalPlayer, LocalPlayer.CharacterController, Networking, Portal, Prop и вспомогательные функции WasmUtils.

`WasmScriptingBridge` выбирает компоновщик для виртуальной машины.

| Контент | Как загружается | Компоновщик |
| --- | --- | --- |
| Мир | `SetupWasmInScene` после загрузки сцены мира | `WasmManager.WorldLinker` |
| Предмет | `SetupWasmOnGameObject` (задача загрузчика контента) | `WasmManager.PropLinker` |
| Аватар | `SetupWasmOnGameObject` (задача загрузчика контента) | `WasmManager.PropLinker` |

В режиме тестирования в редакторе CCK использует ту же схему выбора по `CVRAssetInfo.type` (`WasmScripting.WasmVM`).

### Что есть только в компоновщике для миров

| Группа | Члены типов |
| --- | --- |
| Классы привязок целиком | `Input`, `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`. |
| Создание объектов | `Object.Instantiate*`, `GameObject.AddComponent`, а также конструкторы и фабричные методы, например `new GameObject`, `new Material`, `new Mesh`, `new Texture2D`, `new RenderTexture`, `RenderTexture.GetTemporary`, `Sprite.Create`, `AudioClip.Create`. |
| Изменение глобального состояния | Запись в свойства `RenderSettings.*`, `Shader.SetGlobal*`, `Physics.gravity`, `Physics2D.gravity`, `Time.timeScale`, настройки теней `QualitySettings`, `Random.InitState`, регистрация данных и связей `NavMesh`, `NavMeshSurface.BuildNavMesh`. |
| Прямой рендеринг | `Camera.Render*`, командные буферы камеры, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels`, `GraphicsBuffer.SetData` и `GetData`. |
| API CVR | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage`. |

Списки по типам приведены в [каталоге привязок](api/bindings-surface.mdx) и в разделе [доступного API UnityEngine](api/unity-surface.md).

Модуль предмета или аватара с импортом функции, доступной только в мирах, всё равно проходит компоновку. `WasmVM.FillNonLinkedWithEmptyStubs` заменяет каждый неразрешённый импорт функции заглушкой, которая обнуляет результат. Такой вызов ничего не делает и возвращает `0`, `false` или `default`. Если функция возвращает объект, модуль получает дескриптор `0` и создаёт для него обёртку, поскольку нулевой ссылке соответствует только дескриптор `-1`. Поэтому при вызове из предмета вы можете получить объект, с которым ошибка возникнет только при дальнейшем обращении.

## Сгенерированные и написанные вручную привязки

Для каждого типа Unity генерируется класс привязок в `WasmScripting.Bindings.<Namespace>`. Эти классы входят в `Assembly-CSharp.dll` и в игре, и в CCK. Например, `WasmScripting.Bindings.UnityEngine.TransformLinks`, `WasmScripting.Bindings.UnityEngine.UI.ImageLinks`, `WasmScripting.Bindings.TMPro.TMP_TextLinks` и `WasmScripting.Bindings.Unity.AI.Navigation.NavMeshSurfaceLinks`. В каждом есть методы `BindWorld` и `BindProp`. Для каждого типа `WasmScripting.Bindings.RegisterBindings` вызывает один из этих методов.

Для вызовов, которым нужны особый маршалинг или дополнительные проверки, привязки пишут вручную в классах `WasmScripting.Bindings.Manual` (`DebugLinks`, `ObjectLinks`, `GameObjectLinks`, `GraphicsBufferLinks`). Все привязки CVR тоже написаны вручную (`WasmScripting.PlayerBindings`, `PropBindings`, `WorldBindings` и другие). В CCK есть их копии.

Классы проверок (`WasmEngineGuards`, `WasmGlobalStateGuards`, `WasmShaderGuards`, `WasmTextureGuards`, `WasmInputGate`) проверяют аргументы вызовов Unity, которые требуют дополнительных ограничений, и приводят значения к допустимому диапазону. Они перечислены в разделе [проверок и ограничений](limits.md#guards).

В ранних сборках в обоих компоновщиках регистрировался ещё и класс привязок `Legacy2022Links` для совместимости с Unity 2022. В текущей сборке его убрали из регистрации, и старым именам импортов теперь соответствуют пустые заглушки. Список имён приведён в разделе [недоступного API](api/not-exposed.md#unity-2022-names-the-game-no-longer-binds).

Имена импортов строятся по шаблону `<Type>_<kind>_<Member>_<overload>`. Например, `Transform_get_position_1`, `Transform_set_position_1`, `Transform_fn_Find_1` и `GameObject_ctor_2`. API CVR используют модуль импорта `CVR` (`Player_fn_GetUserId_1`). API Unity используют модуль с именем соответствующего пространства имён (`UnityEngine`, `TMPro` и другие).

## Среда выполнения для каждого корня (WasmVM)

На каждый корень с `WasmVMAnchor` приходится один компонент `WasmVM` (`WasmVM`). Виртуальная машина хранит `Module`, который загружается из кэша на диске при совпадении хеша байтов модуля, и `Store`, созданный на общем `Engine`. Она также хранит `Instance`, полученный вызовом `linker.Instantiate(store, module)`, и `VMData`, где находятся `WasmAccessManager`, память модуля `memory`, его экспортированные функции `scripting_alloc` и `scripting_raise_exception` и обратная ссылка на виртуальную машину.

`VMData.Current` хранится отдельно для каждого потока. Его читают все привязки, а виртуальная машина задаёт его перед каждым вызовом модуля WASM. Если привязка запущена вне главного потока, она выбрасывает `InvalidOperationException` (`WasmBindingUtils.ThrowIfNotMainThread`).

## Прерывание выполнения

`WasmVM.StartEpochTimer` рассчитывает лимит в миллисекундах исходя из запаса вычислительного времени этой виртуальной машины и вызывает `WasmManager.StartEpochTimer(store, budgetMs)`. Этот метод задаёт для хранилища порог эпохи 1 и пробуждает поток таймера. Если к моменту исчерпания лимита модуль ещё выполняет вызов, поток вызывает `Engine.IncrementEpoch()` и выполнение модуля аварийно прерывается. Запас времени у миров больше, чем у предметов и аватаров. Числа приведены в разделе [лимита вычислительного времени](limits.md#compute-budget).

## Дескрипторы объектов

Объекты хоста передаются через ABI как 64-битные дескрипторы, которые формирует `WasmAccessManager`. В младших 32 битах хранится индекс ячейки, в старших 32 битах версия, а `-1` обозначает нулевую ссылку. В ячейке также записана область доступа объекта (`Self`, `ExternalContent` и другие) на момент создания обёртки. При использовании дескриптора уничтоженного или заменённого объекта возникает `WasmInvalidHandleException` («Handle ... is stale»).

## Что происходит при сборке

При сборке через CCK `WasmBuildProcessor` собирает все `WasmBehaviour` и скрипты, перечисленные в `CCKWasmProjectDescriptor`, создаёт `WasmModule.csproj`, запускает `dotnet publish` и сохраняет `Assets/WasmModule.wasm` в `WasmVMAnchor` корневого объекта. Все шаги описаны на странице [процесса сборки](build-pipeline.md).

## Исходный код

| Тип | За что отвечает |
| --- | --- |
| `WasmManager` | `Config`, `Engine`, оба компоновщика и поток таймера эпох. |
| `BindingManager` | `BindWorld`, `BindProp`, `BindManualShared`. |
| `RegisterBindings` | Регистрация `BindWorld` и `BindProp` для каждого типа. |
| `WasmVM` | Хранилище, кэш модулей, запас вычислительного времени и подстановка заглушек. |
| `WasmAccessManager` | Таблица дескрипторов и определение области доступа. |
| `WasmScriptingBridge` | Выбор компоновщика по типу контента. |

## См. также

На странице о [жизненном цикле модуля](runtime-lifecycle.md) описан путь от загрузки до выгрузки. В разделе [разрешений](permissions.md) разобраны проверки владельца и области доступа внутри привязок, а в разделе [ограничений](limits.md) приведены лимит вычислительного времени, проверки и квоты.
