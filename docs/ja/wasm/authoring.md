---
title: WASM スクリプトの作成
description: "WasmBehaviour を継承する C# ファイルの作成から、イベント処理の実装、プロジェクトディスクリプターへの登録まで、CVR の WASM スクリプトを一から作る手順を説明します。"
tags: [wasm, authoring]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
sourceHash: "8276eecc362d"
---

WASM スクリプトは `WasmBehaviour` を継承する C# クラスで、CCK Wasm パッケージを導入した Unity プロジェクトの `Assets > Create > CVR Wasm Behavior (C#)` から作成できます。アバター、プロップ、ワールドのルートに `CCKWasmProjectDescriptor` を追加し、任意の子オブジェクトにスクリプトをコンポーネントとして追加するか、ディスクリプターの `includedScripts` リストに登録します。`UnityEvents` または `GameEvents` の列挙値と同名のメソッドを用意すると、自動で検出され、実行時に呼び出されます。

## 前提条件 [#prerequisites]

CVR CCK に対応するバージョンの Unity を用意し、プロジェクトに `CVR.CCK.Wasm` パッケージをインポートします。初回ビルドにはインターネット接続が必要です。ビルドパイプラインが .NET 10 プレビュー SDK、WASI SDK 25、CCK の WASM モジュール 0.0.86 を、ローカルアプリケーションデータフォルダーの `ChilloutVR/CVRBuildTools/` にダウンロードするためです。Windows では `%LOCALAPPDATA%` が保存先の基準になります。

## ビヘイビアーの作成 [#create-a-behaviour]

Unity で Assets > Create > CVR Wasm Behavior (C#) を選択します。次のテンプレートをもとに C# ファイルが作成されます。

```csharp
using UnityEngine;
using WasmScripting;

public partial class NewWasmBehavior : WasmBehaviour
{
    void Start()  { }
    void Update() { }
}
```

クラスは、直接または別のクラスを介して `WasmBehaviour` を継承する必要があります。GameObject にインスタンスを追加する場合は、具象クラスにします。`WasmBuildProcessor` はディスクリプターのリストに登録されていても、抽象型を処理対象から外します。

`partial` キーワードは残します。`WasmBehaviour` の派生クラスも `[WasmSerialized]` を付けたカスタムクラスも部分クラスにする必要があるのは、ビルドパイプラインがシリアライザーとの連携に必要なコードを同じクラスの別の部分として生成するためです。`WasmBehaviour` の派生クラスは `partial` がなくてもコンパイルが通るため、シリアライズが正しく行われないことに気づきにくくなります。

ファイルスコープの名前空間や、1 ファイルにトップレベル型を 1 つだけ定義する構成も使えます。CCK のビルドパイプラインがコンパイルするのは収集したパスにあるファイルに限られ、Unity で同じ `asmdef` に属するファイルがすべてコンパイルされるわけではありません。

## イベント処理 [#hook-events]

ビルドプロセッサーは、メソッド名を列挙値と照合してイベントハンドラーを特定します。どちらかの列挙型の値と同じ名前を付けたメソッドは、public と private のどちらでも自動で呼び出されます。

### 主な Unity イベント [#unity-events-subset]

以下に示すのはよく使う Unity イベントです。対応するイベントの全一覧は[イベント](./events.md)にあります。

```csharp
void Awake()            { }
void Start()            { }
void Update()           { }
void LateUpdate()       { }
void FixedUpdate()      { }
void OnEnable()         { }
void OnDisable()        { }
void OnDestroy()        { }
void OnTriggerEnter(Collider other) { }
void OnCollisionEnter(Collision hit) { }
```

### ゲームのイベント [#game-events]

```csharp
void OnPlayerJoined(Player p) { }
void OnPlayerLeft(Player p)   { }
void OnPropSpawned(Prop p)    { }
void OnInstanceOwnerChange(Player newOwner) { }
void OnWorldPermissionsChanged() { }
```

`OnInstanceOwnerChange` はオーナーが変わったときにしか発火せず、現在のゲームビルドでは `Networking.GetInstanceOwner()` も実際のプレイヤーを返さないため、どちらを使っても任意の時点でオーナーを特定することはできません。共有状態の更新権限を 1 人に持たせるには、[ネットワーク通信](networking.md#authority-patterns)で説明している、ネットワーク ID が最小のプレイヤーを選ぶ方式を使います。

### 非対応の Unity イベント [#disallowed-unity-events]

`WasmBehaviour` では、`OnServerInitialized`、`OnConnectedToServer`、`OnGUI`、`OnApplicationQuit`、`OnApplicationFocus(bool)`、`OnApplicationPause(bool)` がスタブになっているため、同名のメソッドを定義しても実行時に呼び出されません。これらのスタブは `#if !CVR_SCRIPTING_ENVIRONMENT` が付いた `WasmScripting.WasmBehaviour` 内のブロックに定義されています。

## 状態のシリアライズ [#serialize-state]

公開フィールドは既定でシリアライズの対象になり、`WasmScripting` の属性を使うと、対象に含めるかどうかをフィールドごとに変更できます。

```csharp
using WasmScripting;

public partial class Score : WasmBehaviour
{
    public int points;                 // serialized

    [NonWasmSerialized]
    public float uiJiggleTimer;        // NOT serialized (transient UI state)

    [WasmSerialized]
    private int hiddenCombo;           // private, BUT serialized

    [WasmSerialized]
    private CustomBag savedBag;        // custom class must also carry [WasmSerialized]
}
```

属性を付けなくても既定でシリアライズできる型には、C# のプリミティブ型（`int`、`bool`、`string`、`float` など）、`UnityEngine.Object` への参照、配列、`IList<T>`、`IDictionary<K,V>` があります（出典は `WasmScripting.allow`）。対象となる条件は[シリアライズ](serialization.md)で確認できます。

## コンテンツのルートの設定 [#attach-to-a-content-root]

アバター、プロップ、ワールドのルート GameObject には `CCKWasmProjectDescriptor` が必要です。ルートの Inspector で `Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor` を選び、コンポーネントを追加します。`WasmScripting.CCKWasmProjectDescriptor` で使えるフィールドは次のとおりです。

| フィールド | 用途 |
| --- | --- |
| `enableDebugging` | `Debug` 構成でビルドします。ビルドは遅くなりますが、デバッグシンボルが入ります。Play Mode でも自動で切り替わります。 |
| `enableReflection` | 生成した csproj から `<IlcDisableReflection>true</IlcDisableReflection>` を省きます。実行時のリフレクションが使えるようになり、`.wasm` のサイズが大幅に増えます。 |
| `includedScripts[]` | 階層内に対応するコンポーネントがなくても、ここで指定した C# スクリプトはモジュールにコンパイルされます。各エントリーは `isActive` と `MonoScript` の参照で構成されます。 |
| `projectDefines[]` | 独自のプリプロセッサー定義です（`isActive` と `define`）。名前は有効な識別子に自動で整形されます。 |
| `externalProjectPath` | 自分で用意した `.csproj` へのパスです。指定すると csproj の生成を省き、そのプロジェクトに対して直接 `dotnet publish` を実行し、出力をモジュールとして組み込みます。 |

スクリプトをビルドに含める方法は 2 つあります。通常はルート以下の任意の GameObject に `WasmBehaviour` の派生クラスを追加し、ビルドプロセッサーが階層を走査するときに検出できるようにします。ユーティリティー型や、コンポーネントとして追加せずに動的に呼び出すコールバックは、`MonoScript` を `includedScripts` に追加してビルドに含めます。

## コンパイル時のプリプロセッサー定義 [#compile-defines]

生成される csproj では、ビルド対象のコンテンツ種別に応じて `CVR_SCRIPTING_CONTEXT_AVATAR`、`CVR_SCRIPTING_CONTEXT_PROP`、`CVR_SCRIPTING_CONTEXT_WORLD` のいずれか 1 つだけが定義されます。`projectDefines` で指定した独自の定義も取り込まれます。

CCK 4.0.2 Preview.3 以降は、ワールドのモジュールがワールド用リンカー、プロップとアバターのモジュールがプロップ用リンカーにリンクするため、コンテキストの定義が以前より重要になっています。プロップ用リンカーには、オブジェクトの生成、レンダリングや物理演算のグローバル設定、`Input`、GPU による計算、`World`、`WorldSettings`、`WorldPermissions`、`FileStorage` のバインディングがありません。プロップやアバターからこれらを呼び出すコードはコンパイルが通っても実行時には何も起きないため、ワールド専用のコードは `#if CVR_SCRIPTING_CONTEXT_WORLD` で囲みます。公開範囲の違いは[リンカーによる制限](permissions.md#layer-1-the-linker)で確認できます。

スクリプト環境では `CVR_SCRIPTING_ENVIRONMENT` も定義されます（`WasmScripting.WasmBehaviour` ではファイルの先頭で使用）。この定義を使うと Unity エディター内のツールと WASM 向けにコンパイルするコードを切り分けられます。たとえばエディター専用の型を `#if !CVR_SCRIPTING_ENVIRONMENT` で囲むと、WASM 向けのコンパイルから除外できます。

## メソッドの呼び出し [#invoke-and-call]

スクリプト内では、通常の C# と同じ構文でメソッドを呼び出せます。Unity の `UnityEvent`（たとえば `Button.onClick`）からビヘイビアーのメソッドを呼び出す場合は、ビルドプロセッサーが永続呼び出しの参照先を自動で付け替え、`TriggerScriptEvent(...)` を経由するようにします。この仕組みは [UnityEvent の参照先の付け替え](unity-events-rewiring.md)で説明しています。

## 現在の制限 [#current-limitations]

シリアライズ用のコードを生成できるように、前述のとおり、すべての `WasmBehaviour` の派生クラスと `[WasmSerialized]` を付けたカスタムクラスに `partial` を指定する必要があります。

CCK の制限により、メインシーン外のプレハブに追加したスクリプトは WASM モジュールに含まれません。必要なオブジェクトはメインシーンに配置して使うまで無効にしておき、シーン内のオブジェクトからインスタンス化します。シーン外のプレハブの階層をたどると、プレハブ内のオブジェクトのスコープが `CVRScriptScopeContext.None` と判定され、すべてのアクセスチェックで拒否されるため、権限エラーも発生します。

現在のクライアントでは、アバターのルートのオーナーコンテキストが `None` になるため、アバタースクリプトから `CheckAccess` を実行するバインディングを呼び出すと、いずれもアクセスチェックで拒否され、例外が発生します。判定の仕組みは[スクリプトコンテキスト](permissions.md#layer-2-the-script-context)で確認できます。

`ScriptableObject` 型のフィールドには対応していないため、共有データは `WasmBehaviour` コンポーネントのシリアライズ対象フィールドに保持します。

`[DefaultExecutionOrder]` を指定しても、Unity や CVR の組み込みシステムに対するスクリプトの実行順序は変わりません。また、同じ VM 内でも、ビヘイビアーが特定の順序で実行されることを前提にしないようにします。ほかの処理がすべて終わってから実行する必要がある場合は、必要なフェーズに応じて `PostUpdate`、`PostLateUpdate`、`PostFixedUpdate` を使います。詳細は[イベントの実行順序](events.md#execution-order)で確認できます。

`Animator` から `WasmBehaviour` のフィールドをアニメーションさせることはできないため、その状態を変えるにはスクリプトからメソッドを呼び出します。

`StartCoroutine` と非同期処理は WASM の単一スレッドで動作し、await による待機の間も Unity に制御を返しません。繰り返し実行する処理は `Update` または `FixedUpdate` に記述します。

## ビルド前の確認 [#before-you-build]

ルートに `CCKWasmProjectDescriptor` があり、参照するすべての `MonoScript` の型が `WasmBehaviour` を継承し、`partial` が付いていることを確認します。スクリプト側では、`Application`、`System.IO`、`System.Net` など利用できない API を呼び出していないこと、プロップやアバターでワールド専用 API を使っていないこと、前述の非対応の Unity イベントに依存していないことを確認します。対象の API は[公開されていない API](api/not-exposed.md)に記載しています。

プレイ時に引き継ぐ状態は、既定でシリアライズの対象になるフィールドか、`[WasmSerialized]` を付けたフィールドに保持します。実行時にインスタンス化する GameObject は、無効な状態でも構いませんが、あらかじめメインシーンに配置しておく必要があります。また、`WasmBehaviour` に `ScriptableObject` 型のフィールドがないことを確認します。

## 実装の参照先 [#source]

| 参照元 | 内容 |
| --- | --- |
| `WasmScripting.WasmBehaviour` | WASM スクリプトが継承する `MonoBehaviour` の基底クラスです。`OnGUI`、`OnApplicationQuit`、`OnApplicationFocus`、`OnApplicationPause`、`OnServerInitialized`、`OnConnectedToServer` の空のスタブも含まれます。 |
| `WasmScripting` 名前空間（Assembly-CSharp.dll） | `ExternallyVisibleAttribute`、`SerializationAttributes`（`WasmSerialized`、`NonWasmSerialized`）、`WasmRuntimeInitializeOnLoadMethod`。 |
| `WasmScripting.CCKWasmProjectDescriptor` | ディスクリプターのフィールド（`enableDebugging`、`enableReflection`、`includedScripts`、`projectDefines`、`externalProjectPath`）。 |
| `Assets/CVR.CCK.Wasm/CCK/Editor/Templates/WasmBehaviorTemplate.cs.template` | `Assets > Create > CVR Wasm Behavior (C#)` が使うテンプレートです。 |

## 関連ページ [#related]

すべてのイベントのシグネチャは[イベント](events.md)に記載しています。`WasmAccessDeniedException` が発生する理由は[権限](permissions.md)、CCK のビルドボタンを押した後の処理は[ビルドパイプライン](build-pipeline.md)で確認できます。
