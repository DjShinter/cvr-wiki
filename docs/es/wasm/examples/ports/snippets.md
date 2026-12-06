---
title: Adaptaciones de ejemplos de UdonSharp
description: "Seis ejemplos breves de la documentación de VRChat junto con sus adaptaciones de UdonSharp a CVR WASM, desde un cubo giratorio hasta la comunicación entre comportamientos."
tags: [wasm, ports, udonsharp, quickref]
source: docs/examples/ports/Snippets
sourceHash: "cc8a3dd4f421"
---

Estos seis ejemplos de UdonSharp suelen servir de introducción a la programación con scripts para mundos de VRChat. Cada fragmento se presenta junto con su adaptación a CVR WASM y una nota sobre los cambios.

## 1. Cubo giratorio [#1-spinning-cube]

El cubo gira alrededor del eje Y a 90°/s. Es el ejemplo más fácil de adaptar, ya que solo cambia la clase base. La versión original usa UdonSharp.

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

La versión para CVR WASM queda así.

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

`UdonSharpBehaviour` se sustituye por `WasmBehaviour` y la clase se declara como `partial`, ya que la clase de enlace genera el resto de su definición.

El código fuente está en [`examples/ports/Snippets/SpinningCube.cs`](/assets/examples/ports/Snippets/SpinningCube.cs).

## 2. Ajustes del jugador [#2-player-settings]

Este ejemplo ya se puede adaptar casi sin cambios. En VRChat, los scripts de mundo ajustan el movimiento del jugador con los métodos `SetJumpImpulse`, `SetWalkSpeed`, `SetRunSpeed` y `SetGravityStrength` de `VRCPlayerApi`. CVR da acceso al controlador del personaje local mediante `LocalPlayer.CharacterController`, que ofrece `SetJumpImpulse`, `SetMaxWalkSpeed` y `SetOverrideGravity`, aunque carece de un método específico para la velocidad de carrera. Además, la adaptación restablece el controlador en `OnDestroy`. Como referencia, estas son las llamadas de UdonSharp.

```csharp
playerApi.SetJumpImpulse(jumpImpulse);
playerApi.SetWalkSpeed(walkSpeed);
playerApi.SetRunSpeed(runSpeed);
playerApi.SetGravityStrength(gravityStrengh);
```

En CVR WASM, el equivalente más cercano es el siguiente.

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

`SetOverrideGravity` recibe el modo de alineación con la gravedad como un `int`. En el juego, `GravitySystem.PlayerAlignmentMode` admite los valores `Auto` (0), `Disabled` (1), `Instantly` (2) y `Custom` (3).

El código fuente está en [`examples/ports/Snippets/PlayerSettings.cs`](/assets/examples/ports/Snippets/PlayerSettings.cs).

## 3. Desactivación al interactuar [#3-interact]

El ejemplo desactiva un GameObject al hacer clic en él. En UdonSharp, la interacción se implementa así.

```csharp
public override void Interact()
{
    gameObject.SetActive(false);
}
```

En CVR WASM, se usa este método.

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

CVR carece de un método `Interact()` que se pueda sobrescribir. Para obtener el mismo efecto, se añade al objeto un `CVRInteractable` del CCK con una acción `OnInteractDown` y una operación `MethodCall`. El UnityEvent de la operación llama a `OnInteracted`, que debe ser `public` y llevar el atributo `[ExternallyVisible]`. En [Reconexión de eventos de Unity](../../unity-events-rewiring.md) se explica cómo llegan las llamadas persistentes al módulo WASM.

El código fuente está en [`examples/ports/Snippets/ClickMe.cs`](/assets/examples/ports/Snippets/ClickMe.cs).

## 4. Teletransporte del jugador [#4-teleport-player]

Un clic teletransporta al jugador local a la transformación de destino. Esta es la llamada de UdonSharp.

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

La llamada equivalente en CVR WASM queda así.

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

`Networking.LocalPlayer.TeleportTo(...)` se sustituye por `LocalPlayer.CharacterController.TeleportTo(...)`. En CVR, el método carece de un argumento para la orientación al aparecer y permite elegir si se interpola el movimiento, si se vuelve a ajustar al jugador al suelo y si se conserva la velocidad actual. El método se conecta mediante un `CVRInteractable`, igual que en el ejemplo de interacción.

El código fuente está en [`examples/ports/Snippets/TeleportPlayer.cs`](/assets/examples/ports/Snippets/TeleportPlayer.cs).

## 5. Lista de jugadores [#5-get-players]

El ejemplo enumera a todos los jugadores de la instancia. La versión de UdonSharp obtiene la lista de la siguiente forma.

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[20];
VRCPlayerApi.GetPlayers(players);
foreach (VRCPlayerApi player in players) {
    if (player == null) continue;
    Debug.Log(player.displayName);
}
```

La versión de CVR WASM obtiene la lista así.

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

La tabla recoge las diferencias entre las dos versiones.

| UdonSharp | CVR WASM |
| --- | --- |
| El código que hace la llamada reserva un arreglo con espacio para el máximo de jugadores | `Player.GetAllPlayers()` devuelve un `Player[]` nuevo con una entrada por jugador |
| Propiedad `.displayName` | Método `.GetUsername()` |
| El código tiene que omitir las entradas nulas de forma explícita | El arreglo carece de entradas vacías, aunque comprobar si hay valores nulos cuesta poco |

Para enumerar a todos los jugadores salvo al jugador local, se usa `Player.GetRemotePlayers()`.

El código fuente está en [`examples/ports/Snippets/GetPlayersExample.cs`](/assets/examples/ports/Snippets/GetPlayersExample.cs).

## 6. Comunicación entre comportamientos [#6-cross-behaviour-communication]

El ejemplo de Udon muestra cuatro operaciones habituales. Se puede leer un campo de otro comportamiento, llamar a uno de sus métodos, difundir un mensaje a todos o enviarlo al propietario. En CVR, el script elige al jugador con autoridad para este último caso. En WASM, las dos primeras operaciones se resuelven directamente con C#, mientras que los envíos por red siguen siendo explícitos.

| Udon | CVR WASM |
| --- | --- |
| `other.GetProgramVariable("publicBoolean")` / `.SetProgramVariable(...)` | `other.publicBoolean` (acceso directo al campo porque ambos comportamientos forman parte del mismo módulo WASM) |
| `SendCustomEvent("RunMethod")` / `other.SendCustomEvent(...)` | `RunMethod()` / `other.RunMethod()` |
| `SendCustomNetworkEvent(NetworkEventTarget.All, "X")` | `Networking.SendMessage(..., playerIds: null, SendType.Reliable, loopback: true)` + un byte de etiqueta |
| `SendCustomNetworkEvent(NetworkEventTarget.Owner, "X")` | `Networking.SendMessage(..., new short[] { owner.GetNetworkId() }, SendType.Reliable)` |

La adaptación reúne dos comportamientos (`CommsExample`, `AnotherExample`) en un mismo archivo. Ambos se suscriben a `Networking.OnReceiveMessage` y usan el primer byte del mensaje como etiqueta para determinar qué método se ejecuta. Cuando `CommsExample.DoStuff()` difunde `MSG_NETWORK_EVENT_STUFF`, `NetworkEventStuff()` procesa el mensaje recibido, modifica `other.publicBoolean`, llama a `other.RunMethod()` y envía `MSG_DO_OWNER_STUFF` al jugador con autoridad. Como CVR carece de un propietario por objeto y `Networking.GetInstanceOwner()` no devuelve un jugador real en la versión actual del juego, `GetAuthority()` elige al jugador con el ID de red más bajo de `Player.GetAllPlayers()`. De ese modo, todos los clientes eligen al mismo jugador, según el patrón descrito en [Red](/wasm/networking#authority-patterns).

Esta adaptación requiere más código que la versión de Udon porque la reflexión está desactivada de forma predeterminada en el módulo. El propio script tiene que asociar el byte de etiqueta con el método correspondiente para despachar los mensajes sin buscar métodos por nombre. Los mensajes se preparan con `BufferWriter` y se leen con `BufferReader`.

El código fuente está en [`examples/ports/Snippets/CommsExample.cs`](/assets/examples/ports/Snippets/CommsExample.cs).
