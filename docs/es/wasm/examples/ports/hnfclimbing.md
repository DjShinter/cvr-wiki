---
title: Adaptación de HnFClimbing
description: Adaptación de HnFClimbing de HeroesNFools (VRChat Udon) a CVR WASM que permite escalar con los ejes de agarre de CVRInput y el punto de vista de la cabeza.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/HnFClimbing/HnFClimbing.cs
sourceHash: "ee74c00ee0ac"
---

HnFClimbing permite a los jugadores de VR escalar paredes agarrándose a ellas. Detecta el agarre del mando de VR y ancla el movimiento del jugador a la mano con la que inició el agarre. CVR WASM expone los ejes de agarre (`CVRInput.GripLeft`, `CVRInput.GripRight`), pero no las transformaciones de las manos. La adaptación usa el punto de vista de la cabeza (`Player.GetViewPoint()`) como referencia en lugar de la mano y mueve al jugador mediante `LocalPlayer.CharacterController`. Se omite la posibilidad de agarrar a otro jugador porque requiere acceso a los huesos de jugadores remotos.

## Qué se conserva en la adaptación

| Función | Compatibilidad |
| --- | --- |
| Detección del agarre | Sí, con `CVRInput.GripLeft` / `GripRight` |
| Detección del volumen de activación de la pared | Sí, con `OnPlayerTriggerEnter` / `OnPlayerTriggerExit` |
| Movimiento del jugador durante el agarre | Parcial. El punto de vista de la cabeza sustituye a la mano y el jugador se mueve con `LocalPlayer.CharacterController.SetPosition`. |
| Barra de resistencia y recuperación | Sí. Solo requiere cálculos numéricos. |
| HUD acoplado a la mano | Parcial. Se acopla a la cabeza porque las transformaciones de las manos no están disponibles. |
| Sincronización de la escala del jugador | Parcial. CVR no tiene un evento de cambio de escala del avatar. |
| Agarre de otros jugadores por los huesos | No hay acceso a los huesos de jugadores remotos. |
| Ajuste de la altura de salto | Es posible con `LocalPlayer.CharacterController.SetJumpImpulse`, aunque la adaptación no lo incluye. |

## Estrategia de adaptación

`OnPlayerTriggerEnter(Player player)` se dispara en el comportamiento de la pared cuando un jugador entra en su volumen de activación. El script solo tiene en cuenta al jugador local (`LocalPlayer.PlayerObject`) y registra si está dentro en `insideTrigger`. En `Update`, si `insideTrigger` está activo y un eje de agarre supera el umbral, el script mide la posición del punto de vista de la cabeza respecto de `LocalPlayer.CharacterController.GetPosition()`. Luego mueve al jugador en sentido contrario al cambio de ese desplazamiento y en la misma magnitud. Al medir respecto del jugador, el movimiento que aplica el propio script queda fuera del cálculo.

En cada fotograma en que hay agarre, el script pone la velocidad a cero para que la gravedad no despegue al jugador de la pared. Después llama a `LocalPlayer.CharacterController.SetPosition(..., false)` y a `SignalDiscontinuity()`. La resistencia disminuye mientras mantienes el agarre y se recupera cuando sueltas.

En cada `LateUpdate`, el HUD (`HnFStaminaBar`) se mantiene anclado a la cabeza usando `view.GetPointPosition()` + `view.GetPointRotation() * headOffset`. Se omite la opción original `renderOnLeftHand` porque el script no tiene acceso a la transformación de la mano.

## Configuración

1. Coloca un colisionador con `IsTrigger = true` en la pared escalable y agrégale `HnFClimbing`.
2. Crea una raíz aparte para el HUD con `HnFStaminaBar`. Asigna `currentStaminaOutput` y `maxStaminaOutput` (componentes `Text` en el espacio del mundo) y, si lo tienes, `staminaGraphicAnimator`. Luego arrastra el componente a `HnFClimbing.staminaBar`.
3. Ajusta `GripThreshold` (0,75 es un buen valor inicial), `MaxStamina` (segundos de agarre continuo) y `StaminaRecoveryRate`.

## Código fuente

La adaptación consta de [`examples/ports/HnFClimbing/HnFClimbing.cs`](/assets/examples/ports/HnFClimbing/HnFClimbing.cs) y [`examples/ports/HnFClimbing/HnFStaminaBar.cs`](/assets/examples/ports/HnFClimbing/HnFStaminaBar.cs).
