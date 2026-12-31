---
title: "Capas"
description: "Capas de Unity reservadas por ChilloutVR, capas admitidas en props, tratamiento de las capas reservadas al cargar mundos, matriz de colisiones del mundo y capa exclusiva de cámara."
tags: [cck, layers, worlds, props, avatars, physics]
source: "ABI_RC.Core.CVRLayers (Assembly-CSharp.dll)"
sourceHash: "085a62459203"
---

ChilloutVR asigna un propósito específico a la mayoría de las 32 capas de Unity y cambia de capa los objetos cuyo tipo de contenido no admite la asignada. Esto afecta a la configuración de colisiones en los mundos, las barreras que solo detienen a los jugadores, los props que deben permanecer en una capa determinada y los objetos que solo deben verse en la cámara portátil.

## Tabla de capas [#the-layer-table]

El CCK registra los nombres de las capas en el administrador de etiquetas del proyecto. Siempre restablece los nombres de las capas 6 a 15 a los del CCK, mientras que las capas 16 a 31 conservan los nombres personalizados. Los scripts obtienen los números de capa de `CVRLayers` (`CVR.CVRLayers` en Lua, `CVRLayers` en el espacio de nombres `CVR` en WASM). Los nombres que usa para las capas 13 a 15 difieren de los del CCK, por lo que se recogen las dos denominaciones.

| Índice | Nombre en un proyecto del CCK | Nombre de `CVRLayers` en scripts | Función | Permitida en props |
|-------|-----------------------|---------------|----------------|---------------|
| 0 | `Default` | `Default` | Geometría general. Los objetos de capas no permitidas pasan a esta capa. | Sí |
| 1 | `TransparentFX` | `TransparentFX` | Capa integrada de Unity. | Sí |
| 2 | `Ignore Raycast` | `IgnoreRaycast` | Los rayos lanzados mediante consultas de física no detectan esta capa. En ella se encuentran los activadores de [Gravity Zone](/cck/components/gravity-zone). Las partículas de avatares y props nunca colisionan con ella. | Sí |
| 3 | (vacío) | `Layer3` | Sin uso en el juego. | No |
| 4 | `Water` | `Water` | Capa de los activadores de [Fluid Volume](/cck/components/fluid-volume). | Sí |
| 5 | `UI` | `UI` | Interfaz de mundos y props. La cámara portátil permite activar o desactivar esta capa de forma independiente. | Sí |
| 6 | `PassPlayer` | `PassPlayer` | Bloquea los objetos de `Default` y permite el paso de los jugadores. | Sí |
| 7 | `BlockPlayer` | `BlockPlayer` | Bloquea a los jugadores y permite el paso de los objetos de `Default`. | Sí |
| 8 | `PlayerLocal` | `PlayerLocal` | Avatar y colisiones del jugador local. | No |
| 9 | `PlayerClone` | `PlayerClone` | Reservada por el juego. | No |
| 10 | `PlayerNetwork` | `PlayerNetwork` | Avatares de los demás jugadores. | No |
| 11 | `MirrorReflection` | `MirrorReflection` | Forma parte del preajuste Reflect Players de los espejos. La cámara del jugador también renderiza esta capa. | Sí |
| 12 | `Camera Only` | `CameraOnly` | Visible desde la cámara portátil y oculta a la vista directa del jugador (véase más adelante). | Sí |
| 13 | `CVRReserved1` | `CVRReserved2` | Volumen de posprocesado del propio juego. | No |
| 14 | `CVRReserved2` | `CVRReserved3` | Espejos del mundo, para evitar que se reflejen entre sí. | No |
| 15 | `CVRReserved3` | `UIInternal` | Menús y demás interfaces internas del juego. | No |
| 16 a 31 | `CVRContent1` a `CVRContent16` | `CVRContent1` a `CVRContent16` | De uso libre en mundos y sujetas a la matriz de colisiones personalizada. | No |

Los ajustes de física del juego determinan directamente el comportamiento de `PassPlayer` y `BlockPlayer`, sin necesidad de un componente. La cámara en tercera persona atraviesa `PassPlayer` y las capas 2, 4 y 8 a 14.

## Avatares [#avatars]

Las capas de los avatares se asignan por completo durante el filtrado de cada copia. Todos sus GameObjects pasan a `PlayerLocal` (8) si corresponden al avatar local o a `PlayerNetwork` (10) si pertenecen a otro jugador. Un [Lookalike](/avatars/lookalikes) o la figura de sustitución que aparece en lugar del avatar usa las mismas capas: `PlayerLocal` (8) para la figura que lleva el jugador local mientras se carga su avatar o mientras previsualiza su Lookalike, y `PlayerNetwork` (10) para las de los demás jugadores. El juego coloca la vista previa del avatar en los menús en `Camera Only` (12) y la cámara de vista previa renderiza únicamente esa capa. La vista previa del Lookalike en los detalles del avatar funciona del mismo modo.

## Props [#props]

Los props solo admiten las capas 0, 1, 2, 4, 5, 6, 7, 11 y 12. Al cargar un prop, todos los objetos de otras capas pasan a `Default`. Este ajuste se realiza una sola vez sobre el prop tal como se creó, por lo que las capas que un script asigne después no se vuelven a comprobar.

La versión actual del juego incluye `MirrorReflection` en esa lista, aunque las notas de versiones anteriores la omitían.

## Mundos [#worlds]

Los mundos admiten todas las capas excepto las cuatro que el juego reserva para uso interno: 9 (`PlayerClone`), 13, 14 y 15. En los scripts, `CVRLayers.IsInternalLayer(layer)` devuelve `true` únicamente para esas capas. Al cargar un mundo, todos los objetos que las usen pasan a `Default`, tanto en la escena como en los prefabs que se generen más adelante y en los prototipos de árboles del terreno. El propio componente de espejo asigna la capa 14 a los espejos del mundo (véase [CVR Mirror](/cck/components/cvr-mirror)).

Lua aplica la misma regla durante la ejecución. Si se asigna una capa interna a `GameObject.layer`, se lanza la excepción `InternalLayerUsedException`. Desde Lua se puede asignar cualquier otra capa, incluso en props y avatares, porque las comprobaciones de esos dos tipos de contenido solo tienen lugar durante la carga. La escritura de `GameObject.layer` desde WASM carece de esa comprobación. En scripts de mundos y props se puede asignar cualquier capa a los objetos del propio contenido, por lo que conviene comprobarla con `CVRLayers.IsInternalLayer` antes de asignarla. En un script de avatar, la escritura lanza una excepción, como cualquier llamada que incluya una comprobación de acceso (véase [Permisos](/wasm/permissions#avatar-scripts)).

## Matriz de colisiones [#the-collision-matrix]

El juego solo permite modificar las colisiones en las que interviene al menos una capa de contenido (16 a 31). Las colisiones entre las capas 0 a 15 se rigen siempre por los ajustes de física del juego y son inalterables.

Sin una matriz personalizada, todas las capas colisionan con las capas 16 a 31, salvo `UI` (5) y `UIInternal` (15). Al activar Use Advanced Settings y Use Custom Collision Matrix en [CVR World](/cck/components/cvr-world), el juego aplica `collisionMatrix` para esos pares. El CCK la rellena con los ajustes de Physics del proyecto mediante Capture Collision Matrix. Antes de subir el contenido, se configura la matriz en Project Settings de Unity y se captura.

| Fila de la matriz | Efecto en el juego |
|------------|----------------|
| Cualquier capa con una de las capas 16 a 31 | Colisionan o no según la configuración de la tabla. |
| `PlayerLocal` (8) con una de las capas 16 a 31 | También determina si el controlador del jugador local y la cámara en tercera persona colisionan con esa capa de contenido. |
| Pares entre las capas 0 a 15 | Se ignoran. Se conservan los ajustes del juego. |

La matriz se aplica al cargar el mundo y se restablece a la predeterminada al cargar un mundo sin ajustes avanzados.

## Cámaras y capa Camera Only [#cameras-and-the-camera-only-layer]

Si el mundo dispone de una cámara de referencia, el juego ignora su máscara de descarte. La cámara del jugador renderiza todas las capas excepto la 12 (`Camera Only`), la 13 y la 15. En ausencia de una cámara de referencia, se usa la máscara predeterminada, que también excluye esas tres capas. El posprocesado de la cámara del jugador incluye siempre el volumen del juego situado en la capa 13 y nunca tiene en cuenta los volúmenes de la capa 12.

La cámara portátil toma como base la máscara de la cámara del jugador, añade la capa 12 y elimina la 15. Dispone de controles independientes para activar o desactivar `UI` (5), `PlayerLocal` (8), `PlayerClone` (9) y `PlayerNetwork` (10), y tiene en cuenta los volúmenes de posprocesado de la capa 12. La cámara de trayectoria también añade la capa 12 y excluye la 5 y la 15.

Así, los elementos de `Camera Only` solo se ven en la cámara portátil y en su modo de trayectoria. Algunos usos son los elementos auxiliares ocultos, los fondos para fotografías o los volúmenes de posprocesado exclusivos para las capturas. Los espejos reflejan esta capa únicamente si su máscara de reflexión la incluye, algo que el CCK señala mediante una advertencia.

## Documentación relacionada [#related]

[Filtrado de contenido](/cck/content-filtering) describe las fases de carga que reasignan las capas de los objetos. [CVR Mirror](/cck/components/cvr-mirror) explica el tratamiento de las capas por parte de los espejos.
