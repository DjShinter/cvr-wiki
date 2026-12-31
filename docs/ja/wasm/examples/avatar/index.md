---
title: アバターコンテキストのサンプル
description: "現行のゲームビルドでアバター上の WASM スクリプトから利用できる機能と制約、代替の実装方法を説明します。"
tags: [wasm, examples, avatar]
sourceHash: "59af78422ee4"
---

アバタースクリプトは、そのアバターを読み込んでスクリプトの実行を許可したすべてのクライアントで動作します。既定の Scripts コンテンツフィルターでは、アバターを使用しているプレイヤー本人とそのフレンドのクライアントでのみ実行されます。表示を強制的に許可した場合は例外です（[コードを実行するクライアント](/wasm/runtime-lifecycle#who-runs-your-code)を参照）。現行のゲームビルドではアバタースクリプトでできることが非常に限られており、同じアバター内の子オブジェクトでさえ、Unity のオブジェクトにアクセスする呼び出しはほぼすべて失敗します。アバターにスクリプトを組み込む前に次の節を確認します。通常はアバターに取り付けるプロップのほうがスクリプトの配置先に適しています。

## 現在アバターで動作する機能 [#what-runs-on-an-avatar-today]

現行のゲームビルド（public-scripting 27800895）では、ゲームはアバタースクリプトにオーナーがいないものとみなし、同じアバター内の子オブジェクトも含め、すべてのオブジェクトをほかのコンテンツとして扱います。そのため Unity のオブジェクトを読み書きする呼び出しはすべて例外が発生します。`transform.position`、`Time.time`、`GetComponent`、`GameObject.SetActive` など、Unity のほぼすべてのメンバーに加え、`Player.GetUsername`、`Player.GetUserId`、`LocalPlayer.Respawn`、`LocalPlayer.CharacterController` のセッターなどの CVR API も該当します。例外メッセージにはメンバー名と理由が表示されます。例えば、読み取り時は `requires Any owner context, this script runs as None.`、書き込み時は `requires Self scope, the target object is ExternalContent.` となり、ゲームログにも同じ文言が記録されます。

次の呼び出しは引き続き利用できます。

| アバターで動作する機能 | 備考 |
| --- | --- |
| `Debug.Log`、`Debug.LogWarning`、`Debug.LogError` | ゲームログに書き込まれます。 |
| `Avatar.GetCurrentAvatar()`、`Avatar.GetWearer()` およびその他の `Player`、`Avatar`、`AvatarPoint`、`Prop`、`Portal` のゲッター | `Player.GetAllPlayers`、`GetRemotePlayers`、`GetNetworkId` も含まれます。`GetUsername` と `GetUserId` は利用できません。 |
| `LocalPlayer.PlayerObject` と `LocalPlayer.CharacterController` のゲッター | セッターでは例外が発生します。 |
| `CVRInput` の読み取り | 常にローカルプレイヤーの入力を取得します。 |
| `Networking.SendMessage` と `Networking.OnReceiveMessage` | 動作しますが、後述の制約があります。 |
| `WasmUtils.GetObjectContext()` | `Avatar` を返します。CCK がスクリプトをビルドするときに確定します。 |
| `WasmUtils.GetOwnerContext()` | すべてのクライアントで `None` を返すため、アバターを使用しているプレイヤーと表示する側のプレイヤーを区別できません。 |

アバターを使用しているプレイヤーを判定するには、`Avatar.GetCurrentAvatar().GetWearer()` と `LocalPlayer.PlayerObject` を比較します。どちらの呼び出しもアバターで動作します。

ネットワーク通信にも大きな制約があります。アバターを使用しているプレイヤーのクライアント上のコピーと、ほかのクライアント上のコピーは同一のオブジェクトとして認識されません。そのため、アバターを使用しているプレイヤーからのメッセージはほかのコピーに届かず、そのプレイヤー宛てのメッセージも届きません。表示する側のクライアント同士なら通信できます。コピーの対応付けについては[ネットワーク通信](/wasm/networking/#batching-and-flushing)で説明しています。

[型リファレンス](/wasm/api/types/)の各ページでは、アバターで動作するメンバーを示しています。アバタースクリプトの動作はエディターだけでなく、実際のゲーム内でも確認します。

## 設計上のアバタースクリプトの動作 [#what-avatar-scripts-are-meant-to-do]

CCK モジュールでは、アバターを使用しているプレイヤー（`Self`）と表示する側のプレイヤー（`Other`）を区別し、同じアバター内のオブジェクトを変更するスクリプトが想定されています。現行のゲームビルドではアバタースクリプトにまだそのコンテキストが与えられないため、表示を変更する処理やネットワーク通信はプロップに組み込み、アバタースクリプトは前節の表にある呼び出しに限定します。

## アバタースクリプトで利用できない機能 [#what-avatar-scripts-cannot-do]

`FileStorage`、`WorldPermissions`、`WorldSettings`、`World` はワールド専用です。アバターでもコンパイルできますが、何も処理せずに既定値を返します。`OnWorldPermissionsChanged` は、ほかのプレイヤーのクライアントにあるアバターのコピーでは一度も実行されません。現行のゲームビルドではアバターを使用しているプレイヤーのコピーだけにワールドでの選択内容が届きますが、権限を要求したり `FileStorage` を利用したりすることはできません（[ワールド権限](/wasm/world-permissions/#props-and-avatars)を参照）。オブジェクトの生成（`Instantiate`、`AddComponent`、`new GameObject()` など）や、`Graphics`、`ComputeShader`、`Input` などのワールド専用の Unity の型も同様です。Unity のオブジェクトにアクセスするそれ以外の呼び出しでは前述のように例外が発生するため、アバタースクリプトでは表にある呼び出しだけを使います。

アバター向けのストレージ API はなく、状態が保持されるのはアバターが読み込まれている間だけです。`OnApplicationQuit`、`OnApplicationFocus`、`OnApplicationPause`、`OnGUI` はいずれのスクリプトでも呼び出されません（利用できるイベントは[イベント](/wasm/events/)を参照）。

## 制約に合わせた実装 [#working-with-these-limits]

単純な表示切り替えにはスクリプトが不要です。アバターの Advanced Settings でオブジェクトの表示を切り替えれば、ゲームがすべてのクライアントで状態を同期します。

表示を変更する処理やネットワーク通信には、`CVR Attachment` でアバターに取り付けるプロップが適しています。プロップでは、スクリプトを実行するすべてのクライアントで同じプロップ内の子オブジェクトに対して `SetActive` が動作し、`WasmUtils.GetOwnerContext()` でスポーンしたプレイヤーを区別でき、スクリプトのすべてのコピーにメッセージが届きます。[アクセサリーの切り替え](/wasm/examples/avatar/accessory-toggle/)のサンプルでは、この方法を使っています。

アバターにスクリプトを配置する場合は、実行を許可したすべてのクライアントで動作することに注意します。一度だけ実行すべき処理は前述のプレイヤー判定で制限します。また、`CVRInput` に基づく処理はアバターを使用しているプレイヤーのクライアントだけで実行します。表示する側のクライアントでは、そのクライアントのプレイヤーの入力になるためです。

## 動作確認 [#test-it]

アバターをアップロードするか、CCK の Build & Test でローカルクライアントにだけ読み込み、装着します。[ゲームログ](/logs/)の手順に従ってログを開きます。失敗した呼び出しごとに例外の行が記録されます。表示する側の動作を確認するには、スクリプトが各クライアントで個別に実行されるため、 2 つ目のクライアントで同じインスタンスに入ります。フレンドのクライアントでは表示する側のスクリプトのコピーを確認できます。フレンド以外のクライアントでは、多くのプレイヤーと同じ状態を確認できます。既定の Scripts フィルターではスクリプトのコピー自体がありません。

## 収録サンプル [#example-in-this-section]

[アクセサリーの切り替え](/wasm/examples/avatar/accessory-toggle/)では、現行のゲームビルドでアクセサリーを切り替える方法を紹介しています。スクリプト不要の Advanced Settings のトグルを使う方法と、アバターに取り付けたプロップのスクリプトを実行するクライアント間で表示を同期する方法です。

## 関連ページ [#related]

[権限とアクセス制御](/wasm/permissions/)ではアクセス制御を、[ネットワーク通信](/wasm/networking/)ではほかのクライアントとの通信を、[CVR Input](/wasm/api/cvr-input/)では入力の読み書きに関する規則を説明しています。
