---
title: "AvatarAPI"
description: "La variable global AvatarAPI y el objeto Avatar: identidad, altura, huesos, parámetros del Animator e imágenes de avatar."
tags: [lua, api, avatar]
source: "ABI_RC.API.Avatar (Assembly-CSharp.dll)"
sourceHash: "09544e088ea5"
---

Con `AvatarAPI` puedes acceder a dos avatares. `AvatarAPI.LocalAvatar` es el del jugador local y `AvatarAPI.CurrentAvatar` es aquel en el que se ejecuta el script. Desde un objeto [Avatar](#avatar) puedes consultar su ID, su altura, sus huesos humanoides y los parámetros del Animator, además de solicitar su imagen. En [Eventos de avatar](./events#avatar-events) se documentan las funciones de devolución de llamada que se ejecutan al cargar o quitar un avatar.

## Propiedades estáticas

| Nombre | Descripción |
| --- | --- |
| `LocalAvatar : Avatar` | Avatar del jugador local. |
| `CurrentAvatar : Avatar` | Avatar en el que se ejecuta este script. Solo está disponible en scripts de avatar. Si intentas acceder desde otro tipo de script, se produce un error de acceso. |

## Avatar

Puedes obtener un objeto `Avatar` desde `AvatarAPI` o mediante `Player.Avatar` en un objeto [Player](./player-api#player).

### Propiedades

| Propiedad | Descripción |
| --- | --- |
| `AvatarID : string` | ID del recurso del avatar. |
| `Wearer : Player` | [Jugador](./player-api#player) que lleva el avatar. |
| `IsLoaded : bool` | Indica si hay un avatar cargado. |
| `IsHuman : bool` | Indica si el Animator del avatar es humanoide. |

### Altura

| Método | Descripción |
| --- | --- |
| `GetHeight() : float` | Altura del avatar. Si no hay un avatar cargado, devuelve la altura del punto de vista. |
| `GetInitialHeight() : float` | Altura inicial del avatar. Si no hay un avatar cargado, devuelve `1.6`. |

### Huesos

| Método | Descripción |
| --- | --- |
| `HasBone(HumanBodyBones humanBone) : bool` | Indica si el avatar tiene ese hueso humanoide. |
| `GetBonePosition(HumanBodyBones humanBone) : Vector3` | Posición del hueso en el espacio del mundo, o `nil` si el hueso no existe. |
| `GetBoneRotation(HumanBodyBones humanBone) : Quaternion` | Rotación del hueso en el espacio del mundo, o `nil` si el hueso no existe. |
| `GetBonePositionAndRotation(HumanBodyBones humanBone) : Vector3, Quaternion` | Devuelve ambos valores, o `nil` si el hueso no existe. |

`HumanBodyBones` pertenece al módulo `UnityEngine`. Un ejemplo es `UnityEngine.HumanBodyBones.Head`.

### Parámetros del Animator

| Método | Descripción |
| --- | --- |
| `HasParameter(string parameterName) : bool` | Indica si el Animator del avatar tiene ese parámetro. |
| `GetParameterAsBool(string parameterName) : bool` | Valor booleano del parámetro, o `nil` si el parámetro no existe. |
| `GetParameterAsInt(string parameterName) : int` | Valor entero del parámetro, o `nil` si el parámetro no existe. |
| `GetParameterAsFloat(string parameterName) : float` | Valor de coma flotante del parámetro, o `nil` si el parámetro no existe. |
| `SetParameter(string parameterName, bool/int/float value) : void` | Asigna un valor a un parámetro. Convierte el valor al tipo del parámetro. |

`SetParameter` sigue las mismas reglas que los demás [mecanismos de escritura de parámetros](/avatars/parameter-setters/). Los [parámetros básicos](/avatars/animator-parameters/), como `MovementX` o `GestureLeft`, son de solo lectura y los intentos de modificarlos se ignoran sin aviso. En el avatar del jugador local, la llamada pasa por `PlayerSetup.ChangeAnimatorParam`, así que los parámetros sincronizados llegan a los demás jugadores y se actualiza el menú de AAS. En el avatar de un jugador remoto, el valor solo cambia en tu cliente.

:::note[Coming in public-nightly]
Desde la compilación 27075534 (2026-12-02), `SetParameter` no cambia un parámetro de coma flotante, entero o booleano si el valor coincide con el último que escribió el juego. Esto se aplica aunque hayas modificado directamente el Animator entre ambas llamadas, por ejemplo con un método de escritura de `Animator` desde Lua. Los parámetros de tipo Trigger se activan con cada llamada. Si necesitas que un valor repetido surta efecto, evita combinar ambas formas de escritura en el mismo parámetro. Consulta [Escritura de parámetros](/avatars/parameter-setters/) para ver los detalles.
:::

La comprobación de permisos admite cualquier tipo de script y cualquier propietario. Así, un script de un mundo o de un objeto generable también puede cambiar los parámetros del avatar local.

### Imagen del avatar

La imagen debe descargarse primero. `RequestImage` no devuelve ningún valor y llama a tu función cuando termina la solicitud. Puedes verlo en el [ejemplo de perfil de jugador e imagen de avatar](../examples/player-profile-picture).

| Método | Descripción |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Solicita la imagen del avatar. Pasa `true` para recibir una `Texture` en lugar de una `Texture2D`. |
| `callback(texture, avatarId)` | Recibe la textura (o `nil` si la descarga falla) y el ID del avatar. |
