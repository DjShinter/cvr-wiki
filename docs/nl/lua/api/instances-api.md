---
title: "InstancesAPI"
description: "De globale variabele InstancesAPI geeft je de ping, de verbindingsstatus, een vlag voor de thuisinstantie en de ID, naam en privacy van de huidige instantie."
tags: [lua, api, instances]
source: "ABI_RC.API.InstancesAPI (Assembly-CSharp.dll)"
sourceHash: "a00b4619659b"
---

Met `InstancesAPI` lees je gegevens uit van de instantie waarmee je verbonden bent. Je krijgt de ping, de verbindingsstatus, de ID, de naam, de privacy en of het je thuisinstantie is. Gebruik ook de [instantiegebeurtenissen](./events#instances-events) als je wilt reageren op veranderingen in de verbinding.

## Statische eigenschappen

| Naam | Beschrijving |
| --- | --- |
| `Ping : int` | Ping naar de spelserver. |
| `IsConnected : bool` | Geeft aan of de lokale speler verbonden is met de spelserver. |
| `IsHomeInstance : bool` | Geeft aan of dit de instantie van de thuiswereld van de lokale speler is. |
| `InstanceID : string` | De ID van de huidige instantie. |
| `InstanceName : string` | De naam van de huidige instantie (weergavenaam en ID). |
| `InstancePrivacy : string` | De privacy van de instantie als tekenreeks. Mogelijke waarden zijn `Public`, `FriendsOfFriends`, `Friends`, `Group`, `EveryoneCanInvite`, `OwnerMustInvite`, `GroupPlus` of `GroupPublic` (`Invalid` als de privacy onbekend is). |
