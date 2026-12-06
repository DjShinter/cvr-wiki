---
title: "SpawnableAPI"
description: "Глобальный объект SpawnableAPI и тип Spawnable для получения списка предметов, их идентификаторов и изображений, а также сведений о том, кто разместил каждый предмет."
tags: [lua, api, props]
source: "ABI_RC.API.Spawnable (Assembly-CSharp.dll)"
sourceHash: "6c7e2df573be"
---

`SpawnableAPI` возвращает список предметов в экземпляре мира. Через объект [Spawnable](#spawnable) можно узнать идентификаторы предмета, получить его корневой объект и ссылку на игрока, который его разместил, а также запросить изображение. В API Lua нет функций для размещения или удаления предметов, но скрипт может обрабатывать [события размещения и удаления предметов](./events#spawnable-events).

## Статические свойства [#static-properties]

| Имя | Описание |
| --- | --- |
| `AllSpawnables : List<Spawnable>` | Все предметы в экземпляре мира. |
| `MySpawnables : List<Spawnable>` | Предметы, которые разместил локальный игрок. |
| `OthersSpawnables : List<Spawnable>` | Предметы, которые разместили удалённые игроки. |

## Spawnable [#spawnable]

Объект `Spawnable` доступен через `SpawnableAPI` или в списке `Player.Spawnables` объекта [Player](./player-api#player).

### Свойства [#properties]

| Свойство | Описание |
| --- | --- |
| `SpawnableID : string` | Идентификатор ресурса предмета. |
| `SpawnableInstanceID : string` | Идентификатор экземпляра, по которому можно различать несколько копий одного предмета. |
| `IsSpawnedByMe : bool` | Разместил ли предмет локальный игрок. |
| `Spawner : Player` | Игрок ([Player](./player-api#player)), который разместил предмет. |
| `RootGameObject : GameObject` | Корневой GameObject предмета. |
| `RootTransform : Transform` | Компонент Transform корневого объекта предмета. |

Корневые объекты предметов, размещённых другими игроками, относятся к внешнему контенту, поэтому доступны только для чтения. Условия доступа описаны на странице [«Контекст и разрешения»](./context-and-permissions).

### Изображение предмета [#spawnable-picture]

| Метод | Описание |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Запрашивает изображение предмета. Передайте `true`, чтобы получить `Texture` вместо `Texture2D`. |
| `callback(texture, spawnableId)` | Получает текстуру (или `nil`, если скачать её не удалось) и идентификатор предмета. |

Запрос изображения выполняется так же, как в примере [«Изображения профиля и аватара»](../examples/player-profile-picture).
