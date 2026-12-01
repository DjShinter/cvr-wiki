---
title: "Lua Behaviour"
description: "Members of the Script global (CVRLuaClientBehaviour): identity, crash and destroy, and reading or calling another script's globals."
tags: [lua, api]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
---

The `Script` global is the running `CVRLuaClientBehaviour` itself. Through it you can stop the script (`Crash`, `Destroy`), find out where it runs (`GetPath`, `GetOwnerID`, `GetObjectID`), and read or call the globals of any other script you have a reference to.

## Getting a behaviour

`Script` is your own behaviour. To reach another script, either bind its `CVRLuaClientBehaviour` component in `BoundObjects` or look it up with `GetComponent("ABI.CCK.Components.CVRLuaClientBehaviour")` on a GameObject you can access. Both give you the same members.

On top of those, the behaviour has the usual component members: `gameObject`, `transform`, `name`, `tag`, `enabled` (writable only for behaviours inside your own content), `isActiveAndEnabled`, `CompareTag` and the `GetComponent*` family.

## Properties

| Name | Description |
| --- | --- |
| `Hash : string` | SHA-512 hash of the script text, Base64 encoded. |
| `HashBytes : byte[]` | The same hash as bytes. |
| `TypeLabel : string` | `"Client Lua"`. |
| `ScriptName : string` | Name of the script asset. |
| `PathArray : string[]` | Path segments of the behaviour in the hierarchy. |
| `IsScriptInitialized : bool` | Whether the script finished initializing. |
| `Globals : Table` | The script's global table. |

## Methods

| Method | Description |
| --- | --- |
| `Crash(string message) : void` | Logs `message` as an error, shows an error popup, disables the component and drops the interpreter. The component stays on the GameObject. |
| `Destroy(string message) : void` | Same as `Crash`, then destroys the component. |
| `GetPath() : string` | `/` followed by `PathArray` joined with `/`. |
| `GetOwnerID() : string` | User ID of the avatar wearer or prop spawner. `"SYSTEM"` for worlds. |
| `GetObjectID() : string` | Asset ID of the avatar, prop or world the script belongs to. |
| `CallGlobalFunction(string name, ...) : value` | Calls the global function `name` with any number of arguments and returns its result. Event function names (`Start`, `Update`, `OnTriggerEnter` and so on) are refused with an error. |
| `GetGlobalBoolean(string name) : bool?` | The global's value as a boolean, or `nil` if the script is not running. |
| `GetGlobalNumber(string name) : number?` | The global's value as a number. |
| `GetGlobalString(string name) : string?` | The global's value as a string. |
| `GetGlobalTable(string name) : table?` | The global's table, read-only. |

Only globals are reachable this way. Another script cannot call or read functions and variables declared `local`, and that is the main tool you have for keeping a script's internals private (see [Security](../security#rule-1-scope)).

## Example

```lua
-- Caller: OtherScript is a CVRLuaClientBehaviour bound in BoundObjects
function OnMouseDown()
    BoundObjects.OtherScript.CallGlobalFunction("OnClicked", Script.Hash)
end
```

```lua
-- Receiver
function OnClicked(senderHash)
    print("Clicked by script " .. senderHash)
end
```
