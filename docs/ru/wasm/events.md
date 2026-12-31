---
title: События
description: Все события скриптов WASM в ChilloutVR, их сигнатуры, условия срабатывания, клиенты и типы контента, в которых они доступны, а также несрабатывающие события Unity и порядок выполнения.
tags: [wasm, events]
source: "WasmScripting.Enums.ScriptEvent (Assembly-CSharp.dll)"
sourceHash: "e9b3b6bbe564"
---

Скрипт получает событие, если в нём есть метод с именем и сигнатурой этого события, подобно тому, как Unity вызывает `Update` у `MonoBehaviour`. На этой странице перечислены все события, которые отправляет игра, условия их срабатывания и события Unity, которые компилируются, но в ChilloutVR никогда не выполняются.

## Получение событий скриптом [#how-your-script-receives-events]

Объявите метод экземпляра с точным именем и параметрами из таблиц ниже. Он может быть `private`. Модификатор `override` приводит к ошибке компиляции. Метод с правильным именем, но другими типами параметров тоже компилируется, однако при вызове во время выполнения в журнале появляется ошибка, поэтому копируйте сигнатуры без изменений.

Обработчики событий можно разместить в общем базовом классе нескольких скриптов. В нём объявляйте их как `protected`, поскольку при сборке нельзя обратиться к методу базового класса с модификатором `private` и возникает ошибка `CS0122`.

События не передаются по сети. Каждый клиент вызывает их для своей копии контента. В таблицах указано, на каких клиентах срабатывает каждое событие. Если не указано иное, все события срабатывают в скриптах миров, предметов и аватаров, но в скриптах аватаров из обработчиков недоступна большая часть API (см. [Скрипты аватаров](permissions.md#avatar-scripts)). Игра пропускает события, для которых ни в одном скрипте контента нет обработчика. Есть одно исключение: пока включён хотя бы один скрипт контента, игра обращается к его модулю для вызова `Update`, `LateUpdate`, `FixedUpdate` и трёх событий `Post` независимо от наличия обработчиков.

## События жизненного цикла [#lifecycle-events]

| Событие | Сигнатура | Условия срабатывания |
| --- | --- | --- |
| `Awake` | `void Awake()` | Один раз, когда объект впервые становится активным. Все скрипты контента уже получили значения из окна Inspector. |
| `OnEnable` | `void OnEnable()` | Каждый раз при включении компонента на активном объекте. |
| `Start` | `void Start()` | Один раз перед первым вызовом `Update` включённого скрипта. |
| `OnDisable` | `void OnDisable()` | При каждом отключении компонента или его объекта, а также перед `OnDestroy`. |
| `OnDestroy` | `void OnDestroy()` | При уничтожении объекта или удалении контента. |
| `OnAfterDeserialize` | `void OnAfterDeserialize()` | В игре один раз при загрузке, сразу после применения значений из окна Inspector и перед `Awake`. |
| `OnBeforeSerialize` | `void OnBeforeSerialize()` | В редакторе Unity при сборке, непосредственно перед сохранением значений из окна Inspector. В игре никогда не срабатывает. |

На странице [Жизненный цикл скрипта](runtime-lifecycle.md) описан полный порядок событий, включая удаление контента. На странице [Сериализация](serialization.md#running-code-around-serialization) приведён пример для обоих событий сериализации.

## Покадровые события [#frame-events]

| Событие | Сигнатура | Условия срабатывания |
| --- | --- | --- |
| `Update` | `void Update()` | Один раз за кадр. |
| `LateUpdate` | `void LateUpdate()` | Один раз за кадр после анимации. |
| `FixedUpdate` | `void FixedUpdate()` | На каждом шаге физики (от нуля до нескольких раз за кадр). Длительность шага зависит от настройки частоты кадров игрока или частоты обновления гарнитуры, поэтому считывайте `Time.fixedDeltaTime`. |
| `PostUpdate` | `void PostUpdate()` | После того как игра и все остальные скрипты завершили `Update`. |
| `PostLateUpdate` | `void PostLateUpdate()` | После `LateUpdate`, когда игра уже рассчитала позы всех игроков для текущего кадра. Здесь можно считывать итоговые позиции костей и точек обзора. |
| `PostFixedUpdate` | `void PostFixedUpdate()` | После каждого шага физики, когда завершены все вызовы `FixedUpdate`. |
| `OnInputReady` | `void OnInputReady()` | Один раз за кадр, когда игра получила данные ввода. Считывайте здесь `CVRInput`. Заданные здесь переопределения применяются только из скриптов мира (см. [CVR Input](api/cvr-input.md)). |

Покадровые события получают все включённые скрипты на активных объектах каждого клиента.

## События физики [#physics-events]

Unity отправляет эти события скриптам на игровом объекте с коллайдером или на игровом объекте с `Rigidbody`, к которому относится коллайдер. Как и в Unity, события получают даже отключённые скрипты.

| Событие | Сигнатура | Срабатывание в текущей сборке игры |
| --- | --- | --- |
| `OnTriggerEnter` | `void OnTriggerEnter(Collider other)` | Да, для коллайдеров, не принадлежащих игрокам или предметам. |
| `OnTriggerStay` | `void OnTriggerStay(Collider other)` | Да, для тех же коллайдеров на каждом шаге физики, пока они находятся внутри триггера. |
| `OnTriggerExit` | `void OnTriggerExit(Collider other)` | Да, для тех же коллайдеров. |
| `OnCollisionEnter` | `void OnCollisionEnter(Collision collision)` | Да, для коллайдеров, не принадлежащих игрокам или предметам. |
| `OnCollisionStay` | `void OnCollisionStay(Collision collision)` | Да, для тех же коллайдеров. |
| `OnCollisionExit` | `void OnCollisionExit(Collision collision)` | Да, для тех же коллайдеров. |
| `OnTriggerEnter2D`, `OnTriggerStay2D`, `OnTriggerExit2D` | `void OnTriggerEnter2D(Collider2D other)`, остальные по той же схеме | Никогда. |
| `OnCollisionEnter2D`, `OnCollisionStay2D`, `OnCollisionExit2D` | `void OnCollisionEnter2D(Collision2D collision)`, остальные по той же схеме | Никогда. |
| `OnControllerColliderHit` | `void OnControllerColliderHit(ControllerColliderHit hit)` | Никогда. |
| `OnJointBreak` | `void OnJointBreak(float breakForce)` | Никогда. |
| `OnJointBreak2D` | `void OnJointBreak2D(Joint2D brokenJoint)` | Никогда. |
| `OnParticleTrigger` | `void OnParticleTrigger()` | Никогда. |
| `OnParticleCollision` | `void OnParticleCollision(GameObject other)` | Никогда. |

При контакте с коллайдером игрока или любым коллайдером внутри предмета игра отправляет соответствующие [события игроков](#player-events) или [события предметов](#prop-events), описанные ниже. В этом случае `OnTriggerEnter` и `OnCollisionEnter` не срабатывают.

## События рендеринга [#rendering-events]

| Событие | Сигнатура | Срабатывание в текущей сборке игры |
| --- | --- | --- |
| `OnBecameVisible` | `void OnBecameVisible()` | Да, на объекте с компонентом рендеринга, когда объект попадает в поле зрения любой камеры. |
| `OnBecameInvisible` | `void OnBecameInvisible()` | Да, когда объект перестаёт быть видимым для всех камер. |
| `OnWillRenderObject` | `void OnWillRenderObject()` | Да, для каждой камеры перед отрисовкой объекта. |
| `OnRenderObject` | `void OnRenderObject()` | Да, после отрисовки сцены камерой. |
| `OnPreCull`, `OnPreRender`, `OnPostRender` | `void OnPreCull()`, остальные по той же схеме | Никогда. |
| `OnRenderImage` | `void OnRenderImage(RenderTexture src, RenderTexture dst)` | Никогда. |

События рендеринга выполняются для каждой камеры отдельно, а за один кадр сцену могут отрисовать несколько камер (например, камеры зеркал и переносная камера). Поэтому сводите объём работы в этих обработчиках к минимуму.

## События анимации, звука и Transform [#animation-audio-and-transform-events]

| Событие | Сигнатура | Срабатывание в текущей сборке игры |
| --- | --- | --- |
| `OnAnimatorMove` | `void OnAnimatorMove()` | Да, на объекте с компонентом `Animator`. Как и в Unity, в этом случае Animator перестаёт самостоятельно применять корневое движение. |
| `OnAnimatorIK` | `void OnAnimatorIK(int layerIndex)` | Никогда. |
| `OnAudioFilterRead` | `void OnAudioFilterRead(float[] data, int channels)` | Никогда. |
| `OnTransformChildrenChanged` | `void OnTransformChildrenChanged()` | Никогда. |
| `OnTransformParentChanged` | `void OnTransformParentChanged()` | Никогда. |

## События мыши [#mouse-events]

Обработчики `OnMouseEnter`, `OnMouseOver`, `OnMouseExit`, `OnMouseDown`, `OnMouseUp`, `OnMouseUpAsButton` и `OnMouseDrag` компилируются, но никогда не срабатывают ни для одного типа контента, как в режиме без VR, так и в режиме VR. Для реакции на нажатия используйте кнопку интерфейса `Button` или CVR Interactable, вызывающие метод скрипта (см. [Вызов скриптов из событий Unity](unity-events-rewiring.md)), либо считывайте `CVRInput` и самостоятельно проверяйте попадание лучом (см. [Руководство по скриптам для предметов](prop-scripting.md#raycasting-from-a-prop)).

## События игроков [#player-events]

| Событие | Сигнатура | Условия срабатывания |
| --- | --- | --- |
| `OnPlayerJoined` | `void OnPlayerJoined(Player player)` | На каждом клиенте при подключении игрока к экземпляру мира. Скрипт мира получает событие также для локального игрока и для всех игроков, которые уже находились в экземпляре мира, поскольку клиент загружает мир перед подключением к экземпляру. Скрипт предмета или аватара получает его только для игроков, подключившихся после загрузки контента. Получите остальных через `Player.GetAllPlayers()` в `Start` и пропустите игроков, которые уже учтены. |
| `OnPlayerLeft` | `void OnPlayerLeft(Player player)` | На каждом клиенте при выходе игрока, а также для локального игрока при отключении его клиента от экземпляра мира. |
| `OnPlayerRespawned` | `void OnPlayerRespawned(Player player)` | На каждом клиенте при возрождении любого игрока. |
| `OnPlayerTriggerEnter` | `void OnPlayerTriggerEnter(Player player)` | Когда коллайдер игрока входит в триггер на том же игровом объекте, что и скрипт, на каждом клиенте, где Unity обнаруживает это. |
| `OnPlayerTriggerStay` | `void OnPlayerTriggerStay(Player player)` | На каждом шаге физики, пока игрок находится внутри. Скрипт также должен определять `OnTriggerStay(Collider)`, хотя бы в виде пустого метода, иначе событие никогда не сработает. |
| `OnPlayerTriggerExit` | `void OnPlayerTriggerExit(Player player)` | Когда игрок покидает триггер. |
| `OnPlayerCollisionEnter` | `void OnPlayerCollisionEnter(Player player)` | Когда коллайдер игрока сталкивается с коллайдером на игровом объекте скрипта. |
| `OnPlayerCollisionStay` | `void OnPlayerCollisionStay(Player player)` | Пока сохраняется контакт. Скрипт также должен определять `OnCollisionStay(Collision)`. |
| `OnPlayerCollisionExit` | `void OnPlayerCollisionExit(Player player)` | При прекращении контакта. |

Первые три события получает каждый включённый скрипт с соответствующими обработчиками. События триггеров и столкновений получает только скрипт на игровом объекте, с которым произошёл контакт, причём по событию нельзя определить, какой именно его коллайдер участвовал в контакте. Если зоны нужно различать, размещайте каждую на отдельном игровом объекте. К моменту обращения к полученному `Player` игрок уже может покинуть экземпляр мира, поэтому начинайте обработчик с `if (player == null) return;`.

## События предметов [#prop-events]

| Событие | Сигнатура | Условия срабатывания |
| --- | --- | --- |
| `OnPropSpawned` | `void OnPropSpawned(Prop prop)` | На каждом клиенте, когда завершается размещение любого предмета в экземпляре мира. |
| `OnPropDespawned` | `void OnPropDespawned(Prop prop)` | На каждом клиенте при удалении любого предмета. |
| `OnPropTriggerEnter` | `void OnPropTriggerEnter(Prop prop, Collider other)` | Когда коллайдер внутри предмета входит в триггер на игровом объекте скрипта. Параметр `other` содержит коллайдер предмета. |
| `OnPropTriggerStay` | `void OnPropTriggerStay(Prop prop, Collider other)` | Пока коллайдер находится внутри. Скрипт также должен определять `OnTriggerStay(Collider)`. |
| `OnPropTriggerExit` | `void OnPropTriggerExit(Prop prop, Collider other)` | Когда коллайдер покидает триггер. |
| `OnPropCollisionEnter` | `void OnPropCollisionEnter(Prop prop, Collision collision)` | Когда коллайдер внутри предмета сталкивается с коллайдером на игровом объекте скрипта. |
| `OnPropCollisionStay` | `void OnPropCollisionStay(Prop prop, Collision collision)` | Пока сохраняется контакт. Скрипт также должен определять `OnCollisionStay(Collision)`. |
| `OnPropCollisionExit` | `void OnPropCollisionExit(Prop prop, Collision collision)` | При прекращении контакта. |

Пример скрипта триггера для мира или предмета, который обрабатывает события игроков, предметов и всех остальных объектов:

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

// Put this on the GameObject that has the trigger collider.
public partial class TriggerZone : WasmBehaviour
{
    void OnPlayerTriggerEnter(Player player)
    {
        if (player == null) return;   // the player may already be gone
        Debug.Log("[Zone] player entered: " + player.GetNetworkId());
    }

    void OnPlayerTriggerExit(Player player)
    {
        if (player == null) return;
        Debug.Log("[Zone] player left: " + player.GetNetworkId());
    }

    void OnPropTriggerEnter(Prop prop, Collider other)
    {
        Debug.Log("[Zone] prop " + prop.GetName() + " entered with " + other.name);
    }

    // Only colliders that belong to neither a player nor a prop arrive here.
    void OnTriggerEnter(Collider other)
    {
        Debug.Log("[Zone] collider entered: " + other.name);
    }

    // Needed as well when you use OnPlayerTriggerStay or OnPropTriggerStay.
    void OnTriggerStay(Collider other) { }

    void OnPlayerTriggerStay(Player player) { }
}
```

## События порталов [#portal-events]

| Событие | Сигнатура | Условия срабатывания |
| --- | --- | --- |
| `OnPortalCreated` | `void OnPortalCreated(Portal portal)` | На каждом клиенте при появлении портала в экземпляре мира. |
| `OnPortalDestroyed` | `void OnPortalDestroyed(Portal portal)` | На каждом клиенте при закрытии портала. |

## Владелец экземпляра мира и сетевые сообщения [#instance-owner-and-network-messages]

| Событие | Сигнатура | Условия срабатывания |
| --- | --- | --- |
| `OnInstanceOwnerChange` | `void OnInstanceOwnerChange(Player newOwner)` | На каждом клиенте, когда игровой сервер сообщает о смене владельца экземпляра мира. |

Не используйте `OnInstanceOwnerChange` или `Networking.GetInstanceOwner()` для выбора управляющего клиента. В текущей сборке игры `GetInstanceOwner()` не возвращает действительного игрока, а событие сообщает только о тех изменениях, которые объявляет игровой сервер, поэтому скрипт может так и не узнать, кто владелец. Рабочая схема описана на странице [Сетевой обмен](networking.md#authority-patterns).

Для сетевых сообщений нет отдельного метода обработки событий. Подпишитесь на `Networking.OnReceiveMessage` самостоятельно и отмените подписку при уничтожении скрипта:

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

public partial class NetListener : WasmBehaviour
{
    void Start()
    {
        Networking.OnReceiveMessage += HandleMessage;
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= HandleMessage;
    }

    private void HandleMessage(Player sender, Span<byte> message)
    {
        BufferReader reader = new BufferReader(message);
        reader.Read(out int value);
        Debug.Log("[Net] " + sender.GetNetworkId() + " sent " + value);
    }
}
```

Делегат вызывается для каждого сообщения, полученного контентом, независимо от того, включён ли подписанный скрипт. На странице [Сетевой обмен](networking.md) описаны отправка сообщений, ограничения и работа с игроками, подключившимися позже.

## Событие изменения разрешений мира [#world-permissions-event]

| Событие | Сигнатура | Условия срабатывания |
| --- | --- | --- |
| `OnWorldPermissionsChanged` | `void OnWorldPermissionsChanged()` или `void OnWorldPermissionsChanged(WorldPermissions permissions)` | В скриптах мира. Один раз при загрузке мира с сохранёнными настройками игрока и при каждом применении новых настроек. В текущей сборке игры событие получает также локальная копия аватара у игрока, который его использует. Предметы и копии аватара у других игроков никогда его не получают (см. [Разрешения мира](world-permissions.md#props-and-avatars)). |

Событие `OnWorldPermissionsChanged` получают все скрипты мира, даже отключённые. Модуль не перехватывает исключения, возникающие в этом событии. Исключение прерывает вызов, а в журнале появляется `TrapException`, поэтому перехватывайте исключения внутри обработчика. На странице [Разрешения мира](world-permissions.md) описаны запрос разрешений и его поля.

```csharp
using UnityEngine;
using WasmScripting;

public partial class PermissionsWatcher : WasmBehaviour
{
    void Start()
    {
        WorldPermissions.Request(new WorldPermissions { FileStorageApiAllowed = true });
    }

    // Also allowed without the parameter: void OnWorldPermissionsChanged()
    void OnWorldPermissionsChanged(WorldPermissions permissions)
    {
        Debug.Log("[Perms] file storage allowed: " + permissions.FileStorageApiAllowed);
    }
}
```

## События, которые никогда не выполняются [#events-that-never-run]

Методы `OnServerInitialized()`, `OnConnectedToServer()`, `OnGUI()`, `OnApplicationQuit()`, `OnApplicationFocus(bool)` и `OnApplicationPause(bool)` в `WasmBehaviour` пустые, поэтому объявление этих методов ничего не меняет. Обработчики редактора, например `OnValidate`, `Reset` и `OnDrawGizmos`, выполняются на компоненте в редакторе Unity, где скрипт работает как обычный компонент, но в игре никогда не вызываются.

## Порядок выполнения [#execution-order]

Атрибут `[DefaultExecutionOrder]` компилируется, но в текущем CCK не действует. При сборке всем скриптам назначается одинаковый порядок выполнения, поэтому нельзя полагаться на очерёдность вызова скриптов в рамках одного события. Это касается покадровых событий, событий `Post`, `OnInputReady`, `OnInstanceOwnerChange` и событий игроков, предметов и порталов, которые получают все скрипты, а также `Awake`, `OnEnable`, `Start`, `OnDisable`, `OnDestroy` и событий триггеров и столкновений, которые Unity вызывает для каждого объекта отдельно. Порядок работы скриптов относительно систем самой игры и другого контента тоже не задан. Если один скрипт должен выполняться раньше другого, вызовите второй из первого или перенесите вторую часть работы в событие `Post`, которое срабатывает после завершения соответствующей фазы во всех скриптах. В этом примере для мира или предмета управляющий скрипт сам вызывает подчинённые:

```csharp
using UnityEngine;
using WasmScripting;

// For a world or prop. The manager calls its followers itself, so they always
// run after it, whatever order the game sends Update in.
public partial class OrderedManager : WasmBehaviour
{
    public Follower[] followers;   // drag the objects with a Follower here
    public static int Tick;

    void Update()
    {
        Tick++;
        foreach (Follower follower in followers)
        {
            if (follower != null) follower.Step();
        }
    }
}
```

```csharp
using UnityEngine;
using WasmScripting;

// Has no Update of its own: OrderedManager calls Step once per frame.
public partial class Follower : WasmBehaviour
{
    public int lastTick;

    public void Step()
    {
        lastTick = OrderedManager.Tick;
    }
}
```

Если в скрипте при обработке одного из общих событий возникает исключение, которое он не перехватывает, остальные скрипты, до которых ещё не дошла очередь, пропускают это событие в текущем кадре (см. [Выполнение скриптов](architecture.md#when-your-script-throws)).

## Вызов методов скрипта из событий Unity [#calling-your-methods-from-unity-events]

В мире или предмете компоненты интерфейса `Button`, `Toggle`, `Slider` или CVR Interactable могут вызывать метод скрипта, если назначить его в окне Inspector. Метод должен быть `public`, иметь атрибут `[ExternallyVisible]` и принимать либо ни одного аргумента, либо один аргумент типа `int`, `float`, `string`, `bool` или `UnityEngine.Object`. События анимации не могут вызывать его напрямую. На странице [Вызов скриптов из событий Unity](unity-events-rewiring.md) описана настройка и проверки на случай, если вызов ничего не делает.

## См. также [#related]

На странице [Жизненный цикл скрипта](runtime-lifecycle.md) события расположены в порядке от загрузки до удаления контента, на странице [Доступ скрипта к объектам](permissions.md) объясняется, почему вызов внутри обработчика может привести к исключению, а на странице [Производительность](performance.md) описано, как снизить затраты на обработку покадровых событий.
