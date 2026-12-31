---
title: "Lookalikes"
description: "Qué ven otros jugadores si no se muestra un avatar: Lookalike generado por cada avatar subido, figura de sustitución, ajustes y pruebas del Lookalike."
tags: [avatars, runtime, content-filter]
source: "ABI_RC.Systems.Lookalikes.LookalikeSystem (Assembly-CSharp.dll)"
sourceHash: "43b9e84eaffb"
---

Un Lookalike es una copia ligera de un avatar subido que generan los servidores de ChilloutVR. Los clientes de los demás jugadores la representan en lugar del propio avatar mientras se descarga, cuando está oculto por distancia, cuando sus filtros lo bloquean o cuando carece de una versión para su plataforma. No requiere ninguna configuración en Unity. El propietario del avatar decide si los demás jugadores reciben el Lookalike, por lo que conviene conocer qué elementos puede representar y cuáles quedan fuera.

## Características de un Lookalike [#what-a-lookalike-is]

El CCK 4.0.3-Preview.2 carece de componentes o ajustes para Lookalikes. Los servidores generan el Lookalike a partir del avatar subido. Cuando un jugador se pone un avatar, el cliente de cada espectador que pueda ver su Lookalike lo descarga como cualquier otro contenido, de modo que queda preparado para cuando no se muestre el avatar. El espectador descarga el Lookalike aunque el avatar supere sus límites de tamaño, ya que estos solo se aplican al avatar.

Un Lookalike tiene hasta tres niveles de detalle. Cada nivel consta de una malla con una textura comprimida de un máximo de 8192 por 8192 píxeles. En un avatar humanoide, la malla se deforma mediante una copia del esqueleto del avatar. En un avatar genérico, es un modelo estático. El archivo también almacena un punto de vista y un punto de voz.

El juego renderiza el Lookalike con un shader propio, sin utilizar los materiales del avatar. La iluminación procede de las luces y sondas de luz del mundo, sin sondas de reflexión. En PC, el nivel de mayor detalle utiliza sombreado completo y proyecta y recibe sombras en tiempo real. Los dos niveles más sencillos y todos los niveles de Android tienen iluminación por vértices y carecen de sombras. Los Lookalikes de los demás jugadores se renderizan en la capa `PlayerNetwork` (10), al igual que sus avatares, de modo que también aparecen en los espejos y las cámaras que muestran a otros jugadores.

## Condiciones de visualización [#when-other-players-see-it]

Por cada jugador remoto cuyo avatar no se muestra, el cliente del espectador elige uno de tres cuerpos: el Lookalike del jugador, la figura de sustitución o el modelo genérico de sustitución. La figura de sustitución es la que incorpora el propio juego. Se tiñe con los colores principal y secundario del jugador y se mueve igual que un Lookalike.

| Situación en el cliente del espectador | Qué ve el espectador |
| --- | --- |
| El avatar está en cola, se está descargando o preparando, o su copia remota está a la espera del cliente de quien lo lleva | El Lookalike del avatar |
| Avatar Distance Disabling oculta el avatar (Disable Avatars at Distance o Max Shown Avatar Limit), incluso después de que Unload Hidden Avatars After lo haya descargado de la memoria | El Lookalike del avatar, mientras el jugador esté dentro del campo de visión del espectador o Cull Avatars by View esté desactivado |
| Cull Avatars by View oculta al jugador porque está fuera del campo de visión del espectador | Nada |
| El ajuste Show Avatars for del espectador, su límite de tamaño de descarga o descomprimido, o su filtro de etiquetas Flashing Effects, Screen Effects o Jumpscare bloquea el avatar | El Lookalike del avatar |
| No hay una versión que el espectador pueda usar (por ejemplo, un avatar exclusivo de PC visto desde Android), la subida es incompatible con su cliente o los servidores aún la están procesando | El Lookalike del avatar |
| El espectador ha seleccionado Force Lookalike para el jugador o el avatar | El Lookalike del avatar |
| No hay un Lookalike disponible: no se ha enviado ninguno para el avatar (por ejemplo, porque su propietario lo ha desactivado) o no se ha podido descargar o leer el archivo | Figura de sustitución |
| El ajuste Show Lookalikes for del espectador excluye al jugador | Figura de sustitución |
| El espectador ha forzado la ocultación del avatar | Figura de sustitución |
| El espectador bloquea el avatar por contenido para adultos o por su etiqueta Explicit, Suggestive, Violence, Gore o Horror, y el propietario no ha indicado que el Lookalike generado carece de las etiquetas del avatar | Figura de sustitución |
| El avatar se ha retirado o su procesamiento en el servidor está en pausa | Figura de sustitución |
| El jugador lleva un avatar de Build & Test o está previsualizando su propio Lookalike | Figura de sustitución (un Lookalike solo si el servidor lo envía) |
| La copia remota no ha podido cargarse, el procesamiento en el servidor ha fallado o el cliente de quien lleva el avatar ha informado de que no ha podido cargarlo | Figura de sustitución en forma de holograma rojo |

Mientras el avatar se está cargando y no se renderiza ningún Lookalike en su lugar (el espectador excluye al jugador, no hay un Lookalike del avatar o el propio Lookalike se está cargando), la figura de sustitución se renderiza como un holograma.

Si un jugador lleva un avatar genérico o uno para el que su propio cliente no ha podido configurar la cinemática inversa (IK), los espectadores ven el modelo genérico de sustitución del juego, escalado a la altura del jugador, en lugar del Lookalike humanoide o la figura de sustitución (véase [Escalado y ocultación](/avatars/scaling-and-culling)). Los Lookalikes generados a partir de avatares genéricos se utilizan tal como son. El holograma rojo que indica un fallo nunca se sustituye.

Si el Lookalike pasa a estar disponible cuando el jugador ya lleva el avatar, los espectadores pasan a verlo en cuanto lo envía el servidor. Mientras los ajustes de ocultación de los espectadores ocultan al jugador, sus clientes también posponen la descarga del avatar, por lo que siguen mostrando el Lookalike hasta que el jugador vuelve a estar dentro del alcance.

## Movimiento [#how-it-moves]

En cada fotograma, el juego coloca el Lookalike según los datos de IK recibidos por la red. Los huesos humanoides, incluidos los de los dedos, siguen la pose que el cliente del espectador recibe de quien lleva el avatar. La cadera también sigue la pose recibida por la red, salvo durante un breve instante justo después de que el cliente del jugador le asigne un nuevo cuerpo, en el que conserva su posición de reposo. Los huesos que no pertenecen al rig humanoide (pelo, colas, orejas, faldas y accesorios) permanecen en su pose de reposo.

Un Lookalike carece de blendshapes, por lo que no muestra expresiones faciales, visemas, parpadeo ni movimiento ocular. Tampoco se ejecuta en él ningún elemento del avatar, como controles para activar y desactivar elementos, animaciones de materiales, partículas, luces, audio, Dynamic Bones, Magica Cloth, restricciones o scripts.

Los dedos del Lookalike copian la pose de los dedos del avatar a partir de los datos de IK de la red. Así, reproducen los movimientos que generan las animaciones de gestos o el seguimiento de dedos siempre que el cliente del espectador reciba los datos de los dedos. Para ello, el jugador debe estar dentro del campo de visión del espectador y lo bastante cerca. Si un jugador está oculto por distancia o por su posición en la clasificación y se representa mediante un Lookalike, el cliente del espectador solo solicita datos del cuerpo, por lo que los dedos dejan de seguir su pose. En [Gestos de las manos](/avatars/hand-gestures) se explica el funcionamiento de los gestos.

El tamaño del Lookalike refleja la altura actual de los ojos del jugador, por lo que también se le aplica el escalado universal. Un Lookalike generado a partir de un avatar genérico es un modelo estático adaptado a la altura del jugador. Mientras se muestra el Lookalike, la etiqueta de nombre se sitúa por encima de su cabeza y tanto la voz como el punto de vista del jugador siguen la cabeza del Lookalike.

## Niveles de detalle [#detail-levels]

El nivel que ve un espectador depende de la altura aparente del Lookalike en pantalla. Se compara su altura total con la altura de la pantalla desde la cámara más cercana que se tiene en cuenta para la ocultación (véase [Cámaras que se tienen en cuenta](/avatars/scaling-and-culling#cameras-that-count)).

| | PC | Android |
| --- | --- | --- |
| Nivel de mayor detalle | A partir de aproximadamente el 6 % de la altura de la pantalla | A partir de aproximadamente el 18 % |
| Nivel intermedio | A partir de aproximadamente el 2 % | A partir de aproximadamente el 6 % |
| Nivel más sencillo | Por debajo de ese valor | Por debajo de ese valor |
| Lookalikes simultáneos en el nivel de mayor detalle | Sin límite | 20 |
| Sombreado completo y sombras en tiempo real | Nivel de mayor detalle | Ninguno |
| Presupuesto de tiempo por fotograma para crear Lookalikes | 2 ms | 1 ms |

El juego carga primero los dos niveles más sencillos y carga el de mayor detalle solo cuando el tamaño del Lookalike en pantalla lo requiere. Lo libera unos 10 segundos después de la última vez que fue necesario. Cuando alguien se acerca a un Lookalike, este puede tardar un instante en ganar nitidez. En una instancia concurrida, los nuevos Lookalikes pueden tardar unos fotogramas en aparecer.

## Etiquetas y filtros de contenido [#content-tags-and-filters]

El cliente de un espectador utiliza el Lookalike solo si todas las razones por las que no muestra el avatar se encuentran entre las siguientes: el avatar todavía se está cargando o está oculto por Avatar Distance Disabling, el ajuste Show Avatars for, el límite de tamaño de descarga o descomprimido, el filtro de etiquetas Flashing Effects, Screen Effects o Jumpscare, una subida incompatible o aún en procesamiento, un avatar de Build & Test o una vista previa del Lookalike, o Force Lookalike. Además, el ajuste Show Lookalikes for del espectador debe incluir a quien lleva el avatar, salvo que el espectador haya forzado la representación mediante el Lookalike.

El contenido para adultos (un avatar con la etiqueta `Explicit` o `Gore` cuando el espectador tiene desactivado el contenido para adultos) y los filtros de etiquetas `Explicit`, `Suggestive`, `Violence`, `Gore` y `Horror` también ocultan el Lookalike, salvo que el propietario haya indicado que el Lookalike generado actualmente carece de las etiquetas del avatar. Al activar esa opción, estas razones de bloqueo también permiten mostrar el Lookalike. Un espectador que ha forzado la ocultación del jugador o cuya copia del avatar no se ha podido cargar siempre ve la figura de sustitución.

La página oficial de Lookalikes indica que el bloqueo de cualquier etiqueta de contenido oculta el Lookalike. En la versión actual del juego esto se cumple para Explicit, Suggestive, Violence, Gore y Horror, pero un espectador que bloquea Flashing Effects, Screen Effects o Jumpscare sigue viendo el Lookalike del avatar. El orden completo de las comprobaciones se recoge en [Filtros de contenido](/cck/content-filtering#mature-content-and-content-tags).

## Opciones de los jugadores [#what-players-choose]

| Opción | Ubicación | Efecto |
| --- | --- | --- |
| Show Lookalikes for | Settings, Content Filters (se guarda como `ContentFilterLookalikes`) | Nobody, Friends o Everyone (valor predeterminado). Friends significa que quien lleva el avatar pertenece a la lista de amigos del espectador. Los jugadores excluidos se representan mediante la figura de sustitución en los casos en los que se mostraría su Lookalike. Los cambios en el ajuste o en la lista de amigos se aplican de inmediato a todos los jugadores de la instancia. |
| Avatar Visibility | Quick Menu, en la página de un jugador | Force Hide, Force Lookalike, Use Content Filter (valor predeterminado) o Force Show. |
| Opción de moderación personal de un avatar | Ajuste de moderación personal del avatar | Dispone de la misma opción para Lookalike, que se aplica a todos los jugadores que llevan ese avatar. La opción seleccionada para un jugador tiene prioridad sobre la seleccionada para el avatar. |
| Avatar Distance Disabling | Settings, Content Filters | Los avatares que oculta se representan mediante Lookalikes. En una configuración nueva, está activado a 25 m, incluidos los amigos (véase [Escalado y ocultación](/avatars/scaling-and-culling#why-an-avatar-gets-culled)). |
| Highlight Players As Capsule | Un ajuste del jugador (`GeneralPlayerHighlightCapsule`, desactivado de forma predeterminada y siempre activado en Android) | Al apuntar a cualquier jugador se resalta una cápsula en lugar de su avatar. La cápsula se utiliza siempre con los jugadores representados mediante un Lookalike o la figura de sustitución. |

Force Lookalike siempre renderiza el Lookalike de ese jugador, con el estado Lookalike, incluso si Show Lookalikes for lo excluye. El cliente del espectador nunca descarga su avatar. La única excepción es el contenido para adultos. Si el avatar tiene la etiqueta `Explicit` o `Gore` y el espectador tiene desactivado el contenido para adultos, el estado es Mature y solo se muestra el Lookalike si su propietario ha indicado que el Lookalike generado carece de las etiquetas del avatar y el ajuste Show Lookalikes for del espectador incluye al jugador. En caso contrario, aparece la figura de sustitución. Force Hide representa la figura de sustitución con el estado Self Moderation y Force Show añade el estado Shown una vez cargado el avatar.

## Estado de la etiqueta de nombre [#the-nameplate-status]

El motivo por el que no se muestra el avatar de un jugador y el progreso de su carga aparecen en una breve línea de estado en su etiqueta de nombre. La línea solo aparece mientras se muestra la propia etiqueta, para lo cual el jugador debe estar dentro del campo de visión y a 25 m o menos. Un jugador cuyo avatar cargado se oculta por distancia no muestra ningún estado, salvo si el espectador ha forzado que se muestre (Shown) o si todavía se está cargando el Lookalike que lo sustituye (Loading). Estos son los textos tal como los escribe el juego:

| Estado | Cuándo aparece |
| --- | --- |
| Queued | La descarga del avatar está en cola o espera a que el jugador vuelva a estar dentro del alcance. |
| Downloading N% | El avatar se está descargando. |
| Loading | El avatar ya se ha descargado y se está preparando, o todavía se está cargando el Lookalike que lo sustituye. |
| Waiting for wearer | La copia está lista y a la espera de que el cliente de quien lleva el avatar lo haya cargado y haya enviado su pose y sus ajustes de avatar (véase [Sincronización y perfiles de AAS](/avatars/aas-bookkeeping#how-values-reach-other-players)). |
| Processing | Los servidores de ChilloutVR aún están procesando el avatar. |
| Processing paused | El procesamiento en el servidor está en pausa por mantenimiento. |
| Failed to load | No se ha podido cargar el paquete de recursos, ha fallado su preparación (por ejemplo, un script de Lua o WASM no ha terminado de inicializarse en 30 segundos), ha fallado el procesamiento en el servidor o el cliente de quien lleva el avatar ha informado de que no ha podido cargarlo. |
| Removed | El avatar ya no está disponible. |
| Incompatible | No hay una versión que pueda usar el espectador (plataforma incorrecta, versión no compatible o ausencia de una clave válida), o el jugador lleva un avatar de Build & Test o está previsualizando su Lookalike. |
| Download size, Decompressed size | El avatar supera el límite de tamaño de descarga o descomprimido del espectador. |
| Mature | El avatar tiene la etiqueta `Explicit` o `Gore` y el espectador tiene desactivado el contenido para adultos. |
| Lookalike | El espectador ha seleccionado Force Lookalike. |
| Self Moderation | El espectador ha forzado la ocultación del jugador o del avatar. |
| Visibility | El ajuste Show Avatars for del espectador oculta el avatar. |
| Explicit, Suggestive, Flashing Effects, Screen Effects, Violence, Gore, Horror, Jumpscare | Una etiqueta que el espectador filtra. |
| Shown | El espectador ha seleccionado Force Show y el avatar se ha cargado. |
| Not logged in | La propia etiqueta de nombre del jugador en la sala de inicio de sesión. |

Cuando coinciden varios motivos, el estado indica el primero según el siguiente orden: Self Moderation, Visibility y después las etiquetas en el orden de la tabla. Además, añade ` +`, por ejemplo, `Visibility +`.

## Ajustes del Lookalike del propio avatar [#your-lookalike-settings]

La página de detalles de un avatar subido por el propio jugador dispone de un panel Lookalike. Este panel no aparece en los avatares de otras personas. Muestra el Lookalike en su pose de reposo y con el mayor nivel de detalle que el juego haya podido cargar en unos 5 segundos. La vista previa se puede girar mediante arrastre. Cuenta con dos opciones que se guardan en los servidores de ChilloutVR para ese avatar. Las etiquetas de la tabla son las que utiliza la documentación oficial:

| Opción | Efecto |
| --- | --- |
| Show my Lookalike to others | Determina si los demás jugadores reciben el Lookalike. Si está desactivada, ven la figura de sustitución en todos los casos en los que se mostraría el Lookalike. |
| My Lookalike has none of my avatar's tags | Permite que vean el Lookalike los jugadores que de otro modo verían la figura de sustitución por el contenido para adultos del avatar o por su etiqueta Explicit, Suggestive, Violence, Gore o Horror. La opción corresponde a una generación concreta del Lookalike. |

Al guardar aparece uno de estos mensajes:

| Mensaje | Significado |
| --- | --- |
| Lookalike settings saved. Switch avatars or rejoin to update other players. | Los ajustes se han guardado. Los jugadores que ya están en la misma instancia solo reciben el cambio cuando quien lleva el avatar cambia de avatar o vuelve a entrar en la instancia. |
| This lookalike was replaced. Check the new preview before confirming. | Se ha sustituido el Lookalike que se estaba viendo por una versión generada más recientemente. El panel muestra ahora el nuevo Lookalike. |
| Could not save lookalike settings. | No se han podido guardar los ajustes. |
| Unable to load your lookalike settings. Try again. | El panel no ha podido obtener los ajustes. |

Desde el propio juego no se puede solicitar una nueva generación del Lookalike. La página oficial de [Lookalikes](https://docs.chilloutvr.net/cck/avatar/lookalikes/) explica cómo los generan los servidores, cómo solicitar que se vuelvan a generar desde Community Hub y qué materiales producen resultados deficientes en ese proceso.

## Vista previa con el Lookalike puesto [#wearing-your-lookalike]

La opción Wear Lookalike del panel permite al jugador ponerse el Lookalike de ese avatar solo en su propio cliente para verlo en un espejo y moverse con él. Es necesario llevar puesto un avatar subido que ya haya terminado de cargarse. El juego vuelve a obtener los ajustes, espera hasta 5 segundos a que se cargue el nivel de mayor detalle, sustituye el avatar por el Lookalike con un rig humanoide controlado por la IK del jugador (si procede de un avatar genérico, se utiliza como modelo estático) y muestra «Wearing lookalike locally».

| Mensaje | Significado |
| --- | --- |
| Load your regular avatar before previewing a lookalike. | El jugador no lleva puesto un avatar subido, sigue cargándose, lleva un avatar de Build & Test o ya está previsualizando un Lookalike. |
| No owner preview is available for this avatar on this platform. | El juego no ha podido obtener los ajustes del Lookalike o no hay un Lookalike de ese avatar para la plataforma del jugador. |
| The lookalike changed. Review the new bake first. | El Lookalike se ha vuelto a generar desde que se abrió el panel. Ahora el panel muestra el nuevo Lookalike. |
| Could not load the owner preview. | Se ha producido un error al iniciar la vista previa. |
| Failed to wear the lookalike. | No se ha podido cargar el archivo o crear el rig. En el segundo caso, se vuelve a cargar el avatar. |

Durante la vista previa, los demás jugadores ven al jugador como si estuviera realizando una prueba local. Ven la figura de sustitución con sus colores de jugador y el estado Incompatible, y no reciben ninguno de sus ajustes de avatar. Reload Avatar termina la vista previa y carga el avatar que el jugador llevaba antes. También se termina al cambiar de avatar.

## Representación del propio avatar durante la carga [#your-own-avatar-while-it-loads]

Mientras el avatar del jugador se descarga y se carga, este lleva la figura de sustitución teñida con sus colores de jugador y renderizada como un holograma, con un rig humanoide que controla su IK. La altura elegida se conserva durante el cambio. Su propia etiqueta de nombre muestra los estados Queued, Downloading N% y Loading. Si el avatar no se puede cargar o está bloqueado en el propio cliente del jugador, por cualquier motivo salvo en la sala de inicio de sesión, este lleva la figura de sustitución en forma de holograma rojo. En la sala de inicio de sesión se muestra la figura de sustitución normal con el estado Not logged in. Los límites de tamaño del propio jugador nunca se comprueban para su propio avatar.

En modo escritorio, la vista conserva su desplazamiento respecto al punto de vista anterior mientras el jugador lleva la figura de carga. Cuando termina de cargarse el nuevo avatar, la vista pasa gradualmente a su punto de vista.

## Límites de la representación generada [#what-a-bake-can-show]

El aspecto del Lookalike procede exclusivamente del resultado de su generación: una textura por nivel que se renderiza con el shader del juego. Los elementos que dependen de los shaders, blendshapes o animaciones del avatar durante la ejecución no aparecen en él, al igual que las partículas y cualquier elemento que dibuje un script. También se generan Lookalikes de avatares genéricos, que son estáticos.

La opción relativa a las etiquetas se guarda por cada generación del Lookalike, por lo que se aplica a la versión que se ha visto en el panel. Si el Lookalike no existe, no está disponible o está dañado, se muestra la figura de sustitución. Si un avatar carece de una versión para la plataforma de un espectador, este sigue viendo el Lookalike cuando está disponible.

## Punteros, resaltado y scripts [#pointers-highlighting-and-scripts]

Un jugador representado mediante un Lookalike o una figura de sustitución en el cliente de un espectador carece en ese cliente de los colisionadores, punteros y contactos de su avatar, y el juego no añade ninguno al modelo de sustitución. Solo queda la cápsula del jugador, de modo que sus manos y su cabeza no pueden provocar eventos de activación ni de contacto en el cliente del espectador hasta que se muestra el avatar. La figura de sustitución que lleva el propio jugador mientras se carga su avatar tiene un rig humanoide y sí recibe los contactos que genera el juego.

Los scripts no tienen acceso al avatar de un jugador cuando no está cargado en ese cliente. En WASM, `Player.GetWornAvatar()` devuelve `null` mientras el avatar se está cargando, está a la espera del cliente de quien lo lleva, está bloqueado o filtrado, se ha forzado su representación mediante un Lookalike o se ha descargado de la memoria tras permanecer oculto demasiado tiempo. Si se representa al jugador mediante un Lookalike únicamente por ocultación por distancia o por su posición en la clasificación, el método sigue devolviendo su avatar, con la raíz inactiva, hasta que se descarga de la memoria (véase [Parámetros del Animator](/avatars/animator-parameters#scripting-view)). Los eventos de carga y retirada de avatares de Lua solo se emiten para avatares reales, nunca para Lookalikes ni figuras de sustitución. El punto de vista y el punto de voz de un jugador remoto (en WASM, `Player.GetViewPoint()` y `GetVoicePoint()`) siguen la cabeza del Lookalike mientras se muestra.

## Mensajes del registro [#log-lines]

Estas líneas de `Player.log` (véase [Registros del juego](/logs/)) explican por qué un Lookalike no se ha mostrado o no se ha podido poner:

| Línea del registro | Significado |
| --- | --- |
| `Lookalike for avatar <id> could not be read: <reason>` | No se ha podido descifrar o leer el archivo descargado (si ha fallado la descarga del Lookalike, se registra `Unable to finish download job for lookalike/<id>`). Entre los motivos se encuentran `Not a lookalike file`, `Lookalike file is cut short`, `Lookalike file is damaged`, `Lookalike file has a broken header`, `Lookalike file has a broken level <n>` y `Lookalike file ended early`. Si ocurre durante la carga inicial del Lookalike, el cliente que ha registrado el fallo muestra la figura de sustitución. Si ocurre más tarde al cargar el nivel de mayor detalle, el Lookalike conserva los niveles más sencillos. |
| `Lookalike for avatar <id> could not be created: <reason>` | Se ha leído el archivo, pero no se ha podido preparar uno de los niveles. Se aplica la misma regla. |
| `Lookalike <key> cannot be worn: its file could not be loaded` (o `its rig could not be built`) | Ha fallado Wear Lookalike. |
| `Lookalike of avatar <id> cannot be worn: <reason>` | No se ha podido crear el rig para Wear Lookalike, por ejemplo, por `its file has no usable humanoid`. |
| `Could not display lookalike: <reason>` | Ha fallado la vista previa del panel Lookalike. |
| `Avatar announced for <name>: reason ..., avatar <id>, number <n>, failed job <id>` | El servidor ha anunciado un avatar cuyo procesamiento ha fallado. Al informar del fallo se debe indicar el ID de la tarea. |

## Pruebas [#testing]

1. Abrir la página de detalles de un avatar propio que se haya subido, abrir su panel Lookalike y girar la vista previa para comprobar el resultado de la generación.
2. Pulsar Wear Lookalike y observar el reflejo en un espejo mientras se realizan movimientos para comprobar cómo se deforma el Lookalike.
3. Volver a cargar el avatar y entrar en una instancia con un segundo cliente o con un amigo. En su Quick Menu, configurar Avatar Visibility del jugador en Force Lookalike y comprobar que ve el Lookalike con el estado Lookalike. Hacer gestos cerca del otro jugador y comprobar que los dedos del Lookalike reproducen los del avatar y que el rostro permanece inmóvil.
4. Si el avatar tiene etiquetas de contenido, comprobarlo desde una cuenta que las bloquee antes y después de cambiar la opción relativa a las etiquetas. Los demás jugadores solo reciben el cambio guardado cuando quien lleva el avatar cambia de avatar o vuelve a entrar en la instancia.
5. Restablecer Avatar Visibility a Use Content Filter.

## Temas relacionados [#related]

[Escalado y ocultación](/avatars/scaling-and-culling) explica la ocultación por distancia y los avatares genéricos. [Filtros de contenido](/cck/content-filtering) describe los filtros y el orden de sus comprobaciones, y [Pruebas y herramientas de rendimiento](/cck/testing-and-performance#local-test-avatars-and-other-players) explica qué ven los demás jugadores durante las pruebas.
