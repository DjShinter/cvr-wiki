---
title: Límites
description: Límites de tiempo, memoria, almacenamiento y ancho de banda de los scripts de WASM en CVR, restricciones de las llamadas a Unity y funciones de WASM desactivadas.
tags: [wasm, limits]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "f2b068243c8b"
---

Cada llamada a un script dispone de un presupuesto en milisegundos que se asigna a partir de la reserva de tiempo de cómputo de su máquina virtual (VM). En un mundo se asignan de 10 a 200 ms por llamada a partir de una reserva de 10 s, mientras que en un prop o un avatar se asignan de 2 a 50 ms a partir de una reserva de 0,5 s. Si una llamada supera el presupuesto, se interrumpe con un fallo de WASM (trap). Las clases de protección restringen las llamadas a Unity que implican más riesgo, la cuota predeterminada de almacenamiento es de 4 MB por mundo y el tráfico de red se limita a 8 KB/s por VM.

## Presupuesto de cómputo [#compute-budget]

El control del presupuesto está en `WasmScripting.WasmVM` (`StartEpochTimer` y `StopEpochTimer`). Los nombres de la tabla corresponden a variables locales de la copia de la clase que incluye el CCK.

Cada `WasmVM` mantiene una reserva de tiempo de cómputo que se mide en milisegundos. Antes de cada llamada, la VM repone la reserva de acuerdo con el tiempo real transcurrido desde la llamada anterior, sin superar su capacidad. El presupuesto de la llamada se calcula a partir del saldo disponible, ajustado a un mínimo y un máximo. Al regresar de la llamada, la VM descuenta el tiempo que esta haya consumido.

| Ajuste | VM de un mundo | VM de un prop o avatar |
| --- | --- | --- |
| `maxBucketCapacity` | 10000 ms | 500 ms |
| `bucketFillRate` | 200 ms por segundo | 50 ms por segundo |
| `minEpochTime` (mínimo por llamada) | 10 ms | 2 ms |
| `maxEpochTime` (máximo por llamada) | 200 ms | 50 ms |

En promedio, un script de mundo puede usar 200 ms de cómputo por cada segundo de tiempo real (20 %), mientras que uno de prop o avatar dispone de 50 ms por segundo (5 %). Cuando el consumo supera ese ritmo, la reserva acaba por agotarse y las llamadas siguientes reciben solo el mínimo. Después del primer fotograma, el presupuesto de una llamada siempre queda entre el mínimo y el máximo, incluso si la reserva está vacía.

Hasta que termina el primer despacho de `PostFixedUpdate`, cada llamada dispone de toda la reserva y queda exenta del mínimo y el máximo habituales. Como la VM parte con la reserva llena, la preparación (`scripting_initialize`, `scripting_create_instance`, `scripting_deserialize_instance`) y el despacho de eventos del primer fotograma pueden consumir hasta 10 s en un mundo o 0,5 s en un prop o un avatar. El presupuesto se mide en tiempo real desde que la llamada entra en el módulo hasta que devuelve el control, por lo que el tiempo de ejecución de los enlaces del anfitrión también cuenta.

El hilo `WasmEpochTimer` de `WasmManager` hace cumplir el presupuesto. Cuando se agota el tiempo asignado, el hilo llama a `Engine.IncrementEpoch()`. Como el almacén de Wasmtime tiene un plazo de una época, la ejecución del módulo se interrumpe con un fallo de WASM en la siguiente comprobación de época.

### Efectos de un fallo de WASM [#what-a-trap-does]

El efecto depende del momento en que se produzca el fallo. Si ocurre durante la preparación (`CreateInstance` o `DeserializeInstance`), la VM captura y registra la excepción `TrapException` y establece `IsCrashed = true`, tras lo cual deja de recibir eventos.

Durante el despacho de eventos (`Update`, eventos de física, del juego o del script), `WasmVM` deja que la excepción se propague en esta versión del juego. El fallo queda registrado en Unity y la VM sigue recibiendo eventos, por lo que, si un script excede el presupuesto en cada fotograma, también se produce un fallo de WASM en cada uno.

Para detener deliberadamente una VM, el script puede llamar a `WasmUtils.CrashVM()` (`WasmUtils_fn_CrashVM_1`), que marca la máquina virtual como fallida.

### Frecuencia variable de FixedUpdate [#variable-fixedupdate-rate]

En ChilloutVR, `Time.fixedDeltaTime` se ajusta a la frecuencia de actualización de la pantalla del usuario y, por tanto, puede variar de un cliente a otro. Para obtener el intervalo efectivo, el script debe leer `Time.fixedDeltaTime`, pues el valor predeterminado de Unity (`0.02`) no siempre coincide con el del cliente.

## Configuración de funciones de WASM [#wasm-feature-flags]

La configuración de estas funciones se establece en `WasmManager.Awake()`.

| Función | Activación |
| --- | --- |
| Interrupción por épocas | Activada |
| Tipos de referencia | Activados |
| Varios valores de retorno | Activados |
| Operaciones de memoria en bloque | Activadas |
| Información de depuración | Activada |
| SIMD | Activado |
| Excepciones de WASM | Activadas mediante `WithWasmExceptions(true)` en la configuración de `CVR.Wasmtime` |
| Hilos | Sin activar |

## Memoria [#memory]

Como el juego no fija un límite de memoria ni configura un limitador para el almacén de Wasmtime, se aplican los valores predeterminados de Wasmtime. Si `memory.grow` aumenta la memoria sin control, el crecimiento queda sujeto únicamente a los límites de Wasmtime y del proceso anfitrión.

## Protecciones [#guards]

Los enlaces generados canalizan el acceso a varios miembros de Unity a través de clases de protección del espacio de nombres `WasmScripting`, de las que el CCK incluye copias. Si se infringe una restricción, la protección lanza `InvalidOperationException`, que el script recibe como una excepción ordinaria.

| Clase de protección | Restricciones y comportamiento |
| --- | --- |
| `WasmTextureGuards` | Admite hasta 16384 por eje y 1 GiB por textura, incluidas las texturas de renderizado. Impide la creación de texturas sin inicializar (`createUninitialized: true`) y registra las texturas que devuelve `RenderTexture.GetTemporary` para liberarlas cuando se descarga el mundo. |
| `WasmShaderGuards` | `Shader.SetGlobal*` solo admite los ID que devuelve `Shader.PropertyToID` para nombres de propiedad que empiezan por `_CCK`, `_AudioTexture` o `_Udon`. Al descargar el mundo, se restablecen las propiedades globales en las que se ha escrito. |
| `WasmGlobalStateGuards` | Limita a 1000 la magnitud de `Physics.gravity` y `Physics2D.gravity`, ajusta la distancia de las sombras al intervalo de 0 a 10000 y los puntos de división de las cascadas al de 0 a 1. Los valores deben ser finitos. La clase registra los datos de mallas de navegación, los enlaces y los ajustes de agentes que crean los scripts. |
| `WasmEngineGuards` | `Light.cullingMask` excluye siempre las capas 13 a 15 (máscara `57344`). `AudioClip.Create` admite de 1 a 8 canales y de 1000 a 192000 Hz, y el producto del número de muestras por el de canales no puede superar 48 000 000. `AddComponent<AudioSource>` envía la fuente de audio al grupo SFX del mezclador del mundo, y `Destroy` retira el objeto de la lista de limpieza del contenido. |
| `WasmInputGate` | `Input.GetKey`, `GetAxis`, `GetMouseButton` y otros métodos de entrada devuelven sus valores predeterminados mientras `WasmInputGate.BlockInput` esté activo. |

Al descargarse un mundo, `WorldManager` llama a `WasmGlobalStateGuards.RestoreAll()` para restablecer `Time.timeScale` a 1 y la gravedad a `(0, -9.81, 0)`. La llamada también restaura las máscaras de colisión de las capas 2D y los ajustes de sombras, y elimina los datos de mallas de navegación, los enlaces y los ajustes de agentes que creó el script.

La mayoría de los miembros sujetos a estas protecciones son exclusivos de mundos y figuran como tales en [Arquitectura](architecture.md#what-only-the-world-linker-has).

## Almacenamiento de archivos [#file-storage]

La API completa se describe en [Almacenamiento de archivos](file-storage.md). Sus límites se resumen en la tabla.

| Límite | Valor |
| --- | --- |
| Cuota predeterminada | Cada mundo dispone de `4194304` bytes (4 MB) según `WorldPermissions.FileStorageStorageLimit`. El usuario puede modificar la cuota en la página de permisos del mundo. |
| Permiso | La API necesita el permiso del mundo `FileStorageApiAllowed` y solo está disponible en el enlazador de mundos. En la versión actual del juego, la creación de archivos también requiere `FileStorageReadRawFiles`. |
| Longitud de los nombres y número de archivos | `MaxFileNameCharacterLimit` limita el nombre a 100 caracteres y `MaxFileLimit` limita el total a 1000 archivos (`FileStorageManager`). Antes de comprobar la longitud, se eliminan los caracteres que devuelve `Path.GetInvalidFileNameChars()`. |

## Red [#networking]

Las constantes de la tabla se definen en `WasmNetworkManager`. La página de [Red](networking.md) explica cómo intervienen en la cola de envío y en la agrupación de mensajes en lotes.

| Constante | Valor | Efecto |
| --- | --- | --- |
| `MaxBytesPerSecond` | 8192 | Tasa de envío sostenida de cada VM. El contador de bytes enviados baja a ese ritmo. |
| `MaxBytesSendSpike` | 32768 | El lote queda en espera mientras su envío suponga rebasar este valor en el contador. |
| `MaxBytesQueued` | 262144 | Se descarta cualquier mensaje que haga que la cola de la VM supere este valor. |
| `MaxBatchBytes` | 8128 | Tamaño máximo de un lote. Como el mensaje y sus 15 bytes de cabecera deben caber en el mismo lote, se descartan los mensajes con más de 8113 bytes de datos. |

## Costo de la primera compilación y carga [#startup-cost]

Durante la primera compilación en un equipo, el CCK descarga el SDK de .NET, WASI SDK y el módulo WASM del CCK en la carpeta de herramientas de compilación de CVR. Las compilaciones posteriores reutilizan esos recursos. En el cliente, la primera carga compila el módulo y guarda una copia serializada en la caché, por lo que en las cargas posteriores basta con deserializar esa copia, una operación mucho más rápida.

## Prácticas que conviene evitar [#things-to-avoid]

| Práctica | Motivo y alternativa |
| --- | --- |
| Bucles largos en un solo evento | En props y avatares, el máximo por llamada es de 50 ms y, si se agota la reserva, el presupuesto baja a 2 ms. |
| Asignación de memoria para arreglos grandes en cada fotograma | La memoria del módulo puede crecer, pero nunca disminuye. |
| Demasiadas llamadas al anfitrión por comportamiento en cada fotograma | Cada llamada pasa del módulo al anfitrión. Conviene guardar los valores para reutilizarlos y agrupar el trabajo en lotes. |
| Consulta de todos los jugadores en cada fotograma | El script puede mantener una lista de jugadores a partir de `OnPlayerJoined` y `OnPlayerLeft`. |

## Código de referencia [#source]

| Tipo | Responsabilidad |
| --- | --- |
| `WasmVM` | Gestión de la reserva de tiempo de cómputo y de los fallos de WASM. |
| `WasmManager` | Configuración de funciones de WASM y gestión del hilo del temporizador de épocas. |
| `WasmTextureGuards`, `WasmScripting.WasmShaderGuards`, `WasmScripting.WasmGlobalStateGuards`, `WasmScripting.WasmEngineGuards`, `WasmScripting.WasmInputGate` | Restricciones y protecciones de las API. |
| `WasmNetworkManager` | Constantes de red. |
| `FileStorageManager` | Límites del número de archivos y de la longitud de sus nombres. |

## Páginas relacionadas [#related]

[Arquitectura](architecture.md) sitúa el temporizador y los enlazadores, y [Ciclo de vida durante la ejecución](runtime-lifecycle.md) enumera las llamadas cuyo tiempo se descuenta de la reserva. [Rendimiento](performance.md) explica cómo ajustar el trabajo al presupuesto disponible.
