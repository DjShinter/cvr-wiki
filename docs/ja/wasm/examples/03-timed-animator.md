---
title: "03：時間に応じた往復アニメーション"
description: 指定した軸に沿って Transform を往復させ、公開メソッドで実行中の動きを制御するサンプルです。
tags: [wasm, examples, animation]
source: docs/examples/03_TimedAnimator.cs
sourceHash: "e03f6d5cd6b1"
---

開始位置を中心に正弦波に従って `Transform` を往復させるスクリプトです。つかめるオブジェクトを浮かせたり、足場を上下に揺らしたりするような、待機中の繰り返しの動きに使えます。振幅、周波数、移動軸は Inspector のフィールドで設定します。`Play`、`Stop`、`SetAmplitude`、`SetFrequency` は `[ExternallyVisible]` を付けたメソッドで、UI ボタンや `CVR Interactable`、ほかのスクリプトから呼び出せます。ワールドとプロップの両方で動作します。

## シーンの設定 [#scene-setup]

1. ワールドまたはプロップ内のゲームオブジェクトに `TimedAnimator` コンポーネントを追加します。
2. そのゲームオブジェクトを動かす場合は `Target` を空欄にし、別のオブジェクトを動かす場合は同じワールドまたはプロップ内の Transform をドラッグします。
3. `Axis`、`Amplitude`（メートル）、`Frequency Hz` を設定し、ボタンで動作を開始する場合は `Auto Start` のチェックを外します。
4. 必要に応じて、[02：クリックカウンター](02-click-counter.md)と同様にボタンの On Click () リストに `Play` と `Stop` を割り当てます。

## コード [#code]

このスクリプトはワールドとプロップで動作します。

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

[/assets/examples/03_TimedAnimator.cs](/assets/examples/03_TimedAnimator.cs) からもダウンロードできます。

`cachedAxis` フィールドに正規化した軸を保持することで、毎フレーム正規化する必要がなくなります。`axis` は公開フィールドなので Inspector で調整できますが、変更が反映されるのは次の `Play()` からです。

## `originLocalPosition` による開始位置の保持 [#why-store-originlocalposition]

開始位置を記録しない場合、Unity エディターでオブジェクトを配置した位置ではなく、ローカル座標の `(0,0,0)` を中心に往復します。`Start` で開始位置を記録すれば、配置した位置を中心に動かせます。`[WasmSerialized]` はフィールドのビルド時の値が保存されることを示すだけなので、読み込むたびにスクリプトは初期状態から実行を開始します（規則は[シリアライズ](../serialization.md)を参照）。

## 動作するコンテンツ [#where-it-works]

Transform はどのオブジェクトからでも読み取れますが、`localPosition` に書き込めるのはスクリプトが属するコンテンツ内のオブジェクトに限ります。ワールドスクリプトならワールドのシーン内、プロップスクリプトならそのプロップの配下にあるオブジェクトです。ほかのプレイヤーのプロップやアバターなど、別のコンテンツの Transform を `Target` にドラッグすると、最初に書き込む時点で対象がスクリプトの属するコンテンツではないことを示す例外が発生し、ゲームログにエラーが出ます。`Mathf.Sin` とベクトル演算はスクリプト内で処理されるため、どのコンテンツでも動作し、`Time.time` はワールドとプロップで動作します。現在のゲームビルドでは、アバターで `Time.time` や Transform の呼び出しを行うと例外が発生します（[アバターコンテキストのサンプル](avatar/index.md)）。

各クライアントがそれぞれスクリプトを実行するため、動きはプレイヤー間で同期されません。各クライアントがコンテンツを読み込んだ時点から往復運動が始まるので、プレイヤーによってオブジェクトの位置が異なることがあります。ワールドでは通常これで問題ありませんが、動きを揃える必要がある場合は、[ネットワーク通信](../networking.md)で送信した共有値を基に位相を決めます。

## 動作確認 [#test-it]

CCK のビルダーで Build & Test を実行し、オブジェクトが動くことを確認します。ボタンを割り当てた場合は、Stop を押して開始位置に戻し、Play を押して動作を再開します。

## 応用例 [#things-to-try]

`axis` を `new Vector3(1f, 0f, 1f)` に設定すると斜めに移動します。また、`target.localPosition` への書き込みを `target.localRotation = Quaternion.Euler(0f, offset * 90f, 0f)` に置き換えると回転させられます。`frequencyHz` に `[Range(0.1f, 5f)]` を付けると Inspector にスライダーが表示されます（エディターにのみ影響します。`[Header]` と `[Tooltip]` も使えますが、現在の CCK モジュールでは `[Min]` と `[TextArea]` を使うとビルドに失敗します）。UI のスライダーに `SetAmplitude(float)` を割り当てると、実行中に振幅を調整できます。
