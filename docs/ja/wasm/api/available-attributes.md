---
title: 利用できる属性
description: CVR の WASM スクリプトでシリアライズや UnityEvent の呼び出しに使う C# 属性と、ランタイムで無視される Unity の属性を説明します。
tags: [wasm, api, attributes]
source: "WasmScripting (Assembly-CSharp.dll)"
sourceHash: "5273d362909f"
---

CVR は `WasmScripting` 名前空間に独自の属性を 4 つ追加しています。`[WasmSerialized]`、`[NonWasmSerialized]`、`[ExternallyVisible]` と、プレースホルダーの `[WasmRuntimeInitializeOnLoadMethod]` です。最初の 3 つで、モジュールにシリアライズするデータと、ホストが名前で呼び出せるメソッドを指定します。Unity の Inspector 用の属性はエディターで引き続き機能しますが、CVR のランタイムは参照しません。CCK 4.0.3-Preview.2-WASM でも、この動作に変更はありません。

## CVR の属性

CCK 側の定義は Assembly-CSharp.dll の `WasmScripting` 名前空間にあります。ゲーム側の `WasmScripting` 名前空間にも対応する定義があります（`WasmScripting.WasmSerializedAttribute`、`WasmScripting.NonWasmSerializedAttribute`、`WasmScripting.ExternallyVisibleAttribute`、`WasmScripting.WasmRuntimeInitializeOnLoadMethod`）。

| 属性 | 対象 | 用途 |
| --- | --- | --- |
| `[WasmSerialized]` | フィールド、クラス | 非公開フィールドをシリアライズの対象にします。クラスに付けると、そのクラスを型に持つフィールドをシリアライズできるようになります。 |
| `[NonWasmSerialized]` | フィールド | 公開フィールドをシリアライズの対象から外します。 |
| `[ExternallyVisible]` | メソッド | UnityEvent やスクリプトイベントなどで、ホストがメソッドを名前で呼び出せるようにします。 |
| `[WasmRuntimeInitializeOnLoadMethod]` | 制限なし | プレースホルダーです。ソースに TODO があり、この属性を参照する処理はありません。 |

### `[WasmSerialized]`

`WasmScripting.allow` で定義されています。ドキュメントコメントによると、C# の基本型（`int`、`bool`、`string` など）、Unity のオブジェクト、配列、`IList`、`IDictionary` は既定でシリアライズの対象です。`[WasmSerialized]` が付いていない独自クラスを型に持つフィールドは丸ごとスキップされるので、Inspector で値を設定してもモジュールには渡りません。

```csharp
[WasmSerialized]
public class Checkpoint
{
    public int index;
    public Vector3 position;
}

public partial class Track : WasmBehaviour
{
    public Checkpoint[] checkpoints;            // serialized: Checkpoint has the attribute
    [WasmSerialized] private int privateState;  // private field opted in
}
```

シリアライザー（`WasmScripting.Serialization.WasmSerializer`）はビルド時に動作し、各ビヘイビアーの値を対応する `WasmRuntimeBehaviour` に書き込みます。詳しくは[シリアライズ](../serialization.md)を参照してください。

### `[NonWasmSerialized]`

この属性も `WasmScripting.allow` にあります。デバッグ用やエディター専用の状態など、モジュールに含めたくない公開フィールドに付けてください。

```csharp
[NonWasmSerialized] public float debugTimer;
```

### `[ExternallyVisible]`

`WasmScripting.ExternallyVisibleAttribute` は `[AttributeUsage(AttributeTargets.Method)]` を指定して定義されています。

ホストが名前で呼び出すメソッドにはすべてこの属性が必要です。UnityEvent の永続リスナー（`Button.onClick`、`Toggle.onValueChanged`、`Slider.onValueChanged`、アニメーションイベント）や、ホストがメソッド名を指定して発火させるスクリプトイベントが該当します。ビルドプロセッサーは属性の有無にかかわらずリスナーの接続を書き換えます。属性がないとゲスト側のディスパッチャーにメソッド名が登録されず、呼び出しは何もせずに終わります。Inspector ではボタンの接続が設定済みに見えても、押しても反応しません。

```csharp
public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { }
}
```

Unity のライフサイクルや物理演算に関するメソッド（`Start`、`Update`、`OnTriggerEnter` など）、CVR のゲームイベント（`OnPlayerJoined`、`OnPlayerLeft` など）、`Networking.OnReceiveMessage` のようなデリゲートの購読、自作のビヘイビアー同士でメソッドを直接呼び出す場合には不要です。詳しくは [UnityEvent の接続の書き換え](../unity-events-rewiring.md)を参照してください。

### `[WasmRuntimeInitializeOnLoadMethod]`

`WasmScripting.WasmRuntimeInitializeOnLoadMethod` にはクラス宣言と実装予定を示す TODO だけがあります。CCK のビルド処理でもゲーム内でもこの属性を参照しないため、発火しません。

## Unity の属性

| 属性 | WASM スクリプトでの効果 |
| --- | --- |
| `[SerializeField]` | 非公開フィールドを Inspector に表示します。既定でシリアライズされるのは公開フィールドだけなので、非公開フィールドの値をモジュールに渡すには `[WasmSerialized]` も必要です。 |
| `[Serializable]` | 独自クラスを Inspector で編集できるようにします。値をシリアライズするには `[WasmSerialized]` と組み合わせます。 |
| `[Header]`、`[Tooltip]`、`[Range]`、`[Space]`、`[TextArea]`、`[ColorUsage]`、`[HideInInspector]`、`[FormerlySerializedAs]` | エディター専用です。`WasmBehaviour` の作成時に Inspector の表示や動作を調整します。 |
| `[ContextMenu]` | エディターでのみ実行されます。CVR では実行されません。 |
| `[DefaultExecutionOrder]` | Unity や CVR のシステムに対する仮想マシン（VM）の実行順序は変わりません。ホストは `Update`、`LateUpdate`、`FixedUpdate` ごとに、有効なビヘイビアーすべてのハンドルをまとめて各 VM に 1 回の呼び出しで渡します。ビヘイビアー間の順序はゲストランタイムの内部で決まり、その実装は参照用のソースに含まれていません。実行順序をこの属性に頼らないでください。 |
| `[RuntimeInitializeOnLoadMethod]` | Unity 版のこの属性を付けたメソッドは、WASM ランタイムから呼び出されません。 |
| `[DllImport]` | 使用できません。モジュールがインポートできるのは CVR のリンカーが定義したものだけです。 |
| `[Preserve]` | NativeAOT のトリミングには影響しません。 |

## 関連ページ

[スクリプトの作成](../authoring.md)では作業のどの段階でこれらの属性を使うかを説明し、[シリアライズ](../serialization.md)では何がどのようにシリアライズされるかを扱います。[UnityEvent の接続の書き換え](../unity-events-rewiring.md)では、`[ExternallyVisible]` が必要な理由を説明します。
