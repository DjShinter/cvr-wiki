---
title: "Скрипты WASM для предметов"
description: "Доступные и недоступные вызовы WASM для предметов в CVR. Примеры наведения луча по взгляду, считывания нажатий, проверки попаданий, выполнения кода только у владельца и синхронизации состояния."
tags: [wasm, prop, guide, physics, input, camera]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "ed310eb22145"
---

Скрипты предметов используют компоновщик, через который им доступны запросы к подсистеме физики, `Camera.main`, `Player.GetViewPoint()`, `CVR.CVRInput` и `Networking`. При чтении через `UnityEngine.Input` скрипт получает `0` или `false` без ошибки, а события `OnMouse*` игра скриптам не отправляет. Направляйте луч по `Camera.main`, а если основная камера недоступна, используйте `GetViewPoint()`. Нажатия считывайте через `CVRInput.InteractRight` (левая кнопка мыши в режиме без VR) и `CVRInput.GripRight` (правая кнопка мыши). Обрабатывайте ввод только при `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`.

Описанное поведение проверено в текущей сборке игры (ветка public-scripting от 2026-12-08, сборка 27217775, стабильный выпуск 2026.4.0 с поддержкой скриптов) и в CCK 4.0.3-Preview.2-WASM (модуль WASM 0.0.86). Скрипты аватаров используют тот же компоновщик, поэтому вызовы, доступные только в мирах, и у них заменяются заглушками. На аватарах почти ничего из столбца «Работает в предмете» не срабатывает, поскольку в этой сборке игра не задаёт контекст владельца скриптам аватаров. Из-за этого любое обращение с проверкой доступа приводит к исключению. Такая проверка есть у всех членов типов Unity, кроме `Debug.Log*`, `Object.ToString` и `Object.GetHashCode`. Из остальных вызовов на аватарах работают только методы чтения CVR без проверки доступа, `Networking` и `WasmUtils.GetOwnerContext`. Ограничение контекста владельца для аватаров описано на странице [Разрешения и контроль доступа](/wasm/permissions/).

## Заглушки и проверки доступа [#what-does-nothing-means]

Привязки для предметов регистрирует `WasmScripting.BindingManager.BindProp`. Перед запуском модуля `WasmScripting.WasmVM` подставляет заглушку для каждого импорта, которого нет в компоновщике. В зависимости от типа результата заглушка возвращает `0`, `false`, нулевой вектор, пустую строку или дескриптор со значением `0`, если вызов должен вернуть объект. Модуль WASM интерпретирует только дескриптор `-1` как `null`, поэтому полученный из заглушки объект отличается от `null`, а уже первое обращение к нему приводит к ошибке. Сама заглушка не выбрасывает исключений и ничего не пишет в журнал, поэтому у вызова, доступного только в мире, в предмете нет видимого эффекта.

Если привязка есть, но вызов отклонён при проверке доступа, в скрипте возникает `WasmAccessDeniedException`, а хост записывает ошибку в `Player.log`. Подробности приведены на странице [Ошибки компиляции и отладка скриптов WASM](/wasm/errors-and-debugging/).

## Доступность API для предметов [#capability-matrix-for-props]

В таблице к операциям чтения относятся чтение свойств и вызовы методов, которые не меняют объект. Эти операции доступны для любого объекта сцены с областью доступа `Self` или `ExternalContent`. Исключение составляют ресурсы префабов. Менять свойства и вызывать методы, которые изменяют объект, можно только внутри самого предмета (область доступа `Self`). Отметки доступности отдельных членов API приведены в [справочнике типов](/wasm/api/types/).

| Тип | Работает в предмете | Только в мирах (в предмете стоит заглушка) | Привязок нет нигде |
| --- | --- | --- | --- |
| `UnityEngine.Physics` | Все запросы: `Raycast`, `RaycastAll`, `RaycastNonAlloc`, `SphereCast*`, `BoxCast*`, `CapsuleCast*`, `Linecast`, `CheckSphere`, `CheckBox`, `CheckCapsule`, `OverlapSphere`, `OverlapBox`, `OverlapCapsule`, `ClosestPoint`, `ComputePenetration`, `GetIgnoreCollision`, `GetIgnoreLayerCollision`, `BakeMesh`. Для `IgnoreCollision` оба коллайдера должны быть внутри вашего предмета. Чтение `gravity` и других настроек | Запись `Physics.gravity` | `OverlapSphereNonAlloc`, `OverlapBoxNonAlloc`, `OverlapCapsuleNonAlloc`, `IgnoreLayerCollision`, `Simulate`, `SyncTransforms` (их нет в модуле CCK, поэтому код не скомпилируется) |
| `UnityEngine.RaycastHit` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `articulationBody`, `triangleIndex`, `barycentricCoordinate`, `textureCoord`, `textureCoord2`, `lightmapCoord`. Чтение каждого свойства обращается к хосту | | |
| `UnityEngine.Camera` | `Camera.main`, `Camera.current`, `Camera.allCameras`, чтение всех свойств, `ScreenPointToRay`, `ViewportPointToRay`, `WorldToScreenPoint` и другие преобразования. Запись свойств возможна только у камеры внутри вашего предмета | `Render`, `RenderWithShader`, `RenderToCubemap`, `CopyFrom`, командные буферы | `CVR.CVRCamera` (см. [Камеры CVR](/wasm/api/cvr-camera/)) |
| `UnityEngine.Transform`, `GameObject` | Чтение для любого объекта сцены (`position`, `rotation`, `forward`, `parent`, `Find`, `activeSelf`, `GetComponent`). Запись внутри вашего предмета (`position`, `SetActive`, `SetParent`) | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()` | |
| Конструкторы | Значения и вспомогательные объекты: `new MaterialPropertyBlock()`, `new Keyframe(...)`, `new AnimationCurve(...)`, `new Gradient()`, `new NavMeshPath()`. Через импорты для совместимости с Unity 2022 игра также привязывает `new PhysicMaterial(...)` и перегрузку `new Texture2D(...)` с восемью аргументами | `new Material(...)`, `new Mesh()`, остальные перегрузки `new Texture2D(...)`, `new RenderTexture(...)`, `new Texture3D(...)`, `new Cubemap(...)`, `new AnimationClip()`, `new GameObject()`. Заглушка конструктора возвращает объект с дескриптором `0`. Он отличается от null, хотя реального объекта за ним нет | |
| `UnityEngine.Rigidbody` | Чтение свойств любых физических тел в сцене, в том числе `velocity`, `drag` и `angularDrag`. Игра перенаправляет эти обращения к свойствам Unity 6 `linearVelocity`, `linearDamping` и `angularDamping`. Запись свойств и вызов `AddForce` доступны для тел внутри самого предмета | | `linearVelocity`, `linearDamping` и другие имена из Unity 6 отсутствуют в модуле CCK, поэтому код с ними не компилируется |
| `UnityEngine.Animator` | `GetFloat`, `GetBool`, `GetInteger` на любом Animator в сцене. `SetFloat`, `SetBool`, `SetTrigger` на Animator внутри вашего предмета | | |
| `UnityEngine.Input` | | Все члены типа. Возвращают `0`, `false` или пустую строку | |
| `CVR.CVRInput` | Все операции чтения: `InteractRight`, `GripRight`, `Movement`, `Look`, `GetButtonDown`, `WasButtonDown`. См. ограничения на странице [CVR Input](/wasm/api/cvr-input/) | Методы `Set*` меняют только вашу копию | |
| `CVR.Player`, `CVR.LocalPlayer` | `LocalPlayer.PlayerObject`, `GetViewPoint`, `GetVoicePoint`, `GetNetworkId`, `GetUsername`, `GetCurrentHeight`, `GetSpawnedProps`, `LocalPlayer.Respawn`, `LocalPlayer.CharacterController` | | Для `SetOriginPosition` и `SetOriginRotation` привязки есть, но вызовы выбрасывают `NotImplementedException` |
| `CVR.AvatarPoint` | Все десять методов чтения (см. [Функции хоста CVR](/wasm/api/cvr-bindings/#avatarpoint)) | | |
| `CVR.Prop` | `GetCurrentProp`, `GetSpawner`, `GetRootTransform`, `SetCollisionExcludeLayers`. `Destroy` работает только на клиенте игрока, разместившего предмет | | |
| `WasmScripting.Networking` | `SendMessage`, `OnReceiveMessage`, `WillMessageBeDropped`, `NetworkCloggedPercentage`, `Ping` | | |
| События Unity | `Start`, `Update`, `FixedUpdate`, события триггеров и столкновений, `OnInputReady`, события игроков и предметов | | `OnMouseDown`, `OnMouseUp`, `OnMouseEnter` и другие события `OnMouse*` не отправляются (см. [События](/wasm/events/#mouse-events)) |
| `CVR.World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | | Все члены типов | |

Доступны как перегрузка `Physics.Raycast(Ray, out RaycastHit, float, int, QueryTriggerInteraction)`, которая принимает готовый луч, так и варианты, в которых начало и направление луча передаются отдельно. Обычные структуры `Ray` и `RaycastHit` копируются через линейную память. Если запрос принимает `QueryTriggerInteraction` в Unity, его привязка тоже принимает этот параметр и передаёт его без изменений.

## Луч по направлению взгляда игрока [#aim-from-the-players-view]

В скрипте предмета `Camera.main` возвращает основную камеру игры, через которую локальный игрок смотрит на сцену. В режиме без VR игра сама использует `Camera.main` для наведения указателя (`ABI_RC.Core.InteractionSystem.ControllerRay`), и луч вдоль вектора направления камеры проходит через прицел. Поскольку камера находится за пределами предмета, она относится к области доступа `ExternalContent`. Скрипт может прочитать `transform.position` и `transform.forward`, а любая попытка изменить камеру приведёт к исключению.

В качестве запасного варианта используйте `LocalPlayer.PlayerObject.GetViewPoint()`. Этот вызов возвращает Transform точки обзора аватара, дочерний по отношению к кости головы, поэтому направление точки меняется вместе с поворотом кости. Точное совпадение наклона кости с наклоном камеры в режиме без VR пока не подтверждено и зависит от аватара и IK. Если у игрока нет гуманоидного аватара, точка обзора находится на высоте 1,6 м над корневым объектом игрока и направлена вперёд по этому объекту, без наклона. Если луч должен точно проходить через прицел, используйте `Camera.main`.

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

В режиме без VR левая кнопка мыши по умолчанию отвечает за Interact, а правая за Grab (`ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse` использует назначения из `DesktopControls`). Эти действия задают значения `CVRInput.InteractRight` и `CVRInput.GripRight`, а также биты `CVRButton.InteractRight` и `CVRButton.GripRight`. В режиме VR те же поля заполняются по состоянию курка и кнопки хвата правого контроллера. Игра обновляет `CVRInput` во всех виртуальных машинах, включая машины предметов, один раз за кадр ввода.

Определяйте момент нажатия по изменению состояния кнопки между предыдущим и текущим кадрами, как в примере ниже. В текущем модуле CCK обе проверки, `WasPressedThisFrame` и `WasReleasedThisFrame`, возвращают true при любом изменении состояния кнопки, поэтому по ним нельзя отличить нажатие от отпускания (см. [CVR Input](/wasm/api/cvr-input/#caveats-in-module-0086)).

```csharp
bool leftDown  = CVRInput.GetButtonDown(CVRButton.InteractRight);   // held now
bool leftPress = leftDown && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool rightDown = CVRInput.GetButtonDown(CVRButton.GripRight);
```

По `CVRInput` нельзя определить, открыто ли меню и вводит ли игрок текст. Чтобы скрипт игнорировал нажатия, предназначенные для меню, добавьте в предмет компонент `CVRParameterStream` и настройте запись `IsAnyMenuOpen`, `ChatBoxIsTyping` и `GrippedObjectRight` в параметры Animator, а из скрипта считывайте их через `Animator.GetFloat`. Тем же компонентом можно записывать `TriggerRightValue` и `GripRightValue`. Игра берёт их из тех же полей диспетчера ввода, что и `CVRInput.InteractRight` и `CVRInput.GripRight`. Пока не подтверждено, обнуляет ли игра эти значения, когда меню находится в фокусе.

В скрипте предмета вызов `UnityEngine.Input.GetMouseButton` не считывает состояние кнопки. Компоновщик не предоставляет привязок для членов `Input`, поэтому срабатывает заглушка и вызов всегда возвращает `false`.

## Проверка попаданий лучом в скрипте предмета [#raycasting-from-a-prop]

В этом примере ввод обрабатывает только копия предмета на клиенте игрока, который его разместил. Скрипт направляет луч по взгляду игрока и проверяет доступ к каждому объекту, в который попадает луч, прежде чем обращаться к его иерархии.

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

Проверка области доступа учитывает редкие случаи, когда попадание ещё не означает, что к объекту можно обратиться. В текущей сборке игры все существующие объекты сцены, в том числе игроки и внутренние объекты игры с тегом `ABI_INTERNAL_OBJECT`, получают область доступа `ExternalContent` (`WasmScripting.WasmAccessManager.GetWrappedObjectScope`), поэтому их Transform доступен для чтения. Если область доступа дескриптора равна `None`, как у ресурса префаба, ни одна операция чтения не пройдёт проверку. Если коллайдер уничтожен после попадания, следующее обращение к нему приводит к `WasmInvalidHandleException`, а `GetScopeContext` возвращает `None`. Проверка требует одного вызова хоста и позволяет обработать неожиданное попадание без исключения в обработчике ввода. Для записи по-прежнему нужна область доступа `Self`, поэтому перед перемещением объекта, в который попал луч, или изменением его активности проверяйте этот бит.

В перечислении областей доступа игры есть также значение `GameInternal` (4), которое текущая сборка нигде не присваивает. В копии перечисления из модуля CCK это значение отсутствует. Некоторые создатели предметов сообщают об ошибках доступа при обращении к Transform игрока или игрового объекта, в который попал луч. В текущей сборке чтение такой ошибки не вызывает. При ошибке проверьте, изменял ли вызов объект и существовал ли объект к моменту вызова.

## Выполнение кода только у владельца [#owner-only-logic]

Скрипт работает на всех клиентах, которые загрузили предмет. Вызов `WasmUtils.GetOwnerContext()` возвращает `CVRScriptOwnerContext.Self` на клиенте игрока, разместившего предмет, и `Other` на всех остальных. Считывайте ввод, перемещайте предмет и отправляйте сообщения, определяющие общее состояние, только в контексте `Self`. Вызов `Prop.Destroy()` на клиентах с контекстом `Other` игра в любом случае отклоняет. Все проверки перечислены на странице [Разрешения и контроль доступа](/wasm/permissions/).

## Синхронизация состояния для игроков, подключившихся позже [#syncing-state-and-late-joiners]

Встроенная синхронизация предметов идёт отдельно от сетевого обмена скрипта и не расходует его сетевой лимит. По коду игры пока не подтверждено, передаётся ли движение корневого объекта, если его перемещает только скрипт. По наблюдениям создателей, движение передаётся, если в предмете на клиенте разместившего его игрока также работает компонент `CVRParameterStream`. Прежде чем полагаться на такое поведение, проверьте его в экземпляре мира.

Прочие результаты работы скрипта, например выбор, счёт или порядок, остаются на локальном клиенте, пока скрипт не передаст их через `Networking.SendMessage`. Для каждой виртуальной машины предмета отводится 8 КБ/с на постоянный трафик, 32 КБ на всплеск и 256 КБ на очередь. Хост не хранит историю сообщений, поэтому клиент, загрузивший предмет позже, не получит отправленные ранее данные. Как и в примере [Бросок игральной кости](/wasm/examples/prop/dice-roller/), добавьте в `Start` запрос текущего состояния у игрока, разместившего предмет. Этот запрос должна отправлять копия предмета, загруженная позже. Условия, при которых хост отбрасывает сообщения без уведомления, и другие подробности приведены на странице [Сетевой обмен](/wasm/networking/#props).

## Почему вызов не срабатывает и в журнале нет ошибки? [#why-a-call-silently-does-nothing]

Проверяйте причины по порядку.

1. Уточните, доступен ли вызов только в мирах. В этом случае компоновщик для предметов подставляет заглушку (`Input`, запись `Physics.gravity`, `Instantiate`, `new Material(...)`, `FileStorage`).
2. Убедитесь, что игра отправляет нужное событие. Например, события `OnMouse*` она не отправляет.
3. Проверьте, меняет ли вызов свойство объекта за пределами предмета. Такой вызов приводит к исключению, которое можно найти в `Player.log`.
4. Проверьте, не отброшено ли сообщение из-за сетевого лимита. Вызов `Networking.WillMessageBeDropped` позволяет узнать это заранее.
5. Убедитесь, что код выполняется на клиенте владельца. В копии у другого игрока проверка контекста владельца завершает обработку досрочно.

Причины сбоев на этапе сборки приведены на странице [Устранение неполадок](/wasm/troubleshooting/).

## Вычислительные затраты на кадр [#cost-per-frame]

На каждый вызов виртуальная машина предмета получает от 2 до 50 мс из запаса вычислительного времени в 500 мс, который пополняется на 50 мс в секунду (см. [Ограничения](/wasm/limits/)). Любое обращение к члену типа Unity требует вызова хоста, в том числе чтение каждого свойства `RaycastHit`, поэтому прочитайте `hit.point` один раз и сохраните значение в локальной переменной. При каждом вызове `Physics.OverlapSphere`, `OverlapBox` и `OverlapCapsule` выделяется новый массив. Для проверок пересечений нет вариантов NonAlloc, поэтому по возможности запускайте их по таймеру, чтобы не выполнять каждый кадр. Если за кадр нужно обработать много попаданий, доступны привязки `RaycastNonAlloc`, `SphereCastNonAlloc`, `BoxCastNonAlloc` и `CapsuleCastNonAlloc`.

Кешируйте `Camera.main`, `LocalPlayer.PlayerObject` и точку обзора, обновляя ссылки каждые одну или две секунды, поскольку при переключении между режимом без VR и режимом VR основная камера может смениться. Подробная модель затрат описана на странице [Производительность](/wasm/performance/).

## См. также [#related]

На странице [Примеры для контекста предмета](/wasm/examples/prop/) разобраны подходящие и неподходящие для предметов приёмы. В [каталоге привязок](/wasm/api/bindings-surface/) можно найти любой член API, а на странице [Создание скриптов с помощью ИИ](/wasm/ai-assisted-authoring/) есть инструкция для помощников по написанию кода.
