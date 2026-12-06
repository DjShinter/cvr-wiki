---
title: Adaptación de PlayerPicker
description: Adaptación de PickingAvatarsUp de Reimajo (VRChat Udon) a CVR WASM. Los mensajes de red permiten que el jugador agarrado siga a quien lo sostiene moviéndose desde su propio cliente.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/PlayerPicker/PlayerPicker.cs
sourceHash: "d088020e9d6e"
---

Para levantar a otro jugador, el original comprueba la distancia entre la mano y los huesos de ese jugador y teletransporta su punto de origen en cada fotograma. Como en CVR WASM cada cliente solo puede mover a su jugador local, la adaptación invierte la mecánica. Quien agarra a otro jugador difunde un mensaje que indica el agarre, y el script del jugador agarrado lo mueve hacia quien lo sostiene desde el cliente que recibió el mensaje. Así se conserva el efecto de levantar al otro jugador dentro de los límites de seguridad de CVR WASM.

## Alcance de la adaptación [#what-ports-and-what-doesnt]

| Función | Disponibilidad en la adaptación |
| --- | --- |
| Búsqueda del jugador más cercano dentro de un radio | Sí, con `Player.GetRemotePlayers()` + `GetViewPoint().GetPointPosition()` |
| Desplazamiento del jugador agarrado | Sí, mediante un mensaje que hace que el cliente receptor mueva a su jugador local con `LocalPlayer.CharacterController.SetPosition()` |
| Lista de usuarios permitidos | Sí, con los ID de usuario separados por comas |
| Comprobación de la distancia entre la mano y los huesos | No. Como la API no expone los huesos de los jugadores remotos, se toma el punto de vista como aproximación |
| Simulación de apoyo en el suelo del original | No es necesaria en CVR |
| Registro y envío reiterado de eventos | Fuera de la adaptación |

## Estrategia de adaptación [#port-strategy]

Dos mensajes de red indican cuándo se agarra y cuándo se suelta al jugador.

| Etiqueta | Datos del mensaje | Dirección | Efecto en el receptor |
| --- | --- | --- | --- |
| `MSG_HOLD` | ID de red del jugador agarrado | De quien agarra al jugador agarrado | El script receptor establece `beingHeld = true` y empieza a mover al jugador local |
| `MSG_RELEASE` | ID de red del jugador agarrado | De quien agarra al jugador agarrado | El script receptor establece `beingHeld = false` y deja de mover al jugador local |

En el cliente del jugador agarrado, `LateUpdate` lo desplaza en cada fotograma hasta la posición que indica la transformación de quien lo sostiene. Para hacerlo, pone la velocidad a cero y luego llama a `SetPosition` y `SignalDiscontinuity`. Solo el cliente receptor realiza el desplazamiento, sin ejercer autoridad sobre otro cliente.

## Control del movimiento en el cliente receptor [#why-the-inversion-matters]

En el original, el desplazamiento se controla desde el cliente de quien agarra, mientras que en CVR `LocalPlayer.CharacterController` solo mueve al jugador local del cliente que hace la llamada. Cualquier mecánica en la que un jugador deba mover a otro requiere la misma inversión. En [Red](../../networking.md) se describe en detalle el modelo de mensajes.

## Configuración [#wiring]

1. Añadir `PlayerPicker` a un volumen de activación para el agarre o a la raíz de un prop que se pueda sostener con la mano.
2. Conectar un botón del CCK, o el volumen de activación, a `OnGrabClicked()` y `OnReleaseClicked()`.
3. El cliente receptor funciona sin configuración adicional. Como el script de mundo se ejecuta en todos los clientes, la copia de `PlayerPicker` del jugador agarrado recibe el mensaje y mueve a su jugador local.
4. Dejar `whitelist` vacío para permitir el agarre a todos los usuarios o indicar los ID de los usuarios permitidos, separados por comas. Para comprobar la lista, el script llama a `GetUserId()`, que devuelve un GUID compuesto solo por ceros si el usuario no ha concedido el permiso del mundo `AccessUserIdentity`. Para usar la lista, se solicita ese permiso una vez al inicio, según se explica en [Permisos del mundo](../../world-permissions.md). Si no se solicita, la lista se deja vacía.

## Código fuente [#source]

El script completo se encuentra en [`examples/ports/PlayerPicker/PlayerPicker.cs`](/assets/examples/ports/PlayerPicker/PlayerPicker.cs).
