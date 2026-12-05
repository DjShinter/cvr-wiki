---
title: Historial de cambios del CCK con WASM
description: Historial completo del CCK con WASM de CVR, desde la primera versión preliminar de prueba hasta 4.0.3-Preview.2-WASM, contrastado con los paquetes publicados.
tags: [wasm, changelog, history]
sourceHash: "52a770a7f377"
---

Aquí se recogen todas las versiones del CCK con WASM de CVR publicadas en la rama de pruebas cerradas, desde `Preview.N-WASM.M` y `Release-WASM.M` hasta `4.0.2 Preview.N` y `4.0.3` (la última es `4.0.3-Preview.2-WASM`). En 4.0.2 Preview.3 se reescribieron las clases de enlace y se perdió la compatibilidad con el contenido compilado antes del cambio. Lee esa entrada antes de actualizar.

Cada entrada recoge el historial de cambios que publicó el equipo y el ID de compilación de Steam, si se conoce. Se omiten las claves de las ramas de Steam y se conservan los nombres de las ramas y los ID de compilación. Las entradas marcadas con **[verificado]** o **[no publicado]** recogen observaciones obtenidas al contrastar el contenido de los paquetes con los anuncios del equipo en el chat.

## Versiones

| Página | Versiones incluidas |
| --- | --- |
| [Versiones de CCK 4.0.3](./4-0-3.md) | 4.0.3-Preview.2-WASM (la más reciente) |
| [Versiones de CCK 4.0.2](./4-0-2.md) | De Preview.1 a Preview.3-Wasm.44 |
| [Versiones de CCK 4.0.1](./4-0-1.md) | De Release-WASM.35 a Release-WASM.38 |
| [Versiones de lanzamiento de CCK 4.0.0](./4-0-0-release.md) | De Release-WASM.28 a Release-WASM.34 |
| [Versiones preliminares de CCK 4.0.0](./4-0-0-preview.md) | De Preview.11.WASM.1 a Preview.27-WASM.27 |

## Cambios principales

| Versión | ID de compilación | Cambios principales |
| --- | --- | --- |
| Preview.11.WASM.1 | Sin ID | Primera versión. Descarga automática del módulo Wasm y llamadas a métodos de WASM mediante `[ExternallyVisible]`. |
| Preview.11-WASM.2 | Sin ID | Pruebas locales, corrección de las pruebas en Play Mode y opción de menú para crear un WasmBehaviour. |
| Preview.11-WASM.3 | Sin ID | Ya funcionan las llamadas a métodos entre Interactable y WASM en ambos sentidos. |
| Preview.11-WASM.4 | 20022802 | Se incorporaron cambios de develop y se corrigió la inicialización de `WasmScriptingBridge`. |
| Preview.11-WASM.5 | 20023329 | Se conectaron los eventos `OnBecameVisible/Invisible` y se añadió `GetPosition/GetRotation` a LocalPlayer. |
| Preview.11-WASM.6 | Sin ID | Se corrigió la corrupción de mapas de luz al compilar mundos. Se añadió un descriptor de proyecto y se abrió la posibilidad de usar Linux. |
| Preview.12-WASM.8 | Sin ID | Se incorporó el componente `CCKWasmProjectDescriptor` y una opción para mostrar más detalles al compilar Wasm. |
| Preview.12-WASM.9 | Sin ID | Se volvieron a generar los archivos de enlace. |
| Preview.12-WASM.10 | (NAK 20249206) | Propiedades `Get/Set` de LocalPlayer y correcciones en el generador de código fuente. |
| Preview.12-WASM.12 | Sin ID | Eventos de portal y enlaces de `CustomRenderTexture`, `Texture2DArray` y `Texture3D`. Inicialización de WasmBehaviour sin reflexión. |
| Preview.12-WASM.13 | 20599241 | Se corrigió la serialización de `List<Object>` y `List<WasmBehaviour>`. |
| Preview.12-WASM.14 | 20599241 | **Se introdujo el sistema de permisos.** Las excepciones de los enlaces se envían a la máquina virtual. Se añadió la serialización de estructuras. |
| Preview.12-WASM.15 | Sin ID | Los atributos del editor se omiten en el módulo WASM salvo si se define el símbolo `UNITY_EDITOR_ATTRIBUTES`. |
| Preview.13-WASM.16 | 20913710 | `WasmBehaviour` con `Instantiate`, `AddComponent` y `GetComponent`. API de entrada de CVR. Creación de la carpeta de FileStorage. |
| Preview.13-WASM.17 | 20940079 | Se corrigieron las entradas de VR y un puntero nulo al acceder a un archivo con FileStorage. |
| Preview.13-WASM.18 | 21097861 | Enlaces de `GraphicsBuffer`, `GeometryUtility` y `CVRCamera`. Símbolos de contexto de contenido para scripts. |
| Preview.13-WASM.18.1 | Sin ID | Se corrigió un conflicto con el ensamblado Newtonsoft.Json. |
| Preview.16-WASM.18.1 | Sin ID | Se corrigió la subida de contenido con versiones de Unity 2022. |
| Preview.16-WASM.19 | Sin ID | Se añadió `Unity.Mathematics`. Tipos serializables repartidos en varias declaraciones parciales y comportamientos sin reflexión. |
| Preview.16-WASM.20 | Sin ID | Cadenas de herencia hasta WasmBehaviour y correcciones para que `Object.Instantiate` funcione sin reflexión. |
| Preview.16-WASM.20.1 | Sin ID | Se corrigieron los eventos del juego. |
| Preview.16-WASM.20.2 | Sin ID | Se corrigieron todos los eventos de WasmBehaviour. |
| Preview.16-WASM.21 | Sin ID | Se rehízo la serialización y se añadió un entorno de pruebas. Serialización de UnityEvent en WasmBehaviour. |
| Preview.22-WASM.22 | 22346714 | **API `WorldPermissions`.** Username y UserId pasan a requerir el permiso de identidad del usuario. Se rehízo el gestor de referencias. La interrupción por épocas sustituye al sistema de combustible. |
| Preview.27-WASM.23 | 22724834 | API para excluir capas de las colisiones de objetos generables. |
| Preview.27-WASM.24 | 22727107 | API `WasmUtils` para consultar el contexto. Unity registra las excepciones de los enlaces. |
| Preview.27-WASM.25 | 22791065 | `IgnoreCollision`, `SetHeadHiddenCamera` y `Respawn` en LocalPlayer. API WorldSettings. Se quitaron las implementaciones vacías de permisos de FileStorage que ya no se usaban. |
| Preview.27-WASM.26 | 22792582 | `SetPositionAndRotation` y `SignalDiscontinuity` en LocalPlayer. Métodos de hora del servidor en Networking. |
| Preview.27-WASM.27 | 22810120 | **Cambio incompatible.** Las propiedades de las API de CVR pasan a ser métodos `Get*()`. Se habilitaron los enlaces de `CVR.Avatar`. Username ya no requiere el permiso de identidad del usuario. |
| Release-WASM.28 | Sin ID | **Primer CCK con WASM etiquetado como Release.** Todas las excepciones se envuelven en `ScriptException`, que incluye el archivo fuente, el número y una vista previa de la línea que falló y la pila de llamadas de cada fotograma. El módulo del entorno de ejecución pasó de 0.0.65 a 0.0.66. |
| Release-WASM.29 | Sin ID | Se corrigió un fallo en el manejo de excepciones en proyectos con mucho código. El módulo del entorno de ejecución pasó de 0.0.66 a 0.0.67. |
| Release-WASM.30 | Sin ID | Se corrigieron los tipos matemáticos de Unity. El módulo del entorno de ejecución pasó de 0.0.67 a 0.0.68. |
| Release-WASM.31 | 23402374 | **Primer cambio en la API disponible desde .28.** Se añadieron enlaces para `JointSpring`, `WheelCollider`, `WheelFrictionCurve`, `WheelHit` y el atributo `RequireComponent`. Se rehízo la reconexión de eventos de Unity para las propiedades del Behaviour de destino. El módulo del entorno de ejecución pasó de 0.0.68 a 0.0.71. |
| Release-WASM.32 | Sin ID | **La versión base del CCK pasó de 4.0.0 a 4.0.1.** Se rehízo el serializador para tratar correctamente los nulos aparentes de Unity y envolver las referencias con `.Value`. Nuevo generador de nombres de archivo para versiones preliminares (`PreviewNumber`). Se corrigió en `CVRLineRendererHelper` la etiqueta de `[AddComponentMenu]`. El módulo del entorno de ejecución pasó de 0.0.71 a 0.0.72. |
| Release-WASM.33 | Sin ID | **Corrección urgente.** En el serializador, el `return` al encontrar un valor nulo pasó a ser `continue`. Las listas con un elemento nulo se truncaban ahí, lo que dañaba los datos guardados sin avisar. El procesador de compilación serializa cada `WasmBehaviour` una sola vez en un diccionario, antes de procesar cada destino. Solo cambia el editor del CCK. El módulo del entorno de ejecución sigue en 0.0.72. |
| Release-WASM.34 | Sin ID | Las referencias a `AnimationCurve` y `Gradient` se conservan al serializar `WasmBehaviour`. El módulo del entorno de ejecución pasó de 0.0.72 a 0.0.73. |
| Release-WASM.35 | Sin ID | El nombre del archivo pasa a indicar `4.0.1`. El procesador de compilación conserva el componente original hasta reasignar las referencias. Se corrigió el índice de los campos de UnityEvent. |
| Release-WASM.36 | Sin ID | **Cambio incompatible en el código fuente.** Los miembros de movimiento de `LocalPlayer` pasan a la nueva API `LocalPlayer.CharacterController` (unos 140 miembros). Módulo del entorno de ejecución 0.0.75. |
| Release-WASM.38 | Sin ID | **Cambio incompatible en el código fuente.** `BufferReaderWriter` se divide en `BufferReader` y `BufferWriter`, con un nuevo formato de transmisión. Se cuadruplicó el presupuesto de red. Funciones de devolución de llamada de renderizado de cámara. Se eliminó `GetComponent(string)`. Módulo del entorno de ejecución 0.0.81. |
| 4.0.2 Preview.1 | 24425111 | CCK 4.0.2 con `CCK_WASM_` en el nombre del archivo. Enlaces del menú desplegable y el campo de entrada de TMP y de `Selectable`, `Slider` y `Toggle` de UGUI. Se quitaron las antiguas funciones del anfitrión de `LocalPlayer`. Se añadió `CVRContentPlacard` y se reforzaron las comprobaciones de FileStorage. |
| 4.0.2 Preview.2 | 25082814 | Cambios solo en el CCK. Compilar mundos ya no requiere el modo de serialización Force Text. Se pueden clonar los datos de iluminación de escenas binarias. |
| 4.0.2 Preview.3 | 25084587 | **Cambio incompatible por la reescritura de las clases de enlace.** Enlazadores separados para mundos y objetos generables, nuevos nombres para todas las funciones del anfitrión, cadenas UTF-8, referencias con versión, presupuesto de cómputo, protecciones y un enlace de Wasmtime compilado por CVR. Debes volver a compilar el contenido que ya subiste. |
| 4.0.2 Preview.3-Wasm.44 | 25090977 | **Cambio incompatible para objetos generables.** `GameObject.AddComponent` pasa a ser exclusivo de mundos. Regresa `RenderParams` (solo para mundos). Se corrigió `TriggerScriptEvent` con un argumento de objeto. Módulo del entorno de ejecución 0.0.86. |
| 4.0.3-Preview.2-WASM | Sin registro | CCK 4.0.3, con los mismos enlaces. Entradas de expresión y validación del seguimiento facial, comprobación de Animator Update Mode, nuevos tipos de Parameter Stream, comprobaciones más estrictas de errores de compilación de WASM y reescritura de FileStorage solo en la copia del CCK. El módulo del entorno de ejecución sigue en 0.0.86. |

Todas las versiones `Preview.27-WASM.2x` salieron en la rama `feature_wasm` de Steam. Las anteriores se publicaron antes de concentrar las pruebas en esa rama. `Release-WASM.28` fue la primera versión en quitar el prefijo `Preview.N` del nombre del archivo (`CCK_4.0.0_Release-WASM.28.unitypackage`). Así se dejó de presentar como versión preliminar, aunque las API seguían en fase de diseño. A partir de Release-WASM.35, el nombre de archivo incluye `4.0.1`. La serie 4.0.2 volvió a usar nombres de versión preliminar, primero como `CCK_WASM_4.0.2_Preview.N.unitypackage` y luego como `CCK_4.0.2_Preview.3-Wasm.44.unitypackage`. A partir de Release-WASM.34, el equipo dejó de publicar las notas de cambios, así que las entradas correspondientes se basan en el contenido de los paquetes. El archivo histórico no contiene ningún paquete `Release-WASM.37`.

## Versiones del cliente sin un paquete de CCK

Estas versiones del cliente de `feature_wasm` se anunciaron sin un paquete nuevo del CCK. La columna CCK indica el paquete con el que debías usarlas.

| Fecha del anuncio | ID de compilación | CCK | Cambios |
| --- | --- | --- | --- |
| 2025-10-08 | 20308432 | Preview.12-WASM.12 | Registros de inicialización de WasmVM más claros. Carga experimental de módulos desde la caché en Wine y Proton. Si falla la creación de una instancia de WasmBehaviour, ahora se desactiva solo ese comportamiento y el resto de la máquina virtual sigue funcionando. |
| 2025-10-30 | 20596438 | Preview.12-WASM.13 | Serialización de arreglos, listas, enumeraciones y WasmBehaviour, al igual que en Unity. Ahora debes declarar los WasmBehaviour como `partial` y volver a compilarlos. |
| 2025-11-11 | 20735372 | Preview.12-WASM.13 | Se corrigió un fallo por el que `GetAllPlayers` añadía indebidamente al jugador local al final de la lista. |
| 2025-11-16 | 20813500 | Preview.12-WASM.14 | Cada llamada a `Object.Instantiate` aplica ahora el filtro de componentes y UnityEvent. |
| 2025-11-16 | 20814765 | Preview.12-WASM.15 | Se corrigió una fuerte caída de rendimiento al envolver miles de componentes en el sistema de contextos de scripts. |
| 2025-11-18 | 20839005 | Preview.12-WASM.15 | Ahora se comprueba que los objetos que se pasan como parámetros de un método tengan el alcance correcto. |
| 2025-11-19 | 20862983 | Preview.12-WASM.15 | Los objetos de Unity creados durante la ejecución (con un constructor o con `Object.Instantiate`) se destruyen junto con el contenido. Una segunda versión de ese día también aplicó este comportamiento a `.materials` y `.mesh`. |
| 2026-04-10 | 22729983 | Preview.27-WASM.24 | Se pueden ajustar los permisos de enlace por miembro. Se corrigieron los enlaces de `GetComponent` en el contexto de propietario Any. Los enlaces de solo lectura de `Transform` y `Camera` ya se pueden usar con el alcance Any. |
| 2026-05-15 | 23246067 | Release-WASM.30 | Al día con la última compilación nocturna. |
| 2026-05-25 | 23391138 | Release-WASM.30 | Al día con la última compilación nocturna. La máquina virtual también acelera la búsqueda del índice de cada objeto. |
| 2026-06-19 | 23814647 | Release-WASM.34 | Al día con la última versión estable. |
| 2026-06-30 | 23975742 | Release-WASM.34 | Al día con la última versión estable. |
| 2026-08-07 | 24597916 | 4.0.2 Preview.1 | Se sincronizó con la rama pública de scripting. |
| 2026-08-29 | 24982377 | 4.0.2 Preview.1 | Se compiló con GS2, así que no puedes unirte a jugadores de otras ramas. |
| 2026-11-02 | 26382578 | 4.0.2 Preview.3-Wasm.44 | Se volvió a compilar con los últimos cambios de develop (GS2). Muestra la pantalla de inicio de Unity. |
| 2026-11-24 | Sin publicar | 4.0.2 Preview.3-Wasm.44 | Se sincronizó con `public-scripting` para GS2. Debes volver a compilar el contenido que compilaste antes del cambio en las clases de enlace de 4.0.2. |
| 2026-11-27 | Sin publicar | 4.0.2 Preview.3-Wasm.44 | Se sincronizó con la última compilación nocturna. Se añadieron enlaces temporales de WASM para los elementos de Unity 2022 que se retiraron al actualizar el cliente a Unity 6. |

## Notas

Las secciones **Anuncio del equipo** citan los anuncios del canal de pruebas cerradas de CVR tal como aparecieron al publicarse cada versión. El CCK con WASM carece de un archivo oficial con el historial de cambios, así que esos anuncios son el único registro cronológico.

Las etiquetas **[verificado]**, **[no publicado]** y **[corrección]** indican observaciones basadas en los paquetes publicados y en la versión actual del juego. Si un anuncio difiere del contenido publicado, se da prioridad al contenido y se indica la discrepancia. Se omiten deliberadamente las claves de las ramas de Steam. Se conservan los nombres de las ramas (`WASM`, `NAK`, `feature_wasm`) y los ID de compilación.

## Temas relacionados

[Convenciones de la API](../api-conventions.md) describe cómo quedó la API tras estos cambios. [Arquitectura](../architecture.md) muestra cómo funciona el entorno de ejecución actual. El [validador](../validator.mdx) te permite comprobar scripts de forma interactiva con el catálogo actual de enlaces de la API.
