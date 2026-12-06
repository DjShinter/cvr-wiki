---
title: Примеры WASM от сообщества
description: Проекты WASM от авторов контента ChilloutVR с пояснениями и правками для сборки в текущей версии CCK.
tags: [wasm, examples, community]
sourceHash: "f3eb3259a961"
---

Авторы контента поделились этими проектами WASM в сообществе тестировщиков CVR. Каждый пример сопровождается пояснением, какие возможности он показывает и какие вызовы нужно обновить для сборки с текущим пакетом CCK 4.0.3-Preview.2-WASM. Большинство старых скриптов перестало работать по одним и тем же причинам. Свойства уступили место методам (вместо `Player.Username` теперь используется `GetUsername()`), буфер `BufferReaderWriter` разделили на `BufferWriter` и `BufferReader`, а API движения локального игрока перенесли в `LocalPlayer.CharacterController`.

## Изменения API при переносе скриптов [#api-moves-to-check]

| Раньше | Сейчас |
| --- | --- |
| `player.Username`, `player.UserId` | `player.GetUsername()`, `player.GetUserId()` |
| `prop.RootTransform` | `prop.GetRootTransform()` |
| `new BufferReaderWriter(n)` + `Write` + `w.Buffer.Slice(0, w.Length)` | `using var w = new BufferWriter(n);` + `Write` + `Networking.SendMessage(w, ...)` или `w.Span` |
| `new BufferReaderWriter(message)` + `Read` | `new BufferReader(message)` + `Read` |
| `LocalPlayer.GetPosition()` / `GetRotation()` | `LocalPlayer.CharacterController.GetPosition()` / `GetRotation()` |
| `LocalPlayer.SetPosition(p)`, `SetVelocity`, `SetImmobilized`, `SignalDiscontinuity` | те же методы в `LocalPlayer.CharacterController` (метод `SetPosition` принимает флаг `updateGround`) |

Свойство `LocalPlayer.PlayerObject` и методы `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera()` и `Respawn()` по-прежнему доступны в `LocalPlayer`.

## GB Emulator [#gb-emulator]

| Поле | Значение |
| --- | --- |
| Идентификатор мира | `w+acebfff3-ec94-4d05-bdc0-cd3e72b6eee4` |
| Исходный код | https://github.com/NotAKidoS/chilloutvr-gameboy |
| Папка с ROM | `%LOCALAPPDATA%/ChilloutVR/LocalStorage/acebfff3-ec94-4d05-bdc0-cd3e72b6eee4/` |
| Как пользоваться | Поместите файлы `.gb` в указанную выше папку. В игре нажмите `Insert`, чтобы переключиться на следующий найденный ROM. |

Этот полноценный эмулятор Game Boy показывает, с какой нагрузкой справляется среда выполнения WASM. Скрипт эмулирует процессор, отрисовывает графику через PPU, поддерживает контроллер памяти MBC3 и сопоставляет кнопки геймпада с кнопками консоли.

Эмулятор находит образы ROM через `FileStorage.GetFiles()` и читает их как необработанные файлы, что доступно только в мирах с разрешением `FileStorageReadRawFiles`. Каждый кадр он эмулирует работу процессора в `Update`, укладываясь в лимит времени эпохи на один вызов (50 мс для виртуальных машин миров в текущей сборке игры), а изображение ЖК-экрана отрисовывает в `Texture2D`.

Время эмулятор измеряет с помощью `System.Diagnostics.Stopwatch`. Валидатор помечает всё пространство имён `System.Diagnostics` как запрещённое из-за `Process`, поэтому, если из этого пространства имён используется только таймер `Stopwatch`, такое предупреждение можно считать ложным срабатыванием.

Перед сборкой сверьте вызовы с таблицей изменений API в начале страницы. Для работы эмулятора мир должен запросить и получить разрешения `FileStorageApiAllowed` и `FileStorageReadRawFiles`. Имя папки `Assets/test_UdonProgramSources/` сохранилось с тех пор, как скрипты адаптировали из более раннего порта на Udon (VRChat).

## Optime GBA [#optime-gba]

Исходный код: https://github.com/Exterrata/CVROptimeGBA

В этом порте эмулятора Optime GBA есть собственная папка `Proxies/` с реализациями `WasmBehaviour` и `ExternallyVisibleAttribute`, а также заглушками типов (`Avatar`, `AvatarPoint`, `BufferReadWriter`, `FileStorage`, `LocalPlayer`, `Networking`, `Player`, `Prop`, `World`). Все они написаны вручную ещё до того, как в CCK появились штатные заглушки.

Реализация в `Proxies/WasmBehaviour.cs` передаёт вызовы `TriggerScriptEvent` через рефлексию во время выполнения. Для этого требуется настройка `CCKWasmProjectDescriptor.enableReflection = true`, которая заметно увеличивает размер скомпилированного файла `.wasm`.

При переносе проекта на текущую версию CCK удалите `Proxies/`, чтобы передачу вызовов обеспечивали штатные генератор кода и заглушки CCK. Это уменьшит размер модуля и позволит оставить рефлексию выключенной. Переведите работу с заглушки `BufferReadWriter` на `BufferWriter` и `BufferReader`, а вместо чтения свойств вроде `player.Username` используйте методы `Get*()`.

В репозитории приведена ранняя версия проекта, для сборки которой с текущим CCK нужны перечисленные правки.

## Example Gimmicks World [#example-gimmicks-world]

| Поле | Значение |
| --- | --- |
| Идентификатор мира | `w+54dbf379-6456-4b8d-bfe4-a4c3a509a337` |
| Пакет с исходниками | `WasmExamplesWorld.unitypackage` (требуются ProBuilder, TextMeshPro и последняя версия CCK с WASM) |

Мир записывает в журнал события игроков `join`, `leave` и `respawn` и позволяет обмениваться сообщениями в сетевом текстовом чате. В зоне уничтожения предмет сначала поднимается, поворачивается и уменьшается, после чего скрипт вызывает `Prop.Destroy()`. Двойник отображает локального игрока как в зеркале, а в миниатюрном мире внутри основного камера учитывает разницу в масштабе. В проекте также показано несколько простых приёмов записи в журнал.

Для работы с текущей версией CCK небольшие правки понадобятся четырём из семи скриптов пакета.

### Скрипты в пакете [#scripts-in-the-package]

| Скрипт | Состояние | Примечания |
| --- | --- | --- |
| `CameraDepthHelper.cs` | Работает | Пустой компонент-маркер, в нём нечему ломаться. |
| `NetworkManager.cs` | Нужна правка | Замените `sender.Username` на `sender.GetUsername()`. Этот вызов работает без разрешения. В этой паре только `GetUserId()` требует `AccessUserIdentity`. |
| `PlayerClone.cs` | Нужна правка | `LocalPlayer.GetPosition()` и `GetRotation()` перенесли в `LocalPlayer.CharacterController`. `GetPlaySpaceScale()` не изменился. |
| `PropDestroyer.cs` | Нужна правка | Замените `prop.RootTransform` на `prop.GetRootTransform()`. |
| `SimpleLogger.cs` | В основном работает | `System.IO.Path.GetFileNameWithoutExtension(filePath)` просто обрабатывает строку, но валидатор помечает `System.IO.Path` как запрещённый. Небольшой вспомогательный метод с `LastIndexOf` убирает предупреждение. |
| `SmallWorld.cs` | Работает | Уже использует `GetPlaySpaceScale()`. |
| `TextWall.cs` | Нужна правка | `player.Username` встречается в четырёх местах (`AddGlobalUserText`, `AddPlayerJoinedMessage`, `AddPlayerLeftMessage`, `AddPlayerRespawnedMessage`). В каждом замените его на `player.GetUsername()`. |

Хотя валидатор предупреждает об использовании запрещённого типа в SimpleLogger, сам вызов лишь обрабатывает строку и к файловой системе не обращается.

### Правки для совместимости с текущим CCK [#required-edits-for-current-cck]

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

В примере для `PlayerClone.cs` важна форма вызовов, поскольку имена переменных в пакете могут отличаться. Если скрипт также упаковывает сетевые сообщения через `BufferReaderWriter`, обновите работу с буферами по таблице в начале страницы.

### Результаты проверки в валидаторе скриптов [#cross-reference-against-the-sandbox-validator]

При проверке исходного `TextWall.cs` в [валидаторе скриптов](validator.mdx) сообщение `` `Player.Username` not found `` появляется четыре раза, а в качестве ближайшего совпадения валидатор предлагает `GetUsername`. Он также выводит информационную строку `Game events detected: OnPlayerJoined, OnPlayerLeft, OnPlayerRespawned`, которая после правок остаётся единственным сообщением.

## Простой список разрешённых пользователей [#simple-whitelist]

Список идентификаторов пользователей позволяет ограничить доступ к игровому объекту или выполнение функции обратного вызова. Так можно выдавать предметы в награду, предоставлять доступ к интерфейсу администратора и показывать отладочные панели только разработчикам.

### Устаревший фрагмент [#original-snippet-outdated]

В первоначально опубликованном фрагменте используется свойство `Player.UserId`, поэтому с текущей версией CCK этот код не компилируется.

```csharp
if (whitelist == _localPlayer.UserId) { ... }
```

Свойство заменено методом `GetUserId()`, которому по-прежнему требуется разрешение мира `AccessUserIdentity`. Пока мир его не запросит и не получит, игра будет возвращать нулевой GUID (`00000000-0000-0000-0000-000000000000`) вместо действительного идентификатора пользователя.

### Вариант для текущего CCK [#fixed-version-current-cck]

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

В этом варианте вместо свойства `UserId` вызывается метод `GetUserId()`. Мир запрашивает разрешение один раз, через `WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true })`, и после подтверждения запроса `GetUserId()` возвращает действительный идентификатор пользователя вместо нулевого GUID, а `OnWorldPermissionsChanged()` запускает повторную проверку списка. Если пользователь отклонит запрос, доступ останется закрытым без дополнительных сообщений. Проверки на null, пустую строку и нулевой GUID позволяют досрочно завершить метод, не заполняя журнал повторными сообщениями.

### Результат проверки в других скриптах [#consuming-from-another-script]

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

Свойство `Whitelist.IsWhitelisted` хранит результат первой проверки, поэтому другие скрипты могут читать его без обращения к привязкам на каждом кадре.

## Разрешения для примеров [#permissions-reminder]

Из этих примеров разрешение требуется только для проверки списка разрешённых пользователей. В Example Gimmicks World скрипты `NetworkManager` и `TextWall` получают имя через `GetUsername()`, который доступен без разрешения. При проверке списка скрипт вызывает `GetUserId()`, а этот метод без `AccessUserIdentity` возвращает нулевой GUID, поэтому мир должен запросить разрешение. Весь порядок запроса и подтверждения описан на странице [Разрешения мира](world-permissions.md).

## См. также [#related]

Чтобы узнать, какие ошибки возникают с текущей версией CCK, вставьте любой из приведённых скриптов в [валидатор скриптов](validator.mdx). Причины перехода со свойств на методы `Get*()` описаны на странице [Соглашения API](api-conventions.md), а версии, в которых менялись отдельные вызовы, указаны в [журнале изменений CCK](changelog/index.md). О событиях игроков, предметов и сети, задействованных в этих примерах, см. страницу [События](events.md).
