---
title: "01: Hola, mundo"
description: "Script mínimo de WASM que escribe un mensaje en Start, cuenta fotogramas en Update y registra otro mensaje en OnDestroy."
tags: [wasm, examples]
source: docs/examples/01_HelloWorld.cs
sourceHash: "09fe27c5dbea"
---

Este es el primer script que conviene compilar, ya que permite comprobar que las herramientas funcionan antes de escribir un script de uso real. La clase hereda de `WasmBehaviour`, escribe en el registro mediante `Debug.Log`, lee `Time.time` y serializa un `int` privado. Todas estas operaciones están permitidas en scripts de mundos y de props.

## Configuración de la escena [#scene-setup]

Hace falta un GameObject dentro de la raíz de contenido y un `CCKWasmProjectDescriptor` en la propia raíz. El script `HelloWorld` se puede añadir como componente al GameObject o incluir en la lista `includedScripts` del descriptor.

## Código [#code]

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

Archivo fuente `examples/01_HelloWorld.cs`.

## Resultado esperado [#what-to-look-for]

Al cargarse el contenido, la consola muestra `HelloWorld: script started.` y, a partir de ese momento, registra un mensaje cada `logEveryNFrames` fotogramas. El valor predeterminado es 60, lo que equivale aproximadamente a un mensaje por segundo a 60 fps. Con un valor de `0` o inferior se desactivan los mensajes periódicos. Cuando se libera la instancia, por ejemplo, al teletransportarse fuera de ella o al descargarse el mundo, aparece `HelloWorld: script stopped.`

## Funcionamiento del script [#walkthrough]

Como `public int logEveryNFrames = 60;` declara un campo público, el campo se serializa de forma predeterminada y se puede editar en el Inspector de Unity.

El campo `[WasmSerialized] private int frames;` es privado, por lo que solo se serializa si lleva el atributo. El módulo conserva el valor que tenía el campo al compilar. Al volver a cargar el contenido, el contador parte de ese valor.

La llamada a `Debug.Log` escribe en el registro de CVR a través de un enlace de la API implementado a mano en el juego (`DebugLinks`). Por su parte, `Time.time` es una propiedad de solo lectura expuesta por la API que devuelve los segundos transcurridos desde la carga de la escena.

## Modelo de permisos [#permission-model]

`Debug.Log` no comprueba el acceso y cualquier propietario y destino superan la comprobación de `Time.time`, por lo que `HelloWorld` funciona tanto en mundos como en props. Las condiciones actuales para los scripts de avatar se describen en [Contexto de avatar](avatar/index.md).

## Pruebas con el ejemplo [#things-to-try]

Una vez que el script funcione, se puede cambiar `logEveryNFrames` en el Inspector y comprobar que la nueva compilación incorpore el valor. Con `void OnEnable() => Debug.Log("Enabled");` y `void OnDisable() => Debug.Log("Disabled");` también se puede observar cuándo se habilita y se deshabilita el comportamiento. Si después se marca `logEveryNFrames` con `[NonWasmSerialized]`, los cambios del Inspector dejan de aplicarse durante la ejecución.

[Eventos](../events.md) recoge los demás eventos de Unity que se pueden añadir al script, y [Serialización](../serialization.md) detalla las reglas de los atributos.
