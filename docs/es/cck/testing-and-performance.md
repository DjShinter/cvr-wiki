---
title: "Herramientas de pruebas y rendimiento"
description: "Herramientas del juego para probar y optimizar contenido: Shader Performance Viewer, modo de compatibilidad sin SPI, MockHMD, gizmos durante la ejecución, registros, contenido de prueba local, vista previa del Lookalike, props sin conexión y opciones de lanzamiento útiles."
tags: [cck, testing, performance, debugging, shaders]
source: "ABI_RC.Systems.ShaderPerformanceViewer.ShaderPerformanceViewer (Assembly-CSharp.dll)"
sourceHash: "6a4b05ab0bc3"
---

ChilloutVR incluye varias herramientas que permiten comprobar el contenido directamente en el juego, además de las pruebas en el editor de Unity. En esta página se indica dónde encontrarlas, qué muestran, qué registros ayudan a entender lo ocurrido con el contenido y qué ven los demás jugadores durante las pruebas.

La mayoría de las herramientas de renderizado se encuentran en la pestaña Toolbox de Quick Menu, dentro de la categoría Developer Tools, donde están Toggle MockHMD, Force Multi-Pass y la página Shader Performance Viewer.

## Shader Performance Viewer [#shader-performance-viewer]

Shader Performance Viewer superpone un mapa de calor del coste de los shaders a la vista del jugador, tanto en modo escritorio como en VR. Para acceder a la página Shader Performance Viewer, se abre Quick Menu y se entra en Toolbox y después en Developer Tools. El interruptor grande de la parte superior permite activar y desactivar la herramienta.

Al activar o desactivar la herramienta, se vuelve a cargar el mundo actual y el interruptor queda bloqueado durante 5 segundos después de cada pulsación. La primera vez que se activa en una sesión, el juego prepara todos los shaders antes de cargar el mundo, por lo que esa primera recarga puede tardar bastante más. El registro indica cuánto ha tardado con una línea que empieza por `Shader warmup completed in`.

La herramienta ofrece cuatro vistas. Solo puede estar activa una a la vez y su botón aparece en gris. La vista predeterminada es Instructions.

| Vista | Qué muestra cada píxel | Rango predeterminado del mapa de calor |
| --- | --- | --- |
| Instruction Visualizer | Número total de instrucciones de shader ejecutadas para ese píxel, sumadas las de todas las operaciones de dibujo que lo afectaron. | 8192 |
| Texture Fetch Visualizer | Número de operaciones de muestreo de texturas que ejecutaron los shaders para ese píxel. | 256 |
| Overdraw Visualizer | Número de veces que se escribió en el píxel. | 128 |
| Surface Instruction Visualizer | Número de instrucciones de la última operación de dibujo que escribió en el píxel, lo que permite conocer el coste del shader de la superficie visible sin sumar el de todas las superficies que quedan detrás. | 2048 |

El deslizador Heatmap Range establece el valor máximo de la escala del mapa de calor. Su escala es exponencial y el rango se calcula como `2^(16 × slider)`, por lo que va de 16 en la posición mínima a 65536 en la máxima. El texto superior indica el valor actual. Todo lo que supera el rango se dibuja en color cian. Al seleccionar una vista, el deslizador vuelve al valor predeterminado correspondiente de la tabla.

Un procedimiento práctico para utilizar esta herramienta es el siguiente.

1. Cargar el avatar o el mundo y situarse donde se observaría normalmente.
2. Activar la herramienta y esperar a que vuelva a cargarse el mundo.
3. Empezar por la vista Surface Instruction para localizar el material de mayor coste y pasar a Instructions para observar cuánto se acumula el coste de los efectos transparentes superpuestos.
4. Comprobar con Overdraw las partículas, los planos de pelo, las capas de pelaje y los planos transparentes superpuestos, ya que suelen ser la causa de que se escriba muchas veces en el mismo píxel.
5. Desactivar la herramienta al terminar, lo que provoca una nueva recarga del mundo.

## Contenido sin compatibilidad con Single Pass Instanced [#content-without-single-pass-instanced-support]

En VR, el juego utiliza el renderizado estéreo Single Pass Instanced (SPI). El contenido antiguo que se compiló antes del cambio a este modo puede renderizarse de forma incorrecta, por ejemplo en un solo ojo. La API todavía puede marcar una subida como incompatible con SPI, pero el juego ya no advierte sobre esas subidas ni sustituye sus shaders. Según las notas de la versión 2026.6.0, los servidores de ChilloutVR ahora los corrigen para que funcionen con SPI (véase [Filtrado de contenido](/cck/content-filtering#shaders-without-single-pass-instanced-support)). La marca procede de la subida, sin que el juego inspeccione los shaders.

| Contexto | Comportamiento |
| --- | --- |
| Mundo sin SPI en VR | El juego renderiza con el modo manual de compatibilidad Multi-Pass. Al cambiar a VR en ese mundo, ya no se solicita confirmación. |
| Escritorio | No se aplica ninguna medida de compatibilidad. |

El interruptor Force Multi-Pass de Developer Tools hace que todos los mundos se rendericen con el modo manual de compatibilidad Multi-Pass, como si fueran mundos sin SPI. Solo tiene efecto en VR, duplica el trabajo de renderizado y el juego solicita confirmación la primera vez que se activa. Permite comparar el aspecto del contenido con y sin el modo de compatibilidad.

## MockHMD [#mockhmd]

MockHMD simula en modo escritorio el renderizado estéreo de VR, con un ojo izquierdo y uno derecho, para comprobar si los shaders funcionan en estéreo sin necesidad de usar un visor. Se activa mediante Toggle MockHMD, en la categoría Developer Tools. El juego solicita confirmación y, si el jugador está en VR, vuelve a solicitarla porque el cambio provoca la salida de VR. Al pulsar de nuevo la opción, se recupera el modo escritorio habitual.

Mientras MockHMD está activo, el juego sigue tratando al jugador como si estuviera en modo escritorio. Los controles y los menús funcionan de la misma manera. En este modo no se aplican las medidas de compatibilidad con SPI de la sección anterior, por lo que los shaders propios del contenido se muestran tal como renderizan en estéreo. Esto permite evaluar su funcionamiento, aunque también puede provocar que el contenido antiguo de otros creadores se vea mal durante las pruebas.

También es posible iniciar el juego directamente en MockHMD con la opción de lanzamiento `--xrloader=mockhmd`. El tipo `CVRCameraRenderingMode` que el CCK muestra en Unity, incluido su valor `MockHMD`, no forma parte de la API con la que se compilan los scripts de WASM. Por tanto, un script que lo utilice no compila (véase [CVR Camera](/wasm/api/cvr-camera)).

## Gizmos durante la ejecución [#runtime-gizmos]

Los gizmos durante la ejecución dibujan en el propio juego la forma y el estado de varios componentes del CCK, como los volúmenes de activación, las formas de los punteros, las zonas de agarre de objetos agarrables, los alcances de los objetos interactivos, los padres de movimiento, las influencias físicas y los rayos de daño. Están desactivados de forma predeterminada. Se activan en Settings, en la pestaña Experimental, dentro de Runtime Gizmos, donde también hay un interruptor para cada tipo de gizmo.

| Ajuste | Valor predeterminado | Función |
| --- | --- | --- |
| Enable Gizmos | Desactivado | Interruptor general. Mientras esté desactivado, no se dibuja ningún gizmo. |
| Render on Top | Desactivado | Dibuja los gizmos por encima de la geometría para evitar que esta los oculte. |
| Show Text | Activado | Dibuja las etiquetas de texto que añaden algunos gizmos, como las etiquetas de punteros y activadores. |
| Show Own Gizmos | Activado | Dibuja los gizmos de los objetos del avatar local. Se puede desactivar cuando los activadores y punteros de ese avatar dificultan la inspección. |

Todos los interruptores individuales están activados de forma predeterminada.

| Ajuste del tipo de gizmo | Elementos que muestra |
| --- | --- |
| Physics Influencer | [Physics Influencer](/cck/components/physics-influencer) |
| Pointer | Todos los punteros, incluidos los que el juego añade a los jugadores (véase [CVR Pointer](/cck/components/cvr-pointer)) |
| Advanced Avatar Trigger | Activadores que pertenecen a un avatar ([CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger)) |
| Spawnable Trigger | Activadores que pertenecen a un prop ([CVR Spawnable Trigger](/cck/components/cvr-spawnable-trigger)) |
| Interactable | [CVR Interactable](/cck/components/cvr-interactable) |
| Movement Parent | [CVR Movement Parent](/cck/components/cvr-movement-parent) |
| Pickup Object | [CVR Pickup Object](/cck/components/cvr-pickup-object) |
| Force Applicator | [Force Applicator](/cck/components/force-applicator) |
| Damage Raycaster | [CVR Damage Raycaster](/cck/components/cvr-damage-raycaster), además de las cifras de daño de [Object Health](/cck/components/object-health) |
| Leg | [CVR Leg](/cck/components/cvr-leg) |
| Wheels | [CVR Wheel Controller](/cck/components/cvr-wheel-controller) y [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller) |
| LUA Scripts | Scripts de Lua que dibujan sus propios gizmos, véase [DebugAPI](/lua/api/debug-api) |

Los gizmos de punteros y activadores solo se dibujan a una distancia máxima de 15 metros de la cámara del jugador. Se muestran los gizmos de los activadores de avatares y props, pero se excluyen los de los activadores que forman parte de un mundo.

Show Own Gizmos funciona por capas. Si se desactiva, se omiten los gizmos que se dibujan en la capa del jugador local (la capa 8, donde se encuentra su avatar).

### Ocultación del gizmo de un objeto [#hiding-one-objects-gizmo]

Para impedir que el juego dibuje los gizmos durante la ejecución de los componentes de un GameObject, se añade `[NoGizmo]` en cualquier posición del nombre del objeto. La comprobación distingue entre mayúsculas y minúsculas y se realiza una sola vez, la primera vez que se habilita el componente. Cambiar el nombre del objeto durante la ejecución no surte efecto. Se aplica a objetos interactivos y agarrables, padres de movimiento, influencias físicas, aplicadores de fuerza, emisores de rayos de daño, patas, ruedas y comportamientos de Lua. Los gizmos de punteros y activadores no consultan el nombre, por lo que `[NoGizmo]` no los oculta.

## Registros sobre contenido ausente [#logs-that-explain-missing-content]

Otros dos interruptores de la pestaña Experimental añaden líneas a `Player.log` (véase [Registros del juego](/logs/) para localizar el archivo). Ambos generan muchos mensajes en una instancia con bastante actividad, por lo que conviene volver a desactivarlos al terminar.

| Ajuste | Qué registra |
| --- | --- |
| Content Filter, Enable Verbose Logging | Cada componente que el juego elimina de un avatar, prop o mundo y cada llamada de Unity Event que desactiva, junto con el motivo y el tiempo que tardó en comprobar cada carga de contenido. En [Identificación de los elementos eliminados](/cck/allowed-components#finding-out-what-was-removed) se enumeran las líneas. |
| Synced Objects, Enable Verbose Logging | Líneas que empiezan por `[sync]` sobre props y objetos de mundo sincronizados. Indican quién es su propietario y quién reclama la propiedad, las actualizaciones perdidas (`missed 1 relay(s), asking for a resync`) y las discrepancias entre un valor sincronizado y su parámetro del Animator. El mensaje de discrepancia termina con «so something is writing the parameter without going through the spawnable». |

Otras líneas se registran siempre. Conviene buscarlas si no aparece un avatar o su Lookalike.

| Línea del registro | Significado |
| --- | --- |
| `Blocked download for <asset id> - <reasons>` | Los filtros del jugador han bloqueado la descarga de un avatar. Los motivos aparecen con nombres como `Visibility`, `Explicit`, `MaxDownloadSize` o `MaxDecompressedSize`. |
| `Avatar announced for <name>: reason ..., avatar <id>, number <n>` | El servidor ha anunciado el avatar de un jugador. La línea termina con `, failed job <id>` cuando falla el procesamiento en el servidor. |
| `Lookalike for avatar <id> could not be read: <reason>` | No se pudo leer un archivo de Lookalike descargado (si falla la descarga, se registra `Unable to finish download job for lookalike/<id>`). Si ocurre durante la primera carga, el cliente local muestra la figura de sustitución para ese jugador. |
| `Lookalike for avatar <id> could not be created: <reason>` | Se leyó un archivo de Lookalike, pero no se pudo configurar un nivel de detalle. Se aplica la misma regla. |
| `Lookalike <key> cannot be worn: its file could not be loaded` (o `its rig could not be built`) | Falló Wear Lookalike. |

En [Lookalikes](/avatars/lookalikes#log-lines) se enumeran los motivos y en [Procesamiento en el servidor](/cck/content-filtering#server-processing), las líneas relacionadas con las subidas cuyo procesamiento ha fallado.

## Pruebas de builds locales [#testing-local-builds]

El botón Build & Test del CCK compila el contenido y entrega el paquete al juego en ejecución mediante un enlace `chilloutvr://test/...`, lo que permite probarlo sin subirlo. Funciona con avatares y mundos, y el HUD muestra «Loading local test avatar» o «Loading local test world». En la versión actual del juego, las pruebas locales de props no funcionan. El HUD muestra «Loading local test prop», pero el prop nunca llega a generarse y los demás jugadores no reciben nada. Es necesario subir el prop y generarlo (también funciona sin conexión a una instancia, véase [Generación de props sin conexión](#spawning-props-offline)).

Al cargar un mundo de prueba local, primero se interrumpe la conexión con la instancia actual. El jugador queda solo en una instancia de prueba local y la página de detalles de la instancia únicamente indica que no hay datos disponibles.

### Avatares de prueba locales y otros jugadores [#local-test-avatars-and-other-players]

Si se carga un avatar de prueba local en una instancia en línea, el juego comunica al servidor que se trata de una prueba local en vez de enviar el paquete. Los demás jugadores nunca descargan la build de prueba. Sus clientes muestran en su lugar la figura de sustitución con los colores del jugador (o su Lookalike, solo si el servidor lo envía), con el estado Incompatible debajo de la etiqueta de nombre.

Mientras se lleva un avatar de prueba local, el juego no envía sus Advanced Avatar Settings, por lo que nadie recibe los valores de sus parámetros. Los cambios de avatar tienen un límite de frecuencia. Si se compila y se prueba con demasiada frecuencia, el HUD muestra «Switching avatar too fast» junto con «Others still see your previous avatar».

Al volver a cargar el avatar mientras se lleva uno de prueba local, el juego lo carga de nuevo desde el mismo archivo del disco, en lugar de descargar el último avatar subido. Si el archivo ya no existe (el CCK elimina el paquete de prueba anterior al crear uno nuevo), no se vuelve a cargar nada y el registro lo indica. El juego distingue los paquetes de prueba locales por el nombre de archivo, el tamaño y la fecha y hora de la última escritura, por lo que una nueva compilación que produzca un paquete del mismo tamaño se carga como un paquete nuevo.

### Vista previa del Lookalike [#previewing-your-lookalike]

Wear Lookalike, en el panel Lookalike de la página de detalles de un avatar subido por el jugador, permite llevar el Lookalike de ese avatar en el propio cliente (véase [Lookalikes](/avatars/lookalikes#wearing-your-lookalike)). Para los demás jugadores cuenta como una prueba local. Ven la figura de sustitución con el estado Incompatible y el juego no envía ningún ajuste del avatar. Reload Avatar finaliza la vista previa al cargar el avatar que se llevaba antes. Cambiar de avatar también la finaliza.

## Generación de props sin conexión [#spawning-props-offline]

Es posible generar los props que ha subido el jugador sin estar conectado a una instancia, por ejemplo en un mundo de prueba local. Al generar un prop sin conexión a una instancia, el juego obtiene sus detalles de la API y lo genera únicamente en el cliente local. No se sincroniza nada y se considera que el jugador local ha generado el prop, por lo que se ejecuta para él la lógica exclusiva del propietario.

Si los servidores de ChilloutVR todavía están procesando el prop, el HUD muestra Prop is being processed. El prop se genera cuando termina el procesamiento, siempre que el jugador siga en el mismo mundo. Si el procesamiento ha fallado o está en pausa, el HUD muestra Cannot spawn prop junto con el motivo (véase [Procesamiento en el servidor](/cck/content-filtering#server-processing)).

Se aplican las comprobaciones habituales. El mundo debe admitir props, el filtro de contenido del jugador debe permitirlos, el mundo no debe ocultarlos para ese jugador y los props generados sin conexión también cuentan para el límite individual de props.

Los props sin conexión y los de una instancia nunca coexisten. El juego destruye los props generados sin conexión en cuanto el jugador se conecta a una instancia, y destruye los generados en una instancia cuando el jugador se desconecta de ella.

## Opciones de lanzamiento para pruebas [#launch-options-for-testing]

Las opciones de lanzamiento se configuran en las propiedades del juego en Steam. [ChilloutVR en Linux](/linux) recoge las opciones de video y VR.

| Opción de lanzamiento | Función |
| --- | --- |
| `--xrloader=mockhmd` | Inicia el juego en modo MockHMD. |
| `--safe-mode` | Carga el avatar y el mundo de inicio predeterminados en lugar de los del jugador, y desactiva el ajuste del servidor OSC. Es útil cuando el avatar o el mundo de inicio provocan el cierre inesperado del juego. Mantener pulsados Left Ctrl, Left Shift y S mientras el juego entra en el mundo después de iniciar sesión permite conseguir el mismo efecto para el avatar y el mundo sin utilizar la opción de lanzamiento. |
| `--profile=<name>` | Guarda los datos de inicio de sesión en un archivo separado para ese nombre de perfil, lo que permite mantener abierta una sesión de una cuenta de prueba además de la cuenta principal. Se eliminan los caracteres que no están permitidos en los nombres de archivo. |
| `--videoplayer-debug` | Activa el registro detallado del backend de video VLC, útil cuando falla el reproductor de video de un mundo. |
