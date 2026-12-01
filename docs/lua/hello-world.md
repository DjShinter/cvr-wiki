---
title: "Hello World for Lua"
description: "Write a first ChilloutVR Lua script that prints \"Hello, world!\" from a prop, and learn the basic terms along the way."
tags: [lua, tutorial]
---

TL;DR: Add a `CVRLuaClientBehaviour` to a cube, give it a new CVR Lua Script that calls `print("Hello, world!")` in `Start()`, and upload the cube as a prop.

## The component

The `CVRLuaClientBehaviour` component hosts and runs a script.

1. In the Unity Editor, create a cube: *GameObject* > *3D Object* > *Cube*.
2. Select the cube.
3. Press *Add Component* at the bottom of the Inspector, search for `cvrlua` and pick *CVR Lua Client Behaviour*.

## The script

1. Create a folder for your scripts, for example `Lua/Hello World`. The folder is optional but keeps things tidy.
2. Right-click the folder and pick *Create* > *CVR Lua Script*.
3. Name it `helloworld.lua` and assign it to the component's script field.
4. Open your project folder (the folder above `Assets`) in VSCode, then open `helloworld.lua`. See [Getting Started](/lua/getting-started/) if VSCode is not set up yet.

## What the template contains

```lua
-- Start is called before the first frame update
function Start()

end

-- Update is called once per frame
function Update()

end
```

This shows two Lua features: functions and comments.

A *function* starts with the keyword `function`, then a name (no spaces, can't start with a digit), then zero or more *arguments* in parentheses, then the *statements* to run, and finally `end`. Functions can take arguments of many types, such as *numbers*, *strings* (text) and *tables* (lists or key/value structures), and can *return* a value.

Two dashes (`--`) start a *comment*. The interpreter ignores comments; they are notes for people reading the code.

A Lua behaviour starts when CVR instantiates your avatar, prop or world object and lives until that object is destroyed, like a Unity `MonoBehaviour`. CVR calls `Start()` once when the script starts, then calls `Update()` every frame while the component is active. See [Events](/lua/api/events/) for every function CVR can call.

## Print the message

Add a `print` call inside `Start()`:

```lua
-- Start is called before the first frame update
function Start()
    print("Hello, world!")
end

-- Update is called once per frame
function Update()

end
```

`print` is a built-in function. In CVR it writes the message to the game log and to the in-game script console.

Lua lets you drop the parentheses when the only argument is a string literal, so `print "Hello, world!"` is the same call. This shortcut is *syntax sugar*.

Arguments are *positional*: the first value you pass becomes the function's first parameter, and so on.

## Upload

Add a `CVRSpawnable` to the cube and upload it as a prop. When you spawn it in game, "Hello, world!" appears in your game log and script console.
