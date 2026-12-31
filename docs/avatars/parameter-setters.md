---
title: "Parameter Setters"
description: "Every way an avatar's animator parameters change at runtime (the Advanced Settings menu, profiles, OSC, triggers, parameter streams, animator drivers, Lua and WASM), which of them reach other players, and the rules they share."
tags: [avatars, animator, runtime, scripting]
source: "ABI_RC.Core.Player.PlayerSetup (Assembly-CSharp.dll)"
---

Your avatar's animator parameters can change from many places: the Advanced Settings menu, OSC apps, CCK components on the avatar and scripts. Whether other players see a change depends on the path it took and on the parameter itself. Check this page when a value changes on your screen but not for anyone else, or when a write seems to do nothing.

## Who can change a parameter

| Path | What you set up | Other players see it |
| --- | --- | --- |
| Advanced Settings menu, in the Quick Menu or the Main Menu | An entry in the Advanced Settings list on [CVR Avatar](/cck/components/cvr-avatar) | Yes |
| Profiles and menu defaults | Nothing; the player saves profiles, and the defaults come from your menu entries | Yes |
| OSC `/avatar/parameters/<name>` | An OSC app on the wearer's PC, see [OSC](/avatars/osc/) | Yes |
| [CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger) | A trigger area on your avatar that pointers enter | Yes |
| [CVR Parameter Stream](/cck/components/cvr-parameter-stream), Output set to Avatar Animator | A stream entry on your avatar, see [Parameter Streams](/avatars/parameter-streams/) | Yes |
| CVR Parameter Stream, Output set to Sub Animator | A stream entry aimed at another `Animator` inside the avatar | No |
| [CVR Animator Driver](/cck/components/cvr-animator-driver) aimed at the avatar's own `Animator` | A driver whose slot values your animations move | Yes |
| [Animator Driver](/cck/state-behaviours/animator-driver) state behaviour on the avatar's controller | Enter and exit tasks on a state | Yes, when it runs on your own client |
| Lua `SetParameter` | A Lua script, see [AvatarAPI](/lua/api/avatar-api#animator-parameters) | Yes on the local player's own avatar, no on anyone else's |
| WASM | Not possible in the current scripting build, see [WASM scripts](#wasm-scripts) | |

"Yes" means the value is written on the wearer's own client and then reaches everyone else through Advanced Avatar Settings sync. That only happens for a parameter with a sync slot: the Advanced Settings checkbox on CVR Avatar is ticked, the name doesn't start with `#`, it isn't a trigger and it fits in the 3200 bit budget ([AAS Bookkeeping](/avatars/aas-bookkeeping/)). A parameter without a slot changes on the wearer's screen only, whichever path writes it.

The Parameter Stream and the Advanced Avatar Settings Trigger run on your own copy of the avatar only. The game removes both from other players' copies when it loads them, so a Sub Animator stream entry moves that `Animator` on your screen and nowhere else.

The Animator Driver state behaviour also runs on other players' copies, where it changes their copy only, unless you tick Local Only. Its [Sync rules](/cck/state-behaviours/animator-driver#sync-rules) table covers every kind of animator. A CVR Animator Driver aimed at the avatar's own `Animator` likewise writes that parameter on each viewer's copy whenever their copy of the animation moves the slot.

## Rules every path shares

The menu, profiles, OSC, the trigger, the Avatar Animator stream output, the Animator Driver state behaviour and Lua all go through the same parameter writer in the game, and so does a CVR Animator Driver aimed at the avatar's own `Animator`, but only on the wearer's own client. That writer applies these rules:

1. The name must match a parameter on the avatar's `Animator` exactly, including case. A write to a name the controller doesn't declare is dropped without a message.
2. The 25 [core parameters](/avatars/animator-parameters/), such as `GestureLeft` or `Grounded`, and any parameter an animation curve controls are read only. Writes to them are ignored.
3. The value is converted to the parameter's declared type. A Float takes it as is, an Int rounds it to the nearest whole number, a Bool becomes `true` at `0.5` or more, and a Trigger is set at `0.5` or more and reset below that.
4. A float, int or bool write that repeats the last value the game wrote is skipped, see [Repeated values are skipped](#repeated-values-are-skipped).
5. Only a write on the wearer's own client can reach other players, and only for a parameter with a sync slot. Triggers never sync.

Two components bypass parts of this. A CVR Animator Driver turns a Bool slot `true` only above `0.5`, and a Trigger slot fires straight on the `Animator` each time its value changes to something above `0.5`, without the checks above. The Sub Animator output of a Parameter Stream writes its `Animator` directly: Int values lose their fraction instead of being rounded, a Bool is `true` at `0.5` or more, Trigger parameters are never written and curve controlled parameters are skipped. On other players' copies a CVR Animator Driver sets their `Animator` directly: Float and Int slots skip only curve controlled parameters, and Bool and Trigger slots skip nothing, so there a driver slot can also change a core parameter such as `Grounded` or a curve controlled bool.

## Repeated values are skipped

The game remembers the last float, int and bool value it wrote to each parameter and skips a write that repeats it, without looking at what the `Animator` holds now. A skipped write is not sent to other players and is not reported over OSC either. Triggers are exempt and fire on every write.

This only bites when something changes the `Animator` behind the game's back, for example a Lua script calling Unity's `Animator` setters directly. After that, writing the earlier value again through any path on this page does nothing until the value differs. Don't mix the two kinds of write on one parameter. The game forgets the remembered values whenever it puts the controller back together: when a seat or death animation is swapped into an [override slot](/avatars/override-slots-and-layers/), when a hidden remote avatar is shown again, and when a viewer's client takes the humanoid rig off a remote avatar or puts it back (Dehumanize Remote Avatars). Before 2026.4.0, every write reached the `Animator`.

## What the menus show

The Advanced Settings controls in the Quick Menu and the Main Menu follow changes made by the menus themselves, OSC, the trigger, the Avatar Animator stream output, the Animator Driver state behaviour and Lua. A CVR Animator Driver changes the parameter without telling the menus, so a menu entry that a driver also writes can show a stale value.

The Main Menu's avatar settings page has an Auto Apply Changes toggle next to its Apply Changes button (setting `AvatarSettingsAutoApply`, on by default). With it off, a change made there only shows on the page's preview avatar until the player presses Apply Changes, and only then reaches the real avatar and other players.

## WASM scripts

In the current scripting build (public-scripting, build 27800895) a WASM script can't write avatar parameters. In an avatar script every `Animator` setter (`SetFloat`, `SetInteger`, `SetBool`, `SetTrigger`, `ResetTrigger`) throws, because the game gives avatar scripts no owner context and no content of their own. The game's log names the error `WasmAccessDeniedException`, but your script receives a `WasmScripting.WasmRemoteException` carrying the game's message, such as `Animator_fn_SetFloat_1 requires Self scope, the target object is ExternalContent.`, so catch it as `Exception` (see [Exceptions in your script](/wasm/errors-and-debugging#exceptions-in-your-script)). A world or prop script may call those setters only on animators inside its own world or prop, so it can't reach anyone's avatar either. Use an Advanced Settings entry, or Lua, which also runs only on the scripting build. Reading works from world and prop scripts, see [Animator Parameters](/avatars/animator-parameters/#scripting-view).

## Testing

To see which writes arrive, turn on Settings > Implementation > OSC > Enable Verbose Logging. The game then logs every avatar parameter it sends over OSC, and it only sends a parameter after a write actually changed it, so a skipped or ignored write leaves no line (see [OSC](/avatars/osc/)). To check what other players see, join the same instance with a second client or ask a friend (wearing the uploaded avatar, because a Build & Test avatar sends no parameter values and shows as Incompatible to other players): their copy of your avatar shows exactly the synced values and nothing that stayed local.
