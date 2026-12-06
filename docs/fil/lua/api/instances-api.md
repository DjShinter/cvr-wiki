---
title: "InstancesAPI"
description: "Global na InstancesAPI para sa ping, status ng koneksiyon, flag ng home instance, at ID, pangalan at privacy ng kasalukuyang instance."
tags: [lua, api, instances]
source: "ABI_RC.API.InstancesAPI (Assembly-CSharp.dll)"
sourceHash: "a00b4619659b"
---

Mula sa `InstancesAPI` makukuha ang ping at status ng koneksiyon sa kasalukuyang instance, pati ang ID, pangalan at privacy nito. Nakasaad din dito kung iyon ang home instance ng lokal na manlalaro. Upang makatugon ang script sa mga pagbabago sa koneksiyon, magagamit ang mga callback sa [Mga event ng instance](./events#instances-events).

## Mga static na property [#static-properties]

| Pangalan | Paglalarawan |
| --- | --- |
| `Ping : int` | Ping papunta sa server ng laro. |
| `IsConnected : bool` | Nagsasaad kung nakakonekta ang lokal na manlalaro sa server ng laro. |
| `IsHomeInstance : bool` | Nagsasaad kung nasa instance ng sariling home world ang lokal na manlalaro. |
| `InstanceID : string` | Ibinabalik ang ID ng kasalukuyang instance. |
| `InstanceName : string` | Pangalan ng kasalukuyang instance, kasama ang display name at ID. |
| `InstancePrivacy : string` | String na nagsasaad ng privacy ng instance. Ang mga value ay `Public`, `FriendsOfFriends`, `Friends`, `Group`, `EveryoneCanInvite`, `OwnerMustInvite`, `GroupPlus` o `GroupPublic` (`Invalid` kung hindi matukoy ang privacy). |
