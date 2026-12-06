---
title: "InstancesAPI"
description: "全局对象 InstancesAPI 提供连接延迟和状态、主世界实例标志，以及当前实例的 ID、名称和隐私级别。"
tags: [lua, api, instances]
source: "ABI_RC.API.InstancesAPI (Assembly-CSharp.dll)"
sourceHash: "a00b4619659b"
---

`InstancesAPI` 提供当前实例的连接延迟与连接状态、ID、名称及隐私级别，也可用来判断该实例是否为本地玩家的主世界实例。需要响应连接变化时，可与[实例事件](./events#instances-events)配合使用。

## 静态属性 [#static-properties]

| 名称 | 说明 |
| --- | --- |
| `Ping : int` | 客户端与游戏服务器之间的延迟。 |
| `IsConnected : bool` | 本地玩家是否已连接到游戏服务器。 |
| `IsHomeInstance : bool` | 当前实例是否为本地玩家的主世界实例。 |
| `InstanceID : string` | 当前实例的 ID。 |
| `InstanceName : string` | 由当前实例的显示名称和 ID 组成。 |
| `InstancePrivacy : string` | 以字符串表示的实例隐私级别，取值包括 `Public`、`FriendsOfFriends`、`Friends`、`Group`、`EveryoneCanInvite`、`OwnerMustInvite`、`GroupPlus` 或 `GroupPublic`。无法确定级别时取值为 `Invalid`。 |
