---
title: Events
description: Every event a ChilloutVR WASM script can receive, with its signature, when it fires, on which clients and in which content types, the Unity events that never fire, and how execution order works.
tags: [wasm, events]
source: "WasmScripting.Enums.ScriptEvent (Assembly-CSharp.dll)"
---

Your script receives an event when it has a method with the event's name and signature, the same way Unity calls `Update` on a `MonoBehaviour`. This page lists every event the game sends, when each one fires and where, and the Unity events that compile but never run in ChilloutVR.

## How your script receives events

Write an instance method with the exact name and parameters from the tables below. It can be `private`. Do not mark it `override`, which fails to compile. A method with the right name but other parameter types also compiles, but the call fails at run time with an error in the log, so copy the signatures exactly.

Event methods can live in a base class shared by several scripts. Make them `protected` there, because the build cannot call a `private` method of a base class and fails with `CS0122`.

Events are not networked. Each client raises them for its own copy of your content, and the tables say on which clients an event fires. Unless noted otherwise, every event fires in world, prop and avatar scripts, but remember that avatar scripts cannot call most of the API from inside them (see [Avatar scripts](permissions.md#avatar-scripts)). The game skips events that no script in your content defines, with one exception: while any script in the content is enabled, it calls into your module for `Update`, `LateUpdate`, `FixedUpdate` and the three `Post` events whether or not a script defines them.

## Lifecycle events

| Event | Signature | When it fires |
| --- | --- | --- |
| `Awake` | `void Awake()` | Once, when the object first becomes active. All scripts in the content already hold their inspector values. |
| `OnEnable` | `void OnEnable()` | Each time the component becomes enabled on an active object. |
| `Start` | `void Start()` | Once, before the first `Update` of an enabled script. |
| `OnDisable` | `void OnDisable()` | Each time the component or its object is disabled, and before `OnDestroy`. |
| `OnDestroy` | `void OnDestroy()` | When the object is destroyed or the content is removed. |
| `OnAfterDeserialize` | `void OnAfterDeserialize()` | In the game, once at load, right after the inspector values are applied and before `Awake`. |
| `OnBeforeSerialize` | `void OnBeforeSerialize()` | In the Unity editor, while you build, right before the inspector values are saved. Never in the game. |

[Script Lifecycle](runtime-lifecycle.md) shows the full order and what happens when content is removed. [Serialization](serialization.md#running-code-around-serialization) has an example for the two serialization events.

## Frame events

| Event | Signature | When it fires |
| --- | --- | --- |
| `Update` | `void Update()` | Once per frame. |
| `LateUpdate` | `void LateUpdate()` | Once per frame, after animation. |
| `FixedUpdate` | `void FixedUpdate()` | On each physics step, zero or more times per frame. The step length depends on the player's frame rate setting or headset refresh rate, so read `Time.fixedDeltaTime`. |
| `PostUpdate` | `void PostUpdate()` | After the game and all other scripts have finished `Update`. |
| `PostLateUpdate` | `void PostLateUpdate()` | After `LateUpdate`, once the game has posed every player for the frame. The place to read final bone and view positions. |
| `PostFixedUpdate` | `void PostFixedUpdate()` | After each physics step, once every `FixedUpdate` has run. |
| `OnInputReady` | `void OnInputReady()` | Once per frame, when the game has gathered input. Read `CVRInput` here; overrides you set here are applied only from world scripts (see [CVR Input](api/cvr-input.md)). |

Frame events reach every enabled script on an active object, on every client.

## Physics events

Unity sends these to scripts on the GameObject that has the collider, or on the GameObject with the `Rigidbody` the collider belongs to. As in Unity, they also reach disabled scripts.

| Event | Signature | Fires in the current game build |
| --- | --- | --- |
| `OnTriggerEnter` | `void OnTriggerEnter(Collider other)` | Yes, for colliders that belong to neither a player nor a prop. |
| `OnTriggerStay` | `void OnTriggerStay(Collider other)` | Yes, the same colliders, every physics step while inside. |
| `OnTriggerExit` | `void OnTriggerExit(Collider other)` | Yes, the same colliders. |
| `OnCollisionEnter` | `void OnCollisionEnter(Collision collision)` | Yes, for colliders that belong to neither a player nor a prop. |
| `OnCollisionStay` | `void OnCollisionStay(Collision collision)` | Yes, the same colliders. |
| `OnCollisionExit` | `void OnCollisionExit(Collision collision)` | Yes, the same colliders. |
| `OnTriggerEnter2D`, `OnTriggerStay2D`, `OnTriggerExit2D` | `void OnTriggerEnter2D(Collider2D other)` and the same for the others | Never. |
| `OnCollisionEnter2D`, `OnCollisionStay2D`, `OnCollisionExit2D` | `void OnCollisionEnter2D(Collision2D collision)` and the same for the others | Never. |
| `OnControllerColliderHit` | `void OnControllerColliderHit(ControllerColliderHit hit)` | Never. |
| `OnJointBreak` | `void OnJointBreak(float breakForce)` | Never. |
| `OnJointBreak2D` | `void OnJointBreak2D(Joint2D brokenJoint)` | Never. |
| `OnParticleTrigger` | `void OnParticleTrigger()` | Never. |
| `OnParticleCollision` | `void OnParticleCollision(GameObject other)` | Never. |

When a player's collider or any collider inside a prop touches yours, the game sends the [player events](#player-events) or [prop events](#prop-events) below instead, and `OnTriggerEnter` or `OnCollisionEnter` does not fire for it.

## Rendering events

| Event | Signature | Fires in the current game build |
| --- | --- | --- |
| `OnBecameVisible` | `void OnBecameVisible()` | Yes, on the object with the renderer, when any camera starts to see it. |
| `OnBecameInvisible` | `void OnBecameInvisible()` | Yes, when no camera sees it any more. |
| `OnWillRenderObject` | `void OnWillRenderObject()` | Yes, for each camera that is about to render the object. |
| `OnRenderObject` | `void OnRenderObject()` | Yes, after a camera has rendered the scene. |
| `OnPreCull`, `OnPreRender`, `OnPostRender` | `void OnPreCull()` and the same for the others | Never. |
| `OnRenderImage` | `void OnRenderImage(RenderTexture src, RenderTexture dst)` | Never. |

Rendering events run once per camera, and a frame can render several cameras (mirrors, the portable camera), so keep their work tiny.

## Animation, audio and transform events

| Event | Signature | Fires in the current game build |
| --- | --- | --- |
| `OnAnimatorMove` | `void OnAnimatorMove()` | Yes, on the object with the `Animator`. As in Unity, the Animator then stops applying root motion by itself. |
| `OnAnimatorIK` | `void OnAnimatorIK(int layerIndex)` | Never. |
| `OnAudioFilterRead` | `void OnAudioFilterRead(float[] data, int channels)` | Never. |
| `OnTransformChildrenChanged` | `void OnTransformChildrenChanged()` | Never. |
| `OnTransformParentChanged` | `void OnTransformParentChanged()` | Never. |

## Mouse events

`OnMouseEnter`, `OnMouseOver`, `OnMouseExit`, `OnMouseDown`, `OnMouseUp`, `OnMouseUpAsButton` and `OnMouseDrag` compile but never fire, in any content type, on desktop or in VR. To react to clicks, use a UI `Button` or a CVR Interactable that calls one of your methods (see [Calling Scripts from Unity Events](unity-events-rewiring.md)), or read `CVRInput` and raycast yourself (see the [Prop Scripting Guide](prop-scripting.md#raycasting-from-a-prop)).

## Player events

| Event | Signature | When it fires |
| --- | --- | --- |
| `OnPlayerJoined` | `void OnPlayerJoined(Player player)` | On every client, when a player joins the instance. A world script also gets it for the local player and for every player who was already in the instance, because a client loads the world before it connects to the instance. A prop or avatar script only gets it for players who join after the content loaded: read the others with `Player.GetAllPlayers()` in `Start`, and skip players you already have. |
| `OnPlayerLeft` | `void OnPlayerLeft(Player player)` | On every client, when a player leaves, and for the local player when your client disconnects from the instance. |
| `OnPlayerRespawned` | `void OnPlayerRespawned(Player player)` | On every client, when any player respawns. |
| `OnPlayerTriggerEnter` | `void OnPlayerTriggerEnter(Player player)` | When a player's collider enters a trigger on the same GameObject as your script, on each client where Unity detects it. |
| `OnPlayerTriggerStay` | `void OnPlayerTriggerStay(Player player)` | Every physics step while the player stays inside. Your script must also define `OnTriggerStay(Collider)`, even as an empty method, or this event never fires. |
| `OnPlayerTriggerExit` | `void OnPlayerTriggerExit(Player player)` | When the player leaves the trigger. |
| `OnPlayerCollisionEnter` | `void OnPlayerCollisionEnter(Player player)` | When a player's collider hits a collider on your script's GameObject. |
| `OnPlayerCollisionStay` | `void OnPlayerCollisionStay(Player player)` | While the contact lasts. Your script must also define `OnCollisionStay(Collision)`. |
| `OnPlayerCollisionExit` | `void OnPlayerCollisionExit(Player player)` | When the contact ends. |

The first three go to every enabled script that defines them. The trigger and collision events go only to the script on the GameObject that was touched, and they do not say which of its colliders it was; put each zone on its own GameObject if you need to tell them apart. The `Player` you receive can already belong to a player who has left by the time you use it, so start the handler with `if (player == null) return;`.

## Prop events

| Event | Signature | When it fires |
| --- | --- | --- |
| `OnPropSpawned` | `void OnPropSpawned(Prop prop)` | On every client, when any prop finishes spawning in the instance. |
| `OnPropDespawned` | `void OnPropDespawned(Prop prop)` | On every client, when any prop is removed. |
| `OnPropTriggerEnter` | `void OnPropTriggerEnter(Prop prop, Collider other)` | When a collider inside a prop enters a trigger on your script's GameObject. `other` is the prop's collider. |
| `OnPropTriggerStay` | `void OnPropTriggerStay(Prop prop, Collider other)` | While it stays inside. Your script must also define `OnTriggerStay(Collider)`. |
| `OnPropTriggerExit` | `void OnPropTriggerExit(Prop prop, Collider other)` | When it leaves. |
| `OnPropCollisionEnter` | `void OnPropCollisionEnter(Prop prop, Collision collision)` | When a collider inside a prop hits a collider on your script's GameObject. |
| `OnPropCollisionStay` | `void OnPropCollisionStay(Prop prop, Collision collision)` | While the contact lasts. Your script must also define `OnCollisionStay(Collision)`. |
| `OnPropCollisionExit` | `void OnPropCollisionExit(Prop prop, Collision collision)` | When the contact ends. |

A trigger script that handles players, props and everything else, for a world or a prop:

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

// Put this on the GameObject that has the trigger collider.
public partial class TriggerZone : WasmBehaviour
{
    void OnPlayerTriggerEnter(Player player)
    {
        if (player == null) return;   // the player may already be gone
        Debug.Log("[Zone] player entered: " + player.GetNetworkId());
    }

    void OnPlayerTriggerExit(Player player)
    {
        if (player == null) return;
        Debug.Log("[Zone] player left: " + player.GetNetworkId());
    }

    void OnPropTriggerEnter(Prop prop, Collider other)
    {
        Debug.Log("[Zone] prop " + prop.GetName() + " entered with " + other.name);
    }

    // Only colliders that belong to neither a player nor a prop arrive here.
    void OnTriggerEnter(Collider other)
    {
        Debug.Log("[Zone] collider entered: " + other.name);
    }

    // Needed as well when you use OnPlayerTriggerStay or OnPropTriggerStay.
    void OnTriggerStay(Collider other) { }

    void OnPlayerTriggerStay(Player player) { }
}
```

## Portal events

| Event | Signature | When it fires |
| --- | --- | --- |
| `OnPortalCreated` | `void OnPortalCreated(Portal portal)` | On every client, when a portal appears in the instance. |
| `OnPortalDestroyed` | `void OnPortalDestroyed(Portal portal)` | On every client, when a portal closes. |

## Instance owner and network messages

| Event | Signature | When it fires |
| --- | --- | --- |
| `OnInstanceOwnerChange` | `void OnInstanceOwnerChange(Player newOwner)` | On every client, when the game server reports that the instance owner changed. |

Do not use `OnInstanceOwnerChange` or `Networking.GetInstanceOwner()` to choose a client in charge: `GetInstanceOwner()` returns no real player in the current game build, and the event only reports the changes the game server announces, so a script may never learn who the owner is. [Networking](networking.md#authority-patterns) shows the pattern that works.

There is no event method for network messages. Subscribe to `Networking.OnReceiveMessage` yourself, and unsubscribe when the script goes away:

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

public partial class NetListener : WasmBehaviour
{
    void Start()
    {
        Networking.OnReceiveMessage += HandleMessage;
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= HandleMessage;
    }

    private void HandleMessage(Player sender, Span<byte> message)
    {
        BufferReader reader = new BufferReader(message);
        reader.Read(out int value);
        Debug.Log("[Net] " + sender.GetNetworkId() + " sent " + value);
    }
}
```

The delegate fires for every message your content receives, whether or not the subscribing script is enabled. [Networking](networking.md) covers sending, limits and late joiners.

## World permissions event

| Event | Signature | When it fires |
| --- | --- | --- |
| `OnWorldPermissionsChanged` | `void OnWorldPermissionsChanged()` or `void OnWorldPermissionsChanged(WorldPermissions permissions)` | World scripts. Once when the world loads with the choices the player saved, and again whenever the player applies new ones. In the current game build the wearer's own copy of an avatar receives it too; props and other players' copies of an avatar never do (see [World Permissions](world-permissions.md#props-and-avatars)). |

`OnWorldPermissionsChanged` reaches every script in the world, enabled or not. The module does not catch exceptions thrown in this event: one ends the call with a `TrapException` in the log, so catch exceptions inside it. [World Permissions](world-permissions.md) explains the prompt and its fields.

```csharp
using UnityEngine;
using WasmScripting;

public partial class PermissionsWatcher : WasmBehaviour
{
    void Start()
    {
        WorldPermissions.Request(new WorldPermissions { FileStorageApiAllowed = true });
    }

    // Also allowed without the parameter: void OnWorldPermissionsChanged()
    void OnWorldPermissionsChanged(WorldPermissions permissions)
    {
        Debug.Log("[Perms] file storage allowed: " + permissions.FileStorageApiAllowed);
    }
}
```

## Events that never run

`OnServerInitialized()`, `OnConnectedToServer()`, `OnGUI()`, `OnApplicationQuit()`, `OnApplicationFocus(bool)` and `OnApplicationPause(bool)` are empty on `WasmBehaviour`, so defining them has no effect. Editor callbacks such as `OnValidate`, `Reset` and `OnDrawGizmos` run on the component in the Unity editor, where your script is a normal component, but never in the game.

## Execution order

`[DefaultExecutionOrder]` compiles, but it has no effect in the current CCK: the build gives every script the same order, so within one event your scripts run in an order you cannot rely on. That goes for the frame events, the `Post` events, `OnInputReady`, `OnInstanceOwnerChange` and the player, prop and portal events that go to all scripts, and also for `Awake`, `OnEnable`, `Start`, `OnDisable`, `OnDestroy` and the trigger and collision events, which Unity calls per object. Nothing orders your scripts against the game's own systems or other content either. When one script must run before another, have the first one call the second, or do the second part in a `Post` event, which runs after every script has finished the matching phase. In this world or prop the manager runs its followers itself:

```csharp
using UnityEngine;
using WasmScripting;

// For a world or prop. The manager calls its followers itself, so they always
// run after it, whatever order the game sends Update in.
public partial class OrderedManager : WasmBehaviour
{
    public Follower[] followers;   // drag the objects with a Follower here
    public static int Tick;

    void Update()
    {
        Tick++;
        foreach (Follower follower in followers)
        {
            if (follower != null) follower.Step();
        }
    }
}
```

```csharp
using UnityEngine;
using WasmScripting;

// Has no Update of its own: OrderedManager calls Step once per frame.
public partial class Follower : WasmBehaviour
{
    public int lastTick;

    public void Step()
    {
        lastTick = OrderedManager.Tick;
    }
}
```

If a script throws in one of the shared events and does not catch the exception, the scripts that had not had their turn yet miss that event for the frame (see [How Scripts Run](architecture.md#when-your-script-throws)).

## Calling your methods from Unity events

In a world or prop, a UI `Button`, `Toggle`, `Slider` or a CVR Interactable can call a method of your script when you wire it up in the inspector. The method must be `public`, carry `[ExternallyVisible]` and take no argument or one `int`, `float`, `string`, `bool` or `UnityEngine.Object` argument. Animation events cannot call it directly. [Calling Scripts from Unity Events](unity-events-rewiring.md) explains the setup and what to check when the call does nothing.

## Related

[Script Lifecycle](runtime-lifecycle.md) puts these events in order from load to removal, [What a Script Can Touch](permissions.md) explains why a call inside an event can throw, and [Performance](performance.md) helps you keep frame events cheap.
