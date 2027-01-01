---
title: "Releases"
description: "Every stable ChilloutVR release since 2022r164, with what changed for avatar, prop and world creators and for scripting."
tags: [releases]
gameContent: false
---

These pages go through every stable release of ChilloutVR since 2022r164 and pull out what changed for creators: new and changed components, avatar parameters, limits, content filtering, rendering, networking and scripting. Each page links the official release post, which has the full list of changes, and the wiki pages that describe the features in detail. Hotfixes are part of the release they belong to.

Releases are listed newest first. Opt-in branches such as public-nightly get changes before they reach a release; pages elsewhere on the wiki mark those with a "Coming in" note until they ship.

| Release | Stable since | Highlights for creators |
| --- | --- | --- |
| [2026.6.0](/releases/2026-6-0) | December 30, 2026 | Lookalikes, server-side processing of uploads, download and decompressed size filters, load status on nameplates, no more client patches for old content, a Scripts filter that covers WASM and [hotfix 2026.6.1](/releases/2026-6-0#hotfix-202661) for stream audio and lip sync. |
| [2026.5.0](/releases/2026-5-0) | December 19, 2026 | Range caps for avatar and prop audio, a smaller world allow list, Game Instance Controller limits, experimental voice audio settings and many component and world fixes, plus hotfix 2026.5.1. |
| [2026.4.0](/releases/2026-4-0) | December 7, 2026 | Rebuilt content loading, Custom Render Textures paused while culled, leaner material instancing, Magica Cloth 2 global collisions, seat sync and voice fixes. |
| [2026.3.0](/releases/2026-3-0) | November 23, 2026 | Unity 6.3, Game Server 2 with partial prop sync, universal avatar scaling, new avatar culling and network IK, plus hotfix 2026.3.1. |
| [2026r182](/releases/2026r182) | June 18, 2026 | Video player opt-in and URL prompts, Shader Performance Viewer, SteamVR skeletal finger tracking, CustomTriggerAtIndex, and four hotfixes that added CVR Content Placard and a video backend setting. |
| [2026r181](/releases/2026r181) | March 28, 2026 | A new collider-free collision system for pointers and triggers with auto-generated body pointers and per-content limits, unified wind for Dynamic Bones and Magica Cloth, and prop distance hiding. |
| [2025r181](/releases/2025r181) | December 20, 2025 | Unity 2022.3.58f1, CVR Material Data Provider and CVR Render Controller, multi-target CVR Blitter, ChatBox with an IsTyping stream, a 1000 renderer cap and new prop UI components. |
| [2025r180](/releases/2025r180) | August 27, 2025 | OSC and OSCQuery, reworked face tracking, AFK, IsFriend and velocity parameters, event system driven Unity UI, relative sync, new portals, groups and shader globals replacing Player Material Parser. |
| [2025r179](/releases/2025r179) | April 3, 2025 | Vehicle wheel components, CVR Leg and Movement Driver, Skybox Manipulator, health and damage on props, new parameter streams and multi-pass rendering for legacy worlds. |
| [2025r178](/releases/2025r178) | January 15, 2025 | Unity 2021.3.45f1, pickup move modes and throwing, attachment rig normalisation, player interaction permissions and a global mature content setting. |
| [2024r177](/releases/2024r177) | September 12, 2024 | Deep Links, a pickup push and pull toggle, an instance type parameter stream, gravity aligned teleports and many reconnect and avatar loading fixes. |
| [2024r176](/releases/2024r176) | July 25, 2024 | A new VR login room and Steam sign up, remote face tracking interpolation, new blink defaults, Proximity Grab, StateMachineCallbackSender and a rewritten video player domain whitelist. |
| [2024r175](/releases/2024r175) | April 10, 2024 | In house voice chat replaces Vivox, typed core parameters with IsLocal, DistanceTo and gesture indexes, new eye movement setups, player detection triggers and audio filters, plus four hotfixes. |
| [2024r174](/releases/2024r174) | March 7, 2024 | Gravity Zones, a physics based character controller, desktop IK, FPR Exclusion, the BodyControl state behaviour, reworked eye movement and shadow clones, with CCK 3.8. |
| [2023r173](/releases/2023r173) | November 8, 2023 | Magica Cloth 2, Fluid Volumes, Physics Influencer and Force Applicator, runtime gizmos, many new parameter stream entries and CCK 3.7, which drops Unity 2019. |
| [2023r172](/releases/2023r172) | September 23, 2023 | Voice changes that broke compatibility with r171, Animator Driver sync rules, world collision matrices and the PassPlayer and BlockPlayer layers with CCK 3.6. |
| [2023r171](/releases/2023r171) | September 23, 2023 | The move to Unity 2021, Vivox voice, shader replacement for legacy content, the Animator Driver state behaviour, Spawnable Pickup Markers and the Player Material Parser. |
| [2022r170](/releases/2022r170) | December 24, 2022 | The IK rework with 11 point tracking, a reworked content filter, prop audio and RectMask2D limits, and attachments on controllers and trackers. |
| [2022r169](/releases/2022r169) | October 1, 2022 | Full body tracking fixes ahead of the IK rework, an [NPI] marker for world UI, and eye tracking blink sync. |
| [2022r168](/releases/2022r168) | September 4, 2022 | Blocking and vote kick, linear light intensity for worlds, relaxed safety defaults and a newer AVPro. |
| [2022r167](/releases/2022r167) | August 18, 2022 | A voice chat change that broke compatibility with older clients, video player permissions, and more RCC components allowed on props. |
| [2022r166](/releases/2022r166) | August 10, 2022 | New API and game server network, content safety checks for avatars and props, and Movement Parent on avatars and props. |
| [2022r165](/releases/2022r165) | June 5, 2022 | The first GameKit components for minigames, a rebuilt movement system with CVR Movement Parent, and in game search. |
| [2022r164](/releases/2022r164) | March 20, 2022 | New portable camera, six new world components, interactable upgrades and a default mouth pointer on avatars. |
