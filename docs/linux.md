---
title: "ChilloutVR on Linux"
description: "Fixes for the common problems Linux players and creators have with ChilloutVR under Proton: video players, videos that stop working after a yt-dlp update, VR, building with the CCK and more."
tags: [linux, proton, troubleshooting]
source: "ABI_RC.Core.Savior.CheckVR (Assembly-CSharp.dll)"
---

ChilloutVR has no Linux build, but the Windows build runs well under Proton, and the game even detects Wine and adjusts a few things for it. The ChilloutVR Team does not officially support Linux, so when something breaks the fix usually comes from the community. This page collects the fixes for the problems that come up most.

When something on this page does not help, check the game's log first; [Game Logs](/logs/) shows where it is under Proton.

## Getting started

Install ChilloutVR through Steam and pick a Proton version in the game's Properties under Compatibility. Proton Experimental and recent GE-Proton builds both work. If one Proton version crashes when you join a world, try the other before anything else; that alone fixes a lot of reports.

Launch options go in the game's Properties under General, with `%command%` standing for the game itself. The ones that matter on Linux are:

| Launch option | What it does |
| --- | --- |
| `--force-libvlc` | Always use the VLC video backend, whatever the in-game setting says. |
| `--force-avpro` | Always use the AVPro video backend. |
| `--disable-videoplayers` | Turns every video player off. The last resort when videos crash the game. |
| `--disable-vphd` | Turns off hardware video decoding. |
| `--xrloader=openxr` | Starts in VR through OpenXR instead of SteamVR's OpenVR. |
| `-vr` | Starts in VR. |

## Videos don't play, are too loud or ignore the controls

Switch the video players to VLC. The default backend, AVPro, is the one that misbehaves under Proton: black screens, full volume that ignores the in-game slider, and play, pause and seek doing nothing. Open the game's settings, find the video player decoder option and choose VLC, or add `--force-libvlc` to the launch options so it can't switch back. Under Proton the game turns off hardware decoding for VLC on its own, so you don't need to set that.

Livestreams are the weak spot even with VLC. If a stream won't play, a GE-Proton build with RTSP support (the `-rtsp` builds) usually gets it going. If a player gets stuck after a stream, rejoining the world resets it.

If videos still crash the game, add `--disable-videoplayers` until a fix lands. You lose video players, but everything else keeps working.

## Videos stopped working after a yt-dlp update

ChilloutVR resolves video links with yt-dlp, stored as `youtube-dl.exe` in the game's `ChilloutVR_Data` folder, and replaces it with the latest build every time the game starts. Every so often a yt-dlp release does not run under Wine at all, and every video in the game stops resolving at once. The yt-dlp release of November 2026 is one of those: its Windows build exits straight away under Wine with `[PYI-252:ERROR] Security validation failure`, which you can see in the log.

The fix is to pin an older release that works and stop the game from replacing it:

1. Download `yt-dlp.exe` from the last release that worked, for example [yt-dlp 2026.10.26](https://github.com/yt-dlp/yt-dlp/releases/tag/2026.10.26).
2. Rename it to `youtube-dl.exe` and put it in `ChilloutVR_Data` inside the game folder (Steam's Manage, then Browse local files), replacing the one there.
3. Make it read-only, for example with `chmod a-w youtube-dl.exe`. Wine reports a read-only file to the game, and the game skips its update for a read-only `youtube-dl.exe`.

Remember to undo this once yt-dlp ships a release that works again (`chmod u+w youtube-dl.exe`), because a pinned old version eventually stops resolving YouTube links too. The game treats its JavaScript runtime bundle, `js-runtime.zip` in the same folder, the same way, so a read-only copy of that is left alone as well.

## VR with SteamVR, WiVRn or Monado

With SteamVR, VR works the same way as on Windows: start SteamVR, then launch the game in VR mode.

With an OpenXR runtime such as WiVRn or Monado, the game has to be told to use OpenXR, and Steam's container has to be allowed to see the runtime. Set the launch options to:

```text
PRESSURE_VESSEL_IMPORT_OPENXR_1_RUNTIMES=1 %command% --xrloader=openxr
```

Start the runtime first, then the game. Two things to know in the current game build. Switching from desktop to VR inside the game always goes through SteamVR, so with WiVRn or Monado start the game in VR from the beginning instead. And on runtimes other than SteamVR the game can set up its controller input for SteamVR controllers, which leaves the controllers dead while the headset works; if that happens, restart the game straight into VR, and if it keeps happening a community mod that sets the input mode correctly is the reliable fix.

## Shader pre-caching downloads gigabytes

Steam's shader pre-cache for ChilloutVR can be many times the size of the game, because Steam also bundles video files that other players' games downloaded. Turning off Shader Pre-Caching in Steam's settings (Downloads section) stops the download. The game runs fine without it; the first visits to new worlds just stutter a little more while shaders compile.

## Images won't upload by drag and drop

If dragging an image onto a group icon or profile picture does nothing, rename the file from `.jpeg` to `.jpg` and try again. The game only accepts the `.jpg` spelling, on Windows too.

## Steam Deck

Text fields don't open the Steam Deck keyboard by themselves. Press Steam and X together to bring it up. Video players behave like on any other Linux setup, so switch them to VLC as described above.

## Text-to-speech is missing

The game turns text-to-speech off when it detects Wine, because it relies on Windows speech voices. There is no fix for this under Proton yet.

## Building content with the CCK on Linux

The CCK works in the native Linux Unity editor. Use the Unity version the CCK asks for (Unity 2022.3.58f1 for CCK 4), import the CCK and log in as usual.

The one thing Linux users usually miss is the build target. ChilloutVR runs on Windows (under Proton too), so your avatars, props and worlds have to be built for Windows, but a Unity project on Linux starts out with Linux as its build target. The CCK only builds for Windows or Android, and won't build while the project targets Linux. To set it up:

1. In Unity Hub, open Installs, pick the gear next to Unity 2022.3.58f1, choose Add modules and install Windows Build Support (Mono). Without this module Unity can't switch to Windows.
2. Back in your project, switch the build target to Windows. The quickest way is the menu ChilloutVR CCK, then Utilities, then Switch Target Platform, then PC Windows. You can also pick Windows from the build target button in the CCK control panel's builder, or in Unity's own File, Build Settings window.

The switch reimports the project once, which can take a while on a big project. After that, uploads from Linux work like they do on Windows.

Uploads from Linux have worked since CCK 3.11 Preview 146, which fixed the API connection failing on Linux; if you are on an older CCK and uploads silently do nothing, update the CCK. For build problems, read the Unity editor log described on [Game Logs](/logs/#the-unity-editor-log-cck-builds).

## Related

[Game Logs](/logs/) shows where Proton keeps the game's log and what to look for in it.
