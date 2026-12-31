---
title: Доступ скриптов к объектам
description: Какие объекты скрипт WASM в ChilloutVR может читать и изменять в мирах, предметах и аватарах, какой вызов доступен только владельцу, какое исключение и сообщение в журнале возникают при отказе в доступе и какие ограничения действуют для аватаров в текущей сборке игры.
tags: [wasm, permissions, security]
source: "WasmScripting.WasmAccessManager (Assembly-CSharp.dll)"
sourceHash: "ec116a278d1e"
---

Скрипт может читать данные большинства объектов, на которые удалось получить ссылку, но изменять можно только объекты собственного контента. Один вызов, `Prop.Destroy()`, доступен только на клиенте владельца контента. На этой странице описано, что считается собственным контентом скрипта в мире, предмете и аватаре, что происходит при отказе в доступе и как учитывать ограничения в коде.

Эти правила действуют независимо от [разрешений мира](world-permissions.md), когда игрок разрешает миру пользоваться файловым хранилищем, своим идентификатором пользователя или веб-запросами.

## Основные правила [#the-rules-at-a-glance]

| | Скрипт мира | Скрипт предмета | Скрипт аватара (текущая сборка игры) |
| --- | --- | --- | --- |
| Доступный API | Весь | Без создания объектов, глобальных настроек, ввода и служб мира (см. [Вызовы, доступные только скриптам миров](architecture.md#what-only-world-scripts-can-call)) | Как у предмета |
| Объекты, которые можно изменять | Все объекты сцены мира | Собственные объекты предмета | Ни одного |
| Объекты, данные которых можно читать | Все доступные по ссылке, кроме ресурсов префабов | Те же | Только через методы чтения CVR без проверки доступа |
| `Prop.Destroy()`, единственный вызов, доступный только владельцу | Разрешён на каждом клиенте | Только на клиенте игрока, разместившего предмет | Никогда |
| `WasmUtils.GetOwnerContext()` | `Any` | `Self` у игрока, разместившего предмет, `Other` на остальных клиентах | `None` |

## Собственный контент скрипта [#what-counts-as-your-own-content]

Для скрипта мира собственным контентом считаются все объекты сцены мира. Игроки, их аватары, предметы, порталы и объекты, которые игра создаёт для своих меню и систем, не входят в сцену мира, даже находясь в нём. Поэтому скрипт мира может читать их данные, но не изменять их.

Для скрипта предмета собственный контент включает объект с компонентом CVR Spawnable и все объекты ниже него в иерархии. Мир, другие предметы, игроки и аватары находятся за его пределами.

Ресурсы, назначенные полям в Inspector, например материалы, меши, текстуры и аудиоклипы, также считаются собственными. Ресурс префаба из проекта не относится ни к чьему контенту: любой вызов с проверкой доступа завершается отказом, поэтому его нельзя прочитать или скопировать через `Instantiate`. Поместите объект, который нужно копировать, в сцену или предмет (его можно оставить неактивным) и укажите ссылку на него. Копии, созданные через `Instantiate`, принадлежат тому же контенту, что и оригинал.

Игра определяет принадлежность объекта при первом получении ссылки на него скриптом. В дальнейшем результат не меняется, даже если у объекта сменится родитель. `WasmUtils.GetScopeContext(obj)` возвращает `CVRScriptScopeContext.Self` для собственных объектов, `ExternalContent` для всех остальных доступных по ссылке и `None` для ресурсов префабов.

## Чтение и изменение объектов [#reading-and-changing]

Большинство операций чтения свойств объектов Unity, например `transform.position`, `renderer.enabled` или `light.color`, доступны как для собственных объектов, так и для всех остальных объектов, на которые можно получить ссылку. Запись свойств и вызовы методов, изменяющих объекты, например запись `transform.position`, вызовы `SetActive`, `Destroy` или `AudioSource.Play`, доступны только для собственных объектов. У отдельных членов API другие правила, указанные на соответствующих страницах [справочника типов](/wasm/api/types/).

Большинство методов чтения CVR (`Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal`, чтение свойств `LocalPlayer.CharacterController`) и вызовы `Networking` обходятся без проверки доступа. Некоторые вызовы CVR принимают любую цель независимо от её принадлежности. `LocalPlayer.Respawn()`, методы перемещения `LocalPlayer.CharacterController`, `Portal.SetPosition` и `SetRotation`, а также методы работы со слоями столкновений у `Avatar` и `Prop` доступны скриптам миров и предметов на каждом клиенте. Скрипт предмета выполняется на каждом клиенте, где загружен предмет и разрешено выполнение его скриптов (по умолчанию у игрока, разместившего предмет, и его друзей). Вызов `LocalPlayer.CharacterController.MoveTo(...)` без дополнительных проверок в предмете перемещает локального игрока на каждом таком клиенте. Выполняйте подобные вызовы только на нужном клиенте, например в обработчике нажатия кнопки, который срабатывает только у нажавшего её игрока, или после проверки `WasmUtils.GetOwnerContext()`.

## Отказ в доступе [#when-a-call-is-refused]

При отказе в доступе возникает исключение. Сначала игра записывает сообщение в журнал.

```text
Transform_set_position_1 threw WasmAccessDeniedException, dispatching to the wasm module to handle.
```

Затем исключение передаётся в скрипт. В текущей сборке игры это `WasmScripting.WasmRemoteException` (вместо `WasmAccessDeniedException`), поэтому перехватывайте `Exception` и читайте его сообщение. В нём указано имя вызова и правило, из-за которого он был отклонён.

| Сообщение | Значение |
| --- | --- |
| `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` | Скрипт попытался изменить объект за пределами собственного контента. |
| `Transform_get_position_1 requires Self or ExternalContent scope, the target object is None.` | Объект представляет собой ресурс префаба, доступ к которому запрещён. |
| `Prop_fn_Destroy_1 requires Self owner context, this script runs as Other.` | Вызов доступен только на клиенте владельца, в данном случае игрока, разместившего предмет. |
| `Transform_get_position_1 requires Any owner context, this script runs as None.` | Скрипт аватара столкнулся с проверкой доступа (см. ниже). |

Первое слово каждого сообщения содержит внутреннее имя вызванного члена API, а число в конце позволяет различить перегрузки. `Transform_set_position_1` соответствует записи свойства `transform.position`, `Transform_get_position_1` его чтению, а `Prop_fn_Destroy_1` вызову `Prop.Destroy()`.

Если исключение не перехвачено, оставшаяся часть обработчика события пропускается, а модуль повторно записывает исключение в журнал как ошибку (см. [Выполнение скриптов](architecture.md#when-your-script-throws)). Игроки ничего не видят.

Если вызов недоступен для данного типа контента, например `FileStorage.WriteFile` или запись `RenderSettings.fog` в предмете, поведение другое. Исключения и сообщения в журнале нет, вызов ничего не делает, а если у него есть возвращаемое значение, оно будет значением по умолчанию. Перед такими вызовами проверяйте тип контента, поскольку проверка результата после вызова не поможет.

## Скрипты аватаров [#avatar-scripts]

В текущей сборке игры скрипт аватара выполняется вообще без владельца на всех клиентах, включая клиента игрока, использующего аватар. Ни одна проверка доступа не допускает этого контекста, поэтому все члены API с такой проверкой выбрасывают исключение. Это почти все члены API Unity, включая чтение свойств вроде `transform.position` и `Time.deltaTime`, а также `Player.GetUsername()`. При чтении возникает ошибка `... requires Any owner context, this script runs as None.`, а при изменении собственных объектов аватара возникает ошибка `... requires Self scope, the target object is ExternalContent.`, поскольку даже объекты аватара не считаются собственным контентом скрипта. В тестовом режиме CCK в редакторе это ограничение не воспроизводится, поэтому скрипт аватара может работать там и выдавать ошибки в игре.

По-прежнему работают `Debug.Log` и аналогичные методы, `Object.ToString` и `Object.GetHashCode`, методы чтения CVR без проверки доступа (`Player.GetAllPlayers`, `Player.GetNetworkId`, `Player.GetViewPoint`, методы чтения `Avatar`, `AvatarPoint`, `Prop` и `Portal`, `LocalPlayer.PlayerObject`), `WasmUtils.GetOwnerContext()`, вызовы `Networking` и обычные математические операции C# с `Vector3`, `Quaternion` и `Mathf`. Если логика должна давать видимый результат или работать с сетью, перенесите её в предмет, который игрок, использующий аватар, размещает или прикрепляет к аватару (см. [Аватар: переключение аксессуаров](/wasm/examples/avatar/accessory-toggle/)).

В следующем скрипте аватара используются только рабочие вызовы.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;
using Avatar = CVR.Avatar;

// Avatar script: only CVR getters without an access check work in the current game build.
public partial class AvatarReader : WasmBehaviour
{
    private int frames;

    void Update()
    {
        if (++frames % 600 != 0) return;   // counting frames needs no game call

        Avatar avatar = Avatar.GetCurrentAvatar();
        Player wearer = avatar.GetWearer();
        Vector3 head = wearer.GetViewPoint().GetPointPosition();
        Debug.Log("[AvatarReader] " + avatar.GetName() + " worn by " + wearer.GetNetworkId() + ", head at " + head);

        // transform.position, SetActive, Time.deltaTime and GetUsername throw here.
    }
}
```

## Примеры [#worked-examples]

### Перемещение собственных частей предмета [#a-prop-moving-its-own-parts]

Скрипт предмета может перемещать его дочерние объекты и читать данные остальных. В этом примере скрипт проверяет принадлежность объекта перед записью и дополнительно перехватывает исключение на случай, если проверка дала неверный результат.

```csharp
using System;
using UnityEngine;
using WasmScripting;

public partial class PropMover : WasmBehaviour
{
    public Transform lid;           // a child of this prop
    public Transform somethingElse; // any object, maybe outside the prop

    void Start()
    {
        lid.localPosition += Vector3.up * 0.1f;   // allowed: inside your own content

        Vector3 seen = somethingElse.position;     // reading works on any object you can reach
        if (WasmUtils.GetScopeContext(somethingElse) != CVRScriptScopeContext.Self)
        {
            Debug.Log("[Mover] not ours, only reading it at " + seen);
            return;
        }

        try
        {
            somethingElse.position = seen + Vector3.forward;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Mover] " + e.GetBaseException().Message);
        }
    }
}
```

### Вызовы, доступные только владельцу [#owner-only-calls]

`Prop.Destroy()` является единственным вызовом, доступным только владельцу. Его может выполнить экземпляр скрипта предмета на клиенте игрока, разместившего предмет, или скрипт мира. На клиенте разместившего предмет игрока вызов удаляет предмет для всех. На любом другом клиенте, например когда скрипт мира реагирует на нажатие кнопки одним игроком, предмет скрывается только у этого игрока. Сначала проверяйте владельца, чтобы на остальных клиентах не возникло исключение.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class PropCleaner : WasmBehaviour
{
    [ExternallyVisible]
    public void DeleteThisProp()
    {
        // Only the spawner's copy may delete the prop. Other clients would throw.
        if (WasmUtils.GetOwnerContext() != CVRScriptOwnerContext.Self) return;

        Prop.GetCurrentProp().Destroy();
    }
}
```

### Чтение данных игроков и перемещение собственных объектов мира [#a-world-reading-players-and-moving-its-own-objects]

Скрипт мира может читать данные каждого игрока, но перемещать только объекты мира. В этом примере стрелка указывает на игрока, находящегося выше остальных.

```csharp
using System.Collections.Generic;
using CVR;
using UnityEngine;
using WasmScripting;

public partial class PlayerTracker : WasmBehaviour
{
    public Transform pointer;   // an object in this world
    private readonly List<Player> players = new List<Player>();

    void Start()
    {
        // In a world, OnPlayerJoined also reports the players who were already in the
        // instance when you joined, so OnPlayerJoined skips anyone already in the list.
        players.AddRange(Player.GetAllPlayers());
    }

    void OnPlayerJoined(Player player) { if (!players.Contains(player)) players.Add(player); }
    void OnPlayerLeft(Player player)   { players.Remove(player); }

    void Update()
    {
        Player highest = null;
        float best = float.MinValue;
        foreach (Player p in players)
        {
            if (p == null) continue;
            float y = p.GetViewPoint().GetPointPosition().y;   // reading another player is allowed
            if (y > best) { best = y; highest = p; }
        }

        if (highest != null)
            pointer.position = highest.GetViewPoint().GetPointPosition() + Vector3.up * 0.5f;   // writing your own object
    }
}
```

## Устранение неполадок [#rules-of-thumb]

| Симптом | Причина и решение |
| --- | --- |
| `requires Self scope, the target object is ExternalContent` | Скрипт попытался изменить объект за пределами собственного контента. Используйте ссылку на дочерний объект своего мира или предмета либо отправьте запрос владельцу по сети. |
| `the target object is None` | Ссылка указывает на ресурс префаба. Укажите ссылку на объект в сцене или предмете. |
| `requires Self owner context, this script runs as Other` | Вызов работает только на клиенте игрока, разместившего предмет. Сначала проверьте `WasmUtils.GetOwnerContext()` или отправьте сообщение этому игроку. |
| `this script runs as None` | Скрипт аватара столкнулся с проверкой доступа. Используйте только вызовы, перечисленные в разделе [Скрипты аватаров](#avatar-scripts), или перенесите логику в предмет. |
| Исключения нет, ничего не происходит | Вызов доступен только в мирах, а скрипт находится в предмете или аватаре. Используйте `#if CVR_SCRIPTING_CONTEXT_WORLD` (см. [Написание скрипта WASM](authoring.md#compile-defines)). |
| В редакторе работает, а в игре нет | В тестовом режиме редактора каждый скрипт выполняется от имени владельца с полным доступом. Тестируйте в игре, а код, доступный только владельцу, проверяйте на загруженной сборке со вторым клиентом, поскольку контент Build & Test существует лишь на собственном клиенте. |

## См. также [#related]

На странице [Выполнение скриптов](architecture.md) описаны типы контента и ссылки на объекты, на странице [Разрешения мира](world-permissions.md) приведены возможности, которые разрешает игрок, а на странице [API CVR](api/cvr-bindings.md) указаны правила каждого вызова CVR.
