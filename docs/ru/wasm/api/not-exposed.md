---
title: Недоступные API
description: Недоступные для скриптов WASM API в CCK 4.0.3-Preview.2-WASM, результаты их вызова в CVR и возможные замены.
tags: [wasm, api, security]
source: "WasmScripting.WasmStubs (Assembly-CSharp.dll)"
sourceHash: "e901ebcda76f"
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
| Создание объектов | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()`, `new Material()`, `new Mesh()`, конструкторы текстур и текстур рендеринга, `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` |
| Запись глобальных настроек | `RenderSettings.*`, `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, настройки теней в `QualitySettings`, данные и связи NavMesh |
| GPU и прямая отрисовка | `Graphics.Blit` и все перегрузки `Graphics.DrawMeshInstanced`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, конструкторы `RenderParams`, `Camera.Render*`, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels` |
| Ввод и аватары | `Input`, `AvatarBuilder` |
| API миров CVR | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` |

Все члены, доступные только в мирах, перечислены в [соответствующем разделе справочника UnityEngine](unity-surface.md#world-only-members).

## Почему вызовы API не работают после успешной компиляции? [#in-the-module-but-not-callable]

Из-за расхождений между модулем WASM для CCK и сборкой игры компилятор принимает некоторые вызовы, которые не работают ни в одном контексте.

| API | Поведение в текущей сборке игры |
| --- | --- |
| `CVR.CVRClone` (`Create`, `GetCloneRoot`, `SetPosition` и остальные члены) | Модуль объявляет этот API, но импорты `CVRClone_*` отсутствуют в обоих компоновщиках. В мирах, предметах и аватарах любой вызов попадает в заглушку. Метод `Create` возвращает объект с дескриптором `0`, и копия не создаётся. |
| `UnityEngine.PhysicsMaterial` и `PhysicMaterial` | Игра привязывает `PhysicsMaterial`, но модуль знает только имя `PhysicMaterial` из Unity 2022. Код с `PhysicsMaterial` не компилируется. В текущей сборке игры привязки `PhysicMaterial` уже нет, поэтому все вызовы `PhysicMaterial` попадают в заглушку. Скрипты не могут создавать или менять физические материалы. Назначайте их коллайдерам в редакторе. |
| `Player.SetOriginPosition`, `Player.SetOriginRotation` | Привязаны, но всегда выбрасывают `NotImplementedException`. Используйте `LocalPlayer.CharacterController.SetPosition` и `SetRotation`. |
| `World.GetCurrentWorld`, `World.Name`, `World.ContentId` | Привязаны для миров, но всегда выбрасывают `NotImplementedException`. В предметах и аватарах это заглушки. |

## API Unity 2022 без привязок в текущей сборке [#unity-2022-names-the-game-no-longer-binds]

Модуль WASM для CCK сгенерирован на основе прежнего набора привязок игры для Unity 2022 и до сих пор содержит эти объявления. В текущей сборке набор удалён, поэтому в обоих компоновщиках больше нет 125 функций хоста. Скрипт с таким вызовом всё ещё компилируется и загружается, но в мирах, предметах и аватарах вызов ничего не делает: пустая заглушка без ошибки возвращает `0`, `false`, нулевой вектор или объект с дескриптором `0`. Для новых имён, появившихся у части этих членов в Unity 6 (`linearVelocity`, `linearDamping`, `angularDamping`, `textWrappingMode`), привязок тоже нет. В [справочнике типов](/wasm/api/types/) для каждого такого члена указано, что вызов ничего не делает. Эти вызовы также отмечает [валидатор](../validator.mdx).

| Что убрали | Чем заменить |
| --- | --- |
| `Rigidbody.velocity` | Читайте скорость через `rb.GetPointVelocity(rb.worldCenterOfMass)`. Меняйте её через `rb.AddForce(target - current, ForceMode.VelocityChange)`. Свойство `angularVelocity` по-прежнему работает. |
| `Rigidbody.drag`, `angularDrag`, `SetDensity` | Задайте демпфирование и массу в Inspector. Для массы также можно использовать `mass`, у которого сохранилась привязка. |
| `Rigidbody2D.velocity`, `drag`, `angularDrag`, `isKinematic` | Используйте `AddForce` и `bodyType`. Демпфирование задайте в Inspector. |
| `ArticulationBody.velocity` | Среди привязанных членов замены нет. |
| `Object.GetInstanceID`, `ColliderHit.instanceID`, `RaycastHit.colliderInstanceID` | Сравнивайте объекты напрямую, используйте `GetHashCode()` или читайте `RaycastHit.collider`. |
| `PhysicMaterial` (все члены) | Назначайте материал коллайдеру в редакторе. |
| `Physics.BakeMesh`, `Physics.autoSyncTransforms`, `Physics2D.autoSyncTransforms`, `Physics2D.velocityThreshold` | Среди привязанных членов замены нет. |
| Методы `Physics2D` `BoxCastNonAlloc`, `CapsuleCastNonAlloc`, `CircleCastNonAlloc`, `LinecastNonAlloc` и некоторые перегрузки `RaycastNonAlloc` и `GetRayIntersectionNonAlloc` | Используйте методы с выделением памяти, например `Physics2D.Raycast` и `Physics2D.BoxCast`. |
| `Collider2D.usedByComposite`, `ContactFilter2D.NoFilter`, свойства `AreaEffector2D` и `PointEffector2D` (`drag` и `angularDrag`) | Среди привязанных членов замены нет. |
| `Light.shape`, `Light.cookieSize` | Задайте значения в Inspector. |
| `ParticleSystem.SetTrails`, `RenderParams.lightProbeProxyVolume`, `Sprite.GetPhysicsShapeCount`, `GetPhysicsShapePointCount` | Среди привязанных членов замены нет. |
| `OffMeshLink` (все члены), `OffMeshLinkData.offMeshLink`, `NavMeshLinkInstance.Remove`, `owner`, `valid` | Используйте `NavMeshLink` из `Unity.AI.Navigation`. |
| `TMP_Text.enableWordWrapping`, `enableKerning`, `SetText(string, bool)` | Задайте перенос строк и кернинг в Inspector. Метод `SetText(string)` и свойство `text` по-прежнему работают. |
| поля типа `TMP_Asset` (`hashCode`, `instanceID`, `materialHashCode`), `TMP_FontAsset.version`, `TMP_SpriteAsset.version`, поля типа `TMP_CharacterInfo` (`spriteAsset` и `spriteIndex`), `TMP_TextInfo.Clear`, `ClearLineInfo` | Среди привязанных членов замены нет. |
| `Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)`, `TMP_Dropdown.OptionData(string, Sprite)`, `Graphics.DrawMeshInstanced` с `LightProbeProxyVolume`, `BaseMeshEffect.ModifyMesh(Mesh)` | Используйте другие перегрузки того же члена. |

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
