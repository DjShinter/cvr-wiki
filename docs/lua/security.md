---
title: "Security Guidance for Authors"
description: "Threat model and design rules for ChilloutVR Lua scripts: never trust the client, keep scope small, and never ship secrets."
tags: [lua, security]
---

Every client receives your script as plain text and runs it on hardware the player controls. That means a script cannot keep secrets and cannot trust its own state. The game keeps scripts away from files and the network and blocks most changes to other people's content: a script can't set properties on objects outside its own content, and most methods that change things have the same limit. A few still work on other content, such as playing an `AudioSource`, pushing a `Rigidbody`, changing a material through `renderer.material`, and calling or stopping another script (see [Rule 1](#rule-1-scope)). Nothing stops your own design from leaking data or trusting a value it shouldn't.

## Threat model

Your script ships inside your avatar, prop or world, so every byte of it reaches every client that loads your content, whether or not that client runs it. Every variable lives in memory the player owns, so the player can read it, change it or replace the script outright. The current game build has no Lua networking, so there is no channel between clients you could use to check one client against another.

Three rules follow from that. Never trust the client: treat anything a client reports (input, animator parameters, storage contents) as forgeable, as [Rule 0](#rule-0-never-trust-the-client) shows. Keep the smallest scope possible: other scripts can read your globals and call your global functions, so use `local` (see [Rule 1](#rule-1-scope)). Match the gate to the action: a cosmetic effect needs no validation, but anything that grants something of value needs a source of truth outside the script, and client-side Lua does not have one.

## Identity and ownership

For allow lists and "owner can do X" checks, use `Player.UserID` rather than `Player.Username`. Usernames can change and are easier to confuse.

To run owner-only logic on avatars and props, keep the component's run toggle on, so only the wearer or spawner runs the script at all, or check the `IsWornByMe` and `IsSpawnedByMe` globals when the toggle is off. Owner-only calls such as `SetFlight`, `Respawn`, `SwitchAvatar` and storage writes already raise an error for anyone else (see [Context & Permissions](/lua/api/context-and-permissions/)). Keep in mind that each client evaluates these checks locally, and a modified client can skip them.

## Persistence

`Storage.Public` is a plain JSON file the user can edit. `Storage.Private` is encrypted, but it still lives on the user's computer. Writes are only allowed when the local player owns the content (see [Storage](/lua/api/storage/)). Don't treat either bin as proof of anything, because a player can delete, copy or restore their own files.

## What never goes in a script

Hard-coded secrets (keys, tokens, passwords) never belong in a script, since anyone who extracts the content bundle can read them. Obfuscating them doesn't help either, and [Rule 0](#rule-0-never-trust-the-client) shows why.

Also leave out anything you would be embarrassed by if it leaked, such as debug flags, hidden test modes or comments about other people.

## What does work

For "did the player type the right code" checks, use hashes. Compare a hash of the input against a stored hash, and the code itself never appears in the script.

Keep inputs small and fixed. The fewer shapes of data a function accepts, the easier it is to validate.

Add rate limits as well. Any global function can be called by another script, so cap how often expensive work can run. Each call into your script also has a 1 second limit, and running past it stops the script, so a function that loops over caller-supplied input can be used to stop your script.

## Rule 0. Never trust the client

:::caution
Any sufficiently motivated attacker can modify their client. Always assume people can read and modify client-side scripts.
:::

A keypad that opens a door is the classic case.

### The wrong way

The naive version puts the code in the script as a constant:

```lua
KEYCODE = "1234"

function Start()
    BoundObjects.Text.text = ""
end

-- Called by each key's script, for example BoundObjects.Keypad.CallGlobalFunction("Receive", "7")
function Receive(key)
    local t = BoundObjects.Text
    if key == "C" then
        t.text = ""
        BoundObjects.DoorHandle.enabled = false
        return
    end
    if key == "E" and t.text == KEYCODE then
        BoundObjects.DoorHandle.enabled = true
        t.text = ""
        return
    end
    t.text = t.text .. key
end
```

Anyone who extracts the content can read `KEYCODE`.

### Slightly less wrong

Obfuscating the constant, for example by building `1234` out of a long chain of arithmetic, looks safer but isn't. A player who can modify the script only needs to add one line after the obfuscated expression:

```lua
print("KEYCODE=" .. tostring(KEYCODE))
```

Encryption has the same problem, because the key has to be in the script too.

### Better: compare hashes

Store a cryptographic hash of the code and hash the input before comparing. Since `require` only loads the game's modules, you have to paste a pure-Lua hash implementation into your script. Pick one written for Lua 5.2 that uses the `bit32` library, because the interpreter doesn't support the bitwise operators of Lua 5.3.

```lua
-- Blake2b, 64 bytes, hex encoded
KEYCODE_BLAKE2B_HEX = "da77bd2a1d857d88b31de27536b81df7f005027d4f847667df13a0569b6048e0454ce9480827789547cc174060c4f388866ebb0209929b0de414cc9ac571c421"

local function checkCode(input)
    return blake2b_hex(input) == KEYCODE_BLAKE2B_HEX -- blake2b_hex comes from the pasted library
end
```

This hides the code from people reading the script. It does not stop a modified client from skipping the check and opening the door locally, which is why nothing of value should depend on a client-side check alone.

## Rule 1. Scope

Any script that gets a reference to your `CVR Lua ClientBehaviour` can call your global functions, read your global variables, get your global table itself through `Globals`, and stop your script for good with `Crash` or `Destroy` (see [Lua Behaviour](/lua/api/lua-behaviour/)). None of these check whose content the caller is in, so that includes scripts on other people's avatars, props and worlds, because component lookups work on any object a script can reach. Anything that should stay inside your script needs `local`:

```lua
-- Any script that has a reference to this behaviour can call this:
function IncrementMoney(amount)
    money = money + amount
end

-- Only code in this file can call this:
local function SaferIncrementMoney(amount)
    money = money + amount
end
```

As a habit, give every function and variable the least scope it needs, and check the type and range of every argument a global function receives. Because another script can stop yours, design so that a stopped script leaves things in a safe state, for example a door that stays closed.
