---
title: "03: Animación oscilante"
description: Movimiento oscilante de un Transform a lo largo de un eje configurable, con métodos públicos para controlar la animación durante la ejecución.
tags: [wasm, examples, animation]
source: docs/examples/03_TimedAnimator.cs
sourceHash: "3cbe304007e8"
---

Este script desplaza un `Transform` con una oscilación sinusoidal en torno a su posición inicial, un movimiento que sirve para hacer flotar objetos agarrables, hacer que una plataforma suba y baje o animar otros objetos en reposo. La amplitud, la frecuencia y el eje se definen en campos públicos, y los métodos `Play`, `Stop`, `SetAmplitude` y `SetFrequency`, marcados con `[ExternallyVisible]`, se pueden vincular a botones de la interfaz o a activadores, además de invocarse desde otros scripts. El script solo puede modificar la posición de un objeto que forme parte del mismo contenido (alcance `Self`).

## Configuración de la escena [#scene-setup]

El script `TimedAnimator` se añade a un GameObject, y el componente `CCKWasmProjectDescriptor`, a la raíz de contenido. Si el campo `Target` queda vacío, el script mueve su propio Transform, aunque también se puede asignar el Transform de un hijo de la raíz de contenido.

## Código [#code]

```csharp
using UnityEngine;
using WasmScripting;

public partial class TimedAnimator : WasmBehaviour
{
    public Transform target;
    public Vector3 axis = Vector3.up;
    public float amplitude = 1.0f;
    public float frequencyHz = 0.5f;
    public bool autoStart = true;

    [WasmSerialized] private Vector3 originLocalPosition;
    [WasmSerialized] private Vector3 cachedAxis;
    [WasmSerialized] private bool running;
    [WasmSerialized] private float startTime;

    void Start()
    {
        if (target == null) target = transform;
        originLocalPosition = target.localPosition;
        cachedAxis = axis.normalized;
        if (autoStart) Play();
    }

    void Update()
    {
        if (!running || target == null) return;
        float t = Time.time - startTime;
        float offset = Mathf.Sin(t * frequencyHz * 2f * Mathf.PI) * amplitude;
        target.localPosition = originLocalPosition + cachedAxis * offset;
    }

    [ExternallyVisible]
    public void Play()
    {
        if (running) return;
        cachedAxis = axis.normalized;
        running = true;
        startTime = Time.time;
    }

    [ExternallyVisible]
    public void Stop()
    {
        running = false;
        if (target != null) target.localPosition = originLocalPosition;
    }

    [ExternallyVisible]
    public void SetAmplitude(float a) => amplitude = Mathf.Max(0f, a);

    [ExternallyVisible]
    public void SetFrequency(float hz) => frequencyHz = Mathf.Max(0.01f, hz);
}
```

El campo `cachedAxis` guarda el eje normalizado para evitar que `sqrt`, el cálculo de la raíz cuadrada que forma parte de `axis.normalized`, se repita en cada fotograma. El campo `axis` sigue siendo público y se puede ajustar desde el panel Inspector, pero el cambio solo se aplica la próxima vez que se inicia el movimiento con `Play()`.

El archivo de ejemplo es `examples/03_TimedAnimator.cs`.

## Modelo de permisos [#permission-model]

| Llamada | Propietario | Alcance |
| --- | --- | --- |
| `Transform.localPosition` (lectura) | Cualquiera | `Self` o contenido externo |
| `Transform.localPosition` (escritura) | Cualquiera | Solo `Self` |
| `Time.time` | Cualquiera | Cualquiera |

`Mathf.Sin` y `Vector3.normalized` son código C# que se ejecuta íntegramente en el módulo, sin llamar al anfitrión. Si se arrastra a `Target` la transformación de un objeto ajeno al contenido del script, como otro prop o un jugador, el primer intento de escribir su posición lanza `WasmAccessDeniedException`. En [Permisos y control de acceso](../permissions.md) se explica por qué la escritura requiere el alcance `Self`.

## Posición inicial en `originLocalPosition` [#why-store-originlocalposition]

Sin ese valor, el script haría oscilar el objeto alrededor de `(0,0,0)` en el espacio local, independientemente de la posición asignada en el editor. Al guardar la posición en la primera llamada a `Start`, la oscilación conserva el punto de partida definido en la escena. El atributo `[WasmSerialized]` permite que ese campo privado forme parte del estado serializado, según las reglas que se explican en [Serialización](../serialization.md).

## Variantes del ejemplo [#things-to-try]

Para mover el objeto en diagonal, se puede usar `new Vector3(1f, 0f, 1f)` como valor de `axis`. Para que el objeto gire, se puede sustituir la escritura en `target.localPosition` por `target.localRotation = Quaternion.Euler(0f, offset * 90f, 0f)`. Al añadir `[Range(0.1f, 5f)]` a `frequencyHz`, el panel Inspector muestra un deslizador. El atributo solo afecta al editor y no modifica el comportamiento durante la ejecución. Si se vincula `SetAmplitude(float)` a un deslizador de la interfaz, se puede ajustar el movimiento en tiempo real.
