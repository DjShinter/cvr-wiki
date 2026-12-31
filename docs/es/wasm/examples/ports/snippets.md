---
title: Adaptaciones de ejemplos de UdonSharp
description: "Seis ejemplos de UdonSharp de la documentación de VRChat adaptados a CVR WASM, de un cubo giratorio a la comunicación entre comportamientos."
tags: [wasm, ports, udonsharp, quickref]
source: docs/examples/ports/Snippets
sourceHash: "cafdcfa439c0"
---

Estos seis fragmentos de código de UdonSharp suelen ser los primeros ejemplos al aprender a escribir scripts para mundos de VRChat. Cada uno se presenta junto a su adaptación a CVR WASM y una explicación de los cambios.

## 1. Cubo giratorio [#1-spinning-cube]

El cubo gira alrededor del eje Y a 90°/s. Es el ejemplo más sencillo de adaptar porque solo cambia la clase base. Este es el original de UdonSharp.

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

`UdonSharpBehaviour` pasa a ser `WasmBehaviour` y es necesario declarar la clase como `partial`, ya que el CCK genera la otra parte de la clase durante la compilación.

Código fuente en [`examples/ports/Snippets/SpinningCube.cs`](/assets/examples/ports/Snippets/SpinningCube.cs).

## 2. Ajustes del jugador [#2-player-settings]

Este ejemplo ya se puede adaptar casi directamente. Los scripts de mundo de VRChat ajustan el movimiento mediante `SetJumpImpulse`, `SetWalkSpeed`, `SetRunSpeed` y `SetGravityStrength` de `VRCPlayerApi`. CVR expone el controlador del personaje local como `LocalPlayer.CharacterController`, con los métodos `SetJumpImpulse`, `SetMaxWalkSpeed` y `SetOverrideGravity`, aunque carece de un método independiente para ajustar la velocidad de carrera. La adaptación también restablece el controlador en `OnDestroy`. Como referencia, estas son las llamadas de UdonSharp.

```csharp
playerApi.SetJumpImpulse(jumpImpulse);
playerApi.SetWalkSpeed(walkSpeed);
playerApi.SetRunSpeed(runSpeed);
playerApi.SetGravityStrength(gravityStrengh);
```

El equivalente más cercano en CVR WASM es el siguiente.

```csharp
void Start()
{
    LocalPlayer.CharacterController.SetJumpImpulse(jumpImpulse);
    LocalPlayer.CharacterController.SetMaxWalkSpeed(walkSpeed);

    // alignmentMode: 0 Auto, 1 Disabled, 2 Instantly, 3 Custom.
    LocalPlayer.CharacterController.SetOverrideGravity(Vector3.down * 9.81f * gravityStrength, 0, 0f);

    if (immobilize) LocalPlayer.CharacterController.SetImmobilized(true);
}
```

`SetOverrideGravity` recibe el modo de alineación como un `int`. El valor `0` corresponde a Auto, `1` a Disabled, `2` a Instantly y `3` a Custom. El último argumento es la velocidad de alineación que utiliza Custom. Estos ajustes del jugador funcionan en scripts de mundos y props. Al terminar la mecánica de juego, se llama a `LocalPlayer.CharacterController.Reset()` para que el jugador recupere su movimiento habitual.

Código fuente en [`examples/ports/Snippets/PlayerSettings.cs`](/assets/examples/ports/Snippets/PlayerSettings.cs).

## 3. Interacción [#3-interact]

Al hacer clic en un GameObject, este se desactiva. En UdonSharp se implementa así.

```csharp
public override void Interact()
{
    gameObject.SetActive(false);
}
```

En CVR WASM se usa el siguiente método.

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

CVR carece de un método `Interact()` que se pueda sobrescribir. En el CCK se añade un `CVRInteractable` al objeto, con una acción `OnInteractDown` y una operación `MethodCall` cuyo UnityEvent se conecta a `OnInteracted`. Este método debe ser `public` y llevar el atributo `[ExternallyVisible]`. En [Reconexión de eventos de Unity](../../unity-events-rewiring.md) se explica cómo llegan los eventos del Inspector a los métodos del script.

Código fuente en [`examples/ports/Snippets/ClickMe.cs`](/assets/examples/ports/Snippets/ClickMe.cs).

## 4. Teletransporte del jugador [#4-teleport-player]

Un clic teletransporta al jugador local a una transformación de destino. En UdonSharp se hace así.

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

En CVR WASM, la llamada correspondiente es la siguiente.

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

`Networking.LocalPlayer.TeleportTo(...)` pasa a ser `LocalPlayer.CharacterController.TeleportTo(...)`. CVR no tiene un argumento para la orientación al aparecer. Permite elegir si se interpola el movimiento, si se vuelve a ajustar al jugador al suelo y si se conserva la velocidad actual. El método se conecta a través de un `CVRInteractable`, igual que en el ejemplo de interacción.

Código fuente en [`examples/ports/Snippets/TeleportPlayer.cs`](/assets/examples/ports/Snippets/TeleportPlayer.cs).

## 5. Lista de jugadores [#5-get-players]

Este ejemplo enumera a todos los jugadores de la instancia. En UdonSharp se obtiene la lista así.

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[20];
VRCPlayerApi.GetPlayers(players);
foreach (VRCPlayerApi player in players) {
    if (player == null) continue;
    Debug.Log(player.displayName);
}
```

En CVR WASM se utiliza esta llamada.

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

Las diferencias entre las versiones son las siguientes.

| UdonSharp | CVR WASM |
| --- | --- |
| El código que realiza la llamada reserva un arreglo con espacio para el máximo de jugadores | `Player.GetAllPlayers()` devuelve un nuevo `Player[]` del tamaño exacto |
| Propiedad `.displayName` | Método `.GetUsername()` |
| Se omiten manualmente las entradas nulas | No hay entradas vacías, aunque comprobar si son nulas cuesta poco |

Para obtener todos los jugadores excepto el local, se usa `Player.GetRemotePlayers()`.

Código fuente en [`examples/ports/Snippets/GetPlayersExample.cs`](/assets/examples/ports/Snippets/GetPlayersExample.cs).

## 6. Comunicación entre comportamientos [#6-cross-behaviour-communication]

El ejemplo de Udon muestra cuatro operaciones habituales: leer un campo de otro comportamiento, llamar a uno de sus métodos, difundir un mensaje a todos y dirigirlo al propietario (en CVR, al jugador con autoridad que elija el script). En WASM, las dos primeras operaciones se resuelven directamente con C# y las de red siguen siendo explícitas.

| Udon | CVR WASM |
| --- | --- |
| `other.GetProgramVariable("publicBoolean")` / `.SetProgramVariable(...)` | `other.publicBoolean` (acceso directo al campo, ya que ambos comportamientos están en el mismo módulo WASM) |
| `SendCustomEvent("RunMethod")` / `other.SendCustomEvent(...)` | `RunMethod()` / `other.RunMethod()` |
| `SendCustomNetworkEvent(NetworkEventTarget.All, "X")` | `Networking.SendMessage(..., playerIds: null, SendType.Reliable, loopback: true)` + un byte de etiqueta |
| `SendCustomNetworkEvent(NetworkEventTarget.Owner, "X")` | `Networking.SendMessage(..., new short[] { owner.GetNetworkId() }, SendType.Reliable)` |

La adaptación reúne dos comportamientos (`CommsExample`, `AnotherExample`) en un archivo. Cada uno se suscribe a `Networking.OnReceiveMessage` y selecciona la operación según el byte de etiqueta inicial. `CommsExample.DoStuff()` difunde `MSG_NETWORK_EVENT_STUFF` y, al recibirlo, `NetworkEventStuff()` modifica `other.publicBoolean`, llama a `other.RunMethod()` y envía `MSG_DO_OWNER_STUFF` al jugador con autoridad. CVR no dispone de un propietario por objeto, y `Networking.GetInstanceOwner()` no devuelve un jugador real en la versión actual del juego. Por eso, `GetAuthority()` selecciona de `Player.GetAllPlayers()` al jugador con el ID de red más bajo, que es el mismo en todos los clientes ([Red](/wasm/networking#authority-patterns) explica este patrón).

La versión de WASM requiere necesariamente más código que la de Udon. Como el módulo no dispone de reflexión de forma predeterminada, el propio script asocia el byte de etiqueta de cada mensaje de red con un método en lugar de buscarlo por nombre. Los mensajes se construyen con `BufferWriter` y se leen con `BufferReader`.

Código fuente en [`examples/ports/Snippets/CommsExample.cs`](/assets/examples/ports/Snippets/CommsExample.cs).

## Pruebas de los ejemplos [#testing-the-snippets]

Cada fragmento es un script de mundo. Para probarlo, se añade a un GameObject en un mundo de pruebas, se conecta el `CVR Interactable` o se rellenan los campos que requiera y se usa Build & Test en la herramienta de compilación del CCK. Los ejemplos del cubo giratorio, los ajustes del jugador, la interacción y el teletransporte muestran sus efectos inmediatamente. El ejemplo de la lista de jugadores escribe en el registro del juego ([Registros del juego](/logs/)). Para comprobar la parte de red del ejemplo de comunicación entre comportamientos, hace falta un segundo cliente en la misma instancia, por lo que se debe subir el mundo.
