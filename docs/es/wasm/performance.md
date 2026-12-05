---
title: Rendimiento
description: "Reduce las llamadas entre el módulo y el anfitrión, reutiliza los datos que lees y evita reservar memoria en cada fotograma para que tus scripts de WASM de CVR se ejecuten más rápido."
tags: [wasm, performance]
sourceHash: "bca39a300405"
---

Lo que más ralentiza un script de WASM de CVR es cruzar el límite entre el módulo y el anfitrión. Cada llamada a Unity o CVR pasa por la capa de enlace, que convierte y transfiere los datos. En comparación, las operaciones que se hacen dentro del módulo, como los cálculos con `Mathf` y `Vector3` o las consultas LINQ sobre colecciones del módulo, cuestan poco. Reutiliza los datos que ya leíste, usa las API que agrupan operaciones cuando estén disponibles y evita reservar memoria en el código que se ejecuta en cada fotograma.

## El costo de la interoperabilidad

Casi todas las llamadas de tu script a una API de Unity o CVR siguen estos pasos:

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

Cada viaje de ida y vuelta tiene ese costo y se descuenta del presupuesto de cómputo de la VM. Los objetos generables y los avatares tienen un máximo de 50 ms por llamada y 50 ms por segundo. En los mundos, el máximo es de 200 ms por llamada y 200 ms por segundo. Si un script consume la reserva de tiempo de cómputo más rápido de lo que se repone, acaba por agotarla. A partir de ahí, cada llamada queda limitada al mínimo de 2 ms o 10 ms, según el tipo de contenido. Consulta [Límites](limits.md#compute-budget) para ver los detalles.

## Reutiliza los datos que ya leíste

Si lees una propiedad del anfitrión cada vez que la usas, cada lectura supone un viaje de ida y vuelta. Léela una sola vez, guárdala en una variable local y reutilízala.

### Lectura repetida

```csharp
void Update()
{
    // Four host calls for what is the same transform.
    target.position = Camera.current.transform.position;
    target.rotation = Camera.current.transform.rotation;
}
```

### Lectura reutilizada

```csharp
void Update()
{
    Transform cam = Camera.current.transform;        // 1 host call to resolve Camera.current
    target.SetPositionAndRotation(cam.position, cam.rotation);  // 1 batched write (see below)
}
```

Conserva cada dato durante el mayor tiempo que siga siendo útil:

| Cuándo | Qué guardar |
|-------|---------------|
| Una vez por Start | Las referencias a los componentes que pertenecen al script (`Rigidbody`, `Animator`, `TextMeshProUGUI`), el `transform` de su propia raíz y la posición inicial. |
| Una vez por evento | Las referencias temporales que solo necesita ese manejador de eventos, como el `gameObject` del colisionador o la referencia al avatar de un jugador. |
| Nunca en Update | Evita repetir en cada fotograma búsquedas como `GameObject.Find`. |

## Usa API que agrupen operaciones

Una llamada que lleva todos los datos cuesta menos que varias llamadas que cruzan el límite por separado para transmitir un valor cada vez.

| En lugar de | Usa |
| --- | --- |
| `transform.position = p; transform.rotation = r;` | `transform.SetPositionAndRotation(p, r);` |
| Llamadas repetidas a `Material.SetFloat` / `SetColor` / `SetVector` | Prepara un `MaterialPropertyBlock` una vez y aplícalo con una sola llamada a `Renderer.SetPropertyBlock`. |
| Leer o escribir cada elemento por separado en un arreglo grande | Una sola llamada a `ReadBlock` / `WriteBlock` con un `Span<T>` |
| `a.position.x`, `a.position.y`, `a.position.z` | Lee `a.position` una sola vez en una variable local de tipo `Vector3`. |

Antes de leer o escribir cada valor por separado, consulta la [Referencia de la API](/wasm/api/) para ver si hay una operación que los agrupe.

## Haz los cálculos en el módulo

Las operaciones propias de C#, como los cálculos, la manipulación de cadenas, la ordenación, el análisis de datos y las consultas LINQ sobre colecciones del módulo, se ejecutan íntegramente dentro del módulo de WASM. No hacen ninguna llamada al anfitrión y son tan rápidas como en .NET con compilación AOT. Lee los valores que necesitas una sola vez, haz el trabajo en el módulo y escribe el resultado con una sola llamada:

```csharp
// Fast: one host read, one host write per frame.
Vector3 p = transform.localPosition;            // host read
Vector3 p2 = new Vector3(                       // guest math, no host call
    p.x + Mathf.Sin(Time.time) * 0.1f,
    p.y,
    p.z);
transform.localPosition = p2;                    // host write
```

Compáralo con la versión que vuelve al anfitrión por cada componente del vector:

```csharp
// Slow: three host reads and three host writes via separate property accesses.
transform.localPosition = new Vector3(
    transform.localPosition.x + Mathf.Sin(Time.time) * 0.1f,
    transform.localPosition.y,
    transform.localPosition.z);
```

## Controla las asignaciones de memoria por fotograma

Cada `new T[]`, cada interpolación de `string` y cada llamada a `.ToArray()` de LINQ reserva memoria. El recolector de basura se ejecuta en el único hilo del módulo. Una recolección grande puede hacer que la llamada alcance el límite de tiempo del temporizador de épocas.

### Asignaciones de memoria que debes evitar en `Update` / `FixedUpdate`

| Código | Costo |
|------|------|
| `$"{a} / {b}"` | Interpolar una cadena reserva memoria. Limita las actualizaciones del HUD a unos 10 Hz (consulta [04. Sistema de carreras](examples/04-racing-system.md)). |
| `list.ToArray()` / `list.ToList()` | Reserva memoria. |
| `new` para un tipo de referencia | Reserva memoria. Usa estructuras, que son tipos de valor. |
| Clausuras que capturan variables locales (`() => localVar`) | Reserva memoria para una instancia de la clausura. |

Si necesitas espacio de trabajo en cada fotograma, reserva el búfer una sola vez y guárdalo en el comportamiento:

```csharp
[WasmSerialized] private readonly Vector3[] buffer = new Vector3[128];

void Update()
{
    int n = ReadIntoBuffer(buffer);
    ProcessBuffer(buffer, n);
}
```

## Suscríbete solo a los eventos que usas

Durante la compilación se activa un bit por cada nombre de método de evento que se detecta. Cada bit activo hace que el anfitrión despache ese evento a tu VM. Si defines `OnPlayerTriggerEnter(Player)` en un comportamiento que no usa activadores, igual incurres en el costo del despacho cada vez que un jugador cruza cualquier volumen de activación de tu raíz de contenido. Los métodos de evento vacíos o que ya no usas tienen un costo durante la ejecución. Elimínalos.

## Lee los datos en la fase adecuada

| Fase | Cuándo usarla |
|-------|---------|
| `PostLateUpdate` | Para leer la pose final de un jugador después de Avatar IK y Network IK. Evita hacerlo en `Update` o `LateUpdate`. |
| `FixedUpdate` | Para trabajo que depende de la física. En CVR, `Time.fixedDeltaTime` varía con la frecuencia de actualización de la pantalla (de 30 Hz a 144 Hz), así que no des por hecho que se ejecuta a 50 Hz. |
| `Update` | Para efectos visuales, entrada y reacciones que no dependen de la física. |

Para hacerte una idea, 20 comportamientos sencillos que ejecutan `Update` a 60 Hz con dos llamadas al anfitrión cada uno suman 2400 llamadas por segundo. Esa carga se maneja sin problema. Con 200 comportamientos y 20 llamadas al anfitrión por cada `Update`, la cifra sube a 240 000 llamadas por segundo y el impacto ya se puede medir.

## Medición del rendimiento

El módulo aún carece de un perfilador, así que mide el tiempo de forma indirecta. Leer `Time.realtimeSinceStartup` al principio y al final de un bloque cuesta una llamada al anfitrión por lectura. Ese costo suele ser insignificante frente al del bloque que mides. `System.Diagnostics.Stopwatch` también permite medir el tiempo transcurrido dentro de una llamada del módulo porque lee el reloj de WASI (`clock_time_get`, definido en `WasmStubs`). Usa `Debug.Log` con moderación durante las mediciones, ya que escribir en el registro también requiere una llamada al anfitrión.

## Ejemplo del patrón oficial

Este ejemplo viene de las recomendaciones del equipo de ChilloutVR:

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

Así haces cuatro llamadas al anfitrión, frente a seis o más si accedes a cada propiedad por separado. La lógica también se lee con más facilidad.

## Temas relacionados

[Límites](limits.md) explica el presupuesto de cómputo y qué lo agota. [Ciclo de vida en ejecución](runtime-lifecycle.md) muestra en qué momento se despachan los eventos. [Eventos](events.md) describe los eventos de fin de fase y el orden de ejecución.
