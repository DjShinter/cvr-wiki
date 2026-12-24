---
title: "Filtrado de contenido"
description: "Tratamiento de avatares, props y mundos durante la carga: ajustes del jugador, bloqueo y avatar sustituto, filtrado de shaders, compatibilidad sin SPI, correcciones de contenido antiguo e instanciación de materiales."
tags: [cck, avatars, props, worlds, content-filter, shaders]
source: "ABI_RC.Core.Util.ContentFiltering.ContentFilter (Assembly-CSharp.dll)"
sourceHash: "2d93472bc03e"
---

Todos los avatares, props y mundos pasan por el filtro de contenido del juego antes de incorporarse a la escena. El filtro elimina los componentes no permitidos y los que el espectador ha desactivado, sustituye shaders cuando corresponde y puede crear copias de materiales para cada instancia cargada. Estas operaciones explican por qué algo que funciona en el editor puede desaparecer o verse distinto en el juego.

## Fases de carga [#the-load-pipeline]

1. Antes de descargar un avatar, el juego comprueba los motivos de bloqueo relacionados con quien lo lleva (moderación personal, etiquetas de contenido y visibilidad) y el tamaño máximo de descarga del jugador. Si ningún jugador de la instancia mostraría ese avatar, el juego omite la descarga y asigna el avatar sustituto al jugador que lo lleva.
2. El juego monta el paquete y consulta en la API su versión de compatibilidad. También comprueba en la cabecera del paquete si se compiló con Unity 2019. Ambos datos determinan qué correcciones de contenido antiguo se aplican.
3. La **fase de origen** se ejecuta una vez por paquete, sobre el prefab. Elimina los tipos de componente sin regla para ese contenido (véase [Componentes permitidos](/cck/allowed-components)), desactiva las llamadas de UnityEvent no permitidas, restablece a `Untagged` las etiquetas de todos los GameObjects, corrige las capas y prepara mallas de colisión legibles.
4. Cada copia se instancia inactiva y pasa por la **fase de instancia**. En esta fase se aplican los filtros del espectador y los límites por copia, se trasladan los avatares a las capas de jugador y se copian los materiales. Todas las cargas en curso comparten un presupuesto de 3 ms por fotograma.
5. Si la fase de instancia lanza una excepción, el juego reemplaza el avatar por el sustituto con el texto `Error`. Si solo falla el filtrado de un componente, el juego destruye ese componente y sigue procesando el resto.

En los mundos, ambas fases se aplican a la vez al cargar la escena y se repiten en cada prefab que se instancia después. Los ajustes de filtrado del espectador no se aplican a los mundos.

## Ajustes de filtrado [#filter-settings]

Cada jugador configura los filtros de avatares y props por separado. Cada filtro tiene tres valores posibles y se guarda como un entero.

| Valor | Significado |
|-------|---------|
| `0` | Se elimina para todos. |
| `1` | Se elimina salvo cuando es contenido de un amigo, ya sea un avatar que lleva o un prop que generó. El avatar y los props propios cuentan como contenido de amigos. |
| `2` | Nunca se elimina. |

La tabla indica qué elimina cada filtro, el indicador `Removable` de la regla del componente y sus valores predeterminados. Salvo cuando se indica otra clave, las de avatares siguen el formato `ContentFilter<Name>` y las de props, `ContentFilterProps<Name>`.

| Filtro (`Name`) | Indicador `Removable` | Elementos que se retiran | Predeterminado en avatares | Predeterminado en props |
|-----------------|------------------|-----------|----------------|--------------|
| `LoudAudio` | `Audio` (1), también `AudioFilters` | `AudioSource`, [CVR Particle Sound](/cck/components/cvr-particle-sound) y todos los filtros de audio | 2 | 2 |
| `AudioFilters` | `AudioFilters` (2) | Filtros de audio de Unity (coro, distorsión, eco, paso alto, paso bajo y reverberación) y `SteamAudioSource` | 1 | 1 |
| `LongRangeAudio` | `LongRangeAudio` (4) | Todo `AudioSource` con Spatial Blend inferior a `1` | 2 | 2 |
| `ParticleSystems` | `Particles` (8) | `ParticleSystem`, su renderizador y los campos de fuerza | 2 | 2 |
| `Cameras` | `Cameras` (16) | `Camera`, `Projector`, [CVR Blitter](/cck/components/cvr-blitter), [CVR Blitter Controller](/cck/components/cvr-blitter-controller), [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater), [CVR Material Data Provider](/cck/components/cvr-material-data-provider), [CVR Render Controller](/cck/components/cvr-render-controller), [CVR Texture Property Parser](/cck/components/cvr-texture-property-parser) | 2 | 2 |
| `Lights` | `Lights` (32) | Se retira `Light` y se desactiva el módulo Lights de los sistemas de partículas | 2 | 2 |
| `Collider` | `Colliders` (64) | Colisionadores de caja, cápsula, esfera y malla, y también de rueda en avatares | 2 | 2 |
| `InteractionPhysicsCollidersEnabled`, `InteractionPropsPhysicsCollidersEnabled` | `PhysicsColliders` (128) | En avatares, todos los colisionadores salvo los triggers del avatar local. En props se retiran los colisionadores sólidos. Los triggers y los de rueda se conservan, pero dejan de colisionar con el jugador local. | 2 | 2 |
| `InteractionPhysicsCollidersSelfEnabled` | `SelfCollision` (256) | Colisionadores sólidos del avatar local | Solo en el avatar local | |
| `InteractionPhysicsCollisionEnabled`, `InteractionPropsPhysicsCollisionEnabled` | `PhysicsCollision` (512) | Colisión de partículas con la capa del jugador local | 2 | 2 |
| `DynamicBone` | `DynamicBones` (1024) | Dynamic Bone y los componentes Bone Cloth y Bone Spring de Magica Cloth | 2 | 2 |
| `DynamicMesh` | `DynamicMesh` (2048) | Mesh Cloth de Magica Cloth | 2 | 2 |
| `DynamicBoneCollision` | `DynamicsColliders` (4096) | Colisionadores de Dynamic Bone y Magica Cloth | 2 | 2 |
| `InteractionMovementParentEnabled` (compartido) | `MovementParent` (8192) | [CVR Movement Parent](/cck/components/cvr-movement-parent) | 2 | 2 |
| `VideoPlayers` | `VideoPlayer` (16384) | [CVR Video Player](/cck/components/cvr-video-player) | Solo props | 1 |
| `WindZones` | `WindZone` (32768) | Zonas de viento de Unity y Magica | Solo props | 2 |
| `FluidVolumes` | `FluidVolume` (65536) | [Fluid Volume](/cck/components/fluid-volume) | Solo props | 2 |
| `GravityZones` | `GravityZone` (131072) | [Gravity Zone](/cck/components/gravity-zone) | Solo props | 1 |
| `CustomShaders` | `CustomShaders` (262144) | Sustituye los shaders sin eliminar componentes, como se explica más adelante | 2 | 2 |
| `Scripts` | `Scripts` (524288) | Impide que se inicien los scripts de Lua | 1 | 1 |

Si un jugador selecciona **Show** para un avatar en la moderación personal, se conservan las cámaras, luces, huesos dinámicos, mallas dinámicas, colisionadores de dinámica y scripts aunque el filtro los retirara. Se siguen aplicando los filtros de audio, partículas, colisionadores y shaders.

Los scripts solo tienen efecto en ramas con scripting. La lista de la rama predeterminada `public` carece de reglas para los componentes de Lua y WASM, por lo que los retira de todos los avatares, props y mundos.

En los avatares, los colisionadores que se conservan reciben un `Rigidbody` cinemático sin gravedad si aún no tienen uno. En el avatar local se eliminan siempre los colisionadores sólidos bajo el hueso de la cadera para que no empujen al jugador. Las partículas de avatares y props nunca chocan con la capa 2 (`Ignore Raycast`) y la fuerza del colisionador se limita a `1000000`.

## Límites aplicados durante el filtrado [#limits-applied-while-filtering]

Para algunos tipos de componente se cuentan las unidades por cada copia cargada y se retiran las que superan el límite. Se permiten 100 fuentes de audio y 100 filtros de audio por avatar o prop, y un reproductor de video por prop. [Límites de contenido](/cck/content-limits) recoge los demás valores y los límites experimentales de Advanced Safety que puede activar cada jugador.

## Bloqueo de contenido y avatar sustituto [#blocked-content-and-the-fallback-avatar]

Cuando un avatar no se puede cargar o el juego debe impedir su carga, el jugador recibe el avatar sustituto del juego, que muestra el motivo como texto sobre el modelo. Los motivos proceden de la enumeración de indicadores `ABI_RC.Systems.ContentLoading.BlockReasons`.

| Motivo | Valor | Texto en el avatar sustituto | Causa |
|--------|-------|-----------------------------|-------|
| `NotLoggedIn` | 1 | Not Logged In | Avatar del jugador en la sala de inicio de sesión. |
| `AvatarRemoved` | 2 | Avatar Removed | El avatar ya no está disponible. |
| `LoadFailed` | 4 | Failed to load Avatar | Falló la creación del avatar a partir del paquete. |
| `BundleLoadFailed` | 8 | Bundle Load Failure | No se pudo cargar el paquete de recursos. |
| `AsyncError` | 16 | Async Error | Falló una tarea de configuración después del filtrado. |
| `FilterError` | 32 | Error | El filtro de contenido lanzó una excepción. |
| `Incompatible` | 64 | Content Incompatible | La API marca el avatar como incompatible por plataforma, versión no admitida o falta de una clave válida. |
| `MaxSize` | 128 | Blocked by Max Size | El archivo supera el valor `ContentFilterMaxDLSize` del jugador (en MB, `0` indica que no hay límite). |
| `SelfModeration` | 512 | Avatar Blocked by Self Moderation | El espectador ha bloqueado a quien lleva el avatar o al propio avatar. |
| `Hidden` | 1024 | Avatar Blocked by Visibility | El jugador forzó la ocultación del avatar. |
| `MatureContent` | 2048 | Avatar Blocked for Mature Content | Tiene la etiqueta `Explicit` o `Gore` y el jugador no ha activado el contenido para adultos. |
| `Visibility` | 4096 | Avatar Blocked by Visibility | El ajuste `ContentFilterVisibility` del jugador oculta los avatares de quienes no son amigos o los de todos. |
| De `Explicit` a `Jumpscare` | De 8192 a 1048576 | Avatar Blocked by (nombre de la etiqueta) | El avatar tiene una etiqueta que filtra el jugador, como se explica más adelante. |

El avatar sustituto usa las mismas capas de jugador que un avatar normal y pasa por la misma fase de instancia. Los props bloqueados no se generan y carecen de modelo sustituto. El motivo (por ejemplo, «Prop Blocked by Self Moderation», «Blocked by Max Size» o el nombre de una etiqueta) se muestra en el HUD. Para los props, el tamaño máximo se comprueba con `ContentFilterPropsMaxDLSize`. El filtro de visibilidad omite los props propios y los que genera el sistema nunca se bloquean.

## Contenido para adultos y etiquetas [#mature-content-and-content-tags]

Las etiquetas proceden de los metadatos que se fijan al subir el contenido: `Gore`, `Horror`, `Jumpscare`, `Explicit` (desnudez), `Suggestive`, `Violence`, `FlashingEffects`, `LoudAudio`, `ScreenEffects` y `LongRangeAudio`. El juego las comprueba en este orden.

1. Si se ha forzado la ocultación de un avatar o prop, se bloquea como `Hidden`.
2. Si el contenido está marcado como `Explicit` o `Gore`, se considera contenido para adultos. Si el jugador no ha habilitado ese contenido, se bloquea como `MatureContent`. La cuenta debe tener el desbloqueo y la opción activada. Mostrar el contenido mediante la moderación personal no evita este bloqueo.
3. A partir de este punto se muestra el contenido cuya visualización se haya forzado.
4. Las etiquetas `Explicit`, `Suggestive`, `FlashingEffects`, `ScreenEffects`, `Violence`, `Gore`, `Horror` y `Jumpscare` bloquean el contenido si el filtro correspondiente lo retira para quien lleva el avatar o generó el prop. Los valores predeterminados de `Explicit` y `Gore` son `0`, y los demás son `2`.
5. El filtro de visibilidad se aplica al final.

Las etiquetas `LoudAudio` y `LongRangeAudio` nunca bloquean un avatar o prop completo. Los filtros de audio de la tabla anterior actúan sobre los componentes con independencia de las etiquetas.

En los avatares, [Etiquetado avanzado](/cck/components/cvr-avatar) permite etiquetar GameObjects individuales. Durante la fase de instancia, se destruye cada entrada cuyas etiquetas filtre el espectador y se activa su `fallbackGameObject`. Las entradas con `Explicit` o `Gore` también se retiran si el espectador tiene desactivado el contenido para adultos. Si la cuenta carece del desbloqueo, se retiran ya durante la fase de origen.

## Filtrado de shaders personalizados [#custom-shader-filtering]

Cuando se aplica el filtro `CustomShaders` a un avatar o prop, cada material de esa copia recibe su propia instancia y el juego vuelve a buscar el shader por nombre mediante `Shader.Find`. Si encuentra un shader con ese nombre, lo usa. En caso contrario aplica el shader `Standard` de Unity. El filtro también incluye los materiales que solo se introducen mediante animaciones, de modo que una sustitución animada no recupera el shader original. En la vista previa del avatar del menú solo se aplican los filtros de partículas y shaders personalizados.

Como `Standard` conserva las propiedades cuyos nombres coinciden, un material que use `_MainTex` para la textura principal y `_Color` para el color mantiene un aspecto parecido después de la sustitución.

## Shaders sin compatibilidad con Single Pass Instanced [#shaders-without-single-pass-instanced-support]

ChilloutVR renderiza VR en estéreo con Single Pass Instanced (SPI). Algunos shaders escritos para el antiguo modo estéreo de doble ancho solo se ven en un ojo. La API asigna una versión de compatibilidad a cada avatar, prop y mundo, y el contenido marcado como `NotSpi` recibe la corrección `ShaderReplacement`. `ABI_RC.Core.LegacyMitigation.NonSpiHelper` aplica una estrategia según el mundo activo.

| Mundo actual | Modo del jugador | Estrategia | Efecto |
|---------------|-----------|----------|--------|
| Sin SPI | VR o Desktop | Multi-Pass manual | En VR, cada ojo se dibuja con su propia cámara y se activa la palabra clave global `CVR_NON_SPI_HACK`. Los avatares y props sin SPI conservan sus shaders. Nunca se sustituyen los shaders del mundo. |
| SPI | VR | Sustitución de shaders | Se aplica a los avatares y props sin SPI la misma búsqueda por nombre que en el filtro de shaders personalizados. |
| SPI | Desktop | Ninguna | No se aplica ningún cambio. |

Al cambiar entre Desktop y VR, el juego vuelve a elegir la estrategia y sustituye los shaders que aún estén pendientes de sustitución. La API también puede marcar un paquete sin SPI para omitir las medidas de compatibilidad, por ejemplo después de procesarlo en el servidor. En ese caso, el juego lo trata como contenido moderno. Como Desktop no necesita estas medidas, el contenido sin SPI debe probarse siempre en VR y en un mundo moderno.

## Correcciones de contenido antiguo [#legacy-content-fixes]

Cuando se monta un paquete, se le asigna un conjunto de `ContentFixes`.

| Corrección | Valor | Se aplica a | Efecto |
|-----|-------|------------|--------------|
| `ReadableColliderMeshes` | 1 | Todos los paquetes | Un `MeshCollider` con una malla no legible recibe una copia legible, salvo que use las opciones predeterminadas de preparación con una escala uniforme. |
| `ShaderReplacement` | 2 | Versión de compatibilidad `NotSpi` | Permite la sustitución de shaders descrita arriba. |
| `TerrainFoliage` | 4 | Paquetes compilados con Unity 2019 | En mundos con terreno, la hierba que se cargó como `Legacy Shaders/Diffuse` vuelve a usar el shader `Hidden/TerrainEngine/Details/WavingDoublePass` del paquete. |

En mundos compilados antes de Unity 6 también se vuelven a buscar por nombre los shaders de los materiales de TextMeshPro.

## Instanciación de materiales [#material-instancing]

Los avatares y props no siempre reciben su propia copia de cada material. Con el ajuste experimental `ExperimentalContentFilterMinimalInstancing` activado de forma predeterminada, cada copia cargada solo recibe una instancia propia de los materiales que contienen una textura de renderizado. Se copian todos los materiales si el contenido tiene un script de Lua o WASM, si se sustituyen los shaders mediante el filtro de shaders personalizados o por incompatibilidad con SPI, o si el jugador desactiva el ajuste. Los demás conservan el material compartido del paquete, que usan todas las copias cargadas del mismo avatar o prop.

También se copian las texturas de renderizado que usan los materiales copiados, las texturas de destino de las cámaras y las salidas de los reproductores de video. El juego se encarga de actualizar en tiempo real las texturas de tipo Custom Render Texture. Cuando se copia algún material, se copia también el controlador del Animator para que las animaciones que sustituyen materiales apunten a las copias. Los mundos nunca reciben materiales por copia.

Las escrituras en un material compartido afectan a todas las copias de la instancia. Como [CVR Material Driver](/cck/components/cvr-material-driver) escribe en el material compartido, para conseguir un aspecto por avatar se pueden animar las propiedades del material en el renderizador. Unity aplica esos valores por renderizador sin modificar el recurso compartido.

## Otros cambios que aplica el filtro [#other-things-the-filter-always-does]

| Contenido | Cambio |
|----|--------|
| Todo el contenido | La etiqueta de cada GameObject pasa a `Untagged`. Se desactivan las llamadas de UnityEvent sin destino, las que apuntan a tipos o métodos no permitidos para ese contenido y las que apuntan a objetos externos al contenido. |
| Avatares y props | Los renderizadores pasan a la capa de ordenación `0` y tienen un orden máximo de `1`. Se retira cualquier `Camera` sin textura de destino y se acota la profundidad de cámara de `1` a `99`. Se espacializan las fuentes de audio con Spatial Blend de `1`. |
| Mundos | Una `Camera` sin textura de destino queda deshabilitada. Los objetos en capas reservadas pasan a `Default` (véase [Capas](/cck/layers)). Si la escena carece de `CVRWorld`, se desactivan todas sus llamadas de UnityEvent. |
| Props | Los objetos en capas no permitidas para props pasan a `Default` (véase [Capas](/cck/layers)). |
| Avatares | Cada objeto pasa a la capa del jugador local o remoto. |

## Compatibilidad del contenido con el filtro [#making-your-content-survive-the-filter]

| Elemento | Configuración |
|------------|---------|
| Audio | Conviene fijar Spatial Blend en `1` salvo que el sonido deba oírse en todas partes, y usar menos de 100 fuentes de audio. El contenido debe poder funcionar sin filtros de audio, ya que la mayoría de los jugadores solo los permiten a sus amigos. |
| Cámaras y proyectores | Cada cámara debe tener una textura de renderizado como destino. El contenido debe conservar un aspecto correcto cuando se filtren las cámaras. |
| Shaders personalizados | Conviene asignar valores a `_MainTex` y `_Color` para conservar el aspecto con `Standard` y usar shaders compatibles con SPI. |
| Contenido publicado con versiones antiguas | Puede volver a publicarse con un CCK actual. El contenido marcado como incompatible con SPI o compilado con Unity 2019 pasa por las correcciones anteriores. |
| Partes etiquetadas | El etiquetado debe reflejar el contenido del avatar. Las entradas de Advanced Tagging pueden definir un `fallbackGameObject` para sustituir las partes filtradas. |
| Colisionadores, tela y luces | Son opcionales para el espectador, que puede desactivarlos por separado. |
| Scripts | El contenido debe poder usarse sin scripts. El ajuste predeterminado solo permite los de amigos y la rama estable los elimina. |
| Tamaño de archivo | Conviene mantener el paquete pequeño porque los jugadores pueden fijar un tamaño máximo de descarga. |
| Etiquetas de GameObject | Todas se restablecen a `Untagged`, por lo que el funcionamiento del contenido no debe depender de ellas. |
| UnityEvents | Las llamadas deben apuntar a destinos permitidos dentro del mismo contenido. |
| Materiales compartidos | Los cambios se muestran en todas las copias salvo que el material tenga una instancia propia. |

## Cámaras con renderizado a textura [#cameras-that-render-to-a-texture]

La primera vez que una cámara renderiza en una `targetTexture`, el juego añade `ABI_RC.Core.LegacyMitigation.CameraDeactivationGuard` (en `Assembly-CSharp.dll`) al GameObject de la cámara. Cuando se desactiva ese GameObject, el componente de protección deshabilita la cámara si estaba habilitada. Al reactivar el GameObject, vuelve a habilitarla aunque un script o una animación la haya deshabilitado durante la pausa. Por ello, si se intenta apagar una cámara deshabilitando el componente mientras su GameObject está inactivo, la cámara volverá a habilitarse al reactivar el GameObject.

## Documentación relacionada [#related]

[Componentes permitidos](/cck/allowed-components) recoge los componentes que conserva cada tipo de contenido, [Límites de contenido](/cck/content-limits) los máximos por contenido y [Capas](/cck/layers) las reglas de las capas. Las páginas de [Componentes del CCK](/cck/components/) indican la categoría de filtro de cada componente.

## Código fuente [#source]

`ABI_RC.Core.Util.ContentFiltering.ContentFilter`, `ContentPermissions`, `ContentProfiles`, `Removable`, `ContentFixes`, `ABI_RC.Systems.ContentLoading.BlockReasons`, `ABI_RC.Systems.ContentLoading.AvatarLoader` y `ABI_RC.Core.LegacyMitigation.NonSpiHelper` en `Assembly-CSharp.dll`.
