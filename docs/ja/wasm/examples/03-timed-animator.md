---
title: "03：時間に合わせて動くアニメーター"
description: 設定した軸に沿って Transform を往復させ、実行中にパブリックメソッドで動きを制御します。
tags: [wasm, examples, animation]
source: docs/examples/03_TimedAnimator.cs
sourceHash: "3cbe304007e8"
---

このスクリプトは、`Transform` を開始位置の前後で正弦波に沿って往復させます。拾えるアイテムを浮かせたり、足場を上下に揺らしたりといった、繰り返しの動きに使えます。振幅、周波数、軸はパブリックフィールドです。`Play`、`Stop`、`SetAmplitude`、`SetFrequency` は `[ExternallyVisible]` メソッドで、UI ボタンやトリガーに割り当てたり、ほかのスクリプトから呼び出したりできます。位置を書き換えられるのは、自分のコンテンツ内にある対象（スコープ `Self`）です。

## シーンの設定

１つのゲームオブジェクトに `TimedAnimator` スクリプトを追加し、コンテンツのルートに `CCKWasmProjectDescriptor` を追加してください。`Target` を空欄のままにすると、スクリプトを追加したゲームオブジェクト自身の Transform が対象になります。別の対象を動かすには、コンテンツのルートの子にある Transform を指定してください。

## コード

```csharp
using UnityEngine;
using WasmScripting;

public partial class TimedAnimator : WasmBehaviour
{
    public Transform target;
    public Vector3 axis = Vector3.up;
    public float amplitude = 1.0f;
    public float frequencyHz = 0.5f;
    public bool autoStart = true;

    [WasmSerialized] private Vector3 originLocalPosition;
    [WasmSerialized] private Vector3 cachedAxis;
    [WasmSerialized] private bool running;
    [WasmSerialized] private float startTime;

    void Start()
    {
        if (target == null) target = transform;
        originLocalPosition = target.localPosition;
        cachedAxis = axis.normalized;
        if (autoStart) Play();
    }

    void Update()
    {
        if (!running || target == null) return;
        float t = Time.time - startTime;
        float offset = Mathf.Sin(t * frequencyHz * 2f * Mathf.PI) * amplitude;
        target.localPosition = originLocalPosition + cachedAxis * offset;
    }

    [ExternallyVisible]
    public void Play()
    {
        if (running) return;
        cachedAxis = axis.normalized;
        running = true;
        startTime = Time.time;
    }

    [ExternallyVisible]
    public void Stop()
    {
        running = false;
        if (target != null) target.localPosition = originLocalPosition;
    }

    [ExternallyVisible]
    public void SetAmplitude(float a) => amplitude = Mathf.Max(0f, a);

    [ExternallyVisible]
    public void SetFrequency(float hz) => frequencyHz = Mathf.Max(0.01f, hz);
}
```

`cachedAxis` に正規化済みの軸を保持することで、`axis.normalized` 内の `sqrt` を毎フレーム計算せずに済みます。`axis` はパブリックフィールドなので Inspector で調整できます。変更が反映されるのは、次に `Play()` が呼ばれたときです。

ソースファイルは `examples/03_TimedAnimator.cs` です。

## 権限モデル

| 呼び出し | オーナー | スコープ |
| --- | --- | --- |
| `Transform.localPosition`（読み取り） | 制限なし | `Self` または外部コンテンツ |
| `Transform.localPosition`（書き込み） | 制限なし | `Self` のみ |
| `Time.time` | 制限なし | 制限なし |

`Mathf.Sin` と `Vector3.normalized` はゲスト側の C# だけで処理されるため、ホストを呼び出しません。別のプロップやプレイヤーなど、ほかのコンテンツの Transform を `Target` にドラッグすると、最初の代入で `WasmAccessDeniedException` が発生します。書き込みに `Self` スコープが必要な理由は[権限](../permissions.md)を参照してください。

## `originLocalPosition` を保存する理由

開始位置を保存しないと、エディターで配置した位置から外れ、ローカル座標の `(0,0,0)` を中心に往復します。最初の `Start` で開始位置を記録すれば、配置した位置を中心に動かせます。`[WasmSerialized]` を付けると、このプライベートフィールドがシリアライズされる状態に含まれます（プライベートフィールドにこの属性が必要な理由は[シリアライズ](../serialization.md)を参照）。

## 試してみること

`axis` を `new Vector3(1f, 0f, 1f)` に設定すると斜めに動きます。`target.localPosition` への書き込みを `target.localRotation = Quaternion.Euler(0f, offset * 90f, 0f)` に置き換えると、移動の代わりに回転させられます。`frequencyHz` に `[Range(0.1f, 5f)]` を付けると、Inspector にスライダーが表示されます。この属性が影響するのはエディター上の表示だけです。UI のスライダーに `SetAmplitude(float)` を割り当てると、実行中に動きを調整できます。
