---
title: Функции хоста CVR
description: Справочник по всем импортам модуля CVR для WASM (Player, Avatar, AvatarPoint, LocalPlayer, Networking, Portal, Prop, WasmUtils, World, WorldSettings, WorldPermissions, FileStorage) с указанием доступных компоновщиков и проверок доступа.
tags: [wasm, api, cvr]
source: "WasmScripting.PlayerBindings (Assembly-CSharp.dll)"
sourceHash: "95a35387bbbf"
---

Скрипты обращаются к API ChilloutVR через модуль импорта `CVR`, куда входят 226 написанных вручную функций хоста с такими именами, как `Player_fn_GetUserId_1`. Модуль охватывает работу с игроками и предметами, сетевой обмен, файловое хранилище и другие возможности игры. Привязки World, WorldSettings, WorldPermissions и FileStorage доступны только скриптам миров, остальные доступны также скриптам предметов и аватаров. Большинство методов чтения не вызывают `CheckAccess`, а методы изменения проверяют контекст владельца и область доступа.

В таблицах приведены данные для CCK 4.0.3-Preview.2-WASM (модуль WASM 0.0.86) и сборки игры 27217775 из ветки public-scripting от 2026-12-08, которая соответствует стабильному выпуску 2026.4.0 с поддержкой скриптов. Модуль CCK импортирует все 226 функций под именами, которые определены в игре, и объявляет ещё 12 импортов `CVRClone_*`, для которых в игре нет функций. Поэтому код с `CVR.CVRClone` компилируется, но при выполнении в любом скрипте работают только заглушки (см. [Недоступный API](not-exposed.md#in-the-module-but-not-callable)).

## Обозначения в таблицах [#conventions]

В модуле `CVR` имена импортируемых методов строятся по схеме `<Type>_fn_<Method>_<n>`, а имена импортируемых методов чтения свойств следуют схеме `<Type>_get_<Property>_<n>` (см. [Справочник API](index.md#import-naming)).

В столбце «API C#» указан член, к которому обращается скрипт. Его объявление берётся из заглушек CCK в пространствах имён `CVR` и `WasmScripting` (`Assembly-CSharp.dll`). Столбцы «Владелец» и «Область доступа» показывают, какие маски функция передаёт в `CheckAccess(owner, scope, targetScope)`. Метка `none` означает, что функция не вызывает `CheckAccess`. Если область доступа проверяется у дескриптора, переданного в аргументе, в ячейке приведено имя этого аргумента, например `Self (target)`. Под каждым заголовком указано, есть ли привязки в обоих компоновщиках или только в компоновщике для миров. Компоновщиком для предметов пользуются также скрипты аватаров. Когда скрипт предмета или аватара вызывает функцию, привязанную только для миров, срабатывает заглушка, которая возвращает значение по умолчанию.

Вне главного потока Unity любая из этих функций выбрасывает `InvalidOperationException`.

В этой сборке игры контекст владельца у скрипта аватара равен `None` (см. [Справочник API](index.md#world-linker-versus-prop-linker)), поэтому любая проверка владельца в таком скрипте приводит к `WasmAccessDeniedException`, даже с маской `Any`. Из скрипта аватара работают только функции с меткой `none`.

## Player [#player]

Оба компоновщика привязывают функции типа C# `CVR.Player`.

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

Чтобы переместить локального игрока, вызовите один из методов [LocalPlayer.CharacterController](character-controller.md), например `TeleportTo` или `SetPosition`, поскольку вызовы `SetOrigin*` из таблицы приводят к исключению.

## LocalPlayer [#localplayer]

Оба компоновщика привязывают функции типа C# `CVR.LocalPlayer`. За движение и физику локального игрока отвечает вложенный класс `LocalPlayer.CharacterController`, методы которого описаны в [справочнике контроллера персонажа](character-controller.md).

| Импорт | API C# | Владелец | Область доступа | Примечания |
| --- | --- | --- | --- | --- |
| `LocalPlayer_get_PlayerObject_1` | `LocalPlayer.PlayerObject` | none | none | Дескриптор `Player` для локального игрока |
| `LocalPlayer_fn_GetPlaySpaceScale_1` | `GetPlaySpaceScale()` | none | none | |
| `LocalPlayer_fn_GetPlaySpaceOffset_1` | `GetPlaySpaceOffset()` | none | none | |
| `LocalPlayer_fn_SetHeadHiddenCamera_1` | `SetHeadHiddenCamera(Camera, bool)` | Any | Self (camera) | Скрывает голову локального аватара для указанной камеры. Камера должна находиться в вашем контенте |
| `LocalPlayer_fn_Respawn_1` | `Respawn()` | Any | Any | |

При переносе старого скрипта замените вызовы `LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation`, `SetImmobilized`, `IgnoreCollision` и подобных функций. Этих функций больше нет в `LocalPlayer`, а соответствующие методы теперь доступны в `LocalPlayer.CharacterController`.

## Avatar [#avatar]

Оба компоновщика привязывают функции типа C# `CVR.Avatar`.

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

## AvatarPoint [#avatarpoint]

Оба компоновщика привязывают функции типа C# `CVR.AvatarPoint`, экземпляры которого возвращают методы `Player.GetViewPoint()` и `GetVoicePoint()`. Функции из этого раздела не вызывают `CheckAccess`.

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

В модуле CCK у этих функций следующие сигнатуры.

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

Точки обзора и голоса создают классы `ABI_RC.Core.Player.AvatarTracking.PlayerAvatarPoint` и `AvatarHeadPoint` из `Assembly-CSharp.dll`. Когда аватар загружается, игра создаёт для точки обзора опорный Transform и делает его дочерним объектом кости головы. Для точки голоса родительская кость определяется настройкой аватара. Игра размещает опорный Transform в соответствующей точке и поворачивает его так, чтобы направление вперёд совпало с направлением аватара в состоянии покоя. Точка обзора перемещается и поворачивается вместе с костью головы, в том числе повторяет её наклон вверх и вниз. Камера может смотреть в другом направлении, поэтому для точного совпадения с прицелом используйте `Camera.main` (см. [Камеры CVR](cvr-camera.md#the-players-view-cameramain)).

Если аватар негуманоидный или точка помечена как скрытая, все методы чтения берут данные запасной точки, расположенной на 1,6 м выше объекта игрока. В текущей сборке игры флаг скрытия нигде не устанавливается. Поворот запасной точки совпадает с поворотом объекта игрока, поэтому её вектор направления вперёд остаётся горизонтальным. Опорный Transform и Transform запасной точки принадлежат игровым объектам с тегом `ABI_INTERNAL_OBJECT`. Область доступа `ExternalContent` у их дескрипторов позволяет читать данные таких объектов, а перемещать их из скрипта нельзя.

## Prop [#prop]

Оба компоновщика привязывают функции типа C# `CVR.Prop`, который служит обёрткой для `CVRSpawnable`.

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

Даже проверку «Any (target)» не проходит дескриптор с областью доступа `None`, который соответствует ресурсу префаба.

## Portal [#portal]

Оба компоновщика привязывают функции типа C# `CVR.Portal`.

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

## Networking [#networking]

Оба компоновщика привязывают функции типа C# `WasmScripting.Networking`, и ни одна из них не вызывает `CheckAccess`. Правила передачи сообщений и ограничения на их отправку описаны в разделе [Сетевой обмен](../networking.md).

| Импорт | API C# | Примечания |
| --- | --- | --- |
| `Networking_fn_SendMessage_1` | `SendMessage(Span<byte>` или `BufferWriter, short[] playerIds = null, SendType = Unreliable, bool loopback = false)` | Хост получает `(msgPtr, msgLen, idsPtr, idsLen, sendType)`. Возврат сообщения самому отправителю обрабатывается внутри модуля WASM. Хост никогда не ставит сообщение для локального клиента в очередь |
| `Networking_fn_WillMessageBeDropped_1` | `WillMessageBeDropped(int)` | Возвращает true, если с этим сообщением размер очереди превысит 262144 байта или если одно сообщение вместе с 15 байтами заголовков превысит лимит пакета в 8128 байт |
| `Networking_fn_NetworkCloggedPercentage_1` | `NetworkCloggedPercentage()` | Текущий объём данных в серии отправок, делённый на 32768. Результат не ограничивается диапазоном |
| `Networking_fn_GetInstanceOwner_1` | `GetInstanceOwner()` | В текущей сборке это заглушка. Она возвращает дескриптор `0` без поиска владельца. Модуль WASM получает обёртку `Player`, за которой нет реального игрока, поэтому `GetInstanceOwner() == LocalPlayer.PlayerObject` никогда не выполняется. Используйте игрока с наименьшим сетевым идентификатором, как описано на странице [Сетевой обмен](../networking.md#authority-patterns) |
| `Networking_get_Ping_1` | `Ping` | Миллисекунды |
| `Networking_fn_GetServerStartTime_1` | `GetServerStartTime()` | В этой сборке игры возвращает `0` |
| `Networking_fn_GetServerUptime_1` | `GetServerUptime()` | Текущее время Unix в миллисекундах за вычетом времени запуска. В этой сборке результат равен текущему времени Unix |

Входящие сообщения поступают через экспорт модуля WASM `CVR_Networking_OnReceiveMessage` и доступны скрипту через делегат `Networking.OnReceiveMessage(Player sender, Span<byte> message)`.

## WasmUtils [#wasmutils]

Оба компоновщика привязывают функции типа C# `WasmScripting.WasmUtils`. Для `WasmUtils_fn_IsDestroyed_1`, `WasmUtils_fn_AddWasmBehaviour_1` и `WasmUtils_fn_CrashVM_1` пакет CCK не объявляет публичных заглушек в `CVR.CCK.Wasm`. Эти три функции вызываются только внутри модуля WASM из CCK. На стороне хоста их реализации распределены между `WasmScripting.UtilBindings` и `WasmScripting.WasmUtilsBindings`.

| Импорт | API C# | Владелец | Область доступа | Примечания |
| --- | --- | --- | --- | --- |
| `WasmUtils_fn_GetScopeContext_1` | `WasmUtils.GetScopeContext(Object)` | none | none | Область доступа дескриптора на стороне хоста |
| `WasmUtils_fn_GetOwnerContext_1` | `WasmUtils.GetOwnerContext()` | none | none | Контекст владельца этой виртуальной машины |
| `WasmUtils_fn_IsDestroyed_1` | Среда выполнения | none | none | Возвращает true, если объект в обёртке больше не существует. В редакторе ту же проверку на C# выполняет `ProxyExtensions.IsDestroyed()` |
| `WasmUtils_fn_AddWasmBehaviour_1` | Среда выполнения | Any | Self (GameObject) | Добавляет `WasmRuntimeBehaviour` и вызывает `LateInitialize`, передавая идентификатор поведения |
| `WasmUtils_fn_CrashVM_1` | Среда выполнения | none | none | Помечает виртуальную машину как аварийно завершившуюся и выбрасывает исключение |

У `WasmUtils.GetObjectContext()` нет импорта хоста, поскольку результат определяет сам модуль WASM.

## World [#world]

Функции типа C# `CVR.World` привязывает только компоновщик для миров.

| Импорт | API C# | Примечания |
| --- | --- | --- |
| `World_fn_GetCurrentWorld_1` | `World.GetCurrentWorld()` | В этой сборке игры выбрасывает `NotImplementedException` |
| `World_get_Name_1` | `Name` | Выбрасывает `NotImplementedException` |
| `World_get_ContentId_1` | `ContentId` | Выбрасывает `NotImplementedException` |

## WorldSettings [#worldsettings]

Функции типа C# `CVR.WorldSettings` привязывает только компоновщик для миров. Их назначение описано в разделе [Настройки мира](world-settings.md).

| Импорт | API C# | Владелец | Область доступа | Что вызывает |
| --- | --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | `SetPropVisibility(bool)` | Any | Any | `SpawnableManager.SetSpawnableVisibility` |
| `WorldSettings_fn_SetPlayerVisibility_1` | `SetPlayerVisibility(bool)` | Any | Any | `CVRPlayerManager.SetRemotePlayerVisibility` |

## WorldPermissions [#worldpermissions]

Функцию типа C# `WasmScripting.WorldPermissions` привязывает только компоновщик для миров. И в CCK, и в игре за привязку хоста отвечает класс `WasmScripting.WorldPermissionsBindings`. О назначении разрешений см. раздел [Разрешения мира](../world-permissions.md).

| Импорт | API C# | Владелец | Область доступа | Примечания |
| --- | --- | --- | --- | --- |
| `WorldPermissions_fn_Request_1` | `WorldPermissions.Request(WorldPermissions)` | Any | Any | Читает набор запрошенных разрешений из памяти модуля WASM и при необходимости открывает окно запроса |

Набор выданных разрешений поступает через экспорт модуля WASM `CVR_WorldPermissions_OnWorldPermissionsChanged` и доступен скрипту в `WorldPermissions.CurrentPermissions`.

## FileStorage [#filestorage]

Функции типа C# `WasmScripting.FileStorage` привязывает только компоновщик для миров. Каждая функция сначала проверяет доступ с масками `(Any, Any)`, после чего `FileStorageManager` выбрасывает исключение, если миру не выдано разрешение `FileStorageApiAllowed`. Подробнее об этом API см. в разделе [Файловое хранилище](../file-storage.md).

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

## API за пределами модуля CVR [#not-in-the-cvr-module]

Часть API, связанного с ChilloutVR, находится за пределами этого модуля. `CVR.CVRInput` не требует функций хоста, поскольку читает структуру, которую хост записывает в память модуля WASM (см. [CVR Input](cvr-input.md)). Для `CVR.CVRCamera` в CCK объявлены заглушки, для которых в этой сборке нет функций хоста (см. [Камеры CVR](cvr-camera.md)). Вручную написанные привязки `Debug.Log*`, `Object.Destroy`, `Object.Instantiate`, `GameObject.GetComponent*` и `AddComponent` входят в модуль импорта `UnityEngine` и реализованы в пространстве имён `WasmScripting.Bindings.Manual` сборки `Assembly-CSharp.dll` (см. [Каталог привязок](bindings-surface.mdx)).

## Исходный код [#source]

| Код | Назначение |
| --- | --- |
| Пространство имён `WasmScripting` в `Assembly-CSharp.dll` | Копии привязок хоста в CCK. |
| Заглушки CCK в пространствах имён `CVR` и `WasmScripting` (`Assembly-CSharp.dll`) | API C#, с которым компилируется ваш скрипт. |
| `PlayerBindings`, `WasmScripting.LocalPlayerBindings`, `WasmScripting.AvatarBindings`, `WasmScripting.PropBindings`, `WasmScripting.PortalBindings`, `WasmScripting.NetworkingBindings`, `WasmScripting.UtilBindings`, `WasmScripting.WasmUtilsBindings`, `WasmScripting.WorldBindings`, `WasmScripting.WorldSettingsBindings`, `WasmScripting.WorldPermissionsBindings`, `WasmScripting.FileStorageBindings` | Копии привязок в игре. |
| `BindingManager` | Определяет, какие группы привязок получает каждый компоновщик. |
| `WasmNetworkManager` | Сетевая очередь и её ограничения. |

## См. также [#related]

Различия между компоновщиками и порядок проверки доступа описаны в [справочнике API](index.md). О движении локального игрока и условиях доступа к API см. [LocalPlayer.CharacterController](character-controller.md) и [Разрешения](../permissions.md).
