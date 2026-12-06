---
title: Ejemplos de la comunidad
description: Proyectos de WASM de la comunidad de CVR, con una explicación de cada ejemplo y los cambios necesarios para compilarlo con el CCK actual.
tags: [wasm, examples, community]
sourceHash: "f3eb3259a961"
---

Los creadores de la comunidad de pruebas de CVR compartieron estos proyectos de WASM. Cada ejemplo explica qué muestra el proyecto y qué llamadas hay que actualizar para que funcione con el CCK actual, 4.0.3-Preview.2-WASM. La mayoría de los scripts antiguos fallan en los mismos puntos. Algunos miembros que se usaban como propiedades ahora son métodos (`Player.Username` se consulta con `GetUsername()`), `BufferReaderWriter` se dividió en `BufferWriter` y `BufferReader`, y las operaciones de movimiento del jugador local pasaron a `LocalPlayer.CharacterController`.

## Cambios de la API para la migración [#api-moves-to-check]

| API anterior | API actual |
| --- | --- |
| `player.Username`, `player.UserId` | `player.GetUsername()`, `player.GetUserId()` |
| `prop.RootTransform` | `prop.GetRootTransform()` |
| `new BufferReaderWriter(n)` + `Write` + `w.Buffer.Slice(0, w.Length)` | `using var w = new BufferWriter(n);` + `Write` + `Networking.SendMessage(w, ...)` o `w.Span` |
| `new BufferReaderWriter(message)` + `Read` | `new BufferReader(message)` + `Read` |
| `LocalPlayer.GetPosition()` / `GetRotation()` | `LocalPlayer.CharacterController.GetPosition()` / `GetRotation()` |
| `LocalPlayer.SetPosition(p)`, `SetVelocity`, `SetImmobilized`, `SignalDiscontinuity` | Métodos del mismo nombre en `LocalPlayer.CharacterController` (`SetPosition` recibe el indicador `updateGround`) |

`LocalPlayer.PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera()` y `Respawn()` se mantienen en `LocalPlayer`.

## GB Emulator [#gb-emulator]

| Campo | Valor |
| --- | --- |
| ID del mundo | `w+acebfff3-ec94-4d05-bdc0-cd3e72b6eee4` |
| Código fuente | https://github.com/NotAKidoS/chilloutvr-gameboy |
| Carpeta de ROM | `%LOCALAPPDATA%/ChilloutVR/LocalStorage/acebfff3-ec94-4d05-bdc0-cd3e72b6eee4/` |
| Uso | Los archivos `.gb` se colocan en la carpeta indicada en la fila anterior. Dentro del juego, la tecla `Insert` permite pasar a la siguiente ROM detectada. |

Este emulador completo de Game Boy funciona dentro del entorno de WASM y muestra hasta dónde llega su capacidad. Emula la CPU, usa la PPU para el renderizado, incluye el controlador de memoria MBC3 y asigna las entradas del mando a los controles de la consola.

El emulador localiza las ROM mediante `FileStorage.GetFiles()` y lee el contenido de los archivos sin procesar, una operación que solo está disponible en mundos y requiere el permiso `FileStorageReadRawFiles`. La CPU se emula dentro de `Update` en cada fotograma, sin superar el presupuesto por llamada del temporizador de épocas (50 ms para las máquinas virtuales de mundos en la versión actual del juego). El emulador dibuja la imagen de la pantalla LCD en una `Texture2D`.

El emulador mide el tiempo con `System.Diagnostics.Stopwatch`. El validador marca el espacio de nombres `System.Diagnostics` como prohibido debido a `Process`. Si el script solo usa `Stopwatch` de ese espacio de nombres, la advertencia se puede considerar un falso positivo, pues ese tipo solo mide el tiempo.

Antes de compilar, conviene comprobar si el emulador utiliza alguna de las llamadas de la tabla de migración. El mundo debe solicitar los permisos `FileStorageApiAllowed` y `FileStorageReadRawFiles` y obtener la aprobación de ambos. El nombre de la carpeta `Assets/test_UdonProgramSources/` del repositorio viene de una adaptación anterior para Udon (VRChat), que sirvió de punto de partida para estos scripts.

## Optime GBA [#optime-gba]

Código fuente en https://github.com/Exterrata/CVROptimeGBA

Esta adaptación del emulador Optime GBA incluye una carpeta propia, `Proxies/`, con un `WasmBehaviour`, un `ExternallyVisibleAttribute` y adaptadores de tipos (`Avatar`, `AvatarPoint`, `BufferReadWriter`, `FileStorage`, `LocalPlayer`, `Networking`, `Player`, `Prop`, `World`). Se escribieron a mano antes de que el CCK ofreciera sus propias implementaciones vacías.

El archivo `Proxies/WasmBehaviour.cs` usa reflexión en tiempo de ejecución para dirigir las llamadas a `TriggerScriptEvent`. Como este mecanismo requiere `CCKWasmProjectDescriptor.enableReflection = true`, el archivo `.wasm` compilado ocupa bastante más.

Al adaptar el emulador al CCK actual, se elimina `Proxies/` para que el generador de código fuente y las implementaciones vacías del CCK se encarguen de dirigir las llamadas. Así se reduce el tamaño del módulo y se puede mantener desactivada la reflexión. También es necesario sustituir el adaptador `BufferReadWriter` por `BufferWriter` y `BufferReader` y convertir los accesos a propiedades, como `player.Username`, en llamadas a los métodos `Get*()`.

El repositorio conserva una versión anterior del proyecto que necesita estos cambios para compilar correctamente con el CCK actual.

## Example Gimmicks World [#example-gimmicks-world]

| Campo | Valor |
| --- | --- |
| ID del mundo | `w+54dbf379-6456-4b8d-bfe4-a4c3a509a337` |
| Paquete de código fuente | `WasmExamplesWorld.unitypackage` (requiere ProBuilder, TextMeshPro y la versión más reciente del CCK con WASM) |

El mundo registra los eventos `join`, `leave` y `respawn` de los jugadores y ofrece un chat de texto sincronizado en red. También incluye una zona de destrucción de props que levanta el prop, lo hace girar y lo reduce de tamaño antes de llamar a `Prop.Destroy()`. Hay además un clon que representa al jugador local como en un espejo, una versión a escala del mundo dentro del propio mundo, con una cámara que compensa la diferencia de escala, y varios ejemplos sencillos de registro.

Cuatro de los siete scripts del paquete requieren pequeños ajustes para funcionar con el CCK actual.

### Scripts del paquete [#scripts-in-the-package]

| Script | Estado | Observaciones |
| --- | --- | --- |
| `CameraDepthHelper.cs` | Compatible | Es un comportamiento vacío que solo actúa como marcador, por lo que no hay código que adaptar. |
| `NetworkManager.cs` | Requiere cambios | `sender.Username` se sustituye por `sender.GetUsername()`, que funciona sin permisos adicionales. Solo `GetUserId()` requiere `AccessUserIdentity`. |
| `PlayerClone.cs` | Requiere cambios | `LocalPlayer.GetPosition()` y `GetRotation()` se invocan ahora desde `LocalPlayer.CharacterController`. La llamada a `GetPlaySpaceScale()` se mantiene. |
| `PropDestroyer.cs` | Requiere cambios | La lectura de `prop.RootTransform` pasa a ser una llamada a `prop.GetRootTransform()`. |
| `SimpleLogger.cs` | Compatible con una advertencia | Aunque `System.IO.Path.GetFileNameWithoutExtension(filePath)` se limita a procesar una cadena sin acceder al sistema de archivos, el validador marca `System.IO.Path` como prohibido. La advertencia desaparece si se usa un método auxiliar sencillo basado en `LastIndexOf`. |
| `SmallWorld.cs` | Compatible | El script ya usa `GetPlaySpaceScale()`. |
| `TextWall.cs` | Requiere cambios | Hay cuatro referencias a `player.Username`, una en cada uno de los métodos `AddGlobalUserText`, `AddPlayerJoinedMessage`, `AddPlayerLeftMessage` y `AddPlayerRespawnedMessage`. En los cuatro casos se sustituye por `player.GetUsername()`. |

### Ajustes para el CCK actual [#required-edits-for-current-cck]

```csharp
// NetworkManager.cs
-  SimpleLogger.Info($"Received message from {sender.Username}: {message.Length} bytes");
+  SimpleLogger.Info($"Received message from {sender.GetUsername()}: {message.Length} bytes");
```

```csharp
// PropDestroyer.cs
-  Transform rootTransform = prop.RootTransform;
+  Transform rootTransform = prop.GetRootTransform();
```

```csharp
// TextWall.cs — apply to every Username reference
-  InternalAddMessage($"\n<color=#4ECDC4><b>{player.Username}</b></color> {text}");
+  InternalAddMessage($"\n<color=#4ECDC4><b>{player.GetUsername()}</b></color> {text}");
```

```csharp
// PlayerClone.cs
-  Vector3 position = LocalPlayer.GetPosition();
-  Quaternion rotation = LocalPlayer.GetRotation();
+  Vector3 position = LocalPlayer.CharacterController.GetPosition();
+  Quaternion rotation = LocalPlayer.CharacterController.GetRotation();
```

El fragmento de `PlayerClone.cs` muestra cómo se invocan los métodos, aunque los nombres de las variables pueden ser distintos en el paquete. Si un script también usa `BufferReaderWriter` para empaquetar mensajes de red, se aplican los cambios de búfer de la primera tabla de esta página.

### Comprobación con el validador del entorno aislado [#cross-reference-against-the-sandbox-validator]

Al pegar `TextWall.cs` sin modificar en el [validador de scripts](validator.mdx), aparecen cuatro diagnósticos con el mensaje `` `Player.Username` not found ``. El validador sugiere `GetUsername` como la coincidencia más cercana y muestra la línea informativa `Game events detected: OnPlayerJoined, OnPlayerLeft, OnPlayerRespawned`. Con el script corregido solo aparece esa línea sobre los eventos.

## Lista de usuarios permitidos [#simple-whitelist]

Este ejemplo muestra cómo usar una lista de ID de usuario para determinar quién tiene acceso a un GameObject o puede ejecutar un callback. Sirve, por ejemplo, para entregar equipo como recompensa, mostrar controles de administración superpuestos o reservar los paneles de depuración para los desarrolladores.

### Fragmento original (obsoleto) [#original-snippet-outdated]

El fragmento publicado usa la antigua propiedad `Player.UserId`, por lo que ya no compila con el CCK actual.

```csharp
if (whitelist == _localPlayer.UserId) { ... }
```

La propiedad se sustituyó por el método `GetUserId()`, que sigue requiriendo el permiso del mundo `AccessUserIdentity`. Como el juego devuelve un GUID formado solo por ceros (`00000000-0000-0000-0000-000000000000`) cuando falta ese permiso, el mundo debe solicitarlo antes de intentar obtener el ID real.

### Versión corregida (CCK actual) [#fixed-version-current-cck]

```csharp
using UnityEngine;
using WasmScripting;
using CVR;

public partial class Whitelist : WasmBehaviour
{
    [SerializeField] private string[] _whitelist;
    [SerializeField] private GameObject _rewardObject;

    public bool IsWhitelisted { get; private set; }

    private Player _localPlayer;
    private bool _permissionRequested;

    private void Start()
    {
        _localPlayer = LocalPlayer.PlayerObject;

        // GetUserId() requires AccessUserIdentity. Request it once, then re-check on change.
        if (!WorldPermissions.CurrentPermissions.AccessUserIdentity && !_permissionRequested)
        {
            WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true });
            _permissionRequested = true;
            return;
        }

        WhitelistCheck();
    }

    public void OnWorldPermissionsChanged()
    {
        if (WorldPermissions.CurrentPermissions.AccessUserIdentity) WhitelistCheck();
    }

    private void WhitelistCheck()
    {
        if (_localPlayer == null) { Debug.LogError("Whitelist: _localPlayer null"); return; }
        if (_whitelist == null || _whitelist.Length == 0) return;

        // Without AccessUserIdentity the game returns an all-zero GUID.
        string userId = _localPlayer.GetUserId();
        if (string.IsNullOrEmpty(userId) || userId == "00000000-0000-0000-0000-000000000000") return;

        foreach (string entry in _whitelist)
        {
            if (entry == userId)
            {
                IsWhitelisted = true;
                RewardPlayer();
                return;
            }
        }
        IsWhitelisted = false;
    }

    private void RewardPlayer()
    {
        if (_rewardObject != null) _rewardObject.SetActive(true);
    }
}
```

En la versión corregida, la propiedad `UserId` se sustituye por el método `GetUserId()`. Basta con una llamada a `WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true })` para solicitar el permiso que permite a `GetUserId()` devolver el ID real en lugar del GUID de ceros. Cuando el usuario concede el permiso, `OnWorldPermissionsChanged()` repite la comprobación. Si lo deniega, el usuario se considera fuera de la lista sin que se muestre ningún aviso. Las comprobaciones de valores nulos, vacíos o formados solo por ceros hacen que la función termine de inmediato, sin saturar el registro.

### Uso desde otro script [#consuming-from-another-script]

```csharp
public partial class AdminPanel : WasmBehaviour
{
    public Whitelist whitelist;

    private void Start()
    {
        if (whitelist != null && whitelist.IsWhitelisted)
            ShowAdminUi();
    }
}
```

`Whitelist.IsWhitelisted` conserva el resultado de la primera comprobación, de modo que otros scripts pueden consultarlo sin invocar enlaces de la API en cada fotograma.

## Permisos de los scripts [#permissions-reminder]

Entre los scripts que consultan datos de usuario, solo el ejemplo de la lista de usuarios permitidos necesita un permiso. En Example Gimmicks World, `NetworkManager` y `TextWall` llaman a `GetUsername()`, que funciona sin permisos adicionales. En cambio, la lista de usuarios permitidos llama a `GetUserId()` y requiere `AccessUserIdentity`. Sin ese permiso, el método devuelve un GUID de ceros, de ahí que el mundo deba solicitarlo. La página de [permisos del mundo](world-permissions.md) describe el proceso completo de solicitud y aprobación.

## Temas relacionados [#related]

Al pegar cualquiera de estos scripts en el [validador de scripts](validator.mdx) se pueden ver los errores que produce con el CCK actual. En [Convenciones de la API](api-conventions.md) se explica por qué las propiedades se convirtieron en métodos `Get*()` y en el [historial de cambios del CCK](changelog/index.md) se indica cuándo cambió cada API. Los eventos de jugador, de prop y de red que aparecen en los ejemplos se describen en [Eventos](events.md).
