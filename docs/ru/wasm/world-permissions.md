---
title: Разрешения мира
description: Какие дополнительные разрешения скрипт мира ChilloutVR может запросить у пользователя для доступа к идентификатору, файловому хранилищу и доменам HTTPS, а также для задания квоты.
tags: [wasm, permissions, world]
source: "WasmScripting.WorldPermissionsManager (Assembly-CSharp.dll)"
sourceHash: "8ccc267f9785"
---

Некоторые возможности скрипта мира доступны только с согласия пользователя. Через `WorldPermissions.Request(...)` скрипт запрашивает реальный идентификатор пользователя, доступ к файловому хранилищу и квоту, чтение необработанных файлов или список доменов HTTPS. Пользователь проверяет запрос на странице разрешений. Решения сохраняются отдельно для каждого мира в `ChilloutVR/WorldData/{worldId}/WasmPermissions.json` в папке локальных данных приложения. Этот API есть только в компоновщике для миров, поэтому он недоступен предметам и аватарам.

## Набор разрешений

В модуле WASM набор представлен типом `WasmScripting.WorldPermissions` (`WasmScripting.WorldPermissions`), а у хоста типом `WasmWorldPermissions`.

| Поле | Значение по умолчанию в модуле WASM | Действие |
| --- | --- | --- |
| `AccessUserIdentity` | `false` | Без разрешения `Player.GetUserId()` возвращает `Guid.Empty` в виде строки. Для `GetUsername()` разрешение не требуется. |
| `FileStorageApiAllowed` | `false` | Без разрешения любой вызов `FileStorage` вызывает исключение. |
| `FileStorageReadRawFiles` | `false` | Если файл не найден в хранилище, разрешение позволяет прочитать обычный файл, который пользователь поместил в папку мира `LocalStorage`. В текущей сборке игры разрешение нужно и для создания нового файла. Подробнее об этом на странице [Файловое хранилище](file-storage.md#differences-in-the-current-game-build). |
| `FileStorageStorageLimit` | `4194304` (4 МБ) | Квота в байтах. |
| `HttpApiAllowed` | `false` | Значение сохраняется и рассылается. В этой сборке у хоста нет привязки для HTTP. |
| `HttpAllowedDomains` | нет | Каждая запись должна начинаться с `https://`. Иначе запрос вызовет исключение с сообщением "only https protocol is allowed in http api". |

У хоста свой начальный набор разрешений. Если у мира нет сохранённого файла, хост создаёт новый `WasmWorldPermissions`. Все флаги в нём выключены, а квота хранилища равна нулю, пока пользователь не применит запрос.

## Как обрабатывается запрос

1. Загрузка мира. При событии `CVRGameEventSystem.World.OnWorldLoad` для пользовательского мира `WorldPermissionsManager` загружает `WasmPermissions.json` (при отсутствии файла берёт пустой набор), вызывает `OnPermissionsChanged` и сбрасывает флаг показа запроса за сеанс. Виртуальные машины мира, в которых определён `OnWorldPermissionsChanged`, получают текущее состояние.
2. Запрос. Скрипт вызывает `WorldPermissions.Request(permissions)`. За вызовом стоит функция хоста `WorldPermissions_fn_Request_1(structPtr)` в модуле `CVR`, привязанная только в компоновщике для миров. Она читает `WorldPermissionsMarshalStruct` из памяти модуля WASM и преобразует структуру.
3. Сравнение. `RequestNewPermissions` открывает страницу, только если за этот сеанс запрос ещё не показывали и запрошенный набор отличается от текущего (`IsContentsSame`). За одну загрузку мира окно запроса разрешений может появиться максимум один раз.
4. Проверка. На странице `WasmPermissionsPage` есть переключатель для каждого флага, ползунок квоты, список запрошенных доменов только для чтения, кнопка открытия папки хранилища и кнопка Apply.
5. Сохранение. При нажатии Apply метод `AcceptPermissions` записывает `WasmPermissions.json`. Если разрешения сохраняются для текущего мира, он вызывает `OnPermissionsChanged` и заменяет `CurrentPermissions`.
6. Рассылка. Виртуальная машина вызывает экспортированную функцию модуля WASM `CVR_WorldPermissions_OnWorldPermissionsChanged(structPtr)`. Модуль рассылает событие всем компонентам, в которых определён `OnWorldPermissionsChanged`. На событие подписываются только виртуальные машины миров.

## Ползунок квоты

На странице `WasmPermissionsPage` у ползунка 46 фиксированных значений от 1 КБ до 16 ГБ (`17179869184` байт).

## Файлы на диске

```text
<LocalApplicationData>/ChilloutVR/WorldData/{worldId}/
  WasmPermissions.json      permission decisions
  LocalStorage/             FileStorage data (*.wasmdata) and raw user files
```

`{worldId}` содержит идентификатор опубликованного мира. Устройство хранилища описано на странице [Файловое хранилище](file-storage.md).

## Связь с проверками доступа

Разрешения мира дополняют разделение компоновщиков и проверки владельца и области доступа, описанные на странице [Разрешения и контроль доступа](permissions.md). Выдать предмету или аватару доступ к файловому хранилищу через разрешения мира нельзя, поскольку в компоновщике для предметов вообще нет функций `FileStorage`.

## Чтение текущих разрешений

Модуль WASM получает текущий набор через `WorldPermissions.CurrentPermissions`. Обычно достаточно запросить разрешения один раз и обработать результат в `OnWorldPermissionsChanged`. Это событие также один раз срабатывает при загрузке мира и передаёт сохранённое состояние.

```csharp
using WasmScripting;

public partial class SaveSystem : WasmBehaviour
{
    void Start()
    {
        WorldPermissions.Request(new WorldPermissions {
            FileStorageApiAllowed = true,
            FileStorageReadRawFiles = true,
            FileStorageStorageLimit = 1024 * 1024,
        });
    }

    void OnWorldPermissionsChanged()
    {
        if (WorldPermissions.CurrentPermissions.FileStorageApiAllowed) LoadGame();
    }

    void LoadGame() { }
}
```

## Исходный код

| Тип | Назначение |
|------|------|
| `WasmWorldPermissions` | Набор разрешений на стороне хоста. |
| `WorldPermissionsManager` | Загрузка и сохранение разрешений, показ запроса один раз за сеанс. |
| `WorldPermissionsBindings` | `WorldPermissions_fn_Request_1`. |
| `WorldPermissionsMarshalStruct` | Структура обмена между модулем WASM и хостом, проверка `https://`. |
| `WasmPermissionsPage` | Интерфейс и набор значений ползунка. |
| `WasmScripting.WorldPermissions` | API модуля WASM. |

## Связанные страницы

На странице [Разрешения и контроль доступа](permissions.md) описаны проверки, которые выполняются всегда, а на странице [Файловое хранилище](file-storage.md) описан API, доступ к которому дают эти разрешения. Для [сетевого обмена](networking.md) в пределах одного экземпляра мира разрешения мира не нужны.
