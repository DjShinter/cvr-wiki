---
title: "Storage"
description: "La variable global Storage ofrece un almacén público en JSON y otro privado cifrado por recurso en el equipo del jugador local, además de acceso de solo lectura a los almacenes públicos de otros recursos."
tags: [lua, api, persistence]
source: "ABI_RC.Scripting.Persistence.PersistenceCollection (Assembly-CSharp.dll)"
sourceHash: "3bd1ad1763e7"
---

`Storage` permite que un script conserve datos entre sesiones, como los ajustes, un récord de puntuación o el progreso en un mundo. `Storage.Public` y `Storage.Private` son almacenes de pares de clave y valor que se guardan en el equipo del jugador local para el avatar, el prop o el mundo correspondiente. Solo el propietario del contenido puede escribir en ellos. No existe un método `Save()`, ya que el juego escribe los cambios en disco de forma automática.

## Funcionamiento del almacenamiento [#how-storage-works]

Cada jugador dispone de sus propios archivos en su equipo y no se comparte ningún dato por la red. Cada almacén está asociado al usuario local y al ID de un recurso, por lo que cada jugador tiene una copia independiente de los datos del recurso. Esto es importante en los avatares y props que tienen desmarcada la casilla de ejecución exclusiva del propietario: un script en el avatar de otro jugador lee el archivo del jugador local para ese avatar, no el de quien lo lleva.

Los archivos se encuentran en la carpeta de datos del juego, `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` en Windows, dentro de `Persistence\<your user id>\<Avatars|Props|Worlds>\<asset id>\`. El almacén público es `public.json` y el privado es `private.dat`. Desde un script, `Storage.Public.Path` devuelve la ruta completa.

| Contenido | Límite de tamaño por almacén |
| --- | --- |
| Avatar | 100 KiB (102400 bytes) |
| Prop | 100 KiB (102400 bytes) |
| Mundo | 4 MiB (4194304 bytes) |

El límite se aplica únicamente a los datos del script, sin incluir las cabeceras ni el espacio adicional del cifrado.

### Guardado [#saving]

Los cambios permanecen en memoria hasta que el juego los escribe en disco. El juego comprueba cada 5 segundos si hay cambios y escribe cada almacén modificado como máximo una vez cada 30 segundos. También lo guarda cuando deja de ejecutarse el último script que lo usa (al eliminar el prop o descargar el avatar o el mundo) y al cerrar el juego. Si el juego se cierra de forma inesperada, se pierden los cambios realizados desde la última escritura.

### Permisos por operación [#who-can-do-what]

| Operación | Condición de acceso |
| --- | --- |
| `Get*`, `HasValue`, `HasData`, `CurrentSize`, `SizeAllowed`, `Path`, `IsEncrypted` en `Storage.Public` | Siempre. |
| `Set*` y `Clear()` en cualquiera de los almacenes | El jugador local es propietario del contenido: cualquier script de mundo, el avatar que lleva o un prop que ha generado. |
| Cualquier operación en `Storage.Private`, incluida la lectura | La misma condición, solo el propietario. En el avatar o el prop de otro jugador, incluso leer `Storage.Private` produce un error. |
| `Storage.GetPublicStorage(...)` | Siempre. |

Con la casilla de ejecución exclusiva del propietario marcada, solo el propietario ejecuta los scripts de avatar o de prop, por lo que estas restricciones solo afectan al script si se desmarca la casilla. En [Contexto y permisos](./context-and-permissions) se explica el ajuste.

## Variable global Storage [#storage-global]

| Miembro | Descripción |
| --- | --- |
| `Storage.Public` | [Almacén público](#public-bin). |
| `Storage.Private` | [Almacén privado](#private-bin). |
| `Storage.GetPublicStorage(contentType, assetGuid)` | [Almacén público de solo lectura](#read-only-public-bin) de otro recurso. |

## Miembros de los almacenes [#bin-members]

Los dos almacenes tienen los mismos miembros.

### Propiedades [#properties]

| Nombre | Tipo | Descripción |
| --- | --- | --- |
| `HasData` | `bool` | Indica si se ha encontrado y cargado un archivo. |
| `SizeAllowed` | `int` | Número de bytes permitidos en el almacén (véase la tabla anterior). |
| `CurrentSize` | `int` | Tamaño de los datos del almacén la última vez que el juego los guardó. El almacén público también actualiza esta propiedad al cargar el archivo, mientras que en el privado vale `0` hasta el primer guardado. Las llamadas a `Set*` no modifican este valor. |
| `Path` | `string` | Ruta completa del archivo. |
| `IsEncrypted` | `bool` | `true` en el almacén privado y `false` en el público. |

### Métodos [#methods]

| Nombre | Descripción |
| --- | --- |
| `GetBoolean(string key) : bool?` | Valor como booleano, o `nil` si no existe. |
| `GetNumber(string key) : number?` | Valor como número, o `nil` si no existe. |
| `GetString(string key) : string?` | Valor como cadena, o `nil` si no existe. |
| `GetTable(string key) : table?` | Valor como tabla, o `nil` si no existe. |
| `HasValue(string key) : bool` | Indica si la clave está presente. |
| `SetBoolean(string key, bool? value) : void` | Establece un valor booleano o elimina la clave con `nil`. |
| `SetNumber(string key, number? value) : void` | Establece un número o elimina la clave con `nil`. |
| `SetString(string key, string? value) : void` | Establece una cadena o elimina la clave con `nil`. |
| `SetTable(string key, table? value) : void` | Guarda una copia de la tabla o elimina la clave con `nil`. |
| `Clear() : void` | Elimina todas las claves. |

:::caution
`SetTable` descarta sin aviso cualquier valor de la tabla o de sus tablas anidadas que no sea `nil`, un número, un booleano, una cadena o una tabla. Las funciones, las corrutinas y los valores userdata, como los vectores o los GameObjects, no se guardan. Para conservar un vector, se guardan `x`, `y` y `z` como números en lugar de guardar un `Vector3`.

Si una tabla contiene una entrada en el índice `1`, `SetTable` conserva únicamente la parte que forma una lista (`[1]`, `[2]` y los índices siguientes hasta el primero que falte) y descarta todas las demás claves, incluidas las que tienen nombre. La misma regla se aplica a las tablas anidadas. Las listas y los campos con nombre se deben guardar en tablas separadas, por ejemplo, `{ items = {1, 2, 3}, count = 3 }`.
:::

`SetTable` guarda una copia, por lo que las modificaciones posteriores de la tabla no cambian los datos guardados. Es necesario volver a llamar a `SetTable` después de modificarla.

## Almacén público [#public-bin]

`Storage.Public` se guarda en formato JSON sin cifrar. Es adecuado para ajustes que el usuario pueda querer editar a mano y para datos que deban estar disponibles para otros contenidos.

## Almacén privado [#private-bin]

`Storage.Private` se guarda en formato binario cifrado y está destinado a datos de estado que se quieren proteger de modificaciones casuales, como las puntuaciones o el progreso. El archivo sigue estando en el equipo del usuario y no es inmune a la manipulación (véase [Seguridad](../security#persistence)).

## Almacén público de solo lectura [#read-only-public-bin]

`Storage.GetPublicStorage(contentType, assetGuid)` abre el almacén público de otro recurso en modo de lectura, por ejemplo, para que un prop consulte los ajustes que un mundo ha guardado para el mismo jugador. El almacén devuelto solo dispone de `HasData`, `HasValue` y los métodos `Get*`. Si el archivo no existe, `HasData` vale `false`. Una cadena que no corresponda a un GUID válido produce un error y detiene el script, por lo que las entradas del usuario se deben validar antes de pasarlas al método.

Como `contentType` es un valor de `CVR.CVRContentType`, primero hay que cargar el módulo `CVR`:

```lua
CVR = require("CVR")

local bin = Storage.GetPublicStorage(CVR.CVRContentType.Spawnable, "f566d0c9-155a-4280-9eb6-7792f66b5597")
if bin.HasData then
    print(bin.GetNumber("num"))
end
```

Los valores posibles son `CVR.CVRContentType.Avatar`, `CVR.CVRContentType.Spawnable` y `CVR.CVRContentType.World`.

## Errores de guardado [#when-saving-goes-wrong]

Si hay un problema de guardado, el juego lo registra en `Player.log` sin producir un error en el script. Si un almacén supera su límite de tamaño cuando el juego intenta guardarlo, se omite el guardado, el archivo conserva en disco su contenido anterior y aparece en el registro una línea que empieza por `Failed to save the persistence file`. `CurrentSize` solo se actualiza al guardar el almacén, por lo que no refleja los cambios de inmediato y, si falla el guardado, conserva el último tamaño válido. El juego tampoco vuelve a intentarlo hasta que cambia el almacén. Es necesario limitar el crecimiento de las listas, por ejemplo, estableciendo un número máximo de entradas.

Si un archivo no se puede leer al cargar el contenido, el juego inicializa ese almacén vacío, conserva a su lado el archivo dañado con la extensión `.broken.load` añadida al nombre y registra `Failed to load the persistence file ... The file has been Reset...`. Para el script, `HasData` vale `false`, igual que en la primera ejecución.

## Pruebas [#testing]

Para repetir la prueba de una primera ejecución, se elimina la carpeta del recurso dentro de `Persistence` mientras el contenido no está cargado, por ejemplo, con el juego cerrado. De lo contrario, el juego vuelve a escribir los cambios pendientes de guardar al descargar el contenido. La forma más rápida de comprobar qué datos ha guardado el script es abrir `public.json` en un editor de texto.

El [ejemplo de persistencia](../examples/persistence) contiene un script completo.
