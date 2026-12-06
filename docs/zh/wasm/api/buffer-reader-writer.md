---
title: BufferReader 与 BufferWriter
description: "WasmScripting.BufferWriter 和 BufferReader 可将值写成字节并读回，用于收发网络消息和读写二进制文件数据。"
tags: [wasm, api, serialization, networking]
source: "WasmScripting.BufferWriter (Assembly-CSharp.dll)"
sourceHash: "68aa9c2177d7"
---

发送网络消息或写入存档前，需要先把数据转换为字节。`WasmScripting.BufferWriter` 使用数组池管理可按需扩容的字节缓冲区，用于写入非托管值、数组和字符串，而 `WasmScripting.BufferReader` 是按写入顺序读回这些值的 `ref struct`。读写过程都在 WASM 模块内完成，无需调用宿主，发送时则可以通过 `Networking.SendMessage` 的重载直接传入 `BufferWriter`。早期兼具读写功能的 `BufferReaderWriter` 类型已移除。

## 公开成员 [#shape]

以下声明列出了 `WasmScripting.BufferWriter` 和 `WasmScripting.BufferReader` 的公开成员。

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

向其他接口传递字节时，用 `writer.Span` 取得实际写入的部分。`writer.Buffer` 和 `writer.Length` 分别对应整个缓冲区及其容量，而 `Buffer` 是从数组池租用的数组，通常比实际写入的数据更长。

## 传输格式 [#wire-format]

读取器和写入器共用下表所列的字节布局，因此接收端必须按发送端写入的类型和顺序逐项读取。

| 写入的值 | 字节布局 |
| --- | --- |
| `T`（非托管） | 按宿主字节序写入 `sizeof(T)` 个原始字节（WASM 中为小端序） |
| `T?` | 先写 `bool` 有值标志，有值时再写 `T` |
| `ReadOnlySpan<T>` | 先以 `int` 写入字节数，再写原始字节 |
| `T[]?` | 先写 `bool` 有值标志，有值时再按跨度的布局写入 |
| `string?` | 先写 `bool` 有值标志，有值时依次写入 `int` 字节数和编码后的字节（默认使用 UTF-8） |
| `string[]?` | 先写 `bool` 有值标志，有值时再以 `int` 写入元素数，随后逐个写入字符串 |
| `WriteRaw` | 直接写入字节，不加前缀 |

数组的布局包含有值标志，跨度的布局省略该标志，因此两者不能互换。写入 `ReadOnlySpan<T>` 后须按 `ReadOnlySpan<T>` 读回，按 `T[]` 读取会与写入格式不符。

读取一旦超出缓冲区末尾，读取器就会抛出 `IndexOutOfRangeException`，并在异常中给出当前读取位置和剩余字节数。

## 写入与发送 [#writing-and-sending]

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

`SendMessage(BufferWriter, ...)` 会转发 `writer.Span`，而宿主在这次调用内就会从模块内存复制出相应字节，因此调用返回后即可释放写入器。`Dispose` 会将数组归还给 `ArrayPool<byte>.Shared`，此后不得再使用该写入器。

## 读取 [#reading]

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

由于 `BufferReader` 是 `ref struct`，不能存为字段、装箱，也不能跨 `await` 或 `yield` 保留该实例。应在处理函数内创建读取器并完成读取，后续仍需使用的数据可复制到普通字段中。

## 扩容与容量 [#growth-and-capacity]

写入器先租用 `initialSize` 字节。如果本次写入将到达缓冲区末尾，写入器就按所需容量的两倍租用新数组，将已有内容复制过去，再归还旧数组。将 `initialSize` 设为典型消息的大小，即可避免这类扩容复制。

网络消息应尽量精简，因为宿主会丢弃超过 8113 字节的单条消息，而且每个虚拟机的消息队列最多容纳 262144 字节。详见[网络通信](../networking.md)。

## 文件存储 [#file-storage]

`FileStorage.WriteFile(string, Span<byte>)` 接收同样的字节跨度，因此也可用写入器准备要写入存档的字节。

```csharp
using var w = new BufferWriter(256);
w.Write(saveVersion);
w.Write(highScores);                      // int[]
FileStorage.WriteFile("save.bin", w.Span);
```

所需权限和存储配额详见[文件存储](../file-storage.md)。

## 相关页面 [#related]

相关用法见[网络通信](../networking.md)和[文件存储](../file-storage.md)。Inspector 字段采用独立的序列化机制，详见[序列化](../serialization.md)。
