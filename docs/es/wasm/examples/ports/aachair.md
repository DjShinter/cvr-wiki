---
title: Adaptación de AAChair
description: Adaptación a CVR WASM de AAChair, de Kamishiro (VRChat Udon), que sustituye las estaciones por asientos del CCK y el ajuste mediante huesos por un ajuste según la altura del avatar.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/AAChair/AutoAdjustSeat.cs
sourceHash: "07814f6ae411"
---

AAChair es una silla de VRChat que ajusta automáticamente la altura del asiento a la del avatar a partir de las posiciones de los huesos del pie, la parte inferior de la pierna y el muslo. CVR WASM carece de una API de estaciones y de acceso a los huesos de jugadores remotos. Por eso, la adaptación sustituye la estación por una acción Sit At Position de CVR Interactable cuyos eventos de asiento llaman al script, y los cálculos con los huesos por un desplazamiento lineal basado en la altura del jugador local, que devuelve `Player.GetCurrentHeight()`.

## Funcionamiento del original [#what-the-original-does]

1. El jugador hace clic en la silla e `Interact()` activa `UseAttachedStation()`.
2. `OnStationEntered` adquiere la propiedad, difunde la orden "disable collider" y activa un parámetro booleano del `Animator`.
3. En cada `LateUpdate` mientras el jugador permanece sentado, el script calcula el valor mínimo de `y` entre cuatro huesos de la parte inferior de la pierna y el mínimo de `z` entre cuatro huesos del pie. Con esos valores calcula el desplazamiento de la posición del asiento y establece el punto de entrada de la estación.
4. `[UdonSynced]` transmite el desplazamiento a los clientes remotos para que todos vean la misma posición del asiento.

## Estrategia de adaptación [#port-strategy]

| Original | Adaptación |
| --- | --- |
| `VRCStation` + `UseAttachedStation()` | Acción Sit At Position de CVR Interactable, On Enter Seat / On Exit Seat → `OnSitClicked()` / `OnStandClicked()` |
| `GetBonePosition(HumanBodyBones.*)` | `Player.GetCurrentHeight()` (solo un valor escalar) |
| Ajuste por hueso | Lineal: `delta.y = (h − referenceHeight) * verticalGain` |
| `[UdonSynced]` + `RequestSerialization` | `BufferWriter` / `BufferReader` + `Networking.SendMessage(..., Reliable)` |
| `OnPlayerJoined` → nueva sincronización | Mismo nombre de evento en WASM (método normal) |

## Configuración [#wiring]

1. Añadir `AutoAdjustSeat` a la raíz de la silla.
2. Añadir un colisionador y un `CVR Interactable` a la silla. Configurar un activador On Interact Down con una acción Sit At Position, asignar el objeto hijo `enterPoint` a Sitting Location de la acción y conectar el evento On Enter Seat a `AutoAdjustSeat.OnSitClicked` y On Exit Seat a `OnStandClicked`. El asiento sigue la posición de Sitting Location, por lo que el jugador sentado se mueve cuando el script desplaza `enterPoint`. Ambos eventos solo se ejecutan en el cliente del jugador que se sienta o se levanta, de modo que ese cliente calcula el desplazamiento y lo difunde.
3. Asignar el `Animator` y la transformación `enterPoint` (el objeto hijo asignado a Sitting Location).
4. Fijar `referenceHeight` en la altura considerada ideal para un avatar sentado. `verticalGain` controla cuánto baja el asiento con los avatares de menor estatura.

## Pruebas [#test-it]

La silla utiliza un script de mundo. Para probarla se sube el mundo y se entra con dos clientes, porque la posición del asiento se envía a todos los jugadores.

1. Sentarse en la silla desde el primer cliente. El asiento sube o baja en función de la altura del avatar y el segundo cliente ve la misma posición del asiento.
2. Levantarse. El asiento vuelve a su posición de reposo en ambos clientes.
3. Entrar con otro cliente mientras alguien está sentado. El nuevo cliente recibe del jugador con autoridad la posición actual del asiento.

## Código fuente [#source]

El script es [`examples/ports/AAChair/AutoAdjustSeat.cs`](/assets/examples/ports/AAChair/AutoAdjustSeat.cs). En él, el jugador con autoridad vuelve a difundir el estado actual del asiento en `OnPlayerJoined` para sincronizar a quienes entran más tarde. `Networking.GetInstanceOwner()` no devuelve ningún jugador real en la versión actual del juego, por lo que cada cliente elige por su cuenta al jugador con autoridad, el que tiene el ID de red más bajo de `Player.GetAllPlayers()`. Todos los clientes eligen al mismo jugador.
