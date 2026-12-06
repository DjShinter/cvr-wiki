---
title: Permisos del mundo
description: Permisos adicionales que un script de mundo de CVR puede solicitar al usuario para acceder a su identidad, usar el almacenamiento de archivos, fijar una cuota y acceder a dominios HTTP.
tags: [wasm, permissions, world]
source: "WasmScripting.WorldPermissionsManager (Assembly-CSharp.dll)"
sourceHash: "8ccc267f9785"
---

Algunas funciones solo están disponibles para un script de mundo si el usuario concede los permisos correspondientes. Mediante `WorldPermissions.Request(...)`, el script puede solicitar acceso al ID real del usuario, al almacenamiento de archivos con una cuota determinada, a la lectura de archivos sin procesar o a una lista de dominios HTTPS. El usuario revisa la solicitud en la página de permisos y las decisiones se guardan para cada mundo en `ChilloutVR/WorldData/{worldId}/WasmPermissions.json`, dentro de la carpeta de datos locales de la aplicación. Como la API solo existe en el enlazador de mundos, los props y los avatares no pueden usarla.

## Conjunto de permisos [#the-permission-set]

El conjunto de permisos del módulo es de tipo `WasmScripting.WorldPermissions`. Los valores de la tabla son los de `WasmScripting.WorldPermissions`, cuyo equivalente en el anfitrión es `WasmWorldPermissions`.

| Campo | Valor predeterminado del módulo | Efecto |
| --- | --- | --- |
| `AccessUserIdentity` | `false` | Si el usuario no concede el permiso, `Player.GetUserId()` devuelve `Guid.Empty` en forma de cadena. `GetUsername()` sigue disponible. |
| `FileStorageApiAllowed` | `false` | Todas las llamadas a `FileStorage` lanzan una excepción mientras el permiso esté desactivado. |
| `FileStorageReadRawFiles` | `false` | Permite recurrir durante la lectura a los archivos sin procesar que el usuario haya colocado en la carpeta `LocalStorage` del mundo. En la versión actual del juego, el permiso también es necesario para crear un archivo, como se explica en [Almacenamiento de archivos](file-storage.md#differences-in-the-current-game-build). |
| `FileStorageStorageLimit` | `4194304` (4 MB) | Cuota de almacenamiento expresada en bytes. |
| `HttpApiAllowed` | `false` | El permiso se guarda y se difunde, aunque esta versión del juego no ofrece ningún enlace HTTP en el anfitrión. |
| `HttpAllowedDomains` | ninguno | Si alguna entrada no empieza por `https://`, la solicitud lanza una excepción con el mensaje «only https protocol is allowed in http api». |

El anfitrión parte de otros valores. Si el mundo no tiene un archivo de permisos guardado, usa un `WasmWorldPermissions` nuevo, con todos los indicadores desactivados y una cuota de 0 hasta que el usuario aplica una solicitud.

## Solicitud y aplicación de permisos [#request-flow]

1. Cuando `CVRGameEventSystem.World.OnWorldLoad` se emite al cargar un mundo creado por un usuario, `WorldPermissionsManager` carga `WasmPermissions.json` o, si no existe, usa el conjunto vacío predeterminado. A continuación emite `OnPermissionsChanged` y restablece el indicador que limita los avisos a uno por sesión. Las VM de mundos que definen `OnWorldPermissionsChanged` reciben el estado actual.
2. El script solicita los permisos mediante `WorldPermissions.Request(permissions)`, que corresponde a la función del anfitrión `WorldPermissions_fn_Request_1(structPtr)` del módulo `CVR`. La función solo está disponible en el enlazador de mundos y lee un `WorldPermissionsMarshalStruct` de la memoria del módulo para convertirlo.
3. `RequestNewPermissions` solo abre la página de permisos si todavía no se ha mostrado un aviso en la sesión y la solicitud difiere del conjunto actual, según la comparación con `IsContentsSame`. Por ello, el mundo puede mostrar como máximo un aviso cada vez que se carga.
4. `WasmPermissionsPage` presenta un interruptor por cada indicador y un deslizador para la cuota de almacenamiento. También muestra los dominios solicitados en texto de solo lectura, junto con un botón para abrir la carpeta de almacenamiento y el botón Apply.
5. Al pulsar Apply, `AcceptPermissions` escribe `WasmPermissions.json`. Si el archivo se guarda para el mundo actual, la función emite `OnPermissionsChanged` y sustituye `CurrentPermissions`.
6. La VM difunde el cambio mediante una llamada a la función que exporta el módulo, `CVR_WorldPermissions_OnWorldPermissionsChanged(structPtr)`. El módulo envía el evento a todos los comportamientos que definen `OnWorldPermissionsChanged`. Solo las VM de mundos se suscriben al evento.

## Deslizador de la cuota de almacenamiento [#storage-slider]

El deslizador de `WasmPermissionsPage` se ajusta a uno de los 46 valores predefinidos de la cuota, que van de 1 KB a 16 GB (`17179869184` bytes).

## Archivos en disco [#files-on-disk]

```text
<LocalApplicationData>/ChilloutVR/WorldData/{worldId}/
  WasmPermissions.json      permission decisions
  LocalStorage/             FileStorage data (*.wasmdata) and raw user files
```

En estas rutas, `{worldId}` corresponde al ID del mundo publicado. La organización de los datos se describe en [Almacenamiento de archivos](file-storage.md).

## Relación con las comprobaciones de acceso [#relation-to-access-checks]

Los permisos del mundo se suman a las restricciones de cada enlazador y a las comprobaciones de propietario y de alcance descritas en [Permisos y control de acceso](permissions.md). Como el enlazador de props no contiene ninguna función de `FileStorage`, estos permisos no pueden habilitar el almacenamiento de archivos en props ni en avatares.

## Consulta de los permisos vigentes [#reading-the-current-state]

El conjunto vigente se puede consultar en `WorldPermissions.CurrentPermissions`, en la API del módulo. Lo habitual es solicitar los permisos una sola vez y gestionar el estado en `OnWorldPermissionsChanged`, que también se emite una vez al cargar el mundo para comunicar los permisos guardados.

```csharp
using WasmScripting;

public partial class SaveSystem : WasmBehaviour
{
    void Start()
    {
        WorldPermissions.Request(new WorldPermissions {
            FileStorageApiAllowed = true,
            FileStorageReadRawFiles = true,
            FileStorageStorageLimit = 1024 * 1024,
        });
    }

    void OnWorldPermissionsChanged()
    {
        if (WorldPermissions.CurrentPermissions.FileStorageApiAllowed) LoadGame();
    }

    void LoadGame() { }
}
```

## Código fuente [#source]

| Tipo | Función |
|------|------|
| `WasmWorldPermissions` | Representa el conjunto de permisos en el anfitrión. |
| `WorldPermissionsManager` | Carga y guarda los permisos y limita a uno por sesión los avisos de solicitud. |
| `WorldPermissionsBindings` | `WorldPermissions_fn_Request_1`. |
| `WorldPermissionsMarshalStruct` | Estructura que se transfiere entre el módulo y el anfitrión y comprueba el prefijo `https://`. |
| `WasmPermissionsPage` | Define la interfaz y los valores predefinidos del deslizador. |
| `WasmScripting.WorldPermissions` | Expone la API de permisos en el módulo. |

## Páginas relacionadas [#related]

La página [Permisos y control de acceso](permissions.md) describe las comprobaciones que se aplican siempre, y [Almacenamiento de archivos](file-storage.md) explica la API que habilitan estos permisos. La [comunicación en red](networking.md) dentro de una misma instancia no requiere permisos del mundo.
