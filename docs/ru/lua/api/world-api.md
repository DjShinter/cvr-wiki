---
title: "WorldAPI"
description: "Глобальный объект WorldAPI и объект World. Идентификатор и изображение текущего мира."
tags: [lua, api, world]
source: "ABI_RC.API.World (Assembly-CSharp.dll)"
sourceHash: "f84111cdef54"
---

`WorldAPI.CurrentWorld` возвращает мир, в котором вы сейчас находитесь. Этот API позволяет узнать идентификатор мира и запросить его изображение.

## Статические свойства

| Имя | Описание |
| --- | --- |
| `CurrentWorld : World` | Текущий мир ([World](#world)). |

## World

### Свойства

| Свойство | Описание |
| --- | --- |
| `WorldID : string` | Идентификатор ресурса мира. |

### Изображение мира

| Метод | Описание |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Запрашивает изображение мира. Передайте `true`, чтобы получить `Texture` вместо `Texture2D`. |
| `callback(texture, worldId)` | Получает текстуру (или `nil`, если скачать её не удалось) и идентификатор мира. |

Запрос работает так же, как в примере [«Изображения профиля и аватара»](../examples/player-profile-picture).
