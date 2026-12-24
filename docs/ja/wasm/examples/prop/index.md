---
title: プロップコンテキストのサンプル
description: "プロップの WASM スクリプトで利用できる機能とその制約、プロップに適した実装パターンを紹介します。"
tags: [wasm, examples, prop]
sourceHash: "8fc481508a6d"
---

プロップスクリプトは、そのプロップを読み込んだすべてのクライアントで実行されます。スコープのチェックで書き込みが許可されるのは、スクリプトが属するプロップの階層内に限られ、ワールド、アバター、ほかのプロップには書き込めません。プロップをスポーンしたプレイヤーのクライアントでは、スクリプトがオーナーコンテキスト `Self` で実行されるため、そのクライアントからプロップを破棄できます。デスポーンすると、スクリプトの状態はすべてリセットされます。

## プロップスクリプトで利用できる機能 [#what-prop-scripts-can-do]

プロップスクリプトは、スクリプトが属するプロップの階層内を読み書きできます。Unity のライフサイクルイベントと物理イベントに加え、`OnPlayerJoined`、`OnPropSpawned`、`OnPropDespawned` などのゲームイベントも受け取れます。プロップのコライダーについては、`OnPlayerTriggerEnter(Player)` など、プレイヤーが関わるトリガーイベントや衝突イベントも受け取れます。

`Prop.GetCurrentProp().GetSpawner()` を呼び出すと、プロップをスポーンしたプレイヤーを取得できます。そのプレイヤーがローカルプレイヤーかどうかだけを判定する場合は、`WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` を使います。スポーンした側のクライアントでは、スクリプトが属するプロップに対して `Prop.Destroy()` を呼び出せます。

プロップとワールドには `LocalPlayer` と `LocalPlayer.CharacterController` の共通バインディングがあるため、ローカルプレイヤーを打ち上げるジャンプ台などをプロップとして作れます。ネットワークメッセージの送受信には `WasmScripting.Networking`、実行元のクライアントでの入力の読み取りには `CVR.CVRInput` を使えます。[プロップのスクリプティングガイド](../../prop-scripting.md)には、利用できる機能のメンバーごとの一覧に加え、狙いの付け方、クリック入力の読み取り方、レイの飛ばし方が掲載されています。

## プロップスクリプトの制約 [#what-prop-scripts-cannot-do]

`FileStorage`、`WorldPermissions`、`WorldSettings`、`World` のバインディングはワールド専用なので、プロップのモジュールで呼び出せるのは処理を行わないスタブだけです。ワールド専用の Unity の型（`Graphics`、`GraphicsBuffer`、`ComputeBuffer`、`ComputeShader`、`RenderParams`、`AvatarBuilder`、`Input`）も、`Graphics.DrawMeshInstanced` のオーバーロード 1 つと `RenderParams.lightProbeProxyVolume` を除いて利用できません。オブジェクトの新規作成にも制約があり、プロップでは `Instantiate`、`AddComponent`、`new GameObject()`、`new Material(...)`、`new Mesh()` とテクスチャのコンストラクターはスタブになります。ただし、`new PhysicMaterial(...)` と引数が 8 個の `new Texture2D(...)` オーバーロードは、ゲーム側の Unity 2022 の互換インポートによってプロップ用にもバインドされています。

プロップを読み込んだだけのクライアントからは `Prop.Destroy()` を呼び出せません。このバインディングにはオーナーコンテキスト `Self` が必要で、呼び出せるのはプロップをスポーンした側の VM とワールドスクリプトに限られます。また、プロップスクリプトから Transform を変更できる範囲は、プロップのルートの内側に限られます。`CVRInput.Set*` が反映されるのはワールドの VM だけなので、プロップスクリプトでは入力も書き換えられません。

## 実装パターン [#patterns-that-work]

`WasmUtils.GetOwnerContext()` は、プロップをスポーンしたプレイヤーのクライアントでは `Self`、それ以外では `Other` を返します。プロップごとに Inspector で設定した値を実行時に引き継ぐには、該当するフィールドに `[WasmSerialized]` を付けます。`prop.GetRootTransform()` と `prop.GetRootObject()` はホスト呼び出しなので、`Start` で取得した戻り値をキャッシュします。

状態をネットワークで共有する場合は、プロップをスポーンしたプレイヤーにだけ更新権限を持たせます。ほかのクライアントは、送信元を確認してから受信したメッセージを反映します。クライアントによってはプロップを読み込むタイミングがスポーンした側より大幅に遅れるため、読み込み側の `Start` で、現在の状態をスポーンしたプレイヤーに問い合わせます。

## 実装上の注意点 [#common-mistakes]

プロップはデスポーンすると状態を失い、再度スポーンしても新しい VM が作られます。プロップには状態を永続化するためのストレージ API がありません。

`OnPropSpawned` は、実行元のクライアントでプロップがスポーンするたびに発火します。スクリプトが属するプロップを初期化する場合は `Start` を使います。

プロップでワールド専用の API を呼び出しても、例外は発生せずに既定値が返るため、バグを見落とすことがあります。ワールド用のコードを移植する前に、[ワールドコンテキストのサンプル](../world/index.md)の一覧で対象の API を確認します。また、`[DefaultExecutionOrder]` で指定できる実行順序は同じ VM 内の WASM ビヘイビアーに限られ、Unity に対する実行順序は変えられません。

## 収録サンプル [#included-in-this-book]

[サイコロ](/wasm/examples/prop/dice-roller/)のサンプルでは、プロップをスポーンしたプレイヤーが振った出目を全員に表示します。プロップをあとから読み込んだクライアントも、現在の出目を問い合わせて表示をそろえます。

## 関連ページ [#related]

アクセス制御の仕組みは[権限](/wasm/permissions/)、プロップ用イベントのシグネチャは[イベント](/wasm/events/#prop-events)で確認できます。オーナーに更新権限を持たせる実装は[ネットワーク通信](/wasm/networking/)、各バインディングの正確な名前は [CVR のホスト関数](/wasm/api/cvr-bindings/#prop) に掲載されています。
