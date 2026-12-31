---
title: "02：クリックカウンター"
description: UI ボタンの On Click リストでスクリプトを指定し、押すたびに TextMeshPro のラベルに表示されるカウントを増やすサンプルです。
tags: [wasm, examples, ui]
source: docs/examples/02_ClickCounter.cs
sourceHash: "c3506eb6581b"
---

ワールド空間に配置したボタンを押すたびにカウントを増やし、TextMeshPro のラベルに合計を表示するサンプルです。UI ボタンやその他の UnityEvent からスクリプトのメソッドを呼び出す方法を示します。ボタンの On Click リストでメソッドを選択します。メソッドは `public` として宣言し、`[ExternallyVisible]` を付ける必要があります。ワールド向けのサンプルですが、プロップでも動作します。

## シーンの設定 [#scene-setup]

1. ワールドに `Canvas` を作成し、描画モードを World Space に設定します。
2. 子に `Button`（`UnityEngine.UI.Button`）と表示用の `TextMeshProUGUI` を追加します。必要に応じてリセット用の `Button` も追加します。
3. ゲームオブジェクトを作成して `ClickCounter` コンポーネントを追加し、ラベルを `Display` にドラッグします。
4. ボタンの On Click () リストに項目を追加し、`ClickCounter` が付いたゲームオブジェクトをドラッグして `ClickCounter > OnClicked` を選択します。リセット用のボタンでも同様に `OnResetClicked` を選択します。

スクリプトはボタンへの参照を保持しません。`UnityEngine.UI.Button` はスクリプトから利用できないため、コードからリスナーを追加することはできません。呼び出し先は Inspector で設定します。

## コード [#code]

このスクリプトはワールドとプロップで動作します。

```csharp
using TMPro;
using UnityEngine;
using WasmScripting;

public partial class ClickCounter : WasmBehaviour
{
    public TextMeshProUGUI display;

    [WasmSerialized] private int count;

    void Start()
    {
        Refresh();
    }

    [ExternallyVisible]
    public void OnClicked()
    {
        count++;
        Refresh();
    }

    [ExternallyVisible]
    public void OnResetClicked()
    {
        count = 0;
        Refresh();
    }

    [ExternallyVisible]
    public void AddAmount(int amount)
    {
        count += amount;
        Refresh();
    }

    [ExternallyVisible]
    public void SetLabel(string label)
    {
        if (display != null) display.text = $"{label}: {count}";
    }

    private void Refresh()
    {
        if (display != null) display.text = $"Clicks: {count}";
    }
}
```

[/assets/examples/02_ClickCounter.cs](/assets/examples/02_ClickCounter.cs) からもダウンロードできます。

## クリックによるメソッドの呼び出し [#how-the-click-reaches-your-method]

ビルド時に CCK は、スクリプトを参照している UnityEvent の各項目の参照先を付け替え、ゲームがメソッドを名前で呼び出せるようにします。処理した項目ごとに、Unity の Console に `[RewireUnityEvents]` のログが 1 行出力されます。ゲーム内では、クリックによってほかのイベントと同様にメソッドが実行されます。

呼び出しには 2 つの条件があります。メソッドは `public` でなければ Unity のドロップダウンに表示されません。また、`[ExternallyVisible]` が必要です。CCK がイベントから呼び出せるようにするのはこの属性を付けたメソッドだけで、属性がないメソッドを設定したボタンを押しても何も起きません。

| メソッド | 設定方法 |
| --- | --- |
| `OnClicked()`、`OnResetClicked()` | 引数なし。On Click () リストでメソッドを選択します。 |
| `AddAmount(int)` | メソッドを選択し、項目に数値（固定の引数）を入力します。例として `5` を指定できます。 |
| `SetLabel(string)` | 同様に、固定の文字列を引数に指定します。 |

メソッドには引数を付けないか、`int`、`float`、`string`、`bool`、`UnityEngine.Object` のいずれかの型の引数を 1 つ付けられます。項目に入力した固定値のほか、イベント自体から引数を渡すこともできます。たとえば `Slider` の On Value Changed から渡される `float` や、入力フィールドから渡される `string` が使えます。詳しい規則は[イベント](../events.md#calling-your-methods-from-unity-events)で確認できます。

## 動作するコンテンツ [#where-it-works]

ワールドではラベルがワールドのシーン内にあるため、スクリプトから書き込めます。プロップでも、ラベルがそのプロップ内にあれば同様に動作します。ほかのコンテンツに属するラベルの `text` に書き込むと、対象がスクリプトの属するコンテンツではないことを示す例外が発生します。現在のゲームビルドでは、アバターでラベルに書き込むと例外が発生します（[アバターコンテキストのサンプル](avatar/index.md)）。

カウントはクライアントごとに保持されるため、各プレイヤーのカウントは独立しており、クリックしてもほかのプレイヤーの表示には反映されません。[06：ネットワーク同期カウンター](06-networked-counter.md)ではカウントを共有します。

## 動作確認 [#test-it]

CCK のビルダーで Build & Test を実行します。ゲーム内でレーザーやマウスを使ってボタンを押し、ラベルのカウントが増えることを確認してからリセットボタンを押します。クリックしても何も起きない場合は、On Click () の項目が引き続き `ClickCounter` を参照しているか、メソッドに `[ExternallyVisible]` が付いているか確認し、[ゲームログ](/logs/)を開き、例外が出ていないか調べます。

## 応用例 [#things-to-try]

`TextMeshProUGUI` をもう 1 つ追加し、`Update` で `Time.time` から最後のクリック以降の経過時間を計算して表示します。`Slider` の On Value Changed (Single) に、新たに `public` として宣言し、`[ExternallyVisible]` を付けた `void SetStep(float)` を割り当て、動的な引数を受け取る項目を選択すると、スライダーの値が渡されます。セッション間でカウントを保持するには、[05：ファイルストレージに保存するメモ帳](05-file-storage-notepad.md)と組み合わせます。

ビルド時の処理の詳細は [UnityEvent の参照先の付け替え](../unity-events-rewiring.md)で確認できます。
