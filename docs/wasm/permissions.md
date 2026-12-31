---
title: What a Script Can Touch
description: Which objects a ChilloutVR WASM script may read and change in worlds, props and avatars, the owner-only call, the exception and log line you get when a call is refused, and the avatar limits of the current game build.
tags: [wasm, permissions, security]
source: "WasmScripting.WasmAccessManager (Assembly-CSharp.dll)"
---

A script may read most things it can get a reference to, but it may only change objects inside its own content, and one call, `Prop.Destroy()`, only works on the client that owns the content. This page explains what counts as your own content for worlds, props and avatars, what happens when a call is refused, and how to write code that stays inside the rules.

These rules are separate from [World Permissions](world-permissions.md), the prompt where a player allows a world to use file storage, their user id or web requests.

## The rules at a glance

| | World script | Prop script | Avatar script (current game build) |
| --- | --- | --- | --- |
| API available | Everything | No object creation, global settings, input or world services (see [What only world scripts can call](architecture.md#what-only-world-scripts-can-call)) | Same as a prop |
| Objects it may change | Everything in the world scene | The prop's own objects | None |
| Objects it may read | Anything it can reach, except prefab assets | The same | Only through CVR getters without an access check |
| `Prop.Destroy()`, the only owner-only call | Allowed on every client | Only on the spawner's client | Never |
| `WasmUtils.GetOwnerContext()` | `Any` | `Self` for the spawner, `Other` on other clients | `None` |

## What counts as your own content

For a world script, your content is every object in the world scene. Players, their avatars, props, portals and the objects the game adds for its menus and systems are not part of the world scene, even when they stand in your world, so a world script can read them but not change them.

For a prop script, your content is the object with the CVR Spawnable and everything below it. The world, other props, players and avatars are outside.

Assets you assign to fields in the inspector, such as materials, meshes, textures and audio clips, count as yours. A prefab asset from your project does not count as anything: every checked call on it fails, so you cannot read it or `Instantiate` it. Put the object you want to copy into your scene or prop (it can stay inactive) and reference that instead. Copies made with `Instantiate` belong to the same content as the original.

The game decides whether an object is yours the first time your script gets a reference to it, and that answer does not change later, even if the object is moved to another parent. `WasmUtils.GetScopeContext(obj)` returns the answer: `CVRScriptScopeContext.Self` for your own objects, `ExternalContent` for everything else you can reach, and `None` for prefab assets.

## Reading and changing

Most getters on Unity objects, such as `transform.position`, `renderer.enabled` or `light.color`, work on your own objects and on every other object you can reach. Setters and methods that change something, such as setting `transform.position`, `SetActive`, `Destroy` or `AudioSource.Play`, only work on your own objects. A few members differ, and each one's rule is on its page in the [Type Reference](/wasm/api/types/).

Most CVR getters (`Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal`, the `LocalPlayer.CharacterController` getters) and the `Networking` calls do no check at all. A few CVR calls accept any target, whoever it belongs to: `LocalPlayer.Respawn()`, the movement calls on `LocalPlayer.CharacterController`, `Portal.SetPosition` and `SetRotation`, and the collision layer calls on `Avatar` and `Prop` work from world and prop scripts on every client. Remember that your prop's script runs on every client that has the prop loaded and lets its scripts run (by default the spawner's and their friends' clients): an unguarded `LocalPlayer.CharacterController.MoveTo(...)` in a prop moves the local player on each of those clients. Run such calls only on the client that should act, for example from a button press, which runs only for the player who pressed it, or after checking `WasmUtils.GetOwnerContext()`.

## When a call is refused

A refused call throws. The game logs it first:

```text
Transform_set_position_1 threw WasmAccessDeniedException, dispatching to the wasm module to handle.
```

and then throws an exception into your script. In the current game build that exception is a `WasmScripting.WasmRemoteException` (not a `WasmAccessDeniedException`), so catch `Exception` and read its message. The message names the call and says which rule stopped it:

| Message | Meaning |
| --- | --- |
| `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` | You tried to change an object outside your content. |
| `Transform_get_position_1 requires Self or ExternalContent scope, the target object is None.` | The object is a prefab asset, which nothing may touch. |
| `Prop_fn_Destroy_1 requires Self owner context, this script runs as Other.` | The call only works on the owner's client, here the prop's spawner. |
| `Transform_get_position_1 requires Any owner context, this script runs as None.` | An avatar script hit an access check (see below). |

The first word of each message is the game's name for the member you called, with a number at the end that tells overloads apart: `Transform_set_position_1` is the `transform.position` setter, `Transform_get_position_1` its getter, and `Prop_fn_Destroy_1` is `Prop.Destroy()`.

If you do not catch the exception, the rest of that event is skipped and the module logs the exception again as an error (see [How Scripts Run](architecture.md#when-your-script-throws)). Players see nothing.

A call that does not exist for your content type, such as `FileStorage.WriteFile` or setting `RenderSettings.fog` in a prop, is different: it throws nothing, logs nothing and does nothing, and a call that returns something gives a default value. Check the content type before such calls, not the result after them.

## Avatar scripts

In the current game build an avatar script runs with no owner at all, on every client including the wearer's. No access check accepts that, so every member that runs one throws: nearly every Unity member, including getters like `transform.position` and `Time.deltaTime`, and also `Player.GetUsername()`. Getters fail with `... requires Any owner context, this script runs as None.`, and changes to the avatar's own objects fail with `... requires Self scope, the target object is ExternalContent.`, because the avatar's objects do not count as its content either. The CCK's test mode in the editor does not reproduce this, so an avatar script that works there can fail in game.

What still works: `Debug.Log` and its siblings, `Object.ToString` and `Object.GetHashCode`, the CVR getters without a check (`Player.GetAllPlayers`, `Player.GetNetworkId`, `Player.GetViewPoint`, the `Avatar`, `AvatarPoint`, `Prop` and `Portal` getters, `LocalPlayer.PlayerObject`), `WasmUtils.GetOwnerContext()`, the `Networking` calls and plain C# math on `Vector3`, `Quaternion` and `Mathf`. For anything visible or networked, put the logic in a prop that the wearer spawns or attaches instead (see [Accessory Toggle](/wasm/examples/avatar/accessory-toggle/)).

This avatar script only uses calls that work:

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

## Worked examples

### A prop moving its own parts

A prop may move its children and read anything else. This prop script checks whether an object is its own before writing to it, and still catches the exception in case the check was wrong:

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

### Owner-only calls

`Prop.Destroy()` is the only owner-only call: only the spawner's copy of a prop script, or a world script, may call it. On the spawner's client it deletes the prop for everyone. On any other client, for example in a world script reacting to one player's button, it only hides the prop on that client. Check the owner first, so the other clients do not throw:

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

### A world reading players and moving its own objects

A world script may read every player but only move objects of the world. This one points an arrow at whoever stands highest:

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

## Rules of thumb

| Symptom | Cause and fix |
| --- | --- |
| `requires Self scope, the target object is ExternalContent` | You changed something outside your content. Reference a child of your own world or prop instead, or ask its owner over the network. |
| `the target object is None` | The reference points at a prefab asset. Reference an object in your scene or prop. |
| `requires Self owner context, this script runs as Other` | The call only works on the spawner's client. Check `WasmUtils.GetOwnerContext()` first, or send a message to the spawner. |
| `this script runs as None` | An avatar script hit an access check. Use only the calls listed under [Avatar scripts](#avatar-scripts), or move the logic to a prop. |
| No exception, nothing happens | The call is world-only and your script is in a prop or avatar. Use `#if CVR_SCRIPTING_CONTEXT_WORLD` (see [Authoring](authoring.md#compile-defines)). |
| It works in the editor but not in game | The editor test mode runs every script as the owner with full access. Test in game, and test owner-only code with an uploaded build and a second client, because Build & Test content exists only on your own client. |

## Related

[How Scripts Run](architecture.md) explains the content types and object references, [World Permissions](world-permissions.md) the player-approved capabilities, and [CVR API](api/cvr-bindings.md) the rules for each CVR call.
