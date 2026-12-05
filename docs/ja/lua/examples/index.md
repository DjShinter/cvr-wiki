---
title: "Lua スクリプトのサンプル"
description: "ChilloutVR で使える Lua スクリプトのサンプル集です。"
tags: [lua, example]
sourceHash: "b6f1a29fc7b7"
---

各サンプルは、そのまま `CVRLuaClientBehaviour` に設定できるスクリプトです。スクリプトごとに想定するコンテンツ種別（プロップ、アバター、ワールド）があるので、別の用途で使う前に各ページの説明を確認してください。

| サンプル | 動作 |
|---------|--------------|
| [回転して移動するキューブ](/lua/examples/funny-cube/) | プロップをランダムな軸のまわりに回転させ、位置を変えます。 |
| [ホームで GameObject を無効にする](/lua/examples/instances-disable-go-in-home/) | 自分のホームインスタンスで GameObject を無効にします。 |
| [水中からのテレポート](/lua/examples/player-teleport-away-from-water/) | 全身が水に浸かるとテレポートします。 |
| [両手のサムズアップでジャンプ](/lua/examples/player-thumbs-up-launch/) | 両手の親指を立てると、プレイヤーが上に飛びます。 |
| [視点からのレイキャスト](/lua/examples/viewpoint-raycast/) | プレイヤーの視点からレイを飛ばします。 |
| [プレイヤーのプロフィール画像とアバター画像](/lua/examples/player-profile-picture/) | プロフィール画像とアバター画像を表示します。 |
| [データの永続化](/lua/examples/persistence/) | ユーザーの PC にデータを保存し、読み込みます。 |
| [実行時のメッシュ生成（波打つキューブ）](/lua/examples/runtime-mesh-gen/) | ワールドでメッシュを作り、動かします。 |
| [スクリプトにカスタムイベントを送る](/lua/examples/sending-events-to-a-script/) | 別のスクリプトの関数を呼び出します。 |
