---
title: Convenciones de la API
description: Motivo del uso de métodos Get y Set en CVR, conservación de las propiedades de Unity y cambios en la API de WASM.
tags: [wasm, api, conventions]
sourceHash: "a50cd7b5125a"
---

Las API de CVR usan métodos explícitos `Get*()` y `Set*()` para hacer visible el costo que supone convertir y transferir datos en cada llamada, mientras que UnityEngine y las bibliotecas mantienen el acceso habitual mediante propiedades. Durante las pruebas cerradas, la API disponible sigue evolucionando e introduce cambios incompatibles de vez en cuando. Esta página permite comprobar si una propiedad ha pasado a ser un método.

## API para creadores en CCK 4.0.3-Preview.2-WASM [#author-facing-surface-as-of-cck-403-preview2-wasm]

### Acceso mediante métodos en los tipos de CVR [#methods-not-properties-on-cvr-types]

En CVR, se accede mediante un método siempre que la operación devuelva una referencia a un objeto del anfitrión o requiera cruzar el límite de la máquina virtual.

```csharp
// Player
string   userId    = player.GetUserId();
string   name      = player.GetUsername();
short    netId     = player.GetNetworkId();
GameObject rootGO  = player.GetGameObject();
AvatarPoint view   = player.GetViewPoint();
AvatarPoint voice  = player.GetVoicePoint();
Avatar   avatar    = player.GetWornAvatar();
Prop[]   spawned   = player.GetSpawnedProps();

// Avatar
Player   wearer    = avatar.GetWearer();
string   aName     = avatar.GetName();
string   aId       = avatar.GetContentId();
GameObject aRoot   = avatar.GetRootObject();
Transform  aT      = avatar.GetRootTransform();
avatar.SetCollisionExcludeLayers(someLayerMask);
LayerMask exclude  = avatar.GetCollisionExcludeLayers();
avatar.ResetCollisionExcludeLayers();

// Prop
Player   spawner   = prop.GetSpawner();
string   pName     = prop.GetName();
string   pId       = prop.GetContentId();
GameObject pRoot   = prop.GetRootObject();
Transform  pT      = prop.GetRootTransform();
prop.Destroy();

// World
World world = World.GetCurrentWorld();
string wName = world.Name;          // one of the few remaining property accessors
string wId   = world.ContentId;
```

La conversión y la transferencia de datos entre el anfitrión y el módulo se hacen más evidentes en una llamada a un método que en la lectura de una propiedad. Así resulta más fácil advertir el costo de leer `player.Username` repetidamente dentro de un bucle, ya que cada lectura implica una llamada al anfitrión y la recepción de su respuesta.

### Propiedades heredadas [#legacy-properties-that-remain]

Aún quedan tipos de CVR por migrar, como `CVR.Portal`, que todavía expone algunas propiedades.

```csharp
Player   pSpawner = portal.Spawner;       // still a property
GameObject pRoot  = portal.RootObject;    // still a property
Transform  pT     = portal.RootTransform; // still a property
Vector3  pos      = portal.GetPosition(); // method
portal.SetPosition(newPos);               // method
bool     anchored = portal.IsAnchored();  // method
```

`CVR.World` también conserva las propiedades `Name` y `ContentId`, que podrían convertirse en métodos `Get*()` en una futura versión preliminar. En la versión de public-scripting del 28 de noviembre de 2026 (ID de compilación 27001621), las tres funciones del anfitrión de `World` lanzan `NotImplementedException`.

### Propiedades de UnityEngine y TMPro [#unityengine--tmpro-unchanged]

Los enlaces conservan el acceso mediante propiedades tal como se usa habitualmente en el código de Unity.

```csharp
transform.position        // property
transform.localPosition   // property
rigidbody.mass            // property
display.text              // property on TextMeshProUGUI
```

Cuando una propiedad de Unity está sujeta a restricciones de alcance, la clase de enlace comprueba si se permite la escritura. Por lo general, se requiere `CVRScriptScopeContext.Self`, tal como se detalla en las [reglas prácticas de la página de permisos](permissions.md#rules-of-thumb).

## Tipos estáticos en `WasmScripting` [#static-types-in-wasmscripting]

El CCK proporciona los subsistemas auxiliares como clases estáticas de `WasmScripting` con implementaciones vacías, que se compilan en `Assembly-CSharp.dll`.

| Tipo | Miembros |
| --- | --- |
| `WasmScripting.Networking` | `SendMessage(Span<byte>, short[], SendType, bool)`, `SendMessage(BufferWriter, ...)`, `WillMessageBeDropped(int)`, `NetworkCloggedPercentage()`, `GetInstanceOwner()` (implementación provisional que no devuelve un jugador real en la versión actual del juego, como se explica en [Red](networking.md#authority-patterns)), la propiedad `Ping`, `GetServerStartTime()`, `GetServerUptime()` y el delegado `OnReceiveMessage`. |
| `WasmScripting.FileStorage` | `ReadFile`, `WriteFile`, `DeleteFile`, `RenameFile`, `FileExists`, `GetFiles`, `GetFileSize`, `GetTotalSize`, `GetTotalCapacity`. Como no hay funciones auxiliares `CanUseFileStorage` ni `RequestUseFileStorage`, el acceso se solicita directamente con `WorldPermissions.Request`. |
| `WasmScripting.WorldPermissions` | `Request(WorldPermissions)` y la propiedad estática `CurrentPermissions`. |
| `WasmScripting.WasmUtils` | `GetObjectContext()` se resuelve dentro del módulo sin importar una función del anfitrión, mientras que `GetScopeContext(UnityEngine.Object)` y `GetOwnerContext()` sí llaman al anfitrión. |
| `WasmScripting.BufferWriter`, `WasmScripting.BufferReader` | Clases para empaquetar datos binarios en mensajes de red. La referencia de [BufferReader y BufferWriter](api/buffer-reader-writer.md) describe ambas. |

En el espacio de nombres `CVR` se definen otros tipos estáticos.

| Tipo | Miembros |
| --- | --- |
| `CVR.LocalPlayer` | `PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera(Camera, bool)`, `Respawn()`. |
| `CVR.LocalPlayer.CharacterController` | Movimiento, gravedad, salto, teletransporte y velocidad del jugador local. Los métodos de movimiento como `TeleportTo`, `SetPosition` y `SetVelocity` se agrupan ahora en este tipo. La referencia de [LocalPlayer.CharacterController](api/character-controller.md) detalla sus miembros. |
| `CVR.WorldSettings` | `SetPropVisibility(bool)` y `SetPlayerVisibility(bool)`, exclusivos de los mundos. |
| `CVR.CVRInput` | Lectura y sustitución de valores de entrada, descritas en la referencia de [CVRInput](api/cvr-input.md). |

## Copias de listas y arreglos [#lists-and-arrays-are-copies]

Cuando una propiedad o un método enlazado devuelve una lista o un arreglo, el script recibe una copia nueva en cada acceso, como ocurre con `Dropdown.options`, `Mesh.vertices` y `Renderer.materials`. Cambiar esa copia (`dropdown.options.Add(...)`, `mesh.vertices[0] = ...`) no produce ningún cambio en el juego, una diferencia fácil de pasar por alto al trasladar código habitual de Unity. Para aplicar el cambio, se guarda el valor en una variable, se modifica y se vuelve a asignar (`renderer.materials = mats;`), o se usa el método que ofrece el tipo (`dropdown.AddOptions(...)`, `mesh.SetVertices(...)`). Los objetos que contiene la lista sí pueden modificarse directamente. Por ejemplo, con un `Dropdown.OptionData` se obtiene una referencia al objeto original, de modo que los cambios se aplican a ese objeto.

## API retiradas y métodos trasladados [#known-removed-surface]

Tras retirarse `BufferReaderWriter`, la escritura se hace con `BufferWriter` y la lectura, con `BufferReader`. `LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation` y los demás métodos de movimiento similares se trasladaron a `LocalPlayer.CharacterController`.

La lectura del nombre de usuario no requiere `AccessUserIdentity`. Ese permiso del mundo solo es necesario para llamar a `GetUserId()`.

## Localización de miembros que han cambiado de lugar [#how-to-tell-if-a-surface-has-moved]

Si una llamada que antes compilaba ahora falla con `error CS1061: 'Player' does not contain a definition for 'Username'`, el nombre vigente se puede comprobar siguiendo estos pasos en orden.

1. Buscar en esta página el nombre al que se ha migrado el miembro (`GetUsername()`).
2. Consultar las implementaciones vacías del CCK (`CVR.Player`, `WasmScripting.Networking` y las demás clases de este tipo en `Assembly-CSharp.dll`), que son la referencia para determinar qué API ve el módulo.
3. Buscar, si los pasos anteriores no bastan, la importación del anfitrión en las clases de enlace de CVR del juego, como `PlayerBindings` y `PropBindings`. Los nombres de importación siguen los de la API del módulo, de modo que a `player.GetUsername()` le corresponde `Player_fn_GetUsername_1`.

## Temas relacionados [#related]

La referencia de [funciones del anfitrión de CVR](api/cvr-bindings.md) enumera los nombres exactos que importa el módulo WASM. La guía de [creación de un script de WASM](authoring.md) describe el proceso de principio a fin, y la página de [permisos](permissions.md) explica por qué la lectura de una propiedad puede lanzar una excepción.
