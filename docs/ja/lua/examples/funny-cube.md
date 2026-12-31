---
title: "回転して移動するキューブ"
description: "ランダムに選んだ軸でキューブを回転させ、10 秒ごとに近くのランダムな位置へ移動させるプロップスクリプト。"
tags: [lua, example]
sourceHash: "c2ffbb3623db"
---

ランダムな軸で回転し、10 秒ごとに初期位置の近くにあるランダムな地点へ瞬間移動するとともに、次の回転軸を選ぶプロップです。スクリプティングチームが最初に試したテストケースで、多くのスクリプトの基本となる流れを確認できます。`Start` で初期化し、`Update` でスクリプトが付いたオブジェクトの Transform を毎フレーム少しずつ変化させます。

## セットアップ [#setup]

1. キューブを作成して `CVR Spawnable` を追加し、キューブをプロップのルートにします。
2. 同じキューブに `CVR Lua ClientBehaviour` を追加します。Run only for Prop's Spawner はオンのままにします。
3. 以下のコードで CVR Lua Script を作成し、名前を `funnycube.lua` にして、Script Asset フィールドにドラッグします。
4. キューブをプロップとしてアップロードします。

## コード [#code]

```lua
-- First use case from the scripting team's notes: a cube that spins on a random
-- axis and jumps to a random spot near its start every 10 seconds.
UnityEngine = require("UnityEngine")

local Time = UnityEngine.Time
local UnityRandom = UnityEngine.Random

local SPIN_DEGREES_PER_SECOND = 90
local AXES = {
    UnityEngine.Vector3(1, 0, 0), UnityEngine.Vector3(0, 1, 0), UnityEngine.Vector3(0, 0, 1),
    UnityEngine.Vector3(-1, 0, 0), UnityEngine.Vector3(0, -1, 0), UnityEngine.Vector3(0, 0, -1),
}

local originalPosition = nil
local rotationAxis = nil
local nextChange = 0.0

function Start()
    math.randomseed(math.floor(Time.realtimeSinceStartup))
    -- Reading a position gives a copy, so this keeps the starting point.
    originalPosition = transform.position
    print("Funny Cube started")
end

function Update()
    if Time.realtimeSinceStartup > nextChange then
        rotationAxis = AXES[math.random(1, #AXES)]
        transform.position = originalPosition + UnityRandom.insideUnitSphere
        nextChange = Time.realtimeSinceStartup + 10.0
    end
    -- Scale by deltaTime so the cube spins at the same speed at any frame rate.
    transform.Rotate(rotationAxis * (SPIN_DEGREES_PER_SECOND * Time.deltaTime))
end
```

## 動作の仕組み [#how-it-works]

コンポーネントをプロップのルートに配置しているため、`transform` はプロップ全体を表します。スクリプトが属するコンテンツ内なので、位置や回転を変更できます。コンポーネントを子オブジェクトに配置した場合は、その子だけが動きます。

`transform.position` は値としてコピーを返すため、キューブが移動しても `originalPosition` には初期位置が保持されます。ベクトルは `+` と `*` に対応しています。移動先は初期位置に半径 1 m の球内でランダムに選んだ変位を加えた位置になり、各フレームの回転量は回転軸にそのフレームに相当する角度を掛けて求めます。

`local` で宣言するのは、ゲームが検索する必要のあるイベント関数と `UnityEngine` 以外のすべての変数です。これにより、ほかのスクリプトからキューブの状態を読み取ったり変更したりできなくなります。

以前のサンプルでは、同期を強制するために`ForceUpdate()` をプロップの `CVRSpawnable` に対して毎フレーム呼び出していました。現在のゲームビルドではこの呼び出しは何もせず、古いスクリプトを引き続き読み込めるように残されているだけなので、省略しています。

## テスト [#test-it]

プロップをスポーンします。キューブが回転を始め、10 秒ごとに瞬間移動します。メインメニューの Lua コンソールでは、`print: Funny Cube started` が `funnycube` の出力として表示されます。

Run only for Prop's Spawner がオンなので、スクリプトを実行するのはスポーンしたプレイヤーのクライアントだけですが、全員にキューブの動きが見えます。そのクライアントがプロップのルートを移動させ、プロップの位置同期によって回転と瞬間移動がほかのプレイヤーにも伝わります。フレンドにプロップを見てもらって確認します。このようなスクリプトではトグルをオンのまま使用します。オフにすると、全プレイヤーのクライアントが同じ同期対象のプロップをそれぞれランダムに動かし、互いの変更を繰り返し上書きしてしまいます。
