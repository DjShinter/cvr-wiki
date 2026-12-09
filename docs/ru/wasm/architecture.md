---
title: Архитектура WASM
description: Как CVR встраивает Wasmtime, распределяет привязки хоста между компоновщиками для миров и предметов и создаёт отдельный Store для каждого корневого объекта контента.
tags: [wasm, architecture]
source: "WasmScripting.WasmManager (Assembly-CSharp.dll)"
sourceHash: "00438b7d8e22"
---

В начале сеанса CVR создаёт общий `Engine` Wasmtime и два объекта `Linker`. При создании экземпляров модулей миров игра использует компоновщик для миров, а для предметов и аватаров выбирает второй компоновщик с тем же набором привязок за исключением импортов, доступных только в мирах. Каждый корневой объект контента со скомпилированным модулем получает собственные `Store` и `Instance`, а если вызов превышает лимит вычислительного времени в миллисекундах, Wasmtime прерывает выполнение по эпохам. Ниже описано, почему одна и та же функция может вести себя по-разному в предмете и в мире и что представляет собой дескриптор объекта.

## Уровни архитектуры [#layers]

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

## Общие объекты в WasmManager [#shared-objects-wasmmanager]

`WasmManager` хранит объекты Wasmtime, которыми пользуется весь процесс.

```csharp
public static Config Config { get; private set; }
public static Engine Engine { get; private set; }
public static Linker WorldLinker { get; private set; }
public static Linker PropLinker { get; private set; }
```

В методе `Awake()` создаётся `Config`, в котором включены прерывание по эпохам, ссылочные типы, возврат нескольких значений, операции над блоками памяти, отладочная информация, SIMD и исключения WASM. Поддержка потоков всегда отключена. Затем метод создаёт `Engine` и оба компоновщика, регистрирует таблицу исключений (`BindingManager.Initialize`), добавляет привязки в каждый компоновщик и запускает фоновый поток `WasmEpochTimer`. В Windows метод также задаёт разрешение системного таймера в 1 мс, чтобы точнее отсчитывать отведённое на выполнение время.

Для работы с Wasmtime CVR использует собственную сборку-обёртку `CVR.Wasmtime` (`Assets/CVR.CCK.Wasm/Wasmtime/CVR.Wasmtime.dll`), а нативные библиотеки среды выполнения для `win-x64` и `android-aarch64` хранятся в `Assets/CVR.CCK.Wasm/Wasmtime/runtimes/`. В ранних версиях CCK эту роль выполнял пакет `Wasmtime.Dotnet` 34.0.2.

## Компоновщики для миров и предметов [#two-linkers-world-and-prop]

Привязки в компоновщиках регистрирует класс `WasmScripting.BindingManager`, который также входит в CCK.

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

Метод `BindProp` регистрирует те же заглушки, после чего вызывает только `RegisterBindings.RegisterProp` и `BindManualShared`. Через `BindManualShared` в оба компоновщика попадают привязки для `Debug.Log*`, `Object.Destroy*`, `GameObject.GetComponent*` и общих API CVR. К этим API относятся Player, Avatar, AvatarPoint, LocalPlayer, LocalPlayer.CharacterController, Networking, Portal, Prop и вспомогательные функции WasmUtils.

Компоновщик для виртуальной машины выбирает `WasmScriptingBridge`.

| Контент | Как загружается | Компоновщик |
| --- | --- | --- |
| Мир | `SetupWasmInScene` после загрузки сцены мира | `WasmManager.WorldLinker` |
| Предмет | `SetupWasmOnGameObject` (задача загрузчика контента) | `WasmManager.PropLinker` |
| Аватар | `SetupWasmOnGameObject` (задача загрузчика контента) | `WasmManager.PropLinker` |

`WasmScriptingBridge` передаёт выбранный компоновщик в `WasmVM.Setup`. В тестовом режиме редактора CCK выбирает компоновщик по той же схеме, опираясь на значение `CVRAssetInfo.type` (`WasmScripting.WasmVM`).

### Привязки, доступные только в компоновщике для миров [#what-only-the-world-linker-has]

| Группа | Члены типов |
| --- | --- |
| Классы привязок целиком | `Input`, `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`. Импорты для совместимости добавляют в компоновщик для предметов одну перегрузку `Graphics.DrawMeshInstanced` и свойство `RenderParams.lightProbeProxyVolume`. |
| Создание объектов | `Object.Instantiate*`, `GameObject.AddComponent`, а также конструкторы и фабричные методы, например `new GameObject`, `new Material`, `new Mesh`, `new Texture2D` (все перегрузки, кроме одной), `new RenderTexture`, `RenderTexture.GetTemporary`, `Sprite.Create`, `AudioClip.Create`. |
| Изменение глобального состояния | Запись в свойства `RenderSettings.*`, `Shader.SetGlobal*`, `Physics.gravity`, `Physics2D.gravity`, `Time.timeScale`, настройки теней `QualitySettings`, `Random.InitState`, регистрация данных и связей `NavMesh`, `NavMeshSurface.BuildNavMesh`. |
| Прямой рендеринг | `Camera.Render*`, командные буферы камеры, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels`, `GraphicsBuffer.SetData` и `GetData`. |
| API CVR | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage`. |

Полный перечень по типам приведён в [каталоге привязок](api/bindings-surface.mdx) и на странице [«Доступный API UnityEngine»](api/unity-surface.md).

Модуль предмета или аватара можно скомпоновать, даже если он импортирует функцию, доступную только в мирах. `WasmVM.FillNonLinkedWithEmptyStubs` подставляет для каждого неразрешённого импорта функции заглушку, которая обнуляет результат. Вызов такой функции не даёт эффекта и возвращает `0`, `false` или `default`. Если функция должна вернуть объект, заглушка выдаёт дескриптор `0` и модуль создаёт для него обёртку, поскольку нулевой ссылке соответствует только `-1`. Поэтому скрипт предмета может получить объект, обращение к которому лишь позднее приведёт к ошибке.

## Сгенерированные и написанные вручную привязки [#generated-and-hand-written-bindings]

Для каждого типа Unity генерируется один класс привязок в `WasmScripting.Bindings.<Namespace>`. Игра и CCK содержат эти классы в своих сборках `Assembly-CSharp.dll`. Среди них `WasmScripting.Bindings.UnityEngine.TransformLinks`, `WasmScripting.Bindings.UnityEngine.UI.ImageLinks`, `WasmScripting.Bindings.TMPro.TMP_TextLinks` и `WasmScripting.Bindings.Unity.AI.Navigation.NavMeshSurfaceLinks`. У каждого есть методы `BindWorld` и `BindProp`, один из которых `WasmScripting.Bindings.RegisterBindings` вызывает для каждого типа в зависимости от компоновщика.

Когда вызову нужен особый маршалинг или дополнительное ограничение доступа, его привязку пишут вручную в одном из классов пространства имён `WasmScripting.Bindings.Manual` (`DebugLinks`, `ObjectLinks`, `GameObjectLinks`, `GraphicsBufferLinks`). Все привязки CVR также написаны вручную (`WasmScripting.PlayerBindings`, `PropBindings`, `WorldBindings` и другие), и в CCK есть их копии.

Вызовы Unity, для которых нужны дополнительные ограничения, проходят через классы проверок (`WasmEngineGuards`, `WasmGlobalStateGuards`, `WasmShaderGuards`, `WasmTextureGuards`, `WasmInputGate`). Эти классы проверяют аргументы и приводят значения к допустимому диапазону. Подробнее см. [дополнительные проверки](limits.md#guards).

`RegisterWorld` и `RegisterProp` в конце вызывают игровой класс привязок для совместимости с Unity 2022, `WasmScripting.Bindings.Legacy2022.Legacy2022Links`. Компоновщики при этом разрешают перекрывать уже зарегистрированные определения. Класс обрабатывает прежние имена импортов, которые по-прежнему использует модуль CCK (`Rigidbody_get_velocity_1`, `PhysicMaterial_*`, `Object_fn_GetInstanceID_1` и ещё около 130), перенаправляя вызовы к членам Unity 6. В обоих компоновщиках действуют одни и те же привязки. Список приведён в разделе [Импорты для совместимости](api/unity-surface.md#compatibility-imports).

Имена импортов образуются по шаблону `<Type>_<kind>_<Member>_<overload>`, например `Transform_get_position_1`, `Transform_set_position_1`, `Transform_fn_Find_1` и `GameObject_ctor_2`. Для API CVR используется модуль импорта `CVR` (`Player_fn_GetUserId_1`), а модуль импорта API Unity называется по соответствующему пространству имён (`UnityEngine`, `TMPro` и другие).

## Среда выполнения корневого объекта (WasmVM) [#per-root-runtime-wasmvm]

Для каждого корневого объекта с `WasmVMAnchor` создаётся один компонент `WasmVM`. В `WasmVM` хранятся `Module`, который при совпадении хеша содержимого модуля загружается из кеша на диске, и хранилище `Store`, созданное на общем `Engine`. Виртуальная машина также хранит `Instance`, полученный вызовом `linker.Instantiate(store, module)`, и `VMData` со ссылками на `WasmAccessManager`, память модуля `memory` и его экспортированные функции `scripting_alloc` и `scripting_raise_exception`. В этих же данных есть обратная ссылка на виртуальную машину.

Перед каждым обращением к модулю WASM виртуальная машина задаёт `VMData.Current`. Все привязки читают это значение, которое хранится отдельно для каждого потока. При вызове вне главного потока привязка выбрасывает `InvalidOperationException` (`WasmBindingUtils.ThrowIfNotMainThread`).

## Прерывание выполнения [#preemption]

`WasmVM.StartEpochTimer` рассчитывает лимит в миллисекундах по запасу вычислительного времени виртуальной машины, а затем вызывает `WasmManager.StartEpochTimer(store, budgetMs)`, который задаёт для хранилища порог прерывания в одну эпоху и пробуждает поток таймера. Если к моменту истечения лимита модуль всё ещё выполняет вызов, поток вызывает `Engine.IncrementEpoch()` и выполнение завершается ловушкой WASM. Запас вычислительного времени у миров больше, чем у предметов и аватаров. Значения приведены в разделе [о лимите вычислительного времени](limits.md#compute-budget).

## Дескрипторы объектов [#object-handles]

Объекты хоста передаются через ABI в виде 64-битных дескрипторов, сформированных `WasmAccessManager`. Младшие 32 бита содержат индекс ячейки, старшие 32 бита содержат версию, а значение `-1` обозначает нулевую ссылку. В ячейке хранится и область доступа объекта (`Self`, `ExternalContent` и другие), определённая на момент создания обёртки. Если объект уже уничтожен или заменён, обращение по дескриптору приводит к исключению `WasmInvalidHandleException` («Handle ... is stale»).

## Сборка модуля [#build-time-summary]

Когда CCK запускает сборку, `WasmBuildProcessor` собирает все компоненты `WasmBehaviour` и скрипты из списка `CCKWasmProjectDescriptor`, генерирует `WasmModule.csproj`, запускает `dotnet publish` и сохраняет `Assets/WasmModule.wasm` в `WasmVMAnchor` корневого объекта. Каждый шаг описан на странице [«Процесс сборки»](build-pipeline.md).

## Исходный код [#source]

| Тип | За что отвечает |
| --- | --- |
| `WasmManager` | `Config`, `Engine`, оба компоновщика и поток таймера эпох. |
| `BindingManager` | `BindWorld`, `BindProp`, `BindManualShared`. |
| `RegisterBindings` | Регистрация `BindWorld` и `BindProp` для каждого типа. |
| `WasmVM` | Хранилище, кэш модулей, запас вычислительного времени и подстановка заглушек. |
| `WasmAccessManager` | Таблица дескрипторов и определение области доступа. |
| `WasmScriptingBridge` | Выбор компоновщика по типу контента. |

## См. также [#related]

На странице [«Жизненный цикл среды выполнения»](runtime-lifecycle.md) описано, что происходит с модулем от загрузки до освобождения ресурсов. Правила проверки владельца и области доступа в привязках приведены на странице [«Разрешения и контроль доступа»](permissions.md), а лимит вычислительного времени, дополнительные проверки и квоты описаны на странице [«Ограничения»](limits.md).
