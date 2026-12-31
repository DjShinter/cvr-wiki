---
title: Acceso de los scripts a los objetos
description: "Objetos que WASM puede leer y modificar en mundos, props y avatares de ChilloutVR, llamada exclusiva del propietario y excepción por llamada denegada."
tags: [wasm, permissions, security]
source: "WasmScripting.WasmAccessManager (Assembly-CSharp.dll)"
sourceHash: "e08ab2fd2623"
---

Un script puede leer casi cualquier objeto del que consiga una referencia, pero solo puede modificar los objetos de su propio contenido. Una llamada, `Prop.Destroy()`, solo funciona en el cliente propietario del contenido. Esta página explica qué objetos se consideran parte del contenido de un mundo, un prop o un avatar, qué ocurre cuando se deniega una llamada y cómo escribir código que respete las restricciones.

Estas reglas son independientes de los [Permisos del mundo](world-permissions.md), que el jugador concede en un aviso para permitir que un mundo almacene archivos, acceda a su identificador de usuario o haga solicitudes web.

## Reglas generales [#the-rules-at-a-glance]

| | Script de mundo | Script de prop | Script de avatar (versión actual del juego) |
| --- | --- | --- | --- |
| API disponible | Toda | Sin creación de objetos, ajustes globales, entradas ni servicios del mundo (véase [Llamadas exclusivas de los scripts de mundo](architecture.md#what-only-world-scripts-can-call)) | La misma que en un prop |
| Objetos que puede modificar | Todos los de la escena del mundo | Los objetos del propio prop | Ninguno |
| Objetos que puede leer | Cualquiera al que tenga acceso, salvo recursos de tipo prefab | Los mismos | Solo mediante métodos de lectura de CVR sin comprobación de acceso |
| `Prop.Destroy()`, única llamada reservada al propietario | Permitida en todos los clientes | Solo en el cliente de quien generó el prop | Nunca |
| `WasmUtils.GetOwnerContext()` | `Any` | `Self` para quien generó el prop, `Other` en los demás clientes | `None` |

## Alcance del contenido propio [#what-counts-as-your-own-content]

Para un script de mundo, el contenido propio abarca todos los objetos de la escena del mundo. Los jugadores, sus avatares, los props, los portales y los objetos que añade el juego para sus menús y sistemas quedan fuera de la escena del mundo, aunque estén presentes en él. Por eso, un script de mundo puede leerlos, pero no modificarlos.

Para un script de prop, el contenido propio comprende el objeto con el componente CVR Spawnable y todos sus descendientes. El mundo, los demás props, los jugadores y los avatares quedan fuera.

Los recursos asignados a los campos del Inspector, como materiales, mallas, texturas y clips de audio, se consideran propios. En cambio, los recursos de tipo prefab del proyecto no pertenecen a ningún contenido: todas las llamadas con comprobación de acceso fallan, por lo que no se pueden leer ni usar con `Instantiate`. Para copiar un objeto, se incluye en la escena o el prop (puede permanecer inactivo) y se usa esa referencia. Las copias creadas con `Instantiate` pertenecen al mismo contenido que el original.

El juego determina si un objeto pertenece al contenido la primera vez que el script obtiene una referencia a él, y ese resultado no cambia aunque después se asigne otro padre al objeto. `WasmUtils.GetScopeContext(obj)` devuelve el resultado: `CVRScriptScopeContext.Self` para los objetos propios, `ExternalContent` para los demás objetos accesibles y `None` para los recursos de tipo prefab.

## Lectura y modificación [#reading-and-changing]

La mayoría de los métodos de lectura de objetos de Unity, como `transform.position`, `renderer.enabled` o `light.color`, funcionan tanto en los objetos propios como en cualquier otro objeto accesible. Los métodos de escritura y los demás métodos de modificación, como la asignación de `transform.position`, `SetActive`, `Destroy` o `AudioSource.Play`, solo funcionan en los objetos propios. Hay algunas excepciones a estas reglas, que se detallan en la página de cada miembro de la [Referencia de tipos](/wasm/api/types/).

La mayoría de los métodos de lectura de CVR (`Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal` y los métodos de lectura de `LocalPlayer.CharacterController`) y las llamadas de `Networking` no hacen ninguna comprobación. Algunas llamadas de CVR admiten cualquier destino, independientemente de su propietario: `LocalPlayer.Respawn()`, los métodos de movimiento de `LocalPlayer.CharacterController`, `Portal.SetPosition` y `SetRotation`, y las llamadas relativas a las capas de colisión de `Avatar` y `Prop` funcionan desde scripts de mundo y de prop en todos los clientes. El script de un prop se ejecuta en todos los clientes que lo tienen cargado y permiten sus scripts (de forma predeterminada, los de quien lo generó y sus amigos), por lo que una llamada a `LocalPlayer.CharacterController.MoveTo(...)` sin restricciones mueve al jugador local de cada uno de esos clientes. Estas llamadas solo deben ejecutarse en el cliente que corresponda, por ejemplo, al pulsar un botón, cuya acción solo se ejecuta para el jugador que lo pulsó, o tras comprobar `WasmUtils.GetOwnerContext()`.

## Llamadas con acceso denegado [#when-a-call-is-refused]

Cuando se deniega una llamada, se lanza una excepción. El juego primero escribe el siguiente mensaje en el registro.

```text
Transform_set_position_1 threw WasmAccessDeniedException, dispatching to the wasm module to handle.
```

Después lanza una excepción dentro del script. En la versión actual del juego, la excepción es de tipo `WasmScripting.WasmRemoteException` en lugar de `WasmAccessDeniedException`, por lo que se debe capturar `Exception` y leer su mensaje. El mensaje indica la llamada y la regla que impidió ejecutarla.

| Mensaje | Significado |
| --- | --- |
| `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` | El script intentó modificar un objeto de contenido ajeno. |
| `Transform_get_position_1 requires Self or ExternalContent scope, the target object is None.` | El objeto es un recurso de tipo prefab al que no se puede acceder. |
| `Prop_fn_Destroy_1 requires Self owner context, this script runs as Other.` | La llamada solo funciona en el cliente propietario, en este caso el de quien generó el prop. |
| `Transform_get_position_1 requires Any owner context, this script runs as None.` | Un script de avatar encontró una comprobación de acceso (véase más abajo). |

La primera palabra de cada mensaje es el nombre que usa el juego para el miembro invocado, con un número al final que distingue las sobrecargas: `Transform_set_position_1` corresponde al método de escritura de `transform.position`, `Transform_get_position_1` a su método de lectura y `Prop_fn_Destroy_1` a `Prop.Destroy()`.

Si el script no captura la excepción, se omite el resto del evento y el módulo vuelve a registrar la excepción como error (véase [Ejecución de los scripts](architecture.md#when-your-script-throws)). Los jugadores no ven ningún aviso.

Las llamadas que no están disponibles para el tipo de contenido, como `FileStorage.WriteFile` o la asignación de `RenderSettings.fog` en un prop, tienen otro comportamiento: no lanzan excepciones, no escriben en el registro ni producen efecto alguno, y si devuelven algún dato, es un valor predeterminado. Conviene comprobar el tipo de contenido antes de hacer esas llamadas, en lugar de comprobar después el resultado.

## Scripts de avatar [#avatar-scripts]

En la versión actual del juego, los scripts de avatar se ejecutan sin propietario en todos los clientes, incluido el de quien lleva el avatar. Ninguna comprobación de acceso admite ese contexto, por lo que cualquier miembro que haga una lanza una excepción: casi todos los miembros de Unity, incluidos métodos de lectura como `transform.position` y `Time.deltaTime`, y también `Player.GetUsername()`. Los métodos de lectura fallan con `... requires Any owner context, this script runs as None.`, y las modificaciones de los objetos del propio avatar fallan con `... requires Self scope, the target object is ExternalContent.`, porque tampoco se consideran parte de su contenido. El modo de pruebas del CCK en el editor no reproduce este comportamiento, por lo que un script de avatar que funciona allí puede fallar en el juego.

Todavía funcionan `Debug.Log` y los métodos afines, `Object.ToString` y `Object.GetHashCode`, los métodos de lectura de CVR sin comprobación (`Player.GetAllPlayers`, `Player.GetNetworkId`, `Player.GetViewPoint`, los métodos de lectura de `Avatar`, `AvatarPoint`, `Prop` y `Portal`, y `LocalPlayer.PlayerObject`), `WasmUtils.GetOwnerContext()`, las llamadas de `Networking` y los cálculos de C# puro con `Vector3`, `Quaternion` y `Mathf`. Para cualquier función visible o sincronizada en red, la lógica se coloca en un prop que genera quien lleva el avatar o que se acopla al avatar (véase [Mostrar y ocultar accesorios](/wasm/examples/avatar/accessory-toggle/)).

Este script de avatar solo usa llamadas que funcionan.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;
using Avatar = CVR.Avatar;

// Avatar script: only CVR getters without an access check work in the current game build.
public partial class AvatarReader : WasmBehaviour
{
    private int frames;

    void Update()
    {
        if (++frames % 600 != 0) return;   // counting frames needs no game call

        Avatar avatar = Avatar.GetCurrentAvatar();
        Player wearer = avatar.GetWearer();
        Vector3 head = wearer.GetViewPoint().GetPointPosition();
        Debug.Log("[AvatarReader] " + avatar.GetName() + " worn by " + wearer.GetNetworkId() + ", head at " + head);

        // transform.position, SetActive, Time.deltaTime and GetUsername throw here.
    }
}
```

## Ejemplos de control de acceso [#worked-examples]

### Movimiento de las partes de un prop [#a-prop-moving-its-own-parts]

Un prop puede mover sus hijos y leer los demás objetos. El siguiente script de prop comprueba si un objeto es propio antes de modificarlo, y captura la excepción por si esa comprobación no fuera suficiente.

```csharp
using System;
using UnityEngine;
using WasmScripting;

public partial class PropMover : WasmBehaviour
{
    public Transform lid;           // a child of this prop
    public Transform somethingElse; // any object, maybe outside the prop

    void Start()
    {
        lid.localPosition += Vector3.up * 0.1f;   // allowed: inside your own content

        Vector3 seen = somethingElse.position;     // reading works on any object you can reach
        if (WasmUtils.GetScopeContext(somethingElse) != CVRScriptScopeContext.Self)
        {
            Debug.Log("[Mover] not ours, only reading it at " + seen);
            return;
        }

        try
        {
            somethingElse.position = seen + Vector3.forward;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Mover] " + e.GetBaseException().Message);
        }
    }
}
```

### Llamadas reservadas al propietario [#owner-only-calls]

`Prop.Destroy()` es la única llamada reservada al propietario: solo puede ejecutarla la copia del script de prop en el cliente de quien lo generó o un script de mundo. En el cliente de quien generó el prop, lo elimina para todos. En cualquier otro cliente, por ejemplo, en un script de mundo que responde a la pulsación de un botón por parte de un jugador, solo oculta el prop en ese cliente. Se comprueba primero el propietario para evitar excepciones en los demás clientes.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class PropCleaner : WasmBehaviour
{
    [ExternallyVisible]
    public void DeleteThisProp()
    {
        // Only the spawner's copy may delete the prop. Other clients would throw.
        if (WasmUtils.GetOwnerContext() != CVRScriptOwnerContext.Self) return;

        Prop.GetCurrentProp().Destroy();
    }
}
```

### Lectura de jugadores y movimiento de objetos en un mundo [#a-world-reading-players-and-moving-its-own-objects]

Un script de mundo puede leer los datos de todos los jugadores, pero solo puede mover objetos del mundo. Este ejemplo orienta una flecha hacia el jugador que se encuentra a mayor altura.

```csharp
using System.Collections.Generic;
using CVR;
using UnityEngine;
using WasmScripting;

public partial class PlayerTracker : WasmBehaviour
{
    public Transform pointer;   // an object in this world
    private readonly List<Player> players = new List<Player>();

    void Start()
    {
        // In a world, OnPlayerJoined also reports the players who were already in the
        // instance when you joined, so OnPlayerJoined skips anyone already in the list.
        players.AddRange(Player.GetAllPlayers());
    }

    void OnPlayerJoined(Player player) { if (!players.Contains(player)) players.Add(player); }
    void OnPlayerLeft(Player player)   { players.Remove(player); }

    void Update()
    {
        Player highest = null;
        float best = float.MinValue;
        foreach (Player p in players)
        {
            if (p == null) continue;
            float y = p.GetViewPoint().GetPointPosition().y;   // reading another player is allowed
            if (y > best) { best = y; highest = p; }
        }

        if (highest != null)
            pointer.position = highest.GetViewPoint().GetPointPosition() + Vector3.up * 0.5f;   // writing your own object
    }
}
```

## Solución de problemas [#rules-of-thumb]

| Síntoma | Causa y solución |
| --- | --- |
| `requires Self scope, the target object is ExternalContent` | El script modificó un objeto de contenido ajeno. Se puede usar una referencia a un hijo del propio mundo o prop, o enviar una solicitud al propietario por la red. |
| `the target object is None` | La referencia apunta a un recurso de tipo prefab. Se debe usar una referencia a un objeto de la escena o del prop. |
| `requires Self owner context, this script runs as Other` | La llamada solo funciona en el cliente de quien generó el prop. Conviene comprobar primero `WasmUtils.GetOwnerContext()` o enviar un mensaje a quien generó el prop. |
| `this script runs as None` | Un script de avatar encontró una comprobación de acceso. Solo se pueden usar las llamadas indicadas en [Scripts de avatar](#avatar-scripts), o trasladar la lógica a un prop. |
| No hay excepción ni efecto | La llamada es exclusiva de mundos y el script pertenece a un prop o avatar. Se puede usar `#if CVR_SCRIPTING_CONTEXT_WORLD` (véase [Creación de un script de WASM](authoring.md#compile-defines)). |
| Funciona en el editor, pero falla en el juego | El modo de pruebas del editor ejecuta todos los scripts como propietario con acceso completo. Las pruebas se hacen en el juego y, para el código reservado al propietario, con una build subida y un segundo cliente, ya que el contenido de Build & Test solo existe en el cliente local. |

## Temas relacionados [#related]

[Ejecución de los scripts](architecture.md) explica los tipos de contenido y las referencias a objetos, [Permisos del mundo](world-permissions.md) describe las funciones que requieren la aprobación del jugador y [API de CVR](api/cvr-bindings.md) recoge las reglas de cada llamada de CVR.
