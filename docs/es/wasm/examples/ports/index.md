---
title: Adaptaciones de UdonSharp
description: Cinco paquetes de UdonSharp de la comunidad de VRChat adaptados a CVR WASM, con los detalles de las funciones que se conservan y de los cambios necesarios en cada caso.
tags: [wasm, ports, udonsharp, examples]
sourceHash: "5292c6fe3e4b"
---

Esta colección reúne cinco paquetes de UdonSharp de la comunidad de VRChat adaptados a CVR WASM. Cada adaptación incluye el código fuente y explica qué partes se han podido conservar y cuáles han requerido cambios. Para pasar de UdonSharp a CVR WASM, conviene empezar por la referencia de las API, [Equivalencias entre UdonSharp y CVR WASM](/wasm/udonsharp-mapping/), y después consultar estas adaptaciones para ver cómo se aplican esas equivalencias en la práctica.

## Fragmentos de código [#snippets]

Para consultar un patrón concreto sin recorrer un paquete entero, [Adaptaciones de fragmentos de UdonSharp](/wasm/examples/ports/snippets/) presenta seis ejemplos breves de la documentación de VRChat junto a sus versiones en CVR WASM. Entre ellos figuran el giro de un cubo, la teletransportación, la obtención de la lista de jugadores y la comunicación entre comportamientos.

## Paquetes [#the-packages]

| Paquete | Mecánica principal | Resultado de la adaptación |
| --- | --- | --- |
| [AAChair](/wasm/examples/ports/aachair/) | Silla con ajuste automático al avatar | Parcial. Se elimina la estación y el asiento se ajusta según la altura del avatar en lugar de la posición de los huesos. |
| [OpenFlight](/wasm/examples/ports/openflight/) | Vuelo con alas mediante detección del batido | Solo se conserva la lógica principal, ya que el vuelo por batido de alas depende del seguimiento de manos. |
| [HnFClimbing](/wasm/examples/ports/hnfclimbing/) | Escalada mediante agarre a la pared | Parcial. El punto de vista de la cabeza se usa como aproximación a la transformación de la mano. |
| [PlayerPicker](/wasm/examples/ports/playerpicker/) | Agarre y desplazamiento de otros jugadores | La adaptación usa el envío explícito de mensajes que requiere CVR. |
| [UdonChat](/wasm/examples/ports/udonchat/) | Chat con teclado dentro del mundo | Solo se incluye el controlador. La interfaz del teclado queda como ejercicio. |

## Limitaciones comunes a todos los paquetes [#what-doesnt-translate-regardless-of-package]

Algunos conceptos de Udon carecen de equivalente directo en CVR WASM, de modo que los paquetes que dependen de ellos requieren cambios que van más allá de buscar y reemplazar nombres.

| Concepto de Udon | Equivalencias y alternativas en CVR WASM |
| --- | --- |
| Estaciones de VRChat | WASM carece de una API de estaciones. En su lugar se usa el componente `CVRSeat` del CCK con sus UnityEvents `onEnterSeat` y `onExitSeat`. |
| Transformaciones de las manos y datos de seguimiento | Como `VRCPlayerApi.GetTrackingData(LeftHand\|RightHand)` no tiene equivalente, se puede usar el punto de vista de la cabeza que devuelve `Player.GetViewPoint()` o controlar el movimiento con los ejes de `CVRInput`. |
| Posiciones de los huesos | `VRCPlayerApi.GetBonePosition(HumanBodyBones.X)` carece de equivalente. Las opciones son recurrir a la altura, que `Player.GetCurrentHeight()` devuelve como valor escalar, u omitir la función que depende de los huesos. |
| Campos `UdonSynced` | En WASM la sincronización es explícita. Para sustituir estos campos se usan `Networking.SendMessage` y `Networking.OnReceiveMessage`, con `BufferWriter` para empaquetar los datos y `BufferReader` para leerlos. |
| `OnDeserialization` / `RequestSerialization` | No tienen equivalente. El script debe volver a difundir el estado cuando cambie. |
| Funciones auxiliares de descarga de VRChat | Entre los permisos del mundo de CVR hay uno para HTTP (`HttpApiAllowed` con `HttpAllowedDomains`) que el usuario debe aprobar. No hay ningún componente para descargar cadenas de texto ni imágenes. |

La referencia de equivalencias contiene la tabla completa.

## Uso de las adaptaciones [#running-the-ports]

El código fuente de cada paquete está disponible en `/assets/examples/ports/<package>/`. Para usar una adaptación, se copian los archivos `.cs` correspondientes en la carpeta `Assets/` del proyecto de Unity con CVR WASM y se asignan los campos de GameObject que indica la página del paquete.
