---
title: "06: Networked Counter"
description: A counter shared by everyone in an instance, where the player with the lowest network id holds authority and sends Reliable updates packed with BufferWriter and BufferReader.
tags: [wasm, examples, networking]
source: docs/examples/06_NetworkedCounter.cs
---

This takes the Click Counter and shares its value with everyone in the instance. One player, the authority, changes `count` and broadcasts it, and every other client applies the `Reliable` updates it receives from that player. Along the way it uses `Networking.SendMessage`, `Networking.OnReceiveMessage`, `BufferWriter` / `BufferReader` packing and an authority handoff through `OnPlayerLeft`.

## Scene setup (World context)

Set up the scene the same way as [02: Click Counter](02-click-counter.md), with a Canvas, one or two Buttons and a `TextMeshProUGUI` for the display. Wire the buttons to `OnClicked` and `OnResetClicked`, and add the `NetworkedCounter` component instead of `ClickCounter`.

## Code

```csharp
using System;
using UnityEngine;
using TMPro;
using WasmScripting;
using CVR;

public partial class NetworkedCounter : WasmBehaviour
{
    public TextMeshProUGUI display;

    [WasmSerialized] private int count;

    private const byte MSG_COUNT = 1;

    void Start()
    {
        Networking.OnReceiveMessage += HandleMessage;
        Refresh();
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= HandleMessage;
    }

    [ExternallyVisible]
    public void OnClicked()
    {
        if (!IsAuthority()) return;
        count++;
        Broadcast();
        Refresh();
    }

    [ExternallyVisible]
    public void OnResetClicked()
    {
        if (!IsAuthority()) return;
        count = 0;
        Broadcast();
        Refresh();
    }

    // The authority sends the count to everyone when someone joins, and the next
    // authority takes over (and resends) when the current one leaves.
    public void OnPlayerJoined(Player player)
    {
        if (IsAuthority()) Broadcast();
    }

    public void OnPlayerLeft(Player player)
    {
        if (IsAuthority(player)) Broadcast();
    }

    // Networking.GetInstanceOwner() returns no player in the current game build, so every
    // client picks the same authority itself: the player with the lowest network id.
    // Pass the player who is leaving as ignore, because they can still be listed in OnPlayerLeft.
    private static Player GetAuthority(Player ignore = null)
    {
        Player best = null;
        foreach (Player p in Player.GetAllPlayers())
        {
            if (p == null || p == ignore) continue;
            if (best == null || p.GetNetworkId() < best.GetNetworkId()) best = p;
        }
        return best;
    }

    private static bool IsAuthority(Player ignore = null)
    {
        Player authority = GetAuthority(ignore);
        Player me = LocalPlayer.PlayerObject;
        return authority != null && me != null && authority == me;
    }

    private void Broadcast()
    {
        using var w = new BufferWriter(8);
        w.Write(MSG_COUNT);
        w.Write(count);
        Networking.SendMessage(w, playerIds: null, SendType.Reliable);
    }

    private void HandleMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);
        if (tag != MSG_COUNT) return;
        r.Read(out int newCount);

        Player owner = GetAuthority();
        if (owner == null || sender == null || sender != owner) return;

        count = newCount;
        Refresh();
    }

    private void Refresh()
    {
        if (display != null) display.text = $"Shared clicks: {count}";
    }
}
```

Source file: `examples/06_NetworkedCounter.cs`.

## The authority pattern

The two hardest bugs in networked scripts are everyone changing the state, which leads to conflicts, divergence or last-writer-wins races, and clients without authority broadcasting noise that other clients accept.

This script avoids both by giving the state a single writer. `Networking.GetInstanceOwner()` looks like the obvious choice, but in the current game build it is a placeholder that returns no real player, so comparing it with `LocalPlayer.PlayerObject` is never true on any client. Instead every client works out the authority on its own: `GetAuthority` walks `Player.GetAllPlayers()` (the remote players plus you) and returns the one with the lowest network id. The server assigns network ids and they are the same everywhere, so every client lands on the same player without sending a message. The list order is not the same on every client, which is why the script compares ids instead of taking the first entry.

Four parts of the code depend on it:

1. Local writes are gated. `OnClicked` and `OnResetClicked` return early unless `IsAuthority()`, so clicking on any other client does nothing.
2. Incoming messages are checked. `HandleMessage` drops anything whose `sender` is not `GetAuthority()`.
3. Newcomers get the value. In `OnPlayerJoined` the authority broadcasts the current count, so the player who just arrived picks it up.
4. A handoff re-syncs. `OnPlayerLeft` calls `IsAuthority(player)` with the leaving player as `ignore`, because that player can still be listed while the event runs. The client that becomes the new authority re-broadcasts at once, so everyone converges on its value.

## Serialization with BufferWriter and BufferReader

The wire format is:

```text
[1 byte tag][4 bytes int count]
```

`BufferWriter` rents its backing array from the shared array pool, and the `using var` declaration returns it once the message is sent. `Networking.SendMessage(BufferWriter, ...)` sends only the bytes written so far (`writer.Span`). On the receiving side, `BufferReader` is a `ref struct` that reads straight from the `Span<byte>` the host passes in, without copying. [Buffer Reader and Writer](../api/buffer-reader-writer.md) documents the packing format.

The tag byte lets you grow the protocol without breaking parsers. Later messages can define `MSG_RESET = 2`, `MSG_SNAPSHOT = 3` and so on, and the handler ignores tags it does not know.

## SendType choice

Button clicks are discrete events, so `SendType.Reliable` is used to make sure every client sees every update in order. For continuous streams such as a position every frame, use `SendType.Unreliable` or `SendType.UnreliableSequenced` instead.

## Permission model

`Networking.SendMessage`, `Networking.OnReceiveMessage`, `Player.GetAllPlayers`, `Player.GetNetworkId` and `LocalPlayer.PlayerObject` run no access check and are bound for worlds and props. Outgoing traffic is rate-limited per VM, and [Networking](../networking.md) lists the limits along with send types and addressing.

## Extending it

Per-player counters need no authority at all: switch to a `Dictionary<short, int>` keyed by `Player.GetNetworkId()` and have each player broadcast their own value.

The script broadcasts to everyone when someone joins, which is cheap for one integer. With larger state, have the authority send `MSG_COUNT` only to `new short[] { player.GetNetworkId() }` in `OnPlayerJoined(Player player)`. The joiner's world may still be loading at that point, so a more reliable version has the joiner request the value from its own `Start`.

If people click quickly, add a `Time.time` debounce so rapid clicks coalesce into fewer messages. And for an optimistic UI, let other clients send an "I clicked" request to the authority, which applies it and broadcasts the result.

[Events](../events.md) documents `OnPlayerJoined`, `OnPlayerLeft` and the `Networking.OnReceiveMessage` delegate, and [Networking](../networking.md) explains the authority pattern in more detail.
