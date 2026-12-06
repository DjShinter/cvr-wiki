---
title: Разрешения мира
description: Дополнительные разрешения, которые скрипт мира ChilloutVR может запросить у пользователя, в том числе на получение идентификатора пользователя, работу с файловым хранилищем в пределах квоты и доступ к доменам HTTPS.
tags: [wasm, permissions, world]
source: "WasmScripting.WorldPermissionsManager (Assembly-CSharp.dll)"
sourceHash: "8ccc267f9785"
---

Некоторые возможности скрипта мира доступны только с согласия пользователя. Через `WorldPermissions.Request(...)` скрипт может запросить доступ к действительному идентификатору пользователя, файловому хранилищу с заданной квотой или доменам HTTPS из списка в запросе, а также разрешение на чтение необработанных файлов. Пользователь просматривает запрос на странице разрешений, а игра сохраняет принятое решение отдельно для каждого мира в файле `ChilloutVR/WorldData/{worldId}/WasmPermissions.json` в каталоге локальных данных приложения. Поскольку привязки этого API есть только в компоновщике для миров, скрипты предметов и аватаров им воспользоваться не могут.

## Набор разрешений [#the-permission-set]

На стороне модуля WASM скрипт работает с набором разрешений типа `WasmScripting.WorldPermissions`. На границе модуля и хоста типу `WasmScripting.WorldPermissions` соответствует `WasmWorldPermissions`.

| Поле | Значение по умолчанию в модуле WASM | Действие |
| --- | --- | --- |
| `AccessUserIdentity` | `false` | Без разрешения `Player.GetUserId()` возвращает `Guid.Empty` в виде строки. Для `GetUsername()` разрешение не требуется. |
| `FileStorageApiAllowed` | `false` | Без разрешения любой вызов `FileStorage` вызывает исключение. |
| `FileStorageReadRawFiles` | `false` | Если файл не найден в хранилище, разрешение позволяет прочитать обычный файл, который пользователь поместил в папку мира `LocalStorage`. В текущей сборке игры разрешение нужно и для создания нового файла. Подробнее об этом на странице [Файловое хранилище](file-storage.md#differences-in-the-current-game-build). |
| `FileStorageStorageLimit` | `4194304` (4 МБ) | Квота в байтах. |
| `HttpApiAllowed` | `false` | Значение сохраняется и рассылается. В этой сборке у хоста нет привязки для HTTP. |
| `HttpAllowedDomains` | нет | Каждая запись должна начинаться с `https://`. Иначе запрос вызовет исключение с сообщением "only https protocol is allowed in http api". |

Начальное состояние на стороне хоста отличается от значений по умолчанию в модуле WASM. Если для мира ещё нет сохранённого файла разрешений, хост создаёт новый набор `WasmWorldPermissions`. Пока пользователь не применит запрос, в этом наборе все флаги отключены, а квота хранилища равна нулю.

## Обработка запроса [#request-flow]

1. Загрузка мира. При загрузке пользовательского мира событие `CVRGameEventSystem.World.OnWorldLoad` запускает обработку разрешений. `WorldPermissionsManager` загружает `WasmPermissions.json` (при отсутствии файла используется пустой набор), затем вызывает `OnPermissionsChanged` и сбрасывает флаг, по которому определяется, показывали ли уже запрос в этом сеансе. Текущее состояние получают виртуальные машины мира, в которых определён `OnWorldPermissionsChanged`.
2. Запрос разрешений. Когда скрипт вызывает `WorldPermissions.Request(permissions)`, запрос передаётся функции хоста `WorldPermissions_fn_Request_1(structPtr)` в модуле `CVR`, для которой есть привязка только в компоновщике для миров. Функция считывает `WorldPermissionsMarshalStruct` из памяти модуля WASM и преобразует эту структуру.
3. Сравнение наборов. Метод `RequestNewPermissions` открывает страницу разрешений, если в этом сеансе окно запроса ещё не появлялось и новый набор отличается от текущего по результатам проверки `IsContentsSame`. Поэтому после каждой загрузки мира окно запроса разрешений может появиться не более одного раза.
4. Просмотр запроса. На странице `WasmPermissionsPage` каждому флагу соответствует переключатель, а квота задаётся ползунком. Список запрошенных доменов отображается в виде текста только для чтения. Отдельная кнопка открывает папку хранилища, а кнопка Apply применяет разрешения.
5. Сохранение разрешений. При нажатии кнопки Apply метод `AcceptPermissions` записывает набор в `WasmPermissions.json`. Если запись относится к текущему миру, метод вызывает `OnPermissionsChanged` и заменяет `CurrentPermissions`.
6. Рассылка события. Виртуальная машина вызывает экспортируемую функцию модуля WASM `CVR_WorldPermissions_OnWorldPermissionsChanged(structPtr)`, после чего модуль рассылает событие всем компонентам, в которых определён `OnWorldPermissionsChanged`. На это событие подписаны только виртуальные машины миров.

## Ползунок квоты [#storage-slider]

Ползунок на странице `WasmPermissionsPage` позволяет выбрать одно из 46 фиксированных значений квоты в диапазоне от 1 КБ до 16 ГБ (`17179869184` байт).

## Файлы на диске [#files-on-disk]

```text
<LocalApplicationData>/ChilloutVR/WorldData/{worldId}/
  WasmPermissions.json      permission decisions
  LocalStorage/             FileStorage data (*.wasmdata) and raw user files
```

Часть пути `{worldId}` соответствует идентификатору опубликованного мира. Подробнее структура хранилища описана на странице [Файловое хранилище](file-storage.md).

## Связь с проверками доступа [#relation-to-access-checks]

Разрешения мира дополняют разделение API по компоновщикам и проверки владельца и области доступа, описанные на странице [Разрешения и контроль доступа](permissions.md). В компоновщике для предметов отсутствуют функции `FileStorage`, поэтому разрешения мира не дают предметам и аватарам доступа к файловому хранилищу.

## Текущие разрешения [#reading-the-current-state]

Текущий набор доступен модулю WASM через `WorldPermissions.CurrentPermissions`. Обычно скрипт запрашивает разрешения один раз, а затем обрабатывает результат в `OnWorldPermissionsChanged`. При загрузке мира это событие также срабатывает один раз, чтобы передать сохранённое состояние.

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

## Исходный код [#source]

| Тип | Назначение |
|------|------|
| `WasmWorldPermissions` | Набор разрешений на стороне хоста. |
| `WorldPermissionsManager` | Загрузка и сохранение разрешений, показ запроса один раз за сеанс. |
| `WorldPermissionsBindings` | `WorldPermissions_fn_Request_1`. |
| `WorldPermissionsMarshalStruct` | Структура обмена между модулем WASM и хостом, проверка `https://`. |
| `WasmPermissionsPage` | Интерфейс и набор значений ползунка. |
| `WasmScripting.WorldPermissions` | API модуля WASM. |

## См. также [#related]

Проверки, которые действуют независимо от решения пользователя, описаны на странице [Разрешения и контроль доступа](permissions.md), а API, который открывается после выдачи разрешений, представлен на странице [Файловое хранилище](file-storage.md). Для [сетевого обмена](networking.md) в пределах одного экземпляра мира запрашивать разрешения мира не требуется.
