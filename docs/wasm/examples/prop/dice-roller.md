---
title: "Prop: Dice Roller"
description: A dice roller prop where the spawner rolls and everyone in the instance sees the same result.
tags: [wasm, examples, prop]
source: docs/examples/prop/DiceRoller.cs
---

This is a die prop with a configurable number of sides, and a compact example of how to keep a prop's state the same for everyone. Only the spawner can roll. Results go out over `Reliable`, and every viewer accepts only messages whose sender is the prop's spawner. A viewer whose copy of the prop loads later asks the spawner for the current face. Spawner detection uses `WasmUtils.GetOwnerContext()`.

## Scene setup (prop root)

You need a prop root GameObject with a `DiceRoller` component, a `TextMeshProUGUI` child for `faceLabel` that shows the rolled number, and optionally a `statusLabel` TMP for feedback.

Add a `Button` whose `OnClick ()` calls `Roll()`, or a `CVRInteractable` whose `MethodCall` operation does. `Roll` is `public` and `[ExternallyVisible]`, which UnityEvent targets need ([Unity Events Rewiring](../../unity-events-rewiring.md) explains why).

## Code highlights

```csharp
[ExternallyVisible]
public void Roll()
{
    if (!IsSpawner()) { SetStatus("only the spawner can roll"); return; }
    int face = UnityEngine.Random.Range(1, Mathf.Max(2, sides + 1));
    ApplyResult(face);
    SendResult(face, null);
}

private bool IsSpawner()
{
    // Ownership context is "Self" on the spawner's client for prop VMs.
    return WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self;
}
```

`UnityEngine.Random` is written out in full because `using System;` also brings `System.Random` into scope.

## Message protocol

| Tag | Name | From, to | Payload |
| --- | --- | --- | --- |
| 1 | `MSG_RESULT` | spawner to everyone, or to one requester | `int` face |
| 2 | `MSG_REQUEST` | viewer to spawner | none |

## Why spawner-authoritative

A prop lives in every viewer's scene, but only the spawner should change its state. If every client rolled on its own, everyone would see a different number. Letting only the spawner roll and broadcasting the result gives everyone the same view, and checking the sender on receive stops other players from faking a roll.

## Late viewer re-sync

A viewer who joins the instance after a roll loads the prop later than the spawner, so the broadcast happened before their VM existed. Rather than guess when the viewer is ready, the viewer asks. In `Start`, a non-spawner sends `MSG_REQUEST` to the spawner's network id, and the spawner answers with `MSG_RESULT` addressed only to that sender. Because the request is sent from the viewer's own VM, it can only arrive once the viewer is ready to receive the answer.

## Tips and common mistakes

Check for the spawner with `WasmUtils.GetOwnerContext()`, and on every inbound `MSG_RESULT` verify the sender against `Prop.GetCurrentProp().GetSpawner()`. Skipping that check on any message that changes state lets other players change it. Validate the payload too: the handler drops faces outside `1..sides`. `Reliable` is the right send type for discrete events like rolls, and a roll is user-driven, so send once per roll rather than every `Update`. When you answer a request, address the reply with `new short[] { sender.GetNetworkId() }` instead of broadcasting it.

`prop.Destroy()` requires owner context `Self`, so it throws on a viewer's client; only the spawner's VM may call it.

Watch the bounds of `Random.Range`. The int overload includes `min` and excludes `max`, so `Random.Range(1, 7)` returns 1 to 6, which is why the example uses `sides + 1`.

## Validator

Paste `DiceRoller.cs` into the [validator](../../validator.mdx) and select the **Prop** context. The script uses nothing world-only, so it also passes under **World**.

## Extending it

| Extension | How |
| --- | --- |
| Multi-die roller | Roll N dice and send the results as a `byte[]`. `BufferWriter.Write(byte[])` adds the length for you. |
| Physics die | Replace the click roll with a physical die and read the top face when it comes to rest. |
| Flip animation | Cycle the face label for 200 ms before showing the result. |
| Roll history | Keep the last 10 results in a ring buffer and show them in a second label. |

## Full source

```csharp
using System;
using TMPro;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class DiceRoller : WasmBehaviour
{
    public TextMeshProUGUI faceLabel;
    public TextMeshProUGUI statusLabel;
    public int sides = 6;

    [WasmSerialized] private int lastRoll = 0;

    private const byte MSG_RESULT = 1;
    private const byte MSG_REQUEST = 2;

    void Start()
    {
        Networking.OnReceiveMessage += HandleMessage;
        Refresh();
        // A viewer whose copy of the prop just loaded asks the spawner for the current face.
        if (!IsSpawner()) RequestState();
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= HandleMessage;
    }

    // Called from a Unity Button.onClick on the prop.
    [ExternallyVisible]
    public void Roll()
    {
        if (!IsSpawner()) { SetStatus("only the spawner can roll"); return; }
        int face = UnityEngine.Random.Range(1, Mathf.Max(2, sides + 1));
        ApplyResult(face);
        SendResult(face, null);
    }

    private void ApplyResult(int face)
    {
        lastRoll = face;
        Refresh();
        SetStatus($"rolled {face}");
    }

    private void SendResult(int face, short[] targets)
    {
        using var w = new BufferWriter(8);
        w.Write(MSG_RESULT);
        w.Write(face);
        Networking.SendMessage(w, targets, SendType.Reliable);
    }

    private void RequestState()
    {
        Player spawner = GetSpawner();
        if (spawner == null) return;
        using var w = new BufferWriter(4);
        w.Write(MSG_REQUEST);
        Networking.SendMessage(w, new short[] { spawner.GetNetworkId() }, SendType.Reliable);
    }

    private void HandleMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1 || sender == null) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);

        if (tag == MSG_REQUEST)
        {
            // Only the spawner answers, and only to the player who asked.
            if (IsSpawner() && lastRoll > 0) SendResult(lastRoll, new short[] { sender.GetNetworkId() });
            return;
        }

        if (tag != MSG_RESULT) return;

        // Accept results only from the prop's spawner.
        Player spawner = GetSpawner();
        if (spawner == null || sender != spawner) return;

        r.Read(out int face);
        if (face < 1 || face > sides) return;
        ApplyResult(face);
    }

    private static Player GetSpawner()
    {
        Prop current = Prop.GetCurrentProp();
        return current != null ? current.GetSpawner() : null;
    }

    private bool IsSpawner()
    {
        // Ownership context is "Self" on the spawner's client for prop VMs.
        return WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self;
    }

    private void Refresh()
    {
        if (faceLabel != null) faceLabel.text = lastRoll > 0 ? $"{lastRoll}" : "-";
    }

    private void SetStatus(string s)
    {
        if (statusLabel != null) statusLabel.text = s;
    }
}
```

## Related

[Prop context](/wasm/examples/prop/) has the capability overview, [Events](../../events.md#prop-events) the prop event signatures, and [Networking](../../networking.md) the details of `SendType` and addressing.
