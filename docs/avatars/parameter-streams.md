---
title: "Parameter Streams"
description: "Every CVR Parameter Stream type with the number the CCK saves for it, what each one reads and in what range, the application modes, and how a stream behaves on an avatar."
tags: [avatars, animator, parameter-stream, runtime]
source: "ABI.CCK.Components.CVRParameterStreamEntry (Assembly-CSharp.dll)"
---

A [CVR Parameter Stream](/cck/components/cvr-parameter-stream) feeds live game values, such as the time, your mute state, your ping or a rigidbody's speed, into animator parameters without any scripting. This page lists every stream type with the number the CCK saves for it, what it reads and the range of the value, followed by the application modes. The component page covers the fields, the update gates and which other component each category needs.

## Streams on an avatar

A Parameter Stream on an avatar runs on your own copy only; the game removes it from other players' copies when it loads them. On an avatar the inspector offers two outputs:

| Output | Writes | Other players see it |
| --- | --- | --- |
| Avatar Animator | A parameter on your avatar's own `Animator`, through the same writer as the Advanced Settings menu | Yes, when the parameter has a sync slot |
| Sub Animator | A parameter on another `Animator` inside your avatar, set directly | No |

The Avatar Animator output follows the [parameter setter rules](/avatars/parameter-setters/): core parameters are ignored, the value is converted to the parameter's type, and it reaches other players only for a parameter with a sync slot ([AAS Bookkeeping](/avatars/aas-bookkeeping/)). Name a parameter with a leading `#` when the value should stay on your screen, for example a mute icon only you need to see.

Because only your client runs the stream, every type that reads "the local player" reads you, the wearer. On a prop or in a world, every client runs the stream with its own values unless one of the component's update gates stops it, so Local Ping on a prop shows each viewer their own ping.

Most types update every frame. Entries that write to a CVR Variable Buffer only update on the slow tick, roughly twice a second.

## Time

| ID | Inspector name | Value |
|----|----------------|-------|
| `0` | Time Seconds | Your local time of day in seconds since midnight, milliseconds as the fraction. |
| `10` | Time Seconds Utc | The same in UTC. |

## Headset, focus and zoom

| ID | Inspector name | Value |
|----|----------------|-------|
| `20` | Device Mode | `1` in VR, `0` on desktop. |
| `30` | Headset On Head | `1` while the headset's proximity sensor says it is on your head. |
| `31` | Game Focused | `1` while the game window has focus. |
| `40` | Zoom Factor | The current desktop zoom: `0` with no zoom, easing to `0.5` at the default zoom. Scrolling while you zoom moves it between `0` and `0.9`. |
| `50` | Zoom Factor Curve | The same value as Zoom Factor. |
| `130` | Time Since Headset Removed | Seconds since the headset came off, `0` while it is on. |
| `131` | Time Since Game Unfocused | Seconds since the game lost focus, `0` while it has focus. |
| `132` | Time Since AFK | Seconds since you went AFK, `0` while you are not AFK. |

## Eyes and lip sync

| ID | Inspector name | Value |
|----|----------------|-------|
| `60`, `70` | Eye Movement Left X, Left Y | Where your avatar's left eye looks, in and out (X) and down and up (Y), as `-1` to `1` of the eye's angle limits. |
| `80`, `90` | Eye Movement Right X, Right Y | The same for the right eye. |
| `100`, `110` | Eye Blinking Left, Right | How far that eye is closed, `0` to `1`. |
| `120` | Viseme Level | Your lip sync loudness, the same value as the `VisemeLoudness` core parameter. |

## Avatar and local player

| ID | Inspector name | Value |
|----|----------------|-------|
| `140` | Time Since Local Avatar Loaded | Seconds since the game last put a body on you: your avatar finishing loading, but also the fallback figure it puts on you at the start of every avatar switch, and your Lookalike when you wear it as a preview. On your own avatar the count starts when that avatar loaded; on a prop or in a world it restarts as soon as you start switching, so a small value doesn't prove your new avatar is ready. |
| `150` | Local World Download Percentage | `0` to `1` while the world you are joining downloads, else `0`. |
| `160` | Local FPS | Your frame rate, from the last frame time. |
| `170` | Local Ping | Your current ping to the instance's game server, `0` while not connected. |
| `180` | Local Player Count | Players in the instance, you included. |
| `190` | Local Time Since First World Join | Seconds since you first joined a world in this session. |
| `200` | Local Time Since World Join | Seconds since you joined the current world. |
| `210` | Local Player Muted | `1` while your microphone is muted, and while text to speech is preparing or playing your message. |
| `220` | Local Player Hud Enabled | `1` while the HUD is shown. |
| `230` | Local Player Nameplates Enabled | `1` while other players' nameplates are shown. |
| `240` | Local Player Height | Your Player Height setting in metres, divided by `1.084`. |
| `250`, `251` | Local Player Left Controller Type, Right Controller Type | A number for the controller in that hand; the component page lists them. |
| `260` | Local Player Full Body Enabled | `1` while full body tracking is active. |
| `265` | Local Player Eye Tracking | `1` while the game has eye tracking data for you. |
| `266` | Local Player Mouth Tracking | `1` while the game has mouth tracking data for you. |
| `400` | Avatar Height | Your avatar's view point (eye) height in metres, scaling included. |
| `401` | Avatar Upright | Your current view height divided by your standing height, `0` to `1`, so it drops as you crouch, go prone or lean. |

## Hands and input

| ID | Inspector name | Value |
|----|----------------|-------|
| `270`, `280` | Trigger Left Value, Trigger Right Value | Trigger pull, `0` to `1`. The left one is always `0` on desktop. |
| `290`, `300` | Grip Left Value, Grip Right Value | Grip pull, `0` to `1`. The left one is always `0` on desktop. |
| `310`, `320` | Gripped Object Left, Gripped Object Right | `1` while that hand holds an object. On desktop the right one follows the one object you hold and the left one stays `0`. |
| `1000` to `1004` | Input Car Steering, Accelerate, Brake, Handbrake, Boost | Your vehicle inputs. |
| `1100`, `1101` | Input Movement X, Y | Your movement input, sideways (X) and forward (Y). |
| `1110`, `1111` | Input Look X, Y | Your raw look input. |
| `1120` | Input Jump | `1` while jump is held. |
| `1150`, `1151` | Input Gesture Left, Right | That hand's gesture, the same value as `GestureLeft` and `GestureRight` (see [Hand Gestures](/avatars/hand-gestures/)). |

## Transform

These read the transform the Parameter Stream component sits on.

| ID | Inspector name | Value |
|----|----------------|-------|
| `500` to `502` | Transform Global Position X, Y, Z | World position. |
| `510` to `512` | Transform Global Rotation X, Y, Z | World euler angles, `0` to `360`. |
| `513` to `515` | Transform Global Scale X, Y, Z | World (lossy) scale. |
| `520` to `522` | Transform Local Position X, Y, Z | Local position. |
| `530` to `532` | Transform Local Rotation X, Y, Z | Local euler angles, `0` to `360`. |
| `533` to `535` | Transform Local Scale X, Y, Z | Local scale. |

## Fluid volumes

On an avatar these read your own player; on a prop they read the [Physics Influencer](/cck/components/physics-influencer) on the stream's GameObject or a parent.

| ID | Inspector name | Value |
|----|----------------|-------|
| `600` | Fluid Volume Submerged | `1` while you are in a fluid up to the shoulders (avatar), or while the prop is in a fluid. |
| `601` | Fluid Volume Depth | How deep you or the prop are in the fluid. |
| `602` | Fluid Volume Time Since Entered | Seconds since entering a fluid. |
| `603` | Fluid Volume Time Since Exit | Seconds since leaving a fluid. |

## Instance and menus

| ID | Inspector name | Value |
|----|----------------|-------|
| `1400` | Current Instance Type | The instance's privacy type as a number; the component page lists them. |
| `1401` | Is Private Instance | `1` in a private instance. |
| `1402` | Is Public Instance | `1` when the instance is not private. |
| `1403` | Is Group Instance | `1` in a group instance. |
| `3000` | Is Any Menu Open | `1` while any game menu is open. |
| `3001` | Is Main Menu Open | `1` while the Main Menu is open. |
| `3002` | Is Quick Menu Open | `1` while the Quick Menu is open. |
| `10000` | ChatBox Is Typing | `1` while your typing indicator shows. |

## Physics, vehicles, combat and navigation

Each of these reads a component on the stream's GameObject or a parent, and stays `0` without it.

| ID | Inspector name | Reads | Value |
|----|----------------|-------|-------|
| `1600` | Rigidbody/Speed | `Rigidbody` | Speed in metres per second. |
| `1601` to `1603` | Rigidbody/Velocity X, Y, Z | `Rigidbody` | World velocity. |
| `1604` to `1606` | Rigidbody/Local Velocity X, Y, Z | `Rigidbody` | Velocity in the rigidbody's local space. |
| `1610` | Rigidbody/Acceleration | `Rigidbody` | Size of the change in velocity per second. |
| `1611` to `1613` | Rigidbody/Acceleration X, Y, Z | `Rigidbody` | World acceleration. |
| `1614` to `1616` | Rigidbody/Local Acceleration X, Y, Z | `Rigidbody` | Acceleration in local space. |
| `1700` | WheelHubController/Current Speed | [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller) | Forward speed. |
| `1701` | WheelHubController/Speed Factor | Wheel hub controller | Speed factor. |
| `1710` | WheelHubController/Is Grounded | Wheel hub controller | `1` while any wheel touches the ground. |
| `1720` | WheelController/Is Grounded | [CVR Wheel Controller](/cck/components/cvr-wheel-controller) | `1` while this wheel touches the ground. |
| `1721` | WheelController/RPM | Wheel controller | This wheel's RPM. |
| `1800` to `1802` | Current Health, Current Armor, Current Shield | The world's [Combat System](/cck/components/combat-system) on an avatar, an [Object Health](/cck/components/object-health) on a prop | The current amount. |
| `1900` | NavMeshAgent/Speed | `NavMeshAgent` | Speed. |
| `1901` | NavMeshAgent/Remaining Distance | `NavMeshAgent` | Distance left on the path. |
| `1902` | NavMeshAgent/Has Path | `NavMeshAgent` | `1` while the agent has a path. |
| `1903` | NavMeshAgent/On OffMeshLink | `NavMeshAgent` | `1` while on an off mesh link. |
| `1904` | NavMeshAgent/OffMeshLink Type | `NavMeshAgent` | The type of the current link, while one is active. |
| `2000` | Leg/Is on ground | [CVR Leg](/cck/components/cvr-leg) | `1` while that foot touches the ground. |

## Owner, seeds and player colours

These work on avatars and props, and stay `0` in a world. The owner is the avatar's wearer or the prop's spawner.

| ID | Inspector name | Value |
|----|----------------|-------|
| `90000` | Seed Owner | A CRC32 of the owner's user ID, the same number on every client. |
| `90001` | Seed Instance | A CRC32 of the prop's instance ID. Props only. |
| `90010` | Is Owner | `1` on props you spawned, `0` on other players' props. On an avatar it is always `1`, because the stream only runs on the wearer's copy. |
| `90100` to `90102` | Owner Primary Color R, G, B | The owner's primary player colour, `0` to `1` per channel. |
| `90103` to `90105` | Owner Secondary Color R, G, B | The owner's secondary colour. |
| `90106` to `90108` | Owner Emission Color R, G, B | The owner's emission colour: their primary colour when they chose to use it as emission, otherwise their secondary colour. |

A CRC32 is a whole number up to about 4.3 billion. A float only holds whole numbers exactly up to about 16.7 million, and half of all CRC32 values don't fit an Int parameter at all, so use the seeds with the `Mod` mode below, which works on the whole number: Seed Owner with `Mod` and a static value of `4` gives every player a stable `0` to `3`. An owner who isn't in the instance reads as the default ChilloutVR colours.

## Application modes

Each entry combines the streamed value with a constant (Static Value) or with the target's current value before writing it.

| ID | Mode | Result |
|----|------|--------|
| `0` | Override | `value` |
| `10` | AddToCurrent | `current + value` |
| `21` | AddToStatic | `static + value` |
| `30` | SubtractFromCurrent | `current - value` |
| `41` | SubtractFromStatic | `static - value` |
| `50` | SubtractWithCurrent | `value - current` |
| `61` | SubtractWithStatic | `value - static` |
| `70` | MultiplyWithCurrent | `value * current` |
| `81` | MultiplyWithStatic | `value * static` |
| `91`, `101`, `111`, `121`, `131` | CompareLessThen, CompareLessThenEquals, CompareEquals, CompareMoreThenEquals, CompareMoreThen | `1` when `value` is less than, at most, equal to, at least or more than `static`, else `0` |
| `141` | Mod | `value % static`, using the absolute value of `static`, treated as at least `0.0001`. For Seed Owner and Seed Instance it is a whole number modulo by the absolute value of `static` cut to a whole number, treated as at least `1`. |
| `151` | Pow | `value` to the power of `static` |

The CCK shows the Static Value field only for the modes whose ID ends in `1`. The four `Current` modes read the target's current value on every update: your avatar's parameter for Avatar Animator (a bool as `1` or `0`), the float value of the named parameter for an `Animator`, the buffer's value for a Variable Buffer, and the synced value for a custom float. Before build 27541677 (2026-12-20), `Animator` targets always read `0` there, and SubtractWithCurrent read `0` on every target.
