---
title: "Storage"
description: "ローカルプレイヤーの PC にコンテンツごとの公開 JSON ストレージと暗号化された非公開ストレージを保存し、ほかのコンテンツの公開ストレージを読み取り専用で参照するグローバル変数 Storage。"
tags: [lua, api, persistence]
source: "ABI_RC.Scripting.Persistence.PersistenceCollection (Assembly-CSharp.dll)"
sourceHash: "3bd1ad1763e7"
---

`Storage` を使うと、設定やハイスコア、ワールドでの進行状況などをセッションをまたいで保存できます。`Storage.Public` と `Storage.Private` は、スクリプトが属するアバター、プロップ、ワールドごとに、キーと値の組をローカルプレイヤーの PC に保存するストレージです。書き込めるのはコンテンツのオーナーに限られます。ゲームが変更内容を自動でディスクに書き込むため、`Save()` メソッドはありません。

## ストレージの仕組み [#how-storage-works]

ファイルはプレイヤーの PC ごとに保存され、ネットワーク上で共有されることはありません。ストレージはローカルユーザーと 1 つのアセット ID に対応するため、同じコンテンツでもプレイヤーごとにデータが分かれます。実行対象のトグルがオフになっているアバターやプロップでは、この点に注意が必要です。ほかのプレイヤーが使用しているアバターのスクリプトが読み取るのは、実行先のローカルプレイヤー用に保存されたそのアバターのファイルです。

ファイルはゲームのデータフォルダー（Windows では `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\`）内の `Persistence\<your user id>\<Avatars|Props|Worlds>\<asset id>\` にあります。公開ストレージは `public.json`、非公開ストレージは `private.dat` として保存されます。スクリプトから `Storage.Public.Path` でフルパスを取得できます。

| コンテンツ | ストレージごとの容量上限 |
| --- | --- |
| アバター | 100 KiB（102400 バイト） |
| プロップ | 100 KiB（102400 バイト） |
| ワールド | 4 MiB（4194304 バイト） |

容量上限に含まれるのはデータ本体だけで、ヘッダーや暗号化によって増える分は含まれません。

### 保存 [#saving]

ゲームがファイルに書き込むまで、変更内容はメモリに残ります。ゲームは 5 秒ごとに変更を確認し、変更のあったストレージを最大で 30 秒に 1 回保存します。そのストレージを使用する最後のスクリプトがなくなったとき（プロップの削除やアバター、ワールドのアンロード時）や、ゲームの終了時にも保存します。ゲームがクラッシュすると、最後の書き込み以降の変更は失われます。

### 操作ごとの権限 [#who-can-do-what]

| 操作 | 許可される条件 |
| --- | --- |
| `Get*`、`HasValue`、`HasData`、`CurrentSize`、`SizeAllowed`、`Path`、`IsEncrypted`（`Storage.Public` に対する操作） | 常に許可されます。 |
| いずれかのストレージに対する `Set*` と `Clear()` | ローカルプレイヤーがコンテンツのオーナーである場合。すべてのワールドスクリプト、ローカルプレイヤーが使用するアバターやスポーンしたプロップが該当します。 |
| `Storage.Private` に対するすべての操作（読み取りを含む） | 同じくオーナー限定です。ほかのプレイヤーのアバターやプロップでは、`Storage.Private` を読み取るだけでもエラーが発生します。 |
| `Storage.GetPublicStorage(...)` | 常に許可されます。 |

実行対象のトグルがオンの場合、アバターやプロップのスクリプトが動作するのはオーナーのクライアントだけです。そのため、これらの制限が問題になるのはトグルをオフにした場合です。トグルについては [実行コンテキストと権限](./context-and-permissions)で説明しています。

## グローバル変数 Storage [#storage-global]

| メンバー | 説明 |
| --- | --- |
| `Storage.Public` | [公開ストレージ](#public-bin)。 |
| `Storage.Private` | [非公開ストレージ](#private-bin)。 |
| `Storage.GetPublicStorage(contentType, assetGuid)` | ほかのコンテンツの[読み取り専用の公開ストレージ](#read-only-public-bin)。 |

## ストレージのメンバー [#bin-members]

公開ストレージと非公開ストレージには同じメンバーが用意されています。

### プロパティ [#properties]

| 名前 | 型 | 説明 |
| --- | --- | --- |
| `HasData` | `bool` | ファイルが存在し、読み込みが完了したかどうか。 |
| `SizeAllowed` | `int` | このストレージで許可される容量（バイト単位で、上の表を参照）。 |
| `CurrentSize` | `int` | ゲームが最後に保存した時点のストレージのデータ容量です。公開ストレージではファイルの読み込み時にも設定されますが、非公開ストレージでは初回の保存まで `0` です。`Set*` の呼び出しでは変化しません。 |
| `Path` | `string` | ファイルのフルパス。 |
| `IsEncrypted` | `bool` | 非公開ストレージは `true`、公開ストレージは `false`。 |

### メソッド [#methods]

| 名前 | 説明 |
| --- | --- |
| `GetBoolean(string key) : bool?` | ブール値として取得し、存在しない場合は `nil` を返します。 |
| `GetNumber(string key) : number?` | 数値として取得し、存在しない場合は `nil` を返します。 |
| `GetString(string key) : string?` | 文字列として取得し、存在しない場合は `nil` を返します。 |
| `GetTable(string key) : table?` | テーブルとして取得し、存在しない場合は `nil` を返します。 |
| `HasValue(string key) : bool` | 指定したキーが存在するかどうかを返します。 |
| `SetBoolean(string key, bool? value) : void` | ブール値を設定し、`nil` の場合はキーを削除します。 |
| `SetNumber(string key, number? value) : void` | 数値を設定し、`nil` の場合はキーを削除します。 |
| `SetString(string key, string? value) : void` | 文字列を設定し、`nil` の場合はキーを削除します。 |
| `SetTable(string key, table? value) : void` | テーブルのコピーを保存し、`nil` の場合はキーを削除します。 |
| `Clear() : void` | キーをすべて削除します。 |

:::caution
`SetTable` は、入れ子も含めたテーブル内の値のうち、`nil`、数値、ブール値、文字列、テーブルのいずれでもない値を通知なしで取り除きます。関数やコルーチン、ベクトルや GameObject などのユーザーデータは保存されないため、`x`、`y`、`z` をそれぞれ数値として保存し、`Vector3` の代わりに使います。

テーブルのインデックス `1` にエントリーがある場合、`SetTable` はリスト部分（`[1]`、`[2]` と続く最初の欠番までの範囲）だけを残し、名前付きのキーも含め、それ以外のキーをすべて取り除きます。入れ子のテーブルも同じルールに従います。例えば `{ items = {1, 2, 3}, count = 3 }` のように、リストと名前付きフィールドは別のテーブルに分けます。
:::

`SetTable` はコピーを保存するため、元のテーブルを後から変更しても保存内容には反映されません。変更後に再度 `SetTable` を呼び出します。

## 公開ストレージ [#public-bin]

`Storage.Public` は平文の JSON として保存されます。ユーザーが手動で編集する可能性のある設定や、ほかのコンテンツからも読み取れるようにしたいデータに適しています。

## 非公開ストレージ [#private-bin]

`Storage.Private` は暗号化されたバイナリ形式で、スコアや進行状況など、ユーザーに簡単に編集されたくない状態の保存に適しています。ユーザーの PC にファイルがある以上、改ざんを完全に防げるわけではありません（[セキュリティ](../security#persistence)を参照）。

## 読み取り専用の公開ストレージ [#read-only-public-bin]

`Storage.GetPublicStorage(contentType, assetGuid)` で、別のアセットの公開ストレージを読み取り専用で開けます。たとえば、同じプレイヤーについてワールドが保存した設定をプロップから読み込めます。取得したストレージで利用できるのは `HasData`、`HasValue` と `Get*` の各メソッドだけです。ファイルがなければ `HasData` は `false` になります。有効な GUID ではない文字列を渡すとエラーが発生してスクリプトが停止するため、ユーザーの入力をそのまま渡さないようにします。

`contentType` には `CVR.CVRContentType` の値を指定するため、先に `CVR` モジュールを読み込みます。

```lua
CVR = require("CVR")

local bin = Storage.GetPublicStorage(CVR.CVRContentType.Spawnable, "f566d0c9-155a-4280-9eb6-7792f66b5597")
if bin.HasData then
    print(bin.GetNumber("num"))
end
```

指定できる値は `CVR.CVRContentType.Avatar`、`CVR.CVRContentType.Spawnable`、`CVR.CVRContentType.World` です。

## 保存に失敗した場合はどう対処しますか？ [#when-saving-goes-wrong]

保存時に問題が起きても、ゲームはスクリプト内でエラーを発生させず、`Player.log` に記録します。保存時点でストレージの容量上限を超えている場合は保存が見送られ、ディスク上のファイルには以前の内容が残り、ログには `Failed to save the persistence file` で始まる行が出力されます。`CurrentSize` が変化するのはゲームがストレージを保存したときだけなので、変更は即座に反映されません。保存に失敗すると最後に正常に保存されたときの容量のままとなり、ストレージを再度変更するまでゲームは保存を再試行しません。増え続けるリストにはエントリー数の上限を設けるなど、容量が増えすぎないようにスクリプト側で管理します。

コンテンツの読み込み時にファイルを読み取れなかった場合、ゲームは空のストレージを用意し、壊れたファイルをファイル名に `.broken.load` を付けて同じ場所に残します。ログには `Failed to load the persistence file ... The file has been Reset...` が記録されます。スクリプトから見ると初回実行時と同じように `HasData` は `false` になります。

## テスト [#testing]

初回実行時の状態を再現するには、ゲームを終了するなどして対象コンテンツが読み込まれていない状態にし、`Persistence` 内の対象アセットのフォルダーを削除します。読み込まれたままだと、コンテンツのアンロード時にゲームが未保存の変更を書き戻します。スクリプトの保存内容を手早く確認するには、テキストエディターで `public.json` を開きます。

スクリプトの全文は [データの永続化のサンプル](../examples/persistence)で確認できます。
