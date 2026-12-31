---
title: Adaptación de HnFClimbing
description: Adaptación a CVR WASM de HnFClimbing, de HeroesNFools (VRChat Udon), que permite escalar con agarres manuales mediante los ejes de agarre de CVRInput y el punto de vista de la cabeza.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/HnFClimbing/HnFClimbing.cs
sourceHash: "6dd076a053da"
---

HnFClimbing permite a los jugadores en VR escalar paredes mediante el agarre. Detecta el agarre del mando y toma como referencia para el movimiento del jugador la mano con la que se inició. CVR WASM ofrece ejes de agarre (`CVRInput.GripLeft`, `CVRInput.GripRight`), pero no las transformaciones de las manos. La adaptación usa el punto de vista de la cabeza (`Player.GetViewPoint()`) en lugar de la mano y desplaza al jugador mediante `LocalPlayer.CharacterController`. Se omite la función que permite agarrar a otro jugador, porque requiere acceso a los huesos de jugadores remotos.

## Funciones de la adaptación [#what-ports-and-what-doesnt]

| Función | Resultado de la adaptación |
| --- | --- |
| Detección del agarre | Disponible: `CVRInput.GripLeft` / `GripRight` |
| Detección del volumen de activación de la pared | Disponible: `OnPlayerTriggerEnter` / `OnPlayerTriggerExit` |
| Movimiento del jugador durante el agarre | Parcial. Se usa el punto de vista de la cabeza en lugar de la mano y se desplaza al jugador con `LocalPlayer.CharacterController.SetPosition`. |
| Barra de resistencia y recuperación | Disponible. Solo requiere cálculos numéricos. |
| HUD anclado a la mano | Parcial. Se ancla a la cabeza porque no están disponibles las transformaciones de las manos. |
| Sincronización de la escala del jugador | Parcial. CVR carece de un evento de cambio de escala del avatar. |
| Agarre de otros jugadores por los huesos | No disponible. No hay acceso a los huesos de jugadores remotos. |
| Ajuste de la altura de salto | Posible mediante `LocalPlayer.CharacterController.SetJumpImpulse`, aunque no se incluye en la adaptación. |

## Estrategia de adaptación [#port-strategy]

`OnPlayerTriggerEnter(Player player)` se ejecuta en el comportamiento de la pared cuando cualquier jugador entra en el volumen de activación. El script filtra el evento para tener en cuenta únicamente al jugador local (`LocalPlayer.PlayerObject`) y registra su presencia en `insideTrigger`. En `Update`, mientras `insideTrigger` esté activo y un eje de agarre supere el umbral, mide la posición del punto de vista de la cabeza respecto a `LocalPlayer.CharacterController.GetPosition()` y desplaza al jugador en sentido opuesto al cambio de esa posición relativa. Al medir respecto al jugador, se excluye del cálculo el movimiento aplicado por el propio script.

En cada fotograma de agarre, el script pone la velocidad a cero para que la gravedad no arrastre al jugador hacia abajo y luego llama a `LocalPlayer.CharacterController.SetPosition(..., false)` y `SignalDiscontinuity()`. La resistencia disminuye durante el agarre y se recupera el resto del tiempo.

El HUD (`HnFStaminaBar`) se fija a la cabeza en cada `LateUpdate` mediante la suma de `view.GetPointPosition()` y `view.GetPointRotation() * headOffset`. La opción `renderOnLeftHand` del original se omite porque no se dispone de una transformación de la mano a la que fijarlo.

## Configuración [#wiring]

1. Colocar un colisionador con `IsTrigger = true` en la pared escalable y añadirle `HnFClimbing`.
2. Crear una raíz independiente para el HUD con `HnFStaminaBar`. Asignar `currentStaminaOutput` y `maxStaminaOutput` (componentes `Text` en el espacio del mundo) y, si se dispone de un Animator para el indicador, asignarlo a `staminaGraphicAnimator`. A continuación, arrastrar el componente a `HnFClimbing.staminaBar`.
3. Ajustar `GripThreshold` (0,75 es un buen valor inicial), `MaxStamina` (segundos de agarre continuo) y `StaminaRecoveryRate`.

## Pruebas [#test-it]

El script de escalada está diseñado para mundos. Para probarlo, se usa Build & Test en el panel de compilación del CCK y se entra en VR. Al entrar en el volumen de activación de la pared, mantener el agarre por encima del umbral y mover la cabeza hacia abajo, el jugador sube por la pared. La barra de resistencia se vacía mientras se mantiene el agarre y se rellena al soltarlo. Cuando se agota la resistencia, el jugador cae.

## Código fuente [#source]

La adaptación consta de [`examples/ports/HnFClimbing/HnFClimbing.cs`](/assets/examples/ports/HnFClimbing/HnFClimbing.cs) y [`examples/ports/HnFClimbing/HnFStaminaBar.cs`](/assets/examples/ports/HnFClimbing/HnFStaminaBar.cs).
