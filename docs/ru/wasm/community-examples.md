---
title: Примеры WASM от сообщества
description: Проекты WASM от авторов контента CVR, их возможности и правки для сборки с текущей версией CCK.
tags: [wasm, examples, community]
sourceHash: "452207720110"
---

Здесь собраны проекты WASM, которыми авторы контента поделились в сообществе тестировщиков CVR. Для каждого примера описано, какие возможности он демонстрирует и какие вызовы нужно обновить для текущей версии CCK, 4.0.3-Preview.2-WASM. Большинство старых скриптов теряет совместимость из-за одних и тех же изменений. Свойства заменили методами (вместо `Player.Username` теперь используется `GetUsername()`), `BufferReaderWriter` разделили на `BufferWriter` и `BufferReader`, а управление движением локального игрока перенесли в `LocalPlayer.CharacterController`.

## Изменения API, которые нужно учесть [#api-moves-to-check]

| Раньше | Сейчас |
| --- | --- |
| `player.Username`, `player.UserId` | `player.GetUsername()`, `player.GetUserId()` |
| `prop.RootTransform` | `prop.GetRootTransform()` |
| `new BufferReaderWriter(n)` + `Write` + `w.Buffer.Slice(0, w.Length)` | `using var w = new BufferWriter(n);` + `Write` + `Networking.SendMessage(w, ...)` или `w.Span` |
| `new BufferReaderWriter(message)` + `Read` | `new BufferReader(message)` + `Read` |
| `LocalPlayer.GetPosition()` / `GetRotation()` | `LocalPlayer.CharacterController.GetPosition()` / `GetRotation()` |
| `LocalPlayer.SetPosition(p)`, `SetVelocity`, `SetImmobilized`, `SignalDiscontinuity` | Те же методы в `LocalPlayer.CharacterController` (метод `SetPosition` принимает флаг `updateGround`) |

Свойство `LocalPlayer.PlayerObject` и методы `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera()` и `Respawn()` остаются в `LocalPlayer`.

## GB Emulator [#gb-emulator]

| Поле | Значение |
| --- | --- |
| Идентификатор мира | `w+acebfff3-ec94-4d05-bdc0-cd3e72b6eee4` |
| Исходный код | https://github.com/NotAKidoS/chilloutvr-gameboy |
| Папка с ROM | В текущей сборке игры это `%LOCALAPPDATA%\ChilloutVR\WorldData\<world ID>\LocalStorage\`. Папку открывает кнопка Open Storage Folder на странице разрешений мира. |
| Использование | Поместите файлы `.gb` в указанную выше папку. Нажмите в игре `Insert` для перехода к следующему найденному образу ROM. |

Это полноценный эмулятор Game Boy, работающий на скриптах WASM. Он эмулирует процессор, отрисовывает графику с помощью PPU, поддерживает контроллер памяти MBC3 и сопоставляет кнопки геймпада с кнопками консоли. На этом примере хорошо видно, с какой нагрузкой справляется среда выполнения.

Эмулятор находит образы ROM с помощью `FileStorage.GetFiles()` и читает их как собственные файлы игрока. Это работает только в мире и требует разрешения Read User Files (`FileStorageReadRawFiles`). Процессор эмулируется каждый кадр в `Update` в пределах лимита времени вычислений для миров: не более 200 мс на вызов и около 200 мс в секунду (см. [Лимиты](limits.md#compute-budget)). Изображение ЖК-экрана отрисовывается в `Texture2D`.

Для измерения времени используется `System.Diagnostics.Stopwatch`, который успешно компилируется и работает в скрипте. Однако валидатор выдаёт для `using System.Diagnostics;` ошибку `CVR0002`, из-за чего проверка не проходит. Укажите полное имя `System.Diagnostics.Stopwatch` и уберите `using`. Тогда валидатор перестанет выдавать эту ошибку.

Перед сборкой сверьте вызовы с приведёнными выше изменениями API. Мир должен запросить и получить разрешения `FileStorageApiAllowed` и `FileStorageReadRawFiles`. Название папки `Assets/test_UdonProgramSources/` в репозитории сохранилось от прежней версии: скрипты адаптировали из более раннего порта на Udon (VRChat).

## Optime GBA [#optime-gba]

Исходный код: https://github.com/Exterrata/CVROptimeGBA

Порт эмулятора Optime GBA. В комплекте есть собственная папка `Proxies/` с написанными вручную реализациями `WasmBehaviour`, `ExternallyVisibleAttribute` и заглушками типов (`Avatar`, `AvatarPoint`, `BufferReadWriter`, `FileStorage`, `LocalPlayer`, `Networking`, `Player`, `Prop`, `World`). Их написали ещё до появления штатных заглушек в CCK.

Реализация в `Proxies/WasmBehaviour.cs` передаёт вызовы `TriggerScriptEvent` через рефлексию во время выполнения. Поэтому требуется настройка `CCKWasmProjectDescriptor.enableReflection = true`, которая значительно увеличивает размер скомпилированного файла `.wasm`.

При переносе проекта на текущую версию CCK удалите `Proxies/`, чтобы передачу вызовов обеспечивали генератор кода и штатные заглушки CCK. Размер модуля уменьшится, а рефлексию можно будет оставить выключенной. Замените заглушку `BufferReadWriter` на `BufferWriter` и `BufferReader`, а в коде эмулятора вместо обращения к свойствам (например, `player.Username`) используйте методы `Get*()`.

Это ранняя версия проекта, для успешной сборки которой с текущим CCK нужна описанная переработка.

## Example Gimmicks World [#example-gimmicks-world]

| Поле | Значение |
| --- | --- |
| Идентификатор мира | `w+54dbf379-6456-4b8d-bfe4-a4c3a509a337` |
| Пакет с исходниками | `WasmExamplesWorld.unitypackage` (требуются ProBuilder, TextMeshPro и последняя версия CCK с WASM) |

Мир записывает в журнал события игроков `join`, `leave` и `respawn` и поддерживает сетевой текстовый чат. В зоне уничтожения предметов попавший в неё предмет поднимается, поворачивается и уменьшается, после чего вызывается `Prop.Destroy()`. Двойник игрока отображает локального игрока как в зеркале. Ещё в проекте есть миниатюрный мир внутри основного, камера которого учитывает разницу масштабов, и несколько простых приёмов записи в журнал.

Из семи скриптов пакета четыре требуют небольших правок для работы с текущей версией CCK.

### Скрипты в пакете [#scripts-in-the-package]

| Скрипт | Состояние | Примечания |
| --- | --- | --- |
| `CameraDepthHelper.cs` | Работает | Пустой компонент-маркер, которому правки не нужны. |
| `NetworkManager.cs` | Нужна правка | Замените `sender.Username` на `sender.GetUsername()`. Этот вызов работает без разрешения. Только для `GetUserId()` требуется разрешение `AccessUserIdentity`. |
| `PlayerClone.cs` | Нужна правка | Методы `LocalPlayer.GetPosition()` и `GetRotation()` перенесли в `LocalPlayer.CharacterController`. Метод `GetPlaySpaceScale()` остался прежним. |
| `PropDestroyer.cs` | Нужна правка | Замените `prop.RootTransform` на `prop.GetRootTransform()`. |
| `SimpleLogger.cs` | В основном работает | Вызов `System.IO.Path.GetFileNameWithoutExtension(filePath)` лишь обрабатывает строку и компилируется успешно, однако валидатор выдаёт для `System.IO.Path` ошибку `CVR0003`. Замените его небольшим вспомогательным методом с `LastIndexOf`, чтобы устранить ошибку. |
| `SmallWorld.cs` | Работает | Уже использует `GetPlaySpaceScale()`. |
| `TextWall.cs` | Нужна правка | Свойство `player.Username` встречается в четырёх местах (`AddGlobalUserText`, `AddPlayerJoinedMessage`, `AddPlayerLeftMessage`, `AddPlayerRespawnedMessage`). В каждом из них нужно использовать `player.GetUsername()`. |

### Правки для текущей версии CCK [#required-edits-for-current-cck]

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

Строки для `PlayerClone.cs` показывают форму вызовов. Имена переменных в пакете могут отличаться. Если скрипт также упаковывает сетевые сообщения через `BufferReaderWriter`, обновите работу с буферами согласно таблице в начале страницы.

### Сверка с результатами валидатора песочницы [#cross-reference-against-the-sandbox-validator]

При проверке исходного `TextWall.cs` в [валидаторе скриптов](validator.mdx) компиляция завершается ошибкой `CS1061` ('Player' does not contain a definition for 'Username') в каждом из четырёх мест обращения к свойству. Также выводится информационная строка `Game events detected: OnPlayerJoined, OnPlayerLeft, OnPlayerRespawned`. После правок остаётся только эта информационная строка о событиях.

## Простой список разрешённых пользователей [#simple-whitelist]

Небольшой пример ограничения доступа к игровому объекту или выполнения функции обратного вызова по списку идентификаторов пользователей. Такой подход подходит для выдачи предметов в награду, доступа к интерфейсу администратора или показа отладочных панелей только разработчикам.

### Исходный фрагмент (устарел) [#original-snippet-outdated]

В опубликованном фрагменте используется старое свойство `Player.UserId`, поэтому код не компилируется с текущей версией CCK.

```csharp
if (whitelist == _localPlayer.UserId) { ... }
```

Свойство заменено методом `GetUserId()`, которому по-прежнему требуется разрешение мира `AccessUserIdentity`. Без него игра возвращает нулевой GUID (`00000000-0000-0000-0000-000000000000`) вместо действительного идентификатора. Поэтому мир должен сначала запросить разрешение.

### Исправленный вариант (текущий CCK) [#fixed-version-current-cck]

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
    private bool _checkNextFrame;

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
        // Right after the player presses Apply, GetUserId() still answers with the
        // previous choice, so run the check on the next frame.
        if (WorldPermissions.CurrentPermissions.AccessUserIdentity) _checkNextFrame = true;
    }

    private void Update()
    {
        if (!_checkNextFrame) return;
        _checkNextFrame = false;
        WhitelistCheck();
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

В этом варианте свойство `UserId` заменено методом `GetUserId()`, а однократный запрос `WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true })` позволяет после получения разрешения получать через `GetUserId()` действительный идентификатор вместо нулевого GUID. Когда игрок подтверждает запрос, `OnWorldPermissionsChanged()` планирует проверку списка на следующий кадр, поскольку внутри этого вызова `GetUserId()` всё ещё возвращает результат согласно предыдущему выбору игрока. Если игрок отклоняет запрос, доступ по списку остаётся закрытым без дополнительных сообщений. Проверки на null, пустую строку и нулевой GUID позволяют досрочно завершить метод без лишних записей в журнале.

### Использование в другом скрипте [#consuming-from-another-script]

```csharp
using UnityEngine;
using WasmScripting;

// World script. Shows the admin UI once the Whitelist has confirmed the local player.
public partial class AdminPanel : WasmBehaviour
{
    public Whitelist whitelist;
    public GameObject adminUi;

    private bool _shown;

    private void Update()
    {
        // The answer can arrive well after Start (the player may still be looking at
        // the permission prompt), so keep checking the cached flag until it is true.
        if (_shown || whitelist == null || !whitelist.IsWhitelisted) return;
        _shown = true;
        if (adminUi != null) adminUi.SetActive(true);
    }
}
```

Свойство `Whitelist.IsWhitelisted` хранит результат проверки, поэтому другие скрипты могут читать его каждый кадр с небольшими затратами до получения ответа.

## Разрешения для примеров [#permissions-reminder]

Разрешение требуется только для примера со списком разрешённых пользователей. Скрипты мира Gimmicks `NetworkManager` и `TextWall` вызывают `GetUsername()`, который работает без разрешения. В примере со списком вызывается `GetUserId()`. Для него нужно разрешение `AccessUserIdentity`, без которого возвращается нулевой GUID, поэтому мир должен запросить этот флаг. На странице [Разрешения мира](world-permissions.md) описано, что видит игрок, как обрабатывается частичное подтверждение запроса и как повторно проверить его отображение.

## См. также [#related]

Вставьте любой из приведённых выше скриптов в [валидатор скриптов](validator.mdx), чтобы увидеть, какие ошибки возникают с текущей версией CCK. На странице [Соглашения API](api-conventions.md) объясняется переход от свойств к методам `Get*()`, в [журнале изменений CCK](changelog/index.md) указано, когда изменился каждый API, а на странице [События](events.md) описаны используемые в этих примерах события игроков, предметов и сети.
