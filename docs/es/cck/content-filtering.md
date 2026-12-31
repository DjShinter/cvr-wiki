---
title: "Filtrado de contenido"
description: "Qué hace el juego con un avatar, prop o mundo durante la carga: ajustes de filtrado y límites de tamaño del jugador, avatares bloqueados, Lookalikes y figura de sustitución, procesamiento en el servidor, filtrado de shaders, compatibilidad sin SPI e instanciación de materiales."
tags: [cck, avatars, props, worlds, content-filter, shaders]
source: "ABI_RC.Core.Util.ContentFiltering.ContentFilter (Assembly-CSharp.dll)"
sourceHash: "5a91f4b0a537"
---

Todos los avatares, props y mundos pasan por el filtro de contenido del juego antes de incorporarse a la escena. El juego elimina los componentes no permitidos y los que el espectador ha desactivado, sustituye shaders cuando hace falta y crea copias de materiales para las instancias que carga. Conocer el funcionamiento del filtro permite entender por qué algo que funciona en el editor desaparece en el juego y qué cambios ayudan a que los demás jugadores vean el contenido tal como se diseñó.

## Proceso de carga del contenido [#what-happens-when-content-loads]

1. Si los servidores de ChilloutVR aún están procesando el contenido subido, el juego espera a que terminen (véase [Procesamiento en el servidor](#server-processing)).
2. Antes de descargar un avatar, el juego comprueba si el espectador puede verlo según la moderación personal, las etiquetas de contenido, el ajuste Show Avatars for y los límites de tamaño de descarga y de tamaño descomprimido. Si no puede verlo, el juego omite la descarga y el espectador ve el Lookalike de quien lleva el avatar o la figura de sustitución, con el motivo indicado como estado en la etiqueta de nombre del jugador (véase [Contenido bloqueado, Lookalikes y estado de la etiqueta de nombre](#blocked-content-lookalikes-and-the-nameplate-status)). El avatar propio siempre se descarga sin comprobar los límites de tamaño del jugador, pero al cargarlo se sigue aplicando su ajuste de contenido para adultos y, mientras Filter Own Avatar esté activado, también sus filtros de etiquetas (véase [Contenido para adultos y etiquetas de contenido](#mature-content-and-content-tags)). Si estos ajustes lo bloquean, el jugador lleva la figura de sustitución con aspecto de holograma rojo.
3. Al cargar el paquete de recursos, el juego comprueba si el contenido subido está marcado como incompatible con SPI. La marca ya no modifica los avatares ni los props. En los mundos solo determina si se usa el modo alternativo Multi-Pass manual en VR (véase [Shaders sin compatibilidad con Single Pass Instanced](#shaders-without-single-pass-instanced-support)). El juego ya no aplica [correcciones de contenido antiguo](#legacy-content-fixes) a los paquetes antiguos.
4. Una vez por paquete, el juego elimina todos los tipos de componentes no permitidos para esa clase de contenido (véanse las listas de [Componentes permitidos](/cck/allowed-components)), desactiva las llamadas de Unity Event no permitidas, restablece las etiquetas de todos los GameObjects a `Untagged` y corrige las capas.
5. El juego prepara cada copia que se genera para el espectador: aplica los ajustes de filtrado del espectador, comprueba los límites de cantidad por copia, traslada los avatares a las capas de jugador y copia los materiales cuando hace falta. Si se cargan muchos elementos a la vez, reparte el trabajo entre varios fotogramas, de modo que el contenido puede tardar un momento en aparecer.
6. Si falla la preparación de una copia, se retira el avatar y los espectadores ven la figura de sustitución como un holograma rojo, con Failed to load en la etiqueta de nombre de quien lleva el avatar. Si solo falla un componente, el juego elimina ese componente y continúa procesando el resto.

Los mundos pasan por los pasos 4 y 5 a la vez cuando se carga la escena y de nuevo por cada prefab que instancian después. Los ajustes de filtrado del espectador no se aplican a los mundos: ninguno de los ajustes siguientes elimina elementos de un mundo.

## Ajustes de filtrado [#filter-settings]

Cada jugador configura los filtros en Settings, en la pestaña Content Filters, que contiene una lista para avatares y otra para props. Algunos ajustes de colisión de los avatares se encuentran en la pestaña Interactions. Cada filtro tiene tres opciones:

| Opción | Significado |
|--------|---------|
| Hide (Disable en los ajustes de colisión) | Se elimina para todos. |
| Friends | Se elimina salvo si el contenido pertenece a un amigo, ya sea un avatar que lleva o un prop que ha generado. El avatar y los props propios cuentan como contenido de amigos. |
| Show (Everyone en los ajustes de colisión) | Nunca se elimina. |

La tabla indica qué elimina cada ajuste y su valor predeterminado. Una celda vacía en la última columna indica que el ajuste no tiene una variante para props.

| Ajuste del menú | Elementos que se eliminan | Valor predeterminado en avatares | Valor predeterminado en props |
|--------------|-----------|----------------|--------------|
| Loud Audio | Todos los componentes `AudioSource` y [CVR Particle Sound](/cck/components/cvr-particle-sound) y todos los filtros de audio, independientemente del volumen | Show | Show |
| Audio Filters | Filtros de audio de Unity (coro, distorsión, eco, paso alto, paso bajo y reverberación) y `SteamAudioSource` | Friends | Friends |
| Long Range Audio | No se elimina ningún componente. Los componentes `AudioSource` y [CVR Particle Sound](/cck/components/cvr-particle-sound) del avatar o prop pasan a ser de corto alcance (véase [Audio](#audio)) | Show | Show |
| Particle Systems | `ParticleSystem`, su renderizador y los campos de fuerza | Show | Show |
| Cameras | `Camera`, `Projector`, [CVR Blitter](/cck/components/cvr-blitter), [CVR Blitter Controller](/cck/components/cvr-blitter-controller), [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater), [CVR Material Data Provider](/cck/components/cvr-material-data-provider), [CVR Render Controller](/cck/components/cvr-render-controller), [CVR Texture Property Parser](/cck/components/cvr-texture-property-parser) | Show | Show |
| Lights | Se elimina `Light` y se desactiva el módulo Lights de los sistemas de partículas | Show | Show |
| Collider/Trigger (en props, dentro de Prop Animator Triggers Interaction) | Colisionadores de caja, cápsula, esfera y malla (también de rueda en avatares) | Show | Show |
| Enable Colliders (pestaña Interactions para avatares, Prop Physics Intercollision para props) | Avatares: todos los colisionadores salvo los de activación del avatar propio. Props: los colisionadores sólidos; los de activación y los de rueda se conservan, pero dejan de colisionar con el jugador local | Everyone | Everyone |
| Enable Selfcollision (interruptor de la pestaña Interactions) | Los colisionadores sólidos del avatar propio cuando se desactiva | On | |
| Enable Particle Collision (pestaña Interactions para avatares, Prop Physics Intercollision para props) | Colisión de partículas con la capa del jugador local | Everyone | Everyone |
| Bone Dynamics | Dynamic Bone y los componentes Bone Cloth y Bone Spring de Magica Cloth | Show | Show |
| Cloth Dynamics | Mesh Cloth de Magica Cloth | Show | Show |
| Dynamics Colliders | Colisionadores de Dynamic Bone y Magica Cloth | Show | Show |
| Enable Movement Parent (pestaña Interactions, ajuste común para avatares y props) | [CVR Movement Parent](/cck/components/cvr-movement-parent) | Everyone | Everyone |
| Video Players | [CVR Video Player](/cck/components/cvr-video-player) | | Friends |
| Wind Zones | Zonas de viento de Unity y Magica | | Show |
| Fluid Volumes | [Fluid Volume](/cck/components/fluid-volume) | | Show |
| Gravity Zones | [Gravity Zone](/cck/components/gravity-zone) | | Friends |
| Custom Shaders | Se sustituyen los shaders sin eliminar componentes, como se explica más adelante | Show | Show |
| Scripts | Los scripts de Lua no se inician. En la rama con soporte para scripts también se eliminan los scripts de WASM | Friends | Friends |

Algunos textos de ayuda del menú describen estas opciones de forma imprecisa. Loud Audio elimina todas las fuentes de audio independientemente de su volumen, y Long Range Audio reduce el alcance del audio sin eliminarlo.

En la rama con soporte para scripts (public-scripting), el filtro Scripts elimina los scripts de WASM de los avatares y props, de modo que el cliente de un espectador que los oculta carece de cualquier copia del script. Con el ajuste predeterminado, los scripts se siguen ejecutando para quien lleva el avatar o ha generado el prop y para sus amigos. Como este filtro nunca se aplica a los mundos, sus scripts se ejecutan para todos.

En la lista de jugadores del Quick Menu, Avatar Visibility ofrece las opciones Force Hide, Force Lookalike, Use Content Filter (la predeterminada) y Force Show. Prop Visibility ofrece Force Hide, Use Content Filter y Force Show. Cuando se fuerza la visualización de un avatar mediante la moderación personal (Force Show, para el jugador o para ese avatar), las cámaras, luces, huesos dinámicos, mallas dinámicas, colisionadores de dinámica y scripts se conservan aunque el filtro los eliminara. Los filtros de audio, partículas, colisionadores y shaders se siguen aplicando. En los props, Force Show no protege ninguno de estos elementos del filtrado.

Filter Own Avatar (activado de forma predeterminada) aplica estos filtros al avatar propio como si fuera de un amigo. Si se desactiva, el avatar propio se trata como si se hubiera seleccionado Force Show. Durante las pruebas conviene tener presente que el aspecto del avatar propio depende de los ajustes Friends del jugador.

En la rama predeterminada `public`, los scripts de Lua y WASM están fuera de la lista de componentes permitidos, por lo que se eliminan de todos los avatares, props y mundos. Solo se ejecutan en la rama con soporte para scripts (public-scripting).

En los avatares, los colisionadores que se conservan reciben un `Rigidbody` cinemático sin gravedad si aún no tienen uno. En el avatar propio siempre se eliminan los colisionadores sólidos situados bajo el hueso de la cadera para evitar que empujen al jugador. Las partículas de los avatares y props nunca chocan con la capa 2 (`Ignore Raycast`), y la fuerza del colisionador se limita a `1000000`.

Show Lookalikes for (Nobody, Friends o Everyone, con Everyone como valor predeterminado; se guarda como `ContentFilterLookalikes`) no elimina elementos. Determina de quién se ve el Lookalike cuando no se muestra un avatar. Para los jugadores excluidos por este ajuste se ve la figura de sustitución (véase [Lookalikes](/avatars/lookalikes)).

### Límites de tamaño [#size-limits]

Cada jugador configura también dos límites de tamaño para avatares y otros dos para props: el límite de tamaño de descarga, de `200` MB de forma predeterminada (`ContentFilterMaxDownloadSize` y `ContentFilterPropsMaxDownloadSize` para props), y el límite de tamaño descomprimido, de `500` MB de forma predeterminada (`ContentFilterMaxDecompressedSize` y `ContentFilterPropsMaxDecompressedSize`). En estos límites, un MB equivale a 1 048 576 bytes. El tamaño de descarga corresponde al tamaño del archivo. El tamaño descomprimido es la cifra que comunican los servidores de ChilloutVR para el contenido subido y que las notas de la versión 2026.6.0 describen como el uso estimado de memoria. El juego comprueba primero el tamaño de descarga. Un límite de `0` indica que no hay límite, y el contenido subido para el que no se comunica un tamaño descomprimido siempre supera esa comprobación. Si un jugador había elegido un valor en el antiguo ajuste único de tamaño, lo conserva como límite de tamaño de descarga.

Estos límites nunca se comprueban para el avatar propio, los avatares de Build & Test, los avatares o props cuya visualización se ha forzado mediante la moderación personal ni los mundos. Los props propios están sujetos a los límites del jugador mientras el filtrado de props propios esté activado (`PlayerLocalPropFiltering`, activado de forma predeterminada). Si se intenta generar uno que supera algún límite, se rechaza con Prop spawn refused y «Over your max download size» o «Over your max decompressed size». Si aun así llega a cargarse un prop que supera algún límite, se retira con Your prop was removed.

## Límites aplicados durante el filtrado [#limits-applied-while-filtering]

Para algunos componentes se cuentan las unidades por copia cargada y se eliminan los que superan el límite: 100 fuentes de audio y 100 filtros de audio por avatar o prop, y un reproductor de video por prop. [Límites de contenido](/cck/content-limits) recoge las demás cifras y los límites experimentales de Advanced Safety que puede activar cada jugador.

## Audio [#audio]

Al preparar cada copia, el juego dirige todos los componentes `AudioSource` al grupo del mezclador correspondiente a su avatar, prop o mundo y les asigna una prioridad inicial: 64 para los mundos, 128 para los avatares y 192 para los props. El juego fija la prioridad una sola vez, durante la carga, y no vuelve a restablecerla.

Las fuentes de audio de avatares y props siempre se configuran para aplicar la espacialización, sea cual sea su Spatial Blend, y pasan por el complemento de espacialización del juego. Este tiene un límite de alcance de 40 m para las fuentes de avatares, 80 m para las de props y 15 m para las fuentes de corto alcance. Una fuente pasa a ser de corto alcance cuando el ajuste Long Range Audio del espectador oculta el audio de largo alcance de ese avatar o prop. La fuente se conserva. Las fuentes de los mundos mantienen la configuración de espacialización asignada en el editor. Los sonidos de [CVR Particle Sound](/cck/components/cvr-particle-sound) siguen las mismas reglas según pertenezcan a un avatar, prop o mundo.

## Contenido bloqueado, Lookalikes y estado de la etiqueta de nombre [#blocked-content-lookalikes-and-the-nameplate-status]

Cuando un avatar no se puede cargar o su carga está prohibida para un espectador, el juego ya no lo sustituye por un avatar que lleva escrito el motivo. El espectador ve el [Lookalike](/avatars/lookalikes) de quien lleva el avatar o bien la figura de sustitución, incorporada en el juego y teñida con los colores del jugador. El motivo aparece en una línea de estado de la etiqueta de nombre de ese jugador. Si el jugador lleva un avatar genérico, el juego utiliza su modelo genérico de sustitución en lugar de un Lookalike humanoide o de la figura de sustitución.

Solo se utiliza el Lookalike si todos los motivos están entre los siguientes: contenido incompatible, avatar de Build & Test o vista previa de un Lookalike, cualquiera de los dos límites de tamaño, el ajuste Show Avatars for, las etiquetas Flashing Effects, Screen Effects o Jumpscare, procesamiento en el servidor o Force Lookalike. Si el creador ha indicado que el Lookalike carece de todas las etiquetas del avatar, también se permite mostrarlo cuando el avatar está bloqueado por contenido para adultos o por las etiquetas Explicit, Suggestive, Violence, Gore y Horror. Salvo con Force Lookalike, el ajuste Show Lookalikes for del espectador debe incluir a quien lleva el avatar. Quien haya forzado la ocultación del avatar siempre ve la figura de sustitución. También la ve quien no haya podido cargar su copia del avatar, en ese caso como un holograma rojo.

Los antiguos textos del avatar sustituto se corresponden con estos estados de la etiqueta de nombre:

| Texto antiguo del avatar sustituto | Estado de la etiqueta de nombre |
|---------------------------------|------------------|
| Not Logged In | Not logged in, en la etiqueta de nombre propia en la sala de inicio de sesión |
| Avatar Removed | Removed |
| Failed to load Avatar, Bundle Load Failure, Async Error, Error | Failed to load, también cuando falla el procesamiento en el servidor o el propio cliente de quien lleva el avatar no logra cargarlo |
| Content Incompatible | Incompatible, también para avatares de Build & Test y, ahora, las vistas previas de Lookalikes |
| Blocked by Max Size | Download size o Decompressed size |
| Avatar Blocked by Self Moderation | Self Moderation, también cuando se fuerza la ocultación |
| Avatar Blocked by Visibility | Visibility, debido al ajuste Show Avatars for |
| Avatar Blocked for Mature Content | Mature |
| Avatar Blocked by (tag names) | El nombre de la etiqueta, seguido de ` +` cuando se aplican más motivos |

Los nuevos estados indican el progreso de la carga y la moderación personal: Queued, Downloading N%, Loading, Waiting for wearer, Processing, Processing paused, Lookalike y Shown. [Lookalikes](/avatars/lookalikes#the-nameplate-status) recoge todos los estados y su significado.

Cuando el avatar propio no se puede cargar, el jugador lleva la figura de sustitución como un holograma rojo. Ni los Lookalikes ni las figuras de sustitución pasan por el filtrado y la preparación de los avatares. Se renderizan en las mismas capas de jugador: `PlayerLocal` (8) para el propio jugador y `PlayerNetwork` (10) para los demás.

Los props carecen de modelo de sustitución: un prop bloqueado simplemente no se genera. Si es un prop propio, el HUD muestra Your prop was removed con el motivo («Prop Blocked by Self Moderation», «Blocked by Download Size», «Blocked by Decompressed Size» o los nombres de las etiquetas). Los props propios omiten el filtro de visibilidad y los que genera el sistema nunca se bloquean.

## Contenido para adultos y etiquetas de contenido [#mature-content-and-content-tags]

Las etiquetas proceden de los metadatos que se asignan al subir el contenido: `Gore`, `Horror`, `Jumpscare`, `Explicit` (desnudez), `Suggestive`, `Violence`, `FlashingEffects`, `LoudAudio`, `ScreenEffects` y `LongRangeAudio`. El juego las comprueba en este orden:

1. Si el espectador ha seleccionado Force Lookalike en la moderación personal, para el jugador o para ese avatar, se muestra su Lookalike (o la figura de sustitución si carece de uno) antes de cualquier otra comprobación, con el estado Lookalike. Si tiene la etiqueta `Explicit` o `Gore` y el espectador no ha activado el contenido para adultos, el avatar se bloquea por ese motivo (estado Mature). Nunca se fuerza la visualización ni la ocultación del avatar propio.
2. Se bloquea cualquier avatar o prop cuya ocultación se haya forzado. En avatares se muestra el estado Self Moderation y en props, Prop Blocked by Self Moderation.
3. El contenido con las etiquetas `Explicit` o `Gore` se considera contenido para adultos. Si el jugador no lo ha habilitado (la cuenta debe tener el desbloqueo y la opción activada), se bloquea con el estado Mature (Prop Blocked for Mature Content en props), incluso si se ha forzado su visualización desde la moderación personal.
4. A partir de este punto se muestra el contenido cuya visualización se ha forzado.
5. Cada una de las etiquetas `Explicit`, `Suggestive`, `FlashingEffects`, `ScreenEffects`, `Violence`, `Gore`, `Horror` y `Jumpscare` bloquea el contenido si el ajuste correspondiente de Avatar Tag Blocking o Prop Tag Blocking lo oculta para quien lleva el avatar o ha generado el prop. Explicit y Gore, Death, Cruelty tienen Hide como valor predeterminado, y las demás opciones tienen Show.
6. Se aplica el ajuste Show Avatars for o Show Props for (estado Visibility). El avatar propio y los props propios omiten esta comprobación.
7. Se comprueban el límite de tamaño de descarga y después el límite de tamaño descomprimido de los avatares y props que han superado los filtros, salvo los que se han forzado a mostrar y el avatar propio.

Los pasos 5 y 6 pueden aplicarse a la vez. En ese caso, el estado indica primero Visibility y añade ` +`. En avatares, los siguientes resultados permiten seguir mostrando el Lookalike de quien lleva el avatar: Force Lookalike, Visibility, los límites de tamaño y las etiquetas Flashing Effects, Screen Effects y Jumpscare. Salvo con Force Lookalike, también es necesario que el ajuste Show Lookalikes for del espectador incluya a quien lleva el avatar. En el caso del contenido para adultos y de las demás etiquetas, solo se muestra el Lookalike si el creador ha indicado que carece de todas las etiquetas del avatar. Si se ha forzado la ocultación del avatar, siempre se muestra la figura de sustitución. [Lookalikes](/avatars/lookalikes#content-tags-and-filters) explica los detalles.

Las etiquetas `LoudAudio` y `LongRangeAudio` nunca bloquean un avatar o prop completo. Los filtros de audio de la tabla anterior actúan sobre los componentes independientemente de las etiquetas.

En los avatares, [Advanced Tagging](/cck/components/cvr-avatar) permite etiquetar GameObjects individuales. Las entradas solo se tienen en cuenta mientras Enable Advanced Tagging (`enableAdvancedTagging`) esté activado. Si está desactivado, todas las comprobaciones siguientes ignoran la lista aunque contenga entradas. Al preparar una copia, se destruye cada entrada cuyas etiquetas filtre el espectador y se activa su `fallbackGameObject`. Las entradas con las etiquetas `Explicit` o `Gore` también se eliminan cuando el espectador tiene desactivado el contenido para adultos, e incluso al cargar el paquete si la cuenta todavía no lo ha desbloqueado.

## Procesamiento en el servidor [#server-processing]

Los servidores de ChilloutVR procesan los avatares, props y mundos que se suben. Si la API indica que un contenido subido aún se está procesando, el juego espera a que termine la tarea antes de descargar el archivo, sin límite de tiempo. Según las notas de la versión 2026.6.0, el procesamiento corrige el contenido para la versión actual de Unity y modifica los shaders incompatibles con SPI para que se rendericen en VR. Un paquete de Build & Test se carga desde el disco local y nunca pasa por este procesamiento.

| Contenido | Durante el procesamiento | Error de procesamiento | Procesamiento en pausa |
|---------|-----------------------|-------------------|-------------------|
| Mundo | El indicador de carga muestra Server Processing World. | Aviso del HUD World unavailable, «Processing it failed, job <id>». El indicador muestra Processing Failed. | Aviso del HUD World unavailable, «Processing is paused for maintenance». El indicador muestra Processing Paused. |
| Avatar propio | El jugador lleva la figura de sustitución y su etiqueta de nombre indica el estado Processing. | Aviso del HUD Avatar unavailable, «Processing it failed, job <id>», y el jugador lleva la figura de sustitución como un holograma rojo. | Aviso del HUD Avatar unavailable, «Processing is paused for maintenance», y el jugador lleva la figura de sustitución como un holograma rojo. |
| Avatar de otro jugador | Su estado es Processing y el espectador ve su Lookalike o la figura de sustitución. | Failed to load y figura de sustitución como un holograma rojo | Processing paused y figura de sustitución |
| Prop de una instancia | El prop permanece en estado de carga para todos y se carga cuando termina el procesamiento. | Quien lo ha generado ve Your prop was removed, «Processing it failed, job <id>», y el prop se elimina. | El prop no se carga. |
| Prop generado sin conexión | Aviso del HUD Prop is being processed, «It spawns once it's ready». Solo se genera si el jugador sigue en el mismo mundo. | Aviso del HUD Cannot spawn prop, «Processing it failed, job <id>». | Aviso del HUD Cannot spawn prop, «Processing is paused for maintenance». |

Un intento rechazado de generar un prop también puede mostrar Prop spawn refused con «Prop is being processed», «Processing it failed» o «Processing is paused for maintenance». El registro indica el procesamiento fallido de un mundo con `Server side processing failed for world <name> (<id>). This content will be unavailable. You can report this with job ID <id>`, el procesamiento en pausa con `Server side processing is paused for maintenance. World <name> (<id>) will be unavailable until it resumes` y el procesamiento fallido de un prop con `Prop <prop id> (<instance id>) failed processing, job <id>`. Al informar de un fallo en el contenido subido, conviene incluir el ID de la tarea.

## Filtrado de shaders personalizados [#custom-shader-filtering]

Cuando Custom Shaders está configurado para ocultar los shaders de un avatar o prop, cada material de esa copia recibe una instancia propia y se vuelve a buscar por nombre el shader de la instancia mediante `Shader.Find`. Si se encuentra un shader con ese nombre, el material lo utiliza. Si no, se aplica el shader `Standard` de Unity. Se incluyen también los materiales que solo se usan en animaciones de sustitución de materiales, de modo que dichas sustituciones no pueden recuperar el shader original. En la vista previa del avatar de los menús solo se aplican los filtros de partículas y de shaders personalizados.

Como `Standard` conserva las propiedades cuyos nombres coinciden con los suyos, un material que también almacena la textura principal en `_MainTex` y el color en `_Color` mantiene un aspecto parecido después de la sustitución.

## Shaders sin compatibilidad con Single Pass Instanced [#shaders-without-single-pass-instanced-support]

ChilloutVR renderiza en VR con el modo estéreo Single Pass Instanced (SPI). Los shaders escritos para el antiguo modo estéreo de doble ancho pueden verse en un solo ojo. La API aún puede marcar un contenido subido como incompatible con SPI, pero las páginas de detalles ya no advierten de ello y el juego ya no sustituye los shaders de los avatares y props incompatibles con SPI en ningún mundo. Según las notas de la versión 2026.6.0, los servidores de ChilloutVR ahora modifican el contenido incompatible con SPI para que se renderice en ese modo.

Si el juego sigue considerando que un mundo es incompatible con SPI, lo renderiza en VR con el modo alternativo Multi-Pass manual: cada ojo se dibuja con su propia cámara y se activa la palabra clave global del shader `CVR_NON_SPI_HACK`. El registro muestra `World loaded, non-SPI world detected. Manual multi-pass mitigation strategy selected.`. Al pasar a VR en uno de esos mundos, el juego ya no pide confirmación. El modo Desktop no se ve afectado, por lo que conviene probar el contenido antiguo en VR.

## Correcciones de contenido antiguo [#legacy-content-fixes]

La versión actual del juego ya no corrige los paquetes antiguos durante su carga. Un `MeshCollider` con una malla no legible se deja tal como está. El contenido marcado como incompatible con SPI conserva sus shaders. A la hierba del terreno de los mundos de Unity 2019 ya no se le devuelve el shader de hierba animada del paquete. El texto de TextMeshPro del contenido compilado antes de Unity 6 ya no recibe `keepGammaVertexColors`. Según las notas de la versión 2026.6.0, los servidores de ChilloutVR se encargan ahora de corregir el contenido subido para la versión actual de Unity (véase [Procesamiento en el servidor](#server-processing)). En los mundos compilados antes de Unity 6 todavía se vuelven a buscar por nombre los shaders de los materiales de TextMeshPro.

Unity necesita leer la malla para construir un Mesh Collider cuando el colisionador tiene opciones de Cooking Options que difieren de las predeterminadas o una escala no uniforme. Por ello, es necesario activar Read/Write en esas mallas, ya que el juego ha dejado de crear una copia legible.

## Instanciación de materiales [#material-instancing]

Los avatares y props no siempre reciben una copia propia de cada material. Con Minimal Instancing (Settings, Experimental, Content Filter; activado de forma predeterminada), cada copia cargada solo obtiene instancias propias de los materiales que contienen una textura de renderizado. Se copian todos los materiales cuando el contenido tiene un script de Lua o WASM, cuando el filtro de shaders personalizados sustituye sus shaders o cuando el jugador desactiva el ajuste. En los demás casos, se conserva el material compartido del paquete, que utilizan todas las copias cargadas de ese avatar o prop.

También se crea una copia propia de las texturas de renderizado que utilizan los materiales copiados, de las texturas de destino de las cámaras y de las salidas de los reproductores de video. El juego se encarga de actualizar las texturas de tipo Custom Render Texture en tiempo real en lugar de Unity. Si se copia algún material, también se copia el controlador del Animator para que las animaciones de sustitución de materiales apunten a las copias. Los mundos nunca reciben materiales individuales por copia.

En la práctica, cualquier escritura en un material compartido modifica todas las copias de la instancia. [CVR Material Driver](/cck/components/cvr-material-driver) escribe en el material compartido, por lo que, para conseguir un aspecto individual por avatar, conviene animar las propiedades del material en el renderizador. Unity aplica esos valores por renderizador sin modificar el recurso compartido.

## Otros cambios que siempre aplica el filtro [#other-things-the-filter-always-does]

| Contenido | Cambio |
|----|--------|
| Todo el contenido | La etiqueta de cada GameObject pasa a `Untagged`. Se desactivan las llamadas de UnityEvent sin destino, las que apuntan a tipos o métodos no permitidos para esa clase de contenido y las que apuntan a objetos externos al contenido. |
| Avatares y props | Los renderizadores pasan a la capa de ordenación `0` y tienen un orden de renderizado máximo de `1`. Se elimina cualquier `Camera` sin textura de destino y la profundidad de cámara se acota entre `1` y `99`. Se activa la espacialización de todas las fuentes de audio (véase [Audio](#audio)). |
| Mundos | Se deshabilita cualquier `Camera` sin textura de destino. Los objetos de las capas reservadas pasan a `Default` (véase [Capas](/cck/layers)). |
| Props | Los objetos de las capas no permitidas para props pasan a `Default` (véase [Capas](/cck/layers)). |
| Avatares | Cada objeto pasa a la capa del jugador local o remoto. |

## Compatibilidad del contenido con el filtro [#making-your-content-survive-the-filter]

| Elemento | Configuración |
|------------|---------|
| Audio | Conviene usar menos de 100 fuentes y diseñar los sonidos para que funcionen dentro de los límites de alcance del complemento de espacialización (véase [Audio](#audio)), sin depender de Spatial Blend para que se oigan en todas partes. El contenido debe poder funcionar sin filtros de audio, ya que la mayoría de los jugadores solo los permiten a sus amigos. |
| Cámaras y proyectores | Cada cámara debe tener una textura de renderizado como destino. El contenido debe conservar un aspecto correcto cuando se filtren las cámaras. |
| Shaders personalizados | Conviene mantener valores asignados a `_MainTex` y `_Color` para que el shader de sustitución `Standard` conserve un aspecto adecuado, y utilizar shaders compatibles con SPI. |
| Contenido subido con versiones antiguas | Conviene volver a subirlo con un CCK actual. El juego ya no modifica el contenido antiguo por sí mismo durante la carga. |
| Colisionadores de malla | Se requiere Read/Write en las mallas que utilizan los componentes Mesh Collider con opciones de Cooking Options distintas de las predeterminadas o con una escala no uniforme. |
| Partes etiquetadas | El etiquetado debe reflejar fielmente el contenido del avatar. Las entradas de Advanced Tagging pueden incluir un `fallbackGameObject` para sustituir las partes filtradas. |
| Colisionadores, tela y luces | Son elementos opcionales, ya que el espectador puede desactivarlos por separado. |
| Scripts | El contenido debe poder utilizarse sin ejecutar los scripts. De forma predeterminada, los scripts de Lua solo se inician para quien lleva el avatar o ha generado el prop y para sus amigos. En la rama con soporte para scripts, solo esos mismos jugadores tienen una copia de los scripts de WASM. La rama public elimina por completo los scripts de Lua y WASM. |
| Tamaño de archivo | Conviene mantener los avatares y props por debajo de los 200 MB de descarga y los 500 MB descomprimidos, los límites iniciales de cada jugador, y reducirlos aún más para quienes usen límites inferiores. |
| Aspecto del jugador cuando no se muestra su avatar | Conviene comprobar el [Lookalike](/avatars/lookalikes) del avatar, que los demás jugadores ven cuando lo filtran, lo ocultan o aún no lo han cargado. |
| Etiquetas de GameObject | El funcionamiento del contenido no debe depender de ellas, ya que todas se restablecen a `Untagged`. |
| UnityEvents | Las llamadas solo deben apuntar a destinos permitidos dentro del propio contenido. |
| Materiales compartidos | Los cambios en los materiales se muestran en todas las copias salvo que cada material tenga una instancia propia, como se explica más arriba. |

## Cámaras con renderizado a textura [#cameras-that-render-to-a-texture]

Cuando una cámara ha renderizado alguna vez en una `targetTexture`, el juego la vincula a su GameObject. Al desactivar ese GameObject, se deshabilita la cámara si estaba habilitada. Al reactivar el GameObject, la cámara se habilita aunque un script o una animación la haya deshabilitado mientras tanto. Si se apaga una de estas cámaras deshabilitando el componente mientras su GameObject está inactivo, la cámara volverá a habilitarse al activar el GameObject.

## Documentación relacionada [#related]

[Componentes permitidos](/cck/allowed-components) recoge los componentes que puede conservar cada clase de contenido y cómo consultar cuáles se han eliminado, [Límites de contenido](/cck/content-limits) los máximos por contenido, [Capas](/cck/layers) las reglas de las capas y [Lookalikes](/avatars/lookalikes) lo que ven los jugadores en lugar de un avatar que no se muestra. Las páginas de [Componentes del CCK](/cck/components/) indican la categoría de filtro a la que pertenece cada componente.
