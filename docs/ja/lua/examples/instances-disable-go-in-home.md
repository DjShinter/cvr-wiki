---
title: "ホームインスタンスでの GameObject の無効化"
description: "InstancesAPI.IsHomeInstance と Bound Objects を使い、ローカルプレイヤーがオフラインのホームインスタンスにいる間、コンテンツ内の GameObject を非表示にする方法。"
tags: [lua, example]
sourceHash: "67106baf3dd7"
---

オフラインのホームインスタンスにいる間、1 つの GameObject を非表示にするスクリプトです。たとえば、自宅にいる間は不要な「自分のワールドに遊びに来て」という看板を隠すのに使えます。Bound Objects から別のオブジェクトを参照し、正しく登録されていることを確認する方法と、`InstancesAPI` からインスタンスの状態を取得する方法が分かります。

アバター、プロップ、ワールドのどれでも使えます。`SetActive` はスクリプトが属するコンテンツ内のオブジェクトに対してのみ機能するので、非表示にするオブジェクトも同じコンテンツ内にある必要があります。

## セットアップ [#setup]

1. コンテンツ内の任意の GameObject に `CVR Lua ClientBehaviour` を追加します。
2. Bound Objects の Add Bound Object を押し、名前に `TargetGameObject` と入力して、非表示にするオブジェクトを値のフィールドにドラッグします。
3. 以下のコードで CVR Lua Script を作成し、Script Asset にドラッグします。

## コード [#code]

```lua
-- Start is called before the first frame update
function Start()
    -- Get the bound GameObject
    local targetGameObject = BoundObjects.TargetGameObject
    if not targetGameObject then
        print("Error! Target GameObject not bound.")
        return
    end

    -- Check if the current instance is the home instance
    local isHomeInstance = InstancesAPI.IsHomeInstance

    if isHomeInstance then
        targetGameObject.SetActive(false)
        print("The current instance is the home instance. Disabling the target GameObject.")
    else
        print("The current instance is not the home instance. The target GameObject remains active.")
    end
end
```

## 動作の仕組み [#how-it-works]

エントリーが空の場合やコンテンツ外のオブジェクトを指している場合、`BoundObjects.TargetGameObject` は `nil` になります。このスクリプトは最初に登録状態を確認し、問題があればメッセージを出力します。この確認がないと、`SetActive` の呼び出し先が `nil` だった場合にエラーが発生し、スクリプトが停止します。

`InstancesAPI.IsHomeInstance` が `true` になるのはオフラインのホームインスタンスだけです。これはゲームがサーバーに接続せずに読み込むホームワールドのコピーで、たとえば Settings の General にある Home Instance Privacy が Offline の場合や、ゲームがオンラインインスタンスを作成できない場合に使用されます。それ以外の公開範囲の設定では、ゲームの起動時やホームに戻るときにホームワールドのオンラインインスタンスが作成されます。そこでもほかのインスタンスと同様に `false` になります。このスクリプトは `Start` で一度だけ状態を読み取るため、コンテンツを読み込んだ時点のインスタンスの状態が反映されます。

表示が変わるのはスクリプトを実行するクライアントだけです。ワールドではプレイヤー全員のクライアントで実行し、それぞれのホームインスタンスの状態を確認します。実行対象のトグルがオンになっているアバターやプロップでは、アバターを使用しているプレイヤーまたはプロップをスポーンしたプレイヤーのクライアントだけで実行し、そのプレイヤーの画面でのみオブジェクトが非表示になります。

## テスト [#test-it]

対象オブジェクトを含むワールドをホームに設定するか、そのアバターまたはプロップをホームに持ち込みます。Home Instance Privacy を Offline に設定してホームへ移動すると、オブジェクトが非表示になり、Lua コンソールに「Disabling」のメッセージが出力されます。ほかの公開範囲に設定してホームに戻った際に作られるインスタンスも含め、オンラインインスタンスではオブジェクトが表示されたままで、コンソールにはもう一方のメッセージが出力されます。「Target GameObject not bound」と出た場合は、Bound Objects のエントリーとスクリプトログを確認して原因を調べます。
