---
title: "Скрипты для предметов"
description: "Какие вызовы доступны скриптам WASM для предметов в CVR. Как направлять луч по взгляду игрока, считывать нажатия, проверять попадания лучом, выполнять код только у владельца и синхронизировать состояние."
tags: [wasm, prop, guide, physics, input, camera]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "3d8b09ce8629"
---

Скрипты предметов используют компоновщик для предметов, который предоставляет физические запросы, `Camera.main`, `Player.GetViewPoint()`, `CVR.CVRInput` и `Networking`. С вводом легко запутаться. При чтении через `UnityEngine.Input` вы получите `0` или `false` без ошибки, а события `OnMouse*` игра скриптам не отправляет. Чтобы направить луч, используйте `Camera.main`, а если камера недоступна, вызовите `GetViewPoint()`. Нажатия считывайте через `CVRInput.InteractRight` (левая кнопка мыши в режиме без VR) и `CVRInput.GripRight` (правая кнопка мыши). Обрабатывайте ввод только при `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`.

Поведение на этой странице проверено в текущей сборке игры (ветка public-scripting от 2026-11-28, сборка 27001621) и в CCK 4.0.3-Preview.2-WASM (модуль WASM 0.0.86). Скрипты аватаров используют тот же компоновщик, поэтому колонка с вызовами только для миров относится и к ним. При этом почти ничего из колонки «Работает в предмете» на аватаре не сработает. В текущей сборке игры у скрипта аватара нет контекста владельца, и любой член типа с проверкой доступа выбрасывает исключение. Это касается всех членов типов Unity, кроме `Debug.Log*`, `Object.ToString` и `Object.GetHashCode`. На аватарах из привязок работают только методы чтения CVR без проверки доступа, `Networking` и `WasmUtils.GetOwnerContext` (см. ограничение контекста владельца для аватаров на странице [Разрешения и контроль доступа](/wasm/permissions/)).

## Что значит «ничего не происходит»

`WasmScripting.BindingManager.BindProp` регистрирует привязки для предметов. До запуска модуля `WasmScripting.WasmVM` подставляет заглушку для каждого импорта, которого нет в компоновщике для предметов. Заглушка возвращает нулевое значение: `0`, `false`, нулевой вектор, пустую строку или дескриптор со значением `0`, если вызов должен вернуть объект. В модуле WASM только дескриптор `-1` считается значением `null`. Поэтому объект из заглушки отличается от `null`, но первая же попытка с ним поработать закончится ошибкой. Сама заглушка не выбрасывает исключения и ничего не пишет в журнал. Именно поэтому кажется, что вызов, доступный только в мире, в предмете ничего не сделал.

Если привязка есть, но вызов не проходит проверку доступа, скрипт получает `WasmAccessDeniedException`, а хост записывает ошибку в `Player.log` (см. [Ошибки компиляции и отладка](/wasm/errors-and-debugging/)).

## Доступные вызовы для предметов

Чтение в таблице означает чтение свойств и вызов методов, которые ничего не меняют. Они работают с любым объектом в сцене, кроме ресурсов префабов (допустимые области доступа `Self` и `ExternalContent`). Запись означает изменение свойств и вызов методов, которые меняют объект. Они работают только с объектами внутри вашего предмета (область доступа `Self`). Ограничения отдельных членов типов отмечены на страницах этих типов в [справочнике типов](/wasm/api/types/).

| Тип | Работает в предмете | Только в мирах (в предмете стоит заглушка) | Привязок нет нигде |
| --- | --- | --- | --- |
| `UnityEngine.Physics` | Все запросы: `Raycast`, `RaycastAll`, `RaycastNonAlloc`, `SphereCast*`, `BoxCast*`, `CapsuleCast*`, `Linecast`, `CheckSphere`, `CheckBox`, `CheckCapsule`, `OverlapSphere`, `OverlapBox`, `OverlapCapsule`, `ClosestPoint`, `ComputePenetration`, `GetIgnoreCollision`, `GetIgnoreLayerCollision`, `BakeMesh`. Для `IgnoreCollision` оба коллайдера должны быть внутри вашего предмета. Чтение `gravity` и других настроек | Запись `Physics.gravity` | `OverlapSphereNonAlloc`, `OverlapBoxNonAlloc`, `OverlapCapsuleNonAlloc`, `IgnoreLayerCollision`, `Simulate`, `SyncTransforms` (их нет в модуле CCK, поэтому код не скомпилируется) |
| `UnityEngine.RaycastHit` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `articulationBody`, `triangleIndex`, `barycentricCoordinate`, `textureCoord`, `textureCoord2`, `lightmapCoord`. Чтение каждого свойства обращается к хосту | | |
| `UnityEngine.Camera` | `Camera.main`, `Camera.current`, `Camera.allCameras`, чтение всех свойств, `ScreenPointToRay`, `ViewportPointToRay`, `WorldToScreenPoint` и другие преобразования. Запись свойств возможна только у камеры внутри вашего предмета | `Render`, `RenderWithShader`, `RenderToCubemap`, `CopyFrom`, командные буферы | `CVR.CVRCamera` (см. [Камеры CVR](/wasm/api/cvr-camera/)) |
| `UnityEngine.Transform`, `GameObject` | Чтение для любого объекта сцены (`position`, `rotation`, `forward`, `parent`, `Find`, `activeSelf`, `GetComponent`). Запись внутри вашего предмета (`position`, `SetActive`, `SetParent`) | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()` | |
| Конструкторы | Значения и вспомогательные объекты: `new MaterialPropertyBlock()`, `new Keyframe(...)`, `new AnimationCurve(...)`, `new Gradient()`, `new NavMeshPath()` | `new Material(...)`, `new Mesh()`, все варианты `new Texture2D(...)`, `new PhysicMaterial(...)` (привязка удалена совсем), `new RenderTexture(...)`, `new Texture3D(...)`, `new Cubemap(...)`, `new AnimationClip()`, `new GameObject()`. Заглушка конструктора возвращает объект с дескриптором `0`. Он отличается от null, хотя реального объекта за ним нет | |
| `UnityEngine.Animator` | `GetFloat`, `GetBool`, `GetInteger` на любом Animator в сцене. `SetFloat`, `SetBool`, `SetTrigger` на Animator внутри вашего предмета | | |
| `UnityEngine.Input` | | Все члены типа. Возвращают `0`, `false` или пустую строку | |
| `CVR.CVRInput` | Все операции чтения: `InteractRight`, `GripRight`, `Movement`, `Look`, `GetButtonDown`, `WasButtonDown`. См. ограничения на странице [CVR Input](/wasm/api/cvr-input/) | Методы `Set*` меняют только вашу копию | |
| `CVR.Player`, `CVR.LocalPlayer` | `LocalPlayer.PlayerObject`, `GetViewPoint`, `GetVoicePoint`, `GetNetworkId`, `GetUsername`, `GetCurrentHeight`, `GetSpawnedProps`, `LocalPlayer.Respawn`, `LocalPlayer.CharacterController` | | Для `SetOriginPosition` и `SetOriginRotation` привязки есть, но вызовы выбрасывают `NotImplementedException` |
| `CVR.AvatarPoint` | Все десять методов чтения (см. [Функции хоста CVR](/wasm/api/cvr-bindings/#avatarpoint)) | | |
| `CVR.Prop` | `GetCurrentProp`, `GetSpawner`, `GetRootTransform`, `SetCollisionExcludeLayers`. `Destroy` работает только на клиенте игрока, разместившего предмет | | |
| `WasmScripting.Networking` | `SendMessage`, `OnReceiveMessage`, `WillMessageBeDropped`, `NetworkCloggedPercentage`, `Ping` | | |
| События Unity | `Start`, `Update`, `FixedUpdate`, события триггеров и столкновений, `OnInputReady`, события игроков и предметов | | `OnMouseDown`, `OnMouseUp`, `OnMouseEnter` и другие события `OnMouse*` не отправляются (см. [События](/wasm/events/#mouse-events)) |
| `CVR.World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | | Все члены типов | |

Перегрузки с лучом тоже работают. Есть и `Physics.Raycast(Ray, out RaycastHit, float, int, QueryTriggerInteraction)`, и варианты, которые принимают начало и направление луча по отдельности. `Ray` и `RaycastHit` представляют собой обычные структуры, которые копируются через линейную память. Все запросы, которые в Unity принимают `QueryTriggerInteraction`, здесь тоже принимают этот параметр и передают его без изменений.

## Как направить луч по взгляду игрока

В предметах `Camera.main` возвращает основную камеру игры, которая показывает вид локального игрока. Игра сама использует `Camera.main`, чтобы направлять указатель в режиме без VR (`ABI_RC.Core.InteractionSystem.ControllerRay`). В этом режиме вектор направления камеры проходит через прицел. Камера находится вне вашего предмета, поэтому её область доступа `ExternalContent`. Из неё можно прочитать `transform.position` и `transform.forward`, но попытка что-либо изменить выбросит исключение.

Запасной вариант, `LocalPlayer.PlayerObject.GetViewPoint()`, возвращает точку обзора аватара. Её Transform привязан к кости головы, поэтому вектор направления поворачивается вместе с костью. Совпадение наклона кости головы с наклоном камеры в режиме без VR зависит от аватара и IK. Точное совпадение не подтверждено. Для аватара без гуманоидного рига точка обзора находится на высоте 1,6 м над корневым объектом игрока и смотрит вперёд по направлению корневого объекта без наклона. Если луч должен точно проходить через прицел, используйте `Camera.main`.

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

## Как считывать нажатия в режиме без VR и в VR

В режиме без VR левая кнопка мыши по умолчанию назначена на действие Interact, а правая на Grab (`ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse` с действиями из `DesktopControls`). Они задают значения `CVRInput.InteractRight` и `CVRInput.GripRight`, а также одноимённые биты `CVRButton.InteractRight` и `CVRButton.GripRight`. В VR в эти же поля попадают данные с курка и кнопки хвата правого контроллера. `CVRInput` записывается во все виртуальные машины, в том числе у предметов, один раз за кадр ввода.

Чтобы определить момент нажатия, сравните текущий кадр с предыдущим. В текущем модуле CCK и `WasPressedThisFrame`, и `WasReleasedThisFrame` возвращают true при любом изменении состояния кнопки, поэтому по ним нельзя отличить нажатие от отпускания (см. [CVR Input](/wasm/api/cvr-input/#caveats-in-module-0086)).

```csharp
bool leftDown  = CVRInput.GetButtonDown(CVRButton.InteractRight);   // held now
bool leftPress = leftDown && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool rightDown = CVRInput.GetButtonDown(CVRButton.GripRight);
```

В `CVRInput` нет флагов открытого меню или ввода текста. Если нужно пропускать нажатия, предназначенные для меню, добавьте внутрь предмета `CVRParameterStream`, который записывает `IsAnyMenuOpen`, `ChatBoxIsTyping` и `GrippedObjectRight` в Animator, а в скрипте считывайте их через `Animator.GetFloat`. Тот же поток параметров может записывать `TriggerRightValue` и `GripRightValue`. Игра берёт их из тех же полей диспетчера ввода, что и `CVRInput.InteractRight` и `CVRInput.GripRight`. Пока не подтверждено, обнуляет ли игра эти значения, когда меню в фокусе.

В предмете `UnityEngine.Input.GetMouseButton` ничего не делает. У компоновщика для предметов нет привязок для членов `Input`, поэтому метод всегда возвращает `false`.

## Проверка попаданий лучом из предмета

В этом примере ввод обрабатывает только копия предмета у игрока, который его разместил. Луч идёт по направлению взгляда, а скрипт проверяет каждое попадание, прежде чем обращаться к иерархии объектов.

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

    static bool Readable(Object o)
    {
        if (o == null) return false;
        CVRScriptScopeContext s = WasmUtils.GetScopeContext(o);
        return (s & (CVRScriptScopeContext.Self | CVRScriptScopeContext.ExternalContent)) != 0;
    }

    // GetAim from "Aim from the player's view" above
}
```

Проверка области доступа нужна для редких случаев. В текущей сборке игры каждый существующий объект сцены, включая игроков и внутренние объекты игры с тегом `ABI_INTERNAL_OBJECT`, получает область доступа `ExternalContent` (`WasmScripting.WasmAccessManager.GetWrappedObjectScope`). Поэтому его Transform можно читать. Дескриптор с областью доступа `None` (ресурс префаба) не проходит ни одну проверку доступа при чтении. Если коллайдер уничтожен после попадания, следующий вызов на нём выбрасывает `WasmInvalidHandleException`, а `GetScopeContext` возвращает `None`. Проверка стоит одного вызова хоста и позволяет обработать неожиданное попадание без исключения посреди обработки ввода. Для записи по-прежнему нужна область доступа `Self`. Проверьте этот бит, прежде чем перемещать объект попадания или переключать его активность.

В перечислении областей доступа игры также объявлено значение `GameInternal` (4). Текущая сборка игры нигде его не присваивает, а в копии перечисления в модуле CCK оно не объявлено. Некоторые создатели предметов сообщают об ошибках доступа при обращении к Transform игрока или игрового объекта, в который попал луч. В текущей сборке игры чтение такой ошибки не вызывает. Если она у вас появилась, проверьте, не пытался ли вызов изменить объект и не был ли объект к тому времени уничтожен.

## Логика только для владельца

Скрипт предмета работает на каждом клиенте, где загружен этот предмет. `WasmUtils.GetOwnerContext()` возвращает `CVRScriptOwnerContext.Self` на клиенте игрока, разместившего предмет, и `Other` на остальных клиентах. Считывайте ввод, перемещайте предмет и отправляйте сообщения, задающие общее состояние, только в контексте `Self`. Вызов `Prop.Destroy()` в любом случае отклоняется на клиентах с контекстом `Other`. Полный список проверок приведён на странице [Разрешения и контроль доступа](/wasm/permissions/).

## Синхронизация состояния для игроков, подключившихся позже

Встроенная синхронизация предметов в игре работает отдельно от сетевого обмена скрипта и не расходует его лимит. По коду пока не подтверждено, передаёт ли она движение корневого объекта, если его перемещает только ваш скрипт. Создатели сообщают, что это работает, если на клиенте игрока, разместившего предмет, в нём также работает `CVRParameterStream`. Проверьте это в экземпляре мира, прежде чем на это полагаться.

Другие решения скрипта, например выбор, счёт или порядок, остаются локальными, пока вы не отправите их через `Networking.SendMessage`. У каждой виртуальной машины предмета свой лимит: 8 КБ/с на постоянный трафик, до 32 КБ на всплеск и 256 КБ на очередь. Хост не хранит историю, поэтому клиент, который загрузит предмет позже, не получит прежние сообщения. Пусть эта копия в `Start` запрашивает текущее состояние у игрока, разместившего предмет, как в примере [Предмет: бросок игральной кости](/wasm/examples/prop/dice-roller/). Подробности и условия, при которых сообщения отбрасываются без уведомления, описаны в разделе [Сетевой обмен](/wasm/networking/#props).

## Почему вызов ничего не делает и не выдаёт ошибки

Проверьте возможные причины по порядку.

1. Вызов доступен только в мирах, поэтому компоновщик для предметов подставляет заглушку (`Input`, запись `Physics.gravity`, `Instantiate`, `new Material(...)`, `FileStorage`).
2. Игра вообще не отправляет это событие (`OnMouse*`).
3. Вы пытаетесь записать свойство объекта вне вашего предмета. В этом случае вызов выбрасывает исключение. Проверьте `Player.log`.
4. Сообщение отброшено из-за сетевого лимита (`Networking.WillMessageBeDropped` позволяет проверить это заранее).
5. Код запущен на копии у зрителя и досрочно выходит после проверки контекста владельца.

Причины ошибок при сборке описаны в разделе [Устранение неполадок](/wasm/troubleshooting/).

## Затраты на кадр

Виртуальная машина предмета получает от 2 до 50 мс на вызов из запаса в 500 мс, который пополняется на 50 мс каждую секунду (см. [Ограничения](/wasm/limits/)). Обращение к любому члену типа Unity, включая чтение каждого свойства `RaycastHit`, требует вызова хоста. Если точка попадания нужна несколько раз, прочитайте `hit.point` один раз и сохраните в локальной переменной. `Physics.OverlapSphere`, `OverlapBox` и `OverlapCapsule` при каждом вызове выделяют новый массив. Вариантов NonAlloc для проверки пересечений нет. По возможности запускайте такие проверки по таймеру. Если нужно получать много попаданий за кадр, доступны привязки `RaycastNonAlloc`, `SphereCastNonAlloc`, `BoxCastNonAlloc` и `CapsuleCastNonAlloc`.

Кешируйте `Camera.main`, `LocalPlayer.PlayerObject` и точку обзора, но обновляйте эти ссылки раз в одну-две секунды. Основная камера может смениться, когда игрок переключается между режимами с VR и без VR. Подробнее о затратах на вызовы см. в разделе [Производительность](/wasm/performance/).

## См. также

В разделе [Примеры для контекста предмета](/wasm/examples/prop/) на примерах показано, какие операции подходят для предметов и каких следует избегать. В [каталоге привязок](/wasm/api/bindings-surface/) можно найти любой член типа. В разделе [Создание скриптов с помощью ИИ](/wasm/ai-assisted-authoring/) есть инструкция для помощников по написанию кода.
