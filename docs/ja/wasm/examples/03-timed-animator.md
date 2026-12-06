---
title: "03：時間に応じた往復アニメーション"
description: 指定した軸に沿って Transform を往復させ、公開メソッドで実行中の動きを制御するサンプルです。
tags: [wasm, examples, animation]
source: docs/examples/03_TimedAnimator.cs
sourceHash: "3cbe304007e8"
---

つかめるオブジェクトを浮かせたり、足場を上下に揺らしたりするような、繰り返しの動きに使うスクリプトです。開始位置を基準に、正弦波で変位を求めて `Transform` を往復させます。振幅、周波数、移動軸は公開フィールドで指定し、`Play`、`Stop`、`SetAmplitude`、`SetFrequency` は `[ExternallyVisible]` を付けたメソッドなので、UI ボタンやトリガーに割り当てることも、ほかのスクリプトから呼び出すこともできます。位置を書き換えるには、対象がスクリプトの属するコンテンツ内（スコープ `Self`）にある必要があります。

## シーンの設定 [#scene-setup]

ゲームオブジェクト 1 つに `TimedAnimator` スクリプトを、コンテンツのルートに `CCKWasmProjectDescriptor` を追加します。`Target` を空欄にすると、スクリプトを付けたゲームオブジェクトの Transform が使われます。別のオブジェクトを動かす場合は、コンテンツのルートの子にある Transform を指定します。

## コード [#code]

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

`cachedAxis` に正規化した軸をキャッシュしておくと、`axis.normalized` の処理で使う `sqrt` を毎フレーム計算する必要がありません。`axis` は公開フィールドなので Inspector で調整できますが、新しい値が反映されるのは次の `Play()` からです。

サンプルのソースは `examples/03_TimedAnimator.cs` にあります。

## 権限モデル [#permission-model]

| 呼び出し | オーナー | スコープ |
| --- | --- | --- |
| `Transform.localPosition`（読み取り） | 制限なし | `Self` または外部コンテンツ |
| `Transform.localPosition`（書き込み） | 制限なし | `Self` のみ |
| `Time.time` | 制限なし | 制限なし |

`Mathf.Sin` と `Vector3.normalized` はどちらもゲスト側の C# だけで処理でき、ホスト呼び出しは発生しません。別のプロップやプレイヤーなど、スクリプトが属するコンテンツの外にある Transform を `Target` にドラッグして指定した場合は、位置を最初に代入する時点で `WasmAccessDeniedException` が発生します。書き込み先のスコープが `Self` に限られる理由は、[権限とアクセス制御](../permissions.md)で説明しています。

## `originLocalPosition` による開始位置の保持 [#why-store-originlocalposition]

開始位置を記録しない場合、往復運動の中心はローカル座標の `(0,0,0)` になります。最初の `Start` で開始位置を記録しておけば、Unity エディターで配置した位置を中心に動かせます。このフィールドは非公開なので、シリアライズの対象に含めるために `[WasmSerialized]` を付けています。非公開フィールドにこの属性が必要な理由は、[シリアライズ](../serialization.md)で確認できます。

## 応用例 [#things-to-try]

`axis` を `new Vector3(1f, 0f, 1f)` に設定すれば、対象が斜めに往復します。位置を動かす代わりに回転させるには、`target.localPosition` への書き込みを `target.localRotation = Quaternion.Euler(0f, offset * 90f, 0f)` に置き換えます。`frequencyHz` に `[Range(0.1f, 5f)]` を付ければ Inspector にスライダーが表示されますが、この属性はエディター用で、実行時の動作には影響しません。UI のスライダーに `SetAmplitude(float)` を割り当てれば、実行中に振幅を調整できます。
