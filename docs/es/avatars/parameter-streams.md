---
title: "Flujos de parámetros"
description: "Todos los tipos de CVR Parameter Stream, con el número que guarda el CCK, el dato que lee cada uno y su rango, los modos de aplicación y el funcionamiento de los flujos en un avatar."
tags: [avatars, animator, parameter-stream, runtime]
source: "ABI.CCK.Components.CVRParameterStreamEntry (Assembly-CSharp.dll)"
sourceHash: "b1f0f46ba12b"
---

Un [CVR Parameter Stream](/cck/components/cvr-parameter-stream) transmite datos del juego en tiempo real a los parámetros del Animator, como la hora, el estado de silencio del micrófono, el ping o la rapidez de un cuerpo rígido, sin necesidad de scripts. Esta página reúne todos los tipos de flujo, el número que guarda el CCK para cada uno, el dato que leen y su rango, además de los modos de aplicación. La página del componente explica los campos, las condiciones de actualización y qué otros componentes necesita cada categoría.

## Flujos en un avatar [#streams-on-an-avatar]

Un Parameter Stream de avatar solo se ejecuta en la copia de quien lo lleva. El juego elimina el componente al cargar las copias de los demás jugadores. En un avatar, el Inspector ofrece dos salidas.

| Output | Destino de la escritura | Los demás jugadores ven el cambio |
| --- | --- | --- |
| Avatar Animator | Un parámetro del propio `Animator` del avatar, mediante el mismo mecanismo de escritura que el menú Advanced Settings | Sí, si el parámetro tiene una ranura de sincronización asignada |
| Sub Animator | Un parámetro de otro `Animator` dentro del avatar, mediante escritura directa | No |

La salida Avatar Animator sigue las [reglas de escritura de parámetros](/avatars/parameter-setters/). Se ignoran los parámetros básicos, el valor se convierte al tipo del parámetro y solo llega a otros jugadores si tiene una ranura de sincronización asignada ([Sincronización y perfiles de AAS](/avatars/aas-bookkeeping/)). Para que un valor solo se vea en el cliente local, el nombre del parámetro debe empezar por `#`, por ejemplo, para un icono de micrófono silenciado que solo necesita ver quien lleva el avatar.

Como el flujo solo se ejecuta en el cliente de quien lleva el avatar, todos los tipos que leen datos del «jugador local» se refieren a ese jugador. En un prop o en un mundo, cada cliente ejecuta el flujo con sus propios valores, salvo que alguna de las condiciones de actualización del componente lo impida. Por eso, Local Ping en un prop muestra a cada jugador su propio ping.

La mayoría de los tipos se actualizan en cada fotograma. Las entradas que escriben en un CVR Variable Buffer solo se actualizan en cada ciclo de actualización lenta, aproximadamente dos veces por segundo.

## Hora [#time]

| ID | Nombre en el Inspector | Valor |
|----|----------------|-------|
| `0` | Time Seconds | Hora local en segundos desde la medianoche, con los milisegundos en la parte fraccionaria. |
| `10` | Time Seconds Utc | El mismo valor en UTC. |

## Visor, foco y zoom [#headset-focus-and-zoom]

| ID | Nombre en el Inspector | Valor |
|----|----------------|-------|
| `20` | Device Mode | `1` en modo VR y `0` en modo escritorio. |
| `30` | Headset On Head | `1` mientras el sensor de proximidad del visor indica que está puesto. |
| `31` | Game Focused | `1` mientras el foco esté en la ventana del juego. |
| `40` | Zoom Factor | Nivel de zoom actual en modo escritorio. Vale `0` sin zoom y cambia gradualmente hasta `0.5` con el zoom predeterminado. Al mover la rueda del ratón mientras se usa el zoom, el valor varía entre `0` y `0.9`. |
| `50` | Zoom Factor Curve | El mismo valor que Zoom Factor. |
| `130` | Time Since Headset Removed | Segundos transcurridos desde que el jugador se quitó el visor, o `0` mientras lo lleve puesto. |
| `131` | Time Since Game Unfocused | Segundos desde que el juego perdió el foco, o `0` mientras lo tenga. |
| `132` | Time Since AFK | Segundos que lleva ausente (AFK) el jugador, o `0` si está presente. |

## Movimiento ocular y sincronización labial [#eyes-and-lip-sync]

| ID | Nombre en el Inspector | Valor |
|----|----------------|-------|
| `60`, `70` | Eye Movement Left X, Left Y | Dirección de la mirada del ojo izquierdo del avatar, hacia dentro y hacia fuera (X) y hacia abajo y hacia arriba (Y), en una escala de `-1` a `1` según los límites angulares del ojo. |
| `80`, `90` | Eye Movement Right X, Right Y | El equivalente para el ojo derecho. |
| `100`, `110` | Eye Blinking Left, Right | Grado de cierre del ojo correspondiente, de `0` a `1`. |
| `120` | Viseme Level | Volumen de voz para la sincronización labial, con el mismo valor que el parámetro básico `VisemeLoudness`. |

## Avatar y jugador local [#avatar-and-local-player]

| ID | Nombre en el Inspector | Valor |
|----|----------------|-------|
| `140` | Time Since Local Avatar Loaded | Segundos desde la última vez que el juego asignó un cuerpo al jugador. Esto incluye el momento en que termina de cargar el avatar, la figura de sustitución que se muestra al comenzar cada cambio de avatar y el Lookalike cuando se lleva como vista previa. En el propio avatar, el contador comienza al terminar de cargar ese avatar. En un prop o en un mundo, se reinicia en cuanto comienza el cambio, por lo que un valor bajo no garantiza que el nuevo avatar esté listo. |
| `150` | Local World Download Percentage | De `0` a `1` durante la descarga del mundo al que se está entrando, o `0` en los demás casos. |
| `160` | Local FPS | Frecuencia de fotogramas del cliente local, calculada a partir de la duración del último fotograma. |
| `170` | Local Ping | Ping actual del cliente local al servidor de juego de la instancia, o `0` mientras no esté conectado. |
| `180` | Local Player Count | Número de jugadores en la instancia, incluido el jugador local. |
| `190` | Local Time Since First World Join | Segundos desde que el jugador entró por primera vez en un mundo durante la sesión actual. |
| `200` | Local Time Since World Join | Segundos desde que el jugador entró en el mundo actual. |
| `210` | Local Player Muted | `1` mientras el micrófono esté silenciado y mientras la función de texto a voz esté preparando o reproduciendo el mensaje del jugador. |
| `220` | Local Player Hud Enabled | `1` mientras se muestre el HUD. |
| `230` | Local Player Nameplates Enabled | `1` mientras se muestren las etiquetas de nombre de los demás jugadores. |
| `240` | Local Player Height | El valor del ajuste Player Height en metros, dividido por `1.084`. |
| `250`, `251` | Local Player Left Controller Type, Right Controller Type | Número que identifica el mando de esa mano. Los valores figuran en la página del componente. |
| `260` | Local Player Full Body Enabled | `1` mientras esté activo el seguimiento de cuerpo completo. |
| `265` | Local Player Eye Tracking | `1` mientras el juego reciba datos de seguimiento ocular del jugador. |
| `266` | Local Player Mouth Tracking | `1` mientras el juego reciba datos de seguimiento de la boca del jugador. |
| `400` | Avatar Height | Altura del punto de vista (ojos) del avatar en metros, teniendo en cuenta su escala. |
| `401` | Avatar Upright | Altura actual del punto de vista dividida por la altura del jugador de pie, de `0` a `1`. Disminuye al agacharse, tumbarse boca abajo o inclinarse. |

## Manos y controles de entrada [#hands-and-input]

| ID | Nombre en el Inspector | Valor |
|----|----------------|-------|
| `270`, `280` | Trigger Left Value, Trigger Right Value | Grado de pulsación del gatillo, de `0` a `1`. El izquierdo siempre vale `0` en modo escritorio. |
| `290`, `300` | Grip Left Value, Grip Right Value | Grado de pulsación del control de agarre, de `0` a `1`. El izquierdo siempre vale `0` en modo escritorio. |
| `310`, `320` | Gripped Object Left, Gripped Object Right | `1` mientras la mano correspondiente sujete un objeto. En modo escritorio, el valor de la derecha indica si el jugador sujeta el único objeto que puede agarrar y el de la izquierda permanece en `0`. |
| De `1000` a `1004` | Input Car Steering, Accelerate, Brake, Handbrake, Boost | Valores de entrada de los controles del vehículo. |
| `1100`, `1101` | Input Movement X, Y | Valores de entrada para el movimiento lateral (X) y hacia delante (Y). |
| `1110`, `1111` | Input Look X, Y | Valores sin procesar de los controles de la vista. |
| `1120` | Input Jump | `1` mientras se mantenga pulsado el control de salto. |
| `1150`, `1151` | Input Gesture Left, Right | Gesto de la mano correspondiente, con los mismos valores que `GestureLeft` y `GestureRight` (véase [Gestos de las manos](/avatars/hand-gestures/)). |

## Transform [#transform]

Estos tipos leen el Transform del GameObject en el que está el componente Parameter Stream.

| ID | Nombre en el Inspector | Valor |
|----|----------------|-------|
| De `500` a `502` | Transform Global Position X, Y, Z | Posición en el espacio del mundo. |
| De `510` a `512` | Transform Global Rotation X, Y, Z | Ángulos de Euler en el espacio del mundo, de `0` a `360`. |
| De `513` a `515` | Transform Global Scale X, Y, Z | Escala aproximada en el espacio del mundo. |
| De `520` a `522` | Transform Local Position X, Y, Z | Posición en el espacio local. |
| De `530` a `532` | Transform Local Rotation X, Y, Z | Ángulos de Euler en el espacio local, de `0` a `360`. |
| De `533` a `535` | Transform Local Scale X, Y, Z | Escala en el espacio local. |

## Volúmenes de fluido [#fluid-volumes]

En un avatar, estos tipos leen los datos del jugador local. En un prop, los leen del [Physics Influencer](/cck/components/physics-influencer) situado en el mismo GameObject que el flujo o en uno de sus antecesores.

| ID | Nombre en el Inspector | Valor |
|----|----------------|-------|
| `600` | Fluid Volume Submerged | `1` mientras el jugador esté sumergido en un fluido hasta los hombros (avatar) o mientras el prop esté dentro de un fluido. |
| `601` | Fluid Volume Depth | Profundidad de inmersión del jugador o del prop en el fluido. |
| `602` | Fluid Volume Time Since Entered | Segundos desde la entrada en un fluido. |
| `603` | Fluid Volume Time Since Exit | Segundos desde la salida de un fluido. |

## Instancia y menús [#instance-and-menus]

| ID | Nombre en el Inspector | Valor |
|----|----------------|-------|
| `1400` | Current Instance Type | Tipo de privacidad de la instancia representado por un número. Los valores figuran en la página del componente. |
| `1401` | Is Private Instance | `1` en una instancia privada. |
| `1402` | Is Public Instance | `1` si la instancia no es privada. |
| `1403` | Is Group Instance | `1` en una instancia de grupo. |
| `3000` | Is Any Menu Open | `1` mientras esté abierto algún menú del juego. |
| `3001` | Is Main Menu Open | `1` mientras esté abierto Main Menu. |
| `3002` | Is Quick Menu Open | `1` mientras esté abierto Quick Menu. |
| `10000` | ChatBox Is Typing | `1` mientras se muestre el indicador de escritura del jugador local. |

## Física, vehículos, combate y navegación [#physics-vehicles-combat-and-navigation]

Cada uno de estos tipos lee un componente situado en el mismo GameObject que el flujo o en uno de sus antecesores. Si no lo encuentra, el valor permanece en `0`.

| ID | Nombre en el Inspector | Componente que lee | Valor |
|----|----------------|-------|-------|
| `1600` | Rigidbody/Speed | `Rigidbody` | Rapidez en metros por segundo. |
| De `1601` a `1603` | Rigidbody/Velocity X, Y, Z | `Rigidbody` | Velocidad en el espacio del mundo. |
| De `1604` a `1606` | Rigidbody/Local Velocity X, Y, Z | `Rigidbody` | Velocidad en el espacio local del cuerpo rígido. |
| `1610` | Rigidbody/Acceleration | `Rigidbody` | Magnitud del cambio de velocidad por segundo. |
| De `1611` a `1613` | Rigidbody/Acceleration X, Y, Z | `Rigidbody` | Aceleración en el espacio del mundo. |
| De `1614` a `1616` | Rigidbody/Local Acceleration X, Y, Z | `Rigidbody` | Aceleración en el espacio local. |
| `1700` | WheelHubController/Current Speed | [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller) | Velocidad de avance. |
| `1701` | WheelHubController/Speed Factor | CVR Wheel Hub Controller | Factor de velocidad. |
| `1710` | WheelHubController/Is Grounded | CVR Wheel Hub Controller | `1` mientras alguna rueda esté en contacto con el suelo. |
| `1720` | WheelController/Is Grounded | [CVR Wheel Controller](/cck/components/cvr-wheel-controller) | `1` mientras esa rueda esté en contacto con el suelo. |
| `1721` | WheelController/RPM | CVR Wheel Controller | Revoluciones por minuto de esa rueda. |
| De `1800` a `1802` | Current Health, Current Armor, Current Shield | En un avatar, el [Combat System](/cck/components/combat-system) del mundo. En un prop, un [Object Health](/cck/components/object-health) | Cantidad actual. |
| `1900` | NavMeshAgent/Speed | `NavMeshAgent` | Rapidez. |
| `1901` | NavMeshAgent/Remaining Distance | `NavMeshAgent` | Distancia restante de la ruta. |
| `1902` | NavMeshAgent/Has Path | `NavMeshAgent` | `1` mientras el agente tenga una ruta. |
| `1903` | NavMeshAgent/On OffMeshLink | `NavMeshAgent` | `1` mientras el agente esté en un enlace fuera de la malla. |
| `1904` | NavMeshAgent/OffMeshLink Type | `NavMeshAgent` | Tipo de enlace actual, mientras haya uno activo. |
| `2000` | Leg/Is on ground | [CVR Leg](/cck/components/cvr-leg) | `1` mientras ese pie esté en contacto con el suelo. |

## Propietario, semillas y colores de jugador [#owner-seeds-and-player-colours]

Estos tipos funcionan en avatares y props, y mantienen el valor `0` en un mundo. El propietario es quien lleva el avatar o quien generó el prop.

| ID | Nombre en el Inspector | Valor |
|----|----------------|-------|
| `90000` | Seed Owner | Un CRC32 del ID de usuario del propietario, con el mismo valor numérico en todos los clientes. |
| `90001` | Seed Instance | Un CRC32 del ID de instancia del prop. Solo para props. |
| `90010` | Is Owner | `1` en los props que ha generado el jugador local y `0` en los de otros jugadores. En un avatar siempre vale `1`, porque el flujo solo se ejecuta en la copia de quien lo lleva. |
| De `90100` a `90102` | Owner Primary Color R, G, B | Color primario de jugador del propietario, de `0` a `1` por canal. |
| De `90103` a `90105` | Owner Secondary Color R, G, B | Color secundario del propietario. |
| De `90106` a `90108` | Owner Emission Color R, G, B | Color de emisión del propietario. Se usa el color primario si lo ha elegido como color de emisión y el secundario en caso contrario. |

Un CRC32 es un número entero de hasta unos 4300 millones. Un valor de coma flotante solo puede representar exactamente todos los enteros hasta unos 16,7 millones, y la mitad de los valores CRC32 quedan fuera del rango de un parámetro Int. Por eso conviene usar las semillas con el modo `Mod` que se describe más adelante, ya que opera con el número entero. Seed Owner con `Mod` y un valor estático de `4` asigna a cada jugador un valor estable de `0` a `3`. Si el propietario no está en la instancia, se obtienen los colores predeterminados de ChilloutVR.

## Modos de aplicación [#application-modes]

Cada entrada combina el valor del flujo con una constante (Static Value) o con el valor actual del destino antes de escribir el resultado.

| ID | Modo | Resultado |
|----|------|--------|
| `0` | Override | `value` |
| `10` | AddToCurrent | `current + value` |
| `21` | AddToStatic | `static + value` |
| `30` | SubtractFromCurrent | `current - value` |
| `41` | SubtractFromStatic | `static - value` |
| `50` | SubtractWithCurrent | `value - current` |
| `61` | SubtractWithStatic | `value - static` |
| `70` | MultiplyWithCurrent | `value * current` |
| `81` | MultiplyWithStatic | `value * static` |
| `91`, `101`, `111`, `121`, `131` | CompareLessThen, CompareLessThenEquals, CompareEquals, CompareMoreThenEquals, CompareMoreThen | `1` cuando `value` es menor, menor o igual, igual, mayor o igual o mayor que `static`, respectivamente, y `0` en caso contrario |
| `141` | Mod | `value % static`, con el valor absoluto de `static` y un mínimo de `0.0001`. Para Seed Owner y Seed Instance se calcula el resto de la división entera entre el valor de la semilla y el valor absoluto de `static` truncado a un entero, con un mínimo de `1`. |
| `151` | Pow | `value` elevado a `static` |

El CCK solo muestra el campo Static Value para los modos cuyo ID termina en `1`. Los cuatro modos `Current` leen el valor actual del destino en cada actualización. Para Avatar Animator, es el parámetro del propio avatar (un booleano como `1` o `0`), para un `Animator`, el valor de coma flotante del parámetro indicado, para Variable Buffer, el valor del búfer, y para un valor personalizado de coma flotante, el valor sincronizado. Antes de la compilación 27541677 (2026-12-20), los destinos `Animator` siempre leían `0` en estos modos y SubtractWithCurrent leía `0` para todos los destinos.
