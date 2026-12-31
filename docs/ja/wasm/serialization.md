---
title: シリアライズ
description: "WASM フィールドに反映される Inspector の値、対応型、オブジェクトとアセットの参照、UnityEvent フィールド、保存されない値を解説します。"
tags: [wasm, serialization]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
sourceHash: "5145a39ff112"
---

Unity の Inspector でスクリプトに設定した値はビルド時に保存され、コンテンツを読み込む際に、ゲームが `Awake` より前にフィールドの値を復元します。シリアライズは、このようにエディターで設定した値をゲームに引き継ぐための仕組みです。スクリプトが実行中に変更した値は保存されず、読み込むたびに Inspector の設定値から開始します。次回の訪問までデータを保持するには、ワールドスクリプトで [ファイルストレージ](file-storage.md) を使って書き込む必要があります。

## シリアライズの対象となるフィールド [#which-fields-are-included]

| フィールド | 対象 |
| --- | --- |
| 対応する型の `public` インスタンスフィールド | `[NonWasmSerialized]` や `[System.NonSerialized]` が付いていなければ対象になります。 |
| `private`、`protected` または `internal` フィールドで `[SerializeField]` を付けたもの | 対象になり、Unity の Inspector にも表示されます。 |
| `private` フィールドで `[WasmSerialized]` を付けたもの | 対象になりますが、Unity では表示も保存もされないため、ビルド時にエディター内のフィールドに入っている値だけが引き継がれます。 |
| `static` および `const` フィールド | 対象外です。 |
| プロパティ（自動実装プロパティを含む） | 対象外です。 |
| `public readonly` フィールド | `CS0192` でビルドに失敗します。`[NonWasmSerialized]` を付けるか、`readonly` を外します。 |

非公開フィールドを Inspector で編集する場合は、通常の Unity と同様に `[SerializeField]` を使います。`[WasmSerialized]` が役立つのは、`OnBeforeSerialize` などでエディター内で計算した値を引き継ぐ場合に限られます。

対象外のフィールドにもゲーム内で値が入ります。ゲームは保存された値を適用する前に `new` でスクリプトを作成するため、フィールドの初期化子やコンストラクターで設定した値が入ります。

```csharp
using System;
using System.Collections.Generic;
using UnityEngine;
using WasmScripting;

[Serializable]
public partial class Checkpoint
{
    public string name;
    public Transform marker;
    public float bonusSeconds;
}

public partial class FieldsDemo : WasmBehaviour
{
    [Header("Race")]
    [Range(1, 10)] public int laps = 3;
    [Tooltip("Seconds before the race starts")]
    public float countdown = 5f;
    public Checkpoint[] checkpoints;
    public List<Color> teamColors;
    public AnimationCurve speedCurve;

    [SerializeField] private Transform startLine;
    [NonWasmSerialized] public float elapsed;
    private int currentLap = 1;

    void Start()
    {
        Debug.Log("[Race] lap " + currentLap + ", " + checkpoints.Length + " checkpoints, start at " + startLine.position);
    }
}
```

## 対応する型 [#supported-types]

| 分類 | 型 |
| --- | --- |
| C# の値 | `bool`、`byte`、`sbyte`、`short`、`ushort`、`int`、`uint`、`long`、`ulong`、`char`、`float`、`double`、`string`、任意の `enum` |
| Unity の値 | `Vector2`、`Vector3`、`Vector4`、`Vector2Int`、`Vector3Int`、`Quaternion`、`Color`、`Color32`、`Rect`、`RectInt`、`Bounds`、`BoundsInt`、`Matrix4x4`、`LayerMask`、`Plane`、`Ray`、`Ray2D` |
| Unity オブジェクト | `GameObject`、ほかのスクリプトを含む任意のコンポーネント、`Material`、`Mesh`、`Texture2D`、`AudioClip` などのアセット |
| カーブ | `AnimationCurve`、`Gradient` |
| イベント | `UnityEvent` はコンパイルでき、Inspector のリスナーの設定も残りますが、現行の CCK ではそのリスナーは実行されません（[UnityEvent フィールド](#unityevent-fields)を参照）。 |
| 独自の型 | `[Serializable]` と `partial` を指定したクラスと構造体（後述） |
| コレクション | 上記の任意の型の `T[]` と `List<T>` |

`decimal`、`Dictionary` などのほかのコレクション型、配列やリストを要素とする配列やリスト（`int[][]`、`List<int[]>`）、独自のジェネリッククラス、インターフェース型のフィールドには対応しておらず、該当するフィールドは警告なしで処理対象から外れます。`UnityEvent<T>` はコンパイル自体ができません。

## 独自のクラスと構造体 [#your-own-classes-and-structs]

クラスや構造体には `[System.Serializable]` と `partial` を指定します。Unity で型を Inspector に表示するには `[Serializable]` が必要で、ビルド時には値を保存するコードが `partial` クラスや構造体のもう一方の定義に生成されます。クラスに `[WasmSerialized]` を付けてもビルドできますが、その場合 Unity ではフィールドが表示も保存もされません。また、この属性は構造体には付けられません。

その型のすべてのインスタンスフィールドが、上記の規則に従ってシリアライズの対象になっている必要があります。対応する型の公開フィールドにするか、`[SerializeField]` を付けます。非公開の補助フィールド、`[NonSerialized]` や `[NonWasmSerialized]` を付けたフィールド、自動実装プロパティが一つでもあると型全体が非対応となり、その型のフィールドはすべて警告なしで処理対象から外れます。補助的な状態はスクリプト内か、シリアライズしない別の型に保持します。メソッド、`static` フィールド、`const` フィールドは問題ありません。

## オブジェクトとアセットへの参照 [#references-to-objects-and-assets]

参照型のフィールドにはゲーム内のオブジェクトを指すハンドルが入ります（[スクリプトの実行の仕組み](architecture.md#object-references-are-handles)を参照）。何ができるかは参照先によって異なります。

| フィールドの参照先 | ゲーム内での動作 |
| --- | --- |
| スクリプトが属するコンテンツ内のオブジェクトやコンポーネント | 実際に使用されているオブジェクトへの参照で、読み取りと変更ができます。 |
| 同じコンテンツ内のほかのスクリプト | スクリプトのオブジェクトそのものを参照します。フィールドやメソッドも使用できます。 |
| マテリアル、メッシュ、テクスチャ、オーディオクリップなどのアセット | 参照先を読み取ったり変更したりできます。 |
| プロジェクト内のプレハブアセット | 使用できません。`Instantiate` を含め、アクセスチェックを伴う呼び出しはすべて失敗します。代わりにシーン内やプロップ内の複製を参照します。 |
| 独自の ScriptableObject | 非対応です。モジュールにはそのアセットのクラスやデータが含まれないため、共有データはスクリプトに保持します。 |

`AnimationCurve` と `Gradient` のフィールドにはゲーム側の複製への参照が入るため、`speedCurve.Evaluate(t)` はゲーム側への呼び出しになります。頻繁に評価する場合は結果をキャッシュします。

## UnityEvent フィールド [#unityevent-fields]

`public UnityEvent` フィールドはコンパイルでき、Inspector に通常のイベント一覧が表示されますが、現行の CCK ではビルド時にそこで追加したリスナーが接続されません。どのリスナーを設定しても、フィールドの `Invoke()` を呼び出しても何も起きず、ビルド時にもゲーム内でも警告は出ません。ほかのスクリプトを参照するフィールドを経由するなどして、スクリプトから必要なメソッドを直接呼び出します。

逆に、UI のボタンや CVR Interactable からスクリプトを呼び出すことは可能で、引数も渡せます。詳細は [UnityEvent からのスクリプトの呼び出し](unity-events-rewiring.md) を参照します。

## シリアライズの前後に実行する処理 [#running-code-around-serialization]

2 つのイベントを使って処理を追加できます。`OnBeforeSerialize` はビルド時に Unity エディター内で値が読み取られる直前に実行されるので、ビルドに含めるデータを計算できます。`OnAfterDeserialize` はゲーム内で設定値が適用された直後、`Awake` より前に実行されます。`OnAfterDeserialize` で例外が発生するとモジュール全体が停止するため、処理は簡潔にします。

```csharp
using UnityEngine;
using WasmScripting;

public partial class BuildTimeTable : WasmBehaviour
{
    public float[] sineTable;

    // Runs in the Unity editor when you build, before the values are saved.
    void OnBeforeSerialize()
    {
        sineTable = new float[64];
        for (int i = 0; i < sineTable.Length; i++)
            sineTable[i] = Mathf.Sin(i / 64f * Mathf.PI * 2f);
    }

    // Runs in the game right after the saved values are applied, before Awake.
    void OnAfterDeserialize()
    {
        Debug.Log("[Table] loaded " + sineTable.Length + " entries");
    }
}
```

## Inspector 用の属性 [#inspector-attributes]

モジュールは以下の Unity の属性に対応しているため、フィールドに `[SerializeField]`、`[HideInInspector]`、`[Header]`、`[Space]`、`[Tooltip]`、`[Range]`、`[ColorUsage]` を使えます。クラスには `[RequireComponent]` と `[DefaultExecutionOrder]` を使えます（後者はコンパイルできますが効果はありません。[実行順序](events.md#execution-order)を参照）。`[TextArea]`、`[Min]`、`[ContextMenu]`、`[FormerlySerializedAs]` などのほかの Unity の属性は Unity ではコンパイルできますが、WASM のビルドでは `CS0246` が発生して失敗します。エディター内で必要な場合は `#if !CVR_SCRIPTING_ENVIRONMENT` で囲んで除外します（[WASM スクリプトの作成](authoring.md#compile-defines)を参照）。

## 保存されないデータ [#what-is-not-saved]

| 対象 | ゲーム内での動作 |
| --- | --- |
| 実行中にスクリプトが変更した値 | コンテンツをアンロードすると失われます。ワールドのデータは [ファイルストレージ](file-storage.md) で保存します。 |
| ほかのクライアント上の状態 | 途中参加したプレイヤーを含むすべてのクライアントで、Inspector の設定値から開始します。[ネットワーク通信](networking.md)で状態を送信します。 |
| `Instantiate` する際の複製元のフィールド値 | 複製のスクリプトにはビルド時に保存した Inspector の設定値が入ります。`Instantiate` の後に複製に必要な値を設定します。 |
| `static` フィールド | 一つのコンテンツ内の全スクリプトで共有され、コンテンツを読み込むたびにリセットされます。 |
| 非対応の型のフィールド | 初期化子で設定した値が入ります。 |

## 関連ページ [#related]

[WASM スクリプトの作成](authoring.md)ではスクリプト作成時の各属性の使い方を、[スクリプトのライフサイクル](runtime-lifecycle.md)では設定値が適用されるタイミングを説明しています。全イベントの一覧は [イベント](events.md) で確認できます。
