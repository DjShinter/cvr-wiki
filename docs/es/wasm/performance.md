---
title: Rendimiento
description: "Rendimiento de WASM en ChilloutVR: costo de llamar al juego, reutilización de datos, operaciones agrupadas, evitar asignaciones por fotograma y medición."
tags: [wasm, performance]
sourceHash: "adf1ab8b0383"
---

El código C# que se ejecuta íntegramente dentro del script es rápido. El costo está en cada llamada del script a Unity o CVR, por lo que la mayoría de las recomendaciones de esta página se reducen a tres hábitos: reutilizar los datos ya leídos, recurrir a llamadas que agrupen varias operaciones y evitar reservar memoria en cada fotograma. Todo ese trabajo consume el tiempo de ejecución disponible que se describe en [Límites](limits.md#compute-budget).

## Costo de las llamadas al juego [#what-a-call-into-the-game-costs]

El script se ejecuta en su propio entorno aislado. Cada acceso a un miembro de Unity o CVR, incluida la lectura de una propiedad como `transform.position`, implica salir de ese entorno: los argumentos se copian al exterior, el juego comprueba si el script tiene acceso al objeto, ejecuta la llamada real a Unity y copia el resultado de vuelta. Los cálculos con `Vector3`, `Quaternion` y `Mathf`, las operaciones con cadenas y colecciones y las consultas LINQ sobre datos del propio script se ejecutan dentro de él sin ese intercambio.

Un script de prop o avatar dispone de un máximo de 50 ms por llamada y unos 50 ms por segundo. Uno de mundo dispone de 200 ms por llamada y unos 200 ms por segundo. Si el script consume el presupuesto más rápido de lo que se repone, acaba por agotarlo y queda limitado a 2 ms por llamada (10 ms en un mundo) hasta que se repone.

## Reutilización de los datos ya leídos [#cache-what-you-fetched]

Cada lectura de una propiedad del juego implica una llamada. Si se necesita el mismo valor varias veces, basta con leerlo una vez, guardarlo en una variable local y reutilizarlo.

### Lecturas repetidas [#bad]

```csharp
void Update()
{
    // Four calls just to find the same camera transform twice.
    target.position = Camera.current.transform.position;
    target.rotation = Camera.current.transform.rotation;
}
```

### Reutilización de la referencia [#good]

```csharp
void Update()
{
    Transform cam = Camera.current.transform;        // 2 calls: Camera.current and its transform
    target.SetPositionAndRotation(cam.position, cam.rotation);  // 2 reads and 1 write
}
```

Conviene conservar los datos durante todo el tiempo en que sigan siendo útiles.

| Momento | Datos que conviene guardar |
|-------|---------------|
| Una vez en `Start` | Los componentes que usa el script (`Rigidbody`, `Animator`, `TextMeshProUGUI`), el `transform` de su propio objeto y los valores que no cambian. |
| Una vez por evento | Los datos que un manejador necesita varias veces, como el `gameObject` de un colisionador o el avatar de un jugador. |
| Fuera del código por fotograma | Las búsquedas con `GameObject.Find` y `GetComponent` se realizan una vez y se conserva el resultado. |

Es posible que los objetos de Unity guardados se destruyan mientras el script se ejecuta. Conviene comprobarlos con `== null` (o `IsDestroyed()`) antes de usarlos y actualizar las referencias que puedan cambiar, como `Camera.main` cuando el jugador pasa del modo escritorio a VR o viceversa.

## Llamadas con operaciones agrupadas [#use-calls-that-do-more-at-once]

Una llamada que transfiere todos los datos de una vez cuesta menos que varias llamadas por separado.

| Operaciones por separado | Operaciones agrupadas |
| --- | --- |
| `transform.position = p; transform.rotation = r;` | `transform.SetPositionAndRotation(p, r);` |
| `a.position.x`, `a.position.y`, `a.position.z` | Una sola lectura de `a.position` en una variable local de tipo `Vector3`. |
| Modificar `mesh.vertices[i]` en un bucle (cada lectura de `mesh.vertices` copia el arreglo entero) | Conservar un `Vector3[]` o un `List<Vector3>`, modificarlo en el script y pasarlo una sola vez a `mesh.SetVertices(...)`. |
| `renderer.material.SetFloat(...)` en muchos renderizadores (cada acceso a `.material` crea una copia del material) | Conservar un `MaterialPropertyBlock`, asignar sus valores y aplicarlo con `renderer.SetPropertyBlock(block)`. |

## Procesamiento dentro del script [#push-the-work-into-your-script]

Los cálculos, las operaciones con cadenas, la ordenación, el análisis de datos y las consultas LINQ sobre colecciones del propio script se ejecutan íntegramente en él. Basta con leer los valores necesarios una vez, procesarlos y escribir el resultado con una única llamada.

```csharp
// Fast: one read and one write per frame.
Vector3 p = transform.localPosition;            // call into the game
Vector3 p2 = new Vector3(                       // plain C#, no call
    p.x + Mathf.Sin(Time.time) * 0.1f,
    p.y,
    p.z);
transform.localPosition = p2;                    // call into the game
```

La siguiente versión vuelve a llamar al juego para obtener cada componente del vector.

```csharp
// Slow: three reads and one write through separate property accesses.
transform.localPosition = new Vector3(
    transform.localPosition.x + Mathf.Sin(Time.time) * 0.1f,
    transform.localPosition.y,
    transform.localPosition.z);
```

## Asignaciones de memoria por fotograma [#keep-allocations-out-of-per-frame-code]

Cada `new T[]`, cada concatenación o interpolación de cadenas y cada llamada a `.ToArray()` de LINQ reserva memoria. El recolector de basura se ejecuta dentro del script, en el mismo hilo único, y una recolección prolongada puede hacer que una llamada supere el límite de tiempo. Cuando aumenta la memoria del script, esta no se devuelve mientras el contenido siga cargado.

| Código en `Update` o `FixedUpdate` | Costo |
|------|------|
| `$"{a} / {b}"` | Reserva memoria para una cadena. Conviene actualizar el texto unas pocas veces por segundo en lugar de hacerlo en cada fotograma (véase [04. Sistema de carreras](examples/04-racing-system.md)). |
| `list.ToArray()`, `list.ToList()` | Reserva memoria para una nueva colección. |
| `new` de una clase | Reserva memoria. Conviene usar estructuras para valores de corta duración. |
| Expresiones lambda que capturan variables locales (`() => localVar`) | Reservan memoria para una clausura en cada ejecución. |

Si se necesita espacio de trabajo en cada fotograma, basta con reservar el búfer una vez y conservarlo en el comportamiento. Como pertenece al estado de ejecución, no necesita `[WasmSerialized]`.

```csharp
private readonly Vector3[] buffer = new Vector3[128];

void Update()
{
    int n = ReadIntoBuffer(buffer);
    ProcessBuffer(buffer, n);
}
```

## Eventos que se ejecutan en cada fotograma [#what-runs-every-frame-anyway]

Mientras un contenido tenga al menos un comportamiento habilitado, el juego lo llama en cada fotograma para ejecutar `Update`, `PostUpdate`, `LateUpdate` y `PostLateUpdate`, y en cada paso de física para ejecutar `FixedUpdate` y `PostFixedUpdate`. Cada una de esas llamadas recorre todos los comportamientos habilitados del contenido, aunque no tengan definido el método correspondiente. El costo por comportamiento es pequeño, pero se acumula cuando hay cientos de ellos. Conviene deshabilitar los comportamientos que no tienen trabajo pendiente (o sus objetos) y concentrar la lógica que se ejecuta en cada fotograma en unos pocos comportamientos.

Otros eventos solo se ejecutan en los comportamientos que los definen: las colisiones y los activadores (las variantes Stay se ejecutan en cada paso de física mientras dura el contacto), `OnWillRenderObject` y `OnRenderObject` por cada cámara que renderiza el objeto, y los eventos de jugadores y props. Un método vacío como `OnTriggerStay` o `OnCollisionStay` sigue recibiendo llamadas en cada paso de física, por lo que conviene eliminar los métodos de eventos que no se usan.

## Fases de ejecución y usos [#sample-at-the-right-phase]

| Fase | Uso |
|-------|---------|
| `PostLateUpdate` | Lectura de la pose final de un jugador, una vez aplicadas la IK del avatar y la IK de red. `Update` y `LateUpdate` acceden a la pose antes de que se apliquen. |
| `FixedUpdate` | Operaciones de física. La frecuencia de la simulación sigue la frecuencia de actualización de cada jugador (de 30 a 144 pasos por segundo), por lo que conviene usar `Time.fixedDeltaTime` en lugar de dar por hecho que se ejecuta a 50 Hz. |
| `Update` | Operaciones visuales, procesamiento de entradas y otras tareas ajenas a la física. |

Para hacerse una idea de la carga, 20 comportamientos sencillos que ejecutan `Update` a 60 Hz y hacen dos llamadas al juego cada uno suman 2400 llamadas por segundo, una cantidad que se maneja sin dificultad. Con 200 comportamientos que ejecutan `Update` y hacen 20 llamadas cada uno, la cifra sube a 240 000 llamadas por segundo y el efecto en el rendimiento ya se puede medir.

## Medición del rendimiento [#measuring]

Como no hay un perfilador de scripts, las mediciones se hacen con temporizadores. Leer `Time.realtimeSinceStartup` al principio y al final de un bloque cuesta una llamada por lectura, un costo insignificante en comparación con el del código medido. `System.Diagnostics.Stopwatch` también funciona dentro del script sin llamadas a Unity. Durante las mediciones conviene limitar el uso de `Debug.Log`, ya que cada línea de registro implica una llamada y el juego tiene que escribirla en `Player.log`.

Las mediciones se realizan en el juego, mediante Build & Test con la opción Enable Debugging desactivada en el `CCKWasmProjectDescriptor`. Tanto el modo de pruebas del CCK en Unity como la opción Enable Debugging generan un módulo Debug. Este carece de optimizaciones y lleva un control adicional de cada instrucción para los informes de errores, por lo que se ejecuta más despacio que el módulo que se sube al juego.

## Ejemplo de optimización [#worked-example]

El siguiente patrón procede de las recomendaciones del equipo de ChilloutVR.

```csharp
private void OnWillRenderObject()
{
    // 2 calls to find the camera's transform, once
    Transform camTransform = Camera.current.transform;

    // 2 calls to read
    Vector3 pos = camTransform.position;
    Quaternion rot = camTransform.rotation;

    // 2 calls: this object's transform and one write for both values
    transform.SetPositionAndRotation(pos, rot);
}
```

Este patrón hace seis llamadas frente a las diez de la versión sencilla, que ejecuta `transform.position = Camera.current.transform.position;` y repite la misma línea para `rotation`. Además, el código resulta más fácil de leer.

## Temas relacionados [#related]

[Límites](limits.md) explica el presupuesto de cómputo y qué ocurre cuando una llamada supera el tiempo disponible. [Ciclo de vida en ejecución](runtime-lifecycle.md) indica cuándo se ejecuta cada evento, y [Eventos](events.md) describe los eventos de fin de fase y el orden de ejecución.
