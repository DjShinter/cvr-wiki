---
title: "06: Networked Counter"
description: A counter shared by everyone in an instance, where the instance owner holds authority and sends Reliable updates packed with BufferWriter and BufferReader.
tags: [wasm, examples, networking]
source: docs/examples/06_NetworkedCounter.cs
---

This takes the Click Counter and shares its value with everyone in the instance. Only the instance owner changes `count` and broadcasts it, and every other client applies the `Reliable` updates it receives from the owner. Along the way it uses `Networking.SendMessage`, `Networking.OnReceiveMessage`, `BufferWriter` / `BufferReader` packing and the `OnInstanceOwnerChange` handoff.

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
        if (!IsInstanceOwner()) return;
        count++;
        Broadcast();
        Refresh();
    }

    [ExternallyVisible]
    public void OnResetClicked()
    {
        if (!IsInstanceOwner()) return;
        count = 0;
        Broadcast();
        Refresh();
    }

    public void OnInstanceOwnerChange(Player newOwner)
    {
        if (!IsInstanceOwner()) return;
        Broadcast();
    }

    private static bool IsInstanceOwner()
    {
        Player owner = Networking.GetInstanceOwner();
        Player me = LocalPlayer.PlayerObject;
        return owner != null && me != null && owner == me;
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

        Player owner = Networking.GetInstanceOwner();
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

This script avoids both by making the instance owner the only writer. The instance owner is a property of the CVR instance, not of the script, and three parts of the code depend on it:

1. Local writes are gated. `OnClicked` and `OnResetClicked` return early unless `IsInstanceOwner()`, so clicking on another client does nothing.
2. Incoming messages are checked. `HandleMessage` drops anything whose `sender` is not the current `Networking.GetInstanceOwner()`.
3. A handoff re-syncs. When `OnInstanceOwnerChange` fires, the new owner re-broadcasts the current value so every client converges on it.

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

`Networking.SendMessage`, `Networking.GetInstanceOwner`, `Networking.OnReceiveMessage` and `LocalPlayer.PlayerObject` run no access check and are bound for worlds and props. Outgoing traffic is rate-limited per VM, and [Networking](../networking.md) lists the limits along with send types and addressing.

## Extending it

Per-player counters need no owner authority at all: switch to a `Dictionary<short, int>` keyed by `Player.GetNetworkId()` and have each player broadcast their own value.

To give late joiners the current value, have the owner send `MSG_COUNT` to `new short[] { player.GetNetworkId() }` in `OnPlayerJoined(Player player)`. The joiner's world may still be loading at that point, so a more reliable version has the joiner request the value from its own `Start`.

If people click quickly, add a `Time.time` debounce so rapid clicks coalesce into fewer messages. And for an optimistic UI, let other clients send an "I clicked" request to the owner, who applies it and broadcasts the result.

[Events](../events.md) documents `OnInstanceOwnerChange` and the `Networking.OnReceiveMessage` delegate.
