---
title: "グローバル名"
description: "ChilloutVR が Lua スクリプトに登録するグローバル名の一覧です。require、ヘルパー関数、実行コンテキストのフラグ、スクリプト自身のオブジェクト、ゲーム API を扱います。"
tags: [lua, api, globals]
source: "ABI.Scripting.CVRSTL.Client.LuaScriptFactory (Assembly-CSharp.dll)"
sourceHash: "58d2b02271f1"
---

`LuaScriptFactory.ForLuaBehaviour` は、すべてのスクリプトに同じ読み取り専用のグローバル名を登録します。最初から使えるのは、`require`、`cast`、`typeof`、`IsValid`、実行コンテキストを示す `Running*` 系のフラグ、`IsWornByMe` と `IsSpawnedByMe`、スクリプト自身の `gameObject`、`transform`、`BoundObjects`、`Script`、そして `Storage` と 6 つの API オブジェクトです。ほかに必要なものは `require(...)` で読み込みます。

## モジュール

`require(moduleName)` はモジュールオブジェクトを返し、そのモジュールがラップする型をインタープリターに登録します。同じモジュールをもう一度読み込んでも、返るのは同じオブジェクトです。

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

`CVR.Network` を含め、表にない名前を指定すると `nil` が返ります。`BoundObjects` のエントリーにモジュールが必要な場合（たとえば `AudioSource` をバインドした場合）、ゲームがそのモジュールを読み込みます。モジュールの静的メンバーやコンストラクターを使うには、この場合でも `require` が必要です。

```lua
UnityEngine = require("UnityEngine")
CCK = require("CVR.CCK")

local coolVector = UnityEngine.NewVector3(1, 2, 3)
```

## ヘルパー関数

| 関数 | 説明 |
| --- | --- |
| `IsValid(object) : bool` | `nil`、破棄された Unity オブジェクト、無効になった API オブジェクト（たとえば退出した [Player](./player-api#player)）には `false` を返します。Unity オブジェクトには Unity の null 判定を使います。 |
| `typeof(object) : string` | ラップされた値の完全修飾 .NET 型名（たとえば `"UnityEngine.Transform"`）を返します。破棄された Unity オブジェクトや無効な API オブジェクトには `nil` を返します。 |
| `cast(wrapper, typeName) : value` | 値を別の型としてラップし直します。たとえば `cast(component, "UnityEngine.Collider")` のように使います。`typeName` には完全修飾型名を指定します。 |
| `print(...)` | ゲームログとスクリプトコンソールに `print: <text>` を出力します。 |

## 実行コンテキストのフラグ

| グローバル名 | 説明 |
| --- | --- |
| `RunningOnClient` | スクリプトがクライアントで実行されているときは `true` です。現在は常に `true` です。 |
| `RunningOnServer` | スクリプトがサーバーで実行されているときは `true` です。現在は常に `false` です。 |
| `RunningInAvatar` | スクリプトがアバター上にあるかどうかを示します。 |
| `RunningInProp` | スクリプトがプロップ上にあるかどうかを示します。 |
| `RunningInWorld` | スクリプトがワールド内にあるかどうかを示します。 |
| `IsWornByMe` | アバター上では、装着しているプレイヤーには `true`、それ以外のプレイヤーには `false` です。アバター以外では `nil` です。 |
| `IsSpawnedByMe` | プロップ上では、スポーンしたプレイヤーには `true`、それ以外のプレイヤーには `false` です。プロップ以外では `nil` です。 |

## スクリプト自身のオブジェクト

| グローバル名 | 説明 |
| --- | --- |
| `gameObject` | `CVRLuaClientBehaviour` が付いている GameObject です（スコープは `SELF`）。 |
| `transform` | その GameObject の Transform です。 |
| `name` | コンポーネントの名前です。 |
| `Hash` | スクリプトのテキストの SHA-512 ハッシュを Base64 でエンコードした値です。 |
| `BoundObjects` | Inspector の Bound Objects でコンポーネントに設定したオブジェクトを、指定した名前で引ける読み取り専用のテーブルです。詳しくは次の節を参照してください。 |
| [`Script`](./lua-behaviour) | 実行中の `CVRLuaClientBehaviour` です。たとえば `Script.Destroy("done")` のように使います。 |
| [`Storage`](./storage) | このコンテンツのデータをローカルに保存します。 |

### Bound Objects

GameObject、コンポーネント、マテリアルやテクスチャなどの Unity オブジェクトを登録できます。名前が空のエントリーは警告とともにスキップされます。エントリーが `nil` になるのは、参照が空の場合、参照先がスクリプト自身のコンテンツの外にある場合（たとえば自分のアバターやプロップの外にあるオブジェクト）、参照先がプレハブでスクリプトがワールド内にない場合（プレハブをバインドできるのはワールドスクリプトだけです）、参照先の型に Lua バインディングがない場合の 4 つです。該当する理由はスクリプトログで確認できます。

## ゲーム API

| グローバル名 | 説明 | 例 |
| --- | --- | --- |
| [`PlayerAPI`](./player-api) | インスタンス内のプレイヤーです。 | `PlayerAPI.LocalPlayer.Respawn()` |
| [`AvatarAPI`](./avatar-api) | ローカルアバターと、スクリプトが動作しているアバターです。 | `print(AvatarAPI.LocalAvatar.AvatarID)` |
| [`InstancesAPI`](./instances-api) | 現在のインスタンスです。 | `print(InstancesAPI.Ping)` |
| [`SpawnableAPI`](./spawnable-api) | インスタンス内のプロップです。 | `print(#SpawnableAPI.AllSpawnables)` |
| [`WorldAPI`](./world-api) | 現在のワールドです。 | `print(WorldAPI.CurrentWorld.WorldID)` |
| [`DebugAPI`](./debug-api) | ランタイムギズモです。 | `DebugAPI.RuntimeGizmos.DrawSphere(pos, 0.1)` |

## 標準ライブラリ

スクリプトでは、MoonSharp のコアモジュールのうち、基本関数、グローバル定数、テーブルイテレーター、メタテーブル、`string`、`table`、`math`、`coroutine`、`bit32`、`os` の時刻関連関数を使えます。読み込み用の関数（`load`、`loadstring`、`dofile`）、エラー処理用の関数（`pcall`、`xpcall`、`error`）、`io`、`os` の残りの関数、`debug`、`json` は読み込まれません。標準の `require` の代わりに、上で説明した ChilloutVR のモジュールローダーを使います。
