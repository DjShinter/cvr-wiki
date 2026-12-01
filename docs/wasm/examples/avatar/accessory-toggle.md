---
title: "Avatar: Accessory Toggle"
description: "Two ways to toggle avatar accessories in the current game build: an Advanced Settings toggle with no script, or a scripted wearable prop that cycles them and keeps every viewer in sync."
tags: [wasm, examples, avatar]
source: docs/examples/avatar/AccessoryToggle.cs
---

In the current game build a script on the avatar itself cannot show or hide anything, so this example toggles accessories in the two ways that do work today. Without code, an Advanced Settings toggle on the `CVR Avatar` component switches the accessory and the game syncs it. With code, the accessories live in a prop that attaches to your avatar: the spawner cycles them with the sprint button, the choice goes out over `Reliable`, and a viewer whose copy loads later asks the spawner for the current state.

## Why the script is not on the avatar

Three things stop an avatar script from toggling accessories in the current game build, and any one of them would be enough on its own.

First, an avatar root gets no owner context, so every member that runs an access check throws `WasmAccessDeniedException`. `GameObject.SetActive`, `Renderer.enabled` and `transform` are all checked, which means the script cannot change its own children.

Second, `WasmUtils.GetOwnerContext()` returns `None` on every client, so the script cannot use it to tell the wearer from a viewer. Comparing `Avatar.GetCurrentAvatar().GetWearer()` with `LocalPlayer.PlayerObject` does work, because neither call runs an access check.

Third, messages from the wearer never reach the other copies of the avatar. Each VM gets a network ID from its root object's name. On every other client, your avatar sits under a player object named after your user ID, but on your own client it sits under `_PLAYERLOCAL`, so your copy ends up with a different ID from everyone else's. Batches the wearer sends carry that ID and are dropped by every other client, or reach the receiver's own avatar script if it has one. Viewers can still reach each other, because their copies share an ID.

The [Avatar Context Examples](index.md#current-state-on-402-preview3-wasm44) page lists every call that does run in an avatar.

## Without a script: Advanced Settings toggle

This is the route to take if all you want is to show and hide things. It works for any number of accessories and needs no code.

Select the avatar root and open the `CVR Avatar` component. Expand **Advanced Settings** and add an entry, set its type to **Toggle**, give it a name such as `Hat`, and leave **Default Value** off if the hat should start hidden. Under **Autogeneration Options**, add the hat to **GameObject Targets**. Repeat for each accessory, then press **Create Controller** so the CCK writes the animator layers and parameters.

In game the toggle shows up in the avatar's Advanced Settings in the Quick Menu. The game syncs the parameter, so every viewer sees the same state, including players who join later. If only one accessory should show at a time, use a **Dropdown** entry with one option per accessory instead.

## With a script: a wearable accessory prop

Reach for a script when you want logic, for example cycling with a button, a timer or reacting to other players. A prop has everything the avatar lacks here: it gets owner context `Self` on the spawner's client and `Other` elsewhere, `SetActive` works on the prop's own children on every client, and every copy of the prop shares one network ID.

### Scene setup (prop hierarchy)

Make an empty root with a `CVR Spawnable` component and put the accessories (hats, glasses, a tail) under it as children. Leave them inactive at upload time, since the script turns on whichever index is active. Add a `CVR Attachment` to the root, set **Attachment Type** to Bone and **Bone Type** to Head (or the bone the accessories belong on), and give it a collider and a `CVR Pickup Object` so you can grab it and drop it onto that bone. Then add the `AccessoryToggle` component to the root and fill `accessories[]`.

Once the prop is spawned, grab it and hold it at the bone to attach it. From then on it follows your avatar on every client.

### Code highlights

```csharp
void Update()
{
    if (!_isSpawner) return;
    // Detect the press from this frame and the last, see the note below.
    bool down = CVRInput.GetButtonDown(CVRButton.Sprint);
    if (down && !_wasDown) Cycle();
    _wasDown = down;
}

private void HandleMessage(Player sender, Span<byte> message)
{
    if (message.Length < 1 || sender == null) return;
    var r = new BufferReader(message);
    r.Read(out byte tag);
    if (tag == MSG_REQUEST)
    {
        if (_isSpawner) SendIndex(activeIndex, new short[] { sender.GetNetworkId() });
        return;
    }
    if (tag != MSG_SET_INDEX) return;
    Player spawner = GetSpawner();
    if (spawner == null || sender != spawner) return;
    r.Read(out int idx);
    Apply(idx);
}
```

### Why the press is detected by hand

In the current CCK module `WasPressedThisFrame` and `WasReleasedThisFrame` both return true whenever the button changes, on the press and again on the release, so a single tap would cycle twice. The script keeps last frame's state in `_wasDown` and acts only on the frame the button goes down. The [CVR Input caveats](/wasm/api/cvr-input/#caveats-in-module-0086) cover this in more detail.

### Why only the spawner reads input

In every VM, `CVRInput` holds the input of the user at this client, so on a viewer's client a sprint press is the viewer pressing sprint. `Update` returns early unless the owner context is `Self`, which is only true on the spawner's client, and that is what keeps the accessories under your control alone.

### Why verify the sender

Any client can send `MSG_SET_INDEX`. Each copy accepts it only from `Prop.GetCurrentProp().GetSpawner()`, which stops other players from changing your accessories.

### Why viewers ask for the state

A viewer who joins later loads the prop after your last broadcast and has missed it. Rather than guessing when they are ready, their copy sends `MSG_REQUEST` to the spawner from `Start`, and the spawner answers only that player. Because the request leaves from the viewer's own VM, it can only arrive once that VM is able to receive the answer.

## Tips and common mistakes

Read the owner context once in `Start` and gate input on it. Use `Reliable` sends, since a lost cosmetic update is easy to notice and cheap to resend, and check the sender on every `MSG_SET_INDEX` and clamp the index before you use it. `[WasmSerialized]` on `activeIndex` carries the starting accessory you pick in the inspector into the runtime. `Cycle` is `[ExternallyVisible]`, so a `CVR Interactable` or a UI button on the prop can call it too, though only the spawner's call takes effect.

Don't move this script onto the avatar root in the current game build: `SetActive` throws, the owner check never passes and the wearer's messages are dropped. Toggling objects outside the prop fails as well, because the scope check rejects them. Keep sends rare (the script sends only from `Cycle` and in answer to a request, never every `Update`), and keep `Debug.Log` out of hot paths, since each log is a host call.

## Validator

Paste the script into the [validator](../../validator.mdx) and select the **Prop** context; nothing in it is world-only. If you switch to the **Avatar** context, the validator flags `GameObject.SetActive` as throwing, which is exactly why the script lives on a prop.

## Extending it

For named outfits, replace `int activeIndex` with an outfit number that maps to groups of children. For a gesture toggle, read `CVRInput.GripLeft` and `CVRInput.GripRight` and call `Cycle` on a combination you choose. For a sound per accessory, play a one-shot `AudioSource` child in `Apply`.

## Full source

```csharp
using System;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class AccessoryToggle : WasmBehaviour
{
    public GameObject[] accessories;

    [WasmSerialized] private int activeIndex = -1;

    private const byte MSG_SET_INDEX = 1;
    private const byte MSG_REQUEST = 2;

    private bool _isSpawner;
    private bool _wasDown;

    void Start()
    {
        // Self on the spawner's client, Other on every viewer.
        _isSpawner = WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self;
        Networking.OnReceiveMessage += HandleMessage;
        Apply(activeIndex);
        // A viewer whose copy of the prop just loaded asks the spawner for the current accessory.
        if (!_isSpawner) RequestState();
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= HandleMessage;
    }

    void Update()
    {
        if (!_isSpawner) return;
        // WasPressedThisFrame also fires on release in the current module, so detect the press here.
        bool down = CVRInput.GetButtonDown(CVRButton.Sprint);
        if (down && !_wasDown) Cycle();
        _wasDown = down;
    }

    [ExternallyVisible]
    public void Cycle()
    {
        if (!_isSpawner || accessories == null || accessories.Length == 0) return;
        int next = activeIndex + 1;
        if (next >= accessories.Length) next = -1; // -1 means nothing is shown
        Apply(next);
        SendIndex(next, null);
    }

    private void Apply(int idx)
    {
        if (accessories == null) return;
        if (idx < -1 || idx >= accessories.Length) return;
        activeIndex = idx;
        for (int i = 0; i < accessories.Length; i++)
        {
            if (accessories[i] != null) accessories[i].SetActive(i == idx);
        }
    }

    private void SendIndex(int idx, short[] targets)
    {
        using var w = new BufferWriter(8);
        w.Write(MSG_SET_INDEX);
        w.Write(idx);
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
            if (_isSpawner) SendIndex(activeIndex, new short[] { sender.GetNetworkId() });
            return;
        }

        if (tag != MSG_SET_INDEX) return;

        // Accept changes only from the prop's spawner.
        Player spawner = GetSpawner();
        if (spawner == null || sender != spawner) return;

        r.Read(out int idx);
        Apply(idx);
    }

    private static Player GetSpawner()
    {
        Prop current = Prop.GetCurrentProp();
        return current != null ? current.GetSpawner() : null;
    }
}
```

## Related

[Avatar Context Examples](/wasm/examples/avatar/) lists what avatar scripts can call today, and the [Prop Scripting Guide](/wasm/prop-scripting/) covers prop input and ownership. The [Dice Roller](/wasm/examples/prop/dice-roller/) uses the same request based sync. For the input read and write rules see [CVR Input](../../api/cvr-input.md), and for the access model see [Permissions](../../permissions.md).
