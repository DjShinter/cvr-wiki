---
title: "Game Logs"
description: "Where ChilloutVR writes its log, how to open it from the game, what you will find in it, and the Unity editor log for CCK builds."
tags: [logs, troubleshooting, support]
source: "ABI_RC.Core.InteractionSystem.ViewManager (Assembly-CSharp.dll)"
---

When something goes wrong in game, whether an avatar shows up blocked, a world will not load, or a script misbehaves, the answer is usually in the game's log. ChilloutVR writes everything to Unity's standard player log, `Player.log`, and it is the first thing anyone helping you will ask for.

## Where the log is

The game writes `Player.log` into Unity's persistent data path, which for ChilloutVR is the `ChilloutVR\ChilloutVR` folder under `AppData\LocalLow`.

| System | Folder |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux with Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` inside the Steam library that holds the game |

On Windows you can paste `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR` straight into the Explorer address bar or the Run dialog (Win+R).

Each launch starts a fresh `Player.log` and renames the previous one to `Player-prev.log`. Grab the log before you restart the game. If you already restarted once, the session you care about is in `Player-prev.log`; after a second restart it is gone.

## Opening it from the game

Open the main menu, go to Settings, pick the Support category and press "Open Logs Folder". On Windows this opens Explorer with `Player.log` already selected (or just the folder if the file does not exist yet). Under Proton the button starts Wine's own Explorer rather than your desktop's file manager, so it is quicker to open the folder from the table above.

## What is in it

The first lines record the game version, the Steam branch and build ID the game is running, and the data paths it started with. Include those when you report a problem, because behaviour often differs between the public branch and opt-in branches such as public-nightly.

Lines written by the game's own logger carry a timestamp and the method that wrote them, for example `2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.` Lines that come straight from Unity have no timestamp and are often followed by a few lines of stack trace. Errors and exceptions are the lines to look for first; searching the file for `Exception` or `Error` gets you there quickly.

A few prefixes help when you are looking for something specific:

| Search for | What it shows |
| --- | --- |
| `Error filtering component of type`, `Error occured while filtering` | Content that failed its checks as it loaded. The first is a single component that threw, which the game then removes. The second is an avatar or prop (`spawnable`) whose whole filter pass failed. These are always logged. |
| `Begin filter of`, `to filter`, `Filtered the` | Progress of the content checks. These only appear with the experimental setting `ExperimentalContentFilterVerboseLogging` turned on, which is off by default. Avatars and props log `Begin filter of <id> for <wearer or prop instance>.` and `Took <n>ms to filter <id> for <wearer or prop instance>.`, and the bundle sources log `Filtered the avatar source <name> in <n>ms.` or `Filtered the prop source <name> in <n>ms.`. Worlds log `Filtered the world scene <name> in <n>ms.`. |
| `[Lua]` | Output and errors from Lua scripts, followed by the path of the object the script sits on and the script's name. |
| `threw` | A WASM host function raised an exception inside a script. [Compiler Errors and Debugging](/wasm/errors-and-debugging/) explains these lines. |

`Debug.Log`, `Debug.LogWarning` and `Debug.LogError` from WASM scripts, and `print` from Lua scripts, all end up in the same file. The WASM ones carry no tag of their own, so start your messages with something you can search for, such as `[Door]`.

## Sharing a log

The log is plain text, so you can open it in any editor and attach it to a bug report or a support post as it is. It can contain your username, the IDs of worlds and content you loaded, and the paths of your Windows user folder, so skim it before posting it somewhere public.

## The Unity editor log (CCK builds)

Problems that happen while you build or upload with the CCK are not in `Player.log`. They show up in the Unity Console, and Unity also writes them to its editor log:

| System | Editor log |
| --- | --- |
| Windows | `%LOCALAPPDATA%\Unity\Editor\Editor.log` |
| Linux | `~/.config/unity3d/Editor.log` |
| macOS | `~/Library/Logs/Unity/Editor.log` |

Like the player log, Unity keeps the previous session next to it as `Editor-prev.log`. The editor log also holds the details of an editor crash, which the Console never gets to show.

## Related

On Linux, [ChilloutVR on Linux](/linux/) has fixes for the common Proton problems. For script problems, [Compiler Errors and Debugging](/wasm/errors-and-debugging/) walks through WASM errors from the build to the game, and the [Lua section](/lua/) covers Lua scripting.
