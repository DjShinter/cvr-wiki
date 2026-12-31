---
title: Adaptación de PlayerPicker
description: "PickingAvatarsUp de Reimajo (VRChat Udon), adaptado a ChilloutVR WASM: el jugador agarrado sigue a quien lo agarra mediante mensajes de red."
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/PlayerPicker/PlayerPicker.cs
sourceHash: "0154a080d394"
---

El script original permite levantar a otro jugador comprobando la distancia entre la mano y los huesos de ese jugador y teletransportando su origen en cada fotograma. En CVR WASM, cada cliente solo puede mover a su jugador local, por lo que la adaptación invierte la mecánica. Quien agarra al otro jugador difunde un mensaje para indicar que lo está sosteniendo, y el script del jugador agarrado lo acerca a quien lo sostiene desde el cliente receptor. Así se respeta el límite de seguridad y se conserva el efecto de levantar a otro jugador.

## Alcance de la adaptación [#what-ports-and-what-doesnt]

| Función | Disponibilidad en la adaptación |
| --- | --- |
| Búsqueda del jugador más cercano dentro de un radio | Sí, mediante `Player.GetRemotePlayers()` + `GetViewPoint().GetPointPosition()` |
| Desplazamiento del jugador agarrado | Sí, mediante un mensaje. El receptor mueve a su jugador local con `LocalPlayer.CharacterController.SetPosition()` |
| Lista de usuarios permitidos | Sí, con los ID de usuario separados por comas |
| Comprobación de la distancia entre la mano y los huesos | No, la API no expone los huesos de jugadores remotos. Se aproxima con el punto de vista |
| Simulación antigua de apoyo en el suelo | No, es innecesaria en CVR |
| Registro y envío reiterado de eventos | No se adapta |

## Estrategia de adaptación [#port-strategy]

La adaptación utiliza dos mensajes de red.

| Etiqueta | Datos del mensaje | Dirección | Efecto en el receptor |
| --- | --- | --- | --- |
| `MSG_HOLD` | ID de red del jugador agarrado | De quien agarra al jugador agarrado | El receptor establece `beingHeld = true` y empieza a mover a su jugador local |
| `MSG_RELEASE` | ID de red del jugador agarrado | De quien agarra al jugador agarrado | El receptor establece `beingHeld = false` y deja de mover a su jugador local |

En el cliente del jugador agarrado, `LateUpdate` mueve al jugador local hasta la posición del objeto `PlayerPicker` en cada fotograma (pone la velocidad a cero y llama a `SetPosition` y `SignalDiscontinuity`). Como solo ese cliente realiza el desplazamiento, no hace falta ejercer autoridad sobre otro cliente.

## Control del movimiento en el cliente receptor [#why-the-inversion-matters]

El original mueve al jugador agarrado desde el cliente de quien lo sostiene, pero en CVR `LocalPlayer.CharacterController` solo mueve al jugador local del cliente que realiza la llamada. Cualquier mecánica en la que un jugador desplace a otro requiere la misma inversión. La página [Red](../../networking.md) explica en detalle el modelo de mensajes.

## Configuración [#wiring]

1. Añadir `PlayerPicker` a un objeto del mundo que se pueda sostener, como un `CVR Pickup Object` con un `CVR Object Sync`. El jugador agarrado se desplaza hasta la posición de este objeto en su propio cliente en cada fotograma. Por eso, el objeto debe moverse en todos los clientes, algo que Object Sync se encarga de hacer mientras alguien lo sostiene.
2. Añadir un `CVR Interactable` al mismo objeto (o usar un `Button` de la interfaz) y conectar Method Call de una acción a `PlayerPicker.OnGrabClicked` y de otra a `OnReleaseClicked`, por ejemplo, en los activadores On Pickup Use Down y On Pickup Use Up. Mantener Broadcast Type en Local Not Networked para que solo se ejecuten en el cliente de quien agarra.
3. El receptor no necesita configuración adicional. El script de mundo se ejecuta en todos los clientes, por lo que la copia de `PlayerPicker` del jugador agarrado recibe el mensaje y mueve a su jugador local.
4. Dejar `whitelist` vacío para permitir el agarre a todos o rellenarlo con los ID de usuario separados por comas. La comprobación de la lista llama a `GetUserId()`, que devuelve un GUID compuesto por ceros si el usuario no ha concedido el permiso del mundo `AccessUserIdentity`. Se puede solicitar ese permiso una vez al inicio (véase [Permisos del mundo](../../world-permissions.md)) o dejar la lista vacía.

## Pruebas [#test-it]

PlayerPicker es un script de mundo y requiere dos jugadores. Para probarlo, se sube el mundo y se entra con dos clientes. Se sostiene el objeto `PlayerPicker` a una distancia de la cabeza del otro jugador que no supere `Grab Radius` (1 m de forma predeterminada) y se pulsa el botón de agarre. La distancia se mide desde el objeto, no desde el jugador que lo lleva. En el otro cliente, el jugador se desplaza hasta el objeto en cada fotograma, de modo que lo sigue mientras alguien lo lleva. Al pulsar el botón de liberación, deja de seguirlo. Si se ha rellenado `whitelist`, se comprueba que un jugador ajeno a la lista no pueda levantar a nadie.

## Código fuente [#source]

El script completo está en [`examples/ports/PlayerPicker/PlayerPicker.cs`](/assets/examples/ports/PlayerPicker/PlayerPicker.cs).
