---
title: "実行コンテキストと権限"
description: "BaseScriptedWrapper がプロパティの読み書きやメソッドの呼び出しを、実行環境、コンテンツ種別、オーナー、スコープの 4 つの軸で判定する仕組みです。"
tags: [lua, permissions, security]
source: "ABI.Scripting.CVRSTL.Common.BaseScriptedWrapper (Assembly-CSharp.dll)"
sourceHash: "b6ec2b0481d4"
---

自動生成された Lua ラッパーの各メソッドは、対象のオブジェクトにアクセスする前に `CheckIfCanAccess{Property,Method,Constructor}` を呼び出します。アクセスの可否は、呼び出しに必要なアクセスマスクと現在の `CVRLuaContext` の値について、4 つの軸それぞれでビット単位の論理積を取って判定します。

実行環境は仮想マシン（VM）がクライアントとサーバーのどちらで動いているかを示し、コンテンツ種別はスクリプトが属するアバター、プロップ、ワールド、またはイベントの許可リストを区別します。オーナーの判定では、ローカルプレイヤーがそのアバターを使用しているか、またはそのプロップをスポーンしたかを確認します。スコープでは、アクセス先のオブジェクトがスクリプトの属するコンテンツ、外部コンテンツ、エンジン内部のどこにあるかを区別します。

いずれかの軸で論理積が 0 になると、ラッパーは `ScriptRuntimeException` をスローし、アクセスを拒否した軸をエラーメッセージに示します。

## アクセスチェックの 4 つの軸 [#the-four-axes]

各軸は `[Flags]` 列挙型で定義されているため、1 回のチェックで複数の値を許可できます。

### 実行環境と VM の動作場所 [#environment-where-is-the-vm-running]

```csharp
[Flags]
public enum CVRLuaEnvironmentContext {
    NONE   = 0,
    CLIENT = 1,
    SERVER = 2,
    ANY    = 3,
}
```

これに対応する実行環境フラグの列挙型は、実際の実行場所とは別に、スクリプトがどの環境のイベントを購読できるかを定めます。

```csharp
[Flags]
public enum CVRLuaEnvironmentFlags {
    NONE      = 0,
    ON_CLIENT = 1,
    ON_SERVER = 2,
}
```

現在のゲームビルドでは、どの `CVRLuaContextPolicy` も `allowOnClient: true, allowOnServer: false` に設定されているため、スクリプトが動くのはクライアントだけです。実行環境にあらかじめサーバーの値を設けておくことで、将来サーバー専用の Lua 処理を追加しても、ラッパーを再配布する必要がありません。

### スクリプトのコンテンツ種別 [#object-what-kind-of-content-hosts-the-script]

```csharp
[Flags]
public enum CVRLuaObjectContext {
    NONE             = 0,
    AVATAR           = 1,
    PROP             = 2,
    WORLD            = 4,
    EVENT_WHITELIST  = 8,
    ALL_BUT_EVENTS   = 7,
    ANY              = 0xF,
}
```

`LuaScriptFactory.ForLuaBehaviour` は `CVRLuaContext` を作成するときにルートのコンテンツを調べ、種別を次のように一度だけ設定します。

| ルートのコンテンツ | `objContext` |
| --- | --- |
| `CVRAvatar` | `AVATAR` |
| `CVRSpawnable` | `PROP` |
| ワールドのシーン | `WORLD` |

エンジンが `EVENT_WHITELIST` を設定するのは、イベント専用の経路でスクリプトを呼び出している間だけです。通常のラッパーメソッドが使う `ALL_BUT_EVENTS` のマスクには、この値が含まれません。

### ローカルプレイヤーとコンテンツのオーナー [#owner-does-the-local-user-control-the-content]

```csharp
[Flags]
public enum CVRLuaOwnerContext {
    NONE  = 0,
    LOCAL = 1,
    OTHER = 2,
    ANY   = 3,
}
```

| コンテンツ | オーナーの値 |
| --- | --- |
| アバター | ローカルプレイヤーがそのアバターを装着している場合に限り `LOCAL` です。グローバル名 `IsWornByMe` に対応します。 |
| プロップ | ローカルプレイヤーがそのプロップをスポーンした場合に限り `LOCAL` です。`IsSpawnedByMe` に対応します。 |
| ワールド | ワールドスクリプトの実行を判断するのはローカルプレイヤーだけなので、実際には常に `LOCAL` です。 |

### アクセス先オブジェクトのスコープ [#scope-what-object-is-the-call-touching]

```csharp
[Flags]
public enum CVRLuaScopeContext {
    NONE                  = 0,
    SELF                  = 1,
    EXTERNAL_CONTENT      = 2,
    INTERNAL              = 4,
    NOT_AVAILABLE         = 8,
    ANY_EXCEPT_INTERNAL   = 0xB,
    ANY                   = 0xF,
}
```

ホストはオブジェクトを Lua に渡すときに、そのラッパーにスコープを設定します。Lua ラッパーは `IScriptedWrapper` を実装しており、設定された値を `ScopeContext` に保持します。

| スコープ | 意味 |
| --- | --- |
| `SELF` | ラップされた `GameObject` または `Component` が、スクリプトのルート Transform の子孫です。最も一般的な値で、`gameObject`、`transform`、`BoundObjects` 経由で取得したもの、ラッパーがスクリプトに代わって作成したものは、いずれも最初は `SELF` です。 |
| `EXTERNAL_CONTENT` | ラップされた参照がスクリプトのルートの外から来たことを示します。たとえば、リモートプレイヤーの `Avatar`、`SpawnableAPI.AllSpawnables` で見つけた別のプロップ、ワールド用のヘルパー API が返した外部の Transform が該当します。 |
| `INTERNAL` | スクリプトからアクセスできないエンジン内部のラッパー用に予約されています。 |
| `NONE` | オブジェクトはシーン内のオブジェクトではなく、プレハブアセットの一部です。プレハブをバインドできるのはワールドスクリプトだけです。 |
| `NOT_AVAILABLE` | 固有のスコープを持たないシングルトン形式の API ラッパー（`PlayerAPI`、`InstancesAPI` など）に使う特別な値です。下のコードのとおり、ラッパーが `NOT_AVAILABLE` を持つ場合はスコープのチェックをスキップします。 |

## `CheckIfCanAccess` によるアクセスチェック [#the-checkifcanaccess-gate]

自動生成されたラッパーは、呼び出しの種類に応じて基底クラスの 3 つのヘルパーメソッドを使い分けます。

```csharp
protected void CheckIfCanAccessMethod(
    string methodName,
    bool isStatic,
    CVRLuaEnvironmentContext envContextMask,
    CVRLuaObjectContext      objectContextMask,
    CVRLuaOwnerContext       ownerContextMask,
    CVRLuaScopeContext       scopeContextMask = CVRLuaScopeContext.ANY)
{
    if ((envContextMask    & Context.envContext)   == 0) throw new ScriptRuntimeException(...);
    if ((objectContextMask & Context.objContext)   == 0) throw new ScriptRuntimeException(...);
    if ((ownerContextMask  & Context.ownerContext) == 0) throw new ScriptRuntimeException(...);
    if (this is IScriptedWrapper { ScopeContext: not CVRLuaScopeContext.NOT_AVAILABLE } w
        && (scopeContextMask & w.ScopeContext) == 0)
    {
        throw new ScriptRuntimeException(...);
    }
}
```

`CheckIfCanAccessProperty` と `CheckIfCanAccessConstructor` も同じ仕組みでアクセスを判定します。唯一の違いは、プロパティ用のメソッドが `isSet` フラグも受け取り、エラーメッセージに `get` と `set` のどちらを表示するかを決める点です。

`ScopeContext` が `NOT_AVAILABLE` ならスコープのチェックを省略するため、`PlayerAPI` や `InstancesAPI` などのシングルトン API ラッパーは、スコープに左右されずに呼び出せます。

## 実行コンテキストとポリシー [#context--policy]

各 VM は、実行コンテキストの状態を `CVRLuaContext` に保持します。

```csharp
public class CVRLuaContext {
    public CVRBaseLuaBehaviour behaviour;
    public CVRLuaEnvironmentContext envContext;     // CLIENT | SERVER
    public CVRLuaObjectContext      objContext;     // AVATAR | PROP | WORLD | EVENT_WHITELIST
    public CVRLuaOwnerContext       ownerContext;   // LOCAL | OTHER
    public CVRLuaEnvironmentFlags   environmentFlags;

    public CVRLuaContextPolicy Policy => objContext.toPolicy();
    public bool AllowedOnServer, AllowedOnClient;
    public bool RunningOnServer, RunningOnClient;
    public bool RunningInAvatar, RunningInProp, RunningInWorld;
    public bool IsWornByMe;     public string WearerUserId;
    public bool IsSpawnedByMe;  public string SpawnerUserId;
}
```

`Policy` はコンテンツ種別に応じて `CVRLuaContextPolicy.AVATAR`、`...PROP`、`...WORLD` のいずれかを返します。

```csharp
public class CVRLuaContextPolicy {
    public static readonly CVRLuaContextPolicy AVATAR =
        new(allowOnClient: true, allowOnServer: false, CVRLuaEnvironmentFlags.ON_CLIENT);
    public static readonly CVRLuaContextPolicy PROP   =
        new(allowOnClient: true, allowOnServer: false, CVRLuaEnvironmentFlags.ON_CLIENT);
    public static readonly CVRLuaContextPolicy WORLD  =
        new(allowOnClient: true, allowOnServer: false, CVRLuaEnvironmentFlags.ON_CLIENT);

    public readonly bool allowOnClient, allowOnServer;
    public readonly CVRLuaEnvironmentFlags defaultEnvFlags;
}
```

現在は 3 つのポリシーがいずれも同じ設定で、クライアントでの実行だけを許可します。コンテンツ種別の列挙値をどのポリシーに対応付けるかは、`CVRLuaContextTypeExtensions` が定めています。

```csharp
public static CVRLuaContextPolicy toPolicy(this CVRLuaObjectContext ctxType) => ctxType switch {
    CVRLuaObjectContext.AVATAR => CVRLuaContextPolicy.AVATAR,
    CVRLuaObjectContext.PROP   => CVRLuaContextPolicy.PROP,
    CVRLuaObjectContext.WORLD  => CVRLuaContextPolicy.WORLD,
    _ => throw new ArgumentException("Invalid CVRLuaObjectContext in toPolicy()."),
};
```

ポリシーがあるのは 3 種類のコンテンツだけなので、`EVENT_WHITELIST` を渡すと、この分岐で例外が発生します。

## アクセスチェックの例 [#worked-examples]

ゲームの `Camera` をラップする `_LUAINSTANCE_ScriptedCamera` を例に、読み取りと書き込みでアクセスチェックがどう変わるかを示します。

### `Camera.allowHDR` プロパティの読み取り（get） [#read-a-property-cameraallowhdr-get]

```csharp
public bool allowHDR {
    get {
        CheckIfCanAccessProperty("allowHDR",
            isStatic: false, isSet: false,
            CVRLuaEnvironmentContext.ANY,
            CVRLuaObjectContext.ALL_BUT_EVENTS,
            CVRLuaOwnerContext.ANY);
        return _wrapped.allowHDR;
    }
}
```

イベントの許可リスト経由でコールバックが実行されている間を除き、VM の実行環境やコンテンツ種別、オーナーを問わず読み取れます。スコープの既定値は `ANY` のため、シーンの階層をたどって取得した外部コンテンツのカメラからも `allowHDR` を読み取れます。

### `Camera.allowHDR` プロパティへの書き込み（set） [#write-a-property-cameraallowhdr-set]

```csharp
set {
    CheckIfCanAccessProperty("allowHDR",
        isStatic: false, isSet: true,
        CVRLuaEnvironmentContext.ANY,
        CVRLuaObjectContext.ALL_BUT_EVENTS,
        CVRLuaOwnerContext.ANY,
        CVRLuaScopeContext.SELF);   // tightened
    _wrapped.allowHDR = value;
}
```

書き込み時の最初の 3 つの軸は読み取り時と共通で、スコープは `SELF` に限られます。そのため、HDR フラグはどのカメラからでも読み取れますが、その値を書き換えられるのはスクリプトと同じコンテンツのルート内にあるカメラだけです。

読み取りはスコープを問わず許可し、書き込みは `SELF` に限定するこの方式は、`UnityEngine` モジュール全体で使われています。

### `Camera.activeTexture` による RenderTexture ハンドルの取得 [#read-a-rendertexture-handle-cameraactivetexture]

```csharp
public _LUAINSTANCE_ScriptedRenderTexture activeTexture {
    get {
        CheckIfCanAccessProperty("activeTexture",
            isStatic: false, isSet: false,
            CVRLuaEnvironmentContext.ANY,
            CVRLuaObjectContext.ALL_BUT_EVENTS,
            CVRLuaOwnerContext.ANY,
            CVRLuaScopeContext.SELF);
    return new _LUAINSTANCE_ScriptedRenderTexture(base.Context, _wrapped.activeTexture);
    }
}
```

プロパティによっては、読み取りにもスコープの制限がかかります。たとえば `activeTexture` を読み取ると RenderTexture の実体を参照できるハンドルが返るため、ラッパーはアクセスを `SELF` に限定します。ここで作成される `_LUAINSTANCE_ScriptedRenderTexture` は、`Context` からスコープを引き継ぎます。

## 実行コンテキスト別のアクセス制限 [#how-a-script-is-narrowed-in-each-context]

| スクリプトの取り付け先 | `objContext` | 通常の `ownerContext` | 補足 |
| --- | --- | --- | --- |
| 自分が装着しているアバター | `AVATAR` | `LOCAL` | `IsWornByMe == true` になります。`PlayerAPI.LocalPlayer` は自分を指します。ビジームと AAS のラッパーは書き込みを `SELF` に制限します。 |
| リモートプレイヤーのアバター | `AVATAR` | `OTHER` | `IsWornByMe == false` になります。自分のプレイヤーに対する書き込みを行う API（`SetFlight` など）はオーナーのチェックで拒否されます。 |
| 自分がスポーンしたプロップ | `PROP` | `LOCAL` | `IsSpawnedByMe == true` になります。プロップ自身の Transform とマテリアルは変更できます（スコープは `SELF`）。ほかのプレイヤーのプロップを押して動かすことはできません。 |
| ほかのプレイヤーがスポーンしたプロップ | `PROP` | `OTHER` | 読み取りはできます。スクリプトでプロップの状態に書き込もうとすると、オーナーのチェックで拒否されます。 |
| ワールドのルート | `WORLD` | `LOCAL` | ローカルプレイヤーにとっては常に `LOCAL` で、この 5 つの中でアクセスできる範囲が最も広くなります。 |

ホストは VM の作成時にこれらの値をすべて `CVRLuaContext` に渡し、その後は値を変更しません。アバターを切り替えた場合は、VM 自体が再起動します。

## アクセスチェック失敗時の動作 [#failure-mode]

C# ラッパーが MoonSharp の例外である `ScriptRuntimeException` をスローすると、Lua では実行時エラーになります。ChilloutVR のスクリプトではエラー処理用の関数（`pcall`、`xpcall`、`error`）を使えず、この例外を捕捉できないため、`IsWornByMe`、`IsSpawnedByMe`、`RunningIn*` などで実行コンテキストを確かめてから呼び出します。エラーが発生すると、スクリプトのスタックとともにログに記録されます。

どの軸でアクセスを拒否されたかは、次のようにエラーメッセージに表示されます。

```text
Access to property allowHDR (set) denied in a AVATAR object context.
Access to method SetPosition denied in a OTHER owner context.
Access to property activeTexture (get) denied in a EXTERNAL_CONTENT scope context.
Access to constructor (static) UnityEngine.Texture2D denied in a SERVER environment context.
```

ラッパーは例外をスローする直前に `Debug.Log(Context)` を実行するため、そのときの実行コンテキストの値もすべてプレイヤーログで確認できます。

## よくあるアクセス制限 [#rules-of-thumb]

バインディングの約 95% は次のいずれかに当てはまりますが、ラッパーによっては制限がさらに厳しくなります。

| 呼び出しの種類 | 一般的な実行環境 × コンテンツ種別 × オーナー × スコープ |
| --- | --- |
| Unity 側の値を読み取るプロパティのゲッター（例：`transform.position`） | `(ANY, ALL_BUT_EVENTS, ANY, ANY)`。シーン内のどのオブジェクトからでも読み取れます。 |
| Unity 側の値を書き換えるプロパティのセッター（例：`transform.position =`） | `(ANY, ALL_BUT_EVENTS, ANY, SELF)`。自分のコンテンツだけを変更できます。 |
| 状態を書き換えるインスタンスメソッド（`AudioSource:Play`、`Rigidbody:AddForce`） | `(ANY, ALL_BUT_EVENTS, ANY, SELF)`。 |
| 静的ヘルパー（`UnityEngine.Mathf.Sin`、`UnityEngine.Physics.Raycast`） | `(ANY, ALL_BUT_EVENTS, ANY, ANY)`。スコープを確認する対象の `this` がありません。 |
| ワールド専用のコンストラクター（例：`UnityEngine.NewMesh()`） | `(ANY, WORLD, ANY, SELF)`。ワールドスクリプトからのみ呼び出せます。 |
| シングルトン API（`PlayerAPI`、`InstancesAPI`、`AvatarAPI`、`SpawnableAPI`、`WorldAPI`、`DebugAPI`） | スコープは `NOT_AVAILABLE` なので、スコープのチェックは省略されます。メンバーの大半は `CLIENT` 専用です。 |

WASM のサンドボックスと同じく、読み取りは幅広く許可し、書き込みは制限する設計です。たとえば、アバターからワールドにレイキャストを行う、リモートプレイヤーの位置を取得する、スポーン可能なアイテムを列挙するといったシーン全体の読み取りは可能ですが、外部コンテンツには書き込めません。

ラッパーを呼び出して `ScriptRuntimeException` が発生した場合は、メッセージに示された軸をもとに、次の表で原因と対処方法を確認します。

| メッセージに表示される軸 | 意味と対処方法 |
| --- | --- |
| `environment context` | 現在の `CLIENT` または `SERVER` では呼び出しが許可されていません。サーバーランタイムが提供される場合にだけ関係します。 |
| `object context` | その API はワールド専用、アバター専用、またはプロップ専用です。対応する種類のコンテンツにあるスクリプトに処理を移してください。 |
| `owner context` | ローカルプレイヤーはこのコンテンツのオーナーではありません。`if IsWornByMe then ...` や `if IsSpawnedByMe then ...` などで確認し、条件を満たす場合だけ呼び出してください。 |
| `scope context` | 自分のコンテンツのルート外にあるものにアクセスしています。`BoundObjects`、子の Transform、CCK エディターなどを使ってルート内の参照に切り替えるか、読み取り専用の API を使ってください。 |

## 実装の参照先 [#source]

この権限モデルを定義するのは、ゲームの `CVRLuaContext`、`CVRLuaContextPolicy`、`CVRLuaContextTypeExtensions` と、列挙型の `CVRLuaEnvironmentContext`、`CVRLuaEnvironmentFlags`、`CVRLuaObjectContext`、`CVRLuaOwnerContext`、`CVRLuaScopeContext` です。実際のアクセスチェックは `BaseScriptedWrapper` の `CheckIfCanAccessConstructor`、`CheckIfCanAccessMethod`、`CheckIfCanAccessProperty` が担当します。

## 関連ページ [#related]

[バインディング一覧](./bindings)ではラップされたすべての型をモジュール別に確認でき、[セキュリティ](../security)ではスクリプト作成時の指針を確認できます。WASM ランタイムでは、同じモデルから実行環境の区別を省いた 3 軸でアクセスを判定します。その仕組みは WASM の[権限](/wasm/permissions)で確認できます。
