---
title: "グローバル名"
description: "ChilloutVR の Lua スクリプトで最初から使えるすべてのグローバル名です。require、ヘルパー関数、実行コンテキストのフラグ、スクリプトに属するオブジェクト、Bound Objects、ゲーム API、標準ライブラリを扱います。"
tags: [lua, api, globals]
source: "ABI.Scripting.CVRSTL.Client.LuaScriptFactory (Assembly-CSharp.dll)"
sourceHash: "abab6e93d630"
---

すべてのスクリプトは共通のグローバル名を利用できます。`require`、ヘルパー関数の `cast`、`typeof`、`IsValid`、スクリプトの実行コンテキストを示すフラグ、スクリプトに属する `gameObject`、`transform`、`BoundObjects`、`Script`、ローカルでのデータの永続化に使う `Storage`、6 つのゲーム API オブジェクトです。これらの名前を独自の変数名に使ってはいけません。ほかの機能は `require(...)` で読み込みます。

## モジュール [#modules]

`require(moduleName)` はモジュールを読み込み、そのモジュールを返します。同じ名前で再び呼び出すと、同じモジュールが返ります。

| モジュール名 | 内容 | リファレンス |
| --- | --- | --- |
| `System` | `System.ValueType` | [バインディング一覧](./bindings#system) |
| `UnityEngine` | Unity の基本的な型、数学演算用の構造体、物理演算、レンダリング、オーディオ、パーティクル | [UnityEngine のバインディング](./bindings-unityengine) |
| `UnityEngine.AI` | `NavMesh`、`NavMeshAgent` と関連する型 | [UnityEngine のバインディング](./bindings-unityengine#unityengineai) |
| `UnityEngine.UI` | uGUI コンポーネント | [UnityEngine のバインディング](./bindings-unityengine#unityengineui) |
| `CVR` | `CVRLayers`、`CVRContentType`、`CVRHand`、`ControllerRay` | [バインディング一覧](./bindings#cvr) |
| `CVR.CCK` | CCK コンポーネントとその列挙型 | [CCK と RCC のバインディング](./bindings-cck) |
| `TextMeshPro` | `TMP_Text`、`TextMeshPro`、`TextMeshProUGUI` | [バインディング一覧](./bindings#textmeshpro) |
| `RCC` | Realistic Car Controller | [CCK と RCC のバインディング](./bindings-cck#rcc-realistic-car-controller) |

これ以外の名前（`CVR.Network` や読み込まれていない Lua の標準ライブラリも含む）を指定すると `nil` が返ります。`BoundObjects` のエントリーにモジュールが必要な場合（たとえば `AudioSource` を登録した場合）、ゲームがそのモジュールを自動で読み込みます。ただし、モジュールの静的メンバー、列挙型、コンストラクターを使うには `require` が必要です。

```lua
UnityEngine = require("UnityEngine")
CCK = require("CVR.CCK")

local coolVector = UnityEngine.NewVector3(1, 2, 3)
```

## ヘルパー関数 [#helper-functions]

| 関数 | 説明 |
| --- | --- |
| `IsValid(object) : bool` | `nil`、破棄された Unity オブジェクト、無効になった API オブジェクト（たとえば退出した [Player](./player-api#player)）に対して `false` を返します。以前に保存した参照先を操作する前に、この関数で確認します。 |
| `typeof(object) : string` | 値の完全修飾型名（たとえば `"UnityEngine.Transform"`）を返します。破棄された Unity オブジェクトや無効な API オブジェクトには `nil` を返します。 |
| `cast(object, typeName) : value` | 同じオブジェクトを別の型として返します。たとえば `cast(component, "UnityEngine.Collider")` のように使います。`typeName` には完全修飾型名を指定します。 |
| `print(...)` | スクリプトのログ（後述）に `print: <text>` と出力します。改行やほかの制御文字は取り除かれるため、1 回の `print` につき 1 行になります。 |
| `error(message)`、`assert(value, message)` | Lua エラーを発生させます。スクリプト内でエラーを捕捉できないため、イベント内でエラーが発生するとスクリプトが停止します。詳細は [イベント](./events#when-something-goes-wrong) で確認できます。 |

`print` の出力、ゲームからの警告、スクリプトのエラーは 2 か所に記録されます。ゲームの `Player.log` では各行が `[Lua]` で始まり、その後にスクリプトが付いているオブジェクトのパスと名前が続きます。ゲームのメインメニューにある Lua コンソールでは、実行中のすべてのスクリプトがスクリプトアセット名で表示されます。`Player.log` の保存先は [ゲームログ](/logs/) で確認できます。

## 実行コンテキストのフラグ [#context-flags]

| グローバル名 | 説明 |
| --- | --- |
| `RunningOnClient` | クライアントで実行すると `true` です。現在は常に `true` です。 |
| `RunningOnServer` | サーバーで実行すると `true` です。現在は常に `false` です。 |
| `RunningInAvatar` | アバター上のスクリプトであることを示します。 |
| `RunningInProp` | プロップ上のスクリプトであることを示します。 |
| `RunningInWorld` | ワールド内のスクリプトであることを示します。 |
| `IsWornByMe` | アバター上では、そのアバターを使用しているプレイヤーに対しては `true`、それ以外のプレイヤーに対しては `false` です。アバター以外では `nil` です。 |
| `IsSpawnedByMe` | プロップ上では、そのプロップをスポーンしたプレイヤーに対しては `true`、それ以外のプレイヤーに対しては `false` です。プロップ以外では `nil` です。 |

コンポーネントの実行対象のトグルがオン（既定値）の場合、アバターやプロップのスクリプトを実行するのは、そのアバターを使用しているプレイヤーまたはそのプロップをスポーンしたプレイヤーのクライアントだけです。そのため、それぞれ `IsWornByMe` と `IsSpawnedByMe` は常に `true` になります。このトグルをオフにした場合に、これらのフラグで実行条件を分ける意味があります。トグルの詳細は [実行コンテキストと権限](./context-and-permissions#which-players-run-your-script) で確認できます。

## スクリプトに属するオブジェクト [#the-scripts-own-objects]

| グローバル名 | 説明 |
| --- | --- |
| `gameObject` | `CVR Lua ClientBehaviour` が付いている GameObject です。スクリプトが属するコンテンツの一部なので変更できます。 |
| `transform` | その GameObject の Transform です。 |
| `name` | GameObject の名前です。 |
| `Hash` | スクリプトのテキストの SHA-512 ハッシュを Base64 でエンコードした値です。 |
| `BoundObjects` | コンポーネントの Bound Objects に登録されたオブジェクトを、指定した名前で参照できる読み取り専用テーブルです。詳細は次の節で説明します。 |
| [`Script`](./lua-behaviour) | 実行中の `CVRLuaClientBehaviour` です。たとえば `Script.Destroy("done")` のように使います。 |
| [`Storage`](./storage) | このコンテンツのデータをローカルに永続化する機能です。 |

### Bound Objects [#bound-objects]

スクリプトから同じコンテンツ内のほかのオブジェクトにアクセスするには、Bound Objects を使います。コンポーネントの Add Bound Object を押し、左の列に名前を入力して右の列にオブジェクトをドラッグします。GameObject の横にある C ボタンを押すと、GameObject の代わりに付属するコンポーネントを選択できます。スクリプト内では `BoundObjects.<name>` でエントリーを参照します。

GameObject やコンポーネントのほか、マテリアル、テクスチャ、オーディオクリップなどの Unity オブジェクトも登録できます。登録されたコンポーネントはそのコンポーネントの型として取得できるため、レンダラーのメンバーを呼び出したい場合は `MeshRenderer` 自体を登録します。同じ名前のエントリーが 2 つある場合は、後のエントリーが優先されます。

条件によってはエントリーの値が `nil` になり、どの条件に該当したかがスクリプトのログに記録されます。

| 条件 | ログの内容 |
| --- | --- |
| 名前が空か、空白文字だけである。 | 警告が記録され、エントリーは無視されます。 |
| 参照が空である。 | `Found a null reference assigned to BoundObjects.<name>` |
| GameObject またはコンポーネントがスクリプトの属するアバターやプロップの外にある。 | `You're probably trying to access something you shouldn't, like a prefab, or something outside of your avatar or prop.` |
| プレハブをワールド以外のスクリプトに登録している。 | プレハブを登録できるのはワールドスクリプトだけです。ゲームログに読み飛ばしたプレハブが記録されます。 |
| オブジェクトの型が Lua に対応していない。 | `There are currently no bindings for <type>.` |

登録が欠けている場合にエラーでスクリプトが停止しないように、使用前に `if not BoundObjects.Door then return end` などでエントリーを確認します。

## ゲーム API [#game-apis]

| グローバル名 | 説明 | 例 |
| --- | --- | --- |
| [`PlayerAPI`](./player-api) | インスタンス内のプレイヤー。 | `PlayerAPI.LocalPlayer.Respawn()` |
| [`AvatarAPI`](./avatar-api) | ローカルアバターとスクリプトが属するアバター。 | `print(AvatarAPI.LocalAvatar.AvatarID)` |
| [`InstancesAPI`](./instances-api) | 現在のインスタンス。 | `print(InstancesAPI.Ping)` |
| [`SpawnableAPI`](./spawnable-api) | インスタンス内のプロップ。 | `print(#SpawnableAPI.AllSpawnables)` |
| [`WorldAPI`](./world-api) | 現在のワールド。 | `print(WorldAPI.CurrentWorld.WorldID)` |
| [`DebugAPI`](./debug-api) | 実行時のギズモ。 | `DebugAPI.RuntimeGizmos.DrawSphere(pos, 0.1)` |

## 標準ライブラリ [#standard-library]

スクリプトは Lua 5.2 インタープリターの MoonSharp で実行され、標準ライブラリの一部を利用できます。

| 利用できる機能 | 関数 |
| --- | --- |
| 基本関数 | `print`、`type`、`tostring`、`tonumber`、`select`、`assert`、`error`、`collectgarbage`、`ipairs`、`pairs`、`next`、`unpack`、`pack` |
| メタテーブル | `setmetatable`、`getmetatable`、`rawget`、`rawset`、`rawequal`、`rawlen` |
| ライブラリ | `string`、`table`、`math`、`coroutine`、`bit32` |
| 時刻 | `os.time`、`os.clock`、`os.date`、`os.difftime` |
| 定数 | `_G`、`_VERSION` |

`pcall` と `xpcall`、読み込み用の関数（`load`、`loadstring`、`loadfile`、`dofile`）、`io`、`os` の残りの機能、`debug`、`json` は利用できません。標準の `require` の代わりに、前述のモジュールローダーが使われます。`pcall` が使えずエラーを捕捉できないため、値を使う前に `IsValid` や `nil` との比較で確認します。
