---
title: Historial de cambios del CCK con WASM
description: "Historial completo del CCK de CVR WASM, desde la primera versión preliminar de pruebas hasta 4.0.3-Preview.2-WASM, cotejado con los paquetes publicados."
tags: [wasm, changelog, history]
sourceHash: "a7d52193b82d"
---

Aquí se recogen todas las versiones del CCK con WASM de CVR publicadas en la rama de pruebas cerradas, desde las series `Preview.N-WASM.M` y `Release-WASM.M` hasta `4.0.2 Preview.N` y `4.0.3`. La más reciente es `4.0.3-Preview.2-WASM`. La versión 4.0.2 Preview.3 introdujo una reescritura de las clases de enlace que rompe la compatibilidad con las builds de contenido anteriores. Conviene consultar esa entrada antes de actualizar.

Cada entrada recoge las notas de cambios publicadas por el equipo de desarrollo y el ID de compilación de Steam, cuando está disponible. Se omiten las claves de acceso a las ramas de Steam y se conservan los nombres de las ramas y los ID de compilación. Las etiquetas **[verificado]** y **[no publicado]** señalan observaciones obtenidas al comparar el contenido de los paquetes con los anuncios del equipo en el chat.

## Versiones [#versions]

| Página | Versiones incluidas |
| --- | --- |
| [Versiones 4.0.3](./4-0-3.md) | 4.0.3-Preview.2-WASM (la más reciente) |
| [Versiones 4.0.2](./4-0-2.md) | De Preview.1 a Preview.3-Wasm.44 |
| [Versiones 4.0.1](./4-0-1.md) | De Release-WASM.35 a Release-WASM.38 |
| [Versiones 4.0.0 Release](./4-0-0-release.md) | De Release-WASM.28 a Release-WASM.34 |
| [Versiones 4.0.0 Preview](./4-0-0-preview.md) | De Preview.11.WASM.1 a Preview.27-WASM.27 |

## Cambios principales [#at-a-glance]

| Versión | ID de compilación | Cambio principal |
| --- | --- | --- |
| Preview.11.WASM.1 | Sin ID | Primera versión. Descarga automática del módulo WASM y llamadas a métodos de WASM mediante `[ExternallyVisible]`. |
| Preview.11-WASM.2 | Sin ID | Corrección de las pruebas locales y en Play Mode. Opción de menú para crear un WasmBehaviour. |
| Preview.11-WASM.3 | Sin ID | Ya funcionan las llamadas a métodos entre Interactable y WASM. |
| Preview.11-WASM.4 | 20022802 | Incorporación de los cambios de develop y corrección de la inicialización de `WasmScriptingBridge`. |
| Preview.11-WASM.5 | 20023329 | Se conectan los eventos `OnBecameVisible/Invisible` y se añaden `GetPosition/GetRotation` a LocalPlayer. |
| Preview.11-WASM.6 | Sin ID | Corrección de la corrupción de datos de mapas de luz al compilar mundos. Se añade el descriptor del proyecto y posible compatibilidad con Linux. |
| Preview.12-WASM.8 | Sin ID | Se incluye el componente `CCKWasmProjectDescriptor` y una opción de registro detallado de la compilación de WASM. |
| Preview.12-WASM.9 | Sin ID | Regeneración de los enlaces de la API. |
| Preview.12-WASM.10 | (NAK 20249206) | Propiedades `Get/Set` de LocalPlayer y correcciones del generador de código fuente. |
| Preview.12-WASM.12 | Sin ID | Eventos de portal y enlaces para `CustomRenderTexture` / `Texture2DArray` / `Texture3D`. Inicialización de WasmBehaviour sin reflexión. |
| Preview.12-WASM.13 | 20599241 | Corrección de la serialización de `List<Object>` y `List<WasmBehaviour>`. |
| Preview.12-WASM.14 | 20599241 | **Introducción del sistema de permisos.** Las excepciones de los enlaces de la API se transmiten a la máquina virtual. Serialización de estructuras. |
| Preview.12-WASM.15 | Sin ID | Los atributos del editor se omiten del módulo WASM salvo que esté definido el símbolo `UNITY_EDITOR_ATTRIBUTES`. |
| Preview.13-WASM.16 | 20913710 | `WasmBehaviour` con `Instantiate`/`AddComponent`/`GetComponent`. API de entrada de CVR. Creación de carpetas de FileStorage. |
| Preview.13-WASM.17 | 20940079 | Corrección de las entradas de VR y de un fallo de puntero nulo en archivos de FileStorage. |
| Preview.13-WASM.18 | 21097861 | Enlaces para `GraphicsBuffer`, `GeometryUtility` y `CVRCamera`. Símbolos de compilación de scripts según el contexto de contenido. |
| Preview.13-WASM.18.1 | Sin ID | Corrección de un conflicto con el ensamblado Newtonsoft.Json. |
| Preview.16-WASM.18.1 | Sin ID | Corrección de las subidas de contenido en las versiones de Unity 2022. |
| Preview.16-WASM.19 | Sin ID | Se añade `Unity.Mathematics`. Tipos serializables con varias declaraciones parciales. Comportamiento sin reflexión. |
| Preview.16-WASM.20 | Sin ID | Cadenas de herencia de WasmBehaviour y correcciones de `Object.Instantiate` sin reflexión. |
| Preview.16-WASM.20.1 | Sin ID | Corrección de los eventos del juego. |
| Preview.16-WASM.20.2 | Sin ID | Corrección de todos los eventos de WasmBehaviour. |
| Preview.16-WASM.21 | Sin ID | Revisión de la serialización y sistema de pruebas. Serialización de UnityEvent en WasmBehaviour. |
| Preview.22-WASM.22 | 22346714 | **API `WorldPermissions`.** Username/UserId requieren el permiso User-Identity. Revisión de la gestión de referencias. Se pasa de limitar las instrucciones a usar la interrupción por épocas. |
| Preview.27-WASM.23 | 22724834 | API de exclusión de capas de colisión de props. |
| Preview.27-WASM.24 | 22727107 | API `WasmUtils` para consultas de contexto. Registro de excepciones de los enlaces de la API desde Unity. |
| Preview.27-WASM.25 | 22791065 | `IgnoreCollision`, `SetHeadHiddenCamera` y `Respawn` de LocalPlayer. API WorldSettings. Se eliminan las implementaciones vacías de permisos de FileStorage que ya no se usaban. |
| Preview.27-WASM.26 | 22792582 | `SetPositionAndRotation` y `SignalDiscontinuity` de LocalPlayer. Métodos de Networking para consultar la hora del servidor. |
| Preview.27-WASM.27 | 22810120 | **Cambio incompatible:** las propiedades de las API de CVR pasan a métodos `Get*()`. Se habilitan los enlaces de `CVR.Avatar`. Username deja de requerir el permiso User-Identity. |
| Release-WASM.28 | Sin ID | **Primera versión del CCK con WASM denominada Release.** Todas las excepciones se encapsulan en `ScriptException`, que indica el archivo y la línea de origen, muestra la línea que causó el fallo y la pila de llamadas por fotograma. El módulo del entorno de ejecución pasa de 0.0.65 a 0.0.66. |
| Release-WASM.29 | Sin ID | Se corrige el manejo de excepciones en proyectos con mucho código. El módulo del entorno de ejecución pasa de 0.0.66 a 0.0.67. |
| Release-WASM.30 | Sin ID | Se corrige el funcionamiento de los tipos matemáticos de Unity. El módulo del entorno de ejecución pasa de 0.0.67 a 0.0.68. |
| Release-WASM.31 | 23402374 | **Primer cambio en la API disponible desde .28.** Enlaces para `JointSpring`, `WheelCollider`, `WheelFrictionCurve`, `WheelHit` y el atributo `RequireComponent`. Se revisa la reconexión de eventos de Unity para las propiedades del Behaviour de destino. El módulo del entorno de ejecución pasa de 0.0.68 a 0.0.71. |
| Release-WASM.32 | Sin ID | **La versión base del CCK pasa de 4.0.0 a 4.0.1.** Revisión del serializador: manejo correcto de los nulos aparentes de Unity y referencias encapsuladas con `.Value`. Nuevo generador de nombres de archivos de versiones preliminares (`PreviewNumber`). Corrección de la etiqueta `[AddComponentMenu]` de `CVRLineRendererHelper`. El módulo del entorno de ejecución pasa de 0.0.71 a 0.0.72. |
| Release-WASM.33 | Sin ID | **Corrección urgente.** El serializador sustituye `return` por `continue` al encontrar un valor nulo, ya que las listas se truncaban en ese punto y se corrompían los datos guardados sin aviso. El procesador de compilación serializa previamente cada `WasmBehaviour` una sola vez en un diccionario, en lugar de hacerlo por cada destino. El cambio solo afecta al editor del CCK. El módulo del entorno de ejecución sigue en 0.0.72. |
| Release-WASM.34 | Sin ID | Se conservan las referencias a `AnimationCurve` y `Gradient` al serializar `WasmBehaviour`. El módulo del entorno de ejecución pasa de 0.0.72 a 0.0.73. |
| Release-WASM.35 | Sin ID | El nombre del archivo pasa a indicar `4.0.1`. El procesador de compilación conserva el componente original hasta que se reasignan las referencias. Corrección del índice de campos de UnityEvent. |
| Release-WASM.36 | Sin ID | **Cambio incompatible en el código fuente:** los miembros de movimiento de `LocalPlayer` pasan a la nueva API `LocalPlayer.CharacterController` (unos 140 miembros). Módulo del entorno de ejecución 0.0.75. |
| Release-WASM.38 | Sin ID | **Cambio incompatible en el código fuente:** `BufferReaderWriter` se divide en `BufferReader` / `BufferWriter` con un nuevo formato de transmisión. Se cuadruplica el presupuesto de red. Callbacks de renderizado de cámara. Se elimina `GetComponent(string)`. Módulo del entorno de ejecución 0.0.81. |
| 4.0.2 Preview.1 | 24425111 | CCK 4.0.2, nombre de archivo con `CCK_WASM_`. Enlaces para listas desplegables y campos de entrada de TMP y para `Selectable`/`Slider`/`Toggle` de UGUI. Se eliminan las antiguas funciones del anfitrión de `LocalPlayer`. `CVRContentPlacard`. Refuerzo de la seguridad de FileStorage. |
| 4.0.2 Preview.2 | 25082814 | Cambios exclusivos del CCK. La compilación de mundos ya no exige la serialización Force Text y permite copiar los datos de iluminación de escenas binarias. |
| 4.0.2 Preview.3 | 25084587 | **Cambio incompatible: reescritura de las clases de enlace.** Enlaces separados para mundos y props, cambio de nombre de todas las funciones del anfitrión, cadenas UTF-8, referencias con versión, presupuesto de cómputo, comprobaciones de seguridad y enlace de Wasmtime compilado por CVR. Es necesario volver a compilar el contenido subido anteriormente. |
| 4.0.2 Preview.3-Wasm.44 | 25090977 | **Cambio incompatible para props:** `GameObject.AddComponent` pasa a estar disponible solo en mundos. Se recupera `RenderParams` (solo en mundos). Corrección de `TriggerScriptEvent` con argumentos de tipo objeto. Módulo del entorno de ejecución 0.0.86. |
| 4.0.3-Preview.2-WASM | Sin registro | CCK 4.0.3, sin cambios en los enlaces de la API. Entradas de expresión y validación del seguimiento facial, comprobación de Update Mode del Animator, nuevos tipos de Parameter Stream, manejo más estricto de los errores de compilación de WASM y reescritura de FileStorage solo en la copia del CCK. El módulo del entorno de ejecución sigue en 0.0.86. |

Todas las versiones `Preview.27-WASM.2x` se distribuyeron en la rama `feature_wasm` de Steam. Las anteriores se publicaron antes de unificar la distribución en esa rama. `Release-WASM.28` fue la primera versión que eliminó el prefijo `Preview.N` del nombre de archivo (`CCK_4.0.0_Release-WASM.28.unitypackage`). Dejó de presentarse como versión preliminar, aunque el diseño de las API aún estaba en curso. Desde Release-WASM.35, el nombre de archivo incluye `4.0.1`. La serie 4.0.2 recuperó la denominación de versión preliminar con `CCK_WASM_4.0.2_Preview.N.unitypackage` y, más tarde, `CCK_4.0.2_Preview.3-Wasm.44.unitypackage`. A partir de Release-WASM.34, el equipo dejó de publicar notas de cambios, por lo que esas entradas se basan íntegramente en el contenido de los paquetes. No hay ningún paquete `Release-WASM.37` en el archivo histórico.

## Versiones del cliente sin un paquete nuevo del CCK [#client-builds-without-a-cck]

Estas versiones del cliente de la rama `feature_wasm` se anunciaron sin un nuevo paquete del CCK. La columna CCK indica con qué paquete debía usarse cada versión.

| Fecha del anuncio | ID de compilación | CCK | Cambios |
| --- | --- | --- | --- |
| 2025-10-08 | 20308432 | Preview.12-WASM.12 | Registro más claro de la inicialización de WasmVM. Carga experimental de módulos desde la caché con Wine y Proton. Si falla la creación de una instancia de WasmBehaviour, ahora solo se desactiva ese comportamiento, sin afectar al resto de la máquina virtual. |
| 2025-10-30 | 20596438 | Preview.12-WASM.13 | La serialización de arreglos, listas, enumeraciones y WasmBehaviour funciona igual que en Unity. Ahora es necesario declarar los WasmBehaviour como `partial` y volver a compilarlos. |
| 2025-11-11 | 20735372 | Preview.12-WASM.13 | Corrección de un fallo por el que `GetAllPlayers` añadía incorrectamente al jugador local al final de la lista. |
| 2025-11-16 | 20813500 | Preview.12-WASM.14 | Todas las llamadas a `Object.Instantiate` aplican ahora el filtrado de componentes y UnityEvent. |
| 2025-11-16 | 20814765 | Preview.12-WASM.15 | Se corrige una ralentización grave al encapsular miles de componentes en el sistema de contextos de scripts. |
| 2025-11-18 | 20839005 | Preview.12-WASM.15 | Ahora se comprueba el alcance de los objetos que se pasan como parámetros de un método. |
| 2025-11-19 | 20862983 | Preview.12-WASM.15 | Los objetos de Unity creados durante la ejecución (mediante un constructor o `Object.Instantiate`) se destruyen junto con el contenido. Una segunda versión del mismo día amplió este comportamiento a `.materials` y `.mesh`. |
| 2026-04-10 | 22729983 | Preview.27-WASM.24 | Los permisos de los enlaces de la API se pueden sustituir por miembro. Se corrigen los enlaces de `GetComponent` en el contexto de propietario Any y se habilitan los enlaces de solo lectura de `Transform` y `Camera` con alcance Any. |
| 2026-05-15 | 23246067 | Release-WASM.30 | Actualización a la última compilación nocturna. |
| 2026-05-25 | 23391138 | Release-WASM.30 | Actualización a la última compilación nocturna y búsqueda más rápida del índice de cada objeto en la máquina virtual. |
| 2026-06-19 | 23814647 | Release-WASM.34 | Actualización a la última versión estable. |
| 2026-06-30 | 23975742 | Release-WASM.34 | Actualización a la última versión estable. |
| 2026-08-07 | 24597916 | 4.0.2 Preview.1 | Sincronización con la rama pública de scripting. |
| 2026-08-29 | 24982377 | 4.0.2 Preview.1 | Se compila con GS2, por lo que no permite unirse a jugadores de otras ramas. |
| 2026-11-02 | 26382578 | 4.0.2 Preview.3-Wasm.44 | Nueva compilación con los cambios más recientes de develop (GS2). Muestra la pantalla de inicio de Unity. |
| 2026-11-24 | Sin publicar | 4.0.2 Preview.3-Wasm.44 | Sincronización con `public-scripting` para GS2. Es necesario volver a compilar el contenido anterior al cambio de las clases de enlace de 4.0.2. |
| 2026-11-27 | Sin publicar | 4.0.2 Preview.3-Wasm.44 | Sincronización con la última compilación nocturna. Enlaces temporales de WASM para los elementos de Unity 2022 eliminados al actualizar el cliente a Unity 6. |

## Versiones del cliente de public-scripting [#public-scripting-client-builds]

Estas versiones del cliente de la rama `public-scripting` se publicaron sin un nuevo paquete del CCK ni un anuncio del equipo de desarrollo. Por ello, cada entrada describe los cambios observados en la versión del juego.

### 2027-01-01 [#2027-01-01]

La compilación 27823568 mantiene la misma API WASM y el CCK 4.0.3-Preview.2-WASM. Consulta las [correcciones de audio de la versión 2026.6.1](/releases/2026-6-0#hotfix-202661).

### 2026-12-31 [#2026-12-31]

Compilación 27800895, compatible con el CCK 4.0.3-Preview.2-WASM. Sin cambios en los enlaces de la API. El filtro de contenido Scripts elimina ahora los scripts de WASM de avatares y props en los clientes que aplican dicho filtro, y los métodos de lectura de los puntos del avatar siguen el Lookalike de un jugador remoto. Véanse las [versiones 4.0.3](./4-0-3.md#game-build-27800895).

### 2026-12-20 [#2026-12-20]

Compilación 27542724, compatible con el CCK 4.0.3-Preview.2-WASM. `AudioSource.SetSpatializerFloat` deja de estar disponible y solo se permite modificar `priority` y `spatialize` desde mundos. Véanse las [versiones 4.0.3](./4-0-3.md#game-build-27542724).

## Notas [#notes]

Las secciones **Anuncio del equipo** reproducen los anuncios del equipo de desarrollo en el canal de pruebas cerradas de CVR tal como se publicaron con cada versión. No existe un archivo oficial del equipo que recoja el historial de cambios del CCK con WASM. Estos anuncios son el único registro cronológico.

Las etiquetas **[verificado]**, **[no publicado]** y **[corrección]** indican observaciones que proceden de la inspección de los paquetes publicados y de la versión actual del juego, al margen de los anuncios del equipo. En caso de discrepancia, se da prioridad al contenido del paquete y se señala la diferencia. Las claves de acceso a las ramas de Steam se omiten deliberadamente. Se conservan los nombres de las ramas (`WASM`, `NAK`, `feature_wasm`) y los ID de compilación.

## Temas relacionados [#related]

En [Convenciones de la API](../api-conventions.md) se describe el estado actual de la API tras las sucesivas revisiones. [Arquitectura](../architecture.md) explica el funcionamiento actual del entorno de ejecución y el [validador de scripts](../validator.mdx) permite comprobar scripts de forma interactiva frente al catálogo actual de enlaces de la API.
