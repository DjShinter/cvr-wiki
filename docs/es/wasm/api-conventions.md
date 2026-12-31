---
title: Convenciones de la API
description: Estructura de la API de WASM de ChilloutVR, métodos Get y Set en los tipos de CVR, propiedades de los tipos de Unity, espacios de nombres que se deben importar, copias de listas y miembros de la API que han cambiado de lugar.
tags: [wasm, api, conventions]
sourceHash: "2fd8e211de19"
---

Los tipos de CVR en la API de WASM usan métodos `Get` y `Set`, mientras que los tipos de Unity conservan las propiedades habituales de Unity. En esta página se explican estas convenciones, los espacios de nombres que se deben importar, algunas diferencias con el comportamiento habitual del código de Unity y los nombres que han cambiado en versiones recientes del CCK. La API sigue cambiando durante las pruebas cerradas, por lo que conviene consultar esta página si una llamada que antes se compilaba deja de hacerlo.

## Métodos en los tipos de CVR [#methods-on-cvr-types]

Casi todos los miembros de los tipos de CVR (`Player`, `Avatar`, `Prop`, `AvatarPoint`, `LocalPlayer` y los demás) que devuelven datos del juego son métodos. Así se aprecia en el código que cada llamada solicita un resultado al juego. Conviene leer cada valor una vez por fotograma y guardarlo en una variable local en lugar de llamar repetidamente al mismo método de lectura dentro de un bucle.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;
using Avatar = CVR.Avatar;   // UnityEngine also has an Avatar type

public partial class ApiShapes : WasmBehaviour
{
    void Start()
    {
        Player player = LocalPlayer.PlayerObject;
        string name    = player.GetUsername();
        short netId    = player.GetNetworkId();
        AvatarPoint view = player.GetViewPoint();
        Avatar avatar  = player.GetWornAvatar();
        Prop[] props   = player.GetSpawnedProps();

        Player wearer  = avatar.GetWearer();
        string avatarId = avatar.GetContentId();
        Transform root = avatar.GetRootTransform();

        foreach (Prop prop in props)
        {
            Player spawner = prop.GetSpawner();
            Debug.Log("[Api] " + prop.GetName() + " by " + spawner.GetNetworkId());
        }

        Debug.Log("[Api] " + name + " " + netId + " " + avatarId + " " + root.position + " " + view.GetPointPosition() + " " + wearer.GetNetworkId());
    }

    void OnPortalCreated(Portal created)
    {
        Player spawner = created.Spawner;         // still a property
        Vector3 where  = created.GetPosition();   // a method
        bool anchored  = created.IsAnchored();
        Debug.Log("[Api] portal by " + spawner.GetNetworkId() + " at " + where + " anchored " + anchored);
    }
}
```

El ejemplo funciona en scripts de mundo y de prop. En un script de avatar, `GetUsername()` y `root.position` lanzan una excepción (véase [Scripts de avatar](permissions.md#avatar-scripts)).

Se conservan algunas propiedades. `LocalPlayer.PlayerObject` y `Networking.Ping` son propiedades que consultan al juego en cada lectura. `Portal` conserva las propiedades `Spawner`, `RootObject` y `RootTransform` junto con los métodos `GetPosition()`, `GetRotation()`, `SetPosition()`, `SetRotation()` e `IsAnchored()`. `World` dispone de `World.GetCurrentWorld()` y de las propiedades `Name` y `ContentId`, pero en la versión actual del juego los tres miembros fallan en scripts de mundo. El juego lanza una `NotImplementedException` que llega al script como una `WasmRemoteException` con el mensaje `The method or operation is not implemented.`

## Propiedades de los tipos de Unity [#properties-on-unity-types]

Los tipos de Unity enlazados conservan sus propiedades y métodos: `transform.position`, `rigidbody.mass`, `light.color`, `text.text` en un `TextMeshProUGUI`. Cada acceso sigue implicando una llamada al juego, y los métodos de escritura de propiedades solo funcionan sobre objetos del contenido propio (véase [Permisos y control de acceso](permissions.md#reading-and-changing)). No todos los miembros de Unity están enlazados. Antes de depender de uno, conviene comprobar su disponibilidad en la [referencia de tipos](/wasm/api/types/).

Los tipos de valor como `Vector3`, `Quaternion`, `Color`, `Matrix4x4` y `Mathf` se usan íntegramente dentro del módulo, por lo que las operaciones matemáticas con ellos no requieren llamadas al juego.

## Espacios de nombres que se deben importar [#namespaces-to-import]

Cada script debe empezar por `using CVR;` y `using WasmScripting;`, y hacer referencia a los tipos de la API sin anteponer el espacio de nombres. Algunos tipos pertenecen a un espacio de nombres distinto en el editor de Unity y en el módulo, como ocurre con `Networking` y `SendType`. Por ello, un nombre completo que funcione en un entorno puede impedir la compilación en el otro.

| Tipo | Función |
| --- | --- |
| `Networking` | `SendMessage(BufferWriter writer, short[] playerIds = null, SendType sendType = SendType.Unreliable, bool loopback = false)` y la variante que recibe un `Span<byte>`, `WillMessageBeDropped(int)`, `NetworkCloggedPercentage()`, `Ping`, `GetServerStartTime()`, `GetServerUptime()`, `GetInstanceOwner()` y el delegado `OnReceiveMessage`. En la versión actual del juego, `GetServerStartTime()` devuelve 0, por lo que `GetServerUptime()` se limita a devolver la hora Unix actual en milisegundos, y `GetInstanceOwner()` no devuelve ningún jugador real. Véase [Comunicación en red](networking.md). |
| `BufferWriter`, `BufferReader` | Empaquetado y desempaquetado de mensajes de red. Véase [BufferReader y BufferWriter](api/buffer-reader-writer.md). |
| `FileStorage` | `ReadFile`, `WriteFile`, `DeleteFile`, `RenameFile`, `FileExists`, `GetFiles`, `GetFileSize`, `GetTotalSize`, `GetTotalCapacity`. Solo en scripts de mundo, previa autorización del jugador. Véase [Almacenamiento de archivos](file-storage.md). |
| `WorldPermissions` | `Request(WorldPermissions)` y `CurrentPermissions`. Solo en scripts de mundo. Véase [Permisos del mundo](world-permissions.md). |
| `WorldSettings` | `SetPropVisibility(bool)`, `SetPlayerVisibility(bool)`. Solo en scripts de mundo. |
| `WasmUtils` | `GetOwnerContext()`, `GetScopeContext(UnityEngine.Object)` y `GetObjectContext()`, que devuelve el tipo de contenido para el que se compiló el script sin consultar al juego. |
| `LocalPlayer` | `PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera(Camera, bool)`, `Respawn()`. |
| `LocalPlayer.CharacterController` | Movimiento, gravedad, salto, teletransporte y velocidad del jugador local. Véase [LocalPlayer.CharacterController](api/character-controller.md). |
| `CVRInput` | Entradas del jugador local y sustitución de entradas en mundos. Véase [Entrada de CVR](api/cvr-input.md). |

`Avatar` existe tanto como `CVR.Avatar` como `UnityEngine.Avatar`. Si se han importado ambos espacios de nombres, el nombre `Avatar` por sí solo provoca un error de compilación (`CS0104`). Se puede añadir `using Avatar = CVR.Avatar;` como en el ejemplo anterior.

## Copias de listas y arreglos [#lists-and-arrays-are-copies]

Cuando un miembro enlazado devuelve una lista o un arreglo, como `Dropdown.options`, `Mesh.vertices` o `Renderer.materials`, el script recibe una copia nueva en cada llamada. Modificar esa copia, como en `dropdown.options.Add(...)` o `mesh.vertices[0] = ...`, no produce ningún cambio en el juego. Para aplicar los cambios, se lee el valor en una variable, se modifica y se vuelve a asignar (`renderer.materials = mats;`), o se usa el método del propio tipo (`dropdown.AddOptions(...)`, `mesh.SetVertices(...)`). Los objetos de estas listas se comportan de otra manera. Un elemento como `Dropdown.OptionData` es una referencia al objeto real, por lo que modificarlo directamente sí tiene efecto.

## Llamadas que se compilan sin efecto en el juego [#calls-that-compile-but-do-nothing]

`Debug.DrawLine` y `Debug.DrawRay` se compilan, pero no dibujan nada. Las llamadas exclusivas de los mundos se compilan en scripts de props y avatares, donde devuelven valores predeterminados (véase [Ejecución de scripts](architecture.md#what-only-world-scripts-can-call)). Algunos miembros están declarados en el módulo WASM del CCK, pero el juego no los enlaza, como ocurre con todos los miembros de `CVR.CVRClone`. La página de [API no expuesta](api/not-exposed.md) los recoge.

## Cambios de nombre y ubicación [#names-that-have-moved]

`BufferReaderWriter` se ha eliminado. Ahora se usa `BufferWriter` para escribir y `BufferReader` para leer. `LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation` y las demás llamadas de movimiento se han trasladado a `LocalPlayer.CharacterController`. Los datos de los jugadores a los que antes se accedía mediante propiedades, como `player.Username`, ahora se obtienen mediante métodos como `player.GetUsername()`.

El nombre de usuario no requiere permisos. Solo `GetUserId()` depende del permiso del mundo `AccessUserIdentity`, sin el cual devuelve un ID compuesto enteramente de ceros.

Si una llamada que antes se compilaba falla con un error como `error CS1061: 'Player' does not contain a definition for 'Username'`, conviene buscar primero la variante del nombre en forma de método (`GetUsername()`) y después consultar la página del tipo en la [referencia de tipos](/wasm/api/types/) o pegar el script en el [validador de scripts](validator.mdx), que enumera los miembros disponibles y sugiere el más parecido.

## Temas relacionados [#related]

La [API de CVR](api/cvr-bindings.md) recoge todas las llamadas de CVR y sus reglas, en [Creación de scripts de WASM](authoring.md) se explican las reglas para las clases de los scripts y en [Permisos y control de acceso](permissions.md), los motivos por los que una llamada puede lanzar una excepción.
