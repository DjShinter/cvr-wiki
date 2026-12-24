---
title: "Animator Driver (comportamiento de estado)"
description: "Comportamiento de estado que asigna, copia, genera al azar o calcula valores de parámetros del Animator al entrar en un estado o salir de él."
tags: [cck, animator, state-behaviours, parameters]
source: "ABI.CCK.Components.AnimatorDriver (Assembly-CSharp.dll)"
sourceHash: "3bb7542b04a7"
---

El comportamiento de estado Animator Driver ejecuta una lista de tareas de parámetros al entrar en un estado del Animator y otra al salir. Cada tarea escribe un parámetro a partir de una constante, otro parámetro, un número aleatorio o un cálculo sencillo. Sirve para contadores, animaciones de reposo aleatorias, lógica de menús y otras operaciones que deben ejecutarse una vez por cambio de estado.

Animator Driver se añade a un estado del Animator. El componente [CVR Animator Driver](/cck/components/cvr-animator-driver) se añade a un GameObject y copia ranuras animables de coma flotante a otros animators en cada fotograma.

## Campos [#fields]

| Campo | Tipo | Valor predeterminado | Descripción |
| --- | --- | --- | --- |
| `EnterTasks` | `List<AnimatorDriverTask>` | vacío | Tareas que se ejecutan en el orden de la lista en `OnStateEnter`. Aparece como On Enter Tasks. |
| `ExitTasks` | `List<AnimatorDriverTask>` | vacío | Tareas que se ejecutan en el orden de la lista en `OnStateExit`. Aparece como On Exit Tasks. |
| `localOnly` | `bool` | `false` | Omite las tareas en copias remotas del avatar y en props que no haya generado el jugador local. Véase [Reglas de sincronización](#sync-rules). |

El Inspector muestra cada tarea como una fórmula, por ejemplo `Counter = Counter + 1`, e incluye opciones para mover una tarea o todas entre las listas de entrada y salida. El comportamiento no se puede editar en el modo de reproducción.

## Campos de las tareas [#task-fields]

Cada entrada es de tipo `ABI.CCK.Components.AnimatorDriverTask`.

| Campo | Tipo | Valor predeterminado | Descripción |
| --- | --- | --- | --- |
| `targetType` | `ParameterType` | `None` | Tipo del parámetro de destino: `None`, `Float`, `Int`, `Bool` o `Trigger`. El editor obtiene el tipo del controlador al seleccionar el parámetro. |
| `targetName` | `string` | vacío | Nombre del parámetro de destino. |
| `op` | `Operator` | `Set` | Operación, según la tabla siguiente. |
| `aType`, `bType`, `cType` | `SourceType` | `Static` | Origen de cada operando: `Static`, `Parameter` o `Random`. |
| `aValue`, `bValue`, `cValue` | `float` | `0` | Constante para `Static` o mínimo para `Random`. |
| `aMax`, `bMax`, `cMax` | `float` | `1` | Máximo para `Random`. |
| `aParamType`, `bParamType`, `cParamType` | `ParameterType` | `None` | Tipo del parámetro de origen para `Parameter`. |
| `aName`, `bName`, `cName` | `string` | vacío | Nombre del parámetro de origen para `Parameter`. |

Un operando `Random` se obtiene con `Random.Range(min, max)` usando valores de coma flotante. Un operando `Parameter` lee un valor Bool como `1` o `0`, un Int mediante `GetInteger` y un Float mediante `GetFloat`. Un origen de tipo Trigger o `None` devuelve `0`.

## Operadores [#operators]

El comportamiento siempre lee el operando A. Lee B para todos los operadores salvo `Set`, `IPart` y `FPart`, y C solo para `Conditional`. Todos los resultados se mantienen en coma flotante hasta la escritura.

| Operador | Resultado |
| --- | --- |
| `Set` | A |
| `Addition`, `Subtraction`, `Multiplication`, `Division` | `A + B`, `A - B`, `A * B`, `A / B` |
| `Modulo` | A % B (resto en coma flotante de C#, conserva el signo de A) |
| `Power` | A elevado a B |
| `Log` | Logaritmo de A en base B |
| `Equal`, `NotEqual` | `1` o `0`, con comparación mediante `Mathf.Approximately` |
| `LessThan`, `LessEqual`, `MoreThan`, `MoreEqual` | `1` o `0` |
| `IPart` | Mayor entero menor o igual que A |
| `FPart` | A menos el mayor entero menor o igual que A |
| `LogicalAnd`, `LogicalOr` | `1` o `0`, con los valores mayores o iguales que `0.5` tratados como verdaderos |
| `BitwiseAnd`, `BitwiseOr`, `BitwiseXor` | A y B truncados a `int` y luego combinados bit a bit |
| `LeftShift`, `RightShift` | A truncado a `int` y desplazado B bits |
| `RotateLeft`, `RotateRight` | A truncado a `int` y rotado B bits módulo 32 |
| `Conditional` | B si A es igual o superior a `0.5`, C en caso contrario |

En la compilación del juego, dos operadores se escriben `LessThen` y `MoreThen`. Como se guardan por número, la diferencia no afecta al controlador.

Al escribir el resultado, un destino Bool recibe verdadero a partir de `0.5` y un destino Int se redondea mediante `Mathf.RoundToInt`. Un destino Trigger se activa a partir de `0.5` e ignora los resultados inferiores.

## Entrada y salida [#enter-and-exit]

Al entrar en el estado se ejecutan en orden todas las tareas de entrada. Al salir se ejecutan en orden todas las de salida. Cada tarea lee los parámetros al ejecutarse, por lo que puede leer un valor escrito por una tarea anterior de la lista si la escritura se hizo directamente en el Animator. En el modo de reproducción de Unity con el CCK, el comportamiento escribe directamente en el Animator sin aplicar reglas de sincronización.

## Reglas de sincronización [#sync-rules]

El comportamiento identifica el tipo de Animator la primera vez que se ejecuta (véase [Comportamientos de estado](/cck/state-behaviours/)). El tipo determina si se ejecutan las tareas y cómo se escribe el resultado.

| Animator | Condición de ejecución | Escritura |
| --- | --- | --- |
| Animator principal del avatar local | Siempre | `PlayerSetup.ChangeAnimatorParam`, igual que el menú. Los parámetros sincronizados se envían a los demás jugadores y se ignoran los de solo lectura. |
| Animator principal de un avatar remoto | Solo con Local Only desactivado | Se usa el gestor del Animator de la copia remota. El cambio permanece en el cliente que lo realiza. |
| Animator de prop en el cliente que lo generó | Siempre | Si un valor sincronizado de [CVR Spawnable](/cck/components/cvr-spawnable) usa el mismo nombre, se modifica ese valor y se sincroniza. En caso contrario se escribe directamente en el Animator. |
| Animator de prop en los demás clientes | Solo con Local Only desactivado | Se escribe directamente en el Animator y el cambio permanece en ese cliente. |
| Animators de mundos y animators secundarios de avatares | Siempre, sin aplicar Local Only | Se escribe directamente en el Animator en cada cliente. |

Para escribir un parámetro sincronizado conviene activar Local Only. Así el propietario calcula el valor una sola vez, los demás clientes lo reciben por sincronización y se evitan escrituras en conflicto. Si cada cliente debe calcular su valor, como con un parámetro local de avatar con prefijo `#`, Local Only se deja desactivado. Los operandos aleatorios se generan por separado en cada cliente que ejecuta la tarea, de modo que el valor solo coincide entre jugadores si el propietario lo escribe en un parámetro sincronizado.

Los animators secundarios de los avatares cuentan como animators de tipo «otro». El comportamiento se ejecuta en ellos en todos los clientes con independencia de Local Only y nunca pasa por la sincronización de parámetros del avatar.

## Avatares, props y mundos [#avatars-props-and-worlds]

| Contenido | Observaciones |
| --- | --- |
| Avatares | Funciona en el Animator principal con sincronización completa para quien lleva el avatar. [Escritura de parámetros](/avatars/parameter-setters) explica cómo llegan los cambios a los demás jugadores. |
| Props | El jugador que generó el prop controla los valores sincronizados por nombre de parámetro. Los demás solo ejecutan las tareas si Local Only está desactivado y sus escrituras son locales. |
| Mundos | Se ejecuta en todos los clientes. El comportamiento no sincroniza valores por sí mismo, por lo que conviene usar valores que ya coincidan en todos los clientes. |

## Documentación relacionada [#related]

El mismo tipo está disponible en Lua. Véase [Enlaces del CCK](/lua/api/bindings-cck).
