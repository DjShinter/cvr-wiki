---
title: Недоступные API
description: Что недоступно скриптам WASM в ChilloutVR при использовании CCK 4.0.3-Preview.2-WASM, к чему приводит попытка обращения (ошибка сборки, вызов без результата или исключение) и чем заменить недоступные средства.
tags: [wasm, api, security]
source: "WasmScripting.WasmStubs (Assembly-CSharp.dll)"
sourceHash: "90d3c14866fb"
---

В скрипте WASM можно использовать только типы Unity с привязками, API ChilloutVR и обычный C#. Здесь описаны наиболее распространённые ограничения, поведение недоступных вызовов и способы решения соответствующих задач.

## Поведение недоступных API [#how-a-missing-api-behaves]

Unity компилирует скрипт с полным API Unity, поэтому редактор принимает код, использующий отсутствующие в игре средства. Дальнейшее поведение зависит от вида ограничения.

| Ограничение | Что происходит |
| --- | --- |
| Типа или члена нет в API для сборки (`Application`, `StartCoroutine`, `FindObjectOfType` и другие, перечисленные на этой странице) | Сборка завершается ошибкой CS0103, CS0117, CS0246 или CS1061, хотя Unity успешно скомпилировала скрипт |
| Член существует, но доступен только в мирах, а скрипт принадлежит предмету или аватару | Вызов компилируется, но ничего не делает. Возвращается 0, `false`, структура с обнулёнными полями, `null` (в том числе вместо строк и массивов из членов Unity) или объект, за которым нет реального объекта игры |
| Член существует, но игра его не поддерживает | Вызов приводит к исключению или ничего не делает во всех типах контента, см. [API, присутствующие в модуле, но недоступные для вызова](#in-the-module-but-not-callable) |

В [справочнике API](index.md#when-a-call-does-not-work-where-you-are) подробно описаны все варианты поведения и сообщения об ошибках.

## Application, Screen, PlayerPrefs и загрузка ресурсов [#application-screen-playerprefs-and-loading]

У перечисленных средств нет привязок, поэтому код с ними не проходит сборку.

| API | Чем заменить |
| --- | --- |
| `Application.platform`, `version`, `productName` | Выбирайте код при сборке с помощью `#if CVR_SCRIPTING_CONTEXT_WORLD`, `_PROP` или `_AVATAR` либо вызывайте `WasmUtils.GetObjectContext()` |
| `Application.Quit`, `OpenURL` | Недоступны. Процессом управляет игра |
| `Application.persistentDataPath`, `streamingAssetsPath`, `PlayerPrefs` | [Файловое хранилище](../file-storage.md) в мирах. У предметов и аватаров хранилища нет |
| `Screen`, `Cursor` | Недоступны. Окно принадлежит игре |
| `Resources.Load`, `AssetBundle` | Указывайте ссылки на ресурсы в полях скрипта. Контент не может загружать ресурсы, которые не были загружены вместе с ним |
| `SceneManager`, `Scene` | Недоступны. Сцены миров загружает сама игра |

## Поиск объектов [#finding-objects]

`GameObject.Find(string)` работает в мирах и предметах и ищет активные объекты во всех загруженных сценах. Метод может вернуть объекты внешнего контента, которые доступны только для чтения. В сборке нет `GameObject.FindWithTag`, `FindGameObjectsWithTag`, `Object.FindObjectOfType`, `FindObjectsOfType`, `FindFirstObjectByType`, `FindObjectsByType` и `DontDestroyOnLoad`. Указывайте ссылки на нужные объекты в полях или ищите их среди дочерних объектов собственного корневого объекта с помощью `Transform.Find` и `GetComponentsInChildren<T>()`.

## Ввод в предметах и аватарах [#input-in-props-and-avatars]

`UnityEngine.Input` доступен только в мирах. В предметах и аватарах все обращения для чтения компилируются и возвращают `0`, `false` или `null` в случае `Input.inputString`. Считывайте ввод игрока через [CVR Input](cvr-input.md), который работает во всех типах контента, или используйте компоненты взаимодействия с событиями Unity (см. [Перенастройка событий Unity](../unity-events-rewiring.md)).

## Аудиомикшеры и AudioListener [#audio-mixers-and-audiolistener]

У `AudioMixer`, `AudioMixerSnapshot` и `AudioListener` нет привязок. `AudioMixerGroup` встречается только как значение свойства `AudioSource.outputAudioMixerGroup`. Задать это свойство можно, только если источник звука и группа принадлежат собственному контенту скрипта. Звук от `AudioSource`, добавленного скриптом мира во время выполнения, и от источника, создаваемого через `AudioSource.PlayClipAtPoint`, направляется в канал звуковых эффектов мира.

## Корутины и Invoke [#coroutines-and-invoke]

В сборке нет `StartCoroutine`, `Invoke`, `InvokeRepeating`, `Coroutine` и типов `WaitFor*`. Для выполнения действий по времени используйте собственный таймер в `Update` или обновляйте в этом обработчике небольшую машину состояний.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class Blinker : WasmBehaviour
{
    public GameObject lamp;
    public float interval = 0.5f;
    float next;

    void Update()
    {
        if (Time.time < next) return;   // a timer in Update instead of a coroutine or Invoke
        next = Time.time + interval;
        lamp.SetActive(!lamp.activeSelf);
    }
}
```

## Ограничения UnityEngine.Rendering [#most-of-unityenginerendering]

В пространстве имён `UnityEngine.Rendering` привязки есть у девяти типов: `CommandBuffer`, `RenderTargetIdentifier`, `RenderTargetBinding`, `ShaderTagId`, `GlobalKeyword`, `LocalKeyword`, `LocalKeywordSpace`, `SortingGroup` и `SphericalHarmonicsL2`. У `AsyncGPUReadbackRequest`, `GraphicsFence`, `RendererList`, `ScriptableCullingParameters` и типов трассировки лучей привязок нет. Подключать командный буфер к камере можно только из скрипта мира.

## API только для миров [#world-only-apis]

Эти API существуют, но доступны только скриптам миров. В аватарах и предметах вызовы компилируются и ничего не делают.

| Группа | API |
| --- | --- |
| Создание объектов | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()`, `new Material()`, `new Mesh()`, конструкторы текстур рендеринга, все конструкторы текстур, кроме конструктора `Texture2D` с восемью аргументами, `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` |
| Общее состояние | Методы записи свойств `RenderSettings`, `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, методы записи настроек теней в `QualitySettings`, данные и связи NavMesh |
| GPU и прямая отрисовка | `Graphics` (кроме одной перегрузки `DrawMeshInstanced`), `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, конструкторы `RenderParams`, `Camera.Render*`, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels` |
| Настройки источника звука | Методы записи свойств `AudioSource.priority` и `AudioSource.spatialize` (чтение работает и в предметах) |
| Ввод и аватары | `Input`, `AvatarBuilder` |
| ChilloutVR | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` |

Полный список приведён в разделе [Члены, доступные только в мирах](unity-surface.md#world-only-members).

## API, присутствующие в модуле, но недоступные для вызова [#in-the-module-but-not-callable]

Эти имена доступны лишь на одном из двух этапов компиляции скрипта либо доступны на обоих этапах, но не работают в игре.

| API | Поведение в текущей сборке игры |
| --- | --- |
| `CVR.CVRClone` (`Create`, `GetCloneRoot`, `SetPosition` и остальные члены) | Существует в сборке, но отсутствует в Unity, поэтому скрипт с ним не компилируется в Unity. Даже в сборке игра не выполняет ни один из вызовов, а `Create` возвращает объект, за которым нет реальной копии |
| `CVR.CVRCamera`, `CVRPlayerCamera`, `CVRPortableCamera` | Существуют в Unity, но отсутствуют в сборке, поэтому сборка завершается ошибкой. См. [Камеры CVR](cvr-camera.md) |
| `CVR.WasmVM` (`GetThisVM`, `SendMessage`, `SubscribeToMessage` и остальные члены) | Существует в сборке, но отсутствует в Unity. Все члены ничего не делают и возвращают `null` или `0` |
| `CVR.CVRUtils.CrashVM()` | Существует в сборке, но отсутствует в Unity, поэтому помещайте вызов внутрь `#if CVR_SCRIPTING_ENVIRONMENT`. В игре метод работает: останавливает все скрипты текущего мира или данной копии предмета либо аватара на этом клиенте до повторной загрузки контента (см. [Ограничения](../limits.md#what-a-call-that-runs-over-does)) |
| `catch (WasmAccessDeniedException)` | Класс существует в Unity, но под этим именем отсутствует в сборке, поэтому сборка завершается ошибкой. Перехватывайте `Exception` |
| `UnityEngine.PhysicsMaterial` | Сборка завершается ошибкой. Используйте имя из Unity 2022 `PhysicMaterial`, которое работает в мирах и предметах (см. [Имена из Unity 2022](#unity-2022-names)) |
| `Player.SetOriginPosition`, `Player.SetOriginRotation` | Всегда приводят к исключению. Игра записывает в журнал `NotImplementedException`, но скрипт получает исключение с сообщением `The method or operation is not implemented.` (в аватаре ошибку доступа), поэтому перехватывайте `Exception`. Используйте `LocalPlayer.CharacterController.SetPosition` и `SetRotation` |
| `World.GetCurrentWorld`, `World.Name`, `World.ContentId` | Доступны только в скриптах миров, где всегда приводят к тому же исключению о нереализованном методе, поэтому перехватывайте `Exception`. В предмете или аватаре `GetCurrentWorld` возвращает объект, за которым нет реального мира, а `Name` и `ContentId` приводят к `ArgumentNullException` |
| `Networking.GetInstanceOwner()` | Возвращает объект, которому не соответствует реальный игрок, см. [Сетевой обмен](../networking.md) |
| `AudioSource.SetSpatializerFloat` | Ничего не делает во всех типах контента и возвращает `false`. `GetSpatializerFloat` по-прежнему читает значения. Настраивайте пространственное звучание через `spatialBlend`, `spread`, `minDistance` и `maxDistance` |
| `GameObject.AddComponent<T>()` с собственным классом на основе `WasmBehaviour` | Приводит к исключению в мирах и предметах. В режиме Play Mode в Unity вызов работает, поэтому обнаружить ошибку можно только при проверке в игре. Добавьте компонент скрипта на объект в Unity и при необходимости включайте его через `enabled` |
| `[DefaultExecutionOrder]`, `[WasmRuntimeInitializeOnLoadMethod]` | См. [Доступные атрибуты](available-attributes.md) |

## Имена из Unity 2022 [#unity-2022-names]

Модуль WASM для CCK создан на основе Unity 2022 и предоставляет имена из этой версии (`Rigidbody.velocity`, `drag`, `angularDrag`, `Object.GetInstanceID`, `TMP_Text.enableWordWrapping`, `PhysicMaterial`, `OffMeshLink` и другие), тогда как игра работает на Unity 6. Игра перенаправляет обращения по прежним именам к членам Unity 6, поэтому `velocity`, `drag` и `angularDrag` управляют значениями `linearVelocity`, `linearDamping` и `angularDamping`. Эти имена работают в мирах и предметах с обычными правилами доступа к собственному контенту скрипта. Полный список приведён в разделе [Имена из Unity 2022](unity-surface.md#unity-2022-names) страницы о доступном API UnityEngine.

| Ситуация | Поведение |
| --- | --- |
| В коде указано имя из Unity 6, например `Rigidbody.linearVelocity`, `linearDamping`, `angularDamping`, `TMP_Text.textWrappingMode` или `PhysicsMaterial` | Сборка завершается ошибкой. Используйте имя из Unity 2022 |
| `TMP_TextInfo.Clear` или `ClearLineInfo` | Вызов выполняется, но не очищает данные |
| `Object.GetInstanceID` у объекта внешнего контента | Приводит к исключению, поскольку требует доступа к собственному контенту скрипта. Сравнивайте объекты через `==` или используйте `GetHashCode()` |
| Любое из этих имён в скрипте аватара | Приводит к исключению, как и любое обращение к члену с проверкой доступа |
| `Rigidbody2D`, `ArticulationBody`, `AreaEffector2D` или `PointEffector2D` в предмете | Члены существуют, но игра сохраняет эти компоненты только в мирах, поэтому у предмета нет таких компонентов для вызова их членов |

## Привязки с ограничениями [#bound-but-restricted]

Эти вызовы работают с ограничениями. `Object.Destroy` и `DestroyImmediate` требуют, чтобы объект принадлежал собственному контенту скрипта. Вызовы членов объектов внешнего контента позволяют читать данные, но не изменять их. Для ресурса префаба, который находится вне сцены, запрещены все вызовы, включая чтение и `Instantiate`. Для создания копий в мире держите неактивный объект-шаблон в сцене мира и создавайте экземпляры на его основе.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class Spawner : WasmBehaviour
{
    public GameObject template;   // a disabled object in this world's scene, not a prefab asset

    [ExternallyVisible]
    public void SpawnOne()
    {
        GameObject copy = Instantiate(template, transform.position, transform.rotation);
        copy.SetActive(true);
    }
}
```

## ScriptableObject и Gizmos [#scriptableobject-and-gizmos]

Код с `ScriptableObject` компилируется, но у типа нет привязанных членов, поэтому скрипт не может прочитать данные из ресурса ScriptableObject. Храните общие настройки в классах с атрибутом `[Serializable]` и модификатором `partial` либо в отдельном компоненте скрипта с настройками (см. [Сериализация](../serialization.md#your-own-classes-and-structs)). Тип `Gizmos` существует, чтобы код с `OnDrawGizmos` проходил сборку, но в игре ни один вызов `Gizmos` ничего не делает.

## Доступ к файлам, сети и системе [#files-network-and-system-access]

Доступа к файловой системе нет. Код с `System.IO` компилируется, но данные на диск не попадают. Для сохранения данных в мирах используйте [файловое хранилище](../file-storage.md). Сетевой доступ тоже отсутствует, кроме [сетевого обмена](../networking.md) между копиями скрипта. Сокеты и HTTP недоступны. Разрешения мира `HttpApiAllowed` и `HttpAllowedDomains` существуют, но соответствующего API HTTP в текущей сборке игры нет.

`DateTime.UtcNow` и `Stopwatch` используют реальные часы. Случайные данные, которые среда выполнения запрашивает у системы, например для `Guid.NewGuid()`, `RandomNumberGenerator` и начальных значений по умолчанию, поступают от криптографически нестойкого генератора. Не используйте их для создания секретных данных. Для вывода сообщений в журнал игры используйте `Debug.Log`.

| API | Состояние |
| --- | --- |
| `System.Diagnostics.Process` | Запуск процессов недоступен |
| `[DllImport]` | Код компилируется, но вызов метода приводит к `PlatformNotSupportedException` (`Lazy PInvoke resolution is not supported when targeting WebAssembly.`). Вызывать нативный код невозможно |
| `System.Reflection.Emit` | Не поддерживается компилятором, который использует CCK. Обычная рефлексия отключена, пока её не включат в `CCKWasmProjectDescriptor`, что заметно увеличивает размер модуля |
| `System.Threading.Thread`, `Task`, `async` | Код компилируется, но у скрипта всего один поток, поэтому параллельного выполнения нет. Все вызовы Unity и CVR должны выполняться в главном потоке |

## Недоступные события [#events-that-never-run]

Игра никогда не вызывает `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause`, `OnServerInitialized` и `OnConnectedToServer` у компонента `WasmBehaviour`. Доступные события описаны на странице [События](../events.md).

## Решения для типовых задач [#summary]

| Задача | Решение |
| --- | --- |
| Прочитать или записать файл | [Файловое хранилище](../file-storage.md) (в мире, требуется разрешение игрока) |
| Передать данные другим игрокам | [Сетевой обмен](../networking.md) |
| Считывать ввод с клавиатуры, мыши или контроллеров | [CVR Input](cvr-input.md) во всех типах контента, `Input` в мирах |
| Создавать объекты во время выполнения | `Instantiate` с объектом-шаблоном из сцены в мирах. В предметах и аватарах недоступно |
| Выполнить действие с задержкой | Таймер в `Update` |
| Получить идентификатор игрока | `Player.GetUserId()` с разрешением мира `AccessUserIdentity` |
| Загрузить ресурс во время выполнения | Укажите ссылку на ресурс в поле до сборки |
| Выполнить код в другом потоке | Недоступно |

## См. также [#related]

В [каталоге привязок](bindings-surface.mdx) перечислены все доступные привязки. На странице [Доступный API UnityEngine](unity-surface.md) описаны члены, доступные только в мирах, и ограничения, а на странице [Разрешения](../permissions.md) объясняется, почему вызов члена с привязкой всё равно может привести к исключению.
