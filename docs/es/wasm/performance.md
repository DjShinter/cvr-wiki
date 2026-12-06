---
title: Rendimiento
description: "Cómo acelerar los scripts de WASM de CVR al reducir las llamadas al anfitrión, reutilizar los datos leídos y evitar las asignaciones de memoria por fotograma."
tags: [wasm, performance]
sourceHash: "bca39a300405"
---

En los scripts de WASM de CVR, el mayor costo suele estar en las llamadas entre el módulo y el anfitrión, ya que los enlaces de la API convierten y transfieren los datos de cada llamada a Unity o CVR. Los cálculos con `Mathf` y `Vector3` y las consultas LINQ sobre colecciones del módulo tienen un costo mucho menor porque se ejecutan dentro del propio módulo. Para mejorar el rendimiento, conviene reutilizar los datos ya leídos, recurrir a las API con operaciones agrupadas cuando estén disponibles y evitar reservar memoria en el código que se ejecuta en cada fotograma.

## Costo de la interoperabilidad [#the-interop-cost-model]

Las llamadas del script a Unity o CVR siguen, a grandes rasgos, esta secuencia.

```text
1. Guest C# calls a method on a shimmed type (e.g. Transform.position)
2. The shim marshals args into guest linear memory and invokes an imported host function
3. Host delegate runs, reads args from guest memory
4. Host calls WasmAccessManager.CheckAccess (owner and scope check)
5. Host calls the real UnityEngine/CVR method
6. Host writes result back into guest memory
7. Guest reads the result

   VM -> CVR Links -> Unity -> CVR Links -> VM
```

El costo íntegro de cada ida y vuelta al anfitrión se descuenta del presupuesto de cómputo de la VM. En props y avatares, los límites son de 50 ms por llamada y 50 ms por segundo. En mundos, son de 200 ms por llamada y 200 ms por segundo. Si un script consume la reserva de tiempo de cómputo más rápido de lo que se repone, termina por agotarla y el tiempo disponible por llamada queda reducido al mínimo de 2 ms o 10 ms, según el tipo de contenido. Ambos límites se detallan en [Límites](limits.md#compute-budget).

## Reutilización de los datos ya leídos [#cache-what-you-fetched]

Cada lectura de una propiedad del anfitrión implica una ida y vuelta entre este y el módulo. Si el script necesita el valor varias veces, puede leerlo una sola vez y guardarlo en una variable local para reutilizarlo.

### Lectura repetida [#bad]

```csharp
void Update()
{
    // Four host calls for what is the same transform.
    target.position = Camera.current.transform.position;
    target.rotation = Camera.current.transform.rotation;
}
```

### Una sola lectura [#good]

```csharp
void Update()
{
    Transform cam = Camera.current.transform;        // 1 host call to resolve Camera.current
    target.SetPositionAndRotation(cam.position, cam.rotation);  // 1 batched write (see below)
}
```

Conviene conservar cada dato durante todo el tiempo en que siga siendo útil.

| Momento | Datos que conviene guardar |
|-------|---------------|
| Una vez, en Start | Referencias a los componentes propios del script (`Rigidbody`, `Animator`, `TextMeshProUGUI`), el `transform` de su raíz y la posición inicial. |
| Una vez por evento | Referencias que solo se necesitan mientras se ejecuta el manejador de ese evento, como el `gameObject` del colisionador o la referencia al avatar de un jugador. |
| Fuera de Update | Los resultados de búsquedas como `GameObject.Find`, para evitar repetirlas en cada fotograma. |

## API con operaciones agrupadas [#use-batched-apis]

Una llamada agrupada transfiere todos los datos de una vez y cuesta menos que enviar cada valor por separado, ya que cada llamada vuelve a cruzar el límite entre el módulo y el anfitrión.

| Operaciones por separado | Operaciones agrupadas |
| --- | --- |
| `transform.position = p; transform.rotation = r;` | `transform.SetPositionAndRotation(p, r);` |
| Llamadas sucesivas a `Material.SetFloat` / `SetColor` / `SetVector` | Preparación de un solo `MaterialPropertyBlock` y aplicación mediante una única llamada a `Renderer.SetPropertyBlock`. |
| Lecturas o escrituras individuales de los elementos de un arreglo grande | Una única llamada a `ReadBlock` / `WriteBlock` con un `Span<T>`. |
| `a.position.x`, `a.position.y`, `a.position.z` | Una sola lectura de `a.position`, cuyo valor se guarda en una variable local de tipo `Vector3`. |

La [Referencia de la API](/wasm/api/) permite comprobar si hay una operación agrupada antes de recurrir a las propiedades que exponen un solo valor.

## Procesamiento dentro del módulo [#push-computation-into-the-guest]

Las operaciones de C# puro, como los cálculos, la manipulación de cadenas, la ordenación, el análisis de datos y las consultas LINQ sobre colecciones del módulo, se ejecutan por completo en el módulo WASM, sin llamadas al anfitrión y con la misma rapidez que el código .NET compilado con AOT. La pauta consiste en leer una sola vez los valores necesarios, procesarlos en el módulo y escribir el resultado con una única llamada.

```csharp
// Fast: one host read, one host write per frame.
Vector3 p = transform.localPosition;            // host read
Vector3 p2 = new Vector3(                       // guest math, no host call
    p.x + Mathf.Sin(Time.time) * 0.1f,
    p.y,
    p.z);
transform.localPosition = p2;                    // host write
```

La versión siguiente vuelve al anfitrión por cada componente del vector.

```csharp
// Slow: three host reads and three host writes via separate property accesses.
transform.localPosition = new Vector3(
    transform.localPosition.x + Mathf.Sin(Time.time) * 0.1f,
    transform.localPosition.y,
    transform.localPosition.z);
```

## Asignaciones de memoria por fotograma [#watch-per-frame-allocations]

El uso de `new T[]`, la interpolación de `string` y las llamadas a `.ToArray()` de LINQ reservan memoria en cada ejecución. Como el recolector de basura se ejecuta en el único hilo del módulo, una pasada de recolección que se prolongue puede hacer que la llamada alcance el límite de tiempo del temporizador de épocas.

### Asignaciones que conviene evitar en `Update` / `FixedUpdate` [#allocation-offenders-to-avoid-in-update--fixedupdate]

| Código | Costo |
|------|------|
| `$"{a} / {b}"` | La interpolación de cadenas reserva memoria. Para el HUD, conviene limitar la frecuencia de actualización a unos 10 Hz, como en [04. Sistema de carreras](examples/04-racing-system.md). |
| `list.ToArray()` / `list.ToList()` | Cada llamada reserva memoria. |
| `new` con un tipo de referencia | La creación de la instancia reserva memoria. Conviene usar estructuras, que son tipos de valor. |
| Clausuras con captura de variables locales (`() => localVar`) | Se reserva memoria para la instancia de la clausura. |

Cuando se necesita espacio de trabajo en cada fotograma, basta con reservar el búfer una vez y conservarlo en el comportamiento.

```csharp
[WasmSerialized] private readonly Vector3[] buffer = new Vector3[128];

void Update()
{
    int n = ReadIntoBuffer(buffer);
    ProcessBuffer(buffer, n);
}
```

## Suscripción a los eventos necesarios [#dont-subscribe-what-you-dont-need]

Al examinar el código durante la compilación, el CCK activa un bit por cada nombre de método de evento que encuentra. Cada bit activo indica al anfitrión que despache ese evento a la VM. Si un comportamiento define `OnPlayerTriggerEnter(Player)` aunque no use activadores, se incurre en el costo del despacho cada vez que un jugador atraviesa cualquier volumen de activación de su raíz de contenido. Aunque resulte trivial escribir un manejador vacío o dejar uno sin uso en el código, ambos tienen un costo durante la ejecución, por lo que conviene eliminarlos.

## Fases de ejecución y usos [#sample-at-the-right-phase]

| Fase | Uso |
|-------|---------|
| `PostLateUpdate` | Lectura de la pose final de un jugador, una vez aplicados Avatar IK y Network IK. Para esa lectura se evita usar `Update` o `LateUpdate`. |
| `FixedUpdate` | Operaciones que dependen de la física. En CVR, `Time.fixedDeltaTime` varía con la frecuencia de actualización de la pantalla (de 30 Hz a 144 Hz), por lo que no se puede dar por hecho que esta fase se ejecute a 50 Hz. |
| `Update` | Operaciones visuales, procesamiento de entradas y reacciones que no dependen de la física. |

Veinte comportamientos sencillos que ejecutan `Update` a 60 Hz y hacen dos llamadas al anfitrión en cada ejecución suman 2400 llamadas por segundo, una carga que se maneja sin dificultad. Con 200 comportamientos y 20 llamadas al anfitrión por cada `Update`, la cifra sube a 240 000 llamadas por segundo y el efecto en el rendimiento ya se puede medir.

## Medición del rendimiento [#profiling]

Como aún no hay un perfilador dentro del módulo, las mediciones se hacen de forma indirecta. Una opción es leer `Time.realtimeSinceStartup` al inicio y al final de un bloque. Cada lectura cuesta una llamada al anfitrión, cuyo costo es prácticamente insignificante frente al del bloque medido. Dentro de una misma llamada al módulo también se puede medir el tiempo transcurrido con `System.Diagnostics.Stopwatch`, que lee el reloj de WASI (`clock_time_get`, definido en `WasmStubs`). Durante las mediciones conviene limitar el uso de `Debug.Log`, ya que escribir en el registro también requiere una llamada al anfitrión.

## Ejemplo de optimización del equipo de ChilloutVR [#worked-example-official-pattern]

El equipo de ChilloutVR propone este patrón para resolver la referencia a la cámara una sola vez y agrupar las escrituras.

```csharp
private void OnWillRenderObject()
{
    // 1 host call to resolve once
    Transform camTransform = Camera.current.transform;

    // 2 host calls to read
    Vector3 pos = camTransform.position;
    Quaternion rot = camTransform.rotation;

    // 1 host call to write both
    transform.SetPositionAndRotation(pos, rot);
}
```

Con este patrón, el script hace cuatro llamadas al anfitrión, frente a las seis o más que haría si accediera a cada propiedad por separado. El código también resulta más fácil de leer.

## Temas relacionados [#related]

La página [Límites](limits.md) explica el presupuesto de cómputo y en qué condiciones puede agotarse. [Ciclo de vida en ejecución](runtime-lifecycle.md) sitúa el despacho de eventos dentro del ciclo, y [Eventos](events.md) describe los eventos de fin de fase y el orden de ejecución.
