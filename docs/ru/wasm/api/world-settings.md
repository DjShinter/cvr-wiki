---
title: Настройки мира
description: "CVR.WorldSettings позволяет скрипту мира скрыть предметы или удалённых игроков от локального пользователя."
tags: [wasm, api, world]
source: "CVR.WorldSettings (Assembly-CSharp.dll)"
sourceHash: "afa8fe9db9c4"
---

Через `CVR.WorldSettings` скрипт мира может скрыть от локального пользователя предметы или других игроков, например на время постановочной сцены. Два рабочих метода API, `SetPropVisibility(bool)` и `SetPlayerVisibility(bool)`, меняют и то, что видит локальный пользователь, и то, какие действия ему доступны. Привязки есть только у скриптов мира, поэтому в скриптах предметов и аватаров на месте импортов стоят заглушки и вызовы не дают эффекта.

## Объявление [#shape]

```csharp
namespace CVR
{
    public static class WorldSettings
    {
        public static void SetPropVisibility(bool visible);
        public static void SetPlayerVisibility(bool visible);
    }
}
```

В заглушке также перечислены `SetPropUsability`, `SetPenVisibility` и `SetPenUsability`, но все три метода закомментированы и не имеют привязок хоста, поэтому вызвать их нельзя.

## Привязки хоста [#host-bindings]

| Импорт (модуль `CVR`) | Владелец | Область доступа | Вызов в игре |
| --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | Any | Any | `SpawnableManager.SetSpawnableVisibility(visible)` |
| `WorldSettings_fn_SetPlayerVisibility_1` | Any | Any | `CVRPlayerManager.Instance.SetRemotePlayerVisibility(visible)` |

Скриптам мира эти методы доступны благодаря `BindingManager.BindWorld`, который регистрирует `WorldSettingsBindings`. При вызове `BindProp` такой регистрации нет. Подробнее о различиях между компоновщиками см. в [справочнике API](index.md#world-linker-versus-prop-linker).

## Видимость предметов [#prop-visibility]

```csharp
WorldSettings.SetPropVisibility(false);   // hide props, block spawning
WorldSettings.SetPropVisibility(true);    // restore
```

Как сказано в документации заглушки, при отключённой видимости локальный пользователь не может размещать предметы и не видит предметов, которые разместили другие игроки. Уже размещённые предметы становятся неактивными, но остаются загруженными, а скачивание предметов и создание их экземпляров приостанавливаются.

Настройка действует отдельно на каждом клиенте, но скрипт мира выполняется на всех клиентах. Поэтому вызов без условия применит настройку на устройстве каждого игрока в экземпляре мира.

## Видимость игроков [#player-visibility]

```csharp
WorldSettings.SetPlayerVisibility(false); // hide remote players and their voice
```

Как сказано в документации заглушки, при отключённой видимости локальный пользователь не видит других игроков и не может общаться голосом, хотя остальные по-прежнему его видят. На предметы и ручки для рисования эта настройка не влияет.

## Примечания [#notes]

Храните заданные значения в полях скрипта, поскольку у этих настроек нет ни метода чтения, ни события изменения.

Когда мир выгружается, `WorldLoader` восстанавливает видимость предметов и игроков, поэтому настройка не переносится в следующий мир. До выгрузки мира она действует, пока скрипт её не изменит. По окончании сцены снова включите видимость, передав `true`.

## Исходный код [#source]

| Тип | Роль |
| --- | --- |
| `CVR.WorldSettings` | API C# и закомментированные методы. |
| `WasmScripting.WorldSettingsBindings` | Привязка хоста в CCK. |
| `WorldSettingsBindings` | Привязка хоста в игре. |

## См. также [#related]

См. также страницы [«Функции хоста CVR»](cvr-bindings.md) и [«Разрешения и контроль доступа»](../permissions.md).
