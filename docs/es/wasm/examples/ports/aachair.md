---
title: Adaptación de AAChair
description: Adaptación de AAChair de Kamishiro (VRChat Udon) a CVR WASM. Usa asientos del CCK y ajusta su posición según la altura del avatar.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/AAChair/AutoAdjustSeat.cs
sourceHash: "292ecea62430"
---

AAChair es una silla de VRChat que ajusta la altura del asiento al avatar a partir de las posiciones de los huesos del pie, de la parte inferior de la pierna y del muslo. CVR WASM carece de una API de estaciones y no da acceso a los huesos de jugadores remotos. La adaptación usa el componente `CVRSeat` del CCK y se conecta a sus UnityEvents. Calcula un desplazamiento lineal a partir de la altura del jugador local, que obtiene con `Player.GetCurrentHeight()`.

## Qué hace el original

1. El jugador pulsa la silla y `Interact()` activa `UseAttachedStation()`.
2. `OnStationEntered` toma la propiedad, difunde la orden de desactivar el colisionador y activa un parámetro booleano del `Animator`.
3. Mientras el jugador está sentado, en cada `LateUpdate` el script calcula el menor valor de `y` entre cuatro huesos de la parte inferior de la pierna y el menor valor de `z` entre cuatro huesos del pie. Con esos valores calcula el desplazamiento del asiento y ajusta el punto de entrada de la estación.
4. `[UdonSynced]` envía el desplazamiento a los clientes remotos para que todos vean la misma posición del asiento.

## Estrategia de adaptación

| Original | Adaptación |
| --- | --- |
| `VRCStation` + `UseAttachedStation()` | `CVRSeat` del CCK, `onEnterSeat` / `onExitSeat` → `OnSitClicked()` / `OnStandClicked()` |
| `GetBonePosition(HumanBodyBones.*)` | `Player.GetCurrentHeight()` (solo un valor escalar) |
| Ajuste a partir de los huesos | Ajuste lineal con `delta.y = (h − referenceHeight) * verticalGain` |
| `[UdonSynced]` + `RequestSerialization` | `BufferWriter` / `BufferReader` + `Networking.SendMessage(..., Reliable)` |
| `OnPlayerJoined` vuelve a sincronizar el estado | El evento tiene el mismo nombre en WASM y se implementa como un método normal |

## Configuración

1. Coloca `AutoAdjustSeat` en la raíz de la silla.
2. Agrega un `CVRSeat` del CCK al mismo GameObject. Conecta el evento **On Enter Seat** a `AutoAdjustSeat.OnSitClicked` y **On Exit Seat** a `OnStandClicked`. `CVRSeat` solo invoca estos eventos en el cliente del jugador que se sienta o se levanta. Ese cliente calcula el desplazamiento y lo difunde.
3. Asigna el `Animator` y la transformación `enterPoint` (el objeto hijo que sirve de anclaje para el asiento).
4. Pon en `referenceHeight` la altura de referencia de un avatar sentado. `verticalGain` controla cuánto baja el asiento para avatares más bajos.

## Código fuente

El script está en [`examples/ports/AAChair/AutoAdjustSeat.cs`](/assets/examples/ports/AAChair/AutoAdjustSeat.cs). En `OnPlayerJoined`, el jugador con autoridad vuelve a difundir el estado actual del asiento para que quienes entren más tarde vean el mismo estado. En la versión actual del juego, `Networking.GetInstanceOwner()` no devuelve ningún jugador real, así que cada cliente elige por su cuenta al jugador con el ID de red más bajo de `Player.GetAllPlayers()`. Todos llegan al mismo resultado.
