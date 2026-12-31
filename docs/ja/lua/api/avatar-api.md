---
title: "AvatarAPI"
description: "グローバル名 AvatarAPI と Avatar オブジェクトで扱うアセット ID、身長、ボーン、Animator パラメーター、アバター画像。"
tags: [lua, api, avatar]
source: "ABI_RC.API.Avatar (Assembly-CSharp.dll)"
sourceHash: "5d8062948b73"
---

`AvatarAPI` からは 2 種類のアバターを取得できます。`AvatarAPI.LocalAvatar` はローカルプレイヤーのアバター、`AvatarAPI.CurrentAvatar` はスクリプトが動作しているアバターです。[Avatar](#avatar) を取得すると、ID や身長、ヒューマノイドのボーン、Animator パラメーターを読み取れるほか、アバター画像もリクエストできます。アバターの読み込み時やクリア時のコールバックについては[アバターのイベント](./events#avatar-events)を参照してください。

## 静的プロパティ [#static-properties]

| 名前 | 説明 |
| --- | --- |
| `LocalAvatar : Avatar` | ローカルプレイヤーのアバターです。 |
| `CurrentAvatar : Avatar` | スクリプトが動作しているアバターです。アバタースクリプトでのみ利用できます。プロップやワールドのスクリプトから読み取ると `Access to property CurrentAvatar (get) denied in a PROP object context.`（ワールドの場合は `WORLD`）というエラーが発生し、スクリプトが停止します。 |

## Avatar [#avatar]

`Avatar` は `AvatarAPI` から取得するか、`Player.Avatar` を通じて [Player](./player-api#player) から取得します。

### プロパティ [#properties]

| プロパティ | 説明 |
| --- | --- |
| `AvatarID : string` | アバターのアセット ID です。アバターが読み込まれていない間は空文字列になります。 |
| `Wearer : Player` | アバターを使用している [Player](./player-api#player) です。 |
| `IsLoaded : bool` | 対象プレイヤーのアバターがローカルクライアントで読み込まれているかどうかを示します。読み込み中、ブロックや読み込み失敗によって Lookalike や代替モデルが表示されている間、および非表示にしたアバターがアンロードされた後は `false` になります（[アバターのイベント](./events#avatar-events)を参照）。 |
| `IsHuman : bool` | アバターの Animator がヒューマノイドかどうかを示します。 |

### 身長 [#height]

| メソッド | 説明 |
| --- | --- |
| `GetHeight() : float` | アバターの身長を返します。アバターがまだ読み込まれていなければ視点の高さを返します。 |
| `GetInitialHeight() : float` | アバターの初期身長を返します。アバターを読み込んでいない状態では `1.6` を返します。 |

### ボーン [#bones]

| メソッド | 説明 |
| --- | --- |
| `HasBone(HumanBodyBones humanBone) : bool` | 指定のヒューマノイドボーンがアバターにあるかどうかを返します。 |
| `GetBonePosition(HumanBodyBones humanBone) : Vector3` | ボーンのワールド座標を返します。該当するボーンがなければ `nil` です。 |
| `GetBoneRotation(HumanBodyBones humanBone) : Quaternion` | ボーンのワールド座標系での回転を返します。該当するボーンがなければ `nil` です。 |
| `GetBonePositionAndRotation(HumanBodyBones humanBone) : Vector3, Quaternion` | 位置と回転をまとめて返します。該当するボーンがなければ `nil` です。 |

`HumanBodyBones` は `UnityEngine` モジュールから利用できます。たとえば頭のボーンは `UnityEngine.HumanBodyBones.Head` で指定します。

### Animator パラメーター [#animator-parameters]

| メソッド | 説明 |
| --- | --- |
| `HasParameter(string parameterName) : bool` | アバターの Animator に指定のパラメーターが存在するかどうかを返します。 |
| `GetParameterAsBool(string parameterName) : bool` | パラメーターの値をブール値で返します。存在しない場合は `nil` です。 |
| `GetParameterAsInt(string parameterName) : int` | パラメーターの値を整数値で返します。存在しない場合は `nil` です。 |
| `GetParameterAsFloat(string parameterName) : float` | パラメーターの値を浮動小数点値で返します。存在しない場合は `nil` です。 |
| `SetParameter(string parameterName, bool/int/float value) : void` | パラメーターを設定します。値は対象のパラメーターの型に変換されます。 |

`SetParameter` には、ほかの[パラメーターの書き込み](/avatars/parameter-setters/)と同じ制限があります。[コアパラメーター](/avatars/animator-parameters/)である `MovementX` や `GestureLeft` などは読み取り専用で、書き込みは通知なしで無視されます。ローカルプレイヤーのアバターではメニューから値を変更したときと同じように、同期対象のパラメーターがほかのプレイヤーにも届き、クイックメニューとメインメニューの Advanced Avatar Settings にも新しい値が表示されます。リモートプレイヤーのアバターの場合は、スクリプトを実行したクライアントでのみ値が変わります。

浮動小数点型、整数型、ブール型のパラメーターに対して `SetParameter` を呼び出しても、指定値がゲームによる前回の書き込み値と同じなら何も起こりません。その間に Lua の `Animator` のセッターなどで Animator の値を直接変更した場合も同様です。トリガーパラメーターは例外で、呼び出すたびに発火します。同じ値を繰り返し設定して反映させたい場合は、同一パラメーターに 2 通りの方法で書き込むことを避けます。詳細は[パラメーターの書き込み](/avatars/parameter-setters/)で確認できます。

`SetParameter` はコンテンツの種類やオーナーを問わず、どのスクリプトからでも呼び出せます。そのため、ワールドスクリプトやプロップスクリプトからもローカルアバターのパラメーターを設定できます。実行対象のトグルをオンにすると、アバタースクリプトはそのアバターを使用しているプレイヤーのクライアントでのみ動作します。`AvatarAPI.CurrentAvatar.SetParameter(...)` による変更はそのプレイヤー自身のアバターに適用され、同期対象のパラメーターはほかのプレイヤーにも届きます。

### アバター画像 [#avatar-picture]

アバター画像は先にダウンロードする必要があります。`RequestImage` に戻り値はなく、リクエストが完了すると指定した関数が呼び出されます。使い方は[プレイヤープロフィールとアバター画像のサンプル](../examples/player-profile-picture)で確認できます。

| メソッド | 説明 |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | アバター画像をリクエストします。`true` を渡すと、`Texture` 型で受け取ります。既定では `Texture2D` 型です。 |
| `callback(texture, avatarId)` | テクスチャ（ダウンロードに失敗すると `nil`）とアバターの ID を引数として呼び出されます。 |
