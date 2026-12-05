---
title: Соглашения API
description: Почему типы CVR используют методы Get и Set, а типы Unity сохраняют свойства, и что изменилось в API WASM.
tags: [wasm, api, conventions]
sourceHash: "a50cd7b5125a"
---

В API CVR используются явные методы `Get*()` и `Set*()`. По форме вызова видно, что на маршалинг данных между модулем WASM и хостом требуется время. В API UnityEngine и библиотек доступ к свойствам остался привычным. Во время закрытого тестирования доступный API продолжает меняться, и иногда изменения нарушают совместимость. Если обращение к свойству вдруг приходится заменять вызовом метода, сверьтесь с этой страницей.

## API для скриптов в CCK 4.0.3-Preview.2-WASM

### Методы в типах CVR

Любая операция, которая возвращает объект хоста в обёртке или пересекает границу виртуальной машины, оформлена как метод.

```csharp
// Player
string   userId    = player.GetUserId();
string   name      = player.GetUsername();
short    netId     = player.GetNetworkId();
GameObject rootGO  = player.GetGameObject();
AvatarPoint view   = player.GetViewPoint();
AvatarPoint voice  = player.GetVoicePoint();
Avatar   avatar    = player.GetWornAvatar();
Prop[]   spawned   = player.GetSpawnedProps();

// Avatar
Player   wearer    = avatar.GetWearer();
string   aName     = avatar.GetName();
string   aId       = avatar.GetContentId();
GameObject aRoot   = avatar.GetRootObject();
Transform  aT      = avatar.GetRootTransform();
avatar.SetCollisionExcludeLayers(someLayerMask);
LayerMask exclude  = avatar.GetCollisionExcludeLayers();
avatar.ResetCollisionExcludeLayers();

// Prop
Player   spawner   = prop.GetSpawner();
string   pName     = prop.GetName();
string   pId       = prop.GetContentId();
GameObject pRoot   = prop.GetRootObject();
Transform  pT      = prop.GetRootTransform();
prop.Destroy();

// World
World world = World.GetCurrentWorld();
string wName = world.Name;          // one of the few remaining property accessors
string wId   = world.ContentId;
```

При каждом вызове данные передаются через границу между хостом и модулем WASM. Синтаксис метода подчёркивает эту работу. При чтении свойства вроде `player.Username` в плотном цикле легко упустить, что каждое чтение требует обращения к хосту.

### Сохранившиеся свойства

Переход на методы завершён лишь у части типов CVR. У `CVR.Portal` пока есть несколько свойств.

```csharp
Player   pSpawner = portal.Spawner;       // still a property
GameObject pRoot  = portal.RootObject;    // still a property
Transform  pT     = portal.RootTransform; // still a property
Vector3  pos      = portal.GetPosition(); // method
portal.SetPosition(newPos);               // method
bool     anchored = portal.IsAnchored();  // method
```

У `CVR.World` также сохранились свойства `Name` и `ContentId`. В одном из следующих предварительных выпусков они могут стать методами `Get*()`. В версии игры public-scripting от 2026-11-28 (сборка 27001621) все три функции хоста для `World` выбрасывают `NotImplementedException`.

### Свойства UnityEngine и TMPro

В коде Unity используются свойства, и привязки их сохраняют.

```csharp
transform.position        // property
transform.localPosition   // property
rigidbody.mass            // property
display.text              // property on TextMeshProUGUI
```

Если запись в свойство Unity зависит от области доступа, класс привязок проверяет право на запись. Обычно для неё требуется `CVRScriptScopeContext.Self`. Подробности приведены в разделе [практических правил доступа](permissions.md#rules-of-thumb).

## Статические типы в `WasmScripting`

Вспомогательные подсистемы представлены статическими классами в пространстве имён `WasmScripting`. Это заглушки CCK, которые компилируются в `Assembly-CSharp.dll`.

| Тип | Члены типа |
| --- | --- |
| `WasmScripting.Networking` | `SendMessage(Span<byte>, short[], SendType, bool)`, `SendMessage(BufferWriter, ...)`, `WillMessageBeDropped(int)`, `NetworkCloggedPercentage()`, `GetInstanceOwner()` (заглушка, которая в текущей сборке игры не возвращает реального игрока, см. [сетевой обмен](networking.md#authority-patterns)), свойство `Ping`, `GetServerStartTime()`, `GetServerUptime()`, делегат `OnReceiveMessage`. |
| `WasmScripting.FileStorage` | `ReadFile`, `WriteFile`, `DeleteFile`, `RenameFile`, `FileExists`, `GetFiles`, `GetFileSize`, `GetTotalSize`, `GetTotalCapacity`. Вспомогательных методов `CanUseFileStorage` и `RequestUseFileStorage` нет. Вызывайте `WorldPermissions.Request` напрямую. |
| `WasmScripting.WorldPermissions` | `Request(WorldPermissions)`, статическое свойство `CurrentPermissions`. |
| `WasmScripting.WasmUtils` | `GetObjectContext()` (результат вычисляется в модуле WASM без импорта функции хоста), `GetScopeContext(UnityEngine.Object)` и `GetOwnerContext()` (оба обращаются к хосту). |
| `WasmScripting.BufferWriter`, `WasmScripting.BufferReader` | Упаковка данных сетевых сообщений в двоичном формате. См. [BufferReader и BufferWriter](api/buffer-reader-writer.md). |

В пространстве имён `CVR` есть свои статические типы.

| Тип | Члены типа |
| --- | --- |
| `CVR.LocalPlayer` | `PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera(Camera, bool)`, `Respawn()`. |
| `CVR.LocalPlayer.CharacterController` | Движение, гравитация, прыжки, телепортация и скорость локального игрока. Вызовы для управления движением, например `TeleportTo`, `SetPosition` и `SetVelocity`, теперь находятся здесь. См. [LocalPlayer.CharacterController](api/character-controller.md). |
| `CVR.WorldSettings` | `SetPropVisibility(bool)`, `SetPlayerVisibility(bool)`. Доступно только в мирах. |
| `CVR.CVRInput` | Значения ввода и их переопределения. См. [CVRInput](api/cvr-input.md). |

## Списки и массивы возвращаются как копии

Если свойство или метод с привязкой возвращает список или массив, скрипт каждый раз получает новую копию. Так работают, например, `Dropdown.options`, `Mesh.vertices` и `Renderer.materials`. Изменения в копии (`dropdown.options.Add(...)`, `mesh.vertices[0] = ...`) в игру не попадают. На этом легко споткнуться, если вы привыкли к обычному коду Unity. Сохраните значение в переменной, измените его и присвойте обратно (`renderer.materials = mats;`) либо вызовите метод самого типа (`dropdown.AddOptions(...)`, `mesh.SetVertices(...)`). При этом элементы списка могут ссылаться на объекты хоста. Так, элемент `Dropdown.OptionData` представлен действующим дескриптором, поэтому его можно править на месте.

## Что убрали из API

`BufferReaderWriter` удалён. Для записи используйте `BufferWriter`, для чтения используйте `BufferReader`. Методы `LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation` и другие вызовы для управления движением перенесены в `LocalPlayer.CharacterController`.

Имя пользователя доступно без `AccessUserIdentity`. Это разрешение мира нужно только для `GetUserId()`.

## Как найти вызов, который изменился

Если ранее рабочий вызов перестал компилироваться с ошибкой `error CS1061: 'Player' does not contain a definition for 'Username'`, выполните следующие шаги по порядку.

1. Найдите на этой странице новое имя (`GetUsername()`).
2. Проверьте заглушки CCK (`CVR.Player`, `WasmScripting.Networking` и другие классы-заглушки в `Assembly-CSharp.dll`). Они определяют, что доступно модулю WASM.
3. Если причина всё ещё неясна, найдите импорт функции хоста в игровых классах привязок CVR (`PlayerBindings`, `PropBindings`, ...). Имена импортов следуют API модуля WASM, поэтому `player.GetUsername()` соответствует `Player_fn_GetUsername_1`.

## См. также

В разделе [функций хоста CVR](api/cvr-bindings.md) перечислены имена привязок, которые импортирует модуль WASM. На странице о [создании скриптов](authoring.md) описан рабочий процесс, а в разделе [разрешений](permissions.md) объясняется, почему чтение свойства может вызвать исключение.
