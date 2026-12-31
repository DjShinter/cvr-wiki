---
title: "Lua Behaviour"
description: "Members of the Script global (CVRLuaClientBehaviour): identity, stopping a script, and reading or calling another script's globals."
tags: [lua, api]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
---

The `Script` global is the running `CVR Lua ClientBehaviour` component itself. Through it you can stop your script (`Crash`, `Destroy`), find out where it runs (`GetPath`, `GetOwnerID`, `GetObjectID`), and read or call the globals of another script you have a reference to. That last part is how scripts talk to each other, since Lua has no messaging of its own.

## Getting a behaviour

`Script` is your own behaviour. To reach another script, bind its `CVR Lua ClientBehaviour` component in [Bound Objects](./globals#bound-objects) (use the C button to pick the component rather than the GameObject), or look it up with `GetComponent("ABI.CCK.Components.CVRLuaClientBehaviour")` on a GameObject. Both give you the same members.

Besides the members below, a behaviour has the usual component members: `gameObject`, `transform`, `name`, `tag`, `enabled` (you can only set it on behaviours inside your own content), `isActiveAndEnabled`, `CompareTag` and the `GetComponent` family.

## Properties

| Name | Description |
| --- | --- |
| `Hash : string` | SHA-512 hash of the script text, Base64 encoded. |
| `HashBytes : byte[]` | The same hash as bytes. |
| `TypeLabel : string` | `"Client Lua"`. |
| `ScriptName : string` | Name of the script asset, the name the Lua console shows. |
| `PathArray : string[]` | Names of the GameObjects from just below the top-level object of the scene down to the behaviour's GameObject; the top-level object itself is left out. A prop's path starts with the prop's root object (the one with `CVR Spawnable`). An avatar's path starts with the game's own objects above the avatar root (`[PlayerAvatar]` on remote players), then the avatar root. It is only the GameObject's own name when the behaviour sits on a top-level object. |
| `IsScriptInitialized : bool` | Whether the script finished loading. |
| `Globals : Table` | The script's global table. |

## Methods

| Method | Description |
| --- | --- |
| `Crash(string message) : void` | Logs `message` as an error and stops the script: the component is disabled and no event is called on it again. The component stays on the GameObject. Players see no message; the error is in the log and the Lua console. |
| `Destroy(string message) : void` | Same as `Crash`, then removes the component. |
| `GetPath() : string` | `/` followed by `PathArray` joined with `/`. |
| `GetOwnerID() : string` | User ID of the avatar's wearer or the prop's spawner. `"SYSTEM"` for worlds. |
| `GetObjectID() : string` | Asset ID of the avatar, prop or world the script belongs to. |
| `CallGlobalFunction(string name, ...) : value` | Calls the global function `name` on that script with any number of arguments and returns its result. See below. |
| `GetGlobalBoolean(string name) : bool?` | The global's value as a boolean, or `nil` if the script is not running. |
| `GetGlobalNumber(string name) : number?` | The global's value as a number, or `nil` if the script is not running. |
| `GetGlobalString(string name) : string?` | The global's value as a string, or `nil` if the script is not running. |
| `GetGlobalTable(string name) : table?` | The global's table, read only, or `nil` if the script is not running. |

`Crash` and `Destroy` are useful when a script finds it can't do its job, for example because a Bound Object is missing or it runs on the wrong content type. Without a message, `Crash` logs `The Lua Script called the Crash(msg) function.` and `Destroy` logs `The Lua Script called the $Destroy`. A stopped script stays stopped until the content loads again.

## Calling another script

`CallGlobalFunction` runs the function on the other script right away and returns what it returns. Both scripts run on the same client; nothing is sent to other players. A few rules apply:

| Situation | What happens |
| --- | --- |
| The other script has no global function with that name | Nothing runs and you get `nil`. |
| The other script has stopped | Nothing runs and you get `nil`. |
| The function raises an error or runs longer than 1 second | The other script stops, exactly as if one of its events had failed. Your script keeps running and gets `nil`. |
| `name` is one of the other script's event functions (`Start`, `Update`, `OnTriggerEnter` and so on) | The call is refused and the other script stops with `... is a Game Event function, and can't be manually called!` |

Only globals are reachable this way. Another script can't call or read functions and variables declared `local`, and that is the main tool you have for keeping a script's internals private. Any script that gets a reference to your behaviour, including scripts on other avatars, props or the world, can call your global functions, read your globals through `Globals`, stop your script with `Crash` and remove the component with `Destroy`. None of these calls are limited to the caller's own content, so check the arguments you receive and keep state you don't want read in `local` variables (see [Security](../security#rule-1-scope)).

## Example

```lua
-- Caller: OtherScript is a CVRLuaClientBehaviour bound in BoundObjects
function OnMouseDown()
    local other = BoundObjects.OtherScript
    if not IsValid(other) then return end
    other.CallGlobalFunction("OnClicked", Script.Hash)
end
```

```lua
-- Receiver
function OnClicked(senderHash)
    print("Clicked by script " .. senderHash)
end
```

The [Sending Custom Events to a Script](../examples/sending-events-to-a-script) example sets this up step by step.
