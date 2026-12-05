---
title: "InstancesAPI"
description: "グローバル名 InstancesAPI から、現在のインスタンスの Ping、接続状態、ホームインスタンスかどうか、ID、名前、公開範囲を取得できます。"
tags: [lua, api, instances]
source: "ABI_RC.API.InstancesAPI (Assembly-CSharp.dll)"
sourceHash: "a00b4619659b"
---

`InstancesAPI` では、接続中のインスタンスの Ping、接続状態、自分のホームインスタンスかどうか、ID、名前、公開範囲を確認できます。接続状態が変わったときに処理を行うには、[インスタンスのイベント](./events#instances-events)と組み合わせて使ってください。

## 静的プロパティ

| 名前 | 説明 |
| --- | --- |
| `Ping : int` | ゲームサーバーへの Ping です。 |
| `IsConnected : bool` | ローカルプレイヤーがゲームサーバーに接続しているかどうかを示します。 |
| `IsHomeInstance : bool` | ローカルプレイヤーのホームワールドのインスタンスかどうかを示します。 |
| `InstanceID : string` | 現在のインスタンス ID です。 |
| `InstanceName : string` | 現在のインスタンス名（表示名と ID）です。 |
| `InstancePrivacy : string` | インスタンスの公開範囲を表す文字列です。値は `Public`、`FriendsOfFriends`、`Friends`、`Group`、`EveryoneCanInvite`、`OwnerMustInvite`、`GroupPlus`、`GroupPublic` のいずれかで、不明な場合は `Invalid` です。 |
