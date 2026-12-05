---
title: "Lua Behaviour"
description: "グローバル名 Script（CVRLuaClientBehaviour）のメンバーを使って、スクリプトの情報を取得する方法、スクリプトを停止または破棄する方法、別のスクリプトのグローバル変数や関数にアクセスする方法を説明します。"
tags: [lua, api]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "a2888ed76398"
---

グローバル名 `Script` は、実行中の `CVRLuaClientBehaviour` そのものです。このコンポーネントを通じて、スクリプトの停止（`Crash`、`Destroy`）や実行場所の確認（`GetPath`、`GetOwnerID`、`GetObjectID`）ができます。参照を持っている別のスクリプトのグローバル変数を読み取ったり、グローバル関数を呼び出したりすることもできます。

## コンポーネントの取得

`Script` は自分のスクリプトのコンポーネントです。別のスクリプトにアクセスするには、その `CVRLuaClientBehaviour` コンポーネントを `BoundObjects` にバインドするか、アクセスできる GameObject で `GetComponent("ABI.CCK.Components.CVRLuaClientBehaviour")` を呼び出してください。どちらの方法でも同じメンバーを利用できます。

このページで紹介するメンバーに加え、通常のコンポーネントと同じように `gameObject`、`transform`、`name`、`tag`、`enabled`（自分のコンテンツ内にあるコンポーネントに限り書き込み可能）、`isActiveAndEnabled`、`CompareTag`、`GetComponent*` 系のメソッドを利用できます。

## プロパティ

| 名前 | 説明 |
| --- | --- |
| `Hash : string` | スクリプトのテキストの SHA-512 ハッシュを Base64 でエンコードした値です。 |
| `HashBytes : byte[]` | 同じハッシュをバイト配列で返します。 |
| `TypeLabel : string` | `"Client Lua"` です。 |
| `ScriptName : string` | スクリプトアセットの名前です。 |
| `PathArray : string[]` | コンポーネントの階層内パスを構成する各要素です。 |
| `IsScriptInitialized : bool` | スクリプトの初期化が完了しているかどうかを示します。 |
| `Globals : Table` | スクリプトのグローバルテーブルです。 |

## メソッド

| メソッド | 説明 |
| --- | --- |
| `Crash(string message) : void` | `message` をエラーとしてログに記録し、エラーのポップアップを表示します。コンポーネントを無効にしてインタープリターを破棄します。コンポーネントは GameObject に残ります。 |
| `Destroy(string message) : void` | `Crash` と同じ処理を行ったあと、コンポーネントを破棄します。 |
| `GetPath() : string` | `/` で始まり、`PathArray` の要素を `/` で連結したパスです。 |
| `GetOwnerID() : string` | アバターを装着しているプレイヤー、またはプロップをスポーンしたプレイヤーのユーザー ID です。ワールドの場合は `"SYSTEM"` です。 |
| `GetObjectID() : string` | スクリプトが属するアバター、プロップ、ワールドのアセット ID です。 |
| `CallGlobalFunction(string name, ...) : value` | グローバル関数 `name` を任意の個数の引数で呼び出し、結果を返します。イベント関数の名前（`Start`、`Update`、`OnTriggerEnter` など）を指定するとエラーになります。 |
| `GetGlobalBoolean(string name) : bool?` | グローバル変数の値をブール値で返します。スクリプトが実行されていない場合は `nil` です。 |
| `GetGlobalNumber(string name) : number?` | グローバル変数の値を数値で返します。 |
| `GetGlobalString(string name) : string?` | グローバル変数の値を文字列で返します。 |
| `GetGlobalTable(string name) : table?` | グローバル変数の値を読み取り専用のテーブルとして返します。 |

この方法でアクセスできるのはグローバル変数とグローバル関数だけです。スクリプトの内部でだけ使う関数や変数は `local` で宣言しておくと、別のスクリプトから呼び出したり読み取ったりできなくなります（[セキュリティ](../security#rule-1-scope)を参照してください）。

## 例

```lua
-- Caller: OtherScript is a CVRLuaClientBehaviour bound in BoundObjects
function OnMouseDown()
    BoundObjects.OtherScript.CallGlobalFunction("OnClicked", Script.Hash)
end
```

```lua
-- Receiver
function OnClicked(senderHash)
    print("Clicked by script " .. senderHash)
end
```
