---
title: "Escalado y ocultación"
description: "Escalado universal en la versión actual del juego, con su intervalo, aplicación, animaciones antiguas y direcciones OSC, además de la ocultación de avatares remotos y la reducción de sus datos de red."
tags: [avatars, runtime, scaling, culling, network, osc]
source: "ABI_RC.Systems.AvatarScaling.UniversalScaling (Assembly-CSharp.dll)"
sourceHash: "fc184f350df4"
---

Cualquier avatar puede cambiar de tamaño en el juego, con independencia de que tenga un menú de escalado. Un cliente también puede ocultar los avatares remotos o reducir los datos de red que recibe de ellos. Estos mecanismos determinan la escala de la raíz y el comportamiento del Animator y de la cara en las copias que ven otros jugadores.

## Escalado universal [#universal-scaling]

El escalado universal permite que el jugador elija la altura de cualquier avatar. La medida corresponde a la altura de los ojos en metros. Al cargar el avatar, el juego toma la coordenada Y de View Position de [CVR Avatar](/cck/components/cvr-avatar) como altura natural de los ojos y calcula todas las escalas a partir de ella. La lógica se encuentra en `ABI_RC.Systems.AvatarScaling.UniversalScaling` y `ABI_RC.Core.Player.PlayerSetup`, en `Assembly-CSharp.dll`.

### Intervalo de escalado [#range]

El intervalo permitido depende del origen de la solicitud.

| Origen | Intervalo | Mecanismos |
|--------|-------|---------|
| Usuario | De `0.2` m a `5` m, o el intervalo más estrecho que marque una regla del mundo | Deslizador Avatar Scale, gesto de escalado, acción para restablecer la altura y botón Copy Height en la página de un jugador |
| Externo | De `0.01` m a `10000` m, o el intervalo del mundo si se ha definido | OSC `/avatar/eyeheight` y mods |
| Mundo | De `0.01` m a `10000` m | Reglas del mundo |

Una regla del mundo puede impedir el escalado manual o acotar el intervalo del usuario, con ambos límites restringidos al intervalo entre `0.2` y `5` m. Al salir del mundo se eliminan las reglas y, si el mundo había fijado la altura, se recupera la última elegida por el jugador. En la versión actual solo los mods pueden asignar estas reglas. Mientras el escalado manual esté prohibido, el juego ignora las solicitudes del usuario y de OSC. Los scripts pueden consultar la altura mediante `Avatar` en Lua, con `GetHeight`, o `GetInitialHeight` y `GetCurrentHeight` en WASM, pero no modificarla. Véase [Enlaces de CVR](/wasm/api/cvr-bindings).

### Aplicación de la escala [#how-the-scale-is-applied]

En el cliente local, el juego escribe el valor de `localScale` de la raíz en cada fotograma.

```csharp
float s = InitialScale.y * (height / initialEyeHeight);
AvatarTransform.localScale = new Vector3(s, s, s);
```

`InitialScale` es la escala de la raíz con la que se publicó el avatar. Como solo se usa el eje Y, una escala no uniforme pasa a ser uniforme mientras está activo el escalado universal. Después de cambiar la escala, el juego ajusta el tamaño del colisionador del personaje (con un mínimo de `0.05`), el espacio de juego, la cámara portátil, los menús y los rayos de los mandos.

La altura de los ojos se transmite con los datos de red de la raíz. Los demás clientes aplican el mismo cálculo a sus copias a partir de la altura de los ojos y de la escala de la raíz de cada copia. También ajustan la cápsula del jugador a una altura mínima de `0.5` m y a un radio de `height / 6` (como mínimo `0.05` m). La escala remota solo se aplica a avatares humanoides porque depende del rig de IK de red.

| Clave del ajuste | Valor predeterminado | Función |
|-------------|---------|---------|
| `AvatarHeight` | `0` (ninguna guardada) | Última altura elegida, en metros. |
| `AvatarScalingPersistHeight` | `false` | Conserva la altura al cambiar de avatar. Si está desactivado, cada avatar empieza con su propia altura de ojos. |
| `AvatarScalingSmooth` | `false` | Aplica la altura nueva de forma gradual. |
| `GestureAvatarScale` | `2` | Gesto de escalado en VR: `0` desactivado, `1` agarre, `2` agarre y gatillo. |
| `GestureAvatarScaleInvert` | `false` | Invierte los movimientos de las manos que aumentan o reducen el tamaño. |
| `ControlScalingDetectLegacy` | `true` | Detecta las animaciones de escalado descritas a continuación. |

### Animaciones de escalado antiguas [#legacy-scaling-animations]

Algunos avatares antiguos cambian de tamaño animando el valor de `localScale` de la raíz mediante un interruptor o un deslizador del menú. Para evitar un conflicto, el juego vigila esos cambios. Con la detección activada, si la raíz recibe una escala que el juego no ha escrito y ha pasado más de un segundo desde el último cambio de escalado universal, el juego pasa al modo antiguo. Deja de sobrescribir la escala de la raíz, permite que se aplique la animación y ajusta la altura guardada al valor resultante (`initialEyeHeight * animatedScale.y / InitialScale.y`). Esa altura se transmite por la red, por lo que los demás jugadores también ven el tamaño animado.

Al volver a usar el deslizador, el gesto u OSC, el escalado universal toma el control y sobrescribe el valor de la animación. Si se desactiva la detección, el juego conserva siempre el control y las animaciones de escala de la raíz no surten efecto. La detección se inhabilita durante el primer segundo tras cargar el avatar, por lo que cualquier escala que asigne el estado predeterminado se sobrescribe.

### Direcciones OSC [#osc-endpoints]

El módulo OSC de avatares expone la escala. Los valores de solo lectura también aparecen en OSCQuery. El resto de las funciones OSC se describe en [Seguimiento facial por OSC](/avatars/osc-face-tracking).

| Dirección | Sentido | Tipo | Función |
|---------|-----------|------|---------|
| `/avatar/eyeheight` | Entrada y salida | float | Altura actual de los ojos en metros. Un mensaje con un valor de coma flotante solicita un cambio externo de altura. El juego la envía cuando cambia y después de un cambio de avatar. |
| `/avatar/eyeheightmin` | Salida | float | Altura mínima que puede elegir el usuario. |
| `/avatar/eyeheightmax` | Salida | float | Altura máxima que puede elegir el usuario. |
| `/avatar/eyeheightscalingallowed` | Salida | bool | `false` si una regla del mundo prohíbe el escalado. En ese caso se ignoran las escrituras en `/avatar/eyeheight`. |

### Configuración del avatar [#what-to-do-as-a-creator]

1. Colocar View Position de [CVR Avatar](/cck/components/cvr-avatar) a la altura de los ojos. Esa posición sirve de referencia para todos los cálculos de escala. Si queda demasiado alta, el avatar se verá demasiado pequeño a cualquier altura elegida.
2. Retirar los interruptores y deslizadores que animan la escala de la raíz. El escalado universal funciona para todos los jugadores y, si la detección del modo antiguo está desactivada, la animación no se verá.
3. Animar un objeto hijo si se necesita un efecto de tamaño en una parte del avatar. El juego solo sobrescribe la raíz.

## Ocultación de avatares remotos [#remote-avatar-culling]

Cada cliente decide si dibuja el avatar de cada jugador remoto y cuántos datos de red solicita. La lógica está en `ABI_RC.Systems.NetworkIK.NetworkPlayerSystem` y su `CullingJob`, ambos en `Assembly-CSharp.dll`.

### Cámaras que se tienen en cuenta [#cameras-that-count]

El juego comprueba la posición de cada jugador remoto respecto a la vista local (el componente de escucha de audio activo) y hasta ocho cámaras importantes. La cámara portátil y la cámara de trayectoria se registran como importantes. Los avatares que filman cuentan como visibles aunque la vista local apunte en otra dirección. Solo cuentan las cámaras activas y habilitadas. Los espejos quedan fuera.

Un jugador se considera a la vista si su raíz está a menos de `3` m de alguna de esas cámaras o a un ángulo inferior a unos 101 grados respecto al eje frontal de una cámara (producto escalar de al menos `-0.2`). Se usa un cono amplio, sin comprobar el frustum. Las distancias de las secciones siguientes se miden desde la cámara incluida más cercana.

### Criterios de ocultación [#why-an-avatar-gets-culled]

La ocultación de avatares es opcional. Cada criterio corresponde a un ajuste del filtro de contenido del espectador. Con los tres desactivados, ninguno oculta avatares.

| Criterio | Clave del ajuste | Valor predeterminado | Regla |
|--------|-------------|---------|------|
| `Distance` | `ContentFilterBlockAvatarsAtDistance`, distancia en `ContentFilterBlockAvatarsAtDistanceDistance` | Desactivado, `10` m | Oculta el avatar más allá de la distancia indicada. El avatar reaparece cuando vuelve a estar `0.5` m dentro del límite. |
| `View` | `ContentFilterBlockAvatarsOutsideView` | Desactivado | Oculta el avatar mientras queda fuera de la vista. |
| `Rank` | `ContentFilterBlockAvatarsUseMaximumLimit`, cantidad en `ContentFilterBlockAvatarsMaximumLimit` | Desactivado, `10` | Solo muestra los avatares más cercanos hasta el máximo. Los ya visibles tienen una ventaja de `1.5` m para evitar parpadeos cerca del límite. |

Los amigos quedan exentos de la ocultación por distancia y por posición en la clasificación salvo que el espectador active `ContentFilterBlockAvatarsAtDistanceDistanceFilterFriends`. Los amigos exentos no ocupan plazas del máximo.

Las etiquetas de nombre se ocultan por separado. Una etiqueta se muestra si el jugador está a la vista y a menos de `25` m.

### Secuencia de ocultación y reactivación [#what-happens-when-an-avatar-is-culled]

1. En el fotograma en que se oculta el avatar, el juego pone el parámetro básico `IsAnimatorEnabled` en `false` y el Animator todavía se evalúa una vez con ese valor. Así, el controlador puede pasar a un estado adecuado para que el avatar quede inmóvil. Véase [Parámetros del Animator](/avatars/animator-parameters).
2. En el fotograma siguiente se desactiva el GameObject raíz del avatar. El Animator conserva su estado mientras está deshabilitado.
3. Mientras el avatar está oculto, el cliente deja de aplicar los parámetros básicos del paquete de movimiento y cancela la suscripción al flujo de [Advanced Avatar Settings](/avatars/aas-bookkeeping) del jugador.
4. Cuando el avatar vuelve a mostrarse, se reactiva la raíz, `IsAnimatorEnabled` vuelve a `true`, se aplican los valores de AAS almacenados, se reescriben todos los parámetros básicos y se activa `CancelEmote` durante un fotograma.

Con la raíz inactiva, se detiene todo lo que depende de un GameObject activo en el avatar, incluido el Animator, Dynamic Bones y Magica Cloth (véase [Dinámica](/avatars/dynamics)), las restricciones de Unity, las partículas, las fuentes de audio, las luces, los scripts de Lua y las actualizaciones de Custom Render Texture. Fuera del avatar siguen activos la voz del jugador, el colisionador de cápsula (que sigue ajustándose a la altura recibida por la red), la etiqueta de nombre, la posición de la raíz y los datos de red con un nivel de interés reducido.

Si el avatar queda oculto por distancia o por posición en la clasificación durante más de `ExperimentalDormantAvatarSeconds` (`60` de forma predeterminada), el juego lo descarga de memoria. Al volver a estar dentro del límite, lo descarga de la red y lo vuelve a construir. La ocultación por campo de visión nunca retira el avatar de memoria.

Los avatares remotos visibles siguen sujetos a la ocultación de Unity. El juego configura el Animator en Cull Update Transforms, así que la máquina de estados sigue funcionando fuera de pantalla pero no se escriben los huesos mientras no esté visible ningún renderizador del avatar.

## Interés de red para la IK [#network-ik-interest]

Independientemente de la ocultación, cada cliente comunica al servidor un nivel de interés para cada jugador remoto. Lo calcula según la distancia a la cámara incluida más cercana, si el avatar se dibuja y si está a la vista, con una histéresis de `0.5` m para evitar cambios continuos. Los cambios se envían como máximo cada `0.15` s y el servidor reduce el tamaño y la frecuencia de los paquetes de IK del jugador según ese nivel, de forma similar al control de flujo de la voz.

Solo se solicitan datos de seguimiento facial, de ojos y de dedos para jugadores a la vista. Al bajar el interés, primero se dejan de recibir el seguimiento facial y el ocular y luego el de los dedos. En los niveles más bajos, el paquete lleva poco más que la raíz y se limita la frecuencia de las actualizaciones musculares del cuerpo. Los avatares ocultos tienen su propio nivel de interés reducido. Los intervalos exactos de distancia pertenecen al protocolo del servidor y no se exponen en `Assembly-CSharp.dll`.

Cuando el nivel de interés ya no incluye datos faciales para un avatar remoto, el juego desactiva sus componentes de sincronización labial y movimiento ocular. Los visemas, el parpadeo, el movimiento ocular y los valores del [seguimiento facial por OSC](/avatars/osc-face-tracking) dejan de actualizarse en esa copia hasta que el jugador vuelve a estar cerca y a la vista. Los efectos que dependen de esos parámetros dejan de verse en movimiento cuando el jugador está lejos o detrás del espectador.

## Documentación relacionada [#related]

[Parámetros del Animator](/avatars/animator-parameters) enumera `IsAnimatorEnabled` y los demás parámetros básicos. [Seguimiento facial por OSC](/avatars/osc-face-tracking) cubre el resto de la interfaz OSC. View Position se configura en [CVR Avatar](/cck/components/cvr-avatar).
