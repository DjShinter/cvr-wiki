---
title: "Dinámica: Dynamic Bones, Magica Cloth y viento"
description: "Movimiento secundario de avatares y props con Dynamic Bones, Magica Cloth 1 y 2, colisiones entre jugadores, viento con CVRWindZone, gravedad sincronizada, reinicios tras teletransportes y filtros de contenido."
tags: [avatars, props, dynamics, magica-cloth, dynamic-bones, wind, runtime]
source: "ABI_RC.Core.Player.CVRDynamicsManager (Assembly-CSharp.dll)"
sourceHash: "40a9c2c6f8bf"
---

El movimiento secundario abarca elementos que oscilan, rebotan o se deforman por su cuenta, como el pelo, las colas, las orejas y las prendas. ChilloutVR lo simula con Dynamic Bones, Magica Cloth 1 y Magica Cloth 2. Al cargar un avatar o un prop, el juego puede cambiar los ajustes de ocultación, conectar las colisiones con las manos de otros jugadores y aplicar viento y gravedad, siempre que el filtro del espectador conserve los componentes.

## Sistemas compatibles [#supported-systems]

Los tres sistemas se importan desde Unity Asset Store y sus componentes se usan como de costumbre. El CCK no incluye los paquetes ni ofrece módulos para ellos. El juego ejecuta los componentes serializados con su propia copia de cada sistema.

| Sistema | Contenido permitido | Observaciones |
|--------|------------|-------|
| Dynamic Bones (`DynamicBone`, `DynamicBoneCollider`, `DynamicBonePlaneCollider`) | Avatares, props y mundos | El juego usa una implementación propia basada en tareas (`Zettai.DbJobsAvatarManager`). Los componentes con varias raíces aplican sus curvas de distribución a todas ellas. |
| Magica Cloth 2 (`MagicaCloth`, `MagicaCapsuleCollider`, `MagicaSphereCollider`, `MagicaPlaneCollider`) | Avatares, props y mundos | Funciona sin módulos del CCK y admite Mesh Cloth, Bone Cloth y Bone Spring. |
| Magica Cloth 1 (`MagicaBoneCloth`, `MagicaBoneSpring`, `MagicaMeshCloth`, `MagicaMeshSpring`, `MagicaRenderDeformer`, `MagicaVirtualDeformer` y sus colisionadores) | Avatares, props y mundos | `MagicaAvatar`, `MagicaAvatarParts`, `MagicaPhysicsManager` y los componentes de viento de Magica Cloth 1 solo se permiten en mundos. |
| `Cloth` de Unity | Solo mundos | Se elimina de avatares y props. |

Magica Cloth 2 es un recurso de pago que se adquiere por separado. El juego lo referencia por su nombre de ensamblado habitual, `MagicaClothV2`, por lo que el paquete debe importarse sin cambiar el nombre de su definición de ensamblado. La compilación actual del juego no registra la versión de Magica Cloth 2 que incluye. Antes de actualizar el paquete en un proyecto, conviene consultar las notas de la versión.

## Ajustes de ocultación que aplica el juego [#culling-settings-the-game-enforces]

Al cargar un avatar o un prop, el juego ajusta la ocultación por cámara de los componentes de Magica. Los ajustes efectivos pueden diferir de los del Inspector.

| Componente | Avatar local | Copias remotas de avatares y todos los props |
|-----------|-----------------|---------------------------------------------------------|
| Magica Cloth 2, Mesh Cloth | Ocultación por cámara en `Off` | Ocultación por cámara en `Keep` (pausa mientras no es visible), con el método `ManualRenderer` y los renderizadores de origen de la tela como referencia |
| Magica Cloth 2, Bone Cloth y Bone Spring | Ocultación por cámara en `Off` | Conserva la configuración original |
| Magica Cloth 1, todos los tipos de tela | Se sustituye el modo de ocultación | Se sustituye el modo de ocultación de Mesh Cloth y se conserva la configuración del resto |

La tela del avatar local nunca se pausa, por lo que sigue simulándose cuando queda fuera de la vista o se usa un espejo. Si Bone Cloth de Magica Cloth 2 conserva el modo predeterminado `AnimatorLinkage`, sigue el ajuste de su `Animator`. El juego configura los animators remotos en Cull Update Transforms, que corresponde a `Reset`. Por eso, Bone Cloth se reinicia cuando ninguno de sus renderizadores está visible en un avatar remoto.

En los avatares, el juego desactiva también la gestión de teletransportes de Magica. Establece `teleportMode` de Magica Cloth 2 en None y desactiva `ResetAfterTeleport` en Magica Cloth 1, ya que reinicia la tela por su cuenta. Véase [Teletransportes](#teleports).

## Colisiones entre jugadores [#intercollision]

Las colisiones entre jugadores permiten que los colisionadores de un jugador desplacen Dynamic Bones y Magica Cloth 2 de otro jugador. `CVRDynamicsManager` gestiona estas colisiones, que dependen por completo de los ajustes de cada espectador. El avatar no puede forzar su activación ni su desactivación. Magica Cloth 1 queda fuera de este sistema.

| Clave del ajuste | Valores | Valor tras la migración de ajustes | Función |
|-------------|--------|-------------------------------------|------------------|
| `InteractionDynamicBoneInterCollisionEnabled` | Activado, desactivado | Activado | Interruptor general. |
| `InteractionDynamicBoneInterCollisionRelationFromMe` | `None`, `Friends`, `Everyone` | `Friends` | Determina qué jugadores pueden recibir colisiones de los colisionadores del jugador local. |
| `InteractionDynamicBoneInterCollisionRelationForMe` | `None`, `Friends`, `Everyone` | `Friends` | Determina qué jugadores pueden enviar colisiones a la dinámica del jugador local. |
| `InteractionDynamicBoneInterCollisionRelationGlobal` | `None`, `Friends`, `Everyone` | `None` | Colisiones entre otras dos partes. Con `Friends`, ambas deben ser amigas del jugador local. |
| `InteractionDynamicBoneInterCollisionPlacement` | `Hands`, `HandAndFingers`, `Everything` | `Hands` | Determina qué colisionadores se comparten según el hueso humanoide bajo el que estén. |

La posición de cada colisionador se clasifica según el hueso humanoide más cercano que se encuentre al recorrer sus padres, hasta un máximo de 20 niveles. `Hands` comparte los colisionadores situados bajo el hueso de la mano izquierda o derecha, `HandAndFingers` añade los de los huesos de los dedos y `Everything` incluye todos, aunque no estén bajo un hueso humanoide.

El juego solo clasifica avatares como propios o como avatares de amigos. Los props se clasifican según la relación de amistad con el jugador que los generó. Un prop que generó el propio jugador no cuenta como propio ni como prop de un amigo. Por ello, con las relaciones predeterminadas en `Friends`, las manos del avatar local no pueden tocar la tela de un prop que ese jugador haya generado. Para ello se necesita `Everyone`.

### Colisionadores de manos predeterminados [#default-hand-colliders]

En cada mano de un avatar humanoide, el juego añade al hueso un colisionador de Dynamic Bones y uno de cápsula de Magica Cloth 2 si no encuentra ninguno del tipo correspondiente bajo esa mano. Los dimensiona a partir de la longitud de los huesos de la mano. Si ya hay un colisionador de ese tipo en la jerarquía de la mano, lo marca como colisionador de mano y no añade otro. Los colisionadores personalizados permiten controlar el tamaño efectivo de las manos al interactuar con la dinámica de otros jugadores.

### Colisionadores compartidos [#which-colliders-are-shared]

En Dynamic Bones se excluyen los colisionadores con `Bound` en `Inside`, los planos y los que superan un tamaño de `0.5`. El tamaño resulta de multiplicar el mayor eje de la escala en coordenadas del mundo por el mayor valor entre el radio, el segundo radio y la altura. En Magica Cloth 2 nunca se comparten los colisionadores planos.

Para limitar un colisionador de Dynamic Bones al propio avatar, se añade `NIC` entre corchetes al nombre de su GameObject, por ejemplo `HandCollider [NIC]`. Al iniciarlo, el juego comprueba el patrón `\[.*NIC.*\]`, que distingue mayúsculas de minúsculas. Si coincide, el colisionador sigue afectando a los huesos propios y queda excluido de las colisiones con otros jugadores. Magica Cloth 2 no tiene una etiqueta equivalente.

### Colisiones globales de Magica Cloth 2 [#global-collisions-for-magica-cloth-2]

Desde 2026.4.0, las colisiones entre jugadores de Magica Cloth 2 usan un conjunto compartido de colisionadores. Cada tela solo recibe los de avatares y props cuyo punto de referencia esté a menos de 3 m del suyo. El juego actualiza el conjunto aproximadamente una vez por segundo, lo que evita tirones en instancias concurridas con la relación global activada. Las colisiones entre jugadores de Dynamic Bones no tienen ese límite de distancia.

## Viento [#wind]

Todo el viento del juego pasa por `ABI.CCK.Components.CVRWindZone` en `Assembly-CSharp.dll`. El componente no está en el CCK. Cuando se carga un mundo o un prop, el juego añade un `CVRWindZone` junto a cada `WindZone` de Unity, `MagicaWindZone` de Magica Cloth 2 y componente de viento de Magica Cloth 1 que encuentra. Copia sus ajustes y crea los componentes equivalentes que falten en el mismo objeto. Así, una sola zona controla el viento de Unity (por ejemplo, en árboles del terreno), de Magica Cloth 1, de Magica Cloth 2 y de Dynamic Bones.

Las fuentes de viento solo se permiten en props y mundos. Los avatares ya no admiten componentes Wind Zone de Unity, `MagicaWindZone` ni `CVRWindZone`, por lo que no pueden aplicar viento a su propio pelo. El ajuste de viento de Dynamic Bones se retiró y el viento siempre afecta a ese sistema. El espectador puede retirar las zonas de viento de los props con el filtro de contenido correspondiente.

| Campo de `CVRWindZone` | Valor predeterminado | Intervalo | Observaciones |
|---------------------|---------|-------|-------|
| `mode` | `GlobalDirectional` | | Valores en la tabla siguiente. |
| `windMain` | `5` | De `0` a `30` | Intensidad. |
| `windTurbulence` | `1` | De `0` a `1` | |
| `radius` | `10` | | Modos esféricos. |
| `boxSize` | `(10, 10, 10)` | | Modo de caja. |
| `directionAngleX`, `directionAngleY` | `0` | De `-180` a `180` | Dirección respecto al objeto en los modos direccionales. |
| `windPulseMagnitude` | `0.5` | De `0` a `1` | Se transfiere al viento de Unity. |
| `windPulseFrequency` | `0.5` | De `0` a `10` | Se transfiere al viento de Unity y a Magica Cloth 1. |
| `attenuation` | Curva suave en ambos extremos, de `1` a `0` | | Atenuación desde el centro hasta el borde de la zona. |
| `isAddition` | `false` | | Zona aditiva. |

| Modo | Unity Wind Zone | Magica Cloth 2 | Magica Cloth 1 |
|------|-----------------|----------------|----------------|
| `GlobalDirectional` | Directional | Global | `MagicaDirectionalWind` |
| `SphereDirectional` | Directional | Sphere | `MagicaAreaWind` con `radius` |
| `BoxDirectional` | Directional | Box | `MagicaAreaWind` con `boxSize` |
| `SphereRadial` | Spherical | Sphere radial | `MagicaAreaWind` con `radius` |

Al convertir componentes, un Wind Zone de Unity configurado en Directional pasa a `GlobalDirectional` y uno configurado en Spherical pasa a `SphereRadial`. Ambos conservan la intensidad, la turbulencia y los dos valores de pulsación. Un `MagicaWindZone` conserva el modo, la intensidad, la turbulencia, la dirección, la atenuación, el tamaño y la opción de suma. El viento direccional de Magica Cloth 1 pasa a `GlobalDirectional` y el viento de área a `BoxDirectional` o `SphereDirectional`. Los valores que el componente original no contiene conservan los predeterminados de la tabla.

### Combinación de zonas en Dynamic Bones [#how-dynamic-bones-combine-zones]

Dynamic Bones combina el viento del mismo modo que Magica Cloth 2. En cada fotograma, el juego toma una sola muestra por conjunto de Dynamic Bones, en el centro de los huesos del avatar o prop.

1. El juego considera todas las zonas que ejercen una fuerza apreciable en ese punto. Las zonas globales cuentan como zonas de tamaño infinito.
2. De las zonas no aditivas, la de menor volumen aporta la fuerza base. Así, una zona pequeña de ráfagas dentro de una brisa global sustituye a la brisa.
3. El juego suma la fuerza de hasta tres zonas aditivas en el orden en que se activaron. Las demás zonas aditivas se ignoran.

## Gravedad [#gravity]

Las zonas de gravedad y los cambios en la gravedad del mundo también afectan a la dinámica. El cliente incluye la gravedad aplicada al jugador en su paquete de movimiento. Los demás clientes aplican esa dirección a Dynamic Bones, Magica Cloth 1 y Magica Cloth 2 en sus copias del avatar. Así, los clientes ya no tienen que muestrear la gravedad de todos los avatares de la instancia y todos ven caer el pelo en la misma dirección. El componente se describe en [Gravity Zone](/cck/components/gravity-zone).

## Teletransportes [#teleports]

Si un jugador se teletransporta sin interpolación, por ejemplo al reaparecer, su cliente incrementa un contador de continuidad que se transmite en el paquete de movimiento. El cliente local y los remotos reinician Dynamic Bones, Magica Cloth 1 y Magica Cloth 2 del avatar sin cambiar su pose actual. Por eso, el pelo y la tela saltan a la posición nueva sin estirarse por el mapa ni vibrar. El juego desactiva la detección de teletransportes de Magica en avatares porque ya se encarga de ese reinicio.

## Filtros de contenido [#content-filters]

Los filtros del espectador pueden eliminar componentes de dinámica de un avatar o prop antes de que aparezca. [Filtrado de contenido](/cck/content-filtering) recoge los filtros y sus valores predeterminados. La tabla indica qué elimina cada filtro de dinámica.

| Indicador de `Removable` | Componentes que elimina |
|------------------|---------|
| `DynamicBones` | `DynamicBone`, Bone Cloth y Bone Spring de Magica Cloth 2, y `MagicaBoneCloth` y `MagicaBoneSpring` de Magica Cloth 1 |
| `DynamicMesh` | Mesh Cloth de Magica Cloth 2 y `MagicaMeshCloth` de Magica Cloth 1 |
| `DynamicBones` y `DynamicMesh` juntos | `MagicaMeshSpring`, `MagicaRenderDeformer` y `MagicaVirtualDeformer` de Magica Cloth 1 |
| `DynamicsColliders` | `DynamicBoneCollider`, `DynamicBonePlaneCollider` y todos los colisionadores de Magica Cloth 1 y 2 |
| `WindZone` | `WindZone` de Unity, `MagicaWindZone` y `CVRWindZone` en props |

Antes de 2026.4.0, el filtro Dynamic Mesh solo eliminaba Mesh Cloth de Magica Cloth 2 si también se filtraba Dynamic Bones. Ahora cada filtro elimina el tipo de tela correspondiente de forma independiente.

El avatar debe conservar un aspecto correcto sin componentes de dinámica. Si una falda solo conserva su forma mientras se simula la tela, se verá deformada para quienes apliquen el filtro.

## Documentación relacionada [#related]

[Escalado y ocultación](/avatars/scaling-and-culling) explica qué ocurre con la dinámica cuando se oculta un avatar remoto. [CVR Avatar](/cck/components/cvr-avatar) describe el componente raíz y [CVR Pointer](/cck/components/cvr-pointer) explica por qué no conviene colocar punteros bajo Magica Cloth.
