---
title: Historial de cambios del CCK con WASM
description: Historial completo del CCK con WASM de CVR, desde la primera versión preliminar de prueba hasta 4.0.3-Preview.2-WASM, cotejado con los paquetes publicados.
tags: [wasm, changelog, history]
sourceHash: "52a770a7f377"
---

El historial reúne todas las versiones del CCK con WASM de CVR que se publicaron en la rama de pruebas cerradas, desde las series `Preview.N-WASM.M` y `Release-WASM.M` hasta `4.0.2 Preview.N` y `4.0.3`. La más reciente es `4.0.3-Preview.2-WASM`. Antes de actualizar, conviene consultar la entrada de 4.0.2 Preview.3, ya que la reescritura de las clases de enlace en esa versión rompe la compatibilidad con el contenido compilado anteriormente.

Cada entrada recoge los cambios que anunció el equipo y, cuando se publicó, el ID de compilación de Steam. Se conservan los nombres de las ramas y los ID de compilación, y se omiten las claves de acceso a las ramas de Steam. Las etiquetas **[verificado]** y **[no publicado]** identifican observaciones que surgieron al cotejar los paquetes con los anuncios del equipo en el chat.

## Versiones [#versions]

| Página | Intervalo de versiones |
| --- | --- |
| [Versiones del CCK 4.0.3](./4-0-3.md) | 4.0.3-Preview.2-WASM (la más reciente) |
| [Versiones del CCK 4.0.2](./4-0-2.md) | De Preview.1 a Preview.3-Wasm.44 |
| [Versiones del CCK 4.0.1](./4-0-1.md) | De Release-WASM.35 a Release-WASM.38 |
| [Versiones Release del CCK 4.0.0](./4-0-0-release.md) | De Release-WASM.28 a Release-WASM.34 |
| [Versiones preliminares del CCK 4.0.0](./4-0-0-preview.md) | De Preview.11.WASM.1 a Preview.27-WASM.27 |

## Cambios principales [#at-a-glance]

| Versión | ID de compilación | Cambio destacado |
| --- | --- | --- |
| Preview.11.WASM.1 | Sin ID | La primera versión descarga automáticamente el módulo WASM y permite invocar métodos del módulo con `[ExternallyVisible]`. |
| Preview.11-WASM.2 | Sin ID | Se incorporaron las pruebas locales y una opción de menú para crear un WasmBehaviour, y se corrigieron las pruebas en Play Mode. |
| Preview.11-WASM.3 | Sin ID | Las llamadas a métodos entre Interactable y WASM ya funcionan en ambos sentidos. |
| Preview.11-WASM.4 | 20022802 | Se integraron los cambios de develop y se corrigió el inicio de `WasmScriptingBridge`. |
| Preview.11-WASM.5 | 20023329 | Se habilitaron los eventos `OnBecameVisible/Invisible` y se añadieron los métodos `GetPosition/GetRotation` a LocalPlayer. |
| Preview.11-WASM.6 | Sin ID | Se corrigió un fallo que dañaba los datos de los mapas de luz al compilar mundos. Se añadió un descriptor del proyecto y se contempló la posibilidad de admitir Linux. |
| Preview.12-WASM.8 | Sin ID | Se añadió el componente `CCKWasmProjectDescriptor` junto con una opción para obtener una salida más detallada al compilar WASM. |
| Preview.12-WASM.9 | Sin ID | Nueva generación de los archivos de enlace. |
| Preview.12-WASM.10 | (NAK 20249206) | Propiedades `Get/Set` de LocalPlayer y correcciones en el generador de código fuente. |
| Preview.12-WASM.12 | Sin ID | Se añadieron los eventos de portal y los enlaces de `CustomRenderTexture`, `Texture2DArray` y `Texture3D`. WasmBehaviour pasa a inicializarse sin reflexión. |
| Preview.12-WASM.13 | 20599241 | Corrección de la serialización de `List<Object>` y `List<WasmBehaviour>`. |
| Preview.12-WASM.14 | 20599241 | **Nuevo sistema de permisos.** Las excepciones de los enlaces se reenvían a la máquina virtual y se incorpora la serialización de estructuras. |
| Preview.12-WASM.15 | Sin ID | El módulo WASM solo incluye los atributos del editor si se define el símbolo `UNITY_EDITOR_ATTRIBUTES`. |
| Preview.13-WASM.16 | 20913710 | `WasmBehaviour` incorpora `Instantiate`, `AddComponent` y `GetComponent`. También se añaden la API de entrada de CVR y la creación de la carpeta de FileStorage. |
| Preview.13-WASM.17 | 20940079 | Correcciones en las entradas de VR y en el acceso a un archivo de FileStorage que producía un puntero nulo. |
| Preview.13-WASM.18 | 21097861 | Se incorporaron los enlaces de `GraphicsBuffer`, `GeometryUtility` y `CVRCamera`, además de símbolos del contexto de contenido para los scripts. |
| Preview.13-WASM.18.1 | Sin ID | Corrección de un conflicto con el ensamblado Newtonsoft.Json. |
| Preview.16-WASM.18.1 | Sin ID | Corrección de un fallo al subir contenido en versiones de Unity 2022. |
| Preview.16-WASM.19 | Sin ID | Se incorporó `Unity.Mathematics` y se añadieron los tipos serializables repartidos en varias declaraciones parciales y los comportamientos sin reflexión. |
| Preview.16-WASM.20 | Sin ID | Cadenas de herencia hasta WasmBehaviour y correcciones en el funcionamiento de `Object.Instantiate` sin reflexión. |
| Preview.16-WASM.20.1 | Sin ID | Corrección de los eventos del juego. |
| Preview.16-WASM.20.2 | Sin ID | Corrección de todos los eventos de WasmBehaviour. |
| Preview.16-WASM.21 | Sin ID | Se rehízo la serialización, se incorporó un entorno de pruebas y se añadió la serialización de UnityEvent en WasmBehaviour. |
| Preview.22-WASM.22 | 22346714 | **API `WorldPermissions`.** Para acceder a Username o UserId se exige el permiso de identidad del usuario. Se reescribió el gestor de referencias y se sustituyó el sistema de combustible por la interrupción por épocas. |
| Preview.27-WASM.23 | 22724834 | API para excluir capas de las colisiones de los props. |
| Preview.27-WASM.24 | 22727107 | La API `WasmUtils` permite consultar el contexto y las excepciones de los enlaces quedan registradas en Unity. |
| Preview.27-WASM.25 | 22791065 | LocalPlayer incorpora `IgnoreCollision`, `SetHeadHiddenCamera` y `Respawn`. Se añadió la API WorldSettings y se retiraron las implementaciones vacías de permisos de FileStorage que habían quedado en desuso. |
| Preview.27-WASM.26 | 22792582 | LocalPlayer incorpora `SetPositionAndRotation` y `SignalDiscontinuity`, y Networking añade métodos para consultar la hora del servidor. |
| Preview.27-WASM.27 | 22810120 | **Cambio incompatible.** Las propiedades de las API de CVR se convierten en métodos `Get*()`. Se habilitaron los enlaces de `CVR.Avatar` y se retiró el requisito del permiso de identidad del usuario para Username. |
| Release-WASM.28 | Sin ID | **Primera versión del CCK con WASM etiquetada como Release.** Todas las excepciones se encapsulan en `ScriptException`, que incluye el archivo fuente, el número de la línea que causó el fallo y una vista previa de esa línea, así como la traza de pila de cada fotograma. El módulo del entorno de ejecución se actualiza de 0.0.65 a 0.0.66. |
| Release-WASM.29 | Sin ID | Se corrigió un fallo que afectaba a la gestión de excepciones en proyectos con mucho código. El módulo del entorno de ejecución se actualiza de 0.0.66 a 0.0.67. |
| Release-WASM.30 | Sin ID | Se corrigió el funcionamiento de los tipos matemáticos de Unity y se actualizó el módulo del entorno de ejecución de 0.0.67 a 0.0.68. |
| Release-WASM.31 | 23402374 | **Primer cambio en la API disponible desde .28.** Se incorporaron enlaces para `JointSpring`, `WheelCollider`, `WheelFrictionCurve`, `WheelHit` y el atributo `RequireComponent`. También se rehízo la forma de reconectar los eventos de Unity con las propiedades del Behaviour de destino. El módulo del entorno de ejecución se actualiza de 0.0.68 a 0.0.71. |
| Release-WASM.32 | Sin ID | **La versión base del CCK pasa de 4.0.0 a 4.0.1.** Se reescribió el serializador para manejar correctamente los nulos aparentes de Unity y envolver las referencias con `.Value`. Se añadió un generador de nombres de archivo para versiones preliminares (`PreviewNumber`) y se corrigió la etiqueta de `CVRLineRendererHelper` en `[AddComponentMenu]`. El módulo del entorno de ejecución se actualiza de 0.0.71 a 0.0.72. |
| Release-WASM.33 | Sin ID | **Corrección urgente.** En el serializador se sustituyó `return` por `continue` al encontrar un elemento nulo, ya que la lista se truncaba en ese punto y los datos guardados quedaban dañados sin aviso. El procesador de compilación pasa a serializar cada `WasmBehaviour` una sola vez en un diccionario, en vez de repetir la operación para cada destino. Los cambios se limitan al editor del CCK y el módulo del entorno de ejecución se mantiene en 0.0.72. |
| Release-WASM.34 | Sin ID | Al serializar `AnimationCurve` y `Gradient` en `WasmBehaviour` se conservan ahora las referencias. El módulo del entorno de ejecución se actualiza de 0.0.72 a 0.0.73. |
| Release-WASM.35 | Sin ID | El nombre del archivo pasa a indicar `4.0.1` y el procesador de compilación conserva el componente original hasta reasignar las referencias. También se corrigió el índice de los campos de UnityEvent. |
| Release-WASM.36 | Sin ID | **Cambio incompatible en el código fuente.** Los miembros de `LocalPlayer` que controlan el movimiento pasan a la nueva API `LocalPlayer.CharacterController`, que reúne unos 140 miembros. El módulo del entorno de ejecución pasa a 0.0.75. |
| Release-WASM.38 | Sin ID | **Cambio incompatible en el código fuente.** `BufferReaderWriter` se divide en `BufferReader` y `BufferWriter`, con un nuevo formato de transmisión. Se cuadruplicó el presupuesto de red, se incorporaron callbacks de renderizado de cámara y se eliminó `GetComponent(string)`. El módulo del entorno de ejecución pasa a 0.0.81. |
| 4.0.2 Preview.1 | 24425111 | El nombre de archivo del CCK 4.0.2 empieza por `CCK_WASM_`. Se añaden enlaces para el desplegable y el campo de entrada de TMP, y para `Selectable`, `Slider` y `Toggle` de UGUI. Se eliminan las antiguas funciones del anfitrión para `LocalPlayer`, se incorpora `CVRContentPlacard` y se refuerzan las comprobaciones de FileStorage. |
| 4.0.2 Preview.2 | 25082814 | Los cambios se limitan al CCK. Se pueden compilar mundos sin el modo de serialización Force Text y clonar los datos de iluminación de escenas binarias. |
| 4.0.2 Preview.3 | 25084587 | **Cambio incompatible por la reescritura de las clases de enlace.** Se separan los enlazadores de mundos y de props, se renombran todas las funciones del anfitrión y se adoptan cadenas UTF-8. Se introducen las referencias con versión, el presupuesto de cómputo, las protecciones y un enlace de Wasmtime compilado por CVR. Es necesario volver a compilar el contenido que ya se había subido. |
| 4.0.2 Preview.3-Wasm.44 | 25090977 | **Cambio incompatible para props.** `GameObject.AddComponent` queda reservado para mundos, al igual que el enlace restablecido de `RenderParams`. Se corrigió `TriggerScriptEvent` cuando recibe un argumento de objeto. El módulo del entorno de ejecución pasa a 0.0.86. |
| 4.0.3-Preview.2-WASM | Sin registro | El CCK pasa a 4.0.3 y conserva los mismos enlaces. Se introducen las entradas de expresión y la validación del seguimiento facial, la comprobación de Update Mode del Animator y nuevos tipos de Parameter Stream. Los errores de compilación de WASM se comprueban con más rigor y la reescritura de FileStorage se limita a la copia del CCK. El módulo del entorno de ejecución se mantiene en 0.0.86. |

Todas las versiones `Preview.27-WASM.2x` se publicaron en la rama `feature_wasm` de Steam. Las anteriores son de antes de que la distribución se concentrara en esa rama. `Release-WASM.28` fue la primera versión cuyo nombre de archivo prescindió del prefijo `Preview.N` (`CCK_4.0.0_Release-WASM.28.unitypackage`). Aunque las API subyacentes seguían en fase de diseño, el paquete ya no se presentaba como versión preliminar. A partir de Release-WASM.35, el nombre de archivo pasó a indicar `4.0.1`. La serie 4.0.2 recuperó la denominación de versión preliminar, primero con `CCK_WASM_4.0.2_Preview.N.unitypackage` y después con `CCK_4.0.2_Preview.3-Wasm.44.unitypackage`. Como el equipo dejó de publicar notas de cambios a partir de Release-WASM.34, las entradas correspondientes se basan exclusivamente en los paquetes. En el archivo histórico no figura ningún paquete `Release-WASM.37`.

## Versiones del cliente sin un paquete nuevo del CCK [#client-builds-without-a-cck]

El equipo anunció estas versiones del cliente de `feature_wasm` sin un paquete nuevo del CCK. La columna CCK indica con qué paquete estaba previsto usar cada versión.

| Fecha del anuncio | ID de compilación | CCK | Cambios |
| --- | --- | --- | --- |
| 2025-10-08 | 20308432 | Preview.12-WASM.12 | Se aclararon los mensajes de registro de la inicialización de WasmVM y se añadió la carga experimental de módulos desde la caché en Wine y Proton. Si falla la creación de una instancia de WasmBehaviour, solo se desactiva ese comportamiento y el resto de la máquina virtual sigue funcionando. |
| 2025-10-30 | 20596438 | Preview.12-WASM.13 | La serialización de arreglos, listas, enumeraciones y WasmBehaviour funciona como en Unity. Los WasmBehaviour deben declararse ahora como `partial` y volver a compilarse. |
| 2025-11-11 | 20735372 | Preview.12-WASM.13 | Se corrigió un fallo por el que `GetAllPlayers` agregaba indebidamente al jugador local al final de la lista. |
| 2025-11-16 | 20813500 | Preview.12-WASM.14 | El filtrado de componentes y UnityEvent se ejecuta en todas las llamadas a `Object.Instantiate`. |
| 2025-11-16 | 20814765 | Preview.12-WASM.15 | Se corrigió una ralentización grave que se producía cuando el sistema de contextos de scripts envolvía miles de componentes. |
| 2025-11-18 | 20839005 | Preview.12-WASM.15 | El sistema comprueba ahora el alcance de los objetos que se pasan como argumentos a un método. |
| 2025-11-19 | 20862983 | Preview.12-WASM.15 | Al destruir el contenido, también se destruyen los objetos de Unity creados durante la ejecución mediante un constructor o `Object.Instantiate`. Otra versión del mismo día amplió este comportamiento a `.materials` y `.mesh`. |
| 2026-04-10 | 22729983 | Preview.27-WASM.24 | Ya se pueden sustituir los permisos de enlace de cada miembro por separado. Se corrigieron los enlaces de `GetComponent` en el contexto de propietario Any y se habilitaron los enlaces de solo lectura de `Transform` y `Camera` con el alcance Any. |
| 2026-05-15 | 23246067 | Release-WASM.30 | Actualización a la última compilación nocturna. |
| 2026-05-25 | 23391138 | Release-WASM.30 | Actualización a la última compilación nocturna, con una búsqueda más rápida del índice de cada objeto en la máquina virtual. |
| 2026-06-19 | 23814647 | Release-WASM.34 | Actualización a la última versión estable. |
| 2026-06-30 | 23975742 | Release-WASM.34 | Actualización a la última versión estable. |
| 2026-08-07 | 24597916 | 4.0.2 Preview.1 | Sincronización con la rama pública de scripting. |
| 2026-08-29 | 24982377 | 4.0.2 Preview.1 | La compilación usa GS2, por lo que no permite unirse a jugadores de ninguna otra rama. |
| 2026-11-02 | 26382578 | 4.0.2 Preview.3-Wasm.44 | Nueva compilación con los últimos cambios de develop (GS2), que muestra la pantalla de inicio de Unity. |
| 2026-11-24 | Sin publicar | 4.0.2 Preview.3-Wasm.44 | Sincronización con `public-scripting` para GS2. Es necesario volver a compilar el contenido creado antes del cambio en las clases de enlace de 4.0.2. |
| 2026-11-27 | Sin publicar | 4.0.2 Preview.3-Wasm.44 | Sincronización con la última compilación nocturna y enlaces temporales de WASM para los elementos de Unity 2022 retirados al actualizar el cliente a Unity 6. |

## Notas [#notes]

Las secciones **Anuncio del equipo** citan los anuncios del equipo de desarrollo en el canal de pruebas cerradas de CVR, tal como se publicaron con cada versión. Como el equipo no mantiene un archivo oficial con el historial de cambios del CCK con WASM, esos anuncios son el único registro cronológico.

Las etiquetas **[verificado]**, **[no publicado]** y **[corrección]** identifican observaciones que se obtuvieron al inspeccionar los paquetes publicados y la versión actual del juego, al margen de los anuncios del equipo. Si hay alguna discrepancia, se indica en la entrada y se da prioridad al contenido del paquete. Las claves de acceso a las ramas de Steam se omiten deliberadamente. Se conservan los nombres de las ramas (`WASM`, `NAK`, `feature_wasm`) y los ID de compilación.

## Temas relacionados [#related]

Tras estas revisiones, el estado actual de la API se describe en [Convenciones de la API](../api-conventions.md). El funcionamiento actual del entorno de ejecución se recoge en [Arquitectura](../architecture.md). Para comprobar scripts de forma interactiva con el catálogo actual de enlaces de la API se puede usar el [validador de scripts](../validator.mdx).
