---
title: Ejemplos
description: Seis ejemplos progresivos de WASM, desde el registro de mensajes hasta la sincronización de estado en red, con ejemplos para avatares, props y mundos y adaptaciones de UdonSharp.
tags: [wasm, examples]
sourceHash: "3527be6aa954"
---

Esta serie reúne seis scripts completos que abarcan los usos habituales de WASM en CVR, desde un registro sencillo de mensajes hasta un estado compartido por todos los jugadores de una instancia. Se complementa con ejemplos para avatares, props y mundos, y con [adaptaciones de UdonSharp](/wasm/examples/ports/) para creadores procedentes de VRChat. Todos los ejemplos están pensados para CCK 4.0.3-Preview.2-WASM y se han comprobado en la compilación public-scripting 27800895 del juego.

## Uso de los ejemplos [#how-to-use-an-example]

1. Importar el CCK con el paquete `CVR.CCK.Wasm` en el proyecto de Unity.
2. Copiar el script del ejemplo en la carpeta `Assets/` del proyecto. Todos los scripts también están disponibles en `/assets/examples/` y se pueden descargar desde el enlace de su página.
3. Añadir el componente a un GameObject dentro del mundo, prop o avatar, según la configuración de la escena que se describe en la página.
4. Rellenar los campos del Inspector (etiquetas, botones, transformaciones, arreglos de puntos de control) y conectar los botones a los métodos del script.
5. Compilar con el CCK y hacer las pruebas en el juego según se describe en el apartado de pruebas de la página.

Estos ejemplos no requieren un `CCK Wasm Project Descriptor`. Al compilar, el CCK reúne en un módulo todos los `WasmBehaviour` que encuentra en el contenido. El descriptor solo se añade a la raíz del contenido cuando es necesario compilar archivos de script adicionales, configurar símbolos del preprocesador del proyecto o activar Enable Debugging o Enable Reflection.

## Ejemplos [#the-examples]

Cada ejemplo amplía un poco el anterior, por lo que resulta conveniente estudiarlos en orden al iniciarse en WASM.

| N.º | Ejemplo | Tipo de contenido | Funciones que ilustra |
| --- | --- | --- | --- |
| 01 | [Hola, mundo](/wasm/examples/01-hello-world/) | mundo, prop | `Start`, `Update`, `OnDestroy`, `Debug.Log`, `Time.time`, `[WasmSerialized]` |
| 02 | [Contador de clics](/wasm/examples/02-click-counter/) | mundo | Llamadas a métodos del script desde un botón de la interfaz, `[ExternallyVisible]`, `TextMeshProUGUI` |
| 03 | [Animación oscilante](/wasm/examples/03-timed-animator/) | mundo, prop | Animación de transformaciones mediante `Update`, métodos invocables desde botones, modificación de objetos dentro del propio contenido |
| 04 | [Sistema de carreras por vueltas](/wasm/examples/04-racing-system/) | mundo | Dos scripts que funcionan juntos, `OnPlayerTriggerEnter`, `LocalPlayer.PlayerObject`, validación de vueltas y HUD |
| 05 | [Bloc de notas con almacenamiento de archivos](/wasm/examples/05-file-storage-notepad/) | mundo | `WorldPermissions.Request`, `FileStorage`, `TMP_InputField` y continuidad del funcionamiento cuando el jugador deniega el permiso |
| 06 | [Contador sincronizado en red](/wasm/examples/06-networked-counter/) | mundo | `Networking.SendMessage` y `OnReceiveMessage`, `BufferWriter` y `BufferReader`, autoridad única asignada al jugador con el ID de red más bajo y transferencia de autoridad en `OnPlayerJoined` y `OnPlayerLeft` |

## Ejemplos por tipo de contenido [#context-packs]

Los scripts más pequeños se agrupan según el tipo de contenido en el que se ejecutan: [avatar](/wasm/examples/avatar/), [prop](/wasm/examples/prop/) y [mundo](/wasm/examples/world/).

## Adaptaciones de UdonSharp [#udonsharp-ports]

Para proyectos procedentes de VRChat, el [índice de adaptaciones](/wasm/examples/ports/) presenta cinco paquetes de la comunidad (AAChair, OpenFlight, HnFClimbing, PlayerPicker y UdonChat) y [seis fragmentos de la documentación de VRChat](/wasm/examples/ports/snippets/) convertidos a CVR WASM, con notas sobre las funciones que se conservan y las que quedan fuera.

## Requisitos de compilación [#before-you-build]

En la primera compilación en un equipo se descargan las herramientas de compilación en `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`, por lo que tarda un poco. Las compilaciones posteriores reutilizan esas herramientas.

Las llamadas disponibles dependen del tipo de contenido en el que se ejecuta el script. Los scripts de mundo disponen de más funciones. `FileStorage`, `WorldPermissions`, `WorldSettings`, `World`, la creación de objetos (`Instantiate`, `AddComponent`, `new GameObject()`, `new Material()`) y los tipos de Unity exclusivos de mundos, como `Graphics`, `ComputeShader` e `Input`, solo funcionan en mundos. En un prop o avatar esas llamadas compilan, pero no tienen efecto y devuelven valores predeterminados, lo que puede ocultar un error. En la versión actual del juego, los avatares tienen muchas más limitaciones, como se detalla en [Ejemplos de avatar](/wasm/examples/avatar/).

Las escrituras solo funcionan en objetos del propio contenido. Un script de mundo puede modificar objetos de la escena del mundo y un script de prop, objetos de su propio prop. Cualquier modificación fuera de ese ámbito lanza una excepción que indica el motivo. Las reglas se describen en [Permisos](/wasm/permissions/).

## Pruebas [#testing]

Build & Test, en el panel de compilación del CCK, compila un mundo o avatar y lo abre en ChilloutVR en el mismo equipo. Si el juego no está abierto, lo inicia. Es la forma más rápida de comprobar la mayoría de los ejemplos. Los props son la excepción, ya que Build & Test no los genera en la versión actual del juego (ChilloutVR muestra "Loading local test prop" y no aparece nada). Por tanto, hay que subir el prop y generarlo en el juego. Los ejemplos con sincronización en red necesitan un segundo cliente en la misma instancia (otro jugador o una segunda cuenta), por lo que se sube el contenido y se entra en la misma instancia desde ambos clientes. Si se trata de un prop, para que el segundo cliente ejecute su script, el segundo jugador debe ser amigo de quien lo generó o tener el filtro Scripts de props en Show. Los mensajes de `Debug.Log` y las excepciones de los scripts aparecen en el registro del juego, cuya ubicación se indica en [Registros del juego](/logs/).

## Páginas relacionadas [#related]

[Creación de scripts](/wasm/authoring/) describe el flujo de trabajo, [Eventos](/wasm/events/) enumera los nombres de métodos que se pueden definir en un script y la [Descripción general de la API](/wasm/api/) indica dónde consultar los tipos que usa cada ejemplo.
