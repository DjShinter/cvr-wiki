---
title: "Storage"
description: "グローバル変数 Storage で、コンテンツごとに公開 JSON と暗号化された非公開データをローカルプレイヤーの PC に保存し、ほかのコンテンツの公開データを読み取る方法です。"
tags: [lua, api, persistence]
source: "ABI_RC.Scripting.Persistence.PersistenceCollection (Assembly-CSharp.dll)"
sourceHash: "563efb600b54"
---

`Storage` を使うと、スクリプトのデータをセッションをまたいで保持できます。`Storage.Public` と `Storage.Private` は、アバター、プロップ、ワールドごとにキーと値の組をローカルプレイヤーの PC に保存するストレージです。書き込めるのは、コンテンツのオーナーだけです。`Save()` は用意されておらず、変更はゲームが自動でディスクに書き込みます。

## ストレージの仕組み

ファイルはクライアントごとに保存されます。ストレージはローカルユーザーとアセット ID の組にひも付くため、プレイヤーごとにデータが分かれます。ほかのプレイヤーのアバターで動作するスクリプトも、そのアバターに対するローカルプレイヤーのファイルを読み取ります。

ファイルはゲームの永続データの保存先にある `Persistence/<your user id>/<Avatars|Props|Worlds>/<asset id>/` に置かれます。公開ストレージは `public.json`、非公開ストレージは `private.dat` です。

| コンテンツ | ストレージごとの容量上限 |
| --- | --- |
| アバター | 100 KiB（102400 バイト） |
| プロップ | 100 KiB（102400 バイト） |
| ワールド | 4 MiB（4194304 バイト） |

上限に算入されるのは保存したデータ本体だけです。ヘッダーや暗号化による追加分は含まれません。

### 保存

変更は、ゲームがディスクに書き込むまでメモリに保持されます。ゲームは 5 秒ごとに未保存の変更を確認し、同じストレージへの書き込みは 30 秒に 1 回までに抑えます。そのストレージを使う最後のスクリプトがなくなったときや、ゲームが終了するときにも保存します。

### 操作ごとの権限

| 操作 | 許可される条件 |
| --- | --- |
| `Get*`、`HasValue`、`CurrentSize`、`IsEncrypted` | 常に許可されます。 |
| `Set*`、`Clear()` | スクリプトのオーナーがローカルの場合です。すべてのワールドスクリプトと、自分のアバターまたはプロップのスクリプトが該当します。 |
| `Storage.Private` | 書き込みと同じ条件です。ほかのプレイヤーのアバターやプロップから非公開ストレージを読み取ると、例外が発生します。 |
| `HasData`、`Path`、`SizeAllowed`、`GetPublicStorage` | ストレージオブジェクトがスクリプト自身のコンテンツに属する場合です。 |

## グローバル変数 Storage

| メンバー | 説明 |
| --- | --- |
| `Storage.Public` | [公開ストレージ](#public-bin)です。 |
| `Storage.Private` | [非公開ストレージ](#private-bin)です。 |
| `Storage.GetPublicStorage(contentType, assetGuid)` | ほかのコンテンツの[読み取り専用の公開ストレージ](#read-only-public-bin)です。 |

## ストレージのメンバー

公開ストレージと非公開ストレージには、同じメンバーがあります。

### プロパティ

| 名前 | 型 | 説明 |
| --- | --- | --- |
| `HasData` | `bool` | ファイルが見つかり、読み込まれたかどうかです。 |
| `SizeAllowed` | `int` | このストレージの容量上限をバイト単位で表します。上の表を参照してください。 |
| `CurrentSize` | `int` | 現在の使用量をバイト単位で表します。 |
| `Path` | `string` | ファイルのフルパスです。 |
| `IsEncrypted` | `bool` | 非公開ストレージなら `true`、公開ストレージなら `false` です。 |

### メソッド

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
`SetTable` は、テーブル内や入れ子のテーブル内にある値のうち、`nil`、数値、ブール値、文字列、テーブル以外を通知なしで取り除きます。関数、コルーチン、ユーザーデータは保存されません。
:::

## 公開ストレージ

`Storage.Public` は平文の JSON で保存されます。ユーザーが手作業で調整できるようにしたい設定や、ほかのコンテンツから読み取れるようにしたいデータに使ってください。

## 非公開ストレージ

`Storage.Private` は暗号化されたバイナリ形式で保存されます。スコアや進行状況など、ユーザーが気軽に書き換えられると困る状態の保存に使います。ファイルはユーザーの PC にあるため、改ざんできないことを前提にしないでください。詳しくは[セキュリティ](../security#persistence)を参照してください。

## 読み取り専用の公開ストレージ

`Storage.GetPublicStorage(contentType, assetGuid)` は、別のアセットの公開ストレージを読み取り専用で開きます。戻り値で使えるのは `HasData`、`HasValue`、`Get*` の各メソッドだけです。ファイルがなければ `HasData` は `false` になり、GUID の文字列が無効な場合はエラーが発生します。

`contentType` には `CVR.CVRContentType` の値を渡すので、先に `CVR` モジュールを読み込んでください。

```lua
CVR = require("CVR")

local bin = Storage.GetPublicStorage(CVR.CVRContentType.Spawnable, "f566d0c9-155a-4280-9eb6-7792f66b5597")
if bin.HasData then
    print(bin.GetNumber("num"))
end
```

使える値は `CVR.CVRContentType.Avatar`、`CVR.CVRContentType.Spawnable`、`CVR.CVRContentType.World` です。

スクリプト全体は、[データの永続化のサンプル](../examples/persistence)を参照してください。
