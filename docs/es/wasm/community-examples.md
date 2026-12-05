---
title: Ejemplos de la comunidad
description: Proyectos de WASM que compartieron los creadores de CVR, qué muestra cada uno y qué cambios necesitas para compilarlos con el CCK actual.
tags: [wasm, examples, community]
sourceHash: "f3eb3259a961"
---

Estos proyectos de WASM los compartieron creadores de la comunidad de pruebas de CVR. Aquí puedes ver qué muestra cada uno y qué llamadas debes actualizar para usarlo con el CCK actual, 4.0.3-Preview.2-WASM. La mayoría de los scripts antiguos fallan por los mismos cambios. Las propiedades se convirtieron en métodos (`Player.Username` ahora es `GetUsername()`), `BufferReaderWriter` se dividió en `BufferWriter` y `BufferReader`, y el movimiento del jugador local pasó a `LocalPlayer.CharacterController`.

## Cambios de la API que debes revisar

| Antes | Ahora |
| --- | --- |
| `player.Username`, `player.UserId` | `player.GetUsername()`, `player.GetUserId()` |
| `prop.RootTransform` | `prop.GetRootTransform()` |
| `new BufferReaderWriter(n)` + `Write` + `w.Buffer.Slice(0, w.Length)` | `using var w = new BufferWriter(n);` + `Write` + `Networking.SendMessage(w, ...)` o `w.Span` |
| `new BufferReaderWriter(message)` + `Read` | `new BufferReader(message)` + `Read` |
| `LocalPlayer.GetPosition()` / `GetRotation()` | `LocalPlayer.CharacterController.GetPosition()` / `GetRotation()` |
| `LocalPlayer.SetPosition(p)`, `SetVelocity`, `SetImmobilized`, `SignalDiscontinuity` | Los mismos métodos en `LocalPlayer.CharacterController` (`SetPosition` recibe un indicador `updateGround`) |

`LocalPlayer.PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera()` y `Respawn()` siguen en `LocalPlayer`.

## GB Emulator

| Campo | Valor |
| --- | --- |
| ID del mundo | `w+acebfff3-ec94-4d05-bdc0-cd3e72b6eee4` |
| Código fuente | https://github.com/NotAKidoS/chilloutvr-gameboy |
| Carpeta de ROM | `%LOCALAPPDATA%/ChilloutVR/LocalStorage/acebfff3-ec94-4d05-bdc0-cd3e72b6eee4/` |
| Uso | Coloca los archivos `.gb` en la carpeta indicada arriba. Pulsa `Insert` dentro del juego para pasar a la siguiente ROM detectada. |

Este emulador completo de Game Boy funciona con scripts de WASM. Incluye emulación de CPU, renderizado con la PPU, el controlador de memoria MBC3 y la asignación de los controles del mando. Te da una idea de hasta dónde puedes llevar el entorno de ejecución.

El emulador busca las ROM con `FileStorage.GetFiles()` y lee los archivos como datos sin procesar. Esta lectura solo está disponible en mundos y requiere el permiso `FileStorageReadRawFiles`. La CPU se emula en cada fotograma dentro de `Update`, con el límite de tiempo por llamada que impone el temporizador de épocas (50 ms para las máquinas virtuales de mundos en la versión actual del juego). La pantalla LCD se dibuja en una `Texture2D`.

Para medir el tiempo usa `System.Diagnostics.Stopwatch`. El validador marca `System.Diagnostics` como espacio de nombres prohibido por `Process`. Si de ese espacio de nombres solo usas el cronómetro `Stopwatch`, puedes tratar la advertencia como un falso positivo.

Antes de compilar, revisa los cambios de API de arriba. El mundo debe solicitar y recibir los permisos `FileStorageApiAllowed` y `FileStorageReadRawFiles`. El nombre de la carpeta `Assets/test_UdonProgramSources/` del repositorio viene de una adaptación anterior a Udon (VRChat), de la que se tomaron los scripts.

## Optime GBA

Código fuente en https://github.com/Exterrata/CVROptimeGBA

Es una adaptación del emulador Optime GBA. Incluye su propia carpeta `Proxies/`, con un `WasmBehaviour` y un `ExternallyVisibleAttribute` escritos a mano, además de adaptadores de tipos (`Avatar`, `AvatarPoint`, `BufferReadWriter`, `FileStorage`, `LocalPlayer`, `Networking`, `Player`, `Prop`, `World`). Todo se escribió antes de que el CCK tuviera sus propias implementaciones vacías.

El archivo `Proxies/WasmBehaviour.cs` despacha `TriggerScriptEvent` mediante reflexión durante la ejecución. Para ello necesita `CCKWasmProjectDescriptor.enableReflection = true`, lo que aumenta considerablemente el tamaño del archivo `.wasm` compilado.

Si lo adaptas al CCK actual, elimina `Proxies/` y deja que el generador de código fuente y las implementaciones vacías del CCK se encarguen del despacho. Así se reduce el tamaño del módulo y puedes dejar la reflexión desactivada. Sustituye el adaptador `BufferReadWriter` por `BufferWriter` y `BufferReader`, y cambia los accesos a propiedades en el código del emulador (por ejemplo, `player.Username`) por llamadas a los métodos `Get*()`.

Este proyecto corresponde a una versión anterior. Aplica esos cambios antes de compilarlo con el CCK actual.

## Example Gimmicks World

| Campo | Valor |
| --- | --- |
| ID del mundo | `w+54dbf379-6456-4b8d-bfe4-a4c3a509a337` |
| Paquete con el código fuente | `WasmExamplesWorld.unitypackage` (requiere ProBuilder, TextMeshPro y la última versión del CCK con WASM) |

El mundo registra los eventos `join`, `leave` y `respawn` de los jugadores e incluye un chat de texto por red. También tiene una zona que eleva, gira y encoge un objeto generable antes de llamar a `Prop.Destroy()`, un clon que muestra al jugador local como si estuviera frente a un espejo, un mundo en miniatura (un mundo a escala dentro del mundo, con una cámara que compensa la diferencia de escala) y algunos ejemplos sencillos de registro.

De los siete scripts del paquete, cuatro necesitan cambios pequeños para funcionar con el CCK actual.

### Scripts del paquete

| Script | Estado | Notas |
| --- | --- | --- |
| `CameraDepthHelper.cs` | Funciona | Es un comportamiento vacío que solo sirve de marcador. |
| `NetworkManager.cs` | Requiere cambios | Cambia `sender.Username` por `sender.GetUsername()`, que funciona sin permiso. Solo `GetUserId()` requiere `AccessUserIdentity`. |
| `PlayerClone.cs` | Requiere cambios | `LocalPlayer.GetPosition()` y `GetRotation()` pasaron a `LocalPlayer.CharacterController`. `GetPlaySpaceScale()` se sigue usando igual. |
| `PropDestroyer.cs` | Requiere cambios | Cambia `prop.RootTransform` por `prop.GetRootTransform()`. |
| `SimpleLogger.cs` | Funciona con una advertencia | `System.IO.Path.GetFileNameWithoutExtension(filePath)` solo procesa una cadena y no accede al sistema de archivos, pero el validador marca `System.IO.Path` como prohibido. Puedes evitar la advertencia con un método auxiliar sencillo que use `LastIndexOf`. |
| `SmallWorld.cs` | Funciona | Ya usa `GetPlaySpaceScale()`. |
| `TextWall.cs` | Requiere cambios | `player.Username` aparece en cuatro lugares (`AddGlobalUserText`, `AddPlayerJoinedMessage`, `AddPlayerLeftMessage`, `AddPlayerRespawnedMessage`). Sustitúyelo en los cuatro por `player.GetUsername()`. |

### Cambios necesarios para el CCK actual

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

Las líneas de `PlayerClone.cs` muestran cómo se hacen las llamadas. Los nombres de las variables del paquete pueden ser distintos. Si algún script también empaqueta mensajes de red con `BufferReaderWriter`, aplica los cambios de búfer que aparecen en la tabla al principio de esta página.

### Comprobación con el validador del entorno aislado

Si pegas `TextWall.cs` sin modificar en el [validador de scripts](validator.mdx), verás el resultado que describe la guía en inglés: «`` `Player.Username` not found `` (4 hits) with the closest-match hint `GetUsername`, plus the informational line `Game events detected: OnPlayerJoined, OnPlayerLeft, OnPlayerRespawned`». Con la versión corregida solo aparece esa línea informativa.

## Lista de usuarios permitidos

Este ejemplo limita el acceso a un GameObject o a una función de devolución de llamada según una lista de ID de usuario. Puedes usarlo para dar equipo como recompensa, mostrar elementos de administración en pantalla o reservar paneles de depuración para los desarrolladores.

### Fragmento original (obsoleto)

El fragmento original usa la antigua propiedad `Player.UserId`, que ya no compila con el CCK actual.

```csharp
if (whitelist == _localPlayer.UserId) { ... }
```

La propiedad se sustituyó por `GetUserId()`, que sigue dependiendo del permiso de mundo `AccessUserIdentity`. Sin ese permiso, el juego devuelve un GUID compuesto solo por ceros (`00000000-0000-0000-0000-000000000000`) en lugar del ID real, así que el mundo tiene que solicitarlo primero.

### Versión corregida (CCK actual)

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

En esta versión, `UserId` pasa a ser el método `GetUserId()`. Basta con una llamada a `WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true })` para que, una vez concedido el permiso, `GetUserId()` devuelva el ID real en lugar del GUID compuesto solo por ceros. `OnWorldPermissionsChanged()` repite la comprobación cuando el usuario acepta la solicitud. Si la rechaza, se considera que no está en la lista y no aparece ningún aviso. Las comprobaciones de valor nulo, vacío o compuesto solo por ceros terminan la ejecución de la función enseguida, sin llenar el registro de mensajes.

### Uso desde otro script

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

`Whitelist.IsWhitelisted` guarda el resultado de la primera comprobación para que otros scripts puedan leerlo sin llamar a los enlaces de la API en cada fotograma.

## Permisos que necesitas

Solo el ejemplo de la lista de usuarios permitidos requiere un permiso. `NetworkManager` y `TextWall` de Example Gimmicks World llaman a `GetUsername()`, que funciona sin permiso. La lista de usuarios permitidos usa `GetUserId()`, que requiere `AccessUserIdentity`. Si el mundo no solicita ese permiso, el método devuelve un GUID compuesto solo por ceros. [Permisos de mundo](world-permissions.md) describe todo el proceso de solicitud y aprobación.

## Temas relacionados

Pega cualquiera de los scripts de arriba en el [validador de scripts](validator.mdx) para ver qué errores da con el CCK actual. [Convenciones de la API](api-conventions.md) explica por qué las propiedades pasaron a ser métodos `Get*()`. El [historial de cambios del CCK](changelog/index.md) indica en qué versión cambió cada API. [Eventos](events.md) describe los eventos de jugador, de objeto generable y de red que se usan en estos ejemplos.
