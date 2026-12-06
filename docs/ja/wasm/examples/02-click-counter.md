---
title: "02：クリックカウンター"
description: Unity の永続呼び出しの参照先を付け替えて、UI ボタンを押すたびに TextMeshPro のラベルに表示されるカウントを増やすサンプルです。
tags: [wasm, examples, ui]
source: docs/examples/02_ClickCounter.cs
sourceHash: "878594afcfe8"
---

UI ボタンから WASM スクリプトを呼び出すサンプルです。`UnityEngine.UI.Button.onClick` の永続呼び出しには、`ClickCounter` ビヘイビアーで `public` として宣言し、`[ExternallyVisible]` を付けたメソッドを指定します。CCK がビルド時に参照先を付け替えるため、実行時にボタンを押すと、`TriggerScriptEvent("OnClicked")` の呼び出しを経由して WASM ゲストにクリックが伝わり、更新されたカウントが `TextMeshProUGUI` のラベルに表示されます。

## シーンの設定（ワールドコンテキスト） [#scene-setup-world-context]

ワールド空間に描画する `Canvas` を用意し、その子に操作用の `Button`（`UnityEngine.UI.Button`）と表示用の `TextMeshProUGUI` を配置します。カウントをリセットできるようにする場合は、もう 1 つ `Button` を追加します。

`ClickCounter` コンポーネントを付けたゲームオブジェクトを用意し、表示用のテキストを `Display` フィールドにドラッグします。ボタンの **OnClick ()** リストでは `ClickCounter` コンポーネントを呼び出し先に指定し、`OnClicked` を選びます。リセット用のボタンを追加した場合は、そのボタンのリストで `OnResetClicked` を選びます。最後に、ワールドのルートに `CCKWasmProjectDescriptor` を追加します。

`UnityEngine.UI.Button` は WASM に公開されている Unity API に含まれないため、スクリプトはボタンへの参照を持たず、ボタンからスクリプトへの呼び出しはすべて永続呼び出しで設定します。

## コード [#code]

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

サンプルのソースは `examples/02_ClickCounter.cs` にあります。

## ビルド時の処理 [#what-happens-at-build-time]

ビルド時に CCK は、`Button.onClick` の `PersistentCall` のうち `WasmBehaviour` を対象とするものを調べます。該当する呼び出しでは、`m_Target` の参照先を、同じゲームオブジェクト上で元のコンポーネントを置き換えた `WasmRuntimeBehaviour` に付け替えます。`OnClicked` のように戻り値のないコールバックでは、`m_MethodName` が `TriggerScriptEvent` に変わり、元のメソッド名 `"OnClicked"` は `m_StringArgument` に保存されます。

実行時にボタンを押すと、`WasmRuntimeBehaviour.TriggerScriptEvent("OnClicked")` がゲストのエクスポート `scripting_call_trigger_script_event` にメソッド名を渡し、生成されたディスパッチャーが該当するビヘイビアーの `OnClicked` を探して呼び出します。ディスパッチャーが公開するのは `[ExternallyVisible]` を付けたメソッドに限られるため、UnityEvent の呼び出し先に指定するメソッドにはすべてこの属性が必要です。

型付き引数を渡す際に 2 つの呼び出しを組み合わせる仕組みも含め、処理の詳細は [UnityEvent の参照先の付け替え](../unity-events-rewiring.md)で確認できます。

## 引数の型ごとの設定例 [#typed-argument-examples]

| メソッド | 参照先の付け替え |
| --- | --- |
| `AddAmount(int)` | Inspector で固定の整数値を引数に指定してください。ビルドプロセッサーは `set__InternalEventIntArg(42)` と `TriggerScriptEventInt("AddAmount")` の２つの呼び出しを挿入します。 |
| `SetLabel(string)` | 同じ仕組みで、`set__InternalEventStringArg` と `TriggerScriptEventString` が挿入されます。 |

引数のあるメソッドについて参照先を付け替えられるのは、引数が 1 つの場合に限ります。対応するシグネチャの規則は[イベント](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings)に記載しています。

## 権限モデル [#permission-model]

Unity が入力を処理して `Button.onClick` が発火すると、永続呼び出しが `WasmRuntimeBehaviour` とゲストのエクスポートを経由してスクリプトのメソッドに届きます。`TextMeshProUGUI.text` に書き込むには、ラベルがスクリプトの属するコンテンツ内（スコープ `Self`）にある必要があり、同じワールド内のラベルはこの条件を満たします。

## 応用例 [#things-to-try]

`TextMeshProUGUI` をもう 1 つ用意し、`Update` で `Time.time` の差分を求めれば、最後にボタンを押してからの経過時間も表示できます。引数が浮動小数点数 1 つなら参照先の付け替えに対応するため、スライダーの `onValueChanged(float)` には、`public` として宣言し、`[ExternallyVisible]` を付けた `void SetStep(float)` も指定できます。[05：ファイルストレージに保存するメモ帳](05-file-storage-notepad.md)と組み合わせると、セッションをまたいでカウントを保持できます。

スクリプトのメソッドに渡せる引数の型は、[イベント](../events.md)に一覧があります。
