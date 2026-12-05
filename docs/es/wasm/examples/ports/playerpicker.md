---
title: Adaptación de PlayerPicker
description: Adaptación de PickingAvatarsUp de Reimajo (VRChat Udon) a CVR WASM. Mediante mensajes de red, el jugador agarrado se mueve por su cuenta para seguir a quien lo agarra.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/PlayerPicker/PlayerPicker.cs
sourceHash: "d088020e9d6e"
---

El original permite levantar a otro jugador. Comprueba la distancia entre la mano y los huesos de ese jugador y teletransporta su punto de origen en cada fotograma. En CVR WASM, cada cliente solo puede mover a su jugador local, así que la adaptación invierte la mecánica. Quien agarra difunde un mensaje para avisar al otro jugador. En el cliente de quien lo recibe, su propio script lo mueve hacia quien lo agarró. Así se respeta el límite de seguridad y se mantiene el efecto de levantar al otro jugador.

## Qué se puede adaptar

| Función | ¿Se puede adaptar? |
| --- | --- |
| Buscar al jugador más cercano dentro de un radio | Sí, con `Player.GetRemotePlayers()` + `GetViewPoint().GetPointPosition()` |
| Mover al jugador agarrado | Sí, mediante un mensaje. Quien lo recibe se mueve con `LocalPlayer.CharacterController.SetPosition()` |
| Lista de usuarios permitidos | Sí, con una lista de ID de usuario separados por comas |
| Comprobar la distancia de la mano a los huesos | No. La API no expone los huesos de los jugadores remotos, así que se usa el punto de vista como aproximación |
| Simular el apoyo en el suelo como en el original | No hace falta en CVR |
| Registro y envío masivo de eventos | Quedaron fuera de la adaptación |

## Estrategia de adaptación

La adaptación usa dos mensajes de red.

| Etiqueta | Datos del mensaje | Dirección | Efecto en quien lo recibe |
| --- | --- | --- | --- |
| `MSG_HOLD` | ID de red del jugador agarrado | De quien agarra al jugador agarrado | El jugador establece `beingHeld = true` y su cliente empieza a moverlo |
| `MSG_RELEASE` | ID de red del jugador agarrado | De quien agarra al jugador agarrado | El jugador establece `beingHeld = false` y su cliente deja de moverlo |

En el cliente del jugador agarrado, `LateUpdate` mueve al jugador local a la posición de la transformación de quien lo agarra en cada fotograma. Primero pone la velocidad a cero y luego llama a `SetPosition` y `SignalDiscontinuity`. Todo ocurre en el cliente que recibe el mensaje, con la autoridad que ya tiene sobre su propio jugador.

## Por qué invertir la mecánica

En el original, el cliente de quien agarra mueve al jugador agarrado. En CVR, `LocalPlayer.CharacterController` solo mueve al jugador del cliente que ejecuta la llamada. Invierte de la misma forma cualquier mecánica en la que un jugador deba mover a otro. En [Red](../../networking.md) se explica cómo funciona el sistema de mensajes.

## Configuración

1. Agrega `PlayerPicker` a un volumen de activación para el agarre o a la raíz de un objeto generable que se pueda sostener con la mano.
2. Conecta un botón del CCK, o el volumen de activación, a `OnGrabClicked()` y `OnReleaseClicked()`.
3. El script de mundo se ejecuta en todos los clientes. La copia de `PlayerPicker` del jugador agarrado recibe el mensaje y mueve a ese jugador sin configuración adicional.
4. Deja `whitelist` vacío para permitir a todos los usuarios o introduce los ID de usuario separados por comas. Para comprobar la lista, el script llama a `GetUserId()`. Si el usuario no ha concedido el permiso de mundo `AccessUserIdentity`, la llamada devuelve un GUID compuesto solo por ceros. Solicita el permiso una vez al iniciar el script (consulta [Permisos del mundo](../../world-permissions.md)) o deja la lista vacía.

## Código fuente

El script completo está en [`examples/ports/PlayerPicker/PlayerPicker.cs`](/assets/examples/ports/PlayerPicker/PlayerPicker.cs).
