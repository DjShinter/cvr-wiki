---
title: Convenciones de la API
description: Por qué los tipos de CVR usan métodos Get y Set, por qué los tipos de Unity conservan sus propiedades y qué partes de la API de WASM han cambiado.
tags: [wasm, api, conventions]
sourceHash: "a50cd7b5125a"
---

Las API de CVR usan métodos explícitos `Get*()` y `Set*()` para hacer visible el costo de convertir y transferir datos entre entornos en cada llamada. Las API de UnityEngine y de las bibliotecas conservan el acceso habitual mediante propiedades. La API disponible sigue cambiando durante las pruebas cerradas y, de vez en cuando, aparecen cambios incompatibles. Consulta esta página si una propiedad que usabas ha pasado a ser un método.

## API disponible para creadores en CCK 4.0.3-Preview.2-WASM

### Acceso mediante métodos en los tipos de CVR

Todo acceso que devuelva una referencia a un objeto del anfitrión o que cruce el límite de la máquina virtual se hace mediante un método.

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

Cada llamada convierte y transfiere datos entre el anfitrión y el módulo. Una llamada a un método hace más evidente ese trabajo. Así es más fácil evitar que un bucle lea `player.Username` repetidamente sin tener en cuenta que cada lectura implica una ida y vuelta al anfitrión.

### Propiedades que aún se conservan

La migración de los tipos de CVR sigue en curso y `CVR.Portal` todavía expone algunas propiedades.

```csharp
Player   pSpawner = portal.Spawner;       // still a property
GameObject pRoot  = portal.RootObject;    // still a property
Transform  pT     = portal.RootTransform; // still a property
Vector3  pos      = portal.GetPosition(); // method
portal.SetPosition(newPos);               // method
bool     anchored = portal.IsAnchored();  // method
```

`CVR.World` también conserva `Name` y `ContentId` como propiedades. Podrían pasar a ser métodos `Get*()` en una futura versión preliminar. En la versión public-scripting 2026-11-28 del juego (ID de compilación 27001621), las tres funciones del anfitrión de `World` lanzan `NotImplementedException`.

### UnityEngine y TMPro conservan sus propiedades

El código de Unity usa propiedades y los enlaces las conservan tal como están.

```csharp
transform.position        // property
transform.localPosition   // property
rigidbody.mass            // property
display.text              // property on TextMeshProUGUI
```

La clase de enlace comprueba el alcance al escribir en las propiedades de Unity sujetas a esa restricción. Por lo general, la escritura requiere `CVRScriptScopeContext.Self`. Consulta las [reglas prácticas de Permisos](permissions.md#rules-of-thumb).

## Tipos estáticos en `WasmScripting`

Las funciones auxiliares se agrupan en clases estáticas del espacio de nombres `WasmScripting`. Son implementaciones vacías del CCK que se compilan en `Assembly-CSharp.dll`.

| Tipo | Miembros |
| --- | --- |
| `WasmScripting.Networking` | `SendMessage(Span<byte>, short[], SendType, bool)`, `SendMessage(BufferWriter, ...)`, `WillMessageBeDropped(int)`, `NetworkCloggedPercentage()`, `GetInstanceOwner()` (implementación provisional que no devuelve un jugador real en la versión actual del juego, consulta [Red](networking.md#authority-patterns)), `Ping` (propiedad), `GetServerStartTime()`, `GetServerUptime()` y el delegado `OnReceiveMessage`. |
| `WasmScripting.FileStorage` | `ReadFile`, `WriteFile`, `DeleteFile`, `RenameFile`, `FileExists`, `GetFiles`, `GetFileSize`, `GetTotalSize`, `GetTotalCapacity`. Las funciones auxiliares `CanUseFileStorage` y `RequestUseFileStorage` no están disponibles. Para solicitar acceso, llama directamente a `WorldPermissions.Request`. |
| `WasmScripting.WorldPermissions` | `Request(WorldPermissions)` y la propiedad estática `CurrentPermissions`. |
| `WasmScripting.WasmUtils` | `GetObjectContext()` (se resuelve dentro del módulo, sin importación del anfitrión), `GetScopeContext(UnityEngine.Object)` y `GetOwnerContext()` (ambos llaman al anfitrión). |
| `WasmScripting.BufferWriter`, `WasmScripting.BufferReader` | Empaquetado binario para mensajes de red. Consulta [BufferReader y BufferWriter](api/buffer-reader-writer.md). |

El espacio de nombres `CVR` tiene sus propios tipos estáticos.

| Tipo | Miembros |
| --- | --- |
| `CVR.LocalPlayer` | `PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera(Camera, bool)`, `Respawn()`. |
| `CVR.LocalPlayer.CharacterController` | Movimiento, gravedad, salto, teletransporte y velocidad del jugador local. Las llamadas de movimiento como `TeleportTo`, `SetPosition` y `SetVelocity` ahora están aquí. Consulta [LocalPlayer.CharacterController](api/character-controller.md). |
| `CVR.WorldSettings` | `SetPropVisibility(bool)`, `SetPlayerVisibility(bool)`. Solo disponible en mundos. |
| `CVR.CVRInput` | Valores de entrada y sus sustituciones. Consulta [CVRInput](api/cvr-input.md). |

## Las listas y los arreglos son copias

Cada vez que lees una propiedad enlazada o llamas a un método enlazado que devuelve una lista o un arreglo, tu script recibe una copia nueva. Es el caso de `Dropdown.options`, `Mesh.vertices` y `Renderer.materials`. Modificar la copia (`dropdown.options.Add(...)`, `mesh.vertices[0] = ...`) no cambia nada en el juego, algo fácil de pasar por alto si vienes de programar directamente en Unity. Guarda el valor en una variable, modifícalo y vuelve a asignarlo (`renderer.materials = mats;`). También puedes usar el método que ofrece el tipo para hacer el cambio (`dropdown.AddOptions(...)`, `mesh.SetVertices(...)`). Los objetos de la lista sí pueden modificarse directamente. Por ejemplo, un `Dropdown.OptionData` es una referencia al objeto original, así que los cambios se aplican al objeto.

## API que se han retirado

Se retiró `BufferReaderWriter`. Usa `BufferWriter` para escribir y `BufferReader` para leer. `LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation` y las demás llamadas de movimiento de ese tipo pasaron a `LocalPlayer.CharacterController`.

Puedes leer el nombre de usuario sin `AccessUserIdentity`. Solo `GetUserId()` requiere ese permiso de mundo.

## Cómo comprobar si una API cambió de lugar

Si una llamada que antes compilaba ahora falla con `error CS1061: 'Player' does not contain a definition for 'Username'`, sigue estos pasos en orden.

1. Busca en esta página el nombre nuevo (`GetUsername()`).
2. Consulta las implementaciones vacías del CCK (`CVR.Player`, `WasmScripting.Networking` y las demás clases de este tipo en `Assembly-CSharp.dll`). Ahí puedes comprobar qué expone el CCK al módulo.
3. Si aún tienes dudas, busca la importación del anfitrión en las clases de enlace de CVR del juego (`PlayerBindings`, `PropBindings`, ...). Los nombres de las importaciones corresponden a los de la API del módulo. Por ejemplo, a `player.GetUsername()` le corresponde `Player_fn_GetUsername_1`.

## Temas relacionados

[Funciones del anfitrión de CVR](api/cvr-bindings.md) enumera los nombres exactos de las funciones que importa el módulo de WASM, [Creación de un script de WASM](authoring.md) recorre el proceso de creación y [Permisos](permissions.md) explica por qué leer una propiedad puede lanzar una excepción.
