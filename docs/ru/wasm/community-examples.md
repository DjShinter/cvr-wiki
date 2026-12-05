---
title: Примеры от сообщества
description: Проекты WASM от создателей контента CVR, пояснения к ним и правки для сборки в текущей версии CCK.
tags: [wasm, examples, community]
sourceHash: "f3eb3259a961"
---

Здесь собраны проекты WASM, которыми создатели контента поделились в сообществе тестирования CVR. Для каждого примера указано, что он показывает и какие вызовы нужно обновить для текущей версии CCK, 4.0.3-Preview.2-WASM. Большинство старых скриптов ломается в одних и тех же местах. Свойства заменили методами (вместо `Player.Username` теперь `GetUsername()`), `BufferReaderWriter` разделили на `BufferWriter` и `BufferReader`, а управление движением локального игрока перенесли в `LocalPlayer.CharacterController`.

## Что проверить после изменений API

| Раньше | Сейчас |
| --- | --- |
| `player.Username`, `player.UserId` | `player.GetUsername()`, `player.GetUserId()` |
| `prop.RootTransform` | `prop.GetRootTransform()` |
| `new BufferReaderWriter(n)` + `Write` + `w.Buffer.Slice(0, w.Length)` | `using var w = new BufferWriter(n);` + `Write` + `Networking.SendMessage(w, ...)` или `w.Span` |
| `new BufferReaderWriter(message)` + `Read` | `new BufferReader(message)` + `Read` |
| `LocalPlayer.GetPosition()` / `GetRotation()` | `LocalPlayer.CharacterController.GetPosition()` / `GetRotation()` |
| `LocalPlayer.SetPosition(p)`, `SetVelocity`, `SetImmobilized`, `SignalDiscontinuity` | те же методы в `LocalPlayer.CharacterController` (метод `SetPosition` принимает флаг `updateGround`) |

`LocalPlayer.PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera()` и `Respawn()` остаются в `LocalPlayer`.

## GB Emulator

| Поле | Значение |
| --- | --- |
| Идентификатор мира | `w+acebfff3-ec94-4d05-bdc0-cd3e72b6eee4` |
| Исходный код | https://github.com/NotAKidoS/chilloutvr-gameboy |
| Папка с ROM | `%LOCALAPPDATA%/ChilloutVR/LocalStorage/acebfff3-ec94-4d05-bdc0-cd3e72b6eee4/` |
| Как пользоваться | Поместите файлы `.gb` в указанную выше папку. В игре нажмите `Insert`, чтобы переключиться на следующий найденный ROM. |

Это полноценный эмулятор Game Boy на WASM. Он эмулирует процессор, отрисовывает графику через PPU, поддерживает контроллер памяти MBC3 и сопоставляет кнопки геймпада с кнопками консоли. На нём видно, с какой нагрузкой справляется среда выполнения.

Эмулятор ищет образы ROM через `FileStorage.GetFiles()` и читает их как необработанные файлы. Такое чтение доступно только в мирах и требует разрешения `FileStorageReadRawFiles`. Процессор эмулируется каждый кадр в `Update` с учётом лимита времени эпохи на один вызов (50 мс для виртуальных машин миров в текущей сборке игры). Изображение ЖК-экрана отрисовывается в `Texture2D`.

Для измерения времени эмулятор использует `System.Diagnostics.Stopwatch`. Валидатор помечает пространство имён `System.Diagnostics` как запрещённое из-за `Process`. Если вы пользуетесь только таймером `Stopwatch`, это предупреждение можно считать ложным срабатыванием.

Перед сборкой сверьте код с таблицей изменений API выше. Мир должен запросить и получить разрешения `FileStorageApiAllowed` и `FileStorageReadRawFiles`. Имя папки `Assets/test_UdonProgramSources/` осталось в репозитории от старого порта на Udon (VRChat), из которого перенесли скрипты.

## Optime GBA

Исходный код на GitHub: https://github.com/Exterrata/CVROptimeGBA

Это порт эмулятора Optime GBA. В собственной папке `Proxies/` лежат написанные вручную `WasmBehaviour`, `ExternallyVisibleAttribute` и заглушки типов (`Avatar`, `AvatarPoint`, `BufferReadWriter`, `FileStorage`, `LocalPlayer`, `Networking`, `Player`, `Prop`, `World`). Их написали до того, как в CCK появились свои заглушки.

Файл `Proxies/WasmBehaviour.cs` передаёт вызовы `TriggerScriptEvent` через рефлексию во время выполнения. Для этого нужно включить `CCKWasmProjectDescriptor.enableReflection = true`, из-за чего скомпилированный `.wasm` становится гораздо больше.

При переносе на текущий CCK удалите `Proxies/` и используйте генератор кода и заглушки CCK для передачи вызовов. Так модуль станет меньше, а рефлексию можно оставить выключенной. Замените заглушку `BufferReadWriter` на `BufferWriter` и `BufferReader`, а обращения к свойствам в коде эмулятора, например `player.Username`, замените вызовами методов `Get*()`.

Это старая версия проекта. Для сборки с текущим CCK сначала внесите эти правки.

## Example Gimmicks World

| Поле | Значение |
| --- | --- |
| Идентификатор мира | `w+54dbf379-6456-4b8d-bfe4-a4c3a509a337` |
| Пакет с исходниками | `WasmExamplesWorld.unitypackage` (требуются ProBuilder, TextMeshPro и последняя версия CCK с WASM) |

Мир записывает в журнал события `join`, `leave` и `respawn` игроков. В нём есть сетевой текстовый чат, а также зона уничтожения предметов, которая поднимает, поворачивает и уменьшает предмет перед вызовом `Prop.Destroy()`. Есть и двойник, который, как зеркало, показывает локального игрока, и миниатюрный мир внутри основного, где камера учитывает разницу в масштабе. Ещё в мире показано несколько простых приёмов ведения журнала.

Из семи скриптов в пакете четыре требуют небольших правок для текущего CCK.

### Скрипты в пакете

| Скрипт | Состояние | Примечания |
| --- | --- | --- |
| `CameraDepthHelper.cs` | Работает | Пустой компонент-маркер, в нём нечему ломаться. |
| `NetworkManager.cs` | Нужна правка | Замените `sender.Username` на `sender.GetUsername()`. Этот вызов работает без разрешения. В этой паре только `GetUserId()` требует `AccessUserIdentity`. |
| `PlayerClone.cs` | Нужна правка | `LocalPlayer.GetPosition()` и `GetRotation()` перенесли в `LocalPlayer.CharacterController`. `GetPlaySpaceScale()` не изменился. |
| `PropDestroyer.cs` | Нужна правка | Замените `prop.RootTransform` на `prop.GetRootTransform()`. |
| `SimpleLogger.cs` | В основном работает | `System.IO.Path.GetFileNameWithoutExtension(filePath)` просто обрабатывает строку, но валидатор помечает `System.IO.Path` как запрещённый. Небольшой вспомогательный метод с `LastIndexOf` убирает предупреждение. |
| `SmallWorld.cs` | Работает | Уже использует `GetPlaySpaceScale()`. |
| `TextWall.cs` | Нужна правка | `player.Username` встречается в четырёх местах (`AddGlobalUserText`, `AddPlayerJoinedMessage`, `AddPlayerLeftMessage`, `AddPlayerRespawnedMessage`). В каждом замените его на `player.GetUsername()`. |

### Правки для текущего CCK

```csharp
// NetworkManager.cs
-  SimpleLogger.Info($"Received message from {sender.Username}: {message.Length} bytes");
+  SimpleLogger.Info($"Received message from {sender.GetUsername()}: {message.Length} bytes");
```

```csharp
// PropDestroyer.cs
-  Transform rootTransform = prop.RootTransform;
+  Transform rootTransform = prop.GetRootTransform();
```

```csharp
// TextWall.cs — apply to every Username reference
-  InternalAddMessage($"\n<color=#4ECDC4><b>{player.Username}</b></color> {text}");
+  InternalAddMessage($"\n<color=#4ECDC4><b>{player.GetUsername()}</b></color> {text}");
```

```csharp
// PlayerClone.cs
-  Vector3 position = LocalPlayer.GetPosition();
-  Quaternion rotation = LocalPlayer.GetRotation();
+  Vector3 position = LocalPlayer.CharacterController.GetPosition();
+  Quaternion rotation = LocalPlayer.CharacterController.GetRotation();
```

Строки для `PlayerClone.cs` показывают, как выглядят вызовы. Имена переменных в пакете могут отличаться. Если скрипт также упаковывает сетевые сообщения через `BufferReaderWriter`, внесите правки для буферов из таблицы в начале страницы.

### Сверка с валидатором скриптов

Если вставить исходный `TextWall.cs` в [Валидатор скриптов](validator.mdx), он выдаст `` `Player.Username` not found `` (4 hits) with the closest-match hint `GetUsername`, plus the informational line `Game events detected: OnPlayerJoined, OnPlayerLeft, OnPlayerRespawned`. После правок останется только эта строка о событиях.

## Простой список разрешённых пользователей

Простой способ разрешить доступ к GameObject или вызову функции по списку идентификаторов пользователей. Так можно выдавать предметы в награду или показывать интерфейс администратора и панели отладки только разработчикам.

### Исходный фрагмент (устарел)

В опубликованном фрагменте используется старое свойство `Player.UserId`. С текущим CCK код не компилируется.

```csharp
if (whitelist == _localPlayer.UserId) { ... }
```

Вместо свойства теперь используется метод `GetUserId()`, которому по-прежнему нужно разрешение мира `AccessUserIdentity`. Без него игра возвращает GUID из одних нулей (`00000000-0000-0000-0000-000000000000`) вместо настоящего идентификатора, поэтому мир сначала должен запросить разрешение.

### Исправленная версия (текущий CCK)

```csharp
using UnityEngine;
using WasmScripting;
using CVR;

public partial class Whitelist : WasmBehaviour
{
    [SerializeField] private string[] _whitelist;
    [SerializeField] private GameObject _rewardObject;

    public bool IsWhitelisted { get; private set; }

    private Player _localPlayer;
    private bool _permissionRequested;

    private void Start()
    {
        _localPlayer = LocalPlayer.PlayerObject;

        // GetUserId() requires AccessUserIdentity. Request it once, then re-check on change.
        if (!WorldPermissions.CurrentPermissions.AccessUserIdentity && !_permissionRequested)
        {
            WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true });
            _permissionRequested = true;
            return;
        }

        WhitelistCheck();
    }

    public void OnWorldPermissionsChanged()
    {
        if (WorldPermissions.CurrentPermissions.AccessUserIdentity) WhitelistCheck();
    }

    private void WhitelistCheck()
    {
        if (_localPlayer == null) { Debug.LogError("Whitelist: _localPlayer null"); return; }
        if (_whitelist == null || _whitelist.Length == 0) return;

        // Without AccessUserIdentity the game returns an all-zero GUID.
        string userId = _localPlayer.GetUserId();
        if (string.IsNullOrEmpty(userId) || userId == "00000000-0000-0000-0000-000000000000") return;

        foreach (string entry in _whitelist)
        {
            if (entry == userId)
            {
                IsWhitelisted = true;
                RewardPlayer();
                return;
            }
        }
        IsWhitelisted = false;
    }

    private void RewardPlayer()
    {
        if (_rewardObject != null) _rewardObject.SetActive(true);
    }
}
```

Свойство `UserId` заменили методом `GetUserId()`. Одного вызова `WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true })` достаточно, чтобы после выдачи разрешения `GetUserId()` возвращал настоящий идентификатор вместо GUID из одних нулей. Когда пользователь подтвердит запрос, `OnWorldPermissionsChanged()` повторит проверку. Если пользователь откажет, результат проверки останется отрицательным, без дополнительных сообщений. Проверки на null, пустую строку и GUID из одних нулей завершают метод досрочно и не засоряют журнал.

### Использование из другого скрипта

```csharp
public partial class AdminPanel : WasmBehaviour
{
    public Whitelist whitelist;

    private void Start()
    {
        if (whitelist != null && whitelist.IsWhitelisted)
            ShowAdminUi();
    }
}
```

`Whitelist.IsWhitelisted` запоминает результат первой проверки. Другие скрипты могут читать его без вызовов привязок каждый кадр.

## Разрешения

Разрешение для получения идентификатора пользователя нужно только примеру со списком разрешённых пользователей. В Example Gimmicks World скрипты `NetworkManager` и `TextWall` вызывают `GetUsername()`, которому разрешение не требуется. Список разрешённых пользователей использует `GetUserId()`, которому нужно `AccessUserIdentity`. Без этого флага игра возвращает GUID из одних нулей, поэтому мир должен его запросить. В разделе [Разрешения мира](world-permissions.md) описано, как разрешения запрашиваются и выдаются.

## По теме

Вставьте любой из этих скриптов в [Валидатор скриптов](validator.mdx), чтобы узнать, какие ошибки он выдаёт для текущего CCK. На странице [Соглашения API](api-conventions.md) описано, почему свойства заменили методами `Get*()`. В [журнале изменений CCK](changelog/index.md) указано, когда менялся каждый API. На странице [События](events.md) описаны события игроков, предметов и сети, которыми пользуются эти примеры.
