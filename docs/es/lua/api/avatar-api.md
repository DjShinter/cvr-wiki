---
title: "AvatarAPI"
description: "Acceso al ID, la altura, los huesos, los parámetros del Animator y la imagen del avatar mediante la variable global AvatarAPI y el objeto Avatar."
tags: [lua, api, avatar]
source: "ABI_RC.API.Avatar (Assembly-CSharp.dll)"
sourceHash: "09544e088ea5"
---

`AvatarAPI` da acceso tanto al avatar del jugador local, mediante `AvatarAPI.LocalAvatar`, como al avatar en el que se ejecuta el script, mediante `AvatarAPI.CurrentAvatar`. El objeto [Avatar](#avatar) permite consultar el ID, la altura, los huesos del rig humanoide y los parámetros del Animator, además de solicitar la imagen del avatar. Los callbacks de carga y retirada se describen en [Eventos de avatar](./events#avatar-events).

## Propiedades estáticas [#static-properties]

| Nombre | Descripción |
| --- | --- |
| `LocalAvatar : Avatar` | Avatar del jugador local. |
| `CurrentAvatar : Avatar` | Avatar en el que se ejecuta el script. La propiedad solo está disponible para los scripts de avatar y cualquier otro tipo de script recibe un error de acceso al consultarla. |

## Avatar [#avatar]

El objeto `Avatar` se obtiene a través de `AvatarAPI` o al consultar la propiedad `Player.Avatar` de un objeto [Player](./player-api#player).

### Propiedades [#properties]

| Propiedad | Descripción |
| --- | --- |
| `AvatarID : string` | Identificador del recurso del avatar. |
| `Wearer : Player` | Objeto [Player](./player-api#player) del jugador que lleva el avatar. |
| `IsLoaded : bool` | Indica si hay un avatar cargado. |
| `IsHuman : bool` | Indica si el componente Animator del avatar es humanoide. |

### Altura [#height]

| Método | Descripción |
| --- | --- |
| `GetHeight() : float` | Devuelve la altura del avatar o la del punto de vista si no hay ningún avatar cargado. |
| `GetInitialHeight() : float` | Devuelve la altura inicial del avatar o `1.6` si no hay ningún avatar cargado. |

### Huesos [#bones]

| Método | Descripción |
| --- | --- |
| `HasBone(HumanBodyBones humanBone) : bool` | Indica si el rig humanoide del avatar incluye el hueso indicado. |
| `GetBonePosition(HumanBodyBones humanBone) : Vector3` | Devuelve la posición del hueso en el espacio del mundo o `nil` si el avatar carece de ese hueso. |
| `GetBoneRotation(HumanBodyBones humanBone) : Quaternion` | Devuelve la rotación del hueso en el espacio del mundo o `nil` si el avatar carece de ese hueso. |
| `GetBonePositionAndRotation(HumanBodyBones humanBone) : Vector3, Quaternion` | Devuelve tanto la posición como la rotación, o `nil` si el avatar carece de ese hueso. |

La enumeración `HumanBodyBones` está en el módulo `UnityEngine`, del que se obtiene, por ejemplo, el valor `UnityEngine.HumanBodyBones.Head`.

### Parámetros del Animator [#animator-parameters]

| Método | Descripción |
| --- | --- |
| `HasParameter(string parameterName) : bool` | Indica si el Animator del avatar contiene el parámetro indicado. |
| `GetParameterAsBool(string parameterName) : bool` | Devuelve el valor del parámetro como booleano o `nil` si el parámetro no existe. |
| `GetParameterAsInt(string parameterName) : int` | Devuelve el valor del parámetro como entero o `nil` si el parámetro no existe. |
| `GetParameterAsFloat(string parameterName) : float` | Devuelve el valor del parámetro en coma flotante o `nil` si el parámetro no existe. |
| `SetParameter(string parameterName, bool/int/float value) : void` | Asigna el valor tras convertirlo al tipo del parámetro. |

`SetParameter` se rige por las mismas reglas que los demás [mecanismos de escritura de parámetros](/avatars/parameter-setters/), por lo que ignora sin aviso los intentos de modificar [parámetros básicos](/avatars/animator-parameters/) de solo lectura, como `MovementX` o `GestureLeft`. Si se modifica el avatar del jugador local, la llamada pasa por `PlayerSetup.ChangeAnimatorParam`, de modo que los cambios en los parámetros sincronizados llegan a los demás jugadores y el menú de AAS se actualiza. Si se modifica el avatar de un jugador remoto, el valor solo cambia en el cliente que ejecuta el script.

:::note[Próximamente en public-nightly]
Desde la compilación 27075534 (2026-12-02), una llamada a `SetParameter` sobre un parámetro de coma flotante, entero o booleano no tiene efecto si el valor coincide con el último que escribió el juego para ese parámetro, aunque el Animator se haya modificado directamente desde entonces, por ejemplo mediante un método de escritura de `Animator` desde Lua. Los parámetros de tipo Trigger quedan exentos de esta comprobación y se activan de nuevo con cada llamada. Si un valor repetido debe surtir efecto, conviene evitar que ambas formas de escritura se usen en el mismo parámetro. En [Escritura de parámetros](/avatars/parameter-setters/) se explica este comportamiento en detalle.
:::

La comprobación de permisos admite scripts de cualquier tipo y propietario, por lo que un script de mundo o de prop también puede modificar los parámetros del avatar local.

### Imagen del avatar [#avatar-picture]

Como primero hay que descargar la imagen, `RequestImage` no devuelve ningún valor e invoca el callback al finalizar la solicitud. El [ejemplo de perfil de jugador e imagen de avatar](../examples/player-profile-picture) muestra cómo se usa.

| Método | Descripción |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Solicita la imagen del avatar. Si se pasa `true`, el callback recibe una `Texture` en lugar de una `Texture2D`. |
| `callback(texture, avatarId)` | Se invoca con la textura (o `nil` si falla la descarga) y el ID del avatar. |
