---
title: "01：Hello World"
description: "Start でログを出し、Update でフレームを数え、OnDestroy でもう一度ログを出す最小限の WASM スクリプトです。"
tags: [wasm, examples]
source: docs/examples/01_HelloWorld.cs
sourceHash: "09fe27c5dbea"
---

本格的なスクリプトを書く前に、まずこれをビルドしてツールチェーンが動くことを確かめてください。`WasmBehaviour` を継承し、`Debug.Log` でログを出して `Time.time` を読み取り、プライベートな `int` フィールドを１つシリアライズします。いずれの処理もワールドやプロップのスクリプトから使えます。

## シーンの設定

コンテンツのルート内にゲームオブジェクトを１つ用意し、ルートに `CCKWasmProjectDescriptor` を追加してください。ゲームオブジェクトに `HelloWorld` スクリプトを追加するか、ディスクリプターの `includedScripts` に登録してください。

## コード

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

ソースファイルは `examples/01_HelloWorld.cs` です。

## 確認すること

コンテンツが読み込まれると、コンソールに `HelloWorld: script started.` と表示され、その後は `logEveryNFrames` フレームごとにログが出ます。既定値は 60 で、60 fps なら約１秒に１回です。定期的なログ出力を止めるには、値を `0` 以下にしてください。別の場所にテレポートしたり、ワールドがアンロードされたりしてインスタンスが破棄されると、`HelloWorld: script stopped.` と表示されます。

## コードの解説

`public int logEveryNFrames = 60;` はパブリックフィールドなので、既定でシリアライズされ、Unity の Inspector で編集できます。

`[WasmSerialized] private int frames;` はプライベートフィールドなので、この属性を付けることでシリアライズされます。ビルド時の値がモジュールに書き込まれ、コンテンツを再読み込みするとその値から数え直します。

`Debug.Log` はゲーム内の手書きのバインディング（`DebugLinks`）で、CVR のゲームログに書き込みます。`Time.time` はバインドされている読み取り専用プロパティで、シーンの読み込みからの経過秒数を返します。

## 権限モデル

`Debug.Log` はアクセスチェックを行いません。`Time.time` のアクセスチェックはどのオーナーと対象でも通過するため、`HelloWorld` はワールドとプロップの両方で動きます。アバターのスクリプトが現在どこまで対応しているかは、[アバターコンテキスト](avatar/index.md)を参照してください。

## 試してみること

スクリプトが動いたら、Inspector で `logEveryNFrames` を変更し、再ビルドで反映されることを確かめてください。`void OnEnable() => Debug.Log("Enabled");` と `void OnDisable() => Debug.Log("Disabled");` を追加すると、有効化と無効化のタイミングを確認できます。`logEveryNFrames` に `[NonWasmSerialized]` を付けると、Inspector で編集した値が実行時に反映されなくなります。

追加できるほかの Unity イベントは[イベント](../events.md)、属性の規則は[シリアライズ](../serialization.md)を参照してください。
