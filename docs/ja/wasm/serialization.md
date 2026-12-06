---
title: シリアライズ
description: "WasmBehaviour で Inspector の設定値が実行時のスクリプトに引き継がれる条件と、属性でフィールドを対象に含めたり除外したりする方法を説明します。"
tags: [wasm, serialization]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
sourceHash: "325d825ffc60"
---

Unity の Inspector で `WasmBehaviour` に設定した値をスクリプトに引き継ぐ仕組みが、シリアライズです。ビルド時に設定値をシリアライズして初期値として保存し、ビヘイビアーをインスタンス化するときに WASM ゲスト内でデシリアライズします。対応する型の公開フィールドは既定でシリアライズされます。非公開フィールドや独自クラスも対象に含める場合は `[WasmSerialized]`、対象から公開フィールドを外す場合は `[NonWasmSerialized]` を付けます。

## 既定のシリアライズ対象 [#default-behavior]

属性を付けていないフィールドがシリアライズされるには、公開インスタンスフィールドであることと、その型が次の表に該当することが必要です。対象となるのは `WasmBehaviour` の派生クラスにあるフィールドで、別のクラスを経由して参照する場合は、参照先のクラスも途中にあるクラスもすべてシリアライズの対象である必要があります。対応する型の一覧は、`WasmSerializedAttribute` のドキュメントコメントに基づきます。

| 分類 | 型 |
| --- | --- |
| C# のプリミティブ型 | `bool`、`byte`、`sbyte`、`short`、`ushort`、`int`、`uint`、`long`、`ulong`、`float`、`double`、`decimal`、`char`、`string` |
| Unity オブジェクト | `UnityEngine.Object` の派生クラス（`GameObject`、`Component`、`ScriptableObject`、アセットなど） |
| コンテナー | `T[]`、`IList<T>`、`IDictionary<K,V>`（`T`、`K`、`V` 自体もシリアライズできること） |

Unity の構造体（`Vector3`、`Quaternion`、`Color`、`Bounds` など）は、WASM にバインドされていれば Unity の型としてシリアライズできます。標準的な構造体はこの条件を満たします。

## 属性 [#the-attributes]

2 つの属性はどちらも `WasmScripting` 名前空間に定義されており、完全修飾名は `WasmScripting.WasmSerializedAttribute` と `WasmScripting.NonWasmSerializedAttribute` です。

```csharp
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Class)]
public class WasmSerializedAttribute : Attribute {}   // include

[AttributeUsage(AttributeTargets.Field)]
public class NonWasmSerializedAttribute : Attribute {} // exclude
```

### フィールドへの `[WasmSerialized]` の適用 [#wasmserialized-on-a-field]

非公開フィールドをシリアライズの対象に含めるには、そのフィールドにこの属性を付けます。

```csharp
public partial class LapState : WasmBehaviour
{
    [WasmSerialized] private int bestLapMs = int.MaxValue;
}
```

### クラスへの `[WasmSerialized]` の適用 [#wasmserialized-on-a-class]

Unity の型ではない独自クラスのフィールドをシリアライズするには、クラスそのものにこの属性を付ける必要があります。属性がない場合、シリアライザーはそのクラスのインスタンスへの参照までたどっても、参照先の中身は処理しません。

```csharp
[WasmSerialized]
public class Checkpoint
{
    public int  index;
    public Vector3 position;
}

public partial class Track : WasmBehaviour
{
    public Checkpoint[] checkpoints;  // array of a WasmSerialized class -> deep serialized
}
```

### 公開フィールドへの `[NonWasmSerialized]` の適用 [#nonwasmserialized-on-a-public-field]

一時的な UI の状態やデバッグ用の値をシリアライズの対象から外すには、この属性を使います。

```csharp
public partial class Hud : WasmBehaviour
{
    public int score;
    [NonWasmSerialized] public float debugAnimatedValue;  // not baked
}
```

## ビルド時の保存と実行時の復元 [#when-serialization-happens]

1. ビルド時に、`WasmBuildProcessor.BuildScripts` がシーン内の各 `WasmBehaviour` に対して `WasmSerializer.SerializeBehaviour(component, eventContext)` を呼び出します。この呼び出しで Inspector の設定値を `WasmSerializedObject`（`references[]` とバイナリデータ）にまとめ、その結果を置き換え先の `WasmRuntimeBehaviour.serializationData` に格納します。
2. 実行時の VM のセットアップでは、`AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true)` が各ビヘイビアーに WASM ハンドルを割り当てます。続いて `MarshalSerializedObject(vmData)` がシリアライズ済みのバイナリデータをゲストメモリにコピーし、その位置を示すポインターを返します。`_deserializeInstance(handle, ptr)` の呼び出しを受けたゲストは、そのポインターが指すデータから各フィールドの値を復元します。

シリアライズ済みのデータには `references[]`（Unity オブジェクトへの参照の配列）も含まれるため、GameObject や Component 型のフィールドは、ビルド後も実行時のオブジェクトを参照できます。

## シリアライズの対象外となるデータ [#what-does-not-survive-serialization]

| 対象 | 理由 |
| --- | --- |
| 対応する型の一覧にない型で、`[WasmSerialized]` が付いていないフィールド | デシリアライズ後は常に null になります。 |
| メソッド内のローカル変数 | メソッドの実行中にだけ存在します。 |
| 静的フィールド | インスタンスごとの値ではなく、ゲスト全体で共有する状態です。ビヘイビアー間で値が維持されますが、VM を再起動すると失われます。 |
| デリゲート、関数ポインター、生のネイティブポインター | シリアライズの対象外です。 |

## UnityEvents [#unityevents]

Unity の Inspector で追加した永続呼び出し（たとえば `Button.onClick` に登録した呼び出し）は、ビルド時に参照先だけが `WasmRuntimeBehaviour.TriggerScriptEvent*(...)` に付け替わり、シリアライズされた `m_Arguments` と `m_Mode` はそのまま保持されます。仕組みの詳細は [UnityEvent の参照先の付け替え](unity-events-rewiring.md) で確認できます。

## インターフェース [#interface]

シリアライザーが処理対象を識別する目印は、マーカーインターフェース `IWasmSerialized`（`WasmScripting.IWasmSerialized` と `IWasmSerialized` の両方）です。`WasmBehaviour` は、このインターフェースを暗黙的に実装しています。

## データの用途別設定 [#practical-guidance]

| データ | 設定方法 |
| --- | --- |
| Inspector に表示したい値 | 公開フィールドにしてください。Inspector で編集でき、設定値も保持されます。 |
| プレイセッションをまたいで保持したい非公開の補助データ | `[WasmSerialized]` を付けてください。 |
| `Start` や `OnEnable` で作り直すキャッシュや UI の状態 | 公開フィールドなら `[NonWasmSerialized]` を付け、非公開フィールドなら `[WasmSerialized]` を付けずに使ってください。 |
| 独自のデータ型 | クラスに `[WasmSerialized]` を付けてください。各フィールドには、公開範囲と属性に関する通常のルールが適用されます。 |

## 関連ページ [#related]

スクリプト作成の流れの中で属性を設定する箇所は [WASM スクリプトの作成](authoring.md) で、`_deserializeInstance` の呼び出し経路は [ランタイムのライフサイクル](runtime-lifecycle.md) で確認できます。保存前や復元後に状態を変換する必要がある場合は、[イベント](events.md) で説明する `OnBeforeSerialize` と `OnAfterDeserialize` のフックを使います。
