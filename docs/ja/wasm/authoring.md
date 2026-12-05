---
title: WASM スクリプトの作成
description: "CVR の WASM スクリプトを一から作る手順です。C# ファイルを作成し、WasmBehaviour を継承してイベントを処理し、プロジェクトディスクリプターに登録します。"
tags: [wasm, authoring]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
sourceHash: "8276eecc362d"
---

WASM スクリプトは、`WasmBehaviour` を継承した C# クラスです。CCK Wasm パッケージが入った Unity プロジェクトで作成し（`Assets > Create > CVR Wasm Behavior (C#)`）、アバター、プロップ、ワールドのルートに `CCKWasmProjectDescriptor` を追加します。そのうえで、任意の子オブジェクトにスクリプトをコンポーネントとして追加するか、ディスクリプターの `includedScripts` リストにスクリプトを登録してください。`UnityEvents` または `GameEvents` の列挙値と同じ名前のメソッドは自動で検出され、実行時に呼び出されます。

## 前提条件

CVR CCK に対応するバージョンの Unity を使い、プロジェクトに `CVR.CCK.Wasm` パッケージをインポートしてください。初回ビルドにはインターネット接続も必要です。ビルドパイプラインが .NET 10 プレビュー SDK、WASI SDK 25、CCK の WASM モジュール 0.0.86 を、ローカルアプリケーションデータフォルダー内の `ChilloutVR/CVRBuildTools/` にダウンロードするためです。Windows での保存先の基準は `%LOCALAPPDATA%` です。

## ビヘイビアーを作成する

Unity で Assets > Create > CVR Wasm Behavior (C#) を選択してください。新しいファイルには次のテンプレートが入っています。

```csharp
using UnityEngine;
using WasmScripting;

public partial class NewWasmBehavior : WasmBehaviour
{
    void Start()  { }
    void Update() { }
}
```

クラスは直接、または別のクラスを経由して `WasmBehaviour` を継承する必要があります。GameObject にインスタンスを追加する場合は、抽象クラスにしないでください。`WasmBuildProcessor` はディスクリプターのリストにある抽象型を処理対象から外します。

`partial` キーワードは残してください。`WasmBehaviour` の派生クラスも、`[WasmSerialized]` を付けたカスタムクラスも、部分クラスにする必要があります。ビルドパイプラインがシリアライザーに接続するためのコードを、同じクラスの別の部分として生成するためです。`WasmBehaviour` のクラスは `partial` がなくてもコンパイルできますが、正しくシリアライズされないため見落としやすい点です。

ファイルスコープの名前空間も使えます。ファイルあたり 1 つのトップレベル型を定義する構成も使えます。CCK のビルドパイプラインがコンパイルするのは、収集したパスのファイルだけです。Unity の `asmdef` 全体をコンパイルするわけではありません。

## イベントを処理する

ビルドプロセッサーは、メソッド名でイベントを見つけます。public でも private でも、どちらかの列挙型の値と同じ名前をメソッドに付ければ、自動で呼び出されます。

### Unity のイベント（一部）

よく使うイベントは以下のとおりです。すべてのイベントは[イベント](./events.md)のページを参照してください。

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

### ゲームのイベント

```csharp
void OnPlayerJoined(Player p) { }
void OnPlayerLeft(Player p)   { }
void OnPropSpawned(Prop p)    { }
void OnInstanceOwnerChange(Player newOwner) { }
void OnWorldPermissionsChanged() { }
```

`OnInstanceOwnerChange` はオーナーが変わったときにだけ発火します。また、現在のゲームビルドでは `Networking.GetInstanceOwner()` が実際のプレイヤーを返しません。そのため、この 2 つでは、任意の時点で現在のオーナーを確認することはできません。共有状態を管理するプレイヤーを 1 人に決めるには、[ネットワーク通信](networking.md#authority-patterns)で紹介する、ネットワーク ID が最小のプレイヤーを選ぶ方法を使ってください。

### 使えない Unity イベント

`WasmBehaviour` では `OnServerInitialized`、`OnConnectedToServer`、`OnGUI`、`OnApplicationQuit`、`OnApplicationFocus(bool)`、`OnApplicationPause(bool)` がスタブになっているので、定義しても呼ばれません。スタブがあるのは、`#if !CVR_SCRIPTING_ENVIRONMENT` で囲まれた `WasmScripting.WasmBehaviour` 内のブロックです。

## 状態をシリアライズする

public フィールドは既定でシリアライズされます。`WasmScripting` の属性を使うと、フィールドごとにその動作を変更できます。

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

属性を付けていなくても、C# のプリミティブ型（`int`、`bool`、`string`、`float` など）、`UnityEngine.Object` の参照、配列、`IList<T>`、`IDictionary<K,V>` は既定でシリアライズされます（参照元は `WasmScripting.allow`）。すべての規則は[シリアライズ](serialization.md)を参照してください。

## コンテンツのルートに設定する

アバター、プロップ、ワールドのルートの GameObject には、`CCKWasmProjectDescriptor` が必要です。Inspector で `Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor` を選んで追加してください。`WasmScripting.CCKWasmProjectDescriptor` には次のフィールドがあります。

| フィールド | 用途 |
| --- | --- |
| `enableDebugging` | `Debug` 構成でビルドします。ビルドは遅くなりますが、デバッグシンボルが入ります。Play Mode でも自動で切り替わります。 |
| `enableReflection` | 生成した csproj から `<IlcDisableReflection>true</IlcDisableReflection>` を省きます。実行時のリフレクションが使えるようになり、`.wasm` のサイズが大幅に増えます。 |
| `includedScripts[]` | 階層内に対応するコンポーネントがなくても、ここで指定した C# スクリプトはモジュールにコンパイルされます。各エントリーは `isActive` と `MonoScript` の参照で構成されます。 |
| `projectDefines[]` | 独自のプリプロセッサー定義です（`isActive` と `define`）。名前は有効な識別子に自動で整形されます。 |
| `externalProjectPath` | 自分で用意した `.csproj` へのパスです。指定すると csproj の生成を省き、そのプロジェクトに対して直接 `dotnet publish` を実行し、出力をモジュールとして組み込みます。 |

ビルドパイプラインがスクリプトを取り込む方法は 2 つあります。通常は、ルート以下の任意の GameObject に `WasmBehaviour` の派生クラスを追加します。ビルドプロセッサーが階層を走査して見つけます。もう一つの方法は、`MonoScript` を `includedScripts` に追加することです。ユーティリティー型や、コンポーネントとしては追加せず、動的に呼び出すコールバックにはこちらを使ってください。

## コンパイル時の定義

生成される csproj には、ビルドするコンテンツ種別に応じて `CVR_SCRIPTING_CONTEXT_AVATAR`、`CVR_SCRIPTING_CONTEXT_PROP`、`CVR_SCRIPTING_CONTEXT_WORLD` のうち、必ず 1 つだけが定義されます。`projectDefines` で指定した独自の定義も追加されます。

以前に比べて、コンテキストの定義による違いが大きくなっています。CCK 4.0.2 Preview.3 以降、ワールドのモジュールはワールド用リンカーに、プロップとアバターのモジュールはプロップ用リンカーにリンクします。プロップ用リンカーには、オブジェクトの生成、グローバルなレンダリングと物理演算の設定、`Input`、GPU での計算、`World`、`WorldSettings`、`WorldPermissions`、`FileStorage` がありません。プロップやアバターからこれらを呼び出すコードはコンパイルできますが、実行時には何も起きません。ワールド専用のコードは `#if CVR_SCRIPTING_CONTEXT_WORLD` で囲んでください。詳しくは[権限のリンカーの節](permissions.md#layer-1-the-linker)を参照してください。

スクリプト環境では、`CVR_SCRIPTING_ENVIRONMENT` も定義されています（`WasmScripting.WasmBehaviour` ではファイルの先頭で使っています）。この定義を使うと、Unity エディター内のツールと WASM 向けにコンパイルするコードを分けられます。たとえば、エディター専用の型を `#if !CVR_SCRIPTING_ENVIRONMENT` で囲めます。

## メソッドを呼び出す

スクリプト内からは、通常の C# メソッドとして呼び出せます。Unity の `UnityEvent`（たとえば `Button.onClick`）からビヘイビアーを呼び出す場合は、ビルドプロセッサーが永続呼び出しを書き換え、`TriggerScriptEvent(...)` を経由させます。仕組みは [UnityEvent の接続の書き換え](unity-events-rewiring.md)を参照してください。

## 現在の制限

前述のとおり、`WasmBehaviour` を継承するクラスと、`[WasmSerialized]` を付けたカスタムクラスには、シリアライズ用コードの生成に必要な `partial` を付けてください。

メインシーンの外にあるプレハブ上のスクリプトは、CCK の制限により WASM モジュールに含まれません。必要なオブジェクトはメインシーン内に置き、使うまでは無効にしておき、そこからインスタンス化してください。シーンの外にあるプレハブの階層をたどると、権限エラーも発生します。スコープの解決処理がプレハブの中身を `CVRScriptScopeContext.None` と判定し、すべてのアクセスチェックで拒否されるためです。

現在のクライアントでは、アバタースクリプトはアクセスチェックに失敗します。アバターのルートのオーナーコンテキストは `None` になるため、`CheckAccess` を呼ぶバインディングはすべてアバターで例外をスローします。詳しくは[権限のスクリプトコンテキストの節](permissions.md#layer-2-the-script-context)を参照してください。

`ScriptableObject` 型のフィールドはサポートされていません。共有データは `WasmBehaviour` コンポーネントのシリアライズされるフィールドに保存してください。

`[DefaultExecutionOrder]` を指定しても、Unity や CVR の組み込みシステムに対するスクリプトの実行順序は変わりません。同じ VM 内でも、ビヘイビアー間の順序には依存しないでください。他の処理がすべて終わってから実行する必要がある場合は、`PostUpdate`、`PostLateUpdate`、`PostFixedUpdate` を使ってください（[イベントの実行順序](events.md#execution-order)を参照）。

`Animator` では `WasmBehaviour` のフィールドをアニメーションできません。その状態は、スクリプトからメソッドを呼び出して変えてください。

`StartCoroutine` と非同期処理は、WASM の単一スレッド上で実行されます。await の合間に Unity へ制御は戻りません。定期的な処理は `Update` または `FixedUpdate` で行ってください。

## ビルド前の確認

ルートに `CCKWasmProjectDescriptor` があり、参照するすべての `MonoScript` の型が `WasmBehaviour` を継承していて `partial` が付いていることを確認してください。`Application`、`System.IO`、`System.Net` など利用できない API は避け、プロップやアバターからワールド専用 API を使わないでください（一覧は[公開されていない API](api/not-exposed.md)を参照）。前述の使えない Unity イベントにも依存しないでください。

プレイ時に引き継ぐ状態は、既定のシリアライズ規則に従うフィールドか、`[WasmSerialized]` を付けたフィールドに保存してください。実行時にインスタンス化する GameObject は、あらかじめメインシーンに置いてください。無効な状態でも構いません。`WasmBehaviour` に `ScriptableObject` 型のフィールドを持たせないでください。

## 参照元

| 参照元 | 内容 |
| --- | --- |
| `WasmScripting.WasmBehaviour` | WASM スクリプトが継承する `MonoBehaviour` の基底クラスです。`OnGUI`、`OnApplicationQuit`、`OnApplicationFocus`、`OnApplicationPause`、`OnServerInitialized`、`OnConnectedToServer` の空のスタブも含まれます。 |
| `WasmScripting` 名前空間（Assembly-CSharp.dll） | `ExternallyVisibleAttribute`、`SerializationAttributes`（`WasmSerialized`、`NonWasmSerialized`）、`WasmRuntimeInitializeOnLoadMethod`。 |
| `WasmScripting.CCKWasmProjectDescriptor` | ディスクリプターのフィールド（`enableDebugging`、`enableReflection`、`includedScripts`、`projectDefines`、`externalProjectPath`）。 |
| `Assets/CVR.CCK.Wasm/CCK/Editor/Templates/WasmBehaviorTemplate.cs.template` | `Assets > Create > CVR Wasm Behavior (C#)` が使うテンプレートです。 |

## 関連ページ

[イベント](events.md)では全イベントのシグネチャを確認できます。[権限](permissions.md)では `WasmAccessDeniedException` が発生する理由を、[ビルドパイプライン](build-pipeline.md)では CCK のビルドボタンを押した後の処理を説明します。
