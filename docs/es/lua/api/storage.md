---
title: "Storage"
description: "La variable global Storage guarda un almacén público en JSON y otro privado cifrado por recurso en la computadora del jugador local, y permite leer los almacenes públicos de otros recursos."
tags: [lua, api, persistence]
source: "ABI_RC.Scripting.Persistence.PersistenceCollection (Assembly-CSharp.dll)"
sourceHash: "563efb600b54"
---

Con `Storage`, un script puede conservar datos entre sesiones. `Storage.Public` y `Storage.Private` son almacenes de pares clave-valor para el avatar, el objeto generable o el mundo del script. Se guardan en la computadora del jugador local y solo el propietario del contenido puede escribir en ellos. El juego guarda los cambios en disco automáticamente, así que la API no tiene un método `Save()`.

## Cómo funciona el almacenamiento

Cada cliente conserva sus propios archivos. El almacén está asociado al usuario local y al ID de un recurso, así que cada jugador tiene su propia copia de tus datos. Tenlo en cuenta con los avatares. Si un script se ejecuta en un avatar que lleva otro jugador, lee el archivo que tiene el jugador local para ese avatar, aunque el otro jugador tenga su propia copia.

Los archivos están en la carpeta de datos persistentes del juego, en `Persistence/<your user id>/<Avatars|Props|Worlds>/<asset id>/`. El almacén público se guarda en `public.json` y el privado en `private.dat`.

| Contenido | Límite de tamaño por almacén |
| --- | --- |
| Avatar | 100 KiB (102400 bytes) |
| Objeto generable | 100 KiB (102400 bytes) |
| Mundo | 4 MiB (4194304 bytes) |

Para el límite solo cuentan tus datos. Las cabeceras y el espacio adicional que ocupa el cifrado quedan fuera del cálculo.

### Guardado

Los cambios permanecen en memoria hasta que el juego los guarda en disco. Cada 5 segundos comprueba si hay cambios pendientes y guarda cada almacén modificado como máximo una vez cada 30 segundos. También guarda los cambios cuando deja de ejecutarse el último script que usa el almacén y al salir del juego.

### Permisos por operación

| Operación | Cuándo se permite |
| --- | --- |
| `Get*`, `HasValue`, `CurrentSize`, `IsEncrypted` | Siempre. |
| `Set*`, `Clear()` | Si el propietario del script es local (cualquier script de mundo, de tu propio avatar o de un objeto que generaste). |
| `Storage.Private` | Rige la misma regla que para la escritura. Leer el almacén privado desde el avatar o un objeto generable de otra persona lanza una excepción. |
| `HasData`, `Path`, `SizeAllowed`, `GetPublicStorage` | Si el objeto de almacenamiento pertenece al mismo contenido que el script. |

## Variable global Storage

| Miembro | Descripción |
| --- | --- |
| `Storage.Public` | El [almacén público](#public-bin). |
| `Storage.Private` | El [almacén privado](#private-bin). |
| `Storage.GetPublicStorage(contentType, assetGuid)` | Un [almacén público de solo lectura](#read-only-public-bin) de otro recurso. |

## Miembros de los almacenes

Ambos almacenes tienen los mismos miembros.

### Propiedades

| Nombre | Tipo | Descripción |
| --- | --- | --- |
| `HasData` | `bool` | Indica si se encontró y se cargó un archivo. |
| `SizeAllowed` | `int` | Límite de tamaño del almacén en bytes (consulta la tabla anterior). |
| `CurrentSize` | `int` | Número de bytes ocupados en este momento. |
| `Path` | `string` | Ruta completa del archivo. |
| `IsEncrypted` | `bool` | `true` para el almacén privado y `false` para el público. |

### Métodos

| Nombre | Descripción |
| --- | --- |
| `GetBoolean(string key) : bool?` | Valor booleano, o `nil` si falta. |
| `GetNumber(string key) : number?` | Número, o `nil` si falta el valor. |
| `GetString(string key) : string?` | Cadena, o `nil` si falta el valor. |
| `GetTable(string key) : table?` | Tabla, o `nil` si falta el valor. |
| `HasValue(string key) : bool` | Indica si existe la clave. |
| `SetBoolean(string key, bool? value) : void` | Guarda un valor booleano. Si pasas `nil`, elimina la clave. |
| `SetNumber(string key, number? value) : void` | Guarda un número. Si pasas `nil`, elimina la clave. |
| `SetString(string key, string? value) : void` | Guarda una cadena. Si pasas `nil`, elimina la clave. |
| `SetTable(string key, table? value) : void` | Guarda una tabla. Si pasas `nil`, elimina la clave. |
| `Clear() : void` | Elimina todas las claves. |

:::caution
`SetTable` solo admite `nil`, números, valores booleanos, cadenas y tablas. Elimina sin aviso cualquier otro valor de la tabla y de todas sus tablas anidadas. Las funciones, las corrutinas y los valores userdata quedan fuera del guardado.
:::

## Almacén público

`Storage.Public` se guarda como JSON en texto sin cifrar. Úsalo para los ajustes que el usuario pueda querer editar a mano y para los datos que quieras compartir con otros recursos.

## Almacén privado

`Storage.Private` se guarda en formato binario cifrado. Úsalo para datos del juego que prefieras resguardar de cambios casuales, como la puntuación o el progreso. El archivo sigue estando en la computadora del usuario, así que ten en cuenta que puede manipularlo. Consulta [Seguridad](../security#persistence).

## Almacén público de solo lectura

`Storage.GetPublicStorage(contentType, assetGuid)` abre el almacén público de otro recurso para leerlo. El almacén devuelto solo expone `HasData`, `HasValue` y los métodos `Get*`. Si el archivo no existe, `HasData` vale `false`. Si la cadena del GUID no es válida, se produce un error.

Como `contentType` es un valor de `CVR.CVRContentType`, carga primero el módulo `CVR`.

```lua
CVR = require("CVR")

local bin = Storage.GetPublicStorage(CVR.CVRContentType.Spawnable, "f566d0c9-155a-4280-9eb6-7792f66b5597")
if bin.HasData then
    print(bin.GetNumber("num"))
end
```

Los valores posibles son `CVR.CVRContentType.Avatar`, `CVR.CVRContentType.Spawnable` y `CVR.CVRContentType.World`.

Si quieres ver un script completo, consulta el [ejemplo de persistencia](../examples/persistence).
