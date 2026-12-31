---
title: "Hello World for Lua"
description: "Write a first ChilloutVR Lua script that prints \"Hello, world!\" from a prop, upload it, and find the output in game, learning the basic terms along the way."
tags: [lua, tutorial]
---

Your first script will be a cube prop that prints "Hello, world!" when it spawns. You add a `CVR Lua ClientBehaviour` to the cube, give it a new CVR Lua Script that calls `print("Hello, world!")` in `Start()`, upload the cube as a prop, and read the message in game. Along the way this page explains the few Lua terms you need.

## Set up the cube

1. In the Unity Editor, create a cube: *GameObject* > *3D Object* > *Cube*.
2. Select the cube, press *Add Component* and add *CVR Spawnable*. This makes the cube a prop.
3. Press *Add Component* again, search for `Lua` and pick *CVR Lua ClientBehaviour* (under *ChilloutVR*). This component hosts and runs a script.

The component shows two sections. Lua Script holds the toggle "Run only for Prop's Spawner", which is on by default and means only the player who spawned the prop runs the script, the Script Asset field and a preview of the script's text. Bound Objects is where you would list other objects the script needs; this script needs none.

## Create the script

1. Create a folder for your scripts, for example `Lua/Hello World`. You don't need one, but it keeps things tidy.
2. Right-click the folder and pick *Create* > *CVR Lua Script*.
3. Name it `helloworld.lua` and drag it into the component's Script Asset field.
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

`Start` and `Update` are *events*: functions with special names that the game calls for you. Like a Unity `MonoBehaviour`, the script starts when the game loads your avatar, prop or world object and lives until that object is destroyed. The game calls `Start()` once when the script starts and then `Update()` every frame while the component is enabled. [Events](/lua/api/events/) lists every function the game can call.

## Print the message

Add a `print` call inside `Start()`, and delete the empty `Update()` since this script doesn't need it:

```lua
-- Start is called before the first frame update
function Start()
    print("Hello, world!")
end
```

`print` is a built-in function. In ChilloutVR it writes the message to the script's log, which you can read in game.

When the only argument is a string literal, Lua lets you drop the parentheses, so `print "Hello, world!"` is the same call. Shortcuts like this are called *syntax sugar*.

Arguments are *positional*, meaning the first value you pass becomes the function's first parameter, the second becomes the second, and so on.

Save the file and switch back to Unity. The component's script preview now shows the new line, which tells you Unity has picked up the change.

## Upload and test

1. Make sure your game is on the public-scripting or public-nightly Steam branch; the default branch doesn't run scripts.
2. Upload the cube as a prop with the CCK.
3. In game, spawn the prop.
4. Open the main menu and look at the Lua console. It lists running scripts by their script asset name, so pick `helloworld`; its log shows `print: Hello, world!`.

The same line is in the game's `Player.log`, behind a `[Lua]` prefix with the cube's path and name:

```text
[Lua] /<path of the object>:Client Lua[<object name>]: print: Hello, world!
```

[Game Logs](/logs/) tells you where `Player.log` is.

Because "Run only for Prop's Spawner" is on, only your copy of the game runs the script. A friend who sees your cube doesn't run it and gets nothing in their log. Turn the toggle off and every player whose content filter allows scripts on your props runs their own copy and prints their own message. By default that means only your friends, because the Scripts filter for props blocks scripts on props from players who aren't friends.

## If nothing shows up

Check that the component's Script Asset field is set and the preview shows your code, and that you are on a scripting branch. Then look in the Lua console for an entry starting with `Syntax Error:` (in `Player.log` the same text comes after the `[Lua] ...:` prefix), which means the script didn't parse and nothing in it ran. An entry starting with `Script Runtime Exception (Deferred):` means the script parsed but an event such as `Start` hit an error, for example a call to a misspelled function like `prnt`. The message gives the script's path and the line, and the script stays stopped until you spawn the prop again. Scripts on your own props pass the content filter unless you set the Scripts filter for props to block everyone.
