---
title: "InstancesAPI"
description: "InstancesAPI bevat de ping, de verbindingsstatus, de aanduiding voor de thuisinstantie en de ID, naam en privacy van de huidige instantie."
tags: [lua, api, instances]
source: "ABI_RC.API.InstancesAPI (Assembly-CSharp.dll)"
sourceHash: "a00b4619659b"
---

`InstancesAPI` geeft de ping en verbindingsstatus, samen met de ID, naam en privacy van de instantie waarmee de lokale speler is verbonden. De API geeft ook aan of dit de thuisinstantie van die speler is. Combineer de API met de [instantiegebeurtenissen](./events#instances-events) om op wijzigingen in de verbinding te reageren.

## Statische eigenschappen [#static-properties]

| Naam | Beschrijving |
| --- | --- |
| `Ping : int` | De ping naar de spelserver. |
| `IsConnected : bool` | Of de lokale speler verbinding heeft met de spelserver. |
| `IsHomeInstance : bool` | Of de huidige instantie de thuisinstantie van de lokale speler is. |
| `InstanceID : string` | De ID die bij de huidige instantie hoort. |
| `InstanceName : string` | De weergavenaam en ID die samen de naam van de huidige instantie vormen. |
| `InstancePrivacy : string` | De privacy van de instantie als tekenreeks. De waarde is `Public`, `FriendsOfFriends`, `Friends`, `Group`, `EveryoneCanInvite`, `OwnerMustInvite`, `GroupPlus` of `GroupPublic` (`Invalid` als de privacy onbekend is). |
