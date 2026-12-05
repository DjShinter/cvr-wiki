---
title: "01: Hola, mundo"
description: "Un script mínimo de WASM que escribe en el registro en Start, cuenta fotogramas en Update y vuelve a escribir en OnDestroy."
tags: [wasm, examples]
source: docs/examples/01_HelloWorld.cs
sourceHash: "09fe27c5dbea"
---

Compila este script primero para comprobar que tus herramientas de compilación funcionan antes de empezar a escribir tus propios scripts. Hereda de `WasmBehaviour`, escribe en el registro con `Debug.Log`, lee `Time.time` y serializa un `int` privado. Los scripts de mundos y de objetos generables tienen acceso a todas estas operaciones.

## Configuración de la escena

Necesitas un GameObject dentro de la raíz de contenido y un `CCKWasmProjectDescriptor` en la propia raíz. Agrega el script `HelloWorld` al GameObject o inclúyelo en `includedScripts` en el descriptor.

## Código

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

El código está en `examples/01_HelloWorld.cs`.

## Qué verás en la consola

Cuando se carga el contenido, la consola muestra `HelloWorld: script started.` y luego escribe una línea cada `logEveryNFrames` fotogramas. El valor predeterminado es 60, aproximadamente una vez por segundo a 60 fps. Asigna `0` o un valor menor para desactivar los mensajes periódicos. Cuando se elimina la instancia, por ejemplo, al teletransportarte a otro lugar o al descargar el mundo, aparece `HelloWorld: script stopped.`

## Cómo funciona

`public int logEveryNFrames = 60;` es un campo público, así que se serializa de forma predeterminada y puedes editarlo en el Inspector de Unity.

`[WasmSerialized] private int frames;` es privado y solo se serializa porque tiene el atributo. El módulo guarda el valor que tenía al compilar y, al volver a cargar el contenido, el campo parte de ese valor.

`Debug.Log` es un enlace de la API escrito a mano en el juego (`DebugLinks`) que escribe en el registro de CVR. `Time.time` es una propiedad de solo lectura enlazada a la API que devuelve los segundos transcurridos desde que se cargó la escena.

## Modelo de permisos

`Debug.Log` no hace comprobaciones de acceso y la de `Time.time` permite cualquier propietario y destino. Por eso `HelloWorld` funciona en mundos y objetos generables. Consulta [Contexto de avatar](avatar/index.md) para saber qué admiten actualmente los scripts de avatar.

## Qué puedes probar

Cuando el script funcione, cambia `logEveryNFrames` en el Inspector y comprueba que se aplique el cambio al volver a compilar. También puedes añadir `void OnEnable() => Debug.Log("Enabled");` y `void OnDisable() => Debug.Log("Disabled");` para ver cuándo se habilita y se deshabilita el comportamiento. Si luego marcas `logEveryNFrames` con `[NonWasmSerialized]`, los cambios del Inspector dejan de aplicarse durante la ejecución.

En [Eventos](../events.md) tienes los demás eventos de Unity que puedes añadir. En [Serialización](../serialization.md) se explican las reglas de los atributos.
