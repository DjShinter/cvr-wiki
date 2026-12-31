---
title: Creación de scripts de WASM
description: "Creación de scripts WASM en ChilloutVR: reglas de las clases, llamadas entre scripts, incorporación durante la ejecución y funciones de C# no disponibles."
tags: [wasm, authoring]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
sourceHash: "9c23dab2c3fb"
---

Un script de WASM es una clase de C# que hereda de `WasmBehaviour` y se añade como componente a un objeto de un mundo, un prop o un avatar. Se escribe de forma muy similar a un `MonoBehaviour` de Unity, con algunas reglas derivadas de su compilación en un módulo que se ejecuta en un entorno aislado. Esta página explica esas reglas y cómo hacer que varios scripts trabajen juntos.

## Creación de un comportamiento [#create-a-behaviour]

En la ventana Project, se usa Create > CVR Wasm Behavior (C#). Unity crea `NewWasmBehavior.cs` a partir de esta plantilla y asigna a la clase el nombre del archivo:

```csharp
using UnityEngine;
using WasmScripting;

public partial class NewWasmBehavior : WasmBehaviour
{
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
```

Basta con añadir el script como componente a cualquier objeto del contenido y compilar. El CCK detecta automáticamente todos los componentes de script del contenido, incluidos los de objetos inactivos, por lo que no hace falta ninguna otra configuración. El componente CCK Wasm Project Descriptor es opcional y solo contiene ajustes de compilación (véase [Proceso de compilación](build-pipeline.md#project-descriptor)).

## Reglas para las clases de script [#rules-for-script-classes]

| Regla | Consecuencias de incumplirla |
| --- | --- |
| Heredar de `WasmBehaviour`, directamente o a través de una clase base propia. | Si una clase hereda de `MonoBehaviour`, la compilación del módulo falla con `CS7036` y la clase no se ejecuta en el juego. |
| Declarar la clase como `partial`. | El proceso de compilación intenta añadir el resto de la clase y falla con `CS0260`. |
| Mantener un constructor público sin parámetros u omitir el constructor. | Un constructor con parámetros hace que la compilación falle con `CS7036` en un archivo generado durante el proceso, y un constructor sin parámetros declarado como `private` o `protected` provoca `WASM0001`. La inicialización se puede hacer en `Awake` o `Start`. |
| Colocar una sola clase de script en cada archivo, con el mismo nombre que el archivo. | Unity requiere que los nombres coincidan para poder usar la clase como componente. Una clase de script adicional en un archivo también puede hacer que el juego cree el script equivocado, ya que el proceso de compilación numera las clases de script por nombre. |
| Asignar un nombre único a cada clase de script, incluso entre espacios de nombres distintos. | El proceso de compilación solo distingue las clases de script por nombre, por lo que dos clases con el mismo nombre impiden la compilación aunque pertenezcan a espacios de nombres distintos: una advertencia `CS8785` indica que el nombre de un archivo generado debe ser único, seguida de `error CS0103: The name 'WasmInitializationHelper' does not exist in the current context`. |
| Declarar los métodos de eventos de las clases base compartidas como `protected`. | Si un método de eventos de una clase base se declara como `private`, la compilación falla con `CS0122`. |
| Evitar declarar los campos públicos como `readonly`. | La compilación falla con `CS0192` (véase [Serialización](serialization.md#which-fields-are-included)). |

Se admiten clases base abstractas siempre que las clases que se añaden a los objetos sean concretas. También se admite un espacio de nombres con ámbito de archivo.

## Comunicación entre scripts [#how-scripts-work-together]

Todos los scripts de un mismo contenido se ejecutan en el mismo módulo, por lo que pueden interactuar del mismo modo que los scripts de Unity. Un campo cuyo tipo sea otra clase de script aparece en el Inspector y, en el juego, contiene la referencia a ese otro script. `GetComponent<T>()`, `GetComponentInChildren<T>()`, `GetComponentInParent<T>()` y sus variantes en plural permiten localizar los scripts del mismo contenido por su clase. Los campos `static` se comparten entre todos los scripts del contenido. Invocar un método de otro script es una llamada normal de C# y no tiene un costo adicional.

Estos dos scripts funcionan en mundos y props:

```csharp
using UnityEngine;
using WasmScripting;

public partial class Scoreboard : WasmBehaviour
{
    public int score;

    public void AddPoints(int points)
    {
        score += points;
        Debug.Log("[Scoreboard] score is now " + score);
    }
}
```

```csharp
using UnityEngine;
using WasmScripting;

public partial class Target : WasmBehaviour
{
    public Scoreboard scoreboard;   // drag the object with the Scoreboard here
    public int points = 10;

    void Start()
    {
        if (scoreboard == null)
            scoreboard = GetComponentInParent<Scoreboard>();
    }

    [ExternallyVisible]
    public void Hit()
    {
        if (scoreboard != null)
            scoreboard.AddPoints(points);
    }
}
```

`[ExternallyVisible]` permite invocar `Hit` desde un botón de la interfaz o un CVR Interactable (véase [Llamadas a scripts desde eventos de Unity](unity-events-rewiring.md)). Los scripts de otros contenidos quedan fuera de alcance: un prop no puede localizar ni invocar un script del mundo. Para comunicarse con las copias del mismo contenido en otros clientes, se envía un mensaje mediante la [API de red](networking.md).

## Incorporación de scripts durante la ejecución [#adding-scripts-at-run-time]

`AddComponent<T>()` con una clase de script propia se compila y funciona en el modo de prueba del CCK dentro del editor, pero en la versión actual del juego lanza una excepción en scripts de mundos y props. Como alternativa, se puede añadir el script al objeto en Unity con la casilla del componente desmarcada, asignar sus campos desde el código y activarlo con `enabled = true`. En ese momento se ejecuta `OnEnable`, y `Start` se ejecuta antes de su siguiente `Update`. Estos dos scripts funcionan en mundos y props:

```csharp
using UnityEngine;
using WasmScripting;

public partial class SpinnerSwitch : WasmBehaviour
{
    public Spinner spinner;   // a Spinner in this prop or world, unticked in the inspector

    [ExternallyVisible]
    public void StartSpinning()
    {
        if (spinner == null) return;

        spinner.degreesPerSecond = 180f;
        spinner.enabled = true;   // OnEnable runs now, Start before its next Update
    }
}
```

```csharp
using UnityEngine;
using WasmScripting;

public partial class Spinner : WasmBehaviour
{
    public float degreesPerSecond = 45f;

    void Update()
    {
        transform.Rotate(0f, degreesPerSecond * Time.deltaTime, 0f);
    }
}
```

Solo en los mundos se pueden añadir componentes de Unity como `Light` (véase [Funciones exclusivas de los scripts de mundo](architecture.md#what-only-world-scripts-can-call)). En la versión actual del juego, los scripts de avatar no pueden añadir ningún componente.

## Símbolos del preprocesador [#compile-defines]

El proceso de compilación define exactamente un símbolo de tipo de contenido, lo que permite excluir el código que no corresponda al contexto:

| Símbolo | Se define al compilar |
| --- | --- |
| `CVR_SCRIPTING_CONTEXT_WORLD` | Un mundo |
| `CVR_SCRIPTING_CONTEXT_PROP` | Un prop |
| `CVR_SCRIPTING_CONTEXT_AVATAR` | Un avatar |
| `CVR_SCRIPTING_ENVIRONMENT` | Siempre en la compilación de WASM, pero nunca en la compilación propia de Unity |

Las llamadas exclusivas de mundos se delimitan con `#if CVR_SCRIPTING_CONTEXT_WORLD`, ya que en un prop o un avatar se compilarían, pero no tendrían efecto. Para el código que solo debe compilar Unity, como las herramientas auxiliares del editor o los atributos que no existen en el módulo, se usa `#if !CVR_SCRIPTING_ENVIRONMENT`. Los símbolos personalizados se definen en Project Defines, en el descriptor del proyecto.

Este ejemplo funciona en un mundo o un prop. En un avatar, `lamp.enabled = true` lanza una excepción en la versión actual del juego (véase [Scripts de avatar](permissions.md#avatar-scripts)).

```csharp
using UnityEngine;
using WasmScripting;

public partial class Lamp : WasmBehaviour
{
    public Light lamp;

    void Start()
    {
#if CVR_SCRIPTING_CONTEXT_WORLD
        RenderSettings.fog = true;   // world only, so it is left out of prop and avatar builds
#endif
        lamp.enabled = true;
    }

#if !CVR_SCRIPTING_ENVIRONMENT
    // Compiled by Unity for the inspector, never compiled into the module.
    [ContextMenu("Find Lamp")]
    void FindLamp()
    {
        lamp = GetComponentInChildren<Light>();
    }
#endif
}
```

## Funciones no disponibles [#what-is-not-available]

| Función no disponible | Alternativa |
| --- | --- |
| `StartCoroutine`, `Invoke`, `InvokeRepeating` | No se compilan. Se puede llevar la cuenta del tiempo en `Update`. |
| Hilos y código `async` que espera | El módulo no dispone de hilos ni de ningún mecanismo que reanude un método en espera (véase [Ejecución de scripts](architecture.md#one-thread-one-call-at-a-time)). |
| `System.IO`, `System.Net`, `UnityEngine.Application` y otras API externas al entorno aislado | [API no expuesta](api/not-exposed.md) recoge alternativas como el [almacenamiento de archivos](file-storage.md) en mundos. |
| Reflexión (`Type.GetType`, `GetMethod`, `Activator.CreateInstance`) | Se puede usar un `switch`, delegados o activar Enable Reflection (véase [Proceso de compilación](build-pipeline.md#reflection)). |
| `OnMouseDown` y los demás eventos del mouse, `OnGUI` | Se puede usar un botón de la interfaz, un CVR Interactable o `CVRInput` (véase [Eventos](events.md#mouse-events)). |
| `Debug.DrawLine` y `Debug.DrawRay` | Se compilan, pero no dibujan nada. |
| Datos en recursos propios de tipo ScriptableObject | Los datos compartidos se pueden guardar en campos de un script. |
| Scripts en recursos de prefab fuera de la escena | Se puede colocar el objeto en la escena o en el prop, inactivo si hace falta, y copiarlo con `Instantiate` (solo en mundos). |
| Un `Animator` que anima campos del script | Se pueden controlar los valores desde el código o leer los parámetros del Animator. |

## Comprobaciones previas a la compilación [#before-you-build]

Antes de compilar, hay que comprobar que todas las clases añadidas a objetos hereden de `WasmBehaviour` y se declaren como `partial`, que las llamadas exclusivas de mundos en scripts compartidos estén delimitadas con `#if CVR_SCRIPTING_CONTEXT_WORLD` y que todo método invocado por un botón lleve `[ExternallyVisible]`. El [Validador de scripts](validator.mdx) comprueba estas reglas antes de iniciar la compilación en Unity.

## Temas relacionados [#related]

[Eventos](events.md) recoge todos los eventos con sus firmas, [Serialización](serialization.md) explica qué campos llegan al juego, [Permisos](permissions.md) detalla por qué se puede rechazar una llamada y [Proceso de compilación](build-pipeline.md) explica qué sucede al iniciar la compilación.
