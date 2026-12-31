---
title: "OSC y OSCQuery"
description: "Direcciones OSC que ChilloutVR recibe y envía: parámetros y cambios de avatar, entradas, ChatBox y seguimiento facial, además de puertos y OSCQuery."
tags: [avatars, osc, oscquery, input, chatbox]
source: "ABI_RC.Systems.OSC.OSCServer (Assembly-CSharp.dll)"
sourceHash: "6c745cd2124d"
---

ChilloutVR incorpora un pequeño servidor OSC que permite a los programas del equipo controlar los parámetros del avatar, cambiar de avatar, mover al jugador y escribir en el ChatBox. El juego también comunica a esos programas los valores de los parámetros del avatar. Esta página sirve para crear avatares compatibles con herramientas OSC (seguimiento facial, monitores de frecuencia cardíaca, visualizadores de música o aplicaciones de control), así como para desarrollar esas herramientas. Los nombres de los parámetros y el bloque binario de seguimiento facial se describen en detalle en [Seguimiento facial por OSC](/avatars/osc-face-tracking/).

## Activación de OSC [#turning-osc-on]

La opción Settings > Implementation > OSC > Enable OSC (ajuste `ImplementationOSCServerEnabled`) está activada de forma predeterminada. Al cambiarla, el servidor se inicia o se detiene de inmediato, sin necesidad de reiniciar. Si se inicia el juego con `--safe-mode`, el ajuste se desactiva y queda guardado así, por lo que hay que volver a activarlo después de una sesión en modo seguro. Cuando esto ocurre, aparece en el registro la línea `OSC has been disabled in the settings, this happens when starting the game in safe mode.`

En la misma sección está la opción Enable Verbose Logging (`ImplementationOSCVerboseLoggingEnabled`, desactivada de forma predeterminada). Al activarla, el registro del juego muestra todos los mensajes recibidos y enviados, los que ningún módulo del servidor acepta y el motivo por el que se rechaza un valor. Es la primera opción que conviene activar cuando una herramienta parece no producir ningún efecto. En [Comprobación del funcionamiento](#testing-your-setup) se indican las líneas que se deben buscar.

## Puertos, host y argumentos de inicio [#ports-host-and-launch-arguments]

El juego escucha por UDP en todas las interfaces de red y envía los mensajes desde el mismo socket, de modo que las respuestas proceden del puerto de escucha.

| Configuración | Valor predeterminado | Argumento de inicio | Valores admitidos |
| --- | --- | --- | --- |
| Puerto de escucha (recepción del juego) | `9000` | `--osc-listener-port=<port>` | De `1` a `65535` |
| Dirección de envío (destino de los mensajes del juego) | `127.0.0.1` | `--osc-sender-ip=<ip or host>` | Una dirección IP o un nombre de host que se resuelve una sola vez al iniciar (se utiliza la primera dirección) |
| Puerto de envío | `9001` | `--osc-sender-port=<port>` | De `1` a `65535` |
| Prefijo del nombre de servicio OSCQuery | `ChilloutVR-GameClient` | `--osc-query-prefix=<name>` | Cualquier texto no vacío |

Si el valor no es válido o está fuera del intervalo, el juego lo registra, lo ignora y conserva el predeterminado. Si el puerto 9000 ya está ocupado por otro programa, el servidor no se inicia y el registro indica que se debe seleccionar otro puerto con `--osc-listener-port=`. Los argumentos de inicio se añaden en Steam, en Propiedades > General > Opciones de lanzamiento del juego, por ejemplo, `--osc-listener-port=9010 --osc-sender-port=9011`.

## OSCQuery [#oscquery]

Al arrancar el servidor, el juego inicia también un servicio OSCQuery. Su nombre consta del prefijo, un guion y seis dígitos hexadecimales aleatorios, por ejemplo, `ChilloutVR-GameClient-3FA91C`, y cambia cada vez que se inicia el servidor. `--osc-query-prefix=` solo sustituye el prefijo. El sufijo aleatorio siempre se añade. Cambiar el prefijo resulta útil para las aplicaciones OSC que buscan un nombre de servicio concreto y que no reconocen ChilloutVR.

El juego anuncia dos servicios por mDNS, `_oscjson._tcp` (el servidor HTTP) y `_osc._udp` (el puerto de escucha OSC), ambos en `127.0.0.1`. Por tanto, el descubrimiento está pensado para aplicaciones del mismo equipo. El puerto HTTP es un puerto TCP libre que se elige al iniciar y aparece en el registro en la línea que empieza por `Starting OSCQuery Server on`.

| Solicitud HTTP | Respuesta |
| --- | --- |
| `GET /?HOST_INFO` | `NAME`, `OSC_IP` (`127.0.0.1`), `OSC_PORT` (el puerto de escucha), `OSC_TRANSPORT` (`UDP`) y las extensiones admitidas (`ACCESS`, `RANGE`, `TYPE`, `VALUE`) |
| `GET /` | El árbol completo de direcciones, con los nodos `avatar`, `input` y `chatbox` |
| `GET /avatar` y cualquier nodo descendiente | El nodo solicitado, por ejemplo, `/avatar/parameters/<name>` o `/avatar/eyeheight` |
| `GET /input` y `/input/<name>` | El nodo de entradas o una entrada concreta |

Cada nodo contiene `FULL_PATH`, `ACCESS` (`0` sin acceso, `1` solo lectura, `2` solo escritura, `3` lectura y escritura), `TYPE` (`f`, `i`, `T` o `s`), `VALUE` y, en ocasiones, `DESCRIPTION` y `RANGE`. El nodo del avatar se reconstruye cada vez que se carga un avatar, por lo que `VALUE` contiene los valores actuales de los parámetros y `ACCESS` vale `1` para los parámetros que el juego protege contra escritura. `/avatar/profile/change` enumera los nombres de perfil del avatar actual en su campo `RANGE`.

El juego también busca otras aplicaciones que anuncien `_oscjson._tcp`. De cada una lee `?HOST_INFO` y el árbol raíz. A continuación, envía todos los mensajes salientes al `OSC_IP` y al `OSC_PORT` de esa aplicación, además de a la dirección de envío habitual. Los mensajes bajo `/avatar` solo se envían a aplicaciones cuyo árbol contiene un nodo `avatar`. El juego deja de enviarles mensajes cuando dejan de anunciarse por mDNS.

Se omiten los servicios cuyo nombre empieza por `ChilloutVR-GameClient` (sin distinguir mayúsculas de minúsculas), ya que corresponden a otros clientes de ChilloutVR, como un segundo cliente en el mismo equipo. El juego no les envía mensajes y registra `Ignoring the service <name> because it's another ChilloutVR client`. Un cliente iniciado con otro `--osc-query-prefix=` no coincide con ese criterio y se trata como cualquier otra aplicación.

## Tipos de valores [#value-types]

| Tipo OSC | Etiqueta | Uso en el juego |
| --- | --- | --- |
| Coma flotante de 32 bits | `f` | Parámetros de coma flotante, ejes y altura de los ojos |
| Entero de 32 bits | `i` | Parámetros enteros, valores de emotes y estados seleccionables |
| Booleano | `T` o `F` | Parámetros booleanos, botones e indicadores de ChatBox |
| Cadena | `s` | ID del avatar, nombre de perfil, texto de ChatBox y nombre del avatar |
| Bloque binario | `b` | Bloque de datos de seguimiento facial |
| Sin argumento | | `/avatar/parameters/<name>` sin argumento escribe `1` |

El juego admite paquetes OSC y los descompone en mensajes individuales. Los prefijos de dirección, como `/avatar/parameters/` y `/input/`, se comparan sin distinguir mayúsculas de minúsculas. El juego aplica los mensajes recibidos una vez por fotograma, por grupos del mismo tipo. Los mensajes de cada grupo (por ejemplo, las escrituras de parámetros de coma flotante) se aplican en orden de llegada, pero cada grupo se procesa por separado, así que el orden de aplicación entre una escritura de entero y otra de coma flotante dentro del mismo fotograma no está garantizado. Si llegan más de 8192 mensajes de parámetros de un tipo (1024 de una misma clase de entrada) en un fotograma, se descartan los que excedan ese límite. Además, solo los primeros 128 valores de coma flotante de cada fotograma se entregan al seguimiento facial.

## Direcciones del avatar [#avatar-addresses]

Estas direcciones solo afectan al avatar local.

### Recepción [#received]

| Dirección | Argumentos | Efecto |
| --- | --- | --- |
| `/avatar/parameters/<name>` | Un `f`, `i` o `T`/`F`, o sin argumento | Escribe el parámetro `<name>`, como se explica más adelante. |
| `/avatar/change` | `s` con el ID del avatar (un GUID) | Cambia al avatar indicado y registra `Received OSC command to change avatar to <id>. Changing...`. Se ignora durante los 3 segundos posteriores al último cambio de avatar por OSC (el registro avisa de que aún no ha transcurrido el tiempo de espera) y si el texto no es un GUID. |
| `/avatar/profile/change` | `s` con el nombre del perfil | Carga el perfil de Advanced Avatar Settings indicado. `default` carga los valores predeterminados. Si el nombre es desconocido, se ignora y el registro enumera los nombres de perfil del avatar actual. |
| `/avatar/eyeheight` | `f` en metros | Establece la altura de los ojos. Véase [Escalado](#scaling). |

### Envío [#sent]

| Dirección | Tipo | Momento del envío |
| --- | --- | --- |
| `/avatar/parameters/<name>` | `f`, `i` o `T`/`F`, según el parámetro | Cada vez que el parámetro recibe un valor nuevo, como se explica más adelante. |
| `/avatar/change` | `s` | Cuando termina de cargarse un avatar y cuando cambia el módulo activo de seguimiento ocular o de la boca. |
| `/avatar/avatarfullfacetracking` | `T`/`F` | Justo después de cada `/avatar/change`. |
| `/avatar/profile/change` | `s` | Al cargar el avatar y en cada cambio de perfil. Si no hay perfil activo, se envía `default`. |
| `/avatar/eyeheight` | `f` | Al cargar el avatar y cuando cambia la altura de los ojos. |
| `/avatar/eyeheightmin`, `/avatar/eyeheightmax` | `f` | Al cargar el avatar y al salir de un mundo. Siempre comunican `0.2` y `5`, el intervalo del control deslizante del juego, ya que los mundos no pueden fijar su propio intervalo en la versión actual. |
| `/avatar/eyeheightscalingallowed` | `T`/`F` | En los mismos casos que las anteriores. Siempre vale `true` en la versión actual. |

### Consultas exclusivas de OSCQuery [#oscquery-only]

`/avatar/name` es una cadena de solo lectura que contiene el nombre del avatar actual. El juego nunca la envía en forma de mensaje. Se consulta por OSCQuery, que la actualiza al reconstruir el nodo del avatar. `/avatar/avatarfullfacetracking` también se puede consultar por esa vía.

### Parámetros [#parameters]

El texto posterior a `/avatar/parameters/` debe coincidir exactamente con el nombre del parámetro del Animator, incluidas las barras (`/avatar/parameters/v2/JawOpen` apunta a un parámetro llamado `v2/JawOpen`) y las mayúsculas y minúsculas. El juego busca ese nombre en el Animator del avatar. Si el avatar no lo declara, se descarta el mensaje sin registrar un error, incluso con el registro detallado activado. En ese caso, los valores de coma flotante se entregan de todos modos a los módulos de seguimiento facial, lo que permite usar el seguimiento facial por OSC con avatares que no declaran todas las formas (véase [Seguimiento facial por OSC](/avatars/osc-face-tracking/)). Se rechazan los mensajes con más de un argumento o con un argumento de cadena.

El valor se convierte al tipo declarado por el parámetro.

| Tipo de parámetro | Valor que escribe OSC |
| --- | --- |
| Float | El número tal como se recibe. `T` equivale a `1` y `F` a `0` |
| Int | El número redondeado al entero más próximo |
| Bool | `true` si el valor es igual o superior a `0.5` |
| Trigger | Se activa si el valor es igual o superior a `0.5` y se restablece en caso contrario |

Una escritura por OSC utiliza el mismo mecanismo de escritura de parámetros que el menú de Advanced Avatar Settings, por lo que los menús también se actualizan (véase [Escritura de parámetros](/avatars/parameter-setters/)). La sincronización del cambio con los demás jugadores depende del parámetro.

| Parámetro | Escritura por OSC | Visible para otros jugadores |
| --- | --- | --- |
| Nombre normal en un avatar con Advanced Avatar Settings activo, dentro del presupuesto de sincronización | se aplica | sí |
| Nombre que empieza por `#` | se aplica | no, solo en local |
| Trigger | se aplica | no, los parámetros de este tipo nunca se sincronizan |
| Fuera del presupuesto de sincronización o con Advanced Avatar Settings desactivado | se aplica | no |
| Uno de los parámetros básicos (`GestureLeft`, `Grounded`, etc.) o un parámetro controlado por una curva de animación | se ignora | |

La tabla se basa en [Parámetros del Animator](/avatars/animator-parameters/) y [Sincronización y perfiles de AAS](/avatars/aas-bookkeeping/). Los valores escritos por OSC nunca se guardan automáticamente en un perfil. Al guardar un perfil se almacenan los valores que tienen en ese momento las entradas del menú.

El juego comunica el valor de un parámetro declarado cada vez que cambia mediante el mecanismo de escritura de parámetros del propio juego. Esto incluye parámetros básicos como `GestureLeft` o `MovementY`, cambios en el menú, controladores de parámetros, flujos de parámetros, activaciones de parámetros de tipo Trigger, Lua y las escrituras por OSC, que se devuelven al emisor. Si una escritura solo repite el último valor, no se comunica. Tampoco se comunica ningún valor que se asigne directamente al `Animator` de Unity. Cada parámetro solo se envía cuando su valor difiere del último enviado. Al cambiar de avatar se olvida ese último valor, por lo que el juego vuelve a comunicar los valores del nuevo avatar a medida que se escriben.

## Escalado [#scaling]

`/avatar/eyeheight` solicita una altura de los ojos en metros. Si el número no es finito, se ignora. En caso contrario, se limita al intervalo de `0.01` a `10000` metros. Este intervalo es más amplio que el de `0.2` a `5` metros que permite el control deslizante del juego y que comunican `/avatar/eyeheightmin` y `/avatar/eyeheightmax`. En la versión actual, los mundos no pueden reducir ninguno de los dos intervalos (véase [Intervalo](/avatars/scaling-and-culling/#range)). En [Escalado y ocultación](/avatars/scaling-and-culling/) se explica cómo se convierte la altura en la escala del avatar.

## Seguimiento facial [#face-tracking]

`/tracking/face/v1` acepta un único argumento de tipo bloque binario de exactamente 102 bytes, uno por cada forma de Unified Expressions. Se ignoran los mensajes que no cumplen esos requisitos y solo se utiliza el bloque más reciente de cada fotograma. Los módulos OSC de seguimiento ocular y de la boca leen esos datos. También se pueden recibir valores de coma flotante de seguimiento facial mediante `/avatar/parameters/`.

El juego envía `/avatar/avatarfullfacetracking` con el valor `true` cuando el avatar actual tiene un componente [CVR Face Tracking](/cck/components/cvr-face-tracking), ninguno de sus parámetros sincronizados tiene un nombre que empiece por `v2/` (o contenga `/v2/`) y está en funcionamiento un módulo OSC de seguimiento ocular o de la boca. Una aplicación emisora puede consultar ese indicador para elegir entre el bloque binario y los parámetros individuales. El orden de los bytes del bloque, los nombres de los parámetros y las entradas adicionales con prefijo `v2/` que enumera OSCQuery se recogen en [Seguimiento facial por OSC](/avatars/osc-face-tracking/).

## Direcciones de entrada [#input-addresses]

`/input/<name>` alimenta una fuente de entradas que funciona junto con el teclado y los mandos del jugador. Los nombres se comparan sin distinguir mayúsculas de minúsculas. Cada valor se conserva hasta que se envía otro, de modo que un botón permanece pulsado hasta que se envía `F` o `0`.

### Ejes [#axes]

Un eje admite un valor de coma flotante, un entero o una cadena numérica, limitado al intervalo de `-1` a `1`.

| Nombre | Efecto |
| --- | --- |
| `Horizontal` | Desplazamiento hacia la izquierda (negativo) y hacia la derecha (positivo). |
| `Vertical` | Desplazamiento hacia atrás (negativo) y hacia delante (positivo). También alimenta las entradas de aceleración y frenado. |
| `LookHorizontal` | Giro hacia la izquierda y hacia la derecha. Solo en modo Desktop. |
| `LookVertical` | Mirada hacia abajo y hacia arriba. Solo en modo Desktop. Se ajusta según la sensibilidad del ratón. |
| `MoveHoldFB` | Valor de desplazamiento de rueda, que sirve para alejar y acercar los objetos agarrados. |
| `GripLeftValue`, `GripRightValue` | Agarre analógico, limitado de nuevo al intervalo de `0` a `1`. |

### Botones [#buttons]

Un botón admite `T`/`F`, un entero `0` o `1`, un valor de coma flotante `0` o `1`, o las cadenas `0`, `1`, `true` o `false`. Los demás valores se rechazan. La mayoría de los botones actúan al pulsarlos (al pasar del estado desactivado al activado).

| Nombre | Efecto |
| --- | --- |
| `MoveForward`, `MoveBackward`, `MoveLeft`, `MoveRight` | Desplazamiento mientras se mantiene pulsado el botón, que se suma a los ejes. |
| `LookLeft`, `LookRight`, `ComfortLeft`, `ComfortRight` | Giro mientras se mantiene pulsado. Solo en modo Desktop. |
| `Jump` | Salto mientras se mantiene pulsado. En modo de vuelo también hace ascender al jugador. |
| `Run` | Carrera mientras se mantiene pulsado. |
| `Crouch`, `Prone` | Alternan entre la postura agachada o tumbada y la normal al pulsar el botón correspondiente. En vuelo, `Crouch` también hace descender al jugador mientras se mantiene pulsado. |
| `UseLeft`, `UseRight` | Interacción con la mano correspondiente (gatillo). |
| `GrabLeft`, `GrabRight` | Agarre con la mano correspondiente. `GrabLeft` solo funciona en VR. |
| `DropLeft`, `DropRight` | Fuerzan que se suelte el objeto agarrado. En modo Desktop ambos sueltan el único objeto agarrado. |
| `QuickMenuToggleLeft` | Abre o cierra el menú rápido. |
| `QuickMenuToggleRight` | Abre o cierra el menú principal. |
| `Voice` | Actúa como la tecla de voz. Transmite tanto la pulsación como el estado mantenido, por lo que funciona al pulsar para hablar y en modo alternable. |
| `IndependentHeadTurn` | Giro independiente de la cabeza mientras se mantiene pulsado. Dos pulsaciones rápidas alternan el modo. |
| `Zoom` | Acerca la vista mientras se mantiene pulsado. |
| `Reload` | Vuelve a cargar los menús y el HUD. |
| `ToggleNameplates`, `ToggleHUD` | Muestran u ocultan las etiquetas de nombre o el HUD. |
| `SwitchMode` | Se acepta, pero no tiene efecto en la versión actual del juego. |
| `ToggleFlightMode` | Activa o desactiva el vuelo. |
| `Respawn` | Hace reaparecer al jugador. |
| `ToggleCamera` | Activa o desactiva la cámara portátil. |
| `ToggleSeated` | Activa o desactiva el modo sentado. |
| `PanicButton` | Oculta los avatares de todos los demás jugadores y retira todos los props. Puede ser necesario volver a entrar en la instancia para recuperarlos. |
| `QuitGame` | Cierra el juego. |

### Valores [#values]

Un valor admite un número de coma flotante, un entero o una cadena numérica y solo se aplica cuando difiere del valor enviado anteriormente.

| Nombre | Tipo en OSCQuery | Efecto |
| --- | --- | --- |
| `Emote` | `i` | Reproduce el emote indicado por el número (empieza en `-1`, por lo que el primer `0` también cuenta como cambio). |
| `Toggle` | `i` | Fija el estado seleccionable. |
| `GestureLeft`, `GestureRight` | `f` | Asigna el valor de gesto de la mano correspondiente en la escala descrita en [Gestos de las manos](/avatars/hand-gestures/). |

Los 44 nombres de entrada se enumeran en OSCQuery bajo `/input` como nodos de solo escritura.

## ChatBox [#chatbox]

ChatBox dispone de dos direcciones. Ambas requieren que ChatBox esté activo y que la opción Settings > Audio & Comms > ChatBox > Enable OSC Msgs (`ChatBoxOSCMessagesEnabled`, activada de forma predeterminada) esté habilitada. Los jugadores que desactivan esa opción tampoco ven los mensajes OSC de los demás jugadores, salvo que configuren una excepción por usuario.

| Dirección | Argumentos | Efecto |
| --- | --- | --- |
| `/chatbox/input` | `s` con el mensaje, `T`/`F` para el envío inmediato y, a continuación, los indicadores opcionales `T`/`F` para la notificación sonora (desactivada de forma predeterminada), `T`/`F` para mostrarlo en el globo de ChatBox (activado de forma predeterminada), `T`/`F` para mostrarlo en la ventana de historial (desactivado de forma predeterminada) | Si el envío inmediato es falso, se abre el teclado del jugador con el texto ya introducido. Si es verdadero, se envía el mensaje en ese mismo momento. |
| `/chatbox/typing` | `T`/`F` para el estado de escritura y, opcionalmente, `T`/`F` para la notificación sonora (desactivada de forma predeterminada) | Muestra u oculta el indicador de escritura sobre el jugador. |

Los indicadores deben ser booleanos. Se rechazan los enteros. Si un mensaje de ChatBox tiene un número o tipo de argumentos incorrecto, el juego registra una advertencia que empieza por `Attempted to send a ChatBox Msg`, `Attempted to set the ChatBox isTyping` o `Attempted to set ChatBox typing notify value` e identifica el argumento incorrecto, incluso con el registro detallado desactivado. Los mensajes enviados por esta vía respetan los límites habituales de ChatBox, un máximo de 256 caracteres, 1300 bytes una vez codificados (un carácter ajeno a ASCII ocupa hasta 4 bytes) y 4 mensajes en cualquier período de 10 segundos (los adicionales se descartan sin aviso). Se eliminan los caracteres de control salvo los saltos de línea y las tabulaciones. Los demás jugadores ven los mensajes OSC en un globo verde azulado.

## Ejemplo de herramienta básica [#a-minimal-tool]

Este ejemplo de Python utiliza el paquete `python-osc`. Asigna un parámetro de coma flotante y uno booleano al avatar y envía un mensaje de ChatBox. `HairColor-r` y `HatOn` representan parámetros declarados por el avatar.

```python
from pythonosc.udp_client import SimpleUDPClient

client = SimpleUDPClient("127.0.0.1", 9000)
client.send_message("/avatar/parameters/HairColor-r", 0.5)
client.send_message("/avatar/parameters/HatOn", True)
client.send_message("/chatbox/input", ["Hello from my tool", True])
```

Para leer los valores que comunica el juego, se escucha en el puerto de envío.

```python
from pythonosc.dispatcher import Dispatcher
from pythonosc.osc_server import BlockingOSCUDPServer

dispatcher = Dispatcher()
dispatcher.map("/avatar/parameters/*", lambda address, *args: print(address, args))
BlockingOSCUDPServer(("127.0.0.1", 9001), dispatcher).serve_forever()
```

## Comprobación del funcionamiento [#testing-your-setup]

En el registro del juego (véase su ubicación en [Registros del juego](/logs/)), se pueden buscar las siguientes líneas.

| Línea del registro | Significado |
| --- | --- |
| `Stating OSC Server. Listener Port: 9000, Sender IP: 127.0.0.1, Sender Port: 9001, OSCQuery Service Name: ...` (sic) | El servidor se está iniciando con estos puertos y este nombre de servicio. |
| `OSC Server started successfully` | El servidor está escuchando. |
| `The port 9000 is already in use, we can't start the OSC Server Listener` | Otro programa ocupa el puerto. Hay que cerrarlo o usar `--osc-listener-port=`. |
| `Found OSC Client for the service <name> :) HttpServer: ..., OSCServer: ...` | OSCQuery ha encontrado una aplicación que a partir de ese momento recibe los mensajes salientes. |
| `Ignoring the service <name> because it's another ChilloutVR client` | OSCQuery ha encontrado otro cliente de ChilloutVR y no le envía mensajes. |
| `[Receiving] Found handler and Queued action for <address> with the arguments: ...` | Solo con el registro detallado. Se ha aceptado el mensaje. |
| `[Receiving] Failed to find a valid handler for <address> ...` | Solo con el registro detallado. Dirección, número de argumentos o tipo de argumento incorrectos. |
| `[Sending] Sending OSC message to <address> with the arguments: ...` | Solo con el registro detallado. El juego ha comunicado un valor. |

Aunque el juego acepte una escritura para un parámetro que el avatar no declara, aparece la línea `[Receiving] Found handler` y después no ocurre nada. Si tras aceptar una escritura en un parámetro declarado no aparece una línea `[Sending]` para el mismo parámetro, significa que es de solo lectura (un parámetro básico o controlado por una curva) o que el valor no ha cambiado. Para comprobar qué ven los demás jugadores, se puede observar el avatar desde un segundo cliente. Un segundo cliente en el mismo equipo necesita su propio `--osc-listener-port=`, ya que el primero ocupa el 9000. Con el prefijo de nombre de servicio predeterminado, ese segundo cliente tampoco recibe por OSCQuery los mensajes OSC del primero.
