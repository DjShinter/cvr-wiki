---
title: BufferReader 与 BufferWriter
description: "BufferWriter 和 BufferReader 将值打包为字节并读回，用于网络消息和存档文件，介绍确切的字节布局及错误。"
tags: [wasm, api, serialization, networking]
source: "WasmScripting.BufferWriter (Assembly-CSharp.dll)"
sourceHash: "43a646d50921"
---

发送网络消息或保存文件时，需要将数据转换为字节。`WasmScripting.BufferWriter` 将数值、向量、数组和字符串写入可扩容的字节缓冲区，`WasmScripting.BufferReader` 则按相同顺序读回这些值。两者均在脚本内运行，无需调用游戏，因此在世界、道具和 avatar 脚本中均可使用。`Networking.SendMessage` 还提供可直接接收 `BufferWriter` 的重载。

## 成员 [#members]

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

`T` 必须为非托管类型，例如数值类型、`bool`、`char`、枚举以及 `Vector3`、`Quaternion` 和 `Color` 等普通结构体。`Player` 或 `GameObject` 等对象引用无法写入，即使传到其他客户端也没有意义。可以改为写入能够标识对象的值，如 `Player.GetNetworkId()`。

向其他接口传递字节时，只能使用 `writer.Span`，不要使用 `writer.Buffer` 或 `writer.Length`。缓冲区从共享数组池中租用，通常比实际写入的数据更长。

## 字节布局 [#byte-layout]

写入和读取代码必须以相同的顺序使用相同的类型，因为字节数据本身不包含类型信息。

| 写入的值 | 字节布局 |
| --- | --- |
| `T`（非托管） | `sizeof(T)` 个字节，采用小端序。`bool` 占 1 个字节 |
| `T?` | 一个 `bool` 有值标志，有值时再写入 `T` |
| `ReadOnlySpan<T>` | 先以 `int` 写入字节数，再写入字节 |
| `T[]?` | 一个 `bool` 有值标志，随后按跨度的布局写入 |
| `string?` | 一个 `bool` 有值标志，随后以 `int` 写入字节数，再写入编码后的字节（未指定其他编码时使用 UTF-8） |
| `string[]?` | 一个 `bool` 有值标志，随后以 `int` 写入元素数，再按 `string?` 的布局逐个写入元素 |
| `WriteRaw` | 仅写入字节，无标志或长度 |

数组包含有值标志，而跨度不包含，因此两者不能互换。写入 `ReadOnlySpan<T>` 后，必须按 `ReadOnlySpan<T>` 读取，不能按 `T[]` 读取。

读取超出末尾时会抛出 `IndexOutOfRangeException`，错误消息为 `Cannot read 4 byte(s) at position 10; only 2 byte(s) remain.`（具体数值取决于实际情况）。其他客户端发来的消息可能比预期更短，例如消息格式发生变更后。因此，读取前应检查 `Remaining`，也可以将读取操作放入 `try` 中并捕获 `Exception`（调试版本中 `catch (IndexOutOfRangeException)` 始终无法匹配，参见[可捕获的异常](index.md#errors-you-can-catch)）。

## 发送与接收 [#sending-and-receiving]

以下脚本适用于世界、道具和 avatar，可发送带标记的状态消息，并在其他客户端上读回消息：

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

`SendMessage(BufferWriter, ...)` 发送的是 `writer.Span`，游戏在调用期间就会复制其中的字节，因此调用返回后即可释放写入器。`Dispose` 将数组归还给共享数组池，并清除写入器对数组的引用，此后不得再使用该写入器。

`BufferReader` 是 `ref struct`，不能作为字段存储、装箱或跨 `await` 保留。应在处理函数内创建读取器并完成读取，将后续仍需使用的数据复制到普通字段中。消息的跨度本身也只在处理函数执行期间有效。

## 扩容、回退与预留空间 [#growing-rewinding-and-reserving]

写入器最初使用长度至少为 `initialSize` 字节的数组。当写入操作将到达数组末尾时，写入器会租用所需容量两倍的新数组，将旧内容复制过去，再归还旧数组。因此，将 `initialSize` 设为常用消息的大小可减少这类复制操作。

设置 `Position` 可改变下次写入的位置，而 `Span` 始终到 `Position` 为止，因此将位置向前回退可缩短发送的数据。`Advance(int byteCount)` 会跳过指定字节而不清空内容。数组池可能提供含有旧数据的数组，因此需要自行填充跳过的字节，例如预留长度字段，待确定长度后再补写。

网络消息应尽量精简。游戏会直接丢弃超过 8113 字节的单条消息，或者会使发送队列超过 262144 字节的消息，不会报错（参见[网络通信](../networking.md)）。

## 保存文件 [#saving-files]

`FileStorage.WriteFile(string, Span<byte>)` 接收同样的跨度，因此在世界中同样可以用写入器写入存档文件：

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

如上例所示，首先写入版本号，以便世界更新后仍能读取旧存档。玩家必须先授予文件存储权限，才能使用这些功能。在当前游戏版本中，第一次使用新文件名调用 `WriteFile` 还需要 `FileStorageReadRawFiles` 权限。有关权限和配额的说明，参见[文件存储](../file-storage.md)。

## 相关页面 [#related]

参见[网络通信](../networking.md)和[文件存储](../file-storage.md)。[序列化](../serialization.md)介绍 Inspector 字段所用的另一套机制。
