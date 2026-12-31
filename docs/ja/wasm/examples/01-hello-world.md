---
title: "01：Hello World"
description: "Start でログを出力し、Update でフレーム数を数え、OnDestroy で再びログを出力する最小限の WASM スクリプトです。"
tags: [wasm, examples]
source: docs/examples/01_HelloWorld.cs
sourceHash: "5f97828dfec4"
---

本格的にスクリプトを書き始める前に、このサンプルをビルドして開発環境が動作することを確認します。開始時にゲームログに 1 行、以降は 60 フレームごとに 1 行、破棄時に最後の 1 行を出力します。ワールドとプロップの両方で動作します。

## シーンの設定 [#scene-setup]

1. ワールドまたはプロップに空のゲームオブジェクトを作成します。プロップの場合は、`CVR Spawnable` が付いたオブジェクトの配下に配置します。
2. 作成したオブジェクトに `HelloWorld` コンポーネントを追加します。
3. `Log Every N Frames` は `60` のままにするか、任意の値に変更します。

## コード [#code]

このスクリプトはワールドとプロップで動作します。

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    public int logEveryNFrames = 60;

    [WasmSerialized] private int frames;

    void Start()
    {
        Debug.Log("HelloWorld: script started.");
    }

    void Update()
    {
        if (logEveryNFrames <= 0) return;
        frames++;
        if (frames % logEveryNFrames == 0)
        {
            Debug.Log($"HelloWorld: frame {frames}, t={Time.time:F2}s");
        }
    }

    void OnDestroy()
    {
        Debug.Log("HelloWorld: script stopped.");
    }
}
```

[/assets/examples/01_HelloWorld.cs](/assets/examples/01_HelloWorld.cs) からもダウンロードできます。

## ログ出力の確認 [#what-you-should-see]

コンテンツが読み込まれると、ゲームログに `HelloWorld: script started.` が出力され、以降は `logEveryNFrames` フレームごとに 1 行ずつ出力されます。既定値の場合、60 fps なら約 1 秒に 1 回です。定期出力を止めるには、フィールドの値を `0` 以下に設定します。ワールドのアンロード時やプロップを削除したときなど、オブジェクトが破棄されると `HelloWorld: script stopped.` が出力されます。

## 動作確認 [#test-it]

ワールドの場合は、CCK のビルダーで Build & Test を実行すると、ローカルクライアントの ChilloutVR にワールドが読み込まれます。現在のゲームビルドでは Build & Test でプロップをスポーンできません（ChilloutVR に「Loading local test prop」と表示されたまま何も現れません）。プロップで試す場合は、アップロードしてからスポーンします。[ゲームログ](/logs/) の手順に従ってログを開き、`HelloWorld` を検索します。WASM のログ行には固有のタグが付かないため、メッセージの先頭にスクリプト名を付けています。

ログが出力されない場合は、ゲームのスクリプティング対応ブランチ（public-scripting または public-nightly）を使用しているか確認し、コンテンツを読み込んだ時刻付近のログに例外が出ていないか調べます。

## コードの解説 [#walkthrough]

`public int logEveryNFrames = 60;` は公開フィールドです。Inspector で設定した値はビルド時に保存され、その値でスクリプトが実行を開始します。

`[WasmSerialized] private int frames;` は非公開フィールドなので、この属性によってシリアライズの対象になります。コンテンツを読み込むたびにビルド時の値から開始し、セッション間で値は保持されません。

`Debug.Log` はゲームログに書き込みます。`Time.time` は Unity の `Time.time` で、ゲームの起動からの経過秒数を表します。コンテンツの読み込み時点ではゼロになりません。

## 動作するコンテンツ [#where-it-works]

ワールドとプロップでは、スクリプトを変更せずに実行できます。アバターでは `Debug.Log` は動作しますが、現在のゲームビルドでは `Time.time` で例外が発生するため、定期出力に失敗します。理由は[アバターコンテキストのサンプル](avatar/index.md)で説明しています。

## 応用例 [#things-to-try]

Inspector で `logEveryNFrames` を変更して再ビルドし、新しい値が使われることを確認します。`void OnEnable() => Debug.Log("Enabled");` と `void OnDisable() => Debug.Log("Disabled");` を追加し、ゲームオブジェクトの有効化と無効化を切り替えると、実行のタイミングを確認できます。`logEveryNFrames` に `[NonWasmSerialized]` を付けると、Inspector の値は保存されなくなり、コードの既定値が使われます。

追加できる Unity イベントは[イベント](../events.md)、属性の規則は[シリアライズ](../serialization.md)で確認できます。
