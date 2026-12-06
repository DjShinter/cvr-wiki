---
title: "AvatarAPI"
description: "グローバル名 AvatarAPI と、アバターの ID、身長、ボーン、Animator パラメーター、画像を扱う Avatar オブジェクトのリファレンスです。"
tags: [lua, api, avatar]
source: "ABI_RC.API.Avatar (Assembly-CSharp.dll)"
sourceHash: "09544e088ea5"
---

`AvatarAPI` では、`AvatarAPI.LocalAvatar` でローカルプレイヤーのアバターを、`AvatarAPI.CurrentAvatar` でスクリプトの実行先のアバターを取得できます。取得した [Avatar](#avatar) からは、ID や身長、ヒューマノイドのボーン、Animator パラメーターを参照でき、アバター画像もリクエストできます。アバターの読み込みやクリアに伴うコールバックは、[アバターのイベント](./events#avatar-events)で説明しています。

## 静的プロパティ [#static-properties]

| 名前 | 説明 |
| --- | --- |
| `LocalAvatar : Avatar` | ローカルプレイヤーのアバターです。 |
| `CurrentAvatar : Avatar` | このスクリプトが動作しているアバターです。アバタースクリプトでのみ利用できます。それ以外のスクリプトからアクセスするとエラーになります。 |

## Avatar [#avatar]

`Avatar` は `AvatarAPI` から取得できるほか、`Player.Avatar` を通じて [Player](./player-api#player) からも取得できます。

### プロパティ [#properties]

| プロパティ | 説明 |
| --- | --- |
| `AvatarID : string` | アバターのアセット ID です。 |
| `Wearer : Player` | アバターを装着している [Player](./player-api#player) です。 |
| `IsLoaded : bool` | アバターが読み込まれているかどうかを示します。 |
| `IsHuman : bool` | アバターの Animator がヒューマノイドかどうかを示します。 |

### 身長 [#height]

| メソッド | 説明 |
| --- | --- |
| `GetHeight() : float` | アバターの身長を返します。アバターが読み込まれていない場合は、視点の高さを返します。 |
| `GetInitialHeight() : float` | アバターの初期身長を返します。アバターが読み込まれていない場合は `1.6` を返します。 |

### ボーン [#bones]

| メソッド | 説明 |
| --- | --- |
| `HasBone(HumanBodyBones humanBone) : bool` | 指定したヒューマノイドのボーンがアバターにあるかどうかを返します。 |
| `GetBonePosition(HumanBodyBones humanBone) : Vector3` | ボーンのワールド座標を返します。ボーンがなければ `nil` を返します。 |
| `GetBoneRotation(HumanBodyBones humanBone) : Quaternion` | ワールド座標系でのボーンの回転を返します。ボーンがなければ `nil` を返します。 |
| `GetBonePositionAndRotation(HumanBodyBones humanBone) : Vector3, Quaternion` | 位置と回転の両方を返します。ボーンがなければ `nil` を返します。 |

`HumanBodyBones` は `UnityEngine` モジュールの列挙型で、たとえば頭のボーンには `UnityEngine.HumanBodyBones.Head` を指定します。

### Animator パラメーター [#animator-parameters]

| メソッド | 説明 |
| --- | --- |
| `HasParameter(string parameterName) : bool` | アバターの Animator に指定したパラメーターがあるかどうかを返します。 |
| `GetParameterAsBool(string parameterName) : bool` | パラメーターをブール値として返します。パラメーターがなければ `nil` を返します。 |
| `GetParameterAsInt(string parameterName) : int` | パラメーターを整数値として返します。パラメーターがなければ `nil` を返します。 |
| `GetParameterAsFloat(string parameterName) : float` | パラメーターを浮動小数点値として返します。パラメーターがなければ `nil` を返します。 |
| `SetParameter(string parameterName, bool/int/float value) : void` | パラメーターに値を書き込みます。指定した値はパラメーター本来の型に変換されます。 |

`SetParameter` にも、ほかの[パラメーターの書き込み](/avatars/parameter-setters/)と同じルールが適用されます。[コアパラメーター](/avatars/animator-parameters/)は読み取り専用なので、`MovementX` や `GestureLeft` に書き込もうとしてもエラーは出ず、値も変わりません。ローカルプレイヤーのアバターに書き込む場合は `PlayerSetup.ChangeAnimatorParam` を経由するため、同期対象のパラメーターの値がほかのプレイヤーのクライアントにも届き、AAS メニューも更新されます。リモートプレイヤーのアバターに書き込む場合は、そのスクリプトを実行したクライアントでのみ値が変わります。

:::note[public-nightly での変更予定]
ビルド 27075534（2026年12月2日）以降、浮動小数点型、整数型、ブール型のパラメーターでは、`SetParameter` に渡した値が、そのパラメーターにゲームが最後に書き込んだ値と一致すると、呼び出しても何も起きません。その間に Lua から `Animator` のセッターなどを使って値を直接変更していても、結果は同じです。トリガーパラメーターはこの制限の対象外で、呼び出すたびに発火します。同じ値を再度書き込んで反映させる必要がある場合は、同じパラメーターへの書き込みにこの 2 つの方法を併用しないようにします。詳しい条件は[パラメーターの書き込み](/avatars/parameter-setters/)で確認できます。
:::

スクリプトの種類やオーナーにかかわらずアクセスが許可されるため、ワールドスクリプトやプロップスクリプトからも、ローカルアバターのパラメーターに値を書き込めます。

### アバター画像 [#avatar-picture]

画像の取得にはダウンロードが必要なため、`RequestImage` は値を返さず、リクエストの完了時に指定したコールバックを呼び出します。呼び出し方は[プレイヤープロフィールとアバター画像のサンプル](../examples/player-profile-picture)で確認できます。

| メソッド | 説明 |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | アバター画像をリクエストします。`true` を渡すと `Texture` 型で受け取れます。既定では `Texture2D` 型です。 |
| `callback(texture, avatarId)` | テクスチャ（ダウンロードに失敗した場合は `nil`）とアバターの ID を引数に呼び出されます。 |
