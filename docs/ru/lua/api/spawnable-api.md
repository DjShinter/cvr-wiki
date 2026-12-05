---
title: "SpawnableAPI"
description: "Глобальный объект SpawnableAPI и объект Spawnable. Списки предметов, их идентификаторы, игроки, разместившие предметы, и изображения."
tags: [lua, api, props]
source: "ABI_RC.API.Spawnable (Assembly-CSharp.dll)"
sourceHash: "6c7e2df573be"
---

Через `SpawnableAPI` можно получить список предметов в экземпляре мира. Объект [Spawnable](#spawnable) позволяет узнать идентификаторы предмета, найти игрока, который его разместил, получить корневой объект и запросить изображение. В Lua API нет функций для размещения и удаления предметов, но вы можете реагировать на эти действия через [события размещаемых объектов](./events#spawnable-events).

## Статические свойства

| Имя | Описание |
| --- | --- |
| `AllSpawnables : List<Spawnable>` | Все предметы в экземпляре мира. |
| `MySpawnables : List<Spawnable>` | Предметы, которые разместил локальный игрок. |
| `OthersSpawnables : List<Spawnable>` | Предметы, которые разместили удалённые игроки. |

## Spawnable

Получить `Spawnable` можно через `SpawnableAPI` или через свойство `Player.Spawnables` объекта [Player](./player-api#player).

### Свойства

| Свойство | Описание |
| --- | --- |
| `SpawnableID : string` | Идентификатор ресурса предмета. |
| `SpawnableInstanceID : string` | Идентификатор экземпляра, по которому можно различать несколько копий одного предмета. |
| `IsSpawnedByMe : bool` | Разместил ли предмет локальный игрок. |
| `Spawner : Player` | Игрок ([Player](./player-api#player)), который разместил предмет. |
| `RootGameObject : GameObject` | Корневой GameObject предмета. |
| `RootTransform : Transform` | Компонент Transform корневого объекта предмета. |

Корневые объекты чужих предметов считаются внешним контентом и доступны только для чтения. Правило описано на странице [«Контекст и разрешения»](./context-and-permissions).

### Изображение предмета

| Метод | Описание |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Запрашивает изображение предмета. Передайте `true`, чтобы получить `Texture` вместо `Texture2D`. |
| `callback(texture, spawnableId)` | Получает текстуру (или `nil`, если скачать её не удалось) и идентификатор предмета. |

Запрос работает так же, как в примере [«Изображения профиля и аватара»](../examples/player-profile-picture).
