---
title: Настройки мира
description: "CVR.WorldSettings позволяет скрипту мира скрывать предметы или удалённых игроков для локального пользователя."
tags: [wasm, api, world]
source: "CVR.WorldSettings (Assembly-CSharp.dll)"
sourceHash: "afa8fe9db9c4"
---

Через `CVR.WorldSettings` скрипт мира может скрыть предметы или других игроков для локального пользователя, например на время постановочной сцены. У этого API два рабочих метода, `SetPropVisibility(bool)` и `SetPlayerVisibility(bool)`. Оба меняют то, что локальный пользователь видит и может делать. Привязки есть только у скриптов мира. В скриптах предметов и аватаров эти импорты заменены заглушками, и вызовы ничего не делают.

## Объявление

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

В заглушке также есть `SetPropUsability`, `SetPenVisibility` и `SetPenUsability`. Эти методы закомментированы и не имеют привязок на стороне хоста, поэтому вызвать их нельзя.

## Привязки хоста

| Импорт (модуль `CVR`) | Владелец | Область доступа | Вызов в игре |
| --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | Any | Any | `SpawnableManager.SetSpawnableVisibility(visible)` |
| `WorldSettings_fn_SetPlayerVisibility_1` | Any | Any | `CVRPlayerManager.Instance.SetRemotePlayerVisibility(visible)` |

Только `BindingManager.BindWorld` регистрирует `WorldSettingsBindings`. В `BindProp` такой регистрации нет, поэтому методы доступны лишь скриптам мира. См. [справочник API](index.md#world-linker-versus-prop-linker).

## Видимость предметов

```csharp
WorldSettings.SetPropVisibility(false);   // hide props, block spawning
WorldSettings.SetPropVisibility(true);    // restore
```

Согласно документации заглушки, пока видимость предметов выключена, локальный пользователь не может размещать предметы и не видит предметы, размещённые другими. Уже размещённые предметы отключаются, но остаются загруженными. Скачивание предметов и создание их экземпляров приостанавливаются.

Настройка действует отдельно на каждом клиенте. Скрипт мира запускается на всех клиентах, поэтому вызов без условия применит настройку ко всем в экземпляре мира, у каждого на его устройстве.

## Видимость игроков

```csharp
WorldSettings.SetPlayerVisibility(false); // hide remote players and their voice
```

Согласно документации заглушки, пока видимость игроков выключена, локальный пользователь не видит других пользователей и не может общаться голосом. Остальные по-прежнему его видят. На предметы и ручки для рисования настройка не влияет.

## Примечания

У обеих настроек нет метода чтения и события изменения, поэтому храните заданные значения в своих полях.

При выгрузке мира `WorldLoader` восстанавливает видимость предметов и игроков, поэтому настройка не переносится в следующий мир. В пределах вашего мира она действует, пока вы её не измените. После постановочной сцены снова задайте значение видимости `true`.

## Исходный код

| Тип | Роль |
| --- | --- |
| `CVR.WorldSettings` | API C# и закомментированные методы. |
| `WasmScripting.WorldSettingsBindings` | Привязка хоста в CCK. |
| `WorldSettingsBindings` | Привязка хоста в игре. |

## См. также

См. [функции хоста CVR](cvr-bindings.md) и [разрешения](../permissions.md).
