---
title: BufferReader と BufferWriter
description: "メッセージの送信やファイルストレージへの保存に使うデータを、WasmScripting.BufferWriter でバイト列に変換し、BufferReader で読み戻す方法を説明します。"
tags: [wasm, api, serialization, networking]
source: "WasmScripting.BufferWriter (Assembly-CSharp.dll)"
sourceHash: "68aa9c2177d7"
---

ネットワークメッセージを送ったり、セーブファイルに書き込んだりするには、データをバイト列にまとめる必要があります。`WasmScripting.BufferWriter` は、プールから借りた配列を必要に応じて拡張しながら、アンマネージド型の値、配列、文字列をバッファーに書き込むクラスです。書き込んだデータは、`WasmScripting.BufferReader` という `ref struct` で、書き込んだ順に読み戻せます。読み書きはどちらもホストを呼び出さずにモジュール内で完結します。送信時には `Networking.SendMessage` のオーバーロードに `BufferWriter` を直接渡せます。読み書きを一つにまとめていた旧 `BufferReaderWriter` 型は廃止されました。

## 公開メンバー [#shape]

以下に `WasmScripting.BufferWriter` と `WasmScripting.BufferReader` の公開メンバーを示します。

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

バイト列をほかの処理に渡すときは、書き込み済みの範囲だけを参照する `writer.Span` を使います。`writer.Buffer` が返すのはプールから借りた配列全体で、`writer.Length` が返すのはその容量です。通常、`Buffer` には書き込んだデータの後に未使用の領域が残ります。

## バイト列の形式 [#wire-format]

値の型によってバイト列の形式が異なるため、受信側では送信側が書き込んだとおりの型と順序で読み取る必要があります。型ごとの形式は次のとおりです。

| 書き込む値 | バイト列 |
| --- | --- |
| `T`（アンマネージド型） | ホストのバイト順（WASM ではリトルエンディアン）で `sizeof(T)` バイトをそのまま格納 |
| `T?` | 値の有無を示す `bool` フラグに続けて、値があれば `T` |
| `ReadOnlySpan<T>` | バイト数を示す `int` に続けて、バイト列をそのまま格納 |
| `T[]?` | 値の有無を示す `bool` フラグに続けて、値があればスパンと同じ形式で格納 |
| `string?` | 値の有無を示す `bool` フラグ、バイト数を示す `int`、エンコード済みのバイト列（既定は UTF-8） |
| `string[]?` | 値の有無を示す `bool` フラグ、要素数を示す `int`、各文字列の順に格納 |
| `WriteRaw` | バイト列のみ（先頭に付加情報なし） |

値の有無を示すフラグが付くのは配列だけなので、スパンと配列は同じ形式として扱えません。`ReadOnlySpan<T>` として書き込んだ値は、読み取り側でも `ReadOnlySpan<T>` を使います。`T[]` では正しく読み取れません。

データの末尾を越える読み取りでは、読み取り位置と残りのバイト数を示す `IndexOutOfRangeException` が発生します。

## 書き込みと送信 [#writing-and-sending]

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

`SendMessage(BufferWriter, ...)` は `writer.Span` をホストに渡します。ホストは呼び出しが終わるまでにゲストメモリからバイト列をコピーするため、呼び出しから戻った時点で書き込みに使ったインスタンスを破棄できます。`Dispose` を呼ぶと配列が `ArrayPool<byte>.Shared` に返るので、破棄後はそのインスタンスを使ってはいけません。

## 読み取り [#reading]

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

`BufferReader` は `ref struct` なので、フィールドに保持したりボックス化したりできず、`await` や `yield` をまたいで保持することもできません。インスタンスの生成から読み取りまでをハンドラー内で済ませ、後で必要な値は通常のフィールドにコピーします。

## バッファーの拡張と容量 [#growth-and-capacity]

書き込み用のインスタンスは、初期化時にプールから `initialSize` バイト分の配列を借ります。書き込みが配列の末尾に達する場合は、必要な容量の 2 倍の配列を借り、書き込み済みの内容を移してから元の配列を返します。`initialSize` を通常のメッセージのサイズに合わせておくと、拡張に伴うコピーを避けられます。

ホストは 1 件で 8113 バイトを超えるメッセージを破棄し、VM ごとのキューにも 262144 バイトの上限を設けているため、ネットワークメッセージは小さく抑えます。通信上限の詳細は[ネットワーク通信](../networking.md)で確認できます。

## ファイルストレージ [#file-storage]

ネットワークに送るときと同じスパンを `FileStorage.WriteFile(string, Span<byte>)` に渡せば、書き込んだバイト列をセーブファイルに保存できます。

```csharp
using var w = new BufferWriter(256);
w.Write(saveVersion);
w.Write(highScores);                      // int[]
FileStorage.WriteFile("save.bin", w.Span);
```

書き込みに必要な権限と容量上限は、[ファイルストレージ](../file-storage.md)で確認できます。

## 関連ページ [#related]

バイト列の用途については、[ネットワーク通信](../networking.md)と[ファイルストレージ](../file-storage.md)で説明しています。Inspector のフィールドを保存する[シリアライズ](../serialization.md)は、ここで扱うバイト列の読み書きとは別の仕組みです。
