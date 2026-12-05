---
title: BufferReader 与 BufferWriter
description: "WasmScripting.BufferWriter 和 BufferReader 将数据写成字节并读回，适用于网络消息和文件存储中的二进制数据。"
tags: [wasm, api, serialization, networking]
source: "WasmScripting.BufferWriter (Assembly-CSharp.dll)"
sourceHash: "68aa9c2177d7"
---

发送网络消息或写入存档文件时，你需要先把数据转换成字节。`WasmScripting.BufferWriter` 使用数组池，能按需扩容，并将非托管值、数组和字符串写入字节缓冲区。`WasmScripting.BufferReader` 是一个 `ref struct`，按写入顺序读回这些数据。两者都在你的模块内运行，无需调用宿主。`Networking.SendMessage` 有一个重载，可以直接接收 `BufferWriter`。旧版将读写合在一起的 `BufferReaderWriter` 类型已移除。

## 公开成员

`WasmScripting.BufferWriter` 和 `WasmScripting.BufferReader` 的公开成员如下。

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

传递字节时，请用 `writer.Span` 取得实际写入的内容。`writer.Buffer` 和 `writer.Length` 对应的是整个缓冲区。`Buffer` 是从数组池租用的数组，通常比你写入的数据更长。

## 传输格式

读写器采用下表中的字节布局，所以发送端和接收端的类型与顺序必须完全一致。

| 写入值 | 字节布局 |
| --- | --- |
| `T`（非托管） | `sizeof(T)` 个原始字节，按宿主字节序排列（WASM 中为小端序） |
| `T?` | `bool` 有值标志，有值时紧跟 `T` |
| `ReadOnlySpan<T>` | `int` 字节数，随后是原始字节 |
| `T[]?` | `bool` 有值标志，随后按跨度的布局写入 |
| `string?` | `bool` 有值标志、`int` 字节数、编码后的字节（默认使用 UTF-8） |
| `string[]?` | `bool` 有值标志、`int` 元素数，随后是各个字符串 |
| `WriteRaw` | 仅写入字节，没有前缀 |

这里的跨度和数组采用不同的布局。跨度没有有值标志，数组有。写入 `ReadOnlySpan<T>` 后，按 `ReadOnlySpan<T>` 读回，按 `T[]` 读取会和写入格式不匹配。

读到缓冲区末尾之外时会抛出 `IndexOutOfRangeException`，其中包含当前读取位置和剩余字节数。

## 写入与发送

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

`SendMessage(BufferWriter, ...)` 会传入 `writer.Span`，宿主在调用期间从模块内存复制字节，因此调用结束后你就可以释放写入器。`Dispose` 会把数组归还给 `ArrayPool<byte>.Shared`，归还后请勿再使用写入器。

## 读取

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

`BufferReader` 是 `ref struct`，不能用作字段，也不能装箱或跨 `await` 或 `yield` 使用。请在处理函数内创建它并读完数据。如果之后还要用到这些数据，把读出的值复制到普通字段中。

## 扩容与容量

写入器起初租用 `initialSize` 字节。一次写入将触及缓冲区末尾时，它会租用一个大小为所需容量两倍的数组，把原有内容复制过去，再归还旧数组。将 `initialSize` 设为常见消息的大小，就能减少这类复制。

尽量缩小网络消息。宿主会丢弃超过 8113 字节的单条消息，每个虚拟机的队列上限为 262144 字节。参阅[网络通信](../networking.md)。

## 文件存储

`FileStorage.WriteFile(string, Span<byte>)` 接收同样的跨度，所以你也可以用写入器写存档文件。

```csharp
using var w = new BufferWriter(256);
w.Write(saveVersion);
w.Write(highScores);                      // int[]
FileStorage.WriteFile("save.bin", w.Span);
```

权限和存储配额见[文件存储](../file-storage.md)。

## 相关页面

参阅[网络通信](../networking.md)和[文件存储](../file-storage.md)。Inspector 字段有独立的序列化机制，见[序列化](../serialization.md)。
