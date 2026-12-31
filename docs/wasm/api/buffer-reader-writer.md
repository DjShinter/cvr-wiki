---
title: BufferReader and BufferWriter
description: "WasmScripting.BufferWriter and BufferReader pack values into bytes and read them back, for network messages and saved files, with the exact byte layout and the errors they throw."
tags: [wasm, api, serialization, networking]
source: "WasmScripting.BufferWriter (Assembly-CSharp.dll)"
---

When you send a network message or save a file, you need your data as bytes. `WasmScripting.BufferWriter` packs numbers, vectors, arrays and strings into a growable byte buffer, and `WasmScripting.BufferReader` reads them back in the same order. Both run inside your script without calling the game, so they work in world, prop and avatar scripts, and `Networking.SendMessage` has an overload that takes a `BufferWriter` directly.

## Members

```csharp
public class BufferWriter : IDisposable
{
    public BufferWriter(int initialSize = 64);
    public byte[] Buffer { get; }      // the rented array, usually longer than what you wrote
    public Span<byte> Span { get; }    // bytes 0..Position, what you send or save
    public int Length { get; }         // size of Buffer, not the bytes written
    public int Position { get; set; }

    public void Write<T>(T value) where T : unmanaged;
    public void Write<T>(T? value) where T : unmanaged;
    public void Write<T>(ReadOnlySpan<T> value) where T : unmanaged;
    public void Write<T>(T[]? value) where T : unmanaged;
    public void Write(string? value, Encoding? encoding = null);
    public void Write(string[]? value, Encoding? encoding = null);
    public void WriteRaw(ReadOnlySpan<byte> value);
    public void Advance(int byteCount);
    public void Dispose();
}

public ref struct BufferReader
{
    public BufferReader(byte[] data);
    public BufferReader(ReadOnlySpan<byte> data);
    public BufferReader(ReadOnlyMemory<byte> data);
    public ReadOnlySpan<byte> Span { get; }
    public int Length { get; }
    public int Position { get; }
    public int Remaining { get; }
    public bool EndOfMessage { get; }

    public void Read<T>(out T value) where T : unmanaged;
    public void Read<T>(out T? value) where T : unmanaged;
    public void Read<T>(out ReadOnlySpan<T> value) where T : unmanaged;
    public void Read<T>(out T[]? value) where T : unmanaged;
    public void Read(out string? value, Encoding? encoding = null);
    public void Read(out string[]? value, Encoding? encoding = null);
    public void Advance(int byteCount);
}
```

`T` must be an unmanaged type: numbers, `bool`, `char`, enums, and plain structs such as `Vector3`, `Quaternion` and `Color`. Object references such as `Player` or `GameObject` cannot be written, and would mean nothing on another client anyway. Write something that identifies the object instead, such as `Player.GetNetworkId()`.

When you hand the bytes on, use `writer.Span`, never `writer.Buffer` or `writer.Length`: the buffer is rented from a shared pool and is usually longer than your data.

## Byte layout

The sending and reading code must use the same types in the same order, because nothing in the bytes says what they are.

| Written value | Bytes |
| --- | --- |
| `T` (unmanaged) | `sizeof(T)` bytes, little-endian. A `bool` is 1 byte |
| `T?` | A `bool` has-value flag, then `T` if there is one |
| `ReadOnlySpan<T>` | An `int` byte count, then the bytes |
| `T[]?` | A `bool` has-value flag, then the span layout |
| `string?` | A `bool` has-value flag, an `int` byte count, then the encoded bytes (UTF-8 unless you pass another encoding) |
| `string[]?` | A `bool` has-value flag, an `int` element count, then each element in the `string?` layout |
| `WriteRaw` | The bytes only, with no flag or length |

Spans and arrays are not interchangeable: an array carries a has-value flag and a span does not. If you write a `ReadOnlySpan<T>`, read it back as `ReadOnlySpan<T>`, not as `T[]`.

Reading past the end throws `IndexOutOfRangeException` with the message `Cannot read 4 byte(s) at position 10; only 2 byte(s) remain.` (with your numbers). A message from another client can be shorter than you expect, for example after you changed the format, so check `Remaining` before you read, or wrap the reads in `try` and catch `Exception` (in a debug build a `catch (IndexOutOfRangeException)` never matches, see [Errors you can catch](index.md#errors-you-can-catch)).

## Sending and receiving

This script, which works in worlds, props and avatars, sends a tagged state message and reads it back on the other clients:

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

public partial class PositionSync : WasmBehaviour
{
    const byte StateTag = 1;

    void Start()
    {
        Networking.OnReceiveMessage += OnMessage;
    }

    void SendState(Vector3 position, string status)
    {
        using var w = new BufferWriter(64);
        w.Write(StateTag);            // message tag
        w.Write(position);            // Vector3 is unmanaged
        w.Write(status);              // bool + length + UTF-8
        Networking.SendMessage(w, null, SendType.Unreliable);
    }

    void OnMessage(Player sender, Span<byte> bytes)
    {
        var r = new BufferReader(bytes);
        r.Read(out byte tag);
        if (tag != StateTag) return;
        r.Read(out Vector3 position);
        r.Read(out string status);
        // Copy what you need into fields here: the bytes are only valid during this call.
    }
}
```

`SendMessage(BufferWriter, ...)` sends `writer.Span`, and the game copies the bytes during the call, so you can dispose the writer right after. `Dispose` gives the array back to the shared pool and drops the writer's reference to it, so don't use the writer afterwards.

`BufferReader` is a `ref struct`, so it cannot be a field, be boxed, or live across `await`. Create it inside the handler and finish reading there, and copy what you need into normal fields. The message span itself is also only valid during the handler.

## Growing, rewinding and reserving

The writer starts with an array of at least `initialSize` bytes. When a write would reach the end, it rents an array twice the size it needs, copies the old contents over and returns the old one, so setting `initialSize` to your usual message size saves those copies.

Setting `Position` moves where the next write goes, and `Span` always ends at `Position`, so moving it back shortens what you send. `Advance(int byteCount)` skips bytes without clearing them; the pool may hand you an array with old data in it, so fill skipped bytes yourself, for example by writing a length there after you know it.

Keep network messages small: the game drops any single message over 8113 bytes and any message that would take your send queue past 262144 bytes, without an error (see [Networking](../networking.md)).

## Saving files

`FileStorage.WriteFile(string, Span<byte>)` takes the same span, so a writer works just as well for save files in a world:

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

public partial class SaveGame : WasmBehaviour
{
    const int SaveVersion = 1;
    public int[] highScores = new int[10];

    void Save()
    {
        using var w = new BufferWriter(256);
        w.Write(SaveVersion);
        w.Write(highScores);                      // int[]: has-value flag, byte count, bytes
        FileStorage.WriteFile("save.bin", w.Span);
    }

    void Load()
    {
        if (!FileStorage.FileExists("save.bin")) return;
        CVRFile file = FileStorage.ReadFile("save.bin");
        var r = new BufferReader(file.Bytes);
        r.Read(out int version);
        if (version != SaveVersion) return;
        r.Read(out int[] scores);
        if (scores != null) highScores = scores;
    }
}
```

Write a version number first, as above, so a later version of your world can still read old saves. The player has to grant file storage before any of this works, and in the current game build the first `WriteFile` of a new name also needs `FileStorageReadRawFiles`; see [File Storage](../file-storage.md) for the permissions and quotas.

## Related

See [Networking](../networking.md) and [File Storage](../file-storage.md). [Serialization](../serialization.md) covers inspector fields, which is a separate system.
