---
title: "Enlaces del CCK y de RCC"
description: "Componentes del CCK y tipos de Realistic Car Controller disponibles en Lua de ChilloutVR mediante los módulos CVR.CCK y RCC."
tags: [lua, api, bindings, cck]
source: "ABI.Scripting.CVRSTL.Common.Modules.CVR_CCKLuaModule (Assembly-CSharp.dll)"
sourceHash: "8c5786ddcee1"
---

Lua dispone de dos módulos para acceder a componentes del CCK y a vehículos. `require("CVR.CCK")` expone 83 tipos de componentes del CCK, junto con sus enumeraciones y algunos constructores, y `require("RCC")` expone 20 tipos de Realistic Car Controller. Al adaptar scripts antiguos, hay que tener en cuenta que `CVRAvatarPickupMarker`, `SpawnablePickupMarker` y la enumeración `ControlPermission` del reproductor de video ya no están disponibles en la versión actual del juego.

Las tablas resumen cada tipo sin enumerar todos sus miembros. El [catálogo de enlaces de la API](./bindings) explica cómo funcionan los tipos de Unity y del CCK en Lua y las [páginas de los componentes del CCK](/cck/) describen la función de cada componente. Se puede consultar cualquier componente al que tenga acceso el script. Para modificar un campo o usar la mayoría de los métodos, el componente debe pertenecer al mismo contenido que el script. Algunos métodos se pueden ejecutar en componentes de cualquier propietario, como `CVRSpawnable.SetValue`, la mayoría de los métodos de `CVRPickupObject` (`ForcePickup`, `ForceRelease`, `ResetLocation`, `SetAutoHold`, los métodos de escritura de los ajustes de reaparición, `UseDown` y `UseUp`), `CVRAttachment.DeAttach`, los métodos de daño de `Health`, `ObjectHealth` y `CombatSystem`, `CVRAudioDriver.PlaySound` y los métodos `CallGlobalFunction`, `Crash` y `Destroy` de un `CVRLuaClientBehaviour`. Los scripts de otros contenidos también pueden invocarlos en los props, por lo que conviene que estos sigan funcionando aunque se produzcan llamadas externas.

## `CVR.CCK` [#cvrcck]

```lua
CCK = require("CVR.CCK")
```

El módulo contiene 83 tipos del CCK, agrupados por función a continuación. Algunos solo funcionan en scripts de mundo: `CVRVideoPlayer` y sus listas de reproducción, y `CVRVariableBuffer`.

### Avatares y objetos agarrables [#avatar--pickup]

| Tipo | Resumen |
| --- | --- |
| `CVRAvatar` | Componente raíz del avatar: `viewPosition`, `voicePosition`, `voiceParent`, `useVisemeLipsync`, `visemeMode`, ajustes de parpadeo y movimiento ocular, `WornByMe`, `WornByFriend`, `GetViewWorldPosition`, `GetVoiceWorldPosition`. |
| `CVRAvatarAdvancedTaggingEntry` | Entrada de etiquetado avanzado de un avatar (tipo y máscara de etiquetas). |
| `CVRPickupObject` | Componente para agarrar objetos: `gripType`, `maximumGrabDistance`, `autoHold`, `disallowTheft`, `IsPickedUp`, `GrabbedBy`, `HeldBy`, `IsHeldByOther`, `IsGrabbedByMe`, `ControllerRay`. |
| `CVRAttachment` | Acopla un objeto a un hueso o a un rastreador: `attachmentType`, `boneType`, `trackerType`, `IsAttached`, `Attach`, `DeAttach`. |
| `Pickupable`, `SnappingReference`, `CVRSnappingPoint` | Tipos para agarrar y acoplar props. |

### Advanced Avatar Settings [#advanced-avatar-settings]

| Tipo | Resumen |
| --- | --- |
| `CVRAdvancedAvatarSettingsPointer` | Instancia del puntero del menú. |
| `CVRAdvancedAvatarSettingsTrigger` | Zona de activación de AAS que sirve de destino para el puntero. |

### Props y estado sincronizado en red [#spawnable--networked-state]

| Tipo | Resumen |
| --- | --- |
| `CVRSpawnable` | Componente raíz del prop: `syncValues`, `subSyncs`, `SetValue`, `IsMine`, `SpawnedByMe`, `ownerId`, `propPrivacy`, `spawnableType`, `Delete`. Si se llama a `Delete()` sobre un prop propio desde el cliente que lo generó, se elimina para todos. En los demás clientes solo se oculta. `ForceUpdate` y `SetSyncTickRate` siguen disponibles para que se puedan cargar scripts antiguos, pero no tienen efecto. |
| `CVRSpawnableValue` | Valor sincronizado de un prop. |
| `CVRSpawnableMenuValue` | Valor de un prop asociado al menú (se crea mediante `CCK.NewCVRSpawnableMenuValue()`). |
| `CVRSpawnableSubSync` | Sincronización secundaria de una transformación hija de un prop (se crea mediante `CCK.NewCVRSpawnableSubSync()`). |
| `CVRSpawnableTrigger` | Zona de activación de un prop. |
| `CVRObjectSync`, `CVRObjectSyncTask` | Sincronizan la posición, la rotación, el estado de activación y quién sostiene un objeto del mundo para todos los jugadores de la instancia. Véase [CVR Object Sync](/cck/components/cvr-object-sync). |
| `CVRParameterStream`, `CVRParameterStreamEntry` | Transmiten valores del juego, como el tiempo, las entradas o el seguimiento, a parámetros del Animator, búferes de variables o valores sincronizados. Véase [CVR Parameter Stream](/cck/components/cvr-parameter-stream). |
| `CVRVariableBuffer` | Valor de coma flotante que otros componentes del CCK pueden consultar y modificar: `value`, `defaultValue`, `SetValue`. Solo para scripts de mundo. |

### Controladores [#drivers]

| Tipo | Resumen |
| --- | --- |
| `AnimatorDriver`, `AnimatorDriverTask`, `CVRAnimatorDriver` | `AnimatorDriver` es el comportamiento de estado que modifica parámetros del Animator al entrar o salir de un estado. `CVRAnimatorDriver` copia los valores de las ranuras animadas a parámetros de otros componentes Animator. Véanse [Animator Driver](/cck/state-behaviours/animator-driver) y [CVR Animator Driver](/cck/components/cvr-animator-driver). |
| `BodyControl`, `BodyControlTask` | Comportamiento de estado que activa o desactiva la IK de una parte del cuerpo del jugador local. Véase [BodyControl](/cck/state-behaviours/body-control). |
| `CVRAudioDriver`, `CVRAudioMaterialParser` | `CVRAudioDriver` cambia el clip de un AudioSource (`PlaySound`, `PlayNext`, `PlayPrev`). `CVRAudioMaterialParser` copia datos de audio a parámetros del shader. |
| `CVRMaterialDriver`, `CVRMaterialDriverTask`, `CVRMaterialUpdater`, `CVRGlobalMaterialPropertyUpdater`, `CVRGlobalShaderUpdater` | Modifican propiedades de materiales y shaders a partir de ranuras animadas, la velocidad del objeto o valores globales. |
| `CVRCustomRenderTextureUpdater` | Actualiza una Custom Render Texture (CRT). |

`CVRCustomRenderTextureUpdater` tiene la propiedad `updatePeriod : float`, que expresa el intervalo en segundos entre actualizaciones (`0` actualiza la textura cada fotograma). Cualquier script puede consultarla, pero solo puede modificarla en componentes del contenido al que pertenece. Véase [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater).

### Interacción [#interaction]

| Tipo | Resumen |
| --- | --- |
| `CVRInteractable` | Marca un objeto como interactivo. `CustomTrigger()` ejecuta sus acciones de activación personalizada y `CustomTriggerAtIndex(int)` ejecuta la acción del índice indicado. |
| `CVRInteractableAction` | Acción que se puede vincular (`ActionRegister`, `ExecutionType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`). |
| `CVRInteractableActionData`, `CVRInteractableActionOperation` | Datos de una operación de la acción, con el tipo indicado por `ActionType`. |
| `CVRToggleStatePointer`, `CVRToggleStateTrigger` | Zonas de cambio del estado seleccionado. |
| `CVRAction` | Componente marcador de una acción. |
| `CVRPointer` | Componente de puntero para menús e interacciones. |
| `Interactable` | Tipo base de `CVRInteractable`, por lo que un `CVRInteractable` también tiene estos miembros de solo lectura. `IsHovering` e `IsInteracting` indican si el jugador local está señalando el objeto o mantiene pulsado el botón de interacción sobre él. `HoveringController` e `InteractingController` devuelven el [`ControllerRay`](./bindings#cvr) del jugador local que realiza esa acción (un objeto vacío si no hay ninguno, por lo que antes se debe consultar `IsHovering` o `IsInteracting`). `HoveringControllers` e `InteractingControllers` enumeran todos los rayos correspondientes. `IsInteractable` indica si el botón de interacción funciona sobre el objeto, `CanInteract` si está disponible en ese momento, `AllowMultipleInteractions` si varios rayos pueden interactuar a la vez (nunca en un `CVRInteractable`) e `IsInteractableWithinRange(position)` si `position` está lo bastante cerca para interactuar. |

### Mundos e instancias [#world--instance]

| Tipo | Resumen |
| --- | --- |
| `CVRBuilderSpawnable` | Registro de props desde el mundo. |
| `CVRDataStore` | Componente de almacenamiento de datos del mundo. |
| `CVRDistanceConstrain`, `CVRDistanceLod`, `CVRDistanceLodGroup` | Restricciones y niveles de detalle (LOD) según la distancia. |
| `CVRMovementParent` | Establece una transformación padre respecto a la cual se mueve el jugador. |
| `CVRNavController` | Controla el movimiento de la IA mediante la malla de navegación. |
| `CVRObjectCatalogCategory`, `CVRObjectCatalogEntry`, `CVRObjectLibrary` | Catálogos y bibliotecas de objetos del mundo. |
| `CVRMirror` | Componente de espejo. |
| `CVRPortalMarker` | Marcador del destino de un portal. |
| `CVRSkyboxManipulator` | Control del skybox durante la ejecución. |
| `CVRCameraHelper` | Componente auxiliar para el volumen de visión de la cámara. |
| `CVRBlitter` | Componente de copia de RenderTexture. |
| `CVRSharedPhysicsController` | Controlador de la escena de física compartida. |
| `FluidVolume` | Volumen en el que se puede nadar. |
| `GravityZone` | Sustituye la gravedad dentro de una zona. |
| `GameInstanceController` | Controlador de cada instancia. |
| `ScoreBoardController`, `ScoreBoardDisplayElementsTeam` | Interfaz del marcador. |
| `ControlPoint` | Punto que sirve de objetivo de captura. |

### Respuesta háptica y seguimiento facial [#haptics--face-tracking]

| Tipo | Resumen |
| --- | --- |
| `CVRHapticZone`, `CVRHapticAreaChest` | Zonas de respuesta háptica. |
| `CVRFaceTracking` | Acceso a los parámetros de seguimiento facial. |
| `CVRParticleSound` | Reproduce sonido cuando una partícula colisiona. |

`CVRFaceTracking` dispone de los siguientes miembros además de los campos habituales del componente. Cualquier script puede consultarlos, pero solo puede modificar las dos propiedades `PauseBuiltIn` en un componente de su mismo contenido. En [CVR Face Tracking](/cck/components/cvr-face-tracking) se explica qué controlan.

| Miembro | Descripción |
| --- | --- |
| `PauseBuiltInBlinking : bool` | Lectura y escritura. Indica si el componente puede suspender el parpadeo integrado al asignar una expresión de cierre de ojos. |
| `PauseBuiltInGaze : bool` | Lectura y escritura. Indica si el componente puede suspender el movimiento ocular integrado al asignar una expresión de dirección de la mirada. |
| `AnySyncExpressions(components) : bool, bool, bool` | Método estático, disponible mediante `CCK.CVRFaceTracking.AnySyncExpressions`. Requiere una lista de C# de componentes de seguimiento facial que Lua no puede crear. Si se pasa una tabla con los componentes obtenidos mediante `GetComponent`, se produce un error. Esta función auxiliar no se puede usar desde Lua en la versión actual del juego. |

Los scripts creados para compilaciones nocturnas anteriores a 2026.4.0 deben prescindir de `IsLocal`, `OverridesBlinking`, `OverridesGaze`, `SyncUpdatedEyeExpressions`, `SyncUpdatedMouthExpressions`, `AnyBlinkingOverride` y `AnyGazeOverride`, ya que se retiraron antes de la publicación de la versión estable.

### Combate y daño [#combat--damage]

| Tipo | Resumen |
| --- | --- |
| `CombatSystem` | Reglas de combate del mundo: salud, armadura, escudo y reaparición del jugador local. Véase [Combat System](/cck/components/combat-system). |
| `Damage`, `DamageHit` | Eventos de daño. |
| `Health`, `ObjectHealth` | Componentes de puntos de salud. |
| `GunController` | Controlador de armas de fuego. |
| `ForceApplicator` | Fuente de fuerza de empuje o retroceso. |
| `PhysicsInfluencer` | Influencia sobre la física de un objeto concreto. |

### Video [#video]

| Tipo | Resumen |
| --- | --- |
| `CVRVideoPlayer` | Solo para scripts de mundo. Reproductor de video: `Play`, `Pause`, `Next`, `Previous`, `SetVideo`, `SetTime`, `IsPlaying`, `CurrentPlaylist`, `CurrentPlaylistVideo`, `PlayerState`. |
| `CVRVideoPlayerPlaylist`, `CVRVideoPlayerPlaylistEntity` | Solo para scripts de mundo. Listas de reproducción y sus entradas. |

### Shaders [#shaders]

| Tipo | Resumen |
| --- | --- |
| `PlayerMaterialParser` | Interpreta los valores globales de shader de cada jugador. |

### Integración con scripts [#scripting-bridge]

| Tipo | Resumen |
| --- | --- |
| `CVRBaseLuaBehaviour` | Clase base de los comportamientos de Lua de CVR. Véase [Comportamiento de Lua](./lua-behaviour). |
| `CVRLuaClientBehaviour` | Comportamiento de Lua que se ejecuta en el cliente en props y avatares. |
| `CVRBaseLuaBehaviour.BoundObject` | Entrada de Bound Objects (nombre y referencia). |
| `CVRAssetInfo` | `AssetType`, GUID e información de subida en la raíz del recurso. |

### Enumeraciones del CCK [#cck-enums]

El módulo también contiene las enumeraciones del CCK, de modo que se puede escribir directamente `CCK.PropPrivacy.owner` (el otro valor es `CCK.PropPrivacy.everyone`). Las enumeraciones son `ActionRegister`, `ActionType`, `AnimatorType`, `AssetType`, `AttachmentType`, `AudioDataType`, `BodyMask`, `BoneType`, `CVRAvatarVisemeMode`, `CVRAvatarVoiceParent`, `ExecutionType`, `GripType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`, `PlayerState`, `PropPrivacy`, `ReferenceType`, `RespawnBehavior`, `SpawnableType`, `Tags`, `TaskType`, `TrackerType`, `Type` (`CVRMaterialDriverTask.Type`).

### Creación de objetos del CCK [#creating-cck-objects]

La mayoría de los tipos del CCK se obtienen de la escena, aunque algunos se pueden crear desde Lua:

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

| Tipo | Resumen |
| --- | --- |
| `RCC` | Punto de acceso principal. Su creación y el acceso a sus miembros estáticos solo funcionan en scripts de mundo. |
| `RCC_CarControllerV3` | Controlador del vehículo: acelerador, freno, dirección, marcha, ajustes de audio y daños en las ruedas. |
| `RCC_CarControllerV3.ConfigureVehicleSubsteps` | Estructura de configuración de los subpasos de física. |
| `RCC_CarControllerV3.Gear` | Estructura con la relación de transmisión de cada marcha. |
| `RCC_Camera`, `RCC_CinematicCamera` | Rigs de cámara del vehículo. |
| `RCC_Caliper`, `RCC_Exhaust`, `RCC_Light`, `RCC_Mirror` | Piezas estéticas del vehículo. |
| `RCC_Core`, `RCC_Settings`, `RCC_Version`, `RCC_AssetPaths` | Estado y configuración globales de RCC. |
| `RCC_FuelStation`, `RCC_RepairStation`, `RCC_Teleporter`, `RCC_Waypoint`, `RCC_SceneManager` | Componentes de servicio para vehículos que se colocan en el mundo. |
| `RCC_Inputs` | Estructura de entradas (acelerador, freno, dirección, freno de mano y embrague). |

Las enumeraciones del módulo son `AudioType`, `IndicatorsOn`, `WheelDamage` y `WheelType`, todas anidadas en `RCC_CarControllerV3`.
