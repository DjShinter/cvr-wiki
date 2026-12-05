---
title: Ejemplos
description: Seis ejemplos progresivos de WASM, desde el registro de mensajes hasta el estado sincronizado en red, con ejemplos por tipo de contenido y adaptaciones de UdonSharp.
tags: [wasm, examples]
sourceHash: "dd08f47778bc"
---

Estos seis scripts independientes cubren usos habituales de WASM en CVR, desde registrar mensajes hasta sincronizar el estado en red. También encontrarás ejemplos para avatares, objetos generables y mundos, además de [adaptaciones de UdonSharp](/wasm/examples/ports/) para creadores que vienen de VRChat. Todos los ejemplos están hechos para CCK 4.0.3-Preview.2-WASM.

## Cómo usar los ejemplos

1. En tu proyecto de Unity con el paquete `CVR.CCK.Wasm`, agrega un `CCKWasmProjectDescriptor` a la raíz del mundo o del objeto generable.
2. Copia el archivo `.cs` del ejemplo a la carpeta `Assets/` de tu proyecto.
3. Agrega el componente a un GameObject del contenido o agrega el script a la lista `includedScripts` del descriptor.
4. Asigna las referencias serializadas en el Inspector (texto de TMP, botones, transformaciones y arreglo de puntos de control).
5. Compila desde el CCK. Se genera un módulo para el contenido con todos los scripts incluidos y se enlaza durante la ejecución.

## Ejemplos progresivos

Cada ejemplo amplía lo que viste en el anterior. Si estás empezando a escribir scripts de WASM, sigue el orden de la tabla.

| N.º | Ejemplo | Contexto | Qué muestra |
| --- | --- | --- | --- |
| 01 | [Hola, mundo](/wasm/examples/01-hello-world/) | mundo, objeto generable | `Start`, `Update`, `OnDestroy`, `Debug.Log`, `Time.time`, `[WasmSerialized]` |
| 02 | [Contador de clics](/wasm/examples/02-click-counter/) | mundo | Reconexión de `Button.onClick`, `[ExternallyVisible]`, `TextMeshProUGUI` |
| 03 | [Animación oscilante](/wasm/examples/03-timed-animator/) | mundo, objeto generable | Animación de una transformación con `Update`, métodos de control durante la ejecución, escrituras en el alcance `Self` |
| 04 | [Sistema de carreras por vueltas](/wasm/examples/04-racing-system/) | mundo | Uso de varios scripts, `OnPlayerTriggerEnter`, `LocalPlayer.PlayerObject`, validación de vueltas, HUD |
| 05 | [Bloc de notas con almacenamiento de archivos](/wasm/examples/05-file-storage-notepad/) | mundo | `WorldPermissions.Request`, `FileStorage`, `TMP_InputField`, funcionamiento con funciones limitadas si se deniega el permiso |
| 06 | [Contador sincronizado en red](/wasm/examples/06-networked-counter/) | mundo | `Networking.SendMessage` y `OnReceiveMessage`, `BufferWriter` y `BufferReader`, autoridad del jugador con el ID de red más bajo, transferencia de autoridad con `OnPlayerJoined` y `OnPlayerLeft` |

## Ejemplos por tipo de contenido

Aquí se agrupan scripts más pequeños según el tipo de contenido en el que se ejecutan. Hay ejemplos de [avatar](/wasm/examples/avatar/), [objeto generable](/wasm/examples/prop/) y [mundo](/wasm/examples/world/).

## Adaptaciones de UdonSharp

Si estás migrando un proyecto de VRChat, el [índice de adaptaciones](/wasm/examples/ports/) reúne cinco paquetes de la comunidad (AAChair, OpenFlight, HnFClimbing, PlayerPicker y UdonChat) y [seis fragmentos de la documentación de VRChat](/wasm/examples/ports/snippets/) adaptados a CVR WASM. En cada caso se explica qué se conserva y qué tuvo que cambiar.

## Antes de compilar

Comprueba que hayas importado el paquete `CVR.CCK.Wasm`. La primera compilación descarga las herramientas de compilación y las guarda en la caché de `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`. Las compilaciones posteriores las reutilizan.

Los mundos y los objetos generables usan conjuntos distintos de enlaces de la API. Los avatares usan el conjunto de los objetos generables. El de los mundos agrega `FileStorage`, `WorldPermissions`, `WorldSettings`, `World` y los tipos de Unity exclusivos de mundos (`Graphics`, `ComputeShader`, `Input`, etc.). Si un módulo de un objeto generable o de un avatar intenta usar una llamada exclusiva de mundos, esta se sustituye por una implementación vacía que devuelve un valor predeterminado. En la versión actual del juego, los avatares tienen otra limitación. Todos los miembros que hacen una comprobación de acceso lanzan una excepción, así que la mayoría de las llamadas a Unity fallan. Consulta [Ejemplos de avatar](/wasm/examples/avatar/) para más detalles.

Todos los ejemplos siguen el modelo de [Permisos](/wasm/permissions/). Para escribir, el destino debe estar dentro de tu propio contenido. Algunas llamadas también requieren un contexto de propietario específico.

## Páginas relacionadas

En [Creación de scripts](/wasm/authoring/) se explica el flujo de trabajo. [Eventos](/wasm/events/) enumera los nombres de métodos que se buscan al compilar y [Descripción general de la API](/wasm/api/) te indica dónde consultar los tipos que usa cada ejemplo.
