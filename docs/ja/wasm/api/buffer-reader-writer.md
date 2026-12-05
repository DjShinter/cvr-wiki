---
title: BufferReader と BufferWriter
description: "WasmScripting.BufferWriter と BufferReader を使って、ネットワークメッセージやファイルストレージに保存するデータをバイト列に変換し、読み戻します。"
tags: [wasm, api, serialization, networking]
source: "WasmScripting.BufferWriter (Assembly-CSharp.dll)"
sourceHash: "68aa9c2177d7"
---

ネットワークメッセージの送信やセーブファイルへの書き込みには、データをバイト列に変換する必要があります。`WasmScripting.BufferWriter` は、プールから借りた配列を必要に応じて拡張しながら、バイトバッファーにアンマネージド型の値、配列、文字列を書き込むクラスです。`WasmScripting.BufferReader` は、それらを同じ順序で読み戻す `ref struct` です。どちらもホストを呼び出さず、モジュール内だけで動作します。`Networking.SendMessage` には `BufferWriter` を直接受け取るオーバーロードがあります。以前は読み書きを兼ねる `BufferReaderWriter` 型がありましたが、現在は廃止されています。

## 公開メンバー

`WasmScripting.BufferWriter` と `WasmScripting.BufferReader` の公開メンバーは次のとおりです。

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

バイト列を渡すときは、書き込んだ範囲だけを参照する `writer.Span` を使ってください。`writer.Buffer` や `writer.Length` が示すのは、未使用の領域を含めた配列とその容量です。`Buffer` はプールから借りた配列で、通常は書き込んだデータよりも長くなります。

## バイト列の形式

読み取り側と書き込み側は次の形式を使います。送信側と受信側で、値の型と順序を正確にそろえてください。

| 書き込む値 | バイト列 |
| --- | --- |
| `T`（アンマネージド型） | ホストのバイト順（WASM ではリトルエンディアン）で `sizeof(T)` バイトをそのまま格納 |
| `T?` | 値の有無を示す `bool` フラグに続けて、値があれば `T` |
| `ReadOnlySpan<T>` | バイト数を示す `int` に続けて、バイト列をそのまま格納 |
| `T[]?` | 値の有無を示す `bool` フラグに続けて、値があればスパンと同じ形式で格納 |
| `string?` | 値の有無を示す `bool` フラグ、バイト数を示す `int`、エンコード済みのバイト列（既定は UTF-8） |
| `string[]?` | 値の有無を示す `bool` フラグ、要素数を示す `int`、各文字列の順に格納 |
| `WriteRaw` | バイト列のみ（先頭に付加情報なし） |

スパンと配列では形式が異なります。配列には値の有無を示すフラグが付きますが、スパンには付きません。`ReadOnlySpan<T>` として書き込んだデータは、同じ `ReadOnlySpan<T>` で読み取ってください。`T[]` では正しく読み取れません。

末尾を越えて読み取ろうとすると、読み取り位置と残りのバイト数を含む `IndexOutOfRangeException` が発生します。

## 書き込みと送信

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

`SendMessage(BufferWriter, ...)` は `writer.Span` を渡し、呼び出し中にホストがゲストメモリからバイト列をコピーします。そのため、呼び出しが戻ったらすぐに書き込み側のインスタンスを破棄できます。`Dispose` は配列を `ArrayPool<byte>.Shared` に返すため、破棄したインスタンスは使用しないでください。

## 読み取り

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

`BufferReader` は `ref struct` なので、通常のフィールドとして保持したり、ボックス化したり、`await` や `yield` をまたいで使ったりすることはできません。ハンドラー内で生成し、その場で読み取りを終えてください。後でデータを使う場合は、読み取った値を通常のフィールドにコピーします。

## バッファーの拡張と容量

初期化時にプールから `initialSize` バイト分の配列を借ります。書き込みに必要な容量が足りなくなると、必要な容量の 2 倍の配列を借り、内容をコピーしてから元の配列を返します。`initialSize` に普段送るメッセージのサイズを指定しておくと、このコピーを避けられます。

ネットワークメッセージは小さく保ってください。ホストは 8113 バイトを超えるメッセージを破棄し、VM ごとのキューを 262144 バイトに制限します。詳しくは[ネットワーク通信](../networking.md)を参照してください。

## ファイルストレージ

`FileStorage.WriteFile(string, Span<byte>)` も同じスパンを受け取るため、セーブファイルの書き込みにも使えます。

```csharp
using var w = new BufferWriter(256);
w.Write(saveVersion);
w.Write(highScores);                      // int[]
FileStorage.WriteFile("save.bin", w.Span);
```

権限と容量制限については、[ファイルストレージ](../file-storage.md)を参照してください。

## 関連項目

[ネットワーク通信](../networking.md)と[ファイルストレージ](../file-storage.md)も参照してください。Inspector のフィールドをシリアライズする仕組みについては、[シリアライズ](../serialization.md)で説明します。
