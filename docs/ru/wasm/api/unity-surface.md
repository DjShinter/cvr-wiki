---
title: Доступный API UnityEngine
description: "API Unity в скриптах WASM ChilloutVR: члены только для миров, ограничения безопасности для текстур, шейдеров, физики и звука, имена в Unity 2022."
tags: [wasm, api, unity]
sourceHash: "0dd4bb909fad"
---

Скрипты используют обычный API Unity: `UnityEngine`, `UnityEngine.UI`, `TMPro`, `UnityEngine.AI`, `Unity.AI.Navigation`, `UnityEngine.Animations`, `UnityEngine.Rendering`, `UnityEngine.Playables` и `UnityEngine.EventSystems`. Большая часть API работает как в Unity. На этой странице описаны отличия: какие объекты разрешено менять, что доступно только скриптам миров, какие ограничения игра накладывает на отдельные вызовы и какие прежние имена из Unity нужно указывать в коде. В [каталоге привязок](bindings-surface.mdx) перечислены все члены типов с привязками, а в [справочнике типов](/wasm/api/types/) для каждого типа есть отдельная страница.

## Чтение и изменение объектов [#reading-and-changing-objects]

Члены типов для чтения (методы чтения свойств и методы, которые только возвращают данные) принимают объекты как собственного, так и внешнего контента в сцене. Для изменения (записи свойств и вызова методов вроде `SetActive`, `AddForce` или `Play`) нужен собственный контент скрипта. Переданные в аргументах объекты проверяются по тому же правилу, поэтому при `renderer.sharedMaterial = material` и компонент рендеринга, и материал должны относиться к собственному контенту скрипта. У статических членов вроде `Physics.Raycast`, `Time.time` или `Camera.main` нет целевого объекта, и они работают во всех скриптах миров и предметов. В [справочнике API](index.md#your-own-content) описано, что считается собственным контентом скрипта.

Ресурсы, на которые ссылаются поля скрипта (материалы, меши, текстуры и аудиоклипы), относятся к собственному контенту. При чтении ресурса из другого объекта его принадлежность определяется по этому объекту. Например, материал из компонента рендеринга другого предмета относится к внешнему контенту, поэтому его свойства доступны для чтения, но менять материал или назначать его своим компонентам рендеринга нельзя.

При отказе в доступе вызов выбрасывает исключение с сообщением вроде `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` В текущей сборке игры в скриптах аватаров любой член с проверкой доступа выбрасывает исключение, в том числе при чтении. Там работают только `Debug.Log`, `Debug.LogWarning`, `Debug.LogError`, `Object.ToString` и `Object.GetHashCode`.

### Объекты, найденные лучом и при проверке пересечений [#objects-returned-by-raycasts-and-overlaps]

`Physics.Raycast`, `OverlapSphere` и другие запросы к подсистеме физики могут вернуть коллайдеры игроков, аватаров, других предметов и самой игры. Свойства `transform`, `gameObject`, `parent` или `position` такого коллайдера доступны для чтения независимо от его принадлежности. Вызов выбрасывает исключение при попытке изменить коллайдер (он относится к внешнему контенту), а также если объект был уничтожен после запроса. Проверяйте `WasmUtils.GetScopeContext(hit.collider)` перед изменением найденного объекта. В [руководстве по скриптам предметов](../prop-scripting.md) есть рабочий пример проверки попадания лучом.

## Типы, доступные только в мирах [#world-only-types]

Все члены этих типов работают только в скриптах миров. В предметах и аватарах вызовы компилируются, но ничего не делают.

| Тип | Назначение |
| --- | --- |
| `Input` | Чтение ввода с клавиатуры, мыши и кнопок (см. [«Ввод»](#input)) |
| `ComputeBuffer`, `ComputeShader`, `GraphicsBuffer` | Буферы GPU и запуск вычислений на GPU, включая `GraphicsBuffer.SetData` и `GetData` |
| `AvatarBuilder` | `BuildHumanAvatar` и `BuildGenericAvatar` |
| `Graphics` | Прямой рендеринг и `Blit`. Одна перегрузка доступна и в предметах: `DrawMeshInstanced` с двенадцатью аргументами, последние из которых имеют типы `Camera`, `LightProbeUsage`, `LightProbeProxyVolume`. В скрипте предмета меш, материал, блок свойств, камера и объём проб освещения должны относиться к собственному контенту скрипта, либо вместо них можно передать `null` |
| `RenderParams` | Все конструкторы и свойства, кроме `lightProbeProxyVolume`, которое доступно и в предметах |

## Члены типов, доступные только в мирах [#world-only-members]

Эти члены общих типов работают только в скриптах миров. Они создают объекты, изменяют общее для всего экземпляра мира состояние или выполняют прямой рендеринг. В предметах и аватарах вызовы компилируются, но ничего не делают.

| Группа | Члены типов |
| --- | --- |
| Создание объектов | `Object.Instantiate` (все перегрузки) и `GameObject.AddComponent` |
| Создание объектов | Конструкторы `GameObject`, `Material`, `Mesh`, `Texture2D` (все перегрузки, кроме `Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)`), `Texture2DArray`, `Texture3D`, `Cubemap`, `CubemapArray`, `RenderTexture`, `CustomRenderTexture`, `AnimationClip`, `AnimatorOverrideController`, `AvatarMask`, `Font`, `TextAsset`, `ComputeBuffer`, `GraphicsBuffer`, `RenderParams` |
| Создание объектов | `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` и `ReleaseTemporary`, `Texture2D.PackTextures`, `Collider2D.CreateMesh` |
| Общее состояние | Запись во все свойства `RenderSettings` (туман, рассеянное освещение, скайбокс, солнце, отражения) |
| Общее состояние | `Shader.SetGlobal*` |
| Общее состояние | `Physics.gravity`, `Physics2D.gravity`, `Physics2D.SetLayerCollisionMask` |
| Общее состояние | `Time.timeScale`, `Random.InitState` |
| Общее состояние | `QualitySettings.shadowDistance`, `shadowCascade2Split`, `shadowCascade4Split` |
| Общее состояние | `NavMesh.AddNavMeshData`, `AddLink`, `RemoveNavMeshData`, `RemoveLink`, `RemoveAllNavMeshData`, `CreateSettings`, `RemoveSettings`, `SetAreaCost`, `CalculateTriangulation` и запись свойства `avoidancePredictionTime` |
| Общее состояние | `NavMeshSurface.BuildNavMesh`, `UpdateNavMesh`, `AddData`, `RemoveData` |
| Общее состояние | `Canvas.ForceUpdateCanvases`, `ParticleSystem.SetMaximumPreMappedBufferCounts` |
| Прямой рендеринг | `Camera.Render`, `RenderWithShader`, `RenderToCubemap`, `RenderDontRestore`, `SetTargetBuffers`, `SetupCurrent`, `CopyFrom`, а также `AddCommandBuffer`, `AddCommandBufferAsync`, `RemoveCommandBuffer`, `RemoveCommandBuffers`, `GetCommandBuffers` |
| Прямой рендеринг | `ReflectionProbe.RenderProbe`, `BlendCubemap`, `UpdateCachedState` |
| Прямой рендеринг | `Texture2D.ReadPixels` |
| Настройки звука | Запись свойств `AudioSource.priority` и `AudioSource.spatialize` |

Чтение этих свойств по-прежнему работает в предметах, например `RenderSettings.fogColor`, `Time.timeScale` или `AudioSource.priority`. Только запись доступна исключительно в мирах. Два члена API с прежними именами из Unity 2022 работают и в предметах, хотя их группа доступна только в мирах: `new PhysicMaterial(...)` и конструктор `Texture2D` с восемью аргументами. Такие конструкторы значений, как `new MaterialPropertyBlock()`, `new Gradient()` или `new Keyframe(...)`, также работают в предметах.

`AudioSource.SetSpatializerFloat` ничего не делает в контенте любого типа и возвращает `false` (см. [«Недоступный API»](not-exposed.md#in-the-module-but-not-callable)).

## Ограничения и правила безопасности [#limits-and-safety-rules]

При некоторых вызовах игра проверяет значения или приводит их к допустимому диапазону. При выходе за пределы диапазона вызов выбрасывает исключение с указанным сообщением (игра записывает его в журнал как `InvalidOperationException`) либо значение ограничивается без сообщения.

| Область | Правило | При нарушении |
| --- | --- | --- |
| Размер текстур | Ширина, высота и глубина от 1 до 16384, не более 1 ГиБ на текстуру или текстуру рендеринга с учётом всех мип-уровней | Исключение `Texture dimensions are out of range: ...`, `Texture size is too large to be constructed at runtime: ...` или для текстуры рендеринга `RenderTexture size is too large: ...` |
| Неинициализированные текстуры | `createUninitialized: true` не допускается | Исключение `Uninitialized texture creation is not allowed ...` |
| Глобальные свойства шейдеров | `Shader.SetGlobal*` принимает только идентификатор, полученный через `Shader.PropertyToID` для имени, начинающегося с `_CCK`, `_AudioTexture` или `_Udon`. Доступны только перегрузки с идентификатором | Исключение `Global shader properties must use an id returned by Shader.PropertyToID for a name starting with _CCK/_AudioTexture/_Udon.` |
| Гравитация | Векторы `Physics.gravity` и `Physics2D.gravity` должны иметь конечные значения и длину не более 1000 | Исключение `Physics.gravity magnitude is capped at 1000.` или `Physics.gravity must be a finite number.` (`Physics2D.gravity magnitude is capped at 1000.` и `Physics2D.gravity must be a finite number.` для `Physics2D.gravity`) |
| Тени | `QualitySettings.shadowDistance` ограничивается диапазоном от 0 до 10000, границы каскадов диапазоном от 0 до 1 | Значение ограничивается |
| Слои и области | Индексы слоёв для `Physics2D.SetLayerCollisionMask` и областей для `NavMesh.SetAreaCost` от 0 до 31 | Исключение `Layer index must be 0..31.` или `Area index must be 0..31.` |
| NavMesh | `NavMesh.avoidancePredictionTime` ограничивается диапазоном от 0 до 60. `NavMesh.RemoveSettings` удаляет только настройки агентов, созданные скриптами этого мира | Значение ограничивается либо возникает исключение `Only agent settings created by this world's scripts can be removed.` |
| Источники света | `Light.cullingMask` исключает слои 13, 14 и 15, зарезервированные игрой | Соответствующие биты обнуляются |
| Аудиоклипы | Для `AudioClip.Create` нужно от 1 до 8 каналов, от 1000 до 192000 Гц и не более 48 000 000 отсчётов суммарно по всем каналам | Исключение `AudioClip.Create: invalid length/channels/frequency.` или `... clip is too large to be created at runtime.` |

`AudioSource.PlayClipAtPoint` воспроизводит клип с полностью пространственным звуком и громкостью, ограниченной диапазоном от 0 до 1 через выход звуковых эффектов мира. В зависимости от типа вызвавшего скрипта игра настраивает приоритет и пространственную обработку звука так же, как для обычных источников звука мира или предмета. Звук из `AudioSource`, добавленного скриптом мира через `AddComponent`, тоже направляется на выход звуковых эффектов мира.

Этот скрипт мира меняет глобальное свойство шейдера, которое любой материал в мире может прочитать под именем `_CCKPulse`.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class GlobalPulse : WasmBehaviour
{
    int pulseId;

    void Start()
    {
        // Only ids from Shader.PropertyToID for names starting with _CCK, _AudioTexture or _Udon are accepted.
        pulseId = Shader.PropertyToID("_CCKPulse");
    }

    void Update()
    {
        Shader.SetGlobalFloat(pulseId, Mathf.Sin(Time.time) * 0.5f + 0.5f);
    }
}
```

## Сброс настроек при выгрузке мира [#what-resets-when-the-world-unloads]

Когда игрок покидает мир, игра восстанавливает общее состояние, чтобы оно не влияло на следующий мир: `Time.timeScale` возвращается к 1, гравитация к `(0, -9.81, 0)` в 3D и 2D, каждая маска столкновений слоёв 2D снова включает все слои, дальность теней возвращается к 50 с четырьмя каскадами и границами по умолчанию. Глобальные свойства шейдеров, заданные скриптами, очищаются. Неосвобождённые временные текстуры рендеринга освобождаются, а добавленные скриптами данные NavMesh, связи и настройки агентов удаляются. Настройки движения локального игрока тоже сбрасываются (см. [LocalPlayer.CharacterController](character-controller.md)). Внутри мира автоматического сброса нет, поэтому восстанавливайте настройки самостоятельно по окончании сцены, управляемой скриптом.

## Ввод [#input]

`UnityEngine.Input` (`GetKey`, `GetKeyDown`, `GetAxis`, `GetButton`, `GetMouseButton`, `anyKey`, `inputString` и остальные члены) работает только в скриптах миров. В текущей сборке игры эти данные не блокируются, поэтому нажатия клавиш во время работы с меню тоже поступают в скрипт. Если это мешает, игнорируйте нажатия, пока интерфейс самого скрипта не используется. `Input` не даёт полезных данных от контроллеров VR и вообще недоступен предметам и аватарам, поэтому обычно удобнее использовать [ввод CVR](cvr-input.md).

## Имена из Unity 2022 [#unity-2022-names]

Модуль WASM в CCK создан на основе Unity 2022, а игра работает на Unity 6, где некоторые члены были переименованы. В скрипте нужно использовать имена из Unity 2022, а игра перенаправляет вызовы к соответствующим членам Unity 6. Они работают в мирах и предметах по обычным правилам доступа к собственному контенту, а в аватарах выбрасывают исключение, как и любой член с проверкой доступа.

| Имя в скрипте | Соответствующий член в игре |
| --- | --- |
| `Rigidbody.velocity`, `ArticulationBody.velocity`, `Rigidbody2D.velocity` | `linearVelocity` |
| `Rigidbody.drag`, `angularDrag` и аналогичные члены у `Rigidbody2D`, `AreaEffector2D` и `PointEffector2D` | `linearDamping`, `angularDamping` |
| `PhysicMaterial`, его конструкторы и все свойства | `PhysicsMaterial` |
| `Physics2D.velocityThreshold` (только чтение) | `Physics2D.bounceThreshold` |

Следующие члены тоже работают под именами из Unity 2022: `Object.GetInstanceID`, `RaycastHit.colliderInstanceID`, `ColliderHit.instanceID`, `Rigidbody.SetDensity`, `Rigidbody2D.isKinematic`, `Collider2D.usedByComposite`, `ContactFilter2D.NoFilter`, `Light.shape` и `cookieSize`, `ParticleSystem.SetTrails`, `Sprite.GetPhysicsShapeCount` и `GetPhysicsShapePointCount`, `Physics.BakeMesh`, чтение у `Physics` и `Physics2D` свойств `autoSyncTransforms`, проверки попадания у `Physics2D` через `BoxCastNonAlloc`, `CapsuleCastNonAlloc`, `CircleCastNonAlloc`, `LinecastNonAlloc`, `RaycastNonAlloc` и `GetRayIntersectionNonAlloc`, `OffMeshLink`, `OffMeshLinkData.offMeshLink`, `NavMeshLinkInstance.Remove`, `owner` и `valid`, `NavMeshLink.costModifier` (тип `int` в скрипте), конструктор `GlobalKeyword`, `Create`, `name` и `ToString`, а также методы работы с ключевыми словами у `CommandBuffer`, которые принимают такой объект, члены `TMP_Text`, `TMP_Asset`, `TMP_FontAsset`, `TMP_SpriteAsset` и `TMP_CharacterInfo` вроде `TMP_Text.enableWordWrapping` и `enableKerning`, а также перегрузки `TMP_Text.SetText(string, bool)`, `TMP_Dropdown.OptionData(string, Sprite)`, `Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)` и `BaseMeshEffect.ModifyMesh(Mesh)`.

| Ситуация | Что происходит |
| --- | --- |
| В скрипте указано имя из Unity 6, например `linearVelocity`, `linearDamping`, `textWrappingMode` или `PhysicsMaterial` | Сборка завершается ошибкой, поскольку в модуле такого члена нет |
| Вызов `Object.GetInstanceID`, чтение у `TMP_Asset` свойств `hashCode`, `instanceID` и `materialHashCode`, `TMP_FontAsset.version` или `TMP_SpriteAsset.version` для внешнего контента | Исключение, поскольку для этих операций чтения нужен собственный контент скрипта. Сравнивайте объекты через `==` или используйте `GetHashCode()` |
| `TMP_TextInfo.Clear` или `ClearLineInfo` | Выполняются, но ничего не очищают |

## См. также [#related]

В [каталоге привязок](bindings-surface.mdx) перечислены все типы и члены с привязками, на странице [«Недоступный API»](not-exposed.md) описаны отсутствующие возможности, а в [API CVR](cvr-bindings.md) представлены типы ChilloutVR.
