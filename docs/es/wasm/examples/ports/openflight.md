---
title: Adaptación de OpenFlight
description: Adaptación a CVR WASM de OpenFlight, de Mattshark89 (VRChat Udon), que conserva la lógica de los modos de vuelo y prescinde del modelo de batido de alas basado en la velocidad de las manos.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/OpenFlight/OpenFlight.cs
sourceHash: "fce75bdfb1be"
---

En OpenFlight, el script detecta el batido de alas a partir de los cambios de posición de las manos y genera sustentación mediante un impulso hacia arriba proporcional a la rapidez con que se mueven. Como CVR WASM no expone a los scripts las transformaciones de las manos, la adaptación prescinde de ese modelo de vuelo. Se conserva la lógica que determina quién puede volar y cuándo, incluidos la máquina de estados `FlightMode`, la comprobación de la lista de avatares permitidos y los puntos de extensión `CanFly` y `CannotFly`. En lugar del batido de alas, se incorpora `SimpleHoverFlight`, que se controla con los ejes de `CVRInput`.

## Funciones de la adaptación [#what-ports-and-what-doesnt]

| Elemento | Resultado de la adaptación | Notas |
| --- | --- | --- |
| Enumeración `FlightMode` y máquina de estados | Disponible | Sin cambios respecto del original. |
| Lista de avatares permitidos de `AvatarDetection` | Disponible | La comprobación se hace con `Player.GetWornAvatar().GetContentId()` en lugar del ID de avatar de VRChat. |
| Activación y desactivación de un GameObject hijo con `SwitchFlight(bool)` | Disponible | Se conserva el mismo mecanismo basado en `SetActive(bool)`. |
| Sustentación por batido de alas de `WingFlightPlusGlide` | No disponible | Depende de la velocidad de las manos, un dato que CVR WASM no ofrece. |
| Vuelo exclusivo de VR | Parcial | Como no hay una llamada directa a `IsUserInVR()`, se puede recurrir a `LocalPlayer.GetPlaySpaceOffset()` como comprobación aproximada. En modo escritorio, siempre devuelve `Vector3.zero`. En VR devuelve un desplazamiento del espacio de juego distinto de cero, salvo si el jugador está justo en el centro del área de seguimiento. En ese caso, devuelve cero hasta que se mueve. |
| Descarga de la lista de avatares permitidos en JSON durante la ejecución | No incluida | Los permisos del mundo incluyen una opción para HTTP (`HttpApiAllowed`). La implementación de la descarga queda a cargo del autor. |

## Estrategia de adaptación [#port-strategy]

El paquete original incluye tres scripts necesarios durante la ejecución (`OpenFlight.cs`, `AvatarDetection.cs`, `WingFlightPlusGlide.cs`), además de varios scripts auxiliares de interfaz, integración y registro. La adaptación consta de tres scripts. `OpenFlight` conserva la estructura de la máquina de estados y sus conexiones, y `AvatarDetection` mantiene el método público `ReevaluateFlight()`, con la lista de avatares permitidos configurada en el Inspector como un `string[]` estático. `SimpleHoverFlight` sustituye a `WingFlightPlusGlide`. Para mover al jugador, lee `CVRInput.Movement` y los botones `Jump` y `Sprint`, orienta la velocidad según `LocalPlayer.CharacterController.GetRotation()` y la aplica con `LocalPlayer.CharacterController.SetVelocity()`.

El resto (`PoolController`, `PlayerInfoStore`, el conjunto de scripts de la interfaz y la integración con `CyanPlayerObjectPool`) queda fuera de la adaptación, ya que sirve para sincronizar las reservas de objetos de jugador de VRChat y carece de equivalente directo en CVR.

## Configuración [#wiring]

1. Añadir `OpenFlight` a un objeto raíz vacío cuya escala en el espacio del mundo sea 1.
2. Añadir `SimpleHoverFlight` a un GameObject hijo y asignar ese objeto a `OpenFlight.wingedFlight`.
3. Añadir `AvatarDetection` a otro GameObject, asignar el componente a `OpenFlight.avatarDetection` y rellenar `flightWhitelist` con los ID de contenido de los avatares.
4. Llamar a `avatarDetection.ReevaluateFlight()` cuando el jugador cambie de avatar. Como los scripts no reciben un evento de cambio de avatar, la llamada se puede hacer desde un botón, un temporizador o `OnPlayerRespawned`.

## Código fuente [#source]

La adaptación incluye [`examples/ports/OpenFlight/OpenFlight.cs`](/assets/examples/ports/OpenFlight/OpenFlight.cs), [`examples/ports/OpenFlight/AvatarDetection.cs`](/assets/examples/ports/OpenFlight/AvatarDetection.cs) y [`examples/ports/OpenFlight/SimpleHoverFlight.cs`](/assets/examples/ports/OpenFlight/SimpleHoverFlight.cs).
