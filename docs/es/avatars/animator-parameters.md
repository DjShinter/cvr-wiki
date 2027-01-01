---
title: "Parámetros del Animator"
description: "Todos los parámetros del Animator de avatar que lee o escribe ChilloutVR: 25 básicos, envío a otros jugadores, prefijo local # y scripts."
tags: [avatars, animator, parameters, runtime]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarDefinitions (Assembly-CSharp.dll)"
sourceHash: "804767c9132e"
---

El juego controla 25 parámetros del Animator del avatar. Basta con declarar un parámetro con el nombre correspondiente en el controlador para que el juego escriba su valor. Los scripts, OSC y el menú Advanced Settings no pueden modificarlos. En los clientes de otros jugadores, los valores proceden de los datos de movimiento o del cálculo que realiza cada cliente. Los demás parámetros se sincronizan mediante [Advanced Avatar Settings](/avatars/aas-bookkeeping/).

## Parámetros básicos [#core-parameters]

Los 25 parámetros básicos son de solo lectura para todos los demás [mecanismos de escritura de parámetros](/avatars/parameter-setters/). La columna Tipo indica la clase de valor que escribe el juego. También se puede declarar un parámetro básico con otro tipo, pues el juego convierte el valor como en cualquier otra escritura. Para un Int, redondea el valor, para un Bool, asigna `true` a partir de `0.5`, y para un Trigger, lo activa a partir de `0.5` y lo restablece por debajo de ese umbral. El controlador predeterminado del CCK, `AvatarAnimator`, declara `Emote` y `Toggle` como Float y `CancelEmote` como Trigger.

| Nombre | Tipo | Origen del valor en clientes remotos | Notas |
| --- | --- | --- | --- |
| `MovementX` | `float` | datos de movimiento | Entrada de desplazamiento lateral. En el jugador local se multiplica la entrada por el multiplicador de carrera y se divide por el multiplicador de carrera del mundo. Así, al caminar queda por debajo de `1.0` y al correr alcanza `1.0`. |
| `MovementY` | `float` | datos de movimiento | Entrada de avance, con el mismo ajuste de escala. |
| `Grounded` | `bool` | indicador de movimiento | Verdadero mientras el jugador tiene contacto con el suelo, nada, está sentado o está en pausa. |
| `Crouching` | `bool` | indicador de movimiento | Estado de agachado. |
| `Prone` | `bool` | indicador de movimiento | Estado de tumbado boca abajo. |
| `Flying` | `bool` | indicador de movimiento | Verdadero durante el vuelo o el uso de los controles de gravedad cero. |
| `Sitting` | `bool` | indicador de movimiento | Verdadero mientras el jugador ocupa un asiento. |
| `Swimming` | `bool` | indicador de movimiento | Verdadero mientras el controlador usa la animación de natación. |
| `GestureLeft` | `float` | datos de movimiento | Gesto de la mano izquierda, descrito en [Gestos de las manos](/avatars/hand-gestures/). |
| `GestureRight` | `float` | datos de movimiento | Gesto de la mano derecha. |
| `GestureLeftIdx` | `int` | cálculo local | Valor de `GestureLeft` redondeado al entero más cercano. Se escribe cada vez que se escribe `GestureLeft`. |
| `GestureRightIdx` | `int` | cálculo local | Equivalente para la mano derecha. |
| `Toggle` | `int` | datos de movimiento (byte) | Estado seleccionado, de `0` a `7`. |
| `Emote` | `int` | datos de movimiento (byte) | `0` indica que no hay ningún emote. Los valores de `1` a `8` reproducen respectivamente de `Emote1` a `Emote8`. En el jugador local vuelve a `0` después de 0,1 s. |
| `CancelEmote` | `bool` | cálculo local | Se activa cuando debe detenerse un emote. Las copias remotas lo calculan en cada fotograma, como se explica más adelante. |
| `AFK` | `bool` | indicador de movimiento | Verdadero cuando está activada la detección de ausencia en VR y el jugador se quita el visor o cuando activa manualmente el modo AFK. |
| `IsLocal` | `bool` | cálculo local | `true` en el avatar local y `false` en cualquier copia remota. |
| `IsFriend` | `bool` | cálculo local | Indica si quien ve el avatar es amigo de quien lo lleva. Siempre vale `false` en el avatar local. |
| `DistanceTo` | `float` | cálculo local | Distancia en metros entre el jugador local y este avatar. Vale `0` en el avatar local. |
| `VisemeIdx` | `int` | cálculo local | Visema actual, de `0` a `14`, según la sincronización labial del propio cliente receptor. |
| `VisemeLoudness` | `float` | cálculo local | Intensidad del visema. En el modo de sincronización labial por visemas vale `1 - peak` mientras el visema es `0` (silencio), por lo que se invierte el valor para obtener una curva que aumente al hablar. En los modos de un solo blendshape y de hueso de la mandíbula se usa el peso sin modificar. |
| `VelocityX` | `float` | cálculo local | Velocidad en el eje X del espacio del mundo: la del controlador en el avatar local y la de la raíz sincronizada en red en los avatares remotos. |
| `VelocityY` | `float` | cálculo local | Velocidad en el eje Y (vertical) del espacio del mundo. |
| `VelocityZ` | `float` | cálculo local | Velocidad en el eje Z del espacio del mundo. |
| `IsAnimatorEnabled` | `bool` | cálculo local | `true` desde que se configura el avatar. En los avatares remotos vale `false` mientras el juego los oculta por estar fuera de la vista, por distancia o por posición en la clasificación. |

No conviene depender de los valores predeterminados de los parámetros básicos del controlador. El juego los sobrescribe con sus propios valores al configurar el avatar, después de asignar una animación de asiento o muerte a una [ranura de sustitución](/avatars/override-slots-and-layers/), cuando el ajuste Dehumanize Remote Avatars de otro jugador elimina o restaura el rig humanoide del avatar y cuando vuelve a mostrarse un avatar remoto oculto. Durante la configuración, `IsAnimatorEnabled` vale `true` en todos los avatares, incluido el local, y `DistanceTo` vale `-1` hasta que se actualiza por primera vez. En Lua, `Player.Core` devuelve `GestureLeftIdx` y `GestureRightIdx` aunque el controlador no los declare.

### Cambios en los parámetros básicos [#what-changed]

`Swimming`, `AFK` e `IsAnimatorEnabled` forman ahora parte del conjunto de parámetros básicos. En versiones anteriores, `Swimming` y `AFK` se podían modificar y solo tenían efecto local. Ahora son de solo lectura y llegan a los jugadores remotos mediante los indicadores de movimiento. `IsAnimatorEnabled` es nuevo.

El CCK 4.0.4 excluye `IsAnimatorEnabled` del presupuesto de sincronización de Advanced Avatar Settings.

## Transmisión de los valores básicos a otros jugadores [#how-core-values-reach-other-players]

Los datos de movimiento de un jugador incluyen `MovementX`, `MovementY`, `GestureLeft` y `GestureRight` como valores de coma flotante, `Emote` y `Toggle` como bytes, y `Grounded`, `Sitting`, `Crouching`, `Flying`, `Prone`, `Swimming` y `AFK` como bits indicadores. En cada fotograma, todos los clientes remotos escriben esos valores en su copia del avatar del jugador. Los clientes receptores calculan `CancelEmote` por su cuenta, como se explica más adelante, sin aplicar el valor procedente del jugador.

Hay una excepción durante las animaciones de muerte en combate. Las copias remotas dejan de aplicar `Grounded` y `Emote` de los datos de movimiento del jugador hasta que termina la animación.

Cada cliente receptor calcula los demás parámetros a partir de su propio estado: `GestureLeftIdx`, `GestureRightIdx`, `CancelEmote`, `IsLocal`, `IsFriend`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness`, `VelocityX/Y/Z` e `IsAnimatorEnabled`.

En el avatar local, `CancelEmote` vale `true` mientras se reproduce un emote y hay entrada de movimiento del jugador. En los avatares remotos, `CancelEmote` se actualiza a `true` en cada fotograma solo si se cumplen ambas condiciones y no se está reproduciendo una animación de muerte en combate. En los demás casos se asigna `false`. El juego también fuerza el valor a `true` cuando vuelve a mostrar un avatar remoto oculto y al principio y al final de una animación de muerte, hasta la siguiente actualización normal. Antes de 2026.4.0, los clientes receptores aplicaban el valor de `CancelEmote` de los datos de movimiento de quien llevaba el avatar.

## Prefijo `#` para parámetros locales [#local-only--prefix]

Todo parámetro cuyo nombre empiece por `#` es local. Los parámetros locales y los de tipo `Trigger` nunca se sincronizan ni ocupan espacio del presupuesto de AAS. El prefijo `#` sirve para nombrar los parámetros de estado de un menú, las opciones de depuración o cualquier valor que deba permanecer en el cliente local.

## Sincronización de los demás parámetros con AAS [#everything-else-aas-sync]

Un parámetro se sincroniza mediante Advanced Avatar Settings si no es local, básico ni de tipo Trigger y ninguna curva de animación lo controla. Además, la casilla Advanced Settings de [CVR Avatar](/cck/components/cvr-avatar) debe estar marcada y el parámetro debe caber en el presupuesto de 3200 bits. Los detalles se explican en [Sincronización y perfiles de AAS](/avatars/aas-bookkeeping/).

## Acceso desde scripts [#scripting-view]

Los scripts de Lua pueden leer parte de estos parámetros mediante `Player.Core` (véase [PlayerAPI](/lua/api/player-api#core-parameters)): `MovementX`, `MovementY`, `Grounded`, `Crouching`, `Prone`, `Flying`, `Sitting`, `Swimming`, `GestureLeft`, `GestureLeftIdx`, `GestureRight`, `GestureRightIdx`, `Toggle`, `Emote`, `CancelEmote`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness` y `AFK`.

`IsLocal`, `IsFriend`, `IsAnimatorEnabled` y `VelocityX/Y/Z` no están disponibles en `Player.Core`. Si el avatar los declara, se pueden leer desde el avatar con `Avatar.GetParameterAsBool` o `GetParameterAsFloat`.

Los scripts de WASM de mundos y props pueden leer los parámetros básicos de cualquier jugador en el `Animator` de la raíz de su avatar, aunque no pueden modificarlos. Se obtiene el avatar mediante `GetWornAvatar()` en un `CVR.Player` y su raíz mediante `GetRootObject()`. Después se llama a `GetComponent<Animator>()` y a `GetFloat`, `GetBool` o `GetInteger`. Hay que comprobar en cada paso si el resultado es `null`, porque es posible que el avatar del jugador no esté cargado en ese cliente. Puede seguir cargándose, estar bloqueado o filtrado, mostrarse obligatoriamente como Lookalike o haberse descargado de la memoria tras permanecer oculto durante un tiempo. Un jugador oculto solo por distancia o por el ajuste Max Shown Avatar Limit del espectador se representa como un [Lookalike](/avatars/lookalikes), pero `GetWornAvatar()` sigue devolviendo su avatar hasta que el juego lo descarga de la memoria (Unload Hidden Avatars After, 60 segundos de manera predeterminada). Si el jugador está oculto por Cull Avatars by View, el método sigue devolviendo el avatar, pues la ocultación por campo de visión nunca lo descarga de la memoria. En ambos casos la raíz queda inactiva y los parámetros básicos dejan de actualizarse hasta que se vuelve a mostrar el avatar (véase [Escalado y ocultación](/avatars/scaling-and-culling#what-happens-when-an-avatar-is-culled)). Conviene volver a obtener el Animator en cada consulta, ya que se sustituye cuando el jugador cambia de avatar o se vuelve a cargar un avatar oculto. Al leer un parámetro que el controlador no declara, se obtiene `0`. Los métodos de escritura lanzan una excepción porque el avatar es contenido externo al script (`... requires Self scope, the target object is ExternalContent.`). En un script de avatar, tanto `GetComponent` como los métodos de lectura también lanzan excepciones, al igual que todas las llamadas con comprobación de acceso (véase [Escritura de parámetros](/avatars/parameter-setters/#wasm-scripts)).

Este script de mundo o prop escribe un mensaje en el registro en cada fotograma mientras el jugador local señala con la mano izquierda y `Grounded` es verdadero:

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class GestureReader : WasmBehaviour
{
    void Update()
    {
        Player local = LocalPlayer.PlayerObject;
        if (local == null) return;
        CVR.Avatar avatar = local.GetWornAvatar();
        if (avatar == null) return;
        GameObject root = avatar.GetRootObject();
        if (root == null) return;
        Animator animator = root.GetComponent<Animator>();
        if (animator == null) return;

        int left = Mathf.RoundToInt(animator.GetFloat("GestureLeft"));
        if (left == 4 && animator.GetBool("Grounded"))
        {
            Debug.Log("Pointing with the left hand");
        }
    }
}
```

Para observar los valores durante las pruebas, se puede usar un monitor OSC en el puerto de envío del juego. El juego comunica por OSC todos los parámetros declarados cuando cambia su valor, incluidos los básicos (véase [OSC](/avatars/osc/)).
