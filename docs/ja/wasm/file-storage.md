---
title: ファイルストレージ
description: CVR のワールドスクリプトがセッションをまたいで使うファイルの保存形式、ユーザーが許可する容量上限、現行のゲームビルドの不具合を説明します。
tags: [wasm, storage]
source: "WasmScripting.FileStorageManager (Assembly-CSharp.dll)"
sourceHash: "1c1571744847"
---

ワールドスクリプトは、セッションをまたいでデータを保存できます。プロップやアバターでは使えません。ファイルは、ローカルのアプリケーションデータフォルダーにあるワールドごとの `ChilloutVR/WorldData/{worldId}/LocalStorage/` に保存されます。ファイルごとにランダムな 128 バイトのキーでデータを XOR マスクします。スクリプトからは名前を指定し、ディスク上ではその名前のハッシュで保存されるため、キーバリューストアとして扱えます。容量上限はワールド権限で決まり、リクエストで増量を求めない限り 4 MB です。

## 前提条件

ワールドスクリプトで使ってください。`FileStorage` の関数はワールド用リンカーにだけ存在します。プロップやアバターでは、どの呼び出しも既定値を返すだけのスタブです。

ユーザーがワールド権限の `FileStorageApiAllowed` を許可する必要もあります。許可されるまでは、どの呼び出しも "File Storage API is currently not permitted." というメッセージの `WasmAccessDeniedException` をスローします（[ワールド権限](world-permissions.md)を参照）。書き込むデータは、許可された `FileStorageStorageLimit` の範囲内に収めてください。

現行のゲームビルドでファイルを作成するには、`FileStorageReadRawFiles` も必要です。この権限がないと、まだ存在しない名前を検索してもファイルが見つからず、その名前への最初の `WriteFile` が `ArgumentNullException` をスローします。詳しくは[現行のゲームビルドでの違い](#differences-in-the-current-game-build)を参照してください。

## 権限のリクエスト

現行の CCK スタブでは、`WasmScripting.FileStorage` はすべての呼び出しをそのまま `FileStorageManager` に渡すラッパーです。`CanUseFileStorage` や `RequestUseFileStorage` といったヘルパーはないため、スクリプトから `WorldPermissions.Request` を呼び出してください。現行のゲームビルドで新規ファイルを作成できるように、生ファイルの読み取り権限もリクエストしてください。

```csharp
var granted = WorldPermissions.CurrentPermissions;
if (!granted.FileStorageApiAllowed || !granted.FileStorageReadRawFiles)
{
    WorldPermissions.Request(new WorldPermissions
    {
        FileStorageApiAllowed = true,
        FileStorageReadRawFiles = true,
        FileStorageStorageLimit = 4_194_304,
    });
    return;
}

byte[] save = FileStorage.FileExists("save.dat")
    ? FileStorage.ReadFile("save.dat").Bytes
    : null; // no save yet, start from the initial state
```

続いて `OnWorldPermissionsChanged` を処理し、ユーザーの許可後に中断した処理を再開します。ユーザーはストレージを許可しても生ファイルの読み取りを拒否できるため、両方のフラグを確認してください。

```csharp
void OnWorldPermissionsChanged()
{
    var granted = WorldPermissions.CurrentPermissions;
    if (granted.FileStorageApiAllowed && granted.FileStorageReadRawFiles) LoadFromDisk();
}
```

## 公開 API

`FileStorageBindings`（CCK 側では `WasmScripting.FileStorageBindings`）は、`CVR` インポートモジュールに 11 個のホスト関数を定義します。これらはワールド用リンカーにだけバインドされます。各関数は `(Any, Any, Any)` でアクセスチェックを行い、続けて `FileStorageManager.CheckAPIAccess` を呼び出します。

| ゲスト API（`WasmScripting.FileStorage`） | ホストインポート | 補足 |
| --- | --- | --- |
| `CVRFile ReadFile(string name)` | `FileStorage_fn_ReadFile_1` | ファイル全体を読み取ります。ホストがゲストメモリに結果の領域を確保します。 |
| `CVRFile ReadFile(string name, int offset, int length)` | `FileStorage_fn_ReadFile_2` | 指定範囲を読み取ります。範囲がファイル末尾を超えると空になります。 |
| `void WriteFile(string name, Span<byte> bytes)` | `FileStorage_fn_WriteFile_1` | ファイル全体を置き換えます。容量上限が適用されます。 |
| `void WriteFile(string name, Span<byte> bytes, int offset)` | `FileStorage_fn_WriteFile_2` | 本来は指定のオフセットに書き込みますが、現行のゲームビルドでは末尾に追記します（後述）。 |
| `void DeleteFile(string name)` | `FileStorage_fn_DeleteFile_1` | |
| `void RenameFile(string oldName, string newName)` | `FileStorage_fn_RenameFile_1` | 同じワールド内で名前を変更します。変更先の名前がすでに存在すると `IOException` をスローします。 |
| `bool FileExists(string name)` | `FileStorage_fn_FileExists_1` | |
| `string[] GetFiles()` | `FileStorage_fn_GetFiles_1` | すべてのファイル名を返します。 |
| `int GetFileSize(string name)` | `FileStorage_fn_GetFileSize_1` | 現行のゲームビルドでは、ヘッダーを含むディスク上のバイト数を返します。 |
| `long GetTotalSize()` | `FileStorage_fn_GetTotalSize_1` | このワールドの使用量をバイト単位で返します。 |
| `long GetTotalCapacity()` | `FileStorage_fn_GetTotalCapacity_1` | 現在の容量上限を返します。 |

ファイル名は、ゲストとホストの間で UTF-8 として受け渡されます（`WasmBindingUtils.ReadString`）。

## ディスク上の保存形式

```text
<LocalApplicationData>/ChilloutVR/WorldData/{worldId}/
  WasmPermissions.json       permission decisions (see World Permissions)
  LocalStorage/
    index.wasmdata           hash to original-name map
    {hash}.wasmdata          one committed file per entry
```

`FileStorageManager` は各 `.wasmdata` ファイルを次の形式で書き込みます。

```text
[ 1 byte      ] filename length (N), limit 100 chars
[ N bytes     ] UTF-8 filename
[ 128 bytes   ] random XOR key (one per file)
[ remaining   ] data XOR-masked with the 128-byte key (repeating)
```

書き込み先はまず `{hash}.part.wasmdata` です。書き込みが終わると、ゲームは古い `{hash}.wasmdata` を削除し、その場所に一時ファイルを移動します。書き込みの途中で例外が発生した場合もこの処理が行われるため、失敗するとデータが途中で切れたファイルが残ることがあります。

`index.wasmdata` も、他の `.wasmdata` ファイルと同様に容量上限と 1000 ファイルの上限に含まれます。現行のゲームビルドでは、インデックスに一致するレコードがあってもファイルを特定せずに検索を打ち切り、フォルダーの走査に切り替えます。走査でファイルが見つかると、ゲームはインデックスの読み取りを止めた位置に（32 ＋名前の長さ）× 2 ＋ 2 バイトのレコードを書き込みます。インデックスが小さい場合、その位置はファイル末尾なので、インデックスが大きくなります。インデックスが読み取りバッファーより大きい場合や、途中で一致するレコードが見つかって検索を打ち切った場合は、既存のデータを上書きすることがあります。そのため、インデックスからファイルを正確に把握することはできません。インデックスのサイズはそのまま使用量に加算されます。

## ファイル名の指定

`"player_stats.bin"` や `"session/last-run.json"` のような論理名を渡します。名前はハッシュ化されるため、スラッシュを含めてもサブフォルダーは作られず、ディスク上では常に 1 つのハッシュで識別されます。名前空間は階層のない 1 つの領域として扱い、ファイルを分類したいときは名前自体にその情報を含めてください。

## 容量上限

リクエストの既定値は 4 MB です（`WorldPermissions` と CCK スタブの `FileStorageStorageLimit = 4194304`）。リクエストが一度も適用されていないワールドの上限は 0 です。ユーザーは、最初の権限の確認ダイアログや、その後の CVR の UI で、1 KB から 16 GB までの 46 段階から上限を選べます。

書き込みによって `sum(file sizes) + bufferSize` が `_maxSizeLimit` を超える場合、`FileStorageManager.CheckCanWrite` がフォルダー内のファイルを調べて書き込みを拒否し、例外が発生します。すでに 1000 個の `.wasmdata` がある状態で新規作成した場合も例外が発生します（`MaxFileLimit = 1000`）。`GetTotalCapacity()` は現在の上限を、`GetTotalSize()` はヘッダーとインデックスを含む現在の使用量を返します。

## 生ファイル

もう一方のフラグ `FileStorageReadRawFiles` を使うと、ユーザー自身が置いた生ファイル（スクリプトが書き込んでいないファイル）を、容量上限の対象外としてワールドから読み取れます。ユーザーが明示的にフォルダーに入れた、大容量の読み取り専用コンテンツパックを想定しています。書き込みには引き続き容量上限が適用されます。

現行のゲームビルドでは、この権限の有無にかかわらず、`GetFiles` は `LocalStorage/` にある、末尾が `.wasmdata` でないファイルをすべて一覧に含めます。名前で読み取るには権限が必要です。これらのファイルは `IsUserFile` として扱われ、XOR マスクも容量上限も適用されません。`DeleteFile` や `RenameFile` を呼び出すと、ユーザーのファイル自体が削除または移動されます。

## 現行のゲームビルドでの違い

ゲームビルド（public-scripting、ビルド 27001621）の `FileStorageManager` は、CCK 4.0.3-Preview.2-WASM に含まれるものより古い実装です。エディター内テストモードでは CCK 側の実装が動くため、Play Mode で保存できるスクリプトでも、ゲーム内では失敗することがあります。スクリプトは現行のゲームビルドの列に合わせて書いてください。

| 呼び出し | 現行のゲームビルド | エディター上の CCK 4.0.3-Preview.2-WASM |
| --- | --- | --- |
| 存在しないファイル名を指定した `WriteFile(name, bytes)` または `RenameFile` | `FileStorageReadRawFiles` が許可されていないと `ArgumentNullException` をスローします。 | ファイルを作成します。 |
| 存在しないファイル名を指定した `WriteFile(name, bytes, offset)` | 生ファイルの読み取り権限の有無にかかわらず、例外（`ArgumentNullException` または `FileNotFoundException`）をスローします。 | ファイルを作成します。 |
| 存在しないファイル名を指定した `ReadFile(name)` または `GetFileSize(name)` | 例外をスローします。生ファイルの読み取り権限がなければ `ArgumentNullException`、あれば `FileNotFoundException` です。 | 空のファイルまたは `0` を返します。 |
| 存在しないファイル名を指定した `DeleteFile(name)` | 生ファイルの読み取り権限がなければ `ArgumentNullException` をスローします。 | 何もしません。 |
| `WriteFile(name, bytes, offset)` で `offset` が 0 より大きい場合 | オフセットにかかわらず、元の内容をすべて残し、末尾に `bytes` を追記します。 | 先頭の `offset` バイトをコピーし（元の末尾を超えた分はゼロで埋めます）、`bytes` を書き込んでから、元の残りの内容を残します。 |
| `ReadFile(name, offset, 0)` で `offset` が 0 より大きい場合 | 空のファイルを返します。 | `offset` から末尾までを読み取ります。 |
| `GetFileSize(name)` | 129 バイトのヘッダーとファイル名を含むディスク上のサイズを返します。 | データ部分の長さだけを返します。 |
| `GetFiles()` | 生ファイルの読み取り権限の有無にかかわらず、末尾が `.wasmdata` でないファイルもすべて一覧に含めます。 | 生ファイルの読み取りが許可された場合だけ、ユーザーのファイルを一覧に含めます。 |
| `GetTotalSize()` を他の呼び出しが `LocalStorage/` を作成する前に呼び出した場合 | `DirectoryNotFoundException` をスローします。 | `0` を返します。 |
| ユーザーの生ファイルに対する `DeleteFile` または `RenameFile` | ファイルを削除または移動します。 | `UnauthorizedAccessException` をスローします。 |
| 負の `offset` または `length` | チェックしません。 | `ArgumentOutOfRangeException` をスローします。 |
| ASCII 以外の文字を含む名前 | 保存はできますが、検索では見つかりません。ヘッダーに記録した文字数を検索時に UTF-8 のバイト数と比較するためです。 | 使用できます。 |
| `index.wasmdata` | ファイルを見つけるためには使われません。既存ファイルを見つけた呼び出しが書き込むため、サイズが増えたり、既存のレコードが上書きされたりします。 | 使用しません。 |

新しい実装がゲームビルドに入るまでは、`FileStorageReadRawFiles` と `FileStorageApiAllowed` を一緒にリクエストし、ファイル名は ASCII に限定してください。`ReadFile`、`GetFileSize`、`DeleteFile` の前に `FileExists` を呼んでください（`FileExists` を一度呼ぶと、`GetTotalSize` に必要なフォルダーも作られます）。ファイルを作成する前に両方のフラグを確認し、一部だけを書き換えたい場合も `WriteFile(name, bytes)` でファイル全体を書き直してください。追記するには、まず `WriteFile(name, bytes)` でファイルを作成し、ファイルが存在してから `WriteFile(name, bytes, GetFileSize(name))` を使ってください。ゲームビルドでは、オフセットが 0 より大きければ必ず末尾に追記されます。

## 書き込みのアトミック性

全体を書き込むときは一時ファイルを経由します。現行のゲームビルドでは、一時ファイルを所定の位置に移動する前に古いファイルを削除し、書き込みが失敗した後でも移動を行います。セーブデータの消失を避けたい場合は、別のコピーを残すか、データにバージョンを表す 1 バイトを含めてください。部分書き込みにもアトミック性はありません。

## セキュリティ

このストレージには暗号学的な安全性がありません。ファイル内の決まった位置にあるキーで XOR を取るだけなので、データは見えにくくなるだけで、ファイルシステムにアクセスできる人なら誰でも読み取れます。認証情報やトークンなどの機密情報は入れず、通常のセーブデータの保存に使ってください。

保存内容は `{worldId}` フォルダーに属します。ワールドごとに容量上限と名前空間が分かれています。

## バイナリデータの扱い

ファイルには型情報のないバイト列が入ります。シリアライズ形式は自分で選んでください。

| データ | 形式 |
|------|--------|
| 少量の構造化された状態データ | JSON（.NET の `System.Text.Json` で利用できます）。 |
| 固定レイアウトのバイナリ | `BinaryWriter`／`BinaryReader`、または `MemoryMarshal.AsBytes`。 |
| プリミティブ型の配列 | 高速に再利用するには `MemoryMarshal.AsBytes` を単独で使います。 |

## 実装の参照先

| 型 | 役割 |
|------|------|
| `FileStorageManager` | ディスク上の XOR 形式、容量上限、最大 1000 ファイル、ファイル名の上限 100 文字。 |
| `FileStorageBindings` | ホストバインディング（11 関数）。 |
| `CVRFile` | ゲストに返す値のラッパー（`byte[] Bytes`、`int Length`）。 |
| `WasmScripting.FileStorage` | ゲスト向けのシム。 |

## 関連ページ

[ワールド権限](world-permissions.md)では権限フラグと容量上限のスライダーについて、[権限](permissions.md)ではワールド以外でこの API が使えない理由について説明しています。[ファイルストレージを使ったメモ帳のサンプル](examples/05-file-storage-notepad.md)では、これらを組み合わせた使い方を確認できます。
