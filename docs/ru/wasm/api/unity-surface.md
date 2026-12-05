---
title: Доступный API UnityEngine
description: Как игра создаёт и именует привязки Unity и TMPro, какие из них доступны только скриптам мира и как проверки ограничивают вызовы.
tags: [wasm, api, unity]
sourceHash: "a862361b513a"
---

Когда ваш скрипт обращается к типу Unity, вызов проходит через сгенерированный класс привязок. У каждого типа с привязкой есть один класс `<Type>Links` с методами `BindWorld` и `BindProp` для регистрации в двух отдельных компоновщиках. Скриптам мира доступно около 6970 функций Unity, а скриптам аватаров и предметов около 6640. Создание объектов, изменение глобального состояния, вычисления на GPU и прямой рендеринг доступны только в мирах. Для каждого вызова проверяется область доступа. Вызовы, которым нужны дополнительные ограничения, проходят через классы проверок, которые приводят значения к допустимому диапазону или отклоняют их.

Полный список типов с привязками есть в [каталоге привязок](bindings-surface.mdx). Здесь описано, как эти привязки работают.

## Где находятся классы привязок

| Где | Пространство имён (все в `Assembly-CSharp.dll`) | Содержимое |
| --- | --- | --- |
| CCK и игра | `WasmScripting.Bindings.<Namespace>` (например, `WasmScripting.Bindings.UnityEngine.UI.ImageLinks`) | Один сгенерированный класс привязок на тип |
| CCK и игра | `WasmScripting.Bindings.Manual` | Написанные вручную `DebugLinks`, `ObjectLinks`, `GameObjectLinks`, `GraphicsBufferLinks` |
| CCK и игра | `WasmScripting` | Классы проверок |
| Только игра, public-nightly | `WasmScripting.Bindings.Legacy2022.Legacy2022Links` | Импорты для совместимости с Unity 2022, которые сборка public-scripting не регистрирует |

`WasmScripting.Bindings.RegisterBindings` вызывает каждый класс привязок. В заголовке указано, что код сгенерирован автоматически. Копия в CCK позволяет запускать скрипты в режиме тестирования в редакторе. Клиент использует игровую копию.

## Модули импорта и имена функций

Привязки Unity определены в модулях импорта WASM, названных по пространствам имён .NET.

| Модуль импорта | Число функций (компоновщик для миров) |
| --- | --- |
| `UnityEngine` | Около 5110 |
| `TMPro` | 620 |
| `UnityEngine.UI` | 558 |
| `UnityEngine.Rendering` | 248 |
| `UnityEngine.AI` | 203 |
| `UnityEngine.Animations` | 137 |
| `Unity.AI.Navigation` | 71 |
| `UnityEngine.Playables` | 17 |
| `UnityEngine.EventSystems` | 6 |

В таблице посчитаны сгенерированные функции в сборке игры. Написанные вручную классы привязок добавляют ещё несколько функций (`Debug_fn_Log_1`, `Object_fn_Instantiate_1`, ...).

Имена функций строятся по шаблону `<Type>_<kind>_<Member>_<overload>`.

| Вид | Пример | Значение |
| --- | --- | --- |
| `get` | `Transform_get_position_1` | Чтение свойства |
| `set` | `Transform_set_position_1` | Запись свойства |
| `fn` | `Transform_fn_Find_1`, `RenderTexture_fn_GetTemporary_3` | Метод, число в конце обозначает номер перегрузки |
| `ctor` | `GameObject_ctor_1`, `Material_ctor_2` | Конструктор |

У вложенных типов имена внешнего и вложенного типов разделяются подчёркиванием (`ParticleSystem_MainModule_get_duration_1`). В скрипте вы пользуетесь обычным API Unity. Его предоставляет среда выполнения модуля WASM, которую скачивает CCK (модуль версии 0.0.86). Она сама оборачивает вызовы с такими именами.

## Два компоновщика

`BindingManager` заполняет компоновщики один раз за сеанс.

```csharp
public static void BindWorld(Linker linker) {
    WasmStubs.DefineWasmStubs(linker);
    RegisterBindings.RegisterWorld(linker);
    BindManualShared(linker);
    ObjectLinks.BindWorldOnly(linker);
    GameObjectLinks.BindWorldOnly(linker);
    GraphicsBufferLinks.Bind(linker);
    // ... CVR world APIs
}
```

`BindProp` вызывает только `RegisterBindings.RegisterProp` и общие классы привязок, написанные вручную. Для миров используется `WasmManager.WorldLinker`, для аватаров и предметов используется `WasmManager.PropLinker`. Компоновщик выбирает `WasmScriptingBridge`. Скриптам аватаров и предметов доступен один и тот же API.

Отсутствие функции в компоновщике не мешает загрузке. Перед созданием экземпляра модуля `WasmVM` заменяет каждый неразрешённый импорт заглушкой, которая обнуляет результат. Поэтому при вызове функции, доступной только в мирах, скрипт предмета получает `0`, `false`, структуру с нулевыми значениями или пустую строку. Исключение при этом не возникает. Функция с объектом в результате возвращает дескриптор `0`. Поскольку только дескриптор `-1` обозначает нулевую ссылку, модуль создаёт обёртку, хотя это не тот объект, который вы запросили. Если общий код может выполняться в предмете, проверяйте тип контента перед вызовом функции, доступной только в мирах.

## Типы, доступные только в мирах

У семи классов привязок метод `BindProp` пуст. Это `Input`, `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams` и `AvatarBuilder`. Написанные вручную привязки `GraphicsBuffer.SetData` и `GetData` тоже доступны только в мирах. В старых сборках класс привязок для совместимости с Unity 2022 возвращал предметам два вызова. Это перегрузка `Graphics.DrawMeshInstanced` с двенадцатью аргументами (последние три имеют типы `Camera`, `LightProbeUsage`, `LightProbeProxyVolume`) и `RenderParams.lightProbeProxyVolume`. В текущей сборке игры этот класс больше не регистрируется, поэтому обе привязки недоступны, а все вызовы `Graphics` из предметов попадают в заглушки.

## Члены типов, доступные только в мирах

Даже в общих классах привязок некоторые члены типов исключены из компоновщика для предметов. Они относятся к созданию объектов, глобальному состоянию и прямому рендерингу.

| Группа | Члены типов |
| --- | --- |
| Создание объектов | `Object.Instantiate` (все четыре перегрузки) и `GameObject.AddComponent` (привязки написаны вручную, `BindWorldOnly`) |
| Создание объектов | Конструкторы `GameObject`, `Material`, `Mesh`, `Texture2D` (все перегрузки), `Texture2DArray`, `Texture3D`, `Cubemap`, `CubemapArray`, `RenderTexture`, `CustomRenderTexture`, `AnimationClip`, `AnimatorOverrideController`, `AvatarMask`, `Font`, `TextAsset`, `ComputeBuffer`, `GraphicsBuffer`, `RenderParams`. Раньше `new PhysicMaterial(...)` был доступен предметам через класс привязок для совместимости. В текущей сборке игры привязки к нему нет ни в одном компоновщике. |
| Создание объектов | Фабричные методы `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` и `ReleaseTemporary`, `Texture2D.PackTextures`, `Collider2D.CreateMesh` |
| Глобальное состояние | Запись во все свойства `RenderSettings` (туман, рассеянное освещение, скайбокс, солнце и отражения) |
| Глобальное состояние | `Shader.SetGlobal*` |
| Глобальное состояние | `Physics.gravity`, `Physics2D.gravity`, `Physics2D.SetLayerCollisionMask` |
| Глобальное состояние | `Time.timeScale`, `Random.InitState` |
| Глобальное состояние | `QualitySettings.shadowDistance`, `shadowCascade2Split`, `shadowCascade4Split` |
| Глобальное состояние | `NavMesh.AddNavMeshData`, `AddLink`, `RemoveNavMeshData`, `RemoveLink`, `RemoveAllNavMeshData`, `CreateSettings`, `RemoveSettings`, `SetAreaCost`, `CalculateTriangulation`, `avoidancePredictionTime` |
| Глобальное состояние | `NavMeshSurface.BuildNavMesh`, `UpdateNavMesh`, `AddData`, `RemoveData` |
| Глобальное состояние | `Canvas.ForceUpdateCanvases`, `ParticleSystem.SetMaximumPreMappedBufferCounts` |
| Прямой рендеринг | `Camera.Render`, `RenderWithShader`, `RenderToCubemap`, `RenderDontRestore`, `SetTargetBuffers`, `SetupCurrent`, `CopyFrom` и семейство методов `AddCommandBuffer` и `RemoveCommandBuffer` |
| Прямой рендеринг | `ReflectionProbe.RenderProbe`, `BlendCubemap`, `UpdateCachedState` |
| Прямой рендеринг | `Texture2D.ReadPixels` |

Чтение этих свойств, например `RenderSettings.fogColor` или `Time.timeScale`, доступно из любого типа контента. Запись доступна только в мирах.

## Проверки доступа

Перед обращением к Unity каждая сгенерированная функция получает объекты по дескрипторам и вызывает `CheckAccess`.

```csharp
WasmBindingUtils.CheckAccess(current, CVRScriptOwnerContext.Any,
    CVRScriptScopeContext.Self, current.AccessManager.GetScope(selfId),
    "Transform_set_position_1");
val.position = position;
```

Аргумент типа контента больше не нужен. Компоновщик уже определил, какие функции доступны скрипту. Проверка учитывает два параметра.

| Проверка | Значения |
| --- | --- |
| Область доступа каждого дескриптора, используемого при вызове | `Self` (внутри вашего контента), `ExternalContent` (всё остальное в сцене, включая объекты CVR) или `None` (ресурсы префабов, к которым доступа нет) |
| Владелец выполняемого скрипта | `Self` или `Other` для предметов, `Any` для миров |

Сгенерированные классы привязок используют следующие маски.

| Вид члена типа | Маска области доступа | Что разрешено |
| --- | --- | --- |
| Чтение свойств и методы только для чтения | `Self` или `ExternalContent` | Вы можете читать данные любых объектов в сцене, в том числе игроков и объектов самой игры. Ресурсы префабов исключены. |
| Запись свойств и методы изменения | `Self` | Вы можете менять только объекты внутри своего контента. Объекты, переданные как аргументы, тоже проверяются. |
| Статические члены | `Self` или `Self` / `ExternalContent` | Область доступа цели передаётся как `Any`, поэтому проверка области доступа всегда проходит и учитывается только владелец. |

Каждый сгенерированный класс привязок передаёт маску владельца `Any`. В этой сборке игры `CVRScriptContext` распознаёт только `CVRSpawnable` (предмет) и `CVRWorld` (мир). Корень аватара получает контекст владельца `None`, который не проходит проверку даже с маской `Any`. Поэтому скриптам аватаров недоступны все вызовы Unity, в которых выполняется `CheckAccess`. См. [разрешения](../permissions.md).

Если проверка не проходит, внутри модуля WASM возникает `WasmAccessDeniedException` с сообщением вроде `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` Любая привязка также выбрасывает `InvalidOperationException` при вызове вне главного потока.

### Объекты, найденные проверкой попадания лучом или проверкой пересечений

`Physics.Raycast`, `OverlapSphere` и другие запросы могут вернуть коллайдеры игроков, аватаров, других предметов и самой игры. `WasmScripting.WasmAccessManager.GetWrappedObjectScope` назначает каждому существующему объекту сцены область доступа `Self` (внутри вашего контента) или `ExternalContent` (всё остальное, включая объекты с тегом `ABI_INTERNAL_OBJECT`). Поэтому в текущей сборке игры чтение `transform`, `gameObject`, `parent` или `position` такого коллайдера проходит проверку. В перечислении игры также объявлено значение `GameInternal`, но оно нигде не назначается.

Вызов выбрасывает исключение в трёх случаях. У дескриптора область доступа `None` (ресурс префаба), объект уничтожен после получения дескриптора (`WasmInvalidHandleException`, устаревший дескриптор) или вы пытаетесь записать значение в свойство объекта, у которого нет области доступа `Self`. Вызов `WasmUtils.GetScopeContext(obj)` перед обходом иерархии найденного объекта позволяет с небольшими затратами учесть все три случая. См. [руководство по скриптам предметов](../prop-scripting.md#raycasting-from-a-prop).

## Дополнительные проверки

Часть привязок выполняет дополнительные проверки перед вызовом Unity. Их выполняют классы `WasmScripting.WasmEngineGuards`, `WasmScripting.WasmGlobalStateGuards`, `WasmScripting.WasmShaderGuards`, `WasmScripting.WasmTextureGuards` и `WasmScripting.WasmInputGate`. В CCK есть их копии в пространстве имён `WasmScripting` (Assembly-CSharp.dll).

| Класс проверок | Ограничения |
| --- | --- |
| `WasmTextureGuards` | Конструкторы текстур и `RenderTexture.GetTemporary` отклоняют текстуры с размером любой стороны больше 16384 или объёмом больше 1 ГиБ. Создание неинициализированной текстуры (`createUninitialized: true`) вызывает исключение. Временные текстуры, которые скрипт не освободил, освобождаются при выгрузке мира. |
| `WasmShaderGuards` | `Shader.SetGlobal*` принимает только идентификатор, полученный через `Shader.PropertyToID` для имени, начинающегося с `_CCK`, `_AudioTexture` или `_Udon`. Изменённые глобальные свойства шейдера сбрасываются при выгрузке мира. |
| `WasmGlobalStateGuards` | Модуль вектора гравитации должен быть конечным и не превышать 1000. Дальность теней ограничивается диапазоном 0..10000, а границы каскадов диапазоном 0..1. Индексы слоёв и областей должны быть в диапазоне 0..31. Система отслеживает данные NavMesh, связи и настройки агентов, добавленные скриптами. Метод `RemoveSettings` удаляет только настройки, созданные текущим миром. |
| `WasmEngineGuards` | При записи в `Light.cullingMask` из маски исключаются слои с 13 по 15 (маска `57344`). Для `AudioClip.Create` допустимы от 1 до 8 каналов, частота от 1000 до 192000 Гц и суммарно не больше 48 000 000 отсчётов. `AudioSource.PlayClipAtPoint` и `GameObject.AddComponent<AudioSource>` направляют звук в группу аудиомикшера мира. `Destroy` также удаляет объект из списка объектов, которые нужно очистить при выгрузке контента. |
| `WasmInputGate` | Чтение из `Input` возвращает `0`, `false` или пустую строку, пока CVR блокирует ввод, например когда меню в фокусе. |

При выгрузке мира `WasmGlobalStateGuards.RestoreAll` восстанавливает глобальное состояние. Выполняется `Time.timeScale = 1`, гравитация возвращается к `(0, -9.81, 0)`, восстанавливаются все маски столкновений слоёв 2D, дальность теней и границы каскадов. Также выполняется описанная выше очистка шейдеров, текстур и данных NavMesh.

## Импорты для совместимости

Ранние сборки игры вызывали `Legacy2022Links.Register` в конце `RegisterWorld` и `RegisterProp`. В компоновщиках было разрешено перекрывать существующие определения. Этот класс определял около 130 имён импортов из старого класса привязок Unity 2022, чтобы модули со старым API продолжали проходить компоновку. В их числе имена `PhysicMaterial_*` (в Unity 6 тип называется `PhysicsMaterial`), `OffMeshLink_*`, `NavMeshLinkInstance_*`, старые члены `Physics2D` и `Rigidbody2D`, а также несколько членов `TMP_Text`. Этот класс привязок был только в игре. В CCK его не было.

В рассматриваемой сборке public-scripting класс больше не регистрируется, а в public-nightly он по-прежнему регистрируется. Модуль WASM для CCK всё ещё импортирует эти имена, поэтому игра подставляет пустые заглушки. Скрипт с таким вызовом компилируется и загружается, но сам вызов ничего не делает и возвращает значение по умолчанию. Имена и их замены перечислены в разделе [недоступного API](not-exposed.md#unity-2022-names-the-game-no-longer-binds).

## См. также

В [каталоге привязок](bindings-surface.mdx) перечислены все типы с привязками и отмечено, какие доступны только в мирах. В разделе [недоступного API](not-exposed.md) описано, для чего привязок нет. В разделе [разрешений](../permissions.md) приведены полные правила проверки области доступа и владельца, а в разделе [функций хоста CVR](cvr-bindings.md) описан модуль импорта `CVR`.
