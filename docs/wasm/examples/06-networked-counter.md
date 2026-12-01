---
title: "06: Networked Counter"
description: A shared counter across all players in an instance, with owner-authoritative networking via BufferWriter, BufferReader and Reliable SendType.
tags: [wasm, examples, networking]
source: docs/examples/06_NetworkedCounter.cs
---

TL;DR: Extends the Click Counter to share state across the instance. The instance owner is the only client that changes `count` and broadcasts it; everyone else applies `Reliable` updates from the owner. Demonstrates `Networking.SendMessage`, `Networking.OnReceiveMessage`, `BufferWriter` / `BufferReader` packing and the `OnInstanceOwnerChange` handoff.

## Scene setup (World context)

The same as [02: Click Counter](02-click-counter.md): a Canvas, one or two Buttons and a `TextMeshProUGUI` for the display. Wire the buttons to `OnClicked` and `OnResetClicked`, and add the `NetworkedCounter` component instead of `ClickCounter`.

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

The two hardest bugs in networked scripts are everyone mutating state, which leads to conflicts, divergence or last-writer-wins races, and non-authoritative clients broadcasting noise that other clients accept.

This script avoids both by making the instance owner (a property of the CVR instance, not the script) the only writer:

1. **Local writes are gated.** `OnClicked` and `OnResetClicked` return early unless `IsInstanceOwner()`. Clicking on another client does nothing.
2. **Incoming messages are verified.** `HandleMessage` drops anything whose `sender` is not the current `Networking.GetInstanceOwner()`.
3. **Handoff re-syncs.** When `OnInstanceOwnerChange` fires, the new owner re-broadcasts the current value so every client converges on it.

## Serialization with BufferWriter and BufferReader

The wire format is:

```text
[1 byte tag][4 bytes int count]
```

`BufferWriter` rents its backing array from the shared array pool, so the `using var` declaration returns it once the message is sent. `Networking.SendMessage(BufferWriter, ...)` sends only the bytes written so far (`writer.Span`). On the receiving side, `BufferReader` is a `ref struct` that reads straight from the `Span<byte>` the host passes in, without copying. See [Buffer Reader and Writer](../api/buffer-reader-writer.md).

The tag byte lets you grow the protocol without breaking parsers. Later messages can define `MSG_RESET = 2`, `MSG_SNAPSHOT = 3` and so on, and the handler ignores tags it does not know.

## SendType choice

Button clicks are discrete events, so `SendType.Reliable` makes sure every client sees every update in order. For continuous streams, such as a position every frame, use `SendType.Unreliable` or `SendType.UnreliableSequenced`.

## Permission model

`Networking.SendMessage`, `Networking.GetInstanceOwner`, `Networking.OnReceiveMessage` and `LocalPlayer.PlayerObject` run no access check and are bound for worlds and props. Outgoing traffic is rate-limited per VM; see [Networking](../networking.md) for the limits.

## Extensions to try

For per-player counters, switch to a `Dictionary<short, int>` keyed by `Player.GetNetworkId()`. Each player broadcasts their own value, so no owner authority is needed.

For a late join snapshot, have the owner send `MSG_COUNT` to `new short[] { player.GetNetworkId() }` in `OnPlayerJoined(Player player)`. The joiner's world may still be loading, so a more robust version has the joiner request the value from its own `Start`.

For throttled broadcasts, add a `Time.time` debounce so rapid clicks coalesce into fewer messages.

For an optimistic UI, let other clients send an "I clicked" request to the owner, who applies it and broadcasts the result.

## Related

See [Networking](../networking.md) for send types, limits and addressing, [Buffer Reader and Writer](../api/buffer-reader-writer.md) for the packing format, and [Events](../events.md) for `OnInstanceOwnerChange` and the `Networking.OnReceiveMessage` delegate.
