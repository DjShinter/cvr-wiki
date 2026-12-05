---
title: Inicio rápido
description: 'Escribe, compila y ejecuta tu primer script de WASM para CVR, que registra el mensaje "Hello, world!".'
tags: [wasm, quickstart, tutorial]
sourceHash: "75bf8356393a"
---

Para poner en marcha tu primer script de WASM para CVR, instala el paquete CCK Wasm, añade un `CCKWasmProjectDescriptor` a la raíz de contenido y escribe un `WasmBehaviour` que registre "Hello, world!". Luego compila y sube el contenido. Si ya has escrito un script de Unity, tardarás menos de cinco minutos.

## Requisitos

Necesitas la versión de Unity que corresponda al CCK de CVR y el paquete `CVR.CCK.Wasm` importado en el proyecto. Para la primera compilación necesitas conexión a Internet. El proceso descarga la versión preliminar del SDK de .NET 10, el SDK de WASI 25 y el módulo WASM 0.0.86 del CCK en `ChilloutVR/CVRBuildTools/`, dentro de la carpeta de datos locales de la aplicación.

## Estado actual

Los scripts de WASM ya funcionan en la rama public-scripting del juego, que sigue la versión estable, y en public-nightly, pero el CCK con el que se compilan sigue en pruebas cerradas por invitación. A largo plazo, está previsto que WASM sustituya a Lua para la programación con scripts en CVR.

## Paso 1. Crea el script

En Unity, usa `Assets > Create > CVR Wasm Behavior (C#)` y llama al archivo `HelloWorld.cs`. Unity genera esta plantilla.

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    void Start()  { }
    void Update() { }
}
```

Fíjate en estas tres partes de la plantilla.

| Parte | Para qué sirve |
| --- | --- |
| `using WasmScripting;` | Importa el espacio de nombres que contiene `WasmBehaviour` y los atributos de serialización. |
| `: WasmBehaviour` | Todos los scripts de WASM heredan de esta clase. La herencia de `MonoBehaviour` es indirecta. |
| `partial` | Es obligatorio. Al compilar, el generador de serialización produce otra parte de la misma clase. |

## Paso 2. Escribe el saludo

Añade una llamada de registro en `Start()`.

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    void Start()
    {
        Debug.Log("Hello, world!");
    }

    void Update() { }
}
```

`Debug.Log(string)` está enlazado al sistema de registro de CVR. El mensaje aparece en la consola de Unity durante Play Mode y en el registro de CVR dentro del juego.

## Paso 3. Añade el script a un GameObject

1. Añade una primitiva a la escena con `GameObject > 3D Object > Cube`.
2. Selecciónala.
3. En el Inspector, haz clic en Add Component, busca `HelloWorld` y añádelo.

## Paso 4. Configura el descriptor de contenido

El GameObject raíz del avatar, objeto generable o mundo necesita un `CCKWasmProjectDescriptor`. Usa un objeto generable o un mundo para la primera prueba. En el cliente actual, los scripts de avatar lanzan una excepción en cada llamada que comprueba el acceso, lo que abarca casi todas las llamadas de Unity (consulta [Permisos](permissions.md#layer-2-the-script-context)). Como `Debug.Log` funciona sin esa comprobación, este ejemplo también se ejecutaría en un avatar. Es probable que otros ejemplos fallen.

1. Selecciona la raíz de contenido.
2. Elige Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor.
3. Deja los valores predeterminados. El procesador de compilación encuentra tus componentes `WasmBehaviour` automáticamente.

Si el GameObject con `HelloWorld` todavía no es hijo de la raíz de contenido, colócalo debajo de ella en la jerarquía.

## Paso 5. Compila el contenido

Sigue el procedimiento habitual del CCK. Para un objeto generable, selecciona el `CVRSpawnable` y haz clic en Upload. Para un avatar o un mundo, usa el botón de subida correspondiente. En la primera compilación, la consola de Unity muestra las barras de progreso `Installing .NET SDK` y `Installing WASI SDK`. Esta instalación inicial tarda unos minutos. Las herramientas quedan en caché y las siguientes compilaciones terminan en unos segundos.

El módulo compilado queda en `Assets/WasmModule.wasm`. En la raíz de contenido se añade un `WasmVMAnchor` que apunta al módulo.

## Paso 6. Consulta el registro

Cuando entras en una instancia con el contenido compilado, CVR carga el módulo WASM y despacha el evento `Start`. Deberías ver este mensaje en el registro del cliente o, si hiciste la prueba en Play Mode, en la consola de Unity.

```text
Hello, world!
```

## Qué leer después

[Creación de scripts](authoring.md) explica el proceso completo, los atributos de serialización y los campos del descriptor. [Eventos](events.md) enumera los eventos a los que puedes responder (`Update`, `OnPlayerJoined`, eventos de activación y otros). [Permisos](permissions.md) explica por qué ciertas llamadas lanzan excepciones y cómo organizar tu código para que funcione dentro del entorno aislado.

[Ejemplos](/wasm/examples/) te guía paso a paso hasta montar un sistema de carreras completo, y [Rendimiento](performance.md) muestra cómo mantener ágil tu script a medida que crece.

## Si algo falla

[Solución de problemas](troubleshooting.md) cubre los fallos habituales al empezar. Ahí encontrarás qué hacer si la descarga se atasca en la primera compilación, aparece `error CS0103` en un tipo que parece estar importado, se lanza `WasmAccessDeniedException` o el script compila pero no hace nada y no muestra ningún error.
