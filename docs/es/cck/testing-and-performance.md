---
title: "Herramientas de pruebas y rendimiento"
description: "Herramientas del juego para probar y optimizar contenido: Shader Performance Viewer, avisos de incompatibilidad con SPI, MockHMD, gizmos de ejecución, compilaciones de prueba locales, props sin conexión y opciones de inicio."
tags: [cck, testing, performance, debugging, shaders]
source: "ABI_RC.Systems.ShaderPerformanceViewer.ShaderPerformanceViewer (Assembly-CSharp.dll)"
sourceHash: "08a196c60258"
---

ChilloutVR incluye herramientas para comprobar el contenido en el propio juego además del editor de Unity. Estas herramientas permiten inspeccionar el renderizado y las interacciones, probar compilaciones locales y determinar qué ven los demás jugadores durante las pruebas.

La mayoría de las herramientas de renderizado están en la pestaña Toolbox de Quick Menu, dentro de Developer Tools: Toggle MockHMD, Force Multi-Pass y la página Shader Performance Viewer.

## Shader Performance Viewer [#shader-performance-viewer]

Shader Performance Viewer superpone a la vista un mapa de calor del coste de los shaders, tanto en modo Desktop como en VR. Se encuentra en Quick Menu, en Toolbox > Developer Tools > Shader Performance Viewer. El interruptor superior activa o desactiva el visor.

Cambiar el estado del visor vuelve a cargar el mundo actual. El interruptor queda bloqueado durante 5 segundos después de cada pulsación. La primera vez que se activa en una sesión, el juego prepara todos los shaders antes de cargar el mundo, por lo que esa carga puede tardar más. El registro indica cuánto tardó en una línea que empieza por `Shader warmup completed in`.

El visor tiene cuatro vistas y solo una está activa a la vez. El botón de la vista activa queda atenuado. La vista predeterminada es Instructions.

| Vista | Información por píxel | Intervalo predeterminado del mapa de calor |
| --- | --- | --- |
| Instruction Visualizer | Total de instrucciones de shader ejecutadas para el píxel, sumadas en todas las operaciones de dibujo que lo afectaron. | 8192 |
| Texture Fetch Visualizer | Número de operaciones de muestreo de texturas que ejecutaron los shaders para el píxel. | 256 |
| Overdraw Visualizer | Número de veces que se escribió el píxel. | 128 |
| Surface Instruction Visualizer | Número de instrucciones de la última operación de dibujo que escribió el píxel. Muestra el coste del shader de la superficie visible sin sumar el de lo que queda detrás. | 2048 |

El deslizador Heatmap Range fija el valor máximo que representa el mapa. El intervalo es exponencial, según `2^(16 × slider)`: va de 16 a 65536 y el texto sobre el deslizador muestra el valor actual. Lo que supera el intervalo se dibuja en cian. Al elegir una vista, el deslizador vuelve al valor predeterminado de esa vista.

Una forma de analizar el coste de renderizado consiste en seguir esta secuencia.

1. Cargar el avatar o mundo y situar la vista en una posición desde la que se observaría normalmente.
2. Activar el visor y esperar a que el mundo vuelva a cargarse.
3. Empezar con la vista Surface Instruction para localizar el material más costoso y pasar a Instructions para ver el coste acumulado de los efectos transparentes superpuestos.
4. Comprobar con Overdraw las partículas, los planos de pelo, las capas de pelaje y los planos transparentes superpuestos, que suelen causar escrituras repetidas sobre el mismo píxel.
5. Desactivar el visor al terminar. El mundo se vuelve a cargar.

## Contenido sin compatibilidad con Single Pass Instanced [#content-without-single-pass-instanced-support]

En VR, el juego usa el renderizado estéreo Single Pass Instanced (SPI). El contenido generado antes de ese cambio puede renderizarse de forma incorrecta, por ejemplo solo en un ojo. La API guarda una versión de compatibilidad por cada subida (`NotSpi`, `ShouldBeSpi` o `Unity2022`, en `ABI_RC.Core.Networking.API.Responses.CompatibilityVersions`). El juego usa el indicador de la subida para advertir sobre el contenido marcado como `NotSpi` y aplicar medidas de compatibilidad. El aviso no se basa en inspeccionar los shaders uno por uno.

| Contexto | Comportamiento |
| --- | --- |
| Páginas de detalles de avatares y props | La página recibe la marca `NotSpi` para que el menú pueda advertir al jugador antes de usar el avatar o generar el prop. |
| Detalles del mundo | Los datos del mundo contienen el mismo indicador. |
| Cambio a VR en un mundo `NotSpi` | El cuadro «NonSpi World Detected» avisa de que se usará el renderizado Multi-Pass, que es más lento, y de que en ese mundo no se sustituirán los shaders de avatares ni props. |
| Mundo `NotSpi` en VR | El juego renderiza con su modo manual de compatibilidad Multi-Pass. |
| Avatares y props `NotSpi` en un mundo SPI en VR | El juego sustituye los shaders por las alternativas compatibles disponibles. El registro lo indica con la línea de filtro de recursos `AF0010`, descrita en [Registros del juego](/logs/). |
| Desktop | No se aplican medidas de compatibilidad. |

Los cambios de material por animación pasan por el mismo filtro de shaders que los materiales iniciales del objeto. El filtro también sustituye los shaders de los materiales introducidos por una animación.

El ajuste Force Multi-Pass de Developer Tools aplica el modo manual de compatibilidad Multi-Pass en todos los mundos, como si fueran `NotSpi`. Solo actúa en VR, duplica el trabajo de renderizado y solicita confirmación la primera vez que se activa. Sirve para comparar el aspecto del contenido con y sin ese modo.

## MockHMD [#mockhmd]

MockHMD simula en el escritorio el renderizado estéreo de VR con ojo izquierdo y derecho. Permite comprobar la compatibilidad estéreo de los shaders sin usar un visor. La opción Toggle MockHMD de Developer Tools solicita confirmación al activarse. Si el jugador está en VR, solicita una segunda confirmación porque el cambio lo saca de VR. Al volver a pulsar la opción, el juego regresa al modo Desktop normal.

Con MockHMD activo, los controles y menús siguen funcionando como en modo Desktop. Como no se aplican las medidas de compatibilidad para contenido sin SPI, el modo muestra cómo renderizan en estéreo los shaders originales. Por la misma razón, el contenido antiguo de otros creadores puede verse mal durante la prueba.

También se puede iniciar el juego directamente en MockHMD con `--xrloader=mockhmd`. Los scripts de WASM pueden reconocer este modo de renderizado mediante `CVRCameraRenderingMode.MockHMD`. Véase [CVR Camera](/wasm/api/cvr-camera).

## Gizmos durante la ejecución [#runtime-gizmos]

Los gizmos de ejecución dibujan en el juego la forma y el estado de varios componentes del CCK, como los volúmenes de activación, las formas de punteros, las zonas de agarre, los alcances de objetos interactivos, los padres de movimiento, las influencias físicas y los rayos de daño. Están desactivados de forma predeterminada. Se habilitan en Experimental, donde también hay un interruptor por tipo de gizmo.

| Ajuste | Valor predeterminado | Función |
| --- | --- | --- |
| Gizmos enabled (`ExperimentalGizmosEnabled`) | Desactivado | Interruptor general. Mientras está desactivado no se dibuja ningún gizmo. |
| Always on top (`ExperimentalGizmosAlwaysOnTop`) | Desactivado | Dibuja los gizmos sobre la geometría para que esta no los oculte. |
| Show text (`ExperimentalGizmosShowText`) | Activado | Dibuja las etiquetas de texto que añaden algunos gizmos. |
| Show Own Gizmos (`ExperimentalGizmosDrawLocalAvatar`) | Activado | Dibuja los gizmos de objetos del avatar local. Puede desactivarse si esos activadores y punteros dificultan la inspección. |

Todos los interruptores por tipo están activados de forma predeterminada.

| Ajuste del tipo de gizmo | Elementos que muestra |
| --- | --- |
| `ExperimentalGizmosShowPhysicsInfluencer` | [Physics Influencer](/cck/components/physics-influencer) |
| `ExperimentalGizmosShowPointer` | Punteros (todos los emisores de contacto, véase [CVR Pointer](/cck/components/cvr-pointer)) |
| `ExperimentalGizmosShowAdvancedAvatarTrigger` | Activadores de avatar ([CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger)) |
| `ExperimentalGizmosShowSpawnableTrigger` | Activadores de prop ([CVR Spawnable Trigger](/cck/components/cvr-spawnable-trigger)) |
| `ExperimentalGizmosShowInteractable` | [CVR Interactable](/cck/components/cvr-interactable) |
| `ExperimentalGizmosShowMovementParent` | [CVR Movement Parent](/cck/components/cvr-movement-parent) |
| `ExperimentalGizmosShowPickupObject` | [CVR Pickup Object](/cck/components/cvr-pickup-object) |
| `ExperimentalGizmosShowForceApplicator` | [Force Applicator](/cck/components/force-applicator) |
| `ExperimentalGizmosShowDamageRaycaster` | [CVR Damage Raycaster](/cck/components/cvr-damage-raycaster) y valores de daño en [Object Health](/cck/components/object-health) |
| `ExperimentalGizmosShowLeg` | [CVR Leg](/cck/components/cvr-leg) |
| `ExperimentalGizmosShowWheels` | [CVR Wheel Controller](/cck/components/cvr-wheel-controller) y [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller) |
| `ExperimentalGizmosShowLUA` | Scripts de Lua que dibujan sus propios gizmos, véase [DebugAPI](/lua/api/debug-api) |

El sistema de contactos dibuja los gizmos de punteros y activadores solo si están a menos de 15 metros de la cámara. Se muestran los activadores de avatares y de props.

Show Own Gizmos funciona por capa. Al desactivarlo, se omiten los gizmos dibujados en la capa 8 del jugador local, donde se encuentra su avatar.

### Ocultación del gizmo de un objeto [#hiding-one-objects-gizmo]

Para que el juego no dibuje los gizmos de ejecución de los componentes de un GameObject, se añade `[NoGizmo]` en cualquier posición de su nombre. La comprobación distingue mayúsculas de minúsculas y solo se ejecuta la primera vez que se habilita el componente. Cambiar el nombre del objeto durante la ejecución no surte efecto. Se aplica a los componentes que registran su propio gizmo de ejecución: objetos interactivos y agarrables, padres de movimiento, influencias físicas, aplicadores de fuerza, emisores de rayos de daño, patas, ruedas y comportamientos de Lua. El sistema de contactos dibuja los gizmos de punteros y activadores sin consultar el nombre.

## Pruebas de compilaciones locales [#testing-local-builds]

El botón Build & Test del CCK genera el contenido y entrega el paquete al juego en ejecución mediante un enlace `chilloutvr://test/...`. Permite probar avatares, mundos y props sin subirlos. El HUD muestra «Loading local test avatar», «Loading local test prop» o «Loading local test world».

Al cargar un mundo de prueba local, primero se cierra la conexión con la instancia actual. El jugador queda solo en una instancia de prueba local y la página de detalles de la instancia indica que no hay información disponible.

### Avatares de prueba locales y otros jugadores [#local-test-avatars-and-other-players]

Si se carga un avatar de prueba local en una instancia en línea, el juego comunica al servidor que el cambio es una prueba local y no envía el paquete. Los clientes de los demás jugadores nunca descargan esa compilación. En su lugar muestran el avatar sustituto para contenido que no se puede cargar, con la etiqueta «Content Incompatible».

Mientras se usa un avatar de prueba local, el juego no envía los valores de Advanced Avatar Settings a los demás jugadores. Los cambios de avatar tienen un límite de frecuencia. Si las compilaciones de prueba se cargan demasiado rápido, el HUD muestra «Switching avatar too fast» y «Others still see your previous avatar».

Si se vuelve a cargar el avatar mientras se lleva uno de prueba local, el juego lee el mismo archivo del disco sin solicitar el último avatar publicado. Si el archivo ya no existe, el juego no vuelve a cargar nada y lo indica en el registro. El CCK elimina el paquete de prueba anterior al generar uno nuevo.

## Generación de props sin conexión [#spawning-props-offline]

Los props publicados se pueden generar sin conexión a una instancia, por ejemplo en un mundo de prueba local. En ese caso, el juego consulta los detalles del prop a la API y solo lo genera localmente. No se sincronizan datos y el jugador local cuenta como quien lo generó, por lo que se ejecuta la lógica exclusiva del propietario.

Se mantienen las comprobaciones habituales. El mundo debe permitir props y no ocultarlos para ese jugador, el filtro de contenido debe admitirlos y los props generados sin conexión también cuentan para el límite por jugador.

Los props sin conexión y los de una instancia se mantienen separados. Al conectarse a una instancia, el juego destruye los props generados sin conexión. Al desconectarse, destruye los que se generaron en esa instancia.

## Opciones de inicio para pruebas [#launch-options-for-testing]

Las opciones de inicio se configuran en Properties del juego en Steam. [ChilloutVR en Linux](/linux) recoge las opciones de video y VR.

| Opción de inicio | Función |
| --- | --- |
| `--xrloader=mockhmd` | Inicia el juego en modo MockHMD. |
| `--safe-mode` | Carga el avatar y el mundo de inicio predeterminados en lugar de los del jugador, y desactiva el servidor OSC. Sirve cuando el avatar o el mundo de inicio hacen que el juego se cierre. Mantener pulsados Left Ctrl, Left Shift y S mientras el juego entra en el mundo tras iniciar sesión produce el mismo efecto para el avatar y el mundo sin usar el argumento. |
| `--profile=<name>` | Guarda el inicio de sesión en un archivo separado para el perfil indicado, lo que permite mantener una sesión de prueba y otra de la cuenta principal. Se eliminan los caracteres no admitidos en nombres de archivo. |
| `--videoplayer-debug` | Activa el registro detallado del backend de video VLC para diagnosticar problemas en reproductores de mundos. |
