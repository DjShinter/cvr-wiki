---
title: "OSC and OSCQuery"
description: "Every OSC address ChilloutVR listens on and sends in the current game build: avatar parameters, avatar and profile change, eye height, input, ChatBox and face tracking, plus ports, launch arguments, OSCQuery, log lines and a small example."
tags: [avatars, osc, oscquery, input, chatbox]
source: "ABI_RC.Systems.OSC.OSCServer (Assembly-CSharp.dll)"
---

ChilloutVR runs a small OSC server so programs on your PC can drive your avatar's parameters, switch avatars, move you and type into the ChatBox, while the game reports your avatar's parameter values back to them. You care about this page when you build an avatar for OSC tools (face tracking, heart rate, music visualisers, controller apps) or write such a tool yourself. Face tracking parameter names and the face blob are covered in depth on [OSC Face Tracking](/avatars/osc-face-tracking/).

## Turning OSC on

The switch is Settings > Implementation > OSC > Enable OSC (setting `ImplementationOSCServerEnabled`), and it is on by default. Toggling it starts or stops the server right away, no restart needed. Launching the game with `--safe-mode` turns the setting off and saves it that way, so turn it back on after a safe mode session; the log says `OSC has been disabled in the settings, this happens when starting the game in safe mode.` when that happens.

The same section has Enable Verbose Logging (`ImplementationOSCVerboseLoggingEnabled`, off by default). With it on, the game log shows every message received and sent, every message no part of the server accepted, and the reason a value was rejected. It is the first thing to turn on when a tool seems to do nothing; [Testing your setup](#testing-your-setup) lists the lines to look for.

## Ports, host and launch arguments

The game listens for UDP on every network interface and sends from the same socket, so replies come from the listening port.

| What | Default | Launch argument | Accepted values |
| --- | --- | --- | --- |
| Listening port (the game receives) | `9000` | `--osc-listener-port=<port>` | `1` to `65535` |
| Sending address (the game sends) | `127.0.0.1` | `--osc-sender-ip=<ip or host>` | An IP address, or a host name that is resolved once at launch (the first address wins) |
| Sending port | `9001` | `--osc-sender-port=<port>` | `1` to `65535` |
| OSCQuery service name prefix | `ChilloutVR-GameClient` | `--osc-query-prefix=<name>` | Any non empty text |

An invalid or out of range value is logged and ignored, and the default stays. If port 9000 is already taken by another program, the server fails to start and the log tells you to pick another port with `--osc-listener-port=`. Add launch arguments in Steam under the game's Properties > General > Launch Options, for example `--osc-listener-port=9010 --osc-sender-port=9011`.

## OSCQuery

When the server starts, the game also starts an OSCQuery service. Its name is the prefix plus a dash and six random hex digits, for example `ChilloutVR-GameClient-3FA91C`, and it changes every time the server starts. `--osc-query-prefix=` replaces only the prefix; the random suffix is always added. Changing the prefix helps with OSC apps that look for a specific service name and do not recognise ChilloutVR.

The game advertises two services over mDNS, `_oscjson._tcp` (the HTTP server) and `_osc._udp` (the OSC listening port), both on `127.0.0.1`, so discovery is meant for apps on the same PC. The HTTP port is a free TCP port picked at start and written to the log in the line that starts with `Starting OSCQuery Server on`.

| HTTP request | Returns |
| --- | --- |
| `GET /?HOST_INFO` | `NAME`, `OSC_IP` (`127.0.0.1`), `OSC_PORT` (the listening port), `OSC_TRANSPORT` (`UDP`) and the supported extensions (`ACCESS`, `RANGE`, `TYPE`, `VALUE`) |
| `GET /` | The whole address tree, with `avatar`, `input` and `chatbox` nodes |
| `GET /avatar` and any node below it | That node, for example `/avatar/parameters/<name>` or `/avatar/eyeheight` |
| `GET /input` and `/input/<name>` | The input node or one input |

Each node has `FULL_PATH`, `ACCESS` (`0` none, `1` read only, `2` write only, `3` read and write), `TYPE` (`f`, `i`, `T` or `s`), `VALUE`, and sometimes `DESCRIPTION` and `RANGE`. The avatar node is rebuilt every time you load an avatar, so `VALUE` holds the live parameter values and `ACCESS` is `1` for parameters the game will not let you write. `/avatar/profile/change` lists your current avatar's profile names in its `RANGE`.

The game also browses for other apps that advertise `_oscjson._tcp`. For each one it reads `?HOST_INFO` and the root tree, then sends every outgoing message to that app's `OSC_IP` and `OSC_PORT` in addition to the normal sending address. Messages under `/avatar` only go to an app whose tree has an `avatar` node. When the app leaves mDNS, the game stops sending to it.

Services whose name starts with `ChilloutVR-GameClient` (in any letter case) are skipped, because those are other ChilloutVR clients, for example a second client on the same PC. The game sends them nothing and logs `Ignoring the service <name> because it's another ChilloutVR client`. A client started with a different `--osc-query-prefix=` doesn't match that check and is treated like any other app.

## Value types

| OSC type | Tag | Where the game uses it |
| --- | --- | --- |
| 32 bit float | `f` | Float parameters, axes, eye height |
| 32 bit int | `i` | Int parameters, emote and toggle values |
| Boolean | `T` or `F` | Bool parameters, buttons, ChatBox flags |
| String | `s` | Avatar ID, profile name, ChatBox text, avatar name |
| Blob | `b` | The face tracking blob |
| No argument | | `/avatar/parameters/<name>` with no argument writes `1` |

Bundles are accepted and unpacked into their messages. Address prefixes such as `/avatar/parameters/` and `/input/` match regardless of case. The game applies received messages once per frame, one kind at a time: messages of one kind (float parameter writes, for example) are applied in the order they arrived, but each kind is applied as its own batch, so don't rely on the order between an int and a float write in the same frame. When more than 8192 parameter messages of one type (1024 of one input kind) arrive within a frame, the extra ones are dropped, and only the first 128 floats of a frame are also handed to face tracking.

## Avatar addresses

These only ever affect your own avatar.

### Received

| Address | Arguments | Effect |
| --- | --- | --- |
| `/avatar/parameters/<name>` | one `f`, `i` or `T`/`F`, or none | Writes the parameter `<name>`, see below. |
| `/avatar/change` | `s` avatar ID (a GUID) | Switches you into that avatar and logs `Received OSC command to change avatar to <id>. Changing...`. Ignored for 3 seconds after the last OSC avatar change (the log warns that it is still on cooldown), and ignored if the text is not a GUID. |
| `/avatar/profile/change` | `s` profile name | Loads that Advanced Avatar Settings profile. `default` loads the defaults. An unknown name is ignored, and the log lists the profile names the current avatar has. |
| `/avatar/eyeheight` | `f` metres | Sets your eye height, see [Scaling](#scaling). |

### Sent

| Address | Type | When |
| --- | --- | --- |
| `/avatar/parameters/<name>` | `f`, `i` or `T`/`F`, matching the parameter | Whenever the parameter gets a new value, see below. |
| `/avatar/change` | `s` | When an avatar finishes loading, and when the active eye or mouth tracking module changes. |
| `/avatar/avatarfullfacetracking` | `T`/`F` | Right after every `/avatar/change`. |
| `/avatar/profile/change` | `s` | On avatar load and on every profile change; `default` when no profile is active. |
| `/avatar/eyeheight` | `f` | On avatar load and when your eye height changes. |
| `/avatar/eyeheightmin`, `/avatar/eyeheightmax` | `f` | On avatar load and when you leave a world. They always report `0.2` and `5`, the range of the in game slider, because worlds can't set their own range in the current build. |
| `/avatar/eyeheightscalingallowed` | `T`/`F` | Same as above. Always `true` in the current build. |

### OSCQuery only

`/avatar/name` is a read only string with the current avatar's name. The game never sends it as a message; read it over OSCQuery, which refreshes it when the avatar node is rebuilt. `/avatar/avatarfullfacetracking` is also readable there.

### Parameters

The text after `/avatar/parameters/` is the exact animator parameter name, including any slashes (`/avatar/parameters/v2/JawOpen` targets a parameter named `v2/JawOpen`) and case. The game looks the name up in your avatar's animator. If the avatar does not declare it, the message is dropped without an error, even with verbose logging on. A float is still handed to the face tracking modules in that case, which is how OSC face tracking works on avatars that do not declare every shape (see [OSC Face Tracking](/avatars/osc-face-tracking/)). A message with more than one argument, or a string argument, is rejected.

The value is converted to the parameter's declared type:

| Parameter type | What OSC writes |
| --- | --- |
| Float | The number as is; `T` is `1` and `F` is `0` |
| Int | The number rounded to the nearest whole number |
| Bool | `true` when the value is `0.5` or more |
| Trigger | Fires when the value is `0.5` or more, resets otherwise |

An OSC write goes through the same parameter writer as the Advanced Avatar Settings menu, so the menus update too ([Parameter Setters](/avatars/parameter-setters/) has the details). Whether the change reaches other players depends on the parameter, not on OSC:

| Parameter | OSC write | Other players see it |
| --- | --- | --- |
| Normal name on an avatar with Advanced Avatar Settings enabled, within the sync budget | applied | yes |
| Name starting with `#` | applied | no, local only |
| Trigger | applied | no, triggers never sync |
| Over the sync budget, or the avatar has Advanced Avatar Settings off | applied | no |
| One of the core parameters (`GestureLeft`, `Grounded` and so on) or a parameter an animation curve controls | ignored | |

The table follows [Animator Parameters](/avatars/animator-parameters/) and [AAS Bookkeeping](/avatars/aas-bookkeeping/). Values written over OSC are never saved to a profile on their own; a profile stores whatever the menu entries hold when you save it.

The game reports a declared parameter whenever its value actually changes through the game's own parameter writer: core parameters such as `GestureLeft` or `MovementY`, menu changes, animator drivers, parameter streams, triggers, Lua, and your own OSC writes echoed back. A write that only repeats the last value is not reported, and neither is anything that sets Unity's `Animator` directly. Each parameter is only sent when its value differs from the last one sent, and that memory is cleared when you change avatars, so a fresh avatar reports each value again as it is written.

## Scaling

`/avatar/eyeheight` asks for an eye height in metres. It is ignored when the number is not finite, and otherwise clamped to `0.01` to `10000` metres. That is wider than the `0.2` to `5` metres the in game slider allows, which is what `/avatar/eyeheightmin` and `/avatar/eyeheightmax` report. Worlds can't narrow either range in the current build (see [Range](/avatars/scaling-and-culling/#range)). [Scaling and Culling](/avatars/scaling-and-culling/) explains how the height turns into the avatar's scale.

## Face tracking

`/tracking/face/v1` takes one blob argument of exactly 102 bytes, one byte per Unified Expressions shape; anything else is ignored, and only the newest blob in each frame is used. The OSC eye and mouth tracking modules read it. Face tracking floats can also arrive through `/avatar/parameters/`.

The game sends `/avatar/avatarfullfacetracking` as `true` when the current avatar has a [CVR Face Tracking](/cck/components/cvr-face-tracking) component, none of its synced parameters is named with a `v2/` prefix (or contains `/v2/`), and an OSC eye or mouth tracking module is running. A sender can read that flag to choose between the blob and individual parameters. The byte order of the blob, the parameter names and the extra `v2/` entries OSCQuery lists are on [OSC Face Tracking](/avatars/osc-face-tracking/).

## Input addresses

`/input/<name>` feeds an input source that works alongside your keyboard and controllers. Names match regardless of case. Every value is held until you send a new one, so a button stays pressed until you send `F` or `0`.

### Axes

An axis takes a float, an int or a numeric string, clamped to `-1` to `1`.

| Name | Effect |
| --- | --- |
| `Horizontal` | Move left (negative) and right (positive). |
| `Vertical` | Move back (negative) and forward (positive). Also feeds the accelerate and brake inputs. |
| `LookHorizontal` | Turn left and right. Desktop mode only. |
| `LookVertical` | Look down and up. Desktop mode only. Scaled by your mouse sensitivity. |
| `MoveHoldFB` | Scroll value, used to push and pull held objects. |
| `GripLeftValue`, `GripRightValue` | Analog grip, clamped again to `0` to `1`. |

### Buttons

A button takes `T`/`F`, an int `0` or `1`, a float `0` or `1`, or the strings `0`, `1`, `true` or `false`. Anything else is rejected. Most buttons act on the press (the change from off to on).

| Name | Effect |
| --- | --- |
| `MoveForward`, `MoveBackward`, `MoveLeft`, `MoveRight` | Move while held, added to the axes. |
| `LookLeft`, `LookRight`, `ComfortLeft`, `ComfortRight` | Turn while held. Desktop mode only. |
| `Jump` | Jump while held; also flies up in flight mode. |
| `Run` | Sprint while held. |
| `Crouch`, `Prone` | Toggle crouch or prone on press. `Crouch` also flies down while held. |
| `UseLeft`, `UseRight` | Interact (trigger) with that hand. |
| `GrabLeft`, `GrabRight` | Grip with that hand. `GrabLeft` only works in VR. |
| `DropLeft`, `DropRight` | Force drop the held pickup. In desktop mode both drop the one held object. |
| `QuickMenuToggleLeft` | Open or close the quick menu. |
| `QuickMenuToggleRight` | Open or close the main menu. |
| `Voice` | Acts as the voice key: the press and the held state are both passed on, so it works with push to talk and with toggle. |
| `IndependentHeadTurn` | Independent head turn while held; press twice quickly to toggle it. |
| `Zoom` | Zoom while held. |
| `Reload` | Reloads the menus and HUD. |
| `ToggleNameplates`, `ToggleHUD` | Toggle nameplates or the HUD. |
| `SwitchMode` | Accepted, but nothing in the current game build acts on it. |
| `ToggleFlightMode` | Toggle flight. |
| `Respawn` | Respawn. |
| `ToggleCamera` | Toggle the portable camera. |
| `ToggleSeated` | Toggle seated play. |
| `PanicButton` | Hide every other player's avatar and remove all props. You may need to rejoin to get them back. |
| `QuitGame` | Quit the game. |

### Values

A value takes a float, an int or a numeric string, and is applied only when it differs from the previous value you sent.

| Name | OSCQuery type | Effect |
| --- | --- | --- |
| `Emote` | `i` | Plays that emote number (starts at `-1`, so the first `0` also counts as a change). |
| `Toggle` | `i` | Sets the toggle state. |
| `GestureLeft`, `GestureRight` | `f` | Sets that hand's gesture value, on the scale described in [Hand Gestures](/avatars/hand-gestures/). |

All 44 input names are listed under `/input` in OSCQuery as write only nodes.

## ChatBox

The ChatBox has two addresses. Both need the ChatBox enabled and Settings > Audio & Comms > ChatBox > Enable OSC Msgs (`ChatBoxOSCMessagesEnabled`, on by default) turned on. Players who turn that setting off do not see OSC messages from others either, unless they set a per user override.

| Address | Arguments | Effect |
| --- | --- | --- |
| `/chatbox/input` | `s` message, `T`/`F` send now, then optional `T`/`F` sound notification (default off), `T`/`F` show in the ChatBox bubble (default on), `T`/`F` show in the history window (default off) | With send now false, opens your keyboard with the text filled in. With send now true, sends the message straight away. |
| `/chatbox/typing` | `T`/`F` typing, then optional `T`/`F` sound notification (default off) | Shows or hides the typing indicator above you. |

The flags must be real booleans; ints are rejected. A ChatBox message with the wrong number or type of arguments logs a warning that starts with `Attempted to send a ChatBox Msg`, `Attempted to set the ChatBox isTyping` or `Attempted to set ChatBox typing notify value` and names the bad argument, even with verbose logging off. Messages sent this way follow the normal ChatBox limits: at most 256 characters, at most 1300 bytes once encoded (a non ASCII character costs up to 4 bytes), and at most 4 messages in any 10 seconds (extra ones are dropped silently). Control characters other than line breaks and tabs are stripped, and other players see OSC messages in a teal bubble.

## A minimal tool

This Python sketch uses the `python-osc` package. It sets a float and a bool parameter on your avatar and sends a ChatBox message; `HairColor-r` and `HatOn` stand for parameters your avatar declares.

```python
from pythonosc.udp_client import SimpleUDPClient

client = SimpleUDPClient("127.0.0.1", 9000)
client.send_message("/avatar/parameters/HairColor-r", 0.5)
client.send_message("/avatar/parameters/HatOn", True)
client.send_message("/chatbox/input", ["Hello from my tool", True])
```

To read what the game reports back, listen on the sending port:

```python
from pythonosc.dispatcher import Dispatcher
from pythonosc.osc_server import BlockingOSCUDPServer

dispatcher = Dispatcher()
dispatcher.map("/avatar/parameters/*", lambda address, *args: print(address, args))
BlockingOSCUDPServer(("127.0.0.1", 9001), dispatcher).serve_forever()
```

## Testing your setup

Open the game log ([Game Logs](/logs/) says where it is) and look for these lines.

| Log line | Meaning |
| --- | --- |
| `Stating OSC Server. Listener Port: 9000, Sender IP: 127.0.0.1, Sender Port: 9001, OSCQuery Service Name: ...` (sic) | The server is starting with these ports and this service name. |
| `OSC Server started successfully` | It is listening. |
| `The port 9000 is already in use, we can't start the OSC Server Listener` | Another program holds the port; close it or use `--osc-listener-port=`. |
| `Found OSC Client for the service <name> :) HttpServer: ..., OSCServer: ...` | OSCQuery found an app, which now receives your outgoing messages. |
| `Ignoring the service <name> because it's another ChilloutVR client` | OSCQuery found another ChilloutVR client and sends it nothing. |
| `[Receiving] Found handler and Queued action for <address> with the arguments: ...` | Verbose only. The message was accepted. |
| `[Receiving] Failed to find a valid handler for <address> ...` | Verbose only. Wrong address, or wrong number or type of arguments. |
| `[Sending] Sending OSC message to <address> with the arguments: ...` | Verbose only. The game reported a value. |

A parameter write that the game accepted but your avatar does not declare still shows the `[Receiving] Found handler` line, and nothing happens after it. If an accepted write to a declared parameter is not followed by a `[Sending]` line for the same parameter, the parameter is read only (a core parameter or curve controlled) or the value did not change. To check what other players see, watch your avatar from a second client. A second client on the same PC needs its own `--osc-listener-port=`, because the first one holds 9000, and with the default service name prefix it doesn't receive the first client's OSC messages through OSCQuery.
