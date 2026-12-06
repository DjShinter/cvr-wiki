---
title: Соглашения API
description: Почему в API CVR используются методы Get и Set, как в привязках Unity сохраняется доступ к свойствам и какие операции API WASM перенесены.
tags: [wasm, api, conventions]
sourceHash: "a50cd7b5125a"
---

В API CVR обращения оформлены как явные вызовы `Get*()` и `Set*()`, чтобы было видно, что каждый вызов требует маршалинга данных. В UnityEngine и библиотеках сохранился обычный доступ через свойства. Пока идёт закрытое тестирование, состав API продолжает меняться, и некоторые изменения нарушают совместимость. Если вместо свойства теперь требуется вызвать метод, уточните его имя на этой странице.

## API для скриптов в CCK 4.0.3-Preview.2-WASM [#author-facing-surface-as-of-cck-403-preview2-wasm]

### Методы в типах CVR [#methods-not-properties-on-cvr-types]

Любая операция, которая возвращает обёртку объекта хоста или требует обращения за пределы виртуальной машины, оформлена как метод.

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

При каждом вызове данные приходится приводить к формату, в котором их можно передать между хостом и модулем WASM. Вызов метода делает эти затраты заметнее, чем чтение свойства вроде `player.Username`. В цикле с частыми обращениями к свойству легко упустить, что каждое чтение требует отдельного запроса к хосту и получения ответа.

### Оставшиеся свойства типов CVR [#legacy-properties-that-remain]

Часть типов CVR ещё не переведена на методы, поэтому у `CVR.Portal` сохраняется несколько свойств.

```csharp
Player   pSpawner = portal.Spawner;       // still a property
GameObject pRoot  = portal.RootObject;    // still a property
Transform  pT     = portal.RootTransform; // still a property
Vector3  pos      = portal.GetPosition(); // method
portal.SetPosition(newPos);               // method
bool     anchored = portal.IsAnchored();  // method
```

У `CVR.World` также остаются свойства `Name` и `ContentId`, хотя в одном из следующих предварительных выпусков их могут заменить методы `Get*()`. В сборке 27001621 ветки public-scripting от 28 ноября 2026 года все три функции хоста для `World` в любом случае выбрасывают `NotImplementedException`.

### Свойства UnityEngine и TMPro [#unityengine--tmpro-unchanged]

Привязки Unity сохраняют привычный доступ к свойствам.

```csharp
transform.position        // property
transform.localPosition   // property
rigidbody.mass            // property
display.text              // property on TextMeshProUGUI
```

При записи в свойства Unity, для которых действуют ограничения по области доступа, класс привязок проверяет эту область. Обычно для записи требуется `CVRScriptScopeContext.Self`. Подробнее см. [практические правила доступа](permissions.md#rules-of-thumb).

## Статические типы в `WasmScripting` [#static-types-in-wasmscripting]

Вспомогательные подсистемы в пространстве имён `WasmScripting` реализованы в виде статических классов. CCK предоставляет их как заглушки, которые компилируются в `Assembly-CSharp.dll`.

| Тип | Члены типа |
| --- | --- |
| `WasmScripting.Networking` | `SendMessage(Span<byte>, short[], SendType, bool)`, `SendMessage(BufferWriter, ...)`, `WillMessageBeDropped(int)`, `NetworkCloggedPercentage()`, `GetInstanceOwner()` (заглушка, которая в текущей сборке игры не возвращает реального игрока, см. [сетевой обмен](networking.md#authority-patterns)), свойство `Ping`, `GetServerStartTime()`, `GetServerUptime()`, делегат `OnReceiveMessage`. |
| `WasmScripting.FileStorage` | `ReadFile`, `WriteFile`, `DeleteFile`, `RenameFile`, `FileExists`, `GetFiles`, `GetFileSize`, `GetTotalSize`, `GetTotalCapacity`. Вспомогательных методов `CanUseFileStorage` и `RequestUseFileStorage` нет. Вызывайте `WorldPermissions.Request` напрямую. |
| `WasmScripting.WorldPermissions` | `Request(WorldPermissions)`, статическое свойство `CurrentPermissions`. |
| `WasmScripting.WasmUtils` | `GetObjectContext()` (результат вычисляется в модуле WASM без импорта функции хоста), `GetScopeContext(UnityEngine.Object)` и `GetOwnerContext()` (оба обращаются к хосту). |
| `WasmScripting.BufferWriter`, `WasmScripting.BufferReader` | Упаковка данных сетевых сообщений в двоичном формате. См. [BufferReader и BufferWriter](api/buffer-reader-writer.md). |

Есть статические типы и в пространстве имён `CVR`.

| Тип | Члены типа |
| --- | --- |
| `CVR.LocalPlayer` | `PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera(Camera, bool)`, `Respawn()`. |
| `CVR.LocalPlayer.CharacterController` | Движение, гравитация, прыжки, телепортация и скорость локального игрока. Вызовы для управления движением, например `TeleportTo`, `SetPosition` и `SetVelocity`, теперь находятся здесь. См. [LocalPlayer.CharacterController](api/character-controller.md). |
| `CVR.WorldSettings` | `SetPropVisibility(bool)`, `SetPlayerVisibility(bool)`. Доступно только в мирах. |
| `CVR.CVRInput` | Значения ввода и их переопределения. См. [CVRInput](api/cvr-input.md). |

## Копии списков и массивов [#lists-and-arrays-are-copies]

При каждом чтении свойства или вызове метода, который через привязку возвращает список или массив, скрипт получает новую копию. Это относится, например, к `Dropdown.options`, `Mesh.vertices` и `Renderer.materials`. Изменения в копии (`dropdown.options.Add(...)`, `mesh.vertices[0] = ...`) не отражаются на состоянии игры, хотя в обычном коде Unity результат может быть другим. Сохраните значение в переменной, измените его и присвойте обратно (`renderer.materials = mats;`) либо вызовите метод, который применяет изменение (`dropdown.AddOptions(...)`, `mesh.SetVertices(...)`). Сам список копируется, но его элементы могут по-прежнему ссылаться на объекты хоста. Например, элемент `Dropdown.OptionData` служит дескриптором объекта, поэтому правка элемента меняет сам объект.

## Удалённые и перенесённые операции API [#known-removed-surface]

После удаления `BufferReaderWriter` используйте `BufferWriter` для записи и `BufferReader` для чтения. Вызовы `LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation` и другие операции управления движением теперь относятся к `LocalPlayer.CharacterController`.

Разрешение мира `AccessUserIdentity` требуется только для `GetUserId()`, а имя пользователя можно получить и без него.

## Поиск изменений в API [#how-to-tell-if-a-surface-has-moved]

Если вызов раньше компилировался, а теперь компилятор сообщает `error CS1061: 'Player' does not contain a definition for 'Username'`, выполните следующие шаги по порядку.

1. Сверьте имя вызова с новым именем на этой странице (`GetUsername()`).
2. Сверьтесь с заглушками CCK (`CVR.Player`, `WasmScripting.Networking` и другими классами-заглушками в `Assembly-CSharp.dll`). По ним определяется, какие операции доступны модулю WASM.
3. Если вопрос остался, найдите импорт функции хоста в игровых классах привязок CVR (`PlayerBindings`, `PropBindings` и других). Имена импортов образуются от имён в API модуля WASM, поэтому вызову `player.GetUsername()` соответствует `Player_fn_GetUsername_1`.

## См. также [#related]

На странице [«Функции хоста CVR»](api/cvr-bindings.md) приведены имена импортов модуля WASM, а на странице [«Создание скрипта WASM»](authoring.md) разобран процесс подготовки скрипта. Причины исключений при чтении свойств описаны на странице [«Разрешения и контроль доступа»](permissions.md).
