---
title: World Settings
description: "CVR.WorldSettings lets a world script hide props or other players for the local player, for example during a show or in a quiet room, and shows what the player sees when it does."
tags: [wasm, api, world]
source: "CVR.WorldSettings (Assembly-CSharp.dll)"
---

`CVR.WorldSettings` lets a world script hide props or other players for the player at this computer, for example in a cinema room, during a show or in a puzzle that has to be solved alone. Both calls only change what that one client sees, and both work in world scripts only.

## Members

```csharp
namespace CVR
{
    public static class WorldSettings
    {
        public static void SetPropVisibility(bool visibility);
        public static void SetPlayerVisibility(bool visibility);
    }
}
```

The CCK's copy of the class also contains `SetPropUsability`, `SetPenVisibility` and `SetPenUsability`, but they are commented out and don't exist for your script.

In a prop or avatar script both calls compile and do nothing. Neither has a getter or an event, so keep track of what you set in your own fields. Calling either one with the value it already has does nothing, and shows no message.

## Prop visibility

`SetPropVisibility(false)` changes four things on this client. If the player has props spawned, they are deleted for everyone, and the HUD shows "Your props were removed" with "This world hides props for you". Every other player's props are switched off but stay loaded, so they come back at once later. Spawning is blocked, and the game refuses with the reason "This world hides props for you". Props that other players spawn while props are hidden are not downloaded until props are shown again.

`SetPropVisibility(true)` switches the props back on and lets waiting props download and appear. The player's deleted props don't come back; they have to spawn them again.

## Player visibility

`SetPlayerVisibility(false)` switches off every other player on this client, avatar and voice included, and keeps players who join or change avatar later hidden too. The HUD shows "Player visibility changed by world!" with "Other players are now hidden for you". `SetPlayerVisibility(true)` brings them back, with the message "Other players are now visible for you".

The other players can still see and hear this player, because the setting only changes this client. Props are not affected.

## Who it affects

A world script runs on every client, so a call that is not behind a check hides props or players for everyone in the instance, each on their own computer. To affect one player, decide on that player's client, for example when the local player enters a trigger.

This world script, on a trigger collider, hides the other players for whoever stands in the zone and shows them again when that player leaves:

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class QuietZone : WasmBehaviour
{
    bool hidden;

    void OnPlayerTriggerEnter(Player player)
    {
        if (player != LocalPlayer.PlayerObject || hidden) return;
        WorldSettings.SetPlayerVisibility(false);
        hidden = true;
    }

    void OnPlayerTriggerExit(Player player)
    {
        if (player != LocalPlayer.PlayerObject || !hidden) return;
        WorldSettings.SetPlayerVisibility(true);
        hidden = false;
    }

    void OnDisable()
    {
        if (!hidden) return;
        WorldSettings.SetPlayerVisibility(true);
        hidden = false;
    }
}
```

## Without a script

The `CVRWorld` component on your world has two public methods that do the same, `SetPlayerPropVisibility(bool)` and `SetPlayerRemotePlayerVisibility(bool)`. The game accepts both in UnityEvents in worlds, so a button or an interactable can call them without any code.

## When it resets

Both settings go back to visible when the player leaves the world, so nothing leaks into the next world. Inside your world they stay as you set them until you change them, so always restore visibility when the scene that needed it ends, also in `OnDisable` as above.

## Testing

A Build & Test world puts you alone in a local test instance, so no second client can join you there. Upload the world and join the same instance from a second client. Check that the HUD message appears once per change, that a prop spawned on the second client disappears and comes back, and that the second client still sees the first one while the first has players hidden. Unity's Play Mode shows none of this, because the props, players and HUD exist only in the game.

## Related

See [CVR API](cvr-bindings.md#worldsettings) for the rest of the ChilloutVR API and [Events](../events.md) for `OnPlayerTriggerEnter` and `OnPlayerTriggerExit`.
