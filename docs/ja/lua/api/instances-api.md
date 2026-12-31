---
title: "InstancesAPI"
description: "InstancesAPI で取得できる Ping、接続状態、ホームインスタンスの判定フラグ、現在のインスタンス ID、名前、公開範囲を解説します。"
tags: [lua, api, instances]
source: "ABI_RC.API.InstancesAPI (Assembly-CSharp.dll)"
sourceHash: "a00b4619659b"
---

`InstancesAPI` では、現在のインスタンスの ID、名前、公開範囲に加え、ゲームサーバーへの Ping や接続状態、そのインスタンスがローカルプレイヤーのホームインスタンスかどうかを確認できます。接続状態が変わったときに処理を実行するには、[インスタンスのイベント](./events#instances-events)と組み合わせて使います。

## 静的プロパティ [#static-properties]

| 名前 | 説明 |
| --- | --- |
| `Ping : int` | ゲームサーバーへの Ping です。 |
| `IsConnected : bool` | ローカルプレイヤーがゲームサーバーに接続しているかどうかを示します。 |
| `IsHomeInstance : bool` | ローカルプレイヤーのホームワールドのインスタンスかどうかを示します。 |
| `InstanceID : string` | 現在のインスタンス ID です。 |
| `InstanceName : string` | 現在のインスタンス名（表示名と ID）です。 |
| `InstancePrivacy : string` | インスタンスの公開範囲を表す文字列です。値は `Public`、`FriendsOfFriends`、`Friends`、`Group`、`EveryoneCanInvite`、`OwnerMustInvite`、`GroupPlus`、`GroupPublic` のいずれかで、不明な場合は `Invalid` です。 |
