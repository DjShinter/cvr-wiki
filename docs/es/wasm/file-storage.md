---
title: Almacenamiento de archivos
description: Cómo guardan archivos entre sesiones los scripts de mundo de CVR, cómo se guardan en disco, cómo funciona la cuota que aprueba el usuario y qué problemas tiene la versión actual del juego.
tags: [wasm, storage]
source: "WasmScripting.FileStorageManager (Assembly-CSharp.dll)"
sourceHash: "1c1571744847"
---

Solo los scripts de mundo pueden guardar datos entre sesiones. Cada mundo guarda sus archivos en `ChilloutVR/WorldData/{worldId}/LocalStorage/`, dentro de la carpeta de datos locales de la aplicación. El juego enmascara cada archivo con XOR y una clave aleatoria de 128 bytes. Tú accedes a los archivos por nombre y el juego los guarda con un hash, así que en la práctica funciona como un almacén de pares clave-valor. La cuota depende de los permisos del mundo y es de 4 MB salvo que pidas más en la solicitud.

## Requisitos previos

El script debe ser de mundo. Las funciones de `FileStorage` solo existen en el enlazador de mundos. En un avatar o un objeto generable, cada llamada es una implementación vacía que devuelve un valor predeterminado.

El usuario también debe haber concedido el permiso de mundo `FileStorageApiAllowed`. Hasta entonces, todas las llamadas lanzan `WasmAccessDeniedException` con el mensaje "File Storage API is currently not permitted." (consulta [Permisos del mundo](world-permissions.md)). Todo lo que escribas debe caber en la cuota aprobada de `FileStorageStorageLimit`.

En la versión actual del juego también necesitas `FileStorageReadRawFiles` para crear archivos. Sin ese permiso, buscar un nombre para el que todavía no existe un archivo da un resultado vacío y la primera llamada a `WriteFile` con ese nombre lanza `ArgumentNullException`. Consulta [Diferencias en la versión actual del juego](#differences-in-the-current-game-build).

## Solicitud de permisos

En la implementación actual del CCK, `WasmScripting.FileStorage` es un adaptador que reenvía todas las llamadas directamente a `FileStorageManager`. Como carece de funciones auxiliares `CanUseFileStorage` y `RequestUseFileStorage`, llama a `WorldPermissions.Request` directamente. Solicita también la lectura de archivos sin procesar para poder crear archivos en la versión actual del juego.

```csharp
var granted = WorldPermissions.CurrentPermissions;
if (!granted.FileStorageApiAllowed || !granted.FileStorageReadRawFiles)
{
    WorldPermissions.Request(new WorldPermissions
    {
        FileStorageApiAllowed = true,
        FileStorageReadRawFiles = true,
        FileStorageStorageLimit = 4_194_304,
    });
    return;
}

byte[] save = FileStorage.FileExists("save.dat")
    ? FileStorage.ReadFile("save.dat").Bytes
    : null; // no save yet, start from the initial state
```

Después, maneja `OnWorldPermissionsChanged` para retomar la operación cuando el usuario acepte. El usuario puede conceder el permiso de almacenamiento y denegar la lectura de archivos sin procesar, así que comprueba ambos indicadores.

```csharp
void OnWorldPermissionsChanged()
{
    var granted = WorldPermissions.CurrentPermissions;
    if (granted.FileStorageApiAllowed && granted.FileStorageReadRawFiles) LoadFromDisk();
}
```

## API disponible

`FileStorageBindings` (cuya copia en el CCK es `WasmScripting.FileStorageBindings`) define once funciones del anfitrión en el módulo de importación `CVR`. Solo se enlazan en el enlazador de mundos. Cada una comprueba el acceso con `(Any, Any, Any)` y después llama a `FileStorageManager.CheckAPIAccess`.

| API del módulo (`WasmScripting.FileStorage`) | Importación del anfitrión | Notas |
| --- | --- | --- |
| `CVRFile ReadFile(string name)` | `FileStorage_fn_ReadFile_1` | Lee el archivo completo. El anfitrión reserva espacio para el resultado en la memoria del módulo. |
| `CVRFile ReadFile(string name, int offset, int length)` | `FileStorage_fn_ReadFile_2` | Lee un intervalo de bytes. Devuelve un resultado vacío si el intervalo rebasa el final del archivo. |
| `void WriteFile(string name, Span<byte> bytes)` | `FileStorage_fn_WriteFile_1` | Reemplaza el archivo y comprueba la cuota. |
| `void WriteFile(string name, Span<byte> bytes, int offset)` | `FileStorage_fn_WriteFile_2` | Está pensada para escribir a partir de un desplazamiento. En la versión actual del juego añade los datos al final (consulta la sección correspondiente más abajo). |
| `void DeleteFile(string name)` | `FileStorage_fn_DeleteFile_1` | |
| `void RenameFile(string oldName, string newName)` | `FileStorage_fn_RenameFile_1` | Cambia el nombre dentro del mismo mundo. Lanza `IOException` si ya existe el destino. |
| `bool FileExists(string name)` | `FileStorage_fn_FileExists_1` | |
| `string[] GetFiles()` | `FileStorage_fn_GetFiles_1` | Devuelve todos los nombres. |
| `int GetFileSize(string name)` | `FileStorage_fn_GetFileSize_1` | Devuelve el tamaño en bytes en disco en la versión actual del juego, incluida la cabecera. |
| `long GetTotalSize()` | `FileStorage_fn_GetTotalSize_1` | Devuelve los bytes que usa el mundo. |
| `long GetTotalCapacity()` | `FileStorage_fn_GetTotalCapacity_1` | Devuelve la cuota vigente. |

Los nombres se transfieren entre el módulo y el anfitrión en UTF-8 (`WasmBindingUtils.ReadString`).

## Formato en disco

```text
<LocalApplicationData>/ChilloutVR/WorldData/{worldId}/
  WasmPermissions.json       permission decisions (see World Permissions)
  LocalStorage/
    index.wasmdata           hash to original-name map
    {hash}.wasmdata          one committed file per entry
```

`FileStorageManager` escribe cada archivo `.wasmdata` con este formato.

```text
[ 1 byte      ] filename length (N), limit 100 chars
[ N bytes     ] UTF-8 filename
[ 128 bytes   ] random XOR key (one per file)
[ remaining   ] data XOR-masked with the 128-byte key (repeating)
```

El juego escribe primero en `{hash}.part.wasmdata`. Cuando acaba la operación, borra el antiguo `{hash}.wasmdata` y pone el archivo temporal en su lugar. Lo hace incluso si la escritura lanza una excepción a mitad de camino, así que un fallo puede dejar un archivo truncado.

`index.wasmdata` cuenta para la cuota y el límite de 1000 archivos como cualquier otro archivo `.wasmdata`. En la versión actual del juego, la búsqueda en el índice siempre falla. Cuando encuentra un registro que coincide, interrumpe la búsqueda sin localizar el archivo y pasa a recorrer la carpeta. Si encuentra el archivo al recorrerla, el juego escribe otro registro de (32 + longitud del nombre) × 2 + 2 bytes en el punto del índice donde dejó de leer. Si el índice es pequeño, ese punto coincide con el final del archivo y el índice crece. Si el índice supera el tamaño del búfer de lectura o la búsqueda se detuvo antes por una coincidencia, el registro puede sobrescribir bytes existentes. En ambos casos, el índice es un registro poco fiable de tus archivos y ocupa parte de la cuota.

## Nombres de archivo

Pasa nombres lógicos como `"player_stats.bin"` o `"session/last-run.json"`. El juego calcula el hash del nombre, así que una barra no crea una subcarpeta y el nombre en disco siempre es un solo hash. Todos los nombres comparten un espacio sin jerarquías. Si quieres agrupar archivos, hazlo con sus nombres.

## Cuota

La solicitud pide 4 MB de forma predeterminada (`FileStorageStorageLimit = 4194304` en `WorldPermissions` y en la implementación del CCK). El límite de un mundo es 0 hasta que se aplica una solicitud. El usuario puede cambiarlo en el primer aviso de permisos o más adelante en la interfaz de CVR, que ofrece 46 valores desde 1 KB hasta 16 GB.

Si una escritura hace que `sum(file sizes) + bufferSize` supere `_maxSizeLimit`, `FileStorageManager.CheckCanWrite` recorre el contenido de la carpeta y rechaza la operación con una excepción. Crear un archivo `.wasmdata` cuando ya hay 1000 también lanza una excepción por el límite `MaxFileLimit = 1000`. `GetTotalCapacity()` devuelve el límite actual y `GetTotalSize()` indica cuánto espacio se usa, incluidas las cabeceras y el índice.

## Archivos sin procesar

Un segundo indicador, `FileStorageReadRawFiles`, permite al mundo leer archivos sin procesar que el usuario colocó en la carpeta y que el script no escribió. Estos archivos quedan fuera de la cuota. Este permiso está pensado para paquetes grandes de contenido de solo lectura que el usuario agrega a propósito. Las escrituras siguen sujetas a la cuota.

En la versión actual del juego, `GetFiles` lista todos los archivos de `LocalStorage/` que no terminan en `.wasmdata`, aunque no se haya concedido el permiso. Para leer uno por nombre, sí hace falta el permiso. Esos archivos se marcan como `IsUserFile`, quedan fuera de la cuota y no se les aplica XOR. Si llamas a `DeleteFile` o `RenameFile` con uno de ellos, borras o mueves el archivo del usuario.

## Diferencias en la versión actual del juego

El `FileStorageManager` del juego (rama public-scripting, ID de compilación 27001621) es anterior al de CCK 4.0.3-Preview.2-WASM. El editor usa la copia del CCK en Play Mode, así que un script que guarda bien en el editor puede fallar en el juego. Escribe el código según la columna del juego.

| Llamada | Versión actual del juego | CCK 4.0.3-Preview.2-WASM en el editor |
| --- | --- | --- |
| `WriteFile(name, bytes)` o `RenameFile` con un nombre de destino que aún no existe | Lanza `ArgumentNullException` si no se concedió `FileStorageReadRawFiles` | Crea el archivo |
| `WriteFile(name, bytes, offset)` con un nombre de archivo que aún no existe | Lanza una excepción con o sin permiso para leer archivos sin procesar (`ArgumentNullException` o `FileNotFoundException`) | Crea el archivo |
| `ReadFile(name)` o `GetFileSize(name)` con un nombre de archivo que no existe | Lanza una excepción (`ArgumentNullException` sin el permiso de lectura de archivos sin procesar o `FileNotFoundException` con él) | Devuelve un archivo vacío o `0` |
| `DeleteFile(name)` con un nombre de archivo que no existe | Lanza `ArgumentNullException` si no se concedió permiso para leer archivos sin procesar | No hace nada |
| `WriteFile(name, bytes, offset)` con un `offset` mayor que 0 | Conserva todo el contenido anterior y añade `bytes` al final, sea cual sea el desplazamiento | Copia los primeros `offset` bytes (rellena con ceros si pasa del final), escribe `bytes` y conserva el resto del contenido anterior |
| `ReadFile(name, offset, 0)` con un `offset` mayor que 0 | Devuelve un archivo vacío | Lee desde `offset` hasta el final |
| `GetFileSize(name)` | Tamaño en disco, incluidos los 129 bytes de la cabecera más el nombre | Solo la longitud de los datos |
| `GetFiles()` | También lista todos los archivos que no terminan en `.wasmdata`, con o sin permiso para leer archivos sin procesar | Solo lista los archivos del usuario si se concedió el permiso de lectura de archivos sin procesar |
| `GetTotalSize()` antes de que otra llamada cree `LocalStorage/` | Lanza `DirectoryNotFoundException` | Devuelve `0` |
| `DeleteFile` o `RenameFile` sobre un archivo sin procesar del usuario | Borra o mueve el archivo | Lanza `UnauthorizedAccessException` |
| `offset` o `length` negativo | No comprueba el valor | Lanza `ArgumentOutOfRangeException` |
| Nombres con caracteres fuera de ASCII | Guarda los archivos, pero luego no los encuentra. La cabecera guarda la cantidad de caracteres y la búsqueda la compara con la cantidad de bytes en UTF-8. | Funcionan |
| `index.wasmdata` | La búsqueda nunca localiza archivos por el índice, pero las llamadas que encuentran un archivo escriben en él. El índice puede crecer o sus registros pueden quedar sobrescritos. | No se usa |

Hasta que una versión del juego incorpore el código más reciente, solicita `FileStorageReadRawFiles` junto con `FileStorageApiAllowed`, usa solo caracteres ASCII en los nombres y llama a `FileExists` antes de `ReadFile`, `GetFileSize` o `DeleteFile` (una llamada a `FileExists` también crea la carpeta que necesita `GetTotalSize`). Comprueba ambos indicadores antes de crear un archivo. Para modificarlo, reescríbelo entero con `WriteFile(name, bytes)` en vez de escribir a partir de un desplazamiento. Si necesitas añadir datos al final, crea el archivo con `WriteFile(name, bytes)` y usa `WriteFile(name, bytes, GetFileSize(name))` solo cuando ya exista. Esto funciona en la versión actual porque cualquier desplazamiento mayor que 0 añade los datos al final.

## Atomicidad

Para escribir un archivo completo, el juego usa un archivo temporal. En la versión actual, borra el archivo anterior antes de poner el temporal en su lugar, incluso si la escritura falló. Si perder un guardado sería un problema, conserva una segunda copia o incluye un byte de versión en los datos. Las escrituras parciales tampoco son atómicas.

## Seguridad

El almacenamiento carece de seguridad criptográfica. Aplicar XOR con una clave guardada en una posición conocida del archivo solo disimula el contenido. Cualquiera que tenga acceso al sistema de archivos puede leerlo. Úsalo para guardar el estado habitual del mundo y guarda las credenciales, los tokens y otros secretos en otro lugar.

Los datos quedan en la carpeta `{worldId}`. Cada mundo tiene su propia cuota y su propio espacio de nombres.

## Datos binarios

Los archivos contienen secuencias de bytes sin tipo. Tú eliges el formato de serialización.

| Datos | Formato |
|------|--------|
| Estado estructurado pequeño | JSON (disponible mediante `System.Text.Json` de .NET). |
| Datos binarios de formato fijo | `BinaryWriter` / `BinaryReader` o `MemoryMarshal.AsBytes`. |
| Arreglos de tipos primitivos | Basta con `MemoryMarshal.AsBytes` para reutilizar los datos con rapidez. |

## Código de referencia

| Tipo | Función |
|------|------|
| `FileStorageManager` | Formato XOR en disco, control de la cuota, límite de 1000 archivos y de 100 caracteres por nombre. |
| `FileStorageBindings` | Enlaces del anfitrión (11 funciones). |
| `CVRFile` | Tipo que encapsula el resultado que recibe el módulo (`byte[] Bytes`, `int Length`). |
| `WasmScripting.FileStorage` | Adaptador para el módulo. |

## Páginas relacionadas

[Permisos del mundo](world-permissions.md) explica el indicador de permiso y el control deslizante de la cuota. [Permisos](permissions.md) explica por qué la API solo está disponible en mundos. El [ejemplo de bloc de notas con almacenamiento de archivos](examples/05-file-storage-notepad.md) pone en práctica estas reglas.
