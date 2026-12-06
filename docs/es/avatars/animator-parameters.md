---
title: "Parámetros del Animator"
description: "Referencia de los parámetros del Animator de un avatar que lee o escribe el juego, con los 25 parámetros básicos, su transmisión a otros jugadores, el prefijo local # y el acceso desde scripts."
tags: [avatars, animator, parameters, runtime]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarDefinitions (Assembly-CSharp.dll)"
sourceHash: "627de9fda7c4"
---

ChilloutVR controla los 25 parámetros básicos del Animator que recoge `AvatarDefinitions.CoreParameter`. Si el controlador del avatar declara uno de ellos con el nombre y el tipo correspondientes, el juego se encarga de escribir su valor. Los scripts, OSC y el menú de AAS no pueden modificar estos parámetros. En los clientes remotos, los valores llegan en el paquete de movimiento o se calculan localmente. Los demás parámetros se sincronizan mediante [Advanced Avatar Settings](/avatars/aas-bookkeeping/).

## Parámetros básicos [#core-parameters]

Los 25 parámetros básicos son de solo lectura para cualquier [mecanismo de escritura de parámetros externo](/avatars/parameter-setters/), ya que el propio juego escribe sus valores mediante las propiedades tipadas de `AvatarAnimatorManager`.

| Nombre | Tipo | Origen del valor en clientes remotos | Notas |
| --- | --- | --- | --- |
| `MovementX` | `float` | paquete de movimiento | Entrada de desplazamiento lateral. Para el jugador local, el juego multiplica la entrada por el multiplicador de carrera y la divide por el multiplicador de carrera del mundo, de modo que el resultado queda por debajo de `1.0` al caminar y alcanza `1.0` al correr. |
| `MovementY` | `float` | paquete de movimiento | Entrada de avance, con el mismo ajuste que la entrada de desplazamiento lateral. |
| `Grounded` | `bool` | indicador de movimiento | Verdadero mientras el jugador está en el suelo, nada, está sentado o tiene el juego en pausa. |
| `Crouching` | `bool` | indicador de movimiento | Estado de agachado. |
| `Prone` | `bool` | indicador de movimiento | Estado de tumbado boca abajo. |
| `Flying` | `bool` | indicador de movimiento | Verdadero si el jugador vuela o utiliza los controles de gravedad cero. |
| `Sitting` | `bool` | indicador de movimiento | Verdadero mientras el jugador ocupa un asiento. |
| `Swimming` | `bool` | indicador de movimiento | Verdadero mientras el controlador usa la animación de natación. |
| `GestureLeft` | `float` | paquete de movimiento | Valor del [gesto de la mano izquierda](/avatars/hand-gestures/). |
| `GestureRight` | `float` | paquete de movimiento | Valor del gesto de la mano derecha. |
| `GestureLeftIdx` | `int` | cálculo local | Resultado de `Mathf.RoundToInt(GestureLeft)`, que se actualiza cada vez que se escribe `GestureLeft`. |
| `GestureRightIdx` | `int` | cálculo local | El mismo cálculo y la misma actualización para la mano derecha. |
| `Toggle` | `int` | paquete de movimiento (byte) | Índice del estado seleccionado, de `0` a `7`. |
| `Emote` | `int` | paquete de movimiento (byte) | Con `0` no se reproduce ningún emote. Los valores de `1` a `8` reproducen de `Emote1` a `Emote8`, respectivamente. En el jugador local, el valor vuelve a `0` al cabo de 0,1 s. |
| `CancelEmote` | `bool` | indicador de movimiento | Se activa cuando hay que detener un emote. En un avatar remoto también se activa cada vez que el jugador se mueve. |
| `AFK` | `bool` | indicador de movimiento | Verdadero si la detección de ausencia en VR está activada y el jugador no lleva puesto el visor, o si activa el modo AFK manualmente. |
| `IsLocal` | `bool` | cálculo local | `true` para el avatar local y `false` para todas las copias remotas. |
| `IsFriend` | `bool` | cálculo local | Indica si hay una relación de amistad entre quien ve el avatar y quien lo lleva. En el avatar local siempre vale `false`. |
| `DistanceTo` | `float` | cálculo local | Distancia en metros entre el jugador local y el avatar, con valor `0` para el avatar local. |
| `VisemeIdx` | `int` | cálculo local | Índice del visema actual, de `0` a `14`, calculado a partir de la sincronización labial del cliente receptor. |
| `VisemeLoudness` | `float` | cálculo local | Intensidad del visema. En la sincronización labial por visemas, se calcula como `1 - peak` mientras el visema es `0` (silencio). Para obtener una curva que aumente al hablar, se invierte ese valor. En los modos de un solo blendshape y de hueso de la mandíbula, se usa el peso sin modificarlo. |
| `VelocityX` | `float` | cálculo local | Velocidad en el eje X del mundo, tomada del controlador para el avatar local y de la raíz sincronizada en red para los avatares remotos. |
| `VelocityY` | `float` | cálculo local | Velocidad en el eje Y del mundo (vertical). |
| `VelocityZ` | `float` | cálculo local | Velocidad en el eje Z del mundo. |
| `IsAnimatorEnabled` | `bool` | cálculo local | Vale `true` al cargar un avatar remoto y `false` mientras el juego lo oculta por quedar fuera de la vista o por criterios de distancia o rango. Como el juego no escribe este parámetro en el avatar local, se recomienda fijar el valor predeterminado en `true`. |

:::note[Próximamente en public-nightly]
Desde la compilación 27075534 (2026-12-02), el juego conserva una copia de cada valor básico. La escribe en el Animator al configurar un avatar, después de aplicar una sustitución de clip para una animación de asiento o de muerte, al cambiar el avatar humanoide de un avatar remoto y cuando un avatar remoto oculto vuelve a mostrarse. En cada caso, el juego sobrescribe los valores predeterminados de los parámetros básicos del controlador. Como la copia se inicializa con `IsAnimatorEnabled` en `true` y `DistanceTo` en `-1`, al configurar el avatar local el juego escribe `IsAnimatorEnabled` en `true` y deja de depender del valor predeterminado que recomienda la tabla.
:::

:::note[Próximamente en public-nightly]
Desde la compilación 27075534 (2026-12-02), el juego mantiene los valores de `GestureLeftIdx` y `GestureRightIdx` aunque el controlador no declare esos parámetros, de modo que `Player.Core` siempre los devuelve en Lua. Para los avatares remotos, la actualización de cada fotograma pasa a calcular `CancelEmote` en el cliente receptor. Lo pone en `true` solo si hay un emote en reproducción, se detecta una entrada de movimiento del jugador y no se está reproduciendo una animación de muerte en combate. En los demás casos lo pone en `false`. Antes se aplicaba el indicador de quien llevaba el avatar. El juego sigue forzando el valor a `true` cuando un avatar remoto oculto vuelve a mostrarse y al comenzar o terminar una animación de muerte, hasta la siguiente actualización normal.
:::

### Cambios en los parámetros básicos [#what-changed]

`Swimming`, `AFK` e `IsAnimatorEnabled` forman ahora parte de los parámetros básicos. En versiones anteriores del juego, `Swimming` y `AFK` admitían escritura y solo tenían efecto local. Ahora son de solo lectura y llegan a los jugadores remotos mediante los indicadores de movimiento. `IsAnimatorEnabled` es un parámetro nuevo.

## Transmisión de los valores básicos a otros jugadores [#how-core-values-reach-other-players]

El paquete de movimiento del jugador incluye `MovementX`, `MovementY`, `GestureLeft` y `GestureRight` como valores de coma flotante, `Emote` y `Toggle` como bytes, y `Grounded`, `Sitting`, `Crouching`, `Flying`, `Prone`, `CancelEmote`, `Swimming` y `AFK` como bits indicadores. En cada fotograma, los clientes remotos escriben esos valores en la copia del avatar que lleva ese jugador.

El cliente receptor calcula `GestureLeftIdx`, `GestureRightIdx`, `IsLocal`, `IsFriend`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness`, `VelocityX/Y/Z` e `IsAnimatorEnabled` a partir de su propio estado.

Durante una animación de muerte en combate, los avatares remotos dejan de aplicar los valores de `Grounded` y `Emote` que llegan en el paquete hasta que termina la animación.

:::note[Próximamente en public-nightly]
Desde la compilación 27075534 (2026-12-02), el paquete de movimiento sigue incluyendo el bit `CancelEmote`, pero los clientes receptores dejan de aplicarlo. Como cada receptor calcula `CancelEmote` en función de si el jugador se mueve y tiene un emote en reproducción, el parámetro pasa a formar parte de los valores de cálculo local.
:::

## Prefijo `#` para parámetros locales [#local-only--prefix]

Un parámetro es local si su nombre empieza por `#`.

```csharp
public static bool IsLocalParameter(string name) => name.StartsWith("#");
```

Ni los parámetros locales ni los de tipo `Trigger` se sincronizan o consumen bits del presupuesto de AAS. El prefijo `#` sirve para el estado de un menú, las opciones de depuración o cualquier otro valor que deba quedarse en el cliente local.

## Sincronización de los demás parámetros con AAS [#everything-else-aas-sync]

Un parámetro que no sea local, básico ni de tipo Trigger y que no esté controlado por una curva de animación puede sincronizarse mediante Advanced Avatar Settings. Para ello, la función debe estar activada en el `CVRAvatar` (`avatarUsesAdvancedSettings`) y el parámetro debe caber en el [presupuesto de 3200 bits de AAS](/avatars/aas-bookkeeping/).

## Acceso desde scripts [#scripting-view]

Los scripts de Lua tienen acceso a parte de estos parámetros a través de `Player.Core`, descrito en [PlayerAPI](/lua/api/player-api#core-parameters). Pueden leer `MovementX`, `MovementY`, `Grounded`, `Crouching`, `Prone`, `Flying`, `Sitting`, `Swimming`, `GestureLeft`, `GestureLeftIdx`, `GestureRight`, `GestureRightIdx`, `Toggle`, `Emote`, `CancelEmote`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness` y `AFK`.

`IsLocal`, `IsFriend`, `IsAnimatorEnabled` y `VelocityX/Y/Z` quedan fuera de `Player.Core`. Si el avatar los declara, los scripts pueden leerlos directamente del avatar con `Avatar.GetParameterAsBool` o `GetParameterAsFloat`.
