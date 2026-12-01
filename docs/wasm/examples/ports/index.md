---
title: UdonSharp Ports
description: Worked ports of five community VRChat UdonSharp packages to CVR WASM scripting, with per-package notes on what translates and what doesn't.
tags: [wasm, ports, udonsharp, examples]
---

TL;DR: Five VRChat UdonSharp community packages ported to CVR WASM, each with source + notes on what survived the translation and what had to change. If you're coming from UdonSharp, start with [UdonSharp ↔ CVR WASM Mapping](/wasm/udonsharp-mapping/) for the API-level reference, then read these for how the patterns look in practice.

## Snippets

If you're looking for quick pattern conversions rather than whole packages, see [UdonSharp snippet ports](/wasm/examples/ports/snippets/): six short VRChat docs snippets (spinning cube, teleport, get players, cross-behaviour comms, ...) side-by-side with their CVR WASM versions.

## The packages

| Package | Core mechanic | Ports cleanly? |
| --- | --- | --- |
| [AAChair](/wasm/examples/ports/aachair/) | Chair that auto-fits the avatar | Partial: station removed, bone math replaced with height |
| [OpenFlight](/wasm/examples/ports/openflight/) | Winged flight with flap detection | Core only: flap flight depends on hand tracking |
| [HnFClimbing](/wasm/examples/ports/hnfclimbing/) | Grip-to-climb walls | Partial: hand transform approximated with viewpoint |
| [PlayerPicker](/wasm/examples/ports/playerpicker/) | Pick up and move other players | Rewired: CVR routes this via explicit messages |
| [UdonChat](/wasm/examples/ports/udonchat/) | In-world chat with keyboard | Controller only: keyboard UI left as an exercise |

## What doesn't translate, regardless of package

These Udon concepts have no direct CVR WASM equivalent, so any package that leans on them needs surgery:

| Udon concept | What to do in CVR WASM |
| --- | --- |
| VRChat stations | There is no WASM station API. Use the CCK `CVRSeat` component and its `onEnterSeat` / `onExitSeat` UnityEvents. |
| Hand transforms and tracking data | `VRCPlayerApi.GetTrackingData(LeftHand\|RightHand)` has no equivalent. Fall back to the head viewpoint from `Player.GetViewPoint()`, or drive motion from `CVRInput` axes. |
| Bone positions | `VRCPlayerApi.GetBonePosition(HumanBodyBones.X)` has no equivalent. Use the scalar `Player.GetCurrentHeight()` or skip the feature. |
| `UdonSynced` fields | All sync in WASM is explicit. Replace them with `Networking.SendMessage` and `Networking.OnReceiveMessage`, packing data with `BufferWriter` / `BufferReader`. |
| `OnDeserialization` / `RequestSerialization` | No equivalent. Re-broadcast on state change. |
| VRChat download helpers | CVR world permissions have an HTTP flag (`HttpApiAllowed` with `HttpAllowedDomains`) that the user must approve; there is no string or image downloader component. |

See [UdonSharp ↔ CVR WASM Mapping](/wasm/udonsharp-mapping/) for the full matrix.

## Running the ports

All port sources are served under `/assets/examples/ports/<package>/`. Drop the relevant `.cs` files into your CVR WASM Unity project's `Assets/` folder and wire the GameObject fields the page describes.
