---
title: "AvatarAPI"
description: "La variable global AvatarAPI y el objeto Avatar: identidad, altura, huesos, parámetros del Animator e imágenes de avatares."
tags: [lua, api, avatar]
source: "ABI_RC.API.Avatar (Assembly-CSharp.dll)"
sourceHash: "5d8062948b73"
---

`AvatarAPI` da acceso a dos avatares: `AvatarAPI.LocalAvatar` corresponde al avatar del jugador local y `AvatarAPI.CurrentAvatar` al avatar en el que se ejecuta el script. Un objeto [Avatar](#avatar) permite consultar el ID, la altura, los huesos humanoides y los parámetros del Animator, además de solicitar la imagen del avatar. Los callbacks de carga y retirada se describen en [Eventos de avatar](./events#avatar-events).

## Propiedades estáticas [#static-properties]

| Nombre | Descripción |
| --- | --- |
| `LocalAvatar : Avatar` | Avatar del jugador local. |
| `CurrentAvatar : Avatar` | Avatar en el que se ejecuta el script. Solo está disponible en scripts de avatar. Si un script de prop o de mundo consulta esta propiedad, se produce el error `Access to property CurrentAvatar (get) denied in a PROP object context.` (o `WORLD`) y el script se detiene. |

## Avatar [#avatar]

Se obtiene un objeto `Avatar` desde `AvatarAPI` o mediante la propiedad `Player.Avatar` de un objeto [Player](./player-api#player).

### Propiedades [#properties]

| Propiedad | Descripción |
| --- | --- |
| `AvatarID : string` | ID del recurso del avatar o una cadena vacía mientras no haya ningún avatar cargado. |
| `Wearer : Player` | Objeto [Player](./player-api#player) del jugador que lleva el avatar. |
| `IsLoaded : bool` | Indica si el avatar del jugador está cargado en el cliente local. Devuelve `false` durante la carga, cuando se muestra su Lookalike o la figura de sustitución porque el avatar está bloqueado o la carga ha fallado, y tras descargar de memoria un avatar oculto (véase [Eventos de avatar](./events#avatar-events)). |
| `IsHuman : bool` | Indica si el Animator del avatar es humanoide. |

### Altura [#height]

| Método | Descripción |
| --- | --- |
| `GetHeight() : float` | Altura del avatar. Si no hay ningún avatar cargado, devuelve la altura del punto de vista. |
| `GetInitialHeight() : float` | Altura inicial del avatar. Devuelve `1.6` si no hay ningún avatar cargado. |

### Huesos [#bones]

| Método | Descripción |
| --- | --- |
| `HasBone(HumanBodyBones humanBone) : bool` | Indica si el avatar tiene ese hueso humanoide. |
| `GetBonePosition(HumanBodyBones humanBone) : Vector3` | Posición del hueso en el espacio del mundo o `nil` si no existe. |
| `GetBoneRotation(HumanBodyBones humanBone) : Quaternion` | Rotación del hueso en el espacio del mundo o `nil` si no existe. |
| `GetBonePositionAndRotation(HumanBodyBones humanBone) : Vector3, Quaternion` | Ambos valores o `nil` si el hueso no existe. |

La enumeración `HumanBodyBones` pertenece al módulo `UnityEngine`. Un ejemplo de sus valores es `UnityEngine.HumanBodyBones.Head`.

### Parámetros del Animator [#animator-parameters]

| Método | Descripción |
| --- | --- |
| `HasParameter(string parameterName) : bool` | Indica si el Animator del avatar contiene ese parámetro. |
| `GetParameterAsBool(string parameterName) : bool` | Valor booleano del parámetro o `nil` si no existe. |
| `GetParameterAsInt(string parameterName) : int` | Valor entero del parámetro o `nil` si no existe. |
| `GetParameterAsFloat(string parameterName) : float` | Valor del parámetro en coma flotante o `nil` si no existe. |
| `SetParameter(string parameterName, bool/int/float value) : void` | Modifica un parámetro. El valor se convierte al tipo real del parámetro. |

`SetParameter` sigue las mismas reglas que los demás [mecanismos de escritura de parámetros](/avatars/parameter-setters/). Los [parámetros básicos](/avatars/animator-parameters/), como `MovementX` o `GestureLeft`, son de solo lectura y cualquier intento de modificarlos se ignora sin aviso. En el avatar del jugador local, el cambio funciona igual que desde el menú: los parámetros sincronizados llegan a los demás jugadores y Advanced Avatar Settings muestra el nuevo valor tanto en el menú rápido como en el principal. En el avatar de un jugador remoto, el valor solo cambia en el cliente que ejecuta el script.

Al llamar a `SetParameter` sobre un parámetro de coma flotante, entero o booleano, el cambio no surte efecto si el valor coincide con el último que escribió el juego, aunque se haya modificado el Animator directamente desde entonces (por ejemplo, mediante un método de escritura de `Animator` desde Lua). Los parámetros de tipo Trigger quedan exentos y se activan con cada llamada. Si es necesario que un valor repetido surta efecto, se debe evitar combinar ambas formas de escritura sobre un mismo parámetro. En [Escritura de parámetros](/avatars/parameter-setters/) se explica este comportamiento en detalle.

Cualquier script puede llamar a `SetParameter`, independientemente del contenido al que pertenezca y de su propietario, por lo que un script de mundo o de prop también puede modificar los parámetros del avatar local. Con la opción de ejecución activada, el script de avatar solo se ejecuta para quien lleva el avatar, de modo que `AvatarAPI.CurrentAvatar.SetParameter(...)` modifica su propio avatar y los parámetros sincronizados llegan a los demás jugadores.

### Imagen del avatar [#avatar-picture]

La imagen debe descargarse primero, por lo que `RequestImage` no devuelve ningún valor e invoca el callback una vez finalizada la solicitud. El [ejemplo de perfil de jugador e imagen de avatar](../examples/player-profile-picture) muestra cómo funciona.

| Método | Descripción |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Solicita la imagen del avatar. Con `true`, se recibe una `Texture` en lugar de una `Texture2D`. |
| `callback(texture, avatarId)` | Se invoca con la textura (o `nil` si falla la descarga) y el ID del avatar. |
