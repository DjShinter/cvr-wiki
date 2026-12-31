---
title: "Example Lua Scripts"
description: "Complete example scripts for ChilloutVR Lua, each with the content type it is for, its setup and how to test it."
tags: [lua, example]
---

Each example is a complete script for a `CVR Lua ClientBehaviour`, with the setup it needs and what to look for when you test it. They are written for a specific content type, because what a script may do depends on whether it sits on an avatar, a prop or a world ([Context & Permissions](/lua/api/context-and-permissions/) explains why), so check the notes before you reuse one somewhere else.

| Example | Content | What it does |
|---------|---------|--------------|
| [Funny Cube](/lua/examples/funny-cube/) | Prop | Spin and move a prop on a random axis. |
| [Disable GameObject at Home](/lua/examples/instances-disable-go-in-home/) | Any | Hide an object while you are in your home instance. |
| [Teleport from Water](/lua/examples/player-teleport-away-from-water/) | World | Teleport the player when they are fully under water. |
| [Thumbs Up Player Launcher](/lua/examples/player-thumbs-up-launch/) | World | Launch the player upward on a double thumbs up. |
| [Viewpoint Raycast](/lua/examples/viewpoint-raycast/) | Avatar | Raycast from the wearer's viewpoint. |
| [Player Profile / Avatar Picture](/lua/examples/player-profile-picture/) | Any | Show your profile and avatar pictures on two planes. |
| [Persistence](/lua/examples/persistence/) | World | Save and load settings and progress on the player's computer. |
| [Runtime Mesh Generation (Wobbly Cube)](/lua/examples/runtime-mesh-gen/) | World | Build and animate a mesh from code. |
| [Sending Custom Events to a Script](/lua/examples/sending-events-to-a-script/) | Any | Call a function on another script. |

To test any of them, upload the content with the CCK and load it in game on the public-scripting or public-nightly branch. The script's `print` output and errors appear in the Lua console of the main menu and in `Player.log`; a script that stops with an error stays stopped until you respawn the prop, reload the avatar or rejoin the world.
