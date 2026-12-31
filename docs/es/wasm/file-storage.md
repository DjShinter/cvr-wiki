---
title: Almacenamiento de archivos
description: "Guardado de datos en scripts de mundo de ChilloutVR entre visitas: API, cuota y efectos al agotarla, reglas de nombres y ubicación de archivos de prueba."
tags: [wasm, storage]
source: "WasmScripting.FileStorageManager (Assembly-CSharp.dll)"
sourceHash: "1fc588844907"
---

`FileStorage` permite a un script de mundo guardar archivos en el equipo del jugador y volver a leerlos en otra visita, por ejemplo para guardar partidas, ajustes o récords de puntuación. Solo funciona en scripts de mundo, con el permiso del jugador y dentro de la cuota que este haya elegido. Cada jugador conserva su propia copia de los archivos en su equipo. Como los archivos no se comparten ni se sincronizan, los datos que necesiten otros jugadores se envían mediante la [Red](networking.md).

## Requisitos de uso [#before-you-can-use-it]

El script debe ser de mundo. En un prop o un avatar, todas las llamadas a `FileStorage` se compilan, pero no tienen efecto. `FileExists` devuelve `false`, `ReadFile` devuelve un archivo vacío, `GetFiles` devuelve un arreglo vacío, las consultas de tamaño devuelven 0 y las escrituras se descartan, todo ello sin lanzar excepciones.

El jugador también debe haber concedido el permiso File Storage. Hasta entonces, todas las llamadas salvo `GetTotalCapacity()` lanzan una excepción con un mensaje que empieza por `File Storage API is currently not permitted.` El permiso se solicita con `WorldPermissions.Request` y el almacenamiento se puede usar cuando `OnWorldPermissionsChanged` indica que se ha concedido `FileStorageApiAllowed`. En [Permisos del mundo](world-permissions.md) se explica cómo se presenta la solicitud, cómo se gestionan las respuestas parciales y cómo realizar pruebas.

En la versión actual del juego también es necesario solicitar `FileStorageReadRawFiles`. Sin ese permiso no se pueden crear archivos que aún no existan. La primera llamada a `WriteFile` con un nombre nuevo lanza `ArgumentNullException`. Para leer y sobrescribir archivos existentes basta con `FileStorageApiAllowed`. Véase [Diferencias en la versión actual del juego](#differences-in-the-current-game-build).

## API [#api]

Todos los miembros de `WasmScripting.FileStorage` son estáticos. Los nombres de archivo son cadenas y su contenido son bytes. El formato lo determina el script.

| Miembro | Comportamiento en la versión actual del juego |
| --- | --- |
| `CVRFile ReadFile(string fileName)` | Lee el archivo completo. Lanza una excepción si no existe ningún archivo con ese nombre, por lo que primero se debe llamar a `FileExists`. |
| `CVRFile ReadFile(string fileName, int offset, int length)` | Lee `length` bytes a partir de `offset`. Devuelve un archivo vacío si el intervalo supera el final del archivo o si `length` es 0 y `offset` es mayor que 0. |
| `void WriteFile(string fileName, Span<byte> bytes)` | Sustituye el contenido del archivo por `bytes` o lo crea. |
| `void WriteFile(string fileName, Span<byte> bytes, int offset)` | Está pensado para escribir a partir de un desplazamiento. Si `offset` es 0, sobrescribe el principio del archivo y conserva el resto. Con cualquier valor de `offset` mayor que 0, añade `bytes` al final. Lanza una excepción si todavía no existe un archivo con ese nombre. |
| `void DeleteFile(string fileName)` | Está pensado para eliminar el archivo. Si se trata de un archivo guardado por el script, en la versión actual el juego lanza `IOException` ("The process cannot access the file ... because it is being used by another process", ya que el juego mantiene abierto el archivo tras buscarlo por su nombre) y el archivo se conserva. Con el permiso Read User Files, sí elimina un archivo que el jugador haya colocado en la carpeta. |
| `void RenameFile(string oldFileName, string newFileName)` | No hace nada si no existe un archivo con el nombre anterior. Lanza `IOException` con el mensaje "Target file already exists." si el nuevo nombre ya está en uso. Para un archivo guardado, escribe la copia con el nuevo nombre (en esta versión requiere Read User Files) y luego lanza `IOException` al eliminar el anterior, por lo que al final existen ambos nombres. |
| `bool FileExists(string fileName)` | Devuelve `false` en lugar de lanzar una excepción si no existe un archivo con ese nombre, por lo que se debe llamar antes de `ReadFile`, `GetFileSize` o `DeleteFile`. Los nombres que incumplen las [reglas de nombres de archivo](#file-names) (terminan en `.wasmdata` o quedan vacíos al eliminar caracteres) sí provocan una excepción. |
| `string[] GetFiles()` | Los nombres de todos los archivos guardados, además de los que haya colocado el jugador en la carpeta. |
| `int GetFileSize(string fileName)` | El tamaño en disco, que incluye los datos, una cabecera de 129 bytes y el nombre. |
| `long GetTotalSize()` | Los bytes que ocupa el mundo, según el mismo criterio de la cuota. Lanza `DirectoryNotFoundException` hasta que otra llamada crea la carpeta del mundo. Cualquier llamada a `FileExists` la crea. |
| `long GetTotalCapacity()` | La cuota en bytes. Funciona sin permiso y devuelve 0 si el jugador nunca ha respondido a la solicitud de ese mundo. |

`CVRFile` tiene dos miembros, `Bytes` y `int Length`. En el juego, `Bytes` es un `Span<byte>` que apunta a memoria perteneciente a `CVRFile`, la cual se libera cuando el recolector de basura recoge ese objeto. Por eso, si los datos se necesitan más allá de una lectura breve, se deben copiar con `file.Bytes.ToArray()`. La versión del CCK contra la que Unity compila los scripts declara `Bytes` como un `byte[]`, por lo que se incluye `using System.Linq;` para que esa línea compile en ambos casos.

Los tipos de excepción de esta página son los que aparecen en el registro del juego. El script los captura como `Exception` y obtiene el mensaje del juego con `e.GetBaseException().Message` (en [Errores del compilador y depuración de scripts](errors-and-debugging.md#exceptions-in-your-script) se explica el motivo). Por ello, conviene envolver el código de almacenamiento en bloques `try`/`catch`.

## Cuota [#the-quota]

La cuota corresponde al valor de `FileStorageStorageLimit` que el jugador ha guardado para ese mundo. Es el valor del deslizador en su respuesta, 4 MB si mantuvo el valor predeterminado de la solicitud y 0 si nunca respondió. `GetTotalCapacity()` devuelve la cuota y `GetTotalSize()` devuelve el espacio ocupado.

Cada archivo guardado cuenta por su tamaño en disco, es decir, los datos más 129 bytes y la longitud del nombre. La carpeta también contiene `index.wasmdata`, un archivo en el que el juego escribe automáticamente cada vez que una llamada encuentra un archivo existente. Aunque nunca se usa para localizar los archivos guardados, también consume cuota. Los archivos que el propio jugador coloque en la carpeta quedan fuera del cómputo.

| Límite | Comportamiento |
| --- | --- |
| Cuota | Una escritura que haría superar la cuota total lanza una excepción antes de escribir nada, de modo que el archivo anterior se conserva intacto. El mensaje es "The directory size limit was reach. Writing of files that crosses this limit is not allowed. Delete or overwrite files to write more". Al sobrescribir un archivo solo se cuenta la diferencia de tamaño. La comprobación tiene en cuenta los bytes que se escriben, pero omite la cabecera del archivo nuevo, por lo que la carpeta puede superar la cuota en el tamaño de una cabecera. |
| 1000 archivos | Si la carpeta ya contiene 1000 archivos guardados, al crear otro se lanza una excepción con el mensaje "The max file limit was reached. Creating more files are not allowed. Delete other files to create more". El archivo de índice del juego cuenta entre esos 1000. En la versión actual del juego, `DeleteFile` no puede eliminar un archivo guardado, por lo que conviene reutilizar los nombres existentes. |
| Reducción de la cuota | Si el jugador reduce la cuota por debajo del espacio ya ocupado, los archivos se conservan y todavía se pueden leer, pero una escritura solo se completa si el total resultante queda dentro de la cuota. En la versión actual, `DeleteFile` no puede eliminar un archivo guardado. El script solo puede volver a ajustarse a la cuota sobrescribiendo un archivo con menos datos, y esa escritura por sí sola debe bastar para que el total quede dentro del límite (al sobrescribir solo se cuenta la diferencia). |

Para obtener más espacio, se puede volver a solicitar el permiso con un valor mayor de `FileStorageStorageLimit` (uno de los valores del deslizador), o indicar al jugador que puede aumentarlo en la página Permissions del mundo, en el menú principal.

## Nombres de archivo [#file-names]

El script accede a los archivos por su nombre y el juego asigna a cada archivo un nombre derivado del hash de ese texto. El almacenamiento tiene un único espacio de nombres, sin carpetas, por lo que las agrupaciones se indican en el propio nombre, como en `slot1-progress.bin`.

| Regla | Efecto |
| --- | --- |
| Se eliminan los caracteres que Windows no admite en nombres de archivo (`\ / : * ? " < > \|` y los caracteres de control) y los espacios al principio y al final | `saves/slot1.bin` y `savesslot1.bin` son el mismo archivo. Si el nombre queda vacío, se lanza `ArgumentException` con el mensaje "Given file name is not valid". |
| Se rechazan los nombres que terminan en `.wasmdata` | Lanzan `UnauthorizedAccessException` con el mensaje "Accessing raw contents of internal files is not allowed." |
| Uso exclusivo de ASCII | Si un nombre contiene otros caracteres, el archivo se guarda, pero no se vuelve a encontrar en la versión actual del juego. `FileExists` devuelve `false`, el archivo sigue consumiendo cuota y `GetFiles` devuelve un nombre alterado. |
| Nombres de hasta 100 caracteres | Los nombres más largos se recortan a 101 caracteres. En cuanto existe un archivo con un nombre de 101 caracteres, `GetFiles` lanza una excepción. |
| Distinción entre mayúsculas y minúsculas | `Save.bin` y `save.bin` son dos archivos distintos. |

## Lectura de archivos del jugador [#reading-the-players-own-files]

Con `FileStorageReadRawFiles` (Read User Files en la solicitud de permisos), `ReadFile` también encuentra por su nombre los archivos que el jugador haya copiado en la carpeta `LocalStorage` del mundo y los devuelve tal como están en el disco. Estos archivos no consumen cuota. Así, un mundo puede cargar contenido que aporta el jugador, como las ROM de un emulador. Un archivo guardado con el mismo nombre tiene prioridad sobre el del jugador.

`GetFiles` incluye los archivos del jugador independientemente de que haya concedido Read User Files. El permiso solo es necesario para leerlos. La solicitud indica a los jugadores que los mundos no pueden modificar esos archivos, pero en la versión actual del juego, con Read User Files concedido, `DeleteFile` elimina el archivo del jugador si se llama con su nombre, por lo que se deben dejar intactos. `RenameFile` guarda una copia de ese archivo con el nombre nuevo, luego lanza una excepción y conserva el archivo del jugador. Una llamada a `WriteFile` con el mismo nombre crea un archivo guardado que, a partir de entonces, oculta el archivo del jugador.

## Diferencias en la versión actual del juego [#differences-in-the-current-game-build]

El código de almacenamiento de public-scripting (ID de compilación 27800895) es anterior al del CCK 4.0.3-Preview.2-WASM. El modo de prueba del editor de Unity ejecuta la versión incluida en el CCK. Un script que guarda archivos correctamente en el editor puede fallar en el juego, por lo que al escribirlo deben tenerse en cuenta los comportamientos de la columna del juego.

| Llamada | Versión actual del juego | CCK 4.0.3-Preview.2-WASM en el editor |
| --- | --- | --- |
| `WriteFile(name, bytes)` o `RenameFile` con un nombre nuevo | Lanza `ArgumentNullException` si no se ha concedido `FileStorageReadRawFiles` | Crea el archivo |
| `WriteFile(name, bytes, offset)` con un nombre nuevo | Lanza una excepción con o sin el permiso de lectura de archivos sin procesar (`ArgumentNullException` o `FileNotFoundException`) | Crea el archivo |
| `ReadFile(name)` o `GetFileSize(name)` con un nombre sin archivo asociado | Lanza una excepción (`ArgumentNullException` sin el permiso de lectura de archivos sin procesar, `FileNotFoundException` con él) | Devuelve un archivo vacío o `0` |
| `DeleteFile(name)` con un nombre sin archivo asociado | Lanza `ArgumentNullException` si no se ha concedido el permiso de lectura de archivos sin procesar | No hace nada |
| `DeleteFile` aplicado a un archivo guardado | Lanza `IOException` y conserva el archivo | Elimina el archivo |
| `RenameFile` aplicado a un archivo guardado | Escribe el archivo con el nombre nuevo, luego lanza `IOException` y se conservan ambos nombres | Cambia el nombre del archivo |
| `WriteFile(name, bytes, offset)` con `offset` mayor que 0 | Conserva todo el contenido anterior y añade `bytes` al final, sea cual sea el desplazamiento | Copia los primeros `offset` bytes (rellena con ceros si se supera el final), escribe `bytes` y conserva el resto del contenido anterior |
| `ReadFile(name, offset, 0)` con `offset` mayor que 0 | Devuelve un archivo vacío | Lee desde `offset` hasta el final |
| `GetFileSize(name)` | Tamaño en disco, incluidos los 129 bytes de cabecera y el nombre | Solo la longitud de los datos |
| `GetFiles()` | Incluye todos los archivos que el jugador haya colocado en la carpeta, con o sin permiso para leerlos | Incluye los archivos del jugador solo si se ha concedido el permiso para leerlos |
| `GetTotalSize()` antes de que otra llamada haya creado la carpeta | Lanza `DirectoryNotFoundException` | Devuelve `0` |
| `DeleteFile` aplicado a un archivo del jugador | Elimina el archivo | Lanza `UnauthorizedAccessException` |
| `RenameFile` aplicado a un archivo del jugador | Guarda una copia con el nuevo nombre, luego lanza `IOException` y conserva el archivo del jugador | Lanza `UnauthorizedAccessException` |
| Valores negativos de `offset` o `length` | No se comprueban | Lanza `ArgumentOutOfRangeException` |
| Nombres con caracteres ajenos a ASCII | Los archivos se guardan, pero no se vuelven a encontrar | Funcionan |
| `index.wasmdata` | Nunca se usa para localizar un archivo, pero las llamadas que encuentran un archivo existente escriben en él y consume cuota | No se usa |

Hasta que el juego incorpore el código más reciente, conviene solicitar `FileStorageReadRawFiles` junto con `FileStorageApiAllowed`, usar nombres cortos y solo caracteres ASCII, y llamar a `FileExists` antes de `ReadFile`, `GetFileSize` o `DeleteFile` (una llamada a `FileExists` también crea la carpeta que necesita `GetTotalSize`). Antes de crear un archivo, se comprueban ambos indicadores de permiso. Para modificar un archivo, se vuelve a escribir el contenido completo con `WriteFile(name, bytes)` en lugar de modificarlo a partir de un desplazamiento. Para añadir datos al final, se crea el archivo con `WriteFile(name, bytes)` y, solo cuando existe, se usa `WriteFile(name, bytes, GetFileSize(name))`. En esta versión del juego funciona porque cualquier desplazamiento mayor que 0 añade los datos al final.

## Guardado seguro [#saving-safely]

Las escrituras completas se realizan en un archivo temporal que luego sustituye al anterior. En la versión actual del juego se elimina primero el archivo anterior y la sustitución se lleva a cabo incluso si la escritura falla antes de terminar (por ejemplo, si el disco está lleno). Por tanto, una escritura fallida puede dejar un archivo incompleto. Si falla la comprobación de la cuota, se lanza una excepción antes de modificar nada. Cuando la pérdida de una partida guardada supone un problema, conviene mantener dos copias y escribir en ellas de forma alterna, como en el ejemplo siguiente, e incluir un número de versión en los datos para reconocer archivos dañados u obsoletos.

El juego enmascara cada archivo con una clave aleatoria que almacena en el propio archivo. Aunque la solicitud de permisos habla de cifrado, la operación solo oculta los datos a simple vista. Cualquiera puede leer o editar sus propios archivos de guardado. Los secretos deben quedar fuera del almacenamiento y es necesario comprobar cada valor que se carga, ya que el jugador puede modificarlo.

## Ejemplo [#example]

Este script de mundo mantiene dos ranuras de guardado, escribe en ellas de forma alterna y carga la más reciente que se pueda leer correctamente. Después de un cambio, se llama a `Save` desde un botón o desde el propio código.

```csharp
using System;
using System.Linq;
using UnityEngine;
using WasmScripting;

// World script. Keeps two save slots and writes them in turn, so a write that fails
// partway can only damage the older copy. Loads the newest slot that reads back cleanly.
public partial class TwoSlotSave : WasmBehaviour
{
    const uint Magic = 0x31564153; // "SAV1"
    static readonly string[] Slots = { "save-a.bin", "save-b.bin" };

    public int coins;
    public int level = 1;

    uint sequence;  // goes up by one with every save
    bool canRead;   // FileStorageApiAllowed
    bool canCreate; // FileStorageReadRawFiles as well, needed to create files in this game build
    bool loaded;

    void Start()
    {
        WorldPermissions.Request(new WorldPermissions
        {
            FileStorageApiAllowed = true,
            FileStorageReadRawFiles = true,
        });
    }

    void OnWorldPermissionsChanged(WorldPermissions p)
    {
        try
        {
            canRead = p.FileStorageApiAllowed;
            canCreate = canRead && p.FileStorageReadRawFiles;
            if (canRead && !loaded)
            {
                loaded = true;
                LoadNewest();
            }
        }
        catch (Exception e)
        {
            Debug.LogError("[Save] " + e.GetBaseException().Message);
        }
    }

    [ExternallyVisible]
    public void Save()
    {
        if (!canRead) return;
        string slot = Slots[(int)((sequence + 1) % 2)];
        try
        {
            if (!canCreate && !FileStorage.FileExists(slot)) return;
            using var w = new BufferWriter(16);
            w.Write(Magic);
            w.Write(sequence + 1);
            w.Write(coins);
            w.Write(level);
            FileStorage.WriteFile(slot, w.Span);
            sequence++;
        }
        catch (Exception e)
        {
            // The quota or the file limit was reached, or storage was just turned off.
            Debug.LogWarning("[Save] could not save " + slot + ": " + e.GetBaseException().Message);
        }
    }

    void LoadNewest()
    {
        bool found = false;
        foreach (string slot in Slots)
        {
            if (!TryRead(slot, out uint seq, out int savedCoins, out int savedLevel)) continue;
            if (found && seq <= sequence) continue;
            found = true;
            sequence = seq;
            coins = savedCoins;
            level = savedLevel;
        }
    }

    static bool TryRead(string slot, out uint seq, out int coins, out int level)
    {
        seq = 0;
        coins = 0;
        level = 1;
        try
        {
            if (!FileStorage.FileExists(slot)) return false;
            // Copy the bytes out: in the game, CVRFile.Bytes points at memory the
            // CVRFile frees later. (System.Linq makes this line compile in Unity too.)
            byte[] data = FileStorage.ReadFile(slot).Bytes.ToArray();
            var r = new BufferReader(data);
            if (r.Remaining != 16) return false;
            r.Read(out uint magic);
            r.Read(out seq);
            r.Read(out coins);
            r.Read(out level);
            // Players can edit or damage their files, so check every value.
            return magic == Magic && coins >= 0 && level >= 1 && level <= 100;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Save] could not read " + slot + ": " + e.GetBaseException().Message);
            return false;
        }
    }
}
```

[BufferWriter y BufferReader](api/buffer-reader-writer.md) permiten empaquetar los bytes con facilidad, como en este ejemplo. El ejemplo del [bloc de notas con almacenamiento de archivos](examples/05-file-storage-notepad.md) guarda texto y en [Permisos del mundo](world-permissions.md#complete-example) hay un ejemplo de guardado de ajustes que sigue funcionando si el jugador deniega el permiso de almacenamiento.

## Ubicación de los archivos [#where-the-files-are]

Cada mundo dispone de una carpeta propia, así como de su propia cuota y espacio de nombres.

| Sistema | Carpeta |
| --- | --- |
| Windows | `%LOCALAPPDATA%\ChilloutVR\WorldData\<world ID>\LocalStorage\` |
| Linux con Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/Local/ChilloutVR/WorldData/<world ID>/LocalStorage/` dentro de la biblioteca de Steam en la que está instalado el juego |

El botón Open Storage Folder de la página de permisos del mundo abre la carpeta. Los archivos guardados tienen el nombre `<hash>.wasmdata`, por lo que no se pueden distinguir por su nombre, mientras que los archivos que incorpora el jugador conservan el suyo. Una sesión de Build & Test utiliza un ID de mundo propio, distinto al del mundo publicado. Para empezar de cero durante las pruebas, se sale del mundo, se elimina la carpeta `LocalStorage` y se vuelve a cargar el mundo. Si se elimina también el archivo `WasmPermissions.json` que está junto a la carpeta, se vuelve a mostrar la solicitud de permisos.

## Páginas relacionadas [#related]

[Permisos del mundo](world-permissions.md) explica cómo solicitar acceso al almacenamiento y a la cuota, [Límites](limits.md) reúne todos los límites y [Permisos](permissions.md) explica a qué elementos puede acceder un script fuera del almacenamiento.
