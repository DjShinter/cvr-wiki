---
title: "Lua スクリプトのサンプル"
description: "ChilloutVR Lua のスクリプト全文と、サンプルごとの対象コンテンツ、セットアップ、テスト方法。"
tags: [lua, example]
sourceHash: "6b0aeca5daaf"
---

各サンプルには `CVR Lua ClientBehaviour` で動作するスクリプトの全文と、必要な設定、テスト時の確認事項を掲載しています。アバター、プロップ、ワールドのどれにスクリプトを配置するかによって許可される操作が異なるため（詳しくは [実行コンテキストと権限](/lua/api/context-and-permissions/) を参照）、各サンプルの対象コンテンツが決まっています。別の種類のコンテンツに流用する前に説明を確認します。

| サンプル | コンテンツ | 動作 |
|---------|---------|--------------|
| [回転して移動するキューブ](/lua/examples/funny-cube/) | プロップ | プロップをランダムな軸で回転させ、移動させます。 |
| [ホームで GameObject を無効にする](/lua/examples/instances-disable-go-in-home/) | すべて | ホームインスタンスにいる間、オブジェクトを非表示にします。 |
| [水中からのテレポート](/lua/examples/player-teleport-away-from-water/) | ワールド | 全身が水中に入るとプレイヤーをテレポートさせます。 |
| [両手のサムズアップでジャンプ](/lua/examples/player-thumbs-up-launch/) | ワールド | 両手の親指を立てるとプレイヤーを上方に飛ばします。 |
| [視点からのレイキャスト](/lua/examples/viewpoint-raycast/) | アバター | アバターを使用しているプレイヤーの視点からレイを飛ばします。 |
| [プレイヤーのプロフィール画像とアバター画像](/lua/examples/player-profile-picture/) | すべて | プレイヤー自身のプロフィール画像とアバター画像を 2 枚の平面に表示します。 |
| [データの永続化](/lua/examples/persistence/) | ワールド | プレイヤーの PC に設定や進行状況を保存し、読み込みます。 |
| [実行時のメッシュ生成（波打つキューブ）](/lua/examples/runtime-mesh-gen/) | ワールド | コードでメッシュを生成し、アニメーションさせます。 |
| [スクリプトにカスタムイベントを送る](/lua/examples/sending-events-to-a-script/) | すべて | 別のスクリプトの関数を呼び出します。 |

いずれのサンプルも、CCK でコンテンツをアップロードし、public-scripting または public-nightly ブランチのゲーム内で読み込んでテストします。スクリプトの `print` の出力やエラーは、メインメニューの Lua コンソールと `Player.log` に表示されます。エラーによって停止したスクリプトは、プロップをスポーンし直すか、アバターを再読み込みするか、ワールドに入り直すまで停止したままです。
