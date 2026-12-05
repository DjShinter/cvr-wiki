---
title: Adaptación de OpenFlight
description: Adaptación de OpenFlight de Mattshark89 (VRChat Udon) a CVR WASM. Conserva la lógica de los modos de vuelo y prescinde del batido de alas basado en la velocidad de las manos.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/OpenFlight/OpenFlight.cs
sourceHash: "fce75bdfb1be"
---

En OpenFlight, la sustentación se calcula a partir del cambio de posición de las manos. El script detecta un batido de alas y aplica un impulso hacia arriba proporcional a la rapidez de las manos. Los scripts de CVR WASM no tienen acceso a las transformaciones de las manos, así que no pueden reproducir ese modelo. La adaptación conserva la lógica que decide quién puede volar y cuándo (la máquina de estados `FlightMode`, la comprobación de la lista de avatares permitidos y los puntos de extensión `CanFly` y `CannotFly`). Como sustituto del vuelo por batido de alas, incorpora `SimpleHoverFlight`, que se controla con los ejes de `CVRInput`.

## Qué se conserva en la adaptación

| Parte | Compatibilidad | Notas |
| --- | --- | --- |
| Enumeración `FlightMode` y máquina de estados | Sí | Sin cambios |
| Lista de avatares permitidos de `AvatarDetection` | Sí | Usa `Player.GetWornAvatar().GetContentId()` en lugar del ID de avatar de VRChat. |
| Activación y desactivación de un GameObject hijo con `SwitchFlight(bool)` | Sí | Usa el mismo patrón con `SetActive(bool)`. |
| Sustentación por batido de alas de `WingFlightPlusGlide` | No | Requiere la velocidad de las manos, que no está disponible. |
| Vuelo exclusivo de VR | Parcial | No hay una llamada directa a `IsUserInVR()`. Como comprobación aproximada, usa `LocalPlayer.GetPlaySpaceOffset()`, que en modo escritorio siempre devuelve `Vector3.zero`. En VR devuelve un desplazamiento del espacio de juego distinto de cero, salvo si el usuario está justo en el centro del área de seguimiento. En ese caso, el valor es cero hasta que el usuario se mueve. |
| Lista de avatares permitidos en JSON descargada durante la ejecución | No | Los permisos de mundo incluyen un indicador de HTTP (`HttpApiAllowed`). Si necesitas descargar la lista, tendrás que implementarlo. |

## Estrategia de adaptación

El original incluye tres scripts necesarios durante la ejecución (`OpenFlight.cs`, `AvatarDetection.cs`, `WingFlightPlusGlide.cs`), además de varios auxiliares de interfaz, integración y registro. La adaptación también usa tres scripts. `OpenFlight` conserva la estructura de la máquina de estados y sus conexiones. `AvatarDetection` mantiene el método público `ReevaluateFlight()` y la lista de avatares permitidos se configura en el Inspector como un `string[]` estático. `SimpleHoverFlight` sustituye a `WingFlightPlusGlide`. Lee `CVRInput.Movement` y los botones `Jump` y `Sprint`, orienta la velocidad según `LocalPlayer.CharacterController.GetRotation()` y la aplica con `LocalPlayer.CharacterController.SetVelocity()`.

Se omite el resto (`PoolController`, `PlayerInfoStore`, la interfaz y la integración con `CyanPlayerObjectPool`). Esos scripts sirven para sincronizar los grupos de objetos reutilizables de los jugadores en VRChat y no tienen un equivalente directo en CVR.

## Configuración

1. Coloca `OpenFlight` en un objeto raíz vacío. La escala en el espacio del mundo debe ser 1.
2. Coloca `SimpleHoverFlight` en un GameObject hijo y asígnalo a `OpenFlight.wingedFlight`.
3. Coloca `AvatarDetection` en otro GameObject, asígnalo a `OpenFlight.avatarDetection` y rellena `flightWhitelist` con los ID de contenido de los avatares.
4. Llama a `avatarDetection.ReevaluateFlight()` cuando el jugador cambie de avatar. Los scripts no reciben un evento de cambio de avatar, así que puedes hacer la llamada desde un botón, un temporizador o `OnPlayerRespawned`.

## Código fuente

Los scripts de la adaptación son [`examples/ports/OpenFlight/OpenFlight.cs`](/assets/examples/ports/OpenFlight/OpenFlight.cs), [`examples/ports/OpenFlight/AvatarDetection.cs`](/assets/examples/ports/OpenFlight/AvatarDetection.cs) y [`examples/ports/OpenFlight/SimpleHoverFlight.cs`](/assets/examples/ports/OpenFlight/SimpleHoverFlight.cs).
