---
title: Функции хоста CVR
description: Все импорты модуля WASM для CVR (Player, Avatar, AvatarPoint, LocalPlayer, Networking, Portal, Prop, WasmUtils, World, WorldSettings, WorldPermissions, FileStorage) с указанием компоновщиков и проверок доступа.
tags: [wasm, api, cvr]
source: "WasmScripting.PlayerBindings (Assembly-CSharp.dll)"
sourceHash: "0faae41ce16c"
---

Скрипты обращаются к API ChilloutVR через модуль импорта `CVR`. Он охватывает игроков, предметы, сетевой обмен, файловое хранилище и другие возможности. В модуле 226 функций хоста, написанных вручную, с именами вроде `Player_fn_GetUserId_1`. World, WorldSettings, WorldPermissions и FileStorage привязаны только в скриптах миров. Остальные привязки доступны в мирах, предметах и аватарах. Большинство методов чтения обходятся без `CheckAccess`, а методы изменения проверяют владельца и область доступа.

Таблицы ниже относятся к CCK 4.0.3-Preview.2-WASM (модуль WASM 0.0.86) и сборке игры из ветки public-scripting от 2026-11-28 (сборка 27001621). Модуль CCK импортирует все 226 функций под теми же именами, что и в игре. Он также объявляет 12 импортов `CVRClone_*`, которых в игре нет. Поэтому код с `CVR.CVRClone` компилируется, а при выполнении во всех случаях вызывается заглушка (см. [Недоступный API](not-exposed.md#in-the-module-but-not-callable)).

## Как читать таблицы

Все импорты находятся в модуле `CVR`. Их имена имеют вид `<Type>_fn_<Method>_<n>` и `<Type>_get_<Property>_<n>` (см. [Справочник API](index.md#import-naming)).

В столбце «API C#» указан член, к которому вы обращаетесь в скрипте. Он объявлен в заглушках CCK в пространствах имён `CVR` и `WasmScripting` (`Assembly-CSharp.dll`). В столбцах «Владелец» и «Область доступа» приведены маски, передаваемые в `CheckAccess(owner, scope, targetScope)`. Метка `none` означает, что функция не вызывает `CheckAccess`. Если маска области доступа проверяется для дескриптора, переданного в аргументе, в ячейке указано имя аргумента, например `Self (target)`. Под заголовком каждого раздела указаны доступные компоновщики. Для функций, доступных только в компоновщике для миров, в скриптах предметов и аватаров подставляется заглушка, которая возвращает значение по умолчанию.

Любая из этих функций вызывает `InvalidOperationException`, если её вызвать вне главного потока Unity.

Учитывайте особенность аватаров, описанную в [справочнике API](index.md#world-linker-versus-prop-linker). В этой сборке игры скрипт аватара имеет контекст владельца `None`, поэтому при вызове любой функции с маской владельца возникает `WasmAccessDeniedException`, даже с маской `Any`. Из скрипта аватара работают только функции с меткой `none`.

## Player

Функции доступны во всех компоновщиках. Тип C# `CVR.Player`.

| Импорт | API C# | Владелец | Область доступа | Примечания |
| --- | --- | --- | --- | --- |
| `Player_fn_GetAllPlayers_1` | `Player.GetAllPlayers()` | none | none | Включает локального игрока |
| `Player_fn_GetRemotePlayers_1` | `Player.GetRemotePlayers()` | none | none | |
| `Player_fn_GetUserId_1` | `GetUserId()` | Any | Any | Возвращает `Guid.Empty`, если миру не выдано разрешение `AccessUserIdentity` |
| `Player_fn_GetUsername_1` | `GetUsername()` | Any | Any | Разрешения мира не проверяются |
| `Player_fn_GetNetworkId_1` | `GetNetworkId()` | none | none | Сетевой идентификатор типа `short`, по которому адресуются сетевые сообщения |
| `Player_fn_GetGameObject_1` | `GetGameObject()` | none | none | |
| `Player_fn_GetViewPoint_1` | `GetViewPoint()` | none | none | Возвращает `AvatarPoint` |
| `Player_fn_GetVoicePoint_1` | `GetVoicePoint()` | none | none | Возвращает `AvatarPoint` |
| `Player_fn_GetInitialHeight_1` | `GetInitialHeight()` | none | none | |
| `Player_fn_GetCurrentHeight_1` | `GetCurrentHeight()` | none | none | |
| `Player_fn_GetGravity_1` | `GetGravity()` | none | none | |
| `Player_fn_SetOriginPosition_1` | `SetOriginPosition(Vector3)` | Any | Any | Выбрасывает `NotImplementedException` |
| `Player_fn_SetOriginRotation_1` | `SetOriginRotation(Quaternion)` | Any | Any | Выбрасывает `NotImplementedException` |
| `Player_fn_GetWornAvatar_1` | `GetWornAvatar()` | none | none | Возвращает `CVR.Avatar` |
| `Player_fn_GetSpawnedProps_1` | `GetSpawnedProps()` | none | none | Возвращает `CVR.Prop[]` |

Для перемещения локального игрока используйте [LocalPlayer.CharacterController](character-controller.md) (`TeleportTo`, `SetPosition` и другие методы). Функции `SetOrigin*` из таблицы выше вызывают исключение.

## LocalPlayer

Функции доступны во всех компоновщиках. Тип C# `CVR.LocalPlayer`. Движением и физикой локального игрока управляет вложенный класс `LocalPlayer.CharacterController`. Он описан на странице [LocalPlayer.CharacterController](character-controller.md).

| Импорт | API C# | Владелец | Область доступа | Примечания |
| --- | --- | --- | --- | --- |
| `LocalPlayer_get_PlayerObject_1` | `LocalPlayer.PlayerObject` | none | none | Дескриптор `Player` для локального игрока |
| `LocalPlayer_fn_GetPlaySpaceScale_1` | `GetPlaySpaceScale()` | none | none | |
| `LocalPlayer_fn_GetPlaySpaceOffset_1` | `GetPlaySpaceOffset()` | none | none | |
| `LocalPlayer_fn_SetHeadHiddenCamera_1` | `SetHeadHiddenCamera(Camera, bool)` | Any | Self (camera) | Скрывает голову локального аватара для указанной камеры. Камера должна находиться в вашем контенте |
| `LocalPlayer_fn_Respawn_1` | `Respawn()` | Any | Any | |

Если вы переносите старый скрипт, замените вызовы `LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation`, `SetImmobilized`, `IgnoreCollision` и подобных функций. Из `LocalPlayer` они удалены, теперь их заменяют методы `LocalPlayer.CharacterController`.

## Avatar

Функции доступны во всех компоновщиках. Тип C# `CVR.Avatar`.

| Импорт | API C# | Владелец | Область доступа | Примечания |
| --- | --- | --- | --- | --- |
| `Avatar_fn_GetAllAvatars_1` | `Avatar.GetAllAvatars()` | none | none | |
| `Avatar_fn_GetCurrentAvatar_1` | `Avatar.GetCurrentAvatar()` | none | none | Возвращает аватар, на котором запущен скрипт. Вне аватара возвращает `null` |
| `Avatar_fn_GetWearer_1` | `GetWearer()` | none | none | |
| `Avatar_fn_GetName_1` | `GetName()` | none | none | |
| `Avatar_fn_GetContentId_1` | `GetContentId()` | none | none | |
| `Avatar_fn_GetRootObject_1` | `GetRootObject()` | none | none | |
| `Avatar_fn_GetRootTransform_1` | `GetRootTransform()` | none | none | |
| `Avatar_fn_SetCollisionExcludeLayers_1` | `SetCollisionExcludeLayers(LayerMask)` | Any | Any | Область доступа не ограничивает выбор аватара. Скрипт мира или предмета может задать слои для любого аватара |
| `Avatar_fn_GetCollisionExcludeLayers_1` | `GetCollisionExcludeLayers()` | none | none | |
| `Avatar_fn_ResetCollisionExcludeLayers_1` | `ResetCollisionExcludeLayers()` | Any | Any | |

## AvatarPoint

Функции доступны во всех компоновщиках. Тип C# `CVR.AvatarPoint` возвращают методы `Player.GetViewPoint()` и `GetVoicePoint()`. Ни одна из этих функций не вызывает `CheckAccess`.

| Импорт | API C# |
| --- | --- |
| `AvatarPoint_fn_GetPointTransform_1` | `GetPointTransform()` |
| `AvatarPoint_fn_GetPointPosition_1` | `GetPointPosition()` (мировые координаты) |
| `AvatarPoint_fn_GetLocalPointPosition_1` | `GetLocalPointPosition()` |
| `AvatarPoint_fn_GetRelativePointPosition_1` | `GetRelativePointPosition()` |
| `AvatarPoint_fn_GetPointRotation_1` | `GetPointRotation()` (мировые координаты) |
| `AvatarPoint_fn_GetLocalPointRotation_1` | `GetLocalPointRotation()` |
| `AvatarPoint_fn_GetRelativePointRotation_1` | `GetRelativePointRotation()` |
| `AvatarPoint_fn_GetPointForward_1` | `GetPointForward()` |
| `AvatarPoint_fn_GetPointRight_1` | `GetPointRight()` |
| `AvatarPoint_fn_GetPointUp_1` | `GetPointUp()` |

Ниже приведены сигнатуры из модуля CCK.

| API C# | Возвращаемое значение | Что возвращает игра |
| --- | --- | --- |
| `Transform GetPointTransform()` | `Transform` | Опорный Transform или `null`, если у аватара его нет (см. ниже) |
| `Vector3 GetPointPosition()` | Позиция в мировых координатах | Позиция опорного Transform или запасной точки, если опорного Transform нет |
| `Vector3 GetLocalPointPosition()` | Позиция в локальных координатах | Относительно кости головы для точки обзора или родительской кости точки голоса |
| `Vector3 GetRelativePointPosition()` | `Vector3` | Позиция точки за вычетом позиции корня аватара |
| `Quaternion GetPointRotation()` | Поворот в мировых координатах | |
| `Quaternion GetLocalPointRotation()` | Поворот в локальных координатах | |
| `Quaternion GetRelativePointRotation()` | `Quaternion` | Поворот точки относительно поворота корня аватара |
| `Vector3 GetPointForward()`, `GetPointRight()`, `GetPointUp()` | Направления в мировых координатах | Оси опорного Transform или запасной точки |

Эти точки создают `ABI_RC.Core.Player.AvatarTracking.PlayerAvatarPoint` и `AvatarHeadPoint` из `Assembly-CSharp.dll`. При загрузке аватара игра создаёт опорный Transform точки обзора как дочерний объект кости головы. Для точки голоса родительская кость берётся из настройки аватара. Игра размещает Transform в точке обзора или голоса и поворачивает его так, чтобы направление вперёд совпадало с направлением аватара в состоянии покоя. Точка обзора перемещается и поворачивается вместе с костью головы, в том числе наклоняется вверх и вниз настолько, насколько наклоняется сама кость. Если направление должно точно совпадать с прицелом, используйте `Camera.main` (см. [Камеры CVR](cvr-camera.md#the-players-view-cameramain)).

Если аватар негуманоидный или точка помечена как скрытая, все методы чтения используют запасную точку на 1,6 м выше объекта игрока. В текущей сборке флаг скрытия нигде не устанавливается. Запасная точка принимает поворот объекта игрока, поэтому её направление вперёд остаётся горизонтальным. Опорный Transform и Transform запасной точки принадлежат игровым объектам с тегом `ABI_INTERNAL_OBJECT`. Их дескрипторы получают область доступа `ExternalContent`. Вы можете читать их данные, но не можете перемещать эти объекты.

## Prop

Функции доступны во всех компоновщиках. Тип C# `CVR.Prop` служит обёрткой для `CVRSpawnable`.

| Импорт | API C# | Владелец | Область доступа | Примечания |
| --- | --- | --- | --- | --- |
| `Prop_fn_GetAllProps_1` | `Prop.GetAllProps()` | none | none | |
| `Prop_fn_GetCurrentProp_1` | `Prop.GetCurrentProp()` | none | none | Возвращает предмет, на котором запущен скрипт. Вне предмета возвращает `null` |
| `Prop_fn_GetSpawner_1` | `GetSpawner()` | none | none | |
| `Prop_fn_GetName_1` | `GetName()` | none | none | |
| `Prop_fn_GetContentId_1` | `GetContentId()` | none | none | |
| `Prop_fn_GetRootObject_1` | `GetRootObject()` | none | none | |
| `Prop_fn_GetRootTransform_1` | `GetRootTransform()` | none | none | |
| `Prop_fn_Destroy_1` | `Destroy()` | Self | Any (target) | Вызывает `CVRSpawnable.Delete()`. Работает в мирах и в скрипте предмета на клиенте игрока, который разместил предмет |
| `Prop_fn_SetCollisionExcludeLayers_1` | `SetCollisionExcludeLayers(LayerMask)` | Any | Any (target) | |
| `Prop_fn_GetCollisionExcludeLayers_1` | `GetCollisionExcludeLayers()` | none | none | |
| `Prop_fn_ResetCollisionExcludeLayers_1` | `ResetCollisionExcludeLayers()` | Any | Any (target) | |

При проверке «Any (target)» дескриптор с областью доступа `None` (ресурс префаба) по-прежнему отклоняется.

## Portal

Функции доступны во всех компоновщиках. Тип C# `CVR.Portal`.

| Импорт | API C# | Владелец | Область доступа | Примечания |
| --- | --- | --- | --- | --- |
| `Portal_fn_GetPosition_1` | `GetPosition()` | none | none | |
| `Portal_fn_GetRotation_1` | `GetRotation()` | none | none | |
| `Portal_fn_SetPosition_1` | `SetPosition(Vector3)` | Any | Any (target) | Вызов игнорируется, если портал уже недействителен |
| `Portal_fn_SetRotation_1` | `SetRotation(Quaternion)` | Any | Any (target) | |
| `Portal_fn_IsAnchored_1` | `IsAnchored()` | none | none | |
| `Portal_get_Spawner_1` | `Spawner` | none | none | |
| `Portal_get_RootObject_1` | `RootObject` | none | none | |
| `Portal_get_RootTransform_1` | `RootTransform` | none | none | |

## Networking

Функции доступны во всех компоновщиках. Тип C# `WasmScripting.Networking`. Ни одна из этих функций не вызывает `CheckAccess`. Порядок передачи сообщений и действующие ограничения описаны на странице [Сетевой обмен](../networking.md).

| Импорт | API C# | Примечания |
| --- | --- | --- |
| `Networking_fn_SendMessage_1` | `SendMessage(Span<byte>` или `BufferWriter, short[] playerIds = null, SendType = Unreliable, bool loopback = false)` | Хост получает `(msgPtr, msgLen, idsPtr, idsLen, sendType)`. Возврат сообщения самому отправителю обрабатывается внутри модуля WASM. Хост никогда не ставит сообщение для локального клиента в очередь |
| `Networking_fn_WillMessageBeDropped_1` | `WillMessageBeDropped(int)` | Возвращает true, если с этим сообщением размер очереди превысит 262144 байта или если одно сообщение вместе с 15 байтами заголовков превысит лимит пакета в 8128 байт |
| `Networking_fn_NetworkCloggedPercentage_1` | `NetworkCloggedPercentage()` | Текущий объём данных в серии отправок, делённый на 32768. Результат не ограничивается диапазоном |
| `Networking_fn_GetInstanceOwner_1` | `GetInstanceOwner()` | В текущей сборке это заглушка. Она возвращает дескриптор `0` без поиска владельца. Модуль WASM получает обёртку `Player`, за которой нет реального игрока, поэтому `GetInstanceOwner() == LocalPlayer.PlayerObject` никогда не выполняется. Используйте игрока с наименьшим сетевым идентификатором, как описано на странице [Сетевой обмен](../networking.md#authority-patterns) |
| `Networking_get_Ping_1` | `Ping` | Миллисекунды |
| `Networking_fn_GetServerStartTime_1` | `GetServerStartTime()` | В этой сборке игры возвращает `0` |
| `Networking_fn_GetServerUptime_1` | `GetServerUptime()` | Текущее время Unix в миллисекундах за вычетом времени запуска. В этой сборке результат равен текущему времени Unix |

Входящие сообщения поступают через экспорт модуля WASM `CVR_Networking_OnReceiveMessage`. В скрипте вы получаете их через делегат `Networking.OnReceiveMessage(Player sender, Span<byte> message)`.

## WasmUtils

Функции доступны во всех компоновщиках. Тип C# `WasmScripting.WasmUtils`. У `WasmUtils_fn_IsDestroyed_1`, `WasmUtils_fn_AddWasmBehaviour_1` и `WasmUtils_fn_CrashVM_1` нет публичных заглушек CCK в `CVR.CCK.Wasm`. Эти функции вызывает сам модуль WASM из CCK. На стороне хоста они распределены между `WasmScripting.UtilBindings` и `WasmScripting.WasmUtilsBindings`.

| Импорт | API C# | Владелец | Область доступа | Примечания |
| --- | --- | --- | --- | --- |
| `WasmUtils_fn_GetScopeContext_1` | `WasmUtils.GetScopeContext(Object)` | none | none | Область доступа дескриптора на стороне хоста |
| `WasmUtils_fn_GetOwnerContext_1` | `WasmUtils.GetOwnerContext()` | none | none | Контекст владельца этой виртуальной машины |
| `WasmUtils_fn_IsDestroyed_1` | Среда выполнения | none | none | Возвращает true, если объект в обёртке больше не существует. В редакторе ту же проверку на C# выполняет `ProxyExtensions.IsDestroyed()` |
| `WasmUtils_fn_AddWasmBehaviour_1` | Среда выполнения | Any | Self (GameObject) | Добавляет `WasmRuntimeBehaviour` и вызывает `LateInitialize`, передавая идентификатор поведения |
| `WasmUtils_fn_CrashVM_1` | Среда выполнения | none | none | Помечает виртуальную машину как аварийно завершившуюся и выбрасывает исключение |

Для `WasmUtils.GetObjectContext()` импорт хоста не нужен, поскольку модуль WASM сам вычисляет результат.

## World

Функции доступны только в компоновщике для миров. Тип C# `CVR.World`.

| Импорт | API C# | Примечания |
| --- | --- | --- |
| `World_fn_GetCurrentWorld_1` | `World.GetCurrentWorld()` | В этой сборке игры выбрасывает `NotImplementedException` |
| `World_get_Name_1` | `Name` | Выбрасывает `NotImplementedException` |
| `World_get_ContentId_1` | `ContentId` | Выбрасывает `NotImplementedException` |

## WorldSettings

Функции доступны только в компоновщике для миров. Тип C# `CVR.WorldSettings`. См. [Настройки мира](world-settings.md).

| Импорт | API C# | Владелец | Область доступа | Что вызывает |
| --- | --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | `SetPropVisibility(bool)` | Any | Any | `SpawnableManager.SetSpawnableVisibility` |
| `WorldSettings_fn_SetPlayerVisibility_1` | `SetPlayerVisibility(bool)` | Any | Any | `CVRPlayerManager.SetRemotePlayerVisibility` |

## WorldPermissions

Функция доступна только в компоновщике для миров. Тип C# `WasmScripting.WorldPermissions`. Привязка хоста называется `WasmScripting.WorldPermissionsBindings` и в CCK, и в игре. См. [Разрешения мира](../world-permissions.md).

| Импорт | API C# | Владелец | Область доступа | Примечания |
| --- | --- | --- | --- | --- |
| `WorldPermissions_fn_Request_1` | `WorldPermissions.Request(WorldPermissions)` | Any | Any | Читает набор запрошенных разрешений из памяти модуля WASM и при необходимости открывает окно запроса |

Набор выданных разрешений поступает через экспорт модуля WASM `CVR_WorldPermissions_OnWorldPermissionsChanged`. Прочитать его можно через `WorldPermissions.CurrentPermissions`.

## FileStorage

Функции доступны только в компоновщике для миров. Тип C# `WasmScripting.FileStorage`. Каждая функция выполняет проверку с масками `(Any, Any)`. После этого `FileStorageManager` выбрасывает исключение, если у мира нет разрешения `FileStorageApiAllowed`. См. [Файловое хранилище](../file-storage.md).

| Импорт | API C# |
| --- | --- |
| `FileStorage_fn_ReadFile_1` | `ReadFile(string)` |
| `FileStorage_fn_ReadFile_2` | `ReadFile(string, int offset, int length)` |
| `FileStorage_fn_WriteFile_1` | `WriteFile(string, Span<byte>)` |
| `FileStorage_fn_WriteFile_2` | `WriteFile(string, Span<byte>, int offset)` |
| `FileStorage_fn_DeleteFile_1` | `DeleteFile(string)` |
| `FileStorage_fn_RenameFile_1` | `RenameFile(string, string)` |
| `FileStorage_fn_FileExists_1` | `FileExists(string)` |
| `FileStorage_fn_GetFiles_1` | `GetFiles()` |
| `FileStorage_fn_GetFileSize_1` | `GetFileSize(string)` |
| `FileStorage_fn_GetTotalSize_1` | `GetTotalSize()` |
| `FileStorage_fn_GetTotalCapacity_1` | `GetTotalCapacity()` |

## API за пределами модуля CVR

Некоторые API ChilloutVR не входят в этот модуль. У `CVR.CVRInput` нет функций хоста, потому что он читает структуру, которую хост записывает в память модуля WASM (см. [CVR Input](cvr-input.md)). Для `CVR.CVRCamera` в CCK есть заглушки, но в этой сборке нет функций хоста (см. [Камеры CVR](cvr-camera.md)). Привязки для `Debug.Log*`, `Object.Destroy`, `Object.Instantiate`, `GameObject.GetComponent*` и `AddComponent` написаны вручную. Они входят в модуль импорта `UnityEngine` и реализованы в пространстве имён `WasmScripting.Bindings.Manual` в `Assembly-CSharp.dll` (см. [Каталог привязок](bindings-surface.mdx)).

## Исходный код

| Код | Назначение |
| --- | --- |
| Пространство имён `WasmScripting` в `Assembly-CSharp.dll` | Копии привязок хоста в CCK. |
| Заглушки CCK в пространствах имён `CVR` и `WasmScripting` (`Assembly-CSharp.dll`) | API C#, с которым компилируется ваш скрипт. |
| `PlayerBindings`, `WasmScripting.LocalPlayerBindings`, `WasmScripting.AvatarBindings`, `WasmScripting.PropBindings`, `WasmScripting.PortalBindings`, `WasmScripting.NetworkingBindings`, `WasmScripting.UtilBindings`, `WasmScripting.WasmUtilsBindings`, `WasmScripting.WorldBindings`, `WasmScripting.WorldSettingsBindings`, `WasmScripting.WorldPermissionsBindings`, `WasmScripting.FileStorageBindings` | Копии привязок в игре. |
| `BindingManager` | Определяет, какие группы привязок получает каждый компоновщик. |
| `WasmNetworkManager` | Сетевая очередь и её ограничения. |

## Связанные страницы

В [справочнике API](index.md) описаны различия между компоновщиками и правила проверки доступа. См. также [LocalPlayer.CharacterController](character-controller.md) и [Разрешения](../permissions.md).
