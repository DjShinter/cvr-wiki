---
title: "Animator Driver (comportamiento de estado)"
description: "Comportamiento de estado que asigna, copia, genera de forma aleatoria o calcula valores de parámetros del Animator al entrar en un estado o salir de él."
tags: [cck, animator, state-behaviours, parameters]
source: "ABI.CCK.Components.AnimatorDriver (Assembly-CSharp.dll)"
sourceHash: "14a0dc2a71a2"
---

El comportamiento de estado Animator Driver ejecuta una lista de tareas sobre parámetros al entrar en el estado del Animator al que pertenece y otra al salir. Cada tarea escribe un parámetro cuyo valor procede de una constante, otro parámetro, un número aleatorio o un cálculo sencillo. Se usa para contadores, animaciones de reposo aleatorias, lógica de menús y otras operaciones que deben ejecutarse una vez por cambio de estado.

Este comportamiento se configura en un estado del Animator. El componente [CVR Animator Driver](/cck/components/cvr-animator-driver), en cambio, se añade a un GameObject y copia valores animados de ranuras de coma flotante a otros componentes Animator en cada fotograma.

## Campos [#fields]

| Nombre | Tipo | Valor predeterminado | Descripción |
| --- | --- | --- | --- |
| `EnterTasks` | `List<AnimatorDriverTask>` | vacío | Tareas que se ejecutan, en el orden de la lista, al entrar en el estado. El campo se muestra como On Enter Tasks. |
| `ExitTasks` | `List<AnimatorDriverTask>` | vacío | Tareas que se ejecutan, en el orden de la lista, al salir del estado. El campo se muestra como On Exit Tasks. |
| `localOnly` | `bool` | `false` | Omite las tareas en las copias remotas de un avatar y en los props que hayan generado otros jugadores. Véase [Reglas de sincronización](#sync-rules). |

El Inspector representa cada tarea mediante una fórmula, por ejemplo `Counter = Counter + 1`, e incluye opciones de menú para trasladar una tarea o todas de la lista de entrada a la de salida y viceversa. El comportamiento no se puede modificar en el modo de reproducción.

## Campos de las tareas [#task-fields]

Cada entrada de las dos listas dispone de los siguientes campos.

| Nombre | Tipo | Valor predeterminado | Descripción |
| --- | --- | --- | --- |
| `targetType` | `ParameterType` | `None` | Tipo de parámetro de destino: `None`, `Float`, `Int`, `Bool` o `Trigger`. Al seleccionar el parámetro, el editor obtiene el tipo del controlador. |
| `targetName` | `string` | vacío | Nombre del parámetro en el que se escribe. |
| `op` | `Operator` | `Set` | Operación, según la tabla siguiente. |
| `aType`, `bType`, `cType` | `SourceType` | `Static` | Origen de cada operando: `Static`, `Parameter` o `Random`. |
| `aValue`, `bValue`, `cValue` | `float` | `0` | Constante para `Static` o valor mínimo para `Random`. |
| `aMax`, `bMax`, `cMax` | `float` | `1` | Valor máximo para `Random`. |
| `aParamType`, `bParamType`, `cParamType` | `ParameterType` | `None` | Tipo del parámetro de origen para `Parameter`. |
| `aName`, `bName`, `cName` | `string` | vacío | Nombre del parámetro de origen para `Parameter`. |

Un operando `Random` se calcula mediante `Random.Range(min, max)` con números de coma flotante. Un operando `Parameter` lee un Bool como `1` o `0`, un Int con `GetInteger` y un Float con `GetFloat`. Si el origen es de tipo Trigger o `None`, lee `0`.

## Operadores [#operators]

El comportamiento siempre lee el operando A. Lee B para todos los operadores excepto `Set`, `IPart` y `FPart`, y C únicamente para `Conditional`. El resultado de cada operación se mantiene en coma flotante hasta que se escribe en el parámetro de destino.

| Operador | Resultado |
| --- | --- |
| `Set` | A |
| `Addition`, `Subtraction`, `Multiplication`, `Division` | `A + B`, `A - B`, `A * B`, `A / B` |
| `Modulo` | A % B (resto de la división en coma flotante de C#, que conserva el signo de A) |
| `Power` | A elevado a B |
| `Log` | Logaritmo de A en base B |
| `Equal`, `NotEqual` | `1` o `0`, según la comparación con `Mathf.Approximately` |
| `LessThan`, `LessEqual`, `MoreThan`, `MoreEqual` | `1` o `0` |
| `IPart` | Mayor entero menor o igual que A |
| `FPart` | A menos el mayor entero menor o igual que A |
| `LogicalAnd`, `LogicalOr` | `1` o `0`, considerando verdaderos los valores iguales o superiores a `0.5` |
| `BitwiseAnd`, `BitwiseOr`, `BitwiseXor` | A y B truncados a `int` y combinados bit a bit |
| `LeftShift`, `RightShift` | A truncado a `int` y desplazado B bits |
| `RotateLeft`, `RotateRight` | A truncado a `int` y rotado B bits módulo 32 |
| `Conditional` | B si A es igual o superior a `0.5`, C en caso contrario |

En la versión compilada del juego, dos de los operadores aparecen escritos como `LessThen` y `MoreThen`. Los operadores se almacenan por número, de modo que esta diferencia no afecta al controlador del Animator.

Al escribir el resultado, un parámetro Bool pasa a verdadero a partir de `0.5`, un Int se redondea al entero más próximo (en caso de equidistancia, como con `2.5`, se elige el entero par) y un Trigger se activa si el resultado es igual o superior a `0.5`. Un resultado inferior no tiene efecto en los componentes Animator de props y mundos ni en los secundarios de avatares. En el Animator principal de un avatar (el local o la copia de otro jugador), restablece el Trigger, lo que permite cancelar una activación pendiente que aún no se ha usado en una transición.

## Entrada y salida [#enter-and-exit]

Al entrar en el estado se ejecutan todas las tareas de entrada en orden. Después no se ejecuta ninguna hasta salir del estado, momento en que se realizan en orden todas las tareas de salida. Cada tarea lee los parámetros en el momento de ejecutarse, por lo que una tarea puede leer el resultado que haya escrito otra anterior de la misma lista, siempre que la escritura se haya hecho directamente en el Animator. En el modo de reproducción de Unity con el CCK, el comportamiento escribe directamente en el Animator sin aplicar reglas de sincronización.

## Reglas de sincronización [#sync-rules]

La primera vez que se ejecuta, el comportamiento determina en qué tipo de Animator se encuentra (véase [Comportamientos de estado](/cck/state-behaviours/)). De ese tipo dependen tanto la ejecución de las tareas como la escritura del resultado.

| Animator | Condición de ejecución | Escritura |
| --- | --- | --- |
| Animator principal del avatar local | Siempre | Del mismo modo que el menú Advanced Settings. Los parámetros sincronizados se envían a los demás jugadores como de costumbre y se ignoran los parámetros de solo lectura (véase [Escritura de parámetros](/avatars/parameter-setters)). |
| Animator principal del avatar de otro jugador | Solo con Local Only desactivado | Únicamente en la copia local del avatar remoto. El cambio permanece en el cliente que lo efectúa. |
| Animator de un prop en el cliente de quien lo generó | Siempre | Si un valor sincronizado del [CVR Spawnable](/cck/components/cvr-spawnable) usa ese nombre de parámetro, se asigna el valor sincronizado y se envía a los demás jugadores. En caso contrario se escribe directamente en el Animator. |
| Animator de un prop en los demás clientes | Solo con Local Only desactivado | Directamente en el Animator. El cambio permanece en ese cliente. |
| Componentes Animator de mundos y secundarios de avatares | Siempre, se ignora Local Only | Directamente en el Animator, en todos los clientes. |

En la práctica, conviene activar Local Only cuando el comportamiento escribe un parámetro sincronizado. El propietario calcula el valor una sola vez y los demás clientes lo reciben por sincronización, con lo que se evitan cambios en conflicto entre clientes. Local Only se deja desactivado cuando cada cliente debe calcular su propio valor, por ejemplo, para un parámetro local de avatar con prefijo `#`. Los operandos aleatorios se generan de forma independiente en cada cliente que ejecuta la tarea, por lo que un valor aleatorio solo coincide entre jugadores si el propietario lo genera y lo escribe en un parámetro sincronizado.

Los componentes Animator secundarios de los avatares se consideran de tipo «otro». El comportamiento se ejecuta en ellos en todos los clientes, con independencia de Local Only, y nunca utiliza la sincronización de parámetros del avatar.

## Avatares, props y mundos [#avatars-props-and-worlds]

| Contenido | Observaciones |
| --- | --- |
| Avatares | Funciona en el Animator principal con sincronización completa para quien lleva el avatar. [Escritura de parámetros](/avatars/parameter-setters) explica cómo se transmiten los cambios a los demás jugadores. |
| Props | Quien genera el prop controla los valores sincronizados por nombre de parámetro. Los demás jugadores solo ejecutan las tareas con Local Only desactivado y sus cambios se quedan en el cliente local. |
| Mundos | Se ejecuta en todos los clientes. El comportamiento por sí solo no sincroniza nada, por lo que se deben usar valores que ya coincidan en todos los clientes. |

## Documentación relacionada [#related]

El mismo tipo está disponible desde Lua. Véase [Enlaces del CCK](/lua/api/bindings-cck).
