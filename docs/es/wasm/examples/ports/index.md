---
title: Adaptaciones de UdonSharp
description: Cinco paquetes de UdonSharp de la comunidad de VRChat adaptados a CVR WASM, con notas sobre qué se conserva y qué cambió en cada uno.
tags: [wasm, ports, udonsharp, examples]
sourceHash: "5292c6fe3e4b"
---

Estos cinco paquetes de UdonSharp de la comunidad de VRChat están adaptados a CVR WASM. Cada uno incluye el código fuente y explica qué se conserva y qué tuvo que cambiar. Si ya usas UdonSharp, consulta primero [Equivalencias entre UdonSharp y CVR WASM](/wasm/udonsharp-mapping/) para ver la correspondencia entre las API. Luego usa estas páginas para ver cómo se aplican en la práctica.

## Fragmentos de código

En [Adaptaciones de fragmentos de UdonSharp](/wasm/examples/ports/snippets/) puedes comparar seis ejemplos breves de la documentación de VRChat con sus versiones en CVR WASM. Sirven como referencia rápida para tareas como hacer girar un cubo, teletransportar al jugador, obtener la lista de jugadores o comunicar comportamientos entre sí.

## Paquetes

| Paquete | Mecánica principal | Resultado de la adaptación |
| --- | --- | --- |
| [AAChair](/wasm/examples/ports/aachair/) | Silla que se ajusta automáticamente al avatar | Parcial. Se prescinde de la estación y el ajuste usa la altura del avatar en lugar de los huesos. |
| [OpenFlight](/wasm/examples/ports/openflight/) | Vuelo con alas y detección del batido de alas | Solo la lógica principal. El vuelo por batido de alas depende del seguimiento de manos. |
| [HnFClimbing](/wasm/examples/ports/hnfclimbing/) | Escalada por agarre a paredes | Parcial. El punto de vista sustituye a la transformación de la mano. |
| [PlayerPicker](/wasm/examples/ports/playerpicker/) | Levantar y mover a otros jugadores | El funcionamiento se adapta al envío explícito de mensajes en CVR. |
| [UdonChat](/wasm/examples/ports/udonchat/) | Chat con teclado dentro del mundo | Solo el controlador. La interfaz del teclado queda como ejercicio. |

## Limitaciones comunes a todos los paquetes

Algunos conceptos de Udon carecen de equivalente directo en CVR WASM. Si un paquete depende de ellos, cambiar los nombres de las llamadas no basta.

| Concepto de Udon | Qué hacer en CVR WASM |
| --- | --- |
| Estaciones de VRChat | WASM carece de una API de estaciones. Usa el componente `CVRSeat` del CCK y sus UnityEvents `onEnterSeat` y `onExitSeat`. |
| Transformaciones de manos y datos de seguimiento | `VRCPlayerApi.GetTrackingData(LeftHand\|RightHand)` no tiene equivalente. Usa el punto de vista de la cabeza que devuelve `Player.GetViewPoint()` o controla el movimiento con los ejes de `CVRInput`. |
| Posiciones de los huesos | `VRCPlayerApi.GetBonePosition(HumanBodyBones.X)` no tiene equivalente. Usa el valor escalar que devuelve `Player.GetCurrentHeight()` o prescinde de la función. |
| Campos `UdonSynced` | En WASM toda sincronización es explícita. Sustitúyelos por `Networking.SendMessage` y `Networking.OnReceiveMessage`. Usa `BufferWriter` para empaquetar los datos y `BufferReader` para leerlos. |
| `OnDeserialization` / `RequestSerialization` | No tienen equivalente. Vuelve a difundir el estado cuando cambie. |
| Funciones auxiliares de descarga de VRChat | Los permisos de mundo de CVR tienen un indicador de HTTP (`HttpApiAllowed` con `HttpAllowedDomains`) que el usuario debe aprobar. No hay un componente para descargar cadenas de texto ni imágenes. |

La página de equivalencias contiene la tabla completa.

## Cómo usar las adaptaciones

Todos los archivos fuente de las adaptaciones están disponibles en `/assets/examples/ports/<package>/`. Copia los archivos `.cs` que necesites a la carpeta `Assets/` de tu proyecto de Unity con CVR WASM y asigna los campos de GameObject que se indican en la página del paquete.
