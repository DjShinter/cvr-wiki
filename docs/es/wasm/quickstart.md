---
title: Primeros pasos con WASM
description: 'Creación, compilación y ejecución de un primer script de WASM para CVR que escribe «Hello, world!» en el registro.'
tags: [wasm, quickstart, tutorial]
sourceHash: "75bf8356393a"
---

El procedimiento para ejecutar un primer script de WASM en CVR empieza con la instalación del paquete CCK Wasm y la incorporación de un `CCKWasmProjectDescriptor` a la raíz de contenido. A continuación, se escribe un `WasmBehaviour` que registra «Hello, world!», se compila y se sube el contenido. Con experiencia previa en scripts de Unity, el proceso completo lleva menos de cinco minutos.

## Requisitos [#what-you-need]

El proyecto debe usar la versión de Unity que corresponde al CCK de CVR y tener importado el paquete `CVR.CCK.Wasm`. La primera compilación requiere conexión a Internet, ya que el proceso descarga la versión preliminar del SDK de .NET 10, el SDK de WASI 25 y el módulo WASM 0.0.86 del CCK en `ChilloutVR/CVRBuildTools/`, dentro de la carpeta de datos locales de la aplicación.

## Estado actual [#status]

El juego ya ejecuta scripts de WASM en public-scripting, que sigue la versión estable, y en public-nightly. El CCK Wasm, necesario para compilarlos, todavía está en una fase de pruebas cerrada a la que solo se accede por invitación. A largo plazo, está previsto que los scripts de WASM sustituyan a los de Lua en CVR.

## Paso 1. Creación del script [#step-1-create-the-script]

En Unity, el script se crea mediante `Assets > Create > CVR Wasm Behavior (C#)` con el nombre de archivo `HelloWorld.cs`. Unity genera la siguiente plantilla.

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    void Start()  { }
    void Update() { }
}
```

Estas tres partes de la plantilla definen cómo se integra el script con WASM.

| Parte | Función |
| --- | --- |
| `using WasmScripting;` | Da acceso al espacio de nombres donde se definen `WasmBehaviour` y los atributos de serialización. |
| `: WasmBehaviour` | Es la clase base directa de los scripts de WASM. La herencia de `MonoBehaviour` es indirecta. |
| `partial` | La declaración debe llevar este modificador porque, al compilar, el generador de serialización añade otra parte de la misma clase. |

## Paso 2. Mensaje en el registro [#step-2-say-hello]

Para escribir el saludo en el registro, la llamada se añade en `Start()`.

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

`Debug.Log(string)` está enlazado al sistema de registro de CVR, por lo que el mensaje aparece en la consola de Unity en Play Mode y en el registro de CVR cuando el script se ejecuta en el juego.

## Paso 3. Incorporación del script a un GameObject [#step-3-attach-to-a-gameobject]

1. Añadir un cubo primitivo a la escena mediante `GameObject > 3D Object > Cube`.
2. Seleccionar el cubo.
3. Abrir Add Component en el Inspector, buscar `HelloWorld` y añadir el componente.

## Paso 4. Configuración del descriptor de contenido [#step-4-wire-a-content-descriptor]

El GameObject raíz del avatar, del prop o del mundo debe tener un `CCKWasmProjectDescriptor`. Para la primera prueba conviene usar un prop o un mundo, ya que, en el cliente actual, los scripts de avatar lanzan una excepción cada vez que una llamada comprueba el acceso, como sucede con casi todas las llamadas a la API de Unity ([Permisos](permissions.md#layer-2-the-script-context)). Este ejemplo también funcionaría en un avatar porque `Debug.Log` carece de esa comprobación, aunque es probable que el siguiente script que se pruebe falle.

1. Seleccionar la raíz de contenido.
2. Elegir Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor.
3. Mantener los valores predeterminados, ya que el procesador de compilación detecta automáticamente los componentes `WasmBehaviour`.

Si el GameObject que contiene `HelloWorld` aún no es hijo de la raíz de contenido, se debe mover bajo ella en la jerarquía.

## Paso 5. Compilación del contenido [#step-5-build]

La compilación sigue el procedimiento habitual del CCK. Para un prop, se selecciona el componente `CVRSpawnable` y se pulsa Upload. Para un avatar o un mundo, se utiliza el botón de subida correspondiente. Durante la primera compilación, la consola de Unity muestra las barras de progreso `Installing .NET SDK` y `Installing WASI SDK` mientras se completa la instalación inicial, que tarda unos minutos y se realiza una sola vez. Después, las herramientas de compilación quedan en caché y las builds se completan en unos segundos.

El módulo compilado se guarda en `Assets/WasmModule.wasm` y se añade a la raíz de contenido un `WasmVMAnchor` que apunta a ese archivo.

## Paso 6. Comprobación del registro [#step-6-see-the-log]

Al entrar en una instancia con el contenido compilado, CVR carga el módulo WASM y despacha el evento `Start`. El mensaje esperado aparece en el registro del cliente o, si la prueba se realiza en Play Mode, en la consola de Unity.

```text
Hello, world!
```

## Documentación relacionada [#what-to-read-next]

[Creación de scripts](authoring.md) describe el proceso completo, incluidos los atributos de serialización y los campos del descriptor. [Eventos](events.md) enumera los eventos que pueden manejar los scripts, entre ellos `Update`, `OnPlayerJoined` y los de activación. [Permisos](permissions.md) explica en qué casos una llamada lanza una excepción y cómo estructurar el código para ajustarse a las restricciones del entorno aislado.

[Ejemplos](/wasm/examples/) desarrolla paso a paso un sistema de carreras completo, mientras que [Rendimiento](performance.md) explica cómo mantener la velocidad de ejecución a medida que crece el script.

## Solución de problemas [#if-something-went-wrong]

La guía de [solución de problemas](troubleshooting.md) aborda los fallos habituales al empezar, desde una descarga que se atasca en la primera compilación hasta un script que compila pero no produce ningún efecto ni muestra errores. También explica qué hacer si aparece `error CS0103` al usar un tipo que parece haberse importado o si se lanza `WasmAccessDeniedException`.
