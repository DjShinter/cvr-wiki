---
title: "Límites de contenido"
description: "Todos los límites estrictos que aplica la versión actual del juego al cargar avatares, props y mundos, con sus valores y las consecuencias de superarlos."
tags: [cck, avatars, props, worlds, limits, reference]
source: "ABI_RC.Core.Util.ContentFiltering.ContentFilter (Assembly-CSharp.dll)"
sourceHash: "1c1a7abab867"
---

Antes de mostrar un avatar, un prop o un mundo, el juego elimina los componentes que no admite y aplica varios límites fijos. Esta página recoge esos límites por tipo de contenido para evitar configuraciones que solo funcionen en el editor.

Todos los datos se comprobaron en la versión pública con ID de compilación 27800784 (31 de diciembre de 2026). Las filas sobre el inicio de scripts corresponden a la versión con soporte para scripts (public-scripting, compilación 27800895). La lista de componentes que puede contener cada tipo de contenido se recoge en [Componentes permitidos](/cck/allowed-components).

## Aplicación de los límites [#how-limits-are-applied]

El juego comprueba todos los componentes bajo la raíz del contenido, incluidos los de objetos inactivos, en el orden en que los devuelve `GetComponentsInChildren` de Unity (recorrido en profundidad, según el orden de la jerarquía). Si un componente no supera una comprobación, se elimina junto con todos los componentes del mismo GameObject que dependan de él mediante `[RequireComponent]`. Al alcanzar un límite de cantidad, se conservan los primeros componentes de ese recorrido y se eliminan los siguientes. Por ejemplo, una fuente situada en un objeto hijo profundo o posterior en la jerarquía puede desaparecer.

Los límites de cantidad se aplican en cada cliente al generar cada copia de un avatar o prop, de modo que todas las copias están sujetas a los mismos valores. El jugador no recibe ningún aviso cuando se elimina un componente. Para identificar los elementos eliminados, se activa Enable Verbose Logging en Content Filter dentro de los ajustes Experimental y se consulta el registro, tal como se describe en [Identificación de los elementos eliminados](/cck/allowed-components#finding-out-what-was-removed).

## Avatares [#avatars]

| Límite | Valor | Consecuencias de superarlo |
|-------|-------|----------------------|
| Fuentes de audio | 100 por avatar | Se elimina el componente `AudioSource` número 101 y todos los posteriores. |
| Filtros de audio | 100 por avatar | Se cuentan los seis componentes de filtro de audio de Unity y `SteamAudioSource`. Los que exceden el límite se eliminan. |
| Punteros y activadores activos | 256 en el avatar local, 64 en cada avatar remoto | Se retira del registro el elemento del avatar que lleva más tiempo registrado para dejar espacio. Véase [Punteros y activadores](#pointers-and-triggers). |
| Cámaras | Requieren Target Texture | Se elimina toda cámara sin textura de destino. La profundidad se limita al intervalo de 1 a 99. |
| `RectTransform` | No permitido | Se elimina todo el GameObject, incluidos sus hijos, porque el filtro destruye el GameObject de una transformación no permitida. |
| Capas | Fijadas por el juego | Todos los objetos pasan a la capa 8 (PlayerLocal) si pertenecen al avatar local y a la 10 (PlayerNetwork) si pertenecen a los avatares de otros jugadores. |
| Etiquetas | Se restablecen | Todos los GameObjects pasan a `Untagged`. |
| Orden de renderizado | Capa de ordenación predeterminada, orden máximo de 1 | Se restablece `sortingLayerID` y se limita `sortingOrder` a 1. |
| Colisionadores que no sean de activación | Bajo el hueso de la cadera del avatar local | Se eliminan los que no cumplen esta condición. A los que se conservan se les añade un `Rigidbody` cinemático si carecen de él. Esta regla no afecta a los colisionadores de activación del avatar local. |
| Colisión de partículas | Nunca colisionan con la capa 2 (Ignore Raycast) | Se quita la capa de `collidesWith` y se limita `colliderForce` a 1 000 000. |
| Inicio de scripts | 30 segundos | En la versión con soporte para scripts, los scripts de Lua y WASM del avatar deben completar su inicialización en 30 segundos. De lo contrario, el avatar no se carga en ese cliente y el registro muestra `Async tasks of ... did not finish in 30 seconds`. El jugador que lo observa ve la figura de sustitución como un holograma rojo y el estado Failed to load en la etiqueta de nombre de quien lleva el avatar. Si ocurre en el cliente local, el propio jugador lleva esa figura roja. Una excepción durante la inicialización de un script de Lua también impide que se cargue el avatar. Un error de inicialización de WASM solo se anota en el registro y el avatar se carga con los scripts de WASM detenidos. |
| Parámetros sincronizados | 3200 bits | Los parámetros que exceden el presupuesto permanecen locales, sin ningún aviso. Véase [Sincronización y perfiles de AAS](/avatars/aas-bookkeeping/). |

Los componentes permitidos únicamente en el avatar local, como [FPR Exclusion](/cck/components/fpr-exclusion) y [CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger), se eliminan de las copias que ven los demás jugadores.

## Props [#props]

| Límite | Valor | Consecuencias de superarlo |
|-------|-------|----------------------|
| Fuentes de audio | 100 por prop | Se eliminan los componentes `AudioSource` posteriores al límite. |
| Filtros de audio | 100 por prop | Se cuentan del mismo modo que en los avatares. |
| Reproductores de video | 1 por prop | Solo se conserva el primer [CVR Video Player](/cck/components/cvr-video-player). |
| Punteros y activadores activos | 64 por prop | Se retira del registro el elemento del prop que lleva más tiempo registrado. |
| Componentes Canvas | Solo World Space | Un `Canvas` en modo Screen Space Overlay o Screen Space Camera se elimina junto con su GameObject y sus hijos. |
| Cámaras | Requieren Target Texture | Se elimina toda cámara sin textura de destino. La profundidad se limita al intervalo de 1 a 99. |
| Capas | 0, 1, 2, 4, 5, 6, 7, 11 y 12 | Cualquier otra capa se cambia a 0 (Default). |
| Etiquetas | Se restablecen | Todos los GameObjects pasan a `Untagged`. |
| Orden de renderizado | Capa de ordenación predeterminada, orden máximo de 1 | Se aplica la misma regla que en los avatares. |
| Raíces de contenido anidadas | No permitidas | El [CVR Spawnable](/cck/components/cvr-spawnable) de la raíz representa el propio prop. Si hay otro `CVRSpawnable` o un `CVRAvatar` dentro del prop, se elimina ese componente. |
| [CVR Interactable](/cck/components/cvr-interactable) | Solo activadores de props | Se eliminan los activadores que no figuren en la lista de props, todas las acciones pasan a Local Not Networked y se eliminan las operaciones Spawn Object. |
| Scripts de Lua con Local Only | Solo para quien generó el prop | Un [CVR Lua Client Behaviour](/cck/components/cvr-lua-client-behaviour) con Local Only activado se elimina para todos los jugadores excepto para quien generó el prop. |
| Colisión de partículas | Igual que en los avatares | Se quita la capa 2 y se limita `colliderForce` a 1 000 000. |
| Inicio de scripts | 30 segundos | Se aplica la misma regla que en los avatares, con una comprobación en cada cliente. Si ocurre en el propio cliente de quien generó el prop, su HUD muestra Prop Failed to Load con el motivo Async Error y el prop se elimina para todos. Si ocurre en el cliente de otro jugador, el prop simplemente no aparece y nadie recibe un mensaje. La lista de props del Quick Menu lo marca como `Prop failed to load` cuando está configurada para mostrar todos los props conocidos, incluidos los que no se han generado. |
| Valores sincronizados y sincronizaciones secundarias | 160 bytes, como máximo 160 entradas en cada lista | Primero se cuentan los valores sincronizados y después las sincronizaciones secundarias. A partir de la primera entrada que no cabe, ninguna de las siguientes se sincroniza y el registro muestra `<prop name> is over the sync limit, only the first <n> of its <total> sync values will sync` (o el equivalente para las sincronizaciones secundarias). Una lista con más de 160 entradas se descarta por completo. Véase [CVR Spawnable](/cck/components/cvr-spawnable). |

Las capas admitidas son Default (0), TransparentFX (1), Ignore Raycast (2), Water (4), UI (5), PassPlayer (6), BlockPlayer (7), MirrorReflection (11) y CameraOnly (12).

## Mundos [#worlds]

| Límite | Valor | Consecuencias de superarlo |
|-------|-------|----------------------|
| Fuentes de audio, filtros y reproductores de video | Sin límite | No hay restricciones de cantidad para los mundos. |
| Punteros y activadores activos | Plazas disponibles hasta 4096 | Los mundos carecen de un límite por contenido y comparten el máximo de la escena con todos los avatares y props. |
| Capas reservadas | 9, 13, 14 y 15 | Los objetos de PlayerClone (9), las dos capas reservadas de CVR (13 y 14) o UIInternal (15) pasan a la capa 0. Los prefabs de árboles de un `Terrain` reciben el mismo tratamiento. |
| Etiquetas | Se restablecen | Todos los GameObjects pasan a `Untagged`. |
| Cámaras | Profundidad de 1 a 99 | La profundidad se limita a ese intervalo. Las cámaras sin Target Texture se conservan deshabilitadas. |
| `CVRWorld` | Exactamente uno, obligatorio | Si la escena carece de [CVR World](/cck/components/cvr-world), no se carga y el registro muestra `The world scene has no CVRWorld!`. |
| [Game Instance Controller](/cck/components/game-instance-controller) | 5 por mundo, 16 equipos por controlador | Si un controlador tiene más de 16 equipos, se elimina al cargar el mundo. Una vez registrados cinco controladores, el juego ignora los demás y registra `Ignoring game instance controller <id>, the world already has 5`. |
| Factor de LOD | 2 con un campo de visión de 60 grados | Se establece en cada carga del mundo mediante `2 * tan(fov / 2) / tan(30)`, en función del campo de visión de la cámara activa. |
| Tamaño de descarga y tamaño descomprimido | No se aplican | Los límites de tamaño establecidos por los espectadores solo afectan a avatares y props. |

## Sonidos puntuales [#one-shot-sounds]

[CVR Particle Sound](/cck/components/cvr-particle-sound) y [Gun Controller](/cck/components/gun-controller) reproducen sus clips como sonidos puntuales. El juego limita por categoría cuántos pueden reproducirse simultáneamente en todo el contenido cargado.

| Categoría | Sonidos simultáneos |
|----------|----------------|
| Avatares | 10 |
| Props | 25 |
| Mundos | 50 |

Cuando una categoría alcanza su límite, el juego busca otro avatar, prop o mundo de esa categoría que tenga más sonidos puntuales de los que tendría el solicitante al añadir el nuevo. Si lo encuentra, detiene el sonido más antiguo del contenido que acumula más sonidos y reproduce el nuevo. Si no lo encuentra, descarta el nuevo sonido. Un sonido que aún espera el tiempo correspondiente a la velocidad del sonido ya ocupa una plaza. Cada plaza se libera en cuanto el sonido deja de reproducirse o cuando transcurre, desde el inicio programado, la duración del clip dividida por el valor absoluto del tono (con un mínimo de 0,1) más un segundo, según qué condición ocurra primero. Si se destruye el componente de sonido de partículas o el arma que inició un sonido, este se detiene.

En la práctica, un solo avatar no puede acaparar todas las plazas e impedir que los demás las usen. Cada cliente reproduce como máximo 10 sonidos puntuales de avatares a la vez, compartidos entre todos los avatares cargados. Conviene usar clips cortos y evitar disparar muchos a la vez, ya que algunos podrían interrumpirse o no llegar a oírse.

## Punteros y activadores [#pointers-and-triggers]

[CVR Pointer](/cck/components/cvr-pointer) y los componentes activadores ya no utilizan colisionadores de Unity. El juego registra todos los punteros y activadores habilitados en su propio sistema de contactos, que tiene una capacidad fija.

| Límite | Valor | Consecuencias de superarlo |
|-------|-------|----------------------|
| Contactos en la escena | 4096 | Una vez llena la escena, los punteros y activadores que se habilitan después quedan sin registrar. |
| Avatar local | 256 | Al habilitar otro, se retira del registro el contacto más antiguo de ese avatar. |
| Avatares de otros jugadores | 64 por avatar | Se aplica la misma regla de retirada. |
| Cada prop | 64 | Se aplica la misma regla de retirada. |
| Mundo | Sin límite propio | Solo está sujeto al máximo total de 4096. |
| Punteros que el juego añade a los jugadores | No se cuentan por avatar | Los punteros automáticos Head, Hand, Finger, Foot, Torso y Mouth pertenecen al jugador. Quedan fuera del límite de 256 o 64 por avatar, pero cuentan para el total de 4096. |
| Tipos por activador | 16 | Solo se usan las primeras 16 entradas de tipos admitidos por el activador. Si este dispone de una lista de punteros permitidos, esta sustituye a la de tipos y también se limita a 16 entradas. |
| Punteros de partículas | 2 contactos por puntero | Un puntero situado en un Particle System entra en contacto con los activadores mediante un máximo de 2 partículas simultáneas. Toma hasta 2 partículas de cada evento Enter del módulo Trigger del sistema de partículas, coloca una esfera en la posición de cada una, con un tamaño igual al de la partícula multiplicado por Radius Scale del módulo Trigger, y la mantiene activa durante 10 fotogramas. |
| Solapamientos comprobados | 512 por fotograma | El juego comprueba como máximo 512 solapamientos entre punteros y activadores por fotograma en toda la escena. Los que ya estaban en contacto conservan su plaza. Los nuevos que exceden el límite no se detectan en ese fotograma. |

Solo cuentan los contactos habilitados. Si se retira un puntero del registro, permanece fuera hasta que se desactiva y se vuelve a activar su GameObject o componente. Las etiquetas se comparan en minúsculas, por lo que `Hand` y `hand` coinciden.

## Renderizado y texturas [#rendering-and-textures]

| Ajuste | Valor | Efecto |
|---------|-------|--------|
| Pesos de deformación por huesos | 4 huesos por vértice | Los dos niveles de calidad incluidos en el juego (Low PC y High PC) usan cuatro pesos por vértice, por lo que se descartan los posteriores al cuarto. |
| Carga progresiva de mipmaps | Activada de forma predeterminada | El presupuesto de texturas es el 80 % de la memoria de la tarjeta gráfica en MB. Si es inferior a 2048 MB, se desactiva la carga progresiva. Los jugadores pueden desactivarla en los ajustes experimentales. |
| Reducción del nivel de mipmap | 2 como máximo | Los ajustes de calidad del juego permiten reducir una textura como máximo dos niveles de mipmap. |
| Cola de renderizado de etiquetas de nombre | 3010 | El texto de las etiquetas de nombre, las placas de indicadores y los globos de chat se dibujan en la cola 3010. Un material con una cola superior se dibuja después y puede taparlos. |
| Profundidad de cámara | De 1 a 99 | Se aplica a las cámaras de todos los tipos de contenido. |

La carga progresiva de mipmaps solo afecta a las texturas importadas con Streaming Mipmaps activado. Los pesos de deformación por huesos y la reducción del nivel de mipmap se rigen directamente por los ajustes de calidad del juego, sin intervención de un script.

## Escalado del jugador y límites del mundo [#player-scaling-and-world-bounds]

| Límite | Valor | Consecuencias de superarlo |
|-------|-------|----------------------|
| Altura del avatar ajustada por quien lo lleva | De 0,2 m a 5 m | El escalado mediante gestos y el menú se restringe a este intervalo. |
| Altura del avatar establecida desde cualquier otro origen | De 0,01 m a 10 000 m | Las alturas establecidas mediante OSC o por el propio juego se limitan a este intervalo. |
| Distancia al origen del mundo | 50 000 m | Se rechaza todo teletransporte o desplazamiento que lleve al jugador más allá del límite. Intentar sentarse en un asiento situado fuera del límite no tiene efecto, y si un jugador acaba fuera del límite, reaparece. |

La altura de reaparición se comprueba por separado, como se describe en [CVR World](/cck/components/cvr-world).

## Límites establecidos por los espectadores [#limits-viewers-set]

La eliminación de algunos elementos depende de la configuración de quien observa el contenido. En los ajustes del filtro de contenido, cada jugador decide, por separado para los amigos y los demás jugadores, si se eliminan de avatares y props categorías como el audio, los filtros de audio, el audio de largo alcance, las partículas, las cámaras, las luces, los colisionadores, los huesos dinámicos, los scripts o los shaders personalizados. En [Componentes permitidos](/cck/allowed-components) se indica la categoría de cada componente. La categoría de audio de largo alcance no elimina componentes, sino que marca el audio de avatares y props como de corto alcance, tal como se describe en [Filtrado de contenido](/cck/content-filtering#audio).

Cada jugador dispone además de dos límites de tamaño, configurables por separado para avatares y props: un tamaño de descarga de 200 MB de forma predeterminada y un tamaño descomprimido de 500 MB de forma predeterminada. El tamaño de descarga corresponde al tamaño del archivo. El tamaño descomprimido es el valor que los servidores de ChilloutVR notifican para el contenido subido y que las notas de la versión 2026.6.0 describen como una estimación del uso de memoria. El juego comprueba primero el tamaño de descarga. El contenido subido para el que no se haya notificado un tamaño descomprimido siempre supera la segunda comprobación. Un límite de 0 indica que no hay límite. Si un jugador había elegido un límite con el antiguo ajuste de tamaño único (Max Avatar Size o Max Prop Size), se conserva como límite de descarga. Para los demás jugadores, el límite de descarga inicial es de 200 MB y, para todos, el límite de tamaño descomprimido inicial es de 500 MB.

Hay algunas excepciones. Los límites del jugador local nunca se aplican a su propio avatar, incluidos los de Build & Test, ni a los avatares o props cuya visualización haya forzado mediante la moderación personal. Los mundos carecen de límites de tamaño.

Si un avatar supera cualquiera de los límites de otro jugador, el cliente de ese jugador no lo descarga. Muestra su [Lookalike](/avatars/lookalikes), si dispone de uno y el jugador tiene activada la visualización de Lookalikes para quien lleva el avatar, o bien la figura de sustitución. La etiqueta de nombre de quien lleva el avatar muestra el estado Download size o Decompressed size. Para saber qué límite impidió la descarga del avatar, se busca `Blocked download for <avatar id> - MaxDownloadSize` (o `MaxDecompressedSize`) en el registro del jugador que lo observa.

Un prop que supere un límite no se genera en el cliente de ese jugador. Cuando la lista de props de su Quick Menu está configurada para mostrar todos los props conocidos, incluidos los que no se han generado, lo marca con `Prop was filtered: Blocked by Download Size` (o `Blocked by Decompressed Size`). Los props propios están sujetos a los límites locales siempre que esté activado su filtrado (`PlayerLocalPropFiltering`, activado de forma predeterminada). En ese caso, la solicitud para generar el prop incluye los límites locales de props. Si el prop supera alguno de ellos, la solicitud se rechaza y el HUD muestra Prop spawn refused junto con «Over your max download size» o «Over your max decompressed size». Si un prop propio llega de todos modos y excede un límite, se elimina. El HUD muestra Your prop was removed y Blocked by Download Size o Blocked by Decompressed Size. Cuando el ajuste está desactivado, los props propios quedan exentos de ambos límites.

La opción experimental Advanced Safety (desactivada de forma predeterminada y excluida para los amigos salvo que el jugador la active también para ellos) añade sus propios límites a avatares y props. Los valores predeterminados son los siguientes.

| Límite de Advanced Safety | Valor predeterminado |
|-----------------------|---------|
| Transformaciones | 3000 |
| Profundidad de la jerarquía | 50 |
| Fuentes de audio | 128 |
| Cuerpos rígidos | 32 |
| Restricciones | 512 |
| Colisionadores | 256 |
| Componentes Animator | 64 |
| Luces (sin contar las marcadas como Not Important) | 2 |
| Partículas | 1 000 000 |
| Cintas de partículas | 10 000 |
| Mallas | 100 |
| Polígonos | 2 000 000 |
| Proyectores | 20 |

Con Advanced Safety activado, el juego limita también las ráfagas de partículas a 10 000, las formas de colisión de partículas a 256, los polígonos de partículas de malla a 100 000, los materiales a 750 y los valores de Spring Joint a 512 000. Da prioridad a los componentes de objetos activos y situados cerca de la raíz de la jerarquía y elimina los demás.

## Límites de las notas de versiones anteriores [#limits-from-older-release-notes]

Algunos límites anunciados en versiones anteriores ya no están presentes en la versión actual. El máximo de 1000 renderizadores por avatar y por prop (2025r181) ha dejado de aplicarse. La versión actual del juego solo limita los renderizadores mediante los límites opcionales de Advanced Safety descritos anteriormente. También se ha retirado la regla de RectMask2D para props (uno por prop con hasta 250 renderizadores bajo él, de 2022r170). Ahora `RectMask2D` está permitido en props y mundos. El límite de 256 punteros anunciado para avatares en 2026r181 solo se aplica al avatar local. Los avatares de los demás jugadores tienen un límite de 64.

## Documentación relacionada [#related]

[Componentes permitidos](/cck/allowed-components) recoge los componentes que pueden conservarse en el contenido. [Filtrado de contenido](/cck/content-filtering) explica los ajustes del filtro de los jugadores, y [Límites de WASM](/wasm/limits) describe los presupuestos de los scripts.
