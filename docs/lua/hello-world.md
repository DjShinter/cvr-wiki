---
title: "Hello World for Lua"
description: "Write a first ChilloutVR Lua script that prints \"Hello, world!\" from a prop, and learn the basic terms along the way."
tags: [lua, tutorial]
---

Your first script will be a cube that prints "Hello, world!" when it spawns. You add a `CVRLuaClientBehaviour` to the cube, give it a new CVR Lua Script that calls `print("Hello, world!")` in `Start()`, and upload the cube as a prop. Along the way this page explains the few Lua terms you need.

## The component

The `CVRLuaClientBehaviour` component is what hosts and runs a script.

1. In the Unity Editor, create a cube: *GameObject* > *3D Object* > *Cube*.
2. Select the cube.
3. Press *Add Component* at the bottom of the Inspector, search for `cvrlua` and pick *CVR Lua Client Behaviour*.

## The script

1. Create a folder for your scripts, for example `Lua/Hello World`. You don't need one, but it keeps things tidy.
2. Right-click the folder and pick *Create* > *CVR Lua Script*.
3. Name it `helloworld.lua` and assign it to the component's script field.
4. Open your project folder (the folder above `Assets`) in VSCode, then open `helloworld.lua`. If VSCode is not set up yet, see [Getting Started](/lua/getting-started/).

## What the template contains

```lua
-- Start is called before the first frame update
function Start()

end

-- Update is called once per frame
function Update()

end
```

The template already uses two Lua features, functions and comments.

A *function* starts with the keyword `function` and a name (no spaces, and it can't start with a digit). After the name come zero or more *arguments* in parentheses, then the *statements* to run, and finally `end`. Functions can take arguments of many types, such as *numbers*, *strings* (text) and *tables* (lists or key/value structures), and they can *return* a value.

Two dashes (`--`) start a *comment*. The interpreter ignores comments, so they are only there for people reading the code.

Like a Unity `MonoBehaviour`, a Lua behaviour starts when CVR instantiates your avatar, prop or world object and lives until that object is destroyed. CVR calls `Start()` once when the script starts and then calls `Update()` every frame while the component is active. [Events](/lua/api/events/) lists every function CVR can call.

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

`print` is a built-in function, and in CVR it writes the message to the game log and to the in-game script console.

When the only argument is a string literal, Lua lets you drop the parentheses, so `print "Hello, world!"` is the same call. Shortcuts like this are called *syntax sugar*.

Arguments are *positional*, meaning the first value you pass becomes the function's first parameter, the second becomes the second, and so on.

## Upload

Add a `CVRSpawnable` to the cube and upload it as a prop. When you spawn it in game, "Hello, world!" shows up in your game log and in the script console.
