---
title: "SpawnableAPI"
description: "Глобальный объект SpawnableAPI и объект Spawnable: списки предметов, их идентификаторы, сведения об игроках, разместивших предметы, и изображения."
tags: [lua, api, props]
source: "ABI_RC.API.Spawnable (Assembly-CSharp.dll)"
sourceHash: "a4798356247b"
---

`SpawnableAPI` возвращает список предметов в экземпляре мира. Через каждый объект [Spawnable](#spawnable) доступны идентификаторы предмета, разместивший его игрок, корневой объект и запрос изображения. API не позволяет размещать предметы, но скрипт может реагировать на их размещение и удаление через [события предметов](./events#spawnable-events).

Скрипт предмета может удалить сам предмет. Загрузите модуль CCK через `require("CVR.CCK")`, найдите компонент `CVRSpawnable` предмета вызовом `gameObject.GetComponentInParent("ABI.CCK.Components.CVRSpawnable")` и вызовите на нём `Delete()`. На клиенте игрока, разместившего предмет, вызов удаляет его для всех, а на любом другом клиенте лишь скрывает предмет для этого игрока.

## Статические свойства [#static-properties]

| Имя | Описание |
| --- | --- |
| `AllSpawnables : List<Spawnable>` | Все предметы в экземпляре мира. |
| `MySpawnables : List<Spawnable>` | Предметы, размещённые локальным игроком. |
| `OthersSpawnables : List<Spawnable>` | Предметы, размещённые удалёнными игроками. |

## Spawnable [#spawnable]

Объект `Spawnable` можно получить через `SpawnableAPI` или из списка `Player.Spawnables` объекта [Player](./player-api#player).

### Свойства [#properties]

| Свойство | Описание |
| --- | --- |
| `SpawnableID : string` | Идентификатор ресурса предмета. |
| `SpawnableInstanceID : string` | Идентификатор размещённого экземпляра, позволяющий различать несколько копий одного предмета. |
| `IsSpawnedByMe : bool` | Разместил ли предмет локальный игрок. |
| `Spawner : Player` | [Игрок](./player-api#player), разместивший предмет. |
| `RootGameObject : GameObject` | Корневой GameObject предмета. |
| `RootTransform : Transform` | Компонент Transform корневого объекта предмета. |

Корневые объекты чужих предметов считаются внешним контентом, поэтому их можно читать, но нельзя изменять. Это правило описано на странице [«Контекст и разрешения»](./context-and-permissions).

### Изображение предмета [#spawnable-picture]

| Метод | Описание |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Запрашивает изображение предмета. Передайте `true`, чтобы получить `Texture` вместо `Texture2D`. |
| `callback(texture, spawnableId)` | Вызывается с текстурой (или `nil`, если скачать её не удалось) и идентификатором предмета. |

Запрос работает так же, как в примере [«Изображения профиля и аватара»](../examples/player-profile-picture).
