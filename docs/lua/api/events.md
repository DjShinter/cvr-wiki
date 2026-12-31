---
title: "Events"
description: "The functions the game calls on a ChilloutVR Lua script: Unity events and game events, when they run, their time limits, and what happens when one raises an error."
tags: [lua, api, events]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
---

To handle an event, define a global function with the event's name and the game calls it. There are two groups: Unity events such as `Start`, `Update` and the collision and trigger callbacks, which come from the `CVR Lua ClientBehaviour` component itself, and game events for players, avatars, props, the instance connection and VR mode switches.

```lua
function Start()
    print("Started on " .. name)
end

function OnPlayerJoined(player)
    print(player.Username .. " joined")
end
```

## How the game finds your functions

The game looks at your script's global functions once, right after the script's top-level code has run. Only the event functions that exist at that moment are ever called, so define them at the top level of the file. An event function that doesn't exist yet when the top-level code finishes, for example one you define inside `Start`, is never called. Event functions must be global; a `local function Update()` is never called.

Most events only run while the component is active and enabled. `Awake`, `Start`, `OnEnable`, `OnDisable`, `OnDestroy` and `OnApplicationQuit` follow Unity's usual rules instead. A script on a GameObject that starts inactive doesn't run at all, not even its top-level code, until the object is first activated.

Many Unity events pass Unity objects, such as the `Collider` in `OnTriggerEnter` or the `Collision` in `OnCollisionEnter`. Load the module those types come from, normally with `UnityEngine = require("UnityEngine")` at the top of the script, so the objects can reach your function.

Game events start arriving when the component's `Start` runs. Players who were already in the instance at that point don't trigger `OnPlayerJoined`, so read `PlayerAPI.RemotePlayers` in `Start` if you need everyone.

Another script can't call your event functions through `CallGlobalFunction`; trying it stops your script with an error, as [Lua Behaviour](./lua-behaviour#methods) explains.

A CVR Interactable in a world or prop can call your functions too. Add a Lua Function Call action, drag the GameObject with your `CVR Lua ClientBehaviour` into Lua Behaviour and type the function's name into Global Function Name. The game calls that global function with no arguments and the same 1 second limit as an event. A name your script doesn't define does nothing, and the name of an event function your script defines stops your script with `... is a Game Event function, and can't be manually called!`. [CVR Interactable](/cck/components/cvr-interactable) lists the triggers that can run the action.

## Startup order

1. The top-level code of the script runs, just before the first event the script receives (normally `Awake`, when the object becomes active). Put `require` calls, constants and function definitions here.
2. `Awake` runs, then `OnEnable`, then `Start`.
3. `Update`, `LateUpdate` and `FixedUpdate` run every frame or physics step while the component is enabled, and the other events arrive as they happen.
4. `OnDisable` and `OnDestroy` run when the object is disabled or the content unloads.

## Time limits

| Code | Limit |
| --- | --- |
| The script's top-level code | 5 seconds |
| Each event call, for example one `Update` | 1 second |
| Each `CallGlobalFunction` call | 1 second |

Code that runs past its limit is stopped with the error `Method <name> took too long to execute.` (`RunScript` for the top-level code), and the rules in the next section apply. The limit is generous for normal scripts; you only reach it with an endless loop or a very large job in one frame. Spread big jobs over several frames.

## When something goes wrong

A Lua error inside an event stops your script for good. That covers a denied call, calling a `nil` value, `error(...)`, a failed `assert` and a timeout. The game logs `Script Runtime Exception (Deferred): ` followed by the message and the line, disables the component, and calls nothing on the script again. Scripts can't catch errors, because `pcall` and `xpcall` are not available. The script stays stopped until the content loads again: respawn the prop, reload the avatar or rejoin the world.

An error in the top-level code is logged as `Script Runtime Exception: ...`, or `Syntax Error: ...` for code that doesn't parse. After a syntax error nothing in the script runs. After a runtime error the top-level code stops at that line: functions defined above it still run as events, and anything below it doesn't exist.

Players don't see a message when your script stops. The error is in `Player.log` on a line starting with `[Lua]` and in the Lua console of the game's main menu, so check one of them whenever a script seems to do nothing.

## Game

### Player events

| Event | Description |
| --- | --- |
| `OnPlayerJoined(remotePlayer)` (args: [Player](player-api#player)) | Called when a remote player joins the instance. |
| `OnPlayerLeft(remotePlayer)` (args: [Player](player-api#player)) | Called when a remote player leaves the instance. |

### Avatar events

| Event | Description |
| --- | --- |
| `OnLocalPlayerAvatarLoaded(avatar, localPlayer)` (args: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Called when the local player's avatar loads. |
| `OnLocalPlayerAvatarClear(avatar, localPlayer)` (args: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Called when the local player's avatar is cleared. |
| `OnRemotePlayerAvatarLoaded(avatar, remotePlayer)` (args: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Called when a remote player's avatar loads. |
| `OnRemotePlayerAvatarClear(avatar, remotePlayer)` (args: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Called when a remote player's avatar is cleared. |

These four events fire only for real avatars. The [Lookalike](/avatars/lookalikes) or fallback figure that stands in for a player while their avatar loads, or when it is blocked or failed on your client, never fires them, so an avatar that never loads on your client never sends a loaded event there. Before 2026.6.0 the placeholder shown for a blocked or failed avatar fired them too. A remote avatar hidden by distance, or by your limit on shown avatars, counts as loaded until it has stayed hidden for 60 seconds (the default); then the game unloads it, `OnRemotePlayerAvatarClear` fires, and `OnRemotePlayerAvatarLoaded` fires again once it is shown and has loaded again.

A remote avatar that waits for its wearer's first pose and avatar settings stays inactive while the game waits for them, and `OnRemotePlayerAvatarLoaded` fires only once that wait is over. A full set of synced parameters that came in during the wait is checked against the avatar's layout before the event runs and applied only if it matches, so the event doesn't tell you that the parameters synced.

### Instances events

| Event | Description |
| --- | --- |
| `OnInstanceConnected()` | Called when you connect to an online instance. |
| `OnInstanceDisconnected()` | Called when you disconnect from an online instance. |
| `OnInstanceConnectionLost()` | Called when you lose connection to an online instance. |
| `OnInstanceConnectionRecovered()` | Called when the connection to the instance recovers. |

### Spawnable events

| Event | Description |
| --- | --- |
| `OnSpawnableCreated(spawnable, spawner)` (args: [Spawnable](spawnable-api#spawnable), [Player](player-api#player)) | Called when a prop is spawned. |
| `OnSpawnableDestroyed(spawnable, spawner)` (args: [Spawnable](spawnable-api#spawnable), [Player](player-api#player)) | Called when a prop is deleted. |

### VR mode switch events

| Event | Description |
| --- | --- |
| `OnPreVRModeSwitch(switchingToXR : bool)` | Called the frame before the switch between desktop and VR starts. The switch can still fail. |
| `OnPostVRModeSwitch(switchingToXR : bool)` | Called the frame after the switch succeeded. |
| `OnFailedVRModeSwitch(switchingToXR : bool)` | Called the frame after the switch failed. |

## Unity

These are Unity's `MonoBehaviour` messages, forwarded to your script under the same names.

### General events

| Event | Description |
| --- | --- |
| `Awake()` | Called once when the script instance loads. |
| `Start()` | Called once before the first `Update`. |
| `Update()` | Called every frame. |
| `FixedUpdate()` | Called every physics step. |
| `LateUpdate()` | Called every frame after all `Update` calls. |
| `OnEnable()` | Called when the component becomes enabled and active. |
| `OnDisable()` | Called when the component becomes disabled. |
| `OnDestroy()` | Called when the component is destroyed, for example when the content unloads. |

:::note
ChilloutVR sets the physics rate from the headset refresh rate in VR and from the target frame rate on desktop, between 30 Hz and 144 Hz, and lowers it when frames get slow. `FixedUpdate` therefore runs at different rates for different players; multiply by `UnityEngine.Time.fixedDeltaTime` instead of assuming a fixed step.
:::

### Special execution order events

| Event | Description |
| --- | --- |
| `OnPostFixedUpdate()` | Same as `FixedUpdate()`, but runs after every other `FixedUpdate()` in the frame. |
| `OnPostUpdate()` | Same as `Update()`, but runs after every other `Update()` in the frame. |
| `OnPostLateUpdate()` | Same as `LateUpdate()`, but runs after every other `LateUpdate()` in the frame. |

### Collision events

| Event | Description |
| --- | --- |
| `OnCollisionEnter(collision)` | This collider or rigidbody starts touching another one. |
| `OnCollisionStay(collision)` | Called each physics step while they keep touching. |
| `OnCollisionExit(collision)` | They stop touching. |
| `OnCollisionEnter2D(collision)` | The 2D version of `OnCollisionEnter`. |
| `OnCollisionStay2D(collision)` | The 2D version of `OnCollisionStay`. |
| `OnCollisionExit2D(collision)` | The 2D version of `OnCollisionExit`. |
| `OnControllerColliderHit(hit)` | Not usable from Lua in the current game build. The game can't pass the hit to Lua, so defining this function stops the script the first time a `CharacterController` on this object hits a collider. |

### Trigger events

| Event | Description |
| --- | --- |
| `OnTriggerEnter(other)` | A collider enters this trigger. |
| `OnTriggerStay(other)` | Called each physics step for every collider inside the trigger. |
| `OnTriggerExit(other)` | A collider leaves this trigger. |
| `OnTriggerEnter2D(collision)` | The 2D version of `OnTriggerEnter`. |
| `OnTriggerStay2D(collision)` | The 2D version of `OnTriggerStay`. |
| `OnTriggerExit2D(collision)` | The 2D version of `OnTriggerExit`. |

### Mouse events

| Event | Description |
| --- | --- |
| `OnMouseDown()` | The mouse button is pressed over the collider. |
| `OnMouseDrag()` | The mouse button is held after pressing on the collider. |
| `OnMouseEnter()` | The mouse enters the collider. |
| `OnMouseExit()` | The mouse leaves the collider. |
| `OnMouseOver()` | Called every frame while the mouse is over the collider. |
| `OnMouseUp()` | The mouse button is released. |
| `OnMouseUpAsButton()` | The mouse button is released over the same collider it was pressed on. |

### Application events

| Event | Description |
| --- | --- |
| `OnApplicationQuit()` | Called before the game quits. |
| `OnApplicationPause(pause)` | The game pauses or resumes. |
| `OnApplicationFocus(focus)` | The game window gains or loses focus. |

### Animator events

| Event | Description |
| --- | --- |
| `OnAnimatorMove()` | Called on an `Animator` move. |
| `OnAnimatorIK(layerIndex)` | Called when the `Animator` sets up IK. |
| `OnStateMachineEnter(animator, stateInfo, layerIndex)` | An animator state with a CCK `StateMachineCallbackSender` behaviour that points at this script is entered. |
| `OnStateMachineExit(animator, stateInfo, layerIndex)` | That state is exited. |

`StateMachineCallbackSender` finds the receiving script by a path relative to the animator. On remote avatars, and on props someone else spawned, it only forwards the callback when its `localOnly` option is off.

### Particle events

| Event | Description |
| --- | --- |
| `OnParticleCollision(other)` | A particle hits a collider. |
| `OnParticleSystemStopped()` | All particles in the system have died and no new ones will be born. |
| `OnParticleTrigger()` | Particles meet the conditions of the trigger module. |
| `OnParticleUpdateJobScheduled()` | The particle system's update job has been scheduled. |

### Transform events

| Event | Description |
| --- | --- |
| `OnTransformParentChanged()` | A direct or indirect parent of the transform changes. |
| `OnTransformChildrenChanged()` | The list of children changes. |
| `OnBeforeTransformParentChanged()` | Called before the parent changes. |

### Rendering events

| Event | Description |
| --- | --- |
| `OnBecameVisible()` | The renderer becomes visible to any camera. |
| `OnBecameInvisible()` | The renderer is no longer visible to any camera. |
| `OnWillRenderObject()` | Called for each camera that renders the object. |
| `OnRenderObject()` | Called after a camera renders the scene. |
| `OnPreCull()` | Called before a camera culls the scene. |
| `OnPreRender()` | Called before a camera renders the scene. |
| `OnPostRender()` | Called after a camera finished rendering. |
| `OnRenderImage(source, destination)` | Called after a camera finished rendering, with its source and destination render textures. |
| `OnDrawRuntimeGizmos()` | Called when the game draws runtime gizmos. [DebugAPI](./debug-api) draw calls only work in here. |

### Canvas events

| Event | Description |
| --- | --- |
| `OnCanvasGroupChanged()` | The `CanvasGroup` changes. |
| `OnRectTransformRemoved()` | The `RectTransform` is removed. |
| `OnRectTransformDimensionsChange()` | The size of the `RectTransform` changes. |

### Joint events

| Event | Description |
| --- | --- |
| `OnJointBreak(breakForce)` | A joint on the same GameObject breaks. |
| `OnJointBreak2D(joint)` | A `Joint2D` on the same GameObject breaks. |
