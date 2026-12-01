---
title: BufferReader and BufferWriter
description: "WasmScripting.BufferWriter and BufferReader pack values into bytes and read them back, for network messages and file-storage blobs."
tags: [wasm, api, serialization, networking]
source: "WasmScripting.BufferWriter (Assembly-CSharp.dll)"
---

When you send a network message or write a save file, you need your data as bytes. `WasmScripting.BufferWriter` is a pooled, growable class that packs unmanaged values, arrays and strings into a byte buffer, and `WasmScripting.BufferReader` is a `ref struct` that reads them back in the same order. Both run entirely inside your module with no host calls, and `Networking.SendMessage` has an overload that takes a `BufferWriter` directly. The old combined `BufferReaderWriter` type no longer exists.

## Shape

These are the public members of `WasmScripting.BufferWriter` and `WasmScripting.BufferReader`.

```csharp
public class BufferWriter : IDisposable
{
    public BufferWriter(int initialSize = 64);
    public byte[] Buffer { get; }      // the rented array, larger than what you wrote
    public Span<byte> Span { get; }    // bytes 0..Position, what you send
    public int Length { get; }         // capacity of Buffer, not bytes written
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

When you hand the bytes on, use `writer.Span`, not `writer.Buffer` or `writer.Length`. `Buffer` is a pooled array and is usually longer than the data you wrote.

## Wire format

The reader and writer use these layouts, so the sending and receiving code has to match types and order exactly.

| Written value | Bytes |
| --- | --- |
| `T` (unmanaged) | `sizeof(T)` raw bytes, host byte order (little-endian in WASM) |
| `T?` | `bool` has-value flag, then `T` if present |
| `ReadOnlySpan<T>` | `int` byte count, then the raw bytes |
| `T[]?` | `bool` has-value flag, then the span layout |
| `string?` | `bool` has-value flag, `int` byte count, encoded bytes (UTF-8 by default) |
| `string[]?` | `bool` has-value flag, `int` element count, then each string |
| `WriteRaw` | the bytes only, no prefix |

Spans and arrays are not interchangeable here: a span carries no has-value flag and an array does. If you write a `ReadOnlySpan<T>`, read it back as `ReadOnlySpan<T>`, not as `T[]`.

Reading past the end throws `IndexOutOfRangeException` with the position and remaining byte count.

## Writing and sending

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class PositionSync : WasmBehaviour
{
    void SendState(Vector3 position, string status)
    {
        using var w = new BufferWriter(64);
        w.Write((byte)1);                 // message tag
        w.Write(position);                // Vector3 is unmanaged
        w.Write(status);                  // bool + length + UTF-8
        Networking.SendMessage(w, null, SendType.Unreliable);
    }
}
```

`SendMessage(BufferWriter, ...)` forwards `writer.Span`, and the host copies the bytes out of guest memory during the call, so you can dispose the writer straight after. `Dispose` returns the array to `ArrayPool<byte>.Shared`, which is why the writer must not be used after that.

## Reading

```csharp
void Start()
{
    Networking.OnReceiveMessage += OnMessage;
}

void OnMessage(Player sender, Span<byte> bytes)
{
    var r = new BufferReader(bytes);
    r.Read(out byte tag);
    if (tag != 1) return;
    r.Read(out Vector3 position);
    r.Read(out string? status);
    // apply ...
}
```

Because `BufferReader` is a `ref struct`, it cannot be a field, be boxed, or live across `await` or `yield`. Create it inside the handler and finish reading there, and if you need the data later, copy what you read into normal fields.

## Growth and capacity

The writer starts by renting `initialSize` bytes. When a write would reach the end, it rents an array of twice the required size, copies the old contents over and returns the old array. Setting `initialSize` to the size of your typical message avoids those copies.

Keep network messages small: the host drops any single message over 8113 bytes and caps the per-VM queue at 262144 bytes. See [Networking](../networking.md).

## File storage

`FileStorage.WriteFile(string, Span<byte>)` takes the same span, so a writer works just as well for save files:

```csharp
using var w = new BufferWriter(256);
w.Write(saveVersion);
w.Write(highScores);                      // int[]
FileStorage.WriteFile("save.bin", w.Span);
```

See [File Storage](../file-storage.md) for permissions and quotas.

## Related

See [Networking](../networking.md) and [File Storage](../file-storage.md). [Serialization](../serialization.md) covers inspector field serialization, a separate system.
