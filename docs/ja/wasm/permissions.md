---
title: 権限とアクセス制御
description: ワールド用またはプロップ用のリンカー、オーナーコンテキストとスコープコンテキスト、バインディングごとのアクセスチェックによって、CVR が WASM スクリプトからのアクセスを制限する仕組みを説明します。
tags: [wasm, permissions, security]
source: "WasmScripting.WasmAccessManager (Assembly-CSharp.dll)"
sourceHash: "92bc3c43b6a5"
---

WASM スクリプトがアクセスできる範囲は、2 段階で決まります。まず、コンテンツ種別に応じてリンカーが選ばれます。プロップとアバターが使うリンカーには、ワールド専用の API がありません。そのうえで各バインディングの `WasmAccessManager.CheckAccess` が、スクリプトのオーナーコンテキストと対象オブジェクトのスコープを、そのバインディングに定義されたマスクと照合します。マスクが許可しない場合は `WasmAccessDeniedException` をスローします。

## 第 1 段階：リンカー

CCK 4.0.2 Preview.3 以降は、実行時にオブジェクトコンテキストをチェックしません。ワールドはワールド用リンカー、プロップとアバターはプロップ用リンカーを使ってインスタンス化されます（[アーキテクチャ](architecture.md#two-linkers-world-and-prop)を参照）。`Object.Instantiate`、`FileStorage.WriteFile`、`RenderSettings.fog = ...` などのワールド専用 API は、プロップ用リンカーには定義されていません。読み込み時にインポートが空のスタブで補われるため、プロップやアバターで呼び出しても既定値が返るだけで、例外は発生しません。

| コンテンツ | リンカー | ワールド専用 API を利用可能 |
| --- | --- | --- |
| ワールド | ワールド用リンカー | はい |
| プロップ | プロップ用リンカー | いいえ |
| アバター | プロップ用リンカー | いいえ |

コンパイル時に処理を分けるには、プリプロセッサー定義 `CVR_SCRIPTING_CONTEXT_WORLD`、`CVR_SCRIPTING_CONTEXT_PROP`、`CVR_SCRIPTING_CONTEXT_AVATAR` を使ってください（[WASM スクリプトの作成](authoring.md#compile-defines)を参照）。

## 第 2 段階：スクリプトのコンテキスト

`CVRScriptContext` はルートの `ICleanableContent` コンポーネントを見て、VM のコンテキストを決めます。

| ルートのコンポーネント | `ObjectContext` | `OwnerContext` |
| --- | --- | --- |
| `CVRWorld` | `World` | `Any` |
| ローカルプレイヤーがスポーンした `CVRSpawnable` | `Prop` | `Self` |
| 他のプレイヤーがスポーンした `CVRSpawnable` | `Prop` | `Other` |
| `CVRAvatar` を含むその他すべて | `None` | `None` |

使われる列挙型は `CVRScriptObjectContext` と関連する列挙型です。CCK にも `WasmScripting.CVRScriptObjectContext` など、対応する列挙型があります。

```csharp
[Flags] public enum CVRScriptObjectContext : byte { None = 0, World = 1, Prop = 2, Any = World | Prop }
[Flags] public enum CVRScriptOwnerContext  : byte { None = 0, Self = 1, Other = 2, Any = Self | Other }
[Flags] public enum CVRScriptScopeContext  : byte { None = 0, Self = 1, ExternalContent = 2, GameInternal = 4,
                                                    Any = Self | ExternalContent | GameInternal }
```

`Avatar` は `CVRScriptObjectContext` の値から削除されています。計算時間の上限は引き続き、オブジェクトコンテキストで決まります（[制限](limits.md#compute-budget)を参照）。

:::caution[Avatar scripts in this build]
アバターのルートのオーナーコンテキストは `None` になります。`None` に一致するオーナーマスクはなく、`Any` でもアクセスは許可されません。そのため、ゲームの public-scripting 2026-11-28（ビルド 27001621）では、`CheckAccess` を呼ぶバインディングはすべてアバタースクリプトで失敗します。アクセスチェックを行わないバインディングは引き続き呼び出せます。`Player.GetAllPlayers` や `Avatar.GetWearer` など、大半の CVR のゲッターやネットワーク通信の呼び出しが該当します。自動生成された Unity のバインディングは、`Transform.position` のような単純なゲッターでも `WasmAccessDeniedException` をスローします。CCK のエディター内テストモードでは常に `Self`／`Any` が使われるため、この挙動はゲームクライアントでテストしたときにだけ確認できます。
:::

## 対象オブジェクトのスコープ

ホストがオブジェクトをハンドルでラップするとき、`WasmAccessManager.GetWrappedObjectScope` は以下のうち、最初に当てはまる規則に従ってスコープを記録します。

1. プレハブアセットの一部なら `None` です。どのマスクでもアクセスは許可されません。
2. CVR の内部オブジェクト（`ContentTools.IsInternalObject`）なら `ExternalContent` です。
3. プロップの VM で、オブジェクトがそのプロップのルートの子なら `Self` です。
4. ワールドの VM で、オブジェクトがそのワールドのシーン内にあるなら（`DontDestroyOnLoad` を除く）、`Self` です。
5. 他のプレイヤーやアバター、プロップなど、その他すべては `ExternalContent` です。

スクリプトに渡されるビヘイビアーのハンドルは、常に `Self` としてラップされます。列挙型には `GameInternal` があり、エラーメッセージにも表示されますが、このビルドではどの処理もこの値を割り当てません。

スクリプトからは、`WasmUtils.GetScopeContext(obj)` で対象オブジェクトのスコープを、`WasmUtils.GetOwnerContext()` でスクリプト自身のオーナーコンテキストを取得できます。

## CheckAccess

アクセスチェックは `WasmScripting.WasmAccessManager` に実装されています。

```csharp
public void CheckAccess(CVRScriptOwnerContext ownerContextMask,
                        CVRScriptScopeContext scopeContextMask,
                        CVRScriptScopeContext targetScopeContext,
                        string member = null)
```

まずスコープをチェックし、`scopeContextMask & targetScopeContext` が 0 なら例外をスローします。次にオーナーをチェックし、`ownerContextMask & OwnerContext` が 0 なら例外をスローします。スコープのチェックに失敗すると `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` のようなメッセージが出ます。オーナーのチェックに失敗すると `Prop_fn_Destroy_1 requires Self owner context, this script runs as Other.` のようなメッセージが出ます。

バインディングは `WasmBindingUtils.CheckAccess` を経由してこのチェックを呼び出します。バインディングは例外を捕捉し、`WasmBindingUtils.RaiseException` でゲストに転送するため、スクリプト側では `try`／`catch` で処理できます。ホスト側でも、転送した例外をすべてエラーとしてログに記録します。

## 具体例

### Transform.position

`TransformLinks` では、ゲッターとセッターで異なるスコープマスクを使います。

```csharp
// Transform_get_position_1
WasmBindingUtils.CheckAccess(current, CVRScriptOwnerContext.Any,
    CVRScriptScopeContext.Self | CVRScriptScopeContext.ExternalContent,
    current.AccessManager.GetScope(selfId), "Transform_get_position_1");

// Transform_set_position_1
WasmBindingUtils.CheckAccess(current, CVRScriptOwnerContext.Any,
    CVRScriptScopeContext.Self,
    current.AccessManager.GetScope(selfId), "Transform_set_position_1");
```

ハンドルを取得できる Transform なら、プレハブアセットを除いて位置を読み取れます。位置を変更できるのは、自分のコンテンツ内にある Transform だけです。

### Prop.Destroy

`PropBindings` はオーナーに `Self` を要求し、スコープは問いません。ワールドのスクリプト（オーナーが `Any`）と、プロップをスポーンしたプレイヤーのクライアント上で動くスクリプトは呼び出せます。同じプロップでも、他のクライアントからは呼び出せません。

### LocalPlayer.Respawn

`LocalPlayerBindings` は `(Any, Any, Any)` でチェックします。この関数は両方のリンカーにあるため、ワールドとプロップのスクリプトはいずれもローカルプレイヤーをリスポーンさせられます。

## アクセス可否の目安

この表は、自動生成されるバインディングの大半に当てはまります。個別に異なる場合もあります。

| 呼び出しの種類 | オーナー | スコープ |
| --- | --- | --- |
| インスタンスのゲッター | `Any` | `Self` または `ExternalContent` |
| インスタンスのセッターと状態を変更するメソッド | `Any` | `Self` |
| ラップされたオブジェクトを受け取るパラメーター | `Any` | 通常は対象と同じマスクでチェックします。 |
| 値型の静的ヘルパー（`Vector3`、`Mathf`、`Quaternion`） | チェックなし | ゲスト内で動くためチェックしません。 |
| CVR のゲッター（`Player`、`Avatar`、`Prop`、`Portal`、`Networking`） | ほとんどがチェックなし | ほとんどがチェックなし |
| CVR の状態を変更する関数（`Portal.SetPosition`、`Prop.SetCollisionExcludeLayers`、`LocalPlayer.CharacterController.*`） | `Any`（`Self` が必要なのは `Prop.Destroy`） | `Any` または対象のスコープ |

基本的に、読み取りは広く許可されますが、書き込めるのは自分のコンテンツ内だけです。呼び出しに失敗したときは、次の表で原因を確認してください。

| 症状 | 原因と対処 |
| --- | --- |
| 「requires Self scope」 | 自分のコンテンツのルートの外にあるオブジェクトにアクセスしています。自分のルートの子を参照してください。 |
| 「requires Self owner context」 | コンテンツを所有するクライアントでだけ呼び出せます。先に `WasmUtils.GetOwnerContext()` を確認してください。 |
| 例外は出ないが、何も起こらない | プロップやアバターで、ワールド専用の関数を呼び出しています。 |

## 参照元

| 型 | 役割 |
| --- | --- |
| `CVRScriptContext` | ルートのコンポーネントからオブジェクトコンテキストとオーナーコンテキストを取得します。 |
| `WasmAccessManager` | ハンドルテーブル、`GetWrappedObjectScope`、`CheckAccess` を持ちます。 |
| `WasmBindingUtils` | `CheckAccess` のラッパー、`RaiseException`、スコープとオーナーの名前を扱います。 |
| `WasmAccessDeniedException` | アクセスを拒否されたときの例外型です。 |
| `WasmScripting.CVRScriptContext` | CCK 側の実装です。エディター専用のフォールバック `Self`／`Any` を含みます。 |

## 関連ページ

[ワールド権限](world-permissions.md)では、これらのチェックに加えてユーザーの承認が必要な機能を説明しています。リンカーが 2 種類に分かれている理由は[アーキテクチャ](architecture.md)を、関数ごとのマスクは [CVR のホスト関数](api/cvr-bindings.md)を参照してください。
