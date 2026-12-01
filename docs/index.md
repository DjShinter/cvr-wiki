---
title: cvr.wiki
description: Community reference for ChilloutVR content creators covering CCK components, avatars, WASM scripting and Lua scripting.
tags: [cvr, overview]
---

TL;DR: An unofficial reference for building ChilloutVR content, checked against the current CCK (4.0.2) and game builds. Pick a section below.

## Sections

| Section | Covers |
|---------|--------|
| [CCK Components](/cck/) | Every CCK component, with properties, runtime behaviour and edge cases. |
| [Avatars](/avatars/) | Animator parameters, hand gestures, override slots, OSC face tracking, parameter streams and Advanced Avatar Settings sync. |
| [WASM Scripting](/wasm/) | The sandboxed WASM runtime, with API reference, examples, UdonSharp ports and the validator. |
| [Lua Scripting](/lua/) | The MoonSharp Lua runtime, with globals, events, bindings, permissions, examples and a changelog. |

## Sources

Pages are checked against the shipped CCK and WASM CCK packages and the current game build. Where it helps, a page names the class it documents in its `source:` field, for example `ABI.CCK.Components.CVRAvatar (Assembly-CSharp.dll)`. This site is not affiliated with Alpha Blend Interactive.
