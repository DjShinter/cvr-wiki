---
title: cvr.wiki
description: An unofficial reference for making ChilloutVR content, from CCK components and avatars to WASM and Lua scripting.
tags: [cvr, overview]
---

cvr.wiki is an unofficial reference for people making ChilloutVR content, whether that is an avatar, a prop, a world or a script. The pages are checked against the current CCK (4.0.3) and the current game build. Pick the section that matches what you are building.

## Sections

| Section | Covers |
|---------|--------|
| [ChilloutVR on Linux](/linux/) | Fixes for playing and building under Proton: video players, videos that stop working after a yt-dlp update, VR and the CCK. |
| [Game Logs](/logs/) | Where the game writes `Player.log`, how to open it and what to look for, plus the Unity editor log for CCK builds. |
| [Avatars](/avatars/) | Animator parameters, hand gestures, override slots, OSC face tracking, parameter streams and Advanced Avatar Settings sync. |
| [CCK Components](/cck/) | Every CCK component: its properties, what it does at runtime and the edge cases. |
| [Lua Scripting](/lua/) | The MoonSharp Lua runtime: globals, events, bindings, permissions, examples and a changelog. |
| [WASM Scripting](/wasm/) | The sandboxed WASM runtime: API reference, examples, UdonSharp ports and the validator. |

## Sources

Pages are checked against the CCK and WASM CCK packages as shipped and against the current game build. Where it helps, a page names the class it documents in its `source:` field, for example `ABI.CCK.Components.CVRAvatar (Assembly-CSharp.dll)`, so you can look it up yourself.

This site is not affiliated with Disconeering LLC, the company behind ChilloutVR, or with the ChilloutVR Team.
