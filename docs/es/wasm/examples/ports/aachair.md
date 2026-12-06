---
title: Adaptación de AAChair
description: Adaptación a CVR WASM de AAChair, de Kamishiro (VRChat Udon), que sustituye las estaciones por asientos del CCK y ajusta su posición según la altura del avatar.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/AAChair/AutoAdjustSeat.cs
sourceHash: "292ecea62430"
---

AAChair es una silla de VRChat que ajusta la altura del asiento al avatar a partir de las posiciones de los huesos del pie, la parte inferior de la pierna y el muslo. Como CVR WASM carece de una API de estaciones y no permite consultar los huesos de jugadores remotos, la adaptación usa un `CVRSeat` del CCK conectado mediante sus UnityEvents. El ajuste se calcula como un desplazamiento lineal a partir de la altura que devuelve `Player.GetCurrentHeight()` para el jugador local.

## Funcionamiento del original [#what-the-original-does]

1. Cuando el jugador hace clic en la silla, `Interact()` llama a `UseAttachedStation()`.
2. Al sentarse el jugador, `OnStationEntered` toma la propiedad, difunde la orden de desactivar el colisionador y activa un parámetro booleano del `Animator`.
3. En cada `LateUpdate` mientras el jugador permanece sentado, el script toma el menor valor de `y` entre cuatro huesos de la parte inferior de la pierna y el menor valor de `z` entre cuatro huesos del pie. A partir de ambos mínimos calcula cuánto debe desplazar el asiento y fija el punto de entrada de la estación.
4. `[UdonSynced]` sincroniza ese desplazamiento con los clientes remotos para que todos vean el asiento en la misma posición.

## Estrategia de adaptación [#port-strategy]

| Original | Adaptación |
| --- | --- |
| `VRCStation` + `UseAttachedStation()` | `CVRSeat` del CCK, con `onEnterSeat` y `onExitSeat` conectados a `OnSitClicked()` y `OnStandClicked()` |
| `GetBonePosition(HumanBodyBones.*)` | `Player.GetCurrentHeight()` devuelve un valor escalar |
| Ajuste según la posición de los huesos | Desplazamiento lineal mediante `delta.y = (h − referenceHeight) * verticalGain` |
| `[UdonSynced]` + `RequestSerialization` | `BufferWriter` / `BufferReader` + `Networking.SendMessage(..., Reliable)` |
| Nueva sincronización en `OnPlayerJoined` | WASM conserva el nombre del evento, que se maneja con un método normal |

## Configuración [#wiring]

1. Añadir `AutoAdjustSeat` al objeto raíz de la silla.
2. Añadir un `CVRSeat` del CCK al mismo GameObject y conectar el UnityEvent **On Enter Seat** a `AutoAdjustSeat.OnSitClicked` y **On Exit Seat** a `OnStandClicked`. Como `CVRSeat` solo invoca esos eventos en el cliente del jugador que se sienta o se levanta, es ese cliente el que calcula y difunde el desplazamiento.
3. Asignar el `Animator` y la transformación `enterPoint` del objeto hijo que sirve de anclaje al asiento.
4. Fijar `referenceHeight` en la altura considerada ideal para un avatar sentado. El valor de `verticalGain` determina cuánto desciende el asiento con avatares más bajos.

## Código fuente [#source]

En [`examples/ports/AAChair/AutoAdjustSeat.cs`](/assets/examples/ports/AAChair/AutoAdjustSeat.cs), el cliente con autoridad vuelve a difundir el estado del asiento en `OnPlayerJoined` para que quienes entren más tarde lo vean en la misma posición. Como `Networking.GetInstanceOwner()` no devuelve ningún jugador real en la versión actual del juego, cada cliente determina por su cuenta quién tiene la autoridad. Todos obtienen de `Player.GetAllPlayers()` al mismo jugador, el que tiene el ID de red más bajo.
