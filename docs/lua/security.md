---
title: "Security Guidance for Authors"
description: "Threat model and design rules for ChilloutVR Lua scripts: never trust the client, keep scope small, and never ship secrets."
tags: [lua, security]
---

TL;DR: Every client receives your script as plain text and runs it on hardware the player controls, so a script cannot keep secrets or trust its own state. The runtime stops scripts from escaping the sandbox; it does not stop your design from leaking data.

## Threat model

CVR runs Lua client-side under [MoonSharp](https://moonsharp.org), with access gated by a four-axis policy (see [Context & Permissions](/lua/api/context-and-permissions/)). Every byte of your script reaches every client that loads your content. Every variable lives in memory the player owns, so the player can read it, change it or replace the script. The Lua API has no networking module in the current game build, so there is no script-to-script channel between clients that you could rely on either.

Three rules follow from that:

1. **Never trust the client.** Treat anything a client reports (input, animator parameters, storage contents) as forgeable. See [Rule 0](#rule-0-never-trust-the-client).
2. **Keep the smallest scope possible.** Other scripts can read your globals and call your global functions through `CallGlobalFunction`. Use `local`. See [Rule 1](#rule-1-scope).
3. **Match the gate to the action.** A cosmetic effect needs no validation. Anything that grants something of value needs a source of truth outside the script, which client-side Lua does not have.

## Identity and ownership

Use `Player.UserID`, not `Player.Username`, for allow lists and "owner can do X" checks. Usernames can change and are easier to confuse.

Use the `IsWornByMe` and `IsSpawnedByMe` globals to run owner-only logic on avatars and props. Owner-only APIs (for example `SetFlight`, `Respawn`, `SwitchAvatar` and storage writes) already throw for non-owners. Remember that each client evaluates these checks locally. A modified client can skip them.

## Persistence

`Storage.Public` is a plain JSON file the user can edit. `Storage.Private` is encrypted, but it still lives on the user's machine. Writes are only allowed when the local player owns the content (see [Storage](/lua/api/storage/)). Don't treat either bin as proof of anything: a player can delete, copy or restore their own files.

## What never goes in a script

Never put hard-coded secrets (keys, tokens, passwords) in a script. Anyone who extracts the content bundle can read them. Obfuscated secrets don't work either; [Rule 0](#rule-0-never-trust-the-client) shows why that fails.

Also leave out anything you would be embarrassed by if it leaked, such as debug flags, hidden test modes or comments about other people.

## What does work

Use **hashes** for "did the player type the right code": compare a hash of the input against a stored hash, so the code itself never appears in the script.

Keep inputs **small and fixed**. The fewer shapes of data a function accepts, the easier it is to validate.

Add **rate limits**. Any global function can be called by another script. Cap how often expensive work can run.

## Rule 0. Never trust the client

:::caution
Any sufficiently motivated attacker can modify their client. Always assume people can read and modify client-side scripts.
:::

A common case is a keypad that opens a door.

### The wrong way

Put the code in the script as a constant:

```lua
KEYCODE = "1234"

function Start()
    BoundObjects.Text.text = ""
end

-- Called by each key, for example through Script.CallGlobalFunction("Receive", "7")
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

Obfuscating the constant, for example by building `1234` out of a long chain of arithmetic, looks safer. It isn't. A player who can modify the script only needs to add one line after the obfuscated expression:

```lua
print("KEYCODE=" .. tostring(KEYCODE))
```

The same applies to encryption: the key has to be in the script too.

### Better: compare hashes

Store a cryptographic hash of the code and hash the input before comparing. A pure-Lua hash library (for example one of the hash modules in [plc](https://github.com/philanc/plc/tree/master)) has to be pasted into your script, because `require` only loads the CVR modules.

```lua
-- Blake2b, 64 bytes, hex encoded
KEYCODE_BLAKE2B_HEX = "da77bd2a1d857d88b31de27536b81df7f005027d4f847667df13a0569b6048e0454ce9480827789547cc174060c4f388866ebb0209929b0de414cc9ac571c421"

local function checkCode(input)
    return blake2b_hex(input) == KEYCODE_BLAKE2B_HEX -- blake2b_hex comes from the pasted library
end
```

This hides the code from people reading the script. It does not stop a modified client from skipping the check and opening the door locally, which is why nothing of value should depend on a client-side check alone.

## Rule 1. Scope

Other scripts can call your global functions and read your global variables (see [Lua Behaviour](/lua/api/lua-behaviour/)). Use `local` for anything that should stay inside your script:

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

Give every function and variable the least scope it needs.
