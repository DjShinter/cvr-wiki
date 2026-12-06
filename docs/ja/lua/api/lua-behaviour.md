---
title: "Lua Behaviour"
description: "グローバル名 Script（CVRLuaClientBehaviour）のリファレンスです。スクリプトの識別情報の取得、実行の停止、コンポーネントの破棄、別のスクリプトのグローバル変数や関数へのアクセスを扱います。"
tags: [lua, api]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "a2888ed76398"
---

グローバル名 `Script` は、そのスクリプトを実行している `CVRLuaClientBehaviour` コンポーネントを指します。`Crash` や `Destroy` でスクリプトを停止でき、`GetPath`、`GetOwnerID`、`GetObjectID` を使えば、階層内の場所やオーナー、属するコンテンツを確認できます。別のスクリプトのコンポーネントを参照できる場合は、そのスクリプトのグローバル変数を読み取ったり、グローバル関数を呼び出したりすることもできます。

## コンポーネントの取得 [#getting-a-behaviour]

`Script` からは実行中のスクリプトのコンポーネントを参照できます。別のスクリプトにアクセスする場合は、その `CVRLuaClientBehaviour` を `BoundObjects` に登録するか、アクセス可能な GameObject で `GetComponent("ABI.CCK.Components.CVRLuaClientBehaviour")` を呼び出します。どちらの方法でも、取得したコンポーネントでは同じメンバーを利用できます。

このページで扱うメンバーに加え、ほかのコンポーネントと同様に `gameObject`、`transform`、`name`、`tag`、`enabled`（書き込めるのはスクリプトと同じコンテンツ内のコンポーネントに限ります）、`isActiveAndEnabled`、`CompareTag`、`GetComponent*` 系のメソッドを利用できます。

## プロパティ [#properties]

| 名前 | 説明 |
| --- | --- |
| `Hash : string` | スクリプトのテキストの SHA-512 ハッシュを Base64 でエンコードした値です。 |
| `HashBytes : byte[]` | 同じハッシュをバイト配列で返します。 |
| `TypeLabel : string` | `"Client Lua"` です。 |
| `ScriptName : string` | スクリプトアセットの名前です。 |
| `PathArray : string[]` | コンポーネントの階層内パスを構成する各要素です。 |
| `IsScriptInitialized : bool` | スクリプトの初期化が完了しているかどうかを示します。 |
| `Globals : Table` | スクリプトのグローバルテーブルです。 |

## メソッド [#methods]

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

この方法で別のスクリプトからアクセスできるのは、グローバル変数とグローバル関数に限られます。内部で使う関数や変数を外部のスクリプトから呼び出したり読み取ったりできないようにするには、`local` で宣言するのが基本です。詳しくは [セキュリティ](../security#rule-1-scope)で確認できます。

## スクリプト間呼び出しのサンプル [#example]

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
