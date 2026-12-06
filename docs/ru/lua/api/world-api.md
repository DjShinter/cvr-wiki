---
title: "WorldAPI"
description: "Глобальный объект WorldAPI и тип World для получения идентификатора и изображения текущего мира."
tags: [lua, api, world]
source: "ABI_RC.API.World (Assembly-CSharp.dll)"
sourceHash: "f84111cdef54"
---

Свойство `WorldAPI.CurrentWorld` возвращает объект текущего мира, через который можно только получить идентификатор мира и запросить его изображение.

## Статические свойства [#static-properties]

| Имя | Описание |
| --- | --- |
| `CurrentWorld : World` | Текущий мир ([World](#world)). |

## World [#world]

### Свойства [#properties]

| Свойство | Описание |
| --- | --- |
| `WorldID : string` | Идентификатор ресурса мира. |

### Изображение мира [#world-picture]

| Метод | Описание |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Запрашивает изображение мира. Передайте `true`, чтобы получить `Texture` вместо `Texture2D`. |
| `callback(texture, worldId)` | Получает текстуру (или `nil`, если скачать её не удалось) и идентификатор мира. |

Запрос изображения выполняется так же, как в примере [«Изображения профиля и аватара»](../examples/player-profile-picture).
