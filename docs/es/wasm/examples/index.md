---
title: Ejemplos
description: Seis ejemplos progresivos de WASM, desde el registro de mensajes hasta la sincronización de estado en red, con ejemplos para avatares, props y mundos y adaptaciones de UdonSharp.
tags: [wasm, examples]
sourceHash: "dd08f47778bc"
---

Los seis scripts de esta serie se pueden usar de forma independiente y abarcan los usos más habituales de WASM en CVR, desde registrar mensajes hasta sincronizar el estado en red. La serie se complementa con ejemplos para avatares, props y mundos y con [adaptaciones de UdonSharp](/wasm/examples/ports/) para creadores procedentes de VRChat. Todos los ejemplos están pensados para CCK 4.0.3-Preview.2-WASM.

## Uso de los ejemplos [#how-to-use]

1. Añadir, en el proyecto de Unity con el paquete `CVR.CCK.Wasm`, un `CCKWasmProjectDescriptor` a la raíz del mundo o del prop.
2. Copiar el archivo `.cs` del ejemplo en la carpeta `Assets/` del proyecto.
3. Añadir el componente a un GameObject del mundo o del prop, o incorporar el script a la lista `includedScripts` del descriptor.
4. Asignar en el Inspector las referencias serializadas (texto de TMP, botones, transformaciones y arreglo de puntos de control).
5. Compilar desde el CCK, que reúne todos los scripts incluidos en un único módulo para el contenido y lo enlaza durante la ejecución.

## Ejemplos progresivos [#the-examples]

Cada ejemplo amplía el anterior, así que conviene seguir el orden de la tabla para iniciarse en los scripts de WASM.

| N.º | Ejemplo | Contexto | Conceptos y API |
| --- | --- | --- | --- |
| 01 | [Hola, mundo](/wasm/examples/01-hello-world/) | mundo, prop | `Start`, `Update`, `OnDestroy`, `Debug.Log`, `Time.time`, `[WasmSerialized]` |
| 02 | [Contador de clics](/wasm/examples/02-click-counter/) | mundo | Reconexión de `Button.onClick`, `[ExternallyVisible]`, `TextMeshProUGUI` |
| 03 | [Animación oscilante](/wasm/examples/03-timed-animator/) | mundo, prop | Animación de una transformación desde `Update`, métodos de control durante la ejecución y escrituras en el alcance `Self` |
| 04 | [Sistema de carreras por vueltas](/wasm/examples/04-racing-system/) | mundo | Configuración con varios scripts, `OnPlayerTriggerEnter`, `LocalPlayer.PlayerObject`, validación de vueltas y HUD |
| 05 | [Bloc de notas con almacenamiento de archivos](/wasm/examples/05-file-storage-notepad/) | mundo | `WorldPermissions.Request`, `FileStorage`, `TMP_InputField` y funcionamiento limitado si se deniega el permiso |
| 06 | [Contador sincronizado en red](/wasm/examples/06-networked-counter/) | mundo | `Networking.SendMessage` y `OnReceiveMessage`, `BufferWriter` y `BufferReader`, autoridad del jugador con el ID de red más bajo, sincronización con `OnPlayerJoined` y transferencia de autoridad con `OnPlayerLeft` |

## Ejemplos por tipo de contenido [#context-packs]

Los scripts más breves se agrupan según el tipo de contenido en el que se ejecutan, con ejemplos de [avatar](/wasm/examples/avatar/), [prop](/wasm/examples/prop/) y [mundo](/wasm/examples/world/).

## Adaptaciones de UdonSharp [#udonsharp-ports]

Para proyectos que migran de VRChat, el [índice de adaptaciones](/wasm/examples/ports/) reúne cinco paquetes de la comunidad (AAChair, OpenFlight, HnFClimbing, PlayerPicker y UdonChat) y [seis fragmentos de la documentación de VRChat](/wasm/examples/ports/snippets/) convertidos a CVR WASM. Las notas de cada adaptación explican qué se conserva y qué ha sido necesario cambiar.

## Requisitos de compilación [#before-you-build]

El paquete `CVR.CCK.Wasm` debe estar importado antes de compilar. Durante la primera compilación, el CCK descarga las herramientas necesarias y las guarda en `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`, lo que agiliza las compilaciones posteriores.

Los avatares comparten con los props un conjunto de enlaces de la API distinto del de los mundos. En los mundos, la API también incluye `FileStorage`, `WorldPermissions`, `WorldSettings`, `World` y los tipos de Unity exclusivos de mundos (`Graphics`, `ComputeShader`, `Input`, etc.). Si el módulo de un prop o de un avatar hace una llamada exclusiva de mundos, esta se sustituye por una implementación vacía que se limita a devolver un valor predeterminado. En la versión actual del juego, los avatares tienen además otra limitación. Como todo miembro que comprueba el acceso lanza una excepción, la mayoría de las llamadas a Unity fallan. [Ejemplos de avatar](/wasm/examples/avatar/) describe esta limitación en detalle.

Todos los ejemplos siguen el modelo de [Permisos](/wasm/permissions/), que exige que el destino de una escritura esté dentro del contenido al que pertenece el script. Algunas llamadas requieren, además, un contexto de propietario específico.

## Páginas relacionadas [#related]

[Creación de scripts](/wasm/authoring/) describe el flujo de trabajo y [Eventos](/wasm/events/) enumera los nombres de métodos que el CCK busca al compilar. En la [Descripción general de la API](/wasm/api/) se indica dónde consultar los tipos que usa cada ejemplo.
