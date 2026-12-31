---
title: Adaptación de OpenFlight
description: Adaptación a CVR WASM de OpenFlight, de Mattshark89 (VRChat Udon), que conserva la lógica de los modos de vuelo y prescinde del modelo de batido de alas basado en la velocidad de las manos.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/OpenFlight/OpenFlight.cs
sourceHash: "30be34ef9dd5"
---

En OpenFlight, la sustentación se calcula a partir de las variaciones de posición de las manos. El script detecta un batido de alas y aplica un impulso hacia arriba proporcional a la rapidez de las manos. CVR WASM no expone las transformaciones de las manos a los scripts, por lo que no es posible reproducir ese modelo de batido. La adaptación conserva la lógica que determina quién puede volar y cuándo (la máquina de estados `FlightMode`, la comprobación de la lista de avatares permitidos y los puntos de extensión `CanFly` / `CannotFly`) e incorpora como sustituto `SimpleHoverFlight`, controlado mediante los ejes de `CVRInput`.

## Funciones de la adaptación [#what-ports-and-what-doesnt]

| Elemento | Resultado de la adaptación | Notas |
| --- | --- | --- |
| Enumeración `FlightMode` y máquina de estados | Disponible | Sin cambios. |
| Lista de avatares permitidos de `AvatarDetection` | Disponible | Usa `Player.GetWornAvatar().GetContentId()` en lugar del ID de avatar de VRChat. |
| Activación y desactivación de un GameObject hijo con `SwitchFlight(bool)` | Disponible | Mismo mecanismo mediante `SetActive(bool)`. |
| Sustentación por batido de alas de `WingFlightPlusGlide` | No disponible | Requiere la velocidad de las manos, un dato que no está disponible. |
| Vuelo exclusivo de VR | Parcial | No hay una llamada directa a `IsUserInVR()`, pero `LocalPlayer.GetPlaySpaceOffset()` siempre devuelve `Vector3.zero` en modo escritorio (en VR devuelve un desplazamiento del espacio de juego distinto de cero), por lo que sirve como comprobación aproximada. Caso particular: en VR, si el jugador está justo en el centro del área de seguimiento, también devuelve cero hasta que este se mueve. |
| Descarga de la lista de avatares permitidos en JSON durante la ejecución | No disponible | Los permisos del mundo incluyen uno llamado HTTPS Requests, pero el módulo actual del CCK carece de una API para que los scripts realicen esas solicitudes. |

## Estrategia de adaptación [#port-strategy]

El original incluye tres scripts necesarios durante la ejecución (`OpenFlight.cs`, `AvatarDetection.cs`, `WingFlightPlusGlide.cs`), además de numerosos scripts auxiliares de interfaz, integración y registro. La adaptación también consta de tres scripts. `OpenFlight` contiene la máquina de estados y sus conexiones, con la misma estructura. `AvatarDetection` conserva el método público `ReevaluateFlight()`, con la lista de avatares permitidos como un `string[]` estático en el Inspector. `SimpleHoverFlight` reemplaza a `WingFlightPlusGlide`. Lee `CVRInput.Movement` y los botones `Jump` / `Sprint` y aplica mediante `LocalPlayer.CharacterController.SetVelocity()` la velocidad orientada según `LocalPlayer.CharacterController.GetRotation()`.

Todo lo demás (`PoolController`, `PlayerInfoStore`, el conjunto de scripts de interfaz y la integración con `CyanPlayerObjectPool`) queda fuera de la adaptación. Esos scripts sirven para sincronizar las reservas de objetos de jugador de VRChat y carecen de equivalente directo en CVR.

## Configuración [#wiring]

1. Añadir `OpenFlight` a un objeto raíz vacío (la escala en el espacio del mundo debe ser 1).
2. Añadir `SimpleHoverFlight` a un GameObject hijo y asignar ese objeto a `OpenFlight.wingedFlight`.
3. Añadir `AvatarDetection` a otro GameObject, conectarlo a `OpenFlight.avatarDetection`, rellenar `flightWhitelist` con los ID de contenido de los avatares y arrastrar el objeto con `OpenFlight` al campo Open Flight de `AvatarDetection`, ya que `ReevaluateFlight` no tiene efecto mientras ese campo esté vacío.
4. Llamar a `avatarDetection.ReevaluateFlight()` cuando el jugador cambie de avatar. Los scripts no reciben un evento de cambio de avatar, por lo que la llamada se puede hacer desde un botón, un temporizador o `OnPlayerRespawned`.

## Pruebas [#test-it]

OpenFlight es un script de mundo que solo permite volar en VR. Al iniciarse, interpreta un desplazamiento del espacio de juego igual a cero como modo escritorio y cambia a Off. A partir de entonces, `ReevaluateFlight` no cambia nada. Para probarlo con Build & Test en modo escritorio, primero se marca Ignore VR Check en `OpenFlight`. Después se equipa un avatar cuyo ID de contenido esté en `flightWhitelist` y se llama a `ReevaluateFlight` (por ejemplo, desde un botón). El vuelo se activa. Los botones de salto y carrera permiten subir y bajar, y las teclas de movimiento controlan la dirección. Al cambiar a un avatar que no está en la lista y volver a llamar a `ReevaluateFlight`, el vuelo se desactiva.

## Código fuente [#source]

Los scripts de la adaptación son [`examples/ports/OpenFlight/OpenFlight.cs`](/assets/examples/ports/OpenFlight/OpenFlight.cs), [`examples/ports/OpenFlight/AvatarDetection.cs`](/assets/examples/ports/OpenFlight/AvatarDetection.cs) y [`examples/ports/OpenFlight/SimpleHoverFlight.cs`](/assets/examples/ports/OpenFlight/SimpleHoverFlight.cs).
