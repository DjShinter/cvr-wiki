---
title: Ejemplos de la comunidad
description: Proyectos de WASM compartidos por creadores de CVR, con una explicación de cada ejemplo y los cambios necesarios para compilarlo con el CCK actual.
tags: [wasm, examples, community]
sourceHash: "452207720110"
---

Estos proyectos de WASM proceden de la comunidad de pruebas de CVR. Se explica qué muestra cada uno y qué llamadas deben actualizarse para que funcione con el CCK actual, 4.0.3-Preview.2-WASM. La mayoría de los scripts antiguos presentan los mismos problemas de compatibilidad. Las propiedades se convirtieron en métodos (`Player.Username` ahora se consulta con `GetUsername()`), `BufferReaderWriter` se dividió en `BufferWriter` y `BufferReader`, y las operaciones de movimiento del jugador local pasaron a `LocalPlayer.CharacterController`.

## Cambios de la API para la migración [#api-moves-to-check]

| API anterior | API actual |
| --- | --- |
| `player.Username`, `player.UserId` | `player.GetUsername()`, `player.GetUserId()` |
| `prop.RootTransform` | `prop.GetRootTransform()` |
| `new BufferReaderWriter(n)` + `Write` + `w.Buffer.Slice(0, w.Length)` | `using var w = new BufferWriter(n);` + `Write` + `Networking.SendMessage(w, ...)` o `w.Span` |
| `new BufferReaderWriter(message)` + `Read` | `new BufferReader(message)` + `Read` |
| `LocalPlayer.GetPosition()` / `GetRotation()` | `LocalPlayer.CharacterController.GetPosition()` / `GetRotation()` |
| `LocalPlayer.SetPosition(p)`, `SetVelocity`, `SetImmobilized`, `SignalDiscontinuity` | Los mismos métodos en `LocalPlayer.CharacterController` (`SetPosition` recibe el indicador `updateGround`) |

`LocalPlayer.PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera()` y `Respawn()` siguen formando parte de `LocalPlayer`.

## GB Emulator [#gb-emulator]

| Campo | Valor |
| --- | --- |
| ID del mundo | `w+acebfff3-ec94-4d05-bdc0-cd3e72b6eee4` |
| Código fuente | https://github.com/NotAKidoS/chilloutvr-gameboy |
| Carpeta de ROM | `%LOCALAPPDATA%\ChilloutVR\WorldData\<world ID>\LocalStorage\` en la versión actual del juego. Se abre con el botón Open Storage Folder de la página de permisos del mundo. |
| Uso | Los archivos `.gb` se colocan en esa carpeta. Cada pulsación de la tecla `Insert` dentro del juego permite pasar a la siguiente ROM detectada. |

Es un emulador completo de Game Boy implementado con scripts de WASM. Emula la CPU, renderiza mediante la PPU, incorpora el controlador de memoria MBC3 y asigna las entradas del mando. Sirve para apreciar la capacidad del entorno de ejecución.

El emulador busca las ROM con `FileStorage.GetFiles()` y las lee como archivos propios del jugador. Esta operación solo está disponible en mundos y requiere el permiso Read User Files (`FileStorageReadRawFiles`). La CPU se emula dentro de `Update` en cada fotograma, respetando el límite de tiempo de los mundos de un máximo de 200 ms por llamada y unos 200 ms por segundo (véanse los [límites](limits.md#compute-budget)). La imagen de la pantalla LCD se dibuja en una `Texture2D`.

Para medir el tiempo se usa `System.Diagnostics.Stopwatch`, que se puede compilar y ejecutar en un script. Sin embargo, el validador sigue notificando un error `CVR0002` por `using System.Diagnostics;`, por lo que falla la validación. Si se escribe el nombre completo `System.Diagnostics.Stopwatch` y se omite `using`, el validador deja de señalarlo.

Antes de compilar, conviene revisar el código con la tabla de cambios de la API anterior. El mundo debe solicitar los permisos `FileStorageApiAllowed` y `FileStorageReadRawFiles` y obtener la aprobación de ambos. El nombre de la carpeta `Assets/test_UdonProgramSources/` del repositorio se conserva por motivos históricos. Los scripts proceden de una adaptación anterior para Udon (VRChat).

## Optime GBA [#optime-gba]

Código fuente en https://github.com/Exterrata/CVROptimeGBA

Esta adaptación del emulador Optime GBA incluye su propia carpeta `Proxies/` con un `WasmBehaviour` escrito a mano, un `ExternallyVisibleAttribute` y adaptadores de tipos (`Avatar`, `AvatarPoint`, `BufferReadWriter`, `FileStorage`, `LocalPlayer`, `Networking`, `Player`, `Prop`, `World`). Todos se escribieron antes de que el CCK dispusiera de sus propias implementaciones vacías.

El archivo `Proxies/WasmBehaviour.cs` incluido dirige las llamadas a `TriggerScriptEvent` mediante reflexión durante la ejecución. Esto requiere `CCKWasmProjectDescriptor.enableReflection = true` y aumenta considerablemente el tamaño del archivo `.wasm` compilado.

Para adaptar el proyecto al CCK actual, se elimina `Proxies/` y se delega el despacho de las llamadas en el generador de código fuente y las implementaciones vacías del CCK. Así se reduce el tamaño del módulo y la reflexión puede seguir desactivada. También se sustituye el adaptador `BufferReadWriter` por `BufferWriter` y `BufferReader`, y los accesos a propiedades del código del emulador (por ejemplo, `player.Username`) por llamadas a métodos `Get*()`.

El proyecto corresponde a una versión antigua que necesita esta revisión para compilar sin errores con el CCK actual.

## Example Gimmicks World [#example-gimmicks-world]

| Campo | Valor |
| --- | --- |
| ID del mundo | `w+54dbf379-6456-4b8d-bfe4-a4c3a509a337` |
| Paquete de código fuente | `WasmExamplesWorld.unitypackage` (requiere ProBuilder, TextMeshPro y la versión más reciente del CCK con WASM) |

El mundo registra los eventos `join`, `leave` y `respawn` de los jugadores y dispone de un chat de texto sincronizado en red. Incluye además una zona de destrucción de props que eleva, gira y encoge el prop antes de llamar a `Prop.Destroy()`, un clon que muestra al jugador local como en un espejo, un mundo en miniatura (una versión a escala dentro del propio mundo, con una cámara que compensa la escala) y varios ejemplos sencillos de registro.

De los siete scripts del paquete, cuatro necesitan pequeños ajustes para el CCK actual.

### Scripts del paquete [#scripts-in-the-package]

| Script | Estado | Observaciones |
| --- | --- | --- |
| `CameraDepthHelper.cs` | Compatible | Comportamiento vacío que solo actúa como marcador, sin código que pueda dejar de funcionar. |
| `NetworkManager.cs` | Requiere cambios | Se sustituye `sender.Username` por `sender.GetUsername()`, que no requiere permisos. Solo `GetUserId()` requiere `AccessUserIdentity`. |
| `PlayerClone.cs` | Requiere cambios | `LocalPlayer.GetPosition()` y `GetRotation()` pasaron a `LocalPlayer.CharacterController`. `GetPlaySpaceScale()` no ha cambiado. |
| `PropDestroyer.cs` | Requiere cambios | Se sustituye `prop.RootTransform` por `prop.GetRootTransform()`. |
| `SimpleLogger.cs` | Casi compatible | `System.IO.Path.GetFileNameWithoutExtension(filePath)` solo procesa la cadena y compila correctamente, pero el validador señala `System.IO.Path` con el error `CVR0003`. El error desaparece al usar en su lugar un método auxiliar sencillo basado en `LastIndexOf`. |
| `SmallWorld.cs` | Compatible | Ya usa `GetPlaySpaceScale()`. |
| `TextWall.cs` | Requiere cambios | `player.Username` aparece en cuatro puntos (`AddGlobalUserText`, `AddPlayerJoinedMessage`, `AddPlayerLeftMessage`, `AddPlayerRespawnedMessage`). En todos ellos se sustituye por `player.GetUsername()`. |

### Ajustes necesarios para el CCK actual [#required-edits-for-current-cck]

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

Las líneas de `PlayerClone.cs` muestran cómo se realizan las llamadas, aunque los nombres de las variables en el paquete pueden variar. Si un script también empaqueta mensajes de red con `BufferReaderWriter`, se aplican los cambios de búfer indicados en la primera tabla de esta página.

### Comprobación con el validador del entorno aislado [#cross-reference-against-the-sandbox-validator]

Al pegar `TextWall.cs` sin modificar en el [validador de scripts](validator.mdx), la compilación falla con el error `CS1061` ('Player' does not contain a definition for 'Username') en cada una de las cuatro referencias. También aparece la línea informativa `Game events detected: OnPlayerJoined, OnPlayerLeft, OnPlayerRespawned`. Con la versión corregida solo se muestra esa línea informativa sobre los eventos.

## Lista sencilla de usuarios permitidos [#simple-whitelist]

Este ejemplo permite restringir el acceso a un GameObject o la ejecución de un callback mediante una lista de ID de usuario. Resulta útil para entregar equipo como recompensa, mostrar interfaces de administración superpuestas o limitar el acceso a los paneles de depuración a los desarrolladores.

### Fragmento original (obsoleto) [#original-snippet-outdated]

El fragmento publicado originalmente usa la antigua propiedad `Player.UserId`, que ya no compila con el CCK actual.

```csharp
if (whitelist == _localPlayer.UserId) { ... }
```

La propiedad pasó a ser el método `GetUserId()`, que sigue dependiendo del permiso del mundo `AccessUserIdentity`. Sin ese permiso, el juego devuelve un GUID compuesto solo por ceros (`00000000-0000-0000-0000-000000000000`) en lugar del ID real. Por eso el mundo debe solicitar primero el permiso.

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
    private bool _checkNextFrame;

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
        // Right after the player presses Apply, GetUserId() still answers with the
        // previous choice, so run the check on the next frame.
        if (WorldPermissions.CurrentPermissions.AccessUserIdentity) _checkNextFrame = true;
    }

    private void Update()
    {
        if (!_checkNextFrame) return;
        _checkNextFrame = false;
        WhitelistCheck();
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

Respecto al original, `UserId` se sustituye por el método `GetUserId()`, y basta con una llamada a `WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true })` para solicitar el permiso que permite a `GetUserId()` devolver el ID real en lugar del GUID de ceros. Cuando el jugador acepta la solicitud, `OnWorldPermissionsChanged()` programa la comprobación para el siguiente fotograma, porque durante esa llamada `GetUserId()` aún devuelve el resultado correspondiente a la decisión anterior. Si el jugador deniega el permiso, queda fuera de la lista de usuarios permitidos sin que se muestre ningún aviso. Las comprobaciones de valores nulos, vacíos o compuestos solo por ceros permiten salir antes de la función sin saturar el registro.

### Uso desde otro script [#consuming-from-another-script]

```csharp
using UnityEngine;
using WasmScripting;

// World script. Shows the admin UI once the Whitelist has confirmed the local player.
public partial class AdminPanel : WasmBehaviour
{
    public Whitelist whitelist;
    public GameObject adminUi;

    private bool _shown;

    private void Update()
    {
        // The answer can arrive well after Start (the player may still be looking at
        // the permission prompt), so keep checking the cached flag until it is true.
        if (_shown || whitelist == null || !whitelist.IsWhitelisted) return;
        _shown = true;
        if (adminUi != null) adminUi.SetActive(true);
    }
}
```

`Whitelist.IsWhitelisted` guarda el resultado para que otros scripts puedan consultarlo en cada fotograma con un costo mínimo hasta que llegue la respuesta.

## Permisos de los scripts [#permissions-reminder]

Solo el ejemplo de la lista de usuarios permitidos requiere un permiso. En Example Gimmicks World, `NetworkManager` y `TextWall` llaman a `GetUsername()`, que funciona sin permisos. La lista de usuarios permitidos usa `GetUserId()`, que requiere `AccessUserIdentity`. Sin ese permiso, se obtiene el GUID de ceros, por lo que el mundo debe solicitarlo. En [Permisos del mundo](world-permissions.md) se describe qué ve el jugador, cómo funcionan las respuestas parciales y cómo volver a probar la solicitud.

## Temas relacionados [#related]

Al pegar cualquiera de estos scripts en el [validador de scripts](validator.mdx) se pueden consultar los errores que producen con el CCK actual. En [Convenciones de la API](api-conventions.md) se explica por qué las propiedades pasaron a ser métodos `Get*()`, en el [historial de cambios del CCK](changelog/index.md) se indica cuándo cambió cada API y en [Eventos](events.md) se describen los eventos de jugadores, props y red usados en los ejemplos.
