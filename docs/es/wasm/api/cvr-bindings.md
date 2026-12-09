---
title: Funciones del anfitrión de CVR
description: Catálogo de las importaciones del módulo WASM de CVR (Player, Avatar, AvatarPoint, LocalPlayer, Networking, Portal, Prop, WasmUtils, World, WorldSettings, WorldPermissions y FileStorage), con los enlazadores que las incluyen y las comprobaciones de acceso que aplica cada función.
tags: [wasm, api, cvr]
source: "WasmScripting.PlayerBindings (Assembly-CSharp.dll)"
sourceHash: "95a35387bbbf"
---

El módulo de importación `CVR` reúne las funciones propias de ChilloutVR a las que pueden llamar los scripts, desde el acceso a jugadores y props hasta la comunicación en red y el almacenamiento de archivos. En total son 226 funciones del anfitrión escritas a mano, con nombres como `Player_fn_GetUserId_1`. Solo los scripts de mundo tienen acceso a World, WorldSettings, WorldPermissions y FileStorage, mientras que el resto de las funciones se enlaza para mundos, props y avatares. La mayoría de los métodos de lectura omiten `CheckAccess`, mientras que los de modificación comprueban el propietario y el alcance.

Las tablas corresponden a CCK 4.0.3-Preview.2-WASM (módulo WASM 0.0.86) y a la compilación public-scripting del 8 de diciembre de 2026 (ID 27217775), que corresponde a la versión estable 2026.4.0 con soporte para scripts. El módulo del CCK importa las 226 funciones con los nombres que tienen en el juego y declara otras 12 importaciones `CVRClone_*` que el juego no define. Por esa razón, el código que usa `CVR.CVRClone` compila, pero solo encuentra implementaciones vacías en todos los contextos. Este caso se describe en [API no expuesta](not-exposed.md#in-the-module-but-not-callable).

## Convenciones [#conventions]

Los nombres de las importaciones del módulo `CVR` siguen los patrones `<Type>_fn_<Method>_<n>` y `<Type>_get_<Property>_<n>`, descritos en la [Referencia de la API](index.md#import-naming).

La columna «API de C#» indica qué miembro se usa en el script, tal como lo declara el CCK en sus implementaciones vacías de los espacios de nombres `CVR` y `WasmScripting` (`Assembly-CSharp.dll`). Las columnas «Propietario» y «Alcance» recogen las máscaras que recibe `CheckAccess(owner, scope, targetScope)`. El valor `none`, que aparece como «ninguno» en las tablas, indica que la función no llama a `CheckAccess`. Si la comprobación de alcance se aplica a una referencia que se pasa como argumento, la celda identifica ese argumento, como en `Self (target)`. Debajo de cada encabezado se indica si las funciones están disponibles en ambos enlazadores, el de mundos y el de props (que también usan los scripts de avatar), o solo en el de mundos. Si un script de prop o de avatar usa una importación exclusiva de mundos, una implementación vacía devuelve un valor predeterminado.

Una llamada a cualquiera de estas funciones fuera del hilo principal de Unity provoca una excepción `InvalidOperationException`.

El acceso desde scripts de avatar está sujeto a la limitación descrita en la [Referencia de la API](index.md#world-linker-versus-prop-linker). En esta versión del juego, su contexto de propietario es `None`, por lo que toda función que compruebe una máscara de propietario lanza `WasmAccessDeniedException` si se llama desde un avatar, incluso con `Any`. En un script de avatar solo se ejecutan las funciones marcadas con `none` («ninguno»).

## Player [#player]

Ambos enlazadores exponen el tipo de C# `CVR.Player`.

| Importación | API de C# | Propietario | Alcance | Notas |
| --- | --- | --- | --- | --- |
| `Player_fn_GetAllPlayers_1` | `Player.GetAllPlayers()` | ninguno | ninguno | Incluye al jugador local |
| `Player_fn_GetRemotePlayers_1` | `Player.GetRemotePlayers()` | ninguno | ninguno | |
| `Player_fn_GetUserId_1` | `GetUserId()` | Any | Any | Devuelve `Guid.Empty` si el mundo no ha concedido `AccessUserIdentity` |
| `Player_fn_GetUsername_1` | `GetUsername()` | Any | Any | El acceso no depende de los permisos del mundo |
| `Player_fn_GetNetworkId_1` | `GetNetworkId()` | ninguno | ninguno | ID de tipo `short` con el que se identifica al destinatario de los mensajes de red |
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

Para mover al jugador local se usan métodos como los de [LocalPlayer.CharacterController](character-controller.md), entre ellos `TeleportTo` y `SetPosition`, ya que las funciones `SetOrigin*` de la tabla aún están sin implementar.

## LocalPlayer [#localplayer]

Ambos enlazadores exponen el tipo de C# `CVR.LocalPlayer`. Su clase anidada `LocalPlayer.CharacterController` controla el movimiento y la física del jugador local y se documenta en [LocalPlayer.CharacterController](character-controller.md).

| Importación | API de C# | Propietario | Alcance | Notas |
| --- | --- | --- | --- | --- |
| `LocalPlayer_get_PlayerObject_1` | `LocalPlayer.PlayerObject` | ninguno | ninguno | Referencia de tipo `Player` al jugador local |
| `LocalPlayer_fn_GetPlaySpaceScale_1` | `GetPlaySpaceScale()` | ninguno | ninguno | |
| `LocalPlayer_fn_GetPlaySpaceOffset_1` | `GetPlaySpaceOffset()` | ninguno | ninguno | |
| `LocalPlayer_fn_SetHeadHiddenCamera_1` | `SetHeadHiddenCamera(Camera, bool)` | Any | Self (camera) | Oculta la cabeza del avatar local en la cámara indicada, que debe pertenecer al contenido donde se ejecuta el script |
| `LocalPlayer_fn_Respawn_1` | `Respawn()` | Any | Any | |

Al adaptar un script antiguo, las llamadas a funciones como `LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation`, `SetImmobilized` e `IgnoreCollision` deben sustituirse por sus equivalentes actuales. Esos métodos se retiraron de `LocalPlayer` y sus reemplazos están en `LocalPlayer.CharacterController`.

## Avatar [#avatar]

Ambos enlazadores exponen el tipo de C# `CVR.Avatar`.

| Importación | API de C# | Propietario | Alcance | Notas |
| --- | --- | --- | --- | --- |
| `Avatar_fn_GetAllAvatars_1` | `Avatar.GetAllAvatars()` | ninguno | ninguno | |
| `Avatar_fn_GetCurrentAvatar_1` | `Avatar.GetCurrentAvatar()` | ninguno | ninguno | Devuelve el avatar en el que se ejecuta el script, o `null` si se ejecuta fuera de un avatar |
| `Avatar_fn_GetWearer_1` | `GetWearer()` | ninguno | ninguno | |
| `Avatar_fn_GetName_1` | `GetName()` | ninguno | ninguno | |
| `Avatar_fn_GetContentId_1` | `GetContentId()` | ninguno | ninguno | |
| `Avatar_fn_GetRootObject_1` | `GetRootObject()` | ninguno | ninguno | |
| `Avatar_fn_GetRootTransform_1` | `GetRootTransform()` | ninguno | ninguno | |
| `Avatar_fn_SetCollisionExcludeLayers_1` | `SetCollisionExcludeLayers(LayerMask)` | Any | Any | El alcance no limita el acceso, por lo que un script de mundo o de prop puede cambiar este ajuste en cualquier avatar |
| `Avatar_fn_GetCollisionExcludeLayers_1` | `GetCollisionExcludeLayers()` | ninguno | ninguno | |
| `Avatar_fn_ResetCollisionExcludeLayers_1` | `ResetCollisionExcludeLayers()` | Any | Any | |

## AvatarPoint [#avatarpoint]

Ambos enlazadores exponen el tipo de C# `CVR.AvatarPoint`, que devuelven `Player.GetViewPoint()` y `GetVoicePoint()`. Ninguna de las funciones de este tipo llama a `CheckAccess`.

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

El módulo del CCK declara las siguientes firmas.

| API de C# | Retorno | Valor que devuelve el juego |
| --- | --- | --- |
| `Transform GetPointTransform()` | `Transform` | Transformación de referencia, o `null` si el avatar carece de ella, como se explica más abajo |
| `Vector3 GetPointPosition()` | posición en el espacio del mundo | Posición de la transformación de referencia o, en su ausencia, del punto alternativo |
| `Vector3 GetLocalPointPosition()` | posición en el espacio local | Posición respecto al hueso de la cabeza en el punto de vista, o respecto al hueso padre en el punto de voz |
| `Vector3 GetRelativePointPosition()` | `Vector3` | Posición del punto menos la posición de la raíz del avatar |
| `Quaternion GetPointRotation()` | rotación en el espacio del mundo | |
| `Quaternion GetLocalPointRotation()` | rotación en el espacio local | |
| `Quaternion GetRelativePointRotation()` | `Quaternion` | Rotación del punto respecto a la rotación de la raíz del avatar |
| `Vector3 GetPointForward()`, `GetPointRight()`, `GetPointUp()` | direcciones en el espacio del mundo | Ejes de la transformación de referencia o, en su ausencia, del punto alternativo |

Los tipos `ABI_RC.Core.Player.AvatarTracking.PlayerAvatarPoint` y `AvatarHeadPoint`, definidos en `Assembly-CSharp.dll`, crean estos puntos. Al cargar un avatar, el juego crea una transformación de referencia para el punto de vista como hija del hueso de la cabeza. Para el punto de voz, usa como padre el hueso configurado para la voz en el avatar. El juego coloca cada transformación en la posición definida para la vista o la voz y la orienta de modo que su eje hacia delante coincida con el del avatar en reposo. Así, el punto de vista acompaña el desplazamiento y la rotación del hueso de la cabeza, incluida la inclinación vertical que alcance ese hueso. Como el punto de vista sigue el hueso, para apuntar exactamente donde indica la mira se usa `Camera.main`. La diferencia se describe en [Cámaras de CVR](cvr-camera.md#the-players-view-cameramain).

Si el avatar no es humanoide o si el punto está marcado como oculto, todos los métodos de lectura recurren a un punto alternativo situado a 1.6 m por encima del objeto del jugador y con su misma rotación, por lo que el vector hacia delante no tiene inclinación vertical. En esta versión del juego, ningún sistema marca el punto como oculto. Tanto la transformación de referencia como la del punto alternativo son objetos del juego con la etiqueta `ABI_INTERNAL_OBJECT`. Sus referencias tienen alcance `ExternalContent`, lo que permite leer las transformaciones, pero impide moverlas.

## Prop [#prop]

Ambos enlazadores exponen el tipo de C# `CVR.Prop`, una clase envolvente de `CVRSpawnable`.

| Importación | API de C# | Propietario | Alcance | Notas |
| --- | --- | --- | --- | --- |
| `Prop_fn_GetAllProps_1` | `Prop.GetAllProps()` | ninguno | ninguno | |
| `Prop_fn_GetCurrentProp_1` | `Prop.GetCurrentProp()` | ninguno | ninguno | Devuelve el prop en el que se ejecuta el script, o `null` si se ejecuta fuera de un prop |
| `Prop_fn_GetSpawner_1` | `GetSpawner()` | ninguno | ninguno | |
| `Prop_fn_GetName_1` | `GetName()` | ninguno | ninguno | |
| `Prop_fn_GetContentId_1` | `GetContentId()` | ninguno | ninguno | |
| `Prop_fn_GetRootObject_1` | `GetRootObject()` | ninguno | ninguno | |
| `Prop_fn_GetRootTransform_1` | `GetRootTransform()` | ninguno | ninguno | |
| `Prop_fn_Destroy_1` | `Destroy()` | Self | Any (target) | Llama a `CVRSpawnable.Delete()` desde un script de mundo o desde un script de prop en el cliente de quien generó el prop |
| `Prop_fn_SetCollisionExcludeLayers_1` | `SetCollisionExcludeLayers(LayerMask)` | Any | Any (target) | |
| `Prop_fn_GetCollisionExcludeLayers_1` | `GetCollisionExcludeLayers()` | ninguno | ninguno | |
| `Prop_fn_ResetCollisionExcludeLayers_1` | `ResetCollisionExcludeLayers()` | Any | Any (target) | |

Incluso con «Any (target)», la comprobación rechaza las referencias con alcance `None`, como la de un recurso de tipo prefab.

## Portal [#portal]

Ambos enlazadores exponen el tipo de C# `CVR.Portal`.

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

## Networking [#networking]

Ambos enlazadores exponen el tipo de C# `WasmScripting.Networking` y ninguna de sus funciones llama a `CheckAccess`. El envío de mensajes y sus límites se describen en [Red](../networking.md).

| Importación | API de C# | Notas |
| --- | --- | --- |
| `Networking_fn_SendMessage_1` | `SendMessage(Span<byte>` o `BufferWriter, short[] playerIds = null, SendType = Unreliable, bool loopback = false)` | El anfitrión recibe `(msgPtr, msgLen, idsPtr, idsLen, sendType)`. Si el envío incluye al cliente local, el módulo se encarga de entregarle el mensaje, ya que el anfitrión nunca pone en cola mensajes para ese cliente |
| `Networking_fn_WillMessageBeDropped_1` | `WillMessageBeDropped(int)` | Devuelve verdadero si añadir el mensaje haría que la cola superara los 262144 bytes o si el mensaje por sí solo rebasa el límite de 8128 bytes por lote al sumar los 15 bytes de cabecera |
| `Networking_fn_NetworkCloggedPercentage_1` | `NetworkCloggedPercentage()` | Consumo actual del límite de ráfaga dividido entre 32768, sin acotar el resultado |
| `Networking_fn_GetInstanceOwner_1` | `GetInstanceOwner()` | La implementación provisional de esta versión devuelve el identificador sin procesar `0` en lugar de consultar quién es el propietario. El módulo recibe así un objeto de la clase envolvente `Player` que no representa a ningún jugador real, por lo que `GetInstanceOwner() == LocalPlayer.PlayerObject` siempre da falso. La alternativa es el patrón del ID de red más bajo descrito en [Red](../networking.md#authority-patterns) |
| `Networking_get_Ping_1` | `Ping` | Milisegundos |
| `Networking_fn_GetServerStartTime_1` | `GetServerStartTime()` | Devuelve `0` en esta versión del juego |
| `Networking_fn_GetServerUptime_1` | `GetServerUptime()` | Resta la hora de inicio a la hora Unix actual en milisegundos, de modo que en esta versión el resultado equivale a la hora Unix actual |

Los mensajes entrantes llegan a la función `CVR_Networking_OnReceiveMessage` que exporta el módulo y quedan disponibles en el script mediante el delegado `Networking.OnReceiveMessage(Player sender, Span<byte> message)`.

## WasmUtils [#wasmutils]

Ambos enlazadores exponen el tipo de C# `WasmScripting.WasmUtils`. El módulo WASM del CCK llama internamente a `WasmUtils_fn_IsDestroyed_1`, `WasmUtils_fn_AddWasmBehaviour_1` y `WasmUtils_fn_CrashVM_1`. Como el CCK no incluye implementaciones vacías públicas de esas funciones en `CVR.CCK.Wasm`, el código del script no las llama. En el anfitrión, las funciones se reparten entre `WasmScripting.UtilBindings` y `WasmScripting.WasmUtilsBindings`.

| Importación | API de C# | Propietario | Alcance | Notas |
| --- | --- | --- | --- | --- |
| `WasmUtils_fn_GetScopeContext_1` | `WasmUtils.GetScopeContext(Object)` | ninguno | ninguno | Alcance de la referencia según el anfitrión |
| `WasmUtils_fn_GetOwnerContext_1` | `WasmUtils.GetOwnerContext()` | ninguno | ninguno | Contexto de propietario de la máquina virtual en la que se ejecuta la llamada |
| `WasmUtils_fn_IsDestroyed_1` | Entorno de ejecución | ninguno | ninguno | Devuelve verdadero si el objeto al que apunta la clase envolvente ya no existe. En el editor, `ProxyExtensions.IsDestroyed()` hace la misma comprobación en C# |
| `WasmUtils_fn_AddWasmBehaviour_1` | Entorno de ejecución | Any | Self (GameObject) | Añade un `WasmRuntimeBehaviour` y llama a `LateInitialize` con el ID del comportamiento |
| `WasmUtils_fn_CrashVM_1` | Entorno de ejecución | ninguno | ninguno | Marca la máquina virtual como fallida y lanza una excepción |

La llamada a `WasmUtils.GetObjectContext()` se resuelve en el propio módulo, por lo que no requiere una importación del anfitrión.

## World [#world]

Solo el enlazador de mundos expone el tipo de C# `CVR.World`.

| Importación | API de C# | Notas |
| --- | --- | --- |
| `World_fn_GetCurrentWorld_1` | `World.GetCurrentWorld()` | Lanza `NotImplementedException` en esta versión del juego |
| `World_get_Name_1` | `Name` | Lanza `NotImplementedException` |
| `World_get_ContentId_1` | `ContentId` | Lanza `NotImplementedException` |

## WorldSettings [#worldsettings]

Solo el enlazador de mundos expone el tipo de C# `CVR.WorldSettings`, que se describe en [Ajustes del mundo](world-settings.md).

| Importación | API de C# | Propietario | Alcance | Llamadas |
| --- | --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | `SetPropVisibility(bool)` | Any | Any | `SpawnableManager.SetSpawnableVisibility` |
| `WorldSettings_fn_SetPlayerVisibility_1` | `SetPlayerVisibility(bool)` | Any | Any | `CVRPlayerManager.SetRemotePlayerVisibility` |

## WorldPermissions [#worldpermissions]

Solo el enlazador de mundos expone el tipo de C# `WasmScripting.WorldPermissions`. Su enlace en el anfitrión se implementa en `WasmScripting.WorldPermissionsBindings` tanto en el CCK como en el juego. El mecanismo se describe en [Permisos del mundo](../world-permissions.md).

| Importación | API de C# | Propietario | Alcance | Notas |
| --- | --- | --- | --- | --- |
| `WorldPermissions_fn_Request_1` | `WorldPermissions.Request(WorldPermissions)` | Any | Any | Lee en la memoria del módulo el conjunto de permisos solicitados y puede abrir el cuadro de diálogo para pedirlos |

El conjunto de permisos concedidos llega a través de `CVR_WorldPermissions_OnWorldPermissionsChanged`, que exporta el módulo, y queda disponible para consulta en `WorldPermissions.CurrentPermissions`.

## FileStorage [#filestorage]

Solo el enlazador de mundos expone el tipo de C# `WasmScripting.FileStorage`. Cada función comprueba `(Any, Any)` y, a continuación, `FileStorageManager` lanza una excepción si el mundo carece de `FileStorageApiAllowed`. Esta API se describe en [Almacenamiento de archivos](../file-storage.md).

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

## API fuera del módulo CVR [#not-in-the-cvr-module]

Algunas API relacionadas con CVR quedan fuera de este módulo. `CVR.CVRInput` prescinde de funciones del anfitrión porque lee una estructura que este escribe en la memoria del módulo, como se describe en [Entrada de CVR](cvr-input.md). El CCK incluye implementaciones vacías de `CVR.CVRCamera`, pero en esta versión el juego carece de las funciones del anfitrión correspondientes, según se explica en [Cámaras de CVR](cvr-camera.md). Las funciones `Debug.Log*`, `Object.Destroy`, `Object.Instantiate` y `GameObject.GetComponent*` / `AddComponent` se enlazan mediante código escrito a mano en el módulo de importación `UnityEngine`, en el espacio de nombres `WasmScripting.Bindings.Manual` de `Assembly-CSharp.dll`. El catálogo figura en [Enlaces de la API](bindings-surface.mdx).

## Código fuente [#source]

| Código | Función |
| --- | --- |
| Espacio de nombres `WasmScripting` en `Assembly-CSharp.dll` | Copias de los enlaces del anfitrión en el CCK. |
| Implementaciones vacías del CCK en los espacios de nombres `CVR` y `WasmScripting` (`Assembly-CSharp.dll`) | API de C# usada para compilar los scripts. |
| `PlayerBindings`, `WasmScripting.LocalPlayerBindings`, `WasmScripting.AvatarBindings`, `WasmScripting.PropBindings`, `WasmScripting.PortalBindings`, `WasmScripting.NetworkingBindings`, `WasmScripting.UtilBindings`, `WasmScripting.WasmUtilsBindings`, `WasmScripting.WorldBindings`, `WasmScripting.WorldSettingsBindings`, `WasmScripting.WorldPermissionsBindings`, `WasmScripting.FileStorageBindings` | Copias de los enlaces del anfitrión en el juego. |
| `BindingManager` | Determina qué grupos de enlaces recibe cada enlazador. |
| `WasmNetworkManager` | Gestiona la cola de mensajes y los límites de red. |

## Temas relacionados [#related]

La distribución de las funciones entre enlazadores y las comprobaciones de acceso se explican en la [Referencia de la API](index.md). La documentación del controlador del personaje y las reglas de acceso se amplían en [LocalPlayer.CharacterController](character-controller.md) y [Permisos](../permissions.md).
