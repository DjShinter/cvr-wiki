---
title: シリアライズ
description: "WasmBehaviour のどのフィールドが Inspector の設定値を実行時のスクリプトに引き継ぐかと、属性で対象に含めたり除外したりする方法を説明します。"
tags: [wasm, serialization]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
sourceHash: "325d825ffc60"
---

Unity の Inspector で `WasmBehaviour` に設定した値は、シリアライズを通じてスクリプトに渡ります。ビルド時に初期値をシリアライズして保存し、ビヘイビアーをインスタンス化するときに WASM ゲスト内でデシリアライズします。対応する型の公開フィールドは、既定で対象になります。非公開フィールドや独自クラスを対象に含めるには `[WasmSerialized]` を、公開フィールドを除外するには `[NonWasmSerialized]` を付けてください。

## 既定の動作

属性を付けていないフィールドをシリアライズするには、2 つの条件を満たす必要があります。まず、`WasmBehaviour` の派生クラスにある公開インスタンスフィールドであることが必要です。入れ子になっている場合は、そこに至るまでのクラスもすべてシリアライズ対象でなければなりません。さらに、フィールドの型が次の表にある型のいずれかである必要があります。表の内容は `WasmSerializedAttribute` のドキュメントコメントに基づきます。

| 分類 | 型 |
| --- | --- |
| C# のプリミティブ型 | `bool`、`byte`、`sbyte`、`short`、`ushort`、`int`、`uint`、`long`、`ulong`、`float`、`double`、`decimal`、`char`、`string` |
| Unity オブジェクト | `UnityEngine.Object` の派生クラス（`GameObject`、`Component`、`ScriptableObject`、アセットなど） |
| コンテナー | `T[]`、`IList<T>`、`IDictionary<K,V>`（`T`、`K`、`V` 自体もシリアライズできること） |

Unity の構造体（`Vector3`、`Quaternion`、`Color`、`Bounds` など）は、WASM にバインドされていれば、Unity の型としてシリアライズできます。標準的な構造体はバインド済みです。

## 属性

どちらも `WasmScripting` 名前空間にあり、完全修飾名は `WasmScripting.WasmSerializedAttribute` と `WasmScripting.NonWasmSerializedAttribute` です。

```csharp
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Class)]
public class WasmSerializedAttribute : Attribute {}   // include

[AttributeUsage(AttributeTargets.Field)]
public class NonWasmSerializedAttribute : Attribute {} // exclude
```

### フィールドに付ける `[WasmSerialized]`

フィールドに付けると、そのフィールドが非公開でもシリアライズ対象になります。

```csharp
public partial class LapState : WasmBehaviour
{
    [WasmSerialized] private int bestLapMs = int.MaxValue;
}
```

### クラスに付ける `[WasmSerialized]`

Unity の型以外の独自クラスでフィールドをシリアライズするには、クラス自体にこの属性を付けてください。属性がなければ、シリアライザーはそのクラスへの参照に行き着いても、参照先のフィールドを処理せずに進みます。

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

### 公開フィールドに付ける `[NonWasmSerialized]`

一時的な UI の状態やデバッグ用の値をシリアライズ対象から外すときに使います。

```csharp
public partial class Hud : WasmBehaviour
{
    public int score;
    [NonWasmSerialized] public float debugAnimatedValue;  // not baked
}
```

## シリアライズが行われるタイミング

1. ビルド時に、`WasmBuildProcessor.BuildScripts` がシーン内の各 `WasmBehaviour` に対して `WasmSerializer.SerializeBehaviour(component, eventContext)` を呼び出します。Inspector の設定値は `WasmSerializedObject`（`references[]` とバイナリデータ）にまとめられ、置き換え先の `WasmRuntimeBehaviour.serializationData` に格納されます。
2. 実行時は、VM のセットアップ中に `AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true)` が各ビヘイビアーに WASM ハンドルを割り当てます。続いて `MarshalSerializedObject(vmData)` がシリアライズ済みのバイナリデータをゲストメモリにコピーしてポインターを返し、`_deserializeInstance(handle, ptr)` がゲストにそのデータから各フィールドの値を復元させます。

シリアライズ済みのデータには `references[]`（Unity オブジェクトへの参照の配列）も含まれます。そのため、GameObject や Component 型のフィールドは、ビルド後も実行時のオブジェクトを参照できます。

## シリアライズで引き継がれないデータ

| 対象 | 理由 |
| --- | --- |
| 対応する型の一覧にない型で、`[WasmSerialized]` が付いていないフィールド | デシリアライズ後は常に null になります。 |
| メソッド内のローカル変数 | メソッドの実行中にだけ存在します。 |
| 静的フィールド | インスタンスごとの値ではなく、ゲスト全体で共有する状態です。ビヘイビアー間で値が維持されますが、VM を再起動すると失われます。 |
| デリゲート、関数ポインター、生のネイティブポインター | シリアライズの対象外です。 |

## UnityEvents

Unity の Inspector で追加した永続呼び出し（たとえば `Button.onClick` に設定したもの）は、ビルド時に `WasmRuntimeBehaviour.TriggerScriptEvent*(...)` を呼び出すように書き換えられます。シリアライズされた `m_Arguments` と `m_Mode` は維持され、呼び出し先だけが変わります。詳しくは [Unity イベントの参照先の付け替え](unity-events-rewiring.md)を参照してください。

## インターフェース

シリアライザーは、マーカーインターフェース `IWasmSerialized`（`WasmScripting.IWasmSerialized` と `IWasmSerialized` の両方）を目印に対象を識別します。`WasmBehaviour` はこれを暗黙的に実装しています。

## データに応じた使い分け

| データ | 設定方法 |
| --- | --- |
| Inspector に表示したい値 | 公開フィールドにしてください。Inspector で編集でき、設定値も保持されます。 |
| プレイセッションをまたいで保持したい非公開の補助データ | `[WasmSerialized]` を付けてください。 |
| `Start` や `OnEnable` で作り直すキャッシュや UI の状態 | 公開フィールドなら `[NonWasmSerialized]` を付け、非公開フィールドなら `[WasmSerialized]` を付けずに使ってください。 |
| 独自のデータ型 | クラスに `[WasmSerialized]` を付けてください。各フィールドには、公開範囲と属性に関する通常のルールが適用されます。 |

## 関連ページ

[WASM スクリプトの作成](authoring.md)では、通常の作業のどこでこれらの属性を使うかを説明しています。[ランタイムのライフサイクル](runtime-lifecycle.md)では、`_deserializeInstance` の呼び出し経路をたどります。保存前や復元後に状態を変換する必要がある場合は、[イベント](events.md)の `OnBeforeSerialize` と `OnAfterDeserialize` を参照してください。
