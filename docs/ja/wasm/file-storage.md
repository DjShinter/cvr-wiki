---
title: ファイルストレージ
description: CVR のワールドスクリプトでセッションをまたいでデータを保存する方法と、ディスク上の保存形式、ユーザーが許可する容量上限、現行のゲームビルドで起きる不具合を説明します。
tags: [wasm, storage]
source: "WasmScripting.FileStorageManager (Assembly-CSharp.dll)"
sourceHash: "e0f2cca18d79"
---

ワールドスクリプトでは、セッションをまたいで使うデータをファイルに保存できますが、プロップやアバターのスクリプトにはこの機能がありません。ゲームはファイルごとにランダムな 128 バイトのキーでデータを XOR マスクし、ローカルのアプリケーションデータフォルダー内にあるワールド別の `ChilloutVR/WorldData/{worldId}/LocalStorage/` に保存します。スクリプトで指定した名前のハッシュがディスク上のファイル名になるため、キーバリューストアと同じように扱えます。容量上限はワールド権限で決まり、権限をリクエストするときに増量を指定しなければ 4 MB です。

## 前提条件 [#prerequisites]

利用にはワールドスクリプトが必要です。`FileStorage` の関数がバインドされているのはワールド用リンカーだけで、プロップやアバターから呼び出しても、スタブが既定値を返すだけです。

ワールド用リンカーを使う場合も、ユーザーがワールド権限の `FileStorageApiAllowed` を許可するまでは、すべての呼び出しで "File Storage API is currently not permitted." というメッセージを伴う `WasmAccessDeniedException` が発生します。権限の仕組みは[ワールド権限](world-permissions.md)で確認できます。書き込むデータは、許可された `FileStorageStorageLimit` を超えない範囲に収める必要があります。

現行のゲームビルドでファイルを新規作成する場合は、`FileStorageReadRawFiles` の許可も必要です。未作成のファイル名を指定したとき、この権限がなければ検索結果が空になり、その名前で初めて `WriteFile` を呼び出すと `ArgumentNullException` が発生します。詳しい挙動は[現行のゲームビルドでの違い](#differences-in-the-current-game-build)にまとめています。

## 権限のリクエスト [#permission-request]

現行の CCK スタブにある `WasmScripting.FileStorage` は、呼び出しをすべて `FileStorageManager` にそのまま渡すだけのラッパーで、`CanUseFileStorage` や `RequestUseFileStorage` に相当するヘルパーはありません。そのため、スクリプトから `WorldPermissions.Request` を直接呼び出し、現行のゲームビルドでもファイルを新規作成できるよう、生ファイルの読み取り権限もあわせてリクエストします。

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

ユーザーの許可を待って中断した処理は、`OnWorldPermissionsChanged` を受け取ってから再開します。ユーザーがファイルストレージを許可しても、生ファイルの読み取りは拒否する場合があるため、再開前に両方のフラグを確認します。

```csharp
void OnWorldPermissionsChanged()
{
    var granted = WorldPermissions.CurrentPermissions;
    if (granted.FileStorageApiAllowed && granted.FileStorageReadRawFiles) LoadFromDisk();
}
```

## 公開 API [#api-surface]

`FileStorageBindings`（CCK 側の型は `WasmScripting.FileStorageBindings`）が `CVR` インポートモジュールに定義する 11 個のホスト関数は、ワールド用リンカーにだけバインドされます。どの関数も、まず `(Any, Any, Any)` でアクセスチェックを行い、次に `FileStorageManager.CheckAPIAccess` を呼び出します。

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

ゲストとホストの間では、ファイル名を UTF-8 で受け渡します（`WasmBindingUtils.ReadString`）。

## ディスク上の保存形式 [#on-disk-layout]

```text
<LocalApplicationData>/ChilloutVR/WorldData/{worldId}/
  WasmPermissions.json       permission decisions (see World Permissions)
  LocalStorage/
    index.wasmdata           hash to original-name map
    {hash}.wasmdata          one committed file per entry
```

`FileStorageManager` が書き込む各 `.wasmdata` ファイルの構成は、次のとおりです。

```text
[ 1 byte      ] filename length (N), limit 100 chars
[ N bytes     ] UTF-8 filename
[ 128 bytes   ] random XOR key (one per file)
[ remaining   ] data XOR-masked with the 128-byte key (repeating)
```

ゲームはまず `{hash}.part.wasmdata` に書き込み、処理を終えると古い `{hash}.wasmdata` を削除して、その場所に一時ファイルを移動します。書き込みの途中で例外が発生しても置き換えは行われるため、元のファイルの代わりに、データが途中までしか入っていないファイルが残ることがあります。

`index.wasmdata` も他の `.wasmdata` ファイルと同様に、容量上限と 1000 ファイルの上限を判定する際の集計に含まれます。現行のゲームビルドではインデックスからファイルを特定できず、一致するレコードがあっても、その時点で検索を打ち切ってフォルダーの走査に切り替えます。走査でファイルが見つかると、ゲームはインデックスの読み取りを止めた位置に、（32 ＋ 名前の長さ）× 2 ＋ 2 バイト分のレコードを新たに書き込みます。インデックスが小さければ通常は末尾への書き込みとなってサイズが増えますが、インデックスが読み取りバッファーより大きい場合や、途中で一致するレコードが見つかった場合は、既存のデータを上書きすることがあります。こうした挙動のため、インデックスからファイルを正確に特定することはできませんが、インデックスのサイズはそのまま使用量に含まれます。

## ファイル名の指定 [#addressing]

ファイルを指定するときは、`"player_stats.bin"` や `"session/last-run.json"` のような論理名を渡します。ディスク上のファイル名は論理名から求めた 1 つのハッシュになるため、名前にスラッシュを入れてもサブフォルダーは作られません。名前空間は階層を持たないので、ファイルを分類する場合は、分類が分かるように論理名を付けます。

## 容量上限 [#quota]

リクエストで指定する容量上限の既定値は 4 MB です（`WorldPermissions` と CCK スタブでは `FileStorageStorageLimit = 4194304`）。一度もリクエストが適用されていないワールドでは上限が 0 で、ユーザーは最初に表示される権限の確認ダイアログでも、その後の CVR の画面でも、1 KB から 16 GB までの 46 段階から上限を選べます。

書き込み時に `sum(file sizes) + bufferSize` が `_maxSizeLimit` を超えると、フォルダー内のファイルを確認する `FileStorageManager.CheckCanWrite` が書き込みを拒否し、例外が発生します。`.wasmdata` ファイルがすでに 1000 個ある場合も、新たに作成しようとすると例外が発生します（`MaxFileLimit = 1000`）。現在の容量上限は `GetTotalCapacity()` で、ヘッダーとインデックスを含めた使用量は `GetTotalSize()` で取得できます。

## 生ファイル [#raw-files]

もう一つの権限フラグ `FileStorageReadRawFiles` が許可されていると、ワールドスクリプトは、ユーザーがフォルダーに置いた生ファイル（スクリプトが書き込んでいないファイル）を容量上限の対象外として読み取れます。ユーザーが意図的にフォルダーに入れた大容量の読み取り専用コンテンツパックを想定した機能で、書き込みには引き続き容量上限が適用されます。

現行のゲームビルドでは、`GetFiles` の一覧に `LocalStorage/` 内の名前が `.wasmdata` で終わらないファイルがすべて含まれます。一覧には権限の有無にかかわらず表示されますが、名前を指定して読み取るには権限が必要です。これらのファイルは `IsUserFile` として扱われるので、XOR マスクも容量上限も適用されません。対象のファイルに `DeleteFile` や `RenameFile` を使うと、ユーザーが置いた元のファイルが削除または移動されます。

## 現行のゲームビルドでの違い [#differences-in-the-current-game-build]

現行のゲームビルド（public-scripting 2026-12-08、ビルド 27217775、スクリプティング対応の安定版 2026.4.0）に含まれる `FileStorageManager` は、引き続き CCK 4.0.3-Preview.2-WASM のものより古い実装です。エディター内テストモードでは CCK の実装が使われるため、Play Mode で保存できるスクリプトでも、ゲーム内では保存に失敗することがあります。スクリプトは、下の表の「現行のゲームビルド」列に示す挙動に合わせて記述します。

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

新しい実装がゲームビルドに取り込まれるまでは、`FileStorageReadRawFiles` と `FileStorageApiAllowed` をまとめてリクエストし、ファイル名には ASCII 文字だけを使います。`ReadFile`、`GetFileSize`、`DeleteFile` を呼ぶ前には `FileExists` でファイルの有無を確認します（`FileExists` を一度呼び出すと、`GetTotalSize` に必要なフォルダーも作成されます）。新規作成の前には両方のフラグを確認し、ファイルの一部を変更する場合も、オフセットを指定して書き込む代わりに `WriteFile(name, bytes)` でファイル全体を書き直します。追記する場合は、まず `WriteFile(name, bytes)` でファイルを作成しておき、ファイルが存在する場合に限って `WriteFile(name, bytes, GetFileSize(name))` を使います。現行のゲームビルドでは、オフセットが 0 より大きければ、指定した位置にかかわらず末尾に追記されます。

## 書き込みのアトミック性 [#atomicity]

ファイル全体を書き込む場合は一時ファイルを経由しますが、現行のゲームビルドでは、ゲームが元のファイルを先に削除し、書き込みが失敗していても一時ファイルを元の場所に移動します。セーブデータが失われると困る場合は、別にコピーを残すか、データにバージョンを示す 1 バイトを持たせます。部分書き込みもアトミックには行われません。

## セキュリティ [#security]

ファイル内の決まった位置にあるキーで XOR マスクしても、データの内容が見えにくくなるだけで、暗号学的な安全性は得られません。ファイルシステムにアクセスできれば誰でも内容を読み取れるため、認証情報やトークンなどの機密情報は置かず、通常のセーブデータの保存に使います。

データは `{worldId}` フォルダーごとに管理されるため、容量上限もファイルの名前空間もワールド単位で分かれています。

## バイナリデータの扱い [#working-with-binary-data]

ファイルに保存されるのは型情報を持たないバイト列なので、シリアライズ形式は用途に合わせて選びます。

| データ | 形式 |
|------|--------|
| 少量の構造化された状態データ | JSON（.NET の `System.Text.Json` で利用できます）。 |
| 固定レイアウトのバイナリ | `BinaryWriter`／`BinaryReader`、または `MemoryMarshal.AsBytes`。 |
| プリミティブ型の配列 | 高速に再利用するには `MemoryMarshal.AsBytes` を単独で使います。 |

## 実装の参照先 [#source]

| 型 | 役割 |
|------|------|
| `FileStorageManager` | ディスク上の XOR 形式、容量上限、最大 1000 ファイル、ファイル名の上限 100 文字。 |
| `FileStorageBindings` | ホストバインディング（11 関数）。 |
| `CVRFile` | ゲストに返す値のラッパー（`byte[] Bytes`、`int Length`）。 |
| `WasmScripting.FileStorage` | ゲスト向けのシム。 |

## 関連ページ [#related]

[ワールド権限](world-permissions.md)では権限フラグと容量上限を設定するスライダーを、[権限](permissions.md)ではこの API がワールド専用の理由を説明しています。機能を組み合わせた実装は、[ファイルストレージを使ったメモ帳のサンプル](examples/05-file-storage-notepad.md)で確認できます。
