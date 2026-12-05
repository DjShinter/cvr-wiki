---
title: Versiones preliminares de CCK 4.0.0
description: Versiones del CCK con WASM, desde 4.0.0 Preview.11.WASM.1 hasta Preview.27-WASM.27.
tags: [wasm, changelog, history]
sourceHash: "b4e4ff841386"
---

Estas son las versiones preliminares de las pruebas cerradas, desde la primera entrega de WASM hasta la última versión `Preview.27`. Las entradas más recientes están al final.

## 4.0.0-Preview.11.WASM.1

Primera versión que recibió el grupo de pruebas cerradas de WASM.

**Anuncio del equipo**

Se añadió el componente `CVRDataStore`. Está reservado a quienes crean mods y todavía no tiene enlaces. Se añadió `TimeSinceAFK` a `CVRParameterStream` y `DisplayGroupDetailPage` a `CVRInteractable`. El panel de compilación ahora muestra una vista previa panorámica y se modificó la captura de portales para admitir las nuevas panorámicas con profundidad. Se omite la validación del uso de VRAM en los mundos.

Se corrigió la reparación automática de los ID de red en conflicto de `CVRInteractable`. Se ajustó el proceso de subida. El servidor indica el estado de cada archivo y hay un nuevo punto de acceso que admite la actualización de variables y las subidas parciales. Se reorganizó el modo de prueba para procesar el contenido antes de los eventos del ciclo de vida. Se corrigió un error del adaptador de LTCGI con la versión más reciente de LTCGI.

**WASM**

Se corrigieron las pruebas en Play Mode. `CVRInteractable` puede llamar a métodos de WASM. Invoca `TriggerScriptEvent` en tu `WasmBehaviour` con el nombre del método. El método debe llevar `[ExternallyVisible]`. El módulo WASM ahora se descarga y se extrae automáticamente en `%APPDATA%` (en `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/` en versiones posteriores).

**[verificado]** Incluye Wasmtime 22.0.0 (`Packages/Wasmtime.22.0.0/`), con bibliotecas nativas para Windows, Linux, macOS-x64 y macOS-arm64.

## 4.0.0-Preview.11-WASM.2

**Anuncio del equipo**

Se corrigió un problema que impedía probar mundos en local o en Play Mode porque se descargaban las escenas originales. **WASM.** Un `MenuItem` permite crear un `WasmBehaviour` a partir de una plantilla básica.

## 4.0.0-Preview.11-WASM.3

**Anuncio del equipo**

**WASM.** Se actualizó el módulo para que funcione con Interactable.

## 4.0.0-Preview.11-WASM.4

Rama WASM · ID de compilación **20022802**.

**Anuncio del equipo**

Se retrasa `EnvConfig` para evitar un cierre inesperado al cambiar la plataforma de destino durante el arranque del editor. **WASM.** Se aplicó una posible corrección para los mundos que no inicializaban WASM al compilarlos, tanto en pruebas locales como en subidas normales.

**[verificado]** Se restableció la inicialización de `WasmScriptingBridge`, al que hace referencia el código de eventos de versiones posteriores.

## 4.0.0-Preview.11-WASM.5

Rama WASM · ID de compilación **20023329**.

**Anuncio del equipo**

Se conectaron `OnBecameVisible` y `OnBecameInvisible`. Se añadieron `LocalPlayer.GetPosition()` y `GetRotation()`.

## 4.0.0-Preview.11-WASM.6

**Anuncio del equipo**

Se corrigió un problema por el que compilar un mundo dañaba los datos de los mapas de luz de la escena de destino. **WASM.** Se añadió el componente descriptor del proyecto. Es posible que funcione en Linux, aunque todavía estaba sin probar.

## 4.0.0-Preview.12-WASM.8

Se omite la versión 7. Según el archivo histórico, nunca se publicó.

**Anuncio del equipo**

**WASM.** Se corrigió `CCKWasmProjectDescriptor`. Añádelo a la raíz de contenido para activar la depuración, forzar la inclusión de scripts, definir símbolos del preprocesador para el proyecto o indicar la carpeta de un proyecto externo. Se hicieron más correcciones para Linux y se añadió la opción «Verbose Wasm Build».

## 4.0.0-Preview.12-WASM.9

**Anuncio del equipo**

**WASM.** Se volvieron a generar los enlaces con la versión corregida de `WasmBinder`. Se actualizó la versión del módulo.

## 4.0.0-Preview.12-WASM.10

Rama NAK (temporal) · ID de compilación **20249206**.

**Anuncio del equipo**

Se añadieron `LocalPlayer.Get/SetVelocity` y las propiedades `LocalPlayer.Get/Set` de posición, rotación y velocidad.

Se corrigió el generador de código del serializador. Ahora admite los `WasmBehaviour` dentro de espacios de nombres y maneja correctamente las propiedades automáticas de instancia. También se corrigió el fallo de compilación del AssetBundle causado por los «unserializable types» de la clase auxiliar generada.

**[contexto]** Esta versión salió temporalmente en una rama `NAK` debido a una regresión en la configuración de compilación de la rama WASM.

## 4.0.0-Preview.12-WASM.12

Se omite la versión 11.

**Anuncio del equipo**

Se añadieron los eventos `OnPortalCreated(Portal portal)` y `OnPortalDestroyed(Portal portal)`. Se añadieron enlaces para `CustomRenderTexture`, `Texture2DArray` y `Texture3D`.

Se modificaron la inicialización, la deserialización y las llamadas a métodos de WasmBehaviour. El módulo **ya puede realizar esas operaciones sin reflexión**. Si necesitas activarla, el descriptor del proyecto ahora incluye la opción `Enable Reflection`.

## 4.0.0-Preview.12-WASM.13

Rama WASM · ID de compilación **20599241**.

**Anuncio del equipo**

Se corrigió la serialización de `List<Object>` y `List<WasmBehaviour>`.

## 4.0.0-Preview.12-WASM.14

Rama WASM · ID de compilación **20599241** (reutilizado).

**Anuncio del equipo**

**Se incorporó el sistema de permisos.** Algunas funciones dejaron de estar disponibles por diseño, como `Instantiate` en objetos generables y avatares. La mayoría de los fallos fueron involuntarios porque los permisos predeterminados todavía no eran adecuados para todos los enlaces de la API.

Las excepciones lanzadas desde los enlaces se reenvían al módulo, donde se lanzan sin cerrar la VM. Se añadió la serialización de estructuras, que había quedado pendiente. Se corrigió el funcionamiento del atributo `[SerializeField]`.

## 4.0.0-Preview.12-WASM.15

**Anuncio del equipo**

Se corrigió un fallo al serializar `sbyte`. Los atributos exclusivos de Unity Editor (`ColorUsage`, `HideInInspector`, `Property`, `Space`, `Tooltip`, `Header`) solo se incluyen en el módulo WASM compilado si defines el símbolo `UNITY_EDITOR_ATTRIBUTES`.

## 4.0.0-Preview.13-WASM.16

Rama WASM · ID de compilación **20913710**.

**Anuncio del equipo**

Se incorporó el manejo de `WasmBehaviour` en `Instantiate`, `AddComponent` y `GetComponent`. Se corrigió un problema por el que el tipo real del objeto devuelto por `GetComponent` no coincidía con el del componente encontrado.

**Se añadió la API `CVRInput`.** WASM tiene su propio módulo de entrada. Los scripts de un mundo o de tu propio avatar pueden establecer valores de entrada. Se corrigió un problema por el que `FileStorage` no creaba sus carpetas de trabajo.

## 4.0.0-Preview.13-WASM.17

Rama WASM · ID de compilación **20940079**.

**Anuncio del equipo**

Se corrigió el funcionamiento de las entradas de VR con el módulo de entrada de WASM. Se corrigió un problema por el que `FileStorage` devolvía un archivo con un puntero nulo.

## 4.0.0-Preview.13-WASM.18

Rama WASM · ID de compilación **21097861**.

**Anuncio del equipo**

Se corrigieron los enlaces de `GraphicsBuffer`, necesarios para los shaders de cómputo. Se añadieron enlaces para `GeometryUtility` y `CVRCamera`. Se añadieron símbolos del preprocesador para los contextos de avatar, objeto generable y mundo (`CVR_SCRIPTING_CONTEXT_{AVATAR,PROP,WORLD}`).

## 4.0.0-Preview.13-WASM.18.1

**Anuncio del equipo**

Se corrigió el conflicto entre el ensamblado `Newtonsoft.Json` incluido en el CCK y otros ensamblados de `Newtonsoft.Json`.

## 4.0.0-Preview.16-WASM.18.1

**Anuncio del equipo**

Se corrigieron las subidas en las versiones de Unity 2022.

## 4.0.0-Preview.16-WASM.19

**Anuncio del equipo**

Se añadió `Unity.Mathematics` al módulo WASM. Se corrigió un fallo del módulo con tipos serializables que tenían varias definiciones parciales. Se eliminó el requisito «reflection must be enabled» en varias partes del entorno de ejecución.

## 4.0.0-Preview.16-WASM.20

**Anuncio del equipo**

Se corrigió un fallo en los comportamientos que heredan indirectamente de `WasmBehaviour`. Se aplicaron a `Object.Instantiate` las correcciones necesarias para que funcione sin reflexión.

## 4.0.0-Preview.16-WASM.20.1

**Anuncio del equipo**

Se corrigió un fallo que impedía el funcionamiento de los eventos del juego.

## 4.0.0-Preview.16-WASM.20.2

**Anuncio del equipo**

Se corrigió un fallo que impedía el funcionamiento de todos los eventos de `WasmBehaviour`.

## 4.0.0-Preview.16-WASM.21

**Anuncio del equipo**

Se modificó la serialización y se incorporó un sistema de pruebas para detectar regresiones. Se añadió la serialización de `UnityEvent` en los `WasmBehaviour`. Solo puedes usarla **dentro de tu propio código**. Sirve para crear prefabs que cualquier usuario pueda arrastrar, soltar y conectar sin tener que programar en WASM. Se aplicó a los métodos `GetComponent` que faltaban la corrección para que funcionen sin reflexión.

## 4.0.0-Preview.22-WASM.22

Rama WASM · ID de compilación **22346714**.

**Anuncio del equipo**

Se añadieron los eventos de `ISerializableCallbackReceiver` (OnBeforeSerialize / OnAfterDeserialize).

**Se añadió la API `WorldPermissions`.** Puedes consultar los permisos actuales y solicitar cambios una vez por sesión. Se añadió el evento `OnWorldPermissionsChanged` de WasmBehaviour. **`UserId` y `Username` requieren el permiso User Identity.** El almacenamiento de archivos está sujeto a los permisos File Storage, Read Raw Files y File Storage Limit. La ruta de almacenamiento de los mundos pasó a `AppData\Local\ChilloutVR\WorldData\[guid]\LocalStorage`. Se añadió la interfaz World Permissions, disponible en Permissions dentro del menú World Details. Los mundos pueden pedir permisos una vez por sesión con `WorldPermissions.RequestPermissions(...)`.

Los jugadores en red ahora se identifican por el ID de cliente de DarkRift en lugar del hash del GUID del jugador. Se rehízo la gestión de referencias del administrador de acceso de WASM. **La VM ahora usa la interrupción por épocas para limitar la ejecución**, lo que mejora el rendimiento frente al mecanismo de combustible de Wasmtime. Se simplificó la implementación de la serialización y se quitaron las constantes numéricas cuyo significado no era evidente.

## 4.0.0-Preview.27-WASM.23

Rama `feature_wasm` · ID de compilación **22724834**.

**Anuncio del equipo**

Los mundos pueden usar tres nuevas funciones de la API **Prop**, `SetCollisionExcludeLayers(LayerMask mask)`, `GetCollisionExcludeLayers()` y `ResetCollisionExcludeLayers()`. También se implementaron para **Avatar**, con enlaces que todavía no funcionaban correctamente.

## 4.0.0-Preview.27-WASM.24

Rama `feature_wasm` · ID de compilación **22727107**.

**Anuncio del equipo**

**Se añadió la API `WasmUtils`.**

| Firma |
| --- |
| `CVRScriptObjectContext GetObjectContext()` |
| `CVRScriptScopeContext GetScopeContext(UnityEngine.Object unityObject)` |
| `CVRScriptOwnerContext GetOwnerContext()` |

Cuando un enlace de la API lanza una excepción, el registro de Unity indica qué clase de enlace falló. Así puedes localizarla sin envolver cada llamada desde el módulo en un bloque try/catch.

## 4.0.0-Preview.27-WASM.25

Rama `feature_wasm` · ID de compilación **22791065**.

**Anuncio del equipo**

Se añadieron los siguientes miembros a **LocalPlayer**, solo para mundos.

| Miembro | Notas |
| --- | --- |
| `IgnoreCollision(Collider collider, bool ignore)` | Aplica `Physics.IgnoreCollision` a todos los colisionadores del jugador. |
| `SetHeadHiddenCamera(Camera camera, bool hideHead)` | El sistema que oculta la cabeza del jugador local lo hace al dispararse `OnPreCull` en la cámara que indiques. |
| `Respawn()` | Sin notas. |

La nueva API **WorldSettings**, exclusiva de mundos, añade `SetPropVisibility(bool)` y `SetPlayerVisibility(bool)`. Tienen el mismo efecto que `CVRWorld.SetPlayerPropVisibility` y `SetPlayerRemotePlayerVisibility`. Se quitaron las implementaciones vacías de `CanUseFileStorage` y `RequestUseFileStorage` de `FileStorage`.

**[verificado]** El adaptador `FileStorage` del CCK actual se usa sin los métodos auxiliares `CanUseFileStorage` y `RequestUseFileStorage`. Llama a `WorldPermissions.Request(new WorldPermissions { FileStorageApiAllowed = true, ... })` y comprueba `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` en `OnWorldPermissionsChanged` antes de acceder al almacenamiento.

## 4.0.0-Preview.27-WASM.26

Rama `feature_wasm` · ID de compilación **22792582**.

**Anuncio del equipo**

| API | Miembro | Notas |
| --- | --- | --- |
| **LocalPlayer** (solo mundos) | `SetPositionAndRotation(Vector3 position, Quaternion rotation, bool updateGround = false)` | Es más eficiente y predecible que llamar a `SetPosition` y `SetRotation` por separado. Usa `updateGround = true` para volver a calcular el acoplamiento al suelo o a la plataforma. |
| **LocalPlayer** (solo mundos) | `SignalDiscontinuity()` | Llámalo después de mover al jugador. La dinámica del avatar y la interpolación de los jugadores remotos omiten el trayecto intermedio. Tanto tú como los demás jugadores ven el cambio de posición al instante. |
| **Networking** | `long GetServerStartTime()` | Marca de tiempo Unix (ms) del arranque del servidor. |
| **Networking** | `long GetServerUptime()` | Tiempo que lleva activo el servidor (ms). |

## 4.0.0-Preview.27-WASM.27

Rama `feature_wasm` · ID de compilación **22810120**.

> *«Esta versión incluye varios cambios incompatibles en las API existentes. Como ya comentamos, seguimos en la fase inicial de diseño y desarrollo, así que estos cambios serán frecuentes. Cuando cambien las API, por lo general tendrás que retocar el código y volver a compilarlo».*

**Cambio incompatible. Las propiedades pasan a ser métodos `Get*()`.** Según el equipo, el objetivo es hacer visible el costo de convertir y transferir datos. La convención se aplica solo a las API de CVR. Se está evaluando añadir el sufijo `Api` a todas ellas (por ejemplo, `PlayerApi`, `AvatarApi`, `PropApi`, `PortalApi`, `CloneApi`) para evitar conflictos de nombres con `UnityEngine.Avatar` y el componente `CVRAvatar`.

**Cambios en Prop**

| Antes | Ahora |
| --- | --- |
| Propiedad `Spawner` | `GetSpawner()` |
| Propiedad `RootObject` | `GetRootObject()` |
| Propiedad `RootTransform` | `GetRootTransform()` |
| Propiedad `Name` | `GetName()` |
| Propiedad `ContentId` | `GetContentId()` |

**Cambios en Player**

| Antes | Ahora |
| --- | --- |
| `UserId` | `GetUserId()` |
| `Username` | `GetUsername()` |
| `NetworkId` | `GetNetworkId()` |
| `GameObject` | `GetGameObject()` |
| `VoicePoint` | `GetVoicePoint()` |
| `ViewPoint` | `GetViewPoint()` |

**Cambios en Avatar**

| Antes | Ahora |
| --- | --- |
| `Wearer` | `GetWearer()` |
| `RootObject` | `GetRootObject()` |
| `RootTransform` | `GetRootTransform()` |
| `Name` | `GetName()` |
| `ContentId` | `GetContentId()` |

También se añadieron a **Avatar** los métodos `SetCollisionExcludeLayers(LayerMask)`, `GetCollisionExcludeLayers()` y `ResetCollisionExcludeLayers()`.

La API `CVR.Avatar` y sus enlaces ya funcionan (por ejemplo, `Avatar localAvatar = LocalPlayer.PlayerObject.GetWornAvatar();`). Se corrigieron las comprobaciones de vigencia, que fallaban desde el cambio en la gestión de referencias del administrador de acceso. **Se retiró el requisito del permiso de mundo User Identity para `Username`.** Puedes llamar a `GetUsername()` sin `AccessUserIdentity`. `GetUserId()` sigue requiriendo ese permiso. Se añadieron los enlaces de Avatar, Prop y Player al mecanismo que transfiere excepciones entre el anfitrión y el módulo. También se ajustó el registro de errores para identificar la clase de enlace cuando esta lanza una excepción.
