---
title: Primeros pasos con WASM
description: 'Creación, compilación y ejecución de un primer script de WASM para ChilloutVR que escribe "Hello, world!" en el registro del juego.'
tags: [wasm, quickstart, tutorial]
sourceHash: "b4f1d141b8e6"
---

Esta guía explica cómo partir de un script vacío hasta escribir una línea en el registro del juego. Se crea un `WasmBehaviour`, se añade a un objeto de un mundo, se compila con Build & Test y se localiza el mensaje en el registro. Con experiencia previa en scripts de Unity, el proceso lleva unos minutos más la descarga inicial de las herramientas.

## Requisitos [#what-you-need]

Se necesita ChilloutVR en la rama beta public-scripting (public-nightly también sirve). En la rama predeterminada, el juego elimina los scripts de WASM de todos los mundos, props y avatares que carga, por lo que nunca llegan a ejecutarse. En Unity se necesita un proyecto con el CCK de ChilloutVR y su paquete de scripts de WASM, una versión del editor entre 2021.3.19f1 y 2022.3.61f1 en Windows o Linux y Windows como plataforma de destino. El CCK rechaza las versiones fuera de ese intervalo con el mensaje «Unity version '...' is not supported.». En Linux, hay que añadir Windows Build Support según se explica en [Linux](/linux). El CCK de WASM sigue en pruebas cerradas y su API todavía cambia entre versiones.

Durante la primera compilación se descargan las herramientas del compilador, por lo que se necesita conexión a internet y unos minutos. Las siguientes compilaciones tardan segundos.

## Paso 1. Creación del script [#step-1-create-the-script]

En la ventana Project, seleccionar Create > CVR Wasm Behavior (C#), asignar al archivo el nombre `HelloWorld`, abrirlo y añadir una línea de registro a `Start`.

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    // Start is called before the first frame update
    void Start()
    {
        Debug.Log("[HelloWorld] Hello, world!");
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
```

Tres elementos de la plantilla son importantes. `using WasmScripting;` permite usar `WasmBehaviour` y los atributos. `: WasmBehaviour` sustituye a `MonoBehaviour`, que no se puede usar en estos scripts. Es obligatorio declarar la clase como `partial` porque durante la compilación se genera la otra parte. La etiqueta `[HelloWorld]` al principio del mensaje facilita localizarlo, ya que el registro no indica qué script escribió cada línea.

## Paso 2. Incorporación al contenido [#step-2-put-it-in-your-content]

Para la primera prueba conviene usar un mundo. En la versión actual del juego, Build & Test no genera props (ChilloutVR muestra «Loading local test prop» y no aparece nada), y los scripts de avatar lanzan excepciones en casi todas las llamadas (véase [Scripts de avatar](permissions.md#avatar-scripts)). Para probar el script de un prop, hay que subir el prop y generarlo.

1. Seleccionar un objeto en la escena del mundo. Puede ser un objeto vacío.
2. En el Inspector, seleccionar Add Component, buscar `HelloWorld` y añadirlo.

No hace falta ninguna otra configuración. El CCK detecta el script al compilar.

## Paso 3. Compilación y prueba [#step-3-build-and-test]

1. Abrir el panel de control del CCK y seleccionar el mundo.
2. Cambiar el modo de compilación a Local Test y pulsar Build & Test.
3. Esperar durante la primera compilación mientras la barra de progreso muestra «Installing .NET SDK», «Installing WASI SDK» e «Installing CCK Wasm Module». Después aparece «Compiling Wasm» y ChilloutVR se inicia con el contenido.

Si la compilación falla, las líneas rojas de la Console de Unity indican el motivo. En [Compilación](build-pipeline.md#where-build-errors-appear) se explica cómo interpretarlas.

## Paso 4. Localización del mensaje [#step-4-find-your-message]

No hace falta entrar en ninguna instancia. ChilloutVR sale de la instancia actual y carga el mundo en una instancia de prueba local sin otros jugadores, con el mensaje «Loading local test world». El script ejecuta `Start` en cuanto termina de cargar el mundo. Para comprobarlo, se abre el registro del juego y se busca `[HelloWorld]`.

```text
[HelloWorld] Hello, world!
```

En Windows, el registro es el archivo `Player.log` de `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\`. Con Proton se encuentra en la misma carpeta dentro del prefijo de Proton del juego, `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/`. En el juego, la ruta Settings > Support > Open Logs Folder permite abrirlo. El juego inicia un registro nuevo cada vez que se abre, por lo que conviene consultarlo antes de reiniciar. En [Errores de compilación y depuración](errors-and-debugging.md) se explica con más detalle cómo leerlo.

## Documentación relacionada [#what-to-read-next]

[Creación de scripts](authoring.md) explica las reglas de las clases de script y cómo interactúan los scripts entre sí. [Eventos](events.md) enumera todos los eventos a los que se puede responder, como `Update`, `OnPlayerJoined` y los de activación. [Permisos](permissions.md) explica por qué algunas llamadas lanzan excepciones. [Ciclo de vida del script](runtime-lifecycle.md) indica cuándo se ejecuta cada parte del script y en qué clientes.

En [Ejemplos](/wasm/examples/) se desarrolla a partir de aquí un sistema de carreras completo, mientras que [Solución de problemas](troubleshooting.md) aborda los fallos habituales al empezar: una primera compilación que parece haberse detenido, un tipo que compila en Unity pero no en la build y un script que compila pero no hace nada.
