---
title: "Enlaces de CCK y RCC"
description: "Componentes del CCK y tipos de Realistic Car Controller disponibles en Lua de ChilloutVR mediante los módulos CVR.CCK y RCC."
tags: [lua, api, bindings, cck]
source: "ABI.Scripting.CVRSTL.Common.Modules.CVR_CCKLuaModule (Assembly-CSharp.dll)"
sourceHash: "3e9728a02135"
---

Lua accede a los componentes del CCK y a los vehículos a través de dos módulos. `require("CVR.CCK")` expone 83 tipos de componentes del CCK, sus enumeraciones y algunos constructores. `require("RCC")` expone 20 tipos de Realistic Car Controller. Si adaptas un script antiguo, ten en cuenta que la versión actual del juego ya no permite acceder a `CVRAvatarPickupMarker`, `SpawnablePickupMarker` ni a `ControlPermission` del reproductor de video.

El [catálogo de enlaces de la API](./bindings) explica cómo funcionan las clases envolventes. En las [páginas de los componentes del CCK](/cck/) puedes consultar qué hace cada componente.

## `CVR.CCK`

```lua
CCK = require("CVR.CCK")
```

El módulo registra 83 tipos del CCK. Las tablas los agrupan por función.

### Avatares y objetos agarrables

| Tipo expuesto | Resumen |
| --- | --- |
| `CVRAvatar` | Componente raíz del avatar. `voicePitch`, `voiceGain`, ajustes de visemas, `CVRAvatarVisemeMode`, `CVRAvatarVoiceParent`. |
| `CVRAvatarAdvancedTaggingEntry` | Entrada de etiquetado avanzado de un avatar (tipo y máscara de etiquetas). |
| `CVRPickupObject` | Componente de objeto agarrable. `gripType`, `maximumGrabDistance`, `autoHold`, `disallowTheft`, `IsPickedUp`, `GrabbedBy`, `HeldBy`, `IsHeldByOther`, `IsGrabbedByMe`. |
| `CVRAttachment` | Acopla un objeto a un hueso o a un rastreador. `AttachmentType`, `BoneType`, `TrackerType`. |
| `Pickupable`, `SnappingReference`, `CVRSnappingPoint` | Permiten agarrar y acoplar objetos generables. |

### Advanced Avatar Settings

| Tipo expuesto | Resumen |
| --- | --- |
| `CVRAdvancedAvatarSettingsPointer` | Instancia del puntero del menú. |
| `CVRAdvancedAvatarSettingsTrigger` | Zona de activación de AAS que sirve de destino para el puntero. |

### Objetos generables y estado en red

| Tipo expuesto | Resumen |
| --- | --- |
| `CVRSpawnable` | Componente raíz del objeto generable. `props`, `subSyncs`, metadatos de generación, `SpawnableType`, `PropPrivacy`. |
| `CVRSpawnableValue` | Valor sincronizado de un objeto generable. |
| `CVRSpawnableMenuValue` | Valor de un objeto generable vinculado a un menú (se crea con `CCK.NewCVRSpawnableMenuValue()`). |
| `CVRSpawnableSubSync` | Sincronización secundaria de un objeto generable (se crea con `CCK.NewCVRSpawnableSubSync()`). |
| `CVRSpawnableTrigger` | Zona de activación de un objeto generable. |
| `CVRObjectSync`, `CVRObjectSyncTask` | Componente genérico para sincronizar un objeto por red y su tarea de sincronización (`TaskType`). |
| `CVRParameterStream`, `CVRParameterStreamEntry` | Parámetros del flujo de red (`ReferenceType`). |
| `CVRVariableBuffer` | Búfer de variables compartido entre scripts. |

### Controladores

| Tipo expuesto | Resumen |
| --- | --- |
| `AnimatorDriver`, `AnimatorDriverTask`, `CVRAnimatorDriver` | Controlan parámetros del Animator a partir de fuentes del CCK (`AnimatorType`). |
| `BodyControl`, `BodyControlTask` | Zonas que activan o desactivan la IK del cuerpo (`BodyMask`). |
| `CVRAudioDriver`, `CVRAudioMaterialParser` | Controlan materiales a partir del audio (`AudioDataType`). |
| `CVRMaterialDriver`, `CVRMaterialDriverTask`, `CVRMaterialUpdater`, `CVRGlobalMaterialPropertyUpdater`, `CVRGlobalShaderUpdater` | Controlan materiales y shaders durante la ejecución (`Type`). |
| `CVRCustomRenderTextureUpdater` | Actualiza una Custom Render Texture. |

:::note[Coming in public-nightly]
Desde la compilación 27128313 (2026-12-03), la clase envolvente de `CVRCustomRenderTextureUpdater` tiene la propiedad `updatePeriod : float`, que indica cuántos segundos pasan entre actualizaciones (`0` actualiza la textura en cada fotograma). Los scripts de avatar, objeto generable o mundo pueden leerla en componentes de cualquier propietario. Los scripts de eventos no pueden leerla. Solo puedes cambiarla en un componente dentro de tu propio contenido (alcance `SELF`). Consulta [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater).
:::

### Interacción

| Tipo expuesto | Resumen |
| --- | --- |
| `CVRInteractable` | Marca un objeto como interactivo. `CustomTrigger()` ejecuta las acciones de su activador personalizado y `CustomTriggerAtIndex(int)` ejecuta una acción por índice. |
| `CVRInteractableAction` | Acción que se puede vincular (`ActionRegister`, `ExecutionType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`). |
| `CVRInteractableActionData`, `CVRInteractableActionOperation` | Datos tipados de una operación de la acción (`ActionType`). |
| `CVRToggleStatePointer`, `CVRToggleStateTrigger` | Zonas que conmutan un estado. |
| `CVRAction` | Componente que sirve de marcador de acción. |
| `CVRPointer` | Componente de puntero para menús e interacciones. |
| `Interactable` | Clase base de los objetos interactivos en `ABI_RC.Core.InteractionSystem.Base`. |

### Mundos e instancias

| Tipo expuesto | Resumen |
| --- | --- |
| `CVRBuilderSpawnable` | Registra objetos generables en el mundo. |
| `CVRDataStore` | Componente de almacenamiento de datos del mundo. |
| `CVRDistanceConstrain`, `CVRDistanceLod`, `CVRDistanceLodGroup` | Restricciones y niveles de detalle (LOD) según la distancia. |
| `CVRMovementParent` | Hace que una transformación actúe como padre para el movimiento del jugador. |
| `CVRNavController` | Controla la navegación de la IA mediante la malla de navegación. |
| `CVRObjectCatalogCategory`, `CVRObjectCatalogEntry`, `CVRObjectLibrary` | Catálogos y bibliotecas de objetos del mundo. |
| `CVRMirror` | Componente de espejo. |
| `CVRPortalMarker` | Marcador del destino de un portal. |
| `CVRSkyboxManipulator` | Controla el skybox durante la ejecución. |
| `CVRCameraHelper` | Funciones auxiliares para el volumen de visión de la cámara. |
| `CVRBlitter` | Copia texturas de renderizado. |
| `CVRSharedPhysicsController` | Controla la escena de física compartida. |
| `FluidVolume` | Volumen en el que se puede nadar. |
| `GravityZone` | Reemplaza la gravedad dentro de una zona. |
| `GameInstanceController` | Controlador de la instancia. |
| `ScoreBoardController`, `ScoreBoardDisplayElementsTeam` | Interfaz del marcador. |
| `ControlPoint` | Punto de captura que sirve como objetivo. |

### Respuesta háptica y seguimiento facial

| Tipo expuesto | Resumen |
| --- | --- |
| `CVRHapticZone`, `CVRHapticAreaChest` | Zonas hápticas. |
| `CVRFaceTracking` | Acceso a los parámetros de seguimiento facial. |
| `CVRParticleSound` | Reproduce un sonido cuando colisiona una partícula. |

:::note[Coming in public-nightly]
Desde la compilación 27075534 (2026-12-02), la clase envolvente de `CVRFaceTracking` incluye los miembros de la tabla. Igual que con las propiedades anteriores, los scripts de avatar, objeto generable o mundo pueden leerlos en componentes de cualquier propietario. Los scripts de eventos no pueden leerlos. Solo puedes cambiar las dos propiedades `PauseBuiltIn` en un componente dentro de tu propio contenido (alcance `SELF`). Puedes llamar al método estático mediante `CCK.CVRFaceTracking`. Consulta [CVR Face Tracking](/cck/components/cvr-face-tracking) para ver qué controlan.

| Miembro | Descripción |
| --- | --- |
| `PauseBuiltInBlinking : bool` | Lectura y escritura. Indica si el componente puede pausar el parpadeo integrado al asignar una expresión de ojos cerrados. |
| `PauseBuiltInGaze : bool` | Lectura y escritura. Indica si el componente puede pausar el movimiento ocular integrado al asignar una expresión de dirección de la mirada. |
| `AnySyncExpressions(components, out eyes, out mouth) : bool` | Método estático. Devuelve verdadero si, en su última actualización local, algún componente activo de la lista con seguimiento facial habilitado procesó los ojos mientras había datos de seguimiento ocular (`FaceMesh` asignado y modo Unified Expressions), o procesó la boca mientras había datos de seguimiento de la boca (en cualquiera de los dos modos). `eyes` y `mouth` indican qué parte se procesó. Solo cuentan las copias locales. |

La compilación 27128313 (2026-12-03) elimina los demás miembros que añadió la compilación 27075534. Son `IsLocal`, `OverridesBlinking`, `OverridesGaze`, `SyncUpdatedEyeExpressions`, `SyncUpdatedMouthExpressions` y los métodos estáticos `AnyBlinkingOverride` y `AnyGazeOverride`. Si tu script los usa en la compilación nocturna anterior, quita esas llamadas o referencias.
:::

### Combate y daño

| Tipo expuesto | Resumen |
| --- | --- |
| `CombatSystem` | Reglas de combate (`RespawnBehavior`). |
| `Damage`, `DamageHit` | Eventos de daño. |
| `Health`, `ObjectHealth` | Componentes de salud. |
| `GunController` | Controlador de armas de fuego. |
| `ForceApplicator` | Aplica un empujón o un retroceso. |
| `PhysicsInfluencer` | Modifica la física de cada objeto. |

### Video

| Tipo expuesto | Resumen |
| --- | --- |
| `CVRVideoPlayer` | Reproductor de video. `Play`, `Pause`, `Next`, `Previous`, `SetVideo`, `SetTime`, `IsPlaying`, `CurrentPlaylist`, `CurrentPlaylistVideo` (`PlayerState`). |
| `CVRVideoPlayerPlaylist`, `CVRVideoPlayerPlaylistEntity` | Gestionan las listas de reproducción. |

### Shaders

| Tipo expuesto | Resumen |
| --- | --- |
| `PlayerMaterialParser` | Interpreta los valores globales de shader de cada jugador. |

### Integración con scripts

| Tipo expuesto | Resumen |
| --- | --- |
| `CVRBaseLuaBehaviour` | Clase base de los comportamientos de Lua de CVR. Consulta [Comportamiento de Lua](./lua-behaviour). |
| `CVRLuaClientBehaviour` | Comportamiento de Lua que se ejecuta en el cliente para objetos generables y avatares. |
| `CVRBaseLuaBehaviour.BoundObject` | Estructura que representa una fila de `BoundObjects` (nombre y referencia). |
| `CVRAssetInfo` | `AssetType`, GUID y datos de subida en la raíz del recurso. |

### Enumeraciones del módulo CCK sin instancia de la clase envolvente

`CVR_CCKLuaModule` registra las enumeraciones con `UserData.CreateStatic`, así que puedes escribir `CCK.PropPrivacy.Private` directamente. Las enumeraciones registradas son `ActionRegister`, `ActionType`, `AnimatorType`, `AssetType`, `AttachmentType`, `AudioDataType`, `BodyMask`, `BoneType`, `CVRAvatarVisemeMode`, `CVRAvatarVoiceParent`, `ExecutionType`, `GripType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`, `PlayerState`, `PropPrivacy`, `ReferenceType`, `RespawnBehavior`, `SpawnableType`, `Tags`, `TaskType`, `TrackerType`, `Type` (`CVRMaterialDriverTask.Type`).

### Constructores del módulo CCK

La mayoría de los tipos del CCK se obtienen de la escena. Estos también se pueden crear desde Lua.

```lua
CCK.NewCVRDistanceLodGroup()
CCK.NewCVRObjectCatalogCategory()
CCK.NewCVRObjectCatalogEntry()
CCK.NewCVRSpawnableMenuValue()
CCK.NewCVRSpawnableSubSync()
CCK.NewCVRSpawnableValue()
```

## `RCC` (Realistic Car Controller)

```lua
RCC = require("RCC")
```

| Tipo expuesto | Resumen |
| --- | --- |
| `RCC` | Interfaz principal del módulo. |
| `RCC_CarControllerV3` | Controlador del vehículo. Expone el acelerador, el freno, la dirección, la marcha, los ajustes de audio y los daños en las ruedas. |
| `RCC_CarControllerV3.ConfigureVehicleSubsteps` | Estructura de configuración de los subpasos de física. |
| `RCC_CarControllerV3.Gear` | Estructura de la relación de transmisión de cada marcha. |
| `RCC_Camera`, `RCC_CinematicCamera` | Rigs de cámara del vehículo. |
| `RCC_Caliper`, `RCC_Exhaust`, `RCC_Light`, `RCC_Mirror` | Piezas decorativas del vehículo. |
| `RCC_Core`, `RCC_Settings`, `RCC_Version`, `RCC_AssetPaths` | Estado y configuración globales de RCC. |
| `RCC_FuelStation`, `RCC_RepairStation`, `RCC_Teleporter`, `RCC_Waypoint`, `RCC_SceneManager` | Componentes de apoyo a los vehículos que se colocan en el mundo. |
| `RCC_Inputs` | Estructura de entradas (acelerador, freno, dirección, freno de mano y embrague). |

Las enumeraciones del módulo son `AudioType`, `IndicatorsOn`, `WheelDamage` y `WheelType`. Todas están anidadas en `RCC_CarControllerV3`.
