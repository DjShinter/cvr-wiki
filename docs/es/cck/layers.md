---
title: "Capas"
description: "Capas de Unity reservadas por ChilloutVR, capas disponibles para props, tratamiento de capas reservadas al cargar mundos, matriz de colisiones y capa exclusiva de cámara."
tags: [cck, layers, worlds, props, avatars, physics]
source: "ABI_RC.Core.CVRLayers (Assembly-CSharp.dll)"
sourceHash: "f09bd8328f57"
---

ChilloutVR asigna una función fija a la mayoría de las 32 capas de Unity y reasigna los objetos que están en capas no permitidas para su tipo de contenido. Estas reglas afectan a las colisiones de los mundos, las barreras que solo detienen a los jugadores, los props que necesitan una capa específica y los objetos que solo debe ver la cámara portátil.

## Tabla de capas [#the-layer-table]

El CCK escribe los nombres de las capas en el administrador de etiquetas del proyecto. Siempre restablece los nombres de las capas 6 a 15 a los del CCK y conserva los nombres personalizados de las capas 16 a 31. Las constantes del juego en `ABI_RC.Core.CVRLayers` tienen nombres distintos para las capas 13 a 15. La tabla recoge ambas denominaciones.

| Índice | Nombre en un proyecto del CCK | Constante del juego | Función | Permitida en props |
|-------|-----------------------|---------------|----------------|---------------|
| 0 | `Default` | `Default` | Geometría general. Aquí se reasignan los objetos que usan capas no permitidas. | Sí |
| 1 | `TransparentFX` | `TransparentFX` | Capa integrada de Unity. | Sí |
| 2 | `Ignore Raycast` | `IgnoreRaycast` | No recibe impactos de raycasts. Contiene los activadores de [Gravity Zone](/cck/components/gravity-zone). Las partículas de avatares y props nunca chocan con ella. | Sí |
| 3 | (vacío) | `Layer3` | Sin uso en el juego. | No |
| 4 | `Water` | `Water` | Contiene los activadores de [Fluid Volume](/cck/components/fluid-volume). | Sí |
| 5 | `UI` | `UI` | Interfaz de mundos y props. La cámara portátil tiene un interruptor propio para esta capa. | Sí |
| 6 | `PassPlayer` | `PassPlayer` | Bloquea a `Default` y permite el paso de jugadores. | Sí |
| 7 | `BlockPlayer` | `BlockPlayer` | Bloquea a los jugadores y permite el paso de `Default`. | Sí |
| 8 | `PlayerLocal` | `PlayerLocal` | Avatar y colisiones del jugador local. | No |
| 9 | `PlayerClone` | `PlayerClone` | Reservada por el juego. | No |
| 10 | `PlayerNetwork` | `PlayerNetwork` | Avatares de otros jugadores. | No |
| 11 | `MirrorReflection` | `MirrorReflection` | Parte del preajuste **Reflect Players** de los espejos. La cámara del jugador también la renderiza. | Sí |
| 12 | `Camera Only` | `CameraOnly` | Visible en la cámara portátil y fuera de la vista directa del jugador, como se explica más adelante. | Sí |
| 13 | `CVRReserved1` | `CVRReserved2` | Volumen de posprocesado del juego. | No |
| 14 | `CVRReserved2` | `CVRReserved3` | Espejos del mundo, para que no se reflejen entre sí. | No |
| 15 | `CVRReserved3` | `UIInternal` | Menús y otras interfaces internas del juego. | No |
| De 16 a 31 | De `CVRContent1` a `CVRContent16` | De `CVRContent1` a `CVRContent16` | De uso libre en mundos, sujetas a la matriz de colisiones personalizada. | No |

El comportamiento de `PassPlayer` y `BlockPlayer` depende de los ajustes de física del juego. Como esos ajustes no forman parte del código, la referencia son las notas de la versión. Desde 2024r174, `PassPlayer` también colisiona con `Ignore Raycast` y los menús del juego ya no colisionan con ninguna de las dos capas, por lo que una barrera en ellas no interfiere con el menú. La cámara en tercera persona atraviesa `PassPlayer` y las capas 2, 4 y 8 a 14.

## Avatares [#avatars]

Los avatares no pueden elegir sus capas. Cuando se filtra una copia del avatar, cada GameObject pasa a `PlayerLocal` (8) si es el avatar local o a `PlayerNetwork` (10) si es remoto. El avatar sustituto que se muestra al bloquear un avatar usa las mismas capas. La vista previa del avatar en los menús se coloca en `Camera Only` (12) y la cámara de vista previa solo renderiza esa capa.

## Props [#props]

Los props solo pueden usar las capas 0, 1, 2, 4, 5, 6, 7, 11 y 12 (máscara `6391` en `ABI_RC.Core.Util.ContentFiltering.ComponentHandlers`). Al filtrar el paquete de un prop, el juego mueve a `Default` todos los objetos que estén en otra capa. La comprobación se realiza una sola vez en el prefab y cubre todos los objetos que lo componen.

La versión actual incluye `MirrorReflection` en la lista, aunque las notas de versiones anteriores no la mencionaban.

## Mundos [#worlds]

Los mundos pueden usar todas las capas salvo las cuatro que el juego considera internas: 9 (`PlayerClone`), 13, 14 y 15. `CVRLayers.IsInternalLayer` devuelve `true` para esas cuatro capas. Cuando se carga un mundo, los objetos de esas capas pasan a `Default`, tanto en la escena como en los prefabs que generará el mundo y en los prototipos de árboles del terreno. El componente de espejo coloca los espejos del mundo en la capa 14. Véase [CVR Mirror](/cck/components/cvr-mirror).

Lua aplica la misma regla durante la ejecución. Asignar una capa interna a `GameObject.layer` lanza `InternalLayerUsedException`. Lua puede asignar cualquier otra capa, incluso en props y avatares, porque las comprobaciones específicas de esos contenidos solo se ejecutan al cargarlos.

## Matriz de colisiones [#the-collision-matrix]

El juego solo cambia las colisiones que afectan al menos a una capa de contenido (16 a 31). Las colisiones entre las capas 0 a 15 siguen siempre los ajustes de física del juego y no se pueden modificar.

Sin una matriz personalizada, todas las capas colisionan con las capas 16 a 31 salvo `UI` (5) y `UIInternal` (15). Si **Use Advanced Settings** y **Use Custom Collision Matrix** están activados en [CVR World](/cck/components/cvr-world), esos pares se rigen por `collisionMatrix`. El CCK toma los valores de los ajustes de física del proyecto al ejecutar Capture Collision Matrix. Antes de publicar, se configura la matriz en Project Settings de Unity y se captura con esa opción.

| Fila de la matriz | Efecto en el juego |
|------------|----------------|
| Cualquier capa con una de las capas 16 a 31 | El juego configura `Physics.IgnoreLayerCollision` según la tabla. |
| `PlayerLocal` (8) con una de las capas 16 a 31 | También determina si el controlador del jugador local y la cámara en tercera persona colisionan con la capa de contenido. |
| Pares entre las capas 0 a 15 | Se ignoran y se conservan los ajustes del juego. |

La matriz se aplica al cargar el mundo y vuelve a los valores predeterminados al cargar un mundo sin ajustes avanzados.

## Cámaras y capa Camera Only [#cameras-and-the-camera-only-layer]

Si el mundo tiene una cámara de referencia, el juego ignora su máscara de exclusión. La cámara del jugador renderiza todas las capas salvo la 12 (`Camera Only`), la 13 y la 15. Si falta la cámara de referencia, se aplica la máscara predeterminada, que excluye esas mismas tres capas. El posprocesado de la cámara del jugador siempre incluye el volumen del juego de la capa 13 y nunca lee los volúmenes de la capa 12.

La cámara portátil parte de la máscara del jugador, añade la capa 12 y retira la 15. Tiene sus propios interruptores para `UI` (5), `PlayerLocal` (8), `PlayerClone` (9) y `PlayerNetwork` (10), y lee los volúmenes de posprocesado de la capa 12. La cámara de trayectoria también añade la capa 12 y excluye las capas 5 y 15.

Por tanto, el contenido de `Camera Only` solo se ve con la cámara portátil y su modo de trayectoria. Puede incluir elementos auxiliares ocultos, fondos para fotos o un volumen de posprocesado exclusivo para capturas. Los espejos solo reflejan la capa si está en su máscara de reflexión, en cuyo caso el CCK muestra un aviso.

## Documentación relacionada [#related]

[Filtrado de contenido](/cck/content-filtering) describe las fases de carga que mueven los objetos entre capas. [CVR Mirror](/cck/components/cvr-mirror) explica cómo se gestionan las capas en los espejos.

## Código fuente [#source]

`ABI_RC.Core.CVRLayers`, `ABI_RC.Core.Util.ContentFiltering.ComponentHandlers`, `ABI.CCK.Components.CVRWorld`, `ABI_RC.Core.Player.PlayerSetup` y `ABI_RC.Systems.Camera.PortableCamera` en `Assembly-CSharp.dll`.
