---
title: ファイルストレージ
description: "ワールドスクリプトで次回訪問時にも使えるデータを保存する方法を解説します。API、容量上限と超過時の動作、ファイル名の規則、テストファイルの保存先。"
tags: [wasm, storage]
source: "WasmScripting.FileStorageManager (Assembly-CSharp.dll)"
sourceHash: "3670f716b4bc"
---

`FileStorage` を使うと、ワールドスクリプトからプレイヤーの PC にファイルを保存し、次回の訪問時に読み込めます。ゲームの進行状況や設定、ハイスコアの保存などに使えます。利用できるのはワールドスクリプトに限られ、プレイヤーが許可した場合に、そのプレイヤーが指定した容量上限の範囲内で保存できます。ファイルはプレイヤーごとに手元の PC に保存され、共有も同期もされないため、ほかのプレイヤーに必要な情報は [ネットワーク通信](networking.md) で送信します。

## 利用条件 [#before-you-can-use-it]

ワールドスクリプトである必要があります。プロップやアバターでも `FileStorage` の呼び出しはコンパイルできますが、エラーも出ず、何も処理されません。`FileExists` は `false`、`ReadFile` は空のファイル、`GetFiles` は空の配列、サイズを取得するメソッドは 0 を返します。書き込みも破棄され、いずれも例外は発生しません。

プレイヤーによる File Storage の許可も必要です。許可されるまでは `GetTotalCapacity()` 以外のすべての呼び出しで例外が発生し、メッセージは `File Storage API is currently not permitted.` で始まります。`WorldPermissions.Request` で許可を求め、`OnWorldPermissionsChanged` で `FileStorageApiAllowed` が許可されたことを確認してからストレージを使います。確認ダイアログ、一部の権限だけが許可されたときの処理、テスト方法は [ワールド権限](world-permissions.md) で説明しています。

現行のゲームビルドでは `FileStorageReadRawFiles` も要求します。この権限がないと、まだ存在しない名前のファイルは作成できず、その名前に対する最初の `WriteFile` で `ArgumentNullException` が発生します。既存ファイルの読み取りと上書きには `FileStorageApiAllowed` だけで十分です。詳細は [現行のゲームビルドでの違い](#differences-in-the-current-game-build) を参照します。

## API [#api]

`WasmScripting.FileStorage` のメンバーはすべて静的です。ファイル名は文字列、内容はバイト列で、データの形式は自由に選べます。

| メンバー | 現行のゲームビルドでの動作 |
| --- | --- |
| `CVRFile ReadFile(string fileName)` | ファイル全体を読み込みます。指定した名前のファイルが存在しないと例外が発生するため、先に `FileExists` を呼び出します。 |
| `CVRFile ReadFile(string fileName, int offset, int length)` | `length` バイトを `offset` の位置から読み込みます。範囲がファイルの末尾を超える場合と、`length` が 0 で `offset` が 0 より大きい場合は空のファイルを返します。 |
| `void WriteFile(string fileName, Span<byte> bytes)` | ファイルの内容を `bytes` で置き換えます。存在しなければ新規作成します。 |
| `void WriteFile(string fileName, Span<byte> bytes, int offset)` | 指定したオフセットから書き込むためのメソッドです。`offset` が 0 の場合はファイルの先頭を上書きして残りを保持し、`offset` が 0 より大きければどの値でも末尾に `bytes` を追加します。指定した名前のファイルがまだ存在しない場合は例外が発生します。 |
| `void DeleteFile(string fileName)` | ファイルを削除するためのメソッドです。現行のゲームビルドでは、スクリプトが保存したファイルを指定すると、名前を検索した際にゲームが開いたままのため、"The process cannot access the file ... because it is being used by another process" というメッセージとともに `IOException` が発生し、ファイルは残ります。Read User Files が許可されていれば、プレイヤーがフォルダーに入れたファイルは削除されます。 |
| `void RenameFile(string oldFileName, string newFileName)` | 変更前の名前のファイルが存在しない場合は何も処理しません。変更後の名前が使用済みなら "Target file already exists." というメッセージとともに `IOException` が発生します。保存済みファイルの場合は新しい名前でコピーを保存した後（このビルドでは Read User Files が必要です）、元のファイルの削除時に `IOException` が発生し、両方の名前でファイルが残ります。 |
| `bool FileExists(string fileName)` | 指定した名前のファイルが存在しなくても例外は発生せず、`false` を返します。`ReadFile`、`GetFileSize`、`DeleteFile` より先に呼び出します。[ファイル名の規則](#file-names) に違反する名前（末尾が `.wasmdata` の名前や、不正な文字を除くと空になる名前）では例外が発生します。 |
| `string[] GetFiles()` | 保存済みの全ファイルと、プレイヤーがフォルダーに入れた全ファイルの名前を返します。 |
| `int GetFileSize(string fileName)` | ディスク上のサイズを返します。データ本体に 129 バイトのヘッダーと名前の長さを加えた値です。 |
| `long GetTotalSize()` | ワールドの使用容量をバイト単位で返します。容量上限の判定と同じ計算方法です。ほかの呼び出しでワールドのフォルダーが作成されるまでは `DirectoryNotFoundException` が発生します。`FileExists` を一度呼び出せばフォルダーが作成されます。 |
| `long GetTotalCapacity()` | 容量上限をバイト単位で返します。権限がなくても使えます。プレイヤーが一度も権限の要求に回答していないワールドでは 0 を返します。 |

`CVRFile` には `Bytes` と `int Length` の 2 つのメンバーがあります。ゲーム内の `Bytes` は `Span<byte>` で、`CVRFile` が所有するメモリを参照しています。そのオブジェクトがガベージコレクションで回収されるとメモリも解放されます。その場で読み取るだけでなく、データを保持して使う場合は `file.Bytes.ToArray()` でコピーします。Unity でスクリプトをコンパイルする際に参照する CCK 側の定義では `Bytes` は `byte[]` なので、`using System.Linq;` を追加して両方の環境でこの行をコンパイルできるようにします。

このページに記載する例外の型は、ゲームのログに表示される名前です。スクリプトでは `Exception` として捕捉でき、`e.GetBaseException().Message` でゲーム側のメッセージを取得できます（理由は [コンパイルエラーとデバッグ](errors-and-debugging.md#exceptions-in-your-script) を参照します）。ストレージの処理は `try`/`catch` で囲みます。

## 容量上限 [#the-quota]

容量上限は、プレイヤーがそのワールドについて保存した `FileStorageStorageLimit` です。権限の要求に回答した際のスライダーの値が使われ、要求時の既定値を変更しなければ 4 MB、一度も回答していなければ 0 です。`GetTotalCapacity()` で上限を、`GetTotalSize()` で使用容量を取得できます。

保存済みファイルは、データ本体に 129 バイトとファイル名の長さを加えたディスク上のサイズで使用容量に算入されます。フォルダーには `index.wasmdata` もあり、呼び出しで既存ファイルが見つかるたびにゲームが更新します。このファイルは保存済みファイルの検索には使われませんが、使用容量には含まれます。プレイヤー自身がフォルダーに入れたファイルの容量は算入されません。

| 制限 | 動作 |
| --- | --- |
| 容量上限 | 書き込むと合計が上限を超える場合は、書き込み前に例外が発生し、既存のファイルはそのまま残ります。メッセージは "The directory size limit was reach. Writing of files that crosses this limit is not allowed. Delete or overwrite files to write more" です。上書きの場合はサイズの差分だけを計算します。判定には書き込むバイト数が含まれますが、新規ファイルのヘッダーは含まれないため、ヘッダーの分だけ上限を超えることがあります。 |
| 1000 ファイル | フォルダーにすでに 1000 個の保存済みファイルがある状態で新規作成すると、"The max file limit was reached. Creating more files are not allowed. Delete other files to create more" というメッセージとともに例外が発生します。ゲームのインデックスファイルも 1000 個のうちの 1 個に含まれます。現行のゲームビルドでは `DeleteFile` で保存済みファイルを削除できないため、新しい名前を作らず、既存の名前を再利用します。 |
| 容量上限の引き下げ | プレイヤーが使用容量を下回る値に上限を引き下げても、ファイルは残り、読み取りもできます。ただし、書き込み後の合計が上限内に収まる場合にしか書き込めません。現行のゲームビルドでは `DeleteFile` で保存済みファイルを削除できないため、スクリプトで使用容量を減らすには、より少ないデータでファイルを上書きするしかありません。その 1 回の上書きで合計を上限内に収める必要があります（上書きではサイズの差分だけを計算します）。 |

さらに容量が必要なら、`FileStorageStorageLimit` にスライダーで選べるより大きな値を指定して再度許可を求めるか、プレイヤーにメインメニューのワールドの Permissions ページを案内します。プレイヤー自身がそこで上限を引き上げられます。

## ファイル名 [#file-names]

スクリプトでは名前でファイルを指定しますが、ゲームはその名前のハッシュをファイル名として保存します。階層のない単一の名前空間なので、分類が必要なら `slot1-progress.bin` のように名前自体に含めます。

| 規則 | 動作 |
| --- | --- |
| Windows でファイル名に使えない文字（`\ / : * ? " < > \|` と制御文字）を除去し、先頭と末尾の空白を取り除きます | `saves/slot1.bin` と `savesslot1.bin` は同じファイルになります。除去後に名前が空になると "Given file name is not valid" というメッセージとともに `ArgumentException` が発生します。 |
| 末尾が `.wasmdata` の名前は使用できません | "Accessing raw contents of internal files is not allowed." というメッセージとともに `UnauthorizedAccessException` が発生します。 |
| ASCII 文字だけを使います | ASCII 以外の文字を含む名前でも保存はできますが、現行のゲームビルドでは再び検索できません。`FileExists` は `false` を返し、ファイルは使用容量に算入されたままで、`GetFiles` では文字化けした名前が返ります。 |
| 名前は 100 文字以下にします | 長い名前は 101 文字に切り詰められます。101 文字の名前のファイルが 1 つでも存在すると、`GetFiles` で例外が発生します。 |
| 大文字と小文字は区別されます | `Save.bin` と `save.bin` は別々のファイルです。 |

## プレイヤー自身のファイルの読み取り [#reading-the-players-own-files]

`FileStorageReadRawFiles`（確認ダイアログでは Read User Files）が許可されると、`ReadFile` でプレイヤーがワールドの `LocalStorage` フォルダーにコピーしたファイルも名前で検索でき、ディスク上の内容をそのまま取得できます。使用容量には算入されません。エミュレーターの ROM など、プレイヤーが用意したコンテンツをワールドに読み込むときに使えます。同じ名前の保存済みファイルがある場合は、そちらが優先されます。

`GetFiles` は Read User Files の許可にかかわらずプレイヤーのファイルを一覧に含めます。権限が必要なのは読み取り時です。確認ダイアログではワールドがこのファイルを変更できないと案内していますが、現行のゲームビルドでは Read User Files が許可されていると、その名前に対する `DeleteFile` でプレイヤーのファイルが削除されるため、変更を加えないようにします。`RenameFile` を呼び出すと新しい名前でコピーが保存された後に例外が発生し、プレイヤーのファイルは残ります。同じ名前に `WriteFile` で書き込むと保存済みファイルが作成され、以降はプレイヤーのファイルが隠れます。

## 現行のゲームビルドでの違い [#differences-in-the-current-game-build]

public-scripting のビルド 27823568 に含まれるストレージの実装は CCK 4.0.3-Preview.2-WASM のものより古く、Unity エディターのテストモードでは CCK 側の実装が動作します。エディターで問題なく保存できてもゲーム内では失敗する場合があるため、表のゲーム側の動作に合わせてスクリプトを作成します。

| 呼び出し | 現行のゲームビルド | エディター内の CCK 4.0.3-Preview.2-WASM |
| --- | --- | --- |
| 存在しないファイル名に対する `WriteFile(name, bytes)` または `RenameFile` | `ArgumentNullException` が発生します（`FileStorageReadRawFiles` が許可されている場合を除きます） | ファイルを作成します |
| 存在しないファイル名に対する `WriteFile(name, bytes, offset)` | 生ファイルの読み取りの許可にかかわらず例外が発生します（`ArgumentNullException` または `FileNotFoundException`） | ファイルを作成します |
| 存在しないファイル名に対する `ReadFile(name)` または `GetFileSize(name)` | 例外が発生します（生ファイルの読み取りが未許可なら `ArgumentNullException`、許可済みなら `FileNotFoundException`） | 空のファイルまたは `0` を返します |
| 存在しないファイル名に対する `DeleteFile(name)` | 生ファイルの読み取りが許可されていなければ `ArgumentNullException` が発生します | 何も処理しません |
| 保存済みファイルに対する `DeleteFile` | `IOException` が発生し、ファイルは残ります | 削除します |
| 保存済みファイルに対する `RenameFile` | 新しい名前で保存した後に `IOException` が発生し、両方の名前でファイルが残ります | 名前を変更します |
| `WriteFile(name, bytes, offset)` で `offset` が 0 より大きい場合 | オフセットの値にかかわらず元の内容をすべて保持し、末尾に `bytes` を追加します | 先頭から `offset` バイトをコピーし（末尾を超える部分は 0 で埋めます）、`bytes` を書き込んでから元の内容の残りを保持します |
| `ReadFile(name, offset, 0)` で `offset` が 0 より大きい場合 | 空のファイルを返します | `offset` から末尾まで読み込みます |
| `GetFileSize(name)` | ディスク上のサイズ（129 バイトのヘッダーと名前の長さを含む） | データ本体の長さのみ |
| `GetFiles()` | 生ファイルの読み取りの許可にかかわらず、プレイヤーがフォルダーに入れた全ファイルも一覧に含めます | 生ファイルの読み取りが許可されている場合に限り、プレイヤーのファイルを一覧に含めます |
| ほかの呼び出しでフォルダーを作成する前の `GetTotalSize()` | `DirectoryNotFoundException` が発生します | `0` を返します |
| プレイヤーのファイルに対する `DeleteFile` | 削除します | `UnauthorizedAccessException` が発生します |
| プレイヤーのファイルに対する `RenameFile` | 新しい名前でコピーを保存した後に `IOException` が発生し、プレイヤーのファイルは残ります | `UnauthorizedAccessException` が発生します |
| 負の `offset` または `length` | チェックされません | `ArgumentOutOfRangeException` が発生します |
| ASCII 以外の文字を含む名前 | 保存されますが、再び検索できません | 使用できます |
| `index.wasmdata` | ファイルの検索には使われませんが、既存ファイルが見つかった呼び出しで更新され、使用容量に算入されます | 使用しません |

新しい実装がゲームに取り込まれるまでは、`FileStorageReadRawFiles` を `FileStorageApiAllowed` とあわせて要求し、ファイル名は短い ASCII 文字列にします。`FileExists` で存在を確認してから `ReadFile`、`GetFileSize`、`DeleteFile` を呼び出します（1 回の `FileExists` で `GetTotalSize` に必要なフォルダーも作成されます）。ファイルを作成する前には両方の権限フラグを確認し、オフセットを指定して部分的に書き換える代わりに `WriteFile(name, bytes)` でファイル全体を書き直します。末尾に追記する場合は `WriteFile(name, bytes)` でファイルを作成し、存在するようになってから `WriteFile(name, bytes, GetFileSize(name))` を使います。現行のゲームビルドでは 0 より大きいオフセットならすべて末尾への追記になるため、この方法で動作します。

## 安全な保存 [#saving-safely]

ファイル全体を書き込む場合は一時ファイルに書き込み、元のファイルと置き換えます。現行のゲームビルドでは元のファイルを先に削除し、ディスクがいっぱいになった場合など、書き込みが途中で失敗しても置き換えが行われるため、内容が途中で途切れたファイルが残ることがあります。容量上限に達した場合は、ファイルに変更を加える前に例外が発生するため問題ありません。失うと困るセーブデータは、下のサンプルのように 2 つのコピーを交互に書き込み、データにバージョン番号を含めて破損したファイルや古い形式のファイルを識別できるようにします。

ゲームはファイルごとにランダムなキーで内容をマスクし、そのキーも同じファイルに保存します。確認ダイアログでは暗号化と説明されていますが、簡単には内容が分からなくなる程度で、誰でも自分のセーブデータを読み取ったり編集したりできます。ストレージには機密情報を置かず、プレイヤーが値を変更できることを考慮し、読み込んだ値はすべてチェックします。

## サンプル [#example]

このワールドスクリプトでは 2 つのセーブスロットを交互に使って書き込み、正常に読み込めるうちで最も新しいデータを読み込みます。ボタンから、または値を変更した後にスクリプトから `Save` を呼び出します。

```csharp
using System;
using System.Linq;
using UnityEngine;
using WasmScripting;

// World script. Keeps two save slots and writes them in turn, so a write that fails
// partway can only damage the older copy. Loads the newest slot that reads back cleanly.
public partial class TwoSlotSave : WasmBehaviour
{
    const uint Magic = 0x31564153; // "SAV1"
    static readonly string[] Slots = { "save-a.bin", "save-b.bin" };

    public int coins;
    public int level = 1;

    uint sequence;  // goes up by one with every save
    bool canRead;   // FileStorageApiAllowed
    bool canCreate; // FileStorageReadRawFiles as well, needed to create files in this game build
    bool loaded;

    void Start()
    {
        WorldPermissions.Request(new WorldPermissions
        {
            FileStorageApiAllowed = true,
            FileStorageReadRawFiles = true,
        });
    }

    void OnWorldPermissionsChanged(WorldPermissions p)
    {
        try
        {
            canRead = p.FileStorageApiAllowed;
            canCreate = canRead && p.FileStorageReadRawFiles;
            if (canRead && !loaded)
            {
                loaded = true;
                LoadNewest();
            }
        }
        catch (Exception e)
        {
            Debug.LogError("[Save] " + e.GetBaseException().Message);
        }
    }

    [ExternallyVisible]
    public void Save()
    {
        if (!canRead) return;
        string slot = Slots[(int)((sequence + 1) % 2)];
        try
        {
            if (!canCreate && !FileStorage.FileExists(slot)) return;
            using var w = new BufferWriter(16);
            w.Write(Magic);
            w.Write(sequence + 1);
            w.Write(coins);
            w.Write(level);
            FileStorage.WriteFile(slot, w.Span);
            sequence++;
        }
        catch (Exception e)
        {
            // The quota or the file limit was reached, or storage was just turned off.
            Debug.LogWarning("[Save] could not save " + slot + ": " + e.GetBaseException().Message);
        }
    }

    void LoadNewest()
    {
        bool found = false;
        foreach (string slot in Slots)
        {
            if (!TryRead(slot, out uint seq, out int savedCoins, out int savedLevel)) continue;
            if (found && seq <= sequence) continue;
            found = true;
            sequence = seq;
            coins = savedCoins;
            level = savedLevel;
        }
    }

    static bool TryRead(string slot, out uint seq, out int coins, out int level)
    {
        seq = 0;
        coins = 0;
        level = 1;
        try
        {
            if (!FileStorage.FileExists(slot)) return false;
            // Copy the bytes out: in the game, CVRFile.Bytes points at memory the
            // CVRFile frees later. (System.Linq makes this line compile in Unity too.)
            byte[] data = FileStorage.ReadFile(slot).Bytes.ToArray();
            var r = new BufferReader(data);
            if (r.Remaining != 16) return false;
            r.Read(out uint magic);
            r.Read(out seq);
            r.Read(out coins);
            r.Read(out level);
            // Players can edit or damage their files, so check every value.
            return magic == Magic && coins >= 0 && level >= 1 && level <= 100;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Save] could not read " + slot + ": " + e.GetBaseException().Message);
            return false;
        }
    }
}
```

この例のようにバイト列をまとめるには [BufferWriter と BufferReader](api/buffer-reader-writer.md) が便利です。[ファイルストレージに保存するメモ帳](examples/05-file-storage-notepad.md) のサンプルではテキストを保存し、[ワールド権限](world-permissions.md#complete-example) にはプレイヤーがストレージを許可しなくても動作する設定保存のサンプルがあります。

## ファイルの保存先 [#where-the-files-are]

ワールドごとに専用のフォルダーが用意されるため、容量上限もファイル名もワールドごとに独立しています。

| システム | フォルダー |
| --- | --- |
| Windows | `%LOCALAPPDATA%\ChilloutVR\WorldData\<world ID>\LocalStorage\` |
| Linux（Proton 使用時） | ゲームのある Steam ライブラリ内の `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/Local/ChilloutVR/WorldData/<world ID>/LocalStorage/` |

ワールドの権限ページの Open Storage Folder ボタンでこのフォルダーを開けます。保存済みファイルの名前は `<hash>.wasmdata` になるため、ファイル名で中身を区別することはできません。プレイヤーがフォルダーに入れたファイルは元の名前のままです。Build & Test のセッションには公開済みワールドとは異なるワールド ID が割り当てられます。テスト時に保存データを初期化するには、ワールドから退出し、`LocalStorage` フォルダーを削除してから再びワールドを読み込みます。権限の確認ダイアログも再表示するには、同じ階層にある `WasmPermissions.json` も削除します。

## 関連ページ [#related]

[ワールド権限](world-permissions.md) ではストレージの許可の求め方と容量上限を説明しています。[制限](limits.md) ではすべての制限をまとめて確認でき、[スクリプトからアクセスできるもの](permissions.md) ではストレージ以外でスクリプトが操作できる範囲を説明しています。
