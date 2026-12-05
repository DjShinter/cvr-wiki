---
title: "InstancesAPI"
description: "Den globale værdi InstancesAPI giver dig ping, forbindelsesstatus, et flag for hjemmeinstansen samt den aktuelle instans' id, navn og adgangstype."
tags: [lua, api, instances]
source: "ABI_RC.API.InstancesAPI (Assembly-CSharp.dll)"
sourceHash: "a00b4619659b"
---

Med `InstancesAPI` kan du se ping, forbindelsesstatus, id, navn og adgangstype for den instans, du er forbundet til. Du kan også se, om det er din hjemmeinstans. Brug også [instanshændelserne](./events#instances-events), hvis dit script skal reagere på ændringer i forbindelsen.

## Statiske egenskaber

| Navn | Beskrivelse |
| --- | --- |
| `Ping : int` | Ping til spilserveren. |
| `IsConnected : bool` | Om den lokale spiller er forbundet til spilserveren. |
| `IsHomeInstance : bool` | Om instansen er den lokale spillers hjemmeinstans. |
| `InstanceID : string` | Den aktuelle instans' id. |
| `InstanceName : string` | Den aktuelle instans' navn (visningsnavn og id). |
| `InstancePrivacy : string` | Instansens adgangstype som tekststreng. Værdien er `Public`, `FriendsOfFriends`, `Friends`, `Group`, `EveryoneCanInvite`, `OwnerMustInvite`, `GroupPlus` eller `GroupPublic` (`Invalid` hvis adgangstypen er ukendt). |
