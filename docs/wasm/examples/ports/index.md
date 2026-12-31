---
title: UdonSharp Ports
description: Five community VRChat UdonSharp packages ported to CVR WASM scripting, with notes on what carried over and what had to change in each.
tags: [wasm, ports, udonsharp, examples]
---

These are five community UdonSharp packages from VRChat ported to CVR WASM, each with its source and notes on what survived the translation and what had to change. If you're coming from UdonSharp, read [UdonSharp ↔ CVR WASM Mapping](/wasm/udonsharp-mapping/) first for the API-level reference, then use these pages to see how the patterns look in practice.

## Snippets

For quick pattern conversions rather than whole packages, [UdonSharp snippet ports](/wasm/examples/ports/snippets/) puts six short VRChat docs snippets (spinning cube, teleport, get players, cross-behaviour comms, ...) side by side with their CVR WASM versions.

## The packages

| Package | Core mechanic | Ports cleanly? |
| --- | --- | --- |
| [AAChair](/wasm/examples/ports/aachair/) | Chair that auto-fits the avatar | Partial: station removed, bone math replaced with height |
| [OpenFlight](/wasm/examples/ports/openflight/) | Winged flight with flap detection | Core only: flap flight depends on hand tracking |
| [HnFClimbing](/wasm/examples/ports/hnfclimbing/) | Grip-to-climb walls | Partial: hand transform approximated with viewpoint |
| [PlayerPicker](/wasm/examples/ports/playerpicker/) | Pick up and move other players | Rewired: CVR routes this via explicit messages |
| [UdonChat](/wasm/examples/ports/udonchat/) | In-world chat with keyboard | Controller only: keyboard UI left as an exercise |

## What doesn't translate, regardless of package

Some Udon concepts have no direct CVR WASM equivalent, and any package that leans on them needs real changes, not just a find and replace.

| Udon concept | What to do in CVR WASM |
| --- | --- |
| VRChat stations | There is no WASM station API. Add a CVR Interactable with a Sit At Position action and wire its On Enter Seat and On Exit Seat events to `[ExternallyVisible]` methods on your script. |
| Hand transforms and tracking data | `VRCPlayerApi.GetTrackingData(LeftHand\|RightHand)` has no equivalent. Fall back to the head viewpoint from `Player.GetViewPoint()`, or drive motion from `CVRInput` axes. |
| Bone positions | `VRCPlayerApi.GetBonePosition(HumanBodyBones.X)` has no equivalent. Use the scalar `Player.GetCurrentHeight()` or skip the feature. |
| `UdonSynced` fields | All sync in WASM is explicit. Replace them with `Networking.SendMessage` and `Networking.OnReceiveMessage`, packing data with `BufferWriter` / `BufferReader`. |
| `OnDeserialization` / `RequestSerialization` | No equivalent. Re-broadcast on state change. |
| VRChat download helpers | There is no string or image downloader. The world permissions include an HTTPS Requests permission (`HttpApiAllowed` with `HttpAllowedDomains`), but the current CCK module has no API for scripts to make the requests. |

The full matrix is on the mapping page.

## Running the ports

The port sources are all served under `/assets/examples/ports/<package>/`. Drop the package's scripts into your Unity project's `Assets/` folder and wire the fields described on the package's page. All five are written for worlds.

Build & Test in the CCK's builder loads the world on your own client, which is enough for OpenFlight and HnFClimbing. AAChair, PlayerPicker and UdonChat send messages between players, so upload the world and test them with a second client in the same instance (another player or a second account). Each page lists what to check.
