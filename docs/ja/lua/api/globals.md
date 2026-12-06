---
title: "グローバル名"
description: "ChilloutVR の Lua スクリプトにあらかじめ登録される require、ヘルパー関数、実行コンテキストのフラグ、スクリプトに属するオブジェクト、ゲーム API などのグローバル名の一覧です。"
tags: [lua, api, globals]
source: "ABI.Scripting.CVRSTL.Client.LuaScriptFactory (Assembly-CSharp.dll)"
sourceHash: "58d2b02271f1"
---

`LuaScriptFactory.ForLuaBehaviour` は、すべてのスクリプトに共通のグローバル名を読み取り専用で登録します。実行開始時から `require`、`cast`、`typeof`、`IsValid` の各関数を利用でき、実行コンテキストは `Running*` 系のフラグ、`IsWornByMe`、`IsSpawnedByMe` で確認できます。スクリプトに対応する `gameObject`、`transform`、`BoundObjects`、`Script` のほか、`Storage` と 6 つの API オブジェクトも登録されます。それ以外に必要な機能は `require(...)` で読み込みます。

## モジュール [#modules]

`require(moduleName)` を呼び出すと、モジュールオブジェクトが返り、そのモジュールのラッパー型がインタープリターに登録されます。以降、同じモジュール名で呼び出すたびに同じオブジェクトが返ります。

| モジュール名 | 内容 | リファレンス |
| --- | --- | --- |
| `System` | `System.ValueType` | [バインディング一覧](./bindings#system) |
| `UnityEngine` | Unity の主要な型、数学演算に使う構造体、物理演算、レンダリング、オーディオ、パーティクル | [UnityEngine のバインディング](./bindings-unityengine) |
| `UnityEngine.AI` | `NavMesh`、`NavMeshAgent` と関連する型 | [UnityEngine のバインディング](./bindings-unityengine#unityengineai) |
| `UnityEngine.UI` | uGUI コンポーネント | [UnityEngine のバインディング](./bindings-unityengine#unityengineui) |
| `CVR` | `ControllerRay`、`CVRLayers`、`CVRContentType`、`CVRHand` | [バインディング一覧](./bindings#cvr) |
| `CVR.CCK` | CCK コンポーネントとその列挙型 | [CCK と RCC のバインディング](./bindings-cck) |
| `TextMeshPro` | `TMP_Text`、`TextMeshPro`、`TextMeshProUGUI` | [バインディング一覧](./bindings#textmeshpro) |
| `RCC` | Realistic Car Controller | [CCK と RCC のバインディング](./bindings-cck#rcc-realistic-car-controller) |

`CVR.Network` など、表にないモジュール名を指定すると `nil` が返ります。`BoundObjects` に登録したオブジェクトにモジュールが必要な場合はゲームが自動で読み込みますが、たとえば `AudioSource` の登録によってモジュールが読み込まれても、そのモジュールの静的メンバーやコンストラクターを使うには `require` が必要です。

```lua
UnityEngine = require("UnityEngine")
CCK = require("CVR.CCK")

local coolVector = UnityEngine.NewVector3(1, 2, 3)
```

## ヘルパー関数 [#helper-functions]

| 関数 | 説明 |
| --- | --- |
| `IsValid(object) : bool` | `nil`、破棄された Unity オブジェクト、無効になった API オブジェクト（たとえば退出した [Player](./player-api#player)）には `false` を返します。Unity オブジェクトには Unity の null 判定を使います。 |
| `typeof(object) : string` | ラップされた値の完全修飾 .NET 型名（たとえば `"UnityEngine.Transform"`）を返します。破棄された Unity オブジェクトや無効な API オブジェクトには `nil` を返します。 |
| `cast(wrapper, typeName) : value` | 値を別の型としてラップし直します。たとえば `cast(component, "UnityEngine.Collider")` のように使います。`typeName` には完全修飾型名を指定します。 |
| `print(...)` | ゲームログとスクリプトコンソールに `print: <text>` を出力します。 |

## 実行コンテキストのフラグ [#context-flags]

| グローバル名 | 説明 |
| --- | --- |
| `RunningOnClient` | スクリプトがクライアントで実行されているときは `true` です。現在は常に `true` です。 |
| `RunningOnServer` | スクリプトがサーバーで実行されているときは `true` です。現在は常に `false` です。 |
| `RunningInAvatar` | スクリプトがアバター上にあるかどうかを示します。 |
| `RunningInProp` | スクリプトがプロップ上にあるかどうかを示します。 |
| `RunningInWorld` | スクリプトがワールド内にあるかどうかを示します。 |
| `IsWornByMe` | アバター上では、装着しているプレイヤーには `true`、それ以外のプレイヤーには `false` です。アバター以外では `nil` です。 |
| `IsSpawnedByMe` | プロップ上では、スポーンしたプレイヤーには `true`、それ以外のプレイヤーには `false` です。プロップ以外では `nil` です。 |

## スクリプトに属するオブジェクト [#the-scripts-own-objects]

| グローバル名 | 説明 |
| --- | --- |
| `gameObject` | `CVRLuaClientBehaviour` が付いている GameObject です（スコープは `SELF`）。 |
| `transform` | その GameObject の Transform です。 |
| `name` | コンポーネントの名前です。 |
| `Hash` | スクリプトのテキストの SHA-512 ハッシュを Base64 でエンコードした値です。 |
| `BoundObjects` | Inspector の Bound Objects でコンポーネントに設定したオブジェクトを、指定した名前で引ける読み取り専用のテーブルです。詳しくは次の節を参照してください。 |
| [`Script`](./lua-behaviour) | 実行中の `CVRLuaClientBehaviour` です。たとえば `Script.Destroy("done")` のように使います。 |
| [`Storage`](./storage) | このコンテンツのデータをローカルに保存します。 |

### Bound Objects [#bound-objects]

Bound Objects には GameObject やコンポーネントのほか、マテリアルやテクスチャなどの Unity オブジェクトも登録できます。名前を指定していないエントリーは、ゲームが警告を出し、読み飛ばします。

登録したエントリーの値が `nil` になる条件は 4 つあります。参照が空の場合、参照先がスクリプトの属するコンテンツの外にある場合（たとえば、そのアバターやプロップの外にあるオブジェクトを指定した場合）、参照先の型に Lua バインディングがない場合が該当します。また、プレハブの登録はワールドスクリプトに限られるため、ワールド外のスクリプトでプレハブを参照した場合も該当します。どの条件に当てはまったかは、スクリプトログで確認できます。

## ゲーム API [#game-apis]

| グローバル名 | 説明 | 例 |
| --- | --- | --- |
| [`PlayerAPI`](./player-api) | インスタンス内のプレイヤーです。 | `PlayerAPI.LocalPlayer.Respawn()` |
| [`AvatarAPI`](./avatar-api) | ローカルアバターと、スクリプトが動作しているアバターです。 | `print(AvatarAPI.LocalAvatar.AvatarID)` |
| [`InstancesAPI`](./instances-api) | 現在のインスタンスです。 | `print(InstancesAPI.Ping)` |
| [`SpawnableAPI`](./spawnable-api) | インスタンス内のプロップです。 | `print(#SpawnableAPI.AllSpawnables)` |
| [`WorldAPI`](./world-api) | 現在のワールドです。 | `print(WorldAPI.CurrentWorld.WorldID)` |
| [`DebugAPI`](./debug-api) | ランタイムギズモです。 | `DebugAPI.RuntimeGizmos.DrawSphere(pos, 0.1)` |

## 標準ライブラリ [#standard-library]

MoonSharp のコアモジュールのうち、スクリプトで利用できるのは、基本関数、グローバル定数、テーブルイテレーター、メタテーブルと、`string`、`table`、`math`、`coroutine`、`bit32`、および `os` の時刻関連関数です。ゲームは読み込み用の関数（`load`、`loadstring`、`dofile`）とエラー処理用の関数（`pcall`、`xpcall`、`error`）に加え、`io`、`os` の残りの関数、`debug`、`json` を読み込みません。モジュールの読み込みには、標準の `require` に代わって、前述の ChilloutVR のモジュールローダーが使われます。
