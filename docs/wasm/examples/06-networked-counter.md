---
title: "06: Networked Counter"
description: A counter shared by everyone in an instance, where the player with the lowest network id holds authority and sends Reliable updates packed with BufferWriter and BufferReader.
tags: [wasm, examples, networking]
source: docs/examples/06_NetworkedCounter.cs
---

This takes the Click Counter and shares its value with everyone in the instance. One player, the authority, changes `count` and sends it to everyone, and every other client applies the updates it receives from that player. Along the way it uses `Networking.SendMessage`, `Networking.OnReceiveMessage`, `BufferWriter` and `BufferReader`, and a handover when the authority leaves. It is written for a world.

## Scene setup

Set up the scene the same way as [02: Click Counter](02-click-counter.md), with a world-space Canvas, one or two Buttons and a `TextMeshProUGUI` for the display, but add the `NetworkedCounter` component instead of `ClickCounter`. Drag the label into `Display` and wire the buttons to `OnClicked` and `OnResetClicked`.

## Code

This script is for a world. It also runs in a prop.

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

You can also download it as [/assets/examples/06_NetworkedCounter.cs](/assets/examples/06_NetworkedCounter.cs).

## The authority pattern

The two classic bugs in networked scripts are everyone changing the state, which ends in conflicts and clients drifting apart, and clients that are not in charge sending updates that others accept.

This script avoids both by giving the state a single writer. `Networking.GetInstanceOwner()` looks like the obvious choice, but in the current game build it returns no real player, so comparing it with `LocalPlayer.PlayerObject` is never true on any client. Instead every client works out the authority on its own: `GetAuthority` walks `Player.GetAllPlayers()` (the remote players plus you) and returns the one with the lowest network id. The server assigns network ids and they are the same on every client, so every client lands on the same player without sending a message. The list order is not the same on every client, which is why the script compares ids instead of taking the first entry.

Four parts of the code depend on it:

1. Local writes are gated. `OnClicked` and `OnResetClicked` return early unless `IsAuthority()`, so clicking on any other client does nothing.
2. Incoming messages are checked. `HandleMessage` drops anything whose `sender` is not `GetAuthority()`. The game fills in `sender` itself, so a client cannot pretend to be someone else.
3. Newcomers get the value. `OnPlayerJoined` runs on every client when someone joins (and also on your own client when you join), and the authority sends the current count so the newcomer picks it up.
4. A handover re-syncs. `OnPlayerLeft` calls `IsAuthority(player)` with the leaving player as `ignore`, because that player can still be listed while the event runs. The client that becomes the new authority sends its count at once, so everyone converges on its value.

## Packing the message

The message is a tag byte followed by the count:

```text
[1 byte tag][4 bytes int count]
```

`BufferWriter` writes primitives into a byte buffer it rents from a shared pool, and the `using var` declaration hands the buffer back once the message is sent. `Networking.SendMessage(BufferWriter, ...)` sends only the bytes written so far. On the receiving side, `BufferReader` reads the values back in the same order from the `Span<byte>` your handler receives. Reading past the end throws `IndexOutOfRangeException`. [Buffer Reader and Writer](../api/buffer-reader-writer.md) documents the format.

The tag byte lets you grow the protocol without breaking older code. Later messages can use `MSG_RESET = 2`, `MSG_SNAPSHOT = 3` and so on, and the handler ignores tags it does not know.

## Choosing a send type

Button clicks are discrete events, so the script passes `SendType.Reliable` to make sure every client sees every update, in order. If you leave the argument out, `SendMessage` uses `SendType.Unreliable`. For continuous streams such as a position every frame, `Unreliable` or `UnreliableSequenced` is the right choice.

## Limits

All scripts in the world, or in one spawned copy of a prop, share one outgoing budget of about 8 KB per second with bursts up to 32 KB, and a message larger than 8113 bytes is dropped without an error. The sender does not receive its own message unless you pass `loopback: true`. [Networking](../networking.md) lists the limits and addressing rules.

## Where it works

Worlds and props can both use `Networking`; in a prop, each copy of the same spawned prop talks to the other copies. In an avatar the wearer's messages never reach the other players in the current game build ([Avatar Context Examples](avatar/index.md)).

## Test it

Build & Test only loads the world on your own client, so upload the world and join the same instance from two clients (another player or a second account).

1. Click on both clients. Only one of them, the authority, changes the number, and both labels show the same value.
2. Have a third player join, or rejoin with the second client. The newcomer's label shows the current count right away.
3. Have the authority leave. The remaining client becomes the authority, keeps the count, and its clicks now work.

If the labels disagree, look in each client's game log ([Game Logs](/logs/)) for exceptions in `HandleMessage`.

## Extending it

Per-player counters need no authority at all: switch to a `Dictionary<short, int>` keyed by `Player.GetNetworkId()` and have each player send their own value.

The script sends to everyone when someone joins, which is cheap for one integer. With larger state, have the authority send `MSG_COUNT` only to `new short[] { player.GetNetworkId() }` in `OnPlayerJoined(Player player)`. The joiner's world may still be loading at that point, so a more reliable version has the joiner ask for the value from its own `Start`.

If people click quickly, add a `Time.time` debounce so rapid clicks turn into fewer messages. To let everyone click, have other clients send an "I clicked" request to the authority, which applies it and sends the result.

[Events](../events.md) documents `OnPlayerJoined`, `OnPlayerLeft` and the `Networking.OnReceiveMessage` delegate, and [Networking](../networking.md) explains the authority pattern in more detail.
