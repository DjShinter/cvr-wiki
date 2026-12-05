---
title: Permisos del mundo
description: Permisos adicionales que un script de mundo de CVR puede solicitar al usuario, como el acceso a su identidad, el almacenamiento de archivos, la cuota de almacenamiento y los dominios HTTP.
tags: [wasm, permissions, world]
source: "WasmScripting.WorldPermissionsManager (Assembly-CSharp.dll)"
sourceHash: "8ccc267f9785"
---

Para acceder a ciertas funciones, un script de mundo necesita el consentimiento del usuario. Con `WorldPermissions.Request(...)`, el script puede solicitar el ID real del usuario, el almacenamiento de archivos y su cuota, la lectura de archivos sin procesar o una lista de dominios HTTPS. El usuario revisa la solicitud en la página de permisos. Las decisiones se guardan por mundo en `ChilloutVR/WorldData/{worldId}/WasmPermissions.json`, dentro de la carpeta de datos locales de la aplicación. Esta API solo está disponible en el enlazador de mundos, así que los objetos generables y los avatares quedan fuera.

## Conjunto de permisos

En el módulo, el conjunto se representa con `WasmScripting.WorldPermissions` (`WasmScripting.WorldPermissions`). En el anfitrión, se representa con `WasmWorldPermissions`.

| Campo | Valor predeterminado del módulo | Efecto |
| --- | --- | --- |
| `AccessUserIdentity` | `false` | Sin este permiso, `Player.GetUserId()` devuelve `Guid.Empty` como cadena. `GetUsername()` está disponible sin este permiso. |
| `FileStorageApiAllowed` | `false` | Sin este permiso, todas las llamadas a `FileStorage` lanzan una excepción. |
| `FileStorageReadRawFiles` | `false` | Permite que las operaciones de lectura también busquen entre los archivos sin procesar que el usuario puso en la carpeta `LocalStorage` del mundo. En la versión actual del juego, también hace falta para crear un archivo. Consulta [Almacenamiento de archivos](file-storage.md#differences-in-the-current-game-build). |
| `FileStorageStorageLimit` | `4194304` (4 MB) | Cuota en bytes. |
| `HttpApiAllowed` | `false` | El permiso se guarda y se difunde. Esta versión carece de un enlace HTTP en el anfitrión. |
| `HttpAllowedDomains` | ninguno | Cada entrada debe empezar por `https://`. De lo contrario, la solicitud lanza una excepción con el mensaje "only https protocol is allowed in http api". |

Si el mundo aún no tiene un archivo guardado, el anfitrión crea su propio `WasmWorldPermissions`. Todos sus indicadores empiezan desactivados y la cuota se mantiene en 0 hasta que el usuario aplica una solicitud.

## Cómo se tramita una solicitud

1. Al cargar un mundo creado por un usuario, en `CVRGameEventSystem.World.OnWorldLoad`, `WorldPermissionsManager` carga `WasmPermissions.json` o usa el conjunto vacío predeterminado. Luego emite `OnPermissionsChanged` y restablece el indicador que limita los avisos a uno por sesión. Las VM de mundo que definen `OnWorldPermissionsChanged` reciben el estado actual.
2. Para solicitar permisos, el script llama a `WorldPermissions.Request(permissions)`. La llamada se enlaza con la función del anfitrión `WorldPermissions_fn_Request_1(structPtr)` del módulo `CVR`, disponible solo en el enlazador de mundos. La función lee un `WorldPermissionsMarshalStruct` de la memoria del módulo y lo convierte.
3. Al comparar los permisos, `RequestNewPermissions` solo abre la página si aún no se ha mostrado un aviso en esa sesión y la solicitud difiere del conjunto actual (`IsContentsSame`). Por eso un mundo puede mostrar como máximo un aviso cada vez que se carga.
4. Para revisar la solicitud, `WasmPermissionsPage` muestra un interruptor para cada indicador, un deslizador para la cuota de almacenamiento, los dominios solicitados como texto de solo lectura, un botón para abrir la carpeta de almacenamiento y el botón Apply.
5. Al pulsar Apply, `AcceptPermissions` guarda `WasmPermissions.json`. Si los permisos guardados corresponden al mundo actual, emite `OnPermissionsChanged` y reemplaza `CurrentPermissions`.
6. Para difundir el cambio, la VM llama a la exportación del módulo `CVR_WorldPermissions_OnWorldPermissionsChanged(structPtr)`. El módulo despacha el evento a todos los comportamientos que definen `OnWorldPermissionsChanged`. Solo se suscriben las VM de mundo.

## Deslizador de la cuota de almacenamiento

El deslizador de `WasmPermissionsPage` permite elegir entre 46 valores predefinidos, desde 1 KB hasta 16 GB (`17179869184` bytes).

## Archivos en disco

```text
<LocalApplicationData>/ChilloutVR/WorldData/{worldId}/
  WasmPermissions.json      permission decisions
  LocalStorage/             FileStorage data (*.wasmdata) and raw user files
```

`{worldId}` es el ID del mundo publicado. Consulta [Almacenamiento de archivos](file-storage.md) para ver cómo se organizan los datos.

## Relación con las comprobaciones de acceso

Los permisos del mundo se aplican además de la separación entre enlazadores y de las comprobaciones de propietario y de alcance que se describen en [Permisos y control de acceso](permissions.md). El enlazador de objetos generables carece de funciones de `FileStorage`, por lo que estos permisos no habilitan el almacenamiento de archivos en objetos generables ni en avatares.

## Cómo consultar el estado actual

La API del módulo expone el conjunto actual en `WorldPermissions.CurrentPermissions`. Lo habitual es solicitar los permisos una vez y responder en `OnWorldPermissionsChanged`. Este evento también se emite una vez al cargar el mundo, con el estado guardado.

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

## Código fuente

| Tipo | Función |
|------|------|
| `WasmWorldPermissions` | Conjunto de permisos del anfitrión. |
| `WorldPermissionsManager` | Carga y guarda los permisos y limita el aviso a uno por sesión. |
| `WorldPermissionsBindings` | `WorldPermissions_fn_Request_1`. |
| `WorldPermissionsMarshalStruct` | Estructura que se transfiere entre el módulo y el anfitrión. Comprueba el prefijo `https://`. |
| `WasmPermissionsPage` | Interfaz y valores predefinidos del deslizador. |
| `WasmScripting.WorldPermissions` | API del módulo. |

## Páginas relacionadas

[Permisos y control de acceso](permissions.md) explica las comprobaciones que se aplican siempre. [Almacenamiento de archivos](file-storage.md) describe la API que habilitan estos permisos. La comunicación por [Red](networking.md) dentro de una instancia no requiere permisos del mundo.
