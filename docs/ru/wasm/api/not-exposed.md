---
title: Недоступные API
description: Какие API недоступны скриптам WASM в CVR с CCK 4.0.3-Preview.2-WASM, что происходит при их вызове и чем их заменить.
tags: [wasm, api, security]
source: "WasmScripting.WasmStubs (Assembly-CSharp.dll)"
sourceHash: "e901ebcda76f"
---

Скрипту WASM доступны только типы Unity с привязками, функции хоста `CVR` и несколько заглушек WASI. Для остальных вызовов либо не хватает объявлений в среде выполнения модуля и код не компилируется, либо компоновщик подставляет пустую заглушку, которая возвращает нулевые значения. Ниже описаны ограничения, с которыми вы чаще всего столкнётесь, и способы их обойти.

## Что происходит при вызове недоступного API

Вызов работает только в том случае, если импорт определён в компоновщике вашего контента. Импорты определяют сгенерированные классы привязок Unity в `WasmScripting.Bindings.*` (см. [Каталог привязок](bindings-surface.mdx)), функции хоста `CVR` (см. [Функции хоста CVR](cvr-bindings.md)) и заглушки WASI и среды выполнения в `WasmStubs`.

Если модулю нужен импорт, которого нет в компоновщике, перед созданием экземпляра для этого импорта подставляется пустая заглушка (`WasmVM.FillNonLinkedWithEmptyStubs`). Она обнуляет результаты, поэтому вызов возвращает `0`, `false`, структуру с нулевыми значениями или пустую строку без исключения. Если результатом должен быть объект, заглушка возвращает дескриптор `0`. Модуль оборачивает его в объект, поскольку только `-1` означает null, и проверка на null его пропускает. То же происходит при вызове функций мира из скрипта аватара или предмета. В компоновщике для предметов таких функций нет. См. [раздел о двух компоновщиках на странице API UnityEngine](unity-surface.md#two-linkers).

## UnityEngine.Application

Привязок нет.

| Член | Чем заменить |
| --- | --- |
| `Application.platform`, `version`, `productName` | Недоступны. Выбирайте нужный код при компиляции по символам `CVR_SCRIPTING_CONTEXT_AVATAR`, `_PROP` и `_WORLD`. |
| `Application.Quit`, `OpenURL` | Недоступны. Процессом управляет CVR. |
| `Application.persistentDataPath`, `streamingAssetsPath` | Недоступны. Используйте [файловое хранилище](../file-storage.md). |

## UnityEngine.Input в аватарах и предметах

`Input` привязан только для миров. Скрипты мира могут обращаться к `GetKey`, `GetKeyDown`, `GetAxis`, `GetButton`, `GetMouseButton`, `anyKey`, `inputString` и связанным членам. Когда CVR блокирует ввод, например если меню в фокусе, все эти члены возвращают `0`, `false` или пустую строку.

В скриптах аватаров и предметов привязки `Input` нет. Используйте API ввода CVR (см. [CVR Input](cvr-input.md)) или компоненты взаимодействия с постоянными обработчиками событий UnityEvent (см. [Перенастройка событий Unity](../unity-events-rewiring.md)). Через `Input` неудобно читать кнопки VR-контроллеров, поэтому API ввода CVR лучше подходит и для миров.

## UnityEngine.Screen, PlayerPrefs, Resources, AssetBundle

Ни один из этих типов не привязан.

| Тип | Примечание |
| --- | --- |
| `Screen` | Окном управляет CVR. |
| `PlayerPrefs` | В мирах используйте [файловое хранилище](../file-storage.md). У аватаров и предметов нет постоянного хранилища. |
| `Resources.Load`, `AssetBundle` | Контенту доступны только ресурсы, загруженные вместе с ним. Ссылайтесь на них через сериализуемые поля. |

## UnityEngine.SceneManagement

Привязок нет, включая структуру `Scene`, которая была доступна в прежних сборках. CVR загружает сцены миров самостоятельно.

## Аудиомикшеры и AudioListener

Привязки `AudioMixer`, `AudioMixerSnapshot` и `AudioListener` убраны. `AudioMixerGroup` доступен только как значение `AudioSource.outputAudioMixerGroup`. Задать это свойство можно, только если источник звука и группа находятся в вашем контенте. Если добавить `AudioSource` во время выполнения или воспроизвести звук через `AudioSource.PlayClipAtPoint`, звук автоматически направляется в группу микшера мира.

## Корутины и инструкции yield

Для `Coroutine`, `MonoBehaviour.StartCoroutine` и типов `WaitFor*` привязок нет. Чтобы выполнять действия по времени, заведите таймеры в `Update` или сделайте небольшую машину состояний и обновляйте её сами.

## Большая часть UnityEngine.Rendering

В пространстве имён Rendering привязаны только 9 типов: `CommandBuffer`, `RenderTargetIdentifier`, `RenderTargetBinding`, `ShaderTagId`, `GlobalKeyword`, `LocalKeyword`, `LocalKeywordSpace`, `SortingGroup` и `SphericalHarmonicsL2`. Из прежних сборок пропали `AsyncGPUReadbackRequest`, `GraphicsFence`, `RendererList`, `ScriptableCullingParameters`, типы трассировки лучей из `UnityEngine.Experimental.Rendering` и другие. Добавить командный буфер к камере можно только в мире.

## API только для миров

Привязки этих API есть только в компоновщике для миров. Аватары и предметы получают пустые заглушки.

| Группа | API |
| --- | --- |
| Создание объектов | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()`, `new Material()`, `new Mesh()`, конструкторы текстур и текстур рендеринга, `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` |
| Запись глобальных настроек | `RenderSettings.*`, `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, настройки теней в `QualitySettings`, данные и связи NavMesh |
| GPU и прямая отрисовка | `Graphics.Blit` и все перегрузки `Graphics.DrawMeshInstanced`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, конструкторы `RenderParams`, `Camera.Render*`, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels` |
| Ввод и аватары | `Input`, `AvatarBuilder` |
| API миров CVR | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` |

Полный список есть в разделе [Члены, доступные только в мирах](unity-surface.md#world-only-members) на странице API UnityEngine.

## Объявлены в модуле, но не работают

Вызовы нескольких API компилируются, но не работают ни в одном контексте из-за расхождений между модулем WASM для CCK и сборкой игры.

| API | Поведение в текущей сборке игры |
| --- | --- |
| `CVR.CVRClone` (`Create`, `GetCloneRoot`, `SetPosition` и остальные члены) | Модуль объявляет этот API, но импорты `CVRClone_*` отсутствуют в обоих компоновщиках. В мирах, предметах и аватарах любой вызов попадает в заглушку. Метод `Create` возвращает объект с дескриптором `0`, и копия не создаётся. |
| `UnityEngine.PhysicsMaterial` и `PhysicMaterial` | Игра привязывает `PhysicsMaterial`, но модуль знает только имя `PhysicMaterial` из Unity 2022. Код с `PhysicsMaterial` не компилируется. В текущей сборке игры привязки `PhysicMaterial` уже нет, поэтому все вызовы `PhysicMaterial` попадают в заглушку. Скрипты не могут создавать или менять физические материалы. Назначайте их коллайдерам в редакторе. |
| `Player.SetOriginPosition`, `Player.SetOriginRotation` | Привязаны, но всегда выбрасывают `NotImplementedException`. Используйте `LocalPlayer.CharacterController.SetPosition` и `SetRotation`. |
| `World.GetCurrentWorld`, `World.Name`, `World.ContentId` | Привязаны для миров, но всегда выбрасывают `NotImplementedException`. В предметах и аватарах это заглушки. |

## Имена из Unity 2022, для которых в игре больше нет привязок

Модуль WASM для CCK был сгенерирован по старому набору привязок игры для Unity 2022. В модуле эти объявления сохранились, но в текущей сборке игры набор убрали, и в обоих компоновщиках больше нет 125 функций хоста. Скрипт с таким вызовом компилируется и загружается. В мирах, предметах и аватарах вызов попадает в пустую заглушку и без ошибки возвращает `0`, `false`, нулевой вектор или объект с дескриптором `0`. Новые имена для части этих членов из Unity 6 (`linearVelocity`, `linearDamping`, `angularDamping`, `textWrappingMode`) тоже не привязаны. В [справочнике типов](/wasm/api/types/) у таких членов указано, что вызов ничего не делает. Их также отмечает [валидатор](../validator.mdx).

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

## Привязки с ограничениями

Для этих привязок доступные операции зависят от проверки области доступа.

`GameObject.Find` привязан для всех типов контента и может возвращать объекты из другого контента. У таких объектов область доступа `ExternalContent`, поэтому их можно читать, а менять нельзя. Чтобы вызвать `Object.Destroy` или `DestroyImmediate`, цель должна находиться в вашем контенте.

У префабов как ресурсов область доступа `None`. Любой вызов по дескриптору такого префаба запрещён, даже для чтения. Воспользоваться таким префабом можно только через `Instantiate`, который доступен в мирах.

## ScriptableObject

Поддержки нет. `ScriptableObject` встречается только как базовый тип, на который ссылаются другие типы, и своей привязки не имеет. Поля со значением `ScriptableObject` в модуль не передаются. Храните общие данные в классах с атрибутом `[WasmSerialized]` на `WasmBehaviour` или в обычных полях скрипта с настройками. См. [Сериализация](../serialization.md).

## System.IO

Модуль не имеет доступа к файловой системе. Импорты WASI реализованы заглушками в `WasmStubs`:

| Импорт | Поведение |
| --- | --- |
| `fd_read`, `fd_write`, `fd_seek`, `fd_close`, `fd_filestat_get`, `fd_fdstat_get`, `fd_prestat_get` и другие | Возвращают `8` (`EBADF`) |
| `path_open`, `path_filestat_get`, `path_readlink`, `path_unlink_file` | Возвращают `0` без данных |
| `environ_get`, `environ_sizes_get` | Возвращают `0` с пустым результатом |
| `clock_time_get` | Возвращает показания реальных часов |
| `random_get`, `mono_wasm_browser_entropy` | Заполняют буфер значениями из `System.Random` |
| `sched_yield`, `poll_oneoff` | Возвращают `0` |

Для сохранения данных в мирах используйте [файловое хранилище](../file-storage.md). Случайные данные из `random_get` не подходят для криптографии, поскольку их источник, `System.Random`, криптографической стойкости не обеспечивает.

## System.Net и сокеты

Прямого доступа к TCP, UDP и HTTP нет. Для обмена данными с другими игроками в экземпляре мира используйте [сетевой обмен](../networking.md). У миров есть разрешения `HttpApiAllowed` и `HttpAllowedDomains`, но функции хоста для HTTP в этой сборке нет. См. [Разрешения мира](../world-permissions.md).

## Процессы, P/Invoke и Reflection.Emit

| API | Состояние |
| --- | --- |
| `System.Diagnostics.Process` | Запуск дочерних процессов недоступен. |
| `[DllImport]` | Модуль может импортировать только функции, определённые в компоновщике CVR. Для остальных импортов подставляются пустые заглушки. |
| `System.Reflection.Emit` | Несовместим с инструментами сборки NativeAOT. В сгенерированном проекте также устанавливается `IlcDisableReflection`, если в `CCKWasmProjectDescriptor` не включена рефлексия. С ней размер модуля заметно увеличивается. |

## Потоки и async

Потоки WASM отключены в конфигурации Wasmtime, и `System.Threading.Thread` не может запустить отдельный поток. Код с `Task` и `async` компилируется, но выполняется в единственном потоке виртуальной машины прямо во время вызова обработчика, который его запустил. При вызове вне главного потока любая привязка Unity или CVR выбрасывает `InvalidOperationException`.

## Недоступные события

Хост не вызывает `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause`, `OnServerInitialized` и `OnConnectedToServer`. См. [События](../events.md).

## Что использовать

| Задача | Решение |
| --- | --- |
| Прочитать или записать файл | [Файловое хранилище](../file-storage.md) (в мире, требуется разрешение) |
| Передать данные другим игрокам | [Сетевой обмен](../networking.md) |
| Читать ввод с клавиатуры или мыши | `Input` в мирах, [CVR Input](cvr-input.md) во всех контекстах |
| Создать объекты во время выполнения | `Instantiate` в мирах. В аватарах и предметах недоступно |
| Получить идентификатор пользователя | `Player.GetUserId()` с разрешением мира `AccessUserIdentity` |
| Загрузить ресурс во время выполнения | Добавьте ссылку на ресурс при сборке |
| Выполнить код в отдельном потоке | Недоступно |

## См. также

В [каталоге привязок](bindings-surface.mdx) перечислены все привязанные члены. На странице [Доступный API UnityEngine](unity-surface.md) описаны члены, доступные только в мирах, и проверки. На странице [Разрешения](../permissions.md) объясняется, почему вызов может выбросить исключение даже при наличии привязки.
