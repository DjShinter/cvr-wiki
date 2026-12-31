---
title: "AAS Bookkeeping"
description: "Which avatar animator parameters sync through Advanced Avatar Settings, how they use the 3200 bit budget, how often values are sent, what the menu does to parameter names, what is saved to profiles and the log lines that tell you sync failed."
tags: [avatars, animator, aas, sync]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
---

Advanced Avatar Settings (AAS) is how your custom animator parameters reach other players. Custom parameters only sync when the Advanced Settings checkbox on [CVR Avatar](/cck/components/cvr-avatar) is ticked (the box in the header of its Advanced Settings foldout), and they share a budget of 3200 bits: each synced float or int costs 32, and each group of up to eight bools costs 8. Anything that doesn't fit stays local. Colour and joystick menu entries need suffixed parameter names (`-r`, `-g`, `-b` and `-x`, `-y`, `-z`), and only parameters that belong to a menu entry are saved to profiles.

## Which parameters sync

When the avatar loads, the game goes through the parameters of the avatar's `Animator` once, in controller order. A parameter joins the sync set only if all of these hold: the Advanced Settings checkbox on CVR Avatar is ticked, the name does not start with `#`, the parameter is not a Trigger, it is neither a [core parameter](/avatars/animator-parameters/) nor controlled by an animation curve, and it still fits in the budget.

The Advanced Settings menu has nothing to do with whether a parameter syncs. Any qualifying parameter on the controller counts, which means leftover parameters you no longer use still eat budget. On an avatar with the Advanced Settings checkbox off, no custom parameters sync at all.

## Bit budget

| Parameter type | Cost |
| --- | --- |
| Float | 32 bits |
| Int | 32 bits (the full integer range syncs) |
| Bool | 8 bits for the first bool of each group of eight, `0` for the next seven |
| Trigger | 0 (always local) |

Parameters are checked one at a time in controller order. One that would push the total past 3200 is skipped and stays local, while later, cheaper parameters can still fit (a bool that lands in an already started group, for example). Nothing in game warns you when a parameter is skipped, so leave yourself some margin.

The CCK shows the count in the Advanced Settings foldout of CVR Avatar as `(current, generated) of 3200 Synced Bits used`. The first number counts the Animation Overrides controller you have now, the second what the controller the CCK would generate from your menu entries would use. The CCK counts parameters that an animation curve controls, which the game leaves out, so its number can be slightly higher than what the game uses.

## How values reach other players

Other players apply your values only when their copy of your avatar has the same synced parameters as yours, with the same names and types in the same order. That is the case when everyone has loaded the same upload. A copy that differs, usually because a client still has an older version, ignores your values, keeps its defaults and logs the second line under [When sync fails](#when-sync-fails).

Your client sends the synced values that changed about every four server ticks (ten times a second at the default tick rate of 40; the server can change it), so a value that changes and changes back between two sends may never reach anyone. A client that has just started receiving from you, or that missed an update, first gets a full set of your values and ignores changes until it has one.

If another player's client finishes loading your avatar before your own client has, it keeps its copy hidden until your client has loaded it or your first pose and values have arrived. Components and scripts on the avatar still run `Awake` and `OnEnable` before your values are applied, so there they see the controller's default values. Before 2026.4.0, the receiver activated the avatar and hid it again while it waited.

Meanwhile that player sees your [Lookalike](/avatars/lookalikes) or the fallback figure, with Waiting for wearer under your nameplate, and a copy that waits no longer holds up other avatars loading on their client. If your own client reports that loading your avatar failed (for example because a script on it doesn't finish setting up, or because your own filters block it on your client), other players stop loading their copy and show your avatar as failed: the fallback figure as a red hologram, with Failed to load under your nameplate. When your client later reports that it has loaded the avatar, they load it again. While your avatar downloads, your client reports its progress at least every 20 seconds as long as it keeps rising, so a slow download no longer looks like a failed one to other players.

## Advanced Settings entries and parameter names

The game reads every entry in your Advanced Settings and records which animator parameter names it drives, based on its parameter name:

| Entry type | Animator parameters |
| --- | --- |
| Color | `<name>-r`, `<name>-g`, `<name>-b` |
| Joystick 3D, Input Vector 3 | `<name>-x`, `<name>-y`, `<name>-z` |
| Joystick 2D, Input Vector 2 | `<name>-x`, `<name>-y` |
| Everything else (Toggle, Dropdown, Slider, Input Single) | `<name>` |

So a colour picker called `HairColor` needs `HairColor-r`, `HairColor-g` and `HairColor-b` float parameters on the controller. A single parameter called `HairColor` won't receive anything from the picker. Being named by a menu entry is what makes a parameter eligible for profiles.

## Profiles

A profile saves every parameter that belongs to a menu entry and is not a core or curve controlled parameter, with the value it holds at the moment the player saves. A parameter you drive only from triggers, drivers, streams or OSC still syncs if it fits the budget, but it is never saved.

When your avatar loads, the game first applies the default values of your menu entries, then loads the profile the player last selected for that avatar, if there is one. Loading a profile, from the menu or through OSC `/avatar/profile/change`, writes each saved value through the same writer as the menu, so it syncs like a menu change. Only your own avatar gets defaults and profiles applied this way; other players' copies receive the values through sync.

The game keeps each avatar's profiles in one file, `<avatar id>.advavtr`, in the `AvatarsAdvancedSettingsProfiles` folder inside the game's data folder (the folder that holds `Player.log`, see [Game Logs](/logs/)). Delete the file to get an avatar back to its defaults with no saved profiles. A saved profile only remembers parameter names, so after you rename a parameter, old profiles no longer set it.

## When sync fails

These lines in the game log tell you something went wrong:

| Log line | Meaning |
| --- | --- |
| `Could not lay out the synced parameters of <avatar>, none of them will sync: <reason>` | The wearer's client could not build the layout. No custom parameter of this avatar syncs. |
| `Ignoring <player>'s avatar settings, their copy of the avatar has different parameters from ours` | The receiver's copy of the avatar has a different set of synced parameters, usually because the two clients loaded different versions of the avatar. That copy keeps its default values. |

To test sync, change a menu entry on one client and watch the avatar from a second client in the same instance. Parameters that change on your own screen but not on the other client are local: check the `#` prefix, the type, the budget and the Advanced Settings checkbox on CVR Avatar. Do this with the uploaded avatar: while you wear a Build & Test avatar, you show as Incompatible to other players (they see the fallback figure) and the game sends none of your parameter values (see [Testing local builds](/cck/testing-and-performance#testing-local-builds)).
