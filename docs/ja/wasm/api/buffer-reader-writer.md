---
title: BufferReader と BufferWriter
description: "WasmScripting.BufferWriter と BufferReader を使ってネットワークメッセージやセーブファイルの値をバイト列にまとめ、読み戻す方法と、バイト列の正確な形式、発生するエラーを説明します。"
tags: [wasm, api, serialization, networking]
source: "WasmScripting.BufferWriter (Assembly-CSharp.dll)"
sourceHash: "e1973bff8162"
---

ネットワークメッセージの送信やファイルへの保存では、データをバイト列にする必要があります。`WasmScripting.BufferWriter` は数値、ベクトル、配列、文字列を容量可変のバッファーに書き込み、`WasmScripting.BufferReader` は書き込んだ順序で値を読み戻します。どちらもゲームを呼び出さずにスクリプト内で動作するため、ワールド、プロップ、アバターのスクリプトで使えます。`Networking.SendMessage` には `BufferWriter` を直接渡せるオーバーロードがあります。

## メンバー [#members]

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

`T` には数値型、`bool`、`char`、列挙型、`Vector3`、`Quaternion`、`Color` のような単純な構造体など、アンマネージド型を指定する必要があります。`Player` や `GameObject` のようなオブジェクト参照は書き込めず、別のクライアントでは参照先も特定できません。代わりに `Player.GetNetworkId()` など、オブジェクトを識別できる値を書き込みます。

バイト列を別の処理に渡すときは `writer.Span` を使用し、`writer.Buffer` や `writer.Length` は使ってはいけません。バッファーは共有プールから借りたもので、通常は書き込んだデータより大きいためです。

## バイト列の形式 [#byte-layout]

バイト列自体には型情報が含まれないため、書き込み側と読み取り側では同じ型を同じ順序で使用する必要があります。

| 書き込む値 | バイト列 |
| --- | --- |
| `T`（アンマネージド型） | リトルエンディアンで `sizeof(T)` バイト。`bool` は 1 バイト |
| `T?` | 値の有無を示す `bool` フラグ、値があれば `T` |
| `ReadOnlySpan<T>` | バイト数を示す `int`、バイト列 |
| `T[]?` | 値の有無を示す `bool` フラグ、スパンと同じ形式 |
| `string?` | 値の有無を示す `bool` フラグ、バイト数を示す `int`、エンコードしたバイト列（別のエンコーディングを指定しなければ UTF-8） |
| `string[]?` | 値の有無を示す `bool` フラグ、要素数を示す `int`、`string?` の形式で各要素 |
| `WriteRaw` | バイト列のみ。フラグや長さの情報はなし |

配列には値の有無を示すフラグが付き、スパンには付かないため、両者の形式に互換性はありません。`ReadOnlySpan<T>` として書き込んだ場合は、`ReadOnlySpan<T>` として読み取ります。`T[]` では正しく読み取れません。

データの末尾を越えて読み取ると、`IndexOutOfRangeException` が発生し、`Cannot read 4 byte(s) at position 10; only 2 byte(s) remain.` のようなメッセージが表示されます（数値は実際の読み取り状況によって変わります）。メッセージの形式を変更した後など、別のクライアントから想定より短いメッセージが届くことがあります。読み取る前に `Remaining` を確認するか、読み取り処理を `try` で囲み、`Exception` を捕捉します（デバッグビルドでは `catch (IndexOutOfRangeException)` で捕捉できません。[捕捉できるエラー](index.md#errors-you-can-catch)を参照）。

## 送信と受信 [#sending-and-receiving]

次のスクリプトはワールド、プロップ、アバターで動作します。タグ付きの状態メッセージを送信し、ほかのクライアントで読み取ります。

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

`SendMessage(BufferWriter, ...)` は `writer.Span` を送信します。ゲームは呼び出し中にバイト列をコピーするため、呼び出しの直後に書き込み用のインスタンスを破棄できます。`Dispose` は配列を共有プールに返し、その配列への参照を解除します。破棄後のインスタンスは使ってはいけません。

`BufferReader` は `ref struct` のため、フィールドに保持したりボックス化したり、`await` をまたいで保持したりできません。イベントハンドラー内で生成から読み取りまでを済ませ、後から使う値は通常のフィールドにコピーします。メッセージのスパン自体もイベントハンドラーの実行中に限り有効です。

## バッファーの拡張、巻き戻し、領域の確保 [#growing-rewinding-and-reserving]

書き込み用のインスタンスは、少なくとも `initialSize` バイトの配列から使用を開始します。書き込みが配列の末尾に達する場合は必要な容量の 2 倍の配列を借り、内容をコピーして元の配列を返します。`initialSize` を普段送信するメッセージのサイズに合わせると、このコピーを減らせます。

`Position` を設定すると次の書き込み位置が変わります。`Span` の末尾は常に `Position` なので、位置を戻すと送信するデータが短くなります。`Advance(int byteCount)` は指定したバイト数だけ、内容を消去せずに位置を進めます。プールから借りた配列に以前のデータが残っていることがあるため、飛ばした領域はスクリプトで埋めます。たとえば、後から確定したデータの長さを書き込みます。

ネットワークメッセージのサイズは小さく抑えます。ゲームは 1 件で 8113 バイトを超えるメッセージや、送信キューの合計が 262144 バイトを超える原因となるメッセージを、エラーを出さずに破棄します（[ネットワーク通信](../networking.md)を参照）。

## ファイルへの保存 [#saving-files]

`FileStorage.WriteFile(string, Span<byte>)` に同じスパンを渡せるため、ワールドのセーブファイルにも書き込み用のインスタンスを使用できます。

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

上の例のように最初にバージョン番号を書き込むと、ワールドを更新した後も古いセーブファイルを読み取れるようにできます。この処理にはプレイヤーによるファイルストレージの許可が必要です。現在のゲームビルドでは、新しいファイル名に対する最初の `WriteFile` に `FileStorageReadRawFiles` も必要です。権限や容量上限については[ファイルストレージ](../file-storage.md)で確認できます。

## 関連ページ [#related]

[ネットワーク通信](../networking.md)と[ファイルストレージ](../file-storage.md)も参照できます。[シリアライズ](../serialization.md)では、ここで扱うバイト列の読み書きとは別の仕組みである Inspector のフィールドの保存について説明しています。
