---
title: "InstancesAPI"
description: "The InstancesAPI global: ping, connection state, home-instance flag, and the current instance's ID, name and privacy."
tags: [lua, api, instances]
source: "ABI_RC.API.InstancesAPI (Assembly-CSharp.dll)"
---

TL;DR: `InstancesAPI` describes the instance you are connected to. Use it with the [Instance Events](./events#instances-events) to react to connection changes.

## Static Properties

| Name | Description |
| --- | --- |
| `Ping : int` | Ping to the game server. |
| `IsConnected : bool` | Whether the local player is connected to the game server. |
| `IsHomeInstance : bool` | Whether this is the local player's home world instance. |
| `InstanceID : string` | The current instance ID. |
| `InstanceName : string` | The current instance name (display name and ID). |
| `InstancePrivacy : string` | The instance privacy as a string: `Public`, `FriendsOfFriends`, `Friends`, `Group`, `EveryoneCanInvite`, `OwnerMustInvite`, `GroupPlus` or `GroupPublic` (`Invalid` when unknown). |
