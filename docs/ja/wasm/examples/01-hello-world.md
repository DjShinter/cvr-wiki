---
title: "01：Hello World"
description: "Start と OnDestroy でログを出力し、その間のフレーム数を Update で数える最小限の WASM スクリプトです。"
tags: [wasm, examples]
source: docs/examples/01_HelloWorld.cs
sourceHash: "09fe27c5dbea"
---

WASM スクリプトを書き始める前に、このサンプルをビルドしてツールチェーンの動作を確認します。`WasmBehaviour` を継承したスクリプトで、`Debug.Log` によるログ出力、`Time.time` の読み取り、非公開の `int` フィールド 1 つのシリアライズを試せます。いずれもワールドスクリプトとプロップスクリプトの両方に許可されている処理です。

## シーンの設定 [#scene-setup]

コンテンツのルート内にゲームオブジェクトを 1 つ作り、ルートに `CCKWasmProjectDescriptor` を追加します。`HelloWorld` スクリプトは、作成したゲームオブジェクトに追加するか、ディスクリプターの `includedScripts` に登録します。

## コード [#code]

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

サンプルのソースは `examples/01_HelloWorld.cs` にあります。

## ログ出力の確認 [#what-to-look-for]

コンテンツの読み込みが完了すると、コンソールに `HelloWorld: script started.` と表示され、以降は `logEveryNFrames` で指定したフレーム数ごとにログが出力されます。既定値の 60 なら、60 fps での出力間隔は約 1 秒です。定期出力を止めるには、値を `0` 以下に設定します。別の場所へのテレポートやワールドのアンロードなどでインスタンスが破棄されると、`HelloWorld: script stopped.` と表示されます。

## コードの解説 [#walkthrough]

`public int logEveryNFrames = 60;` は公開フィールドの宣言です。Unity の Inspector で値を編集でき、既定でシリアライズの対象になります。

`[WasmSerialized] private int frames;` のように非公開フィールドをシリアライズするには、ここで使っている属性が必要です。ビルド時の値はモジュールに書き込まれるため、コンテンツを再読み込みすると、その値からフレームを数え直します。

`Debug.Log` はゲーム側で手書きのバインディング（`DebugLinks`）として実装されており、CVR のゲームログに書き込みます。`Time.time` はバインド済みの読み取り専用プロパティで、シーンを読み込んでからの経過時間を秒単位で返します。

## 権限モデル [#permission-model]

`Debug.Log` にはアクセスチェックがなく、`Time.time` のアクセスチェックもオーナーや対象を問わず通過するため、`HelloWorld` はワールドとプロップの両方で動作します。アバタースクリプトの現時点での対応状況は、[アバターコンテキストのサンプル](avatar/index.md)で確認できます。

## 応用例 [#things-to-try]

スクリプトの動作を確認できたら、Inspector で `logEveryNFrames` の値を変えて再ビルドし、変更が反映されることを確認します。有効化と無効化のタイミングは、`void OnEnable() => Debug.Log("Enabled");` と `void OnDisable() => Debug.Log("Disabled");` を追加するとログで確認できます。また、`logEveryNFrames` に `[NonWasmSerialized]` を付けると、Inspector で値を変えても実行時には反映されなくなります。

追加できる Unity イベントは[イベント](../events.md)に、シリアライズを制御する属性の規則は[シリアライズ](../serialization.md)にまとめています。
