---
title: Adaptaciones de UdonSharp
description: Cinco paquetes de UdonSharp de la comunidad de VRChat adaptados a los scripts de CVR WASM, con notas sobre las funciones que se conservan y los cambios necesarios en cada caso.
tags: [wasm, ports, udonsharp, examples]
sourceHash: "bc40654b6ced"
---

Estos cinco paquetes de UdonSharp de la comunidad de VRChat se han adaptado a CVR WASM. Cada uno incluye el código fuente y notas sobre las funciones que se pudieron conservar y los cambios necesarios. Para quienes proceden de UdonSharp, conviene empezar por [Equivalencias entre UdonSharp y CVR WASM](/wasm/udonsharp-mapping/), donde se describen las correspondencias entre las API, y después consultar estas páginas para ver cómo se aplican en la práctica.

## Fragmentos de código [#snippets]

Para consultar adaptaciones rápidas de patrones concretos sin recorrer paquetes completos, [Adaptaciones de fragmentos de UdonSharp](/wasm/examples/ports/snippets/) presenta seis fragmentos breves de la documentación de VRChat junto a sus versiones en CVR WASM, entre ellos el giro de un cubo, la teletransportación, la obtención de jugadores y la comunicación entre comportamientos.

## Paquetes [#the-packages]

| Paquete | Mecánica principal | Resultado de la adaptación |
| --- | --- | --- |
| [AAChair](/wasm/examples/ports/aachair/) | Silla que se ajusta automáticamente al avatar | Parcial. Se elimina la estación y se sustituye el cálculo basado en los huesos por uno basado en la altura. |
| [OpenFlight](/wasm/examples/ports/openflight/) | Vuelo con alas y detección del batido | Solo la lógica principal. El vuelo por batido depende del seguimiento de manos. |
| [HnFClimbing](/wasm/examples/ports/hnfclimbing/) | Escalada de paredes mediante el agarre | Parcial. El punto de vista sirve de aproximación a la transformación de la mano. |
| [PlayerPicker](/wasm/examples/ports/playerpicker/) | Agarre y desplazamiento de otros jugadores | Se modifica la comunicación para usar los mensajes explícitos de CVR. |
| [UdonChat](/wasm/examples/ports/udonchat/) | Chat con teclado dentro del mundo | Solo el controlador. La interfaz del teclado queda como ejercicio. |

## Limitaciones comunes a todos los paquetes [#what-doesnt-translate-regardless-of-package]

Algunos conceptos de Udon carecen de equivalente directo en CVR WASM. Los paquetes que dependen de ellos requieren cambios de fondo, más allá de una operación de búsqueda y reemplazo.

| Concepto de Udon | Alternativa en CVR WASM |
| --- | --- |
| Estaciones de VRChat | WASM carece de una API de estaciones. Se añade un CVR Interactable con una acción Sit At Position y se conectan sus eventos On Enter Seat y On Exit Seat a métodos del script marcados con `[ExternallyVisible]`. |
| Transformaciones de las manos y datos de seguimiento | `VRCPlayerApi.GetTrackingData(LeftHand\|RightHand)` no tiene equivalente. Se puede recurrir al punto de vista de la cabeza que devuelve `Player.GetViewPoint()` o controlar el movimiento mediante los ejes de `CVRInput`. |
| Posiciones de los huesos | `VRCPlayerApi.GetBonePosition(HumanBodyBones.X)` no tiene equivalente. Se usa el valor escalar de `Player.GetCurrentHeight()` o se prescinde de la función. |
| Campos `UdonSynced` | En WASM toda sincronización es explícita. Se sustituyen por `Networking.SendMessage` y `Networking.OnReceiveMessage`, empaquetando y leyendo los datos con `BufferWriter` / `BufferReader`. |
| `OnDeserialization` / `RequestSerialization` | Sin equivalente. El estado se vuelve a difundir cuando cambia. |
| Funciones auxiliares de descarga de VRChat | No hay un mecanismo para descargar cadenas de texto ni imágenes. Los permisos del mundo incluyen uno llamado HTTPS Requests (`HttpApiAllowed` con `HttpAllowedDomains`), pero el módulo actual del CCK no ofrece una API para realizar las solicitudes desde los scripts. |

La tabla completa se encuentra en la página de equivalencias.

## Uso de las adaptaciones [#running-the-ports]

El código fuente de todas las adaptaciones está disponible en `/assets/examples/ports/<package>/`. Para usar una adaptación, se copian los scripts del paquete en la carpeta `Assets/` del proyecto de Unity y se asignan los campos que describe la página del paquete. Las cinco adaptaciones están diseñadas para mundos.

Build & Test, en el panel de compilación del CCK, carga el mundo en el propio cliente, lo que basta para probar OpenFlight y HnFClimbing. AAChair, PlayerPicker y UdonChat envían mensajes entre jugadores, por lo que hay que subir el mundo y probarlos con un segundo cliente en la misma instancia (otro jugador o una segunda cuenta). Cada página indica qué se debe comprobar.
