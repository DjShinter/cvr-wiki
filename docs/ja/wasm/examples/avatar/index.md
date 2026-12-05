---
title: アバターコンテキストのサンプル
description: "現行のゲームビルドでアバター上の WASM スクリプトができることと、制約に合わせた実装方法を説明します。"
tags: [wasm, examples, avatar]
sourceHash: "86c3497fd889"
---

アバタースクリプトは、装着者を含め、そのアバターを読み込むすべてのクライアントで実行されます。アバターのモジュールはプロップと同じバインディングを使うため、`FileStorage`、`WorldPermissions`、`WorldSettings`、`World` は何もしないスタブです。現行のゲームビルドでは、さらにアバターのルートにスクリプトのコンテキスト自体が割り当てられず、アクセスチェックを行う呼び出しはすべて例外をスローします。アバター用のスクリプトを作る前に、次の節を確認してください。

## 4.0.3-Preview.2-WASM での動作

現行のゲームビルドでは、`CVRScriptContext` がコンテキストを割り当てるのは `CVRSpawnable`（プロップ）と `CVRWorld`（ワールド）のルートだけです。アバターのルート（`CVRAvatar`）では、オブジェクトコンテキストとオーナーコンテキストがどちらも `None` になります。`None` は `Any` も含め、要求されるどのオーナー条件にも一致しないため、アクセスチェックを行うバインディングはすべて `WasmAccessDeniedException` をスローします。

Unity のメンバーは `Debug.Log*`、`Object.ToString`、`Object.GetHashCode` を除いてすべてこの制約を受けます。`transform.position`、`Time.time`、`GetComponent` も例外をスローします。`Player.GetUsername`、`LocalPlayer.Respawn`、`Avatar.SetCollisionExcludeLayers` など、アクセスチェックのある CVR の呼び出しも同様です。アバター内のオブジェクトはスコープ `Self` として認識されないため、アバター自身の子に対する `GameObject.SetActive` などの書き込みも拒否されます。`WasmUtils.GetOwnerContext()` の戻り値は `None` で、`Self` や `Other` にはなりません。

アクセスチェックを行わない呼び出しは実行できます。該当するのは `Debug.Log`、`Networking.*`、`Avatar.GetCurrentAvatar()`、`Avatar.GetWearer()` のほか、`Player`、`Avatar`、`AvatarPoint`、`Prop`、`Portal` のその他のゲッター、`LocalPlayer.PlayerObject`、`LocalPlayer.CharacterController` のゲッター、`CVRInput` の読み取りです。`Avatar.GetCurrentAvatar().GetWearer()` と `LocalPlayer.PlayerObject` はどちらもアクセスチェックを行わないため、比較すれば装着者を判別できます。

`Networking` の呼び出し自体は実行できますが、通信先に制約があります。ネットワーク ID はルートオブジェクトの名前から決まります。装着者自身のクライアントではプレイヤーオブジェクトの名前が `_PLAYERLOCAL` なのに対し、ほかのクライアントでは装着者のユーザー ID が名前になるため、装着者側のアバターのコピーだけ別のネットワーク ID になります。そのため、装着者から送ったメッセージはほかのクライアントのコピーに届かず、逆方向のメッセージも届きません。ID の用途は[ネットワーク通信](/wasm/networking/#batching-and-flushing)を参照してください。

アバターで使えるメンバーは、[型リファレンス](/wasm/api/types/)の各ページで確認できます。アバタースクリプトを使う前に、現行のクライアントで動作を試してください。以下では、アバターにコンテキストが割り当てられる場合を想定した設計とサンプルを紹介します。

## アバタースクリプトが想定している動作

ここで説明するのは設計上の動作です。現行のゲームビルドでは、以下の階層へのアクセスは例外をスローし、`WasmUtils.GetOwnerContext()` はどのクライアントでも `None` を返します。

アバタースクリプトは、自身の階層にある `transform` や子の `GameObject`、そのコンポーネントを読み書きします。Unity のライフサイクルイベント（`Awake`、`Start`、`Update`、`LateUpdate`、`FixedUpdate`、`OnEnable`、`OnDisable`）や、自身のコライダーで発生するトリガーイベントと衝突イベントに応答します。`OnPlayerJoined`、`OnPlayerLeft`、`OnPlayerRespawned`、`OnInstanceOwnerChange`（インスタンスのオーナーが変わったときに発火しますが、現行のゲームビルドでは `Networking.GetInstanceOwner()` は実在するプレイヤーを返しません）、`OnInputReady` などの CVR のゲームイベントも受け取れます。

装着者は `WasmUtils.GetOwnerContext()` で判別します。設計上は装着者のクライアントで `Self`、ほかのプレイヤーのクライアントで `Other` を返します。ネットワークメッセージは `WasmScripting.Networking` で送受信しますが、現行のゲームビルドでは装着者のコピーとほかのクライアントのコピーの間で通信できません。入力は `CVR.CVRInput` で読み取ります。値は常にローカルユーザーの入力で、`CVRInput.Set*` による書き込みが反映されるのはワールドの VM だけです。

## アバタースクリプトでできないこと

`FileStorage`、`WorldPermissions`、`WorldSettings`、`World` はアバター向けにバインドされていないので、呼び出しても何も起こりません。ワールド専用の Unity の型（`Graphics`、`GraphicsBuffer`、`ComputeBuffer`、`ComputeShader`、`RenderParams`、`AvatarBuilder`、`Input`）も使えません。

アバター自身のルートの外にあるオブジェクトは、スコープチェックに通らないため変更できません。`OnWorldPermissionsChanged` はワールドの VM だけで発火するため、アバタースクリプトでは受け取れません。

## 制約に合わせた実装

現行のゲームビルドでは、アバターで `WasmUtils.GetOwnerContext()` が `None` になるため、`== Self` の条件は成立しません。装着者を判別するには、`Start` で一度だけ `Avatar.GetCurrentAvatar().GetWearer()` と `LocalPlayer.PlayerObject` を比較し、結果を保持してください。

見た目を変えたり、ネットワークで状態を同期したりするなら、プロップを使ってください。`CVR Attachment` でアバターに取り付けたプロップは、自身の子に対して `SetActive` を呼び出せて、クライアント間でも同期できます。単にオンとオフを切り替えるだけなら、アバターの Advanced Settings で設定できます。

見た目を変えるコードはすべてのクライアントで動きます。１回だけ実行したい処理は装着者側で行うため、負荷の高い処理や状態の更新を担う処理は、上記の装着者判定を通った場合にだけ実行してください。入力の扱いも同様です。ほかのプレイヤーのクライアントでは `CVRInput` にそのプレイヤーの入力が入るため、入力に応じて動作させるのは装着者のクライアントだけにしてください。

UI からは、UnityEvent の永続呼び出しで `public` かつ `[ExternallyVisible]` なメソッドを指定してください。トグル状態やアクセサリーのインデックスなど、Inspector で設定する値を持つプライベートフィールドには `[WasmSerialized]` を付けてください。

## よくある間違い

アバタースクリプトからワールドの状態を変更しようとしても、スコープチェックに通りません。ほかのコンテンツの Transform への参照を保持していても、同じ理由で書き込めません。読み取れるかどうかも、バインディングごとのスコープマスクで決まります。

アバターにはストレージ API がないため、状態が保持されるのはアバターの読み込み中だけです。`OnApplicationQuit`、`OnGUI`、`OnApplicationFocus` も配信されません。アバターで受け取れるイベントは[イベント](/wasm/events/)を参照してください。

## 収録サンプル

[アクセサリーの切り替え](/wasm/examples/avatar/accessory-toggle/)では、現行のゲームビルドでアクセサリーの表示を切り替える方法を紹介します。スクリプトが不要な Advanced Settings のトグルと、全員に同じ状態を表示する、アバター装着型のスクリプト付きプロップを使います。

## 関連ページ

アクセスの仕組みは[権限](/wasm/permissions/)、ほかのクライアントとの通信は[ネットワーク通信](/wasm/networking/)、入力の読み書きの規則は [CVR の入力](/wasm/api/cvr-input/)を参照してください。
