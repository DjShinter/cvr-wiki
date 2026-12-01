---
title: "Security Guidance for Authors"
description: "Threat model and design rules for ChilloutVR Lua scripts: never trust the client, keep scope small, and never ship secrets."
tags: [lua, security]
---

Every client receives your script as plain text and runs it on hardware the player controls. That means a script cannot keep secrets and cannot trust its own state. The runtime stops scripts from escaping the sandbox, but it cannot stop your own design from leaking data.

## Threat model

CVR runs Lua on the client under [MoonSharp](https://moonsharp.org), with access gated by the four-axis policy described in [Context & Permissions](/lua/api/context-and-permissions/). Every byte of your script reaches every client that loads your content, and every variable lives in memory the player owns, so the player can read it, change it or replace the script outright. The current game build also has no Lua networking module, which means there is no script-to-script channel between clients you could fall back on.

A few rules follow from that.

1. Never trust the client. Treat anything a client reports (input, animator parameters, storage contents) as forgeable. [Rule 0](#rule-0-never-trust-the-client) walks through an example.
2. Keep the smallest scope possible. Other scripts can read your globals and call your global functions through `CallGlobalFunction`, so use `local`. See [Rule 1](#rule-1-scope).
3. Match the gate to the action. A cosmetic effect needs no validation, but anything that grants something of value needs a source of truth outside the script, and client-side Lua does not have one.

## Identity and ownership

For allow lists and "owner can do X" checks, use `Player.UserID` rather than `Player.Username`. Usernames can change and are easier to confuse.

To run owner-only logic on avatars and props, check the `IsWornByMe` and `IsSpawnedByMe` globals. Owner-only APIs such as `SetFlight`, `Respawn`, `SwitchAvatar` and storage writes already throw for non-owners. Keep in mind that each client evaluates these checks locally, and a modified client can skip them.

## Persistence

`Storage.Public` is a plain JSON file the user can edit. `Storage.Private` is encrypted, but it still lives on the user's machine. Writes are only allowed when the local player owns the content (see [Storage](/lua/api/storage/)). Don't treat either bin as proof of anything, because a player can delete, copy or restore their own files.

## What never goes in a script

Hard-coded secrets (keys, tokens, passwords) never belong in a script, since anyone who extracts the content bundle can read them. Obfuscating them doesn't help either, and [Rule 0](#rule-0-never-trust-the-client) shows why.

Also leave out anything you would be embarrassed by if it leaked, such as debug flags, hidden test modes or comments about other people.

## What does work

For "did the player type the right code" checks, use hashes. Compare a hash of the input against a stored hash, and the code itself never appears in the script.

Keep inputs small and fixed. The fewer shapes of data a function accepts, the easier it is to validate.

Add rate limits as well. Any global function can be called by another script, so cap how often expensive work can run.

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

Obfuscating the constant, for example by building `1234` out of a long chain of arithmetic, looks safer but isn't. A player who can modify the script only needs to add one line after the obfuscated expression:

```lua
print("KEYCODE=" .. tostring(KEYCODE))
```

Encryption has the same problem, because the key has to be in the script too.

### Better: compare hashes

Store a cryptographic hash of the code and hash the input before comparing. Since `require` only loads the CVR modules, you have to paste a pure-Lua hash library into your script, for example one of the hash modules in [plc](https://github.com/philanc/plc/tree/master).

```lua
-- Blake2b, 64 bytes, hex encoded
KEYCODE_BLAKE2B_HEX = "da77bd2a1d857d88b31de27536b81df7f005027d4f847667df13a0569b6048e0454ce9480827789547cc174060c4f388866ebb0209929b0de414cc9ac571c421"

local function checkCode(input)
    return blake2b_hex(input) == KEYCODE_BLAKE2B_HEX -- blake2b_hex comes from the pasted library
end
```

This hides the code from people reading the script. It does not stop a modified client from skipping the check and opening the door locally, which is why nothing of value should depend on a client-side check alone.

## Rule 1. Scope

Other scripts can call your global functions and read your global variables, as described in [Lua Behaviour](/lua/api/lua-behaviour/). Anything that should stay inside your script needs `local`:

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

As a habit, give every function and variable the least scope it needs.
