---
title: "InstancesAPI"
description: "Den globala variabeln InstancesAPI ger tillgång till ping, anslutningsstatus, en flagga för hemvärldsinstansen samt den aktuella instansens ID, namn och sekretessnivå."
tags: [lua, api, instances]
source: "ABI_RC.API.InstancesAPI (Assembly-CSharp.dll)"
sourceHash: "a00b4619659b"
---

Via `InstancesAPI` kan ett skript läsa av ping och anslutningsstatus, avgöra om den aktuella instansen är den lokala spelarens hemvärldsinstans och hämta instansens ID, namn och sekretessnivå. [Instanshändelserna](./events#instances-events) kompletterar API:t när skriptet behöver reagera på förändringar i anslutningen.

## Statiska egenskaper [#static-properties]

| Namn | Beskrivning |
| --- | --- |
| `Ping : int` | Ping till spelservern. |
| `IsConnected : bool` | Anger om den lokala spelaren är ansluten till spelservern. |
| `IsHomeInstance : bool` | Om den aktuella instansen är den lokala spelarens hemvärldsinstans. |
| `InstanceID : string` | Den aktuella instansens ID. |
| `InstanceName : string` | Namnet på den aktuella instansen, med både visningsnamn och ID. |
| `InstancePrivacy : string` | Instansens sekretessnivå uttryckt som en sträng med värdet `Public`, `FriendsOfFriends`, `Friends`, `Group`, `EveryoneCanInvite`, `OwnerMustInvite`, `GroupPlus` eller `GroupPublic`. En okänd nivå anges som `Invalid`. |
