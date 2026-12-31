---
title: WASM スクリプトの作成
description: "ChilloutVR WASM スクリプトの書き方を解説します。クラスの規則、スクリプト間の呼び出し、実行時の追加、使えない C# の機能。"
tags: [wasm, authoring]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
sourceHash: "9c23dab2c3fb"
---

WASM スクリプトは、`WasmBehaviour` を継承する C# クラスです。ワールド、プロップ、アバター内のオブジェクトにコンポーネントとして追加します。基本的な書き方は Unity の `MonoBehaviour` と同じですが、サンドボックス内で動作するモジュールにコンパイルするため、いくつかの規則があります。このページでは、その規則と複数のスクリプトを連携させる方法を説明します。

## ビヘイビアーの作成 [#create-a-behaviour]

Project ウィンドウで Create > CVR Wasm Behavior (C#) を選択します。Unity は次のテンプレートをもとに `NewWasmBehavior.cs` を作成し、ファイル名と同じ名前をクラスに付けます。

```csharp
using UnityEngine;
using WasmScripting;

public partial class NewWasmBehavior : WasmBehaviour
{
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
```

コンテンツ内の任意のオブジェクトにスクリプトをコンポーネントとして追加し、ビルドします。CCK は非アクティブなオブジェクトも含め、コンテンツ内のすべてのスクリプトコンポーネントを自動で検出するため、ほかの設定は必要ありません。CCK Wasm Project Descriptor は任意で追加するコンポーネントで、ビルド設定だけを保持します（[ビルド](build-pipeline.md#project-descriptor)を参照）。

## スクリプトクラスの定義規則 [#rules-for-script-classes]

| 規則 | 守らない場合の動作 |
| --- | --- |
| 直接、または独自の基底クラスを介して `WasmBehaviour` を継承します。 | `MonoBehaviour` を継承したクラスはモジュールへのコンパイル時に `CS7036` エラーとなり、ゲーム内で動作しません。 |
| クラスを `partial` として宣言します。 | ビルド時にクラスの残りの部分が生成されるため、`CS0260` エラーで失敗します。 |
| 引数なしの公開コンストラクターを用意するか、コンストラクターの定義を省略します。 | 引数付きのコンストラクターはビルド時に生成されたファイルで `CS7036` エラーとなり、引数なしでも `private` や `protected` なら `WASM0001` エラーになります。初期化処理は `Awake` または `Start` で行います。 |
| ファイルごとにスクリプトクラスを 1 つだけ定義し、ファイル名とクラス名をそろえます。 | Unity でコンポーネントとして扱うには名前が一致している必要があります。また、ビルドではスクリプトクラスに名前を基準として番号を割り当てるため、同じファイルに余分なクラスがあると、ゲームが別のスクリプトを生成することがあります。 |
| 名前空間が異なっていても、すべてのスクリプトクラスに固有の名前を付けます。 | ビルドではクラス名だけでスクリプトを区別するため、名前空間が違っても同名のスクリプトクラスが 2 つあるとビルドに失敗します。生成ファイルの名前が重複していることを示す `CS8785` 警告に続き、`error CS0103: The name 'WasmInitializationHelper' does not exist in the current context` が表示されます。 |
| 共通の基底クラスのイベントメソッドを `protected` にします。 | 基底クラスのイベントメソッドが `private` だと、`CS0122` エラーでビルドに失敗します。 |
| 公開フィールドを `readonly` にしてはいけません。 | `CS0192` エラーでビルドに失敗します（[シリアライズ](serialization.md#which-fields-are-included)を参照）。 |

オブジェクトに追加するクラスが具象クラスであれば、抽象基底クラスも使えます。ファイルスコープの名前空間にも対応しています。

## スクリプト間の連携 [#how-scripts-work-together]

同じコンテンツのスクリプトはすべて 1 つのモジュール内で実行されるため、Unity のスクリプトと同じように連携できます。独自のスクリプト型のフィールドは Inspector に表示され、ゲーム内では参照先のスクリプトオブジェクトが入ります。`GetComponent<T>()`、`GetComponentInChildren<T>()`、`GetComponentInParent<T>()` とそれぞれの複数形のメソッドで、同じコンテンツ内のスクリプトをクラスから検索できます。`static` フィールドはコンテンツ内の全スクリプトで共有されます。別のスクリプトのメソッドも通常の C# のメソッド呼び出しと同じで、追加の処理コストはありません。

次の 2 つのスクリプトはワールドとプロップで動作します。

```csharp
using UnityEngine;
using WasmScripting;

public partial class Scoreboard : WasmBehaviour
{
    public int score;

    public void AddPoints(int points)
    {
        score += points;
        Debug.Log("[Scoreboard] score is now " + score);
    }
}
```

```csharp
using UnityEngine;
using WasmScripting;

public partial class Target : WasmBehaviour
{
    public Scoreboard scoreboard;   // drag the object with the Scoreboard here
    public int points = 10;

    void Start()
    {
        if (scoreboard == null)
            scoreboard = GetComponentInParent<Scoreboard>();
    }

    [ExternallyVisible]
    public void Hit()
    {
        if (scoreboard != null)
            scoreboard.AddPoints(points);
    }
}
```

`[ExternallyVisible]` を付けると、UI のボタンや CVR Interactable から `Hit` を呼び出せます（[UnityEvent からのスクリプトの呼び出し](unity-events-rewiring.md)を参照）。ほかのコンテンツのスクリプトにはアクセスできません。例えば、プロップからワールドスクリプトを検索したり呼び出したりすることはできません。他のクライアント上にある同じコンテンツの複製と連携するには、[ネットワーク通信](networking.md)でメッセージを送信します。

## 実行時のスクリプトの追加 [#adding-scripts-at-run-time]

独自のスクリプトクラスを指定した `AddComponent<T>()` はコンパイルでき、CCK のエディター内テストモードでも動作しますが、現在のゲームビルドではワールドスクリプトとプロップスクリプトで例外が発生します。Unity であらかじめ対象のオブジェクトにスクリプトを追加してコンポーネントのチェックを外しておき、コードからフィールドを設定してから `enabled = true` で有効にします。有効にした時点で `OnEnable` が実行され、`Start` は次の `Update` の前に実行されます。次の 2 つのスクリプトはワールドとプロップで動作します。

```csharp
using UnityEngine;
using WasmScripting;

public partial class SpinnerSwitch : WasmBehaviour
{
    public Spinner spinner;   // a Spinner in this prop or world, unticked in the inspector

    [ExternallyVisible]
    public void StartSpinning()
    {
        if (spinner == null) return;

        spinner.degreesPerSecond = 180f;
        spinner.enabled = true;   // OnEnable runs now, Start before its next Update
    }
}
```

```csharp
using UnityEngine;
using WasmScripting;

public partial class Spinner : WasmBehaviour
{
    public float degreesPerSecond = 45f;

    void Update()
    {
        transform.Rotate(0f, degreesPerSecond * Time.deltaTime, 0f);
    }
}
```

`Light` など Unity のコンポーネントを追加できるのはワールドだけです（[ワールドスクリプトだけが呼び出せる機能](architecture.md#what-only-world-scripts-can-call)を参照）。現在のゲームビルドでは、アバタースクリプトからはどのコンポーネントも追加できません。

## プリプロセッサー定義 [#compile-defines]

ビルドではコンテンツ種別を示すシンボルが 1 つだけ定義されるため、その種別に適用できないコードをコンパイル対象から外せます。

| 定義 | 定義されるビルド |
| --- | --- |
| `CVR_SCRIPTING_CONTEXT_WORLD` | ワールド |
| `CVR_SCRIPTING_CONTEXT_PROP` | プロップ |
| `CVR_SCRIPTING_CONTEXT_AVATAR` | アバター |
| `CVR_SCRIPTING_ENVIRONMENT` | WASM のビルドでは常に定義されますが、Unity 自体のコンパイルでは定義されません。 |

ワールド専用の呼び出しは `#if CVR_SCRIPTING_CONTEXT_WORLD` の条件内に記述します。プロップやアバターでもコンパイルは通りますが、呼び出しても何も起きません。エディター用の補助処理や、モジュールに存在しない属性など、Unity だけでコンパイルするコードには `#if !CVR_SCRIPTING_ENVIRONMENT` を使います。独自の定義はプロジェクトディスクリプターの Project Defines で設定します。

次の例はワールドまたはプロップ向けです。現在のゲームビルドでは、アバターで `lamp.enabled = true` を実行すると例外が発生します（[アバタースクリプト](permissions.md#avatar-scripts)を参照）。

```csharp
using UnityEngine;
using WasmScripting;

public partial class Lamp : WasmBehaviour
{
    public Light lamp;

    void Start()
    {
#if CVR_SCRIPTING_CONTEXT_WORLD
        RenderSettings.fog = true;   // world only, so it is left out of prop and avatar builds
#endif
        lamp.enabled = true;
    }

#if !CVR_SCRIPTING_ENVIRONMENT
    // Compiled by Unity for the inspector, never compiled into the module.
    [ContextMenu("Find Lamp")]
    void FindLamp()
    {
        lamp = GetComponentInChildren<Light>();
    }
#endif
}
```

## 利用できない機能 [#what-is-not-available]

| 利用できない機能 | 代わりの方法 |
| --- | --- |
| `StartCoroutine`、`Invoke`、`InvokeRepeating` | コンパイルできません。`Update` で経過時間を計測します。 |
| スレッド、および待機する `async` コード | モジュールにはスレッドがなく、待機中のメソッドを再開する仕組みもありません（[スクリプトの実行の仕組み](architecture.md#one-thread-one-call-at-a-time)を参照）。 |
| `System.IO`、`System.Net`、`UnityEngine.Application` などサンドボックス外の API | [公開されていない API](api/not-exposed.md)に、ワールドで使える[ファイルストレージ](file-storage.md)などの代替手段をまとめています。 |
| リフレクション（`Type.GetType`、`GetMethod`、`Activator.CreateInstance`） | `switch` やデリゲートを使うか、Enable Reflection を有効にします（[ビルド](build-pipeline.md#reflection)を参照）。 |
| `OnMouseDown` などのマウスイベント、`OnGUI` | UI のボタン、CVR Interactable または `CVRInput` を使います（[イベント](events.md#mouse-events)を参照）。 |
| `Debug.DrawLine` と `Debug.DrawRay` | コンパイルできますが、何も描画されません。 |
| 独自の ScriptableObject アセット内のデータ | 共有データはスクリプトのフィールドに保持します。 |
| シーン外のプレハブアセット上のスクリプト | オブジェクトをシーンまたはプロップ内に配置し、必要なら非アクティブにしておきます。`Instantiate` で複製します（ワールドのみ）。 |
| スクリプトのフィールドをアニメーションで操作する `Animator` | コードから値を変更するか、Animator パラメーターを読み取ります。 |

## ビルド前の確認 [#before-you-build]

オブジェクトに追加したすべてのクラスが `WasmBehaviour` を継承し、`partial` で宣言されていること、共有スクリプト内のワールド専用の呼び出しが `#if CVR_SCRIPTING_CONTEXT_WORLD` の条件内にあること、ボタンから呼び出すすべてのメソッドに `[ExternallyVisible]` が付いていることを確認します。[スクリプトバリデーター](validator.mdx)を使うと、Unity でビルドを始める前にこれらの規則を満たしているか確認できます。

## 関連ページ [#related]

[イベント](events.md)ではすべてのイベントとそのシグネチャを、[シリアライズ](serialization.md)ではゲームに引き継がれるフィールドを確認できます。[スクリプトからアクセスできるもの](permissions.md)では呼び出しが拒否される理由を、[ビルド](build-pipeline.md)ではビルド時の処理を説明しています。
