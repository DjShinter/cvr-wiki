---
title: "Dinámica: Dynamic Bones, Magica Cloth y viento"
description: "Movimiento secundario de avatares y props en la versión actual del juego: Dynamic Bones, Magica Cloth 1 y 2, colisiones entre jugadores, zonas de viento, gravedad sincronizada en red, reinicios tras teletransportes y filtros de contenido."
tags: [avatars, props, dynamics, magica-cloth, dynamic-bones, wind, runtime]
source: "ABI_RC.Core.Player.CVRDynamicsManager (Assembly-CSharp.dll)"
sourceHash: "f9a1d757d40c"
---

El movimiento secundario es el de las partes que oscilan, rebotan o se mueven libremente, como el pelo, las colas, las orejas, las faldas y las telas. ChilloutVR lo simula con tres sistemas: Dynamic Bones, Magica Cloth 1 y Magica Cloth 2. Una vez cargado el avatar o prop, el juego adapta los ajustes de ocultación, gestiona el contacto de las manos de otros jugadores con sus elementos dinámicos y aplica el viento y la gravedad. Los filtros de contenido de cada espectador pueden eliminar parte de estos elementos.

## Sistemas compatibles [#supported-systems]

Ninguno de los tres sistemas viene incluido en el CCK. Los paquetes se importan en el proyecto desde Unity Asset Store y sus componentes se utilizan de la forma habitual, sin módulos adicionales del CCK. El juego incorpora su propia copia de cada sistema y ejecuta con ella los componentes guardados en el contenido.

| Sistema | Contenido permitido | Observaciones |
|--------|------------|-------|
| Dynamic Bones (`DynamicBone`, `DynamicBoneCollider`, `DynamicBonePlaneCollider`) | Avatares, props y mundos | El juego usa su propia implementación, por lo que algunos detalles difieren de la versión de Asset Store. Los componentes con varias raíces aplican sus curvas de distribución a todas ellas. |
| Magica Cloth 2 (`MagicaCloth`, `MagicaCapsuleCollider`, `MagicaSphereCollider`, `MagicaPlaneCollider`) | Avatares, props y mundos | Admite Mesh Cloth, Bone Cloth y Bone Spring. |
| Magica Cloth 1 (`MagicaBoneCloth`, `MagicaBoneSpring`, `MagicaMeshCloth`, `MagicaMeshSpring`, `MagicaRenderDeformer`, `MagicaVirtualDeformer` y sus colisionadores) | Avatares, props y mundos | `MagicaAvatar`, `MagicaAvatarParts`, `MagicaPhysicsManager` y los componentes de viento de Magica Cloth 1 solo se admiten en mundos. |
| `Cloth` de Unity | Solo mundos | Se elimina de avatares y props. |

Magica Cloth 2 es un recurso de pago que se adquiere por separado. El juego hace referencia a él por su nombre de ensamblado habitual, `MagicaClothV2`, así que se debe importar el paquete tal como viene, sin renombrar su definición de ensamblado. Antes de actualizar la copia del proyecto, conviene consultar las notas de la versión para comprobar qué versión de Magica Cloth 2 incluye el juego.

## Ajustes de ocultación que aplica el juego [#culling-settings-the-game-enforces]

Al cargar un avatar o un prop, el juego modifica los ajustes de ocultación por cámara de los componentes de Magica. Por eso, los ajustes efectivos pueden diferir de los configurados en el Inspector.

| Componente | Avatar propio | Todas las demás copias (avatares de otros jugadores y todos los props) |
|-----------|-----------------|---------------------------------------------------------|
| Magica Cloth 2, Mesh Cloth | Ocultación por cámara en `Off` | Ocultación por cámara en `Keep` (pausa mientras está oculto), método `ManualRenderer`, con los propios renderizadores de origen de la tela como referencia para la ocultación |
| Magica Cloth 2, Bone Cloth y Bone Spring | Ocultación por cámara en `Off` | Conserva la configuración del creador |
| Magica Cloth 1, todos los tipos de tela | Se sustituye el modo de ocultación | Se sustituye el modo de ocultación de Mesh Cloth. El resto de los tipos conserva la configuración del creador |

La simulación de la tela del avatar propio nunca se pausa, incluso al mirar en otra dirección o usar un espejo. Si Bone Cloth de Magica Cloth 2 conserva el modo de ocultación predeterminado `AnimatorLinkage`, sigue el ajuste del `Animator` del avatar. El juego configura todos los componentes `Animator` de avatares en Always Animate, incluidas las copias de los demás jugadores. Magica interpreta ese ajuste como ocultación en `Off`, por lo que Bone Cloth sigue simulándose en los avatares de otros jugadores aunque ninguno de sus renderizadores esté visible. La ocultación por distancia, campo de visión o posición en la clasificación sigue desactivando el avatar completo, incluidos los componentes de tela (véase [Escalado y ocultación](/avatars/scaling-and-culling#what-happens-when-an-avatar-is-culled)).

En avatares, el juego también desactiva la gestión de teletransportes de Magica (establece `teleportMode` de Magica Cloth 2 en None y desactiva `ResetAfterTeleport` de Magica Cloth 1), ya que se encarga de reiniciar la tela por su cuenta. Véase [Teletransportes](#teleports) más adelante.

## Colisiones entre jugadores [#intercollision]

Las colisiones entre jugadores permiten que los colisionadores de un jugador desplacen Dynamic Bones y Magica Cloth 2 de otro. Dependen por completo de los ajustes de cada espectador en Settings > Interactions > Dynamic Bone Interaction, por lo que el avatar no puede forzar su activación ni desactivación. Magica Cloth 1 no participa en estas colisiones.

| Ajuste (clave) | Valores | Valor predeterminado | Función |
|---------------|--------|---------|------------------|
| Enable Interaction (`InteractionDynamicBoneInterCollisionEnabled`) | Activado, desactivado | Activado | Interruptor general. |
| I can interact with (`InteractionDynamicBoneInterCollisionRelationFromMe`) | None, Friends, Everyone | Friends | Qué jugadores pueden recibir el contacto de los colisionadores del jugador local en sus elementos dinámicos. |
| Can interact with me (`InteractionDynamicBoneInterCollisionRelationForMe`) | None, Friends, Everyone | Friends | Qué jugadores pueden tocar con sus colisionadores los elementos dinámicos del jugador local. |
| Global Interaction (`InteractionDynamicBoneInterCollisionRelationGlobal`) | None, Friends, Everyone | None | Colisiones entre otras dos partes. Con Friends, ambas deben ser amigas del jugador local. |
| Collision Placement (`InteractionDynamicBoneInterCollisionPlacement`) | Hands, HandAndFingers, Everything | Hands | Qué colisionadores se comparten, según el hueso humanoide del que descienden. |

Para clasificar la posición de un colisionador, se busca el hueso humanoide más cercano entre sus antecesores, hasta un máximo de 20 niveles. Hands comparte los colisionadores situados bajo el hueso de la mano izquierda o derecha. HandAndFingers añade los de los huesos de los dedos y Everything comparte todos, incluidos los que no descienden de ningún hueso humanoide.

El juego solo considera propios o de amigos los avatares de los jugadores. Los props se clasifican según la relación de amistad con quien los generó, y si los generó el propio jugador, no cuentan como propios ni como pertenecientes a un amigo. Por ello, con las relaciones predeterminadas en Friends, las manos del jugador local no pueden tocar la tela de los props que él mismo generó. Para ello se necesita Everyone.

### Colisionadores de manos predeterminados [#default-hand-colliders]

Para que las manos funcionen en todos los avatares, el juego añade un colisionador de Dynamic Bones y un colisionador de cápsula de Magica Cloth 2 a los huesos de ambas manos de un avatar humanoide cuando no encuentra ninguno del tipo correspondiente en la jerarquía de cada mano. Su tamaño se obtiene midiendo la longitud de los huesos de la mano. Si ya existe un colisionador de ese tipo bajo la mano, el juego lo utiliza y lo marca como colisionador de mano sin añadir otro. Los colisionadores de mano personalizados permiten controlar el tamaño efectivo de las manos al interactuar con la dinámica de otros jugadores.

### Colisionadores compartidos [#which-colliders-are-shared]

Dynamic Bones excluye los colisionadores cuyo campo `Bound` está en `Inside`, los colisionadores planos y los que superan un tamaño de `0.5`. El tamaño se calcula multiplicando el mayor eje de la escala en coordenadas del mundo por el mayor de los tres valores: radio, segundo radio y altura. En Magica Cloth 2 nunca se comparten los colisionadores planos.

Para restringir un colisionador de Dynamic Bones al propio avatar, se añade `NIC` entre corchetes al nombre del GameObject, por ejemplo `HandCollider [NIC]`. Al inicializar el colisionador, el juego comprueba el patrón `\[.*NIC.*\]`, que distingue mayúsculas de minúsculas. Si coincide, desactiva las colisiones de ese colisionador con otros jugadores, por lo que sigue afectando a los huesos del propio avatar pero no a los ajenos. Los colisionadores de Magica Cloth 2 no disponen de una etiqueta de nombre equivalente.

### Colisiones globales de Magica Cloth 2 [#global-collisions-for-magica-cloth-2]

Desde 2026.4.0, las colisiones entre jugadores de Magica Cloth 2 utilizan un conjunto compartido de colisionadores en lugar de añadir cada colisionador permitido a cada componente de tela. Cada tela recibe únicamente los colisionadores de avatares y props cuyo punto de referencia está a 3 m o menos del suyo. El juego actualiza el conjunto aproximadamente una vez por segundo, lo que evita tirones en instancias concurridas con Global Interaction activado. Las colisiones entre jugadores de Dynamic Bones no tienen ese límite de distancia.

## Viento [#wind]

Basta con colocar una fuente de viento en un prop o un mundo, un `WindZone` de Unity o un `MagicaWindZone` de Magica Cloth 2 (los componentes de viento de Magica Cloth 1 solo funcionan en mundos), para que afecte a todos los sistemas: el viento de Unity (árboles del terreno y cualquier otro elemento que consulte los componentes Wind Zone de Unity), Magica Cloth 1, Magica Cloth 2 y Dynamic Bones. Al cargar el contenido, el juego añade al objeto las fuentes de viento equivalentes de los demás sistemas con los ajustes de la tabla siguiente, de modo que no hace falta colocar una de cada tipo. Una fuente de Magica también hace que el viento de Unity cambie de dirección al girar el objeto.

Las fuentes de viento solo se admiten en props y mundos. Los avatares no admiten componentes Wind Zone de Unity ni `MagicaWindZone`, así que un avatar no puede generar viento que mueva su propio pelo. El antiguo ajuste de viento para Dynamic Bones se ha eliminado. El viento siempre afecta a Dynamic Bones, y cada espectador puede eliminar las zonas de viento de los props mediante el filtro de contenido Wind Zones.

| Componente de origen | Modo resultante | Ajustes que se copian del componente | Ajustes que no se copian |
|-----------|---------|----------------------------|------------|
| `WindZone` de Unity, Directional | Direccional global | Main, Turbulence, Pulse Magnitude, Pulse Frequency. La dirección es la del eje frontal del objeto. | |
| `WindZone` de Unity, Spherical | Esférico radial | Main, Turbulence, Pulse Magnitude, Pulse Frequency | Radius. La zona siempre recibe un radio de `10` y el juego también establece el campo Radius de la propia zona de Unity en `10`. |
| `MagicaWindZone` | El mismo modo: global, esférico, caja o esférico radial | Main, turbulencia, ángulos de dirección, atenuación, indicador de suma y radio o tamaño de caja | Magnitud y frecuencia de pulsación |
| Viento direccional de Magica Cloth 1 | Direccional global | Main, turbulencia, frecuencia y dirección | Magnitud de pulsación |
| Viento de área de Magica Cloth 1 | Direccional en caja o esférico direccional | Main, turbulencia, frecuencia, dirección, radio y tamaño del área | Atenuación |

Los ajustes que no se copian conservan los valores predeterminados del juego: intensidad `5` (intervalo de `0` a `30`), turbulencia `1`, radio `10`, tamaño de caja de `10` en cada eje, ángulos de dirección `0`, magnitud de pulsación `0.5`, frecuencia de pulsación `0.5`, una curva de atenuación suave que pasa de `1` en el centro a `0` en el borde y una zona no aditiva. Dynamic Bones mide una zona esférica multiplicando el radio por la escala del objeto en el eje X, y una zona de caja en el espacio local del objeto, por lo que al escalar el objeto también cambia el tamaño de la zona.

| Modo | Wind Zone de Unity | Magica Cloth 2 | Magica Cloth 1 |
|------|-----------------|----------------|----------------|
| Direccional global | Directional | Global | Viento direccional |
| Esférico direccional | Directional | Sphere | Viento de área con el radio |
| Direccional en caja | Directional | Box | Viento de área con el tamaño de caja |
| Esférico radial | Spherical | Sphere radial | Viento de área con el radio |

### Combinación de zonas en Dynamic Bones [#how-dynamic-bones-combine-zones]

Dynamic Bones combina las fuerzas del viento del mismo modo que Magica Cloth 2. En cada fotograma, el juego toma una muestra del viento en un solo punto por conjunto de Dynamic Bones (el centro de los huesos del avatar o prop), en lugar de hacerlo por hueso:

1. El juego tiene en cuenta todas las zonas que ejercen una fuerza apreciable en ese punto. Una zona global se considera de tamaño infinito.
2. De las zonas no aditivas, la de menor volumen proporciona la fuerza base, de modo que una pequeña zona de ráfagas sustituye a la brisa general del mundo.
3. Se suma la fuerza de hasta tres zonas aditivas en el orden en que se activaron. Las demás zonas aditivas se ignoran.

## Gravedad [#gravity]

Las zonas de gravedad y los cambios en la gravedad del mundo también modifican el movimiento de los elementos dinámicos. La dirección se sincroniza por red. El cliente incluye la gravedad que aplica al jugador en sus datos de movimiento, y los demás clientes aplican esa dirección a Dynamic Bones, Magica Cloth 1 y Magica Cloth 2 de sus copias del avatar. Así, todos ven caer el pelo en la misma dirección. Las zonas se describen en [Gravity Zone](/cck/components/gravity-zone).

## Teletransportes [#teleports]

Cuando un jugador se teletransporta sin interpolación, por ejemplo al reaparecer, tanto su cliente como los clientes remotos reinician Dynamic Bones, Magica Cloth 1 y Magica Cloth 2 de su avatar sin alterar la pose actual. De esta forma, el pelo y la tela pasan directamente a la posición nueva, sin estirarse por el mapa ni vibrar. Por este motivo, el juego desactiva la detección de teletransportes de Magica en avatares.

## Desactivación de Dynamic Bones [#disabling-dynamic-bones]

Cuando se desactiva un `DynamicBone` que el juego ya está simulando, por ejemplo mediante una animación que activa y desactiva el componente o su GameObject, el juego devuelve los huesos a la posición y rotación locales que tenían al configurar el componente. El hueso raíz conserva su posición y solo recupera su rotación si no se ramifica en varios hijos. Antes de la compilación 27541677 (2026-12-20), los huesos conservaban su última pose simulada.

## Filtros de contenido [#content-filters]

Los filtros de contenido de cada espectador pueden eliminar elementos de dinámica del avatar o prop antes de que aparezca. En Settings > Content Filters, cada entrada de Removables admite los valores Hide, Friends o Show. La página [Filtrado de contenido](/cck/content-filtering) recoge los valores predeterminados. La tabla indica qué componentes de los sistemas de dinámica elimina cada filtro.

| Filtro | Componentes que elimina |
|--------|---------|
| Bone Dynamics | `DynamicBone`, Bone Cloth y Bone Spring de Magica Cloth 2, y `MagicaBoneCloth` y `MagicaBoneSpring` de Magica Cloth 1 |
| Cloth Dynamics | Mesh Cloth de Magica Cloth 2 y `MagicaMeshCloth` de Magica Cloth 1 |
| Bone Dynamics y Cloth Dynamics a la vez | `MagicaMeshSpring`, `MagicaRenderDeformer` y `MagicaVirtualDeformer` de Magica Cloth 1 |
| Dynamics Colliders | `DynamicBoneCollider`, `DynamicBonePlaneCollider` y todos los colisionadores de Magica Cloth 1 y 2 |
| Wind Zones (solo props) | `WindZone` de Unity y `MagicaWindZone`, junto con las fuentes de viento que el juego añadió para esos componentes |

Antes de 2026.4.0, el filtro Cloth Dynamics solo eliminaba Mesh Cloth de Magica Cloth 2 si también se filtraba Bone Dynamics. Ahora cada filtro elimina su tipo de tela de manera independiente.

El avatar debe mantener un aspecto correcto si se eliminan los elementos de dinámica. Una falda que solo tiene forma de falda mientras se simula la tela se verá deformada para quienes apliquen el filtro. Para comprobarlo, se establecen Bone Dynamics y Cloth Dynamics en Hide y se mantiene activado Filter Own Avatar (aplica los filtros al propio avatar y está activado de manera predeterminada). Después se vuelve a cargar el avatar y se observa su aspecto en un espejo.

## Páginas relacionadas [#related]

La página [Escalado y ocultación](/avatars/scaling-and-culling) explica qué ocurre con la dinámica de los avatares remotos cuando se ocultan. [CVR Avatar](/cck/components/cvr-avatar) describe el componente raíz y [CVR Pointer](/cck/components/cvr-pointer) explica por qué no conviene colocar punteros bajo Magica Cloth.
