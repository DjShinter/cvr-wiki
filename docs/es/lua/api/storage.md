---
title: "Storage"
description: "La variable global Storage ofrece, para cada recurso, un almacén público en JSON y otro privado cifrado en el equipo del jugador local, además de acceso de solo lectura a los almacenes públicos de otros recursos."
tags: [lua, api, persistence]
source: "ABI_RC.Scripting.Persistence.PersistenceCollection (Assembly-CSharp.dll)"
sourceHash: "563efb600b54"
---

`Storage` permite que un script conserve datos entre sesiones. Los almacenes `Storage.Public` y `Storage.Private` guardan pares de clave y valor en el equipo del jugador local para el avatar, el prop o el mundo al que pertenece el script, y solo el propietario del contenido puede escribir en ellos. La API prescinde de un método `Save()` porque el propio juego guarda los cambios en disco.

## Funcionamiento del almacenamiento [#how-storage-works]

Cada cliente conserva sus propios archivos. Como el almacén está asociado al usuario local y al ID de un recurso concreto, cada jugador tiene su propia copia de los datos de ese recurso. En el caso de los avatares, esto significa que un script que se ejecuta en el avatar de otro jugador lee el archivo del jugador local para ese avatar, en lugar del archivo de quien lo lleva.

Dentro de la carpeta de datos persistentes del juego, la ruta `Persistence/<your user id>/<Avatars|Props|Worlds>/<asset id>/` contiene el almacén público en `public.json` y el privado en `private.dat`.

| Contenido | Límite de tamaño por almacén |
| --- | --- |
| Avatar | 100 KiB (102400 bytes) |
| Prop | 100 KiB (102400 bytes) |
| Mundo | 4 MiB (4194304 bytes) |

El límite solo se aplica a los datos del script. Las cabeceras y el espacio adicional del cifrado quedan fuera del cálculo.

### Guardado [#saving]

Los cambios se mantienen en memoria hasta que el juego los escribe en disco. El juego comprueba cada 5 segundos si hay escrituras pendientes y guarda cada almacén modificado como máximo una vez cada 30 segundos. También guarda el almacén cuando ya no queda ningún script que lo use y al cerrarse el juego.

### Permisos por operación [#who-can-do-what]

| Operación | Condición de acceso |
| --- | --- |
| `Get*`, `HasValue`, `CurrentSize`, `IsEncrypted` | Siempre. |
| `Set*`, `Clear()` | El contexto de propietario del script debe ser local. Esto incluye cualquier script de mundo y los scripts de un avatar que lleve el jugador local o de un prop que haya generado. |
| `Storage.Private` | Se aplica la misma regla que para la escritura, de modo que intentar leer el almacén privado desde un avatar o prop de otro jugador lanza una excepción. |
| `HasData`, `Path`, `SizeAllowed`, `GetPublicStorage` | El objeto de almacenamiento debe corresponder al mismo contenido que el script. |

## Variable global Storage [#storage-global]

| Miembro | Descripción |
| --- | --- |
| `Storage.Public` | El [almacén público](#public-bin). |
| `Storage.Private` | El [almacén privado](#private-bin). |
| `Storage.GetPublicStorage(contentType, assetGuid)` | Acceso al [almacén público de solo lectura](#read-only-public-bin) de otro recurso. |

## Miembros de los almacenes [#bin-members]

Los almacenes público y privado exponen los mismos miembros.

### Propiedades [#properties]

| Nombre | Tipo | Descripción |
| --- | --- | --- |
| `HasData` | `bool` | Indica si se ha encontrado y cargado el archivo del almacén. |
| `SizeAllowed` | `int` | Tamaño máximo del almacén, en bytes, según la tabla anterior. |
| `CurrentSize` | `int` | Número de bytes que ocupan los datos en ese momento. |
| `Path` | `string` | Ruta completa al archivo del almacén. |
| `IsEncrypted` | `bool` | `true` para el almacén privado y `false` para el público. |

### Métodos [#methods]

| Nombre | Descripción |
| --- | --- |
| `GetBoolean(string key) : bool?` | Devuelve el valor como booleano, o `nil` si no se ha guardado ningún valor. |
| `GetNumber(string key) : number?` | Devuelve el valor como número, o `nil` si no se ha guardado ningún valor. |
| `GetString(string key) : string?` | Devuelve el valor como cadena, o `nil` si no se ha guardado ningún valor. |
| `GetTable(string key) : table?` | Devuelve el valor como tabla, o `nil` si no se ha guardado ningún valor. |
| `HasValue(string key) : bool` | Indica si la clave está presente en el almacén. |
| `SetBoolean(string key, bool? value) : void` | Guarda un valor booleano o elimina la clave si recibe `nil`. |
| `SetNumber(string key, number? value) : void` | Guarda un número o elimina la clave si recibe `nil`. |
| `SetString(string key, string? value) : void` | Guarda una cadena o elimina la clave si recibe `nil`. |
| `SetTable(string key, table? value) : void` | Guarda una tabla o elimina la clave si recibe `nil`. |
| `Clear() : void` | Elimina todas las claves del almacén. |

:::caution
Al guardar una tabla, `SetTable` descarta sin aviso cualquier valor que no sea `nil`, un número, un booleano, una cadena o una tabla. Esto se aplica también a las tablas anidadas, por lo que quedan sin guardar las funciones, las corrutinas y los valores userdata.
:::

## Almacén público [#public-bin]

`Storage.Public` se guarda como JSON en texto sin cifrar, por lo que resulta adecuado para ajustes que el usuario pueda editar a mano y para datos que deban quedar disponibles para otros recursos.

## Almacén privado [#private-bin]

`Storage.Private` se guarda en formato binario cifrado y está pensado para datos que se quieren proteger de modificaciones casuales, como las puntuaciones o el progreso. Como el archivo sigue en el equipo del usuario, este puede manipularlo, tal como se explica en [Seguridad](../security#persistence).

## Almacén público de solo lectura [#read-only-public-bin]

`Storage.GetPublicStorage(contentType, assetGuid)` abre el almacén público de otro recurso en modo de solo lectura y lo devuelve con acceso únicamente a `HasData`, `HasValue` y los métodos `Get*`. Si el archivo no existe, `HasData` vale `false`, mientras que una cadena de GUID no válida produce un error.

Como `contentType` recibe un valor de `CVR.CVRContentType`, primero se debe cargar el módulo `CVR`.

```lua
CVR = require("CVR")

local bin = Storage.GetPublicStorage(CVR.CVRContentType.Spawnable, "f566d0c9-155a-4280-9eb6-7792f66b5597")
if bin.HasData then
    print(bin.GetNumber("num"))
end
```

Los valores admitidos son `CVR.CVRContentType.Avatar`, `CVR.CVRContentType.Spawnable` y `CVR.CVRContentType.World`.

El [ejemplo de persistencia](../examples/persistence) incluye un script completo.
