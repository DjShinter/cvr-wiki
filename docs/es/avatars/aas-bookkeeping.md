---
title: "Sincronización y perfiles de AAS"
description: "Qué parámetros del Animator de un avatar se sincronizan mediante Advanced Avatar Settings, cómo consumen el presupuesto de 3200 bits, con qué frecuencia se envían, los nombres que usa el menú, qué se guarda en los perfiles y los mensajes de error de sincronización."
tags: [avatars, animator, aas, sync]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "a160c41863ae"
---

La función Advanced Avatar Settings (AAS) permite que los parámetros personalizados del Animator lleguen a otros jugadores. Solo se sincronizan si está marcada la casilla Advanced Settings de [CVR Avatar](/cck/components/cvr-avatar) (la que aparece en la cabecera de la sección desplegable Advanced Settings). Comparten un presupuesto de 3200 bits, del que cada valor de coma flotante o entero sincronizado ocupa 32 bits y cada grupo de hasta ocho booleanos ocupa 8 bits. Los parámetros que no caben quedan en el cliente local. Las entradas de color y joystick del menú requieren nombres de parámetros con sufijos (`-r`, `-g`, `-b` y `-x`, `-y`, `-z`), y solo se guardan en los perfiles los parámetros asociados a una entrada del menú.

## Requisitos de sincronización [#which-parameters-sync]

Al cargar el avatar, el juego recorre una sola vez los parámetros de su `Animator`, en el orden del controlador. Para incluir un parámetro en la sincronización deben cumplirse todas estas condiciones: la casilla Advanced Settings de CVR Avatar está marcada, el nombre no empieza por `#`, el parámetro no es de tipo Trigger ni es uno de los [parámetros básicos](/avatars/animator-parameters/), ninguna curva de animación lo controla y todavía cabe en el presupuesto.

La presencia de un parámetro en el menú Advanced Settings no influye en la sincronización. Se tienen en cuenta todos los parámetros del controlador que cumplen los requisitos, incluso los que ya no se utilizan y siguen ocupando bits del presupuesto. Si la casilla Advanced Settings está desmarcada, ningún parámetro personalizado del avatar se sincroniza.

## Presupuesto de bits [#bit-budget]

| Tipo de parámetro | Bits que ocupa |
| --- | --- |
| Float | 32 bits |
| Int | 32 bits (se sincroniza todo el intervalo de enteros) |
| Bool | 8 bits para el primer booleano de cada grupo de ocho y `0` para cada uno de los siete restantes |
| Trigger | 0 (siempre local) |

El juego comprueba uno a uno los parámetros en el orden del controlador. Cuando uno supera el límite de 3200 bits al sumarlo al total, se omite y permanece local, pero los parámetros posteriores que ocupen menos pueden caber todavía (por ejemplo, un booleano que entre en un grupo ya iniciado). Conviene reservar algo de margen, pues el juego no avisa si omite un parámetro.

En la sección desplegable Advanced Settings de CVR Avatar, el CCK indica el consumo como `(current, generated) of 3200 Synced Bits used`. La primera cifra corresponde al controlador Animation Overrides actual y la segunda al que generaría el CCK a partir de las entradas del menú. El CCK también cuenta los parámetros que controla una curva de animación y que el juego excluye, por lo que su cifra puede ser algo mayor que el consumo real en el juego.

## Transmisión de los valores a otros jugadores [#how-values-reach-other-players]

Los demás jugadores solo aplican los valores si su copia del avatar tiene los mismos parámetros sincronizados que la del jugador que lo lleva, con los mismos nombres y tipos en el mismo orden. Esto ocurre cuando todos han cargado la misma subida del avatar. Si una copia difiere, normalmente porque el cliente conserva una versión anterior, ignora los valores recibidos, mantiene los predeterminados y registra el segundo mensaje de la sección [Fallos de sincronización](#when-sync-fails).

El cliente envía los valores sincronizados que han cambiado aproximadamente cada cuatro ciclos del servidor (diez veces por segundo a la frecuencia predeterminada de 40, que el servidor puede modificar). Por ello, un valor que cambia y vuelve a su estado anterior entre dos envíos quizá no llegue a ningún otro jugador. Un cliente que acaba de empezar a recibir los valores o que ha perdido una actualización recibe primero el conjunto completo e ignora los cambios hasta tenerlo.

Si el cliente de otro jugador termina de cargar el avatar antes que el cliente de quien lo lleva, mantiene su copia oculta hasta que este último lo haya cargado o hasta recibir la primera pose y los primeros valores. Los componentes y scripts del avatar ejecutan `Awake` y `OnEnable` antes de que se apliquen dichos valores, por lo que en esos eventos leen los valores predeterminados del controlador. Antes de 2026.4.0, el cliente receptor activaba el avatar y después volvía a ocultarlo durante la espera.

Mientras tanto, el otro jugador ve el [Lookalike](/avatars/lookalikes) o la figura de sustitución, con el mensaje Waiting for wearer debajo de la etiqueta de nombre. Una copia en espera ya no retrasa la carga de otros avatares en ese cliente. Si el cliente de quien lleva el avatar comunica un fallo de carga (por ejemplo, porque un script no termina de configurarse o porque los filtros del propio jugador lo bloquean en su cliente), los demás jugadores interrumpen la carga y muestran el avatar como fallido: la figura de sustitución en forma de holograma rojo y el texto Failed to load bajo la etiqueta de nombre. Cuando el cliente de quien lo lleva comunica más tarde que ha cargado el avatar, los demás vuelven a cargarlo. Durante la descarga, el cliente comunica el progreso al menos cada 20 segundos mientras siga avanzando, de modo que una descarga lenta ya no parece haber fallado para los demás jugadores.

## Entradas de Advanced Settings y nombres de parámetros [#advanced-settings-entries-and-parameter-names]

El juego lee todas las entradas de Advanced Settings y registra los nombres de los parámetros del Animator que controla cada una según el nombre de parámetro de la entrada:

| Tipo de entrada | Parámetros del Animator |
| --- | --- |
| Color | `<name>-r`, `<name>-g`, `<name>-b` |
| Joystick 3D, Input Vector 3 | `<name>-x`, `<name>-y`, `<name>-z` |
| Joystick 2D, Input Vector 2 | `<name>-x`, `<name>-y` |
| Resto de tipos (Toggle, Dropdown, Slider, Input Single) | `<name>` |

Por tanto, un selector de color llamado `HairColor` requiere que el controlador tenga los parámetros de coma flotante `HairColor-r`, `HairColor-g` y `HairColor-b`. Un solo parámetro llamado `HairColor` no recibe ningún valor del selector. Para poder guardar un parámetro en un perfil, es necesario que una entrada del menú haga referencia a su nombre.

## Perfiles [#profiles]

Un perfil conserva el valor que tenga en el momento de guardarlo cada parámetro asociado a una entrada del menú, siempre que no sea básico ni esté controlado por una curva de animación. Un parámetro que solo se modifica mediante activadores, controladores de parámetros, flujos de parámetros u OSC se sincroniza si cabe en el presupuesto, pero nunca se guarda en un perfil.

Al cargar el avatar, el juego aplica primero los valores predeterminados de las entradas del menú y después carga el último perfil que el jugador seleccionó para ese avatar, si existe. La carga de un perfil, desde el menú o mediante OSC `/avatar/profile/change`, escribe cada valor guardado con el mismo mecanismo de escritura del menú, por lo que se sincroniza igual que un cambio realizado desde el menú. Solo el avatar local recibe los valores predeterminados y los perfiles de esta manera. Las copias de los demás jugadores reciben los valores mediante la sincronización.

El juego guarda los perfiles de cada avatar en un archivo, `<avatar id>.advavtr`, dentro de la carpeta `AvatarsAdvancedSettingsProfiles` de la carpeta de datos del juego (la que contiene `Player.log`, descrita en [Registros del juego](/logs/)). Para restablecer los valores predeterminados de un avatar y dejarlo sin perfiles guardados, basta con eliminar ese archivo. Cada perfil guarda los nombres de los parámetros, por lo que, si se cambia el nombre de un parámetro, los perfiles antiguos dejan de asignarle su valor.

## Fallos de sincronización [#when-sync-fails]

Estos mensajes del registro del juego indican que se ha producido un fallo:

| Mensaje del registro | Significado |
| --- | --- |
| `Could not lay out the synced parameters of <avatar>, none of them will sync: <reason>` | El cliente de quien lleva el avatar no pudo establecer la distribución de los parámetros. No se sincroniza ningún parámetro personalizado de este avatar. |
| `Ignoring <player>'s avatar settings, their copy of the avatar has different parameters from ours` | La copia del avatar del cliente receptor tiene un conjunto distinto de parámetros sincronizados, normalmente porque ambos clientes han cargado versiones diferentes del avatar. Esa copia conserva sus valores predeterminados. |

Para comprobar la sincronización, se cambia una entrada del menú en un cliente y se observa el avatar desde otro cliente en la misma instancia. Los parámetros que cambian en la pantalla del primer cliente pero no en el segundo son locales. Conviene comprobar el prefijo `#`, el tipo, el presupuesto y la casilla Advanced Settings de CVR Avatar. La prueba debe hacerse con el avatar subido. Cuando se lleva un avatar de Build & Test, los demás jugadores lo ven con el estado Incompatible (se muestra la figura de sustitución) y el juego no envía ninguno de los valores de sus parámetros (véase [Pruebas de builds locales](/cck/testing-and-performance#testing-local-builds)).
