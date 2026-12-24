---
title: Доступный API UnityEngine
description: Как игра генерирует и именует привязки Unity и TMPro, какие функции доступны только в мирах и как действуют проверки доступа и дополнительные ограничения.
tags: [wasm, api, unity]
sourceHash: "5b05b72aa3d9"
---

Когда скрипт обращается к API Unity, вызов проходит через сгенерированный класс привязок. Для каждого типа с привязками создаётся один класс `<Type>Links` с методами `BindWorld` и `BindProp`, которые регистрируют функции в двух разных компоновщиках. Скриптам миров доступно около 7100 функций Unity, а скриптам аватаров и предметов около 6770. Разница приходится на создание объектов, изменение глобального состояния, вычисления на GPU и прямой рендеринг, доступные только мирам. Область доступа проверяется при каждом вызове, а там, где нужны дополнительные ограничения, классы проверок приводят значения к допустимому диапазону или отклоняют их.

На этой странице описана работа привязок, а полный список типов приведён в [каталоге привязок](bindings-surface.mdx).

## Расположение классов привязок [#where-the-binders-live]

| Где | Пространство имён (все в `Assembly-CSharp.dll`) | Содержимое |
| --- | --- | --- |
| CCK и игра | `WasmScripting.Bindings.<Namespace>` (например, `WasmScripting.Bindings.UnityEngine.UI.ImageLinks`) | Один сгенерированный класс привязок на тип |
| CCK и игра | `WasmScripting.Bindings.Manual` | Написанные вручную `DebugLinks`, `ObjectLinks`, `GameObjectLinks`, `GraphicsBufferLinks` |
| CCK и игра | `WasmScripting` | Классы проверок |
| Только игра | `WasmScripting.Bindings.Legacy2022.Legacy2022Links` | Импорты для совместимости с Unity 2022, зарегистрированные в обоих компоновщиках |

`WasmScripting.Bindings.RegisterBindings` обращается к каждому классу привязок. Код регистрации помечен в начале файла как сгенерированный автоматически. В клиенте работает игровая копия, а в CCK есть своя, чтобы скрипты можно было запускать в тестовом режиме редактора.

## Модули импорта и имена функций [#import-modules-and-names]

Для привязок Unity каждый модуль импорта WASM получает имя соответствующего пространства имён .NET.

| Модуль импорта | Число функций (компоновщик для миров) |
| --- | --- |
| `UnityEngine` | Около 5200 |
| `TMPro` | 639 |
| `UnityEngine.UI` | 559 |
| `UnityEngine.Rendering` | 248 |
| `UnityEngine.AI` | 224 |
| `UnityEngine.Animations` | 137 |
| `Unity.AI.Navigation` | 71 |
| `UnityEngine.Playables` | 17 |
| `UnityEngine.EventSystems` | 6 |

В таблице указано число автоматически сгенерированных функций в сборке игры с учётом [импортов для совместимости](#compatibility-imports). Классы привязок, написанные вручную, добавляют к ним ещё несколько, в том числе `Debug_fn_Log_1` и `Object_fn_Instantiate_1`.

Имена функций образуются по шаблону `<Type>_<kind>_<Member>_<overload>`.

| Вид | Пример | Значение |
| --- | --- | --- |
| `get` | `Transform_get_position_1` | Чтение свойства |
| `set` | `Transform_set_position_1` | Запись свойства |
| `fn` | `Transform_fn_Find_1`, `RenderTexture_fn_GetTemporary_3` | Метод, число в конце обозначает номер перегрузки |
| `ctor` | `GameObject_ctor_1`, `Material_ctor_2` | Конструктор |

В именах функций для вложенных типов подчёркивание отделяет имя внешнего типа от имени вложенного (`ParticleSystem_MainModule_get_duration_1`). Указывать имена импортов в скрипте не нужно. Среда выполнения, которую скачивает CCK (модуль версии 0.0.86), оборачивает эти вызовы в обычный API Unity.

## Компоновщики для миров и предметов [#two-linkers]

`BindingManager` регистрирует привязки в обоих компоновщиках один раз за сеанс.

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

Метод `BindProp` вызывает только `RegisterBindings.RegisterProp` и общие классы привязок, написанные вручную. Модули миров компонуются через `WasmManager.WorldLinker`, а модули аватаров и предметов через `WasmManager.PropLinker`. Компоновщик выбирает `WasmScriptingBridge`. Для аватаров отдельного набора привязок нет, поэтому набор функций у скриптов аватаров и предметов совпадает.

Модуль загружается, даже если нужной функции нет в компоновщике. Перед созданием экземпляра `WasmVM` подставляет заглушку для каждого неразрешённого импорта, поэтому при вызове функции, доступной только в мирах, скрипт предмета получает `0`, `false`, структуру с нулевыми значениями или пустую строку, и исключение не возникает. Если функция должна вернуть объект, заглушка возвращает дескриптор `0`, для которого модуль создаёт обёртку, поскольку нулевой ссылке соответствует только `-1`. Эта обёртка не представляет запрошенный объект. Если общий код может выполняться в предмете, проверьте тип контента, прежде чем полагаться на результат вызова функции, доступной только в мирах.

## Типы, доступные только в мирах [#world-only-types]

Метод `BindProp` пуст у классов привязок для семи типов: `Input`, `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams` и `AvatarBuilder`. Написанные вручную привязки `GraphicsBuffer.SetData` и `GetData` также доступны только в мирах. Класс привязок для совместимости регистрирует одинаковый набор функций в обоих компоновщиках, поэтому скриптам предметов доступны два члена этих типов: перегрузка `Graphics.DrawMeshInstanced` с двенадцатью аргументами (последние три имеют типы `Camera`, `LightProbeUsage`, `LightProbeProxyVolume`) и свойство `RenderParams.lightProbeProxyVolume`. При вызове этой перегрузки `DrawMeshInstanced` в скрипте предмета меш, материал, блок свойств материала, камера и объём проб освещения должны находиться в собственном контенте скрипта. Вместо любого из этих объектов можно передать null. Остальные вызовы `Graphics` и все конструкторы `RenderParams` в скриптах предметов обрабатывают заглушки.

## Члены типов, доступные только в мирах [#world-only-members]

Даже в общих классах привязок есть члены типов, которых нет в компоновщике для предметов. Они отвечают за создание объектов, изменение глобального состояния и прямой рендеринг.

| Группа | Члены типов |
| --- | --- |
| Создание объектов | `Object.Instantiate` (все четыре перегрузки) и `GameObject.AddComponent` (привязки написаны вручную, `BindWorldOnly`) |
| Создание объектов | Конструкторы `GameObject`, `Material`, `Mesh`, `Texture2D` (все перегрузки, кроме `Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)`), `Texture2DArray`, `Texture3D`, `Cubemap`, `CubemapArray`, `RenderTexture`, `CustomRenderTexture`, `AnimationClip`, `AnimatorOverrideController`, `AvatarMask`, `Font`, `TextAsset`, `ComputeBuffer`, `GraphicsBuffer`, `RenderParams`. Класс привязок для совместимости добавляет `new PhysicMaterial(...)` и конструктор `Texture2D` с восемью аргументами в оба компоновщика, поэтому они работают и в скриптах предметов. |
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

Свойства вроде `RenderSettings.fogColor` или `Time.timeScale` по-прежнему можно читать из скриптов любого типа контента, а менять их значения могут только скрипты миров.

## Проверки доступа [#access-checks]

Каждая сгенерированная функция сначала получает объекты по дескрипторам и вызывает `CheckAccess`, а затем обращается к Unity.

```csharp
WasmBindingUtils.CheckAccess(current, CVRScriptOwnerContext.Any,
    CVRScriptScopeContext.Self, current.AccessManager.GetScope(selfId),
    "Transform_set_position_1");
val.position = position;
```

Тип контента больше не передаётся в проверку, поскольку набор доступных скрипту функций уже определён компоновщиком. При проверке учитываются два параметра.

| Проверка | Значения |
| --- | --- |
| Область доступа каждого дескриптора, используемого при вызове | `Self` (внутри вашего контента), `ExternalContent` (всё остальное в сцене, включая объекты CVR) или `None` (ресурсы префабов, к которым доступа нет) |
| Владелец выполняемого скрипта | `Self` или `Other` для предметов, `Any` для миров |

Следующие маски показывают, какая область доступа нужна для каждого вида операций в сгенерированных привязках.

| Вид члена типа | Маска области доступа | Что разрешено |
| --- | --- | --- |
| Чтение свойств и методы только для чтения | `Self` или `ExternalContent` | Вы можете читать данные любых объектов в сцене, в том числе игроков и объектов самой игры. Ресурсы префабов исключены. |
| Запись свойств и методы изменения | `Self` | Вы можете менять только объекты внутри своего контента. Объекты, переданные как аргументы, тоже проверяются. |
| Статические члены | `Self` или `Self` / `ExternalContent` | Область доступа цели передаётся как `Any`, поэтому проверка области доступа всегда проходит и учитывается только владелец. |

Все сгенерированные классы привязок передают маску владельца `Any`, однако `CVRScriptContext` в этой сборке игры распознаёт только `CVRSpawnable` (предмет) и `CVRWorld` (мир). Корневой объект аватара поэтому получает контекст владельца `None`, с которым даже проверка по маске `Any` завершается отказом. В результате скриптам аватаров недоступны все вызовы Unity, в которых выполняется `CheckAccess`. Подробнее см. [правила доступа](../permissions.md).

Если проверка завершается отказом, в модуле WASM возникает `WasmAccessDeniedException`, например с сообщением `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` Кроме того, при вызове вне главного потока любая привязка выбрасывает `InvalidOperationException`.

### Объекты, найденные лучом и при проверке пересечений [#objects-returned-by-raycasts-and-overlaps]

`Physics.Raycast`, `OverlapSphere` и другие запросы к подсистеме физики могут вернуть коллайдеры игроков, аватаров, других предметов и самой игры. Для каждого существующего объекта сцены `WasmScripting.WasmAccessManager.GetWrappedObjectScope` определяет область доступа `Self`, если объект относится к собственному контенту скрипта, или `ExternalContent` во всех остальных случаях, включая объекты с тегом `ABI_INTERNAL_OBJECT`. Поэтому в текущей сборке игры при чтении `transform`, `gameObject`, `parent` или `position` такого коллайдера проверка проходит. Значение `GameInternal` в перечислении игры есть, но ни одному объекту оно не присваивается.

Исключение возникает при обращении к дескриптору с областью доступа `None` (ресурс префаба), при обращении к объекту, уничтоженному после получения дескриптора (`WasmInvalidHandleException`, устаревший дескриптор), а также при попытке изменить свойство объекта, для которого не действует область доступа `Self`. Перед обходом иерархии найденного объекта проверьте его область доступа через `WasmUtils.GetScopeContext(obj)`. Так можно избежать всех трёх ошибок без заметных затрат. См. [проверку попадания лучом из скрипта предмета](../prop-scripting.md#raycasting-from-a-prop).

## Дополнительные проверки [#guards]

Некоторые привязки обращаются к Unity через классы проверок. К ним относятся `WasmScripting.WasmEngineGuards`, `WasmScripting.WasmGlobalStateGuards`, `WasmScripting.WasmShaderGuards`, `WasmScripting.WasmTextureGuards` и `WasmScripting.WasmInputGate`. Копии этих классов входят в пространство имён `WasmScripting` в сборке Assembly-CSharp.dll пакета CCK.

| Класс проверок | Ограничения |
| --- | --- |
| `WasmTextureGuards` | Конструкторы текстур и `RenderTexture.GetTemporary` отклоняют текстуры с размером любой стороны больше 16384 или объёмом больше 1 ГиБ. Создание неинициализированной текстуры (`createUninitialized: true`) вызывает исключение. Временные текстуры, которые скрипт не освободил, освобождаются при выгрузке мира. |
| `WasmShaderGuards` | `Shader.SetGlobal*` принимает только идентификатор, полученный через `Shader.PropertyToID` для имени, начинающегося с `_CCK`, `_AudioTexture` или `_Udon`. Изменённые глобальные свойства шейдера сбрасываются при выгрузке мира. |
| `WasmGlobalStateGuards` | Модуль вектора гравитации должен быть конечным и не превышать 1000. Дальность теней ограничивается диапазоном 0..10000, а границы каскадов диапазоном 0..1. Индексы слоёв и областей должны быть в диапазоне 0..31. Система отслеживает данные NavMesh, связи и настройки агентов, добавленные скриптами. Метод `RemoveSettings` удаляет только настройки, созданные текущим миром. |
| `WasmEngineGuards` | При записи в `Light.cullingMask` из маски исключаются слои с 13 по 15 (маска `57344`). Для `AudioClip.Create` допустимы от 1 до 8 каналов, частота от 1000 до 192000 Гц и суммарно не больше 48 000 000 отсчётов. `AudioSource.PlayClipAtPoint` и `GameObject.AddComponent<AudioSource>` направляют звук в группу аудиомикшера мира. `Destroy` также удаляет объект из списка объектов, которые нужно очистить при выгрузке контента. |
| `WasmInputGate` | Чтение из `Input` возвращает `0`, `false` или пустую строку, пока CVR блокирует ввод, например когда меню в фокусе. |

При выгрузке мира `WasmGlobalStateGuards.RestoreAll` восстанавливает глобальное состояние. Метод устанавливает `Time.timeScale = 1`, возвращает гравитацию к `(0, -9.81, 0)`, восстанавливает все маски столкновений слоёв 2D, дальность теней и границы каскадов. При выгрузке также сбрасываются значения глобальных свойств шейдеров, освобождаются временные текстуры и выполняется описанная выше очистка NavMesh.

## Импорты для совместимости [#compatibility-imports]

Модуль WASM для CCK сгенерирован на основе Unity 2022, а игра работает на Unity 6, где некоторые из этих членов получили новые имена или сигнатуры. Методы `RegisterBindings.RegisterWorld` и `RegisterBindings.RegisterProp` в конце вызывают `WasmScripting.Bindings.Legacy2022.Legacy2022Links.Register` с разрешением перекрывать уже зарегистрированные определения. Так в оба компоновщика добавляются одни и те же 134 функции. Этот класс привязок есть только в игре. Его регистрируют обе сборки, public-scripting и public-nightly.

Большинство этих функций обрабатывают импорты, для которых в классах привязок Unity 6 нет определений, и перенаправляют вызовы к переименованным членам.

| Имя в модуле CCK | Член, к которому обращается игра |
| --- | --- |
| `Rigidbody.velocity`, `ArticulationBody.velocity`, `Rigidbody2D.velocity` | `linearVelocity` |
| `Rigidbody.drag`, `angularDrag` (также у `Rigidbody2D`, `AreaEffector2D`, `PointEffector2D`) | `linearDamping`, `angularDamping` |
| `PhysicMaterial` (конструкторы и все свойства) | `PhysicsMaterial` |
| `Physics2D.velocityThreshold` (только чтение) | `Physics2D.bounceThreshold` |

Остальные функции обращаются к одноимённым членам: `Object.GetInstanceID`, `RaycastHit.colliderInstanceID`, `ColliderHit.instanceID`, `Rigidbody.SetDensity`, `Rigidbody2D.isKinematic`, `Collider2D.usedByComposite`, `ContactFilter2D.NoFilter`, `Light.shape` и `cookieSize`, `ParticleSystem.SetTrails`, `Sprite.GetPhysicsShapeCount` и `GetPhysicsShapePointCount`, `Physics.BakeMesh`, методы чтения `autoSyncTransforms` у `Physics` и `Physics2D`, запросы `Physics2D` `BoxCastNonAlloc`, `CapsuleCastNonAlloc`, `CircleCastNonAlloc` и `LinecastNonAlloc`, а также четыре перегрузки `RaycastNonAlloc` и две перегрузки `GetRayIntersectionNonAlloc`. Сюда же относятся `OffMeshLink`, `OffMeshLinkData.offMeshLink`, `NavMeshLinkInstance.Remove`, `owner` и `valid`, члены `TMP_Text`, `TMP_Asset`, `TMP_FontAsset`, `TMP_SpriteAsset` и `TMP_CharacterInfo` и несколько перегрузок (`TMP_Text.SetText(string, bool)`, `TMP_Dropdown.OptionData(string, Sprite)`, конструктор `Texture2D` с восемью аргументами, `BaseMeshEffect.ModifyMesh(Mesh)`). Для `TMP_TextInfo.Clear` и `ClearLineInfo` тоже есть привязки, но игра лишь проверяет доступ и оставляет данные без изменений.

Девять функций заменяют привязки, уже зарегистрированные сгенерированными классами, поскольку модуль использует другие сигнатуры. Это `NavMeshLink.costModifier` (целое число в модуле, число с плавающей запятой в Unity 6), перегрузки `CommandBuffer` `EnableKeyword`, `DisableKeyword` и `SetKeyword`, принимающие `GlobalKeyword`, а также конструктор `GlobalKeyword` и его члены `Create`, `name` и `ToString`. Модуль представляет `GlobalKeyword` дескриптором, и функции совместимости принимают его в этом виде.

Во всех функциях совместимости действует маска владельца `Any` и обычные маски области доступа. Для большинства операций чтения подходят целевые объекты в областях `Self` и `ExternalContent`, а запись свойств и вызов изменяющих методов требуют `Self`. Для некоторых операций чтения тоже требуется `Self`: это `Object.GetInstanceID`, чтение `hashCode`, `instanceID` и `materialHashCode` у `TMP_Asset`, а также `TMP_FontAsset.version` и `TMP_SpriteAsset.version`. Поэтому вызов `GetInstanceID` для объекта другого игрока или другого предмета приводит к исключению. В скриптах аватаров все эти функции выбрасывают исключение, как и другие вызовы с проверкой доступа.

## См. также [#related]

В [каталоге привязок](bindings-surface.mdx) перечислены все типы с привязками и отмечены те, что доступны только в мирах. На странице [«Недоступные API»](not-exposed.md) описаны возможности, для которых привязок нет. Полные правила проверки области доступа и владельца приведены на странице [«Разрешения и контроль доступа»](../permissions.md), а модуль импорта `CVR` описан на странице [«Функции хоста CVR»](cvr-bindings.md).
