---
title: "Funny Cube"
description: "A prop script that spins its cube on a random axis and moves it to a random nearby spot every 10 seconds."
tags: [lua, example]
---

This prop spins on a random axis and, every 10 seconds, jumps to a random spot near where it started and picks a new axis. It was the scripting team's first test case, and it shows the basic shape of most scripts: set things up in `Start`, then change your own transform a little every frame in `Update`.

## Setup

1. Create a cube and add a `CVR Spawnable` to it, so the cube is the prop's root.
2. Add a `CVR Lua ClientBehaviour` to the same cube. Leave "Run only for Prop's Spawner" on.
3. Create a CVR Lua Script named `funnycube.lua` with the code below and drag it into the Script Asset field.
4. Upload the cube as a prop.

## Code

```lua
-- First use case from the scripting team's notes: a cube that spins on a random
-- axis and jumps to a random spot near its start every 10 seconds.
UnityEngine = require("UnityEngine")

local Time = UnityEngine.Time
local UnityRandom = UnityEngine.Random

local SPIN_DEGREES_PER_SECOND = 90
local AXES = {
    UnityEngine.Vector3(1, 0, 0), UnityEngine.Vector3(0, 1, 0), UnityEngine.Vector3(0, 0, 1),
    UnityEngine.Vector3(-1, 0, 0), UnityEngine.Vector3(0, -1, 0), UnityEngine.Vector3(0, 0, -1),
}

local originalPosition = nil
local rotationAxis = nil
local nextChange = 0.0

function Start()
    math.randomseed(math.floor(Time.realtimeSinceStartup))
    -- Reading a position gives a copy, so this keeps the starting point.
    originalPosition = transform.position
    print("Funny Cube started")
end

function Update()
    if Time.realtimeSinceStartup > nextChange then
        rotationAxis = AXES[math.random(1, #AXES)]
        transform.position = originalPosition + UnityRandom.insideUnitSphere
        nextChange = Time.realtimeSinceStartup + 10.0
    end
    -- Scale by deltaTime so the cube spins at the same speed at any frame rate.
    transform.Rotate(rotationAxis * (SPIN_DEGREES_PER_SECOND * Time.deltaTime))
end
```

## How it works

The component sits on the prop's root, so `transform` is the whole prop, and because it is part of your own content the script may move it. Put the component on a child instead and only that child would move.

`transform.position` is a value: reading it gives you a copy, which is why `originalPosition` keeps the starting point while the cube moves. Vectors support `+` and `*`, so the new position is the start plus a random offset inside a 1 m sphere, and the rotation per frame is the axis times the degrees for this frame.

Everything is `local` except the event functions, which the game has to find, and `UnityEngine`. That keeps other scripts from reading or changing the cube's state.

Older versions of this example called `ForceUpdate()` on the prop's `CVRSpawnable` every frame to make it sync. In the current game build that call does nothing and only remains so old scripts keep loading, so it is left out.

## Test it

Spawn the prop. It starts spinning, jumps every 10 seconds, and the Lua console in the main menu shows `print: Funny Cube started` for `funnycube`.

Only your client runs the script, because "Run only for Prop's Spawner" is on, but everyone sees the cube move: your client moves the prop's root, and the prop's position sync carries each turn and jump to the other players. Ask a friend to watch the prop to check. Keep the toggle on for a script like this. With it off, every player's copy moves the same synced prop with its own random choices, and the copies keep overwriting each other.
