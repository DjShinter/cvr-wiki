---
title: "03: Animación oscilante"
description: Una transformación que oscila a lo largo de un eje configurable, con métodos públicos para controlarla durante la ejecución.
tags: [wasm, examples, animation]
source: docs/examples/03_TimedAnimator.cs
sourceHash: "3cbe304007e8"
---

Este script mueve un `Transform` con un movimiento sinusoidal alrededor de su posición inicial. Puedes usarlo para hacer flotar objetos agarrables, balancear plataformas o animar un objeto en reposo. La amplitud, la frecuencia y el eje son campos públicos. Puedes vincular los métodos `Play`, `Stop`, `SetAmplitude` y `SetFrequency`, marcados con `[ExternallyVisible]`, a botones de la interfaz o a activadores. También puedes llamarlos desde otros scripts. Para cambiar la posición, el destino debe estar dentro de tu propio contenido (alcance `Self`).

## Configuración de la escena

Agrega el script `TimedAnimator` a un GameObject y un `CCKWasmProjectDescriptor` a la raíz de contenido. Deja vacío el campo `Target` para que el script use la transformación de su propio GameObject, o asígnale el Transform de un hijo de la raíz de contenido.

## Código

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

El campo `cachedAxis` evita calcular la raíz cuadrada (`sqrt`) que usa `axis.normalized` en cada fotograma. `axis` sigue siendo un campo público que puedes ajustar en el Inspector. El cambio se aplica la próxima vez que se llama a `Play()`.

El código está en `examples/03_TimedAnimator.cs`.

## Modelo de permisos

| Llamada | Propietario | Alcance |
| --- | --- | --- |
| `Transform.localPosition` (lectura) | Cualquiera | `Self` o contenido externo |
| `Transform.localPosition` (escritura) | Cualquiera | Solo `Self` |
| `Time.time` | Cualquiera | Cualquiera |

`Mathf.Sin` y `Vector3.normalized` se ejecutan como código C# dentro del módulo, sin llamar al anfitrión. Si arrastras a `Target` una transformación de otro contenido, como otro objeto generable o un jugador, la primera asignación lanza `WasmAccessDeniedException`. En [Permisos](../permissions.md) se explica por qué las escrituras requieren el alcance `Self`.

## Por qué guardar `originLocalPosition`

Sin ese valor, el objeto oscilaría alrededor de `(0,0,0)` en el espacio local, con independencia de dónde lo hayas colocado en el editor. Guardar la posición inicial en la primera llamada a `Start` mantiene la ubicación que elegiste. El atributo `[WasmSerialized]` incluye el campo privado en el estado serializado. Consulta [Serialización](../serialization.md) para saber por qué los campos privados necesitan ese atributo.

## Qué puedes probar

Asigna `new Vector3(1f, 0f, 1f)` a `axis` para mover el objeto en diagonal, o sustituye la escritura en `target.localPosition` por una rotación con `target.localRotation = Quaternion.Euler(0f, offset * 90f, 0f)`. Añade `[Range(0.1f, 5f)]` a `frequencyHz` para tener un control deslizante en el Inspector. El atributo solo afecta al editor. Vincula `SetAmplitude(float)` a un control deslizante de la interfaz para ajustar el movimiento en tiempo real.
