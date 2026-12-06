---
title: Adaptación de HnFClimbing
description: Adaptación a CVR WASM de HnFClimbing, de HeroesNFools (VRChat Udon), que permite escalar paredes con los ejes de agarre de CVRInput y el punto de vista de la cabeza.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/HnFClimbing/HnFClimbing.cs
sourceHash: "ee74c00ee0ac"
---

En VR, HnFClimbing permite escalar paredes al detectar el agarre en el mando y anclar el movimiento del jugador a la mano con la que inició el agarre. Aunque CVR WASM ofrece los ejes de agarre (`CVRInput.GripLeft`, `CVRInput.GripRight`), no expone las transformaciones de las manos. Por eso la adaptación toma como referencia el punto de vista de la cabeza (`Player.GetViewPoint()`) y desplaza al jugador mediante `LocalPlayer.CharacterController`. La posibilidad de agarrar a otro jugador queda fuera de la adaptación porque requiere acceso a los huesos de jugadores remotos.

## Funciones de la adaptación [#what-ports-and-what-doesnt]

| Función | Resultado de la adaptación |
| --- | --- |
| Detección del agarre | Disponible mediante `CVRInput.GripLeft` y `GripRight` |
| Detección del volumen de activación de la pared | Disponible mediante `OnPlayerTriggerEnter` y `OnPlayerTriggerExit` |
| Movimiento del jugador durante el agarre | Parcial. El punto de vista de la cabeza sirve de referencia en lugar de la mano, y `LocalPlayer.CharacterController.SetPosition` desplaza al jugador. |
| Barra de resistencia y recuperación | Disponible. Solo requiere cálculos numéricos. |
| HUD anclado a la mano | Parcial. Como no están disponibles las transformaciones de las manos, el HUD se ancla a la cabeza. |
| Sincronización de la escala del jugador | Parcial. CVR carece de un evento de cambio de escala del avatar. |
| Agarre de otros jugadores por los huesos | No disponible porque el script no tiene acceso a los huesos de jugadores remotos. |
| Ajuste de la altura de salto | Se puede implementar con `LocalPlayer.CharacterController.SetJumpImpulse`, aunque queda fuera de la adaptación. |

## Estrategia de adaptación [#port-strategy]

El comportamiento de la pared recibe `OnPlayerTriggerEnter(Player player)` cada vez que un jugador entra en su volumen de activación. El script solo tiene en cuenta al jugador local (`LocalPlayer.PlayerObject`) y registra en `insideTrigger` si se encuentra dentro. En `Update`, mientras `insideTrigger` esté activo y un eje de agarre supere el umbral, el script mide la posición del punto de vista de la cabeza con respecto a `LocalPlayer.CharacterController.GetPosition()`. Luego desplaza al jugador la misma distancia que haya variado esa posición relativa, pero en sentido contrario. Al tomar la posición del jugador como referencia, el propio movimiento que aplica el script queda fuera del cálculo.

En cada fotograma en que se mantiene el agarre, el script pone la velocidad a cero para que la gravedad no separe al jugador de la pared y, a continuación, llama a `LocalPlayer.CharacterController.SetPosition(..., false)` y a `SignalDiscontinuity()`. La resistencia se va consumiendo mientras dura el agarre y se recupera cuando el jugador no está agarrado.

En cada `LateUpdate`, el HUD (`HnFStaminaBar`) se ancla a la cabeza mediante la suma de `view.GetPointPosition()` y `view.GetPointRotation() * headOffset`. La opción original `renderOnLeftHand` se omite porque el script carece de una transformación de la mano a la que anclar el HUD.

## Configuración [#wiring]

1. Colocar en la pared escalable un colisionador con `IsTrigger = true` y añadirle `HnFClimbing`.
2. Crear un objeto raíz independiente para el HUD con `HnFStaminaBar`. Asignar a `currentStaminaOutput` y `maxStaminaOutput` los componentes `Text` en el espacio del mundo y, si está disponible, asignar el Animator a `staminaGraphicAnimator`. Después, arrastrar el componente del HUD al campo `HnFClimbing.staminaBar`.
3. Ajustar `GripThreshold` (0,75 es un buen punto de partida), `MaxStamina` (segundos que se puede mantener el agarre) y `StaminaRecoveryRate`.

## Código fuente [#source]

El código de la adaptación se reparte entre [`examples/ports/HnFClimbing/HnFClimbing.cs`](/assets/examples/ports/HnFClimbing/HnFClimbing.cs) y [`examples/ports/HnFClimbing/HnFStaminaBar.cs`](/assets/examples/ports/HnFClimbing/HnFStaminaBar.cs).
