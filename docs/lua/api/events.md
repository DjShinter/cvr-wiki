---
title: "Events"
description: "Lua event callbacks forwarded from Unity MonoBehaviour events and CVR game events."
tags: [lua, api, events]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
---

To handle an event, define a global function with the event's name and the game will call it. There are two groups. Game events cover players, avatars, the instance connection, props and VR mode switches. Unity events are forwarded from the `CVRLuaClientBehaviour` component and only fire while that component is active and enabled.

Event functions have to be global, and another script cannot call them through `CallGlobalFunction`.

## Game

### Player events

| Event                                                                     | Description                                      |
|---------------------------------------------------------------------------|--------------------------------------------------|
| `OnPlayerJoined(remotePlayer)` <br>(Args: [Player](player-api#player)) | Called when a remote player joins the instance.  |
| `OnPlayerLeft(remotePlayer)`  <br>(Args: [Player](player-api#player))  | Called when a remote player leaves the instance. |

### Avatar events

| Event                                                                                                                         | Description                                  |
|-------------------------------------------------------------------------------------------------------------------------------|----------------------------------------------|
| `OnLocalPlayerAvatarLoaded(avatar, localPlayer)` <br>(Args: [Avatar](avatar-api#avatar), [Player](player-api#player))   | Called when the local player's avatar loads.   |
| `OnLocalPlayerAvatarClear(avatar, localPlayer)` <br>(Args: [Avatar](avatar-api#avatar), [Player](player-api#player))    | Called when the local player's avatar is cleared.  |
| `OnRemotePlayerAvatarLoaded(avatar, remotePlayer)` <br>(Args: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Called when a remote player's avatar loads.  |
| `OnRemotePlayerAvatarClear(avatar, remotePlayer)` <br>(Args: [Avatar](avatar-api#avatar), [Player](player-api#player))  | Called when a remote player's avatar is cleared. |

A remote avatar that waits for its wearer's first pose and avatar settings stays inactive while the game waits for them, and `OnRemotePlayerAvatarLoaded` fires only once that wait is over. A full set of synced parameters that came in during the wait is checked against the avatar's layout before the event runs and applied only if it matches, so the event doesn't tell you that the parameters synced.

:::note[Coming in public-nightly]
Since build 27773289 (2026-12-30), the Lookalike or fallback body shown for a loading, blocked or failed avatar doesn't count as an avatar, so putting it on or taking it off fires none of these events. `OnLocalPlayerAvatarLoaded` and `OnRemotePlayerAvatarLoaded` fire only when the real avatar loads, and there is no Lua event for the replacement body.
:::

### Instances events

| Event                             | Description                                           |
|-----------------------------------|-------------------------------------------------------|
| `OnInstanceConnected()`           | Called when you connect to an online instance.        |
| `OnInstanceDisconnected()`        | Called when you disconnect from an online instance.   |
| `OnInstanceConnectionLost()`      | Called when you lose connection to an online instance. |
| `OnInstanceConnectionRecovered()` | Called when the connection to the instance recovers.  |

### Spawnable events

| Event                                                                                                                          | Description                         |
|--------------------------------------------------------------------------------------------------------------------------------|-------------------------------------|
| `OnSpawnableCreated(spawnable, spawner)` <br>(Args: [Spawnable](spawnable-api#spawnable), [Player](player-api#player))   | Called when a spawnable is spawned. |
| `OnSpawnableDestroyed(spawnable, spawner)` <br>(Args: [Spawnable](spawnable-api#spawnable), [Player](player-api#player)) | Called when a spawnable is deleted. |

### VR mode switch events

| Event                                       | Description                                                                           |
|---------------------------------------------|---------------------------------------------------------------------------------------|
| `OnPreVRModeSwitch(switchingToXR : bool)`   | Called the frame before initializing XR loaders. The switch can still fail.           |
| `OnPostVRModeSwitch(switchingToXR: bool)`   | Called the frame after initializing XR loaders, which means the switch succeeded. |
| `OnFailedVRModeSwitch(switchingToXR: bool)` | Called the frame after the switch failed.           |

## Unity

Most of Unity's MonoBehaviour events are forwarded to your Lua script, and you handle them by defining functions with these names.

### General events

| Event           | Description                                                                                         |
|-----------------|-----------------------------------------------------------------------------------------------------|
| `Awake()`       | Called when an enabled script instance is being loaded.                                             |
| `Start()`       | Called on the frame when a script is enabled before any `Update` methods are called the first time. |
| `Update()`      | Called every frame if enabled.                                                                      |
| `FixedUpdate()` | Called for physics calculations.                                                                    |
| `LateUpdate()`  | Called every frame if enabled.                                                                      |
| `OnEnable()`    | Called when the object becomes enabled and active.                                                  |
| `OnDisable()`   | Called when the script becomes disabled.                                                            |
| `OnDestroy()`   | Called when the script is destroyed.                                                                |

:::note
ChilloutVR sets `UnityEngine.Time.fixedDeltaTime` from the target refresh rate (the headset refresh rate in OpenXR, otherwise the target frame rate), clamped between 30 Hz and 144 Hz, so the physics rate depends on the player's setup.
:::

### Special execution order events

| Event                 | Description                                                                                                      |
|-----------------------|------------------------------------------------------------------------------------------------------------------|
| `OnPostFixedUpdate()` | Same as `FixedUpdate()`, but runs after every other `FixedUpdate()` Unity event in the execution order.           |
| `OnPostUpdate()`      | Same as `Update()`, but runs after every other `Update()` Unity event in the execution order.                     |
| `OnPostLateUpdate()`  | Same as `LateUpdate()`, but runs after every other `LateUpdate()` Unity event in the execution order.             |

### Collision events

| Event                           | Description                                                                                                |
|---------------------------------|------------------------------------------------------------------------------------------------------------|
| `OnCollisionEnter(collision)`   | Called when this collider/rigidbody starts touching another rigidbody/collider.                            |
| `OnCollisionStay(collision)`    | Called once per frame for every collider or rigidbody touching another collider or rigidbody.              |
| `OnCollisionExit(collision)`    | Called when this collider/rigidbody stops touching another rigidbody/collider.                             |
| `OnCollisionEnter2D(collision)` | Called when an incoming collider makes contact with this object's collider (2D physics only).              |
| `OnCollisionStay2D(collision)`  | Called each frame where a collider on another object is touching this object's collider (2D physics only). |
| `OnCollisionExit2D(collision)`  | Called when a collider on another object stops touching this object's collider (2D physics only).          |
| `OnControllerColliderHit(hit)`  | Called when a `CharacterController` on this object hits a collider while moving.                           |

### Trigger events

| Event                         | Description                                                                                                    |
|-------------------------------|----------------------------------------------------------------------------------------------------------------|
| `OnTriggerEnter(other)`       | Called when a GameObject collides with another GameObject.                                                     |
| `OnTriggerStay(other)`        | Called once per physics update for every collider other that is touching the trigger.                          |
| `OnTriggerExit(other)`        | Called when the collider other stops touching the trigger.                                                     |
| `OnTriggerEnter2D(collision)` | Called when another object enters a trigger collider attached to this object (2D physics only).                |
| `OnTriggerStay2D(collision)`  | Called each frame where another object is within a trigger collider attached to this object (2D physics only). |
| `OnTriggerExit2D(collision)`  | Called when another object leaves a trigger collider attached to this object (2D physics only).                |

### Mouse events

| Event                 | Description                                                                    |
|-----------------------|--------------------------------------------------------------------------------|
| `OnMouseDown()`       | Called when the user presses the mouse button while over the Collider.         |
| `OnMouseDrag()`       | Called when the user clicks on a Collider and is still holding down the mouse. |
| `OnMouseEnter()`      | Called when the mouse enters the Collider.                                     |
| `OnMouseExit()`       | Called when the mouse is no longer over the Collider.                          |
| `OnMouseOver()`       | Called every frame while the mouse is over the Collider.                       |
| `OnMouseUp()`         | Called when the user releases the mouse button.                                |
| `OnMouseUpAsButton()` | Called when the mouse is released over the same Collider as it was pressed.    |

### Application events

| Event                       | Description                                                                 |
|-----------------------------|-----------------------------------------------------------------------------|
| `OnApplicationQuit()`       | Called before the application quits.                                        |
| `OnApplicationPause(pause)` | Called when the application pauses or resumes on losing or regaining focus. |
| `OnApplicationFocus(focus)` | Called when the player gets or loses focus.                                 |

### Animator events

| Event                      | Description                                              |
|----------------------------|----------------------------------------------------------|
| `OnAnimatorMove()`         | Called on an `Animator` move.                            |
| `OnAnimatorIK(layerIndex)` | Called for setting up animation IK (inverse kinematics). |
| `OnStateMachineEnter(animator, stateInfo, layerIndex)` | Called when an animator state with a CCK `StateMachineCallbackSender` behaviour is entered and the sender points at this script. |
| `OnStateMachineExit(animator, stateInfo, layerIndex)` | Called when that state is exited. |

`StateMachineCallbackSender` finds the receiving script by a path relative to the animator. On remote avatars, and on props someone else spawned, it only forwards the callback when its `localOnly` option is off.

### Particle events

| Event                            | Description                                                                               |
|----------------------------------|-------------------------------------------------------------------------------------------|
| `OnParticleCollision(other)`     | Called when a particle hits a Collider.                                                   |
| `OnParticleSystemStopped()`      | Called when all particles in the system have died, and no new particles will be born.     |
| `OnParticleTrigger()`            | Called when any particles in a Particle System meet the conditions in the trigger module. |
| `OnParticleUpdateJobScheduled()` | Called when a Particle System's built-in update job has been scheduled.                   |

### Transform events

| Event                              | Description                                                       |
|------------------------------------|-------------------------------------------------------------------|
| `OnTransformParentChanged()`       | Called when a direct or indirect parent of the transform changes. |
| `OnTransformChildrenChanged()`     | Called when the list of children of the transform changes.        |
| `OnBeforeTransformParentChanged()` | Called before the transform's parent changes.                     |

### Rendering events

| Event                                | Description                                                                              |
|--------------------------------------|------------------------------------------------------------------------------------------|
| `OnBecameVisible()`                  | Called when the renderer becomes visible by any camera.                                  |
| `OnBecameInvisible()`                | Called when the renderer is no longer visible by any camera.                             |
| `OnWillRenderObject()`               | Called for each camera if the object is visible and not a UI element.                    |
| `OnRenderObject()`                   | Called after the camera has rendered the scene.                                          |
| `OnPreCull()`                        | Called before a camera culls the scene.                                                  |
| `OnPreRender()`                      | Called before a camera renders the scene.                                                |
| `OnPostRender()`                     | Called after a camera has finished rendering the scene.                                  |
| `OnRenderImage(source, destination)` | Called after a camera has finished rendering, allows modifying the Camera's final image. |
| `OnDrawRuntimeGizmos()`              | Called when the game draws runtime gizmos. [DebugAPI](./debug-api) draw calls only work in here. |

### Canvas events

| Event                               | Description                                             |
|-------------------------------------|---------------------------------------------------------|
| `OnCanvasGroupChanged()`            | Called when the CanvasGroup changes.                    |
| `OnRectTransformRemoved()`          | Called when the RectTransform is removed.               |
| `OnRectTransformDimensionsChange()` | Called when the dimensions of the RectTransform change. |

### Joint events

| Event                      | Description                                                      |
|----------------------------|------------------------------------------------------------------|
| `OnJointBreak(breakForce)` | Called when a joint attached to the same game object breaks.     |
| `OnJointBreak2D(joint)`    | Called when a `Joint2D` attached to the same game object breaks. |