---
title: "Enlaces del CCK y de RCC"
description: "Componentes del CCK y tipos de Realistic Car Controller que los módulos CVR.CCK y RCC exponen a los scripts de Lua de ChilloutVR."
tags: [lua, api, bindings, cck]
source: "ABI.Scripting.CVRSTL.Common.Modules.CVR_CCKLuaModule (Assembly-CSharp.dll)"
sourceHash: "3e9728a02135"
---

Lua accede a los componentes del CCK y a los vehículos mediante dos módulos. `require("CVR.CCK")` expone 83 tipos de componentes del CCK, junto con sus enumeraciones y algunos constructores, mientras que `require("RCC")` expone 20 tipos de Realistic Car Controller. Al adaptar un script de una versión anterior, hay que tener en cuenta que `CVRAvatarPickupMarker`, `SpawnablePickupMarker` y `ControlPermission` del reproductor de video ya no están disponibles en la versión actual del juego.

El [catálogo de enlaces de la API](./bindings) describe el funcionamiento de las clases envolventes y las [páginas de los componentes del CCK](/cck/) explican qué hace cada componente.

## `CVR.CCK` [#cvrcck]

```lua
CCK = require("CVR.CCK")
```

Las tablas siguientes agrupan por función los 83 tipos del CCK que registra el módulo.

### Avatares y objetos agarrables [#avatar--pickup]

| Tipo expuesto | Resumen |
| --- | --- |
| `CVRAvatar` | Componente raíz del avatar, con `voicePitch`, `voiceGain`, los ajustes de visemas, `CVRAvatarVisemeMode` y `CVRAvatarVoiceParent`. |
| `CVRAvatarAdvancedTaggingEntry` | Entrada del etiquetado avanzado de un avatar, que contiene el tipo y la máscara de etiquetas. |
| `CVRPickupObject` | Componente que permite agarrar un objeto. Expone `gripType`, `maximumGrabDistance`, `autoHold`, `disallowTheft`, `IsPickedUp`, `GrabbedBy`, `HeldBy`, `IsHeldByOther` e `IsGrabbedByMe`. |
| `CVRAttachment` | Componente que acopla un objeto a un hueso o a un rastreador. Expone `AttachmentType`, `BoneType` y `TrackerType`. |
| `Pickupable`, `SnappingReference`, `CVRSnappingPoint` | Tipos que permiten agarrar y acoplar props. |

### Advanced Avatar Settings [#advanced-avatar-settings]

| Tipo expuesto | Resumen |
| --- | --- |
| `CVRAdvancedAvatarSettingsPointer` | Instancia del puntero del menú de AAS. |
| `CVRAdvancedAvatarSettingsTrigger` | Zona de activación de AAS que sirve de destino para el puntero. |

### Props y estado sincronizado en red [#spawnable--networked-state]

| Tipo expuesto | Resumen |
| --- | --- |
| `CVRSpawnable` | Componente raíz del prop, con `props`, `subSyncs`, los metadatos de generación, `SpawnableType` y `PropPrivacy`. |
| `CVRSpawnableValue` | Valor de un prop que se sincroniza en red. |
| `CVRSpawnableMenuValue` | Valor asociado a un menú del prop. Se crea con `CCK.NewCVRSpawnableMenuValue()`. |
| `CVRSpawnableSubSync` | Sincronización secundaria de una transformación hija de un prop. La entrada se crea con `CCK.NewCVRSpawnableSubSync()`. |
| `CVRSpawnableTrigger` | Zona de activación de un prop. |
| `CVRObjectSync`, `CVRObjectSyncTask` | Componente genérico que sincroniza un objeto en red y tarea que controla esa sincronización (`TaskType`). |
| `CVRParameterStream`, `CVRParameterStreamEntry` | Parámetros que se transmiten por la red (`ReferenceType`). |
| `CVRVariableBuffer` | Búfer que permite compartir variables entre scripts. |

### Controladores [#drivers]

| Tipo expuesto | Resumen |
| --- | --- |
| `AnimatorDriver`, `AnimatorDriverTask`, `CVRAnimatorDriver` | Control de los parámetros del Animator a partir de valores procedentes del CCK (`AnimatorType`). |
| `BodyControl`, `BodyControlTask` | Zonas de activación y desactivación de la IK del cuerpo (`BodyMask`). |
| `CVRAudioDriver`, `CVRAudioMaterialParser` | Control de materiales en función del audio (`AudioDataType`). |
| `CVRMaterialDriver`, `CVRMaterialDriverTask`, `CVRMaterialUpdater`, `CVRGlobalMaterialPropertyUpdater`, `CVRGlobalShaderUpdater` | Control de materiales y shaders durante la ejecución (`Type`). |
| `CVRCustomRenderTextureUpdater` | Componente que actualiza una Custom Render Texture. |

:::note[Próximamente en public-nightly]
Desde la compilación 27128313 (2026-12-03), la clase envolvente de `CVRCustomRenderTextureUpdater` incluye la propiedad `updatePeriod : float`, que establece el intervalo en segundos entre actualizaciones. Con un valor de `0`, la textura se actualiza en cada fotograma. Los scripts de avatar, prop y mundo pueden leer la propiedad en componentes de cualquier propietario. Los scripts de eventos carecen de ese permiso. La escritura se limita a los componentes que forman parte del mismo contenido que el script (alcance `SELF`). La página de [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater) describe el componente.
:::

### Interacción [#interaction]

| Tipo expuesto | Resumen |
| --- | --- |
| `CVRInteractable` | Marca el objeto como interactivo. `CustomTrigger()` ejecuta las acciones del activador personalizado y `CustomTriggerAtIndex(int)` ejecuta la acción que corresponde al índice indicado. |
| `CVRInteractableAction` | Acción que se puede vincular (`ActionRegister`, `ExecutionType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`). |
| `CVRInteractableActionData`, `CVRInteractableActionOperation` | Datos de una operación de la acción, con el tipo que indica `ActionType`. |
| `CVRToggleStatePointer`, `CVRToggleStateTrigger` | Zonas para cambiar el estado seleccionado. |
| `CVRAction` | Componente marcador de una acción. |
| `CVRPointer` | Componente que actúa como puntero en menús e interacciones. |
| `Interactable` | Clase base de los objetos interactivos, definida en `ABI_RC.Core.InteractionSystem.Base`. |

### Mundos e instancias [#world--instance]

| Tipo expuesto | Resumen |
| --- | --- |
| `CVRBuilderSpawnable` | Registro de props desde el mundo. |
| `CVRDataStore` | Componente que almacena los datos del mundo. |
| `CVRDistanceConstrain`, `CVRDistanceLod`, `CVRDistanceLodGroup` | Restricciones y niveles de detalle (LOD) que dependen de la distancia. |
| `CVRMovementParent` | Establece una transformación padre respecto a la cual se mueve el jugador. |
| `CVRNavController` | Guía el movimiento de la IA mediante la malla de navegación. |
| `CVRObjectCatalogCategory`, `CVRObjectCatalogEntry`, `CVRObjectLibrary` | Catálogos y bibliotecas con los objetos del mundo. |
| `CVRMirror` | Componente para añadir un espejo. |
| `CVRPortalMarker` | Marca el destino de un portal. |
| `CVRSkyboxManipulator` | Permite modificar el skybox durante la ejecución. |
| `CVRCameraHelper` | Componente auxiliar para el volumen de visión de la cámara. |
| `CVRBlitter` | Componente de copia de texturas de renderizado. |
| `CVRSharedPhysicsController` | Controlador de la escena de física compartida. |
| `FluidVolume` | Volumen que permite nadar en su interior. |
| `GravityZone` | Sustituye la gravedad dentro de la zona que delimita. |
| `GameInstanceController` | Controlador específico de cada instancia. |
| `ScoreBoardController`, `ScoreBoardDisplayElementsTeam` | Componentes de la interfaz del marcador. |
| `ControlPoint` | Punto que sirve de objetivo de captura. |

### Respuesta háptica y seguimiento facial [#haptics--face-tracking]

| Tipo expuesto | Resumen |
| --- | --- |
| `CVRHapticZone`, `CVRHapticAreaChest` | Zonas de respuesta háptica. |
| `CVRFaceTracking` | Componente que da acceso a los parámetros de seguimiento facial. |
| `CVRParticleSound` | Reproduce un sonido cuando se produce una colisión de partículas. |

:::note[Próximamente en public-nightly]
Desde la compilación 27075534 (2026-12-02), la clase envolvente de `CVRFaceTracking` incorpora los miembros de la tabla. Al igual que con las propiedades existentes, los scripts de avatar, prop y mundo pueden leerlos en componentes de cualquier propietario. Los scripts de eventos carecen de ese permiso. Solo se pueden modificar las dos propiedades `PauseBuiltIn` en componentes que formen parte del mismo contenido que el script (alcance `SELF`). El método estático está disponible a través de `CCK.CVRFaceTracking`. La página de [CVR Face Tracking](/cck/components/cvr-face-tracking) explica qué controlan estos miembros.

| Miembro | Descripción |
| --- | --- |
| `PauseBuiltInBlinking : bool` | Propiedad de lectura y escritura que indica si el componente puede suspender el parpadeo integrado al asignar una expresión de cierre de ojos. |
| `PauseBuiltInGaze : bool` | Propiedad de lectura y escritura que indica si el componente puede suspender el movimiento ocular integrado al asignar una expresión de dirección de la mirada. |
| `AnySyncExpressions(components, out eyes, out mouth) : bool` | Método estático que devuelve verdadero si algún componente activo de la lista, con el seguimiento facial habilitado, procesó en su última actualización local los ojos o la boca mientras había datos de seguimiento de la parte correspondiente. El procesamiento de los ojos requiere que se haya asignado `FaceMesh` y que el componente esté en modo Unified Expressions. El de la boca puede ocurrir en cualquiera de los dos modos. `eyes` y `mouth` indican qué parte se procesó. Solo se tienen en cuenta las copias locales. |

En la compilación 27128313 (2026-12-03) se retiran los demás miembros incorporados en la compilación 27075534. La retirada afecta a `IsLocal`, `OverridesBlinking`, `OverridesGaze`, `SyncUpdatedEyeExpressions`, `SyncUpdatedMouthExpressions` y a los métodos estáticos `AnyBlinkingOverride` y `AnyGazeOverride`. Para adaptar un script de la compilación nocturna anterior que use estos miembros, hay que retirar las llamadas y referencias correspondientes.
:::

### Combate y daño [#combat--damage]

| Tipo expuesto | Resumen |
| --- | --- |
| `CombatSystem` | Conjunto de reglas de combate (`RespawnBehavior`). |
| `Damage`, `DamageHit` | Eventos de daño. |
| `Health`, `ObjectHealth` | Componentes que gestionan los puntos de salud. |
| `GunController` | Componente que controla un arma de fuego. |
| `ForceApplicator` | Aplica la fuerza que produce un empujón o un retroceso. |
| `PhysicsInfluencer` | Modifica el comportamiento físico de un objeto concreto. |

### Video [#video]

| Tipo expuesto | Resumen |
| --- | --- |
| `CVRVideoPlayer` | Reproductor de video con acceso a `Play`, `Pause`, `Next`, `Previous`, `SetVideo`, `SetTime`, `IsPlaying`, `CurrentPlaylist` y `CurrentPlaylistVideo` (`PlayerState`). |
| `CVRVideoPlayerPlaylist`, `CVRVideoPlayerPlaylistEntity` | Tipos para reproducir listas de videos. |

### Shaders [#shaders]

| Tipo expuesto | Resumen |
| --- | --- |
| `PlayerMaterialParser` | Interpreta, para cada jugador, los valores globales de shader. |

### Integración con scripts [#scripting-bridge]

| Tipo expuesto | Resumen |
| --- | --- |
| `CVRBaseLuaBehaviour` | Clase de la que derivan todos los comportamientos de Lua de CVR, descrita en [Comportamiento de Lua](./lua-behaviour). |
| `CVRLuaClientBehaviour` | Comportamiento de Lua que se ejecuta en el cliente en props y avatares. |
| `CVRBaseLuaBehaviour.BoundObject` | Estructura con el nombre y la referencia de una fila de `BoundObjects`. |
| `CVRAssetInfo` | Datos de la raíz del recurso, que incluyen `AssetType`, el GUID y la información de subida. |

### Enumeraciones del módulo CCK (acceso sin instancia de la clase envolvente) [#cck-module-enums-accessed-without-a-wrapper-instance]

`CVR_CCKLuaModule` registra las enumeraciones mediante `UserData.CreateStatic`, lo que permite acceder a sus valores directamente, como en `CCK.PropPrivacy.Private`. El módulo registra `ActionRegister`, `ActionType`, `AnimatorType`, `AssetType`, `AttachmentType`, `AudioDataType`, `BodyMask`, `BoneType`, `CVRAvatarVisemeMode`, `CVRAvatarVoiceParent`, `ExecutionType`, `GripType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`, `PlayerState`, `PropPrivacy`, `ReferenceType`, `RespawnBehavior`, `SpawnableType`, `Tags`, `TaskType`, `TrackerType` y `Type` (`CVRMaterialDriverTask.Type`).

### Constructores del módulo CCK [#cck-module-constructors]

La mayoría de los tipos del CCK se obtienen de la escena, aunque para algunos el módulo ofrece constructores que se pueden invocar desde Lua.

```lua
CCK.NewCVRDistanceLodGroup()
CCK.NewCVRObjectCatalogCategory()
CCK.NewCVRObjectCatalogEntry()
CCK.NewCVRSpawnableMenuValue()
CCK.NewCVRSpawnableSubSync()
CCK.NewCVRSpawnableValue()
```

## `RCC` (Realistic Car Controller) [#rcc-realistic-car-controller]

```lua
RCC = require("RCC")
```

| Tipo expuesto | Resumen |
| --- | --- |
| `RCC` | Punto de acceso principal al módulo. |
| `RCC_CarControllerV3` | Controlador del vehículo con acceso al acelerador, el freno, la dirección, la marcha, los ajustes de audio y los daños en las ruedas. |
| `RCC_CarControllerV3.ConfigureVehicleSubsteps` | Estructura con los ajustes de los subpasos de la simulación física. |
| `RCC_CarControllerV3.Gear` | Estructura con la relación de transmisión de una marcha. |
| `RCC_Camera`, `RCC_CinematicCamera` | Rigs de las cámaras del vehículo. |
| `RCC_Caliper`, `RCC_Exhaust`, `RCC_Light`, `RCC_Mirror` | Piezas que determinan el aspecto del vehículo. |
| `RCC_Core`, `RCC_Settings`, `RCC_Version`, `RCC_AssetPaths` | Estado y ajustes globales de RCC. |
| `RCC_FuelStation`, `RCC_RepairStation`, `RCC_Teleporter`, `RCC_Waypoint`, `RCC_SceneManager` | Componentes que se colocan en el mundo para prestar servicio a los vehículos. |
| `RCC_Inputs` | Estructura con las entradas del acelerador, el freno, la dirección, el freno de mano y el embrague. |

El módulo expone las enumeraciones `AudioType`, `IndicatorsOn`, `WheelDamage` y `WheelType`, todas anidadas en `RCC_CarControllerV3`.
