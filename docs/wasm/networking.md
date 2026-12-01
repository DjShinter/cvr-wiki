---
title: Networking
description: CVR WASM networking with SendType modes, player ID addressing, batching, budgets and congestion probes.
tags: [wasm, networking]
source: "WasmScripting.WasmNetworkManager (Assembly-CSharp.dll)"
---

TL;DR: `Networking.SendMessage` queues a byte payload for all other players or a list of player network IDs. CVR batches each VM's queue into mod network messages once per network tick, with an 8 KB/s sustained budget, a 32 KB burst and a 256 KB queue. A single message must stay under 8113 bytes. The API is in both linkers, so worlds, props and avatars can call it, but in the current game build messages from the wearer's copy of an avatar never reach the other copies (see [Batching and flushing](#batching-and-flushing)).

## Guest API

`WasmScripting.Networking` (`WasmScripting.Networking`):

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

Pack payloads with [BufferWriter and BufferReader](api/buffer-reader-writer.md).

## Host imports

All in module `CVR`, from `NetworkingBindings`. None of them call `CheckAccess`.

| Import | Shape | Notes |
| --- | --- | --- |
| `Networking_fn_SendMessage_1` | `(msgPtr, msgLen, idsPtr, idsLen, sendType)` | `ids` is an array of `short` network IDs; length 0 broadcasts |
| `Networking_fn_WillMessageBeDropped_1` | `(size) -> i32` | see [Size budget](#size-budget) |
| `Networking_fn_NetworkCloggedPercentage_1` | `() -> f32` | `bytesSent / 32768` |
| `Networking_fn_GetInstanceOwner_1` | `() -> i64` | placeholder that returns the raw handle `0` in this build, not a looked-up `Player` |
| `Networking_get_Ping_1` | `() -> i32` | ping in ms from the game server connection |
| `Networking_fn_GetServerStartTime_1` | `() -> i64` | returns 0 in this build |
| `Networking_fn_GetServerUptime_1` | `() -> i64` | current Unix time in ms minus the start time, so it is just the current time in this build |

The `loopback` flag is handled inside the guest module, not by the host.

## Delivery modes

`SendType`:

```csharp
public enum SendType { Unreliable, UnreliableSequenced, Reliable }
```

The host only distinguishes reliable from unreliable: `Reliable` is sent with reliable delivery, the other two with unreliable delivery. Use `Reliable` for discrete events (a lap finished, a button pressed) and `Unreliable` for frequent state where only the latest value matters. Add your own sequence number if order matters for unreliable data.

## Sending

`WasmNetworkManager.SendMessage` drops the message without an error when the client cannot send right now (`TempNetworkManager.CanSendMessage()` is false), when the payload plus 15 bytes of headers exceeds 8128 bytes, when the VM's queue would exceed 262144 bytes, or when a target list was given but none of the IDs is a known remote player.

Your own client ID is removed from target lists. Target lists longer than 28 players are split into several queued copies of the message.

## Batching and flushing

`FlushMessages` runs in Unity's `Initialization` player-loop phase. Per VM it:

1. Drains the sent-bytes counter at 8192 bytes per second.
2. Waits until the next flush time, `1 / MetaPort.SystemTickRate` seconds after the last one.
3. Clears the whole queue if the client cannot send.
4. Packs consecutive queued messages with the same reliability and the same targets into one batch, up to 8128 bytes (11 bytes batch header plus 4 bytes per message).
5. Holds the batch back if it would push the counter above 32768 billed bytes, and stops for this tick.

Each batch carries the VM's `NetworkId`, so it is delivered only to the VM with the same ID on other clients. The ID is a hash of the name of the content's root object (`ABI_RC.Systems.WasmScripting.WasmScriptingBridge` in `Assembly-CSharp.dll`). A world and a prop have the same root name on every client, so their copies match.

Avatars do not match in the current game build. An avatar's root is the player object it sits under. On other clients that object is named after the wearer's user ID, but on the wearer's own client it is `_PLAYERLOCAL`, and its tag has already changed from `Player` to `LocalPlayer` when the avatar loads, so the user ID branch is never taken. The wearer's copy therefore gets a different ID from every other copy. Messages the wearer's avatar sends are dropped by other clients, or reach the receiver's own avatar script if it has one, and messages to the wearer's copy never arrive. Copies on two viewers' clients share an ID and can reach each other. Put networked avatar logic in an attached prop instead, as the [Accessory Toggle](/wasm/examples/avatar/accessory-toggle/) example does.

## Receiving

The receiving client looks up the VM by `NetworkId`, resolves the sender to a `Player`, and calls the guest export `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` once per message. The guest invokes `Networking.OnReceiveMessage`:

```csharp
void Start()
{
    Networking.OnReceiveMessage += (sender, message) => {
        var reader = new BufferReader(message);
        reader.Read(out int score);
    };
}
```

Messages from players the receiver does not know yet are ignored.

## Size budget

From `WasmNetworkManager`:

| Constant | Value | Meaning |
| --- | --- | --- |
| `MaxBytesPerSecond` | 8192 | Sustained rate per VM |
| `MaxBytesSendSpike` | 32768 | Burst ceiling for the sent-bytes counter |
| `MaxBytesQueued` | 262144 | Queue ceiling per VM |
| `MaxBatchBytes` | 8128 | Largest batch; largest single payload is 8113 bytes |

`WillMessageBeDropped(size)` returns true when the queue would overflow or when `size + 15 > 8128`. It does not check the burst counter; use `NetworkCloggedPercentage()` for that, and back off while it stays high. The value is not clamped to 1.

Rules of thumb:

1. Keep frequent messages small and send them unreliable.
2. Split anything over about 8 KB into tagged chunks and reassemble on the receiver.
3. Watch `NetworkCloggedPercentage()` and skip non-essential updates when it rises.

## Addressing

Players are addressed by `short` network IDs from `Player.GetNetworkId()`. Enumerate players with `Player.GetAllPlayers()` or `Player.GetRemotePlayers()`. An empty or null ID list broadcasts to every other player in the instance; the sender does not receive its own message unless you pass `loopback: true`.

## Authority patterns

**Owner writes.** In a world, pick one authoritative sender and handle handoff in `OnInstanceOwnerChange`. `Networking.GetInstanceOwner()` is a placeholder in this game build (it returns the raw handle `0`), so do not compare it with `LocalPlayer.PlayerObject` yet. In a prop, the spawner is the natural owner: check `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`.

**Everyone writes own state.** Cheap but racy. Include a timestamp or sequence number.

**Reliable events.** Send discrete actions reliably and let every client apply them.

Remember that prop and avatar scripts run on every client that has the content loaded. In a prop, check `WasmUtils.GetOwnerContext()` if only the spawner should send. In an avatar it returns `None` in the current game build, so compare `Avatar.GetCurrentAvatar().GetWearer()` with `LocalPlayer.PlayerObject` instead.

## Props

Nothing in the networking path is prop-specific in the current game build. A prop VM uses the same `WasmScripting.WasmNetworkManager` code and the same constants as a world VM, and none of the imports run an access check, so the spawner's copy and every viewer's copy can send.

| Question | Answer in the current game build |
| --- | --- |
| Budget | Per VM, so per loaded prop instance: 8192 bytes per second sustained, 32768 bytes burst, 262144 bytes queued, 8113 bytes per message |
| Who receives | Copies of the same prop instance on other clients (the batch carries the VM's `NetworkId`, a hash of the content root's name) |
| Late joiners | Nothing is replayed. The host keeps no history, so a copy that loads later only sees messages sent after it loaded. Ask the spawner for state in `Start` |
| Moving the prop | The game's own prop sync is a separate system that does not go through `WasmNetworkManager` and does not use this budget. Whether a root moved only by script is picked up by it is unconfirmed: authors report it syncs when the prop also runs a `CVRParameterStream` on the spawner, so test it before relying on it |
| Silent drops | `SendMessage` returns without an error when the client cannot send, the message is over 8113 bytes, the queue would pass 262144 bytes, or every listed player ID is yourself or unknown. On a disconnect the queue is cleared |

Because every copy can send, gate authoritative messages on `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`, and on the receiving side compare the sender with `Prop.GetCurrentProp().GetSpawner()`. The [Dice Roller](examples/prop/dice-roller.md) example shows both.

## Source

| Source | Contents |
| --- | --- |
| `NetworkingBindings` | Host imports |
| `WasmNetworkManager` | Queue, batching, budgets, receive path |
| `SendType` | Delivery modes |
| `WasmScripting.Networking` | Guest API |

## Related

See [BufferWriter and BufferReader](api/buffer-reader-writer.md) for packing payloads, [Events](events.md) for `OnInstanceOwnerChange` and authority handoff, and [Limits](limits.md) for all budgets in one place.
