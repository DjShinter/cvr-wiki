---
title: Funciones del anfitrión de CVR
description: Todas las importaciones del módulo WASM de CVR (Player, Avatar, AvatarPoint, LocalPlayer, Networking, Portal, Prop, WasmUtils, World, WorldSettings, WorldPermissions, FileStorage), con su disponibilidad en cada enlazador y sus comprobaciones de acceso.
tags: [wasm, api, cvr]
source: "WasmScripting.PlayerBindings (Assembly-CSharp.dll)"
sourceHash: "0faae41ce16c"
---

Todas las llamadas de un script a funciones propias de ChilloutVR pasan por el módulo de importación `CVR`, desde el acceso a jugadores y objetos generables hasta las funciones de red y almacenamiento de archivos. El módulo reúne 226 funciones del anfitrión escritas a mano con nombres como `Player_fn_GetUserId_1`. World, WorldSettings, WorldPermissions y FileStorage solo están enlazados para scripts de mundo. El resto está disponible en mundos, objetos generables y avatares. La mayoría de los métodos de lectura omiten `CheckAccess`. Los métodos de modificación comprueban el propietario y el alcance.

Las tablas corresponden a CCK 4.0.3-Preview.2-WASM (módulo WASM 0.0.86) con la versión public-scripting 2026-11-28 del juego (ID de compilación 27001621). El módulo del CCK importa las 226 funciones del juego con los mismos nombres. También declara 12 importaciones `CVRClone_*` que el juego no define. Por eso, `CVR.CVRClone` compila, pero en todos los contextos usa una implementación vacía (consulta [API no expuesta](not-exposed.md#in-the-module-but-not-callable)).

## Convenciones

Todas las importaciones están en el módulo `CVR` y siguen los patrones `<Type>_fn_<Method>_<n>` y `<Type>_get_<Property>_<n>` (consulta la [Referencia de la API](index.md#import-naming)).

La columna API de C# indica qué miembro escribes en el script. Esos miembros se declaran en las implementaciones vacías del CCK, en los espacios de nombres `CVR` y `WasmScripting` (`Assembly-CSharp.dll`). Propietario y Alcance son las máscaras que se pasan a `CheckAccess(owner, scope, targetScope)`. El valor `none`, que figura como «ninguno» en las tablas, indica que la función omite `CheckAccess`. Cuando se comprueba el alcance de una referencia que se pasa como argumento, la celda indica qué argumento es, por ejemplo, `Self (target)`. Debajo de cada encabezado, «todos» indica que la función está en ambos enlazadores, el de mundos y el de objetos generables (incluidos los avatares). «Solo mundos» indica que está reservada a los scripts de mundo. Si un script de un objeto generable o avatar usa una importación exclusiva de mundos, una implementación vacía devuelve un valor predeterminado.

Todas las funciones lanzan `InvalidOperationException` si las llamas fuera del hilo principal de Unity.

Ten presente la limitación de los avatares que se explica en la [Referencia de la API](index.md#world-linker-versus-prop-linker). En esta versión, el contexto de propietario de un script de avatar es `None`. Por eso, si llamas desde un avatar a una función con una máscara de propietario, esta lanza `WasmAccessDeniedException` incluso con `Any`. Solo se pueden ejecutar las funciones marcadas como `none` («ninguno»).

## Player

Disponible en todos los enlazadores. Tipo de C# `CVR.Player`.

| Importación | API de C# | Propietario | Alcance | Notas |
| --- | --- | --- | --- | --- |
| `Player_fn_GetAllPlayers_1` | `Player.GetAllPlayers()` | ninguno | ninguno | Incluye al jugador local |
| `Player_fn_GetRemotePlayers_1` | `Player.GetRemotePlayers()` | ninguno | ninguno | |
| `Player_fn_GetUserId_1` | `GetUserId()` | Any | Any | Devuelve `Guid.Empty` si el mundo no ha concedido `AccessUserIdentity` |
| `Player_fn_GetUsername_1` | `GetUsername()` | Any | Any | Funciona con independencia de los permisos del mundo |
| `Player_fn_GetNetworkId_1` | `GetNetworkId()` | ninguno | ninguno | ID de tipo `short` que se usa para dirigir los mensajes de red |
| `Player_fn_GetGameObject_1` | `GetGameObject()` | ninguno | ninguno | |
| `Player_fn_GetViewPoint_1` | `GetViewPoint()` | ninguno | ninguno | Devuelve un `AvatarPoint` |
| `Player_fn_GetVoicePoint_1` | `GetVoicePoint()` | ninguno | ninguno | Devuelve un `AvatarPoint` |
| `Player_fn_GetInitialHeight_1` | `GetInitialHeight()` | ninguno | ninguno | |
| `Player_fn_GetCurrentHeight_1` | `GetCurrentHeight()` | ninguno | ninguno | |
| `Player_fn_GetGravity_1` | `GetGravity()` | ninguno | ninguno | |
| `Player_fn_SetOriginPosition_1` | `SetOriginPosition(Vector3)` | Any | Any | Lanza `NotImplementedException` |
| `Player_fn_SetOriginRotation_1` | `SetOriginRotation(Quaternion)` | Any | Any | Lanza `NotImplementedException` |
| `Player_fn_GetWornAvatar_1` | `GetWornAvatar()` | ninguno | ninguno | Devuelve un `CVR.Avatar` |
| `Player_fn_GetSpawnedProps_1` | `GetSpawnedProps()` | ninguno | ninguno | Devuelve `CVR.Prop[]` |

Para mover al jugador local, usa [LocalPlayer.CharacterController](character-controller.md), que ofrece métodos como `TeleportTo` y `SetPosition`. Las funciones `SetOrigin*` de la tabla aún no están implementadas.

## LocalPlayer

Disponible en todos los enlazadores. Tipo de C# `CVR.LocalPlayer`. El movimiento y la física del jugador local están en la clase anidada `LocalPlayer.CharacterController`. Consulta la página de [LocalPlayer.CharacterController](character-controller.md).

| Importación | API de C# | Propietario | Alcance | Notas |
| --- | --- | --- | --- | --- |
| `LocalPlayer_get_PlayerObject_1` | `LocalPlayer.PlayerObject` | ninguno | ninguno | Referencia `Player` del jugador local |
| `LocalPlayer_fn_GetPlaySpaceScale_1` | `GetPlaySpaceScale()` | ninguno | ninguno | |
| `LocalPlayer_fn_GetPlaySpaceOffset_1` | `GetPlaySpaceOffset()` | ninguno | ninguno | |
| `LocalPlayer_fn_SetHeadHiddenCamera_1` | `SetHeadHiddenCamera(Camera, bool)` | Any | Self (camera) | Oculta la cabeza del avatar local en esa cámara. La cámara debe estar dentro de tu contenido |
| `LocalPlayer_fn_Respawn_1` | `Respawn()` | Any | Any | |

Si estás adaptando un script antiguo, ten en cuenta que funciones como `LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation`, `SetImmobilized` e `IgnoreCollision` se retiraron de `LocalPlayer`. Sus reemplazos están en `LocalPlayer.CharacterController`.

## Avatar

Disponible en todos los enlazadores. Tipo de C# `CVR.Avatar`.

| Importación | API de C# | Propietario | Alcance | Notas |
| --- | --- | --- | --- | --- |
| `Avatar_fn_GetAllAvatars_1` | `Avatar.GetAllAvatars()` | ninguno | ninguno | |
| `Avatar_fn_GetCurrentAvatar_1` | `Avatar.GetCurrentAvatar()` | ninguno | ninguno | Avatar en el que se ejecuta el script. Devuelve `null` fuera de un avatar |
| `Avatar_fn_GetWearer_1` | `GetWearer()` | ninguno | ninguno | |
| `Avatar_fn_GetName_1` | `GetName()` | ninguno | ninguno | |
| `Avatar_fn_GetContentId_1` | `GetContentId()` | ninguno | ninguno | |
| `Avatar_fn_GetRootObject_1` | `GetRootObject()` | ninguno | ninguno | |
| `Avatar_fn_GetRootTransform_1` | `GetRootTransform()` | ninguno | ninguno | |
| `Avatar_fn_SetCollisionExcludeLayers_1` | `SetCollisionExcludeLayers(LayerMask)` | Any | Any | Un script de mundo o de un objeto generable puede cambiar este ajuste en cualquier avatar |
| `Avatar_fn_GetCollisionExcludeLayers_1` | `GetCollisionExcludeLayers()` | ninguno | ninguno | |
| `Avatar_fn_ResetCollisionExcludeLayers_1` | `ResetCollisionExcludeLayers()` | Any | Any | |

## AvatarPoint

Disponible en todos los enlazadores. Tipo de C# `CVR.AvatarPoint`, que devuelven `Player.GetViewPoint()` y `GetVoicePoint()`. Estas funciones omiten `CheckAccess`.

| Importación | API de C# |
| --- | --- |
| `AvatarPoint_fn_GetPointTransform_1` | `GetPointTransform()` |
| `AvatarPoint_fn_GetPointPosition_1` | `GetPointPosition()` (espacio del mundo) |
| `AvatarPoint_fn_GetLocalPointPosition_1` | `GetLocalPointPosition()` |
| `AvatarPoint_fn_GetRelativePointPosition_1` | `GetRelativePointPosition()` |
| `AvatarPoint_fn_GetPointRotation_1` | `GetPointRotation()` (espacio del mundo) |
| `AvatarPoint_fn_GetLocalPointRotation_1` | `GetLocalPointRotation()` |
| `AvatarPoint_fn_GetRelativePointRotation_1` | `GetRelativePointRotation()` |
| `AvatarPoint_fn_GetPointForward_1` | `GetPointForward()` |
| `AvatarPoint_fn_GetPointRight_1` | `GetPointRight()` |
| `AvatarPoint_fn_GetPointUp_1` | `GetPointUp()` |

Estas son las firmas que declara el módulo del CCK.

| API de C# | Devuelve | Valor que devuelve el juego |
| --- | --- | --- |
| `Transform GetPointTransform()` | `Transform` | Transformación de referencia o `null` si el avatar carece de ella (consulta la explicación más abajo) |
| `Vector3 GetPointPosition()` | posición en el espacio del mundo | Posición de la transformación de referencia o, si no hay una, del punto alternativo |
| `Vector3 GetLocalPointPosition()` | posición en el espacio local | Relativa al hueso de la cabeza para la vista o al hueso del que depende la voz |
| `Vector3 GetRelativePointPosition()` | `Vector3` | Posición del punto menos la posición de la raíz del avatar |
| `Quaternion GetPointRotation()` | rotación en el espacio del mundo | |
| `Quaternion GetLocalPointRotation()` | rotación en el espacio local | |
| `Quaternion GetRelativePointRotation()` | `Quaternion` | Rotación del punto relativa a la de la raíz del avatar |
| `Vector3 GetPointForward()`, `GetPointRight()`, `GetPointUp()` | direcciones en el espacio del mundo | Ejes de la transformación de referencia o, si no hay una, del punto alternativo |

`ABI_RC.Core.Player.AvatarTracking.PlayerAvatarPoint` y `AvatarHeadPoint`, en `Assembly-CSharp.dll`, crean estos puntos. Cuando se carga un avatar, el juego crea una transformación de referencia como hija del hueso de la cabeza para el punto de vista. Para el punto de voz, usa el hueso que el avatar tenga configurado como padre de la voz. Coloca la transformación en la posición de la vista o de la voz y la gira para que apunte en la misma dirección que el avatar en reposo. Así, el punto de vista se mueve y gira con el hueso de la cabeza, incluida la inclinación vertical que tenga ese hueso. Para apuntar justo donde indica la mira, usa `Camera.main` (consulta [Cámaras de CVR](cvr-camera.md#the-players-view-cameramain)).

Si el avatar no es humanoide o el punto está marcado como oculto, todos los métodos de lectura recurren a un punto alternativo situado a 1.6 m por encima del objeto del jugador y con la misma rotación que ese objeto. Por eso su vector hacia delante queda sin inclinación vertical. En esta versión del juego, ningún sistema activa el indicador que oculta el punto. Tanto la transformación de referencia como la alternativa son objetos del juego con la etiqueta `ABI_INTERNAL_OBJECT`. Sus referencias tienen alcance `ExternalContent` y son de solo lectura.

## Prop

Disponible en todos los enlazadores. El tipo de C# `CVR.Prop` es una clase envolvente de `CVRSpawnable`.

| Importación | API de C# | Propietario | Alcance | Notas |
| --- | --- | --- | --- | --- |
| `Prop_fn_GetAllProps_1` | `Prop.GetAllProps()` | ninguno | ninguno | |
| `Prop_fn_GetCurrentProp_1` | `Prop.GetCurrentProp()` | ninguno | ninguno | Objeto generable en el que se ejecuta el script. Devuelve `null` fuera de un objeto generable |
| `Prop_fn_GetSpawner_1` | `GetSpawner()` | ninguno | ninguno | |
| `Prop_fn_GetName_1` | `GetName()` | ninguno | ninguno | |
| `Prop_fn_GetContentId_1` | `GetContentId()` | ninguno | ninguno | |
| `Prop_fn_GetRootObject_1` | `GetRootObject()` | ninguno | ninguno | |
| `Prop_fn_GetRootTransform_1` | `GetRootTransform()` | ninguno | ninguno | |
| `Prop_fn_Destroy_1` | `Destroy()` | Self | Any (target) | Llama a `CVRSpawnable.Delete()`. Funciona desde scripts de mundo y desde el script del objeto generable en el cliente de quien lo generó |
| `Prop_fn_SetCollisionExcludeLayers_1` | `SetCollisionExcludeLayers(LayerMask)` | Any | Any (target) | |
| `Prop_fn_GetCollisionExcludeLayers_1` | `GetCollisionExcludeLayers()` | ninguno | ninguno | |
| `Prop_fn_ResetCollisionExcludeLayers_1` | `ResetCollisionExcludeLayers()` | Any | Any (target) | |

La máscara «Any (target)» también rechaza una referencia con alcance `None` (un recurso de tipo prefab).

## Portal

Disponible en todos los enlazadores. Tipo de C# `CVR.Portal`.

| Importación | API de C# | Propietario | Alcance | Notas |
| --- | --- | --- | --- | --- |
| `Portal_fn_GetPosition_1` | `GetPosition()` | ninguno | ninguno | |
| `Portal_fn_GetRotation_1` | `GetRotation()` | ninguno | ninguno | |
| `Portal_fn_SetPosition_1` | `SetPosition(Vector3)` | Any | Any (target) | La llamada se ignora si el portal ya no es válido |
| `Portal_fn_SetRotation_1` | `SetRotation(Quaternion)` | Any | Any (target) | |
| `Portal_fn_IsAnchored_1` | `IsAnchored()` | ninguno | ninguno | |
| `Portal_get_Spawner_1` | `Spawner` | ninguno | ninguno | |
| `Portal_get_RootObject_1` | `RootObject` | ninguno | ninguno | |
| `Portal_get_RootTransform_1` | `RootTransform` | ninguno | ninguno | |

## Networking

Disponible en todos los enlazadores. Tipo de C# `WasmScripting.Networking`. Estas funciones omiten `CheckAccess`. Para saber cómo se envían los mensajes y cuáles son sus límites, consulta [Red](../networking.md).

| Importación | API de C# | Notas |
| --- | --- | --- |
| `Networking_fn_SendMessage_1` | `SendMessage(Span<byte>` o `BufferWriter, short[] playerIds = null, SendType = Unreliable, bool loopback = false)` | El anfitrión recibe `(msgPtr, msgLen, idsPtr, idsLen, sendType)`. El módulo se encarga de la entrega al propio cliente. El anfitrión nunca le pone mensajes en cola |
| `Networking_fn_WillMessageBeDropped_1` | `WillMessageBeDropped(int)` | Devuelve verdadero si la cola superaría los 262144 bytes o si el mensaje por sí solo supera el límite de 8128 bytes por lote al contar los 15 bytes de cabecera |
| `Networking_fn_NetworkCloggedPercentage_1` | `NetworkCloggedPercentage()` | Uso actual del cupo de ráfaga dividido entre 32768, sin limitar el resultado a un intervalo |
| `Networking_fn_GetInstanceOwner_1` | `GetInstanceOwner()` | Implementación provisional en esta versión del juego. Devuelve el identificador sin procesar `0`, así que el módulo recibe una clase envolvente `Player` sin un jugador real y `GetInstanceOwner() == LocalPlayer.PlayerObject` nunca es verdadero. Usa el patrón del ID de red más bajo que se explica en [Red](../networking.md#authority-patterns) |
| `Networking_get_Ping_1` | `Ping` | Milisegundos |
| `Networking_fn_GetServerStartTime_1` | `GetServerStartTime()` | Devuelve `0` en esta versión del juego |
| `Networking_fn_GetServerUptime_1` | `GetServerUptime()` | Hora Unix actual en milisegundos menos la hora de inicio. En esta versión equivale a la hora Unix actual |

Los mensajes entrantes llegan a través de la función que exporta el módulo, `CVR_Networking_OnReceiveMessage`. En tu script, se exponen mediante el delegado `Networking.OnReceiveMessage(Player sender, Span<byte> message)`.

## WasmUtils

Disponible en todos los enlazadores. Tipo de C# `WasmScripting.WasmUtils`. `WasmUtils_fn_IsDestroyed_1`, `WasmUtils_fn_AddWasmBehaviour_1` y `WasmUtils_fn_CrashVM_1` carecen de una declaración pública del CCK en `CVR.CCK.Wasm`. El módulo WASM del CCK las llama internamente y tu código carece de acceso directo a ellas. En el anfitrión, estas funciones se reparten entre `WasmScripting.UtilBindings` y `WasmScripting.WasmUtilsBindings`.

| Importación | API de C# | Propietario | Alcance | Notas |
| --- | --- | --- | --- | --- |
| `WasmUtils_fn_GetScopeContext_1` | `WasmUtils.GetScopeContext(Object)` | ninguno | ninguno | Alcance de la referencia desde el punto de vista del anfitrión |
| `WasmUtils_fn_GetOwnerContext_1` | `WasmUtils.GetOwnerContext()` | ninguno | ninguno | Contexto de propietario de esta máquina virtual |
| `WasmUtils_fn_IsDestroyed_1` | Entorno de ejecución | ninguno | ninguno | Devuelve verdadero si el objeto envuelto ya no existe. En el editor, `ProxyExtensions.IsDestroyed()` hace la misma comprobación en C# |
| `WasmUtils_fn_AddWasmBehaviour_1` | Entorno de ejecución | Any | Self (GameObject) | Añade un `WasmRuntimeBehaviour` y llama a `LateInitialize` con el ID del comportamiento |
| `WasmUtils_fn_CrashVM_1` | Entorno de ejecución | ninguno | ninguno | Marca la máquina virtual como bloqueada y lanza una excepción |

El propio módulo responde a `WasmUtils.GetObjectContext()` sin importar una función del anfitrión.

## World

Disponible solo en el enlazador de mundos. Tipo de C# `CVR.World`.

| Importación | API de C# | Notas |
| --- | --- | --- |
| `World_fn_GetCurrentWorld_1` | `World.GetCurrentWorld()` | En esta versión del juego lanza `NotImplementedException` |
| `World_get_Name_1` | `Name` | Lanza `NotImplementedException` |
| `World_get_ContentId_1` | `ContentId` | Lanza `NotImplementedException` |

## WorldSettings

Disponible solo en el enlazador de mundos. Tipo de C# `CVR.WorldSettings`. Consulta [Ajustes del mundo](world-settings.md).

| Importación | API de C# | Propietario | Alcance | Llamadas |
| --- | --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | `SetPropVisibility(bool)` | Any | Any | `SpawnableManager.SetSpawnableVisibility` |
| `WorldSettings_fn_SetPlayerVisibility_1` | `SetPlayerVisibility(bool)` | Any | Any | `CVRPlayerManager.SetRemotePlayerVisibility` |

## WorldPermissions

Disponible solo en el enlazador de mundos. Tipo de C# `WasmScripting.WorldPermissions`. Tanto en el CCK como en el juego, el enlace del anfitrión está en `WasmScripting.WorldPermissionsBindings`. Consulta [Permisos del mundo](../world-permissions.md).

| Importación | API de C# | Propietario | Alcance | Notas |
| --- | --- | --- | --- | --- |
| `WorldPermissions_fn_Request_1` | `WorldPermissions.Request(WorldPermissions)` | Any | Any | Lee los permisos solicitados de la memoria del módulo y puede abrir el cuadro de diálogo de permisos |

El conjunto de permisos concedidos llega a través de `CVR_WorldPermissions_OnWorldPermissionsChanged`, que exporta el módulo. Puedes consultarlo en `WorldPermissions.CurrentPermissions`.

## FileStorage

Disponible solo en el enlazador de mundos. Tipo de C# `WasmScripting.FileStorage`. Cada función comprueba `(Any, Any)`. Después, `FileStorageManager` lanza una excepción si el mundo carece de `FileStorageApiAllowed`. Consulta [Almacenamiento de archivos](../file-storage.md).

| Importación | API de C# |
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

## API fuera del módulo CVR

Algunas API vinculadas a CVR quedan fuera de este módulo. `CVR.CVRInput` lee una estructura que el anfitrión escribe en la memoria del módulo y prescinde de las funciones del anfitrión (consulta [Entrada de CVR](cvr-input.md)). El CCK incluye implementaciones vacías de `CVR.CVRCamera`, y en esta versión del juego faltan las funciones del anfitrión correspondientes (consulta [Cámaras de CVR](cvr-camera.md)). `Debug.Log*`, `Object.Destroy`, `Object.Instantiate` y `GameObject.GetComponent*` / `AddComponent` son enlaces manuales del módulo de importación `UnityEngine`, implementados en el espacio de nombres `WasmScripting.Bindings.Manual` de `Assembly-CSharp.dll` (consulta [Enlaces de la API](bindings-surface.mdx)).

## Código fuente

| Código | Función |
| --- | --- |
| Espacio de nombres `WasmScripting` en `Assembly-CSharp.dll` | Copias de los enlaces del anfitrión en el CCK. |
| Implementaciones vacías del CCK en los espacios de nombres `CVR` y `WasmScripting` (`Assembly-CSharp.dll`) | API de C# contra la que compilas. |
| `PlayerBindings`, `WasmScripting.LocalPlayerBindings`, `WasmScripting.AvatarBindings`, `WasmScripting.PropBindings`, `WasmScripting.PortalBindings`, `WasmScripting.NetworkingBindings`, `WasmScripting.UtilBindings`, `WasmScripting.WasmUtilsBindings`, `WasmScripting.WorldBindings`, `WasmScripting.WorldSettingsBindings`, `WasmScripting.WorldPermissionsBindings`, `WasmScripting.FileStorageBindings` | Copias del juego. |
| `BindingManager` | Indica qué grupos recibe cada enlazador. |
| `WasmNetworkManager` | Gestiona la cola y los límites de red. |

## Temas relacionados

La [Referencia de la API](index.md) explica qué ofrece cada enlazador y cómo se comprueba el acceso. Consulta también [LocalPlayer.CharacterController](character-controller.md) y [Permisos](../permissions.md).
