---
title: "Avatar: Accessory Toggle"
description: "Two ways to toggle avatar accessories in the current game build: an Advanced Settings toggle with no script, or a scripted wearable prop that cycles them and keeps the viewers who run its script in sync."
tags: [wasm, examples, avatar]
source: docs/examples/avatar/AccessoryToggle.cs
---

This example shows and hides accessories (hats, glasses, a tail) on your avatar. A script placed on the avatar itself cannot do that in the current game build, so the page covers the two routes that work: an Advanced Settings toggle on the avatar with no code at all, and a prop you wear on your avatar whose script cycles the accessories with the sprint button and keeps the viewers who run its script in sync.

## Why the script is not on the avatar

Three things stop an avatar script from toggling accessories in the current game build, and any one of them would be enough on its own.

First, every call that reads or writes a Unity object fails in an avatar script, even on the avatar's own children. `GameObject.SetActive`, `Renderer.enabled` and `transform` all throw, and the message says why, for example `requires Self scope, the target object is ExternalContent.` for a write or `requires Any owner context, this script runs as None.` for a read.

Second, `WasmUtils.GetOwnerContext()` returns `None` on every client, so it cannot tell the wearer from a viewer. Comparing `Avatar.GetCurrentAvatar().GetWearer()` with `LocalPlayer.PlayerObject` does work.

Third, network messages between the wearer's copy of the avatar and everyone else's copy never arrive, in either direction. Copies on two viewers' clients can reach each other, but the wearer, who is the one who should decide, cannot.

[Avatar Context Examples](index.md#what-runs-on-an-avatar-today) lists what an avatar script can still call.

## Without a script: Advanced Settings toggle

Take this route if all you want is to show and hide things. It works for any number of accessories, needs no code, and works on the default game branch too.

1. Select the avatar root and open the `CVR Avatar` component.
2. Expand Advanced Settings and add an entry. Set its type to Toggle, give it a name such as `Hat`, and leave Default Value off if the hat should start hidden.
3. Under Autogeneration Options, add the hat to GameObject Targets.
4. Repeat for each accessory, then press Create Controller so the CCK writes the animator layers and parameters.

In game the toggle shows up in the avatar's Advanced Settings in the Quick Menu. The game syncs the parameter, so every viewer sees the same state, including players who join later. If only one accessory should show at a time, use a Dropdown entry with one option per accessory instead.

## With a script: a wearable accessory prop

Reach for a script when you want logic, for example cycling with a button, a timer or reacting to other players. A prop has everything the avatar lacks here. `WasmUtils.GetOwnerContext()` returns `Self` on the spawner's client and `Other` everywhere else, `SetActive` works on the prop's own children on every client, and every copy of the same spawned prop receives the messages the others send.

Only viewers whose Scripts content filter runs your prop's script see the selection. With the default filter that is you and your friends; everyone else has no copy of the script and sees the prop as you built it, with every accessory inactive. If players who aren't your friends should see the accessory, use the Advanced Settings toggle above.

### Scene setup (prop)

1. Make an empty GameObject as the prop root and add a `CVR Spawnable` component.
2. Put the accessories under it as children and leave them inactive. The script turns on whichever one is selected.
3. Add a `CVR Attachment` to the root. Set Attachment Type to Bone, Bone Type to Head (or the bone the accessories belong on) and a small Max Attachment Distance, so it only attaches when you hold it at that bone.
4. Add a collider and a `CVR Pickup Object` to the root so you can grab it.
5. Add a `CVR Interactable` with an action for the `OnPickupDrop` trigger whose Method Call operation calls `CVRAttachment.Attach`, and one for `OnPickupGrab` that calls `CVRAttachment.DeAttach`. [CVR Attachment](/cck/components/cvr-attachment) explains the fields.
6. Add the `AccessoryToggle` component to the root and drag the accessories into `Accessories`. `Active Index` is the accessory shown at spawn, where `-1` shows none.

Once the prop is spawned, grab it, hold it at your head and let go. From then on it follows your avatar on every client.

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

`CVRInput.GetButtonDown` is true for as long as the button is held, not only on the frame it goes down as Unity's `Input.GetButtonDown` is. In the current CCK module `CVRInput.WasPressedThisFrame` and `WasReleasedThisFrame` both return true whenever the button changes, on the press and again on the release, so a single tap would cycle twice. The script keeps last frame's state in `_wasDown` and acts only on the frame the button goes down; `CVRInput.GetButtonDown(CVRButton.Sprint) && !CVRInput.WasButtonDown(CVRButton.Sprint)` does the same without a field. The [CVR Input caveats](/wasm/api/cvr-input/#caveats-in-module-0086) cover this in more detail.

### Why only the spawner reads input

`CVRInput` always holds the input of the player at this client, so on a viewer's client a sprint press is the viewer pressing sprint. `Update` returns early unless the script runs on the spawner's client, which keeps the accessories under your control alone.

### Why verify the sender

Any client can send `MSG_SET_INDEX`. Each copy accepts it only from `Prop.GetCurrentProp().GetSpawner()`, which stops other players from changing your accessories.

### Why viewers ask for the state

A viewer who joins later loads the prop after your last broadcast and has missed it. Rather than guessing when they are ready, their copy sends `MSG_REQUEST` to the spawner from `Start`, and the spawner answers only that player. Because the request leaves from the viewer's own copy, it can only arrive once that copy is running and able to receive the answer.

## Test it

Build & Test does not spawn props in the current game build (ChilloutVR shows "Loading local test prop" and nothing appears), so upload the prop. Spawning and attaching it on your own client is enough to check that the sprint button cycles the accessories. To test the sync, join an instance with a second client (another player or a second account), and spawn and attach it on the first client. The second player must be your friend, or have the Scripts filter for props set to Show, for their client to run the prop's script.

1. Press sprint on the spawner's client. The accessory changes on both clients.
2. Press sprint on the second client. Nothing changes, because only the spawner's input counts.
3. Have the second client leave and rejoin. Their copy asks for the current accessory and shows it.

If nothing happens, open the game log (see [Game Logs](/logs/)) and look for exceptions from the script.

## Tips and common mistakes

Read the owner context once in `Start` and gate input on it. Use `Reliable` sends, since a lost cosmetic update is easy to notice and cheap to resend, and check the sender on every `MSG_SET_INDEX` and clamp the index before you use it. `[WasmSerialized]` on `activeIndex` carries the starting accessory you pick in the inspector into the game. `Cycle` is `[ExternallyVisible]`, so a `CVR Interactable` or a UI button on the prop can call it too, though only the spawner's call takes effect.

Don't move this script onto the avatar root in the current game build: `SetActive` throws, the owner check never passes and the wearer's messages never reach anyone. Toggling objects outside the prop fails as well, because a prop script can only change objects inside its own prop. Keep sends rare (the script sends only from `Cycle` and in answer to a request, never every `Update`), and keep `Debug.Log` out of code that runs every frame.

## Validator

Paste the script into the [validator](../../validator.mdx) and select the Prop context; nothing in it is world-only. If you switch to the Avatar context, the validator flags `GameObject.SetActive` as throwing, which is exactly why the script lives on a prop.

## Extending it

For named outfits, replace `int activeIndex` with an outfit number that maps to groups of children. For a gesture toggle, read `CVRInput.GripLeft` and `CVRInput.GripRight` and call `Cycle` on a combination you choose. For a sound per accessory, play a one-shot `AudioSource` child in `Apply`.

## Full source

The script is for a prop. You can also download it as [/assets/examples/avatar/AccessoryToggle.cs](/assets/examples/avatar/AccessoryToggle.cs).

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
