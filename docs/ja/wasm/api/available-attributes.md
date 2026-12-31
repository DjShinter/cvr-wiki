---
title: WASM スクリプトの C# 属性
description: ChilloutVR の WASM スクリプトで、どのフィールドの値がゲームに渡るか、ボタンからどのメソッドを呼び出せるか、どの Unity の属性がビルド時に使え、効果があるか、またはビルドエラーになるかを説明します。
tags: [wasm, api, attributes]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
sourceHash: "e26fb788037a"
---

WASM スクリプトでは、属性によって Inspector のどのフィールドの値がゲーム内のスクリプトに渡るか、ボタンなどの UnityEvent からどのメソッドを呼び出せるかが決まります。CVR は `WasmScripting` 名前空間に `[WasmSerialized]`、`[NonWasmSerialized]`、`[ExternallyVisible]` を追加しています。Unity の属性もいくつか使えますが、よく使われる属性の中にはビルドエラーの原因になるものもあります。

## スクリプトに渡るフィールド [#which-fields-reach-your-script]

Inspector で設定した値はビルド時に保存されます。`Awake` が実行される前にフィールドに値が入ります。保存の対象は次のとおりです。

| フィールド | 保存の可否 |
| --- | --- |
| `public` | `[NonWasmSerialized]` または `[NonSerialized]` が付いていなければ保存されます |
| `[WasmSerialized]` または `[SerializeField]` を付けた `private` | 保存されます |
| その他の `private` フィールド | 保存されず、既定値で初期化されます |

| フィールドの型 | 保存の可否 |
| --- | --- |
| 数値、`bool`、列挙型、`Vector3`、`Color`、`LayerMask` などの Unity の構造体 | 保存されます |
| `string` | 保存されます |
| Unity オブジェクトへの参照（コンポーネント、ゲームオブジェクト、マテリアル、オーディオクリップなどのアセット） | 保存されます |
| `UnityEvent` | 保存されます |
| `[WasmSerialized]` または `[Serializable]` を付け、`partial` で宣言した非ジェネリックの自作クラス | フィールドごとに保存されます。ただし、クラスの全インスタンスフィールドがこの表の保存条件を満たす必要があります。対象外のもの（`[SerializeField]` も `[WasmSerialized]` もない非公開フィールド、`[NonSerialized]` や `[NonWasmSerialized]` を付けたフィールド、ディクショナリ、自動実装プロパティ）が一つでもあると、そのクラス型のフィールドはすべて警告なしで保存の対象から外れます |
| 上記の型の配列と `List<T>` | 保存されます |
| ディクショナリ、`IList<T>` などのインターフェース型のフィールド、どちらの属性も付いていないクラス | 保存されません |

`[WasmSerialized]` のコメントには、`IList` と `IDictionary` も既定で保存されると記載されています。現在の CCK で保存されるのは `List<T>` 型のフィールドで、`IList<T>` などのインターフェース型やディクショナリは対象外です。詳細は[シリアライズ](../serialization.md)で確認できます。

## CVR の属性 [#cvr-attributes]

| 属性 | 対象 | 用途 |
| --- | --- | --- |
| `[WasmSerialized]` | フィールド、クラス | 非公開フィールドに付けると値を保存します。クラスに付けると、そのクラス型のフィールドを保存できるようになります |
| `[NonWasmSerialized]` | フィールド | 公開フィールドを保存の対象から外します |
| `[ExternallyVisible]` | メソッド | ボタンの `onClick` などの UnityEvent からメソッド名で呼び出せるようにします |

### クラスに付ける `[WasmSerialized]` [#wasmserialized-on-a-class]

フィールドの型に使うクラスには `[WasmSerialized]` または `[Serializable]` を付け、`partial` で宣言する必要があります。これは CCK がクラス自体に保存処理を追加するためです。`partial` がない状態で値が入ったフィールドをビルドすると、CCK で `InvalidCastException` が発生します。Unity は Inspector に表示する `[Serializable]` のフィールドすべてに値を設定します。Inspector で値を編集する場合は、Unity が表示するクラスが `[Serializable]` を付けたものに限られるため、`[Serializable]` を追加します。

クラス内のインスタンスフィールドは、すべて上記の保存条件を満たす必要があります。補助処理用の非公開フィールド、`[NonSerialized]` や `[NonWasmSerialized]` を付けたフィールド、自動実装プロパティが一つでもあると、CCK はそのクラス型のフィールドをすべて警告なしで保存の対象から外します。Unity では `[Serializable]` のクラスが引き続き Inspector に表示されます。補助処理用の状態はビヘイビアー側で保持します。メソッド、`static` フィールド、`const` フィールドはクラス内にあっても問題ありません（[シリアライズ](../serialization.md#your-own-classes-and-structs)を参照）。

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

[Serializable, WasmSerialized]
public partial class Checkpoint
{
    public int index;
    public Vector3 position;
}

public partial class Track : WasmBehaviour
{
    public Checkpoint[] checkpoints;                // saved: Checkpoint is partial and marked
    [SerializeField] private float lapRecord;       // private, opted in by [SerializeField]
    [WasmSerialized] private int bestLapIndex;      // private, opted in by [WasmSerialized]
    [NonWasmSerialized] public float debugTimer;    // public, left out

#if !CVR_SCRIPTING_ENVIRONMENT
    [TextArea]
#endif
    public string notes;                            // [TextArea] exists only in Unity, so guard it

    [ExternallyVisible]
    public void OnResetPressed()                    // wired to a Button's onClick in the inspector
    {
        bestLapIndex = 0;
        lapRecord = 0f;
    }
}
```

### `[ExternallyVisible]` [#externallyvisible]

UnityEvent が呼び出すメソッドにはすべてこの属性が必要です。`Button.onClick`、`Toggle.onValueChanged`、`Slider.onValueChanged` など、コンテンツ内の UnityEvent の永続リスナーが対象です。CCK はビルド時に属性の有無にかかわらず、リスナーの参照先を名前でメソッドを呼び出す形式に付け替えます。ゲーム内で名前から検索できるメソッドは、この属性が付いたものに限られます。属性を付け忘れると、Inspector ではボタンの呼び出し先が設定されているように見えても、実際に押すとエラーも出ず何も起きません。メソッドが受け取れる引数の型は [UnityEvent の参照先の付け替え](../unity-events-rewiring.md)で確認できます。

Unity メッセージ（`Start`、`Update`、`OnTriggerEnter` など）、CVR のイベント（`OnPlayerJoined`、`OnInputReady` など）、`Networking.OnReceiveMessage` などの購読するデリゲート、自作のビヘイビアー間の呼び出しには、この属性は不要です。

### `[WasmRuntimeInitializeOnLoadMethod]` [#wasmruntimeinitializeonloadmethod]

Unity が参照する CCK の API には、この属性がプレースホルダーとして宣言されています。この属性を参照する処理はなく、WASM のビルドで使う API にも存在しないため、スクリプトに付けると CS0246 のエラーでビルドに失敗します。

## Unity の属性 [#unity-attributes]

| 属性 | WASM スクリプトでの効果 |
| --- | --- |
| `[SerializeField]` | 非公開フィールドを Inspector に表示し、`[WasmSerialized]` と同様に値を保存します |
| `[Serializable]` | 自作クラスを Inspector に表示します。`partial` を付けると値も保存されます（上記参照） |
| `[NonSerialized]` | `[NonWasmSerialized]` と同様に公開フィールドを保存の対象から外します |
| `[Header]`、`[Tooltip]`、`[Range]`、`[Space]`、`[ColorUsage]`、`[HideInInspector]`、`[RequireComponent]` | ビルドでき、Unity エディターでのみ効果があります。`[HideInInspector]` を付けた公開フィールドも、Unity が保持している値で保存されます |
| `[TextArea]`、`[Multiline]`、`[Min]`、`[FormerlySerializedAs]`、`[ContextMenu]` | Unity にしか存在しないため、ビルドに失敗します。サンプルのように `#if !CVR_SCRIPTING_ENVIRONMENT` の内側に記述します |
| `[RuntimeInitializeOnLoadMethod]`、`[Preserve]` | WASM のビルド用 API にないため、ビルドに失敗します。また、これらの属性による呼び出しも行われません |
| `[DefaultExecutionOrder]` | ビルドはできますが、ゲーム内では効果がありません。どのビヘイビアーも同じ実行順序が割り当てられ、同じコンテンツ内のビヘイビアー同士の実行順序は決まっていません |
| `[DllImport]` | ビルドはできますが、ゲーム内で読み込めるネイティブコードはありません。メソッドを呼び出すと `PlatformNotSupportedException` が発生します（`Lazy PInvoke resolution is not supported when targeting WebAssembly.`） |

ビヘイビアーの実行順序を固定する必要がある場合は、最初に実行するビヘイビアーから次のビヘイビアーを呼び出します。たとえば、一方の `Update` からもう一方のメソッドを呼び出します。

## 関連ページ [#related]

[シリアライズ](../serialization.md)では保存される値と保存のタイミングを、[UnityEvent の参照先の付け替え](../unity-events-rewiring.md)では `[ExternallyVisible]` が必要な理由を説明します。これらの属性を作成工程のどこで使うかは [WASM スクリプトの作成](../authoring.md)で確認できます。
