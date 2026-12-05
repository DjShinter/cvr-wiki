---
title: "InstancesAPI"
description: "Ang global na InstancesAPI para sa ping, status ng koneksiyon, flag ng home instance, at ID, pangalan at privacy ng kasalukuyang instance."
tags: [lua, api, instances]
source: "ABI_RC.API.InstancesAPI (Assembly-CSharp.dll)"
sourceHash: "a00b4619659b"
---

Gamitin ang `InstancesAPI` para malaman ang ping at status ng koneksiyon mo, kung home instance mo ang instance na kinaroroonan mo, at kung ano ang ID, pangalan at privacy nito. Gamitin din ang [Mga Event ng Instance](./events#instances-events) kung kailangan mong tumugon sa pagbabago ng koneksiyon.

## Mga static na property

| Pangalan | Paglalarawan |
| --- | --- |
| `Ping : int` | Ping sa server ng laro. |
| `IsConnected : bool` | Kung nakakonekta ang lokal na manlalaro sa server ng laro. |
| `IsHomeInstance : bool` | Kung ito ang instance ng home world ng lokal na manlalaro. |
| `InstanceID : string` | ID ng kasalukuyang instance. |
| `InstanceName : string` | Pangalan ng kasalukuyang instance (display name at ID). |
| `InstancePrivacy : string` | Privacy ng instance bilang string. Puwedeng `Public`, `FriendsOfFriends`, `Friends`, `Group`, `EveryoneCanInvite`, `OwnerMustInvite`, `GroupPlus` o `GroupPublic` (`Invalid` kung hindi alam). |
