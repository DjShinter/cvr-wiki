---
title: CVR API
description: "ChilloutVR WASM API の全型のシグネチャと利用可否を解説します。"
tags: [wasm, api, cvr]
source: "CVR.Player (Assembly-CSharp.dll)"
sourceHash: "f0fec2f7b4db"
---

ChilloutVR には、プレイヤー、プロップ、アバター、ポータルの取得、ローカルプレイヤーの移動、ネットワークメッセージの送信、ファイルの保存などをスクリプトから行うための型が用意されています。各メンバーの C# シグネチャ、戻り値や動作、利用できるコンテンツ種別、呼び出す際に必要な情報をまとめています。

以下の表は、CCK 4.0.3-Preview.2-WASM（CCK WASM モジュール 0.0.86）とゲームの public-scripting 2027-01-01 版（ビルド 27823568）を組み合わせた場合のものです。

## 表の読み方 [#reading-the-tables]

「利用可能な種別」列は、呼び出しが機能するコンテンツ種別を示します。「すべて」はワールド、プロップ、アバターのスクリプトを指します。「ワールド、プロップ」はアクセスチェックがあるメンバーです。現行のゲームビルドではアバタースクリプトにオーナーが設定されず、アクセスチェックにはオーナーが必要なため、アバターから呼び出すと例外が発生します（[スクリプトが属するコンテンツ](index.md#your-own-content)を参照）。「ワールド」はワールドスクリプト専用です。プロップやアバターでもコンパイルは通りますが、呼び出しても何も起こらず、既定値を返します。

呼び出しはローカルクライアントに対して作用します。表に記載がある場合を除き、ほかのプレイヤーへの送信は行われません。ただし、ワールドスクリプトはインスタンス内のすべてのクライアントで、プロップスクリプトはその実行を許可しているすべてのクライアントで動きます。そのため、ローカルプレイヤーの状態を変える処理（リスポーン、テレポート、移動速度の変更）は、その処理を実行したクライアントのプレイヤー全員に影響します。特定のプレイヤーだけに適用するには、トリガーイベントでの `player == LocalPlayer.PlayerObject` やプロップでの `WasmUtils.GetOwnerContext()` などで対象を事前に確認します。

`Player`、`Prop`、`Avatar` などのオブジェクトは、ゲーム内の対象を指す参照です。同じプレイヤーを指す 2 つの参照は `==` で等しいと判定されます。対象が存在しなくなった参照（インスタンスから退出したプレイヤーや削除されたプロップなど）は `null` と等しいと判定されます。エラーが発生すると、ゲームのメッセージを含む例外がスクリプトに渡されます。詳しくは[呼び出しが機能しない場合](index.md#when-a-call-does-not-work-where-you-are)を参照します。

スクリプトの先頭には `using CVR;` と `using WasmScripting;` の両方を記述します。`Networking` と `SendType` は Unity でのコンパイル時には `WasmScripting` に、CCK でのビルド時には `CVR` に属するため、完全修飾名で記述するとどちらかでエラーになります。

## Player [#player]

`CVR.Player` は、ローカルプレイヤーまたはインスタンス内のほかのプレイヤー 1 人を表します。

| メンバー | 戻り値・動作 | 利用可能な種別 | 備考 |
| --- | --- | --- | --- |
| `static Player[] GetAllPlayers()` | インスタンス内の全プレイヤー | すべて | リモートプレイヤーが先に並び、ローカルプレイヤーが最後に入ります。 |
| `static Player[] GetRemotePlayers()` | ローカルプレイヤー以外の全プレイヤー | すべて | |
| `string GetUserId()` | プレイヤーのユーザー ID | ワールド、プロップ | `00000000-0000-0000-0000-000000000000` を返します。ただし、プレイヤーが現在のワールドに `AccessUserIdentity` を許可している場合は実際の ID を返します。詳細は表の後で説明します。 |
| `string GetUsername()` | プレイヤーの表示名 | ワールド、プロップ | 権限による制限はありません。 |
| `short GetNetworkId()` | ネットワークメッセージの宛先に使う ID | すべて | ほかのクライアントにプレイヤーを指定して伝えるには、`Player` オブジェクトの代わりにこの ID を送信します。 |
| `GameObject GetGameObject()` | プレイヤーのルートオブジェクト | すべて | スクリプトが属するコンテンツの外にあるため、読み取り専用です。 |
| `AvatarPoint GetViewPoint()` | アバターの視点 | すべて | [AvatarPoint](#avatarpoint) を参照します。 |
| `AvatarPoint GetVoicePoint()` | プレイヤーの音声位置 | すべて | アバターの音声の親の設定に応じて、頭、手、腰のいずれかになります。 |
| `float GetInitialHeight()` | アップロード時のアバターの目の高さ（m） | すべて | アバターが読み込まれていないリモートプレイヤーの場合は 1.8 です。 |
| `float GetCurrentHeight()` | プレイヤーの足元から目までの現在の高さ（m） | すべて | しゃがむ、伏せる、アバターのスケールを変えるなどの操作で変化します。 |
| `Vector3 GetGravity()` | プレイヤーに作用する重力 | すべて | 重力領域の影響も含みます。 |
| `Avatar GetWornAvatar()` | プレイヤーが使用しているアバター | すべて | ローカルクライアントでそのプレイヤーのアバターが読み込まれていない間は `null` です。ダウンロード中、処理中、使用者側の準備待ち、フィルターや個別モデレーションによるブロックまたは Lookalike への強制切り替え、読み込み失敗、距離や表示アバター数の上限で非表示の状態が 60 秒間（既定値）続いたことによるアンロードが該当します。その間は Lookalike、代替モデル、ジェネリックアバターの場合は ジェネリック用代替モデルが表示されます。ローカルプレイヤーについては、アバターの読み込み中、読み込み失敗後やブロック後、Lookalike のプレビュー中に `null` になります。2026.6.0 より前は、ブロックや読み込み失敗時にゲーム標準の代替アバターを返していました。 |
| `Prop[] GetSpawnedProps()` | ローカルプレイヤーがスポーンしたプロップ | すべて | どのプレイヤーに対して呼び出してもローカルプレイヤーがスポーンしたプロップを返します。読み込み中のプロップに対応する要素は `null` です。 |
| `void SetOriginPosition(Vector3 targetPos)` | 戻り値なし | ワールド、プロップ | 現行のゲームビルドでは未実装です。呼び出すと "The method or operation is not implemented." というメッセージを持つ `WasmRemoteException` が発生します。`LocalPlayer.CharacterController.SetPosition` を使います。 |
| `void SetOriginRotation(Quaternion targetRot)` | 戻り値なし | ワールド、プロップ | 現行のゲームビルドでは未実装です。呼び出すと "The method or operation is not implemented." というメッセージを持つ `WasmRemoteException` が発生します。`LocalPlayer.CharacterController.SetRotation` を使います。 |

`GetUserId()` は、プロップスクリプトから呼び出した場合も、プレイヤーが現在いるワールドに対して選択した権限に従います。プレイヤーが確認画面で許可を選んだ直後の `OnWorldPermissionsChanged` 内では、まだ空の ID が返ります。ゲームがスクリプトを呼び出したあとに新しい選択を適用するためです。次の `Update` など、適用後に読み取ります。詳しくは[ワールド権限](../world-permissions.md)を参照します。

## LocalPlayer [#localplayer]

`CVR.LocalPlayer` は、スクリプトを実行しているクライアントのプレイヤーを扱う静的クラスです。移動と物理演算は `LocalPlayer.CharacterController` が担当します。詳しくは [LocalPlayer.CharacterController](character-controller.md) を参照します。

| メンバー | 戻り値・動作 | 利用可能な種別 | 備考 |
| --- | --- | --- | --- |
| `static Player PlayerObject { get; }` | ローカルプレイヤーを表す `Player` | すべて | イベントや一覧の中からローカルプレイヤーを特定するには `==` で比較します。 |
| `static float GetPlaySpaceScale()` | アバターの身長を、VR ではプレイヤーの実際の身長、デスクトップでは 1.6 m で割った値 | すべて | |
| `static Vector3 GetPlaySpaceOffset()` | VR でのプレイスペースの中心からヘッドセットまでの床面上のずれ | すべて | デスクトップでは `Vector3.zero` です。 |
| `static void SetHeadHiddenCamera(Camera camera, bool hideHead)` | `camera` の映像からローカルアバターの頭を隠す | ワールド、プロップ | カメラはスクリプトが属するコンテンツ内にある必要があります。再び頭を表示するには `false` を渡します。 |
| `static void Respawn()` | ローカルプレイヤーをワールドのいずれかのスポーン地点へ移動する | ワールド、プロップ | ワールドのスポーンルールとスポーン半径に従い、着席中なら立ち上がります。開いているメニューはそのままで、`OnPlayerRespawned` が発火します。 |

`Respawn()` と `CharacterController` のすべてのセッターは、呼び出しを実行したクライアントのプレイヤーに作用します。プロップの場合、そのスクリプトを実行するすべてのクライアントのプレイヤー（既定ではスポーンしたプレイヤーとそのフレンド）が対象です。プロップが `LocalPlayer.Respawn()` を `Start` で呼び出すと、対象の全員がリスポーンします。古いスクリプトで `LocalPlayer.SetPosition`、`SetVelocity`、`SetRotation`、`SetImmobilized`、`IgnoreCollision` を呼び出している場合は、`LocalPlayer.CharacterController` の対応するメンバーに置き換えます。

## Avatar [#avatar]

`CVR.Avatar` は、インスタンス内で読み込まれているアバターを表します。Unity にも `Avatar` クラスがあるため、`using CVR;` と `using UnityEngine;` の両方を記述したスクリプトでは `CVR.Avatar` と指定する必要があります。型名が曖昧なままだと CS0104 でビルドに失敗します。

| メンバー | 戻り値・動作 | 利用可能な種別 | 備考 |
| --- | --- | --- | --- |
| `static Avatar[] GetAllAvatars()` | 読み込まれている全アバター（ローカルアバターを含む） | すべて | |
| `static Avatar GetCurrentAvatar()` | アバタースクリプトが実行されているアバター | すべて | ワールドやプロップのスクリプトでは `null` です。 |
| `Player GetWearer()` | アバターを使用しているプレイヤー | すべて | 使用しているプレイヤーがいなければ `null` です。 |
| `string GetName()` | 公開時のアバター名 | すべて | |
| `string GetContentId()` | アバターのコンテンツ ID | すべて | |
| `GameObject GetRootObject()` | アバターのルートオブジェクト | すべて | 読み取り専用です。 |
| `Transform GetRootTransform()` | アバターのルートの Transform | すべて | 読み取り専用です。 |
| `void SetCollisionExcludeLayers(LayerMask layerMask)` | アバターのすべてのコライダーが指定したレイヤーとの衝突を無視するようにする | ワールド、プロップ | ローカルクライアント上の任意のアバターに適用できます。非アクティブなコライダーも含め、各コライダーの除外レイヤーを置き換えます。 |
| `LayerMask GetCollisionExcludeLayers()` | この API で最後に設定したレイヤーマスク | すべて | 設定されるまでは `0` です。コライダーの設定を直接読み取るわけではありません。 |
| `void ResetCollisionExcludeLayers()` | アバターのすべてのコライダーの除外レイヤーを解除する | ワールド、プロップ | 除外するレイヤーがない状態になります。アップロード時の設定には戻りません。 |

## AvatarPoint [#avatarpoint]

`CVR.AvatarPoint` は、プレイヤーのアバターに追従する点を表します。`Player.GetViewPoint()` または `Player.GetVoicePoint()` で取得します。どのメンバーにもアクセスチェックがないため、ワールド、プロップ、アバターのすべてのスクリプトで使えます。

| メンバー | 戻り値 |
| --- | --- |
| `Transform GetPointTransform()` | アバター上の点の Transform。アバターが読み込まれていない間は `null`（詳細は表の後で説明します）。 |
| `Vector3 GetPointPosition()` | ワールド座標系での位置 |
| `Vector3 GetLocalPointPosition()` | 点の親オブジェクトを基準にした位置（視点は頭のボーン、音声位置は音声の親ボーン、非ヒューマノイドアバターではアバターのルート） |
| `Vector3 GetRelativePointPosition()` | 点のワールド座標からアバターのルートの位置（アバターが読み込まれていない間はプレイヤーオブジェクトの位置）を引いた値。回転は考慮しません。 |
| `Quaternion GetPointRotation()` | ワールド座標系での回転 |
| `Quaternion GetLocalPointRotation()` | 点の親オブジェクトを基準にした回転 |
| `Quaternion GetRelativePointRotation()` | アバターのルートの回転（アバターが読み込まれていない間はプレイヤーオブジェクトの回転）を基準にした回転 |
| `Vector3 GetPointForward()`、`GetPointRight()`、`GetPointUp()` | ワールド座標系での点の各軸の向き |

アバターを読み込むと、ゲームはアバターに設定された視点の位置に点を配置し、頭のボーンに追従させます。点の前方は、アバターが静止した状態での前方に合わせます。音声位置を表す点は、音声の親として指定されたボーン上の音声位置に配置されます。どちらの点もボーンに追従するため、頭のボーンが上下に傾いた分だけ視点の向きも変わります。デスクトップのクロスヘアに正確に照準を合わせるには、カメラを取得できる `Camera.main` を使います（[CVR のカメラ](cvr-camera.md#the-players-view-cameramain)を参照）。

非ヒューマノイドアバターには頭のボーンがないため、ゲームは視点と音声位置の両方をアバターのルートオブジェクトの子として、それぞれの設定位置に配置します。`GetPointTransform()` で Transform を取得できますが、点の向きはアバターのルートの回転だけに追従するため、前方ベクトルが上下に傾くことはありません。

ローカルクライアントでリモートプレイヤーが [Lookalike](/avatars/lookalikes) や代替モデルで表示されている間（アバターの読み込み中、距離による非表示、ブロック、読み込み失敗）は、`GetPointTransform()` を除くすべてのゲッターが代替モデルの頭に追従する視点や音声位置を読み取ります。このとき、ローカル値は代替モデルの頭を基準とします。`GetPointTransform()` は引き続きアバターに配置された点を返します。非表示のアバターが読み込まれている間はそのアバターの点を、読み込まれたアバターがなくなると `null` を返します。

ネットワーク上で ジェネリックとして扱われるアバターを使用しているプレイヤーには、表示する側のクライアントでヒューマノイドの Lookalike や代替モデルの代わりに、ゲーム標準の ジェネリック用代替モデルが表示されます。ただし、読み込みに失敗したアバターには赤い代替モデルが表示されます。ジェネリック用代替モデルには視点も音声位置もないため、非表示のアバターが読み込まれている間は、そのアバターの点をゲッターで読み取ります。読み込まれたアバターがない場合は、プレイヤーオブジェクトの 1.6 m 上にあり、そのオブジェクトと同じ回転を持つ点が使われます。読み込まれたアバターも Lookalike も代替モデルもないリモートプレイヤーに対しても、この 1.6 m 上の点が使われます。

ローカルプレイヤーの場合、アバターの読み込み中や読み込み失敗後、ブロック後に使用する代替モデルと、プレビュー中の Lookalike はアバターと同じように設定されます。そのため、各点と `GetPointTransform()` はそれらに追従します。点の Transform はスクリプトが属するコンテンツの外にあるため、読み取りはできますが移動はできません。

## Prop [#prop]

`CVR.Prop` は、インスタンス内でスポーンしたプロップを表します。

| メンバー | 戻り値・動作 | 利用可能な種別 | 備考 |
| --- | --- | --- | --- |
| `static Prop[] GetAllProps()` | インスタンス内の全プロップ | すべて | ダウンロード中やプレイヤーが非表示にしたあとなど、ローカルクライアントで該当するオブジェクトが読み込まれていない場合、その要素は `null` です。 |
| `static Prop GetCurrentProp()` | プロップスクリプトが実行されているプロップ | すべて | ワールドやアバターのスクリプトでは `null` です。 |
| `Player GetSpawner()` | プロップをスポーンしたプレイヤー | すべて | そのプレイヤーがインスタンスにいなければ `null` です。 |
| `string GetName()` | 公開時のプロップ名 | すべて | |
| `string GetContentId()` | プロップのコンテンツ ID | すべて | |
| `GameObject GetRootObject()` | プロップのルートオブジェクト | すべて | スクリプトが属するプロップ以外は読み取り専用です。 |
| `Transform GetRootTransform()` | プロップのルートの Transform | すべて | スクリプトが属するプロップ以外は読み取り専用です。 |
| `void Destroy()` | プロップを取り除く | ワールド、プロップ | プロップスクリプトでは、スポーンしたプレイヤーのクライアント上の複製だけが呼び出せます。ほかの複製から呼び出すと例外が発生します。詳細は表の後で説明します。 |
| `void SetCollisionExcludeLayers(LayerMask layerMask)` | プロップのすべてのコライダーが指定したレイヤーとの衝突を無視するようにする | ワールド、プロップ | ローカルクライアント上の任意のプロップに適用できます。各コライダーの除外レイヤーを置き換えます。 |
| `LayerMask GetCollisionExcludeLayers()` | この API で最後に設定したレイヤーマスク | すべて | 設定されるまでは `0` です。 |
| `void ResetCollisionExcludeLayers()` | プロップのすべてのコライダーの除外レイヤーを解除する | ワールド、プロップ | 除外するレイヤーがない状態になります。 |

`Destroy()` の動作はプロップをスポーンしたプレイヤーによって異なります。ローカルプレイヤーがスポーンしたプロップは、すべてのプレイヤーのクライアントから削除されます。それ以外のプロップは、メニューで Hide を選んだ場合と同様に、ローカルクライアントで非表示になります。ワールドの一部として配置されたプロップやゲームがスポーンしたプロップには影響しません。ワールドスクリプトはすべてのクライアントで実行されるため、全クライアントで `Destroy()` を呼び出すと、スポーンしたプレイヤーのクライアントによって、該当するプロップが全員のクライアントから削除されます。

次のプロップスクリプトは、スクリプトが属するプロップを 1 分後に削除します。`Destroy()` を呼び出せるのはスポーンしたプレイヤーのクライアント上の複製だけなので、その複製でのみ削除処理を実行します。

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class TimedProp : WasmBehaviour
{
    public float lifetime = 60f;
    float timer;

    void Update()
    {
        // Every client runs this script. Only the spawner's copy may delete the prop.
        if (WasmUtils.GetOwnerContext() != CVRScriptOwnerContext.Self) return;

        timer += Time.deltaTime;
        if (timer < lifetime) return;

        Prop prop = Prop.GetCurrentProp();
        if (prop != null) prop.Destroy();   // spawned by this player: removed for everyone
        enabled = false;
    }
}
```

## Portal [#portal]

`CVR.Portal` は、インスタンス内のポータルを表します。スクリプトでは `OnPortalCreated(Portal portal)` と `OnPortalDestroyed(Portal portal)` でポータルを受け取ります。詳しくは[イベント](../events.md)を参照します。

| メンバー | 戻り値・動作 | 利用可能な種別 | 備考 |
| --- | --- | --- | --- |
| `Player Spawner { get; }` | ポータルを設置したプレイヤー | すべて | ポータルが消えたあと、またはそのプレイヤーがインスタンスにいない場合は `null` です。 |
| `GameObject RootObject { get; }` | ポータルのルートオブジェクト | すべて | ポータルが消えたあとは `null` です。 |
| `Transform RootTransform { get; }` | ポータルのルートの Transform | すべて | ポータルが消えたあとは `null` です。 |
| `Vector3 GetPosition()` | ポータルの位置 | すべて | ポータルが消えたあとは `Vector3.zero` です。 |
| `Quaternion GetRotation()` | ポータルの回転 | すべて | ポータルが消えたあとは `Quaternion.identity` です。 |
| `void SetPosition(Vector3 position)` | ポータルを移動する | ワールド、プロップ | ローカルクライアント上の任意のポータルに適用できます。ポータルが消えたあとの呼び出しは無視されます。 |
| `void SetRotation(Quaternion rotation)` | ポータルの向きを変える | ワールド、プロップ | `SetPosition` と同様です。 |
| `bool IsAnchored()` | ポータルが親オブジェクトに取り付けられているかどうか | すべて | 通常は CCK でワールドに配置したポータルの場合のみ真を返します。 |

ほかの型とは異なり、ポータルが閉じたあとも `Portal` は `null` と等しいと判定されません。代わりに `portal.RootObject == null` で確認します。

## Networking [#networking]

`Networking` は、クライアントごとに実行される同じスクリプトの間でバイト列を送信します。メッセージの配信、通信上限、更新権限を管理する方法については[ネットワーク通信](../networking.md)で説明します。

| メンバー | 戻り値・動作 | 利用可能な種別 | 備考 |
| --- | --- | --- | --- |
| `static void SendMessage(Span<byte> message, short[] playerIds = null, SendType sendType = SendType.Unreliable, bool loopback = false)` | ほかのクライアント上の同じコンテンツ宛てのメッセージをキューに追加する | すべて | `playerIds` に `null` または空の配列を渡すと、ローカルプレイヤー以外の全員に送信します。ID の配列を渡した場合、ローカルプレイヤーとインスタンスにいないプレイヤーの ID は除外されます。宛先が残らなければ送信は行われません。 |
| `static void SendMessage(BufferWriter writer, short[] playerIds = null, SendType sendType = SendType.Unreliable, bool loopback = false)` | 上記と同様に、`writer.Span` を送信する | すべて | [BufferReader と BufferWriter](buffer-reader-writer.md) を参照します。 |
| `static OnReceiveMessageEvent OnReceiveMessage` | 受信時のハンドラー（`void (Player sender, Span<byte> message)`） | すべて | デリゲートフィールドなので、ハンドラーは `+=` で登録します。`=` を使うと、ほかのビヘイビアーが登録したハンドラーも置き換わります。Span は呼び出し中のみ有効なので、保持するデータはコピーします。 |
| `static bool WillMessageBeDropped(int messageSize)` | 現時点で指定したサイズのメッセージが破棄されるかどうか | すべて | |
| `static float NetworkCloggedPercentage()` | バースト送信の許容量のうち使用済みの割合 | すべて | パーセントに換算する前の 0 から 1 の値です。 |
| `static int Ping { get; }` | ゲームサーバーとの往復通信時間（ミリ秒） | すべて | |
| `static Player GetInstanceOwner()` | 実在しないプレイヤー | すべて | このビルドではプレースホルダーであり、どのプレイヤーとも等しいと判定されません。[ネットワーク通信](../networking.md)で説明している、ネットワーク ID が最小のプレイヤーを選ぶ方式を使います。 |
| `static long GetServerStartTime()` | `0` | すべて | このビルドではプレースホルダーです。 |
| `static long GetServerUptime()` | 現在の Unix 時刻（ミリ秒） | すべて | 開始時刻が `0` であるためです。 |

8113 バイトを超えるメッセージや、追加するとキューが 262144 バイトを超えるメッセージは、エラーを出さず破棄されます。クライアントが未接続の間に送信したメッセージもすべて破棄されます。`SendType` には `Unreliable`、`UnreliableSequenced`、`Reliable` があり、現行のゲームビルドでは `UnreliableSequenced` も `Unreliable` と同じ方式で送信されます。`loopback: true` を指定すると、ネットワークを経由せず、ローカルプレイヤーを送信元としてローカルの `OnReceiveMessage` も即座に呼び出されます。

## WasmUtils [#wasmutils]

`WasmScripting.WasmUtils` では、スクリプト自身やオブジェクトに関する情報を取得できます。どのメンバーにもアクセスチェックはありません。

| メンバー | 戻り値 | 備考 |
| --- | --- | --- |
| `static CVRScriptObjectContext GetObjectContext()` | `World`、`Prop`、`Avatar` のいずれか（ビルド対象のコンテンツ種別） | ビルド時に決まるため、実行時の処理コストはありません。 |
| `static CVRScriptScopeContext GetScopeContext(UnityEngine.Object unityObject)` | スクリプトが属するコンテンツなら `Self`、そのほかなら `ExternalContent`、プレハブアセットなら `None` | スクリプトが生成したオブジェクト以外を変更する前に確認します。破棄済みオブジェクトでも以前の値を保持しているため、先に `== null` で確認します。 |
| `static CVRScriptOwnerContext GetOwnerContext()` | プロップでは、スポーンしたプレイヤーのクライアントで `Self`、ほかのクライアントで `Other`。ワールドでは `Any`。このビルドのアバターでは `None`。 | ワールドでは `Any` が返ります。CCK のコメントにある `Self` とは異なります。ワールドとプロップで共用するコードでは `(GetOwnerContext() & CVRScriptOwnerContext.Self) != 0` で判定します。 |

各列挙値の数値は、`CVRScriptObjectContext.None` が 0、`Avatar` が 1、`Prop` が 2、`World` が 4、`CVRScriptScopeContext.None` が 0、`Self` が 1、`ExternalContent` が 2、`Any` が 3、`CVRScriptOwnerContext.None` が 0、`Self` が 1、`Other` が 2、`Any` が 3 です。

`WasmScripting.ProxyExtensions` は、オブジェクトが存在しなくなると真を返す `bool IsDestroyed(this object obj)` を追加します。`obj == null` による判定と同じです。独自の `WasmBehaviour` クラスは `GameObject.AddComponent<T>()` で追加できるように見えますが、現行のゲームビルドでは例外が発生します（[公開されていない API](not-exposed.md#in-the-module-but-not-callable)を参照）。`CVR.CVRUtils.CrashVM()` はゲーム内で動作し、ローカルクライアント上のワールド、または対象のプロップやアバターの複製に属するすべてのスクリプトを、コンテンツが再び読み込まれるまで停止します。ビルド時の API にしか存在しないため、呼び出しを `#if CVR_SCRIPTING_ENVIRONMENT` の中に記述します。そうしないと Unity でのコンパイルに失敗します（[実行上限](../limits.md#what-a-call-that-runs-over-does)を参照）。

## World [#world]

`CVR.World` は、現在のワールドに関する情報を取得するための型です。3 つのメンバーはいずれもワールドスクリプト専用としてバインドされていますが、現行のゲームビルドでは未実装です。呼び出すと "The method or operation is not implemented." というメッセージを持つ `WasmRemoteException` がスクリプトに渡されます。`catch (NotImplementedException)` では捕捉できないため、`Exception` を捕捉します。

| メンバー | 本来の戻り値 |
| --- | --- |
| `static World GetCurrentWorld()` | 現在のワールド |
| `string Name { get; }` | ワールド名 |
| `string ContentId { get; }` | ワールドのコンテンツ ID |

## WorldSettings [#worldsettings]

`CVR.WorldSettings` は、ローカルプレイヤーに対してプロップやほかのプレイヤーを非表示にします。どちらのメンバーもワールドスクリプト専用で、プロップやアバターから呼び出しても何も起こりません。プレイヤーからどう見えるかについては[ワールド設定](world-settings.md)で説明します。

| メンバー | 動作 |
| --- | --- |
| `static void SetPropVisibility(bool visibility)` | `false` を渡すとローカルプレイヤーがスポーンしたプロップを取り除き、ほかのプレイヤーのプロップを非表示にして、ローカルクライアントでのスポーンを禁止します。 |
| `static void SetPlayerVisibility(bool visibility)` | `false` を渡すとローカルクライアントでほかのプレイヤー全員を非表示にします。 |

## WorldPermissions [#worldpermissions]

`WasmScripting.WorldPermissions` は、ユーザー ID とファイルストレージへのアクセス許可をプレイヤーに求めるための型です。権限のリクエストはワールドスクリプトからのみ行えます。確認画面や選択内容の保存先については[ワールド権限](../world-permissions.md)で説明します。

| メンバー | 型と既定値 | 意味 |
| --- | --- | --- |
| `AccessUserIdentity` | `bool`、`false` | `Player.GetUserId()` が実際の ID を返します。 |
| `FileStorageApiAllowed` | `bool`、`false` | `FileStorage` の呼び出しが可能になります。 |
| `FileStorageReadRawFiles` | `bool`、`false` | プレイヤーがワールドのストレージフォルダーに置いたファイルを `FileStorage` で読み取れます。現行のゲームビルドでは新規ファイルの作成にも必要です。[FileStorage](#filestorage) を参照します。 |
| `FileStorageStorageLimit` | `long`、`4194304` | ストレージの容量上限（バイト単位、4 MiB） |
| `HttpApiAllowed` | `bool`、`false` | 予約済みです。現行のゲームビルドには HTTP API がありません。 |
| `HttpAllowedDomains` | `string[]`、`null` | 予約済みです。各要素が `https://` で始まっていなければ `Request` で例外が発生します。 |
| `static WorldPermissions CurrentPermissions { get; }` | | プレイヤーが許可した権限。`OnWorldPermissionsChanged` の実行前に更新されます。 |
| `static void Request(WorldPermissions permissions)` | | リクエストがプレイヤーの選択済みの内容と異なる場合に限り、ワールドの読み込みごとに最大 1 回、確認画面を表示します。 |

プレイヤーの回答は `void OnWorldPermissionsChanged(WorldPermissions permissions)` で受け取ります。このイベントは、有効かどうかにかかわらずワールドのすべてのビヘイビアーで実行されます。引数が不要な場合は `void OnWorldPermissionsChanged()` でも受け取れます。

## FileStorage [#filestorage]

`WasmScripting.FileStorage` は、プレイヤーのコンピューター上で現在のワールドに属するファイルを読み書きします。ワールドスクリプト専用で、プレイヤーがファイルストレージを許可するまでは、`GetTotalCapacity()` 以外のすべての呼び出しで `File Storage API is currently not permitted.` というメッセージの例外が発生します。ファイル名、容量上限、エラーについては[ファイルストレージ](../file-storage.md)で説明します。

| メンバー | 戻り値・動作 |
| --- | --- |
| `static CVRFile ReadFile(string fileName)` | ファイル全体。存在しない場合は例外が発生するため、先に `FileExists` で確認します。 |
| `static CVRFile ReadFile(string fileName, int offset, int length)` | `length` バイト分を `offset` から読み取ります。範囲がファイルの末尾を超える場合は空のファイルを返します。 |
| `static void WriteFile(string fileName, Span<byte> bytes)` | `bytes` でファイル全体を置き換えるか、新規作成します（詳細は表の後で説明します）。 |
| `static void WriteFile(string fileName, Span<byte> bytes, int offset)` | 本来は既存のファイルに `bytes` を `offset` の位置から書き込むためのメソッドです。現行のゲームビルドでは `offset` が 0 ならファイルの先頭から上書きし、残りのデータは保持します。`offset` が 0 より大きい場合はファイル全体の末尾に `bytes` を追加します。指定した名前のファイルが存在しなければ例外が発生します。途中のバイト列を変更するには、ファイルを読み取って該当箇所を変更し、`WriteFile(string, Span<byte>)` で全体を書き戻します（[ファイルストレージ](../file-storage.md#differences-in-the-current-game-build)を参照）。 |
| `static void DeleteFile(string fileName)` | ファイルを削除します。 |
| `static void RenameFile(string oldFileName, string newFileName)` | ファイル名を変更します。変更前のファイルが存在しない場合は何も起こらず、変更後の名前のファイルが存在する場合は例外が発生します。 |
| `static bool FileExists(string fileName)` | ファイルが存在するかどうか |
| `static string[] GetFiles()` | ワールドに属するファイルの名前の一覧 |
| `static int GetFileSize(string fileName)` | ディスク上のファイルサイズ。ワールドが書き込んだファイルには小さなヘッダーが含まれるため、データそのものよりサイズが大きくなります。 |
| `static long GetTotalSize()` | ワールドのファイルがディスク上で占めるバイト数 |
| `static long GetTotalCapacity()` | プレイヤーが許可した容量上限（バイト単位） |

現行のゲームビルドでは、ファイルがまだ存在しない名前を解決するためにも、プレイヤーによる `FileStorageReadRawFiles` の許可が必要です。この許可がないと、新規のファイル名を指定した `WriteFile` や `RenameFile`、存在しないファイル名を指定した `ReadFile`、`GetFileSize`、`DeleteFile` で `ArgumentNullException` が発生します。そのため、`FileStorageReadRawFiles` と `FileStorageApiAllowed` を同時にリクエストし、読み取る前に `FileExists` で確認します。すべての相違点は[ファイルストレージ](../file-storage.md)に記載しています。

`CVRFile` には `int Length` と `Bytes` があります。`Bytes` はビルド時には `Span<byte>`、Unity では `byte[]` なので、Span として扱います（`new BufferReader(file.Bytes)`、`file.Bytes.Length`）。これでどちらでもコンパイルできます。

## CVRInput とその他の API [#cvrinput-and-the-rest]

`CVR.CVRInput` はローカルプレイヤーの移動、視線、ボタンの入力を読み取り、ワールドスクリプトからそれらを上書きできます。詳しくは [CVR の入力](cvr-input.md)を参照します。`CVR.CVRClone` と `CVR.CVRCamera` は一部のバージョンの API に含まれていますが、このビルドでは使用できません。[公開されていない API](not-exposed.md#in-the-module-but-not-callable)と [CVR のカメラ](cvr-camera.md)を参照します。

## 関連ページ [#related]

[API リファレンス](index.md)では、スクリプトが属するコンテンツに関するルールと、呼び出しに失敗した場合の動作を説明しています。[型リファレンス](/wasm/api/types/)には型ごとのページがあり、バッジで利用可否を確認できます。アクセスチェックについては[権限](../permissions.md)で詳しく説明しています。
