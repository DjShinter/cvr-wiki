---
title: "02：クリックカウンター"
description: Unity の永続呼び出しの参照先を付け替え、UI ボタンで TextMeshPro のラベルに表示するカウントを増やします。
tags: [wasm, examples, ui]
source: docs/examples/02_ClickCounter.cs
sourceHash: "878594afcfe8"
---

このサンプルでは、UI ボタンから WASM スクリプトを呼び出します。`UnityEngine.UI.Button.onClick` の永続呼び出しは、`ClickCounter` ビヘイビアーの `public` かつ `[ExternallyVisible]` なメソッドを参照します。CCK のビルド時に参照先が付け替えられ、クリックが `TriggerScriptEvent("OnClicked")` として WASM ゲストに届きます。カウントは `TextMeshProUGUI` のラベルに表示されます。

## シーンの設定（ワールドコンテキスト）

ワールド空間に描画する `Canvas` を作り、子に `Button`（`UnityEngine.UI.Button`）と表示用の `TextMeshProUGUI` を追加してください。リセット用の `Button` は必要に応じて追加してください。

`ClickCounter` コンポーネントを付けたゲームオブジェクトを追加し、表示用のテキストを `Display` にドラッグしてください。ボタンの **OnClick ()** リストで `ClickCounter` コンポーネントを指定して `OnClicked` を選び、リセットボタンのリストでは `OnResetClicked` を選んでください。コンテンツ（ワールド）のルートに `CCKWasmProjectDescriptor` を追加してください。

スクリプト自体はボタンへの参照を持ちません。`UnityEngine.UI.Button` は WASM にバインドされていないため、ボタンからスクリプトへの接続はすべて永続呼び出しで行います。

## コード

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

ソースファイルは `examples/02_ClickCounter.cs` です。

## ビルド時の処理

`Button.onClick` にある `PersistentCall` のうち、`WasmBehaviour` を対象とするものは、`m_Target` が同じゲームオブジェクト上の代替コンポーネント `WasmRuntimeBehaviour` を指すように変更されます。`OnClicked` のように戻り値のないコールバックでは、`m_MethodName` が `TriggerScriptEvent` に置き換わり、元のメソッド名 `"OnClicked"` が `m_StringArgument` に保存されます。

実行時にボタンをクリックすると、`WasmRuntimeBehaviour.TriggerScriptEvent("OnClicked")` が呼ばれ、メソッド名がゲストのエクスポート `scripting_call_trigger_script_event` に渡ります。生成されたディスパッチャーが、このビヘイビアーから `OnClicked` を探して呼び出します。ディスパッチャーが公開するのは `[ExternallyVisible]` を付けたメソッドだけなので、UnityEvent から呼び出すすべてのメソッドにこの属性を付けてください。

引数を渡す際に呼び出しが２つになる仕組みも含め、詳しくは [Unity イベントの参照先の付け替え](../unity-events-rewiring.md)を参照してください。

## 型付き引数の例

| メソッド | 参照先の付け替え |
| --- | --- |
| `AddAmount(int)` | Inspector で固定の整数値を引数に指定してください。ビルドプロセッサーは `set__InternalEventIntArg(42)` と `TriggerScriptEventInt("AddAmount")` の２つの呼び出しを挿入します。 |
| `SetLabel(string)` | 同じ仕組みで、`set__InternalEventStringArg` と `TriggerScriptEventString` が挿入されます。 |

引数付きメソッドで参照先を付け替えられるのは、引数が１つのものに限られます（規則は[イベント](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings)を参照）。

## 権限モデル

Unity の入力から `Button.onClick` が発火し、永続呼び出し、`WasmRuntimeBehaviour`、ゲストのエクスポートを経由してスクリプトのメソッドに届きます。`TextMeshProUGUI.text` に書き込めるのは、自分のコンテンツ内のラベル（スコープ `Self`）です。同じワールドにあるラベルなら、この条件を満たします。

## 試してみること

`TextMeshProUGUI` をもう１つ追加し、`Update` で `Time.time` の差分を計算すると、最後のクリックからの経過時間を表示できます。浮動小数点値を１つ受け取るメソッドにも参照先を付け替えられるので、スライダーの `onValueChanged(float)` に `public` かつ `[ExternallyVisible]` な `void SetStep(float)` を指定することもできます。セッションをまたいでカウントを保存するには、[05：ファイルストレージを使ったメモ帳](05-file-storage-notepad.md)と組み合わせてください。

スクリプトのメソッドが受け取れる引数の型は、[イベント](../events.md)を参照してください。
