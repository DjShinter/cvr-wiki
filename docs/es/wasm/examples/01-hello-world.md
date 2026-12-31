---
title: "01: Hola, mundo"
description: "Script mínimo de WASM que escribe en el registro en Start, cuenta fotogramas en Update y vuelve a escribir en OnDestroy."
tags: [wasm, examples]
source: docs/examples/01_HelloWorld.cs
sourceHash: "5f97828dfec4"
---

El primer script que conviene compilar es este, ya que sirve para comprobar que la configuración funciona antes de desarrollar otros scripts. Escribe una línea en el registro del juego al iniciarse, otra cada 60 fotogramas y una última al destruirse. Funciona en mundos y props.

## Configuración de la escena [#scene-setup]

1. Crear un GameObject vacío en el mundo o prop (en un prop, debe quedar bajo el objeto que tiene el `CVR Spawnable`).
2. Añadirle el componente `HelloWorld`.
3. Dejar `Log Every N Frames` en `60` o modificar el valor.

## Código [#code]

Este script se ejecuta en mundos y props.

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    public int logEveryNFrames = 60;

    [WasmSerialized] private int frames;

    void Start()
    {
        Debug.Log("HelloWorld: script started.");
    }

    void Update()
    {
        if (logEveryNFrames <= 0) return;
        frames++;
        if (frames % logEveryNFrames == 0)
        {
            Debug.Log($"HelloWorld: frame {frames}, t={Time.time:F2}s");
        }
    }

    void OnDestroy()
    {
        Debug.Log("HelloWorld: script stopped.");
    }
}
```

También se puede descargar desde [/assets/examples/01_HelloWorld.cs](/assets/examples/01_HelloWorld.cs).

## Resultado esperado [#what-you-should-see]

Al cargarse el contenido, el registro del juego muestra `HelloWorld: script started.` y después una línea cada `logEveryNFrames` fotogramas, aproximadamente una vez por segundo a 60 fps. Para desactivar los mensajes periódicos, se establece el campo en `0` o en un valor inferior. Cuando se destruye el objeto, por ejemplo al descargar el mundo o eliminar el prop, aparece `HelloWorld: script stopped.` en el registro.

## Prueba del script [#test-it]

Para probar un mundo, se usa Build & Test en el panel de compilación del CCK, que carga el mundo en ChilloutVR en el cliente local. En la versión actual del juego, Build & Test no genera props (ChilloutVR muestra «Loading local test prop», pero no aparece el prop). Para probar el script en un prop hay que subirlo y generarlo. Después se abre el registro del juego como se explica en [Registros del juego](/logs/) y se busca `HelloWorld`. Las líneas de registro de WASM no tienen una etiqueta propia, de ahí que los mensajes empiecen por el nombre del script.

Si no aparece ningún mensaje, conviene comprobar que el juego usa una rama con soporte para scripts (public-scripting o public-nightly) y buscar en el registro alguna excepción cercana al momento en que se cargó el contenido.

## Funcionamiento del script [#walkthrough]

`public int logEveryNFrames = 60;` declara un campo público, por lo que el valor establecido en el Inspector se guarda al compilar y el script se inicia con ese valor.

`[WasmSerialized] private int frames;` declara un campo privado que solo se guarda gracias al atributo. Cada vez que se carga el contenido, el campo parte del valor que tenía al compilar. No se conserva ningún cambio entre sesiones.

`Debug.Log` escribe en el registro del juego. `Time.time` corresponde a `Time.time` de Unity, que indica los segundos transcurridos desde que se inició el juego. Por tanto, el valor no es cero cuando se carga el contenido.

## Compatibilidad por tipo de contenido [#where-it-works]

El script se ejecuta sin cambios tanto en mundos como en props. En un avatar, `Debug.Log` funciona, pero `Time.time` lanza una excepción en la versión actual del juego y falla el mensaje periódico. En [Ejemplos de avatar](avatar/index.md) se explica el motivo.

## Variantes del ejemplo [#things-to-try]

Se puede modificar `logEveryNFrames` en el Inspector, volver a compilar y comprobar que se use el nuevo valor. Otra prueba consiste en añadir `void OnEnable() => Debug.Log("Enabled");` y `void OnDisable() => Debug.Log("Disabled");`, y activar y desactivar el GameObject para ver cuándo se ejecutan. Si se marca `logEveryNFrames` con `[NonWasmSerialized]`, el valor del Inspector deja de guardarse y el script usa el valor predeterminado del código.

[Eventos](../events.md) recoge los demás eventos de Unity que se pueden añadir al script y [Serialización](../serialization.md) detalla las reglas de los atributos.
