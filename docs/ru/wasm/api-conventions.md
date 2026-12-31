---
title: Соглашения API
description: "API WASM в ChilloutVR: методы Get и Set в типах CVR, свойства типов Unity, подключаемые пространства имён и списки, возвращаемые в виде копий."
tags: [wasm, api, conventions]
sourceHash: "e685847facf2"
---

В типах CVR из API WASM используются методы `Get` и `Set`, а в типах Unity сохраняются привычные свойства. На этой странице описаны эти соглашения, нужные пространства имён, особенности работы по сравнению с обычными скриптами Unity и имена, изменившиеся в недавних выпусках CCK. API ещё меняется в ходе закрытого тестирования. Если ранее рабочий вызов перестал компилироваться, сверьтесь с этой страницей.

## Методы типов CVR [#methods-on-cvr-types]

Почти все члены типов CVR (`Player`, `Avatar`, `Prop`, `AvatarPoint`, `LocalPlayer` и остальных), возвращающие данные игры, представляют собой методы. Так в коде видно, что каждый вызов запрашивает данные у игры. Читайте значение один раз за кадр и сохраняйте его в локальной переменной вместо многократного вызова одного и того же метода чтения в цикле.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;
using Avatar = CVR.Avatar;   // UnityEngine also has an Avatar type

public partial class ApiShapes : WasmBehaviour
{
    void Start()
    {
        Player player = LocalPlayer.PlayerObject;
        string name    = player.GetUsername();
        short netId    = player.GetNetworkId();
        AvatarPoint view = player.GetViewPoint();
        Avatar avatar  = player.GetWornAvatar();
        Prop[] props   = player.GetSpawnedProps();

        Player wearer  = avatar.GetWearer();
        string avatarId = avatar.GetContentId();
        Transform root = avatar.GetRootTransform();

        foreach (Prop prop in props)
        {
            Player spawner = prop.GetSpawner();
            Debug.Log("[Api] " + prop.GetName() + " by " + spawner.GetNetworkId());
        }

        Debug.Log("[Api] " + name + " " + netId + " " + avatarId + " " + root.position + " " + view.GetPointPosition() + " " + wearer.GetNetworkId());
    }

    void OnPortalCreated(Portal created)
    {
        Player spawner = created.Spawner;         // still a property
        Vector3 where  = created.GetPosition();   // a method
        bool anchored  = created.IsAnchored();
        Debug.Log("[Api] portal by " + spawner.GetNetworkId() + " at " + where + " anchored " + anchored);
    }
}
```

Пример работает в скриптах миров и предметов. В скрипте аватара `GetUsername()` и `root.position` выбрасывают исключение (см. [«Скрипты аватаров»](permissions.md#avatar-scripts)).

Некоторые свойства сохранились. `LocalPlayer.PlayerObject` и `Networking.Ping` запрашивают данные у игры при каждом чтении. В типе `Portal` сохраняются свойства `Spawner`, `RootObject` и `RootTransform` наряду с методами `GetPosition()`, `GetRotation()`, `SetPosition()`, `SetRotation()` и `IsAnchored()`. У типа `World` есть метод `World.GetCurrentWorld()` и свойства `Name` и `ContentId`, но в текущей сборке игры все три вызова завершаются ошибкой в скриптах миров. Игра выбрасывает `NotImplementedException`, которое передаётся скрипту как `WasmRemoteException` с сообщением `The method or operation is not implemented.`

## Свойства типов Unity [#properties-on-unity-types]

Типы Unity с привязками сохраняют свои свойства и методы: `transform.position`, `rigidbody.mass`, `light.color`, `text.text` у `TextMeshProUGUI`. Каждое обращение по-прежнему вызывает функцию игры, а запись свойств работает только для объектов собственного контента скрипта (см. [«К каким объектам имеет доступ скрипт»](permissions.md#reading-and-changing)). Привязки есть не у всех членов типов Unity. Перед использованием проверьте наличие нужного члена в [справочнике типов](/wasm/api/types/).

Значимые типы вроде `Vector3`, `Quaternion`, `Color`, `Matrix4x4` и `Mathf` работают целиком внутри модуля, поэтому вычисления с ними не требуют вызова функций игры.

## Подключаемые пространства имён [#namespaces-to-import]

В начале каждого скрипта укажите `using CVR;` и `using WasmScripting;`, а к типам API обращайтесь без имени пространства имён. Некоторые типы, например `Networking` и `SendType`, находятся в разных пространствах имён в редакторе Unity и в модуле. Полное имя, которое работает в одном из них, не компилируется в другом.

| Тип | Назначение |
| --- | --- |
| `Networking` | `SendMessage(BufferWriter writer, short[] playerIds = null, SendType sendType = SendType.Unreliable, bool loopback = false)` и аналогичный метод с `Span<byte>`, `WillMessageBeDropped(int)`, `NetworkCloggedPercentage()`, `Ping`, `GetServerStartTime()`, `GetServerUptime()`, `GetInstanceOwner()` и делегат `OnReceiveMessage`. В текущей сборке игры `GetServerStartTime()` возвращает 0, поэтому `GetServerUptime()` возвращает текущее время Unix в миллисекундах, а `GetInstanceOwner()` не возвращает реального игрока. См. [«Сетевой обмен»](networking.md). |
| `BufferWriter`, `BufferReader` | Упаковка и распаковка сетевых сообщений. См. [BufferReader и BufferWriter](api/buffer-reader-writer.md). |
| `FileStorage` | `ReadFile`, `WriteFile`, `DeleteFile`, `RenameFile`, `FileExists`, `GetFiles`, `GetFileSize`, `GetTotalSize`, `GetTotalCapacity`. Только в скриптах миров после получения разрешения от игрока. См. [«Файловое хранилище»](file-storage.md). |
| `WorldPermissions` | `Request(WorldPermissions)` и `CurrentPermissions`. Только в скриптах миров. См. [«Разрешения мира»](world-permissions.md). |
| `WorldSettings` | `SetPropVisibility(bool)`, `SetPlayerVisibility(bool)`. Только в скриптах миров. |
| `WasmUtils` | `GetOwnerContext()`, `GetScopeContext(UnityEngine.Object)` и `GetObjectContext()`, который возвращает тип контента, для которого собран модуль, без обращения к игре. |
| `LocalPlayer` | `PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera(Camera, bool)`, `Respawn()`. |
| `LocalPlayer.CharacterController` | Движение, гравитация, прыжки, телепортация и скорость локального игрока. См. [LocalPlayer.CharacterController](api/character-controller.md). |
| `CVRInput` | Ввод локального игрока и переопределение ввода в мирах. См. [Ввод CVR](api/cvr-input.md). |

`Avatar` существует и как `CVR.Avatar`, и как `UnityEngine.Avatar`. При подключении обоих пространств имён простое имя `Avatar` вызывает ошибку компиляции (`CS0104`). Добавьте `using Avatar = CVR.Avatar;`, как в примере выше.

## Списки и массивы как копии [#lists-and-arrays-are-copies]

Член типа с привязкой, возвращающий список или массив, например `Dropdown.options`, `Mesh.vertices` или `Renderer.materials`, при каждом обращении передаёт скрипту новую копию. Изменение этой копии, например `dropdown.options.Add(...)` или `mesh.vertices[0] = ...`, ничего не меняет в игре. Считайте значение в переменную, измените его и присвойте обратно (`renderer.materials = mats;`) либо воспользуйтесь методом самого типа (`dropdown.AddOptions(...)`, `mesh.SetVertices(...)`). Сами объекты внутри списка ведут себя иначе. Например, элемент типа `Dropdown.OptionData` представляет собой ссылку на действующий объект, поэтому его можно изменить напрямую.

## Вызовы без эффекта [#calls-that-compile-but-do-nothing]

`Debug.DrawLine` и `Debug.DrawRay` компилируются, но ничего не рисуют. Вызовы, доступные только в мирах, компилируются в скриптах предметов и аватаров и возвращают значения по умолчанию (см. [«Выполнение скриптов»](architecture.md#what-only-world-scripts-can-call)). Некоторые члены объявлены в модуле WASM из CCK, но не имеют привязок в игре, например все члены `CVR.CVRClone`. Они перечислены на странице [«Недоступный API»](api/not-exposed.md).

## Перенесённые члены API [#names-that-have-moved]

`BufferReaderWriter` больше нет. Для записи используйте `BufferWriter`, для чтения `BufferReader`. Методы `LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation` и остальные вызовы для управления движением перенесены в `LocalPlayer.CharacterController`. Данные игрока, которые прежде читались через свойства, например `player.Username`, теперь доступны через методы вроде `player.GetUsername()`.

Для получения имени пользователя разрешение не требуется. Только `GetUserId()` зависит от разрешения мира `AccessUserIdentity` и при его отсутствии возвращает идентификатор из одних нулей.

Если ранее рабочий вызов выдаёт ошибку вроде `error CS1061: 'Player' does not contain a definition for 'Username'`, сначала поищите метод с соответствующим именем (`GetUsername()`), затем проверьте страницу типа в [справочнике типов](/wasm/api/types/) или вставьте скрипт в [валидатор скриптов](validator.mdx). Валидатор перечисляет существующие члены типа и предлагает наиболее близкий вариант.

## См. также [#related]

В [API CVR](api/cvr-bindings.md) перечислены все вызовы CVR и правила их использования, на странице [«Создание скриптов»](authoring.md) описаны требования к классам скриптов, а на странице [«К каким объектам имеет доступ скрипт»](permissions.md) объясняются причины исключений при вызовах.
