---
title: Networking
description: How CVR WASM scripts send byte messages to other players, and how the game batches, budgets and drops them.
tags: [wasm, networking]
source: "WasmScripting.WasmNetworkManager (Assembly-CSharp.dll)"
---

`Networking.SendMessage` is how a script talks to its copies on other clients. It queues a byte payload for every other player, or for a list of player network IDs, and CVR packs each VM's queue into mod network messages once per network tick. Each VM gets 8 KB/s sustained, a 32 KB burst and a 256 KB queue, and a single message has to stay under 8113 bytes.

The API is in both linkers, so worlds, props and avatars can all call it. Avatars have a catch in the current game build: messages from the wearer's copy of an avatar never reach the other copies (see [Batching and flushing](#batching-and-flushing)).

## Guest API

The guest side is `WasmScripting.Networking` (`WasmScripting.Networking`):

```csharp
public delegate void OnReceiveMessageEvent(Player sender, Span<byte> message);
public static OnReceiveMessageEvent OnReceiveMessage;

public static void SendMessage(BufferWriter writer, short[] playerIds = null,
    SendType sendType = SendType.Unreliable, bool loopback = false);
public static void SendMessage(Span<byte> message, short[] playerIds = null,
    SendType sendType = SendType.Unreliable, bool loopback = false);

public static bool WillMessageBeDropped(int messageSize);
public static float NetworkCloggedPercentage();
public static Player GetInstanceOwner();
public static int Ping { get; }
public static long GetServerStartTime();
public static long GetServerUptime();
```

Payloads are usually packed with [BufferWriter and BufferReader](api/buffer-reader-writer.md).

## Host imports

All of these live in module `CVR` and come from `NetworkingBindings`. None of them call `CheckAccess`.

| Import | Shape | Notes |
| --- | --- | --- |
| `Networking_fn_SendMessage_1` | `(msgPtr, msgLen, idsPtr, idsLen, sendType)` | `ids` is an array of `short` network IDs; length 0 broadcasts |
| `Networking_fn_WillMessageBeDropped_1` | `(size) -> i32` | see [Size budget](#size-budget) |
| `Networking_fn_NetworkCloggedPercentage_1` | `() -> f32` | `bytesSent / 32768` |
| `Networking_fn_GetInstanceOwner_1` | `() -> i64` | placeholder that returns the raw handle `0` in this build, so the guest gets a `Player` wrapper that is not a real player; see [Authority patterns](#authority-patterns) for what to use instead |
| `Networking_get_Ping_1` | `() -> i32` | ping in ms from the game server connection |
| `Networking_fn_GetServerStartTime_1` | `() -> i64` | returns 0 in this build |
| `Networking_fn_GetServerUptime_1` | `() -> i64` | current Unix time in ms minus the start time, so it is just the current time in this build |

The host never sees the `loopback` flag. It is handled inside the guest module.

## Delivery modes

The modes come from the `SendType` enum:

```csharp
public enum SendType { Unreliable, UnreliableSequenced, Reliable }
```

The host only tells reliable and unreliable apart. `Reliable` goes out with reliable delivery and the other two both go out unreliable. Use `Reliable` for discrete events (a lap finished, a button pressed) and `Unreliable` for frequent state where only the latest value matters, and add your own sequence number if order matters for unreliable data.

## Sending

`WasmNetworkManager.SendMessage` drops the message silently in four cases: the client cannot send right now (`TempNetworkManager.CanSendMessage()` is false), the payload plus 15 bytes of headers is over 8128 bytes, the VM's queue would go past 262144 bytes, or a target list was given and none of its IDs is a known remote player.

Your own client ID is stripped from target lists, and a list longer than 28 players is split into several queued copies of the message.

## Batching and flushing

`FlushMessages` runs in Unity's `Initialization` player-loop phase and does the following for each VM:

1. Drains the sent-bytes counter at 8192 bytes per second.
2. Waits until the next flush time, `1 / MetaPort.SystemTickRate` seconds after the last one.
3. Clears the whole queue if the client cannot send.
4. Packs consecutive queued messages with the same reliability and the same targets into one batch, up to 8128 bytes (11 bytes batch header plus 4 bytes per message).
5. Holds the batch back if it would push the counter above 32768 billed bytes, and stops for this tick.

Each batch carries the VM's `NetworkId` and is delivered only to the VM with the same ID on other clients. The ID is a hash of the name of the content's root object (`ABI_RC.Systems.WasmScripting.WasmScriptingBridge` in `Assembly-CSharp.dll`). Worlds and props have the same root name on every client, so their copies match up.

Avatars do not match in the current game build, and this catches people out. An avatar's root is the player object it sits under. On other clients that object is named after the wearer's user ID, but on the wearer's own client it is `_PLAYERLOCAL`, and by the time the avatar loads its tag has already changed from `Player` to `LocalPlayer`, so the user ID branch is never taken. The wearer's copy ends up with a different ID from every other copy. Messages the wearer's avatar sends are dropped by other clients (or reach the receiver's own avatar script, if it has one), and messages addressed to the wearer's copy never arrive. Copies on two viewers' clients do share an ID and can reach each other. If you need networked avatar logic, put it in an attached prop instead, as the [Accessory Toggle](/wasm/examples/avatar/accessory-toggle/) example does.

## Receiving

On the receiving client the game looks up the VM by `NetworkId`, resolves the sender to a `Player`, and calls the guest export `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` once per message. That export raises `Networking.OnReceiveMessage` in the guest:

```csharp
void Start()
{
    Networking.OnReceiveMessage += (sender, message) => {
        var reader = new BufferReader(message);
        reader.Read(out int score);
    };
}
```

Messages from a player the receiver does not know about yet are ignored.

## Size budget

The constants in `WasmNetworkManager` are:

| Constant | Value | Meaning |
| --- | --- | --- |
| `MaxBytesPerSecond` | 8192 | Sustained rate per VM |
| `MaxBytesSendSpike` | 32768 | Burst ceiling for the sent-bytes counter |
| `MaxBytesQueued` | 262144 | Queue ceiling per VM |
| `MaxBatchBytes` | 8128 | Largest batch; largest single payload is 8113 bytes |

`WillMessageBeDropped(size)` returns true when the queue would overflow or when `size + 15 > 8128`. It does not look at the burst counter. For that, check `NetworkCloggedPercentage()` and back off while it stays high (the value is not clamped to 1, so it can go above it).

In practice this comes down to keeping frequent messages small and unreliable, splitting anything over about 8 KB into tagged chunks that the receiver reassembles, and skipping non-essential updates while `NetworkCloggedPercentage()` is climbing.

## Addressing

Players are addressed by the `short` network ID from `Player.GetNetworkId()`, and you can enumerate them with `Player.GetAllPlayers()` or `Player.GetRemotePlayers()`. An empty or null ID list broadcasts to every other player in the instance. The sender does not get its own message back unless you pass `loopback: true`.

## Authority patterns

The simplest pattern is a single authority who writes the shared state while everyone else only reads it. The obvious candidate in a world is the instance owner, but `Networking.GetInstanceOwner()` is a placeholder in the current game build. The host function in `WasmScripting.NetworkingBindings` (`Assembly-CSharp.dll`) returns the raw handle `0`, so the guest gets a `Player` wrapper that is not a real player, and `GetInstanceOwner() == LocalPlayer.PlayerObject` is never true on any client. `OnInstanceOwnerChange` does not help either, because it only fires when the owner changes and nothing tells a script who the owner is before that.

What works is letting every client pick the same authority on its own. `Player.GetAllPlayers()` lists the remote players plus the local player, and network ids are assigned by the server, so they are the same on every client. Take the player with the lowest network id and every client agrees without sending a single message:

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

public void OnPlayerJoined(Player player) { if (IsAuthority()) Broadcast(); }
public void OnPlayerLeft(Player player) { if (IsAuthority(player)) Broadcast(); }
```

Gate every local write on `IsAuthority()`, and on the receiving side accept state only when `sender == GetAuthority()`. `OnPlayerJoined` is where the authority sends the current state to the newcomer. In `OnPlayerLeft` the leaving player can still be listed by `GetAllPlayers()`, so pass them as `ignore`: if they were the authority, the player with the next lowest id passes the check right away and rebroadcasts what it has, which keeps everyone on the same state. `GetAllPlayers()` returns players in a different order on each client, so never use the list position to assign roles such as teams or turn order. Sort or compare by network id instead. The [Networked Counter](examples/06-networked-counter.md), [Turn-Based](examples/world/turn-based.md) and [Networked RPG](examples/world/networked-rpg.md) examples use this pattern in full.

In a prop you don't need any of this, because the spawner is the natural owner. Check for it with `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`, and on the receiving side compare the sender with `Prop.GetCurrentProp().GetSpawner()`.

The second pattern is for every player to write only their own state. It is cheap but racy, so include a timestamp or sequence number. The third is to send discrete actions reliably and let every client apply them itself.

Whichever you pick, remember that prop and avatar scripts run on every client that has the content loaded. In a prop, check `WasmUtils.GetOwnerContext()` if only the spawner should send. In an avatar that call returns `None` in the current game build, so compare `Avatar.GetCurrentAvatar().GetWearer()` with `LocalPlayer.PlayerObject` instead.

## Props

Nothing in the networking path is specific to props in the current game build. A prop VM uses the same `WasmScripting.WasmNetworkManager` code and the same constants as a world VM, and since none of the imports run an access check, the spawner's copy and every viewer's copy can all send.

| Question | Answer in the current game build |
| --- | --- |
| Budget | Per VM, so per loaded prop instance: 8192 bytes per second sustained, 32768 bytes burst, 262144 bytes queued, 8113 bytes per message |
| Who receives | Copies of the same prop instance on other clients (the batch carries the VM's `NetworkId`, a hash of the content root's name) |
| Late joiners | Nothing is replayed. The host keeps no history, so a copy that loads later only sees messages sent after it loaded. Ask the spawner for state in `Start` |
| Moving the prop | The game's own prop sync is a separate system that does not go through `WasmNetworkManager` and does not use this budget. Whether a root moved only by script is picked up by it is unconfirmed: authors report it syncs when the prop also runs a `CVRParameterStream` on the spawner, so test it before relying on it |
| Silent drops | `SendMessage` returns without an error when the client cannot send, the message is over 8113 bytes, the queue would pass 262144 bytes, or every listed player ID is yourself or unknown. On a disconnect the queue is cleared |

Since every copy can send, gate authoritative messages on `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` and, on the receiving side, compare the sender with `Prop.GetCurrentProp().GetSpawner()`. The [Dice Roller](examples/prop/dice-roller.md) example does both.

## Source

| Source | Contents |
| --- | --- |
| `NetworkingBindings` | Host imports |
| `WasmNetworkManager` | Queue, batching, budgets, receive path |
| `SendType` | Delivery modes |
| `WasmScripting.Networking` | Guest API |

## Related

[BufferWriter and BufferReader](api/buffer-reader-writer.md) covers packing payloads, [Events](events.md) lists `OnPlayerJoined` and `OnPlayerLeft`, which drive the authority handoff, and [Limits](limits.md) lists every budget in one place.
