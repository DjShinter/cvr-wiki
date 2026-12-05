---
title: "Parámetros del Animator"
description: "Los 25 parámetros básicos del Animator de un avatar en ChilloutVR, cómo llegan a otros jugadores, qué hace el prefijo local # y cómo se consultan desde scripts."
tags: [avatars, animator, parameters, runtime]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarDefinitions (Assembly-CSharp.dll)"
sourceHash: "627de9fda7c4"
---

El juego controla 25 parámetros del Animator de tu avatar, recogidos en `AvatarDefinitions.CoreParameter`. Decláralos con el nombre y el tipo correspondientes para que el juego escriba sus valores. Los scripts, OSC y el menú de AAS no pueden modificarlos. En los clientes de otros jugadores, los valores llegan en tu paquete de movimiento o se calculan localmente. Los demás parámetros se sincronizan mediante [Advanced Avatar Settings](/avatars/aas-bookkeeping/).

## Parámetros básicos

Los 25 parámetros básicos son de solo lectura para cualquier mecanismo de escritura externo (consulta [Escritura de parámetros](/avatars/parameter-setters/)). El propio juego los escribe mediante propiedades tipadas de `AvatarAnimatorManager`.

| Nombre | Tipo | Cómo llega a otros jugadores | Notas |
| --- | --- | --- | --- |
| `MovementX` | `float` | paquete de movimiento | Entrada de desplazamiento lateral. Para el jugador local, se multiplica la entrada por el multiplicador de carrera y se divide por el multiplicador de carrera del mundo. Así, el valor queda por debajo de `1.0` al caminar y llega a `1.0` al correr. |
| `MovementY` | `float` | paquete de movimiento | Entrada de avance. Se escala igual que el desplazamiento lateral. |
| `Grounded` | `bool` | indicador de movimiento | Verdadero mientras el jugador está en el suelo, nada, está sentado o tiene el juego en pausa. |
| `Crouching` | `bool` | indicador de movimiento | Indica si el jugador está agachado. |
| `Prone` | `bool` | indicador de movimiento | Indica si el jugador está tumbado boca abajo. |
| `Flying` | `bool` | indicador de movimiento | Verdadero al volar o al usar los controles de gravedad cero. |
| `Sitting` | `bool` | indicador de movimiento | Verdadero mientras el jugador está en un asiento. |
| `Swimming` | `bool` | indicador de movimiento | Verdadero mientras el controlador usa la animación de nado. |
| `GestureLeft` | `float` | paquete de movimiento | Gesto de la mano izquierda. Consulta [Gestos de las manos](/avatars/hand-gestures/). |
| `GestureRight` | `float` | paquete de movimiento | Gesto de la mano derecha. |
| `GestureLeftIdx` | `int` | cálculo local | `Mathf.RoundToInt(GestureLeft)`. Se escribe cada vez que se escribe `GestureLeft`. |
| `GestureRightIdx` | `int` | cálculo local | Igual para la mano derecha. |
| `Toggle` | `int` | paquete de movimiento (byte) | Estado seleccionado, de `0` a `7`. |
| `Emote` | `int` | paquete de movimiento (byte) | `0` indica que no hay emote. Los valores de `1` a `8` reproducen de `Emote1` a `Emote8`. En el jugador local vuelve a `0` al cabo de 0,1 s. |
| `CancelEmote` | `bool` | indicador de movimiento | Se activa cuando debe detenerse un emote. Los avatares remotos también lo activan cada vez que el jugador se mueve. |
| `AFK` | `bool` | indicador de movimiento | Verdadero si está activada la detección de ausencia en VR y el jugador se quita el visor, o si activa AFK manualmente. |
| `IsLocal` | `bool` | cálculo local | `true` en el avatar local y `false` en todas las copias remotas. |
| `IsFriend` | `bool` | cálculo local | Indica si quien ve el avatar tiene como amigo al jugador que lo lleva. Siempre es `false` en el avatar local. |
| `DistanceTo` | `float` | cálculo local | Distancia en metros del jugador local a este avatar. Vale `0` en el avatar local. |
| `VisemeIdx` | `int` | cálculo local | Visema actual, de `0` a `14`, según la sincronización labial del receptor. |
| `VisemeLoudness` | `float` | cálculo local | Intensidad del visema. En el modo de sincronización labial por visemas, vale `1 - peak` mientras el visema es `0` (silencio). Invierte el valor si quieres una curva que aumente al hablar. En los modos de un solo blendshape o de hueso de la mandíbula, se usa el peso tal cual. |
| `VelocityX` | `float` | cálculo local | Velocidad en el eje X del mundo. En el avatar local se toma del controlador y en los remotos se toma de la raíz sincronizada por red. |
| `VelocityY` | `float` | cálculo local | Velocidad en el eje Y del mundo (vertical). |
| `VelocityZ` | `float` | cálculo local | Velocidad en el eje Z del mundo. |
| `IsAnimatorEnabled` | `bool` | cálculo local | Vale `true` al cargar un avatar remoto y `false` mientras el juego lo oculta por quedar fuera de la vista, por distancia o por rango. El juego no lo escribe en el avatar local, así que pon `true` como valor predeterminado. |

:::note[Coming in public-nightly]
Desde la versión 27075534 (2026-12-02), el juego conserva su propia copia de cada valor básico y la escribe en el Animator al configurar un avatar, al aplicar una sustitución de clip (para animaciones de asiento o de muerte), al cambiar el avatar humanoide de un avatar remoto y cuando un avatar remoto oculto vuelve a estar visible. En esos momentos se sobrescriben los valores predeterminados del controlador para los parámetros básicos. La copia empieza con `IsAnimatorEnabled` en `true` y `DistanceTo` en `-1`. Por eso el juego ahora escribe `IsAnimatorEnabled` como `true` al configurar el avatar local y ya no depende del valor predeterminado que recomienda la tabla.
:::

:::note[Coming in public-nightly]
Desde la versión 27075534 (2026-12-02), el juego mantiene `GestureLeftIdx` y `GestureRightIdx` aunque el controlador no los declare, de modo que `Player.Core` siempre los devuelve en Lua. En los avatares remotos, la actualización de cada fotograma pone `CancelEmote` en `true` solo si se reproduce un emote, el jugador usa los controles de movimiento y no hay una animación de muerte en combate en curso. En los demás casos lo pone en `false`. Antes aplicaba el indicador del jugador que llevaba el avatar. Cuando un avatar remoto oculto vuelve a mostrarse, o cuando una animación de muerte empieza o termina, el juego fuerza el valor a `true` hasta la siguiente actualización normal.
:::

### Qué cambió

`Swimming`, `AFK` e `IsAnimatorEnabled` son ahora parámetros básicos. En versiones anteriores del juego, `Swimming` y `AFK` eran parámetros locales que podías modificar. Ahora son de solo lectura y llegan a los demás jugadores mediante los indicadores de movimiento. `IsAnimatorEnabled` es nuevo.

## Cómo llegan los valores básicos a otros jugadores

Tu paquete de movimiento lleva `MovementX`, `MovementY`, `GestureLeft` y `GestureRight` como valores de tipo float, `Emote` y `Toggle` como bytes, y `Grounded`, `Sitting`, `Crouching`, `Flying`, `Prone`, `CancelEmote`, `Swimming` y `AFK` como bits indicadores. Cada cliente remoto escribe esos valores en su copia de tu avatar en cada fotograma.

Cada receptor calcula los parámetros restantes según su propio estado. Son `GestureLeftIdx`, `GestureRightIdx`, `IsLocal`, `IsFriend`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness`, `VelocityX/Y/Z` e `IsAnimatorEnabled`.

Mientras se reproduce una animación de muerte en combate, los avatares remotos dejan de aplicar los valores de `Grounded` y `Emote` del paquete. Vuelven a aplicarlos cuando acaba la animación.

:::note[Coming in public-nightly]
Desde la versión 27075534 (2026-12-02), tu paquete de movimiento sigue incluyendo el bit `CancelEmote`, aunque los receptores ya no lo aplican. Cada receptor calcula `CancelEmote` en función de si tu emote se está reproduciendo y si te estás moviendo. Por eso pasa a formar parte de los valores que el receptor calcula.
:::

## Prefijo `#` para parámetros locales

Si el nombre de un parámetro empieza por `#`, el parámetro es local.

```csharp
public static bool IsLocalParameter(string name) => name.StartsWith("#");
```

Los parámetros locales y los de tipo `Trigger` nunca se sincronizan ni consumen bits del presupuesto de AAS. Usa un nombre que empiece por `#` para el estado de un menú, las opciones de depuración o cualquier valor que deba quedarse en tu cliente.

## Sincronización de los demás parámetros con AAS

Advanced Avatar Settings sincroniza los parámetros que no son locales, de tipo trigger, básicos ni controlados por una curva de animación. Para ello, activa Advanced Avatar Settings en el `CVRAvatar` (`avatarUsesAdvancedSettings`) y asegúrate de que el parámetro cabe en el presupuesto de 3200 bits. Consulta [Sincronización y perfiles de AAS](/avatars/aas-bookkeeping/) para ver cómo se aplica el límite.

## Consulta desde scripts

Los scripts de Lua pueden leer algunos de estos parámetros mediante `Player.Core` (consulta [PlayerAPI](/lua/api/player-api#core-parameters)). Son `MovementX`, `MovementY`, `Grounded`, `Crouching`, `Prone`, `Flying`, `Sitting`, `Swimming`, `GestureLeft`, `GestureLeftIdx`, `GestureRight`, `GestureRightIdx`, `Toggle`, `Emote`, `CancelEmote`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness` y `AFK`.

`IsLocal`, `IsFriend`, `IsAnimatorEnabled` y `VelocityX/Y/Z` no están disponibles en `Player.Core`. Si el avatar los declara, léelos desde el avatar con `Avatar.GetParameterAsBool` o `GetParameterAsFloat`.
