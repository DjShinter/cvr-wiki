---
title: "Storage"
description: "グローバル変数 Storage は、コンテンツごとの公開 JSON と暗号化された非公開データをローカルプレイヤーの PC に保存し、ほかのコンテンツの公開データを読み取り専用で開くための API です。"
tags: [lua, api, persistence]
source: "ABI_RC.Scripting.Persistence.PersistenceCollection (Assembly-CSharp.dll)"
sourceHash: "563efb600b54"
---

`Storage` を使うと、スクリプトのデータをセッションをまたいで引き継げます。`Storage.Public` と `Storage.Private` は、アバター、プロップ、ワールドのアセットごとに、キーと値の組をローカルプレイヤーの PC に保存するストレージです。書き込めるのはコンテンツのオーナーに限られます。変更はゲームが自動でディスクに書き込むため、`Save()` メソッドは用意されていません。

## ストレージの仕組み [#how-storage-works]

クライアントはそれぞれファイルを保存し、ストレージはローカルプレイヤーとアセット ID の組み合わせにひも付きます。そのため、同じアセットでもプレイヤーごとにデータが分かれます。ほかのプレイヤーが使用しているアバターで動作するスクリプトも、実行先のクライアントでローカルプレイヤー用に保存された、そのアバターのファイルを読み取ります。

ゲームの永続データの保存先にある `Persistence/<your user id>/<Avatars|Props|Worlds>/<asset id>/` に、公開ストレージは `public.json`、非公開ストレージは `private.dat` として保存されます。

| コンテンツ | ストレージごとの容量上限 |
| --- | --- |
| アバター | 100 KiB（102400 バイト） |
| プロップ | 100 KiB（102400 バイト） |
| ワールド | 4 MiB（4194304 バイト） |

容量上限の対象は、ヘッダーや暗号化で増える分を除いたデータ本体です。

### 保存 [#saving]

変更は、ゲームがディスクに書き込むまでメモリに残ります。ゲームは 5 秒ごとに未保存の変更を確認しますが、同じストレージの変更を書き込む頻度は 30 秒に 1 回までです。そのストレージを使うスクリプトが一つもなくなったときや、ゲームを終了するときにも保存します。

### 操作ごとの権限 [#who-can-do-what]

| 操作 | 許可される条件 |
| --- | --- |
| `Get*`、`HasValue`、`CurrentSize`、`IsEncrypted` | 常に許可されます。 |
| `Set*`、`Clear()` | スクリプトのオーナーがローカルの場合です。すべてのワールドスクリプトと、自分のアバターまたはプロップのスクリプトが該当します。 |
| `Storage.Private` | 書き込みと同じ条件です。ほかのプレイヤーのアバターやプロップから非公開ストレージを読み取ると、例外が発生します。 |
| `HasData`、`Path`、`SizeAllowed`、`GetPublicStorage` | ストレージオブジェクトがスクリプト自身のコンテンツに属する場合です。 |

## グローバル変数 Storage [#storage-global]

| メンバー | 説明 |
| --- | --- |
| `Storage.Public` | [公開ストレージ](#public-bin)です。 |
| `Storage.Private` | [非公開ストレージ](#private-bin)です。 |
| `Storage.GetPublicStorage(contentType, assetGuid)` | ほかのコンテンツの[読み取り専用の公開ストレージ](#read-only-public-bin)です。 |

## ストレージのメンバー [#bin-members]

公開ストレージと非公開ストレージで使えるメンバーは共通です。

### プロパティ [#properties]

| 名前 | 型 | 説明 |
| --- | --- | --- |
| `HasData` | `bool` | ファイルが見つかり、読み込まれたかどうかです。 |
| `SizeAllowed` | `int` | このストレージの容量上限をバイト単位で表します。上の表を参照してください。 |
| `CurrentSize` | `int` | 現在の使用量をバイト単位で表します。 |
| `Path` | `string` | ファイルのフルパスです。 |
| `IsEncrypted` | `bool` | 非公開ストレージなら `true`、公開ストレージなら `false` です。 |

### メソッド [#methods]

| 名前 | 説明 |
| --- | --- |
| `GetBoolean(string key) : bool?` | 値をブール値として返します。キーがなければ `nil` を返します。 |
| `GetNumber(string key) : number?` | 値を数値として返します。キーがなければ `nil` を返します。 |
| `GetString(string key) : string?` | 値を文字列として返します。キーがなければ `nil` を返します。 |
| `GetTable(string key) : table?` | 値をテーブルとして返します。キーがなければ `nil` を返します。 |
| `HasValue(string key) : bool` | キーが存在するかどうかを返します。 |
| `SetBoolean(string key, bool? value) : void` | ブール値を設定します。`nil` を渡すとキーを削除します。 |
| `SetNumber(string key, number? value) : void` | 数値を設定します。`nil` を渡すとキーを削除します。 |
| `SetString(string key, string? value) : void` | 文字列を設定します。`nil` を渡すとキーを削除します。 |
| `SetTable(string key, table? value) : void` | テーブルを設定します。`nil` を渡すとキーを削除します。 |
| `Clear() : void` | すべてのキーを削除します。 |

:::caution
`SetTable` は、入れ子のテーブルも含め、`nil`、数値、ブール値、文字列、テーブル以外の値を通知なしで取り除きます。そのため、関数やコルーチン、ユーザーデータは保存されません。
:::

## 公開ストレージ [#public-bin]

`Storage.Public` は平文の JSON で保存されるため、ユーザーが手動で編集できる設定や、ほかのコンテンツにも読み取りを許可するデータに適しています。

## 非公開ストレージ [#private-bin]

`Storage.Private` には、スコアや進行状況など、ユーザーが簡単には書き換えられないようにしたいデータを暗号化したバイナリ形式で保存します。ファイルはユーザーの PC に置かれるため、改ざんされる可能性を考慮する必要があります。詳細は[セキュリティ](../security#persistence)で確認できます。

## 読み取り専用の公開ストレージ [#read-only-public-bin]

別のアセットの公開ストレージは、`Storage.GetPublicStorage(contentType, assetGuid)` で読み取り専用として開けます。取得したストレージで使えるのは、`HasData` と `HasValue`、および `Get*` の各メソッドに限られます。ファイルが存在しない場合は `HasData` が `false` になり、GUID の文字列が無効な場合はエラーが発生します。

`contentType` に渡すのは `CVR.CVRContentType` の値なので、あらかじめ `CVR` モジュールを読み込みます。

```lua
CVR = require("CVR")

local bin = Storage.GetPublicStorage(CVR.CVRContentType.Spawnable, "f566d0c9-155a-4280-9eb6-7792f66b5597")
if bin.HasData then
    print(bin.GetNumber("num"))
end
```

指定できる値は、`CVR.CVRContentType.Avatar`、`CVR.CVRContentType.Spawnable`、`CVR.CVRContentType.World` の 3 つです。

一連の処理を含むスクリプトは、[データの永続化のサンプル](../examples/persistence)で確認できます。
