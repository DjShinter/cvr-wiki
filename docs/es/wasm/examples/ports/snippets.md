---
title: Adaptaciones de fragmentos de UdonSharp
description: "Seis ejemplos breves de UdonSharp de la documentación de VRChat y sus adaptaciones a CVR WASM, desde un cubo que gira hasta la comunicación entre comportamientos."
tags: [wasm, ports, udonsharp, quickref]
source: docs/examples/ports/Snippets
sourceHash: "cc8a3dd4f421"
---

Estos seis fragmentos de UdonSharp suelen ser los primeros que encuentras al aprender a programar scripts para mundos de VRChat. Cada uno aparece junto a su adaptación a CVR WASM, con una explicación de los cambios.

## 1. Cubo giratorio

El cubo gira sobre el eje Y a 90°/s. Es la adaptación más sencilla porque solo cambia la clase base. Este es el original en UdonSharp.

```csharp
using UnityEngine;
using UdonSharp;

public class RotatingCubeBehaviour : UdonSharpBehaviour
{
    private void Update()
    {
        transform.Rotate(Vector3.up, 90f * Time.deltaTime);
    }
}
```

Esta es la versión para CVR WASM.

```csharp
using UnityEngine;
using WasmScripting;

public partial class SpinningCube : WasmBehaviour
{
    void Update()
    {
        transform.Rotate(Vector3.up, 90f * Time.deltaTime);
    }
}
```

`UdonSharpBehaviour` pasa a ser `WasmBehaviour`. Declara la clase como `partial` para que pueda incorporar la otra parte que genera el código de enlace.

Código fuente en [`examples/ports/Snippets/SpinningCube.cs`](/assets/examples/ports/Snippets/SpinningCube.cs).

## 2. Ajustes del jugador

Este ejemplo se puede adaptar casi sin cambios. Los scripts de mundo de VRChat llaman a `SetJumpImpulse`, `SetWalkSpeed`, `SetRunSpeed` y `SetGravityStrength` de `VRCPlayerApi` para ajustar el movimiento. CVR expone el controlador del personaje local en `LocalPlayer.CharacterController`, con `SetJumpImpulse`, `SetMaxWalkSpeed` y `SetOverrideGravity`. La API de CVR no tiene un método separado para ajustar la velocidad de carrera. La adaptación también restablece el controlador en `OnDestroy`. Estas son las llamadas en UdonSharp.

```csharp
playerApi.SetJumpImpulse(jumpImpulse);
playerApi.SetWalkSpeed(walkSpeed);
playerApi.SetRunSpeed(runSpeed);
playerApi.SetGravityStrength(gravityStrengh);
```

Este es el equivalente más cercano en CVR WASM.

```csharp
void Start()
{
    LocalPlayer.CharacterController.SetJumpImpulse(jumpImpulse);
    LocalPlayer.CharacterController.SetMaxWalkSpeed(walkSpeed);

    // alignmentMode 0 = Auto, matching the game's PlayerAlignmentMode.
    LocalPlayer.CharacterController.SetOverrideGravity(Vector3.down * 9.81f * gravityStrength, 0, 0f);

    if (immobilize) LocalPlayer.CharacterController.SetImmobilized(true);
}
```

`SetOverrideGravity` recibe el modo de alineación como un `int`. Los valores de `GravitySystem.PlayerAlignmentMode` en el juego son `Auto` (0), `Disabled` (1), `Instantly` (2) y `Custom` (3).

Código fuente en [`examples/ports/Snippets/PlayerSettings.cs`](/assets/examples/ports/Snippets/PlayerSettings.cs).

## 3. Interactuar

Al hacer clic en un GameObject, este se desactiva. En UdonSharp se hace así.

```csharp
public override void Interact()
{
    gameObject.SetActive(false);
}
```

En CVR WASM se hace así.

```csharp
public partial class ClickMe : WasmBehaviour
{
    [ExternallyVisible]
    public void OnInteracted()
    {
        gameObject.SetActive(false);
    }
}
```

En CVR no puedes sobrescribir `Interact()`. Agrega al objeto un `CVRInteractable` del CCK con una acción `OnInteractDown` y una operación `MethodCall`. Haz que el UnityEvent de la operación llame a `OnInteracted`, que debe ser `public` y llevar `[ExternallyVisible]`. En [Reconexión de eventos de Unity](../../unity-events-rewiring.md) se explica cómo llegan las llamadas persistentes al módulo de WASM.

Código fuente en [`examples/ports/Snippets/ClickMe.cs`](/assets/examples/ports/Snippets/ClickMe.cs).

## 4. Teletransportar al jugador

Al hacer clic, el jugador local se teletransporta a la posición de una transformación. En UdonSharp se hace así.

```csharp
public override void Interact()
{
    Networking.LocalPlayer.TeleportTo(
        targetPosition.position,
        targetPosition.rotation,
        VRC_SceneDescriptor.SpawnOrientation.Default,
        false);
}
```

En CVR WASM se hace así.

```csharp
[ExternallyVisible]
public void OnInteracted()
{
    if (targetPosition == null) return;
    LocalPlayer.CharacterController.TeleportTo(
        targetPosition.position,
        targetPosition.rotation,
        interpolate: false,
        updateGround: true,
        preserveVelocity: false);
}
```

`Networking.LocalPlayer.TeleportTo(...)` pasa a ser `LocalPlayer.CharacterController.TeleportTo(...)`. La llamada de CVR no recibe un argumento de orientación al aparecer. Puedes elegir si interpolas el movimiento, vuelves a ajustar al jugador al suelo y conservas la velocidad actual. Conecta el método a un `CVRInteractable` como en el ejemplo de interacción.

Código fuente en [`examples/ports/Snippets/TeleportPlayer.cs`](/assets/examples/ports/Snippets/TeleportPlayer.cs).

## 5. Obtener la lista de jugadores

Este ejemplo enumera a todos los jugadores de la instancia. En UdonSharp se hace así.

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[20];
VRCPlayerApi.GetPlayers(players);
foreach (VRCPlayerApi player in players) {
    if (player == null) continue;
    Debug.Log(player.displayName);
}
```

En CVR WASM se hace así.

```csharp
Player[] players = Player.GetAllPlayers();
if (players == null) return;
for (int i = 0; i < players.Length; i++)
{
    Player p = players[i];
    if (p == null) continue;
    Debug.Log(p.GetUsername());
}
```

Estas son las diferencias entre ambas versiones.

| UdonSharp | CVR WASM |
| --- | --- |
| El código que llama reserva un arreglo con la capacidad máxima | `Player.GetAllPlayers()` devuelve un nuevo `Player[]` con el tamaño exacto |
| Propiedad `.displayName` | Método `.GetUsername()` |
| Hay que omitir las entradas nulas de forma explícita | El arreglo no tiene ranuras vacías, aunque una comprobación de nulos cuesta poco |

Si quieres obtener a todos los jugadores salvo al jugador local, usa `Player.GetRemotePlayers()`.

Código fuente en [`examples/ports/Snippets/GetPlayersExample.cs`](/assets/examples/ports/Snippets/GetPlayersExample.cs).

## 6. Comunicación entre comportamientos

El ejemplo de Udon muestra cuatro operaciones habituales. Puedes leer un campo de otro comportamiento, llamar a uno de sus métodos, difundir un mensaje a todos o enviarlo al propietario. En CVR, tu script elige qué jugador tiene la autoridad. En WASM, las dos primeras operaciones se resuelven con C# y los envíos por la red se hacen de forma explícita.

| Udon | CVR WASM |
| --- | --- |
| `other.GetProgramVariable("publicBoolean")` / `.SetProgramVariable(...)` | `other.publicBoolean` (acceso directo al campo, porque ambos comportamientos están en el mismo módulo de WASM) |
| `SendCustomEvent("RunMethod")` / `other.SendCustomEvent(...)` | `RunMethod()` / `other.RunMethod()` |
| `SendCustomNetworkEvent(NetworkEventTarget.All, "X")` | `Networking.SendMessage(..., playerIds: null, SendType.Reliable, loopback: true)` + un byte de etiqueta |
| `SendCustomNetworkEvent(NetworkEventTarget.Owner, "X")` | `Networking.SendMessage(..., new short[] { owner.GetNetworkId() }, SendType.Reliable)` |

La adaptación pone dos comportamientos (`CommsExample`, `AnotherExample`) en un mismo archivo. Cada uno se suscribe a `Networking.OnReceiveMessage` y usa el primer byte como etiqueta para decidir qué método ejecutar. `CommsExample.DoStuff()` difunde `MSG_NETWORK_EVENT_STUFF`. Al recibirlo, `NetworkEventStuff()` cambia `other.publicBoolean`, llama a `other.RunMethod()` y le envía `MSG_DO_OWNER_STUFF` al jugador con autoridad. CVR no asigna un propietario a cada objeto y `Networking.GetInstanceOwner()` no devuelve un jugador real en la versión actual del juego. Por eso, `GetAuthority()` elige al jugador con el ID de red más bajo de `Player.GetAllPlayers()`. Todos los clientes eligen al mismo jugador (consulta el patrón en [Red](/wasm/networking#authority-patterns)).

La adaptación requiere más código porque el módulo tiene la reflexión desactivada de forma predeterminada. Tu código asocia cada byte de etiqueta a un método y así puede despachar los mensajes sin buscar métodos por nombre. Empaqueta los mensajes con `BufferWriter` y léelos con `BufferReader`.

Código fuente en [`examples/ports/Snippets/CommsExample.cs`](/assets/examples/ports/Snippets/CommsExample.cs).
