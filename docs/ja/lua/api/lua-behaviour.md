---
title: "Lua Behaviour"
description: "グローバル名 Script（CVRLuaClientBehaviour）のメンバーについて、識別情報の取得、スクリプトの停止、別のスクリプトのグローバル変数の読み取りとグローバル関数の呼び出しを説明します。"
tags: [lua, api]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "2b20db67a9ba"
---

グローバル名 `Script` が指すのは、スクリプトを実行している `CVR Lua ClientBehaviour` コンポーネントそのものです。`Crash` と `Destroy` でスクリプトを停止でき、`GetPath`、`GetOwnerID`、`GetObjectID` で実行場所を特定できます。別のスクリプトのコンポーネントへの参照があれば、そのグローバル変数を読み取ったり、グローバル関数を呼び出したりすることもできます。Lua には専用のメッセージ送信機能がないため、スクリプト間のやり取りにはこの方法を使います。

## コンポーネントの取得 [#getting-a-behaviour]

`Script` は、そのスクリプトを実行しているコンポーネントです。別のスクリプトにアクセスするには、その `CVR Lua ClientBehaviour` コンポーネントを [Bound Objects](./globals#bound-objects) に登録します（C ボタンで GameObject の代わりにコンポーネントを選択します）。GameObject に対して `GetComponent("ABI.CCK.Components.CVRLuaClientBehaviour")` を呼び出して検索することもできます。どちらの方法でも取得できるメンバーは同じです。

以下のメンバーに加え、通常のコンポーネントと同様に `gameObject`、`transform`、`name`、`tag`、`enabled`（設定できるのはスクリプトが属するコンテンツ内のコンポーネントに限ります）、`isActiveAndEnabled`、`CompareTag`、`GetComponent` 系のメソッドを利用できます。

## プロパティ [#properties]

| 名前 | 説明 |
| --- | --- |
| `Hash : string` | スクリプトのテキストの SHA-512 ハッシュを Base64 でエンコードした値です。 |
| `HashBytes : byte[]` | 同じハッシュのバイト配列です。 |
| `TypeLabel : string` | `"Client Lua"` です。 |
| `ScriptName : string` | Lua コンソールに表示されるスクリプトアセットの名前です。 |
| `PathArray : string[]` | シーンの最上位オブジェクトの直下から、このコンポーネントが付いている GameObject までのパスを構成する GameObject 名の配列です。最上位オブジェクト自体は含まれません。プロップの場合、パスはプロップのルートオブジェクト（`CVR Spawnable` が付いているもの）から始まります。アバターの場合は、アバターのルートより上にあるゲーム側のオブジェクト（リモートプレイヤーの場合は `[PlayerAvatar]`）から始まり、その後にアバターのルートが続きます。コンポーネントが最上位オブジェクトに付いている場合は、その GameObject 名だけになります。 |
| `IsScriptInitialized : bool` | スクリプトの読み込みが完了したかどうかを示します。 |
| `Globals : Table` | スクリプトのグローバルテーブルです。 |

## メソッド [#methods]

| メソッド | 説明 |
| --- | --- |
| `Crash(string message) : void` | `message` をエラーとしてログに記録し、スクリプトを停止します。コンポーネントは無効になり、以降そのコンポーネントではイベント関数が呼び出されません。コンポーネント自体は GameObject に残ります。プレイヤーにはメッセージが表示されず、エラーはログと Lua コンソールに記録されます。 |
| `Destroy(string message) : void` | `Crash` と同じ処理を実行したあと、コンポーネントを除去します。 |
| `GetPath() : string` | `/` に続けて `PathArray` の要素を `/` で連結したパスです。 |
| `GetOwnerID() : string` | アバターを使用しているプレイヤーまたはプロップをスポーンしたプレイヤーのユーザー ID です。ワールドの場合は `"SYSTEM"` です。 |
| `GetObjectID() : string` | スクリプトが属するアバター、プロップ、ワールドのアセット ID です。 |
| `CallGlobalFunction(string name, ...) : value` | 対象のスクリプトのグローバル関数 `name` を任意の個数の引数で呼び出し、その戻り値を返します。詳細は後述します。 |
| `GetGlobalBoolean(string name) : bool?` | グローバル変数の値をブール値として返します。スクリプトが実行されていない場合は `nil` です。 |
| `GetGlobalNumber(string name) : number?` | グローバル変数の値を数値として返します。スクリプトが実行されていない場合は `nil` です。 |
| `GetGlobalString(string name) : string?` | グローバル変数の値を文字列として返します。スクリプトが実行されていない場合は `nil` です。 |
| `GetGlobalTable(string name) : table?` | グローバル変数のテーブルを読み取り専用で返します。スクリプトが実行されていない場合は `nil` です。 |

`Crash` と `Destroy` は、Bound Object が未登録の場合や想定とは異なる種類のコンテンツ上で実行された場合など、スクリプトが本来の処理を続けられないと判断したときに利用できます。メッセージを指定しなかった場合、`Crash` は `The Lua Script called the Crash(msg) function.` を、`Destroy` は `The Lua Script called the $Destroy` をログに記録します。停止したスクリプトはコンテンツを読み込み直すまで再開されません。

## 別のスクリプトの呼び出し [#calling-another-script]

`CallGlobalFunction` は別のスクリプトの関数を即座に実行し、その関数の戻り値を返します。両方のスクリプトは同じクライアント上で実行され、ほかのプレイヤーには何も送信されません。状況に応じて次のように動作します。

| 状況 | 動作 |
| --- | --- |
| 呼び出し先のスクリプトにその名前のグローバル関数がない | 何も実行されず、`nil` が返ります。 |
| 呼び出し先のスクリプトが停止している | 何も実行されず、`nil` が返ります。 |
| 関数内でエラーが発生するか、実行時間が 1 秒を超える | 呼び出し先のスクリプトはイベント内でエラーが発生した場合と同様に停止します。呼び出し元のスクリプトは実行を続け、`nil` を受け取ります。 |
| `name` が呼び出し先のイベント関数（`Start`、`Update`、`OnTriggerEnter` など）である | 呼び出しが拒否され、呼び出し先のスクリプトが `... is a Game Event function, and can't be manually called!` というエラーで停止します。 |

この方法でアクセスできるのはグローバル名だけです。別のスクリプトからは `local` で宣言された関数の呼び出しや変数の読み取りができないため、スクリプトの内部を非公開にするにはこの宣言を使うのが基本です。ほかのアバター、プロップ、ワールドにあるスクリプトも含め、コンポーネントへの参照を取得したスクリプトはどれでも、そのコンポーネントのグローバル関数を呼び出し、`Globals` を通じてグローバル変数を読み取り、`Crash` でスクリプトを停止し、`Destroy` でコンポーネントを除去できます。これらの呼び出しの対象範囲は呼び出し元が属するコンテンツ内に限定されていないため、受け取った引数を検証し、外部から読み取られたくない状態は `local` 変数に保存します（詳細は [セキュリティ](../security#rule-1-scope) を参照）。

## スクリプト間呼び出しのサンプル [#example]

```lua
-- Caller: OtherScript is a CVRLuaClientBehaviour bound in BoundObjects
function OnMouseDown()
    local other = BoundObjects.OtherScript
    if not IsValid(other) then return end
    other.CallGlobalFunction("OnClicked", Script.Hash)
end
```

```lua
-- Receiver
function OnClicked(senderHash)
    print("Clicked by script " .. senderHash)
end
```

[スクリプトへのカスタムイベントの送信](../examples/sending-events-to-a-script) のサンプルでは、この構成を手順に沿って設定します。
