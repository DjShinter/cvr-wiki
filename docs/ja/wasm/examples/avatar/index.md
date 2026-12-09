---
title: アバターコンテキストのサンプル
description: "現行のゲームビルドでアバター上の WASM スクリプトから利用できる機能と制約、プロップなどを使った代替の実装方法を説明します。"
tags: [wasm, examples, avatar]
sourceHash: "d8da6dcc54a7"
---

アバタースクリプトは、アバターを使用しているプレイヤーのクライアントを含め、そのアバターを読み込むすべてのクライアントで動きます。アバターのモジュールにはプロップ用のバインディングが適用されるため、`FileStorage`、`WorldPermissions`、`WorldSettings`、`World` は空のスタブとして扱われます。さらに、現行のゲームビルドではアバターのルートにスクリプトのコンテキストが割り当てられず、アクセスチェックを行う呼び出しはすべて例外をスローします。アバター上でスクリプトを使う前に、次の節で制約を確認します。

## 4.0.3-Preview.2-WASM での動作 [#current-state-on-403-preview2-wasm]

現行のゲームビルド（public-scripting 2026-12-08、ビルド 27217775、スクリプティング対応の安定版 2026.4.0）で `CVRScriptContext` がコンテキストを割り当てるのは、`CVRSpawnable`（プロップ）と `CVRWorld`（ワールド）のルートに限られます。アバターのルート（`CVRAvatar`）では、オブジェクトコンテキストとオーナーコンテキストがともに `None` になります。`None` は `Any` を含むどのオーナー条件も満たさないため、アクセスチェックを行うバインディングでは必ず `WasmAccessDeniedException` が発生します。

Unity のメンバーでは `Debug.Log*`、`Object.ToString`、`Object.GetHashCode` を除いてこの制約が適用されるため、`transform.position`、`Time.time`、`GetComponent` などは例外をスローします。`Player.GetUsername`、`LocalPlayer.Respawn`、`Avatar.SetCollisionExcludeLayers` など、アクセスチェックを行う CVR の API も同様です。アバター内のオブジェクトが `Self` スコープとして認識されないため、そのアバターの子であっても `GameObject.SetActive` などによる書き込みは拒否されます。また、`WasmUtils.GetOwnerContext()` が返すのは `None` であり、`Self` と `Other` を使った判定はできません。

アクセスチェックなしで使えるのは、`Debug.Log`、`Networking.*`、`Avatar.GetCurrentAvatar()`、`Avatar.GetWearer()` のほか、`Player`、`Avatar`、`AvatarPoint`、`Prop`、`Portal` のその他のゲッターです。`LocalPlayer.PlayerObject` の取得、`LocalPlayer.CharacterController` のゲッター、`CVRInput` の読み取りも可能です。`Avatar.GetCurrentAvatar().GetWearer()` と `LocalPlayer.PlayerObject` はどちらもアクセスチェックを行わないため、この 2 つを比較すると、ローカルプレイヤーがそのアバターを使用しているかどうかを判定できます。

`Networking` の呼び出しは実行できますが、ネットワーク ID をルートオブジェクトの名前から決める仕組みにより、アバターを使用しているプレイヤーとの通信が成立しません。そのプレイヤーオブジェクトの名前は、アバターを使用しているプレイヤーのクライアントでは `_PLAYERLOCAL`、ほかのクライアントではそのプレイヤーのユーザー ID です。このため、アバターを使用している側のコピーだけネットワーク ID が異なり、そのコピーとほかのクライアントのコピーの間では、どちら向きのメッセージも届きません。ネットワーク ID の用途は[ネットワーク通信](/wasm/networking/#batching-and-flushing)で確認できます。

[型リファレンス](/wasm/api/types/)の各ページには、アバターで実行できるメンバーが示されています。実際にアバタースクリプトを採用する前に、現行のクライアントで動作を確認します。以下の説明とサンプルは、アバターにコンテキストが割り当てられるようになった場合を想定しています。

## 設計上のアバタースクリプトの動作 [#what-avatar-scripts-are-meant-to-do]

この節では設計上の動作を扱います。現行のゲームビルドでは、以下で説明する階層へのアクセスで例外が発生し、`WasmUtils.GetOwnerContext()` はどのクライアントでも `None` を返します。

アバタースクリプトは、スクリプトが属するアバターの階層内にある `transform`、子の `GameObject`、そのコンポーネントを読み書きします。Unity のライフサイクルイベント（`Awake`、`Start`、`Update`、`LateUpdate`、`FixedUpdate`、`OnEnable`、`OnDisable`）と、アバターのコライダーで発生するトリガーイベントや衝突イベントに応答します。受け取れる CVR のゲームイベントには、`OnPlayerJoined`、`OnPlayerLeft`、`OnPlayerRespawned`、`OnInstanceOwnerChange`（インスタンスのオーナーが変わると発火しますが、現行のゲームビルドでは `Networking.GetInstanceOwner()` で実在するプレイヤーを取得できません）、`OnInputReady` などがあります。

ローカルプレイヤーがそのアバターを使用しているかどうかは、`WasmUtils.GetOwnerContext()` で判定します。設計上は、アバターを使用しているプレイヤーのクライアントで `Self`、表示する側のクライアントで `Other` を返します。メッセージの送受信には `WasmScripting.Networking` を使いますが、現行のゲームビルドでは、アバターを使用する側のコピーと表示する側のコピーの間で通信は成立しません。`CVR.CVRInput` で読み取れるのは、そのクライアントのローカルプレイヤーの入力です。`CVRInput.Set*` で書き込んだ値が反映されるのは、ワールドの VM に限られます。

## アバタースクリプトで利用できない機能 [#what-avatar-scripts-cannot-do]

アバターには `FileStorage`、`WorldPermissions`、`WorldSettings`、`World` のバインディングがなく、呼び出しても通知は出ず、処理も実行されません。ワールド専用の Unity の型（`Graphics`、`GraphicsBuffer`、`ComputeBuffer`、`ComputeShader`、`RenderParams`、`AvatarBuilder`、`Input`）も利用できません。プロップ用リンカーには `Graphics.DrawMeshInstanced` のオーバーロードが 1 つと `RenderParams.lightProbeProxyVolume` がありますが、どちらもアクセスチェックを行うため、現在プロップで使える Unity 2022 の名前（`Rigidbody.velocity`、`PhysicMaterial` など）と同様、アバターでは例外が発生します。

スクリプトが属するアバターのルートの外にあるオブジェクトは、スコープチェックで拒否されるため変更できません。`OnWorldPermissionsChanged` が発火するのはワールドの VM に限られ、アバタースクリプトには配信されません。

## 制約に合わせた実装 [#working-with-these-limits]

現行のゲームビルドでは、アバター上で `WasmUtils.GetOwnerContext()` を呼び出すと `None` を返すため、`== Self` の条件はどのクライアントでも成立しません。ローカルプレイヤーがそのアバターを使用しているかを判定するには、`Start` で `Avatar.GetCurrentAvatar().GetWearer()` と `LocalPlayer.PlayerObject` を一度だけ比較し、結果を保持します。

見た目を変えたり、ネットワークで状態を共有したりする処理には、プロップが適しています。`CVR Attachment` でアバターに取り付けたプロップなら、そのプロップの子に対して `SetActive` を呼び出し、状態をクライアント間で同期できます。単に表示と非表示を切り替えるだけなら、アバターの Advanced Settings で設定できます。

表示を変えるコードはアバターを読み込んだすべてのクライアントで動きますが、一度だけ実行する処理はアバターを使用している側で行います。負荷の高い処理や共有状態の更新は、上記の比較でローカルプレイヤーがそのアバターを使用していると判定した場合にだけ実行します。入力も同様です。表示する側のクライアントでは `CVRInput` がそのプレイヤーの入力を表すため、入力に応じた処理はアバターを使用しているプレイヤーのクライアントに限ります。

UI からは UnityEvent の永続呼び出しを使って、`public` かつ `[ExternallyVisible]` のメソッドを呼び出します。トグルの状態やアクセサリーのインデックスなど、Inspector で設定した値を保持する非公開フィールドには `[WasmSerialized]` を付けます。

## 実装時の注意点 [#common-mistakes]

アバタースクリプトからワールドの状態を書き換えようとすると、スコープチェックで拒否されます。同じ理由で、ほかのコンテンツに属する Transform への参照を持っていても、その値は書き換えられません。読み取りの可否も、各バインディングのスコープマスクで決まります。

アバターにはストレージ API がないため、状態を保持できるのはアバターが読み込まれている間だけです。また、`OnApplicationQuit`、`OnGUI`、`OnApplicationFocus` はアバタースクリプトに配信されません。受け取れるイベントは[イベント](/wasm/events/)にまとまっています。

## 収録サンプル [#included-in-this-book]

[アクセサリーの切り替え](/wasm/examples/avatar/accessory-toggle/)では、現行のゲームビルドで使える 2 つの方法を紹介します。1 つは Advanced Settings のトグルを使う方法で、スクリプトは不要です。もう 1 つはアバターにスクリプト付きのプロップを取り付ける方法で、各クライアントに同じアクセサリーが表示されるように同期します。

## 関連ページ [#related]

各 API のアクセス条件は[権限](/wasm/permissions/)、ほかのクライアントと通信する方法は[ネットワーク通信](/wasm/networking/)、入力の読み書きの規則は [CVR の入力](/wasm/api/cvr-input/)で確認できます。
