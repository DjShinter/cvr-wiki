---
title: "AvatarAPI"
description: "グローバル変数 AvatarAPI と Avatar オブジェクトを使って、アバターの ID、身長、ボーン、Animator パラメーター、画像を取得する方法です。"
tags: [lua, api, avatar]
source: "ABI_RC.API.Avatar (Assembly-CSharp.dll)"
sourceHash: "09544e088ea5"
---

`AvatarAPI` からは 2 種類のアバターを取得できます。`AvatarAPI.LocalAvatar` はローカルプレイヤーのアバター、`AvatarAPI.CurrentAvatar` はスクリプトが動作しているアバターです。[Avatar](#avatar) から ID、身長、ヒューマノイドのボーン、Animator パラメーターを読み取ったり、画像をリクエストしたりできます。読み込み時とクリア時のコールバックについては、[アバターのイベント](./events#avatar-events)を参照してください。

## 静的プロパティ

| 名前 | 説明 |
| --- | --- |
| `LocalAvatar : Avatar` | ローカルプレイヤーのアバターです。 |
| `CurrentAvatar : Avatar` | このスクリプトが動作しているアバターです。アバタースクリプトでのみ利用できます。それ以外のスクリプトからアクセスするとエラーになります。 |

## Avatar

`Avatar` は、`AvatarAPI` から取得するか、`Player.Avatar` を使って [Player](./player-api#player) から取得できます。

### プロパティ

| プロパティ | 説明 |
| --- | --- |
| `AvatarID : string` | アバターのアセット ID です。 |
| `Wearer : Player` | アバターを装着している [Player](./player-api#player) です。 |
| `IsLoaded : bool` | アバターが読み込まれているかどうかを示します。 |
| `IsHuman : bool` | アバターの Animator がヒューマノイドかどうかを示します。 |

### 身長

| メソッド | 説明 |
| --- | --- |
| `GetHeight() : float` | アバターの身長を返します。アバターが読み込まれていない場合は、視点の高さを返します。 |
| `GetInitialHeight() : float` | アバターの初期身長を返します。アバターが読み込まれていない場合は `1.6` を返します。 |

### ボーン

| メソッド | 説明 |
| --- | --- |
| `HasBone(HumanBodyBones humanBone) : bool` | 指定したヒューマノイドのボーンがアバターにあるかどうかを返します。 |
| `GetBonePosition(HumanBodyBones humanBone) : Vector3` | ボーンのワールド座標を返します。ボーンがなければ `nil` を返します。 |
| `GetBoneRotation(HumanBodyBones humanBone) : Quaternion` | ワールド座標系でのボーンの回転を返します。ボーンがなければ `nil` を返します。 |
| `GetBonePositionAndRotation(HumanBodyBones humanBone) : Vector3, Quaternion` | 位置と回転の両方を返します。ボーンがなければ `nil` を返します。 |

`HumanBodyBones` は `UnityEngine` モジュールにあり、たとえば `UnityEngine.HumanBodyBones.Head` のように指定します。

### Animator パラメーター

| メソッド | 説明 |
| --- | --- |
| `HasParameter(string parameterName) : bool` | アバターの Animator に指定したパラメーターがあるかどうかを返します。 |
| `GetParameterAsBool(string parameterName) : bool` | パラメーターをブール値として返します。パラメーターがなければ `nil` を返します。 |
| `GetParameterAsInt(string parameterName) : int` | パラメーターを整数値として返します。パラメーターがなければ `nil` を返します。 |
| `GetParameterAsFloat(string parameterName) : float` | パラメーターを浮動小数点値として返します。パラメーターがなければ `nil` を返します。 |
| `SetParameter(string parameterName, bool/int/float value) : void` | パラメーターに値を書き込みます。指定した値はパラメーター本来の型に変換されます。 |

`SetParameter` には、ほかの[パラメーターの書き込み](/avatars/parameter-setters/)と同じルールが適用されます。たとえば、[コアパラメーター](/avatars/animator-parameters/)の `MovementX` や `GestureLeft` は読み取り専用なので、書き込もうとしてもエラーを出さずに無視されます。ローカルプレイヤーのアバターでは、呼び出しが `PlayerSetup.ChangeAnimatorParam` を経由するため、同期対象のパラメーターはほかのプレイヤーにも反映され、AAS メニューも更新されます。リモートプレイヤーのアバターでは、自分のクライアントでのみ値が変わります。

:::note[Coming in public-nightly]
ビルド 27075534（2026年12月2日）以降、浮動小数点型、整数型、ブール型のパラメーターに `SetParameter` で値を書き込むとき、ゲームが最後に書き込んだ値と同じなら処理は行われません。その間に Lua の `Animator` のセッターなどで Animator を直接変更していても同じです。トリガーパラメーターは呼び出すたびに発火します。同じ値を再度書き込んで反映させる必要がある場合は、同じパラメーターに対してこの 2 種類の書き込みを併用しないでください。詳しくは[パラメーターの書き込み](/avatars/parameter-setters/)を参照してください。
:::

アクセスチェックではスクリプトの種類やオーナーを問わないため、ワールドやプロップのスクリプトからもローカルアバターのパラメーターに書き込めます。

### アバター画像

画像は先にダウンロードする必要があるため、`RequestImage` は値を返さず、リクエストが完了した時点で指定した関数を呼び出します。使い方は[プレイヤープロフィールとアバター画像の例](../examples/player-profile-picture)を参照してください。

| メソッド | 説明 |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | アバター画像をリクエストします。`true` を渡すと `Texture` 型で受け取れます。既定では `Texture2D` 型です。 |
| `callback(texture, avatarId)` | テクスチャ（ダウンロードに失敗した場合は `nil`）とアバターの ID を引数に呼び出されます。 |
