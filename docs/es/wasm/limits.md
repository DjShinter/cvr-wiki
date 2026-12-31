---
title: Límites
description: Tiempo, memoria, almacenamiento y ancho de banda disponibles para un script de WASM en CVR, efectos de superar los límites, restricciones de las llamadas a Unity y formas de ajustarse a esos límites.
tags: [wasm, limits]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "1eb92271faed"
---

Cada script está sujeto a varios límites: un tiempo de ejecución por llamada a su código, protecciones para las llamadas a Unity que implican mayor riesgo, una cuota de almacenamiento por mundo y un presupuesto de red por contenido. Esta página recoge los valores, los efectos de superarlos y cómo ajustarse a ellos.

## Presupuesto de cómputo [#compute-budget]

Cada copia cargada del contenido (el mundo, cada prop generado y cada avatar) dispone de una reserva de tiempo de cómputo que comparten todos sus comportamientos. Cada llamada a un script consume parte de esa reserva, ya sea un `Update`, un callback de física, un evento de jugador o la recepción de un mensaje. Se mide el tiempo real transcurrido desde que se entra en el código hasta que retorna, incluido el tiempo que consumen las llamadas a Unity y CVR.

| Ajuste | Mundo | Prop o avatar |
| --- | --- | --- |
| Capacidad de la reserva | 10000 ms | 500 ms |
| Ritmo de reposición | 200 ms por segundo | 50 ms por segundo |
| Tiempo mínimo por llamada | 10 ms | 2 ms |
| Tiempo máximo por llamada | 200 ms | 50 ms |

Antes de cada llamada, la reserva se repone en función del tiempo transcurrido desde la anterior, hasta alcanzar su capacidad máxima. La llamada puede ejecutarse mientras quede tiempo disponible, con un presupuesto que siempre respeta los límites mínimo y máximo. Al terminar se descuenta el tiempo consumido. En la práctica, un script de mundo puede usar unos 200 ms de cómputo por segundo de tiempo real (20 %), y uno de prop o avatar, unos 50 ms (5 %). Si el consumo supera ese ritmo, la reserva se agota y cada llamada posterior dispone únicamente del tiempo mínimo.

El primer fotograma es una excepción. Hasta que se ejecuta el primer fotograma de física del contenido, una llamada puede consumir toda la reserva sin aplicar el límite máximo habitual, por lo que la creación de los comportamientos, la restauración de los valores de sus campos y la primera serie de eventos pueden tardar hasta 10 s en un mundo o 0,5 s en un prop o avatar.

### Efectos de superar el tiempo por llamada [#what-a-call-that-runs-over-does]

El juego interrumpe la llamada en el punto en que se encuentra y aparece una `TrapException` en el registro. Las consecuencias dependen del momento en que se produce el fallo.

| Momento | Efecto |
| --- | --- |
| Durante la creación de los comportamientos y la restauración de los valores guardados de sus campos | El registro muestra `WasmVM threw a trap exception:` junto con la causa. Los scripts del contenido se marcan como fallidos y ninguno de sus comportamientos recibe más eventos. |
| En cualquier evento posterior | El registro muestra una `TrapException`. El juego sigue haciendo llamadas al contenido, pero el módulo no se recupera si se interrumpe en mitad de la ejecución del código. Cada llamada posterior al contenido falla de inmediato con otra `TrapException`, por lo que ninguno de sus scripts vuelve a ejecutarse hasta que se carga de nuevo el contenido. Las modificaciones que estaba haciendo la llamada interrumpida quedan a medias. |

Una excepción no controlada dentro del código del script tiene otro efecto. El juego la captura al final del evento, la registra y continúa (véase [Errores de compilación y depuración](errors-and-debugging.md#exceptions-in-your-script)). Para detener deliberadamente los scripts del contenido, se puede llamar a `CVRUtils.CrashVM()` del espacio de nombres `CVR`. El registro muestra `Purposely crashing the WasmVM.` y ninguno de los comportamientos de ese contenido recibe más eventos. `CVRUtils` solo existe en la versión de WASM. La copia de la API del CCK con la que Unity compila los scripts carece de ese miembro, por lo que la llamada debe quedar dentro de `#if CVR_SCRIPTING_ENVIRONMENT`:

```csharp
using CVR;
using WasmScripting;

public partial class CrashOnPurpose : WasmBehaviour
{
    [ExternallyVisible]
    public void StopScripts()
    {
#if CVR_SCRIPTING_ENVIRONMENT
        CVRUtils.CrashVM(); // exists only in the WASM build, not in the CCK copy Unity compiles
#endif
    }
}
```

### Frecuencia de física [#physics-rate]

`FixedUpdate` no se ejecuta a los 50 pasos por segundo habituales de Unity. El juego ajusta `Time.fixedDeltaTime` según la frecuencia de actualización del visor en VR y el límite de frecuencia de fotogramas en modo escritorio (144 si no hay límite), con valores de entre 30 y 144 pasos por segundo. Si los fotogramas tardan más en procesarse, el juego reduce la frecuencia de forma escalonada. Como varía entre jugadores y puede cambiar durante la ejecución del juego, conviene leer `Time.fixedDeltaTime` en lugar de dar por supuesto un valor.

## Hilos y memoria [#threads-and-memory]

Los scripts se ejecutan en un solo hilo. No hay hilos de trabajo y el código `async` continúa en el mismo hilo, por lo que `await` no permite ejecutar trabajo en paralelo.

El juego no impone un límite de memoria propio a cada script. La memoria que reserva un script no se devuelve mientras el contenido siga cargado, incluso después de que el recolector de basura la libere dentro del script. Por tanto, reservar una sola vez un arreglo grande implica mantener esa cantidad de memoria durante toda la sesión.

## Protecciones [#guards]

El juego comprueba los argumentos de ciertas llamadas a Unity que podrían perjudicar al juego o a otros contenidos. Si rechaza una llamada, el script recibe una excepción con el mensaje de la tabla (el registro la identifica como `InvalidOperationException`; en [Excepciones en el código del script](errors-and-debugging.md#exceptions-in-your-script) se explica cómo capturarla). Si el valor se restringe a un intervalo, el juego lo modifica sin generar un error. La mayoría de estas llamadas son exclusivas de los mundos.

| Llamadas | Límite | Mensaje en caso de rechazo |
| --- | --- | --- |
| Creación de texturas y texturas de renderizado | Hasta 16384 píxeles por lado y 1 GiB por textura | `Texture dimensions are out of range: ...`, `Texture size is too large to be constructed at runtime: ...` o `RenderTexture size is too large: ...` |
| Creación de texturas con `createUninitialized: true` | Se rechaza | `Uninitialized texture creation is not allowed (uninitialized GPU memory may hold stale data).` |
| `Shader.SetGlobal*` | Solo los ID devueltos por `Shader.PropertyToID` para nombres que empiecen por `_CCK`, `_AudioTexture` o `_Udon` | `Global shader properties must use an id returned by Shader.PropertyToID for a name starting with _CCK/_AudioTexture/_Udon.` |
| Asignación de `Physics.gravity` o `Physics2D.gravity` | Magnitud finita de hasta 1000 | `Physics.gravity magnitude is capped at 1000.` (o `Physics2D`) |
| `QualitySettings.shadowDistance`, `shadowCascade2Split`, `shadowCascade4Split`, costos de áreas de NavMesh y `NavMesh.avoidancePredictionTime` | Deben ser valores finitos. La distancia de las sombras se restringe al intervalo de 0 a 10000, los puntos de división de las cascadas al de 0 a 1 y el tiempo de predicción al de 0 a 60 | `<setting> must be a finite number.` |
| `Physics2D.SetLayerCollisionMask`, `NavMesh.SetAreaCost` | Índice de capa o área de 0 a 31 | `Layer index must be 0..31.` o `Area index must be 0..31.` |
| `NavMesh.RemoveSettings` | Solo los ajustes de agentes que hayan creado los scripts del mundo | `Only agent settings created by this world's scripts can be removed.` |
| `Light.cullingMask` | Las capas 13 a 15 siempre se eliminan de la máscara | Ninguno, se modifica el valor |
| `AudioClip.Create` | De 1 a 8 canales, de 1000 a 192000 Hz, al menos una muestra y un máximo de 48 000 000 para el producto del número de muestras por el de canales | `AudioClip.Create: invalid length/channels/frequency.` o `AudioClip.Create: clip is too large to be created at runtime.` |

Las fuentes de audio que añade un script con `AddComponent` se canalizan por el mezclador de efectos de sonido del mundo del juego. `AudioSource.PlayClipAtPoint` cuenta como audio del mundo en los scripts de mundo y como audio de prop en los demás.

Al descargar un mundo, el juego revierte los cambios globales de sus scripts. `Time.timeScale` vuelve a 1, la gravedad a `(0, -9.81, 0)` y las máscaras de colisión de capas 2D y los ajustes de sombras a sus valores predeterminados. También se restablecen las propiedades globales de shaders que hayan modificado los scripts, se liberan las texturas de renderizado temporales que hayan conservado y se eliminan los datos de mallas de navegación, los enlaces y los ajustes de agentes que hayan creado.

## Almacenamiento de archivos [#file-storage]

La API completa se describe en [Almacenamiento de archivos](file-storage.md).

| Límite | Valor |
| --- | --- |
| Cuota | La que el jugador haya elegido en la página de permisos del mundo: 4 MB si aceptó el valor predeterminado de la solicitud y 0 si nunca respondió. Cada archivo guardado ocupa el tamaño de sus datos más 129 bytes más el tamaño de su nombre. Si una escritura supera la cuota, se lanza una excepción y no se escribe nada. |
| Archivos | 1000 por mundo, incluido el archivo de índice del juego. |
| Nombres de archivos | Hasta 100 caracteres ASCII, sin los caracteres que Windows prohíbe en los nombres de archivos. |
| Disponibilidad | Solo en scripts de mundo, una vez que el jugador concede el permiso File Storage. En la versión actual del juego, crear un archivo también requiere Read User Files. |

## Comunicación en red [#networking]

En [Comunicación en red](networking.md) se explica cómo se aplican los límites a la cola de envío y la agrupación de mensajes en lotes. Cada copia cargada de un contenido tiene su propio presupuesto.

| Límite | Valor | Efecto al superarlo |
| --- | --- | --- |
| Tamaño del mensaje | 8113 bytes de datos | Se descarta al llamar a `SendMessage`, sin generar un error |
| Tasa sostenida | 8 KB por segundo | Los mensajes esperan en la cola |
| Límite de ráfaga | 32 KB | Los mensajes esperan hasta que se reponga el presupuesto |
| Cola | 256 KB | Los mensajes nuevos se descartan sin generar un error |

## Costo de la primera compilación y carga [#startup-cost]

En la primera compilación que se hace con el CCK en un equipo, se descargan el SDK de .NET, WASI SDK y el módulo WASM del CCK en la carpeta de herramientas de compilación de CVR. Las compilaciones posteriores reutilizan esos recursos. El juego actúa de manera similar. La primera vez que carga el contenido, compila el módulo y guarda el resultado en caché, por lo que las cargas posteriores son mucho más rápidas al reutilizarlo.

## Prácticas para ajustarse a los límites [#staying-inside-the-limits]

| Práctica que conviene evitar | Motivo y alternativa |
| --- | --- |
| Bucles largos en un solo evento | En props y avatares, el límite máximo por llamada es de 50 ms y, si se agota la reserva, solo se dispone de 2 ms. Conviene repartir el trabajo entre varios fotogramas. |
| Reserva de memoria para arreglos grandes en cada fotograma | La memoria ocupada aumenta y no se devuelve. Es preferible reservarla una vez y reutilizar los arreglos. |
| Muchas llamadas a Unity o CVR por comportamiento en cada fotograma | Cada llamada tiene el costo de acceder al juego. Conviene guardar los valores para reutilizarlos y agrupar el trabajo en lotes (véase [Rendimiento](performance.md)). |
| Consulta de todos los jugadores en cada fotograma | El script puede mantener su propia lista a partir de `OnPlayerJoined` y `OnPlayerLeft`. |
| Envío del estado en cada fotograma | Conviene enviarlo cuando cambia y mantener un tamaño reducido para los mensajes frecuentes. |

## Páginas relacionadas [#related]

[Rendimiento](performance.md) explica cómo ajustarse al presupuesto de cómputo, [Ciclo de vida durante la ejecución](runtime-lifecycle.md) enumera las llamadas que consumen parte de ese presupuesto y [Errores de compilación y depuración](errors-and-debugging.md) muestra los mensajes que aparecen en el registro por estos límites.
