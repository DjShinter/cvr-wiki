---
title: "OSC y OSCQuery"
description: "Direcciones OSC que ChilloutVR recibe y envía en la versión actual: parámetros, cambios de avatar y perfil, altura de los ojos, entradas, ChatBox y seguimiento facial, además de puertos, argumentos de inicio y OSCQuery."
tags: [avatars, osc, oscquery, input, chatbox]
source: "ABI_RC.Systems.OSC.OSCServer (Assembly-CSharp.dll)"
sourceHash: "423a10ba56c0"
---

El servidor OSC de ChilloutVR permite que las aplicaciones del mismo equipo controlen los parámetros del avatar, cambien de avatar, muevan al jugador y escriban en el ChatBox. El juego también devuelve los valores de los parámetros a esas aplicaciones. Esta interfaz sirve para desarrollar herramientas como sistemas de seguimiento facial, monitores de frecuencia cardíaca, visualizadores de música y aplicaciones de control, o para integrar un avatar con ellas. [Seguimiento facial por OSC](/avatars/osc-face-tracking/) detalla los nombres de los parámetros faciales y el bloque de datos que los agrupa.

## Activación de OSC [#turning-osc-on]

La opción **Settings > Implementation > OSC > Enable OSC** (ajuste `ImplementationOSCServerEnabled`) está activada de forma predeterminada. El servidor se inicia o se detiene en cuanto se cambia el ajuste, sin reiniciar el juego. Al iniciar el juego con `--safe-mode`, la opción se desactiva y queda guardada así. Al terminar esa sesión, se debe volver a activar para usar OSC.

En la misma sección aparece **Enable Verbose Logging** (`ImplementationOSCVerboseLoggingEnabled`, desactivado de forma predeterminada). Al activarla, el registro del juego muestra los mensajes recibidos y enviados, los que ningún módulo acepta y por qué se rechazan los valores. Es la primera opción que conviene activar si una aplicación no produce ningún efecto.

## Puertos, host y argumentos de inicio [#ports-host-and-launch-arguments]

El juego escucha por UDP en todas las interfaces de red y envía los mensajes desde el mismo socket, por lo que las respuestas salen del puerto de escucha.

| Configuración | Valor predeterminado | Argumento de inicio | Valores admitidos |
| --- | --- | --- | --- |
| Puerto de escucha (recepción del juego) | `9000` | `--osc-listener-port=<port>` | De `1` a `65535` |
| Dirección de envío (destino de los mensajes del juego) | `127.0.0.1` | `--osc-sender-ip=<ip or host>` | Una dirección IP o un nombre de host que se resuelve una vez al iniciar. Se usa la primera dirección devuelta. |
| Puerto de envío | `9001` | `--osc-sender-port=<port>` | De `1` a `65535` |
| Prefijo del nombre de servicio OSCQuery | `ChilloutVR-GameClient` | `--osc-query-prefix=<name>` | Cualquier texto no vacío |

Si un valor no es válido o queda fuera del intervalo, el juego lo registra, lo ignora y conserva el predeterminado. Si otro programa ocupa el puerto 9000, el servidor no se inicia y el registro indica que se debe elegir otro puerto con `--osc-listener-port=`. Los argumentos se añaden en Steam, en **Properties > General > Launch Options** del juego, por ejemplo `--osc-listener-port=9010 --osc-sender-port=9011`.

## OSCQuery [#oscquery]

Al iniciar el servidor, el juego también inicia un servicio OSCQuery (`ABI_RC.Systems.OSC.OSCQuery.OscQueryServer` en `OSCQuery.dll`). El nombre está formado por el prefijo, un guion y seis dígitos hexadecimales aleatorios, como `ChilloutVR-GameClient-3FA91C`. Cambia cada vez que se inicia el servidor. `--osc-query-prefix=` solo sustituye el prefijo, de modo que el sufijo aleatorio siempre se añade. El cambio de prefijo resulta útil para las aplicaciones OSC que buscan un nombre de servicio concreto y no reconocen ChilloutVR.

El juego anuncia dos servicios por mDNS: `_oscjson._tcp`, para el servidor HTTP, y `_osc._udp`, para el puerto de escucha OSC. Ambos se anuncian en `127.0.0.1`, por lo que el descubrimiento está pensado para aplicaciones del mismo equipo. Al iniciarse, el juego elige un puerto TCP libre para HTTP y lo escribe en la línea del registro que empieza por `Starting OSCQuery Server on`.

| Solicitud HTTP | Respuesta |
| --- | --- |
| `GET /?HOST_INFO` | `NAME`, `OSC_IP` (`127.0.0.1`), `OSC_PORT` (puerto de escucha), `OSC_TRANSPORT` (`UDP`) y extensiones admitidas (`ACCESS`, `RANGE`, `TYPE`, `VALUE`) |
| `GET /` | Árbol completo de direcciones, con los nodos `avatar`, `input` y `chatbox` |
| `GET /avatar` y sus nodos descendientes | Nodo solicitado, como `/avatar/parameters/<name>` o `/avatar/eyeheight` |
| `GET /input` y `/input/<name>` | Nodo de entradas o una entrada concreta |

Cada nodo contiene `FULL_PATH`, `ACCESS` (`0` sin acceso, `1` solo lectura, `2` solo escritura, `3` lectura y escritura), `TYPE` (`f`, `i`, `T` o `s`), `VALUE` y, en algunos casos, `DESCRIPTION` y `RANGE`. El juego reconstruye el nodo del avatar en cada carga de avatar. `VALUE` contiene los valores actuales y `ACCESS` vale `1` para los parámetros que el juego protege contra escritura.

El juego también busca otras aplicaciones que anuncien `_oscjson._tcp`. De cada una lee `?HOST_INFO` y el árbol raíz. A partir de entonces envía todos los mensajes salientes a su `OSC_IP` y su `OSC_PORT`, además de al destino normal. Los mensajes bajo `/avatar` solo se envían a aplicaciones cuyo árbol contiene un nodo `avatar`. El envío se detiene cuando la aplicación deja de anunciarse por mDNS.

## Tipos de valores [#value-types]

| Tipo OSC | Etiqueta | Uso en el juego |
| --- | --- | --- |
| Coma flotante de 32 bits | `f` | Parámetros de coma flotante, ejes y altura de los ojos |
| Entero de 32 bits | `i` | Parámetros enteros y valores de emote y estado seleccionable |
| Booleano | `T` o `F` | Parámetros booleanos, botones e indicadores de ChatBox |
| Cadena | `s` | ID y nombre del avatar, nombre del perfil y texto de ChatBox |
| Bloque binario | `b` | Bloque de datos de seguimiento facial |
| Sin argumento | | `/avatar/parameters/<name>` sin argumento escribe `1` |

El juego acepta paquetes OSC y los descompone en mensajes individuales. La comparación de prefijos como `/avatar/parameters/` o `/input/` no distingue mayúsculas de minúsculas. El hilo de red encola los mensajes y el hilo principal los aplica una vez por fotograma. Si se llena una cola (8192 mensajes por tipo de parámetro y 1024 por clase de entrada), se descartan los mensajes que exceden el límite.

## Direcciones del avatar [#avatar-addresses]

`ABI_RC.Systems.OSC.Modules.OSCAvatarModule` gestiona estas direcciones, que solo afectan al avatar local.

### Recepción [#received]

| Dirección | Argumentos | Efecto |
| --- | --- | --- |
| `/avatar/parameters/<name>` | Un `f`, `i` o `T`/`F`, o sin argumento | Escribe el parámetro `<name>`, como se describe más adelante. |
| `/avatar/change` | `s` con el ID del avatar (un GUID) | Cambia al avatar indicado. Se ignora durante los 3 segundos posteriores al último cambio de avatar por OSC y si el texto no es un GUID. |
| `/avatar/profile/change` | `s` con el nombre del perfil | Carga el perfil de Advanced Avatar Settings. `default` carga los valores predeterminados. Los nombres desconocidos se registran y se ignoran. |
| `/avatar/eyeheight` | `f` en metros | Establece la altura de los ojos. Véase [Escalado](#scaling). |

### Envío [#sent]

| Dirección | Tipo | Momento del envío |
| --- | --- | --- |
| `/avatar/parameters/<name>` | `f`, `i` o `T`/`F`, según el parámetro | Cada vez que el parámetro recibe un valor nuevo, como se explica más adelante. |
| `/avatar/change` | `s` | Cuando termina de cargarse un avatar y cuando cambia el módulo activo de seguimiento de ojos o boca. |
| `/avatar/avatarfullfacetracking` | `T`/`F` | Justo después de cada `/avatar/change`. |
| `/avatar/profile/change` | `s` | Al cargar el avatar y cada vez que cambia el perfil. Si no hay perfil activo, se envía `default`. |
| `/avatar/eyeheight` | `f` | Al cargar el avatar y cuando cambia la altura de los ojos. |
| `/avatar/eyeheightmin`, `/avatar/eyeheightmax` | `f` | Al cargar el avatar y cuando cambian las reglas de escalado del mundo. |
| `/avatar/eyeheightscalingallowed` | `T`/`F` | En los mismos casos que los dos anteriores. |

### Consultas exclusivas de OSCQuery [#oscquery-only]

`/avatar/name` es una cadena de solo lectura con el nombre del avatar actual. Solo se puede consultar mediante OSCQuery, que la actualiza al reconstruir el nodo del avatar. También se puede consultar `/avatar/avatarfullfacetracking` por esa vía.

### Parámetros [#parameters]

El texto posterior a `/avatar/parameters/` debe coincidir exactamente con el nombre del parámetro del Animator, incluidas las barras y las mayúsculas. Por ejemplo, `/avatar/parameters/v2/JawOpen` apunta a un parámetro llamado `v2/JawOpen`. Si el juego no encuentra ese nombre en el Animator del avatar local, descarta el mensaje sin registrar un error, incluso con el registro detallado activado. En ese caso, un valor de coma flotante se entrega igualmente a los módulos de seguimiento facial, lo que permite usar OSC con avatares que no declaran todas las formas (véase [Seguimiento facial por OSC](/avatars/osc-face-tracking/)). El juego rechaza los mensajes con más de un argumento o con un argumento de cadena.

El juego convierte el valor al tipo declarado por el parámetro.

| Tipo de parámetro | Valor que escribe OSC |
| --- | --- |
| Float | El número sin redondear. `T` se convierte en `1` y `F` en `0`. |
| Int | El número redondeado al entero más próximo. |
| Bool | `true` si el valor es igual o superior a `0.5`. |
| Trigger | Se activa con un valor igual o superior a `0.5` y se restablece con uno inferior. |

Las escrituras pasan por `PlayerSetup.ChangeAnimatorParam` con el origen `OSC`, por la misma vía que usa el menú de Advanced Avatar Settings. Por eso también se actualizan los menús. Véase [Escritura de parámetros](/avatars/parameter-setters/). La propagación del cambio a otros jugadores depende de las reglas de sincronización del parámetro, con independencia de que la escritura proceda de OSC.

| Parámetro | Escritura por OSC | Visible para otros jugadores |
| --- | --- | --- |
| Nombre normal en un avatar con Advanced Avatar Settings activado y dentro del presupuesto | Se aplica | Sí |
| Nombre que empieza por `#` | Se aplica | No, solo local |
| Trigger | Se aplica | No, los triggers nunca se sincronizan |
| Fuera del presupuesto o con Advanced Avatar Settings desactivado | Se aplica | No |
| Parámetro básico (como `GestureLeft` o `Grounded`) o controlado por una curva de animación | Se ignora | |

Las reglas de la tabla se detallan en [Parámetros del Animator](/avatars/animator-parameters/) y [Sincronización y perfiles de AAS](/avatars/aas-bookkeeping/). Los valores escritos por OSC nunca se guardan en un perfil.

Los mensajes de parámetros salientes provienen de los eventos de cambio del gestor del Animator. El juego comunica por esa vía cualquier valor nuevo de un parámetro declarado, incluidos los parámetros básicos como `GestureLeft` o `MovementY`, cambios en el menú, controladores y flujos de parámetros, Lua y las propias escrituras por OSC. Las escrituras directas en el `Animator` de Unity, como las de contactos, sensores y WASM, no se notifican. Cada parámetro solo se envía si su valor difiere del último enviado. Al cambiar de avatar se borra ese registro y el juego vuelve a comunicar cada valor conforme se escribe.

## Escalado [#scaling]

`/avatar/eyeheight` solicita una altura de ojos en metros a `ABI_RC.Systems.AvatarScaling.UniversalScaling` con el origen `External`. El juego ignora la solicitud si `/avatar/eyeheightscalingallowed` es falso (el mundo ha desactivado el escalado manual) o si el número no es finito. En los demás casos, el valor se acota al mínimo y al máximo del mundo, si se han definido, o al intervalo de `0.01` a `10000` metros. Ese intervalo supera el de `0.2` a `5` metros que admite el deslizador del juego y que devuelven `/avatar/eyeheightmin` y `/avatar/eyeheightmax` cuando el mundo no fija límites.

## Seguimiento facial [#face-tracking]

`/tracking/face/v1` admite un único bloque binario de exactamente 102 bytes, uno por forma de Unified Expressions. El juego ignora los demás mensajes y, en cada fotograma, usa solo el bloque más reciente. Los módulos OSC de seguimiento de ojos y boca leen el bloque. Los valores faciales de coma flotante también pueden llegar por `/avatar/parameters/`.

El juego envía `/avatar/avatarfullfacetracking` como `true` si el avatar tiene seguimiento facial, ningún parámetro sincronizado empieza por `v2/` ni contiene `/v2/` y está activo un módulo OSC de seguimiento de ojos o boca. La aplicación emisora puede leer ese indicador para elegir entre el bloque y los parámetros individuales. [Seguimiento facial por OSC](/avatars/osc-face-tracking/) recoge el orden de las formas, los nombres de parámetros y las entradas adicionales con `v2/` que publica OSCQuery.

## Direcciones de entrada [#input-addresses]

`/input/<name>` envía datos a `ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_OSC`, un módulo que funciona junto con el teclado y los mandos. Los nombres no distinguen mayúsculas de minúsculas. Cada valor se mantiene hasta recibir otro, por lo que un botón se considera pulsado hasta que llega `F` o `0`.

### Ejes [#axes]

Un eje admite un valor de coma flotante, un entero o una cadena numérica y lo acota al intervalo de `-1` a `1`.

| Nombre | Efecto |
| --- | --- |
| `Horizontal` | Desplazamiento a la izquierda (negativo) o a la derecha (positivo). |
| `Vertical` | Desplazamiento hacia atrás (negativo) o hacia delante (positivo). También controla el acelerador y el freno. |
| `LookHorizontal` | Giro hacia la izquierda o la derecha. Solo en modo Desktop. |
| `LookVertical` | Mirada hacia abajo o hacia arriba. Solo en modo Desktop. Se ajusta según la sensibilidad del mouse. |
| `MoveHoldFB` | Valor de desplazamiento para acercar o alejar el objeto agarrado. |
| `GripLeftValue`, `GripRightValue` | Agarre analógico, acotado nuevamente de `0` a `1`. |

### Botones [#buttons]

Un botón admite `T`/`F`, un entero `0` o `1`, un valor de coma flotante `0` o `1`, o las cadenas `0`, `1`, `true` y `false`. Se rechazan los demás valores. La mayoría de los botones actúan al pulsarse, en el cambio de desactivado a activado.

| Nombre | Efecto |
| --- | --- |
| `MoveForward`, `MoveBackward`, `MoveLeft`, `MoveRight` | Desplaza al jugador mientras se mantiene pulsado y se suma a los ejes. |
| `LookLeft`, `LookRight`, `ComfortLeft`, `ComfortRight` | Gira mientras se mantiene pulsado. Solo en modo Desktop. |
| `Jump` | Salta mientras se mantiene pulsado. En modo de vuelo, también asciende. |
| `Run` | Corre mientras se mantiene pulsado. |
| `Crouch`, `Prone` | Alterna entre agacharse o tumbarse y la posición normal al pulsar el botón correspondiente. En modo de vuelo, `Crouch` también hace descender al jugador mientras se mantiene pulsado. |
| `UseLeft`, `UseRight` | Interactúa con la mano correspondiente (gatillo). |
| `GrabLeft`, `GrabRight` | Agarra con la mano correspondiente. `GrabLeft` solo funciona en VR. |
| `DropLeft`, `DropRight` | Fuerza la liberación del objeto agarrado. En modo Desktop ambos sueltan el mismo objeto. |
| `QuickMenuToggleLeft` | Abre o cierra el menú rápido. |
| `QuickMenuToggleRight` | Abre o cierra el menú principal. |
| `Voice` | Actúa como la tecla de voz. Transmite tanto la pulsación como el estado mantenido, por lo que funciona al pulsar para hablar y en modo alternable. |
| `IndependentHeadTurn` | Permite girar la cabeza de forma independiente mientras se mantiene pulsado. Dos pulsaciones rápidas alternan el modo. |
| `Zoom` | Acerca la vista mientras se mantiene pulsado. |
| `Reload` | Vuelve a cargar los menús y el HUD. |
| `ToggleNameplates`, `ToggleHUD` | Muestra u oculta las etiquetas de nombre o el HUD. |
| `SwitchMode` | El juego acepta el botón, pero en la versión actual no hace nada con él. |
| `ToggleFlightMode` | Activa o desactiva el vuelo. |
| `Respawn` | Hace reaparecer al jugador. |
| `ToggleCamera` | Activa o desactiva la cámara portátil. |
| `ToggleSeated` | Activa o desactiva el modo sentado. |
| `PanicButton` | Oculta todos los avatares remotos y retira todos los props. Puede ser necesario volver a entrar en la instancia para recuperarlos. |
| `QuitGame` | Cierra el juego. |

### Valores [#values]

Un valor admite un número de coma flotante, un entero o una cadena numérica. Solo se aplica cuando difiere del valor anterior enviado.

| Nombre | Tipo en OSCQuery | Efecto |
| --- | --- | --- |
| `Emote` | `i` | Reproduce el emote indicado por el número. Empieza en `-1`, por lo que el primer `0` cuenta como cambio. |
| `Toggle` | `i` | Fija el estado seleccionado. |
| `GestureLeft`, `GestureRight` | `f` | Asigna el valor de gesto de la mano correspondiente en la escala descrita en [Gestos de las manos](/avatars/hand-gestures/). |

OSCQuery muestra los 44 nombres de entrada como nodos de solo escritura bajo `/input`.

## ChatBox [#chatbox]

`ABI_RC.Systems.OSC.Modules.OSCChatBoxModule` gestiona dos direcciones. Ambas requieren que ChatBox esté activo y que **Settings > Audio & Comms > ChatBox > Enable OSC Msgs** (`ChatBoxOSCMessagesEnabled`, activado de forma predeterminada) esté habilitado. Los jugadores que desactivan ese ajuste tampoco ven los mensajes OSC de otros jugadores, salvo si configuran una excepción por usuario.

| Dirección | Argumentos | Efecto |
| --- | --- | --- |
| `/chatbox/input` | `s` con el mensaje, `T`/`F` para enviarlo de inmediato y, a continuación, los indicadores opcionales `T`/`F` para la notificación sonora (desactivada de forma predeterminada), `T`/`F` para mostrarlo en el globo de ChatBox (activado de forma predeterminada) y `T`/`F` para mostrarlo en el historial (desactivado de forma predeterminada) | Si el envío inmediato es falso, abre el teclado del jugador con el texto ya introducido. Si es verdadero, envía el mensaje de inmediato. |
| `/chatbox/typing` | `T`/`F` para el estado de escritura y, opcionalmente, `T`/`F` para la notificación sonora (desactivada de forma predeterminada) | Muestra u oculta el indicador de escritura sobre el jugador. |

Los indicadores deben ser booleanos. Los enteros se rechazan. Los mensajes respetan los límites habituales de ChatBox en `ABI_RC.Systems.ChatBox.ChatBoxNetwork`: 256 caracteres como máximo, hasta 1300 bytes después de codificarlos y un máximo de 4 mensajes en cualquier período de 10 segundos. Los mensajes adicionales se descartan sin aviso. Se eliminan los caracteres de control salvo los saltos de línea y las tabulaciones. Los demás jugadores ven los mensajes OSC en un globo verde azulado.
