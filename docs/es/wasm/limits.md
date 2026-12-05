---
title: Límites
description: Cuánto tiempo, memoria, almacenamiento y ancho de banda tiene un script de WASM en CVR, qué llamadas de Unity tienen límites y qué funciones de WASM están desactivadas.
tags: [wasm, limits]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "f2b068243c8b"
---

Cada llamada al script tiene un presupuesto en milisegundos que sale de la reserva de tiempo de cómputo de su máquina virtual (VM). Un mundo recibe de 10 a 200 ms por llamada de una reserva de 10 s. Los objetos generables y los avatares reciben de 2 a 50 ms de una reserva de 0,5 s. Si una llamada supera su presupuesto, se interrumpe con un fallo de WASM (trap). Las clases de protección limitan las llamadas de Unity de mayor riesgo, el almacenamiento de archivos es de 4 MB por mundo de forma predeterminada y el tráfico de red tiene un límite de 8 KB/s por VM.

## Presupuesto de cómputo

La lógica está en `WasmScripting.WasmVM` (`StartEpochTimer`, `StopEpochTimer`). La copia de la clase del CCK usa las variables locales de la tabla.

Cada `WasmVM` lleva una reserva de tiempo de cómputo en milisegundos. Antes de una llamada, repone parte de la reserva según el tiempo real que haya transcurrido desde la última llamada, hasta alcanzar su capacidad. La llamada recibe el tiempo disponible en la reserva, ajustado a un mínimo y un máximo. Cuando termina, se descuenta el tiempo que consumió.

| Ajuste | VM de un mundo | VM de un objeto generable o avatar |
| --- | --- | --- |
| `maxBucketCapacity` | 10000 ms | 500 ms |
| `bucketFillRate` | 200 ms por segundo | 50 ms por segundo |
| `minEpochTime` (mínimo por llamada) | 10 ms | 2 ms |
| `maxEpochTime` (máximo por llamada) | 200 ms | 50 ms |

En la práctica, un script de mundo puede usar en promedio 200 ms de cómputo por segundo de tiempo real (20 %) y un script de objeto generable o avatar, 50 ms por segundo (5 %). Si consumes más, agotas la reserva y las llamadas siguientes solo reciben el mínimo. Pasado el primer fotograma, cada llamada recibe como mucho el máximo y como poco el mínimo, incluso si la reserva está vacía.

El primer fotograma es la excepción. Hasta que termina el primer despacho de `PostFixedUpdate`, se puede usar toda la reserva, sin aplicar el mínimo ni el máximo. Como la VM empieza con la reserva llena, la preparación (`scripting_initialize`, `scripting_create_instance`, `scripting_deserialize_instance`) y los eventos del primer fotograma pueden usar hasta 10 s en un mundo o 0,5 s en un objeto generable o avatar. El presupuesto mide el tiempo real desde que la llamada entra en el módulo hasta que regresa, así que el tiempo que pasa en los enlaces del anfitrión también cuenta.

El hilo `WasmEpochTimer` de `WasmManager` espera el tiempo asignado y después llama a `Engine.IncrementEpoch()`. El almacén tiene un límite de una época, así que el módulo se interrumpe con un fallo de WASM en su siguiente comprobación de época.

### Qué ocurre cuando hay un fallo de WASM

Depende del momento en que se produzca. Durante la preparación (`CreateInstance` o `DeserializeInstance`), la VM captura `TrapException`, la registra y establece `IsCrashed = true`. A partir de ahí, esa VM deja de recibir eventos.

Durante el despacho de eventos (`Update`, eventos de física, del juego o del script), `WasmVM` deja pasar la excepción en esta versión del juego. La excepción aparece en el registro de Unity y la VM sigue recibiendo eventos. Si un script se pasa de tiempo en cada fotograma, se producirá un fallo de WASM en cada fotograma.

Si quieres detener una VM a propósito, `WasmUtils.CrashVM()` (`WasmUtils_fn_CrashVM_1`) la marca como fallida.

### Frecuencia variable de FixedUpdate

En CVR, `Time.fixedDeltaTime` sigue la frecuencia de actualización de la pantalla del usuario, así que puede variar entre clientes. Lee `Time.fixedDeltaTime` para obtener el valor real, ya que el valor predeterminado de Unity es `0.02`.

## Indicadores de funciones de WASM

`WasmManager.Awake()` configura estas funciones.

| Función | Estado |
| --- | --- |
| Interrupción por épocas | Activada |
| Tipos de referencia | Activados |
| Varios valores de retorno | Activados |
| Operaciones de memoria en bloque | Activadas |
| Información de depuración | Activada |
| SIMD | Activado |
| Excepciones de WASM | Activadas (`WithWasmExceptions(true)` en la configuración de `CVR.Wasmtime`) |
| Hilos | Desactivados |

## Memoria

El juego no configura un límite de memoria ni un limitador para el almacén, así que se aplican los valores predeterminados de Wasmtime. Si `memory.grow` hace crecer la memoria sin control, solo la frenan los límites de Wasmtime y los del proceso anfitrión.

## Protecciones

Los enlaces generados hacen que varios miembros de Unity pasen por clases de protección del espacio de nombres `WasmScripting`. El CCK incluye copias de esas clases. Si una llamada incumple una restricción, lanza `InvalidOperationException`, que tu script recibe como cualquier otra excepción.

| Protección | Qué restringe |
| --- | --- |
| `WasmTextureGuards` | El límite es de 16384 por eje y de 1 GiB por textura, incluidas las texturas de renderizado. La protección impide crear texturas sin inicializar (`createUninitialized: true`). Registra las texturas que devuelve `RenderTexture.GetTemporary` y las libera al descargar el mundo. |
| `WasmShaderGuards` | `Shader.SetGlobal*` solo acepta los ID de propiedad que devuelve `Shader.PropertyToID` para nombres que comienzan con `_CCK`, `_AudioTexture` o `_Udon`. Los valores globales que se modificaron se restablecen al descargar el mundo. |
| `WasmGlobalStateGuards` | La magnitud de `Physics.gravity` y `Physics2D.gravity` tiene un máximo de 1000. La distancia de las sombras se ajusta al intervalo de 0 a 10000, y los puntos de división de las cascadas al de 0 a 1. Los valores deben ser finitos. La protección registra los datos de la malla de navegación, los enlaces y los ajustes de agentes que crean los scripts. |
| `WasmEngineGuards` | `Light.cullingMask` siempre quita las capas 13 a 15 (máscara `57344`). `AudioClip.Create` requiere de 1 a 8 canales, una frecuencia de 1000 a 192000 Hz y un máximo de 48 000 000 para el producto de las muestras por los canales. `AddComponent<AudioSource>` dirige la fuente al grupo SFX del mezclador del mundo. `Destroy` quita el objeto de la lista de limpieza del contenido. |
| `WasmInputGate` | `Input.GetKey`, `GetAxis`, `GetMouseButton` y otros métodos de entrada devuelven valores predeterminados mientras `WasmInputGate.BlockInput` esté activo. |

Al descargar un mundo, `WorldManager` llama a `WasmGlobalStateGuards.RestoreAll()`. La llamada restablece `Time.timeScale` a 1 y la gravedad a `(0, -9.81, 0)`, restaura las máscaras de colisión de capas 2D y los ajustes de sombras, y quita los datos de la malla de navegación, los enlaces y los ajustes de agentes que creó el script.

La mayoría de los miembros con protecciones son exclusivos de mundos. Puedes verlos en [Arquitectura](architecture.md#what-only-the-world-linker-has).

## Almacenamiento de archivos

Consulta la API completa en [Almacenamiento de archivos](file-storage.md). La tabla recoge sus límites.

| Límite | Valor |
| --- | --- |
| Cuota predeterminada | `4194304` bytes (4 MB) por mundo (`WorldPermissions.FileStorageStorageLimit`). El usuario puede cambiar la cuota en la página de permisos del mundo. |
| Permiso | La API requiere el permiso de mundo `FileStorageApiAllowed` y solo existe en el enlazador de mundos. En la versión actual del juego, crear archivos también requiere `FileStorageReadRawFiles`. |
| Nombres y cantidad de archivos | `MaxFileNameCharacterLimit` fija un máximo de 100 caracteres y `MaxFileLimit`, de 1000 archivos (`FileStorageManager`). Los caracteres que devuelve `Path.GetInvalidFileNameChars()` se quitan antes de comprobar la longitud. |

## Red

Estas constantes son de `WasmNetworkManager`. Consulta [Red](networking.md) para ver cómo se aplican a la cola y a los lotes de mensajes.

| Constante | Valor | Significado |
| --- | --- | --- |
| `MaxBytesPerSecond` | 8192 | Tasa de envío sostenida por VM. El contador de bytes enviados disminuye a este ritmo. |
| `MaxBytesSendSpike` | 32768 | El lote se retiene mientras enviarlo haga que el contador supere este valor. |
| `MaxBytesQueued` | 262144 | Se descartan los mensajes que harían que la cola de la VM supere este valor. |
| `MaxBatchBytes` | 8128 | Tamaño máximo de un lote. Un mensaje y sus 15 bytes de cabecera deben caber en él. Se descartan los mensajes que llevan más de 8113 bytes de datos. |

## Costo de inicio

En la primera compilación de un equipo, el CCK descarga el SDK de .NET, WASI SDK y el módulo WASM del CCK en la carpeta de herramientas de compilación de CVR. Las compilaciones siguientes los reutilizan. El cliente hace algo parecido. La primera vez que carga un módulo, lo compila y guarda una copia serializada en la caché. Después deserializa esa copia, lo cual es mucho más rápido.

## Qué evitar

| Evita | Motivo y alternativa |
| --- | --- |
| Bucles largos en un solo evento | En objetos generables y avatares, una llamada tiene un límite estricto de 50 ms. Si agotas la reserva, solo tienes 2 ms. |
| Reservar memoria para arreglos grandes en cada fotograma | La memoria del módulo crece y nunca se reduce. |
| Hacer muchas llamadas al anfitrión por comportamiento en cada fotograma | Cada llamada cruza del módulo al anfitrión. Guarda los valores en caché y agrupa el trabajo en lotes. |
| Consultar a todos los jugadores en cada fotograma | Mantén tu propia lista con `OnPlayerJoined` y `OnPlayerLeft`. |

## Código de referencia

| Tipo | Qué abarca |
| --- | --- |
| `WasmVM` | Reserva de tiempo de cómputo y manejo de fallos de WASM. |
| `WasmManager` | Indicadores de funciones y el hilo del temporizador de épocas. |
| `WasmTextureGuards`, `WasmScripting.WasmShaderGuards`, `WasmScripting.WasmGlobalStateGuards`, `WasmScripting.WasmEngineGuards`, `WasmScripting.WasmInputGate` | Protecciones. |
| `WasmNetworkManager` | Constantes de red. |
| `FileStorageManager` | Límites de cantidad de archivos y de longitud de los nombres. |

## Páginas relacionadas

[Arquitectura](architecture.md) muestra dónde están el temporizador y los enlazadores. [Ciclo de vida durante la ejecución](runtime-lifecycle.md) enumera las llamadas que consumen tiempo de la reserva y [Rendimiento](performance.md) explica cómo mantenerte dentro del presupuesto.
