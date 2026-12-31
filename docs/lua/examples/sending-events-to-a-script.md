---
title: "Sending Custom Events to a Script"
description: "Call a global function on another Lua script with CallGlobalFunction and use its return value."
tags: [lua, example]
---

One script can call a function on another by binding the other script's `CVR Lua ClientBehaviour` in its Bound Objects and calling `CallGlobalFunction("Name", ...)` on it. This is how you split a bigger build into small scripts, for example several buttons that report to one controller. The receiving script only needs a global function with that name, defined at the top level of the script like `RECEIVE_Touch` below. The game notes the script's global functions once, right after the script first runs, so a function you create later (for example inside `Start`) is never called and the sender gets `nil`.

Here a trigger zone reports every collider that enters it to a counter script, and the counter returns how many it has seen. Both scripts must be in the same content (avatar, prop or world), and it is easiest to try in a world.

## Setup

1. Create a GameObject named `Counter`, add a `CVR Lua ClientBehaviour` and give it the receiving script below.
2. Create a GameObject named `Zone` with a `BoxCollider` that has Is Trigger on, add a `CVR Lua ClientBehaviour` and give it the sending script below.
3. On `Zone`'s component, add a Bound Object named `OtherScript`, drag `Counter` in and use the C button to pick its `CVRLuaClientBehaviour` component.

## Receiving script

```lua
local touches = 0

-- Global, so other scripts can call it. Everything else stays local.
function RECEIVE_Touch(whoName)
    touches = touches + 1
    print("Touched by " .. whoName .. ", " .. touches .. " times in total")
    return touches
end
```

## Sending script

```lua
-- Load the Unity types that the trigger event passes in.
UnityEngine = require("UnityEngine")

-- Called by Unity when a collider enters this trigger
function OnTriggerEnter(other)
    local counter = BoundObjects.OtherScript
    if not IsValid(counter) then return end

    local total = counter.CallGlobalFunction("RECEIVE_Touch", other.gameObject.name)
    print("The counter has seen " .. tostring(total) .. " touches")
end
```

## How it works

`CallGlobalFunction` runs the receiver's function right away and returns its result, so `total` holds the receiver's count. Only global functions can be called this way: `touches` is `local`, so the sender can't read or change it, and that is how you keep a script's state private.

The call fails quietly when it can't run: you get `nil` if the receiver has no such function or has stopped. If the receiver's function raises an error, the receiver stops, and the sender gets `nil` and carries on. The time the receiver takes also counts toward the sender's own one second limit, so a receiver that runs past one second stops first, and the sender stops as soon as it runs its next line. You can't call event function names such as `Update` or `OnTriggerEnter` this way. If the receiver defines that function, the call stops the receiver and logs, for example, `Update is a Game Event function, and can't be manually called!`; if it doesn't, you just get `nil`.

Both scripts run on the same client, and nothing is sent to other players. The other members you can use on a behaviour reference are listed in [Lua Behaviour](../api/lua-behaviour).

## Test it

Walk into the zone. The Lua console in the main menu shows the counter's message under the receiving script's name and the total under the sending script's name, both going up with every collider that enters.
