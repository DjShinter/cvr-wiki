---
title: Versiones preliminares del CCK 4.0.0
description: Historial de las versiones preliminares del CCK 4.0.0 con WASM, de Preview.11.WASM.1 a Preview.27-WASM.27.
tags: [wasm, changelog, history]
sourceHash: "b4e4ff841386"
---

El historial de las pruebas cerradas abarca desde la primera entrega con WASM hasta la última versión `Preview.27`, con las entradas más recientes al final.

## 4.0.0-Preview.11.WASM.1 [#400-preview11wasm1]

El grupo de pruebas cerradas de WASM recibió esta versión en primer lugar.

**Anuncio del equipo**

Se incorporó el componente `CVRDataStore`, reservado a quienes crean mods y sin enlaces a la API. También se añadió `TimeSinceAFK` a `CVRParameterStream` y `DisplayGroupDetailPage` a `CVRInteractable`. El panel de compilación pasó a mostrar una vista previa panorámica, y se rehízo la captura de portales para admitir las nuevas panorámicas de portal con profundidad. En los mundos se omite la validación del uso de VRAM.

Se corrigió el mecanismo de `CVRInteractable` que resuelve automáticamente los conflictos entre ID de red. También cambió el proceso de subida. El servidor informa del estado de cada archivo y un nuevo punto de acceso admite tanto la actualización de variables como las subidas parciales. Se reorganizó el modo de prueba para que procese el contenido antes de los eventos del ciclo de vida y se corrigió un error que presentaba el adaptador de LTCGI con la versión más reciente de LTCGI.

**WASM**

Tras corregir las pruebas en Play Mode, `CVRInteractable` permite llamar a métodos de WASM mediante `TriggerScriptEvent` en el `WasmBehaviour` correspondiente. La llamada recibe el nombre del método, que debe llevar el atributo `[ExternallyVisible]`. El módulo WASM pasa a descargarse y extraerse automáticamente en `%APPDATA%` (en versiones posteriores, en `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`).

**[verificado]** Esta versión incluye Wasmtime 22.0.0 (`Packages/Wasmtime.22.0.0/`) y sus bibliotecas nativas para Windows, Linux, macOS-x64 y macOS-arm64.

## 4.0.0-Preview.11-WASM.2 [#400-preview11-wasm2]

**Anuncio del equipo**

El editor descargaba las escenas originales, lo que impedía probar mundos tanto en local como en Play Mode. Esta versión corrige el fallo. **WASM.** Se incorporó un `MenuItem` que crea un `WasmBehaviour` a partir de una plantilla básica.

## 4.0.0-Preview.11-WASM.3 [#400-preview11-wasm3]

**Anuncio del equipo**

**WASM.** La actualización del módulo corrigió su funcionamiento con CVR Interactable.

## 4.0.0-Preview.11-WASM.4 [#400-preview11-wasm4]

Rama WASM · ID de compilación **20022802**.

**Anuncio del equipo**

Se pospuso la ejecución de `EnvConfig` para evitar que el editor se cerrara de forma inesperada al cambiar de plataforma de destino durante el arranque. **WASM.** Se aplicó una posible corrección para el fallo de inicialización de WASM en las builds de mundos, tanto en pruebas locales como en subidas normales.

**[verificado]** Se recuperó la inicialización de `WasmScriptingBridge`, al que hace referencia el código de eventos de versiones posteriores.

## 4.0.0-Preview.11-WASM.5 [#400-preview11-wasm5]

Rama WASM · ID de compilación **20023329**.

**Anuncio del equipo**

Se conectaron los eventos `OnBecameVisible` y `OnBecameInvisible` y se incorporaron los métodos `LocalPlayer.GetPosition()` y `GetRotation()`.

## 4.0.0-Preview.11-WASM.6 [#400-preview11-wasm6]

**Anuncio del equipo**

La compilación de mundos dejó de dañar los datos de los mapas de luz de la escena de destino. **WASM.** Se incorporó el componente descriptor del proyecto y se mencionó una posible compatibilidad con Linux, aún sin comprobar.

## 4.0.0-Preview.12-WASM.8 [#400-preview12-wasm8]

No se incluye WASM.7 porque, según el archivo histórico, nunca se publicó.

**Anuncio del equipo**

**WASM.** Se corrigió `CCKWasmProjectDescriptor`. Al añadir este componente a la raíz de contenido, se puede activar la depuración, forzar la inclusión de scripts, definir símbolos del preprocesador para el proyecto o usar el directorio de un proyecto externo. También se corrigieron más problemas de compatibilidad con Linux y se incorporó la opción «Verbose Wasm Build».

## 4.0.0-Preview.12-WASM.9 [#400-preview12-wasm9]

**Anuncio del equipo**

**WASM.** Los enlaces se generaron de nuevo con la versión corregida de `WasmBinder` y se actualizó la versión del módulo.

## 4.0.0-Preview.12-WASM.10 [#400-preview12-wasm10]

Rama NAK (temporal) · ID de compilación **20249206**.

**Anuncio del equipo**

Se incorporaron `LocalPlayer.Get/SetVelocity` y las propiedades de posición, rotación y velocidad de `LocalPlayer.Get/Set`.

Los cambios en el generador de código fuente del serializador permiten procesar los `WasmBehaviour` declarados en espacios de nombres y reconocer correctamente las propiedades automáticas de instancia. También resuelven el fallo al compilar el AssetBundle por la presencia de tipos no serializables en la clase auxiliar generada.

**[contexto]** Debido a una regresión en la configuración de compilación de la rama WASM, la versión se publicó temporalmente en una rama `NAK`.

## 4.0.0-Preview.12-WASM.12 [#400-preview12-wasm12]

No hay una entrada para WASM.11.

**Anuncio del equipo**

La versión incorpora los eventos `OnPortalCreated(Portal portal)` y `OnPortalDestroyed(Portal portal)`, además de enlaces para `CustomRenderTexture`, `Texture2DArray` y `Texture3D`.

Se modificó la forma de inicializar y deserializar los comportamientos WasmBehaviour y de llamar a sus métodos, de modo que **el módulo puede realizar estas operaciones sin reflexión**. El descriptor del proyecto incluye el ajuste `Enable Reflection` para los casos en que haga falta activarla.

## 4.0.0-Preview.12-WASM.13 [#400-preview12-wasm13]

Rama WASM · ID de compilación **20599241**.

**Anuncio del equipo**

Se resolvieron los fallos de serialización de `List<Object>` y `List<WasmBehaviour>`.

## 4.0.0-Preview.12-WASM.14 [#400-preview12-wasm14]

Rama WASM · ID de compilación **20599241** (reutilizado).

**Anuncio del equipo**

**Incorporación del sistema de permisos.** Algunas operaciones dejaron de funcionar de forma deliberada, como `Instantiate` en props y avatares. La mayoría de los fallos se produjeron porque los permisos predeterminados aún no se ajustaban a todos los enlaces de la API.

Si un enlace lanza una excepción, esta se reenvía al módulo, donde vuelve a lanzarse sin detener la máquina virtual (VM). También se incorporó la serialización de estructuras, que se había pasado por alto, y se corrigió el funcionamiento del atributo `[SerializeField]`.

## 4.0.0-Preview.12-WASM.15 [#400-preview12-wasm15]

**Anuncio del equipo**

Se resolvió el fallo de serialización de `sbyte`. Para incluir en el módulo WASM compilado los atributos exclusivos del editor de Unity (`ColorUsage`, `HideInInspector`, `Property`, `Space`, `Tooltip`, `Header`), ahora es necesario definir el símbolo `UNITY_EDITOR_ATTRIBUTES`.

## 4.0.0-Preview.13-WASM.16 [#400-preview13-wasm16]

Rama WASM · ID de compilación **20913710**.

**Anuncio del equipo**

Se incorporó la compatibilidad con `WasmBehaviour` a `Instantiate`, `AddComponent` y `GetComponent`. También se corrigió un fallo por el que el tipo real del objeto que devolvía `GetComponent` no coincidía con el del componente recuperado.

**Nueva API `CVRInput`.** WASM incorpora su propio módulo de entrada, que permite a los scripts de mundos y a los scripts del avatar propio modificar los valores de entrada. También se corrigió un fallo que impedía a `FileStorage` crear sus directorios de trabajo.

## 4.0.0-Preview.13-WASM.17 [#400-preview13-wasm17]

Rama WASM · ID de compilación **20940079**.

**Anuncio del equipo**

Se corrigieron dos fallos. Las entradas de VR no funcionaban con el módulo de entrada de WASM y `FileStorage` devolvía un archivo con un puntero nulo.

## 4.0.0-Preview.13-WASM.18 [#400-preview13-wasm18]

Rama WASM · ID de compilación **21097861**.

**Anuncio del equipo**

Además de corregir los enlaces de `GraphicsBuffer`, necesarios para los shaders de cómputo, se incorporaron enlaces para `GeometryUtility` y `CVRCamera`, así como símbolos del preprocesador para los contextos de avatar, prop y mundo (`CVR_SCRIPTING_CONTEXT_{AVATAR,PROP,WORLD}`).

## 4.0.0-Preview.13-WASM.18.1 [#400-preview13-wasm181]

**Anuncio del equipo**

El ensamblado `Newtonsoft.Json` que incluye el CCK dejó de entrar en conflicto con otros ensamblados de `Newtonsoft.Json`.

## 4.0.0-Preview.16-WASM.18.1 [#400-preview16-wasm181]

**Anuncio del equipo**

Las subidas de contenido vuelven a funcionar en las versiones de Unity 2022.

## 4.0.0-Preview.16-WASM.19 [#400-preview16-wasm19]

**Anuncio del equipo**

El módulo WASM incorporó `Unity.Mathematics` y se corrigió el fallo que causaban los tipos serializables con varias definiciones parciales. Varias operaciones del entorno de ejecución dejaron de exigir que la reflexión estuviera activada.

## 4.0.0-Preview.16-WASM.20 [#400-preview16-wasm20]

**Anuncio del equipo**

Se restableció el funcionamiento de los comportamientos que heredan de forma indirecta de `WasmBehaviour` y se aplicó a `Object.Instantiate` la corrección que permite funcionar sin reflexión.

## 4.0.0-Preview.16-WASM.20.1 [#400-preview16-wasm201]

**Anuncio del equipo**

Los eventos del juego volvieron a funcionar tras la corrección.

## 4.0.0-Preview.16-WASM.20.2 [#400-preview16-wasm202]

**Anuncio del equipo**

La corrección restableció todos los eventos de `WasmBehaviour`.

## 4.0.0-Preview.16-WASM.21 [#400-preview16-wasm21]

**Anuncio del equipo**

Se rehízo la serialización y se incorporó un sistema de pruebas para detectar regresiones. Los `UnityEvent` de los componentes `WasmBehaviour` se pueden serializar para crear prefabs que se configuren por arrastre y se conecten sin conocimientos de WASM. Su uso **se limita al código propio**. También se completó la corrección para que los métodos `GetComponent` funcionen sin reflexión.

## 4.0.0-Preview.22-WASM.22 [#400-preview22-wasm22]

Rama WASM · ID de compilación **22346714**.

**Anuncio del equipo**

`ISerializableCallbackReceiver` incorpora los eventos OnBeforeSerialize y OnAfterDeserialize.

**Nueva API `WorldPermissions`.** Permite consultar los permisos vigentes y solicitar cambios una vez por sesión. Junto con la API se añadió el evento `OnWorldPermissionsChanged` de WasmBehaviour. **`UserId` y `Username` requieren el permiso User Identity.** El acceso al almacenamiento de archivos depende de los permisos File Storage, Read Raw Files y File Storage Limit, y los mundos pasan a guardar sus archivos en `AppData\Local\ChilloutVR\WorldData\[guid]\LocalStorage`. La nueva interfaz World Permissions se abre en World Details, mediante la opción Permissions. Los mundos pueden solicitar permisos una vez por sesión mediante `WorldPermissions.RequestPermissions(...)`.

Los jugadores en red pasan a identificarse por el ID de cliente de DarkRift en vez de por el hash del GUID del jugador. Se rehízo la gestión de referencias del administrador de acceso de WASM. **La VM pasa del mecanismo de combustible de Wasmtime a la interrupción por épocas** para limitar la ejecución con un mejor rendimiento. También se simplificó la implementación de la serialización y se eliminaron los valores numéricos cuyo significado quedaba implícito.

## 4.0.0-Preview.27-WASM.23 [#400-preview27-wasm23]

Rama `feature_wasm` · ID de compilación **22724834**.

**Anuncio del equipo**

La API **Prop** expone tres funciones nuevas para los mundos, `SetCollisionExcludeLayers(LayerMask mask)`, `GetCollisionExcludeLayers()` y `ResetCollisionExcludeLayers()`. Las funciones también se implementaron en **Avatar**, aunque sus enlaces aún no funcionaban correctamente.

## 4.0.0-Preview.27-WASM.24 [#400-preview27-wasm24]

Rama `feature_wasm` · ID de compilación **22727107**.

**Anuncio del equipo**

**Nueva API `WasmUtils`**

| Firma |
| --- |
| `CVRScriptObjectContext GetObjectContext()` |
| `CVRScriptScopeContext GetScopeContext(UnityEngine.Object unityObject)` |
| `CVRScriptOwnerContext GetOwnerContext()` |

Cuando un enlace de la API lanza una excepción, Unity incluye la clase de enlace en el registro, de modo que se puede localizar el origen del error sin envolver en try/catch cada llamada desde el módulo.

## 4.0.0-Preview.27-WASM.25 [#400-preview27-wasm25]

Rama `feature_wasm` · ID de compilación **22791065**.

**Anuncio del equipo**

Se incorporaron a **LocalPlayer** los siguientes miembros, disponibles únicamente en mundos.

| Miembro | Notas |
| --- | --- |
| `IgnoreCollision(Collider collider, bool ignore)` | Llama a `Physics.IgnoreCollision` para todos los colisionadores del jugador. |
| `SetHeadHiddenCamera(Camera camera, bool hideHead)` | El sistema oculta la cabeza del jugador local cuando se ejecuta `OnPreCull` en la cámara indicada. |
| `Respawn()` | Sin observaciones. |

La API **WorldSettings**, disponible solo en mundos, incorpora `SetPropVisibility(bool)` y `SetPlayerVisibility(bool)`, que tienen el mismo efecto que `CVRWorld.SetPlayerPropVisibility` y `SetPlayerRemotePlayerVisibility`. También se eliminaron las implementaciones vacías y en desuso de `CanUseFileStorage` y `RequestUseFileStorage` del adaptador `FileStorage`.

**[verificado]** El adaptador `FileStorage` del CCK actual carece de los métodos auxiliares `CanUseFileStorage` y `RequestUseFileStorage`. Para solicitar el permiso se llama a `WorldPermissions.Request(new WorldPermissions { FileStorageApiAllowed = true, ... })` y se comprueba `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` en `OnWorldPermissionsChanged`.

## 4.0.0-Preview.27-WASM.26 [#400-preview27-wasm26]

Rama `feature_wasm` · ID de compilación **22792582**.

**Anuncio del equipo**

| API | Miembro | Notas |
| --- | --- | --- |
| **LocalPlayer** (solo en mundos) | `SetPositionAndRotation(Vector3 position, Quaternion rotation, bool updateGround = false)` | Es más eficiente y predecible que llamar de forma consecutiva a `SetPosition` y `SetRotation`. Con `updateGround = true` se vuelve a calcular el acoplamiento al suelo o a la plataforma. |
| **LocalPlayer** (solo en mundos) | `SignalDiscontinuity()` | Se llama después de mover al jugador para que la dinámica del avatar y la interpolación de los jugadores remotos omitan el trayecto intermedio. El cambio de posición se ve de inmediato tanto en el cliente local como en los remotos. |
| **Networking** | `long GetServerStartTime()` | Marca de tiempo Unix del arranque del servidor, en milisegundos. |
| **Networking** | `long GetServerUptime()` | Tiempo transcurrido desde el arranque del servidor, en milisegundos. |

## 4.0.0-Preview.27-WASM.27 [#400-preview27-wasm27]

Rama `feature_wasm` · ID de compilación **22810120**.

> *«Esta versión introduce varios cambios incompatibles en las API existentes. Como ya comentamos, mientras sigamos en la fase inicial de diseño y desarrollo, estos cambios serán frecuentes. Por lo general, cada cambio de API exigirá retocar el código y volver a compilarlo».*

**Cambio incompatible al sustituir las propiedades por métodos `Get*()`.** Según el equipo, el objetivo es que se aprecie el costo de convertir y transferir datos. La convención se limita a las API de CVR y no afecta a las de UnityEngine ni a las de otras bibliotecas. También se estudia añadir el sufijo `Api` a todas las API de CVR (por ejemplo, `PlayerApi`, `AvatarApi`, `PropApi`, `PortalApi`, `CloneApi`) para evitar conflictos de nombres con `UnityEngine.Avatar` y el componente `CVRAvatar`.

**Cambios en la API Prop**

| Antes | Ahora |
| --- | --- |
| Propiedad `Spawner` | `GetSpawner()` |
| Propiedad `RootObject` | `GetRootObject()` |
| Propiedad `RootTransform` | `GetRootTransform()` |
| Propiedad `Name` | `GetName()` |
| Propiedad `ContentId` | `GetContentId()` |

**Cambios en la API Player**

| Antes | Ahora |
| --- | --- |
| `UserId` | `GetUserId()` |
| `Username` | `GetUsername()` |
| `NetworkId` | `GetNetworkId()` |
| `GameObject` | `GetGameObject()` |
| `VoicePoint` | `GetVoicePoint()` |
| `ViewPoint` | `GetViewPoint()` |

**Cambios en la API Avatar**

| Antes | Ahora |
| --- | --- |
| `Wearer` | `GetWearer()` |
| `RootObject` | `GetRootObject()` |
| `RootTransform` | `GetRootTransform()` |
| `Name` | `GetName()` |
| `ContentId` | `GetContentId()` |

La API **Avatar** incorpora además los métodos `SetCollisionExcludeLayers(LayerMask)`, `GetCollisionExcludeLayers()` y `ResetCollisionExcludeLayers()`.

La API `CVR.Avatar` y sus enlaces ya están operativos, como en `Avatar localAvatar = LocalPlayer.PlayerObject.GetWornAvatar();`. Se corrigieron las comprobaciones de vigencia, que fallaban desde que se rehízo la gestión de referencias del administrador de acceso. **El permiso de mundo User Identity deja de ser un requisito para `Username`.** `GetUsername()` puede usarse sin `AccessUserIdentity`, que sigue siendo necesario para `GetUserId()`. Los enlaces de Avatar, Prop y Player pasan a usar el mecanismo que transfiere las excepciones entre el anfitrión y el módulo. Cuando un enlace lanza una excepción, el registro de errores identifica ahora su clase de enlace.
