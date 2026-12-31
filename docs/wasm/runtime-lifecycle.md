---
title: Script Lifecycle
description: When a ChilloutVR WASM script starts, the order of the constructor, inspector values, Awake, OnEnable and Start, what runs every frame, which clients run your code, and what happens when content is removed or a world reloads.
tags: [wasm, lifecycle]
source: "WasmScripting.WasmRuntimeBehaviour (Assembly-CSharp.dll)"
---

A WASM script follows the Unity order you know (`Awake`, `OnEnable`, `Start`, then frame events), with a few steps before it that apply your inspector values. World scripts run on every client; avatar and prop scripts run only on clients whose Scripts content filter allows them. This page goes through a script's life from loading to removal, and ends with how to test it.

## When your scripts start

| Content | When the module starts |
| --- | --- |
| World | While the world scene loads, before any object in the scene runs `Awake`. |
| Prop | While the prop loads, before it appears. |
| Avatar | While the avatar loads for a player, before it appears. |

The first time a client loads a module it compiles it and keeps the compiled copy in its cache, so later loads of the same content start faster.

When the module starts, the game creates every script in the content at once, on active and inactive objects alike, and then the normal Unity callbacks follow as objects become active:

1. The game creates each script object with `new`, which runs your constructor and field initializers. Inspector values are not there yet.
2. The game applies the inspector values saved at build time to each script in turn, and calls that script's `OnAfterDeserialize` right after its own values are in. Other scripts may not hold their values yet at that point, so do not read other scripts' fields in `OnAfterDeserialize`.
3. For each active object, `Awake` runs, followed by `OnEnable` if the component is enabled.
4. `Start` runs before the script's first `Update`, if the component is enabled.
5. Frame events begin.

Because steps 1 and 2 finish for all scripts before any `Awake`, every script can safely use references to other scripts in `Awake`: their fields already hold their inspector values. A script on an inactive object gets steps 1 and 2 at load, but its `Awake` waits until the object first becomes active. A disabled component on an active object gets `Awake`, and `OnEnable` and `Start` wait until it is enabled. Disabling and enabling again calls `OnDisable` and `OnEnable`, never a second `Awake` or `Start`.

The constructor, field initializers and `OnAfterDeserialize` are the dangerous steps: an exception there stops the whole module (see [How Scripts Run](architecture.md#when-your-script-throws)). Keep them trivial and do real work in `Awake` or `Start`.

This script logs each step, so you can watch the order in the game log:

```csharp
using UnityEngine;
using WasmScripting;

public partial class LifecycleLogger : WasmBehaviour
{
    public string label = "A";
    private int frames;

    public LifecycleLogger()  { Debug.Log("[Life] constructor, label is still the default"); }
    void OnAfterDeserialize() { Debug.Log("[Life] OnAfterDeserialize, label = " + label); }
    void Awake()              { Debug.Log("[Life] Awake " + label); }
    void OnEnable()           { Debug.Log("[Life] OnEnable " + label); }
    void Start()              { Debug.Log("[Life] Start " + label); }

    void Update()
    {
        if (frames++ < 2) Debug.Log("[Life] Update " + label);
    }

    void OnDisable()          { Debug.Log("[Life] OnDisable " + label); }
    void OnDestroy()          { Debug.Log("[Life] OnDestroy " + label); }
}
```

## Every frame

Every enabled script on an active object receives the frame events it defines.

| Event | When |
| --- | --- |
| `FixedUpdate` | Zero or more times per frame, on the physics step. The step length depends on the player's frame rate setting or headset refresh rate, so read `Time.fixedDeltaTime` instead of assuming 0.02 s. |
| `PostFixedUpdate` | After each physics step, once the game and every other script have finished their `FixedUpdate`. |
| `Update` | Once per frame. |
| `PostUpdate` | After the game and every other script have finished `Update`. |
| `LateUpdate` | Once per frame, after animation. |
| `PostLateUpdate` | After `LateUpdate`, once the game has posed every player for the frame. Read final bone and view positions here. |
| `OnInputReady` | Once per frame, when the game has gathered this frame's input. |

Game events such as `OnPlayerJoined`, `OnPropSpawned` or a network message arrive between these whenever the game raises them. Frame events and most game events only reach enabled scripts on active objects; `OnWorldPermissionsChanged` reaches every script in a world, and trigger and collision events reach disabled scripts too, as in Unity. [Events](events.md) lists every event with its timing.

Your scripts run in no fixed order within one event: `[DefaultExecutionOrder]` compiles but has no effect in the current CCK (see [Execution order](events.md#execution-order)).

## Who runs your code

Every client in the instance loads the world, and every prop and avatar its player's filters don't block. World scripts run on every client. Avatar and prop scripts only run where the player's Scripts content filter allows them: each player sets it in Settings, on the Content Filters tab, separately for avatars and for props. By default it lets scripts run on the player's own avatar and props and on those of their friends, so a player who isn't a friend of the wearer or spawner has no copy of the script at all. When a player force shows an avatar in self moderation, its scripts run for them whatever the filter says; force showing a prop doesn't do that. Worlds are never filtered.

Nothing tells you or the player when a script was removed. On that client the avatar or prop simply runs without it, receives none of your network messages and sends none, so build it to look and work acceptably without the script. With Enable Verbose Logging under Content Filter (Experimental settings) turned on, that player's log shows lines such as `Destroying WasmRuntimeBehaviour on <name>.` and `Destroying WasmVMAnchor on <name>.`

Nothing you do in one client's copy reaches the others unless you send it with [Networking](networking.md). `WasmUtils.GetOwnerContext()` tells a copy what it is:

| Content | `GetOwnerContext()` on the client of the owner | On every other client |
| --- | --- | --- |
| World | `Any` | `Any` |
| Prop | `Self` on the spawner's client | `Other` |
| Avatar | `None` in the current game build, also for the wearer | `None` |

For a prop, let the spawner's copy decide and tell the others. For a world, every client runs the same script, so pick the authority yourself: the usual choice is the player with the lowest network id, which every client works out the same way (see [Authority patterns](networking.md#authority-patterns)). `Networking.GetInstanceOwner()` does not return a real player in the current game build, so do not build on it.

A player who joins later loads the content fresh: their copy starts at step 1 above with the inspector values, not with the state the other clients have reached, so have newcomers ask the authority for the current state. In a world, `OnPlayerJoined` also fires for every player who was already in the instance, because a client loads the world before it connects to the instance. A prop or avatar loads after those players exist, so it does not get `OnPlayerJoined` for them: build its first player list from `Player.GetAllPlayers()` in `Start`. Either way, skip players you already have.

## Scripts created while running

A world script can copy objects with `Instantiate`. Each script on the copy is created and gets the inspector values saved at build time, not the current field values of the original, and then runs `Awake`, `OnEnable` and `Start` like any other script. The original must be an object in your content, not a prefab asset from the project.

`gameObject.AddComponent<MyScript>()` with one of your own script classes throws in world and prop scripts in the current game build (it only works in the CCK's test mode in the editor). Put the script on the object in Unity with its component disabled, and enable it when you need it: `OnEnable` runs then, and `Start` before its next `Update`.

## When scripts stop

`SetActive(false)` on an object or `enabled = false` on a script calls `OnDisable`, and frame events stop for that script until it is enabled again. `Destroy` on an object in your content (world and prop scripts) calls `OnDisable` and `OnDestroy` on its scripts at the end of the frame.

Whole content is removed in these cases:

| Content | Removed when |
| --- | --- |
| Prop | The prop is deleted by its spawner, by a script calling `Prop.Destroy()` or by the game, and when you leave the instance. |
| Avatar | The wearer switches avatars or leaves the instance. On a viewer's client also when the avatar has stayed hidden by distance, or by that player's limit on shown avatars, for 60 seconds (the default); it loads again from step 1 when it is shown again. |
| World | The player leaves the world, joins another instance or reloads the world. |

Unity then destroys the content's objects, and the game removes the module in the same step. Treat `OnDisable` and `OnDestroy` at that point as cleanup inside your own module: messages still waiting in your send queue when the module is removed are dropped, so tell other players about anything important earlier. Field values and `static` fields are gone with the module. To keep data for the next visit, a world script has to save it with [File Storage](file-storage.md).

When a world unloads, the game also resets the global settings world scripts may have changed, such as `Time.timeScale`, gravity, shadow settings, global shader values and NavMesh data (see [Limits](limits.md#guards)). When you load the world again, its module starts from step 1 with the inspector values, as if for the first time. The choices the player made on the world permissions prompt are remembered across visits (see [World Permissions](world-permissions.md)).

## Testing the lifecycle

Use Build & Test in the CCK control panel to build a world or avatar and load it into ChilloutVR on your own client, where it runs under the real game rules. In the current game build Build & Test does not spawn props, so upload a prop and spawn it to test its script. The CCK's test mode inside the Unity editor runs your scripts too: on the Builder tab of the CCK control panel, click the small arrow button to the right of the Selected Content dropdown and choose Test in PlayMode, and choose Exit PlayMode in the same menu to stop. Your scripts' `Debug.Log` output appears in the Unity Console, but there every script runs as the owner with full access, so an access error or an avatar script that throws in game does not show up in the editor.

Build & Test content exists only on your client: a test world puts you alone in a local test instance, and other players never receive a test avatar. For anything that depends on who runs the code, upload the content and join the same instance from a second client, for example with a second account or a friend. A prop you spawn reports `Self` on your client and `Other` on theirs, and only the second client shows you what a late joiner sees. With the default Scripts filter a friend's client runs your avatar and prop scripts and a stranger's doesn't. Test the other copies from a client whose player is your friend (or whose Scripts filter is set to Show), and check what everyone else sees from one that isn't, or with its Scripts filter set to Hide.

Collect the game log before you restart the game, because each launch replaces it. [Compiler Errors and Debugging](errors-and-debugging.md) explains where it is and which lines to look for.

## Related

[Events](events.md) has every event and its signature, [How Scripts Run](architecture.md) what your scripts share and how exceptions behave, [Serialization](serialization.md) which inspector values reach your fields, and [Networking](networking.md) how to keep clients in step.
