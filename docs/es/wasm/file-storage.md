---
title: Almacenamiento de archivos
description: Persistencia de archivos entre sesiones en los scripts de mundo de CVR, formato en disco, cuota autorizada por el usuario y fallos de la versión actual del juego.
tags: [wasm, storage]
source: "WasmScripting.FileStorageManager (Assembly-CSharp.dll)"
sourceHash: "e0f2cca18d79"
---

Solo los scripts de mundo pueden guardar datos entre sesiones. Para cada mundo, el juego guarda los archivos en `ChilloutVR/WorldData/{worldId}/LocalStorage/`, dentro de la carpeta de datos locales de la aplicación, y enmascara cada archivo mediante XOR con una clave aleatoria de 128 bytes. Los scripts acceden a los archivos por nombre, aunque en disco se guardan con el hash de ese nombre. En la práctica, el sistema funciona como un almacén de pares clave-valor. La cuota se establece en los permisos del mundo y es de 4 MB salvo que la solicitud indique un valor mayor.

## Requisitos previos [#prerequisites]

Para usar la API hace falta un script de mundo, ya que las funciones de `FileStorage` solo están disponibles en el enlazador de mundos. En los props y los avatares, cada llamada ejecuta una implementación vacía que devuelve un valor predeterminado.

Mientras el usuario no conceda el permiso del mundo `FileStorageApiAllowed`, todas las llamadas lanzan `WasmAccessDeniedException` con el mensaje «File Storage API is currently not permitted.» (véase [Permisos del mundo](world-permissions.md)). Toda escritura debe ajustarse a la cuota aprobada en `FileStorageStorageLimit`.

En la versión actual del juego, la creación de archivos también requiere `FileStorageReadRawFiles`. Si falta este permiso, la búsqueda de un nombre que aún no corresponde a ningún archivo devuelve un resultado vacío, por lo que la primera llamada a `WriteFile` con ese nombre lanza `ArgumentNullException`. El apartado [Diferencias en la versión actual del juego](#differences-in-the-current-game-build) detalla este comportamiento.

## Solicitud de permisos [#permission-request]

En la implementación actual del CCK, `WasmScripting.FileStorage` se limita a reenviar todas las llamadas a `FileStorageManager`. Como no ofrece las funciones auxiliares `CanUseFileStorage` ni `RequestUseFileStorage`, el script solicita el permiso mediante una llamada directa a `WorldPermissions.Request`. La solicitud también debe incluir el permiso para leer archivos sin procesar, necesario para crear archivos en la versión actual del juego.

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

Para reanudar la operación después de que el usuario acepte la solicitud, se usa el manejador de `OnWorldPermissionsChanged`. El manejador debe comprobar ambos indicadores, ya que el usuario puede autorizar el almacenamiento y denegar la lectura de archivos sin procesar.

```csharp
void OnWorldPermissionsChanged()
{
    var granted = WorldPermissions.CurrentPermissions;
    if (granted.FileStorageApiAllowed && granted.FileStorageReadRawFiles) LoadFromDisk();
}
```

## API disponible [#api-surface]

`FileStorageBindings`, cuya copia en el CCK es `WasmScripting.FileStorageBindings`, define once funciones del anfitrión en el módulo de importación `CVR`. Las funciones solo están disponibles en el enlazador de mundos y cada una comprueba el acceso con `(Any, Any, Any)` antes de llamar a `FileStorageManager.CheckAPIAccess`.

| API del módulo (`WasmScripting.FileStorage`) | Función importada del anfitrión | Comportamiento |
| --- | --- | --- |
| `CVRFile ReadFile(string name)` | `FileStorage_fn_ReadFile_1` | Lee el archivo completo y el anfitrión reserva en la memoria del módulo el espacio para el resultado. |
| `CVRFile ReadFile(string name, int offset, int length)` | `FileStorage_fn_ReadFile_2` | Lee un intervalo de bytes y devuelve un resultado vacío si el intervalo rebasa el final del archivo. |
| `void WriteFile(string name, Span<byte> bytes)` | `FileStorage_fn_WriteFile_1` | Reemplaza el archivo, siempre que la escritura respete la cuota. |
| `void WriteFile(string name, Span<byte> bytes, int offset)` | `FileStorage_fn_WriteFile_2` | La llamada está prevista para escribir a partir de un desplazamiento, pero en la versión actual del juego los datos se añaden al final (véase la comparación más abajo). |
| `void DeleteFile(string name)` | `FileStorage_fn_DeleteFile_1` | |
| `void RenameFile(string oldName, string newName)` | `FileStorage_fn_RenameFile_1` | Cambia el nombre de un archivo del mismo mundo y lanza `IOException` si ya existe un archivo con el nombre de destino. |
| `bool FileExists(string name)` | `FileStorage_fn_FileExists_1` | |
| `string[] GetFiles()` | `FileStorage_fn_GetFiles_1` | Devuelve todos los nombres de archivo. |
| `int GetFileSize(string name)` | `FileStorage_fn_GetFileSize_1` | En la versión actual del juego, devuelve el tamaño que ocupa el archivo en disco, en bytes y con la cabecera incluida. |
| `long GetTotalSize()` | `FileStorage_fn_GetTotalSize_1` | Devuelve el espacio de almacenamiento que usa el mundo, en bytes. |
| `long GetTotalCapacity()` | `FileStorage_fn_GetTotalCapacity_1` | Devuelve la cuota actual. |

El módulo y el anfitrión intercambian los nombres de archivo en UTF-8 (`WasmBindingUtils.ReadString`).

## Organización y formato en disco [#on-disk-layout]

```text
<LocalApplicationData>/ChilloutVR/WorldData/{worldId}/
  WasmPermissions.json       permission decisions (see World Permissions)
  LocalStorage/
    index.wasmdata           hash to original-name map
    {hash}.wasmdata          one committed file per entry
```

`FileStorageManager` usa la siguiente estructura para cada archivo `.wasmdata`.

```text
[ 1 byte      ] filename length (N), limit 100 chars
[ N bytes     ] UTF-8 filename
[ 128 bytes   ] random XOR key (one per file)
[ remaining   ] data XOR-masked with the 128-byte key (repeating)
```

El juego guarda primero los datos en `{hash}.part.wasmdata`. Al terminar la escritura, borra el archivo anterior (`{hash}.wasmdata`) y lo sustituye por el temporal. El juego efectúa la sustitución aunque la escritura se interrumpa con una excepción, por lo que un fallo puede dejar el archivo truncado.

`index.wasmdata` cuenta para la cuota y para el límite de 1000 archivos, igual que cualquier otro archivo `.wasmdata`. En la versión actual del juego, la búsqueda en el índice nunca localiza el archivo. Al encontrar un registro cuyo nombre coincide, el juego deja de leer el índice sin recuperar el archivo y recorre la carpeta. Si lo encuentra allí, escribe un registro adicional de (32 + longitud del nombre) × 2 + 2 bytes en la posición donde se detuvo la lectura del índice. Si el índice es pequeño y la lectura se detuvo al final del archivo, el registro se añade y el índice crece. Si el índice supera el tamaño del búfer de lectura o la búsqueda se detuvo antes al encontrar una coincidencia, la escritura puede sobrescribir bytes existentes. En ambos casos, el índice resulta poco fiable como registro de los archivos y todo el espacio que ocupa se descuenta de la cuota.

## Nombres de archivo [#addressing]

Las llamadas reciben nombres lógicos como `"player_stats.bin"` o `"session/last-run.json"`. Como el nombre lógico se representa en disco mediante un solo hash, incluir una barra no crea un subdirectorio. El espacio de nombres es plano y cualquier agrupación se expresa en los propios nombres.

## Cuota [#quota]

El valor predeterminado de la solicitud es de 4 MB (`FileStorageStorageLimit = 4194304` en `WorldPermissions` y en la implementación del CCK). Mientras no se aplique ninguna solicitud, el límite del mundo es 0. El usuario puede cambiarlo en el primer aviso de permisos o más adelante en la interfaz de CVR, donde hay 46 valores posibles entre 1 KB y 16 GB.

Si una escritura eleva `sum(file sizes) + bufferSize` por encima de `_maxSizeLimit`, `FileStorageManager.CheckCanWrite` recorre el contenido de la carpeta y rechaza la operación con una excepción. La creación de un archivo `.wasmdata` también lanza una excepción si ya hay 1000 archivos, el máximo que permite `MaxFileLimit = 1000`. `GetTotalCapacity()` devuelve la cuota vigente y `GetTotalSize()` indica cuánto espacio se ha consumido, con las cabeceras y el índice incluidos.

## Archivos sin procesar [#raw-files]

Con `FileStorageReadRawFiles`, el mundo puede leer sin consumir cuota los archivos sin procesar que el usuario haya colocado en la carpeta y que el script no haya escrito. El permiso está pensado para paquetes grandes de contenido de solo lectura que el usuario añade expresamente. Las escrituras siguen sujetas a la cuota.

En la versión actual del juego, `GetFiles` enumera todos los archivos de `LocalStorage/` cuyo nombre no termina en `.wasmdata`, se haya concedido el permiso o no. Para leer uno de esos archivos por nombre, el script sí necesita el permiso. El juego los identifica como `IsUserFile`, no les aplica XOR y los excluye de la cuota. Una llamada a `DeleteFile` o a `RenameFile` elimina o mueve el propio archivo del usuario.

## Diferencias en la versión actual del juego [#differences-in-the-current-game-build]

La versión de `FileStorageManager` que usa el juego (public-scripting del 8 de diciembre de 2026, ID de compilación 27217775, correspondiente a la versión estable 2026.4.0 con soporte para scripts) sigue siendo anterior a la de CCK 4.0.3-Preview.2-WASM. Como el editor usa la copia del CCK en el modo de prueba, un script puede guardar correctamente en Play Mode y fallar en el juego. El código debe ajustarse al comportamiento que indica la columna del juego.

| Llamada | Versión actual del juego | CCK 4.0.3-Preview.2-WASM en el editor |
| --- | --- | --- |
| `WriteFile(name, bytes)` o `RenameFile` con un nombre de destino que no corresponde a ningún archivo | Lanza `ArgumentNullException` si falta el permiso `FileStorageReadRawFiles` | Crea el archivo |
| `WriteFile(name, bytes, offset)` con un nombre que no corresponde a ningún archivo | Lanza una excepción, se haya concedido el permiso de lectura de archivos sin procesar o no (`ArgumentNullException` o `FileNotFoundException`) | Crea el archivo |
| `ReadFile(name)` o `GetFileSize(name)` para un archivo inexistente | Si falta el permiso de lectura de archivos sin procesar, lanza `ArgumentNullException`. Si se ha concedido, lanza `FileNotFoundException`. | Devuelve un archivo vacío o `0` |
| `DeleteFile(name)` para un archivo inexistente | Lanza `ArgumentNullException` si falta el permiso de lectura de archivos sin procesar | No realiza ninguna operación |
| `WriteFile(name, bytes, offset)` con un `offset` mayor que 0 | Conserva todo el contenido anterior y añade `bytes` al final, con independencia del desplazamiento | Copia los primeros `offset` bytes, con relleno de ceros si el desplazamiento rebasa el final del archivo, después escribe `bytes` y conserva el resto del contenido anterior |
| `ReadFile(name, offset, 0)` con un `offset` mayor que 0 | Devuelve un archivo vacío | Lee desde `offset` hasta el final del archivo |
| `GetFileSize(name)` | Devuelve el tamaño en disco, incluidos los 129 bytes de cabecera y los bytes del nombre | Devuelve solo la longitud de los datos |
| `GetFiles()` | Incluye todos los archivos cuyo nombre no termina en `.wasmdata`, aunque falte el permiso de lectura de archivos sin procesar | Incluye los archivos del usuario solo si se ha concedido el permiso de lectura de archivos sin procesar |
| `GetTotalSize()` antes de que otra llamada haya creado `LocalStorage/` | Lanza `DirectoryNotFoundException` | Devuelve `0` |
| `DeleteFile` o `RenameFile` aplicado a un archivo sin procesar del usuario | Elimina o mueve el archivo | Lanza `UnauthorizedAccessException` |
| Valores negativos de `offset` o `length` | Omite la comprobación | Lanza `ArgumentOutOfRangeException` |
| Nombres con caracteres ajenos a ASCII | El juego guarda los archivos, pero después la búsqueda no los encuentra porque compara el número de caracteres de la cabecera con el número de bytes en UTF-8 | El CCK admite estos nombres |
| `index.wasmdata` | Las llamadas que encuentran un archivo escriben en el índice, que puede crecer o acabar con registros sobrescritos. La búsqueda nunca localiza los archivos por esta vía. | El CCK prescinde del índice |

Hasta que el juego incorpore el código más reciente, el script debe solicitar `FileStorageReadRawFiles` junto con `FileStorageApiAllowed` y usar solo caracteres ASCII en los nombres. Antes de llamar a las funciones de lectura, tamaño o borrado, se comprueba con `FileExists` que el archivo exista. Solo entonces se llama a `ReadFile`, `GetFileSize` o `DeleteFile`. Una llamada a `FileExists` también crea la carpeta que necesita `GetTotalSize`. Antes de crear un archivo, se comprueba que el usuario haya concedido ambos permisos. Para modificar un archivo, se vuelve a escribir el contenido completo con `WriteFile(name, bytes)`, ya que la escritura a partir de un desplazamiento se comporta de otro modo en esta versión. Para añadir datos al final, se crea primero el archivo con `WriteFile(name, bytes)` y, una vez que existe, se usa `WriteFile(name, bytes, GetFileSize(name))`. En la versión actual, cualquier desplazamiento mayor que 0 hace que la escritura añada los datos al final.

## Atomicidad [#atomicity]

Las escrituras completas pasan por un archivo temporal. En la versión actual del juego, se borra el archivo anterior antes de mover el temporal a su lugar, y el movimiento se realiza aunque la escritura haya fallado. Si perder los datos guardados supone un problema, conviene conservar una segunda copia o incluir un byte de versión en los datos. Las escrituras parciales tampoco son atómicas.

## Seguridad [#security]

El almacenamiento carece de seguridad criptográfica. Como la clave de XOR se guarda en una posición conocida del archivo, la operación solo enmascara los datos y cualquiera con acceso al sistema de archivos puede leerlos. El almacenamiento está pensado para guardar el estado habitual del mundo. Las credenciales, los tokens y otros secretos deben mantenerse fuera de él.

Como cada mundo guarda los datos en su propia carpeta `{worldId}`, también dispone de una cuota y un espacio de nombres propios.

## Datos binarios [#working-with-binary-data]

Los archivos guardan secuencias de bytes sin tipo, por lo que el script determina el formato de serialización.

| Datos | Formato |
|------|--------|
| Estado estructurado de tamaño reducido | JSON, disponible en .NET mediante `System.Text.Json`. |
| Datos binarios con un formato fijo | `BinaryWriter` junto con `BinaryReader`, o bien `MemoryMarshal.AsBytes`. |
| Arreglos de tipos primitivos | `MemoryMarshal.AsBytes` basta para reutilizar los datos con rapidez. |

## Código de referencia [#source]

| Tipo | Función |
|------|------|
| `FileStorageManager` | Formato XOR en disco y control de la cuota y de los límites de 1000 archivos y 100 caracteres por nombre. |
| `FileStorageBindings` | Once funciones enlazadas del anfitrión. |
| `CVRFile` | Tipo que encapsula el resultado que recibe el módulo (`byte[] Bytes`, `int Length`). |
| `WasmScripting.FileStorage` | Adaptador que usa el módulo. |

## Páginas relacionadas [#related]

[Permisos del mundo](world-permissions.md) describe el indicador de permiso y el deslizador de la cuota, mientras que [Permisos](permissions.md) explica por qué la API solo está disponible en mundos. El [ejemplo del bloc de notas con almacenamiento de archivos](examples/05-file-storage-notepad.md) reúne estas funciones en un script.
