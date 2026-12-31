---
title: "Скрипты WASM для предметов"
description: "Доступные и недоступные вызовы WASM для предметов в CVR, принадлежность предмета владельцу и работа остальных копий скрипта, поведение при уходе игрока, разместившего предмет, и примеры наведения, считывания нажатий, проверки попаданий лучом и синхронизации."
tags: [wasm, prop, guide, physics, input, camera]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "d621a0ccf0ca"
---

Скрипт предмета выполняется на каждом клиенте, где загружен предмет и разрешено выполнение его скриптов (по умолчанию у игрока, разместившего предмет, и его друзей). Ему доступны запросы к подсистеме физики, `Camera.main`, точка обзора игрока, `CVRInput` и `Networking`. Скрипт может изменять объекты внутри собственного предмета. Больше всего затруднений обычно вызывает ввод: чтение через `UnityEngine.Input` возвращает `0` или `false` без ошибки, а события `OnMouse*` игра скриптам не отправляет. Для наведения используйте `Camera.main`, а при её отсутствии `GetViewPoint()`. Считывайте нажатия через `CVRInput.InteractRight` (левая кнопка мыши в режиме без VR) и `CVRInput.GripRight` (правая кнопка мыши). Обрабатывайте ввод только в копии скрипта на клиенте игрока, разместившего предмет.

Всё описанное на этой странице проверено в текущей сборке игры (public-scripting от 2026-12-31, сборка 27800895) и CCK 4.0.3-Preview.2-WASM (модуль WASM 0.0.86). Скриптам аватаров доступен тот же набор вызовов, что и предметам, но в текущей сборке игры у них нет владельца. Поэтому в аватаре почти каждый вызов Unity выбрасывает исключение (работают только `Debug.Log*`, `Object.ToString` и `Object.GetHashCode`), а из остальных вызовов выполняются только методы чтения CVR, `Networking` и `WasmUtils.GetOwnerContext` (см. [Доступ скриптов к объектам](/wasm/permissions/)).

## Владелец предмета [#who-owns-a-prop]

`WasmUtils.GetOwnerContext()` позволяет каждой копии скрипта определить, на каком клиенте она выполняется.

| Копия | `GetOwnerContext()` | Доступные операции |
| --- | --- | --- |
| На клиенте игрока, разместившего предмет | `CVRScriptOwnerContext.Self` | Все перечисленные ниже операции, включая вызовы, доступные только владельцу, например `Prop.Destroy()`. |
| На любом другом клиенте | `CVRScriptOwnerContext.Other` | Те же операции чтения и записи в собственной копии предмета. При вызовах, доступных только владельцу, возникает ошибка `requires Self owner context, this script runs as Other`. |

Каждая копия выполняет `Start`, `Update` и остальные обработчики, а также может перемещать объекты собственной копии предмета, включать и выключать их. Изменения остаются на этом клиенте, если их не передаёт встроенная синхронизация предметов или скрипт через `Networking`. Поэтому считывайте ввод, изменяйте общее состояние и отправляйте сообщения, определяющие это состояние, только в копии скрипта на клиенте игрока, разместившего предмет. Остальные копии должны применять полученные от него данные. `Prop.GetCurrentProp().GetSpawner()` возвращает разместившего предмет игрока в виде `Player`. С ним остальные копии сравнивают отправителя сообщения.

Владелец определяется при загрузке копии и остаётся неизменным всё время её работы. Это важно при уходе игрока, разместившего предмет.

## Уход игрока, разместившего предмет [#when-the-spawner-leaves]

Игра удаляет предметы игрока по указанию сервера. Если после его ухода предмет всё ещё находится в мире, оставшиеся копии продолжают выполняться в контексте `Other`. Ни одна копия не становится владельцем, код с проверкой владельца перестаёт выполняться на всех клиентах, а `GetSpawner()` возвращает игрока, который при сравнении равен `null`. Копии по-прежнему получают событие `OnPlayerLeft` для игрока, разместившего предмет. В его обработчике можно остановить работу предмета или скрыть элементы управления, которые больше ничего не делают.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class SpawnerLeft : WasmBehaviour
{
    Player spawner;

    void Start()
    {
        spawner = Prop.GetCurrentProp().GetSpawner();
    }

    public void OnPlayerLeft(Player player)
    {
        if (spawner != null && player == spawner)
            Debug.Log("[MyProp] the spawner left, so no copy can change this prop any more");
    }
}
```

## Доступность API для предметов [#what-works-in-a-prop]

К операциям чтения относятся чтение свойств и вызовы методов, которые ничего не изменяют. Они доступны для всех объектов сцены, кроме ресурсов префабов. К операциям записи относятся запись свойств и вызовы методов, изменяющих объект. Они доступны только для объектов собственного предмета, а при обращении к любым другим объектам возникает исключение. Вызов, доступный только в мирах, компилируется и загружается в предмете, но ничего не делает. Он возвращает `0`, `false`, пустое значение или объект, который отличается от `null`, но уже при первом использовании приводит к ошибке. Сам вызов не выбрасывает исключение и не пишет ничего в журнал. Отметки доступности отдельных членов API приведены на страницах соответствующих типов в [справочнике типов](/wasm/api/types/).

| Тип | Работает в предмете | Только в мирах (в предмете ничего не делает) | Недоступно |
| --- | --- | --- | --- |
| `UnityEngine.Physics` | Все запросы: `Raycast`, `RaycastAll`, `RaycastNonAlloc`, `SphereCast*`, `BoxCast*`, `CapsuleCast*`, `Linecast`, `CheckSphere`, `CheckBox`, `CheckCapsule`, `OverlapSphere`, `OverlapBox`, `OverlapCapsule`, `ClosestPoint`, `ComputePenetration`, `GetIgnoreCollision`, `GetIgnoreLayerCollision`, `BakeMesh`. Для `IgnoreCollision` оба коллайдера должны находиться внутри собственного предмета. Чтение `gravity` и других настроек | Запись `Physics.gravity` | `OverlapSphereNonAlloc`, `OverlapBoxNonAlloc`, `OverlapCapsuleNonAlloc`, `IgnoreLayerCollision`, `Simulate`, `SyncTransforms` (их нет в модуле CCK, поэтому сборка не компилируется) |
| `UnityEngine.RaycastHit` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `articulationBody`, `triangleIndex`, `barycentricCoordinate`, `textureCoord`, `textureCoord2`, `lightmapCoord`. Чтение каждого свойства требует отдельного обращения к игре | | |
| `UnityEngine.Camera` | `Camera.main`, `Camera.current`, `Camera.allCameras`, чтение всех свойств, `ScreenPointToRay`, `ViewportPointToRay`, `WorldToScreenPoint` и другие преобразования. Запись свойств только для камеры внутри собственного предмета | `Render`, `RenderWithShader`, `RenderToCubemap`, `CopyFrom`, командные буферы | `CVR.CVRCamera` (см. [Камеры CVR](/wasm/api/cvr-camera/)) |
| `UnityEngine.Transform`, `GameObject` | Чтение данных любого объекта сцены (`position`, `rotation`, `forward`, `parent`, `Find`, `activeSelf`, `GetComponent`). Запись внутри собственного предмета (`position`, `SetActive`, `SetParent`) | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()` | |
| Конструкторы | Значения и вспомогательные объекты: `new MaterialPropertyBlock()`, `new Keyframe(...)`, `new AnimationCurve(...)`, `new Gradient()`, `new NavMeshPath()`, а также `new PhysicMaterial(...)` и один конструктор текстуры, `new Texture2D(int width, int height, TextureFormat textureFormat, int mipCount, bool linear, bool createUninitialized, bool ignoreMipmapLimit, string mipmapLimitGroupName)` (передавайте `false` для `createUninitialized`, поскольку игра не разрешает создавать неинициализированные текстуры) | `new Material(...)`, `new Mesh()`, все остальные перегрузки `new Texture2D(...)`, `new RenderTexture(...)`, `new Texture3D(...)`, `new Cubemap(...)`, `new AnimationClip()`, `new GameObject()`. Они возвращают объект, который отличается от `null`, хотя реального объекта за ним нет | |
| `UnityEngine.Rigidbody` | Чтение свойств любого физического тела в сцене, включая `velocity`, `drag` и `angularDrag`, которые игра сопоставляет со свойствами Unity 6 `linearVelocity`, `linearDamping` и `angularDamping`. Запись свойств и вызов `AddForce` для тел внутри собственного предмета | | `linearVelocity`, `linearDamping` и другие имена из Unity 6 (их нет в модуле CCK, поэтому сборка не компилируется) |
| `UnityEngine.Animator` | `GetFloat`, `GetBool`, `GetInteger` для любого Animator в сцене. `SetFloat`, `SetBool`, `SetTrigger` для Animator внутри собственного предмета | | |
| `UnityEngine.AudioSource` | `Play`, `Stop`, `PlayOneShot`, `PlayClipAtPoint`, чтение всех свойств и запись таких свойств, как `volume`, `pitch`, `spatialBlend` и `spread`, для источников звука внутри собственного предмета | Запись `priority` и `spatialize`. Чтение обоих свойств работает | `SetSpatializerFloat` (везде возвращает `false`) |
| `UnityEngine.Input` | | Все члены типа. Возвращают `0`, `false` или пустую строку | |
| `CVR.CVRInput` | Все операции чтения: `InteractRight`, `GripRight`, `Movement`, `Look`, `GetButtonDown`, `WasButtonDown`. См. ограничения на странице [CVR Input](/wasm/api/cvr-input/) | Методы `Set*` изменяют только собственную копию | |
| `CVR.Player`, `CVR.LocalPlayer` | `LocalPlayer.PlayerObject`, `GetViewPoint`, `GetVoicePoint`, `GetNetworkId`, `GetUsername`, `GetCurrentHeight`, `GetSpawnedProps`, `LocalPlayer.Respawn`, `LocalPlayer.CharacterController` | | `SetOriginPosition` и `SetOriginRotation` выбрасывают `NotImplementedException` |
| `CVR.AvatarPoint` | Все десять методов чтения (см. [API CVR](/wasm/api/cvr-bindings/#avatarpoint)) | | |
| `CVR.Prop` | `GetCurrentProp`, `GetSpawner`, `GetRootTransform`, `SetCollisionExcludeLayers`. `Destroy` доступен только на клиенте игрока, разместившего предмет | | |
| `CVR.Networking` | `SendMessage`, `OnReceiveMessage`, `WillMessageBeDropped`, `NetworkCloggedPercentage`, `Ping` | | |
| События Unity | `Start`, `Update`, `FixedUpdate`, события триггеров и столкновений, `OnInputReady`, события игроков и предметов | | `OnMouseDown`, `OnMouseUp`, `OnMouseEnter` и остальные события `OnMouse*` никогда не отправляются (см. [События](/wasm/events/#mouse-events)) |
| `CVR.World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | | Все члены типов (см. [Разрешения мира](world-permissions.md#props-and-avatars)) | |

Перегрузки, принимающие луч, тоже работают. Доступны как `Physics.Raycast(Ray, out RaycastHit, float, int, QueryTriggerInteraction)`, так и варианты с отдельными параметрами начала и направления луча. Любой запрос, который принимает `QueryTriggerInteraction` в Unity, принимает его и здесь и передаёт без изменений.

`Player.GetUserId()` не включён в таблицу, поскольку результат зависит от мира. Метод возвращает настоящие идентификаторы пользователей, только если текущему миру разрешён доступ к ним, а в остальных случаях возвращает идентификатор, состоящий из нулей.

## Луч по направлению взгляда игрока [#aim-from-the-players-view]

В предмете `Camera.main` возвращает основную камеру игры, через которую локальный игрок смотрит на сцену. Игра использует её для наведения указателя в режиме без VR, и в этом режиме луч вдоль вектора направления камеры проходит через прицел. Камера находится за пределами предмета, поэтому можно читать `transform.position` и `transform.forward`, но запись любых её свойств приводит к исключению.

В качестве запасного варианта используется `LocalPlayer.PlayerObject.GetViewPoint()`. Это точка на кости головы в позиции обзора аватара, поэтому её вектор направления поворачивается вместе с костью головы. Если у игрока нет гуманоидного аватара, используется точка на высоте 1,6 м над корневым объектом игрока, направленная вперёд по корневому объекту без вертикального наклона. Когда направление луча должно совпадать с прицелом, используйте `Camera.main`.

```csharp
bool GetAim(out Vector3 origin, out Vector3 forward)
{
    Camera cam = Camera.main;
    if (cam != null)
    {
        Transform t = cam.transform;
        origin = t.position;
        forward = t.forward;
        return true;
    }
    Player me = LocalPlayer.PlayerObject;
    AvatarPoint view = me != null ? me.GetViewPoint() : null;
    if (view != null)
    {
        origin = view.GetPointPosition();
        forward = view.GetPointForward();
        return true;
    }
    origin = forward = Vector3.zero;
    return false;
}
```

## Считывание нажатий в режимах без VR и VR [#read-clicks-on-desktop-and-in-vr]

В режиме без VR по умолчанию левой кнопке мыши назначено действие Interact, а правой Grab. Эти действия задают значения `CVRInput.InteractRight` и `CVRInput.GripRight`, а также соответствующие биты `CVRButton.InteractRight` и `CVRButton.GripRight`. В режиме VR те же поля получают значения от курка и кнопки хвата правого контроллера. Каждый скрипт, в том числе скрипт предмета, получает актуальные значения `CVRInput` один раз за кадр ввода.

Определяйте момент нажатия самостоятельно, сравнивая текущий кадр с предыдущим. В текущем модуле CCK методы `WasPressedThisFrame` и `WasReleasedThisFrame` оба возвращают true при любом изменении, поэтому с их помощью нельзя различить нажатие и отпускание (см. [CVR Input](/wasm/api/cvr-input/#caveats-in-module-0086)).

```csharp
bool leftDown  = CVRInput.GetButtonDown(CVRButton.InteractRight);   // held now
bool leftPress = leftDown && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool rightDown = CVRInput.GetButtonDown(CVRButton.GripRight);
```

У `CVRInput` нет флагов открытого меню или ввода текста пользователем. Если требуется игнорировать нажатия в меню, добавьте в предмет `CVRParameterStream`, который записывает параметры `IsAnyMenuOpen`, `ChatBoxIsTyping` и `GrippedObjectRight` в Animator, и считывайте их скриптом через `Animator.GetFloat`. Тот же поток параметров может записывать `TriggerRightValue` и `GripRightValue`, получаемые из того же ввода, что и `CVRInput.InteractRight` и `CVRInput.GripRight`. Игра не сбрасывает эти значения при открытом меню, поэтому нажатие в меню также поступает в `CVRInput.InteractRight`.

`UnityEngine.Input.GetMouseButton` в предмете ничего не делает и всегда возвращает `false`.

## Проверка попаданий лучом в скрипте предмета [#raycasting-from-a-prop]

Этот пример объединяет предыдущие приёмы. Ввод обрабатывается только в копии скрипта на клиенте игрока, разместившего предмет, луч направляется по взгляду, а каждое попадание проверяется перед обходом иерархии объектов.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class ClickPicker : WasmBehaviour
{
    public float range = 300f;
    private bool _isOwner;
    private bool _wasDown;

    void Start()
    {
        _isOwner = WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self;
    }

    void Update()
    {
        if (!_isOwner) return;
        bool down = CVRInput.GetButtonDown(CVRButton.InteractRight);
        if (down && !_wasDown) Pick();
        _wasDown = down;
    }

    void Pick()
    {
        if (!GetAim(out Vector3 origin, out Vector3 forward)) return;
        if (!Physics.Raycast(origin, forward, out RaycastHit hit, range, -1, QueryTriggerInteraction.Ignore))
            return;
        Collider c = hit.collider;
        if (!Readable(c)) return;
        bool mine = (WasmUtils.GetScopeContext(c) & CVRScriptScopeContext.Self) != 0;
        Debug.Log("[ClickPicker] hit " + c.gameObject.name + " at " + hit.point + (mine ? " (this prop)" : ""));
    }

    static bool Readable(UnityEngine.Object o)
    {
        if (o == null) return false;
        CVRScriptScopeContext s = WasmUtils.GetScopeContext(o);
        return (s & (CVRScriptScopeContext.Self | CVRScriptScopeContext.ExternalContent)) != 0;
    }

    // GetAim from "Aim from the player's view" above
}
```

Указывайте полное имя `UnityEngine.Object`, как в примере. При сборке CCK добавляет в каждый скрипт `using System;` и несколько других пространств имён, поэтому само по себе имя `Object` неоднозначно и приводит к ошибке компиляции.

Проверка области доступа нужна для особых случаев. В текущей сборке игры каждый существующий объект сцены, включая игроков и собственные объекты игры, имеет область доступа `ExternalContent`, поэтому данные его Transform можно читать. У ресурса префаба область доступа `None`, и при любой операции чтения возникает исключение. Если коллайдер уничтожен после попадания лучом, `GetScopeContext` всё ещё возвращает прежнюю область доступа, а при следующем обращении к коллайдеру возникает исключение (в журнале указано `NullReferenceException`). Для уничтоженного объекта сравнение `o == null` даёт true, поэтому `Readable` начинает с этой проверки. Проверка области доступа требует одного вызова и предотвращает исключение посреди обработки ввода при попадании лучом в неожиданный объект. Для записи по-прежнему требуется `Self`, поэтому проверяйте соответствующий бит перед перемещением, включением или выключением объекта, в который попал луч.

Некоторые авторы предметов сообщают об ошибках доступа при обращении к Transform игрока или игрового объекта, в который попал луч. В текущей сборке игры при чтении такие ошибки не возникают. Если ошибка всё же появилась, проверьте, не была ли это операция записи. Если объект уничтожен после попадания лучом, возникает `NullReferenceException`.

## Синхронизация состояния и игроки, подключившиеся позже [#syncing-state-and-late-joiners]

Встроенная синхронизация предметов работает независимо от сетевого обмена скриптов и не расходует ресурсы скрипта. Прежде чем полагаться на неё для передачи перемещений из скрипта, проверьте её работу на двух клиентах. Если другие игроки должны видеть положение предмета, можно также самостоятельно отправлять координаты через `Networking`.

Любое другое состояние, определяемое скриптом (выбор, счёт, порядок), остаётся на одном клиенте до отправки через `Networking.SendMessage`. У каждого размещённого предмета собственный лимит: 8 КБ/с постоянно, 32 КБ на всплеск трафика и очередь в 256 КБ. Сообщения получают только копии одного и того же размещённого предмета. Ранее отправленные сообщения не воспроизводятся повторно. Клиент, который загружает предмет позже, не получает ничего из ранее отправленного. Поэтому в `Start` новой копии запрашивайте текущее состояние у игрока, разместившего предмет, а в его копии принимайте запросы и отправляйте ответ отправителю. На странице [Сетевой обмен](networking.md#late-joiners) есть полный пример для предмета, а в примере [Предмет: бросок игральной кости](/wasm/examples/prop/dice-roller/) тот же приём используется в более крупном скрипте.

## Почему вызов не срабатывает и в журнале нет ошибки? [#why-a-call-silently-does-nothing]

Проверьте возможные причины в следующем порядке.

1. Убедитесь, что вызов доступен для предметов. Если он доступен только в мирах, то в предмете ничего не делает (`Input`, запись `Physics.gravity`, запись `AudioSource.priority` и `spatialize`, `Instantiate`, `new Material(...)`, `FileStorage`). Некоторые вызовы вообще недоступны в игре (`AudioSource.SetSpatializerFloat`).
2. Проверьте, отправляется ли событие (например, события `OnMouse*` не отправляются).
3. Проверьте, не пытается ли скрипт записать свойство объекта за пределами предмета. При этом возникает исключение, поэтому посмотрите в `Player.log`.
4. Проверьте, не было ли сообщение отброшено из-за сетевых ограничений (`Networking.WillMessageBeDropped` позволяет узнать это заранее).
5. Проверьте, не завершает ли проверка владельца выполнение кода раньше времени на данной копии, и не ушёл ли игрок, разместивший предмет, после чего ни одна копия не считается владельцем.

Причины ошибок при сборке описаны на странице [Устранение неполадок](/wasm/troubleshooting/).

## Вычислительные затраты на кадр [#cost-per-frame]

Скрипту предмета отводится от 2 до 50 мс на вызов из запаса в 500 мс, который пополняется со скоростью 50 мс в секунду (см. [Ограничения](/wasm/limits/)). Каждое обращение к члену API Unity представляет собой вызов игры, включая чтение любого свойства `RaycastHit`, поэтому считывайте `hit.point` один раз в локальную переменную. `Physics.OverlapSphere`, `OverlapBox` и `OverlapCapsule` выделяют память под новый массив при каждом вызове, а варианты NonAlloc здесь недоступны. По возможности выполняйте эти запросы по таймеру вместо каждого кадра. Если нужно получать сведения о множестве попаданий за кадр, можно использовать `RaycastNonAlloc`, `SphereCastNonAlloc`, `BoxCastNonAlloc` и `CapsuleCastNonAlloc`.

Кешируйте `Camera.main`, `LocalPlayer.PlayerObject` и точку обзора, но обновляйте их раз в одну или две секунды, поскольку при переключении игрока между режимами без VR и VR основная камера может смениться. Подробнее на странице [Производительность](/wasm/performance/).

## Тестирование скрипта предмета [#testing-a-prop-script]

В тестовом режиме CCK в редакторе каждый скрипт выполняется от имени владельца. `GetOwnerContext()` там всегда возвращает `Self`, поэтому код остальных копий не выполняется. Проверяйте эти части в игре с загруженным предметом и вторым клиентом под другой учётной записью в том же экземпляре мира. Добавьте эту учётную запись в друзья или установите на ней фильтр Scripts для предметов в положение Show, поскольку при настройке по умолчанию у незнакомого игрока копии скрипта предмета нет.

1. Разместите предмет на первом клиенте и проверьте, что копия второго клиента применяет изменения от игрока, разместившего предмет.
2. Разместите предмет до подключения второго клиента и проверьте, что загруженная позже копия запрашивает состояние и получает его.
3. Если предмет обрабатывает уход разместившего его игрока, выйдите из мира этим игроком, пока на втором клиенте предмет ещё загружен.

Записывайте результат `WasmUtils.GetOwnerContext()` в журнал в `Start` с меткой, чтобы в `Player.log` каждого клиента было видно, какая это копия.

## См. также [#related]

На странице [Примеры скриптов для предметов](/wasm/examples/prop/) приведены рекомендуемые и ошибочные приёмы с примерами. В [каталоге привязок](/wasm/api/bindings-surface/) можно найти любой член API. На странице [Сетевой обмен](networking.md) описана передача сообщений между копиями, а на странице [Создание скриптов с помощью ИИ](/wasm/ai-assisted-authoring/) приведены инструкции для помощников по написанию кода.
