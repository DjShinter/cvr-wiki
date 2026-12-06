---
title: "InstancesAPI"
description: "Den globale værdi InstancesAPI giver adgang til ping og forbindelsesstatus samt den aktuelle instans' id, navn, adgangstype og status som hjemmeinstans."
tags: [lua, api, instances]
source: "ABI_RC.API.InstancesAPI (Assembly-CSharp.dll)"
sourceHash: "a00b4619659b"
---

`InstancesAPI` oplyser ping og forbindelsesstatus for den aktuelle instans sammen med dens id, navn og adgangstype og angiver, om det er den lokale spillers hjemmeinstans. Brug API'et sammen med [instanshændelserne](./events#instances-events), hvis scriptet skal reagere på ændringer i forbindelsen.

## Statiske egenskaber [#static-properties]

| Navn | Beskrivelse |
| --- | --- |
| `Ping : int` | Ping til spilserveren. |
| `IsConnected : bool` | Angiver, om den lokale spiller har forbindelse til spilserveren. |
| `IsHomeInstance : bool` | Angiver, om den aktuelle instans er den lokale spillers hjemmeinstans. |
| `InstanceID : string` | Id'et for den aktuelle instans. |
| `InstanceName : string` | Navnet på den aktuelle instans, sammensat af visningsnavn og id. |
| `InstancePrivacy : string` | Instansens adgangstype som streng. Værdien er `Public`, `FriendsOfFriends`, `Friends`, `Group`, `EveryoneCanInvite`, `OwnerMustInvite`, `GroupPlus` eller `GroupPublic` (`Invalid`, hvis adgangstypen er ukendt). |
