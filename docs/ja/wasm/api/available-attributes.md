---
title: WASM スクリプトの C# 属性
description: CVR の WASM スクリプトで、シリアライズや UnityEvent からの呼び出しに使う C# の属性と、ランタイムが参照しない Unity の属性を説明します。
tags: [wasm, api, attributes]
source: "WasmScripting (Assembly-CSharp.dll)"
sourceHash: "5273d362909f"
---

CVR が `WasmScripting` 名前空間に追加する 4 つの属性のうち、`[WasmSerialized]` と `[NonWasmSerialized]` はモジュールにシリアライズするデータを指定し、`[ExternallyVisible]` はホストが名前で呼び出せるメソッドを指定します。残る `[WasmRuntimeInitializeOnLoadMethod]` はプレースホルダーです。Unity の Inspector 用の属性は引き続きエディターで機能しますが、CVR のランタイムは参照しません。これらの仕様は CCK 4.0.3-Preview.2-WASM でも同じです。

## CVR の属性 [#cvr-attributes]

属性は CCK の Assembly-CSharp.dll にある `WasmScripting` 名前空間で定義されており、ゲーム側も `WasmScripting` 名前空間に対応する定義を持っています（`WasmScripting.WasmSerializedAttribute`、`WasmScripting.NonWasmSerializedAttribute`、`WasmScripting.ExternallyVisibleAttribute`、`WasmScripting.WasmRuntimeInitializeOnLoadMethod`）。

| 属性 | 対象 | 用途 |
| --- | --- | --- |
| `[WasmSerialized]` | フィールド、クラス | 非公開フィールドをシリアライズの対象にします。クラスに付けると、そのクラスを型に持つフィールドをシリアライズできるようになります。 |
| `[NonWasmSerialized]` | フィールド | 公開フィールドをシリアライズの対象から外します。 |
| `[ExternallyVisible]` | メソッド | UnityEvent やスクリプトイベントなどで、ホストがメソッドを名前で呼び出せるようにします。 |
| `[WasmRuntimeInitializeOnLoadMethod]` | 制限なし | プレースホルダーです。ソースに TODO があり、この属性を参照する処理はありません。 |

### `[WasmSerialized]` [#wasmserialized]

この属性は `WasmScripting.allow` で定義されています。定義のドキュメントコメントによると、C# の基本型（`int`、`bool`、`string` など）、Unity のオブジェクト、配列、`IList`、`IDictionary` は既定でシリアライズされます。フィールドの型が独自クラスの場合は、そのクラスに `[WasmSerialized]` が付いていないとフィールドごと対象外になるため、Inspector で設定した値はモジュールに渡りません。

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

ビルド時には、シリアライザーの `WasmScripting.Serialization.WasmSerializer` が、ビヘイビアーごとにその値を対応する `WasmRuntimeBehaviour` へ書き込みます。対象となる値や処理の流れは、[シリアライズ](../serialization.md)で確認できます。

### `[NonWasmSerialized]` [#nonwasmserialized]

この属性も `WasmScripting.allow` で定義されています。デバッグ用やエディター専用の状態を保持するなど、モジュールに含める必要がない公開フィールドに付けます。

```csharp
[NonWasmSerialized] public float debugTimer;
```

### `[ExternallyVisible]` [#externallyvisible]

`WasmScripting.ExternallyVisibleAttribute` の定義では、`[AttributeUsage(AttributeTargets.Method)]` で適用先をメソッドに限定しています。

ホストが名前を指定して呼び出すメソッドには、すべてこの属性を付ける必要があります。UnityEvent の永続リスナー（`Button.onClick`、`Toggle.onValueChanged`、`Slider.onValueChanged`、アニメーションイベント）が呼び出すメソッドも、ホストがメソッド名を指定して発火させるスクリプトイベントの呼び出し先も対象です。ビルド処理はこの属性の有無にかかわらずリスナーの参照先を付け替えますが、属性を付けていないとゲスト側のディスパッチャーにメソッド名が登録されず、呼び出しても何も起きません。そのため、Inspector でボタンの呼び出し先が設定済みでも、実際に押すと反応しません。

```csharp
public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { }
}
```

Unity のライフサイクルや物理演算のコールバック（`Start`、`Update`、`OnTriggerEnter` など）や、CVR のゲームイベント（`OnPlayerJoined`、`OnPlayerLeft` など）には、この属性は不要です。`Networking.OnReceiveMessage` などのデリゲートを購読するときや、自作のビヘイビアー間でメソッドを直接呼び出すときも同様です。呼び出し先の処理は [UnityEvent の参照先の付け替え](../unity-events-rewiring.md)で確認できます。

### `[WasmRuntimeInitializeOnLoadMethod]` [#wasmruntimeinitializeonloadmethod]

`WasmScripting.WasmRuntimeInitializeOnLoadMethod` にはクラス宣言と、実装が残っていることを示す TODO だけがあります。CCK のビルド処理もゲームもこの属性を参照しないため、付けてもメソッドは呼び出されません。

## Unity の属性 [#unity-attributes]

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

## 関連ページ [#related]

これらの属性を作成工程のどこで使うかは [WASM スクリプトの作成](../authoring.md)で、どの値をどのように保存するかは[シリアライズ](../serialization.md)で確認できます。[UnityEvent の参照先の付け替え](../unity-events-rewiring.md)では、`[ExternallyVisible]` が必要になる理由を説明します。
