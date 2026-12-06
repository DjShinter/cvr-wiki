---
title: 権限とアクセス制御
description: CVR がリンカーをコンテンツ種別に応じて切り替え、各バインディングでオーナーコンテキストとスコープコンテキストを確認して、WASM スクリプトのアクセス範囲を制限する仕組みを説明します。
tags: [wasm, permissions, security]
source: "WasmScripting.WasmAccessManager (Assembly-CSharp.dll)"
sourceHash: "92bc3c43b6a5"
---

WASM スクリプトがアクセスできる範囲は、リンカーとバインディングの 2 段階で決まります。まずコンテンツ種別に応じてリンカーが選ばれるため、プロップとアバターにはワールド専用の API が提供されません。次に各バインディングでは、`WasmAccessManager.CheckAccess` がスクリプトのオーナーコンテキストと対象オブジェクトのスコープを、そのバインディングにハードコードされたマスクと照合し、許可された条件を満たさなければ `WasmAccessDeniedException` をスローします。

## 第 1 段階の制限（リンカー） [#layer-1-the-linker]

CCK 4.0.2 Preview.3 以降は、実行時にオブジェクトコンテキストをチェックする仕組みがなくなり、ワールドはワールド用リンカー、プロップとアバターはプロップ用リンカーでインスタンス化されます。リンカーの使い分けは[アーキテクチャ](architecture.md#two-linkers-world-and-prop)で説明しています。`Object.Instantiate`、`FileStorage.WriteFile`、`RenderSettings.fog = ...` などのワールド専用 API はプロップ用リンカーに定義されていないため、読み込み時に空のスタブでインポートが補完されます。プロップやアバターから呼び出すと、スタブは例外をスローせずに既定値を返すため、初めて呼び出したときは処理が実行されていないと気付きにくい場合があります。

| コンテンツ | リンカー | ワールド専用 API を利用可能 |
| --- | --- | --- |
| ワールド | ワールド用リンカー | はい |
| プロップ | プロップ用リンカー | いいえ |
| アバター | プロップ用リンカー | いいえ |

コンパイル時にコンテンツ種別で処理を分けるには、プリプロセッサー定義 `CVR_SCRIPTING_CONTEXT_WORLD`、`CVR_SCRIPTING_CONTEXT_PROP`、`CVR_SCRIPTING_CONTEXT_AVATAR` を使います。指定方法は[WASM スクリプトの作成](authoring.md#compile-defines)で確認できます。

## 第 2 段階の制限（スクリプトのコンテキスト） [#layer-2-the-script-context]

`CVRScriptContext` は、コンテンツのルートにある `ICleanableContent` コンポーネントを基に、VM のオブジェクトコンテキストとオーナーコンテキストを判定します。

| ルートのコンポーネント | `ObjectContext` | `OwnerContext` |
| --- | --- | --- |
| `CVRWorld` | `World` | `Any` |
| ローカルプレイヤーがスポーンした `CVRSpawnable` | `Prop` | `Self` |
| 他のプレイヤーがスポーンした `CVRSpawnable` | `Prop` | `Other` |
| `CVRAvatar` を含むその他すべて | `None` | `None` |

各コンテキストは `CVRScriptObjectContext` などの列挙型で表します。CCK にも、`WasmScripting.CVRScriptObjectContext` をはじめとする対応する列挙型があります。

```csharp
[Flags] public enum CVRScriptObjectContext : byte { None = 0, World = 1, Prop = 2, Any = World | Prop }
[Flags] public enum CVRScriptOwnerContext  : byte { None = 0, Self = 1, Other = 2, Any = Self | Other }
[Flags] public enum CVRScriptScopeContext  : byte { None = 0, Self = 1, ExternalContent = 2, GameInternal = 4,
                                                    Any = Self | ExternalContent | GameInternal }
```

`Avatar` は `CVRScriptObjectContext` の値から削除されました。計算時間の上限は引き続きオブジェクトコンテキストに応じて決まります。具体的な上限は[制限](limits.md#compute-budget)で確認できます。

:::caution[このビルドのアバタースクリプト]
アバターのルートから求めたオーナーコンテキストは `None` で、`None` を許可するオーナーマスクは `Any` も含めて存在しません。そのため、ゲームの public-scripting 2026-11-28（ビルド 27001621）では、アバタースクリプトから `CheckAccess` を実行するバインディングを呼ぶと、必ず失敗します。アクセスチェックを省略するバインディングは引き続き利用でき、`Player.GetAllPlayers` や `Avatar.GetWearer` を含む大半の CVR のゲッターと、ネットワーク通信の呼び出しがこれに当たります。自動生成された Unity のバインディングでは、`Transform.position` のような単純なゲッターでも `WasmAccessDeniedException` が発生します。CCK のエディター内テストモードでは常に `Self`／`Any` が使われるので、この挙動はゲームクライアントでテストしたときに初めて確認できます。
:::

## 対象オブジェクトのスコープ [#scope-of-a-target-object]

ホストがオブジェクトをハンドルで扱えるようにラップするときは、`WasmAccessManager.GetWrappedObjectScope` が次の規則を上から順に調べ、最初に当てはまった規則に従ってスコープを記録します。

1. オブジェクトがプレハブアセットの一部であれば `None` が割り当てられ、どのマスクでもアクセスは許可されません。
2. CVR の内部オブジェクト（`ContentTools.IsInternalObject`）には `ExternalContent` が割り当てられます。
3. プロップの VM では、オブジェクトがそのプロップのルートの子であれば `Self` が割り当てられます。
4. ワールドの VM では、`DontDestroyOnLoad` を除き、そのワールドのシーン内にあるオブジェクトに `Self` が割り当てられます。
5. いずれにも当てはまらないオブジェクトには、他のプレイヤーやアバター、プロップなども含め、`ExternalContent` が割り当てられます。

ホストは、スクリプトに渡すビヘイビアーのハンドルを常に `Self` のスコープでラップします。列挙型の `GameInternal` はエラーメッセージにも現れますが、このビルドで実際にこの値を割り当てる処理はありません。

スクリプト内では、`WasmUtils.GetScopeContext(obj)` で対象オブジェクトのスコープを確認でき、そのスクリプトのオーナーコンテキストは `WasmUtils.GetOwnerContext()` で取得できます。

## CheckAccess [#checkaccess]

アクセスチェックを実行するメソッドは `WasmScripting.WasmAccessManager` にあります。

```csharp
public void CheckAccess(CVRScriptOwnerContext ownerContextMask,
                        CVRScriptScopeContext scopeContextMask,
                        CVRScriptScopeContext targetScopeContext,
                        string member = null)
```

メソッドはスコープから先にチェックし、`scopeContextMask & targetScopeContext` が 0 なら例外をスローします。スコープが許可されるとオーナーコンテキストのチェックに進み、`ownerContextMask & OwnerContext` が 0 なら、同様に例外をスローします。スコープのチェックで失敗した場合は `Transform_set_position_1 requires Self scope, the target object is ExternalContent.`、オーナーコンテキストのチェックで失敗した場合は `Prop_fn_Destroy_1 requires Self owner context, this script runs as Other.` のようなメッセージが表示されます。

バインディングは `WasmBindingUtils.CheckAccess` を通じてアクセスチェックを実行します。例外が発生すると、バインディングが捕捉して `WasmBindingUtils.RaiseException` でゲストへ転送するため、スクリプトでは `try`／`catch` で処理できます。ホストも、転送した例外をすべてエラーとしてログに記録します。

## バインディングごとの判定例 [#worked-examples]

### Transform.position [#transformposition]

`TransformLinks` では、位置を読み取るゲッターと位置を書き換えるセッターに、それぞれ異なるスコープマスクを指定しています。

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

プレハブアセットを除き、ハンドルを取得できる Transform からは位置を読み取れます。位置を書き換えられるのは、スクリプトが属するコンテンツ内の Transform に限ります。

### Prop.Destroy [#propdestroy]

`PropBindings` はオーナーコンテキストに `Self` を要求し、スコープは限定していません。呼び出せるのは、ワールドスクリプト（オーナーコンテキストが `Any`）と、プロップをスポーンしたプレイヤーのクライアントで実行されるプロップスクリプトに限ります。他のクライアントでは、同じプロップのコピーから呼び出してもアクセスが拒否されます。

### LocalPlayer.Respawn [#localplayerrespawn]

`LocalPlayerBindings` は `(Any, Any, Any)` を使ってアクセスチェックを行います。この関数はワールド用とプロップ用の両方のリンカーにあるため、ワールドスクリプトでもプロップスクリプトでもローカルプレイヤーをリスポーンさせられます。

## アクセス可否の目安 [#rules-of-thumb]

次の表は、自動生成されるバインディングの大半に当てはまる目安です。具体的な条件はバインディングによって異なる場合があります。

| 呼び出しの種類 | オーナー | スコープ |
| --- | --- | --- |
| インスタンスのゲッター | `Any` | `Self` または `ExternalContent` |
| インスタンスのセッターと状態を変更するメソッド | `Any` | `Self` |
| ラップされたオブジェクトを受け取るパラメーター | `Any` | 通常は対象と同じマスクでチェックします。 |
| 値型の静的ヘルパー（`Vector3`、`Mathf`、`Quaternion`） | チェックなし | ゲスト内で動くためチェックしません。 |
| CVR のゲッター（`Player`、`Avatar`、`Prop`、`Portal`、`Networking`） | ほとんどがチェックなし | ほとんどがチェックなし |
| CVR の状態を変更する関数（`Portal.SetPosition`、`Prop.SetCollisionExcludeLayers`、`LocalPlayer.CharacterController.*`） | `Any`（`Self` が必要なのは `Prop.Destroy`） | `Any` または対象のスコープ |

読み取りは広い範囲で許可されますが、書き込みは原則として、スクリプトが属するコンテンツ内に限ります。呼び出しが機能しないときは、例外の内容や動作から、どの制限に該当するかを次の表で確認できます。

| 症状 | 原因と対処 |
| --- | --- |
| 「requires Self scope」 | 自分のコンテンツのルートの外にあるオブジェクトにアクセスしています。自分のルートの子を参照してください。 |
| 「requires Self owner context」 | コンテンツを所有するクライアントでだけ呼び出せます。先に `WasmUtils.GetOwnerContext()` を確認してください。 |
| 例外は出ないが、何も起こらない | プロップやアバターで、ワールド専用の関数を呼び出しています。 |

## 実装の参照先 [#source]

| 型 | 役割 |
| --- | --- |
| `CVRScriptContext` | ルートのコンポーネントからオブジェクトコンテキストとオーナーコンテキストを取得します。 |
| `WasmAccessManager` | ハンドルテーブル、`GetWrappedObjectScope`、`CheckAccess` を持ちます。 |
| `WasmBindingUtils` | `CheckAccess` のラッパー、`RaiseException`、スコープとオーナーの名前を扱います。 |
| `WasmAccessDeniedException` | アクセスを拒否されたときの例外型です。 |
| `WasmScripting.CVRScriptContext` | CCK 側の実装です。エディター専用のフォールバック `Self`／`Any` を含みます。 |

## 関連ページ [#related]

[ワールド権限](world-permissions.md)では、ここで説明したアクセスチェックに加え、ユーザーの承認が必要な機能を扱っています。リンカーの使い分けは[アーキテクチャ](architecture.md)、関数ごとに指定されたマスクは [CVR のホスト関数](api/cvr-bindings.md)で確認できます。
