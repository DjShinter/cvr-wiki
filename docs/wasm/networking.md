---
title: Networking
description: Send byte messages between the copies of a world, prop or avatar script on other players' clients, with who receives them, reliable and unreliable delivery, size and rate limits, picking an authority, late joiners and checking what you receive.
tags: [wasm, networking]
source: "WasmScripting.WasmNetworkManager (Assembly-CSharp.dll)"
---

Every player in an instance runs their own copy of your script, and nothing a script changes is shared on its own. `Networking.SendMessage` sends bytes from your copy to the same script on other players' clients, and `Networking.OnReceiveMessage` hands your copy what the others send. What to send, who owns which piece of state and how a late joiner catches up are up to you. It works the same in worlds, props and avatars and needs no permission, with one catch for avatars described under [Avatar scripts](#avatar-scripts).

## The API

In the game the members are static on `CVR.Networking`, and `SendType` is in the `CVR` namespace too. The CCK copy that Unity compiles your scripts against keeps both in `WasmScripting` instead, so put `using CVR;` and `using WasmScripting;` at the top of a networked script and never write either namespace out in full.

```csharp
public delegate void OnReceiveMessageEvent(Player sender, Span<byte> message);
public static OnReceiveMessageEvent OnReceiveMessage;

public static void SendMessage(BufferWriter writer, short[] playerIds = null,
    SendType sendType = SendType.Unreliable, bool loopback = false);
public static void SendMessage(Span<byte> message, short[] playerIds = null,
    SendType sendType = SendType.Unreliable, bool loopback = false);

public static bool WillMessageBeDropped(int messageSize);
public static float NetworkCloggedPercentage();
public static int Ping { get; }
public static long GetServerStartTime();
public static long GetServerUptime();
public static Player GetInstanceOwner();

public enum SendType { Unreliable, UnreliableSequenced, Reliable }
```

| Member | What it does |
| --- | --- |
| `SendMessage` | Queues the bytes for the other copies. The `BufferWriter` overload sends what you wrote so far. It returns nothing and never throws for a dropped message. |
| `OnReceiveMessage` | Called once per message that arrives, with the player who sent it. |
| `WillMessageBeDropped(size)` | `true` when a message of `size` bytes is too big or would overflow the queue right now. |
| `NetworkCloggedPercentage()` | How much of the burst allowance is used, from 0 to 1. |
| `Ping` | Your ping to the game server in milliseconds. |
| `GetServerStartTime()` | Returns 0 in the current game build. |
| `GetServerUptime()` | Returns the current Unix time in milliseconds from each player's own clock in the current game build, so it is not a shared clock. |
| `GetInstanceOwner()` | A placeholder in the current game build: it returns an object that is not a real player. See [Authority patterns](#authority-patterns). |

Pack and unpack payloads with [BufferWriter and BufferReader](api/buffer-reader-writer.md). `BufferWriter.Position` is the number of bytes written; `Length` is the size of the buffer behind it, which is usually larger, so measure a message with `Position`.

## Sending and receiving

Subscribe in `Start`, unsubscribe in `OnDestroy`, and start every message with a tag byte so the receiver knows what follows:

```csharp
const byte MsgScore = 1;

void Start()  { Networking.OnReceiveMessage += OnMessage; }
void OnDestroy() { Networking.OnReceiveMessage -= OnMessage; }

void SendScore(int score)
{
    using var w = new BufferWriter(8);
    w.Write(MsgScore);
    w.Write(score);
    Networking.SendMessage(w, null, SendType.Reliable);
}

void OnMessage(Player sender, Span<byte> message)
{
    var r = new BufferReader(message);
    if (r.Remaining < 5) return;
    r.Read(out byte tag);
    if (tag != MsgScore) return;
    r.Read(out int score);
    Debug.Log("[Score] " + sender.GetUsername() + " sent " + score);
}
```

`OnReceiveMessage` is one channel for the whole content. Every behaviour in a world that subscribes gets every message the world receives, which is another reason for the tag byte. A prop or avatar has its own channel, separate from the world's.

The `message` span is only valid while your handler runs, because the memory behind it is freed when the handler returns. Read what you need right away, or keep a copy with `message.ToArray()`. If your handler throws, the exception is caught and logged, and any other handlers for that message are skipped. A message from a player your client does not know about yet is dropped before it reaches you.

## Who receives a message

A message goes to the same content on the other clients in the instance: the world's script for a world, and the copies of that one spawned prop for a prop. Two spawns of the same prop are separate and do not hear each other.

| `playerIds` | Who gets it |
| --- | --- |
| `null` or an empty array | Everyone else in the instance who has the content loaded and runs its script. |
| Network IDs from `Player.GetNetworkId()` | Only those players. Your own ID and IDs of players who are not in the instance are removed first, and if none is left the message is dropped. More than 28 IDs are sent as several copies, and each copy counts against your budget. |

A client whose Scripts content filter removed your avatar or prop script has no copy to deliver to, so it receives nothing (see [Who runs your code](runtime-lifecycle.md#who-runs-your-code)). Build the prop or avatar so it still looks and works acceptably without its script.

Your own copy does not get the message unless you pass `loopback: true`. Loopback calls your handler straight away, inside `SendMessage`, with `LocalPlayer.PlayerObject` as the sender, and it does so even when the message is dropped for everyone else.

## Reliable or unreliable

| `SendType` | Delivery in the current game build |
| --- | --- |
| `Reliable` | The game's reliable delivery. Use it for events and for state that must arrive: a button press, a round result, the state for a newcomer. |
| `Unreliable` | Unreliable: a message can be lost. Use it for frequent updates where the next one replaces the last, like a position sent several times a second. |
| `UnreliableSequenced` | Sent exactly like `Unreliable`; nothing is sequenced for you. |

If order matters for unreliable data, put a counter in each message and ignore anything older than what you already have.

## Size and rate limits

The budget belongs to each loaded copy of a content: the world, each spawned prop and each avatar has its own.

| Limit | Value | When you go over it |
| --- | --- | --- |
| Message size | 8113 bytes of payload | The message is dropped when you call `SendMessage`, with no error and no log line. |
| Sustained rate | 8 KB per second | Messages wait in the queue until there is room again. |
| Burst | 32 KB | The same: sending pauses until the allowance refills. |
| Queue | 256 KB | New messages are dropped when you call `SendMessage`, silently. |

Waiting messages keep their order, so a backlog of frequent updates also delays the reliable event queued behind it. `WillMessageBeDropped(size)` tells you in advance about the first and last rows but not about the burst; for that, watch `NetworkCloggedPercentage()` and skip non-essential updates while it is high. The queue is also cleared when you disconnect, and when the content unloads.

Keep frequent messages small and unreliable, send state when it changes rather than every frame, and split anything over about 8 KB into numbered chunks that the receiver puts back together.

## Batching and flushing

`SendMessage` only queues a message. Once per network tick (40 times a second unless the instance runs at another rate), the game sends what is queued, packing consecutive messages with the same delivery and the same targets into batches of up to about 8 KB. Each message adds 4 bytes and each batch 11 bytes of overhead, which count against the budget.

Each batch is addressed to the same content on the other clients, matched by the name of the content's root object. Worlds and props have the same root on every client, so their copies find each other.

### Avatar scripts

Avatar copies do not find each other this way in the current game build. An avatar sits under its wearer's player object, which other clients name after the wearer's user ID but the wearer's own client calls `_PLAYERLOCAL`, so the wearer's copy ends up with a different address from every other copy. Messages that the wearer's avatar sends never reach the other copies, and messages addressed to the wearer's copy never arrive. Copies on two viewers' clients do share an address and can reach each other.

Every client gives its own player object that same name, so what the wearer's copy sends does arrive somewhere: on each other client it goes to the avatar that player is wearing, if that avatar has scripts, even when it is a different avatar. An avatar script that subscribes to `OnReceiveMessage` can therefore get messages from other people's avatars. Start every avatar message with a tag only your avatar uses, check the length, and ignore anything you do not recognise. If you need networked avatar logic, put it in a prop the avatar spawns, as the [Accessory Toggle](/wasm/examples/avatar/accessory-toggle/) example does.

## Authority patterns

Shared state is easiest with one authority that writes it while everyone else only reads it. In a world the instance owner would be the obvious choice, but `Networking.GetInstanceOwner()` returns an object that is not a real player in the current game build, so `GetInstanceOwner() == LocalPlayer.PlayerObject` is false on every client. `OnInstanceOwnerChange` does not help either, because it only fires when the owner changes and nothing tells a script who the owner is before that.

What works is letting every client pick the same authority on its own. `Player.GetAllPlayers()` lists every remote player plus the local player, and network IDs are assigned by the server, so they are the same on every client. Take the player with the lowest network ID and every client agrees without sending a single message:

```csharp
static Player GetAuthority(Player ignore = null)
{
    Player best = null;
    foreach (Player p in Player.GetAllPlayers())
    {
        if (p == null || p == ignore) continue;
        if (best == null || p.GetNetworkId() < best.GetNetworkId()) best = p;
    }
    return best;
}

static bool IsAuthority(Player ignore = null)
{
    Player authority = GetAuthority(ignore);
    Player me = LocalPlayer.PlayerObject;
    return authority != null && me != null && authority == me;
}

public void OnPlayerJoined(Player player) { if (IsAuthority()) SendState(new short[] { player.GetNetworkId() }); }
public void OnPlayerLeft(Player player) { if (IsAuthority(player)) SendState(null); }
```

Gate every write on `IsAuthority()`, and on the receiving side accept state only when `sender == GetAuthority()`. In `OnPlayerLeft` the leaving player can still be listed, so pass them as `ignore`: if they were the authority, the player with the next lowest ID passes the check right away and sends what it has, which keeps everyone on the same state. The order of `GetAllPlayers()` differs between clients, so never hand out roles such as teams or turns by list position; sort or compare by network ID.

| Content | Who should be the authority | How to check |
| --- | --- | --- |
| World | The player with the lowest network ID | The helpers above. |
| Prop | The player who spawned it | `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` on the spawner's client; on receive, compare `sender` with `Prop.GetCurrentProp().GetSpawner()`. |
| Avatar | The wearer, but see the avatar catch above | `WasmUtils.GetOwnerContext()` returns `None` for avatars in the current game build, so compare `Avatar.GetCurrentAvatar().GetWearer()` with `LocalPlayer.PlayerObject`. |

Two other patterns suit some state better. When every player only writes their own entry (their score, their seat), no authority is needed: each player sends their own value, and receivers accept an entry only from the player it belongs to. When players send discrete actions ("add a point"), send them reliably to the authority, let it apply them in the order they arrive, and have it send back the result. The example at the end of the page does that.

## Late joiners

Nothing is replayed. A client that joins, or a copy of a prop that loads later, only gets messages sent after it loaded, and messages that arrive for content a client has not loaded yet are dropped. So someone has to send the current state when a newcomer appears.

In a world, the authority does it in `OnPlayerJoined`, which runs on every client already in the instance when someone joins, as the helper above shows. A prop's copy on a newcomer's client often loads a moment after the join, too late for that, so let the late copy ask: send a request from `Start` to the spawner, and have the spawner answer the sender. The prop example below does this.

## Checking what you receive

Anyone in the instance with the content loaded can send it any bytes, so treat every message as input you have to check.

| Check | Why |
| --- | --- |
| The sender | Accept shared state only from the authority or the spawner, and a player's own entry only from that player. |
| The length and the tag | `BufferReader` throws `IndexOutOfRangeException` ("Cannot read 4 byte(s) at position 1; only 0 byte(s) remain.") when a message is shorter than you expect. Check `Remaining` before reading, or wrap the reads in `try`/`catch (Exception)`. |
| Every value | Clamp numbers to the range you use and reject indexes outside your arrays. Do not allocate arrays or strings from a count in the message without a limit. |
| What a message is allowed to do | Never let a message grant something you would not give that sender. |

## Testing

A Build & Test world runs offline. The game disconnects you before it loads and puts you in a local test instance (its instance details say "You are currently in a local test instance."), so nobody else can join and nothing you send leaves your client. Test networking in the uploaded world instead.

Use two clients in the same instance, with the second on another account. Log every send and receive with the sender's network ID (`sender.GetNetworkId()`), then test the cases that break networked scripts: someone joining after the state changed, the authority leaving, a prop spawned before the second client arrived, and, for avatar scripts, whether the wearer's copy is involved at all.

## Examples

This world script keeps one shared score. Any player can press the button; the authority applies the change and sends the new score to everyone, catches newcomers up and hands over when it leaves.

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

// World script. One authority (the player with the lowest network ID) owns the score.
// Anyone can ask it to add a point; it applies the change and sends the new score to everyone.
public partial class SharedScore : WasmBehaviour
{
    const byte MsgScore = 1;      // authority -> everyone: the current score
    const byte MsgAddPoint = 2;   // anyone -> authority: please add a point

    int score;

    void Start()
    {
        Networking.OnReceiveMessage += OnMessage;
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= OnMessage;
    }

    // Wired to a button.
    [ExternallyVisible]
    public void AddPoint()
    {
        if (IsAuthority())
        {
            score++;
            SendScore(null);
            return;
        }
        Player authority = GetAuthority();
        if (authority == null) return;
        using var w = new BufferWriter(1);
        w.Write(MsgAddPoint);
        Networking.SendMessage(w, new short[] { authority.GetNetworkId() }, SendType.Reliable);
    }

    // The authority catches newcomers up. In OnPlayerLeft the leaving player can
    // still be listed, so ignore them: if they were the authority, the next one
    // takes over and sends what it has.
    public void OnPlayerJoined(Player player)
    {
        if (IsAuthority()) SendScore(new short[] { player.GetNetworkId() });
    }

    public void OnPlayerLeft(Player player)
    {
        if (IsAuthority(player)) SendScore(null);
    }

    void SendScore(short[] targets)
    {
        using var w = new BufferWriter(8);
        w.Write(MsgScore);
        w.Write(score);
        Networking.SendMessage(w, targets, SendType.Reliable);
    }

    void OnMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);
        switch (tag)
        {
            case MsgScore:
                // Only the authority may set the score, and the message must be complete.
                if (sender != GetAuthority() || r.Remaining != 4) return;
                r.Read(out int value);
                if (value >= 0) score = value;
                break;
            case MsgAddPoint:
                if (!IsAuthority() || r.Remaining != 0) return;
                score++;
                SendScore(null);
                break;
        }
    }

    static Player GetAuthority(Player ignore = null)
    {
        Player best = null;
        foreach (Player p in Player.GetAllPlayers())
        {
            if (p == null || p == ignore) continue;
            if (best == null || p.GetNetworkId() < best.GetNetworkId()) best = p;
        }
        return best;
    }

    static bool IsAuthority(Player ignore = null)
    {
        Player authority = GetAuthority(ignore);
        Player me = LocalPlayer.PlayerObject;
        return authority != null && me != null && authority == me;
    }
}
```

This prop script lets the spawner switch between child objects. Only the spawner's copy changes the state, and a copy that loads late asks the spawner for it.

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

// Prop script. The spawner decides which variant (a child object) is shown. A copy
// that loads late asks the spawner, because nothing sent before it loaded is replayed.
public partial class PropVariant : WasmBehaviour
{
    const byte MsgState = 1;    // spawner -> others: the variant index
    const byte MsgRequest = 2;  // late copy -> spawner: please send the state

    public GameObject[] variants; // children of this prop

    int index;
    bool isSpawner;

    void Start()
    {
        isSpawner = WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self;
        Networking.OnReceiveMessage += OnMessage;
        Apply();
        if (!isSpawner) AskSpawner();
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= OnMessage;
    }

    // Wired to a CVRInteractable on the prop. Only the spawner's click changes it.
    [ExternallyVisible]
    public void NextVariant()
    {
        if (!isSpawner || variants == null || variants.Length == 0) return;
        index = (index + 1) % variants.Length;
        Apply();
        SendState(null);
    }

    void AskSpawner()
    {
        Player spawner = Prop.GetCurrentProp().GetSpawner();
        if (spawner == null) return;
        using var w = new BufferWriter(1);
        w.Write(MsgRequest);
        Networking.SendMessage(w, new short[] { spawner.GetNetworkId() }, SendType.Reliable);
    }

    void SendState(short[] targets)
    {
        using var w = new BufferWriter(8);
        w.Write(MsgState);
        w.Write(index);
        Networking.SendMessage(w, targets, SendType.Reliable);
    }

    void OnMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);
        if (tag == MsgRequest && isSpawner && sender != null)
        {
            SendState(new short[] { sender.GetNetworkId() });
        }
        else if (tag == MsgState && !isSpawner && r.Remaining == 4)
        {
            Player spawner = Prop.GetCurrentProp().GetSpawner();
            if (spawner == null || sender != spawner) return;
            r.Read(out int value);
            if (variants != null && value >= 0 && value < variants.Length)
            {
                index = value;
                Apply();
            }
        }
    }

    void Apply()
    {
        if (variants == null) return;
        for (int i = 0; i < variants.Length; i++)
            if (variants[i] != null) variants[i].SetActive(i == index);
    }
}
```

The [Networked Counter](examples/06-networked-counter.md), [Turn-Based](examples/world/turn-based.md), [Networked RPG](examples/world/networked-rpg.md) and [Dice Roller](examples/prop/dice-roller.md) examples use the same patterns in larger scripts.

## Related

[BufferWriter and BufferReader](api/buffer-reader-writer.md) covers packing, [Events](events.md) lists `OnPlayerJoined` and `OnPlayerLeft`, [Prop Scripting](prop-scripting.md) covers the spawner and the other copies of a prop, and [Limits](limits.md) lists every budget in one place.
