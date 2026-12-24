---
title: Недоступные API
description: Недоступные для скриптов WASM API в CCK 4.0.3-Preview.2-WASM, результаты их вызова в CVR и возможные замены.
tags: [wasm, api, security]
source: "WasmScripting.WasmStubs (Assembly-CSharp.dll)"
sourceHash: "44e37b56b9ce"
---

Скриптам WASM доступны только привязанные члены типов Unity, функции хоста `CVR` и несколько заглушек WASI. За пределами этого набора вызов либо не компилируется из-за отсутствия объявления в среде выполнения модуля, либо связывается с пустой заглушкой, которая возвращает нулевые значения. Ниже разобраны наиболее частые ограничения и указано, чем можно заменить недоступные вызовы.

## Поведение вызовов без привязки [#how-a-missing-api-behaves]

Набор доступных вызовов ограничен импортами, явно определёнными в компоновщике для данного типа контента. Импорты предоставляют сгенерированные классы привязок Unity в `WasmScripting.Bindings.*` (см. [каталог привязок](bindings-surface.mdx)), функции хоста `CVR` (см. [справочник функций хоста CVR](cvr-bindings.md)) и заглушки WASI и среды выполнения в `WasmStubs`.

До создания экземпляра модуля для каждого импорта, которого нет в компоновщике, подставляется пустая заглушка (`WasmVM.FillNonLinkedWithEmptyStubs`). Заглушка обнуляет результат, поэтому вызов без исключения возвращает `0`, `false`, структуру с нулевыми полями или пустую строку. Если функция должна вернуть объект, заглушка возвращает дескриптор `0`, который модуль оборачивает в объект. Нулевой ссылке соответствует только дескриптор `-1`, поэтому проверка на null пропускает эту обёртку. Со скриптами аватаров и предметов происходит то же самое при вызове функций, доступных только в мирах, поскольку компоновщик для предметов таких функций не определяет. Подробнее см. [раздел о компоновщиках в описании API UnityEngine](unity-surface.md#two-linkers).

## UnityEngine.Application [#unityengineapplication]

У этого типа нет привязок.

| Член | Чем заменить |
| --- | --- |
| `Application.platform`, `version`, `productName` | Недоступны. Выбирайте нужный код при компиляции по символам `CVR_SCRIPTING_CONTEXT_AVATAR`, `_PROP` и `_WORLD`. |
| `Application.Quit`, `OpenURL` | Недоступны. Процессом управляет CVR. |
| `Application.persistentDataPath`, `streamingAssetsPath` | Недоступны. Используйте [файловое хранилище](../file-storage.md). |

## UnityEngine.Input в аватарах и предметах [#unityengineinput-avatars-and-props]

Привязки `Input` доступны только в мирах, где скрипты могут обращаться к `GetKey`, `GetKeyDown`, `GetAxis`, `GetButton`, `GetMouseButton`, `anyKey`, `inputString` и другим связанным членам. Пока CVR блокирует ввод, например когда фокус находится в меню, все эти члены возвращают `0`, `false` или пустую строку.

У скриптов аватаров и предметов привязок `Input` нет, поэтому используйте [API ввода CVR](cvr-input.md) либо компоненты взаимодействия с постоянными вызовами в событиях UnityEvent (см. [«Перенастройка событий Unity»](../unity-events-rewiring.md)). API ввода CVR предпочтителен и в скриптах миров, поскольку через `Input` неудобно считывать состояние кнопок VR-контроллеров.

## UnityEngine.Screen, PlayerPrefs, Resources, AssetBundle [#unityenginescreen-playerprefs-resources-assetbundle]

У перечисленных типов нет привязок.

| Тип | Примечание |
| --- | --- |
| `Screen` | Окном управляет CVR. |
| `PlayerPrefs` | В мирах используйте [файловое хранилище](../file-storage.md). У аватаров и предметов нет постоянного хранилища. |
| `Resources.Load`, `AssetBundle` | Контенту доступны только ресурсы, загруженные вместе с ним. Ссылайтесь на них через сериализуемые поля. |

## UnityEngine.SceneManagement [#unityenginescenemanagement]

У типов этого пространства имён нет привязок, в том числе у структуры `Scene`, которая была доступна в прежних сборках. Сцены миров загружает сама игра.

## Аудиомикшеры и AudioListener [#audio-mixers-and-audiolistener]

В текущей сборке привязок `AudioMixer`, `AudioMixerSnapshot` и `AudioListener` больше нет. Группа `AudioMixerGroup` доступна только как значение свойства `AudioSource.outputAudioMixerGroup`. Скрипт может задать это свойство, только если и источник звука, и группа находятся в его собственном контенте. Звук от `AudioSource`, добавленного во время выполнения, или от вызова `AudioSource.PlayClipAtPoint` автоматически направляется в группу микшера мира.

## Корутины и инструкции yield [#coroutines-and-yield-instructions]

У `Coroutine`, `MonoBehaviour.StartCoroutine` и типов `WaitFor*` нет привязок. Чтобы запускать действия в нужное время, заведите собственные таймеры в `Update` либо реализуйте небольшую машину состояний и обновляйте её из скрипта.

## Ограничения UnityEngine.Rendering [#most-of-unityenginerendering]

В пространстве имён Rendering привязки есть только у девяти типов: `CommandBuffer`, `RenderTargetIdentifier`, `RenderTargetBinding`, `ShaderTagId`, `GlobalKeyword`, `LocalKeyword`, `LocalKeywordSpace`, `SortingGroup` и `SphericalHarmonicsL2`. По сравнению с прежними сборками больше нет привязок `AsyncGPUReadbackRequest`, `GraphicsFence`, `RendererList`, `ScriptableCullingParameters`, типов трассировки лучей из `UnityEngine.Experimental.Rendering` и ряда других типов. Подключать командный буфер к камере можно только из скрипта мира.

## API только для миров [#world-only-apis]

Эти API определены только в компоновщике для миров, поэтому при вызове из скрипта аватара или предмета срабатывает пустая заглушка.

| Группа | API |
| --- | --- |
| Создание объектов | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()`, `new Material()`, `new Mesh()`, конструкторы текстур рендеринга и все конструкторы текстур, кроме `Texture2D` с восемью аргументами, `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` |
| Запись глобальных настроек | `RenderSettings.*`, `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, настройки теней в `QualitySettings`, данные и связи NavMesh |
| GPU и прямая отрисовка | `Graphics.Blit` и все перегрузки `Graphics.DrawMeshInstanced`, кроме перегрузки с двенадцатью аргументами, последний из которых имеет тип `LightProbeProxyVolume`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, конструкторы `RenderParams`, `Camera.Render*`, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels` |
| Ввод и аватары | `Input`, `AvatarBuilder` |
| API миров CVR | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` |

Все члены, доступные только в мирах, перечислены в [соответствующем разделе справочника UnityEngine](unity-surface.md#world-only-members).

## Почему вызовы API не работают после успешной компиляции? [#in-the-module-but-not-callable]

Из-за расхождений между модулем WASM для CCK и сборкой игры некоторые имена API недоступны ни в одном контексте.

| API | Поведение в текущей сборке игры |
| --- | --- |
| `CVR.CVRClone` (`Create`, `GetCloneRoot`, `SetPosition` и остальные члены) | Модуль объявляет этот API, но импорты `CVRClone_*` отсутствуют в обоих компоновщиках. В мирах, предметах и аватарах любой вызов попадает в заглушку. Метод `Create` возвращает объект с дескриптором `0`, и копия не создаётся. |
| `UnityEngine.PhysicsMaterial` | Игра привязывает `PhysicsMaterial` из Unity 6, но модуль содержит только имя `PhysicMaterial` из Unity 2022, поэтому код с `PhysicsMaterial` не компилируется. Используйте `PhysicMaterial`. Импорты для совместимости перенаправляют обращения к `PhysicsMaterial`, поэтому в мирах и предметах работают `new PhysicMaterial()`, свойства трения и упругости, а также назначение материала коллайдеру в собственном контенте скрипта (см. [Имена из Unity 2022](#unity-2022-names)). |
| `Player.SetOriginPosition`, `Player.SetOriginRotation` | Привязаны, но всегда выбрасывают `NotImplementedException`. Используйте `LocalPlayer.CharacterController.SetPosition` и `SetRotation`. |
| `World.GetCurrentWorld`, `World.Name`, `World.ContentId` | Привязаны для миров, но всегда выбрасывают `NotImplementedException`. В предметах и аватарах это заглушки. |

## Имена из Unity 2022 [#unity-2022-names]

Модуль WASM для CCK сгенерирован на основе Unity 2022 и содержит имена из этой версии (`Rigidbody.velocity`, `drag`, `angularDrag`, `Object.GetInstanceID`, `TMP_Text.enableWordWrapping`, `PhysicMaterial`, `OffMeshLink` и другие), а игра работает на Unity 6. Для совместимости игра регистрирует импорты из класса `WasmScripting.Bindings.Legacy2022.Legacy2022Links` в `Assembly-CSharp.dll` в обоих компоновщиках. Благодаря этим импортам прежние имена работают в мирах и предметах с обычными проверками доступа. Например, обращения к `velocity`, `drag` и `angularDrag` перенаправляются к свойствам Unity 6 `linearVelocity`, `linearDamping` и `angularDamping`. Полный список импортов и соответствующих им членов приведён в разделе [Импорты для совместимости](unity-surface.md#compatibility-imports) справочника UnityEngine.

В некоторых случаях обращение по этим именам приводит к ошибке или не даёт ожидаемого результата.

| Ситуация | Поведение |
| --- | --- |
| В коде указано имя из Unity 6, например `Rigidbody.linearVelocity`, `Rigidbody.linearDamping`, `Rigidbody.angularDamping`, `TMP_Text.textWrappingMode` или `PhysicsMaterial` | Код не компилируется, поскольку такого члена нет в модуле. Используйте имя из Unity 2022. |
| `TMP_TextInfo.Clear` или `ClearLineInfo` | Привязки есть, но игра лишь проверяет доступ. Данные остаются без изменений. |
| Вызов `Object.GetInstanceID` для объекта из внешнего контента | Вызов приводит к исключению `WasmAccessDeniedException`, поскольку требует области доступа `Self`. Для объектов из внешнего контента используйте прямое сравнение или `GetHashCode()`. |
| Обращение по любому из этих имён в скрипте аватара | Вызов приводит к исключению, как и любое обращение к члену с проверкой доступа (см. [Разрешения](../permissions.md)). |
| Обращение к членам `Rigidbody2D`, `ArticulationBody`, `AreaEffector2D` или `PointEffector2D` из скрипта предмета | Привязки есть, но игра сохраняет эти компоненты только в мирах, поэтому в самом предмете таких компонентов нет. |

## Привязки с ограничениями [#things-that-exist-but-are-restricted]

Для этих привязок проверка области доступа определяет, какие операции разрешены.

Метод `GameObject.Find` имеет привязку для всех типов контента и может возвращать объекты из внешнего контента. У возвращённых внешних объектов область доступа `ExternalContent`, поэтому они доступны только для чтения. Вызвать `Object.Destroy` или `DestroyImmediate` можно только для объекта, который находится в собственном контенте скрипта.

Дескриптор ресурса префаба имеет область доступа `None`, поэтому по этому дескриптору запрещены даже вызовы на чтение. Использовать такой префаб можно только через `Instantiate`, доступный в скриптах миров.

## ScriptableObject [#scriptableobject]

Тип `ScriptableObject` не поддерживается и встречается только как базовый тип, на который ссылаются другие типы. У него нет привязки, поэтому поля со значением `ScriptableObject` не передаются в модуль WASM. Храните общие данные в классах с атрибутом `[WasmSerialized]`, используемых в компоненте `WasmBehaviour`, либо в обычных полях компонента WASM с настройками. Подробнее см. на странице [«Сериализация»](../serialization.md).

## System.IO [#systemio]

Файловая система недоступна модулю WASM. В таблице приведены результаты вызовов заглушек из `WasmStubs`, которые обслуживают импорты WASI.

| Импорт | Поведение |
| --- | --- |
| `fd_read`, `fd_write`, `fd_seek`, `fd_close`, `fd_filestat_get`, `fd_fdstat_get`, `fd_prestat_get` и другие | Возвращают `8` (`EBADF`) |
| `path_open`, `path_filestat_get`, `path_readlink`, `path_unlink_file` | Возвращают `0` без данных |
| `environ_get`, `environ_sizes_get` | Возвращают `0` с пустым результатом |
| `clock_time_get` | Возвращает показания реальных часов |
| `random_get`, `mono_wasm_browser_entropy` | Заполняют буфер значениями из `System.Random` |
| `sched_yield`, `poll_oneoff` | Возвращают `0` |

Чтобы сохранять данные в мирах между запусками, используйте [файловое хранилище](../file-storage.md). Случайные данные из `random_get` не обладают криптографической стойкостью, поскольку их генерирует `System.Random`.

## System.Net и сокеты [#systemnet-and-sockets]

Прямого доступа к TCP, UDP и HTTP нет, поэтому для обмена данными с другими игроками в том же экземпляре мира используйте [сетевой обмен](../networking.md). В этой сборке игра не предоставляет функции хоста для HTTP, хотя у миров есть разрешения `HttpApiAllowed` и `HttpAllowedDomains`. Они описаны на странице [«Разрешения мира»](../world-permissions.md).

## Процессы, P/Invoke и Reflection.Emit [#processes-pinvoke-and-reflectionemit]

| API | Состояние |
| --- | --- |
| `System.Diagnostics.Process` | Запуск дочерних процессов недоступен. |
| `[DllImport]` | Модуль может импортировать только функции, определённые в компоновщике CVR. Для остальных импортов подставляются пустые заглушки. |
| `System.Reflection.Emit` | Несовместим с инструментами сборки NativeAOT. В сгенерированном проекте также устанавливается `IlcDisableReflection`, если в `CCKWasmProjectDescriptor` не включена рефлексия. С ней размер модуля заметно увеличивается. |

## Потоки и async [#threads-and-async]

В конфигурации Wasmtime потоки WASM отключены, поэтому `System.Threading.Thread` не может запустить отдельный поток. Код с `Task` и `async` компилируется и выполняется в единственном потоке виртуальной машины, пока идёт вызов запустившего его обработчика. Если обратиться к любой привязке Unity или CVR вне главного потока, вызов выбросит `InvalidOperationException`.

## Недоступные события [#disallowed-events]

Хост никогда не вызывает обработчики `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause`, `OnServerInitialized` и `OnConnectedToServer`. Доступные события описаны на странице [«События»](../events.md).

## Решения для типовых задач [#summary]

| Задача | Решение |
| --- | --- |
| Прочитать или записать файл | [Файловое хранилище](../file-storage.md) (в мире, требуется разрешение) |
| Передать данные другим игрокам | [Сетевой обмен](../networking.md) |
| Читать ввод с клавиатуры или мыши | `Input` в мирах, [CVR Input](cvr-input.md) во всех контекстах |
| Создать объекты во время выполнения | `Instantiate` в мирах. В аватарах и предметах недоступно |
| Получить идентификатор пользователя | `Player.GetUserId()` с разрешением мира `AccessUserIdentity` |
| Загрузить ресурс во время выполнения | Добавьте ссылку на ресурс при сборке |
| Выполнить код в отдельном потоке | Недоступно |

## См. также [#related]

Полный список доступных привязок приведён в [каталоге привязок](bindings-surface.mdx). В [описании доступного API UnityEngine](unity-surface.md) перечислены члены, доступные только в мирах, и описаны проверки доступа. На странице [«Разрешения»](../permissions.md) объясняется, при каких условиях вызов может выбросить исключение даже при наличии привязки.
