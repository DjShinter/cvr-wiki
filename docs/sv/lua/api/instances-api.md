---
title: "InstancesAPI"
description: "Den globala variabeln InstancesAPI ger dig ping, anslutningsstatus, hemvärldsflaggan samt den aktuella instansens ID, namn och sekretessnivå."
tags: [lua, api, instances]
source: "ABI_RC.API.InstancesAPI (Assembly-CSharp.dll)"
sourceHash: "a00b4619659b"
---

Med `InstancesAPI` kan du läsa av ping och anslutningsstatus, ta reda på om du är i din hemvärldsinstans och hämta instansens ID, namn och sekretessnivå. Använd [instanshändelserna](./events#instances-events) tillsammans med API:t när skriptet behöver reagera på en ändring i anslutningen.

## Statiska egenskaper

| Namn | Beskrivning |
| --- | --- |
| `Ping : int` | Ping till spelservern. |
| `IsConnected : bool` | Om den lokala spelaren är ansluten till spelservern. |
| `IsHomeInstance : bool` | Om det här är den lokala spelarens hemvärldsinstans. |
| `InstanceID : string` | Den aktuella instansens ID. |
| `InstanceName : string` | Den aktuella instansens namn (visningsnamn och ID). |
| `InstancePrivacy : string` | Instansens sekretessnivå som sträng. Möjliga värden är `Public`, `FriendsOfFriends`, `Friends`, `Group`, `EveryoneCanInvite`, `OwnerMustInvite`, `GroupPlus` eller `GroupPublic` (`Invalid` om nivån är okänd). |
