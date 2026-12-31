---
title: "03: Animación oscilante"
description: Movimiento oscilante de un Transform a lo largo de un eje configurable, con métodos públicos para controlarlo durante la ejecución.
tags: [wasm, examples, animation]
source: docs/examples/03_TimedAnimator.cs
sourceHash: "e03f6d5cd6b1"
---

Este script desplaza un `Transform` siguiendo una onda sinusoidal alrededor de su posición inicial. Sirve para hacer flotar objetos agarrables, mover plataformas arriba y abajo y crear otros movimientos en reposo. La amplitud, la frecuencia y el eje se ajustan en el Inspector. `Play`, `Stop`, `SetAmplitude` y `SetFrequency` son métodos con el atributo `[ExternallyVisible]` que se pueden llamar desde botones de la interfaz, un `CVR Interactable` u otros scripts. Funciona en mundos y props.

## Configuración de la escena [#scene-setup]

1. Añadir el componente `TimedAnimator` a un GameObject del mundo o prop.
2. Dejar `Target` vacío para mover ese mismo GameObject o arrastrar otro Transform que forme parte del mismo mundo o prop.
3. Ajustar `Axis`, `Amplitude` (metros) y `Frequency Hz`, y desmarcar `Auto Start` si el movimiento debe iniciarse con un botón.
4. Opcionalmente, conectar los botones a `Play` y `Stop` en sus listas On Click (), como en [02: Contador de clics](02-click-counter.md).

## Código [#code]

Este script se ejecuta en mundos y props.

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

También se puede descargar desde [/assets/examples/03_TimedAnimator.cs](/assets/examples/03_TimedAnimator.cs).

El campo `cachedAxis` evita tener que normalizar el eje en cada fotograma. `axis` sigue siendo un campo público para poder ajustarlo en el Inspector, pero cualquier cambio solo se aplica la próxima vez que se llama a `Play()`.

## Posición inicial en `originLocalPosition` [#why-store-originlocalposition]

Sin este valor, el objeto oscilaría alrededor de `(0,0,0)` en el espacio local en vez de hacerlo alrededor de la posición asignada en el editor. Al guardar la posición inicial en `Start`, se conserva la ubicación definida en la escena. El atributo `[WasmSerialized]` solo indica que se guarda el valor del campo en el momento de la compilación. El script vuelve a empezar cada vez que se carga el contenido (las reglas se explican en [Serialización](../serialization.md)).

## Compatibilidad por tipo de contenido [#where-it-works]

Se puede leer la transformación de cualquier objeto, pero solo es posible escribir en `localPosition` de los objetos del propio contenido, es decir, los de la escena del mundo en un script de mundo y los que están bajo el prop en un script de prop. Si se arrastra a `Target` un Transform de otro contenido, como el prop de otro jugador o un avatar, el primer intento de escritura lanza una excepción que indica que el destino no pertenece al contenido del script, y el error aparece en el registro del juego. `Mathf.Sin` y las operaciones vectoriales se ejecutan dentro del script y funcionan en todos los tipos de contenido, mientras que `Time.time` funciona en mundos y props. En un avatar, `Time.time` y las llamadas relacionadas con la transformación lanzan excepciones en la versión actual del juego ([Ejemplos de avatar](avatar/index.md)).

Cada cliente ejecuta su propia copia del script, por lo que el movimiento no se sincroniza entre jugadores. La oscilación empieza cuando se carga el contenido en cada cliente, de modo que dos jugadores pueden ver el objeto en distintos puntos de la trayectoria. En un mundo esto suele ser aceptable, pero si es importante sincronizar el movimiento, se puede controlar la fase de la onda mediante un valor compartido que se envíe por [Red](../networking.md).

## Prueba del script [#test-it]

Para comprobar el movimiento del objeto se usa Build & Test en el panel de compilación del CCK. Si se han conectado botones, al pulsar Stop el objeto vuelve a su posición inicial y al pulsar Play se reanuda la animación desde el principio.

## Variantes del ejemplo [#things-to-try]

Para desplazar el objeto en diagonal se puede establecer `axis` en `new Vector3(1f, 0f, 1f)`, o bien sustituir la escritura en `target.localPosition` por una rotación con `target.localRotation = Quaternion.Euler(0f, offset * 90f, 0f)`. Al añadir `[Range(0.1f, 5f)]` a `frequencyHz`, aparece un deslizador en el Inspector (solo afecta al editor. `[Header]` y `[Tooltip]` también funcionan, pero `[Min]` y `[TextArea]` provocan un error al compilar con el módulo actual del CCK). Si se conecta `SetAmplitude(float)` a un deslizador de la interfaz, se puede ajustar el movimiento en tiempo real.
