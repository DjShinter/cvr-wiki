---
title: "Escalado y ocultación"
description: "Tamaño del avatar: escalado universal (rango, avatares genéricos, escalado antiguo, OSC), ocultación de avatares remotos, Lookalikes y descarga de memoria."
tags: [avatars, runtime, scaling, culling, network, osc]
source: "ABI_RC.Systems.AvatarScaling.UniversalScaling (Assembly-CSharp.dll)"
sourceHash: "ae7e3ab24015"
---

Cualquier avatar puede cambiar de tamaño en el juego, aunque su creador no haya preparado un menú de escalado. También es posible ocultar un avatar remoto, sustituirlo por su Lookalike o reducir los datos que se reciben de él por la red cuando el espectador no los necesita. Ambos mecanismos determinan el comportamiento de la escala de la raíz, el Animator y la cara del avatar en las pantallas de los demás jugadores.

## Escalado universal [#universal-scaling]

El escalado universal permite que quien lleva el avatar elija su altura. La medida corresponde a la altura de los ojos en metros. Cuando se sube y se carga el avatar, el juego usa la coordenada Y del campo View Position de [CVR Avatar](/cck/components/cvr-avatar) como altura natural de los ojos y calcula todas las escalas a partir de ella.

### Intervalo de escalado [#range]

El intervalo permitido depende del origen de la solicitud.

| Origen | Intervalo | Controles |
|--------|-------|---------|
| Jugador | De `0.2` m a `5` m | El deslizador Avatar Height de Main Menu (que empieza en `0.25` m), su botón de restablecimiento, el gesto de escalado y el botón Copy Height de la página de un jugador |
| OSC | De `0.01` m a `10000` m | `/avatar/eyeheight`, véase [OSC](/avatars/osc/) |

En la versión actual, los mundos no pueden limitar el escalado. El juego admite un intervalo de alturas por mundo y una opción para desactivar el escalado manual, que OSC comunica mediante `/avatar/eyeheightmin`, `/avatar/eyeheightmax` y `/avatar/eyeheightscalingallowed`. Sin embargo, el CCK, Lua y WASM no permiten establecer esos valores, por lo que siempre se leen como `0.2`, `5` y `true`. Los scripts pueden consultar la altura, aunque no modificarla. En Lua se usa `Avatar` con `GetHeight` y en WASM se usan `GetInitialHeight()` y `GetCurrentHeight()` en un `CVR.Player`, por ejemplo, `LocalPlayer.PlayerObject.GetCurrentHeight()` (véase [Enlaces de CVR](/wasm/api/cvr-bindings)).

El gesto de escalado en VR consiste en activar el agarre con ambas manos (cerrar los puños) y acercarlas o separarlas. Con Invert Scale Gesture desactivado, al acercar las manos aumenta la altura y al separarlas disminuye. La ayuda emergente de este ajuste en el menú describe lo contrario. Si Avatar Scale Gesture está en Grip + Trigger, también hay que mantener pulsados ambos gatillos. Mientras se mantiene el gesto, el juego muestra la altura entre las manos y ajusta el valor a la altura natural del avatar al pasar por ella.

### Aplicación de la escala [#how-the-scale-is-applied]

En el cliente local, el juego establece la escala de la raíz del avatar en cada fotograma. En los tres ejes aplica el valor del eje Y de la escala de la raíz con la que se subió el avatar, multiplicado por la altura elegida y dividido por la altura natural de los ojos. Como solo se utiliza el valor del eje Y de la raíz, una escala no uniforme pasa a ser uniforme mientras el escalado universal está activo. Después de cambiar la escala, el juego ajusta el tamaño del colisionador del personaje (nunca por debajo de `0.05`), el espacio de juego, la cámara portátil, los menús y los rayos de los mandos.

La altura se transmite a los demás jugadores como altura de los ojos. Sus clientes aplican el mismo cálculo a sus copias del avatar a partir de la altura de los ojos y la escala de la raíz de cada copia. También ajustan la cápsula del jugador a una altura mínima de `0.5` m y a un radio de `height / 6` (como mínimo `0.05` m).

Esto incluye los avatares genéricos. Los clientes remotos escalan la raíz de un avatar genérico a partir de la altura de los ojos del jugador y la altura de View Position del avatar, siempre que esta última sea mayor que cero. La aplicación de poses mediante IK de red sigue requiriendo un avatar humanoide. Si el juego no puede configurar la IK del avatar en el cliente local (en la práctica, si su `Animator` no tiene un Avatar humanoide), el cliente lo comunica a los demás como genérico. Las copias remotas no reciben IK de red y, cuando correspondería mostrar un Lookalike humanoide o la figura de sustitución, se muestra el modelo genérico de sustitución del juego (véase [Lookalikes](/avatars/lookalikes)).

Los siguientes ajustes del jugador se encuentran en Settings > Interactions > Avatar Scaling.

| Ajuste (clave) | Valor predeterminado | Función |
|---------------|---------|---------|
| Detect Legacy Scaling (`ControlScalingDetectLegacy`) | Activado | Permite que la animación de escalado del propio avatar tome el control. Se describe más adelante. |
| Persistent Height (`AvatarScalingPersistHeight`) | Desactivado | Conserva la altura elegida al cambiar de avatar y al reiniciar el juego. Si se desactiva, cada avatar comienza con su propia altura de ojos. |
| Invert Scale Gesture (`GestureAvatarScaleInvert`) | Desactivado | Invierte la dirección del gesto, de modo que al separar las manos aumenta la altura. |
| Smooth Scaling (`AvatarScalingSmooth`) | Desactivado | Aplica la nueva altura de forma gradual. |
| Avatar Scale Gesture (`GestureAvatarScale`) | Grip + Trigger | Disabled, Grip o Grip + Trigger. |

La última altura elegida se guarda en `AvatarHeight` (`0` si no hay ninguna guardada).

### Animaciones de escalado antiguas [#legacy-scaling-animations]

Los avatares antiguos pueden cambiar de tamaño animando la escala de la raíz mediante un interruptor o un deslizador del menú. Para evitar conflictos con el escalado universal, el juego detecta esos cambios. Si Detect Legacy Scaling está activado y la raíz recibe una escala distinta de la que ha escrito el juego, una vez transcurrido más de un segundo desde el último cambio de escalado universal, se activa el modo antiguo. El juego deja de sobrescribir la escala de la raíz, permite que se aplique la animación y actualiza la altura guardada para que coincida con el resultado. Como esa altura se transmite a los demás jugadores, estos también ven el tamaño animado.

Al volver a usar el deslizador, el gesto u OSC, el escalado universal recupera el control y sobrescribe el valor de la animación. Si Detect Legacy Scaling está desactivado, el juego conserva el control en todo momento y las animaciones de escala de la raíz no surten efecto. La detección también se bloquea durante el primer segundo después de cargar el avatar, por lo que se sobrescribe la escala de la raíz que establezca un estado predeterminado.

### Direcciones OSC [#osc-endpoints]

La escala se puede consultar y modificar mediante OSC, y los valores de solo lectura también aparecen en OSCQuery. El resto de las funciones disponibles se describe en [OSC](/avatars/osc/).

| Dirección | Sentido | Tipo | Función |
|---------|-----------|------|---------|
| `/avatar/eyeheight` | Entrada y salida | float | Altura actual de los ojos en metros. Al enviar un valor de coma flotante se establece la altura. El juego lo envía cuando cambia la altura y después de cambiar de avatar. |
| `/avatar/eyeheightmin` | Salida | float | Altura mínima que puede elegir el jugador. |
| `/avatar/eyeheightmax` | Salida | float | Altura máxima que puede elegir el jugador. |
| `/avatar/eyeheightscalingallowed` | Salida | bool | Indica si se permite el escalado manual. Siempre vale `true` en la versión actual (véase [Intervalo de escalado](#range)). |

### Configuración del avatar [#what-to-do-as-a-creator]

1. Colocar View Position de [CVR Avatar](/cck/components/cvr-avatar) a la altura de los ojos. Esa posición define la altura de los ojos que sirve de referencia para todos los cálculos de escala. Si queda demasiado alta, el avatar se verá demasiado pequeño a cualquier altura elegida. También importa en los avatares genéricos, ya que los demás clientes solo escalan aquellos cuya altura de View Position es mayor que cero.
2. Retirar los interruptores y deslizadores de tamaño que animan la escala de la raíz. El escalado universal cumple esa función para todos los jugadores, y aquellos que tengan Detect Legacy Scaling desactivado nunca verán la animación.
3. Si se necesita un efecto de tamaño en una parte del avatar, animar un objeto hijo, ya que el juego solo sobrescribe la raíz. El mismo criterio se aplica a la posición y la rotación. El juego restablece la posición y la rotación locales de la raíz después de que se ejecute el `Animator`, tanto en el cliente local como en los remotos (véase [Ranuras de sustitución y capas](/avatars/override-slots-and-layers)). Por tanto, una animación solo puede mover un objeto hijo, como el esqueleto.

Para comprobar el resultado, se puede mover el deslizador Avatar Height y observar el avatar en un espejo. Después, desde un segundo cliente, se comprueba que los demás jugadores lo ven con el mismo tamaño.

## Ocultación de avatares remotos [#remote-avatar-culling]

Cada cliente decide si renderiza el avatar de cada jugador remoto y cuántos datos de red solicita de él.

### Cámaras que se tienen en cuenta [#cameras-that-count]

El juego comprueba la posición de cada jugador remoto respecto a la vista local y a la cámara portátil y su modo de trayectoria mientras están activos. Así, los jugadores que aparecen en esas tomas cuentan como visibles aunque la vista local apunte en otra dirección. Los espejos y las cámaras de mundos o props quedan excluidos, al igual que cualquier otra cámara. Con Cull Avatars by View activado, un jugador que está fuera de la vista local (véase más adelante) también queda oculto en el espejo o en la pantalla de una cámara del mundo desde la que se lo esté observando.

Un jugador se considera a la vista si su raíz está a menos de `3` m de alguna de esas cámaras o si forma un ángulo inferior a unos 101 grados con la dirección frontal de una cámara (producto escalar de al menos `-0.2`). Se comprueba un cono amplio, sin usar el volumen de visión de la cámara. En todos los casos que se describen a continuación, la distancia se mide desde la cámara más cercana de las que se tienen en cuenta.

### Criterios de ocultación [#why-an-avatar-gets-culled]

Cada criterio de ocultación corresponde a un ajuste del espectador en Settings > Content Filters > Avatar Distance Disabling. Si los tres ajustes están desactivados, ninguno oculta avatares. La ocultación por distancia está activada de forma predeterminada. Al crear o restablecer el archivo de ajustes, Disable Avatars at Distance se activa a `25` m y Filter Friends también se activa. El juego guarda todos los ajustes, incluidos sus valores predeterminados, por lo que los jugadores que ya tenían un archivo de ajustes antes de 2026.6.0 conservan los valores guardados. Quienes nunca hayan cambiado esos ajustes mantienen los valores predeterminados antiguos, con la ocultación por distancia desactivada a `10` m y los amigos exentos. La tabla recoge los valores predeterminados de la versión actual del juego.

| Criterio | Ajuste (clave) | Valor predeterminado | Regla |
|--------|---------------|---------|------|
| Distancia | Disable Avatars at Distance (`ContentFilterBlockAvatarsAtDistance`), con la distancia en Avatars Disable Distance (`ContentFilterBlockAvatarsAtDistanceDistance`, de `5` a `50` m) | Activado, `25` m | El avatar se oculta al superar esa distancia y reaparece cuando vuelve a estar `0.5` m dentro del límite. |
| Vista | Cull Avatars by View (`ContentFilterBlockAvatarsOutsideView`) | Desactivado | El avatar se oculta mientras está fuera de la vista. |
| Posición en la clasificación | Use Max Avatar Limit (`ContentFilterBlockAvatarsUseMaximumLimit`), con la cantidad en Max Shown Avatar Limit (`ContentFilterBlockAvatarsMaximumLimit`, de `5` a `50`) | Desactivado, `10` | Solo se muestran los avatares más cercanos hasta alcanzar el máximo. Los que ya están visibles tienen una ventaja de `1.5` m para evitar parpadeos cerca del límite. |

Filter Friends (`ContentFilterBlockAvatarsAtDistanceDistanceFilterFriends`) está activado de forma predeterminada, por lo que los amigos quedan sujetos a la ocultación por distancia y por posición en la clasificación como los demás jugadores. Si el espectador desactiva esta opción, los amigos quedan exentos de ambos criterios y tampoco ocupan plazas del máximo de avatares visibles. La antigua opción que mostraba un avatar provisional a distancia ya no existe. Los avatares ocultos se sustituyen por sus Lookalikes.

Las etiquetas de nombre se ocultan por separado. La etiqueta se muestra mientras el jugador está a la vista y a una distancia máxima de `25` m.

### Secuencia de ocultación y reactivación [#what-happens-when-an-avatar-is-culled]

Mientras el avatar permanece oculto por distancia o por posición en la clasificación, el cliente del espectador renderiza en su lugar el [Lookalike](/avatars/lookalikes) del jugador o la figura de sustitución, con una pose obtenida mediante IK de red, siempre que el jugador esté a la vista o Cull Avatars by View esté desactivado. Si Cull Avatars by View oculta al jugador, no se renderiza ninguna figura en su lugar.

1. En el fotograma en que el avatar pasa a estar oculto, el juego establece el parámetro básico `IsAnimatorEnabled` en `false` y el Animator todavía se evalúa una vez con ese valor. Este parámetro permite llevar el avatar a un estado adecuado para dejarlo inmóvil (véase [Parámetros del Animator](/avatars/animator-parameters)).
2. En el fotograma siguiente se desactiva el GameObject raíz del avatar y aparece el Lookalike en su lugar. El Animator conserva su estado mientras está desactivado.
3. Mientras el avatar permanece oculto, el cliente deja de aplicar los parámetros básicos que proceden de los datos de movimiento del jugador y deja de recibir sus valores de [Advanced Avatar Settings](/avatars/aas-bookkeeping).
4. Cuando el avatar vuelve a mostrarse, reaparece al final de ese fotograma, después de recibir la pose de red correspondiente, y el Lookalike desaparece en ese mismo instante. Se reactiva la raíz, `IsAnimatorEnabled` vuelve a `true`, se aplican los valores más recientes de Advanced Avatar Settings, se reescriben todos los parámetros básicos y se fuerza la activación de `CancelEmote` durante un fotograma.

Al quedar inactiva la raíz, se detiene todo lo que hay en el avatar. Esto incluye el Animator, Dynamic Bones y Magica Cloth (véase [Dinámica](/avatars/dynamics)), las restricciones de Unity, las partículas, las fuentes de audio, las luces, los scripts de Lua, las actualizaciones de Custom Render Texture y todo lo que solo funciona mientras su GameObject está activo. Fuera del avatar siguen activos la voz del jugador, el colisionador de cápsula del jugador (que sigue ajustándose a su altura), la etiqueta de nombre, la posición de la raíz, el Lookalike que se renderiza en lugar del avatar y los datos de red (véase [Interés de red para la IK](#network-ik-interest)).

Si un avatar permanece oculto por distancia o por posición en la clasificación durante más tiempo del indicado en Unload Hidden Avatars After (Settings > Experimental > Remote Avatar Optimizations, `ExperimentalDormantAvatarSeconds`, valor predeterminado de `60`, con `0` se mantienen cargados), el juego lo descarga por completo de memoria y vuelve a descargarlo de la red y a construirlo cuando entra de nuevo en el intervalo visible. La ocultación por campo de visión nunca retira el avatar de memoria. El Lookalike permanece mientras el avatar está descargado de memoria. Cuando el jugador vuelve a estar dentro del intervalo, su etiqueta de nombre muestra los estados Queued, Downloading N% y Loading hasta que reaparece el avatar. Al volver a cargarse, el avatar comienza desde cero y sus componentes se configuran de nuevo. Mientras un jugador permanece oculto por cualquiera de los tres criterios, la descarga de red de su avatar queda pendiente. Por eso, si un jugador entra en la instancia a gran distancia, se muestra como un Lookalike hasta que se acerca lo suficiente.

Un avatar remoto visible sigue animándose incluso si ninguno de sus renderizadores está en pantalla. El juego configura el `Animator` de todos los avatares, tanto el local como las copias remotas, en Always Animate, de modo que la máquina de estados sigue funcionando y se siguen actualizando los huesos. Solo la ocultación por distancia, por campo de visión o por posición en la clasificación que aplica el propio juego lo detiene al desactivar el avatar entero.

Con Dehumanize Remote Avatars activado (en la misma sección, desactivado de forma predeterminada), el cliente del espectador retira el rig humanoide de los avatares de los demás jugadores que tengan como máximo 256 capas y 1024 parámetros mientras controla sus poses mediante IK de red. Cuando reproducen un emote, lo restaura y conserva el estado del Animator. El menú advierte que la reproducción de emotes puede sufrir interrupciones momentáneas y reiniciar las transiciones en curso.

## Interés de red para la IK [#network-ik-interest]

Independientemente de la ocultación, el cliente de cada espectador recibe menos datos de seguimiento de un jugador cuanto mayor es la distancia entre este y las cámaras del espectador que se tienen en cuenta. Los datos se reducen aún más cuando el avatar está oculto o fuera de la vista. El servidor determina los intervalos exactos de distancia.

Solo se solicitan datos de seguimiento facial, ocular y de dedos de los jugadores que están a la vista. Al bajar el interés, primero se deja de recibir el seguimiento facial y el ocular y después el de los dedos. En los niveles más bajos apenas se envían datos adicionales a los de la raíz y se limita la frecuencia de las actualizaciones del cuerpo. De un jugador oculto que se renderiza como Lookalike se siguen recibiendo las actualizaciones del cuerpo a la frecuencia normal para su distancia, aunque se omiten los datos faciales, oculares y de los dedos. El nivel de interés reducido para avatares ocultos solo se aplica a los jugadores de los que no se renderiza ninguna figura (fuera de la vista local con Cull Avatars by View activado).

Cuando el nivel de interés de un avatar remoto deja de incluir los datos faciales, el juego desactiva su sincronización labial y el movimiento ocular. Los visemas, el parpadeo, el movimiento ocular y los valores del [seguimiento facial por OSC](/avatars/osc-face-tracking) dejan de actualizarse en esa copia hasta que el jugador vuelve a estar cerca y a la vista. Conviene tenerlo en cuenta al crear efectos que dependen de los parámetros de seguimiento facial, ya que no se verá su movimiento desde lejos ni cuando el avatar quede detrás del espectador.

## Documentación relacionada [#related]

[Parámetros del Animator](/avatars/animator-parameters) enumera `IsAnimatorEnabled` y los demás parámetros básicos. [Lookalikes](/avatars/lookalikes) explica qué se renderiza en los clientes de los espectadores en lugar de un avatar oculto. [OSC](/avatars/osc) describe el resto de las funciones disponibles a través de OSC y [CVR Avatar](/cck/components/cvr-avatar) es el componente en el que se configura View Position.
