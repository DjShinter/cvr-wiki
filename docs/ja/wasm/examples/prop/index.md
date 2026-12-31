---
title: プロップコンテキストのサンプル
description: "プロップの WASM スクリプトで利用できる機能とその制約、プロップに適した実装パターンを紹介します。"
tags: [wasm, examples, prop]
sourceHash: "1d7cd358201d"
---

プロップスクリプトは、プロップを読み込んでスクリプトの実行を許可したすべてのクライアントで動作します（既定ではスポーンしたプレイヤーとそのフレンド）。変更できるのはそのプロップの内部にあるオブジェクトだけで、スポーンした側のクライアントで実行中かどうかを判定できます。プロップを削除すると、スクリプトの状態もすべて失われます。

## プロップスクリプトで利用できる機能 [#what-prop-scripts-can-do]

プロップスクリプトは、スクリプトが属するプロップのルート以下のオブジェクトを読み書きできます。Unity のライフサイクルイベントと物理イベント、`OnPlayerJoined`、`OnPropSpawned`、`OnPropDespawned` などのゲームイベントを受け取れます。また、プロップ内のコライダーでは `OnPlayerTriggerEnter(Player)` などのプレイヤーに関わるトリガーイベントや衝突イベントも受け取れます。

プロップをスポーンしたプレイヤーは `Prop.GetCurrentProp().GetSpawner()` で取得します。スクリプトが動いているのがスポーンしたプレイヤーのクライアントかどうかは、`WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` で判定できます。スポーンした側では `Self`、それ以外では `Other` です。スポーンした側のスクリプトは `Prop.Destroy()` で自身のプロップを削除できます。

`LocalPlayer` と `LocalPlayer.CharacterController` はプロップでも利用できるため、ローカルプレイヤーを飛び上がらせるジャンプ台などを作れます。`Networking` でネットワークメッセージを送受信でき、同じスポーン済みプロップの各コピーには、ほかのコピーからのメッセージが届きます。`CVR.CVRInput` で読み取れる値は常に実行元のクライアントのプレイヤーの入力です。[プロップのスクリプティングガイド](../../prop-scripting.md)では、各機能と、狙いの付け方、クリック入力の読み取り、レイキャストの方法を紹介しています。

## プロップスクリプトの制約 [#what-prop-scripts-cannot-do]

`FileStorage`、`WorldPermissions`、`WorldSettings`、`World` はワールド専用です。プロップでも呼び出しはコンパイルできますが、エラーなしで既定値が返り、何も処理されません。オブジェクトの作成もワールド専用です。`Instantiate`、`AddComponent`、`new GameObject()`、`new Material(...)`、`new Mesh()`、ほとんどの `Texture2D` コンストラクターはプロップでは動作せず、オブジェクトを返すはずの呼び出しでは `null` ではないものの、要求したオブジェクトとは異なるものが返ります。プロップに必要なオブジェクトはすべて Unity であらかじめ組み込み、`SetActive` で各部分をアクティブまたは非アクティブに切り替えます。`GraphicsBuffer`、`ComputeBuffer`、`ComputeShader`、`RenderParams`、`AvatarBuilder`、`Input`、`Graphics` の呼び出しもワールド専用です。プレイヤーの入力を読み取るには `CVRInput` を使います（`Input` は使えません）。例外としてプロップでも使えるのは `new PhysicMaterial(...)`、8 引数の `new Texture2D(width, height, textureFormat, mipCount, linear, createUninitialized, ignoreMipmapLimit, mipmapLimitGroupName)`、および末尾の引数が `LightProbeProxyVolume` である 12 引数の `Graphics.DrawMeshInstanced` です。[型リファレンス](/wasm/api/types/)では、プロップで動作するメンバーを各ページに明記しています。

`Prop.Destroy()` が動作するのはスポーンしたプレイヤーのクライアントだけです。それ以外のクライアントで呼び出すと、オーナーコンテキスト `Self` が必要であることを示すメッセージを伴う例外が発生します。また、プロップスクリプトからスクリプトが属するプロップの外部にあるオブジェクト（ワールド、アバター、ほかのプロップ）は変更できません。プレイヤーの入力を書き換えられるのはワールドスクリプトだけなので、プロップで `CVRInput.Set*` を呼び出しても効果はありません。

## 実装パターン [#patterns-that-work]

`Start` で `WasmUtils.GetOwnerContext()` を一度読み取り、ローカルプレイヤーがスポーンした側かどうかを判定します。Inspector で設定したい非公開フィールドには `[SerializeField]` を付けます。`[WasmSerialized]` だけでは Unity がフィールドを表示も保存もしないため、コード上で設定した値のままになります。`prop.GetRootTransform()` と `prop.GetRootObject()` の戻り値は毎フレーム取得せず、`Start` でキャッシュします。

全員に見える状態はスポーンしたプレイヤーに更新権限を持たせ、ほかのクライアントでは送信元を確認してから受信メッセージを反映します。表示する側でプロップを読み込むのがスポーンした側より大幅に遅れることもあるため、読み込み側の `Start` からスポーンしたプレイヤーに現在の状態を問い合わせます。

## 実装上の注意点 [#common-mistakes]

プロップを削除すると状態は失われ、再度スポーンしたプロップは初期状態から始まります。プロップにはストレージ API がありません。

`OnPropSpawned` は「このプロップがスポーンした」という意味ではありません。スクリプトの実行中にプロップがスポーンするたびに発火するため、スクリプトが属するプロップの初期化には `Start` を使います。

プロップからワールド専用の API を呼び出すと、例外を発生させずに既定値を返すため、バグを見落とすことがあります。ワールド用のコードを移植する前に[ワールドコンテキストのサンプル](../world/index.md)の一覧を確認します。また、`[DefaultExecutionOrder]` はビルドできますが、現在の CCK では効果がありません。実行順序が重要な場合は、一方のスクリプトからもう一方を呼び出します。

## 動作確認 [#test-it]

現在のゲームビルドでは Build & Test でプロップがスポーンしません。ChilloutVR に「Loading local test prop」と表示されたまま何も現れないため、プロップをアップロードしてスポーンします。スポーンした側だけで見える処理なら、1 つのクライアントで十分です。同期する機能の確認には 2 つ目のクライアントが必要です。別のクライアントから同じインスタンスに参加し、一方でプロップをスポーンして、もう一方でどう見えるかを確認します。もう一方がインスタンスに入り直した場合も確認します。フレンドのアカウントを使うか、そのクライアントでプロップの Scripts フィルターを Show に設定する必要があります。この条件を満たさないと、2 つ目のクライアントではプロップのスクリプトが実行されません。

## 収録サンプル [#examples-in-this-section]

[サイコロ](/wasm/examples/prop/dice-roller/)の例では、スポーンしたプレイヤーが振った出目を全員が確認できます。あとからプロップを読み込んだプレイヤーのクライアントも現在の出目を問い合わせます。

## 関連ページ [#related]

アクセス制御の仕組みは[権限](/wasm/permissions/)、プロップ用イベントのシグネチャは[イベント](/wasm/events/#prop-events)、スポーンしたプレイヤーに更新権限を持たせる実装は[ネットワーク通信](/wasm/networking/)、`Prop` のメンバーは [CVR API](/wasm/api/cvr-bindings/#prop) で確認できます。
