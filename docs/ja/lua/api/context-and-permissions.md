---
title: "実行コンテキストと権限"
description: "BaseScriptedWrapper は、プロパティの読み取りや書き込み、メソッドの呼び出しのたびに、実行環境、コンテンツ種別、オーナー、スコープの 4 つの軸でアクセスを制御します。"
tags: [lua, permissions, security]
source: "ABI.Scripting.CVRSTL.Common.BaseScriptedWrapper (Assembly-CSharp.dll)"
sourceHash: "b6ec2b0481d4"
---

自動生成された Lua ラッパーのメソッドは、ラップしたオブジェクトにアクセスする前に `CheckIfCanAccess{Property,Method,Constructor}` を実行します。このチェックでは、呼び出しに必要なマスクと現在の `CVRLuaContext` の値とのビット単位の AND を、4 つの軸それぞれで取ります。実行環境は仮想マシン（VM）がクライアントとサーバーのどちらで動作しているか、コンテンツ種別はスクリプトがアバター、プロップ、ワールド、イベントの許可リストのどれに属しているかを表します。オーナーはローカルユーザーがアバターを装着した本人またはプロップをスポーンした本人かどうか、スコープはラップされたオブジェクトがスクリプト自身のコンテンツ、外部コンテンツ、エンジン内部のどれに属しているかを表します。いずれかの軸で演算結果が 0 になると、ラッパーは `ScriptRuntimeException` を投げます。どの軸でアクセスが拒否されたかは、エラーメッセージで確認できます。

## 4 つの軸

4 つとも `[Flags]` 列挙型なので、1 回のチェックで複数の値を許可できます。

### 実行環境：VM が動作する場所

```csharp
[Flags]
public enum CVRLuaEnvironmentContext {
    NONE   = 0,
    CLIENT = 1,
    SERVER = 2,
    ANY    = 3,
}
```

これに対応する実行環境フラグの列挙型もあります。こちらは、スクリプトが実際にどこで動いているかにかかわらず、どの環境のイベントを購読できるかを制御します。

```csharp
[Flags]
public enum CVRLuaEnvironmentFlags {
    NONE      = 0,
    ON_CLIENT = 1,
    ON_SERVER = 2,
}
```

現在のゲームビルドでは、すべての `CVRLuaContextPolicy` が `allowOnClient: true, allowOnServer: false` なので、スクリプトはクライアントでのみ動作します。実行環境にサーバーの値が用意されているため、将来サーバー専用の Lua 処理を追加する場合も、ラッパーを再配布せずに済みます。

### コンテンツ種別：スクリプトが属するコンテンツ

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

`LuaScriptFactory.ForLuaBehaviour` が `CVRLuaContext` を組み立てる際にルートのコンテンツを調べ、コンテンツ種別を一度だけ設定します。

| ルートのコンテンツ | `objContext` |
| --- | --- |
| `CVRAvatar` | `AVATAR` |
| `CVRSpawnable` | `PROP` |
| ワールドのシーン | `WORLD` |

エンジンは、予約されたイベントの呼び出し経路に入っている間だけ `EVENT_WHITELIST` を設定します。通常のラッパーメソッドは `ALL_BUT_EVENTS` をマスクに使うため、この値は除外されます。

### オーナー：ローカルユーザーがコンテンツを操作する立場か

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

### スコープ：呼び出しがアクセスするオブジェクト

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

ホストがオブジェクトを Lua に渡すときに、ラッパーにスコープを設定します。Lua ラッパーは `IScriptedWrapper` を実装し、`ScopeContext` を保持します。

| スコープ | 意味 |
| --- | --- |
| `SELF` | ラップされた `GameObject` または `Component` が、スクリプトのルート Transform の子孫です。最も一般的な値で、`gameObject`、`transform`、`BoundObjects` 経由で取得したもの、ラッパーがスクリプトに代わって作成したものは、いずれも最初は `SELF` です。 |
| `EXTERNAL_CONTENT` | ラップされた参照がスクリプトのルートの外から来たことを示します。たとえば、リモートプレイヤーの `Avatar`、`SpawnableAPI.AllSpawnables` で見つけた別のプロップ、ワールド用のヘルパー API が返した外部の Transform が該当します。 |
| `INTERNAL` | スクリプトからアクセスできないエンジン内部のラッパー用に予約されています。 |
| `NONE` | オブジェクトはシーン内のオブジェクトではなく、プレハブアセットの一部です。プレハブをバインドできるのはワールドスクリプトだけです。 |
| `NOT_AVAILABLE` | 固有のスコープを持たないシングルトン形式の API ラッパー（`PlayerAPI`、`InstancesAPI` など）に使う特別な値です。下のコードのとおり、ラッパーが `NOT_AVAILABLE` を持つ場合はスコープのチェックをスキップします。 |

## `CheckIfCanAccess` によるアクセスチェック

自動生成されたラッパーは、基底クラスにある 3 つのヘルパーのいずれかを呼び出します。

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

ほかの 2 つのメソッド、`CheckIfCanAccessProperty` と `CheckIfCanAccessConstructor` も同じように動作します。プロパティ用のメソッドだけは `isSet` フラグも受け取り、エラーメッセージで `get` と `set` を区別します。

`ScopeContext` が `NOT_AVAILABLE` の場合はスコープを比較せずに先へ進むため、`PlayerAPI` や `InstancesAPI` などのシングルトン API ラッパーはスコープにかかわらず呼び出せます。

## 実行コンテキストとポリシー

VM ごとの状態は `CVRLuaContext` に保持されます。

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

`Policy` には `CVRLuaContextPolicy.AVATAR`、`...PROP`、`...WORLD` のいずれかが割り当てられます。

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

現在、3 つのポリシーの設定はすべて同じで、クライアントでのみ実行できます。列挙値とポリシーの対応は `CVRLuaContextTypeExtensions` に定義されています。

```csharp
public static CVRLuaContextPolicy toPolicy(this CVRLuaObjectContext ctxType) => ctxType switch {
    CVRLuaObjectContext.AVATAR => CVRLuaContextPolicy.AVATAR,
    CVRLuaObjectContext.PROP   => CVRLuaContextPolicy.PROP,
    CVRLuaObjectContext.WORLD  => CVRLuaContextPolicy.WORLD,
    _ => throw new ArgumentException("Invalid CVRLuaObjectContext in toPolicy()."),
};
```

ポリシーが定義されているのは 3 種類のコンテンツだけなので、`EVENT_WHITELIST` を渡すと、この分岐では例外になります。

## アクセスチェックの例

以下の例はいずれも、ゲームの `Camera` ラッパー（`_LUAINSTANCE_ScriptedCamera`）にある処理です。

### プロパティの読み取り：`Camera.allowHDR`（get）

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

VM やオーナーを問わず、すべてのコンテンツ種別で読み取れます。ただし、イベントの許可リスト経由のコールバック中は除きます。スコープの既定値は `ANY` なので、シーンの階層をたどって見つけた外部コンテンツのカメラでも、`allowHDR` を読み取れます。

### プロパティの書き込み：`Camera.allowHDR`（set）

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

最初の 3 つの軸は読み取りと同じで、スコープだけが `SELF` に限られます。カメラの HDR フラグはどのカメラでも読み取れますが、変更できるのは自分のコンテンツのルート内にあるカメラだけです。

どのスコープでも読み取れて、書き込みは `SELF` に限られるというパターンは、`UnityEngine` モジュール全体で使われています。

### RenderTexture のハンドルの取得：`Camera.activeTexture`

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

読み取りにもスコープの制限があるプロパティがあります。`activeTexture` の読み取りでは実体を参照できるハンドルが返るため、ラッパーはアクセスを `SELF` に制限します。新しい `_LUAINSTANCE_ScriptedRenderTexture` は `Context` からスコープを引き継ぎます。

## 実行コンテキストごとのスクリプトの制限

| スクリプトの取り付け先 | `objContext` | 通常の `ownerContext` | 補足 |
| --- | --- | --- | --- |
| 自分が装着しているアバター | `AVATAR` | `LOCAL` | `IsWornByMe == true` になります。`PlayerAPI.LocalPlayer` は自分を指します。ビジームと AAS のラッパーは書き込みを `SELF` に制限します。 |
| リモートプレイヤーのアバター | `AVATAR` | `OTHER` | `IsWornByMe == false` になります。自分のプレイヤーに対する書き込みを行う API（`SetFlight` など）はオーナーのチェックで拒否されます。 |
| 自分がスポーンしたプロップ | `PROP` | `LOCAL` | `IsSpawnedByMe == true` になります。プロップ自身の Transform とマテリアルは変更できます（スコープは `SELF`）。ほかのプレイヤーのプロップを押して動かすことはできません。 |
| ほかのプレイヤーがスポーンしたプロップ | `PROP` | `OTHER` | 読み取りはできます。スクリプトでプロップの状態に書き込もうとすると、オーナーのチェックで拒否されます。 |
| ワールドのルート | `WORLD` | `LOCAL` | ローカルプレイヤーにとっては常に `LOCAL` で、この 5 つの中でアクセスできる範囲が最も広くなります。 |

ホストは VM を作成する際にこれらの値をすべて `CVRLuaContext` に渡し、そのあとは変更しません。アバターを切り替えると VM 自体が再起動します。

## チェックに失敗したとき

`ScriptRuntimeException` は MoonSharp の例外で、C# ラッパーが投げると Lua には実行時エラーとして届きます。ChilloutVR のスクリプトにはエラー処理用の関数（`pcall`、`xpcall`、`error`）が提供されないので、この例外を捕捉することはできません。呼び出す前に `IsWornByMe`、`IsSpawnedByMe`、`RunningIn*` などで実行コンテキストを確認してください。エラーはスクリプトのスタックとともにログに記録されます。

メッセージには、次のようにチェックに失敗した軸が表示されます。

```text
Access to property allowHDR (set) denied in a AVATAR object context.
Access to method SetPosition denied in a OTHER owner context.
Access to property activeTexture (get) denied in a EXTERNAL_CONTENT scope context.
Access to constructor (static) UnityEngine.Texture2D denied in a SERVER environment context.
```

例外を投げる直前に `Debug.Log(Context)` が実行されるため、実行コンテキストの値一式もプレイヤーログに記録されます。

## よくあるアクセス制限

バインディングの約 95％ は次のパターンに当てはまります。個別のラッパーでは、さらに厳しい制限がかかることもあります。

| 呼び出しの種類 | 一般的な実行環境 × コンテンツ種別 × オーナー × スコープ |
| --- | --- |
| Unity 側の値を読み取るプロパティのゲッター（例：`transform.position`） | `(ANY, ALL_BUT_EVENTS, ANY, ANY)`。シーン内のどのオブジェクトからでも読み取れます。 |
| Unity 側の値を書き換えるプロパティのセッター（例：`transform.position =`） | `(ANY, ALL_BUT_EVENTS, ANY, SELF)`。自分のコンテンツだけを変更できます。 |
| 状態を書き換えるインスタンスメソッド（`AudioSource:Play`、`Rigidbody:AddForce`） | `(ANY, ALL_BUT_EVENTS, ANY, SELF)`。 |
| 静的ヘルパー（`UnityEngine.Mathf.Sin`、`UnityEngine.Physics.Raycast`） | `(ANY, ALL_BUT_EVENTS, ANY, ANY)`。スコープを確認する対象の `this` がありません。 |
| ワールド専用のコンストラクター（例：`UnityEngine.NewMesh()`） | `(ANY, WORLD, ANY, SELF)`。ワールドスクリプトからのみ呼び出せます。 |
| シングルトン API（`PlayerAPI`、`InstancesAPI`、`AvatarAPI`、`SpawnableAPI`、`WorldAPI`、`DebugAPI`） | スコープは `NOT_AVAILABLE` なので、スコープのチェックは省略されます。メンバーの大半は `CLIENT` 専用です。 |

読み取りは幅広く許可し、書き込みは制限するという考え方は、WASM のサンドボックスと共通です。アバターからワールドにレイキャストしたり、リモートプレイヤーの位置を取得したり、スポーン可能なアイテムを列挙したりと、シーン全体を読み取れます。外部コンテンツへの書き込みはできません。

ラッパーの呼び出しで `ScriptRuntimeException` が発生したら、メッセージにある軸を次の表で確認してください。

| メッセージに表示される軸 | 意味と対処方法 |
| --- | --- |
| `environment context` | 現在の `CLIENT` または `SERVER` では呼び出しが許可されていません。サーバーランタイムが提供される場合にだけ関係します。 |
| `object context` | その API はワールド専用、アバター専用、またはプロップ専用です。対応する種類のコンテンツにあるスクリプトに処理を移してください。 |
| `owner context` | ローカルプレイヤーはこのコンテンツのオーナーではありません。`if IsWornByMe then ...` や `if IsSpawnedByMe then ...` などで確認し、条件を満たす場合だけ呼び出してください。 |
| `scope context` | 自分のコンテンツのルート外にあるものにアクセスしています。`BoundObjects`、子の Transform、CCK エディターなどを使ってルート内の参照に切り替えるか、読み取り専用の API を使ってください。 |

## ソース

このモデルは、ゲームの `CVRLuaContext`、`CVRLuaContextPolicy`、`CVRLuaContextTypeExtensions` と、列挙型 `CVRLuaEnvironmentContext`、`CVRLuaEnvironmentFlags`、`CVRLuaObjectContext`、`CVRLuaOwnerContext`、`CVRLuaScopeContext` で定義されています。チェック自体は `BaseScriptedWrapper`（`CheckIfCanAccessConstructor`、`CheckIfCanAccessMethod`、`CheckIfCanAccessProperty`）で行います。

## 関連ページ

[バインディング一覧](./bindings)には、ラップされたすべての型がモジュール別に載っています。[セキュリティ](../security)には、スクリプトを書くときの指針が載っています。WASM ランタイムでも同じモデルを使いますが、実行環境の区別がないため 3 軸です。詳しくは WASM の[権限](/wasm/permissions)を参照してください。
