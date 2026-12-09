---
title: "Límites de contenido"
description: "Límites estrictos que impone la versión actual del juego al cargar avatares, props y mundos, con sus valores y las consecuencias de superarlos."
tags: [cck, avatars, props, worlds, limits, reference]
source: "ABI_RC.Core.Util.ContentFiltering.ContentFilter (Assembly-CSharp.dll)"
sourceHash: "42c587c92313"
---

Antes de mostrar un avatar, prop o mundo, el juego lo pasa por un filtro de contenido que elimina los componentes no permitidos y aplica límites fijos. Estos límites permiten determinar si una configuración que funciona en el editor se conservará al cargar el contenido en el juego.

Los datos se comprobaron con la versión estable 2026.4.0 (public, compilación 27217636) y la compilación equivalente con scripting (public-scripting, compilación 27217775). Los tipos de componentes admitidos se describen en [Componentes permitidos](/cck/allowed-components).

## Aplicación de límites en el filtro [#how-the-filter-applies-limits]

El filtro (`ABI_RC.Core.Util.ContentFiltering.ContentFilter`) recorre todos los componentes bajo la raíz del contenido, incluidos los objetos inactivos, en el orden de `GetComponentsInChildren` de Unity. Si un componente no supera una comprobación, el juego lo destruye junto con cualquier componente del mismo GameObject que lo requiera mediante `[RequireComponent]`. Cuando se alcanza un límite de cantidad, se conservan los primeros componentes del recorrido y se retiran los posteriores, por lo que se pierde, por ejemplo, una fuente situada en un hijo profundo o que aparece más tarde.

Los avatares y props se filtran al preparar el prefab del paquete y de nuevo al generar cada copia. Para los mundos, ambas fases se ejecutan al cargar la escena. El trabajo por copia (instanciación de materiales y comprobación de límites de cantidad) se reparte entre varios fotogramas con un presupuesto compartido de 3 ms por fotograma entre todas las cargas en curso. Al activar el registro detallado experimental del filtro, el juego registra cada componente que destruye y el motivo, lo que permite localizar rápidamente qué le ocurrió a un elemento que falta en el juego.

## Avatares [#avatars]

| Límite | Valor | Consecuencia |
|-------|-------|----------------------|
| Fuentes de audio | 100 por avatar | Se elimina el componente `AudioSource` número 101 y todos los posteriores. |
| Filtros de audio | 100 por avatar | Se cuentan los seis componentes de filtro de audio de Unity y `SteamAudioSource`. Se eliminan los que exceden el límite. |
| Punteros y activadores activos | 256 en el avatar local, 64 en cada avatar remoto | Se retira del registro el más antiguo del avatar para dejar espacio. Véase [Punteros y activadores](#pointers-and-triggers). |
| Cámaras | Requieren Target Texture | Una cámara sin textura de destino se elimina. Su profundidad se acota entre 1 y 99. |
| `RectTransform` | No permitido | Se elimina el GameObject con sus hijos, porque el filtro elimina una transformación no permitida destruyendo su GameObject. |
| Capas | Fijadas por el juego | Los objetos pasan a la capa 8 (PlayerLocal) en el avatar local y a la 10 (PlayerNetwork) en los avatares remotos. |
| Etiquetas | Se restablecen | Todos los GameObjects pasan a `Untagged`. |
| Orden de renderizadores | Capa de ordenación predeterminada, orden máximo de 1 | Se restablece `sortingLayerID` y se limita `sortingOrder` a 1. |
| Colisionadores que no son triggers | Bajo el hueso de la cadera del avatar local | Se eliminan fuera de esa jerarquía. A los que se conservan se les añade un `Rigidbody` cinemático si no tienen ninguno. Esta regla no afecta a los colisionadores de tipo trigger del avatar local. |
| Colisión de partículas | Nunca afecta a la capa 2 (Ignore Raycast) | Se quita la capa de `collidesWith` y se limita `colliderForce` a 1 000 000. |
| Inicio de scripts | 30 segundos | En la compilación con scripting, los scripts de Lua del avatar deben terminar de iniciarse antes de `ContentLoadMeta.TaskTimeoutSeconds`. Si se agota el tiempo, el avatar no se carga y aparece «Async Error». |

Los componentes que solo se permiten en el avatar local, como [FPR Exclusion](/cck/components/fpr-exclusion) o [CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger), se retiran de las copias que ven los demás jugadores.

## Props [#props]

| Límite | Valor | Consecuencia |
|-------|-------|----------------------|
| Fuentes de audio | 100 por prop | Se retiran los componentes `AudioSource` posteriores al límite. |
| Filtros de audio | 100 por prop | Se cuentan igual que en los avatares. |
| Reproductores de video | 1 por prop | Solo se conserva el primer [CVR Video Player](/cck/components/cvr-video-player). |
| Punteros y activadores activos | 64 por prop | Se retira del registro el más antiguo del prop. |
| Canvases | Solo World Space | Un `Canvas` en Screen Space Overlay o Screen Space Camera se elimina con su GameObject y sus hijos. |
| Cámaras | Requieren Target Texture | Una cámara sin textura de destino se elimina. Su profundidad se acota entre 1 y 99. |
| Capas | 0, 1, 2, 4, 5, 6, 7, 11 y 12 | Los objetos de otras capas pasan a la capa 0 (Default). |
| Etiquetas | Se restablecen | Todos los GameObjects pasan a `Untagged`. |
| Orden de renderizadores | Capa de ordenación predeterminada, orden máximo de 1 | Se aplica la misma regla que en avatares. |
| Raíces de contenido anidadas | No permitidas | El [CVR Spawnable](/cck/components/cvr-spawnable) raíz es el propio prop. Si contiene otro `CVRSpawnable` o un `CVRAvatar`, se elimina ese componente. |
| [CVR Interactable](/cck/components/cvr-interactable) | Solo activadores de props | Se eliminan los activadores ajenos a la lista de props, todas las acciones pasan a Local Not Networked y se retiran las operaciones Spawn Object. |
| Scripts de Lua en modo Local Only | Solo para quien generó el prop | Un `CVRLuaClientBehaviour` con Local Only se retira de las copias de todos los jugadores salvo de quien generó el prop. |
| Colisión de partículas | Igual que en avatares | Se quita la capa 2 y se limita `colliderForce` a 1 000 000. |
| Inicio de scripts | 30 segundos | Se aplica la misma regla que en avatares. El prop no se carga y aparece «Async Error». |

Las capas permitidas son Default (0), TransparentFX (1), Ignore Raycast (2), Water (4), UI (5), PassPlayer (6), BlockPlayer (7), MirrorReflection (11) y CameraOnly (12).

## Mundos [#worlds]

| Límite | Valor | Consecuencia |
|-------|-------|----------------------|
| Fuentes de audio, filtros y reproductores de video | Sin límite | El perfil de mundo no limita la cantidad. |
| Punteros y activadores activos | Plazas disponibles hasta 4096 | Los mundos no tienen un límite propio y comparten el total de la escena con los avatares y props. |
| Capas reservadas | 9, 13, 14 y 15 | Los objetos en PlayerClone (9), en las dos capas reservadas de CVR (13 y 14) o en UIInternal (15) pasan a la capa 0. Lo mismo se aplica a los prefabs de árboles de un `Terrain`. |
| Etiquetas | Se restablecen | Todos los GameObjects pasan a `Untagged`. |
| Cámaras | Profundidad de 1 a 99 | Se acota la profundidad. Una cámara sin Target Texture se conserva, pero queda deshabilitada. |
| `CVRWorld` | Exactamente uno, obligatorio | Si la escena carece de [CVR World](/cck/components/cvr-world), el mundo no se carga. |
| Factor de LOD | 2 para un campo de visión de 60 grados | En cada carga se ajusta según el campo de visión de la cámara activa mediante `2 * tan(fov / 2) / tan(30)`. |

## Punteros y activadores [#pointers-and-triggers]

[CVR Pointer](/cck/components/cvr-pointer) y los componentes activadores ya no usan colisionadores de Unity. Cada uno se convierte en un emisor o receptor de contacto en `NAK.Contacts.ContactManager`. La capacidad del sistema está fijada en `NAK.Contacts.ContactLimits`.

| Límite | Valor | Consecuencia |
|-------|-------|----------------------|
| Contactos de la escena | 4096 | Cuando la escena alcanza el máximo, los punteros y activadores que se habilitan después no se registran. |
| Avatar local | 256 | Al habilitar otro, se retira del registro el contacto más antiguo del avatar. |
| Avatares remotos | 64 por avatar | Se aplica la misma regla de retirada. |
| Cada prop | 64 | Se aplica la misma regla de retirada. |
| Mundo | Sin límite propio | Solo se aplica el máximo total de 4096. |
| Punteros que el juego añade a los jugadores | No cuentan por avatar | Los punteros automáticos Head, Hand, Finger, Foot, Torso y Mouth pertenecen al jugador. No ocupan lugares del límite de 256 o 64 por avatar, pero sí cuentan para el total de 4096. |
| Tipos por activador | 16 | Solo se usan las primeras 16 entradas de tipos permitidos. Si el activador tiene una lista de punteros permitidos, esta sustituye a la de tipos y se limita del mismo modo a 16. |
| Punteros de partículas | 2 contactos cada uno | Un puntero en un Particle System usa un conjunto de dos emisores esféricos. Toma como máximo 2 partículas entrantes por evento de activación y cada emisor permanece activo durante 10 fotogramas. |
| Pares de colisión nuevos | 512 por fotograma | Los pares que exceden 512 no se recogen en ese fotograma. |

Solo cuentan los contactos habilitados. Un puntero eliminado del registro sigue fuera hasta que se desactiva y vuelve a activar su GameObject o componente. Las etiquetas se comparan en minúsculas, por lo que `Hand` y `hand` coinciden.

## Renderizado y texturas [#rendering-and-textures]

| Ajuste | Valor | Efecto |
|---------|-------|--------|
| Pesos de skinning | 4 huesos por vértice | Los dos niveles de calidad del juego, Low PC y High PC, usan cuatro pesos por vértice. Los pesos posteriores al cuarto se descartan. |
| Carga progresiva de mipmaps | Activada de forma predeterminada | El presupuesto de texturas es el 80 % de la memoria de la tarjeta gráfica en MB. Si resulta inferior a 2048 MB, la carga progresiva se desactiva. El jugador puede desactivarla en los ajustes experimentales. |
| Reducción del nivel de mipmap | 2 como máximo | Los ajustes de calidad permiten que el sistema reduzca una textura como máximo dos niveles de mipmap. |
| Cola de renderizado de etiquetas de nombre | 3010 | El texto de las etiquetas, los indicadores y los globos de chat se dibujan en la cola 3010. Un material de una cola superior se dibuja después y puede taparlos. |
| Profundidad de cámara | De 1 a 99 | Se aplica a las cámaras de cualquier tipo de contenido. |

La carga progresiva de mipmaps solo afecta a texturas importadas con Streaming Mipmaps activado. Los pesos de skinning y la reducción de mipmap proceden de los ajustes de calidad del juego.

## Escalado del jugador y límites del mundo [#player-scaling-and-world-bounds]

| Límite | Valor | Consecuencia |
|-------|-------|----------------------|
| Altura de avatar elegida por el jugador | De 0,2 m a 5 m | El escalado por gesto y menú se acota mediante `UniversalScaling.UserMinHeight` y `UserMaxHeight`. |
| Altura de avatar procedente de cualquier otro origen | De 0,01 m a 10 000 m | `AbsoluteMinHeight` y `AbsoluteMaxHeight` se aplican a las alturas que establece OSC o el propio juego. |
| Distancia al origen del mundo | 50 000 m | `CVRTools.MaxWorldBounds`. Se rechazan los teletransportes y desplazamientos que terminarían más allá del límite. Si un jugador ocupa un asiento situado más lejos o acaba fuera del límite, vuelve a aparecer. |

La altura de reaparición se comprueba por separado, como se describe en [CVR World](/cck/components/cvr-world).

## Límites configurados por el espectador [#limits-viewers-set]

Algunos componentes se eliminan según la configuración del espectador. Cada jugador decide en el filtro de contenido, por separado para amigos y para los demás, si se retiran de avatares y props categorías como audio, filtros de audio, audio de largo alcance, partículas, cámaras, luces, colisionadores, huesos dinámicos, scripts o shaders personalizados. [Componentes permitidos](/cck/allowed-components) recoge la categoría de cada componente. El audio de largo alcance corresponde a fuentes con Spatial Blend inferior a 1.

El jugador también puede fijar un tamaño máximo de descarga. Solo se aplica a avatares, está desactivado de forma predeterminada (0) y nunca afecta al avatar local. Los avatares que superan el tamaño aparecen con «Blocked by Max Size».

La opción experimental Advanced Safety, desactivada de forma predeterminada, añade límites para avatares y props. De forma predeterminada excluye a los amigos, aunque el jugador también puede aplicársela a ellos. Los límites iniciales se recogen en la tabla.

| Límite de Advanced Safety | Valor predeterminado |
|-----------------------|---------|
| Transformaciones | 3000 |
| Profundidad de jerarquía | 50 |
| Fuentes de audio | 128 |
| Rigidbodies | 32 |
| Restricciones | 512 |
| Colisionadores | 256 |
| Animators | 64 |
| Luces (sin contar las marcadas como Not Important) | 2 |
| Partículas | 1 000 000 |
| Estelas de partículas | 10 000 |
| Mallas | 100 |
| Polígonos | 2 000 000 |
| Proyectores | 20 |

Con Advanced Safety activado, el juego también limita las ráfagas de partículas a 10 000, las formas de colisión de partículas a 256, los polígonos de partículas de malla a 100 000, los materiales a 750 y los valores de Spring Joint a 512 000. Conserva primero los componentes en objetos activos y cercanos a la raíz de la jerarquía y elimina los demás.

## Límites de versiones anteriores [#limits-from-older-release-notes]

Algunos límites anunciados en versiones anteriores ya no se aplican. Se retiró el máximo de 1000 renderizadores por avatar y por prop (2025r181) y el código de carga y filtrado ya no los cuenta. También se retiró la regla de RectMask2D de 2022r170 para props, que permitía uno por prop con un máximo de 250 renderizadores bajo él. `RectMask2D` está permitido en props y mundos. El límite de 256 punteros anunciado para avatares en 2026r181 solo se aplica al avatar local. Los avatares remotos tienen un límite de 64.

## Documentación relacionada [#related]

El código corresponde a `ABI_RC.Core.Util.ContentFiltering.ContentFilter`, `ABI_RC.Core.Util.ContentFiltering.ComponentHandlers`, `ABI_RC.Core.Util.ContentFiltering.ContentProfiles`, `ABI_RC.Core.Util.ContentFiltering.ContentPermissions`, `ABI_RC.Core.Util.ContentFiltering.AdvancedSafety`, `ABI_RC.Systems.ContentLoading.ContentLoadMeta`, `NAK.Contacts.ContactManager`, `NAK.Contacts.ContactLimits`, `ABI_RC.Systems.AvatarScaling.UniversalScaling` y `ABI_RC.Core.CVRTools`, en `Assembly-CSharp.dll`. Los tipos de componentes que conserva el filtro se recogen en [Componentes permitidos](/cck/allowed-components) y los presupuestos de scripts en [Límites de WASM](/wasm/limits).
