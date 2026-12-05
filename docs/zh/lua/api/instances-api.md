---
title: "InstancesAPI"
description: "通过全局对象 InstancesAPI 查询延迟、连接状态、是否为主世界实例，以及当前实例的 ID、名称和隐私级别。"
tags: [lua, api, instances]
source: "ABI_RC.API.InstancesAPI (Assembly-CSharp.dll)"
sourceHash: "a00b4619659b"
---

`InstancesAPI` 提供当前所连实例的信息，包括延迟、连接状态、是否为你的主世界实例，以及实例的 ID、名称和隐私级别。要在连接状态变化时执行操作，可以配合[实例事件](./events#instances-events)使用。

## 静态属性

| 名称 | 说明 |
| --- | --- |
| `Ping : int` | 与游戏服务器之间的延迟。 |
| `IsConnected : bool` | 本地玩家是否已连接到游戏服务器。 |
| `IsHomeInstance : bool` | 当前实例是否为本地玩家的主世界实例。 |
| `InstanceID : string` | 当前实例的 ID。 |
| `InstanceName : string` | 当前实例的名称，由显示名称和 ID 组成。 |
| `InstancePrivacy : string` | 实例的隐私级别，以字符串表示。取值为 `Public`、`FriendsOfFriends`、`Friends`、`Group`、`EveryoneCanInvite`、`OwnerMustInvite`、`GroupPlus` 或 `GroupPublic`，未知时为 `Invalid`。 |
